using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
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

/// <summary>One read-only or writable switch the harness made on its restore.</summary>
/// <param name="Utc">The time just before the switch, in round-trip UTC text.</param>
/// <param name="Direction"><c>read-only</c> or <c>writable</c>.</param>
internal sealed record SwitchEvent(string Utc, string Direction);

/// <summary>The three views of the restore's read-only flag, and how many catalog rows the fresh view saw for the restore's name.</summary>
/// <param name="Master">The flag as the master database shows it.</param>
/// <param name="Own">The flag as the tool reads it (the harness's connection string to the restore).</param>
/// <param name="Fresh">The flag through a new unpooled connection to the restore.</param>
/// <param name="FreshRows">How many catalog rows the fresh view saw, so zero or two rows is told apart from writable.</param>
internal sealed record FlagViews(bool Master, bool Own, bool Fresh, int FreshRows)
{
    /// <summary>Gets a value indicating whether all three views say read-only and the fresh view saw exactly one row.</summary>
    public bool AllReadOnly => Master && Own && Fresh && FreshRows == 1;
}

/// <summary>
/// Counts the times the harness had to set the fake restore read-only again. The suite-wide total is never reset and every retry is shown in the
/// test output. One retry in a command is tolerated; a second fails the test. A test that takes the retries the environment caused over the
/// suite limit fails too. A retry a test armed on purpose is shown and counted in the suite total, but it is not an environment retry.
/// </summary>
internal sealed class RetryCounter
{
    /// <summary>The most environment retries all tests of the run may make together.</summary>
    public const int SuiteLimit = 25;

    private static int _suiteTotal;
    private static int _environmentTotal;

    private readonly List<string> _lines = [];
    private int _inCommand;
    private int _total;

    /// <summary>Gets the retries made by all harnesses of this test run, armed ones included.</summary>
    public static int SuiteTotal => Volatile.Read(ref _suiteTotal);

    /// <summary>Gets the retries all harnesses made that no test armed on purpose.</summary>
    public static int EnvironmentTotal => Volatile.Read(ref _environmentTotal);

    /// <summary>Gets the retries made by this harness, in all its commands.</summary>
    public int Total => _total;

    /// <summary>Gets the lines shown for this harness's retries.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>Gets a value indicating whether this harness's retry took the environment retries over <see cref="SuiteLimit"/>.</summary>
    public bool CrossedTheLimit { get; private set; }

    /// <summary>Starts counting a new command.</summary>
    public void StartRun() => _inCommand = 0;

