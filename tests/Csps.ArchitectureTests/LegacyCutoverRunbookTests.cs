using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc facts for the Phase 17 cutover wording (threat T-17-04): the requirements, the roadmap and the guides say what the
/// owner decided (17 D-03, D-05, D-08 and 15 D-09), so an old promise cannot come back. The cutover runbook keeps its step
/// form, stays safe to publish, names only commands that exist and holds the undo and the rebuild in a safe order
/// (17 D-10, D-11, D-17, D-18). The day runs in a safe order, each message leads to one action and every tool sentence is the
/// tool's own (17 D-12, D-16, D-19, D-21). After the day, the staff accounts, the old backup and the watch follow the owner's
/// rulings (17 D-04, D-08, D-09, D-13). The three Admin accounts come before the counts and the backup, so an undo keeps them (17 D-33, 17 D-35).
/// </summary>
public sealed partial class LegacyCutoverRunbookTests
{
    private const string RunbookPath = "docs/operations/legacy-cutover.md";
    private const string DeployWorkflowPath = ".github/workflows/deploy.yml";
    private const string SqlHostSuffix = "site4now.net";
    private const string MaskedDatabase = "db_\u2026_cspsdb";
    private const char PesoSign = '\u20B1';
    private const string DrillScript = "Restore-BackupDrill.ps1";
    private const string UndoHeading = "## The undo";
    private const string RebuildHeading = "## The rebuild";
    private const string RouteA = "### Route A: over the live database";
    private const string RouteB = "### Route B: into a new database";
    private const string SnapshotStatement = "ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;";
    private const string RequirementsPath = ".planning/REQUIREMENTS.md";
    private const string RoadmapPath = ".planning/ROADMAP.md";
    private const string PhaseHeading = "### Phase 17: Legacy Data Cutover";
    private const string BackupGuidePath = "docs/operations/backup-restore.md";
    private const string CloudinaryGuidePath = "docs/operations/cloudinary-setup.md";
    private const string CompanyExpensesPath = "docs/api/company-expenses.md";
    private const string RehearsalGuidePath = "docs/operations/legacy-rehearsal.md";
    private const string PhaseFolder = ".planning/phases/17-legacy-data-cutover/";
    private const string SignedSummary = "16-RECONCILIATION-SUMMARY.md";
    private const string ToolFolder = "tools/Csps.LegacyMigration";
    private const string DayHeading = "## The day";
    private const string ScreenHeading = "## What the screen says, and what to do";
    private const string CannotHeading = "### If the day cannot go on";
    private const string AfterUndoHeading = "### After an undo on the day";
    private const string WatchHeading = "## The watch";
    private const string ErrorLine = "\"@l\":\"(Error|Fatal)\"";
    private const string RehearsalSummaryPath = PhaseFolder + "17-REHEARSAL-RECONCILIATION.md";
    private const string TransfersPartlyThere = "Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again.";

    // The tool of plan 17-34 says this when imported records belong to another account than the one the run found.
    private const string AnotherAccount = "Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again.";

    private static readonly string[] WatchDays = ["Day 1", "Day 2", "Day 3", "Day 5", "Day 8", "Day 11", "Day 14"];

    // What the tool says about the typed text before it opens any connection (17 D-21).
    private static readonly string[] SlipSentences =
    [
        "No connection string was entered.",
        "Refusing: the connection string could not be read.",
        "Refusing: the connection string must name the database.",
        "Refusing: AttachDBFilename is not allowed.",
        "Refusing: Failover Partner is not allowed.",
        "Refusing: the live connection must be encrypted (Encrypt=True or Strict).",
        "Refusing: this database is not the rehearsal database.",
        "Refusing: the typed name is not the database name.",
    ];

    // Refusals that a new dry run settles: nothing was written.
    private static readonly string[] NewDryRunSentences =
    [
        "The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again.",
        "The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first.",
        "The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people.",
    ];

    // Each tool line as the runbook quotes it, with the code lines of the tool behind it. Each code line is given as its fixed pieces, in order.
    private static readonly (string Quote, string[][] Source)[] ToolQuotes =
    [
        .. SlipSentences.Select(Fixed),
        .. NewDryRunSentences.Select(Fixed),
        Fixed("Usage: dotnet run --project tools/Csps.LegacyMigration -- <"),
        Fixed("Connection string (hidden):"),
        Fixed("Type the database name to continue:"),
        Counted("Orders: 91 would be imported, 0 skipped.", "Orders"),
        Counted("Company expenses: 189 would be imported, 0 skipped.", "Company expenses"),
        Counted("Money transfers: 6 would be imported, 0 skipped.", "Money transfers"),
        Counted("Orders: 91 imported, 0 skipped.", "Orders"),
        Counted("Company expenses: 189 imported, 0 skipped.", "Company expenses"),
        Counted("Money transfers: 6 imported, 0 skipped.", "Money transfers"),
        Fixed("The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written."),
        Fixed("Ask the owner to confirm the new pairs, then run again."),
        Fixed(TransfersPartlyThere),
        Fixed("Warning:"),
        Fixed("Transformed:"),
        Fixed("Listed:"),
        Fixed("Skipped:"),
        Fixed("Run a dry run first: no recent passing dry run matches this backup and target."),
        Fixed(AnotherAccount),
        Fixed("Fix the problem named by the step and run the dry run again."),
        Fixed("The run failed with an unexpected error."),
        Fixed("The run was cancelled. Nothing partial was written"),
        Fixed("checking the backup and the restore"),
        ("in the step \"starting\"", [["The run was in the step \\\"", "NameOf(progress.Step)", "\\\"."], ["RunStep.Starting => ", "\"starting\""]]),
        ("Saved so far: 0 orders, 0 company expenses, 0 money transfers.", [["Saved so far: ", " orders, ", " company expenses, ", " money transfers."]]),
        Fixed("The run stopped on"),
        Fixed("Run it again after fixing the cause: what is already saved is skipped."),
        Fixed("The import stopped before its summary entry was saved."),
        Fixed("Ask for help before running it again."),
        Fixed("This database already holds the full legacy import."),
        Fixed("Rejected rows:"),
        Fixed("Nothing was written."),
        Fixed("Refusing:"),
        Fixed("Reconciliation: passed. Every difference is explained."),
        Fixed("Every difference is explained."),
        Fixed("unexplained differences"),
        Fixed("Cutover is blocked."),
        ("Order rows: 91 orders compared, 0 differ.", [["Order rows: ", " orders compared, ", " differ."]]),
        ("People and times: 958 records compared, 0 differences.", [["People and times: ", " records compared, ", " differences."]]),
        ("Money on hand: 4 people compared, 0 differences.", [["Money on hand: ", " people compared, ", " differences."]]),
        ("Written: the private report.", [["\"Written: the {name}.\""], ["ReportLineAsync(\"private report\""]]),
        ("Written: the committed summary.", [["\"Written: the {name}.\""], ["ReportLineAsync(\"committed summary\""]]),
        Fixed("Not written:"),
        Fixed("The reconcile failed with an unexpected error."),
    ];

    [Fact]
    public void TheCutoverRequirementsFollowTheOwnersRulings()
    {
        var requirements = MarkdownDoc.Read(RequirementsPath);
        var ready = RequirementLine(requirements, "CUT-01");
        var day = RequirementLine(requirements, "CUT-02");
        var after = RequirementLine(requirements, "CUT-03");

        ready.ShouldContain("17 D-05");
        ready.ShouldContain("by hand");
        day.ShouldContain("17 D-03");
        day.ShouldContain("a few days before");
        after.ShouldContain("17 D-08");
        after.ShouldContain("2 weeks");

        foreach (var line in new[] { ready, day, after })
        {
            line.ShouldNotContain("scheduled", Case.Insensitive);
            line.ShouldNotContain("set-password", Case.Insensitive);
            line.ShouldNotContain("password email", Case.Insensitive);
        }
    }

