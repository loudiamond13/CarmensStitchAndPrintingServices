using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// OPS-02 rules over every file in .github/workflows: SHA pins, empty default permissions, timeouts, no injection
/// sinks, triggers and the order of the gate steps (threats T-03-01 to T-03-06).
/// </summary>
public sealed partial class CiWorkflowTests
{
    private const string CiPath = ".github/workflows/ci.yml";
    private const string WeeklyPath = ".github/workflows/weekly.yml";
    private const string DeployPath = ".github/workflows/deploy.yml";
    private const string MaintenancePath = ".github/workflows/maintenance.yml";
    private const string CiGuide = "docs/operations/ci.md";
    private const string BranchRulesGuide = "docs/operations/branch-rules.md";
    private const string DevelopmentGuide = "docs/development.md";

    // The one secret reference allowed outside deploy.yml, as the exact env line (owner rulings 01 D-10 and 09 D-21, 2026-10-31).
    private const string MaintenanceKeyLine = "MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }}";

    // Owner-approved actions (plan 03-01 Task 1, 2026-10-15; PR #30 updates 2026-11-26, PR #40 updates 2026-12-10): "owner/repo@commit" to its version comment.
    private static readonly Dictionary<string, string> ApprovedActions = new(StringComparer.Ordinal)
    {
        ["actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1"] = "v7.0.1",
        ["actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73"] = "v6.1.0",
        ["actions/setup-node@949feb2413d6458794dcd2491c4babbbce0c15c1"] = "v7.1.0",
        ["actions/cache@55cc8345863c7cc4c66a329aec7e433d2d1c52a9"] = "v6.1.0",
        ["actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9"] = "v7.0.2",
        ["zizmorcore/zizmor-action@1b4550e929643b8b26a62303c6bd64814271a4f1"] = "v0.9.2",

        // Owner-approved 2026-10-16 (quick task 261016-pub): CodeQL (init and analyze only) and dependency review.
        ["github/codeql-action/init@915412ff23e8b7659517e607487dbeae018f2934"] = "v4.39.5",
        ["github/codeql-action/analyze@915412ff23e8b7659517e607487dbeae018f2934"] = "v4.39.5",
        ["actions/dependency-review-action@bbc44d14a204704ccc493733616cd1e93a0321ec"] = "v5.0.1",
    };

    private static readonly string[] PinnedRunners = ["ubuntu-24.04", "windows-2025"];

    // OPS-02 order of every step in the gate job (stage digit first, then the step).
    private static readonly string[] RequiredGateSteps =
    [
        "1 restore (locked)",
        "1 npm ci",
        "1 audits",
        "2 build",
        "2 format check",
        "3 unit tests",
        "3 integration tests",
        "3 architecture tests",
        "4 web typecheck",
        "4 web lint",
        "4 web prettier",
        "4 web e2e build",
        "4 web vitest + coverage",
        "4 openapi types check",
        "5 web build",
        "5 web budget build",
        "5 sql container",
        "5 test secrets",
        "5 playwright browsers",
        "5 playwright browsers all engines",
        "5 playwright",
        "5 playwright all engines",
        "5 lighthouse",
        "6 coverage gate",
        "6 web licenses",
        "6 web notices",
        "6 nuget licenses + notices",
        "7 package web build",
        "7 package publish",
        "7 package migrations script",
        "7 package check",
        "7 package secret scan",
        "7 package upload",
    ];

    // Each detector is paired with a sample it must catch, so a broken pattern cannot pass silently.
    private static readonly (Regex Pattern, string Sample)[] RunSinkDetectors =
    [
        (EventExpression(), "echo ${{ github.event.pull_request.title }}"),
        (InputsExpression(), "echo ${{ inputs.target }}"),
        (HeadRefExpression(), "git checkout ${{ github.head_ref }}"),
    ];

    [Fact]
    public void WorkflowFilesExistAndAreAllYml()
    {
        WorkflowText.Files().ShouldContain(CiPath, "ci.yml is the OPS-02 gate and must exist.");
        WorkflowText.UnreadFiles().ShouldBeEmpty("Use the .yml extension only; these tests read no other workflow file.");
    }

    [Fact]
    public void EveryUsesIsAnApprovedShaPin()
    {
        WorkflowText.Files().ShouldNotBeEmpty();

        var offenders = WorkflowText.Files()
            .SelectMany(path => WorkflowText.UsesValues(WorkflowText.Lines(path))
                .Where(value => !IsApprovedPin(value))
                .Select(value => $"{path}: {value}"))
            .ToList();

        offenders.ShouldBeEmpty("Every uses: must be a local workflow or an owner-approved owner/repo@<40-hex sha> # vX.Y.Z (T-03-01).");
    }

    [Fact]
    public void PinDetectorCatchesLooseAndUnapprovedReferences()
    {
        IsApprovedPin("actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1").ShouldBeTrue();
        IsApprovedPin("./.github/workflows/reusable.yml").ShouldBeTrue();
        IsApprovedPin("./.github/workflows/reusable.yml # zizmor: ignore[self-repository] actionlint rejects the $/ form").ShouldBeTrue();
        IsApprovedPin("./.github/workflows/reusable.yml # zizmor: ignore[unpinned-uses] x").ShouldBeFalse();

        IsApprovedPin("actions/checkout@v7").ShouldBeFalse();
        IsApprovedPin("actions/checkout@main").ShouldBeFalse();
        IsApprovedPin("actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1").ShouldBeFalse();
        IsApprovedPin("actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.2").ShouldBeFalse();
        IsApprovedPin("actions/checkout@3D3C42E5AAC5BA805825DA76410C181273BA90B1 # v7.0.1").ShouldBeFalse();
        IsApprovedPin("evil/action@0123456789abcdef0123456789abcdef01234567 # v1.0.0").ShouldBeFalse();
        IsApprovedPin("docker://alpine:3.20").ShouldBeFalse();

        IsApprovedPin("github/codeql-action/init@915412ff23e8b7659517e607487dbeae018f2934 # v4.39.5").ShouldBeTrue();
        IsApprovedPin("github/codeql-action/analyze@915412ff23e8b7659517e607487dbeae018f2934 # v4.39.5").ShouldBeTrue();
        IsApprovedPin("actions/dependency-review-action@bbc44d14a204704ccc493733616cd1e93a0321ec # v5.0.1").ShouldBeTrue();

        IsApprovedPin("github/codeql-action/init@915412ff23e8b7659517e607487dbeae018f2934 # v4.39.4").ShouldBeFalse();
        IsApprovedPin("github/codeql-action/init@2892aa5e19bbd11bc0cff5427e3b750a04d9e3c2 # v4.38.2").ShouldBeFalse();
        IsApprovedPin("github/codeql-action/init@88585263c0627ee42c0e1c5143a112c8d6f4aa18 # v4.38.2").ShouldBeFalse();
        IsApprovedPin("github/codeql-action/init@v4").ShouldBeFalse();
        IsApprovedPin("github/codeql-action/upload-sarif@915412ff23e8b7659517e607487dbeae018f2934 # v4.39.5").ShouldBeFalse();
        IsApprovedPin("github/codeql-action/autobuild@915412ff23e8b7659517e607487dbeae018f2934 # v4.39.5").ShouldBeFalse();
        IsApprovedPin("actions/dependency-review-action@a1d282b36b6f3519aa1f3fc636f609c47dddb294 # v5.0.1").ShouldBeFalse();
        IsApprovedPin("actions/dependency-review-action@33d7b85da1a04171e211befe2c739303b9a4c066 # v5.0.0").ShouldBeFalse();
    }

    [Fact]
    public void TopLevelPermissionsAreEmpty()
    {
        WorkflowText.Files().ShouldNotBeEmpty();

        var offenders = WorkflowText.Files()
            .Where(path => !WorkflowText.Lines(path).Any(line => line.TrimEnd() == "permissions: {}"))
            .ToList();

        offenders.ShouldBeEmpty("Every workflow starts from no token permissions: top-level permissions: {} (T-03-02).");
    }

