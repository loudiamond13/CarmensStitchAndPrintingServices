using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.Testing;

namespace Csps.LegacyMigration.Tests;

public sealed class ProgramTests
{
    // A usage error is answered before any database is opened, and the verbs of these tests open none.
    private static readonly MigrationSeams DummySeams = new(
        @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=dummy-source",
        @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_Rehearsal",
        TimeProvider.System,
        new Csps.LegacyMigration.Guards.RunFiles("dummy.bak", "dummy-receipt.md", "0000000000000000", "dummy-dry-run.txt"));

    [Theory]
    [InlineData]
    [InlineData("unknown")]
    [InlineData("Import")]
    [InlineData("--bogus")]
    [InlineData("--bogus", "x")]
    public async Task NoVerbAnUnknownVerbOrAnOptionWithNoVerbIsAUsageError(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(args, DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldStartWith("Usage:");
        output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task AConnectionStringOnTheCommandLineIsRefusedAndNeverPrinted()
    {
        const string Secret = "Server=example.invalid;Password=not-a-real-password";
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["--source", Secret], DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldNotContain(Secret);
        error.ToString().ShouldNotContain("Server=");
        output.ToString().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("import", "--bogus")]
    [InlineData("dry-run", "--bogus")]
    [InlineData("import", "--dry-run", "--bogus")]
    [InlineData("import", "--dry-run", "--dry-run")]
    [InlineData("--dry-run", "--bogus")]
    [InlineData("import", "--source", "Server=example.invalid;Password=not-a-real-password")]
    [InlineData("dry-run", "--source", "Server=example.invalid;Password=not-a-real-password")]
    [InlineData("import", "--target", "Server=example.invalid;Password=not-a-real-password")]
    public async Task AnUnknownOptionOnAKnownVerbIsAUsageErrorBeforeAnyDatabaseIsOpened(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(args, DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldStartWith("Usage:");
        error.ToString().ShouldNotContain("Server=");
        error.ToString().ShouldNotContain("not-a-real-password");
        output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task TheUsageLineListsTheVerbsAndTheRunbookWarning()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        await Program.RunAsync([], DummySeams, output, error, TestContext.Current.CancellationToken);

        error.ToString().ShouldContain("<dry-run|import|reconcile|rehearsal-admins|rehearsal-reset> [--dry-run]");
        error.ToString().ShouldContain("Never run the import against a database staff have started using.");
    }

    [Fact]
    public async Task AnExceptionEndsTheRunWithExitOneAndAFixedMessageThatHoldsNoDetail()
    {
        const string Secret = "SENTINEL-SECRET-7Q at Server=example.invalid;Database=CSPS_Rehearsal";
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["boom"] = new([], static (_, _, _, _, _, _) => throw new InvalidOperationException(Secret), WritesWithoutDryRun: false),
            ["wrapped"] = new([], static (_, _, _, _, _, _) => throw new AggregateException(new FormatException(Secret)), WritesWithoutDryRun: false),
        };

        foreach (var verb in verbs.Keys)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync([verb], verbs, DummySeams, output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Failed);
            output.ToString().ShouldBeEmpty();
            error.ToString().ShouldNotContain("SENTINEL");
            error.ToString().ShouldNotContain("Server=");
            error.ToString().ShouldNotContain("CSPS_");
            error.ToString().ShouldNotContain("Exception");
            error.ToString().ShouldNotContain("   at ");
            error.ToString().ShouldContain("unexpected error");
        }
    }

    [Fact]
    public async Task ACancelledTokenEndsTheRunWithExitOneAndTheCancelledMessage()
    {
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["wait"] = new([], static (_, _, _, _, _, token) => Task.FromCanceled<int>(token), WritesWithoutDryRun: false),
        };
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["wait"], verbs, DummySeams, output, error, cancel.Token);

