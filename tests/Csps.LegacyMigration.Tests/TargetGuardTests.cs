using System.Globalization;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Reconciliation;
using Csps.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-21: on this PC the tool writes only to the one allowed database, and a deny list wins over the seams, for every verb and before any
/// connection opens. The reconcile verb writes both reports. Throwaway databases and a made-up host name only.
/// </summary>
public sealed class TargetGuardTests
{
    private const string MadeUpHost = "sql0000.example.invalid";
    private const string LiveDatabase = "db_made_up_cspsdb";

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
        Path.GetFullPath(seams.SummaryPath).Replace('\\', '/').ShouldEndWith("/.planning/phases/17-legacy-data-cutover/17-REHEARSAL-RECONCILIATION.md");
        Path.GetFullPath(seams.LiveSummaryPath).Replace('\\', '/').ShouldEndWith("/.planning/phases/17-legacy-data-cutover/17-RECONCILIATION-SUMMARY.md");
        seams.Database.ShouldBe(ReconcileDatabase.Rehearsal);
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
            (await File.ReadAllTextAsync(harness.SummaryPath, TestContext.Current.CancellationToken)).Split('\n').ShouldContain("Database: rehearsal");
            Directory.EnumerateFiles(harness.PrivateReportFolder, "reconciliation-*.md").Count().ShouldBe(1);
            run.Output.ShouldNotContain(harness.RestoreDatabaseName);
            run.Output.ShouldNotContain(harness.TargetDatabaseName);
            run.Output.ShouldNotContain("SENTINEL");
        }
    }

    [Fact]
    public async Task ALiveReconcileWritesTheLiveSummaryAndNoRehearsalOne()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            // A database on this PC that the guard is told is on another server, so the live route runs without leaving the PC.
            var target = new SqlConnectionStringBuilder(harness.Target.ConnectionString) { Encrypt = SqlConnectionEncryptOption.Mandatory, TrustServerCertificate = true }.ConnectionString;
            var seams = harness.Seams with { LocalDataSource = "not-this-pc", PromptForConnection = () => target };

            var run = await ToolHarness.RunWithSeamsAsync(seams, "reconcile", "--live");

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error + run.Output);
            File.Exists(harness.SummaryPath).ShouldBeFalse();
            (await File.ReadAllTextAsync(harness.LiveSummaryPath, TestContext.Current.CancellationToken)).Split('\n').ShouldContain("Database: live");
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

    [Fact]
    public async Task AnUnexplainedDifferenceWithARefusedReportExitsTwoAndStillPrintsTheRefusal()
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

            var seams = harness.Seams with { PrivateReportFolder = Path.Combine(Path.GetTempPath(), "csps-outside-" + Guid.NewGuid().ToString("N")) };

            var run = await ToolHarness.RunWithSeamsAsync(seams, "reconcile");

            run.ExitCode.ShouldBe(Program.Refused);
            run.Output.ShouldContain("Cutover is blocked.");
            run.Error.ShouldContain("Not written: the private report, because its folder is not inside the private _local folder.");
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyHiddenPromptStopsTheRunWithExitTwo(string? typed)
    {
        var run = await ToolHarness.RunWithSeamsAsync(LiveSeams(typed), "import", "--live");

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(TargetGuard.NoneEntered);
        run.Output.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Encrypt=False")]
    [InlineData("Encrypt=Optional")]
    [InlineData("Encrypt=No")]
    public void ARemoteStringThatIsNotEncryptedIsRefused(string encrypt)
    {
        var resolution = TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString(encrypt)), realImport: false);

        resolution.Refusal.ShouldBe(TargetGuard.NotEncrypted);
        resolution.Connection.ShouldBeNull();
        TargetGuard.NotEncrypted.ShouldBe("Refusing: the live connection must be encrypted (Encrypt=True or Strict).");
    }

    [Theory]
    [InlineData("Encrypt=True")]
    [InlineData("Encrypt=Mandatory")]
    [InlineData("Encrypt=Strict")]
    [InlineData("")]
    public void AMandatoryOrStrictOrUnsetEncryptionPassesTheCheck(string encrypt)
    {
        var resolution = TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString(encrypt)), realImport: false);

        resolution.Refusal.ShouldBeNull();
        resolution.Connection.ShouldNotBeNull();
        resolution.Remote.ShouldBeTrue();
        resolution.Server.ShouldBe(MadeUpHost);
        resolution.Database.ShouldBe(LiveDatabase);
        resolution.Warning.ShouldBeNull();
    }

    [Fact]
    public void TrustingTheServerCertificateGivesTheWarningLine()
    {
        var resolution = TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString("Encrypt=True;TrustServerCertificate=True")), realImport: false);

        resolution.Refusal.ShouldBeNull();
        resolution.Warning.ShouldBe("Warning: the server certificate is not checked (TrustServerCertificate=True). Record this choice.");
    }

    [Fact]
    public void AnImportAsksForTheNameAndADryRunOrReconcileDoesNot()
    {
        var seams = LiveSeams(LiveString("Encrypt=True"));

        TargetGuard.Resolve(TargetChoice.Live, seams, realImport: true).NeedsTypedName.ShouldBeTrue();
        TargetGuard.Resolve(TargetChoice.Live, seams, realImport: false).NeedsTypedName.ShouldBeFalse();
    }

    [Theory]
    [InlineData("db_made_up_cspsdb", true)]
    [InlineData("  db_made_up_cspsdb  ", true)]
    [InlineData("DB_MADE_UP_CSPSDB", false)]
    [InlineData("db_made_up", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyTheExactDatabaseNameConfirms(string? typed, bool confirms)
    {
        var resolution = TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString("Encrypt=True")), realImport: true);

        TargetGuard.Confirms(resolution, typed).ShouldBe(confirms);
    }

    [Fact]
    public async Task AnImportOnTheLiveRouteShowsTheTwoLinesAndAWrongNameExitsTwo()
    {
        var asked = 0;
        var seams = LiveSeams(LiveString("Encrypt=True")) with { ReadConfirmation = () => { asked++; return "not-the-name"; } };

        var run = await ToolHarness.RunWithSeamsAsync(seams, "import", "--live");

        run.ExitCode.ShouldBe(Program.Refused);
        asked.ShouldBe(1);
        run.Output.ShouldBe($"Target server: {MadeUpHost}{Environment.NewLine}Target database: {LiveDatabase}{Environment.NewLine}Type the database name to continue:{Environment.NewLine}");
        run.Error.Trim().ShouldBe(TargetGuard.NameMismatch);
        AssertNoSecrets(run);
    }

    [Fact]
    public async Task TheRightNameContinuesAndTheRunStopsAtTheNextGuardWithoutOpeningAConnection()
    {
        var seams = LiveSeams(LiveString("Encrypt=True")) with { ReadConfirmation = () => LiveDatabase };

        var run = await ToolHarness.RunWithSeamsAsync(seams, "import", "--live");

        run.Output.ShouldContain("Type the database name to continue:");
        run.Error.Trim().ShouldBe(RunGuard.Unreadable);
        run.ExitCode.ShouldBe(Program.Refused);
        AssertNoSecrets(run);
    }

    [Fact]
    public async Task ADryRunOnTheLiveRouteShowsTheTwoLinesAndDoesNotAsk()
    {
        var seams = LiveSeams(LiveString("Encrypt=True;TrustServerCertificate=True")) with { ReadConfirmation = () => throw new InvalidOperationException("The dry run must not ask for the name.") };

        var run = await ToolHarness.RunWithSeamsAsync(seams, "dry-run", "--live");

        run.Output.ShouldContain($"Target server: {MadeUpHost}");
        run.Output.ShouldContain($"Target database: {LiveDatabase}");
        run.Output.ShouldNotContain("Type the database name");
        run.Output.Split("Warning: the server certificate is not checked").Length.ShouldBe(2);
        run.Error.Trim().ShouldBe(RunGuard.Unreadable);
        AssertNoSecrets(run);
    }

    [Fact]
    public async Task AnyVerbOnTheLiveRouteShowsTheTwoLinesWithoutAskingAndSeesTheLiveConnection()
    {
        string? seen = null;
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["probe"] = new([Program.LiveOption], (_, seams, _, _, _, _) =>
            {
                seen = seams.LocalTargetConnection;
                return Task.FromResult(Program.Succeeded);
            }, WritesWithoutDryRun: false),
        };
        var live = LiveString("Encrypt=True");
        var seams = LiveSeams(live) with { ReadConfirmation = () => throw new InvalidOperationException("Only a real import asks for the name.") };
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["probe", "--live"], verbs, seams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.Succeeded, error.ToString());
        seen.ShouldBe(live);
        output.ToString().ShouldContain($"Target database: {LiveDatabase}");
        output.ToString().ShouldNotContain("Type the database name");
        output.ToString().ShouldNotContain("not-a-real-password");
    }

    [Fact]
    public async Task ARemoteTargetUsesTheLiveSummary()
    {
        var run = await ProbeAsync(LiveSeams(LiveString("Encrypt=True")), "--live");

        run.SummaryPath.ShouldBe("made-up-live.md");
        run.Database.ShouldBe(ReconcileDatabase.Live);
    }

    [Fact]
    public async Task ALiveStringThatPointsAtThisPcStaysARehearsal()
    {
        var run = await ProbeAsync(LiveSeams(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_Rehearsal"), "--live");

        run.SummaryPath.ShouldBe("made-up-rehearsal.md");
        run.Database.ShouldBe(ReconcileDatabase.Rehearsal);
    }

    [Fact]
    public async Task ALocalRunStaysARehearsal()
    {
        var run = await ProbeAsync(LiveSeams(null));

        run.SummaryPath.ShouldBe("made-up-rehearsal.md");
        run.Database.ShouldBe(ReconcileDatabase.Rehearsal);
    }

    [Fact]
    public async Task ARemoteStringWithoutLiveIsRefusedAndTheHiddenPromptIsNeverAsked()
    {
        var seams = MadeUpHostSeams("db_made_up") with
        {
            AllowedLocalTarget = "db_made_up",
            LocalDataSource = @"(localdb)\MSSQLLocalDB",
            PromptForConnection = () => throw new InvalidOperationException("Without --live nothing is asked."),
        };

        var run = await ToolHarness.RunWithSeamsAsync(seams, "dry-run");

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(TargetGuard.NeedsLive);
    }

    [Theory]
    [InlineData("import")]
    [InlineData("dry-run")]
    public async Task TheLiveRouteDoesNotAcceptStopAfterOrdersAndNothingIsAsked(string verb)
    {
        var seams = LiveSeams(LiveString("Encrypt=True")) with
        {
            PromptForConnection = () => throw new InvalidOperationException("Nothing may be asked."),
            ReadConfirmation = () => throw new InvalidOperationException("Nothing may be asked."),
        };

        var run = await ToolHarness.RunWithSeamsAsync(seams, verb, "--live", "--stop-after-orders", "1");

        run.ExitCode.ShouldBe(Program.UsageError);
        run.Output.ShouldBeEmpty();
        if (verb == "import")
        {
            run.Error.Trim().ShouldBe(Program.StopAfterLiveRefusal);
        }
    }

    [Fact]
    public void ADeniedDatabaseOnTheLiveRouteIsRefusedAndAnUnreadableOrNamelessStringIsRefused()
    {
        TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString("Encrypt=True", "CSPS_Dev")), realImport: false).Refusal.ShouldBe(TargetGuard.NotRehearsal);
        TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString("Encrypt=True", "BetsLLC_Made_Up")), realImport: false).Refusal.ShouldBe(TargetGuard.NotRehearsal);
        TargetGuard.Resolve(TargetChoice.Live, LiveSeams("this is not a connection string"), realImport: false).Refusal.ShouldBe(TargetGuard.Unreadable);
        TargetGuard.Resolve(TargetChoice.Live, LiveSeams($"Data Source={MadeUpHost};Encrypt=True"), realImport: false).Refusal.ShouldBe(TargetGuard.NoDatabase);
    }

    [Fact]
    public void ALiveStringThatNamesThisPcFollowsTheLocalRules()
    {
        var local = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=";
        var seams = LiveSeams(local + "CSPS_Rehearsal") with { LocalDataSource = @"(localdb)\MSSQLLocalDB" };

        var allowed = TargetGuard.Resolve(TargetChoice.Live, seams, realImport: true);
        var other = TargetGuard.Resolve(TargetChoice.Live, seams with { PromptForConnection = () => local + "CSPS_Test_made_up" }, realImport: true);

        allowed.Refusal.ShouldBeNull();
        allowed.Remote.ShouldBeFalse();
        allowed.NeedsTypedName.ShouldBeFalse();
        other.Refusal.ShouldBe(TargetGuard.NotRehearsal);
    }

    [Fact]
    public void TheHiddenPromptNeverEchoesWhatIsTyped()
    {
        var keys = new Queue<ConsoleKeyInfo>(Keys("ab", "Backspace", "c", "Enter"));
        using var prompt = new StringWriter();

        var typed = HiddenPrompt.Read(inputRedirected: false, Next(keys), prompt, CancellationToken.None);

        typed.ShouldBe("ac");
        prompt.ToString().ShouldBe(HiddenPrompt.Label + Environment.NewLine);
        prompt.ToString().ShouldNotContain("a");
    }

    [Fact]
    public void TheHiddenPromptIgnoresControlKeysAndAnExtraBackspace()
    {
        var keys = new Queue<ConsoleKeyInfo>(
        [
            new ConsoleKeyInfo('\0', ConsoleKey.Backspace, false, false, false),
            new ConsoleKeyInfo('\t', ConsoleKey.Tab, false, false, false),
            .. Keys("x", "Enter"),
        ]);
        using var prompt = new StringWriter();

        HiddenPrompt.Read(inputRedirected: false, Next(keys), prompt, CancellationToken.None).ShouldBe("x");
    }

    [Fact]
    public void TheHiddenPromptReturnsNothingAndReadsNoKeyWhenInputIsRedirected()
    {
        using var prompt = new StringWriter();

        var typed = HiddenPrompt.Read(inputRedirected: true, static () => throw new InvalidOperationException("No key may be read."), prompt, CancellationToken.None);

        typed.ShouldBeNull();
        prompt.ToString().ShouldBeEmpty();
    }

    [Fact]
    public void TheHiddenPromptSourceReadsKeysWithoutEcho()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryRoot(), "tools", "Csps.LegacyMigration", "Guards", "HiddenPrompt.cs"));

        text.ShouldContain("intercept: true");
    }

    [Fact]
    public void TheTypedBackLineIsShownAndBackspaceRemovesTheLastCharacter()
    {
        var keys = new Queue<ConsoleKeyInfo>(Keys("ab", "Backspace", "c", "Enter"));
        using var shown = new StringWriter();

        var typed = HiddenPrompt.ReadVisible(inputRedirected: false, Next(keys), shown, CancellationToken.None);

        typed.ShouldBe("ac");
        shown.ToString().ShouldContain("a");
    }

    [Fact]
    public void ACancelAtTheHiddenPromptStopsTheWaitAndReturnsNothing()
    {
        using var cancel = new CancellationTokenSource();
        using var prompt = new StringWriter();
        var polls = 0;

        var typed = HiddenPrompt.Read(
            inputRedirected: false,
            () =>
            {
                if (++polls == 3)
                {
                    cancel.Cancel();
                }

                return null;
            },
            prompt,
            cancel.Token);

        typed.ShouldBeNull();
        polls.ShouldBe(3);
    }

    [Fact]
    public void ACancelAtTheTypedBackLineStopsTheWaitAndReturnsNothing()
    {
        using var cancel = new CancellationTokenSource();
        using var shown = new StringWriter();

        var typed = HiddenPrompt.ReadVisible(inputRedirected: false, () => { cancel.Cancel(); return null; }, shown, cancel.Token);

        typed.ShouldBeNull();
    }

    [Fact]
    public async Task ACancelAtTheConnectionPromptEndsTheRunWithTheCancelledSentenceAndWritesNothing()
    {
        using var cancel = new CancellationTokenSource();
        var seams = LiveSeams(null) with { PromptForConnection = () => { cancel.Cancel(); return null; } };
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["import", "--live"], seams, output, error, cancel.Token);

        exit.ShouldBe(Program.Failed);
        error.ToString().ShouldContain("The run was cancelled. Nothing partial was written");
        error.ToString().ShouldNotContain(TargetGuard.NoneEntered);
        output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task ACancelAtTheTypedBackNameEndsTheRunWithTheCancelledSentenceAndWritesNothing()
    {
        using var cancel = new CancellationTokenSource();
        var seams = LiveSeams(LiveString("Encrypt=True")) with { ReadConfirmation = () => { cancel.Cancel(); return null; } };
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["import", "--live"], seams, output, error, cancel.Token);

        exit.ShouldBe(Program.Failed);
        error.ToString().ShouldContain("The run was cancelled. Nothing partial was written");
        error.ToString().ShouldNotContain(TargetGuard.NameMismatch);
    }

    [Theory]
    [InlineData("AttachDBFilename=C:\\made-up\\folder\\x.mdf", "Refusing: AttachDBFilename is not allowed.")]
    [InlineData("Failover Partner=made-up-partner.example.invalid", "Refusing: Failover Partner is not allowed.")]
    public void AnAttachFileOrAFailoverPartnerIsRefusedOnTheLocalAndTheLiveRoute(string option, string sentence)
    {
        var local = MadeUpHostSeams(MigrationSeams.RehearsalDatabaseName) with
        {
            LocalDataSource = @"(localdb)\MSSQLLocalDB",
            LocalTargetConnection = @$"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog={MigrationSeams.RehearsalDatabaseName};{option}",
        };

        TargetGuard.Resolve(TargetChoice.Local, local, realImport: true).Refusal.ShouldBe(sentence);
        TargetGuard.Resolve(TargetChoice.Live, LiveSeams(LiveString(option + ";Encrypt=True")), realImport: true).Refusal.ShouldBe(sentence);
    }

    [Theory]
    [InlineData("AttachDBFilename=C:\\made-up\\x.mdf", "CSPS_Dev")]
    [InlineData("Failover Partner=made-up-partner.example.invalid", "BetsLLC_Example")]
    public void AnAttachFileOrAFailoverPartnerIsRefusedBeforeTheDenyList(string option, string database)
    {
        var seams = LiveSeams(LiveString(option + ";Encrypt=True", database));

        var refusal = TargetGuard.Resolve(TargetChoice.Live, seams, realImport: true).Refusal;

        refusal.ShouldNotBeNull().ShouldNotBe(TargetGuard.NotRehearsal);
    }

    [Theory]
    [InlineData("this is not a connection string")]
    [InlineData("Data Source=made-up;Initial Catalog=x;Connect Timeout=abc")]
    [InlineData("Data Source=made-up;Initial Catalog=x;Application Intent=Sideways")]
    [InlineData("Data Source=made-up;Initial Catalog=x;Foo=bar")]
    [InlineData("Data Source=made-up;Initial Catalog=x;Encrypt=maybe")]
    [InlineData("Data Source=made-up;Initial Catalog=x;Pooling=maybe")]
    [InlineData("=")]
    public void AnOddConnectionStringIsRefusedAsUnreadableOnBothRoutes(string text)
    {
        var local = MadeUpHostSeams("db_made_up") with { LocalTargetConnection = text };

        TargetGuard.Resolve(TargetChoice.Local, local, realImport: false).Refusal.ShouldBe(TargetGuard.Unreadable);
        TargetGuard.Resolve(TargetChoice.Live, LiveSeams(text), realImport: false).Refusal.ShouldBe(TargetGuard.Unreadable);
    }

    [Fact]
    public async Task ATargetWithMigrationsTheToolDoesNotKnowIsRefusedByBothVerbs()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await AddUnknownMigrationAsync(harness, "29990101000000_FromANewerBuild");

            foreach (var verb in new[] { "dry-run", "import" })
            {
                var run = await harness.RunAsync(verb);

                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe("The target database has migrations this tool does not know: 1. Use the tool build that matches the database.");
                run.Error.ShouldNotContain("FromANewerBuild");
            }

            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Fact]
    public async Task TheMigrationHistoryReadRefusesAnythingThatIsNotALinqRead()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var history = MigrationHistory.Open(harness.Seams.LocalTargetConnection);
            await using (history.ConfigureAwait(false))
            {
                var thrown = await Should.ThrowAsync<InvalidOperationException>(() => history.Applied.ExecuteDeleteAsync(TestContext.Current.CancellationToken));

                thrown.Message.ShouldContain("read-only");
            }

            var (pending, unknown) = await TargetGuard.MigrationDifferencesAsync(harness.Seams.LocalTargetConnection, TestContext.Current.CancellationToken);
            pending.ShouldBe(0);
            unknown.ShouldBe(0);
        }
    }

    [Fact]
    public void TheTargetGuardOpensNoContextOfItsOwnOnTheTarget()
    {
        var root = RepositoryRoot();
        var guard = File.ReadAllText(Path.Combine(root, "tools", "Csps.LegacyMigration", "Guards", "TargetGuard.cs"));
        var history = File.ReadAllText(Path.Combine(root, "tools", "Csps.LegacyMigration", "Guards", "MigrationHistory.cs"));

        guard.ShouldContain("DiscoveryDbContext.Open(");
        guard.ShouldNotContain("UseSqlServer(");
        history.ShouldContain("ReadOnlyCommandGuard");
    }

    [Fact]
    public async Task TheReceiptTargetIsServerDatabaseAndTheDatabaseCreateDate()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();

            var receipt = await DryRunReceipt.ReadAsync(harness.DryRunReceiptPath, TestContext.Current.CancellationToken);

            var parts = receipt.ShouldNotBeNull().Target.Split('|');
            parts.Length.ShouldBe(3);
            parts[0].ShouldBe(harness.Seams.LocalDataSource);
            parts[1].ShouldBe(harness.TargetDatabaseName);
            var created = (await harness.CatalogFactsAsync(harness.TargetDatabaseName)).CreateDate;
            DateTime.ParseExact(parts[2], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ShouldBe(created);
            parts[2].ShouldBe(created.ToString("O", CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public async Task ADryRunThenTheTargetRebuiltWithTheSameNameThenAnImportIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var before = (await harness.CatalogFactsAsync(harness.TargetDatabaseName)).CreateDate;
            await harness.RebuildTargetAsync();
            (await harness.CatalogFactsAsync(harness.TargetDatabaseName)).CreateDate.ShouldBeGreaterThan(before);

            var import = await harness.RunAsync("import");

            import.ExitCode.ShouldBe(Program.Refused);
            import.Error.Trim().ShouldBe(RunGuard.NoFreshDryRun);
            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Theory]
    [InlineData("dry-run")]
    [InlineData("import")]
    public async Task ATargetWithMigrationsStillToApplyIsRefusedAndAMigratedOneIsNot(string verb)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var empty = await CspsDatabase.CreateEmptyAsync(SqlCompatibility.Level);
            await using (empty)
            {
                var seams = harness.Seams with { LocalTargetConnection = empty.ConnectionString, AllowedLocalTarget = empty.DatabaseName };
                var total = harness.Target.CreateContext().Database.GetMigrations().Count();

                var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, verb);

                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe($"The target database is missing migrations: {total} to apply. Apply the reviewed script first.");
                run.Error.ShouldNotContain(empty.DatabaseName);
                File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
            }

            (await harness.RunAsync("dry-run")).ExitCode.ShouldBe(Program.Succeeded);
        }
    }

    private static string LiveString(string option, string database = LiveDatabase) =>
        $"Data Source={MadeUpHost};Initial Catalog={database};User Id=made_up_user;Password=not-a-real-password;Connect Timeout=1" + (option.Length == 0 ? string.Empty : ";" + option);

    private static MigrationSeams LiveSeams(string? typed) =>
        MadeUpHostSeams("db_unused") with
        {
            LocalTargetConnection = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=CSPS_Rehearsal",
            LocalDataSource = @"(localdb)\MSSQLLocalDB",
            PromptForConnection = () => typed,
        };

    // Runs a verb that only keeps the seams it was given. It opens no connection.
    private static async Task<MigrationSeams> ProbeAsync(MigrationSeams seams, params string[] options)
    {
        MigrationSeams? seen = null;
        var verbs = new Dictionary<string, Program.Verb>(StringComparer.Ordinal)
        {
            ["probe"] = new([Program.LiveOption], (_, run, _, _, _, _) =>
            {
                seen = run;
                return Task.FromResult(Program.Succeeded);
            }, WritesWithoutDryRun: false),
        };
        using var output = new StringWriter();
        using var error = new StringWriter();

        var named = seams with { SummaryPath = "made-up-rehearsal.md", LiveSummaryPath = "made-up-live.md" };
        var exit = await Program.RunAsync(["probe", .. options], verbs, named, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.Succeeded, error.ToString());
        return seen.ShouldNotBeNull();
    }

    // A key reader over a queue: the next key, or nothing when none is waiting.
    private static Func<ConsoleKeyInfo?> Next(Queue<ConsoleKeyInfo> keys) => () => keys.Count > 0 ? keys.Dequeue() : null;

    private static async Task AddUnknownMigrationAsync(ToolHarness harness, string migrationId)
    {
        var options = new DbContextOptionsBuilder<HistoryEditContext>().UseSqlServer(harness.Seams.LocalTargetConnection).Options;
        var context = new HistoryEditContext(options);
        await using (context.ConfigureAwait(false))
        {
            context.Rows.Add(new HistoryRow { MigrationId = migrationId, ProductVersion = "0.0.0" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    private static IEnumerable<ConsoleKeyInfo> Keys(params string[] items)
    {
        foreach (var item in items)
        {
            switch (item)
            {
                case "Enter":
                    yield return new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false);
                    break;
                case "Backspace":
                    yield return new ConsoleKeyInfo('\b', ConsoleKey.Backspace, false, false, false);
                    break;
                default:
                    foreach (var letter in item)
                    {
                        yield return new ConsoleKeyInfo(letter, ConsoleKey.A, false, false, false);
                    }

                    break;
            }
        }
    }

    private static void AssertNoSecrets(ToolRun run)
    {
        foreach (var secret in new[] { "not-a-real-password", "made_up_user", "User Id", "Password", "Data Source", "Connect Timeout" })
        {
            run.Output.ShouldNotContain(secret, Case.Insensitive);
            run.Error.ShouldNotContain(secret, Case.Insensitive);
        }
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (Csps.slnx) was not found.");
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

    // Test-only edit of the throwaway target's migration history through EF.
    private sealed class HistoryRow
    {
        public string MigrationId { get; set; } = string.Empty;

        public string ProductVersion { get; set; } = string.Empty;
    }

    private sealed class HistoryEditContext(DbContextOptions<HistoryEditContext> options) : DbContext(options)
    {
        public DbSet<HistoryRow> Rows => Set<HistoryRow>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<HistoryRow>(entity =>
            {
                entity.ToTable("__EFMigrationsHistory");
                entity.HasKey(static row => row.MigrationId);
            });
    }
}