    [Fact]
    public void NoWorkflowGrantsBroadPermissions()
    {
        var offenders = WorkflowText.Files()
            .SelectMany(path => WorkflowText.Lines(path)
                .Where(line => BroadPermission().IsMatch(line))
                .Select(line => $"{path}: {line.Trim()}"))
            .ToList();

        offenders.ShouldBeEmpty("read-all and write-all are not allowed; name the single scope a job needs (T-03-02).");
    }

    [Fact]
    public void CiJobsNeverGrantWrite()
    {
        var jobs = WorkflowText.Jobs(WorkflowText.Lines(CiPath));
        jobs.ShouldNotBeEmpty();

        var offenders = jobs
            .SelectMany(job => WorkflowText.Section(job.Lines, "permissions")
                .Where(line => line.TrimEnd().EndsWith(": write", StringComparison.Ordinal))
                .Select(line => $"{job.Id}: {line.Trim()}"))
            .ToList();

        offenders.ShouldBeEmpty("CI only reads the repository (T-03-02).");
    }

    [Fact]
    public void EveryJobHasATimeout()
    {
        WorkflowText.Files().ShouldNotBeEmpty();

        var offenders = WorkflowText.Files()
            .SelectMany(path => WorkflowText.Jobs(WorkflowText.Lines(path))
                .Where(job => !job.Lines.Any(line => JobUses().IsMatch(line)))
                .Where(job => !job.Lines.Any(line => JobTimeout().IsMatch(line)))
                .Select(job => $"{path}: {job.Id}"))
            .ToList();

        offenders.ShouldBeEmpty("Every job sets timeout-minutes so a hang cannot burn the free minutes (T-03-06).");
    }

    [Fact]
    public void CheckoutNeverPersistsCredentials()
    {
        var checkouts = WorkflowText.Files()
            .SelectMany(path => WorkflowText.Jobs(WorkflowText.Lines(path))
                .SelectMany(job => WorkflowText.Steps(job.Lines).Select(step => (Location: $"{path}: {job.Id}", Step: step))))
            .Where(item => item.Step.Any(line => UsesKey().IsMatch(line) && line.Contains("actions/checkout@", StringComparison.Ordinal)))
            .ToList();

        checkouts.ShouldNotBeEmpty();

        var offenders = checkouts
            .Where(item => !item.Step.Any(line => line.Trim() == "persist-credentials: false"))
            .Select(item => item.Location)
            .ToList();

        offenders.ShouldBeEmpty("Every actions/checkout sets persist-credentials: false (T-03-03).");
    }

    [Fact]
    public void RunnersArePinned()
    {
        var runners = WorkflowText.Files()
            .SelectMany(path => WorkflowText.Lines(path)
                .Select(line => RunsOn().Match(line))
                .Where(match => match.Success)
                .Select(match => (Path: path, Runner: match.Groups["runner"].Value)))
            .ToList();

        runners.ShouldNotBeEmpty();

        var offenders = runners
            .Where(item => !PinnedRunners.Contains(item.Runner, StringComparer.Ordinal))
            .Select(item => $"{item.Path}: {item.Runner}")
            .ToList();

        offenders.ShouldBeEmpty("Runner labels are ubuntu-24.04 or windows-2025, never a moving label.");
    }

    [Fact]
    public void NoWorkflowUsesPullRequestTarget()
    {
        WorkflowText.Files().ShouldNotBeEmpty();

        var offenders = WorkflowText.Files()
            .Where(path => WorkflowText.Lines(path).Any(line => PullRequestTarget().IsMatch(line)))
            .ToList();

        offenders.ShouldBeEmpty("pull_request_target would run PR code with secrets (T-03-05).");
        PullRequestTarget().IsMatch("  pull_request_target:").ShouldBeTrue();
    }

    [Fact]
    public void RunDetectorsCatchTheirSamples()
    {
        foreach (var (pattern, sample) in RunSinkDetectors)
        {
            pattern.IsMatch(sample).ShouldBeTrue($"The detector {pattern} must catch: {sample}");
        }
    }

    [Fact]
    public void NoExpressionSinkInRun()
    {
        WorkflowText.Files().ShouldNotBeEmpty();

        var offenders = WorkflowText.Files()
            .SelectMany(path => WorkflowText.RunBlocks(WorkflowText.Lines(path))
                .Where(block => RunSinkDetectors.Any(detector => detector.Pattern.IsMatch(block)))
                .Select(block => $"{path}: {block}"))
            .ToList();

        offenders.ShouldBeEmpty("Event data reaches scripts through env: only, never inside run: (CWE-77, T-03-04).");
    }

    [Fact]
    public void CiTriggersAndConcurrency()
    {
        var lines = WorkflowText.Lines(CiPath);
        var triggers = WorkflowText.Section(lines, "on");
        var pullRequest = WorkflowText.Section(triggers, "pull_request").Select(line => line.Trim()).ToList();
        var push = WorkflowText.Section(triggers, "push").Select(line => line.Trim()).ToList();

        pullRequest.ShouldContain("branches: [main]");
        pullRequest.ShouldContain("types: [opened, synchronize, reopened, ready_for_review]");
        push.ShouldContain("branches: [main]");
        triggers.Any(line => line.TrimEnd() == "  workflow_dispatch:").ShouldBeTrue("ci.yml needs workflow_dispatch.");
        triggers.Any(line => PathFilter().IsMatch(line)).ShouldBeFalse("A path filter would skip the workflow and report no check.");

        var concurrency = WorkflowText.Section(lines, "concurrency").Select(line => line.Trim()).ToList();
        concurrency.ShouldContain("group: ci-${{ github.workflow }}-${{ github.event.pull_request.number || github.sha }}");
        concurrency.ShouldContain("cancel-in-progress: ${{ github.event_name == 'pull_request' }}");
    }

    [Fact]
    public void GateCheckNameCarriesTheMode()
    {
        var gate = GateJob();

        gate.Lines.Select(line => line.Trim()).ShouldContain("name: gate (${{ needs.classify.outputs.mode }})");
        gate.Lines.Select(line => line.Trim()).ShouldContain("needs: classify");
        gate.Lines.Select(line => line.Trim()).ShouldContain("runs-on: ubuntu-24.04");
    }

    // The ruleset requires this one name. It must pass for a full or docs run (and the package run on main) only, so a
    // docs-only pull request can merge, a draft cannot, and a skipped or failed gate never counts as success. A full run
    // also needs the legacy tests job to succeed (16 D-116).
    [Fact]
    public void GateResultJobIsTheRequiredCheck()
    {
        var result = JobById("result");
        var lines = result.Lines.Select(line => line.Trim()).ToList();

        lines.ShouldContain("name: gate result");
        lines.ShouldContain("needs: [classify, gate, legacy]");
        lines.ShouldContain("if: ${{ always() }}", "The result runs even when the gate failed or was skipped, so it can report that.");
        lines.ShouldContain("runs-on: ubuntu-24.04");
        lines.ShouldContain("permissions: {}");
        lines.ShouldNotContain(line => line.StartsWith("uses:", StringComparison.Ordinal), "The result job runs no third-party code.");

        var step = WorkflowText.Steps(result.Lines).Single().Select(line => line.Trim()).ToList();
        step.ShouldContain("MODE: ${{ needs.classify.outputs.mode }}", "Event and job data reach the script through env only (CWE-77).");
        step.ShouldContain("GATE: ${{ needs.gate.result }}");
        step.ShouldContain("LEGACY: ${{ needs.legacy.result }}", "The required check must not pass while the legacy tests failed or never ran.");

        var script = string.Join('\n', step);
        script.ShouldContain("case \"${MODE}:${GATE}:${LEGACY}\" in");
        script.ShouldContain("full:success:success|docs:success:skipped|package:success:skipped)");
        script.ShouldNotContain("fast:", Case.Sensitive, "A draft run never satisfies the required check.");
        script.ShouldContain("legacy tests '${LEGACY}'", Case.Sensitive, "The failing log line names the legacy tests result.");
        script.ShouldContain("exit 1");
    }