    [Fact]
    public void TheRoadmapPutsTheDeployBeforeTheImport()
    {
        var section = MarkdownDoc.SectionAfter(MarkdownDoc.Read(RoadmapPath), PhaseHeading);
        var criteria = Block(section, "**Success Criteria**", "**Owner decisions to close");

        var deploy = criteria.FindIndex(line => line.Contains("deployed and smoke tested", StringComparison.Ordinal));
        var notice = criteria.FindIndex(line => line.Contains("maintenance notice", StringComparison.Ordinal));
        deploy.ShouldBeGreaterThanOrEqualTo(0, "The success criteria must name the deploy and smoke test.");
        criteria[deploy].ShouldContain("17 D-03");
        criteria[deploy].ShouldContain("few days before");
        notice.ShouldBeGreaterThan(deploy, "The deploy and smoke test come before the maintenance notice.");
        criteria.Skip(notice).ShouldNotContain(line => line.Contains("smoke test", StringComparison.OrdinalIgnoreCase));

        criteria.ShouldContain(line => line.Contains("by hand on the host every month (17 D-05)", StringComparison.Ordinal));
        criteria.ShouldContain(line => line.Contains("2 weeks (17 D-08)", StringComparison.Ordinal));
        var prerequisites = Block(section, "**Owner prerequisites:**", "**Research flag:**");
        prerequisites.ShouldContain(line => line.Contains("by hand", StringComparison.Ordinal) && line.Contains("every month", StringComparison.Ordinal));

        var decisions = section.Single(line => line.StartsWith("**Owner decisions to close", StringComparison.Ordinal));
        foreach (var ruling in new[] { "17 D-01", "D-08", "D-10", "D-13" })
        {
            decisions.ShouldContain(ruling);
        }

        var flag = section.Single(line => line.StartsWith("**Research flag:**", StringComparison.Ordinal));
        flag.ShouldContain("Closed");
        flag.ShouldContain("16-LIVE-DRY-RUN.md");

        section.ShouldNotContain(line => line.Contains("scheduled DB backups", StringComparison.OrdinalIgnoreCase)
            || line.Contains("scheduled backups", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheBackupGuideSaysTheMonthlyBackupIsByHand()
    {
        var guide = MarkdownDoc.Read(BackupGuidePath);

        guide.ShouldContain("17 D-05");
        guide.ShouldContain("D-51");
        guide.ShouldContain("every month");
        guide.ShouldNotContain("open decision", Case.Insensitive);
    }

    [Fact]
    public void NoGuideAsksTheImportToMarkStaff()
    {
        // Joined into one line, because the old sentence wraps.
        var guide = string.Join(' ', MarkdownDoc.Lines(MarkdownDoc.Read(CompanyExpensesPath)));

        guide.ShouldNotContain("import must mark", Case.Insensitive);
        guide.ShouldContain("Staff whose password a Manager reset stay listed, because the first sign-in mark is never cleared.");
    }

    [Fact]
    public void TheCloudinaryGuideNamesTheBackupRuling()
    {
        var guide = MarkdownDoc.Read(CloudinaryGuidePath);

        guide.ShouldContain("17 D-05");
        guide.ShouldNotContain("backups are deferred", Case.Insensitive);
    }

    [Fact]
    public void TheRehearsalGuideNamesThePhase17Files()
    {
        var guide = MarkdownDoc.Read(RehearsalGuidePath);

        foreach (var phrase in new[]
        {
            PhaseFolder + "17-REHEARSAL-RECONCILIATION.md",
            PhaseFolder + "17-RECONCILIATION-SUMMARY.md",
            "`Database: rehearsal`",
            "`Database: live`",
            "People and times",
            "who created, received, paid for and last changed each record",
            "who set each order's status",
            "17 D-07, D-14",
            "0 records compared",
        })
        {
            guide.ShouldContain(phrase, Case.Sensitive, $"The rehearsal guide must mention '{phrase}'.");
        }

        // The Phase 16 file is named only as the signed record, never as the file a run writes.
        var signed = MarkdownDoc.Lines(guide).Where(static line => line.Contains(SignedSummary, StringComparison.Ordinal)).ToList();
        signed.ShouldNotBeEmpty();
        signed.ShouldAllBe(static line => line.Contains("signed record", StringComparison.Ordinal) && line.Contains("stays as it is", StringComparison.Ordinal));
    }

    [Fact]
    public void TheStepsAreNumberedInOrder()
    {
        var numbers = StepNumbers(MarkdownDoc.Read(RunbookPath));

        string.Join(",", numbers).ShouldBe(string.Join(",", Enumerable.Range(1, 18)), "The runbook needs '## Step 1.' onwards, once each, in order.");
    }

    [Fact]
    public void EveryStepHasItsFiveLines()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var numbers = StepNumbers(runbook);
        numbers.ShouldNotBeEmpty();

        foreach (var number in numbers)
        {
            var step = Step(runbook, number);
            foreach (var label in new[] { "Who", "What to do", "Paste back", "Claude checks", "Stop if" })
            {
                Regex.IsMatch(step, $@"^\*\*{label}:\*\*", RegexOptions.Multiline | RegexOptions.CultureInvariant)
                    .ShouldBeTrue($"Step {number} has no '**{label}:**' line.");
            }
        }
    }

    [Fact]
    public void TheRunbookIsPublicSafe()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        MarkdownDoc.HasTimestampLine(runbook).ShouldBeTrue("The runbook needs its created and updated line.");
        MarkdownDoc.PrivateDetailsIn(runbook).ShouldBeEmpty("The runbook is public: no email, path, server, address or host.");
        runbook.Contains('\u2014', StringComparison.Ordinal).ShouldBeFalse("No em dash.");
        runbook.Contains('\u2013', StringComparison.Ordinal).ShouldBeFalse("No en dash.");
        runbook.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The runbook holds no amount.");
        Regex.Count(runbook, Regex.Escape(SqlHostSuffix), RegexOptions.IgnoreCase)
            .ShouldBe(Regex.Count(runbook, @"(sql|win)####\." + Regex.Escape(SqlHostSuffix)), "Every host is a masked one.");
        DatabaseName().Matches(runbook).Select(static match => match.Value)
            .ShouldAllBe(static name => name == MaskedDatabase || name == "db_datareader" || name == "db_datawriter" || name == "db_owner");
    }

    [Fact]
    public void TheRunbookLinksExist()
    {
        var targets = MarkdownLink().Matches(MarkdownDoc.Read(RunbookPath))
            .Select(static match => match.Groups["target"].Value.Split('#')[0])
            .Where(static target => target.Length > 0 && !target.Contains("://", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        targets.ShouldNotBeEmpty();

        var tracked = TrackedFiles();
        var folder = Path.GetDirectoryName(RepoRoot.PathOf(RunbookPath))!;
        targets
            .Where(target => !tracked.Contains(Path.GetRelativePath(RepoRoot.Find(), Path.GetFullPath(Path.Combine(folder, target))).Replace('\\', '/')))
            .ShouldBeEmpty("Every relative link points to a tracked file.");
    }

    [Fact]
    public void Step1SetsThePinBeforeTheDeploy()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var pin = Step(runbook, 1);

        pin.ShouldContain("17 D-15");
        pin.ShouldContain("WEBDEPLOY_CERT_SHA256");
        pin.ShouldContain("dry run", Case.Insensitive);

        var deploy = Step(runbook, 2);
        deploy.ShouldContain("17 D-03");
        var scan = deploy.IndexOf("gh workflow run zap.yml --ref main", StringComparison.Ordinal);
        var dryRun = deploy.IndexOf("-f action=deploy -f sha=<sha> -f dry_run=true", StringComparison.Ordinal);
        var real = RealDeploy().Match(deploy);
        scan.ShouldBeGreaterThanOrEqualTo(0, "Step 2 starts with the ZAP scan.");
        dryRun.ShouldBeGreaterThan(scan, "The dry run comes after the scan.");
        real.Success.ShouldBeTrue("Step 2 names the real deploy.");
        real.Index.ShouldBeGreaterThan(dryRun, "The deploy comes after the dry run.");
    }

    [Fact]
    public void EveryCommandNamesARealWorkflowScriptOrProject()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var deployWorkflow = MarkdownDoc.Read(DeployWorkflowPath);

        var workflows = WorkflowRun().Matches(runbook).Select(static match => match.Groups["file"].Value).ToList();
        workflows.ShouldNotBeEmpty();
        foreach (var file in workflows)
        {
            File.Exists(RepoRoot.PathOf($".github/workflows/{file}")).ShouldBeTrue($"There is no workflow {file}.");
        }

        foreach (Match action in DeployAction().Matches(runbook))
        {
            deployWorkflow.ShouldContain($"- {action.Groups["action"].Value}\n", Case.Sensitive, $"deploy.yml has no action {action.Groups["action"].Value}.");
        }

        foreach (Match project in ToolProject().Matches(runbook))
        {
            Directory.Exists(RepoRoot.PathOf(project.Groups["path"].Value)).ShouldBeTrue($"There is no project {project.Groups["path"].Value}.");
        }

        var scripts = ScriptCommand().Matches(runbook);
        scripts.ShouldNotBeEmpty();
        foreach (Match command in scripts)
        {
            var path = command.Groups["path"].Value;
            var script = File.ReadAllText(RepoRoot.PathOf(path));
            foreach (Match parameter in ScriptParameter().Matches(command.Groups["arguments"].Value))
            {
                script.ShouldContain($"${parameter.Groups["name"].Value}", Case.Sensitive, $"{path} has no -{parameter.Groups["name"].Value}.");
            }
        }
    }

    [Fact]
    public void TheUndoProvesTheBackupFirst()
    {
        var undo = Section(MarkdownDoc.Read(RunbookPath), UndoHeading);

        ShouldHoldInOrder(undo, DrillScript, RouteA, RouteB);
        var common = undo[..undo.IndexOf(RouteA, StringComparison.Ordinal)];
        common.ShouldContain("every quote request sent since the backup");
        common.ShouldContain("was open at any time since the backup");
        common.ShouldContain("no new backup is made for an undo");
        common.ShouldContain("17 D-10");
    }

    [Fact]
    public void BothRestoreRoutesAreWritten()
    {
        var undo = Section(MarkdownDoc.Read(RunbookPath), UndoHeading);
        var lines = MarkdownDoc.Lines(undo);

        lines.ShouldContain(RouteA);
        lines.ShouldContain(RouteB);
        ShouldHoldInOrder(
            undo[undo.IndexOf(RouteB, StringComparison.Ordinal)..],
            "proven", "your yes", "Delete the live database", "SQL Server 2025", "Restore Database", "db_datareader", "db_datawriter",
            "ConnectionStrings__Csps", "Restart the app pool", "170 and 1", "/health", "sign in", "counts");
    }

    [Fact]
    public void TheLiveDatabaseIsDeletedOnlyOnTheOwnersYes()
    {
        const string proof = "Run " + DrillScript + " first.";
        UnguardedDeletions(proof + "\n\n- Delete the live database in the panel.").Count.ShouldBe(1);
        UnguardedDeletions("- Delete the live database after your yes (17 D-18).\n\n" + proof).Count.ShouldBe(1);
        UnguardedDeletions(proof + "\n\n- The live database is deleted first.\n- Nothing else is deleted.").Count.ShouldBe(1);
        UnguardedDeletions(proof + "\n\n- Delete the live database, only after your yes\n  (17 D-18).").ShouldBeEmpty();
        UnguardedDeletions("- Delete the live database after your yes (17 D-18).").Count.ShouldBe(1);
        UnguardedDeletions(proof + "\n\n## Another part\n\n- Delete the live database after your yes (17 D-18).").Count.ShouldBe(1);

        var runbook = MarkdownDoc.Read(RunbookPath);
        Section(runbook, UndoHeading).ShouldContain("Delete the live database");
        UnguardedDeletions(runbook).ShouldBeEmpty("Every step that deletes a database needs the proven backup before it, 17 D-18 and the owner's yes.");
    }

    [Fact]
    public void RouteBProvesAndAsksBeforeItDeletes()
    {
        var undo = Section(MarkdownDoc.Read(RunbookPath), UndoHeading);
        var routeB = undo[undo.IndexOf(RouteB, StringComparison.Ordinal)..];
        ShouldHoldInOrder(routeB, "- **(a)**", "- **(b)**", "- **(c)**", "- **(d)**");
        string Item(char from, char to) => routeB[routeB.IndexOf($"- **({from})**", StringComparison.Ordinal)..routeB.IndexOf($"- **({to})**", StringComparison.Ordinal)];

        ShouldHoldInOrder(Item('a', 'b'), "proven", "Claude has said so");
        ShouldHoldInOrder(Item('b', 'c'), "whether the live database may be deleted", "Only your yes", "17 D-18", "An earlier yes does not");
        ShouldHoldInOrder(Item('c', 'd'), "Delete the live database", "only after that yes", "17 D-18");
    }

    [Fact]
    public void ASecondCopyAndTheUploadComeBeforeTheDeletion()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var undo = Section(runbook, UndoHeading);

        ShouldHoldInOrder(
            undo[undo.IndexOf(RouteB, StringComparison.Ordinal)..],
            "- **(a)**", "second place off this PC", "17 D-24", "`db` folder", "same size", "Claude has said so", "- **(b)**", "- **(c)**", "Delete the live database",
            "- **(e)**", "still in", "Restore Database");
        ShouldHoldInOrder(Between(runbook, RebuildHeading, "1. Keep the holding page up"), "the drill has proven", "Route B (a)", "17 D-24", "yes");
    }

