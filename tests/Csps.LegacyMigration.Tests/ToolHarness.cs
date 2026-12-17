using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>What one run of the tool printed and returned.</summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="Output">Everything written to the output writer.</param>
/// <param name="Error">Everything written to the error writer.</param>
internal sealed record ToolRun(int ExitCode, string Output, string Error);

/// <summary>
/// The one helper every tool test drives the tool through: a fake legacy restore and a migrated target, both throwaway
/// <c>CSPS_Test_{guid}</c> databases, a made-up <c>.bak</c> with a made-up restore receipt in a temp folder, and seams that point the tool at them.
/// The receipt follows the restore's table counts at every run, until a test overrides a count or the hash. Disposing drops both databases and
/// deletes the folder.
/// </summary>
internal sealed class ToolHarness : IAsyncDisposable
{
    private readonly FakeLegacyRestore _restore;
    private readonly CspsDatabase _target;
    private readonly string _folder;
    private readonly Dictionary<string, long> _tableOverrides = new(StringComparer.Ordinal);
    private string _receiptHash;
    private bool _followRestore = true;

    private ToolHarness(FakeLegacyRestore restore, CspsDatabase target, ConfirmedPeople confirmed, string folder, string backupHash)
    {
        _restore = restore;
        _target = target;
        _folder = folder;
        _receiptHash = backupHash;
        var files = new RunFiles(
            Path.Combine(folder, "fake.bak"),
            Path.Combine(folder, "fake-receipt.md"),
            backupHash[..16],
            Path.Combine(folder, "legacy-migration", "dry-run.txt"));
        Seams = new MigrationSeams(restore.ConnectionString, target.ConnectionString, TimeProvider.System, files)
        {
            ConfirmedPeople = confirmed,
            AllowedLocalTarget = target.DatabaseName,
            LocalDataSource = new SqlConnectionStringBuilder(target.ConnectionString).DataSource,
            PrivateReportFolder = Path.Combine(folder, "_local", "legacy-migration"),
            SummaryPath = Path.Combine(folder, "committed", "16-RECONCILIATION-SUMMARY.md"),
        };
    }

    /// <summary>The people pairs of the fake restore as the "owner" confirmed them: three legacy users, none matched to staff.</summary>
    public static ConfirmedPeople FakeConfirmedPeople { get; } = new(
        [
            new ConfirmedPair("Legacy staff 1", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false),
            new ConfirmedPair("Legacy staff 2", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false),
            new ConfirmedPair("Legacy staff 3", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false),
        ],
        new PeopleCounts(0, 0, 0, 3, 0, 0, 0));

    /// <summary>The seams the tool runs with in this harness.</summary>
    public MigrationSeams Seams { get; private set; }

    /// <summary>The made-up backup file.</summary>
    public string BackupPath => Seams.Files.BackupPath;

    /// <summary>The made-up restore receipt.</summary>
    public string ReceiptPath => Seams.Files.ReceiptPath;

    /// <summary>The file a passing dry run writes.</summary>
    public string DryRunReceiptPath => Seams.Files.DryRunReceiptPath;

    /// <summary>The migrated target database, for tests that read or seed it.</summary>
    public CspsDatabase Target => _target;

    /// <summary>The fake legacy restore, for tests that read or change it.</summary>
    internal FakeLegacyRestore Restore => _restore;

    /// <summary>The name of the fake legacy restore database.</summary>
    public string RestoreDatabaseName => new SqlConnectionStringBuilder(_restore.ConnectionString).InitialCatalog;

    /// <summary>The name of the migrated target database.</summary>
    public string TargetDatabaseName => _target.DatabaseName;

    /// <summary>Builds the fake restore and a migrated target. Both are dropped on disposal.</summary>
    /// <param name="confirmed">The people pairs the run treats as confirmed; the fake restore's own pairs when null.</param>
    /// <returns>The ready harness.</returns>
    public static async Task<ToolHarness> CreateAsync(ConfirmedPeople? confirmed = null)
    {
        var token = TestContext.Current.CancellationToken;
        var folder = Path.Combine(Path.GetTempPath(), "csps-harness-" + Guid.NewGuid().ToString("N"));
        var restore = await FakeLegacyRestore.CreateAsync(token);
        try
        {
            await MakeTheFakeRestoreImportableAsync(restore, token);
            var target = await CspsDatabase.CreateAsync();
            Directory.CreateDirectory(folder);
            var backup = RandomNumberGenerator.GetBytes(4096);
            await File.WriteAllBytesAsync(Path.Combine(folder, "fake.bak"), backup, token);
            var harness = new ToolHarness(restore, target, confirmed ?? FakeConfirmedPeople, folder, Convert.ToHexStringLower(SHA256.HashData(backup)));
            await harness.WriteReceiptAsync(token);
            return harness;
        }
        catch
        {
            await restore.DisposeAsync();
            DeleteFolder(folder);
            throw;
        }
    }