    // The exact case block is pinned, so one extra pass pattern (for example full:success:*) cannot be added unseen (16 D-121).
    [Fact]
    public void GateResultCaseBlockIsPinnedExactly()
    {
        var script = WorkflowText.RunBlocks(WorkflowText.Steps(JobById("result").Lines).Single()).Single();

        script.ShouldBe(
            "case \"${MODE}:${GATE}:${LEGACY}\" in\n"
            + "full:success:success|docs:success:skipped|package:success:skipped)\n"
            + "echo \"gate result: ${MODE} gate succeeded\"\n"
            + ";;\n"
            + "*)\n"
            + "echo \"gate result: not mergeable (mode '${MODE}', gate '${GATE}', legacy tests '${LEGACY}')\"\n"
            + "exit 1\n"
            + ";;\n"
            + "esac",
            "The result script has one pass pattern and a catch-all that fails (16 D-121).");
    }

    [Fact]
    public void GateKeepsOneNamePerModeAndNeverNamesItselfLikeTheResult()
    {
        // ci-classify accepts only a run named exactly "gate (full)" as proof of a full run (Pattern 9), so the result
        // job must never share that name and the gate job must keep the mode in its name.
        JobById("result").Lines.Select(line => line.Trim()).ShouldNotContain("name: gate (full)");
        GateJob().Lines.Select(line => line.Trim()).ShouldContain("name: gate (${{ needs.classify.outputs.mode }})");
    }