    /// <summary>Notes one retry, shows it, and fails when the command needed more than one.</summary>
    /// <param name="detail">The fields of the line: time, test, database, the three views and the last switches.</param>
    /// <param name="armed">True when a test made the restore read as writable on purpose.</param>
    public void Note(string detail, bool armed = false)
    {
        _total++;
        var suite = Interlocked.Increment(ref _suiteTotal);
        var environment = armed ? EnvironmentTotal : Interlocked.Increment(ref _environmentTotal);
        CrossedTheLimit |= environment > SuiteLimit;
        var line = $"Read-only retry {_total} of this harness, {suite} of the suite ({environment} not armed): {detail}{(armed ? " armed by the test" : string.Empty)}.";
        _lines.Add(line);
        TestContext.Current.SendDiagnosticMessage(line);
        TestContext.Current.TestOutputHelper?.WriteLine(line);
        if (++_inCommand > 1)
        {
            throw new InvalidOperationException($"The read-only flag of the fake restore needed more than one retry in one command ({detail}).");
        }
    }
}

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
    private readonly RetryCounter _retries = new();
    private readonly List<SwitchEvent> _switches = [];
    private long _armedLosses;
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
            RepositoryRoot = folder,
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
        _retries.StartRun();
        await MakeRestoreReadOnlyAsync(token);
        try
        {
            return await run();
        }
        finally
        {
            await SwitchAsync(readOnly: false, token);
        }
    }

    // The harness sets the read-only flag and reads it back through three views: a separate query on the master database, the restore's own
    // connection as the tool reads it, and a fresh unpooled connection to the restore. Right after the switch the views can disagree. When a run
    // still reports the restore as not read-only, the flag is set again and that command runs once more. Every retry is counted in a suite-wide total,
    // shown in the test output, and a command that needs more than one fails the test (see RetryCounter).
    private async Task<ToolRun> RunOnReadOnlyRestoreAsync(string[] args, MigrationSeams? seams = null)
    {
        var run = await RunRawAsync(args, seams);
        if (run.ExitCode != Program.Refused || !run.Error.Contains(RunGuard.NotReadOnly, StringComparison.Ordinal))
        {
            return run;
        }

        var token = TestContext.Current.CancellationToken;
        _retries.Note(RetryDetail(await ReadViewsAsync(token)));
        await MakeRestoreReadOnlyAsync(token);
        return await RunRawAsync(args, seams);
    }

    private async Task MakeRestoreReadOnlyAsync(CancellationToken token)
    {
        var last = new FlagViews(true, true, true, 1);
        var armed = false;
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            if (attempt > 1)
            {
                _retries.Note(RetryDetail(last), armed);
                armed = false;
            }

            await SwitchAsync(readOnly: true, token);
            if (Interlocked.Read(ref _armedLosses) > 0)
            {
                Interlocked.Decrement(ref _armedLosses);
                armed = true;
                await SwitchAsync(readOnly: false, token);
            }

            last = await ReadViewsAsync(token);
            if (last.AllReadOnly)
            {
                return;
            }
        }

        throw new InvalidOperationException("The harness could not mark the fake restore read-only.");
    }

    // The one place that switches the restore: it records the switch with its time, so a retry line can be matched with the instance's error log.
    private async Task SwitchAsync(bool readOnly, CancellationToken token)
    {
        _switches.Add(new SwitchEvent(TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture), readOnly ? "read-only" : "writable"));
        if (readOnly)
        {
            await _restore.MakeReadOnlyAsync(token);
        }
        else
        {
            await _restore.MakeWritableAsync(token);
        }
    }

    /// <summary>Gets every read-only and writable switch this harness made on its restore, in order, each with its time.</summary>
    public IReadOnlyList<SwitchEvent> Switches => _switches;

    /// <summary>
    /// Reads the three views of the flag, apart from each other: the master database, the restore's own connection as the tool reads it, and a
    /// fresh unpooled connection to the restore with how many catalog rows it saw.
    /// </summary>
    /// <param name="token">Cancels the reads.</param>
    /// <returns>The three views.</returns>
    public async Task<FlagViews> ReadViewsAsync(CancellationToken token)
    {
        var master = (await CatalogFactsAsync(RestoreDatabaseName)).IsReadOnly;
        var own = (await RestoreFacts.ReadAsync(_restore.ConnectionString, token)).IsReadOnly;
        var freshString = new SqlConnectionStringBuilder(_restore.ConnectionString) { Pooling = false }.ConnectionString;
        var context = DiscoveryDbContext.Open(freshString);
        await using (context.ConfigureAwait(false))
        {
            var name = RestoreDatabaseName;
            var rows = await context.CatalogDatabases
                .Where(row => row.Name == name)
                .Select(static row => row.IsReadOnly)
                .Take(3)
                .ToListAsync(token);
            return new FlagViews(master, own, rows.Count == 1 && rows[0], rows.Count);
        }
    }

    // One line of plain name=value fields: the time, the test, the made-up database name, the three views and the last three switches.
    private string RetryDetail(FlagViews views)
    {
        var test = TestContext.Current.Test?.TestDisplayName ?? "none";
        var recent = string.Join(';', _switches.TakeLast(3).Select(static e => e.Direction + "@" + e.Utc));
        return string.Create(
            CultureInfo.InvariantCulture,
            $"time={TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)} test=\"{test}\" database={RestoreDatabaseName} master={views.Master} own={views.Own} fresh={views.Fresh} fresh-rows={views.FreshRows} switches={recent}");
    }

    /// <summary>
    /// Makes the restore read as writable right after each of the next read-only switches, so the retry path runs. Test-only. Arm once to see
    /// one retry counted and shown; arm twice to see the second retry in one command fail.
    /// </summary>
    /// <param name="times">How many of the next read-only switches are lost.</param>
    public void ArmReadOnlyLoss(int times) => Interlocked.Exchange(ref _armedLosses, times);

    /// <summary>Gets the lines shown for this harness's read-only retries.</summary>
    public IReadOnlyList<string> RetryLines => _retries.Lines;

    /// <summary>Reads the read-only flag and the create date of a database from the master database with LINQ over the catalog, apart from the code under test.</summary>
    /// <param name="database">The database name.</param>
    /// <returns>The flag and the create date.</returns>
    public async Task<(bool IsReadOnly, DateTime CreateDate)> CatalogFactsAsync(string database)
    {
        var master = new SqlConnectionStringBuilder(_restore.ConnectionString) { InitialCatalog = "master", Pooling = false }.ConnectionString;
        var context = DiscoveryDbContext.Open(master);
        await using (context.ConfigureAwait(false))
        {
            var rows = await context.CatalogDatabases
                .Where(row => row.Name == database)
                .Select(static row => new { row.IsReadOnly, row.CreateDate })
                .ToListAsync(TestContext.Current.CancellationToken);
            rows.Count.ShouldBe(1);
            return (rows[0].IsReadOnly, rows[0].CreateDate);
        }
    }

    /// <summary>Gets how many read-only retries the harness has made in all its runs.</summary>
    public int ReadOnlyRetries => _retries.Total;

    private async Task<ToolRun> RunRawAsync(string[] args, MigrationSeams? seams = null)
    {
        if (_followRestore)
        {
            await WriteReceiptAsync(TestContext.Current.CancellationToken);
        }

        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(args, seams ?? Seams, output, error, TestContext.Current.CancellationToken);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    /// <summary>Runs the tool on a read-only restore with other seams than the harness's, such as another target, and makes the restore writable again.</summary>
    /// <param name="seams">The seams to run with.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> RunWithSeamsOnReadOnlyRestoreAsync(MigrationSeams seams, params string[] args) =>
        OnReadOnlyRestoreAsync(() => RunOnReadOnlyRestoreAsync(args, seams));

    /// <summary>Drops the target and builds it again under the same name, so it holds the same schema and a new create date.</summary>
    /// <returns>A task that completes when the new database is migrated.</returns>
    public async Task RebuildTargetAsync()
    {
        await _target.DisposeAsync();
        await _target.InitializeAsync();
    }

    /// <summary>Makes the committed prefix match the backup as it is, while the receipt names a different hash.</summary>
    /// <returns>A task that completes when the receipt is written.</returns>
    public async Task PrefixMatchesTheBackupButTheReceiptNamesAnotherHashAsync()
    {
        var actual = await HashOfBackupAsync();
        _receiptHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("another backup")));
        Seams = Seams with { Files = Seams.Files with { ExpectedHashPrefix = actual[..16] } };
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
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
    /// shows in the import too). Each of the two is its own command, so each tolerates one read-only retry. Use <see cref="RunAsync"/> to run the verb alone.
    /// </summary>
    /// <param name="extraArgs">Arguments after the verb.</param>
    /// <returns>The exit code and what was written.</returns>
    public async Task<ToolRun> ImportAsync(params string[] extraArgs)
    {
        _ = await RunAsync("dry-run");
        return await RunAsync(["import", .. extraArgs]);
    }

    /// <summary>
    /// Marks the restore read-only and runs a dry run that must pass, so a real run may follow with these seams. The restore stays read-only
    /// until the next harness run, so a test can call <see cref="Program.RunAsync(string[], MigrationSeams, TextWriter, TextWriter, CancellationToken)"/> itself.
    /// </summary>
    /// <returns>A task that completes when the receipt of the dry run is saved.</returns>
    public async Task PrepareRealRunAsync()
    {
        _retries.StartRun();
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
        if (_retries.CrossedTheLimit)
        {
            throw new InvalidOperationException($"The read-only retries of all tests passed the limit of {RetryCounter.SuiteLimit}: {RetryCounter.SuiteTotal} so far.");
        }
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
