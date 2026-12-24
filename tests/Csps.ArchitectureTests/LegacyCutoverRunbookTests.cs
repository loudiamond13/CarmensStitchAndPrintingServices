using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc facts for the Phase 17 cutover wording (threat T-17-04): the requirements, the roadmap and the guides say what the
/// owner decided (17 D-03, D-05, D-08 and 15 D-09), so an old promise cannot come back. The cutover runbook keeps its step
/// form, stays safe to publish and names only commands that exist.
/// </summary>
public sealed partial class LegacyCutoverRunbookTests
{
    private const string RunbookPath = "docs/operations/legacy-cutover.md";
    private const string DeployWorkflowPath = ".github/workflows/deploy.yml";
    private const string SqlHostSuffix = "site4now.net";
    private const string MaskedDatabase = "db_\u2026_cspsdb";
    private const char PesoSign = '\u20B1';
    private const string RequirementsPath = ".planning/REQUIREMENTS.md";
    private const string RoadmapPath = ".planning/ROADMAP.md";
    private const string PhaseHeading = "### Phase 17: Legacy Data Cutover";
    private const string BackupGuidePath = "docs/operations/backup-restore.md";
    private const string CloudinaryGuidePath = "docs/operations/cloudinary-setup.md";
    private const string CompanyExpensesPath = "docs/api/company-expenses.md";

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
    public void TheStepsAreNumberedInOrder()
    {
        var numbers = StepNumbers(MarkdownDoc.Read(RunbookPath));

        string.Join(",", numbers).ShouldBe("1,2,3", "The runbook needs '## Step 1.' onwards, once each, in order.");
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

        foreach (Match command in ScriptCommand().Matches(runbook))
        {
            var path = command.Groups["path"].Value;
            var script = File.ReadAllText(RepoRoot.PathOf(path));
            foreach (Match parameter in ScriptParameter().Matches(command.Groups["arguments"].Value))
            {
                script.ShouldContain($"${parameter.Groups["name"].Value}", Case.Sensitive, $"{path} has no -{parameter.Groups["name"].Value}.");
            }
        }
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
