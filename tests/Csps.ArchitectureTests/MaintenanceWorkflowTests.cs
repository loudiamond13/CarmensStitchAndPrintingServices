using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// JOB-01 rules for the daily maintenance run (01 D-10, D-21, D-22): a scheduled and manual workflow with no token
/// rights, one secret held in the main-only maintenance environment (14 D-79) that reaches the script through env only,
/// and the runbooks (threats T-09-54 to T-09-58, T-14-66).
/// </summary>
public sealed class MaintenanceWorkflowTests
{
    private const string WorkflowPath = ".github/workflows/maintenance.yml";
    private const string ScriptPath = "web/scripts/maintenance.mjs";
    private const string RunbookPath = "docs/operations/maintenance.md";
    private const string CiGuidePath = "docs/operations/ci.md";
    private const string KeyEntry = "MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }}";
    private const string SiteEntry = "SITE_ORIGIN: ${{ vars.SITE_ORIGIN }}";

    // Single, double or backtick quotes: from "x", import 'x', import(`x`), require("x").
    private static readonly Regex ModuleReference = new(@"(?:\bfrom\s+|\bimport\s*\(?\s*|\brequire\s*\(\s*)['""`](?<module>[^'""`]+)['""`]", RegexOptions.CultureInvariant);

    // An import or require whose module name is not a plain quoted string, so the scanner cannot read it.
    private static readonly Regex DynamicLoad = new(@"\b(?:import|require)\s*\(", RegexOptions.CultureInvariant);

    [Fact]
    public void RunsDailyAndOnRunNowOnly()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        lines.ShouldNotBeEmpty($"{WorkflowPath} is the JOB-01 daily run and must exist.");

