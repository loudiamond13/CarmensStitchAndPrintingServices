using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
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
        var seams = MadeUpSeams(name) with { AllowedLocalTarget = name };

        var run = await ToolHarness.RunWithSeamsAsync(seams, Verb);

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(TargetGuard.NotRehearsal);
        run.Output.ShouldBeEmpty();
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

    // Seams that treat a throwaway database as the allowed target, on whatever server the test backend uses.
    private static MigrationSeams SeamsFor(CspsDatabase database) =>
        MadeUpSeams(database.DatabaseName, database.ConnectionString) with { AllowedLocalTarget = database.DatabaseName };

    private static MigrationSeams MadeUpSeams(string name, string? connection = null)
    {
        var target = connection ?? new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = name,
            IntegratedSecurity = true,
        }.ConnectionString;
        return new MigrationSeams(
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=dummy-source",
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