    [Fact]
    public void Step4CountsEveryOrder()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 4);

        ShouldHoldInOrder(step, "Orders: ", "under the page title", "Deleted Orders");
        File.ReadAllText(RepoRoot.PathOf("web/src/modules/admin/pages/OrdersPage.tsx")).ShouldContain("COPY.subline(toNumber(data.allOrders)");
    }

    [Fact]
    public void ALateQuoteRequestHasAWayToAPassingDrill()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 5);

        ShouldHoldInOrder(step, "only the quote request count", "run the drill again", "-Replace", "write that number down", "Any other mismatch");
    }

    [Fact]
    public void ARestoreIsFollowedByAnAccountCheck()
    {
        var undo = Section(MarkdownDoc.Read(RunbookPath), UndoHeading);

        ShouldHoldInOrder(undo, "After the restore, by either route", "email", "role", "added since the backup");
    }

    [Fact]
    public void NoImportWithoutAWorkingRestore()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        runbook.ShouldContain("17 D-17");
        runbook.ShouldContain("the import waits", Case.Insensitive);
        runbook.ShouldContain("Either route counts");
        var rebuild = Section(runbook, RebuildHeading);
        rebuild.ShouldContain("never the way back for the import");
        rebuild.ShouldContain("17 D-17");
    }

    [Fact]
    public void TheRebuildIsWritten()
    {
        var rebuild = Section(MarkdownDoc.Read(RunbookPath), RebuildHeading);

        ShouldHoldInOrder(
            rebuild,
            "Keep the holding page up", "Undelete", "empty", "db_datareader", "db_datawriter", "Restore Database",
            "Only if that restore does not work", "csps-migrations.sql", "read committed snapshot", "ConnectionStrings__Csps",
            "Restart the app pool", "/health", "Only for an empty database", "tools/Csps.BootstrapManager", "Type in again");
        rebuild.ShouldContain("17 D-18");
    }

    [Fact]
    public void TheSnapshotStatementIsTheMigrationsOwn()
    {
        var migration = Directory.GetFiles(RepoRoot.PathOf("src/Csps.Infrastructure/Persistence/Migrations"), "*_TurnOnReadCommittedSnapshot.cs").Single();

        File.ReadAllText(migration).ShouldContain(SnapshotStatement);
        Section(MarkdownDoc.Read(RunbookPath), UndoHeading).ShouldContain(SnapshotStatement);
    }

    [Fact]
    public void TheDayRunsInTheSafeOrder()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var day = Between(runbook, DayHeading, ScreenHeading);

        ShouldHoldInOrder(
            day,
            "Rehearsal signed off", "Rehearsal commit", "Deployed", "-Status", "action=offline", DrillScript, "dry-run --live", "import --live",
            "reconcile --live", "signed off", "action=online", "/health", "10 sample orders", "point of no return");
        day.ShouldContain("17 D-01");
        day.ShouldContain("no fixed time", Case.Insensitive);
        Step(runbook, 7).ShouldContain("-f action=offline");
        Step(runbook, 8).ShouldContain(DrillScript);
        Step(runbook, 9).ShouldContain("-- dry-run --live");
        Step(runbook, 10).ShouldContain("-- import --live");
        Step(runbook, 11).ShouldContain("-- reconcile --live");
        Step(runbook, 13).ShouldContain("-f action=online");
    }

    [Fact]
    public void EveryTryStartsWithTheSignedTool()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 6);

        step.ShouldContain("Do this step again before every try, also after an undo");
        ShouldHoldInOrder(step, "Rehearsal signed off", "nothing the tool is built from has changed", "Deployed");
        ShouldHoldInOrder(step, "rehearse again", "sign again");
        step.ShouldContain("csps-migrations.sql");
        step.ShouldNotContain("Make no new staff account");
        ShouldHoldInOrder(step, "Admins file", "All statuses", "which accounts exist");
    }

    [Fact]
    public void TheAdminAccountsComeBeforeTheCount()
    {
        const string accounts = "Press **Add User**. 3 Admins and 1 Manager.\n";
        const string count = "Wait 10 minutes after the last email. Read the three counts.\n-f action=offline\n";
        const string backup = "Back up the database.\nRun Restore-BackupDrill.ps1.\n";
        AccountOrderProblems(PlantedDay(accounts + count, backup)).ShouldBeEmpty();
        AccountOrderProblems(PlantedDay(count, backup + accounts)).ShouldNotBeEmpty("Accounts made after the backup are lost by an undo.");
        AccountOrderProblems(PlantedDay(accounts + count + accounts, backup)).ShouldNotBeEmpty("The page says once when the accounts are made.");

        var runbook = MarkdownDoc.Read(RunbookPath);
        AccountOrderProblems(runbook).ShouldBeEmpty();
        var step = Step(runbook, 7);
        ShouldHoldInOrder(
            step,
            "17 D-35", "No tool makes them", "Admins file", "Email an invitation", "17 D-37", "earlier try", "**Activate", "Make no new one", "3 Admins and 1 Manager",
            "enter nothing", "Wait 10 minutes after the last email", "the invitations included", "17 D-26", "three counts", "Users must be 4", "-f action=offline");
        step.ShouldContain("Legacy staff 3");
    }

    [Fact]
    public void AfterAnUndoTheThreeAccountsAreInactive()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        ShouldHoldInOrder(
            Between(runbook, AfterUndoHeading, "## "),
            "three Admin accounts", "there again and active", "as soon as the site is open", "If it says Active", "starts with **Deactivate**", "**Deactivate User**", "If it says Inactive already", "until the next try", "17 D-39");
        ShouldHoldInOrder(Between(runbook, CannotHeading, AfterUndoHeading), "**Before the import has started.**", "make the three Admin accounts inactive", "until the next try", "17 D-40", "**After the import has started.**");
    }

    // After an earlier try the accounts can be Inactive or still Active, and the button of a row holds the person's name.
    [Fact]
    public void EachAccountOfAnEarlierTryIsLookedAt()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        ShouldHoldInOrder(Step(runbook, 7), "earlier try", "Look at each row", "If it says Inactive", "starts with **Activate**", "If it says Active already", "leave it as it is", "Make no new one", "Set Status to All statuses");
        Step(runbook, 6).ShouldContain("Inactive or still Active");
        var users = File.ReadAllText(RepoRoot.PathOf("web/src/modules/admin/usersCopy.ts"));
        users.ShouldContain("activate: (first: string): string => `Activate ${first}`");
        users.ShouldContain("deactivate: (first: string): string => `Deactivate ${first}`");
        users.ShouldContain("active: 'Active', inactive: 'Inactive'");
    }

    [Fact]
    public void AWarningAtTheNamePromptStopsTheImport()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 10);

        ShouldHoldInOrder(
            step,
            "Type the database name to continue:", "`Warning:`", "do not type the name", "Ctrl+C", "`TrustServerCertificate=True`", "password manager", "run the command again",
            "Nothing was written", "does not use up the resume", "$LASTEXITCODE");
        ShouldHoldInOrder(step, "**Paste back:**", "Never the target lines or the name you typed.", "**Claude checks:**");

        // The tool shows the certificate warning before it asks for the name.
        ShouldHoldInOrder(File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/Program.cs")), "target.Warning is", "target.NeedsTypedName", "TypeNameAsync()");
    }

    [Fact]
    public void ARefusalThatANewDryRunSettlesHasOneRow()
    {
        var rows = StopRows(MarkdownDoc.Read(RunbookPath));
        var row = rows.Where(static row => NewDryRunSentences.All(row.First.Contains)).ShouldHaveSingleItem();

        row.Exit.ShouldBe("2");
        ShouldHoldInOrder(row.Action, "Nothing was written", "dry-run.txt", "step 9 again from item 1", "does not use up the resume", "17 D-21");
        SaysUndo(row.Text).ShouldBeFalse();
        row.Text.ShouldNotContain("another day", Case.Insensitive);
        rows.Count(static other => NewDryRunSentences.Any(other.First.Contains)).ShouldBe(1);
    }

    [Fact]
    public void AClosedWindowOfTheDryRunIsRunAgain()
    {
        var row = StopRows(MarkdownDoc.Read(RunbookPath)).Where(static row => row.First.StartsWith("The dry run: the window closed", StringComparison.Ordinal)).ShouldHaveSingleItem();

        row.Exit.ShouldBe("none");
        ShouldHoldInOrder(row.Action, "It only reads", "Run it again");
    }

    [Fact]
    public void RecordsOfAnotherAccountStopTheRun()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var row = StopRows(runbook).Where(static row => row.First.Contains(AnotherAccount, StringComparison.Ordinal)).ShouldHaveSingleItem();

        row.First.ShouldStartWith("The dry run or the import");
        row.Exit.ShouldBe("2");
        ShouldHoldInOrder(row.Action, "The page stays up", "no new backup", "Claude", "Never fix it on the spot");
        SaysUndo(row.Text).ShouldBeFalse();
        ShouldHoldInOrder(Between(runbook, ScreenHeading, "| What you see"), "**The one resume**", "Never delete an account or make one again between a stop and its resume");
    }

    [Fact]
    public void TheSiteCertificateIsLookedAtBeforeTheDayIsNamed()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 6);

        ShouldHoldInOrder(step, "end date of its certificate", "2027-01-06", "wait or to go on", "17 D-30", "Say that today is the day");
    }

    [Fact]
    public void TheBackupIsComparedWithOlderOnes()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 8);

        ShouldHoldInOrder(step, "back up the database", "Read-Host", "Get-FileHash", "SHA256", "Same as an older file: 0", "is an old file", DrillScript, "-ExpectedUsers 4");
        ShouldHoldInOrder(step, "**Claude checks:**", "SHA-256", "earlier backup");
    }

    [Fact]
    public void TheOldDataIsMadeReadOnlyRightBeforeTheDryRun()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 9);

        ShouldHoldInOrder(
            step,
            "every time", "Restore-LegacyReceipt.ps1 -MakeReadOnly", "`CSPS_Legacy_Restore is now read-only.`", "If it says anything else, do not run the dry run. Tell Claude the sentence.",
            "without `TrustServerCertificate=True`", "-- dry-run --live");
        File.ReadAllText(RepoRoot.PathOf("tools/scripts/Restore-LegacyReceipt.ps1")).ShouldContain("Write-Output 'CSPS_Legacy_Restore is now read-only.'");
    }

    [Fact]
    public void TheCountsAreReadAfterTheLastEmailAndBeforeThePause()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        ShouldHoldInOrder(Step(runbook, 7), "10 minutes after the last email", "step 4, item 3", "-f action=offline");
        Step(runbook, 8).ShouldContain("step 5, item 6");
    }

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(16)]
    public void EveryLiveBackupWaitsOutTheEmailRetries(int number)
    {
        ShouldHoldInOrder(Step(MarkdownDoc.Read(RunbookPath), number), "Wait 10 minutes after the last email", "three counts");
        File.ReadAllText(RepoRoot.PathOf("src/Csps.Infrastructure/Email/EmailDispatcher.cs"))
            .ShouldContain("[TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(4), TimeSpan.FromSeconds(150)]", Case.Sensitive, "The wait covers the retries, 10 minutes in all.");
    }

    [Fact]
    public void TheImportIsLoggedBeforeItStarts()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 10);

        ShouldHoldInOrder(step, "60 minutes", "signed", "only the logged pause", "started", "Live import", "-- import --live", "Type the database name to continue:");
    }

    [Fact]
    public void TheSignedReportIsNotWrittenOver()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 12);

        ShouldHoldInOrder(step, "Live report signed off", "reconcile --live", "committed", "writes over");
    }

    [Fact]
    public void TheSampleChecksAreLookOnly()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        ShouldHoldInOrder(Step(runbook, 14), "17 D-06", "Sample orders", "Look only: never press Save or Delete, and change nothing.", "dashboard", "money on hand");
        ShouldHoldInOrder(Step(runbook, 15), "17 D-10", "yes", "point of no return", "The undo");
    }

    [Fact]
    public void OnlyARealDifferenceLeadsToTheUndo()
    {
        var rows = StopRows(MarkdownDoc.Read(RunbookPath)).Where(static row => row.First.StartsWith("The reconcile", StringComparison.Ordinal)).ToList();
        rows.Count.ShouldBeGreaterThanOrEqualTo(5);

        var difference = rows.Where(static row => row.First.Contains("unexplained differences", StringComparison.Ordinal)).ShouldHaveSingleItem();
        SaysUndo(difference.Action).ShouldBeTrue("A real difference means the undo.");
        rows.Where(row => row != difference && SaysUndo(row.Text)).ShouldBeEmpty("Only a real difference leads to the undo.");
        foreach (var row in rows.Where(row => row != difference && row.Exit != "0"))
        {
            row.Action.ShouldContain("17 D-19");
            row.Action.ShouldContain("the page stays up", Case.Insensitive);
            row.Action.ShouldContain("run the reconcile again", Case.Insensitive);
        }
    }

    [Fact]
    public void AStartedImportIsNeverBackedUpAgain()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var paragraphs = Blocks(MarkdownDoc.Lines(Between(runbook, CannotHeading, AfterUndoHeading))).Select(static block => block.Text).ToList();
        string Paragraph(string name) => paragraphs.Where(text => text.StartsWith($"**{name}.**", StringComparison.Ordinal)).ShouldHaveSingleItem();

        var start = Paragraph("When the import has started");
        foreach (var phrase in new[] { "as soon as you press Enter", "exit code 2", "64", "counts as started too" })
        {
            start.ShouldContain(phrase);
        }

        var before = Paragraph("Before the import has started");
        foreach (var phrase in new[] { "Nothing was imported", "step 6", "a new backup" })
        {
            before.ShouldContain(phrase, Case.Insensitive);
        }

        var after = Paragraph("After the import has started");
        foreach (var phrase in new[]
        {
            "Do not make a new backup", "do not start again at step 6", "do not write \"nothing was imported\"", "The undo", "the backup of step 8",
            "typed again", "17 D-21", "A dry run that fails is run again", "60 minutes", "Claude reads the sentence with you first",
            "copy the quote requests", "17 D-10",
        })
        {
            after.ShouldContain(phrase, Case.Insensitive);
        }

        UnsplitDayWords("| A refusal | 2 | Open the site again, another day. |").Count.ShouldBe(1);
        UnsplitDayWords("| A refusal | 2 | Before the import has started: open the site again, another day. |").ShouldBeEmpty();
        UnsplitDayWords(Between(runbook, "## Step 10. ", AfterUndoHeading))
            .ShouldBeEmpty("Each of these says whether it is before or after the start of the import.");
        Between(runbook, AfterUndoHeading, "## ").ShouldContain("restore is done");
    }

    [Fact]
    public void ATypingSlipIsTypedAgain()
    {
        var rows = StopRows(MarkdownDoc.Read(RunbookPath));
        var slip = rows.Where(row => SlipSentences.All(sentence => row.First.Contains(sentence, StringComparison.Ordinal))).ShouldHaveSingleItem();

        slip.Text.ShouldContain("exit code 64");
        slip.First.ShouldContain("Usage: dotnet run --project tools/Csps.LegacyMigration -- <");
        slip.Action.ShouldContain("type it again", Case.Insensitive);
        slip.Action.ShouldContain("17 D-21");
        var guard = File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/Guards/TargetGuard.cs"));
        foreach (var sentence in SlipSentences)
        {
            guard.ShouldContain(sentence);
        }

        SlipProblems(rows).ShouldBeEmpty("A typing slip never leads to the undo or to another day.");
        SlipProblems(StopRows(PlantedTable($"| {SlipSentences[7]} | 2 | Do The undo. |"))).Count.ShouldBe(1);

        var resume = rows.Where(static row => row.First.StartsWith("Any other refusal of the resume", StringComparison.Ordinal)).ShouldHaveSingleItem();
        resume.Action.ShouldContain("the page stays up", Case.Insensitive);
        resume.Action.ShouldContain("no new backup", Case.Insensitive);
        resume.Action.ShouldContain("Claude reads the sentence with you first");
    }

    [Fact]
    public void AFailedDryRunIsRunAgain()
    {
        const string advice = "Fix the problem named by the step and run the dry run again.";
        var rows = StopRows(MarkdownDoc.Read(RunbookPath));
        var failed = rows.Where(static row => row.Exit == "1" && row.First.StartsWith("The dry run", StringComparison.Ordinal)).ToList();
        failed.Count.ShouldBe(2);

        failed[0].First.ShouldContain(advice);
        File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/Program.cs")).ShouldContain(advice);
        foreach (var phrase in new[] { "run the dry run again", "not a stop", "17 D-12", "17 D-21" })
        {
            failed[0].Action.ShouldContain(phrase, Case.Insensitive);
        }

        SaysUndo(failed[0].Text).ShouldBeFalse();
        failed[0].Text.ShouldNotContain("another day", Case.Insensitive);
        foreach (var phrase in new[]
        {
            "fails the same way again", "Claude looks at it with you", "before the import has started", "another day", "after the import has started",
            "the page stays up", "no new backup", "only if the resume cannot run at all",
        })
        {
            failed[1].Text.ShouldContain(phrase, Case.Insensitive);
        }

        WrongExitOneRows(rows).ShouldBeEmpty("A row with exit code 1 says which command it is for.");
        WrongExitOneRows(StopRows(PlantedTable("| The run failed with an unexpected error | 1 | Use the one resume. |"))).Count.ShouldBe(1);
    }

    [Fact]
    public void TheRunbookQuotesTheToolExactly()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var day = Between(runbook, DayHeading, "## What never goes into chat or git");
        var source = LegacyDocsTests.ToolSource();

        foreach (var (quote, codeLines) in ToolQuotes)
        {
            day.ShouldContain(quote, Case.Sensitive, $"The runbook must quote '{quote}'.");
            foreach (var pieces in codeLines)
            {
                LegacyDocsTests.CodeHoldsPartsInOrder(source, pieces).ShouldBeTrue($"The tool does not say, on one line and in this order: {string.Join(" | ", pieces)}");
            }
        }

        // In the stop table a code span is a line of the tool or a Deploy action, so a new or changed quote must be listed above.
        var quoted = ToolQuotes.Select(static entry => entry.Quote).Append("online").ToHashSet(StringComparer.Ordinal);
        StopRows(runbook)
            .SelectMany(static row => MarkdownDoc.BackTicked().Matches(row.Text).Select(static match => match.Groups["name"].Value))
            .Where(span => !quoted.Contains(span))
            .ShouldBeEmpty("Every quoted tool line in the stop table is checked against the tool.");
    }

    // The three count lines come from one format, so a new word in it fails here.
    [Fact]
    public void TheCountLinesHaveTheFormOfTheTool()
    {
        var log = File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/RunLog.cs"));

        log.ShouldContain("$\"{what}: {counts.Imported} {verb}, {counts.Skipped} skipped.\"");
        log.ShouldContain("var verb = dryRun ? \"would be imported\" : \"imported\";");
    }

    [Fact]
    public void TheStopTableCoversEveryOutcome()
    {
        var rows = StopRows(MarkdownDoc.Read(RunbookPath));
        var outcomes = new (string Command, string Phrase)[]
        {
            ("The import", "imported, 0 skipped."),
            (string.Empty, "typing slip"),
            ("The import", "Run a dry run first"),
            ("The dry run or the import", "The people pairs are not the ones the owner confirmed"),
            ("The dry run or the import", "Some of the old money transfers are in this database"),
            ("The dry run", "Fix the problem named by the step"),
            ("The dry run", "fails the same way again"),
            ("The dry run", "the window closed"),
            ("The import", "the window closed"),
            ("The dry run or the import", "could not be removed"),
            ("The dry run or the import", "belong to an account that is not the one this run found"),
            ("Any other refusal", "before the import has started"),
            ("Any other refusal of the resume", "after the import has started"),
            ("The import", "The run failed with an unexpected error."),
            ("The import", "The run was cancelled."),
            ("The import", "The run stopped on"),
            ("The import", "before its summary entry was saved"),
            ("The import", "already holds the full legacy import"),
            ("The reconcile", "unexplained differences"),
            ("The reconcile", "The reconcile failed with an unexpected error."),
            ("The reconcile", "Refusing:"),
            ("The reconcile", "Not written:"),
        };

        foreach (var (command, phrase) in outcomes)
        {
            rows.Where(row => row.First.StartsWith(command, StringComparison.Ordinal) && row.First.Contains(phrase, StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem($"The stop table needs one row for '{command} ... {phrase}'.");
        }

        rows.Where(static row => row.Exit == "0" && row.First.StartsWith("The reconcile", StringComparison.Ordinal)).ShouldHaveSingleItem();
        rows.ShouldContain(static row => row.First.Contains("Rejected rows:", StringComparison.Ordinal));
    }

    [Fact]
    public void TheNewBackupIsProvenBeforeAHostCopyGoes()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 16);

        ShouldHoldInOrder(step, "step 15", "91", "Deleted Orders", "14 D-131", DrillScript, "your yes", "`db` folder", "copies on your PC stay");
    }

    [Fact]
    public void TheStaffAccountsWaitForTheSignOff()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 17);

        ShouldHoldInOrder(
            step,
            "17 D-04", "17 D-35", "after the sign-off", "link in the invitation", "Users page", "7 days", "**Resend Invitation**", "17 D-37", "temporary password", "15 D-09",
            "signed in", "first real order");
        step.ShouldNotContain("add each staff member");
        step.ShouldNotContain("how many accounts you made");
    }

    [Fact]
    public void TheRunbookUsesTheWordsOfTheSite()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var users = File.ReadAllText(RepoRoot.PathOf("web/src/modules/admin/usersCopy.ts"));
        foreach (var words in new[] { "Add User", "Email an invitation", "Create User", "Deactivate User", "Resend Invitation", "Invite pending", "Invite expired" })
        {
            runbook.ShouldContain(words, Case.Sensitive);
            users.ShouldContain($"'{words}'", Case.Sensitive, $"The Users page no longer says '{words}'.");
        }

        ShouldHoldInOrder(Step(runbook, 14), "**My Money**", "**Transfers**", "six old transfers", "Legacy import");
        var money = File.ReadAllText(RepoRoot.PathOf("web/src/modules/admin/moneyCopy.ts"));
        money.ShouldContain("title: 'My Money'");
        money.ShouldContain("transfers: 'Transfers'");
    }

    [Fact]
    public void EveryLineWithTheTwoCountsNamesTheTransfersToo()
    {
        LinesWithoutTheTransfers("91 orders and 189 company expenses").Count.ShouldBe(1);
        LinesWithoutTheTransfers("91 orders, 189 company expenses and 6 transfers").ShouldBeEmpty();

        LinesWithoutTheTransfers(MarkdownDoc.Read(RunbookPath)).ShouldBeEmpty("A reader who sees 91 and 189 also needs the 6 transfers.");
    }

    [Fact]
    public void ALeftOutRowIsExplainedInOneLine() =>
        MarkdownDoc.Lines(Step(MarkdownDoc.Read(RunbookPath), 9))
            .Count(static line => line.Contains("`Skipped:`", StringComparison.Ordinal) && line.Contains("left out on purpose", StringComparison.Ordinal) && line.Contains("already", StringComparison.Ordinal))
            .ShouldBe(1, "One line says what both kinds of skipped mean.");

    [Fact]
    public void WrongPeopleOrHalfTheTransfersAddNothing()
    {
        var rows = StopRows(MarkdownDoc.Read(RunbookPath));

        var people = rows.Where(static row => row.First.Contains("The people pairs are not the ones", StringComparison.Ordinal)).ShouldHaveSingleItem();
        people.Exit.ShouldBe("2");
        ShouldHoldInOrder(people.Action, "missing", "another email or role", "no names", "Before the import has started", "step 7", "new backup", "After the import has started", "The page stays up", "no new backup");
        SaysUndo(people.Text).ShouldBeFalse();

        var transfers = rows.Where(static row => row.First.Contains(TransfersPartlyThere, StringComparison.Ordinal)).ShouldHaveSingleItem();
        transfers.Exit.ShouldBe("2, or 1");
        ShouldHoldInOrder(transfers.Action, "No transfer was added", "17 D-38", "Paste the sentence", "do nothing else", "by hand", "The page stays up");

        rows.ShouldNotContain(static row => row.Text.Contains("made too early", StringComparison.Ordinal), "The accounts are made before the import now.");
        var lostEntry = rows.Where(static row => row.First.Contains("before its summary entry was saved", StringComparison.Ordinal)).ShouldHaveSingleItem();
        ShouldHoldInOrder(lostEntry.Action, "use the one resume", "This database already holds the full legacy import.", "step 11");
    }

    [Fact]
    public void TheReconcileRunsBeforeAnyoneRecordsATransfer()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 11);

        ShouldHoldInOrder(step, "before anyone records a money transfer", "looks like a mistake", "6 money transfers", "Money on hand: 4 people compared, 0 differences.");
        ShouldHoldInOrder(step, "**Paste back:**", "\"Money on hand\" line", "**Claude checks:**", "4 people");
    }

    [Fact]
    public void TheMoneyOfTheFourPeopleIsComparedWithTheRehearsal()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 12);

        ShouldHoldInOrder(
            step,
            "Money on hand", "four people", "Open the rehearsal report you signed", "whose name you wrote down at the sign-off", "UTC", "the next day", "the same",
            "\"Legacy staff\"", "Paste the number, never the name", "Live report signed off");
        step.ShouldNotContain("the matched person");
        step.ShouldNotContain("the older `reconciliation");
        MarkdownDoc.SectionAfter(MarkdownDoc.Read(RehearsalGuidePath), "## The pass bar").ShouldContain(static line => line.Contains("Write down the full file name of the report you sign.", StringComparison.Ordinal));
        File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/Reports/PrivateReport.cs")).ShouldContain("reconciliation-{now.UtcDateTime:");
    }

    [Fact]
    public void AnEntryWithoutOrdersAfterAResumeIsRight()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 14);

        ShouldHoldInOrder(step, "If you used the resume", "Legacy data imported", "`orders=0`", "`company-expenses=0`", "That is right", "the reconcile of step 11 decides");
        var entry = File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/Importing/RunAuditEntry.cs"));
        entry.ShouldContain("orders={counts.Orders}");
        entry.ShouldContain("company-expenses={counts.CompanyExpenses}");
    }

    [Fact]
    public void TheRunbookHoldsTheSignedPeopleAndTimesLine()
    {
        var signed = MarkdownDoc.Lines(MarkdownDoc.Read(RehearsalSummaryPath)).Where(static line => line.StartsWith("People and times: ", StringComparison.Ordinal)).ShouldHaveSingleItem();
        var number = Regex.Match(signed, @"^People and times: (?<n>\d+) records compared, 0 differences\.$").Groups["n"].Value;
        number.ShouldNotBeEmpty("The signed rehearsal compared its records with 0 differences.");
        var runbook = MarkdownDoc.Read(RunbookPath);

        Step(runbook, 11).ShouldContain(signed);
        PeopleAndTimesNumber().Matches(runbook).Select(static match => match.Groups["n"].Value).Distinct(StringComparer.Ordinal)
            .ShouldBe([number], "Every place that names the number has the signed one.");
        PeopleAndTimesNumber().Match("951 records were compared").Groups["n"].Value.ShouldBe("951");
    }

    [Fact]
    public void TheOldBackupIsKeptOneYear()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 18);

        step.ShouldContain("17 D-13");
        step.ShouldContain("1 year");
        step.ShouldContain("point of no return");
        step.ShouldContain("Nothing is deleted without your yes");
    }

    [Fact]
    public void ARunWithoutLiveIsNoticed()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);

        ShouldHoldInOrder(
            Between(runbook, ScreenHeading, "| What you see"),
            "did not ask for the connection string", "`--live`", "practice database on this PC", "does not count as started", "does not use up the resume");
        ShouldHoldInOrder(Step(runbook, 11), "did not ask for the connection string", "wrote over", "17-REHEARSAL-RECONCILIATION.md", "back from git", "Database: live");
        ShouldHoldInOrder(Step(runbook, 12), "Claude checks", "Database: live");
    }

    [Fact]
    public void ACancelAtAPromptIsNotAStop()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var row = StopRows(runbook).Where(static row => row.First.StartsWith("The import", StringComparison.Ordinal) && row.First.Contains("The run was cancelled.", StringComparison.Ordinal)).ShouldHaveSingleItem();

        ShouldHoldInOrder(row.Action, "in the step \"starting\"", "type it again", "17 D-21", "Every other time", "The undo");
        ShouldHoldInOrder(Between(runbook, CannotHeading, AfterUndoHeading), "When the import has started", "step \"starting\"", "Before the import has started");
    }

    [Fact]
    public void TheSampleOrdersAreFoundUnderAllStatuses()
    {
        ShouldHoldInOrder(Step(MarkdownDoc.Read(RunbookPath), 14), "Status to All statuses", "search");
    }

    [Fact]
    public void WrongCountsAfterARestorePauseTheSiteAgain()
    {
        var after = Section(MarkdownDoc.Read(RunbookPath), UndoHeading);

        ShouldHoldInOrder(after, "After the restore, by either route", "They must equal the counts", "action `offline`", "tell Claude");
    }

    [Fact]
    public void TheWatchMissesNoLogFile()
    {
        ShouldHoldInOrder(Section(MarkdownDoc.Read(RunbookPath), WatchHeading), "the day before your last check", "`_001`", "the day before the import");
    }

    [Fact]
    public void TheWatchHasItsDates()
    {
        var watch = Section(MarkdownDoc.Read(RunbookPath), WatchHeading);

        watch.ShouldContain("17 D-08");
        watch.ShouldContain("days 1, 2 and 3 (daily), then days 5, 8, 11 and 14");
        var table = MarkdownDoc.Lines(watch).Where(static line => line.StartsWith('|')).ToList();
        table[0].ShouldBe("| Date | Day | Log files | Errors | Sign-in | Order and payment | Maintenance | Result |");
        table.Skip(2).Select(static line => line.Split('|')[2].Trim())
            .ShouldBe(WatchDays);
    }

    [Fact]
    public void TheWatchAsksForCountsOnly()
    {
        var watch = Section(MarkdownDoc.Read(RunbookPath), WatchHeading);

        watch.ShouldContain("Paste numbers and yes or no only");
        watch.ShouldContain("write `no log`");
        watch.ShouldContain("never 0");
    }

    [Fact]
    public void TheWatchCountsTheServersOwnErrorLines()
    {
        var watch = Section(MarkdownDoc.Read(RunbookPath), WatchHeading);

        File.ReadAllText(RepoRoot.PathOf("src/Csps.Server/Composition/LoggingRegistration.cs")).ShouldContain("new CompactJsonFormatter()");
        File.ReadAllText(RepoRoot.PathOf("src/Csps.Server/Logging/LogFileSettings.cs")).ShouldContain("\"csps-.json\"");
        ShouldHoldInOrder(watch, "Get-ChildItem", "csps-*.json", "'no log'", ErrorLine, ".Count");
        watch.ShouldContain("\"@l\":\"Error\"", Case.Sensitive, "The runbook gives a made-up line to try the command on.");
    }

    [Fact]
    public void TheWatchRulesAreWritten()
    {
        var watch = Section(MarkdownDoc.Read(RunbookPath), WatchHeading);

        foreach (var phrase in new[]
        {
            "the next day", "real date", "harmless", "Two people", "above 0", "type only", "day 14 check is recorded", "keeps it open", "17 D-20",
        })
        {
            watch.ShouldContain(phrase, Case.Insensitive);
        }
    }

    // This project folder has two remotes, and there gh refuses a secret command that does not name the repository.
    [Theory]
    [InlineData(RunbookPath)]
    [InlineData("docs/operations/cutover-runbook.md")]
    public void EverySecretCommandNamesTheRepository(string path)
    {
        var commands = SecretCommand().Matches(MarkdownDoc.Read(path)).Select(static match => match.Value).ToList();

        commands.ShouldNotBeEmpty();
        commands.Where(static command => !command.Contains(" -R loudiamond13/CarmensStitchAndPrintingServices", StringComparison.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public void TheFingerprintBlockStopsWhenTheSecretWasNotSaved() =>
        ShouldHoldInOrder(Step(MarkdownDoc.Read(RunbookPath), 1), "gh secret set WEBDEPLOY_CERT_SHA256", "if ($LASTEXITCODE -ne 0) { throw", "Certificate ends:");

    // On 2026-12-26 the block was pasted with the masked name still in it, so it asks for the name and checks its form.
    [Fact]
    public void TheFingerprintBlockAsksForTheServerName()
    {
        var step = Step(MarkdownDoc.Read(RunbookPath), 1);

        ShouldHoldInOrder(step, "Read-Host", "-notmatch", "throw", "New-Object System.Net.Sockets.TcpClient($webDeploy, 8172)");
        step.ShouldNotContain("in the third line");
        step.ShouldNotContain("$webDeploy = 'win");
        var form = NameForm().Match(step);
        form.Success.ShouldBeTrue("The block checks the form of the name.");
        Regex.IsMatch("win####." + SqlHostSuffix, form.Groups["form"].Value).ShouldBeFalse("The masked name is refused.");
        Regex.IsMatch("win0000." + SqlHostSuffix, form.Groups["form"].Value).ShouldBeTrue();
        Regex.IsMatch("win0000." + SqlHostSuffix + ":8172", form.Groups["form"].Value).ShouldBeFalse();
    }

    private static List<string> LinesWithoutTheTransfers(string text) =>
        MarkdownDoc.Lines(text)
            .Where(static line => Regex.IsMatch(line, @"\b91\b") && Regex.IsMatch(line, @"\b189\b") && !(Regex.IsMatch(line, @"\b6\b") && line.Contains("transfers", StringComparison.OrdinalIgnoreCase)))
            .ToList();

    // The accounts are made in one place, before the wait, the counts, the page and the backup.
    private static List<string> AccountOrderProblems(string runbook)
    {
        var day = Between(runbook, DayHeading, ScreenHeading);
        var problems = new List<string>();
        var from = 0;
        foreach (var part in new[] { "**Add User**", "3 Admins and 1 Manager", "10 minutes after the last email", "three counts", "-f action=offline", "back up the database", DrillScript })
        {
            var at = day.IndexOf(part, from, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                problems.Add($"'{part}' is missing or out of order.");
                continue;
            }

            from = at + part.Length;
        }

        if (Regex.Count(runbook, Regex.Escape("**Add User**")) != 1)
        {
            problems.Add("The runbook must say once when the accounts are made.");
        }

        return problems;
    }

    private static string PlantedDay(string step7, string step8) => $"{DayHeading}\n\n## Step 7. A\n\n{step7}\n## Step 8. B\n\n{step8}\n{ScreenHeading}\n";

    // The check builds the note lines from the account names of the moment it runs.
    [Fact]
    public void NoNameIsChangedBetweenTheImportAndTheCheck() =>
        Step(MarkdownDoc.Read(RunbookPath), 11).ShouldContain("Nobody changes a name on the Users page or in a profile before the check has passed.");

    private static string Section(string runbook, string heading) => string.Join('\n', MarkdownDoc.SectionAfter(runbook, heading));

    private static void ShouldHoldInOrder(string text, params string[] parts)
    {
        var from = 0;
        foreach (var part in parts)
        {
            var at = text.IndexOf(part, from, StringComparison.Ordinal);
            at.ShouldBeGreaterThanOrEqualTo(0, $"'{part}' is missing or out of order.");
            from = at + part.Length;
        }
    }

    // Paragraphs and list items that say to delete a database without 17 D-18, the owner's yes and the drill earlier in the same '## ' part.
    private static List<string> UnguardedDeletions(string page)
    {
        var lines = MarkdownDoc.Lines(page);

        bool ProvenBefore(int at)
        {
            var part = Math.Max(0, Array.FindLastIndex(lines, at, static line => line.StartsWith("## ", StringComparison.Ordinal)));
            return lines[part..(at + 1)].Any(static line =>
                line.Contains(DrillScript, StringComparison.Ordinal) || line.Contains("the drill has proven", StringComparison.Ordinal));
        }

        return Blocks(lines)
            .Where(block => DeleteWords().IsMatch(block.Text) && DatabaseWord().IsMatch(block.Text))
            .Where(block => !ProvenBefore(block.Line) || !block.Text.Contains("17 D-18", StringComparison.Ordinal) || !YesWord().IsMatch(block.Text))
            .Select(static block => block.Text)
            .ToList();
    }

    // Paragraphs, list items, headings and table rows, each with the line it starts on.
    private static List<(int Line, string Text)> Blocks(string[] lines)
    {
        var blocks = new List<(int Line, string Text)>();
        var open = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (string.IsNullOrWhiteSpace(line))
            {
                open = false;
            }
            else if (open && !BlockStart().IsMatch(line))
            {
                blocks[^1] = (blocks[^1].Line, blocks[^1].Text + ' ' + line.Trim());
            }
            else
            {
                blocks.Add((index, line.Trim()));
                open = true;
            }
        }

        return blocks;
    }

    // From the line that starts with the first text up to the next line that starts with the second one.
    private static string Between(string runbook, string from, string to)
    {
        var lines = MarkdownDoc.Lines(runbook);
        var start = Array.FindIndex(lines, line => line.StartsWith(from, StringComparison.Ordinal));
        start.ShouldBeGreaterThanOrEqualTo(0, $"The runbook has no '{from}' line.");
        var end = Array.FindIndex(lines, start + 1, line => line.StartsWith(to, StringComparison.Ordinal));
        end.ShouldBeGreaterThan(start, $"The runbook has no '{to}' line after '{from}'.");
        return string.Join('\n', lines[start..end]);
    }

    private sealed record StopRow(string First, string Exit, string Action, string Text);

    private static List<StopRow> StopRows(string runbook) =>
        MarkdownDoc.SectionAfter(runbook, ScreenHeading)
            .Where(static line => line.StartsWith('|'))
            .Skip(2)
            .Select(static line =>
            {
                var cells = line.Trim().Trim('|').Split('|');
                cells.Length.ShouldBe(3, line);
                return new StopRow(cells[0].Trim(), cells[1].Trim(), cells[2].Trim(), line);
            })
            .ToList();

    private static string PlantedTable(string row) => $"{ScreenHeading}\n\n| What you see | Exit code | What to do |\n|---|---|---|\n{row}\n";

    private static List<string> SlipProblems(List<StopRow> rows) =>
        rows.Where(static row => SlipSentences.Any(row.Text.Contains) && (SaysUndo(row.Text) || row.Text.Contains("another day", StringComparison.OrdinalIgnoreCase)))
            .Select(static row => row.Text)
            .ToList();

    private static List<string> WrongExitOneRows(List<StopRow> rows) =>
        rows.Where(static row => row.Exit == "1" && !CommandRow().IsMatch(row.First)).Select(static row => row.Text).ToList();

    // Blocks that send the reader back to an earlier point without saying on which side of the start of the import they are.
    private static List<string> UnsplitDayWords(string text) =>
        Blocks(MarkdownDoc.Lines(text))
            .Select(static block => block.Text)
            .Where(static block => BackToTheStart().IsMatch(block) && !SideOfTheStart().IsMatch(block))
            .ToList();

    private static bool SaysUndo(string text) => UndoWord().IsMatch(text);

    private static (string Quote, string[][] Source) Fixed(string sentence) => (sentence, [[sentence]]);

    // A count line: the tool names the kind of record once, and one format words the rest.
    private static (string Quote, string[][] Source) Counted(string line, string what) =>
        (line, [[$"Counts(\"{what}\", counts)"], ["{what}: ", "{verb}, ", " skipped."], ["\"would be imported\"", "\"imported\""]]);

    private static List<int> StepNumbers(string runbook) =>
        StepHeading().Matches(runbook).Select(static match => int.Parse(match.Groups["number"].Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();

    // From the step's heading up to the next '## ' heading.
    private static string Step(string runbook, int number)
    {
        var lines = MarkdownDoc.Lines(runbook);
        var start = Array.FindIndex(lines, line => line.StartsWith($"## Step {number}. ", StringComparison.Ordinal));
        start.ShouldBeGreaterThanOrEqualTo(0, $"The runbook has no '## Step {number}.' heading.");
        var end = Array.FindIndex(lines, start + 1, static line => line.StartsWith("## ", StringComparison.Ordinal));
        return string.Join('\n', lines[start..(end < 0 ? lines.Length : end)]);
    }

    private static HashSet<string> TrackedFiles()
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var argument in new[] { "-C", RepoRoot.Find(), "ls-files", "-z" })
        {
            start.ArgumentList.Add(argument);
        }

        using var git = Process.Start(start)!;
        var output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        git.ExitCode.ShouldBe(0, "git ls-files failed.");
        return output.Split('\0', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
    }

    [GeneratedRegex(@"\b(?<n>\d+) (records (were )?compared|included\b)", RegexOptions.CultureInvariant)]
    private static partial Regex PeopleAndTimesNumber();

    [GeneratedRegex(@"-notmatch '(?<form>[^'\n]+)'", RegexOptions.CultureInvariant)]
    private static partial Regex NameForm();

    [GeneratedRegex(@"^## Step (?<number>\d+)\. \S", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex StepHeading();

    [GeneratedRegex(@"\bdb_[^\s`,.)]*", RegexOptions.CultureInvariant)]
    private static partial Regex DatabaseName();

    [GeneratedRegex(@"\]\((?<target>[^)\s]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"-f action=deploy -f sha=<sha>$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex RealDeploy();

    [GeneratedRegex(@"gh workflow run (?<file>[\w-]+\.yml)", RegexOptions.CultureInvariant)]
    private static partial Regex WorkflowRun();

    [GeneratedRegex(@"gh workflow run deploy\.yml --ref main -f action=(?<action>\w+)", RegexOptions.CultureInvariant)]
    private static partial Regex DeployAction();

    [GeneratedRegex(@"dotnet run --project (?<path>tools/[\w.]+)", RegexOptions.CultureInvariant)]
    private static partial Regex ToolProject();

    [GeneratedRegex(@"-File (?<path>tools/[\w/.-]+\.ps1)(?<arguments>[^\n`]*)", RegexOptions.CultureInvariant)]
    private static partial Regex ScriptCommand();

    [GeneratedRegex(@"(?<=\s)-(?<name>[A-Z]\w+)", RegexOptions.CultureInvariant)]
    private static partial Regex ScriptParameter();

    [GeneratedRegex(@"^\s*([-*#|]|\d+\.|```)", RegexOptions.CultureInvariant)]
    private static partial Regex BlockStart();

    [GeneratedRegex(@"\b(delete|deletes|deleting)\b|\b(be|is|are|gets) deleted\b|\bdeleted first\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DeleteWords();

    [GeneratedRegex(@"\bdatabases?\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DatabaseWord();

    [GeneratedRegex(@"\byes\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex YesWord();

    [GeneratedRegex(@"\bundo\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UndoWord();

    [GeneratedRegex(@"^The (dry run|import|reconcile)\b", RegexOptions.CultureInvariant)]
    private static partial Regex CommandRow();

    [GeneratedRegex(@"\banother day\b|\bnew backup\b|\bstep 6\b|\bnothing was imported\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex BackToTheStart();

    [GeneratedRegex(@"\b(before|after) the import has started\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex SideOfTheStart();

    [GeneratedRegex(@"gh (secret|variable) (set|list|delete)[^`\r\n]*", RegexOptions.CultureInvariant)]
    private static partial Regex SecretCommand();

    private static string RequirementLine(string requirements, string id) =>
        MarkdownDoc.Lines(requirements).Single(line => line.StartsWith("- [", StringComparison.Ordinal) && line.Contains($"**{id}**:", StringComparison.Ordinal));

    // The lines from the one that starts with the first label up to the one that starts with the next label.
    private static List<string> Block(List<string> section, string from, string to)
    {
        var start = section.FindIndex(line => line.StartsWith(from, StringComparison.Ordinal));
        var end = section.FindIndex(line => line.StartsWith(to, StringComparison.Ordinal));
        start.ShouldBeGreaterThanOrEqualTo(0, $"The Phase 17 section needs its '{from}' line.");
        end.ShouldBeGreaterThan(start, $"The Phase 17 section needs '{to}' after '{from}'.");
        return section.GetRange(start, end - start);
    }
}