        var triggers = WorkflowText.Section(lines, "on");
        triggers.Where(line => IndentOf(line) == 2).Select(line => line.Trim()).ToList()
            .ShouldBe(["schedule:", "workflow_dispatch:"], "D-21: the daily schedule and Run now, never a push or a pull request.");
        WorkflowText.Section(triggers, "schedule").Select(line => line.Trim()).ToList()
            .ShouldBe(["- cron: \"17 19 * * *\""], "D-34: 19:17 UTC every day is 03:17 Manila the next day.");
    }

    [Fact]
    public void TheTokenHasNoRightsAtBothLevels()
    {
        WorkflowText.Lines(WorkflowPath).ShouldContain("permissions: {}", "The token starts with no rights (T-09-56).");

        var job = TheJob();
        job.Lines.ShouldContain("    permissions: {}", "The job asks for no rights either: it only calls the site (T-09-56).");
        job.Lines.ShouldNotContain(line => line.Contains(": read", StringComparison.Ordinal) || line.Contains(": write", StringComparison.Ordinal));
    }

    [Fact]
    public void OneJobOnAPinnedRunnerWithATimeoutInTheMaintenanceEnvironment()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        WorkflowText.Jobs(lines).Select(job => job.Id).ToList().ShouldBe(["run"]);

        var job = TheJob();
        job.Lines.ShouldContain("    name: daily maintenance");
        job.Lines.ShouldContain("    runs-on: ubuntu-24.04");
        job.Lines.ShouldContain("    timeout-minutes: 20");
        job.Lines.Where(line => line.TrimStart().StartsWith("if:", StringComparison.Ordinal)).Select(line => line.Trim()).ToList()
            .ShouldBe(["if: github.ref == 'refs/heads/main'"], "The only condition is the branch guard: an accidental Run workflow from another branch must not read MAINTENANCE_KEY, and the daily schedule always runs on main.");
        lines.Where(line => line.TrimStart().StartsWith("environment:", StringComparison.Ordinal)).ToList()
            .ShouldBe(["    environment: maintenance"], "14 D-79: the job runs in the main-only maintenance environment and no other; the owner gives it no reviewer, which would hold every cron run (Pitfall 17).");
        lines.ShouldNotContain(line => line.Contains("production", StringComparison.Ordinal), "The production environment's reviewer would hold every cron run.");
    }

    [Fact]
    public void RunsOneAfterAnotherAndNeverCancels()
    {
        WorkflowText.Section(WorkflowText.Lines(WorkflowPath), "concurrency").Select(line => line.Trim()).ToList()
            .ShouldBe(["group: maintenance", "cancel-in-progress: false"], "Pressing Run now twice runs the two one after the other, and a running call is never cancelled.");
    }

    [Fact]
    public void UsesOnlyTheApprovedCheckoutAndSetupNode()
    {
        var job = TheJob();
        WorkflowText.StepNames(job.Lines).ShouldBe(["checkout", "setup node", "run maintenance"]);

        var uses = WorkflowText.UsesValues(job.Lines);
        uses.Count.ShouldBe(2);
        uses[0].ShouldStartWith("actions/checkout@");
        uses[1].ShouldStartWith("actions/setup-node@");

        var steps = WorkflowText.Steps(job.Lines);
        steps[0].Select(line => line.Trim()).ShouldContain("persist-credentials: false");
        var node = steps[1].Select(line => line.Trim()).ToList();
        node.ShouldContain("node-version: \"24.21.0\"");
        node.ShouldNotContain(line => line.StartsWith("cache", StringComparison.Ordinal), "The script uses Node built-ins only, so no npm package is installed or cached.");
    }

    [Fact]
    public void TheKeyAndTheSiteReachTheScriptThroughEnvOnly()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        // The job id is also "run", so the run lines are read from the steps only.
        var steps = WorkflowText.Steps(TheJob().Lines);
        steps.SelectMany(WorkflowText.RunBlocks).ToList().ShouldBe(["node web/scripts/maintenance.mjs"], "The job has one run line, the script.");

        var step = steps.Single(candidate => WorkflowText.StepName(candidate) == "run maintenance");
        WorkflowText.Section(step, "env").Select(line => line.Trim()).ToList()
            .ShouldBe([KeyEntry, SiteEntry], "The key and the origin are env entries of the run step, nothing else (T-09-54, T-09-55).");

        lines.Where(line => line.Contains("${{", StringComparison.Ordinal)).Select(line => line.Trim()).ToList()
            .ShouldBe([KeyEntry, SiteEntry], "No other expression appears anywhere in the file.");
        lines.Where(line => line.Contains("secrets.", StringComparison.Ordinal)).Select(line => line.Trim()).ToList()
            .ShouldBe([KeyEntry], "MAINTENANCE_KEY is the only secret the workflow reads.");
    }

    [Fact]
    public void NoOtherWorkflowReadsTheMaintenanceKey()
    {
        var offenders = WorkflowText.Files()
            .Where(path => path != WorkflowPath)
            .Where(path => WorkflowText.Lines(path).Any(line => line.Contains("MAINTENANCE_KEY", StringComparison.Ordinal)))
            .ToList();

        offenders.ShouldBeEmpty("The maintenance key belongs to maintenance.yml alone (01 D-10, D-21).");
    }

    [Fact]
    public void TheScriptUsesBuiltInsOnly()
    {
        var code = ScriptLines().Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)).ToList();
        var imports = code.SelectMany(ImportsOf).ToList();

        imports.ShouldNotBeEmpty($"{ScriptPath} imports nothing, so the import reader is not working.");
        code.Where(CannotBeRead).ToList().ShouldBeEmpty($"{ScriptPath} has an import or require the guard cannot read, so it cannot vouch for it.");
        imports.Where(module => !module.StartsWith("node:", StringComparison.Ordinal)).ToList()
            .ShouldBeEmpty($"{ScriptPath} runs without npm ci, so it may import only node: built-ins (T-09-SC).");
    }

    [Theory]
    [InlineData("import { appendFileSync } from 'node:fs';", "node:fs")]
    [InlineData("import path from \"left-pad\";", "left-pad")]
    [InlineData("} from \"left-pad\";", "left-pad")]
    [InlineData("import 'left-pad';", "left-pad")]
    [InlineData("const lib = await import(`left-pad`);", "left-pad")]
    [InlineData("const lib = await import(\"left-pad\");", "left-pad")]
    [InlineData("const lib = require(\"left-pad\");", "left-pad")]
    [InlineData("const lib = require('left-pad');", "left-pad")]
    public void TheImportReaderSeesEveryQuoteStyle(string line, string module)
    {
        ImportsOf(line).ShouldBe([module]);
        CannotBeRead(line).ShouldBeFalse();
    }

    [Theory]
    [InlineData("const lib = await import(name);")]
    [InlineData("const lib = require(name);")]
    [InlineData("import lib from name;")]
    public void AnImportTheReaderCannotParseIsFlaggedNotIgnored(string line)
    {
        ImportsOf(line).ShouldBeEmpty();
        CannotBeRead(line).ShouldBeTrue();
    }

    [Theory]
    [InlineData("const here = fileURLToPath(import.meta.url);")]
    [InlineData("import {")]
    [InlineData("  const important = 1;")]
    public void LinesThatLoadNothingAreNotFlagged(string line)
    {
        ImportsOf(line).ShouldBeEmpty();
        CannotBeRead(line).ShouldBeFalse();
    }

    [Fact]
    public void TheRunbooksDescribeTheWorkflow()
    {
        var runbook = string.Join('\n', WorkflowText.Lines(RunbookPath));
        foreach (var phrase in new[] { "17 19 * * *", "Run now", "60 days", "delayed", "red run", "MAINTENANCE_KEY", "SITE_ORIGIN", "maintenance environment", "Deployment branches" })
        {
            runbook.ShouldContain(phrase, Case.Sensitive, $"{RunbookPath} must explain: {phrase}.");
        }

        var guide = string.Join('\n', WorkflowText.Lines(CiGuidePath));
        foreach (var phrase in new[] { "maintenance.yml", "daily maintenance", "run maintenance" })
        {
            guide.ShouldContain(phrase, Case.Sensitive, $"{CiGuidePath} must describe the maintenance workflow: {phrase}.");
        }
    }

    private static WorkflowJob TheJob()
    {
        var job = WorkflowText.Jobs(WorkflowText.Lines(WorkflowPath)).SingleOrDefault(candidate => candidate.Id == "run");
        job.ShouldNotBeNull("maintenance.yml needs a job with the id run.");
        return job;
    }

    private static IEnumerable<string> ImportsOf(string line) => ModuleReference.Matches(line).Select(match => match.Groups["module"].Value);

    private static bool CannotBeRead(string line)
    {
        if (ImportsOf(line).Any())
        {
            return false;
        }

        var text = line.TrimStart();
        var staticImport = text.StartsWith("import ", StringComparison.Ordinal) && !text.StartsWith("import {", StringComparison.Ordinal) && !text.EndsWith('{');
        return staticImport || DynamicLoad.IsMatch(line);
    }

    private static string[] ScriptLines() => File.ReadAllLines(RepoRoot.PathOf(ScriptPath));

    private static int IndentOf(string line) => line.Length - line.TrimStart(' ').Length;
}