    // The standard fake stores the order totals before the discount, and its second order uses the second order type. The tool refuses both
    // (15 D-06, 15 D-41), so the harness corrects them here and leaves the shared kit as it is.
    private static async Task MakeTheFakeRestoreImportableAsync(FakeLegacyRestore restore, CancellationToken token)
    {
        await restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [TotalAmount] = 1600 WHERE [OrderId] = 1", token);
        await restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [TotalAmount] = 550, [OrderTypeId] = 1 WHERE [OrderId] = 2", token);
    }

    /// <summary>True when the database named by the connection string can be reached.</summary>
    /// <param name="connectionString">The connection string of a throwaway database.</param>
    /// <returns>Whether the database exists.</returns>
    public static async Task<bool> CanConnectAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<DbContext>().UseSqlServer(new SqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString).Options;
        var context = new DbContext(options);
        await using (context)
        {
            return await context.Database.CanConnectAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Runs the tool in process with these seams and captured writers, on a read-only restore as in production. The restore is writable again
    /// afterwards, so a test can change it between runs.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> RunAsync(params string[] args) => OnReadOnlyRestoreAsync(() => RunOnReadOnlyRestoreAsync(args));

    /// <summary>Runs the tool like <see cref="RunAsync"/> but leaves the restore as it is, writable, for tests of what the tool does about that.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> RunOnWritableRestoreAsync(params string[] args) => RunRawAsync(args);

    private async Task<ToolRun> OnReadOnlyRestoreAsync(Func<Task<ToolRun>> run)
    {
        var token = TestContext.Current.CancellationToken;
        await MakeRestoreReadOnlyAsync(token);
        try
        {
            return await run();
        }
        finally
        {
            await _restore.MakeWritableAsync(token);
        }
    }

    // Under heavy parallel load the flag of the fake restore was sometimes seen unset by a run, a moment after the harness had read it as set (about 2 runs
    // in 300, cause not found, recorded in the 16-17 summary). The harness sets it again and runs that command once more; a real refusal is returned as it is.
    private async Task<ToolRun> RunOnReadOnlyRestoreAsync(string[] args)
    {
        var run = await RunRawAsync(args);
        if (run.ExitCode != Program.Refused || !run.Error.Contains(RunGuard.NotReadOnly, StringComparison.Ordinal))
        {
            return run;
        }

        await MakeRestoreReadOnlyAsync(TestContext.Current.CancellationToken);
        return await RunRawAsync(args);
    }

    private async Task MakeRestoreReadOnlyAsync(CancellationToken token)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            await _restore.MakeReadOnlyAsync(token);
            if ((await RestoreFacts.ReadAsync(_restore.ConnectionString, token)).IsReadOnly)
            {
                return;
            }
        }