        exit.ShouldBe(Program.Failed);
        error.ToString().ShouldContain("cancelled");
        error.ToString().ShouldContain("Nothing partial was written");
    }

    [Fact]
    public async Task ARunThatCannotReachItsDatabasesFailsWithoutNamingThem()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            const string MissingName = "CSPS_Test_00000000-0000-0000-0000-000000000000";
            var missing = harness.Seams with
            {
                LocalTargetConnection = harness.Seams.LocalTargetConnection.Replace(harness.TargetDatabaseName, MissingName, StringComparison.Ordinal),
                AllowedLocalTarget = MissingName,
            };

            var run = await harness.RunDirectAsync(() => missing, ["import"], TestContext.Current.CancellationToken);

            run.ExitCode.ShouldBe(Program.Failed);
            run.Output.ShouldBeEmpty();
            run.Error.ShouldNotContain("CSPS_Test_");
            run.Error.ShouldNotContain(harness.RestoreDatabaseName);
            run.Error.ShouldNotContain("MSSQLLocalDB");
        }
    }

    [Fact]
    public void TheOwnerPcDefaultsPointAtTheRestoreAndTheRehearsalDatabaseOnLocalDb()
    {
        var seams = MigrationSeams.ForOwnerPc();

        var source = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(seams.SourceConnection);
        var target = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(seams.LocalTargetConnection);

        source.InitialCatalog.ShouldBe("CSPS_Legacy_Restore");
        target.InitialCatalog.ShouldBe("CSPS_Rehearsal");
        source.DataSource.ShouldBe(@"(localdb)\MSSQLLocalDB");
        target.DataSource.ShouldBe(@"(localdb)\MSSQLLocalDB");
        seams.Time.ShouldBeSameAs(TimeProvider.System);
        seams.ConfirmedPeople.ShouldBeSameAs(ConfirmedPeople.OwnerConfirmed);
    }

    [Fact]
    public void TheOwnerConfirmedPeopleAreNotOneOfTheHarnessSets()
    {
        ConfirmedPeople.OwnerConfirmed.ShouldNotBeSameAs(ToolHarness.FakeConfirmedPeople);
        ConfirmedPeople.OwnerConfirmed.Pairs.Count.ShouldBe(5);
        ToolHarness.FakeConfirmedPeople.Pairs.Count.ShouldBe(3);
    }

    [Fact]
    public async Task TheHarnessDrivesTheToolOverAFakeRestoreAndAMigratedTarget()
    {
        string restoreConnection;
        string targetConnection;
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            TestDatabaseName.IsDisposable(harness.RestoreDatabaseName).ShouldBeTrue();
            TestDatabaseName.IsDisposable(harness.TargetDatabaseName).ShouldBeTrue();
            harness.RestoreDatabaseName.ShouldNotBe(harness.TargetDatabaseName);
            restoreConnection = harness.Seams.SourceConnection;
            targetConnection = harness.Seams.LocalTargetConnection;
            (await ToolHarness.CanConnectAsync(restoreConnection)).ShouldBeTrue();
            (await ToolHarness.CanConnectAsync(targetConnection)).ShouldBeTrue();

            var run = await harness.RunAsync();

            run.ExitCode.ShouldBe(Program.UsageError);
            run.Error.ShouldStartWith("Usage:");
            run.Output.ShouldBeEmpty();
        }

        (await ToolHarness.CanConnectAsync(restoreConnection)).ShouldBeFalse();
        (await ToolHarness.CanConnectAsync(targetConnection)).ShouldBeFalse();
    }

    [Fact]
    public void TheFirstCtrlCKeepsTheProcessAliveAndTheSecondLetsItEnd()
    {
        using var cancel = new CancellationTokenSource();

        Program.KeepRunning(cancel).ShouldBeTrue();
        cancel.IsCancellationRequested.ShouldBeTrue();
        Program.KeepRunning(cancel).ShouldBeFalse();
        Program.KeepRunning(cancel).ShouldBeFalse();
    }

    [Fact]
    public async Task AnyExceptionAfterACancelRequestIsReportedAsACancel()
    {
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["wrapped"] = new([], static (_, _, _, _, _, _) => throw new InvalidOperationException("SENTINEL-SECRET-7Q"), WritesWithoutDryRun: false),
        };
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["wrapped"], verbs, DummySeams, output, error, cancel.Token);

        exit.ShouldBe(Program.Failed);
        error.ToString().ShouldContain("cancelled");
        error.ToString().ShouldNotContain("SENTINEL");
        error.ToString().ShouldNotContain("unexpected error");
    }

    [Theory]
    [InlineData("dry-run")]
    [InlineData("import", "--dry-run")]
    [InlineData("import")]
    public async Task AFailedDryRunOrAFailureBeforeAnythingWasSavedSaysToRunTheDryRunAgain(params string[] args)
    {
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["dry-run"] = new([Program.DryRunOption], static (_, _, _, _, _, _) => throw new InvalidOperationException("SENTINEL-SECRET-7Q"), WritesWithoutDryRun: false),
            ["import"] = new([Program.DryRunOption], static (_, _, _, _, progress, _) =>
            {
                progress.Enter(RunStep.CheckingRows);
                throw new InvalidOperationException("SENTINEL-SECRET-7Q");
            }, WritesWithoutDryRun: false),
        };
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(args, verbs, DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.Failed);
        error.ToString().ShouldContain("Fix the problem named by the step and run the dry run again.");
        error.ToString().ShouldNotContain("Run the import again to finish");
        error.ToString().ShouldNotContain("SENTINEL");
    }

    [Fact]
    public async Task AFailedImportThatReachedTheSavingStepStillSaysToRunTheImportAgain()
    {
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["import"] = new([Program.DryRunOption], static (_, _, _, _, progress, _) =>
            {
                progress.Enter(RunStep.SavingCompanyExpenses);
                throw new InvalidOperationException("SENTINEL-SECRET-7Q");
            }, WritesWithoutDryRun: false),
        };
        using var output = new StringWriter();
        using var error = new StringWriter();

        await Program.RunAsync(["import"], verbs, DummySeams, output, error, TestContext.Current.CancellationToken);

        error.ToString().ShouldContain("Run the import again to finish");
        error.ToString().ShouldNotContain("run the dry run again.");
    }

    [Fact]
    public void EveryVerbSaysWhetherItWritesWithoutADryRun()
    {
        Program.Verbs.Keys.Order(StringComparer.Ordinal).ShouldBe(["dry-run", "import", "reconcile", "rehearsal-admins", "rehearsal-reset"]);

        Program.Verbs["dry-run"].WritesWithoutDryRun.ShouldBeFalse();
        Program.Verbs["import"].WritesWithoutDryRun.ShouldBeTrue();
        Program.Verbs["reconcile"].WritesWithoutDryRun.ShouldBeFalse();
        Program.Verbs["rehearsal-admins"].WritesWithoutDryRun.ShouldBeTrue();
        Program.Verbs["rehearsal-reset"].WritesWithoutDryRun.ShouldBeTrue();
    }

    [Fact]
    public async Task AReconcileThatCannotReadItsDatabasesGivesReconcileAdviceAndNamesItsStep()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            const string MissingName = "CSPS_Test_00000000-0000-0000-0000-000000000000";
            var missing = harness.Seams with { SourceConnection = harness.Seams.SourceConnection.Replace(harness.RestoreDatabaseName, MissingName, StringComparison.Ordinal) };

            var run = await ToolHarness.RunWithSeamsAsync(missing, "reconcile");

            run.ExitCode.ShouldBe(Program.Failed);
            run.Error.ShouldContain("The reconcile failed with an unexpected error. No details are printed. Check that both databases can be reached and run it again.");
            run.Error.ShouldContain("The run was in the step \"reconciling the two databases\".");
            run.Error.ShouldNotContain("dry run");
            run.Error.ShouldNotContain("Run the import again");
            run.Error.ShouldNotContain("CSPS_Test_");
            run.Output.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ACancelledReconcileNamesItsStep()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            using var cancel = new CancellationTokenSource();
            await cancel.CancelAsync();
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync(["reconcile"], harness.Seams, output, error, cancel.Token);

            exit.ShouldBe(Program.Failed);
            error.ToString().ShouldContain("cancelled");
            error.ToString().ShouldContain("The run was in the step \"reconciling the two databases\".");
        }
    }

    [Fact]
    public async Task AFailedOrCancelledRunPrintsItsStepTheLastLegacyIdAndTheSavedCounts()
    {
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["boom"] = new([], static (_, _, _, _, progress, _) =>
            {
                progress.Enter(RunStep.SavingOrders);
                progress.Reach("Orders", 12);
                progress.OrdersWereSaved(5);
                throw new InvalidOperationException("SENTINEL-SECRET-7Q");
            }, WritesWithoutDryRun: false),
        };
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["boom"], verbs, DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.Failed);
        error.ToString().ShouldContain("unexpected error");
        error.ToString().ShouldContain("Run the import again to finish");
        error.ToString().ShouldNotContain("Run the dry run again");
        error.ToString().ShouldContain("The run was in the step \"saving orders\". Last legacy record reached: Orders 12. Saved so far: 5 orders, 0 company expenses, 0 money transfers.");
        error.ToString().ShouldNotContain("SENTINEL");
    }
}
