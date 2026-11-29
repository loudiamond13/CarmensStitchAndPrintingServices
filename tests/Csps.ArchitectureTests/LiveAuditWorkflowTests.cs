using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// SEC-05 and PERF-07 rules for the owner-started live audit (14 D-01 (2), D-04, D-05, D-23, D-44): one workflow the owner
/// starts by hand, on main only, that reads the site address from the SITE_ORIGIN variable and looks at the live site
/// without changing anything (threats T-14-36 to T-14-38). The generic rules (SHA pins, timeouts, no event data in run:)
/// are in CiWorkflowTests and apply to live-audit.yml too. GitHub is the only place it runs, so these tests pin its shape.
/// </summary>
public sealed class LiveAuditWorkflowTests
{
    private const string WorkflowPath = ".github/workflows/live-audit.yml";
    private const string PlanPath = ".github/zap/live-plan.yaml";
    private const string ChecksPath = "web/scripts/live-checks.mjs";
    private const string LighthouseLivePath = "web/scripts/lighthouse-live.mjs";
    private const string HygienePath = ".github/workflows/hygiene.yml";
    private const string CiGuidePath = "docs/operations/ci.md";

    // 14 D-06: the one scanner user agent; the bot filter (AnalyticsBots) knows its OWASP-ZAP token.
    private const string ScannerUserAgent = "Mozilla/5.0 (compatible; OWASP-ZAP/2.17.0; CSPS security scan)";

    // 14 D-45: the owner-approved image (owner, 2026-11-27), by digest. A newer version needs a new owner yes.
    private const string ZapImage = "ghcr.io/zaproxy/zaproxy:2.17.0@sha256:9624669db72f54d86c4b46a7064518bd9bf79d8c61a4c31befa9923489f328af";

    private const string SiteEntry = "SITE_ORIGIN: ${{ vars.SITE_ORIGIN }}";
    private const string GitleaksUrl = "https://github.com/gitleaks/gitleaks/releases/download/";

    private static readonly Regex ActiveScanJob = new(@"activeScan", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex Expression = new(@"\$\{\{\s*(?<inner>.*?)\s*\}\}", RegexOptions.CultureInvariant);

    private static readonly Regex AnyUrl = new(@"https?://[^\s""'`]+", RegexOptions.CultureInvariant);

    [Fact]
    public void TheOnlyTriggerIsADispatchTheOwnerStarts()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        lines.ShouldNotBeEmpty($"{WorkflowPath} is the owner-started live audit (14 D-01 (2)) and must exist.");
        lines.ShouldContain(line => line.TrimEnd() == "name: Live audit");

        WorkflowText.Section(lines, "on").Select(line => line.Trim()).ToList()
            .ShouldBe(["workflow_dispatch:"], "14 D-01 (2): the owner presses Run workflow. No schedule, no push, no pull request, no call from another workflow.");
    }