        throw new InvalidOperationException("The harness could not mark the fake restore read-only.");
    }

    private async Task<ToolRun> RunRawAsync(string[] args)
    {
        if (_followRestore)
        {
            await WriteReceiptAsync(TestContext.Current.CancellationToken);
        }

        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(args, Seams, output, error, TestContext.Current.CancellationToken);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    /// <summary>Runs the <c>dry-run</c> verb.</summary>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> DryRunAsync() => RunAsync("dry-run");

    /// <summary>The folder the private report goes into, inside a <c>_local</c> segment of the temp folder.</summary>
    public string PrivateReportFolder => Seams.PrivateReportFolder;

    /// <summary>The file the committed summary goes to, in the temp folder.</summary>
    public string SummaryPath => Seams.SummaryPath;

    /// <summary>Runs the <c>reconcile</c> verb. It does not need a read-only restore, so the restore is left as it is.</summary>
    /// <param name="extraArgs">Arguments after the verb.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> ReconcileAsync(params string[] extraArgs) => RunRawAsync(["reconcile", .. extraArgs]);

    /// <summary>Runs the tool with other seams than the harness's, with captured writers, and no change to the restore.</summary>
    /// <param name="seams">The seams to run with.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public static async Task<ToolRun> RunWithSeamsAsync(MigrationSeams seams, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(args, seams, output, error, TestContext.Current.CancellationToken);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    /// <summary>Counts the orders in the target, soft-deleted ones included.</summary>
    /// <returns>The number of orders.</returns>
    public async Task<int> OrderCountAsync()
    {
        var context = _target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Orders.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Runs the <c>import</c> verb with extra arguments as the owner would: a dry run goes first (its result is not looked at, so a refusal
    /// shows in the import too). Use <see cref="RunAsync"/> to run the verb alone.
    /// </summary>
    /// <param name="extraArgs">Arguments after the verb.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> ImportAsync(params string[] extraArgs) =>
        OnReadOnlyRestoreAsync(async () =>
        {
            _ = await RunOnReadOnlyRestoreAsync(["dry-run"]);
            return await RunOnReadOnlyRestoreAsync(["import", .. extraArgs]);
        });

    /// <summary>
    /// Marks the restore read-only and runs a dry run that must pass, so a real run may follow with these seams. The restore stays read-only
    /// until the next harness run, so a test can call <see cref="Program.RunAsync(string[], MigrationSeams, TextWriter, TextWriter, CancellationToken)"/> itself.
    /// </summary>
    /// <returns>A task that completes when the receipt of the dry run is saved.</returns>
    public async Task PrepareRealRunAsync()
    {
        await MakeRestoreReadOnlyAsync(TestContext.Current.CancellationToken);
        var dry = await RunOnReadOnlyRestoreAsync(["dry-run"]);
        dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
        await MakeRestoreReadOnlyAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Changes one byte of the made-up backup, so it is no longer the file the receipt names.</summary>
    /// <returns>A task that completes when the file is changed.</returns>
    public async Task CorruptBackupAsync()
    {
        var bytes = await File.ReadAllBytesAsync(BackupPath, TestContext.Current.CancellationToken);
        bytes[10] ^= 0xFF;
        await File.WriteAllBytesAsync(BackupPath, bytes, TestContext.Current.CancellationToken);
    }

    /// <summary>Deletes the made-up restore receipt and stops the harness from writing it again.</summary>
    public void DeleteReceipt()
    {
        _followRestore = false;
        File.Delete(ReceiptPath);
    }

    /// <summary>Writes the receipt with the hash of the backup as it is now, while the committed prefix stays the old one.</summary>
    /// <returns>A task that completes when the receipt is written.</returns>
    public async Task ReceiptNamesTheCurrentBackupAsync()
    {
        _receiptHash = await HashOfBackupAsync();
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Replaces the backup with other bytes and makes the receipt and the committed prefix name it, so every source check still passes.</summary>
    /// <returns>A task that completes when all three agree.</returns>
    public async Task ReplaceBackupWithAnotherVerifiedOneAsync()
    {
        await File.WriteAllBytesAsync(BackupPath, RandomNumberGenerator.GetBytes(4096), TestContext.Current.CancellationToken);
        _receiptHash = await HashOfBackupAsync();
        Seams = Seams with { Files = Seams.Files with { ExpectedHashPrefix = _receiptHash[..16] } };
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Makes the receipt say a table has another row count than the restore.</summary>
    /// <param name="table">The table as <c>Schema.Table</c>.</param>
    /// <param name="rows">The count the receipt shows.</param>
    /// <returns>A task that completes when the receipt is written.</returns>
    public async Task ReceiptShowsRowsAsync(string table, long rows)
    {
        _tableOverrides[table] = rows;
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Writes the made-up receipt in the shape <c>Restore-LegacyReceipt.ps1</c> writes: the hash, the total and every table with its count.</summary>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public async Task WriteReceiptAsync(CancellationToken cancellationToken)
    {
        var facts = await RestoreFacts.ReadAsync(_restore.ConnectionString, cancellationToken);
        var tables = facts.TableRows.ToDictionary(static row => row.Key, static row => row.Value, StringComparer.Ordinal);
        foreach (var (name, rows) in _tableOverrides)
        {
            tables[name] = rows;
        }

        var text = new StringBuilder()
            .AppendLine("# Legacy database restore receipt")
            .AppendLine()
            .AppendLine("| Item | Value |")
            .AppendLine("|---|---|")
            .AppendLine("| .bak file name | fake.bak |")
            .AppendLine("| .bak SHA-256 | " + _receiptHash + " |")
            .AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Tables | {tables.Count} |"))
            .AppendLine("| Total rows | " + tables.Values.Sum().ToString("N0", CultureInfo.InvariantCulture) + " |")
            .AppendLine()
            .AppendLine("## Tables")
            .AppendLine()
            .AppendLine("| Schema.Table | Rows |")
            .AppendLine("|---|---:|");
        foreach (var (name, rows) in tables.OrderBy(static row => row.Key, StringComparer.Ordinal))
        {
            text.AppendLine("| " + name + " | " + rows.ToString("N0", CultureInfo.InvariantCulture) + " |");
        }

        await File.WriteAllTextAsync(ReceiptPath, text.ToString(), new UTF8Encoding(false), cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _target.DisposeAsync();
        await _restore.DisposeAsync();
        DeleteFolder(_folder);
    }

    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private async Task<string> HashOfBackupAsync() =>
        Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(BackupPath, TestContext.Current.CancellationToken)));
}
