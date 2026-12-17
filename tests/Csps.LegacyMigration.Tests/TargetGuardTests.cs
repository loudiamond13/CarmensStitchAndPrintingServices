using Csps.Domain.Orders;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-21: on this PC the tool writes only to the one allowed database, and a deny list wins over the seams, for every verb and before any
/// connection opens. The reconcile verb writes both reports. Throwaway databases and a made-up host name only.
/// </summary>
public sealed class TargetGuardTests
{
    private const string MadeUpHost = "sql0000.example.invalid";

    [Theory]
    [InlineData("dry-run")]
    [InlineData("import")]
    [InlineData("reconcile")]
    public async Task AVerbOnADatabaseThatIsNotTheAllowedOneIsRefusedAndWritesNothing(string verb)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var seams = harness.Seams with { AllowedLocalTarget = MigrationSeams.RehearsalDatabaseName };

            var run = await ToolHarness.RunWithSeamsAsync(seams, verb);

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(TargetGuard.NotRehearsal);
            run.Output.ShouldBeEmpty();
            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
            File.Exists(harness.SummaryPath).ShouldBeFalse();
            Directory.Exists(harness.PrivateReportFolder).ShouldBeFalse();
            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Theory]
    [InlineData("dry-run", "CSPS_Dev")]
    [InlineData("import", "CSPS_Dev")]
    [InlineData("reconcile", "CSPS_Dev")]
    [InlineData("dry-run", "CSPS_E2E")]
    [InlineData("import", "CSPS_E2E")]
    [InlineData("reconcile", "CSPS_E2E")]
    [InlineData("dry-run", "CSPS_Legacy_Restore")]
    [InlineData("import", "CSPS_Legacy_Restore")]
    [InlineData("reconcile", "CSPS_Legacy_Restore")]
    [InlineData("dry-run", "BetsLLC_Example")]
    [InlineData("import", "betsllc_example")]
    [InlineData("reconcile", "BETSLLC_Test_0123")]
    [InlineData("import", "csps_dev")]
    public async Task ADeniedDatabaseIsRefusedEvenWhenTheSeamNamesItAndBeforeAnyConnectionOpens(string verb, string database)
    {
        var seams = MadeUpHostSeams(database) with { AllowedLocalTarget = database };

        var run = await ToolHarness.RunWithSeamsAsync(seams, verb);

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(TargetGuard.NotRehearsal);
        run.Output.ShouldBeEmpty();
    }

    [Fact]
    public void TheOwnerPcDefaultsAllowOnlyTheRehearsalDatabase()
    {
        var seams = MigrationSeams.ForOwnerPc();

        MigrationSeams.RehearsalDatabaseName.ShouldBe("CSPS_Rehearsal");
        seams.AllowedLocalTarget.ShouldBe("CSPS_Rehearsal");
        seams.LocalDataSource.ShouldBe(@"(localdb)\MSSQLLocalDB");
        TargetGuard.Resolve(TargetChoice.Local, seams, realImport: true).Connection.ShouldBe(seams.LocalTargetConnection);
        Path.GetFileName(seams.SummaryPath).ShouldBe("16-RECONCILIATION-SUMMARY.md");
        Path.GetFullPath(seams.PrivateReportFolder).Replace('\\', '/').ShouldEndWith("/_local/legacy-migration");
    }

    [Theory]
    [InlineData("CSPS_Dev", true)]
    [InlineData("csps_e2e", true)]
    [InlineData("CSPS_Legacy_Restore", true)]
    [InlineData("BetsLLC_Anything", true)]
    [InlineData("BETSLLC_", true)]
    [InlineData("CSPS_Rehearsal", false)]
    [InlineData("CSPS_Test_0123", false)]
    [InlineData("db_made_up", false)]
    public void TheDenyListNamesTheDevelopmentTheEndToEndTheRestoreAndEveryBetsDatabase(string name, bool denied) =>
        TargetGuard.IsDenied(name).ShouldBe(denied);

    [Fact]
    public void ATargetOnAnotherServerWithoutLiveIsRefusedAndAnUnreadableStringIsRefused()
    {
        var remote = MadeUpHostSeams("db_made_up") with { AllowedLocalTarget = "db_made_up", LocalDataSource = @"(localdb)\MSSQLLocalDB" };
        var garbled = remote with { LocalTargetConnection = "this is not a connection string" };

        TargetGuard.Resolve(TargetChoice.Local, remote, realImport: false).Refusal.ShouldBe(TargetGuard.NeedsLive);
        TargetGuard.Resolve(TargetChoice.Local, garbled, realImport: false).Refusal.ShouldBe(TargetGuard.Unreadable);
    }

    [Fact]
    public void TheSeamsAndTheResolutionPrintOnlyTheirTypeName()
    {
        const string Secret = "not-a-real-password";
        var seams = MadeUpHostSeams("db_made_up") with { LocalTargetConnection = $"Data Source={MadeUpHost};Initial Catalog=db_made_up;User Id=made_up_user;Password={Secret}" };

        seams.ToString().ShouldNotContain(Secret);
        seams.ToString().ShouldNotContain(MadeUpHost);
        new TargetResolution { Connection = seams.LocalTargetConnection }.ToString().ShouldNotContain(Secret);
    }

    [Fact]
    public async Task ReconcileAfterAnImportPassesAndWritesBothReportsToTheHarnessPaths()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.ReconcileAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error + run.Output);
            run.Output.ShouldContain("Reconciliation: passed. Every difference is explained.");
            run.Output.ShouldContain("Written: the private report.");
            run.Output.ShouldContain("Written: the committed summary.");
            run.Error.ShouldBeEmpty();
            File.Exists(harness.SummaryPath).ShouldBeTrue();
            Directory.EnumerateFiles(harness.PrivateReportFolder, "reconciliation-*.md").Count().ShouldBe(1);
            run.Output.ShouldNotContain(harness.RestoreDatabaseName);
            run.Output.ShouldNotContain(harness.TargetDatabaseName);
            run.Output.ShouldNotContain("SENTINEL");
        }
    }

    [Fact]
    public async Task ReconcileWithAnUnexplainedDifferenceExitsTwoAndSaysSo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var moved = await context.Set<OrderPayment>().Where(payment => payment.Amount == 100m)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(payment => payment.Amount, 7777.77m), TestContext.Current.CancellationToken);
                moved.ShouldBe(1);
            }

            var run = await harness.ReconcileAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            run.Output.ShouldContain("Cutover is blocked.");
            run.Output.ShouldNotContain("7777");
        }
    }

    [Fact]
    public async Task ARefusedReportIsPrintedWithItsKindAndNoValueWhateverTheExitCode()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var outside = Path.Combine(Path.GetTempPath(), "csps-outside-" + Guid.NewGuid().ToString("N"));
            var seams = harness.Seams with { PrivateReportFolder = outside };

            var run = await ToolHarness.RunWithSeamsAsync(seams, "reconcile");

            run.ExitCode.ShouldNotBe(Program.Succeeded);
            run.Error.ShouldContain("Not written: the private report, because its folder is not inside the private _local folder.");
            run.Error.ShouldNotContain(outside);
            Directory.Exists(outside).ShouldBeFalse();
        }
    }

    private static MigrationSeams MadeUpHostSeams(string database) =>
        new(
            "Data Source=" + MadeUpHost + ";Initial Catalog=" + SourceName + ";Connect Timeout=1",
            "Data Source=" + MadeUpHost + ";Initial Catalog=" + database + ";Connect Timeout=1",
            TimeProvider.System,
            new RunFiles("made-up.bak", "made-up-receipt.md", "0000000000000000", "made-up-dry-run.txt"))
        {
            LocalDataSource = MadeUpHost,
        };

    private static string SourceName => "CSPS_Test_made_up_source";
}