    [Fact]
    public void GateStepsFollowOpsOrder()
    {
        var names = WorkflowText.StepNames(GateJob().Lines);

        var stages = names
            .Select(name => StageDigit().Match(name))
            .Where(match => match.Success)
            .Select(match => int.Parse(match.Groups["stage"].Value, System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
        stages.ShouldBe([.. stages.Order()], "Stage digits in step names must never decrease.");

        var positions = RequiredGateSteps.Select(name => names.ToList().IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A required gate step is missing from the gate job.");
        positions.ShouldBe([.. positions.Order()], "The gate steps must run in the OPS-02 order.");
    }

    [Fact]
    public void IntegrationTestsRunOnlyInFullModeAgainstTheContainer()
    {
        var step = WorkflowText.Steps(GateJob().Lines)
            .Single(candidate => WorkflowText.StepName(candidate) == "3 integration tests")
            .Select(line => line.Trim())
            .ToList();

        step.ShouldContain("if: needs.classify.outputs.mode == 'full'");
        step.ShouldContain("CSPS_TEST_SQL: container");
    }

    [Fact]
    public void IntegrationTestsRunTheInfrastructureAndServerProjects()
    {
        var run = WorkflowText.RunBlocks(JobStep(GateJob(), "3 integration tests")).Single();

        run.ShouldBe(
            "dotnet test --project tests/Csps.Infrastructure.IntegrationTests --no-build\n"
            + "dotnet test --project tests/Csps.Server.IntegrationTests --no-build\n"
            + "dotnet test --project tests/Csps.CiMailbox.Tests --no-build",
            "The gate's integration step runs the Infrastructure, Server and CI mailbox tests, which need a database; the legacy projects have their own job (16 D-116).");
    }

    [Fact]
    public void EveryTestProjectOfTheSolutionRunsInOneCiJob()
    {
        var projects = SolutionTestProject().Matches(File.ReadAllText(RepoRoot.PathOf("Csps.slnx")))
            .Select(static match => match.Groups["project"].Value)
            .Where(static project => project is not ("Csps.Testing" or "Csps.Legacy.Testing"))
            .Order(StringComparer.Ordinal)
            .ToList();
        var run = WorkflowText.Jobs(WorkflowText.Lines(CiPath))
            .SelectMany(static job => WorkflowText.RunBlocks(job.Lines))
            .SelectMany(static block => TestedProject().Matches(block))
            .Select(static match => match.Groups["project"].Value)
            .Order(StringComparer.Ordinal)
            .ToList();

        projects.Count.ShouldBeGreaterThan(5, "The solution lists its test projects.");
        run.ShouldBe(projects, "Every test project runs once in ci.yml; the two shared helper projects hold no tests (16 D-119).");

        WorkflowText.Lines(CiPath).Select(static line => line.Trim()).Select(static line => line.StartsWith("run: ", StringComparison.Ordinal) ? line["run: ".Length..] : line)
            .Where(static line => line.Contains("dotnet test", StringComparison.Ordinal) && !line.StartsWith('#'))
            .ShouldAllBe(static line => PlainTestCall().IsMatch(line), "No filter or listing switch may leave tests out.");
        foreach (var name in new[] { "3 unit tests", "3 architecture tests" })
        {
            JobStep(GateJob(), name).Select(static line => line.Trim()).ShouldNotContain(static line => line.StartsWith("if:", StringComparison.Ordinal), $"The step '{name}' runs in every mode.");
        }
    }

    [GeneratedRegex(@"Path=""tests/[^/""]+/(?<project>[^/""]+)\.csproj""", RegexOptions.CultureInvariant)]
    private static partial Regex SolutionTestProject();

    [GeneratedRegex(@"^dotnet test --project tests/\S+ --no-build$", RegexOptions.CultureInvariant)]
    private static partial Regex PlainTestCall();

    [GeneratedRegex(@"dotnet test --project tests/(?<project>\S+)", RegexOptions.CultureInvariant)]
    private static partial Regex TestedProject();

    [Fact]
    public void GateRunsNoLegacyTestProject()
    {
        var offenders = GateJob().Lines
            .Select(line => line.Trim())
            .Where(line => line.Contains("tests/Csps.Legacy", StringComparison.Ordinal))
            .ToList();

        offenders.ShouldBeEmpty("A legacy test project must run once, in the legacy job, so the gate stays inside its time limit (16 D-116).");
    }

    [Fact]
    public void LegacyJobRunsOnlyInFullModeBesideTheGate()
    {
        var lines = JobById("legacy").Lines.Select(line => line.Trim()).ToList();

        lines.ShouldContain("name: legacy tests");
        lines.ShouldContain("needs: classify", "The legacy job starts with the gate, not after it.");
        lines.ShouldContain("if: needs.classify.outputs.mode == 'full'", "The legacy projects are part of the heavy suite, so they run in full mode only.");
        lines.ShouldContain("runs-on: ubuntu-24.04");
        lines.ShouldContain("timeout-minutes: 60", "A hung legacy test must not hold a runner for hours.");

        WorkflowText.Section(JobById("legacy").Lines, "permissions").Select(line => line.Trim()).ToList()
            .ShouldBe(["contents: read"], "The legacy job may read the repository and nothing else.");

        var env = WorkflowText.Section(JobById("legacy").Lines, "env").Select(line => line.Trim()).ToList();
        env.ShouldContain("DOTNET_NOLOGO: \"true\"");
        env.ShouldContain("DOTNET_CLI_TELEMETRY_OPTOUT: \"true\"");
        env.ShouldContain("CSPS_TEST_SQL: container", "The legacy tests start their own throwaway SQL Server container.");
    }

    [Fact]
    public void LegacyJobRunsTheThreeLegacyProjectsInOrder()
    {
        var legacy = JobById("legacy");

        WorkflowText.StepNames(legacy.Lines).ShouldBe(
            ["checkout", "setup dotnet", "cache nuget packages", "1 restore (locked)", "2 build", "3 legacy tests"]);

        WorkflowText.RunBlocks(JobStep(legacy, "1 restore (locked)")).Single()
            .ShouldBe("dotnet restore Csps.slnx --locked-mode");

        WorkflowText.RunBlocks(JobStep(legacy, "2 build")).Single().ShouldBe(
            "dotnet build tests/Csps.LegacyFitCheck.Tests --no-restore -tl:off\n"
            + "dotnet build tests/Csps.Legacy.Shared.Tests --no-restore -tl:off\n"
            + "dotnet build tests/Csps.LegacyMigration.Tests --no-restore -tl:off");

        WorkflowText.RunBlocks(JobStep(legacy, "3 legacy tests")).Single().ShouldBe(
            "dotnet test --project tests/Csps.LegacyFitCheck.Tests --no-build\n"
            + "dotnet test --project tests/Csps.Legacy.Shared.Tests --no-build\n"
            + "dotnet test --project tests/Csps.LegacyMigration.Tests --no-build");
    }

    [Fact]
    public void LegacyJobUsesTheGatePinsAndCache()
    {
        var legacy = JobById("legacy");

        foreach (var name in new[] { "checkout", "setup dotnet", "cache nuget packages" })
        {
            WorkflowText.UsesValues(JobStep(legacy, name)).ShouldBe(
                WorkflowText.UsesValues(JobStep(GateJob(), name)),
                $"The legacy job's '{name}' step uses the exact action commit the gate uses.");
        }

        // The legacy job ends first. With the gate's own key it would save a cache without the gate's runtime packs and tools.
        WorkflowText.Section(JobStep(legacy, "cache nuget packages"), "with").Select(line => line.Trim()).Where(static line => line.Length > 0).ToList()
            .ShouldBe(
            [
                "path: ~/.nuget/packages",
                "key: nuget-legacy-${{ runner.os }}-${{ hashFiles('**/packages.lock.json') }}",
                "restore-keys: |",
                "nuget-legacy-${{ runner.os }}-",
                "nuget-${{ runner.os }}-",
            ]);
        JobStep(GateJob(), "cache nuget packages").Select(line => line.Trim()).ShouldContain("key: nuget-${{ runner.os }}-${{ hashFiles('**/packages.lock.json') }}");

        JobStep(legacy, "checkout").Select(line => line.Trim()).ShouldContain("persist-credentials: false");
        JobStep(legacy, "setup dotnet").Select(line => line.Trim()).ShouldContain("global-json-file: global.json");

        legacy.Lines.ShouldNotContain(
            line => line.Contains("setup-node", StringComparison.Ordinal) || line.Contains("npm ", StringComparison.Ordinal),
            "The legacy tests need no Node.");
    }

    // A masked failure or a skipped step would let the required check pass without the tests (16 D-121).
    [Theory]
    [InlineData("gate")]
    [InlineData("legacy")]
    [InlineData("result")]
    public void NoGateJobMasksAFailure(string jobId)
    {
        JobById(jobId).Lines.ShouldNotContain(
            line => ContinueOnError().IsMatch(line),
            $"The {jobId} job must not set continue-on-error, at job level or in a step.");
    }

    [Fact]
    public void LegacyJobStepsAlwaysRunWithTheDefaultShell()
    {
        var legacy = JobById("legacy");

        foreach (var step in WorkflowText.Steps(legacy.Lines))
        {
            step.ShouldNotContain(
                line => StepIfKey().IsMatch(line),
                $"The legacy step '{WorkflowText.StepName(step)}' has no if key, so no step is skipped.");
        }

        legacy.Lines.ShouldNotContain(
            line => ShellKey().IsMatch(line) || DefaultsKey().IsMatch(line),
            "The legacy job keeps the default bash -e shell, so every dotnet test line decides the result.");
        JobById("result").Lines.ShouldNotContain(
            line => ShellKey().IsMatch(line) || DefaultsKey().IsMatch(line),
            "The result job keeps the default shell, so its case block decides the check.");
    }

    [Fact]
    public void BypassDetectorsCatchTheirSamples()
    {
        ContinueOnError().IsMatch("    continue-on-error: true").ShouldBeTrue();
        ContinueOnError().IsMatch("        continue-on-error: ${{ true }}").ShouldBeTrue();
        StepIfKey().IsMatch("        if: github.event_name == 'push'").ShouldBeTrue();
        StepIfKey().IsMatch("      - if: always()").ShouldBeTrue();
        StepIfKey().IsMatch("        run: echo if: no").ShouldBeFalse();
        ShellKey().IsMatch("        shell: bash {0}").ShouldBeTrue();
        ShellKey().IsMatch("      - shell: sh").ShouldBeTrue();
        DefaultsKey().IsMatch("    defaults:").ShouldBeTrue();
        ShellKey().IsMatch("        run: dotnet test --project tests/Csps.Legacy.Shared.Tests --no-build").ShouldBeFalse();
    }

    [Fact]
    public void OnlyTheGateJobHasAGateCheckName()
    {
        var names = WorkflowText.Jobs(WorkflowText.Lines(CiPath))
            .Where(job => job.Id != "gate")
            .Select(static job => (job.Id, Name: JobName(job.Lines)))
            .ToList();

        names.ShouldNotBeEmpty();
        names.Where(item => item.Name.StartsWith("name: gate (", StringComparison.Ordinal)).ShouldBeEmpty(
            "ci-classify and the merge gate take a check named 'gate (full)' as proof of a full run, so no other job may carry that form.");

        JobById("legacy").Lines.Select(line => line.Trim()).ShouldNotContain(
            line => line.StartsWith("name: gate", StringComparison.Ordinal),
            "The legacy job's name must never look like the gate's.");
    }

    // The job's own name: the "name:" line before its steps. A step or an action input may have a name of its own.
    private static string JobName(IEnumerable<string> lines)
    {
        var names = lines.Select(static line => line.Trim()).TakeWhile(static line => line != "steps:").Where(static line => line.StartsWith("name: ", StringComparison.Ordinal)).ToList();
        names.Count.ShouldBe(1, "Every job in ci.yml gives itself one name before its steps.");
        return names[0];
    }

    [Fact]
    public void TheJobNameReaderIgnoresNamesInsideSteps() =>
        JobName(["    name: some job", "    steps:", "      - name: upload", "        with:", "          name: some-report"]).ShouldBe("name: some job");

    [Fact]
    public void TheGuidesSayBothProofChecksComeFromOneCiRun()
    {
        foreach (var guide in new[] { CiGuide, BranchRulesGuide })
        {
            WorkflowText.Lines(guide).ShouldContain(line => line.Contains("Both must pass in the same CI run.", StringComparison.Ordinal), $"{guide} must say that gate (full) and legacy tests come from one CI run (16 D-123).");
        }
    }

    [Fact]
    public void ContainerImageMatchesTheFixture()
    {
        var fixture = ContainerImageLiteral().Match(File.ReadAllText(RepoRoot.PathOf("tests/Csps.Testing/SqlServerInstance.cs")));
        fixture.Success.ShouldBeTrue("SqlServerInstance.ContainerImage literal not found.");

        var offenders = WorkflowText.Files()
            .SelectMany(path => WorkflowText.Lines(path)
                .SelectMany(line => SqlImage().Matches(line).Select(match => match.Value))
                .Where(image => !string.Equals(image, fixture.Groups["image"].Value, StringComparison.Ordinal))
                .Select(image => $"{path}: {image}"))
            .ToList();

        offenders.ShouldBeEmpty("A workflow must use the same SQL Server image as the test fixture.");
    }

    [Fact]
    public void ClassifyUsesTheTestedScript()
    {
        var classify = JobById("classify");

        WorkflowText.Section(classify.Lines, "permissions").Select(line => line.Trim()).Order(StringComparer.Ordinal).ToList()
            .ShouldBe(["checks: read", "contents: read", "pull-requests: read"], customMessage: "classify reads the repository, pull requests and checks only (T-03-02).");

        var steps = WorkflowText.Steps(classify.Lines);

        var checkout = steps.Single(step => step.Any(line => line.Contains("actions/checkout@", StringComparison.Ordinal)))
            .Select(line => line.Trim()).ToList();
        checkout.ShouldContain("persist-credentials: false");
        checkout.ShouldContain("fetch-depth: 0", "The docs/fast diff and the proven-tree lookup need the full history.");

        steps.Single(step => step.Any(line => line.Contains("actions/setup-node@", StringComparison.Ordinal)))
            .Select(line => line.Trim()).ShouldContain("node-version: \"24.21.0\"");

        var script = steps.Single(step => step.Any(line => line.Trim() == "run: node web/scripts/ci-classify.mjs"))
            .Select(line => line.Trim()).ToList();
        foreach (var key in new[] { "GITHUB_EVENT_NAME", "PR_DRAFT", "BASE_SHA", "HEAD_SHA", "GH_TOKEN" })
        {
            script.ShouldContain(line => line.StartsWith(key + ": ${{ ", StringComparison.Ordinal), $"{key} must reach the classifier through env: (T-03-04).");
        }

        classify.Lines.Select(line => line.Trim()).ShouldContain("timeout-minutes: 5");
    }

    [Fact]
    public void ClassifierProofNamesTheGateAndLegacyJobs()
    {
        var script = WorkflowText.Lines("web/scripts/ci-classify.mjs").Select(line => line.Trim()).ToList();

        script.ShouldContain("const GATE_CHECK = 'gate (full)';", "The package proof reads the gate's check run by its exact name.");
        script.ShouldContain("const LEGACY_CHECK = 'legacy tests';", "The package proof also needs the legacy tests check run, by its exact name (16 D-117).");

        JobById("legacy").Lines.Select(line => line.Trim())
            .ShouldContain("name: legacy tests", "The check run name the classifier looks for is the legacy job's name.");
    }

    [Fact]
    public void CiGuideGivesEachCiJobItsRealLimit()
    {
        // The guide names each job by its check name; this map must cover exactly the jobs in ci.yml.
        var guideNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["classify"] = "classify",
            ["gate"] = "gate",
            ["legacy"] = "legacy tests",
            ["result"] = "gate result",
        };

        var jobs = WorkflowText.Jobs(WorkflowText.Lines(CiPath));
        jobs.Select(job => job.Id).Order(StringComparer.Ordinal).ToList()
            .ShouldBe([.. guideNames.Keys.Order(StringComparer.Ordinal)], "A new ci.yml job needs a guide name here and a limit in the guide.");

        var limitLine = WorkflowText.Lines(CiGuide)
            .Single(line => line.StartsWith("- **Runner and time limit:**", StringComparison.Ordinal) && line.Contains("`classify`", StringComparison.Ordinal));

        foreach (var job in jobs)
        {
            var timeout = job.Lines.Select(line => JobTimeout().Match(line)).Single(match => match.Success).Value.Trim()["timeout-minutes: ".Length..];
            limitLine.ShouldContain($"`{guideNames[job.Id]}` {timeout} minutes", Case.Sensitive, $"{CiGuide} must give the job '{job.Id}' its real limit of {timeout} minutes.");
        }
    }

    [Fact]
    public void CiGuideDescribesEveryLegacyJobStep()
    {
        var lines = WorkflowText.Lines(CiGuide);
        var start = lines.ToList().IndexOf("#### `legacy tests`");
        start.ShouldBeGreaterThanOrEqualTo(0, $"{CiGuide} needs the heading #### `legacy tests`.");

        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith("#### ", StringComparison.Ordinal)).ToList();
        foreach (var name in WorkflowText.StepNames(JobById("legacy").Lines))
        {
            section.ShouldContain(line => line.StartsWith($"| `{name}` |", StringComparison.Ordinal), $"{CiGuide} needs a table row for the legacy step '{name}'.");
        }
    }

    [Fact]
    public void CiGuideKeepsTheLegacyProjectsOutOfTheGateRow()
    {
        var row = WorkflowText.Lines(CiGuide).Single(line => line.StartsWith("| `3 integration tests` |", StringComparison.Ordinal));

        row.Contains("legacy", StringComparison.OrdinalIgnoreCase).ShouldBeFalse($"{CiGuide}: the gate's integration step row must not name a legacy project, because the legacy job runs them (16 D-116).");
    }

    [Fact]
    public void GuidesNameTheLegacyJobInTheResultRule()
    {
        WorkflowText.Lines(CiGuide).Single(line => line.StartsWith("| `report` |", StringComparison.Ordinal))
            .ShouldContain("`legacy tests`", Case.Sensitive, $"{CiGuide}: the gate result report row must say what the legacy tests result decides.");

        var rules = WorkflowText.Lines(BranchRulesGuide).ToList();
        var heading = rules.FindIndex(line => line.StartsWith("### Why the required check is", StringComparison.Ordinal));
        heading.ShouldBeGreaterThanOrEqualTo(0);
        string.Join('\n', rules.Skip(heading + 1).TakeWhile(line => !line.StartsWith('#')))
            .ShouldContain("`legacy tests`", Case.Sensitive, $"{BranchRulesGuide}: the section on the required check must name the legacy tests job.");

        var development = WorkflowText.Lines(DevelopmentGuide);
        development.ShouldContain(line => line.StartsWith("- **`legacy tests`**", StringComparison.Ordinal), $"{DevelopmentGuide} needs a bullet for the legacy tests job.");
        development.Single(line => line.StartsWith("- **GitHub's rules on `main`.**", StringComparison.Ordinal))
            .ShouldContain("`legacy tests`", Case.Sensitive, $"{DevelopmentGuide}: the GitHub rules bullet must name the legacy tests job.");
    }

    [Fact]
    public void GateHasRoomForTheFullSuiteButStillStopsAHang()
    {
        // The full gate passed 90 minutes on the Phase 13 branch (Playwright alone over 46), so 90 cancelled it mid-Playwright.
        GateJob().Lines.Select(line => line.Trim()).ShouldContain("timeout-minutes: 120");
    }

    [Fact]
    public void GateSetsUpNodeWithAnNpmCache()
    {
        var node = WorkflowText.Steps(GateJob().Lines)
            .Single(step => step.Any(line => line.Contains("actions/setup-node@", StringComparison.Ordinal)))
            .Select(line => line.Trim()).ToList();

        node.ShouldContain("node-version: \"24.21.0\"");
        node.ShouldContain("cache: npm");
        node.ShouldContain("web/package-lock.json");
        node.ShouldContain("tools/openapi-gen/package-lock.json");
    }

    [Fact]
    public void WebStageIsInTheFastPart()
    {
        var names = WorkflowText.StepNames(GateJob().Lines).ToList();
        string[] order =
        [
            "1 restore (locked)",
            "1 npm ci",
            "1 audits",
            "2 build",
            "3 architecture tests",
            "4 web typecheck",
            "4 web lint",
            "4 web prettier",
            "4 web e2e build",
            "4 web vitest + coverage",
            "4 openapi types check",
        ];
        var positions = order.Select(name => names.IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A web stage step is missing from the gate job.");
        positions.ShouldBe([.. positions.Order()], "The web stage steps must follow the OPS-02 order.");

        StepText("1 npm ci").ShouldContain("npm ci --prefix web");
        StepText("1 npm ci").ShouldContain("npm ci --prefix tools/openapi-gen");
        StepText("4 web typecheck").ShouldContain("npm --prefix web run typecheck");
        StepText("4 web lint").ShouldContain("npm --prefix web run lint");
        StepText("4 web prettier").ShouldContain("npm --prefix web run format:check");
        StepText("4 web e2e build").ShouldContain("npm --prefix web run build:e2e");
        StepText("4 web vitest + coverage").ShouldContain("npm --prefix web run test:coverage");
        StepText("4 openapi types check").ShouldContain("npm --prefix tools/openapi-gen run check");
        StepText("4 openapi types check").ShouldContain("npm --prefix tools/openapi-gen test");

        foreach (var name in order.Where(name => name[0] is '1' or '4'))
        {
            StepLines(name).ShouldNotContain(line => line.StartsWith("if:", StringComparison.Ordinal), $"{name} belongs to the fast part and has no mode condition.");
        }
    }

    [Fact]
    public void AuditsComeBeforeBuild()
    {
        var names = WorkflowText.StepNames(GateJob().Lines).ToList();
        names.IndexOf("1 audits").ShouldBeGreaterThanOrEqualTo(0);
        names.IndexOf("1 audits").ShouldBeLessThan(names.IndexOf("2 build"));

        // 07.1 D-46: the audit gate covers both npm trees and passes only owner-accepted advisories.
        StepText("1 audits").ShouldContain("npm --prefix web run audit:check");
        File.ReadAllText(RepoRoot.PathOf("web/package.json")).ShouldContain("\"audit:check\": \"node scripts/audit-gate.mjs\"");
        var gate = File.ReadAllText(RepoRoot.PathOf("web/scripts/audit-gate.mjs"));
        gate.ShouldContain("'tools', 'openapi-gen'");
        gate.ShouldContain("'audit', '--json'");
    }

    [Fact]
    public void GateRunsTheWholeOpsOrder()
    {
        var names = WorkflowText.StepNames(GateJob().Lines).ToList();

        RequiredGateSteps.ShouldAllBe(name => names.Contains(name), "Every OPS-02 step must be in the gate job.");

        var stages = names
            .Select(name => StageDigit().Match(name))
            .Where(match => match.Success)
            .Select(match => int.Parse(match.Groups["stage"].Value, System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
        stages.Distinct().Order().ToList().ShouldBe([1, 2, 3, 4, 5, 6, 7]);
        stages.ShouldBe([.. stages.Order()], "Stage digits in step names must never decrease.");
    }

    [Fact]
    public void WebScriptsKeepVerifyOrder()
    {
        var verify = File.ReadAllText(RepoRoot.PathOf("web/scripts/verify.mjs"));
        var stepsBlock = VerifySteps().Match(verify);
        stepsBlock.Success.ShouldBeTrue("The STEPS array was not found in web/scripts/verify.mjs.");
        var verifySteps = Regex.Matches(stepsBlock.Groups["steps"].Value, "'(?<script>[^']+)'")
            .Select(match => match.Groups["script"].Value)
            .ToList();
        verifySteps.ShouldNotBeEmpty();

        // Stage 7 rebuilds the web app on purpose (the budget build overwrites the output), so it is outside the verify order.
        var called = WorkflowText.Steps(GateJob().Lines)
            .Where(step => WorkflowText.StepName(step) is not { } name || !name.StartsWith("7 ", StringComparison.Ordinal))
            .SelectMany(step => WorkflowText.RunBlocks(step))
            .SelectMany(block => WebScript().Matches(block).Select(match => match.Groups["script"].Value))
            .Where(verifySteps.Contains)
            .ToList();

        called.ShouldBe(verifySteps, customMessage: "The gate runs the web scripts in the order of verify.mjs STEPS, each once.");
    }

    [Fact]
    public void E2eUsesChromiumAndPhone()
    {
        StepLines("5 playwright").ShouldContain(line => line.StartsWith("if:", StringComparison.Ordinal)
            && line.Contains("needs.classify.outputs.mode == 'full'", StringComparison.Ordinal)
            && line.Contains("!inputs.all-engines", StringComparison.Ordinal));
        StepText("5 playwright").ShouldContain("npm --prefix web run e2e -- --project chromium --project pixel --project chromium-service-worker");
        StepText("5 playwright").ShouldContain("CSPS_E2E_CONNECTION=");

        StepLines("5 playwright all engines").ShouldContain(line => line.StartsWith("if:", StringComparison.Ordinal)
            && line.Contains("needs.classify.outputs.mode == 'full'", StringComparison.Ordinal)
            && line.Contains("&& inputs.all-engines", StringComparison.Ordinal));
        StepText("5 playwright all engines").ShouldContain("npm --prefix web run e2e");
        StepText("5 playwright all engines").ShouldNotContain("--project");
        StepText("5 playwright all engines").ShouldContain("CSPS_E2E_CONNECTION=");
    }

    [Fact]
    public void ContainerIsLoopbackAndSecretIsGenerated()
    {
        var fixture = ContainerImageLiteral().Match(File.ReadAllText(RepoRoot.PathOf("tests/Csps.Testing/SqlServerInstance.cs")));
        fixture.Success.ShouldBeTrue();

        var container = StepText("5 sql container");
        container.ShouldContain("docker run");
        container.ShouldContain("127.0.0.1:1433:1433");
        container.ShouldContain(fixture.Groups["image"].Value);
        container.ShouldContain("openssl rand");
        container.ShouldContain("::add-mask::");
        container.ShouldContain("-e MSSQL_SA_PASSWORD ");
        container.ShouldContain("ACCEPT_EULA=Y");

        foreach (var path in WorkflowText.Files())
        {
            var lines = WorkflowText.Lines(path);
            lines.ShouldNotContain(line => PublishedPort().IsMatch(line), $"{path}: a published container port must bind 127.0.0.1 (T-03-41).");
            lines.ShouldNotContain(line => LiteralPassword().IsMatch(line), $"{path}: no literal password; it is generated in the run (T-03-41).");
        }

        LiteralPassword().IsMatch("MSSQL_SA_PASSWORD=hunter2").ShouldBeTrue();
        LiteralPassword().IsMatch("User Id=sa;Password=hunter2;").ShouldBeTrue();
        LiteralPassword().IsMatch("Password=${SQL_SA_PASSWORD};").ShouldBeFalse();
        PublishedPort().IsMatch("-p 1433:1433").ShouldBeTrue();
        PublishedPort().IsMatch("-p 127.0.0.1:1433:1433").ShouldBeFalse();
    }

    [Fact]
    public void HeavyStepsRunOnlyInFullMode()
    {
        var heavy = WorkflowText.Steps(GateJob().Lines)
            .Where(step => WorkflowText.StepName(step) is { } name
                && (name.StartsWith("5 ", StringComparison.Ordinal) || name.StartsWith("6 ", StringComparison.Ordinal)))
            .ToList();
        heavy.ShouldNotBeEmpty();

        var offenders = heavy
            .Where(step => !step.Any(line => line.Trim().StartsWith("if:", StringComparison.Ordinal)
                && line.Contains("needs.classify.outputs.mode == 'full'", StringComparison.Ordinal)))
            .Select(WorkflowText.StepName)
            .ToList();

        offenders.ShouldBeEmpty("Stage 5 and 6 steps run only in full mode (D-14).");
    }

    [Fact]
    public void FailureReportsAreUploadedForSevenDaysOnly()
    {
        var upload = WorkflowText.Steps(GateJob().Lines)
            .Single(step => WorkflowText.StepName(step) == "6 upload failure reports")
            .Select(line => line.Trim())
            .ToList();

        upload.ShouldContain(line => line.StartsWith("if: failure()", StringComparison.Ordinal));
        upload.ShouldContain("retention-days: 7");
        upload.ShouldContain("web/playwright-report");
        upload.ShouldContain("web/test-results");
        upload.ShouldNotContain(line => line.Contains("secrets", StringComparison.OrdinalIgnoreCase), "User-secrets are never uploaded (T-03-42).");
    }

    [Fact]
    public void PackagePipelineRunsBeforeTheMergeAndOnlyTheUploadWaitsForPush()
    {
        var package = PackageSteps();
        package.Count.ShouldBe(6, "Stage 7 is the six package steps (D-11).");

        bool InModes(IReadOnlyList<string> step) => step.Any(line => line.Trim().StartsWith("if:", StringComparison.Ordinal)
            && line.Contains("needs.classify.outputs.mode == 'full'", StringComparison.Ordinal)
            && line.Contains("needs.classify.outputs.mode == 'package'", StringComparison.Ordinal));
        bool OnlyOnPush(IReadOnlyList<string> step) => step.Any(line => line.Trim().StartsWith("if:", StringComparison.Ordinal)
            && line.Contains("github.event_name == 'push'", StringComparison.Ordinal));

        package.Where(step => !InModes(step)).Select(WorkflowText.StepName).ToList()
            .ShouldBeEmpty("Every package step runs only in full or package mode (D-11).");

        var uploads = package.Where(step => WorkflowText.StepName(step) == "7 package upload").ToList();
        uploads.Count.ShouldBe(1);
        OnlyOnPush(uploads[0]).ShouldBeTrue("Only the artifact upload (the handoff to deploy) waits for a push to main.");

        package.Where(step => WorkflowText.StepName(step) != "7 package upload" && OnlyOnPush(step))
            .Select(WorkflowText.StepName).ToList()
            .ShouldBeEmpty("Build, publish, migrations script, package check and secret scan must also run on a full pull request, so a failure shows before the merge (WR-06).");
    }

    [Fact]
    public void PackageStepsInOrder()
    {
        var names = WorkflowText.StepNames(GateJob().Lines).ToList();
        string[] order =
        [
            "6 nuget licenses + notices",
            "7 package web build",
            "7 package publish",
            "7 package migrations script",
            "7 package check",
            "7 package secret scan",
            "7 package upload",
        ];
        var positions = order.Select(name => names.IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A package step is missing from the gate job.");
        positions.ShouldBe([.. positions.Order()], "The package steps must follow the D-11 order.");

        StepText("7 package web build").ShouldContain("npm --prefix web run build");
        StepText("7 package publish").ShouldContain("dotnet publish src/Csps.Server -c Release -r win-x64 --self-contained true");
        StepText("7 package publish").ShouldContain("-o artifacts/package/site");
        StepText("7 package publish").ShouldNotContain("--self-contained false", Case.Sensitive, "The host runtime is 10.0.7, so the package carries its own (owner, 2026-10-16).");
        StepText("7 package publish").ShouldNotContain("--no-self-contained");
        StepText("7 package migrations script").ShouldContain("dotnet ef migrations script --idempotent");
        StepText("7 package migrations script").ShouldContain("--output artifacts/package/csps-migrations.sql");
        StepText("7 package check").ShouldContain("node web/scripts/package-check.mjs artifacts/package/site");
        StepText("7 package secret scan").ShouldContain("gitleaks dir artifacts/package");
        StepText("7 package secret scan").ShouldContain("--redact");

        var upload = StepLines("7 package upload");
        upload.ShouldContain(line => line.StartsWith("uses: actions/upload-artifact@", StringComparison.Ordinal));
        upload.ShouldContain("name: csps-package-${{ github.sha }}", "deploy.mjs findPackage downloads csps-package-<sha>.");
        upload.ShouldContain("path: artifacts/package", "The artifact holds site/ and csps-migrations.sql, the layout findPackage expects.");
        upload.ShouldContain("retention-days: 14");
        upload.ShouldContain("if-no-files-found: error");
    }

    // 14 D-103 (K-01): the staff worker kill switch comes from a repository variable, unset by default, and reaches the
    // package web build through env. The ZAP web build reads the same value (review IN-04), so the scan covers what ships.
    // The budget, e2e and Lighthouse builds never self-destroy.
    [Fact]
    public void KillSwitchReachesOnlyThePackageAndZapWebBuilds()
    {
        const string KillSwitchLine = "CSPS_PWA_SELF_DESTROY: ${{ vars.CSPS_PWA_SELF_DESTROY }}";
        const string ZapPath = ".github/workflows/zap.yml";

        var step = StepLines("7 package web build");
        step.ShouldContain("env:");
        step.ShouldContain(KillSwitchLine);
        step.ShouldContain("run: npm --prefix web run build");

        var zapJob = WorkflowText.Jobs(WorkflowText.Lines(ZapPath)).Single(job => job.Id == "zap-ci");
        var zapStep = WorkflowText.Steps(zapJob.Lines).Single(candidate => WorkflowText.StepName(candidate) == "web build")
            .Select(line => line.Trim()).ToList();
        zapStep.ShouldContain("env:");
        zapStep.ShouldContain(KillSwitchLine);
        zapStep.ShouldContain("npm --prefix web run build");

        var named = WorkflowText.Files()
            .SelectMany(path => WorkflowText.Lines(path)
                .Where(line => line.Contains("CSPS_PWA_SELF_DESTROY", StringComparison.Ordinal) && !line.TrimStart().StartsWith('#'))
                .Select(line => $"{path}: {line.Trim()}"))
            .Order(StringComparer.Ordinal)
            .ToList();

        named.ShouldBe(
            [$"{CiPath}: {KillSwitchLine}", $"{ZapPath}: {KillSwitchLine}"],
            "Only the CI package web build and the ZAP web build may set the kill switch.");
    }

    [Fact]
    public void PackageGitleaksMatchesHygiene()
    {
        const string HygienePath = ".github/workflows/hygiene.yml";
        var hygiene = string.Join('\n', WorkflowText.Lines(HygienePath));
        var ci = StepText("7 package secret scan");

        var hygieneUrl = GitleaksUrl().Match(hygiene);
        var hygieneSum = GitleaksSha256().Match(hygiene);
        hygieneUrl.Success.ShouldBeTrue("hygiene.yml downloads the pinned gitleaks tarball.");
        hygieneSum.Success.ShouldBeTrue("hygiene.yml checks the tarball with a SHA-256.");

        GitleaksUrl().Match(ci).Value.ShouldBe(hygieneUrl.Value, "The package scan uses the same tarball URL as the Hygiene scan (T-03-SC).");
        GitleaksSha256().Match(ci).Value.ShouldBe(hygieneSum.Value, "The package scan uses the same SHA-256 as the Hygiene scan (T-03-SC).");

        var check = ci.IndexOf("sha256sum -c", StringComparison.Ordinal);
        check.ShouldBeGreaterThanOrEqualTo(0, "The download is checked with sha256sum -c.");
        check.ShouldBeLessThan(ci.IndexOf("tar -xzf", StringComparison.Ordinal), "The tarball is checked before it is unpacked.");
        check.ShouldBeLessThan(ci.IndexOf("gitleaks dir", StringComparison.Ordinal), "The binary is checked before it runs.");
    }

    [Fact]
    public void NoWorkflowCarriesAProductionSecret()
    {
        // deploy.yml holds the deploy credentials (DeployWorkflowTests pins how it uses them). maintenance.yml may hold the
        // maintenance key on one exact line (MaintenanceWorkflowTests pins how it is used); nothing else is allowed.
        var offenders = WorkflowText.Files()
            .Where(path => path != DeployPath)
            .SelectMany(path => WorkflowText.Lines(path)
                .Where(line => ProductionSecret().IsMatch(line) && !IsTheMaintenanceKeyLine(path, line))
                .Select(line => $"{path}: {line.Trim()}"))
            .ToList();

        offenders.ShouldBeEmpty("CI uses only its own loopback container and holds no production secret or deploy credential (T-03-43).");
        WorkflowText.Files().ShouldContain(DeployPath, "The exemption above names the deploy workflow, which must exist.");
        WorkflowText.Files().ShouldContain(MaintenancePath, "The exemption above names the maintenance workflow, which must exist.");
    }

    [Fact]
    public void MaintenanceKeyExceptionIsExactlyOneLineInOneWorkflow()
    {
        IsTheMaintenanceKeyLine(MaintenancePath, "          MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }}").ShouldBeTrue();

        // The same line anywhere else, any other secret, and any other form of the key all stay forbidden.
        IsTheMaintenanceKeyLine(CiPath, "          MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }}").ShouldBeFalse();
        IsTheMaintenanceKeyLine(WeeklyPath, "          MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }}").ShouldBeFalse();
        IsTheMaintenanceKeyLine(MaintenancePath, "          OTHER_KEY: ${{ secrets.OTHER_KEY }}").ShouldBeFalse();
        IsTheMaintenanceKeyLine(MaintenancePath, "          WEBDEPLOY_PASSWORD: ${{ secrets.WEBDEPLOY_PASSWORD }}").ShouldBeFalse();
        IsTheMaintenanceKeyLine(MaintenancePath, "        run: echo ${{ secrets.MAINTENANCE_KEY }}").ShouldBeFalse();
        IsTheMaintenanceKeyLine(MaintenancePath, "          MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }} ${{ secrets.OTHER_KEY }}").ShouldBeFalse();
        IsTheMaintenanceKeyLine(MaintenancePath, "          OTHER: ${{ secrets.MAINTENANCE_KEY }}").ShouldBeFalse();

        // The detector the exception sits behind still flags each of these lines.
        ProductionSecret().IsMatch("          MAINTENANCE_KEY: ${{ secrets.MAINTENANCE_KEY }}").ShouldBeTrue();
        ProductionSecret().IsMatch("          OTHER_KEY: ${{ secrets.OTHER_KEY }}").ShouldBeTrue();
    }

    [Fact]
    public void WeeklyRunsAllEngines()
    {
        var lines = WorkflowText.Lines(WeeklyPath);
        lines.ShouldNotBeEmpty("weekly.yml is the D-15 all-engine run.");

        var triggers = WorkflowText.Section(lines, "on").Select(line => line.Trim()).ToList();
        triggers.ShouldContain("- cron: \"0 18 * * 0\"");
        triggers.ShouldContain("workflow_dispatch:");
        triggers.ShouldNotContain(line => line.StartsWith("pull_request", StringComparison.Ordinal) || line.StartsWith("push", StringComparison.Ordinal));

        // 14 D-02: the weekly run also calls the CI ZAP scan (ZapWorkflowTests pins that job).
        var jobs = WorkflowText.Jobs(lines);
        jobs.Select(candidate => candidate.Id).ToList().ShouldBe(["all-engines", "zap"]);

        var job = jobs[0].Lines.Select(line => line.Trim()).ToList();
        job.ShouldContain(line => line == "uses: ./.github/workflows/ci.yml" || line.StartsWith("uses: ./.github/workflows/ci.yml # zizmor: ignore[self-repository] ", StringComparison.Ordinal));
        WorkflowText.Section(jobs[0].Lines, "with").Select(line => line.Trim()).ShouldBe(["all-engines: true"], customMessage: "The weekly run passes all-engines and nothing else.");
        WorkflowText.Section(jobs[0].Lines, "permissions").Select(line => line.Trim()).Order(StringComparer.Ordinal).ToList()
            .ShouldBe(["checks: read", "contents: read", "pull-requests: read"], customMessage: "The caller grants what ci.yml's jobs ask for, and no more.");
    }

    [Fact]
    public void CiAcceptsWorkflowCall()
    {
        var lines = WorkflowText.Lines(CiPath);
        var triggers = WorkflowText.Section(lines, "on");
        var call = WorkflowText.Section(triggers, "workflow_call").Select(line => line.Trim()).ToList();

        call.ShouldContain("all-engines:");
        call.ShouldContain("type: boolean");
        call.ShouldContain("default: false");

        var offenders = lines
            .Where(line => line.Contains("inputs.all-engines", StringComparison.Ordinal))
            .Where(line => !line.Trim().StartsWith("if:", StringComparison.Ordinal))
            .Select(line => line.Trim())
            .ToList();
        offenders.ShouldBeEmpty("inputs.all-engines is read only in if: conditions, never in a script (CWE-77).");
        lines.ShouldContain(line => line.Contains("inputs.all-engines", StringComparison.Ordinal));
    }

    private static WorkflowJob JobById(string id)
    {
        var job = WorkflowText.Jobs(WorkflowText.Lines(CiPath)).SingleOrDefault(candidate => candidate.Id == id);
        job.ShouldNotBeNull($"ci.yml needs a job with the id {id}.");
        return job;
    }

    private static IReadOnlyList<string> JobStep(WorkflowJob job, string name) =>
        WorkflowText.Steps(job.Lines).Single(step => WorkflowText.StepName(step) == name);

    private static List<string> StepLines(string name) =>
        WorkflowText.Steps(GateJob().Lines)
            .Single(step => WorkflowText.StepName(step) == name)
            .Select(line => line.Trim())
            .ToList();

    private static List<IReadOnlyList<string>> PackageSteps() =>
        WorkflowText.Steps(GateJob().Lines)
            .Where(step => WorkflowText.StepName(step) is { } name && name.StartsWith("7 ", StringComparison.Ordinal))
            .ToList();

    private static string StepText(string name) => string.Join('\n', StepLines(name));

    private static WorkflowJob GateJob()
    {
        var gate = WorkflowText.Jobs(WorkflowText.Lines(CiPath)).SingleOrDefault(job => job.Id == "gate");
        gate.ShouldNotBeNull("ci.yml needs a job with the id gate.");
        return gate;
    }

    private static bool IsTheMaintenanceKeyLine(string path, string line) =>
        path == MaintenancePath && line.Trim() == MaintenanceKeyLine;

    private static bool IsApprovedPin(string value)
    {
        if (LocalWorkflow().IsMatch(value))
        {
            return true;
        }

        var match = ShaPin().Match(value);
        return match.Success
            && ApprovedActions.TryGetValue(match.Groups["pin"].Value, out var version)
            && string.Equals(version, match.Groups["version"].Value, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^\./\.github/workflows/[A-Za-z0-9._-]+\.yml(?: # zizmor: ignore\[self-repository\] \S.*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex LocalWorkflow();

    [GeneratedRegex(@"^(?<pin>[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+(?:/[A-Za-z0-9_-]+)?@[0-9a-f]{40}) # (?<version>v\d+\.\d+\.\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex ShaPin();

    [GeneratedRegex(@"\b(?:read-all|write-all)\b", RegexOptions.CultureInvariant)]
    private static partial Regex BroadPermission();

    [GeneratedRegex(@"^    timeout-minutes: \d+\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex JobTimeout();

    [GeneratedRegex(@"^    uses:", RegexOptions.CultureInvariant)]
    private static partial Regex JobUses();

    [GeneratedRegex(@"^\s*(?:- )?uses:", RegexOptions.CultureInvariant)]
    private static partial Regex UsesKey();

    [GeneratedRegex(@"^\s*runs-on:\s*(?<runner>\S.*?)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex RunsOn();

    [GeneratedRegex(@"^[^#]*\bpull_request_target\b", RegexOptions.CultureInvariant)]
    private static partial Regex PullRequestTarget();

    [GeneratedRegex(@"\$\{\{\s*github\.event\b", RegexOptions.CultureInvariant)]
    private static partial Regex EventExpression();

    [GeneratedRegex(@"\$\{\{\s*inputs\.", RegexOptions.CultureInvariant)]
    private static partial Regex InputsExpression();

    [GeneratedRegex(@"\$\{\{\s*github\.head_ref\b", RegexOptions.CultureInvariant)]
    private static partial Regex HeadRefExpression();

    [GeneratedRegex(@"\bcontinue-on-error[""']?\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex ContinueOnError();

    [GeneratedRegex(@"^\s*(?:- )?[""']?if[""']?\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex StepIfKey();

    [GeneratedRegex(@"^\s*(?:- )?[""']?shell[""']?\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex ShellKey();

    [GeneratedRegex(@"^\s*(?:- )?[""']?defaults[""']?\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex DefaultsKey();

    [GeneratedRegex(@"^\s*paths(?:-ignore)?\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex PathFilter();

    [GeneratedRegex(@"STEPS\s*=\s*Object\.freeze\(\[(?<steps>[^\]]*)\]", RegexOptions.CultureInvariant)]
    private static partial Regex VerifySteps();

    [GeneratedRegex(@"npm --prefix web run (?<script>[A-Za-z0-9:_-]+)", RegexOptions.CultureInvariant)]
    private static partial Regex WebScript();

    [GeneratedRegex(@"(?:^|\s)-p\s+(?!127\.0\.0\.1:)\S*\d+:\d+", RegexOptions.CultureInvariant)]
    private static partial Regex PublishedPort();

    [GeneratedRegex(@"(?:MSSQL_SA_PASSWORD|\bPassword)=(?!\$|""\$)\S", RegexOptions.CultureInvariant)]
    private static partial Regex LiteralPassword();

    [GeneratedRegex(@"\$\{\{\s*secrets\.(?!GITHUB_TOKEN\b)|\b(?:MSDEPLOY|WEBDEPLOY|PRODUCTION)_\w*(?:SECRET|PASSWORD|TOKEN)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ProductionSecret();

    [GeneratedRegex(@"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz", RegexOptions.CultureInvariant)]
    private static partial Regex GitleaksUrl();

    [GeneratedRegex(@"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz", RegexOptions.CultureInvariant)]
    private static partial Regex GitleaksSha256();

    [GeneratedRegex(@"^(?<stage>[1-7]) ", RegexOptions.CultureInvariant)]
    private static partial Regex StageDigit();

    [GeneratedRegex("ContainerImage\\s*=\\s*\"(?<image>[^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex ContainerImageLiteral();

    [GeneratedRegex(@"mcr\.microsoft\.com/mssql/server:[^\s""']+", RegexOptions.CultureInvariant)]
    private static partial Regex SqlImage();
}
