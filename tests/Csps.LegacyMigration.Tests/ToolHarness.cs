using Csps.Legacy.Shared.People;
using Csps.Legacy.Testing;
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
/// <c>CSPS_Test_{guid}</c> databases, and seams that point the tool at them. Disposing drops both.
/// </summary>
internal sealed class ToolHarness : IAsyncDisposable
{
    private readonly FakeLegacyRestore _restore;
    private readonly CspsDatabase _target;

    private ToolHarness(FakeLegacyRestore restore, CspsDatabase target, ConfirmedPeople confirmed)
    {
        _restore = restore;
        _target = target;
        Seams = new MigrationSeams(restore.ConnectionString, target.ConnectionString, TimeProvider.System) { ConfirmedPeople = confirmed };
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
    public MigrationSeams Seams { get; }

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
        var restore = await FakeLegacyRestore.CreateAsync(token);
        try
        {
            await MakeTheFakeRestoreImportableAsync(restore, token);
            var target = await CspsDatabase.CreateAsync();
            return new ToolHarness(restore, target, confirmed ?? FakeConfirmedPeople);
        }
        catch
        {
            await restore.DisposeAsync();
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

    /// <summary>Runs the tool in process with these seams and captured writers.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public async Task<ToolRun> RunAsync(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(args, Seams, output, error, TestContext.Current.CancellationToken);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    /// <summary>Runs the <c>dry-run</c> verb.</summary>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> DryRunAsync() => RunAsync("dry-run");

    /// <summary>Runs the <c>import</c> verb with extra arguments.</summary>
    /// <param name="extraArgs">Arguments after the verb.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> ImportAsync(params string[] extraArgs) => RunAsync(["import", .. extraArgs]);

    public async ValueTask DisposeAsync()
    {
        await _target.DisposeAsync();
        await _restore.DisposeAsync();
    }
}
