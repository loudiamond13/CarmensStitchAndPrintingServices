using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Rehearsal;
using Csps.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-24: the rehearsal-reset verb drops the one allowed database and creates it empty, then checks its level (170). The tests stand in
/// a throwaway CSPS_Test database for the rehearsal name through the seams, so the real CSPS_Rehearsal is never touched.
/// </summary>
public sealed class RehearsalDatabaseTests
{
    private const string Verb = "rehearsal-reset";
    private const string Ready = "Rehearsal database ready.";
    private const string WrongLevel = "The rehearsal database's compatibility level is not 170.";
    private const string Refusal = "The database is not one the rehearsal may drop.";
    private const string ResetStopped = "The reset was stopped. Run rehearsal-reset again before the next step.";

    // A reserved address that never resolves: opening it fails the same way on every platform, so a test aimed at it can never reach a real database.
    private const string UnreachableServer = "tcp:db.invalid.example,1433";

    [Fact]
    public void TheVerbIsRegisteredAndWritesWithoutADryRun()
    {
        Program.Verbs.ContainsKey(Verb).ShouldBeTrue();
        Program.Verbs[Verb].WritesWithoutDryRun.ShouldBeTrue();
        Program.Verbs[Verb].AllowedOptions.ShouldBeEmpty();
    }

    [Fact]
    public async Task ItDropsAMigratedDatabaseAndCreatesItEmptyAtLevelOneSeventy()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            (await HasTablesAsync(database)).ShouldBeTrue("The made-up rehearsal database starts with the full schema.");

            var run = await ToolHarness.RunWithSeamsAsync(SeamsFor(database), Verb);

