using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc facts for the Phase 17 cutover wording (threat T-17-04): the requirements, the roadmap and the guides say what the
/// owner decided (17 D-03, D-05, D-08 and 15 D-09), so an old promise cannot come back. The cutover runbook keeps its step
/// form, stays safe to publish, names only commands that exist and holds the undo and the rebuild in a safe order
/// (17 D-10, D-11, D-17, D-18).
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

        string.Join(",", numbers).ShouldBe("1,2,3,4,5", "The runbook needs '## Step 1.' onwards, once each, in order.");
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
        var blocks = new List<(int Line, string Text)>();
        var lines = MarkdownDoc.Lines(page);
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

        bool ProvenBefore(int at)
        {
            var part = Math.Max(0, Array.FindLastIndex(lines, at, static line => line.StartsWith("## ", StringComparison.Ordinal)));
            return lines[part..(at + 1)].Any(static line =>
                line.Contains(DrillScript, StringComparison.Ordinal) || line.Contains("the drill has proven", StringComparison.Ordinal));
        }

        return blocks
            .Where(block => DeleteWords().IsMatch(block.Text) && DatabaseWord().IsMatch(block.Text))
            .Where(block => !ProvenBefore(block.Line) || !block.Text.Contains("17 D-18", StringComparison.Ordinal) || !YesWord().IsMatch(block.Text))
            .Select(static block => block.Text)
            .ToList();
    }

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

    [GeneratedRegex(@"^\s*([-*#]|\d+\.|```)", RegexOptions.CultureInvariant)]
    private static partial Regex BlockStart();

    [GeneratedRegex(@"\b(delete|deletes|deleting)\b|\b(be|is|are|gets) deleted\b|\bdeleted first\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DeleteWords();

    [GeneratedRegex(@"\bdatabases?\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DatabaseWord();

    [GeneratedRegex(@"\byes\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex YesWord();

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