    [Fact]
    public void TheTokenHasNoRightsAndTheJobOnlyReads()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        lines.ShouldContain("permissions: {}", "The token starts with no rights (T-03-02).");
        WorkflowText.Section(TheJob().Lines, "permissions").Select(line => line.Trim()).ToList()
            .ShouldBe(["contents: read"], "The audit reads the repository and nothing else.");
        lines.ShouldNotContain(line => line.Contains(": write", StringComparison.Ordinal), "No write permission anywhere (T-14-38).");
        lines.ShouldNotContain(line => line.Contains("gh issue", StringComparison.Ordinal) || line.TrimStart().StartsWith("issues:", StringComparison.Ordinal), "No GitHub issue writing.");
    }

    [Fact]
    public void OneJobOnMainOnlyOnAPinnedRunnerWithATimeoutAndNoEnvironment()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        WorkflowText.Jobs(lines).Select(job => job.Id).ToList().ShouldBe(["live-audit"]);

        var job = TheJob();
        var text = job.Lines.Select(line => line.Trim()).ToList();
        text.ShouldContain("name: live audit");
        text.ShouldContain("runs-on: ubuntu-24.04");
        text.ShouldContain("timeout-minutes: 40");
        job.Lines.Where(line => line.TrimStart().StartsWith("if:", StringComparison.Ordinal) && line.StartsWith("    if:", StringComparison.Ordinal)).Select(line => line.Trim()).ToList()
            .ShouldBe(["if: github.ref == 'refs/heads/main'"], "14 D-01 (2): another branch's copy of the workflow never scans the live site.");
        lines.ShouldNotContain(line => line.TrimStart().StartsWith("environment:", StringComparison.Ordinal), "No deploy environment: the audit holds no production secret.");
    }

    [Fact]
    public void RunsOneAtATimeAndNeverCancels()
    {
        WorkflowText.Section(WorkflowText.Lines(WorkflowPath), "concurrency").Select(line => line.Trim()).ToList()
            .ShouldBe(["group: live-audit", "cancel-in-progress: false"], "Two presses run one after the other, so two scans never hit the shared host together (T-14-36).");

        // IN-02: GitHub keeps one waiting run per group, so a third press replaces the waiting one. The guide says so.
        var guide = string.Join('\n', WorkflowText.Lines(CiGuidePath));
        guide.ShouldContain("a third press while one run is waiting replaces the waiting run", Case.Sensitive);
    }

    [Fact]
    public void TheSiteAddressComesOnlyFromTheVariableAndNoHostNameIsWritten()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        var code = lines.Where(line => !line.TrimStart().StartsWith('#')).ToList();

        lines.Where(line => line.Contains("vars.", StringComparison.Ordinal)).Select(line => line.Trim()).ToList()
            .ShouldBe([SiteEntry], "The variable is read once, as an env entry, and reaches every script through env only (CWE-77).");
        code.SelectMany(line => Expression.Matches(line).Select(match => match.Groups["inner"].Value))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList()
            .ShouldBe(["!cancelled()", "!cancelled() && steps.leaks.outcome == 'success'", "runner.temp", "vars.SITE_ORIGIN"], "No event data, input or secret expression appears in the file.");
        lines.ShouldNotContain(line => line.Contains("secrets.", StringComparison.Ordinal), "The live audit reads no secret (T-14-38).");

        // The one literal address is the pinned gitleaks download; no site, host or account name appears anywhere.
        code.SelectMany(line => AnyUrl.Matches(line).Select(match => match.Value))
            .ShouldAllBe(url => url.StartsWith(GitleaksUrl, StringComparison.Ordinal), "No host name is written in the repository (14 D-01 (2)).");
    }

    [Fact]
    public void NoStepSignsInOrHoldsACredential()
    {
        var code = WorkflowText.Lines(WorkflowPath).Where(line => !line.TrimStart().StartsWith('#')).ToList();
        code.ShouldNotContain(line => line.Contains("ZAP_AUTH_HEADER", StringComparison.Ordinal), "14 D-04: the live scan is signed out. Nothing sets ZAP_AUTH_HEADER_VALUE.");
        code.ShouldNotContain(line => line.Contains("Authorization", StringComparison.OrdinalIgnoreCase), "No sign-in header is sent to the live site.");
        code.ShouldNotContain(line => line.Contains("MAINTENANCE_KEY", StringComparison.Ordinal), "The maintenance key belongs to maintenance.yml alone.");
    }

    [Fact]
    public void StepsRunInTheAuditOrder()
    {
        var names = WorkflowText.StepNames(TheJob().Lines).ToList();
        string[] order =
        [
            "checkout",
            "setup node",
            "npm ci",
            "playwright chromium",
            "live checks",
            "lighthouse",
            "zap scan",
            "triage",
            "collect reports",
            "report secret scan",
            "upload report",
        ];

        var positions = order.Select(name => names.IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A step of the live audit job is missing.");
        positions.ShouldBe([.. positions.Order()], "The steps run in this order: checks, scan, triage, secret scan, upload.");

        var steps = WorkflowText.Steps(TheJob().Lines);
        Step(steps, "checkout").ShouldContain("persist-credentials: false");
        Step(steps, "setup node").ShouldContain("node-version: \"24.21.0\"");
        Step(steps, "npm ci").ShouldContain("run: npm ci --prefix web --ignore-scripts", "No package script runs on the runner (D-115).");
    }

    [Fact]
    public void TheExposureChecksRunTheScriptAgainstTheVariable()
    {
        var checks = Step(WorkflowText.Steps(TheJob().Lines), "live checks");
        checks.ShouldContain("run: node web/scripts/live-checks.mjs --origin \"$SITE_ORIGIN\"");

        // One failed audit never hides the others: every later step still runs, and the job still fails.
        foreach (var name in new[] { "lighthouse", "zap scan", "triage", "collect reports", "report secret scan" })
        {
            Step(WorkflowText.Steps(TheJob().Lines), name).ShouldContain("if: ${{ !cancelled() }}", $"{name} runs after an earlier failure too, so the owner gets every result in one run.");
        }
    }

    [Fact]
    public void LighthouseScoresTheSevenPagesOfTheVariableOriginOnTheApprovedBrowser()
    {
        var steps = WorkflowText.Steps(TheJob().Lines);

        var browser = Step(steps, "playwright chromium");
        browser.ShouldContain("run: node web/node_modules/@playwright/test/cli.js install --with-deps chromium", "The same pinned Playwright Chromium the CI Lighthouse gate uses, so the score does not move with the runner's own Chrome.");

        var lighthouse = Step(steps, "lighthouse");
        lighthouse.ShouldContain("run: node web/scripts/lighthouse-live.mjs --origin \"$SITE_ORIGIN\"");
        lighthouse.ShouldNotContain(line => line.Contains("lighthouse.mjs", StringComparison.Ordinal) && !line.Contains("lighthouse-live.mjs", StringComparison.Ordinal), "The CI Lighthouse run starts a local host; the live audit starts none.");
        lighthouse.ShouldNotContain(line => line.StartsWith("env:", StringComparison.Ordinal), "The browser path is found by the script, on its own child only.");

        var collect = string.Join('\n', Step(steps, "collect reports"));
        collect.ShouldContain("artifacts/lighthouse-live", Case.Sensitive, "The Lighthouse reports join the ZAP report, so one secret scan and one upload cover both.");
        collect.ShouldContain("$RUNNER_TEMP/zap-wrk/lighthouse", Case.Sensitive);
    }

    [Fact]
    public void TheScannerIsTheApprovedImageByDigestAndNoThirdPartyAction()
    {
        var lines = WorkflowText.Lines(WorkflowPath);
        var code = lines.Where(line => !line.TrimStart().StartsWith('#')).ToList();

        code.Select(line => line.Trim()).ShouldContain($"ZAP_IMAGE: {ZapImage}", "14 D-45: the one approved image, exactly as the owner approved it.");
        code.Where(line => line.Contains("zaproxy", StringComparison.OrdinalIgnoreCase)).ToList()
            .ShouldAllBe(line => line.Contains(ZapImage, StringComparison.Ordinal), "No other ZAP image or tag may appear (T-14-23).");
        WorkflowText.UsesValues(lines).ShouldNotContain(value => value.Contains("zap", StringComparison.OrdinalIgnoreCase), "No third-party ZAP action (T-14-23).");

        var scan = StepText("zap scan");
        scan.ShouldContain("docker run --rm");
        scan.ShouldContain("-e SITE_ORIGIN", Case.Sensitive, "The plan reads the address from the container's environment.");
        scan.ShouldContain("\"$ZAP_IMAGE\"");
        scan.ShouldContain("/zap/plan/live-plan.yaml");
        scan.ShouldContain("-cmd -autorun");
        scan.ShouldContain(":/zap/plan:ro", Case.Sensitive, "The plan folder is mounted read only.");
        scan.ShouldContain("chmod 777", Case.Sensitive, "The work folder must be writable by the container's own user (Pitfall 11).");
        scan.ShouldNotContain("--network host", Case.Sensitive, "The scanner reaches the live site over the internet, not through the runner's own network.");
        scan.ShouldNotContain("--privileged");
        // WR-01: the same parseOrigin rule as the live checks and Lighthouse, so ZAP and triage never get a form they disagree on.
        const string originCheck = "node web/scripts/live-checks.mjs --check-origin --origin \"$SITE_ORIGIN\"";
        scan.ShouldContain(originCheck, Case.Sensitive, "The step refuses an address that is not exactly an https origin before it starts the scanner.");
        scan.IndexOf(originCheck, StringComparison.Ordinal).ShouldBeLessThan(scan.IndexOf("docker run", StringComparison.Ordinal), "The address is checked before the scanner starts.");
        scan.ShouldNotContain("https:*)", Case.Sensitive, "The loose case check let https:evil through.");
    }

    [Fact]
    public void TheLivePlanIsPassiveSignedOutGetOnlyAndGentle()
    {
        var plan = CodeLines(PlanPath).Select(line => line.Trim()).ToList();
        plan.ShouldNotBeEmpty($"{PlanPath} is the passive live plan (14 D-01 (2)) and must exist.");

        plan.ShouldNotContain(line => ActiveScanJob.IsMatch(line), "No active scan job, ever (14 D-01, D-04).");
        ActiveScanJob.IsMatch("  - type: activeScan").ShouldBeTrue();
        ActiveScanJob.IsMatch("  - type: passiveScan-config").ShouldBeFalse();

        plan.Where(line => line.StartsWith("- type:", StringComparison.Ordinal)).ToList()
            .ShouldBe(["- type: spider", "- type: requestor", "- type: passiveScan-config", "- type: passiveScan-wait", "- type: report", "- type: report"], "The jobs run in this order and no other job exists: no active scan, no OpenAPI import, no sign-in.");

        plan.ShouldContain("processForm: false", "The spider fills in no form.");
        plan.ShouldContain("postForm: false", "The spider posts no form.");
        plan.ShouldContain("threadCount: 1", "One thread keeps the shared host calm (T-14-36).");
        plan.ShouldContain("maxDuration: 1", "At most one minute of spidering (T-14-36).");
        plan.ShouldContain("maxDepth: 3");
        plan.ShouldContain("scanOnlyInScope: true");
        plan.ShouldContain("template: traditional-json");
        plan.ShouldContain("reportDir: /zap/wrk/live");
        plan.ShouldNotContain(line => line.StartsWith("authentication:", StringComparison.Ordinal) || line.StartsWith("users:", StringComparison.Ordinal) || line.StartsWith("sessionManagement:", StringComparison.Ordinal), "No sign-in is configured (14 D-04).");
        plan.ShouldNotContain(line => line.Contains("openapi", StringComparison.OrdinalIgnoreCase), "No OpenAPI import against the live site (14 D-01, D-04).");
    }

    [Fact]
    public void TheLivePlanOnlyEverTalksToTheAddressInTheEnvironment()
    {
        var plan = CodeLines(PlanPath).Select(line => line.Trim()).ToList();

        // The address is an environment variable, so no host name is written in the repository.
        plan.SelectMany(line => AnyUrl.Matches(line).Select(match => match.Value))
            .ShouldBeEmpty("The live plan writes no literal address; every address starts with ${SITE_ORIGIN}.");
        plan.ShouldContain("- ${SITE_ORIGIN}");
        plan.ShouldContain("- ${SITE_ORIGIN}/.*", "Only this one origin is in scope.");
        plan.ShouldContain("url: ${SITE_ORIGIN}");

        var urls = plan.Where(line => line.StartsWith("- url:", StringComparison.Ordinal)).ToList();
        urls.ShouldNotBeEmpty();
        urls.ShouldAllBe(line => line.StartsWith("- url: ${SITE_ORIGIN}/", StringComparison.Ordinal), "Every request goes to the one origin.");
        urls.ShouldNotContain(line => line.Contains("/api", StringComparison.OrdinalIgnoreCase), "No requestor of API routes against the live site (14 D-04).");
        foreach (var path in new[] { "/", "/products", "/gallery", "/contact", "/privacy", "/terms", "/accessibility" })
        {
            urls.ShouldContain($"- url: ${{SITE_ORIGIN}}{path}", $"The seven public pages are all asked for; {path} is missing.");
        }

        plan.Where(line => line.StartsWith("method:", StringComparison.Ordinal)).ToList().ShouldAllBe(line => line == "method: GET", "GET only: the live site is never written to.");
    }

    [Fact]
    public void EveryLiveRequestCarriesTheExactScannerUserAgent()
    {
        var plan = CodeLines(PlanPath).Select(line => line.Trim()).ToList();
        var agents = plan.Where(line => line.Contains("user-agent", StringComparison.OrdinalIgnoreCase) || line.StartsWith("userAgent", StringComparison.Ordinal)).ToList();

        agents.ShouldNotBeEmpty();
        agents.ShouldAllBe(line => line.Contains(ScannerUserAgent, StringComparison.Ordinal), "14 D-06: the one scanner user agent, character for character.");
        plan.ShouldContain(line => line.StartsWith("userAgent:", StringComparison.Ordinal), "The spider sets it.");

        var urls = plan.Where(line => line.StartsWith("- url:", StringComparison.Ordinal)).ToList();
        agents.Count(line => line.StartsWith("- \"User-Agent:", StringComparison.Ordinal)).ShouldBe(urls.Count, "Every requestor request names the scanner.");
    }

    [Fact]
    public void TheReportIsTriagedSecretScannedAndUploadedForSevenDaysAtMost()
    {
        var steps = WorkflowText.Steps(TheJob().Lines);

        var triage = Step(steps, "triage");
        triage.ShouldContain("if: ${{ !cancelled() }}");
        triage.ShouldContain("run: node web/scripts/zap-triage.mjs \"$RUNNER_TEMP/zap-wrk/live/zap-report.json\" .github/zap/rules.tsv \"$SITE_ORIGIN\" 5 \"$RUNNER_TEMP/zap-wrk/zap.log\"", "14 D-03: the live report is triaged with the same rules file as the CI report.");

        var leaks = Step(steps, "report secret scan");
        leaks.ShouldContain("id: leaks");
        var text = string.Join('\n', leaks);
        text.ShouldContain("gitleaks dir \"$RUNNER_TEMP/zap-wrk\" --redact --no-banner --verbose");

        // T-14-38: the same pinned gitleaks 8.30.1 tarball and SHA-256 as the Hygiene workflow, checked before use.
        var hygiene = string.Join('\n', WorkflowText.Lines(HygienePath));
        Regex.Match(text, @"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value
            .ShouldBe(Regex.Match(hygiene, @"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value, "Same tarball as the Hygiene scan.");
        Regex.Match(text, @"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value
            .ShouldBe(Regex.Match(hygiene, @"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value, "Same SHA-256 as the Hygiene scan.");
        text.IndexOf("sha256sum -c", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("tar -xzf", StringComparison.Ordinal), "The tarball is checked before it is unpacked.");

        var upload = Step(steps, "upload report");
        upload.ShouldContain(line => line.StartsWith("uses: actions/upload-artifact@", StringComparison.Ordinal));
        upload.ShouldContain("name: live-audit-report");
        upload.ShouldContain("retention-days: 7", "The report is kept for 7 days at most (T-14-38).");
        upload.ShouldContain(line => line.StartsWith("if: ${{ !cancelled() && steps.leaks.outcome == 'success' }}", StringComparison.Ordinal), "A report that failed the secret scan is never uploaded (T-14-38).");
    }

    [Fact]
    public void TheLiveChecksScriptOnlyReadsAndWritesNoHostName()
    {
        var code = ScriptCode(ChecksPath);
        code.ShouldNotBeEmpty($"{ChecksPath} must exist (14 D-23).");

        code.ShouldNotContain(line => Regex.IsMatch(line, @"\b(POST|PUT|PATCH|DELETE)\b"), "The live checks only GET (14 D-04).");
        code.ShouldNotContain(line => AnyUrl.IsMatch(line), "No literal address in the script: the origin comes from the argument.");
        code.ShouldContain(line => line.Contains("method: 'GET'", StringComparison.Ordinal));
        code.ShouldContain(line => line.Contains("redirect: 'manual'", StringComparison.Ordinal));
        string.Join('\n', code).ShouldContain(ScannerUserAgent, Case.Sensitive, "14 D-06: the checks name themselves with the scanner agent, so Visitor Stats ignores them.");
    }

    [Fact]
    public void TheLighthouseScriptStartsNoHostAndWritesNoHostName()
    {
        var code = ScriptCode(LighthouseLivePath);
        code.ShouldNotBeEmpty($"{LighthouseLivePath} must exist (14 D-05).");
        code.ShouldContain(line => line.Contains("'/accessibility'", StringComparison.Ordinal), "The seven public pages include the accessibility page.");
        code.ShouldNotContain(line => AnyUrl.IsMatch(line), "No literal address in the script: the origin comes from the argument.");
        code.ShouldNotContain(line => line.Contains("startHost", StringComparison.Ordinal) || line.Contains("dotnet", StringComparison.Ordinal) || line.Contains("vite", StringComparison.Ordinal), "The live run starts no host and builds nothing.");
        code.ShouldNotContain(line => Regex.IsMatch(line, @"\b(POST|PUT|PATCH|DELETE)\b"));
    }

    private static WorkflowJob TheJob()
    {
        var job = WorkflowText.Jobs(WorkflowText.Lines(WorkflowPath)).SingleOrDefault(candidate => candidate.Id == "live-audit");
        job.ShouldNotBeNull($"{WorkflowPath} needs a job with the id live-audit.");
        return job;
    }

    private static List<string> Step(IReadOnlyList<IReadOnlyList<string>> steps, string name)
    {
        var step = steps.SingleOrDefault(candidate => WorkflowText.StepName(candidate) == name);
        step.ShouldNotBeNull($"{WorkflowPath} needs a step named {name}.");
        return step.Select(line => line.Trim()).ToList();
    }

    private static string StepText(string name) => string.Join('\n', Step(WorkflowText.Steps(TheJob().Lines), name));

    private static List<string> CodeLines(string path) =>
        WorkflowText.Lines(path).Where(line => line.Trim().Length > 0 && !line.TrimStart().StartsWith('#')).ToList();

    // A script's lines without blank lines and comment lines (// and the * lines of a doc comment).
    private static List<string> ScriptCode(string path) =>
        WorkflowText.Lines(path)
            .Where(line =>
            {
                var trimmed = line.Trim();
                return trimmed.Length > 0
                    && !trimmed.StartsWith("//", StringComparison.Ordinal)
                    && !trimmed.StartsWith("/**", StringComparison.Ordinal)
                    && !trimmed.StartsWith('*');
            })
            .ToList();
}