            run.ExitCode.ShouldBe(Program.Succeeded);
            run.Output.Trim().ShouldBe(Ready);
            run.Error.ShouldBeEmpty();
            (await ExistsAsync(database)).ShouldBeTrue();
            (await HasTablesAsync(database)).ShouldBeFalse();
            (await LevelAsync(database)).ShouldBe(170);
        }
    }

    [Fact]
    public async Task ItWorksTwiceInARowAndWhenTheDatabaseIsMissing()
    {
        var database = await CspsDatabase.CreateEmptyAsync(170);
        await using (database)
        {
            var seams = SeamsFor(database);

            (await ToolHarness.RunWithSeamsAsync(seams, Verb)).ExitCode.ShouldBe(Program.Succeeded);
            (await ToolHarness.RunWithSeamsAsync(seams, Verb)).ExitCode.ShouldBe(Program.Succeeded);

            await DropAsync(database);
            (await ExistsAsync(database)).ShouldBeFalse();
            var again = await ToolHarness.RunWithSeamsAsync(seams, Verb);

            again.ExitCode.ShouldBe(Program.Succeeded);
            (await ExistsAsync(database)).ShouldBeTrue();
            (await HasTablesAsync(database)).ShouldBeFalse();
        }
    }

    [Theory]
    [InlineData("CSPS_Dev")]
    [InlineData("CSPS_E2E")]
    [InlineData("CSPS_Legacy_Restore")]
    [InlineData("BetsLLC_Example")]
    [InlineData("csps_dev")]
    public async Task ADeniedNameIsRefusedAndNothingIsDropped(string name)
    {
        var seams = UnreachableSeams(name);

        var run = await ToolHarness.RunWithSeamsAsync(seams, Verb);

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(TargetGuard.NotRehearsal);
        run.Output.ShouldBeEmpty();
    }

    [Fact]
    public void TheUnreachableServerIsAReservedTcpAddressWithAShortTimeout()
    {
        UnreachableServer.ShouldStartWith("tcp:");
        UnreachableServer.Split(':', ',')[1].ShouldEndWith(".example");
        var connection = new SqlConnectionStringBuilder(UnreachableConnection("CSPS_Rehearsal"));
        connection.DataSource.ShouldBe(UnreachableServer);
        connection.ConnectTimeout.ShouldBe(1);
        UnreachableSeams("CSPS_Rehearsal").LocalDataSource.ShouldBe(UnreachableServer);
    }

    [Fact]
    public async Task TheUnreachableServerCannotBeOpened()
    {
        var connection = new SqlConnection(UnreachableConnection(TestDatabaseName.NewName()));
        await using (connection.ConfigureAwait(false))
        {
            await Should.ThrowAsync<SqlException>(() => connection.OpenAsync(TestContext.Current.CancellationToken));
        }
    }

    [Theory]
    [InlineData("CSPS_Dev")]
    [InlineData("CSPS_E2E")]
    [InlineData("CSPS_Legacy_Restore")]
    [InlineData("BetsLLC_Example")]
    [InlineData("csps_dev")]
    public async Task ADeniedAllowedNameKeepsAThrowawayDatabase(string deniedName)
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var seams = SeamsFor(database) with { AllowedLocalTarget = deniedName };

            var run = await ToolHarness.RunWithSeamsAsync(seams, Verb);

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(TargetGuard.NotRehearsal);
            run.Output.ShouldBeEmpty();
            (await HasTablesAsync(database)).ShouldBeTrue("A refused reset drops nothing.");
        }
    }

    [Fact]
    public async Task ANameThatIsNotTheAllowedOneIsRefusedAndTheDatabaseIsKept()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var seams = SeamsFor(database) with { AllowedLocalTarget = TestDatabaseName.NewName() };

            var run = await ToolHarness.RunWithSeamsAsync(seams, Verb);

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(TargetGuard.NotRehearsal);
            (await HasTablesAsync(database)).ShouldBeTrue("A refused reset drops nothing.");
        }
    }

    [Fact]
    public async Task ANameThatDiffersFromTheAllowedOneOnlyInLetterCaseStillResetsAThrowawayDatabase()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var seams = SeamsFor(database) with { AllowedLocalTarget = database.DatabaseName.ToUpperInvariant() };

            var run = await ToolHarness.RunWithSeamsAsync(seams, Verb);

            run.ExitCode.ShouldBe(Program.Succeeded);
            (await HasTablesAsync(database)).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task AnotherServerIsRefusedBeforeAnyConnection()
    {
        const string Allowed = "CSPS_Rehearsal";
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = "db.example.test",
            InitialCatalog = Allowed,
            IntegratedSecurity = true,
            ConnectTimeout = 1,
        }.ConnectionString;
        var reads = 0;

        await ShouldBeRefusedAsync(() => RehearsalDatabase.ResetAsync(connection, Allowed, UnreachableServer, CountLevelReads(() => reads++), TestContext.Current.CancellationToken));

        reads.ShouldBe(0);
    }

    [Fact]
    public async Task AnotherNameIsRefusedBeforeAnyConnection()
    {
        var name = TestDatabaseName.NewName();
        var reads = 0;

        await ShouldBeRefusedAsync(() => RehearsalDatabase.ResetAsync(UnreachableConnection(name), "CSPS_Rehearsal", UnreachableServer, CountLevelReads(() => reads++), TestContext.Current.CancellationToken));

        reads.ShouldBe(0);
    }

    [Theory]
    [InlineData("CSPS_Dev")]
    [InlineData("CSPS_Legacy_Restore")]
    [InlineData("BetsLLC_Example")]
    public async Task ADeniedAllowedNameIsRefusedBeforeAnyConnection(string denied)
    {
        var reads = 0;

        await ShouldBeRefusedAsync(() => RehearsalDatabase.ResetAsync(UnreachableConnection(denied), denied, UnreachableServer, CountLevelReads(() => reads++), TestContext.Current.CancellationToken));

        reads.ShouldBe(0);
    }

    [Theory]
    [InlineData("AttachDBFilename", "example-database.mdf")]
    [InlineData("Failover Partner", "partner.invalid.example")]
    public async Task AnAttachedFileOrAFailoverPartnerIsRefusedBeforeAnyConnection(string key, string value)
    {
        var name = TestDatabaseName.NewName();
        var builder = new SqlConnectionStringBuilder(UnreachableConnection(name)) { [key] = value };
        var reads = 0;

        await ShouldBeRefusedAsync(() => RehearsalDatabase.ResetAsync(builder.ConnectionString, name, UnreachableServer, CountLevelReads(() => reads++), TestContext.Current.CancellationToken));

        reads.ShouldBe(0);
    }

    [Fact]
    public async Task TheRefusalHoldsNoConnectionText()
    {
        var name = TestDatabaseName.NewName();

        var error = await ShouldBeRefusedAsync(() => RehearsalDatabase.ResetAsync(UnreachableConnection(name), "CSPS_Rehearsal", UnreachableServer, CountLevelReads(static () => { }), TestContext.Current.CancellationToken));

        error.Message.ShouldNotContain(name);
        error.Message.ShouldNotContain(UnreachableServer);
    }

    [Fact]
    public async Task TheDataSourceIsComparedIgnoringLetterCase()
    {
        var name = TestDatabaseName.NewName();

        var error = await Should.ThrowAsync<Exception>(() => RehearsalDatabase.ResetAsync(UnreachableConnection(name), name, UnreachableServer.ToUpperInvariant(), CountLevelReads(static () => { }), TestContext.Current.CancellationToken));

        error.Message.ShouldNotBe(Refusal, "The checks passed, so the failure is the connection's.");
        HoldsASqlException(error).ShouldBeTrue("The reset got as far as opening the connection.");
    }

    [Fact]
    public void TheDefaultTargetOfTheOwnerPcIsTheRehearsalDatabaseOnly()
    {
        var seams = MigrationSeams.ForOwnerPc();
        var name = new SqlConnectionStringBuilder(seams.LocalTargetConnection).InitialCatalog;

        name.ShouldBe("CSPS_Rehearsal");
        TargetGuard.Resolve(TargetChoice.Local, seams, realImport: true).Connection.ShouldBe(seams.LocalTargetConnection);
    }

    [Theory]
    [InlineData("--live")]
    [InlineData("--dry-run")]
    [InlineData("--stop-after-orders")]
    public async Task AnyOptionIsAUsageErrorAndNothingIsDropped(string option)
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var run = await ToolHarness.RunWithSeamsAsync(SeamsFor(database), Verb, option);

            run.ExitCode.ShouldBe(Program.UsageError);
            (await HasTablesAsync(database)).ShouldBeTrue();
        }
    }

    [Fact]
    public async Task ALevelOtherThanOneSeventyEndsWithExitOneAndTheLevelSentence()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var seams = SeamsFor(database);
            var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
            {
                [Verb] = new([], (_, run, output, error, _, token) => Program.RehearsalResetAsync(run, static (_, _) => Task.FromResult<int?>(160), output, error, token), WritesWithoutDryRun: true),
            };
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync([Verb], verbs, seams, output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Failed);
            error.ToString().Trim().ShouldBe(WrongLevel);
            output.ToString().ShouldNotContain(Ready);
        }
    }

    [Fact]
    public async Task ALevelThatCannotBeReadEndsWithExitOneAndTheLevelSentence()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
            {
                [Verb] = new([], (_, run, output, error, _, token) => Program.RehearsalResetAsync(run, static (_, _) => Task.FromResult<int?>(null), output, error, token), WritesWithoutDryRun: true),
            };
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync([Verb], verbs, SeamsFor(database), output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Failed);
            error.ToString().Trim().ShouldBe(WrongLevel);
        }
    }

    [Fact]
    public async Task AFailureEndsWithExitOneAndAFixedSentenceThatHoldsNoDetail()
    {
        const string Secret = "SENTINEL-SECRET-4K at Server=example.invalid";
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
            {
                [Verb] = new([], (_, run, output, error, _, token) => Program.RehearsalResetAsync(run, static (_, _) => throw new InvalidOperationException(Secret), output, error, token), WritesWithoutDryRun: true),
            };
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync([Verb], verbs, SeamsFor(database), output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Failed);
            error.ToString().ShouldStartWith("The rehearsal database could not be reset.");
            error.ToString().ShouldNotContain(Secret);
            output.ToString().ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ACancelDuringTheResetPrintsTheResetSentenceOnly()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            using var cancel = new CancellationTokenSource();
            var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
            {
                [Verb] = new([], (_, run, output, error, _, token) => Program.RehearsalResetAsync(run, (_, _) => CancelThenThrow(cancel), output, error, token), WritesWithoutDryRun: true),
            };
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync([Verb], verbs, SeamsFor(database), output, error, cancel.Token);

            exit.ShouldBe(Program.Failed);
            error.ToString().Trim().ShouldBe(ResetStopped);
            output.ToString().ShouldBeEmpty();
            error.ToString().ShouldNotContain("The run was cancelled");
            error.ToString().ShouldNotContain("Last legacy record reached");
        }
    }

    // A failed connection can surface as a wrapped InvalidOperationException, so a refusal is told apart by its fixed message.
    private static async Task<InvalidOperationException> ShouldBeRefusedAsync(Func<Task> reset)
    {
        var error = await Should.ThrowAsync<InvalidOperationException>(reset);
        error.Message.ShouldBe(Refusal);
        return error;
    }

    private static bool HoldsASqlException(Exception? error)
    {
        for (; error is not null; error = error.InnerException)
        {
            if (error is SqlException)
            {
                return true;
            }
        }

        return false;
    }

    private static Task<int?> CancelThenThrow(CancellationTokenSource cancel)
    {
        cancel.Cancel();
        throw new OperationCanceledException(cancel.Token);
    }

    private static Func<string, CancellationToken, Task<int?>> CountLevelReads(Action onRead) =>
        (_, _) =>
        {
            onRead();
            return Task.FromResult<int?>(RehearsalDatabase.RequiredLevel);
        };

    // Seams that treat a throwaway database as the allowed target, on whatever server the test backend uses.
    private static MigrationSeams SeamsFor(CspsDatabase database) =>
        SeamsAt(database.ConnectionString) with { AllowedLocalTarget = database.DatabaseName };

    // Seams whose target and local data source are the unreachable server, so a broken deny list fails to connect.
    private static MigrationSeams UnreachableSeams(string name) =>
        SeamsAt(UnreachableConnection(name)) with { AllowedLocalTarget = name };

    private static string UnreachableConnection(string name) =>
        new SqlConnectionStringBuilder
        {
            DataSource = UnreachableServer,
            InitialCatalog = name,
            IntegratedSecurity = true,
            ConnectTimeout = 1,
        }.ConnectionString;

    private static MigrationSeams SeamsAt(string target)
    {
        return new MigrationSeams(
            $"Data Source={UnreachableServer};Initial Catalog=dummy-source",
            target,
            TimeProvider.System,
            new RunFiles("dummy.bak", "dummy-receipt.md", "0000000000000000", "dummy-dry-run.txt"))
        {
            LocalDataSource = new SqlConnectionStringBuilder(target).DataSource,
        };
    }

    private static CspsDbContext Open(CspsDatabase database) => database.CreateContext();

    private static async Task<bool> ExistsAsync(CspsDatabase database)
    {
        var context = Open(database);
        await using (context.ConfigureAwait(false))
        {
            SqlConnection.ClearAllPools();
            return await context.GetService<IRelationalDatabaseCreator>().ExistsAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task<bool> HasTablesAsync(CspsDatabase database)
    {
        var context = Open(database);
        await using (context.ConfigureAwait(false))
        {
            SqlConnection.ClearAllPools();
            return await context.GetService<IRelationalDatabaseCreator>().HasTablesAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task DropAsync(CspsDatabase database)
    {
        TestDatabaseName.IsDisposable(database.DatabaseName).ShouldBeTrue();
        var context = Open(database);
        await using (context.ConfigureAwait(false))
        {
            SqlConnection.ClearAllPools();
            await context.Database.EnsureDeletedAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task<int> LevelAsync(CspsDatabase database)
    {
        var builder = new SqlConnectionStringBuilder(database.ConnectionString);
        var catalog = DiscoveryDbContext.Open(database.ConnectionString);
        await using (catalog.ConfigureAwait(false))
        {
            SqlConnection.ClearAllPools();
            return await catalog.CatalogDatabases
                .Where(row => row.Name == builder.InitialCatalog)
                .Select(static row => (int)row.CompatibilityLevel)
                .SingleAsync(TestContext.Current.CancellationToken);
        }
    }
}
