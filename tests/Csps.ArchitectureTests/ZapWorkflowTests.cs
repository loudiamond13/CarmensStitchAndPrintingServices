using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// SEC-05 rules for the CI ZAP scan (14 D-01 to D-03, D-45, D-91): a passive, signed-out scan of a Production-mode
/// Release build on CI's own SQL container, run by the approved image only, with throwaway secrets that are masked
/// before use and a report that is secret-scanned before it is uploaded (threats T-14-21 to T-14-24). The generic rules
/// (SHA pins, timeouts, no event data in run:) are in CiWorkflowTests and apply to zap.yml too. GitHub is the only place
/// the workflow runs, so these tests pin its shape.
/// </summary>
public sealed class ZapWorkflowTests
{
    private const string ZapPath = ".github/workflows/zap.yml";
    private const string WeeklyPath = ".github/workflows/weekly.yml";
    private const string PlanFolder = ".github/zap";
    private const string PlanPath = ".github/zap/ci-plan.yaml";
    private const string RulesPath = ".github/zap/rules.tsv";
    private const string HygienePath = ".github/workflows/hygiene.yml";

    // 14 D-06: the one scanner user agent; the bot filter (AnalyticsBots) knows its OWASP-ZAP token.
    private const string ScannerUserAgent = "Mozilla/5.0 (compatible; OWASP-ZAP/2.17.0; CSPS security scan)";

    // 14 D-45: the owner-approved image (owner, 2026-11-27), by digest. A newer version needs a new owner yes.
    private const string ZapImage = "ghcr.io/zaproxy/zaproxy:2.17.0@sha256:9624669db72f54d86c4b46a7064518bd9bf79d8c61a4c31befa9923489f328af";

    private const string Target = "https://localhost:7028";

    private static readonly string[] HostSettings =
    [
        "ASPNETCORE_ENVIRONMENT:",
        "ASPNETCORE_URLS:",
        "ConnectionStrings__Csps:",
        "Jwt__SigningKey:",
        "Auth__CodeMacKey:",
        "DataProtection__CertificateBase64:",
        "DataProtection__CertificatePassword:",
        "Smtp__Host:",
        "Smtp__Port:",
        "Smtp__Security:",
        "Smtp__UserName:",
        "Smtp__Password:",
        "App__PublicBaseUrl:",
        "Kestrel__Certificates__Default__Path:",
        "Kestrel__Certificates__Default__Password:",
    ];

    private static readonly string[] ThrowawayHostSettings =
    [
        "Jwt__SigningKey:",
        "Auth__CodeMacKey:",
        "DataProtection__CertificateBase64:",
        "DataProtection__CertificatePassword:",
        "Kestrel__Certificates__Default__Password:",
    ];

    private static readonly Regex RandomAssignment = new(@"^(?<name>[A-Za-z_][A-Za-z0-9_]*)=""?\$\([^)]*\bopenssl rand\b", RegexOptions.CultureInvariant);

    private static readonly Regex VariableUse = new(@"\$\{?(?<name>[A-Za-z_][A-Za-z0-9_]*)\}?", RegexOptions.CultureInvariant);

    private static readonly Regex ActiveScanJob = new(@"activeScan", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex AnyUrl = new(@"https?://[^\s""']+", RegexOptions.CultureInvariant);

    [Fact]
    public void TriggersAreCallDispatchAndAPullRequestThatChangesTheZapFiles()
    {
        var lines = WorkflowText.Lines(ZapPath);
        lines.ShouldNotBeEmpty($"{ZapPath} is the CI ZAP scan (14 D-01) and must exist.");
        lines.ShouldContain(line => line.TrimEnd() == "name: ZAP");

        var triggers = WorkflowText.Section(lines, "on");
        triggers.Where(line => IndentOf(line) == 2).Select(line => line.Trim()).Order(StringComparer.Ordinal).ToList()
            .ShouldBe(["pull_request:", "workflow_call:", "workflow_dispatch:"], "D-02: weekly.yml calls it and the owner can start it; D-91 (R-43): a pull request that changes the ZAP files runs it, so the first scan happens before the merge. No other trigger.");

        WorkflowText.Section(triggers, "pull_request").Select(line => line.Trim()).ToList().ShouldBe(
            [
                "branches: [main]",
                "paths:",
                "- .github/workflows/zap.yml",
                "- .github/zap/**",
                "- web/scripts/zap-triage.mjs",
            ],
            "D-91: only a change to the ZAP files starts it on a pull request. The path filter is deliberate: this check is not required on main.");
    }

    [Fact]
    public void TheTokenHasNoRightsAndTheJobOnlyReads()
    {
        var lines = WorkflowText.Lines(ZapPath);
        lines.ShouldContain("permissions: {}", "The token starts with no rights (T-03-02).");

        var job = TheJob();
        WorkflowText.Section(job.Lines, "permissions").Select(line => line.Trim()).ToList()
            .ShouldBe(["contents: read"], "The scan reads the repository and nothing else. A pull request run is no different (14 D-91), and no GitHub issue is written (14 D-01).");
        lines.ShouldNotContain(line => line.Contains(": write", StringComparison.Ordinal), "No write permission anywhere (T-14-22).");
        lines.ShouldNotContain(line => line.Contains("gh issue", StringComparison.Ordinal) || line.TrimStart().StartsWith("issues:", StringComparison.Ordinal), "No GitHub issue writing (14 D-01).");
    }

    [Fact]
    public void OnlyAPullRequestSharesAConcurrencyGroup()
    {
        var concurrency = WorkflowText.Section(WorkflowText.Lines(ZapPath), "concurrency").Select(line => line.Trim()).ToList();
        concurrency.ShouldContain("group: zap-${{ github.workflow }}-${{ github.event.pull_request.number || github.run_id }}", "A by-hand or weekly run has its own group, so GitHub never drops a queued run (a group holds one pending run).");
        concurrency.ShouldContain("cancel-in-progress: ${{ github.event_name == 'pull_request' }}");
    }

    [Fact]
    public void OneJobOnAPinnedRunnerWithATimeoutAndNoEnvironment()
    {
        var lines = WorkflowText.Lines(ZapPath);
        WorkflowText.Jobs(lines).Select(job => job.Id).ToList().ShouldBe(["zap-ci"]);

        var job = TheJob().Lines.Select(line => line.Trim()).ToList();
        job.ShouldContain("runs-on: ubuntu-24.04");
        job.ShouldContain("timeout-minutes: 45");
        lines.ShouldNotContain(line => line.TrimStart().StartsWith("environment:", StringComparison.Ordinal), "No deploy environment: the scan holds no production secret (T-03-43).");
        lines.ShouldNotContain(line => line.Contains("secrets.", StringComparison.Ordinal), "CI uses only its own throwaway values (14 D-01, T-14-21).");
    }

    [Fact]
    public void StepsRunInTheScanOrder()
    {
        var names = WorkflowText.StepNames(TheJob().Lines).ToList();
        string[] order =
        [
            "checkout",
            "setup dotnet",
            "setup node",
            "sql container",
            "throwaway secrets",
            "web build",
            "migrate database",
            "publish release",
            "start host",
            "zap scan",
            "stop host",
        ];

        var positions = order.Select(name => names.IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A step of the ZAP job is missing.");
        positions.ShouldBe([.. positions.Order()], "The steps run in this order: build, database, host, scan, then stop.");

        var steps = WorkflowText.Steps(TheJob().Lines);
        Step(steps, "checkout").ShouldContain("persist-credentials: false");
        Step(steps, "setup dotnet").ShouldContain("global-json-file: global.json");
        Step(steps, "setup node").ShouldContain("node-version: \"24.21.0\"");
    }

    [Fact]
    public void TheDatabaseIsCspsZapOnTheLoopbackContainerAndNeverMigratedAtStartup()
    {
        var sql = StepText("sql container");
        sql.ShouldContain("docker run");
        sql.ShouldContain("127.0.0.1:1433:1433");
        sql.ShouldContain("mcr.microsoft.com/mssql/server:2025-CU9-ubuntu-24.04");
        sql.ShouldContain("openssl rand");
        sql.ShouldContain("::add-mask::");

        var migrate = StepText("migrate database");
        migrate.ShouldContain("dotnet tool restore");
        migrate.ShouldContain("dotnet ef database update");
        migrate.ShouldContain("--connection");
        migrate.ShouldContain("Database=CSPS_Zap;");
        migrate.ShouldContain("Server=127.0.0.1,1433;");
        migrate.ShouldContain("Password=${SQL_SA_PASSWORD}");

        StepText("start host").ShouldContain("Database=CSPS_Zap;", Case.Sensitive, "The host reads the same empty test database (14 D-01).");
        WorkflowText.Lines(ZapPath).ShouldNotContain(line => line.Contains("BetsLLC_", StringComparison.Ordinal), "Another project's databases are never named here.");
    }

    [Fact]
    public void TheHostIsAReleasePublishAndOnlyTheStartStepSaysProduction()
    {
        var lines = WorkflowText.Lines(ZapPath);
        var publish = StepText("publish release");
        publish.ShouldContain("dotnet publish src/Csps.Server -c Release");
        WorkflowText.RunBlocks(lines).ShouldNotContain(
            block => block.Contains("-c Debug", StringComparison.Ordinal) || block.Contains("--configuration Debug", StringComparison.Ordinal) || block.Contains("dotnet run", StringComparison.Ordinal),
            "A Debug build refuses to start as Production, so the host is always the Release publish (Pattern 5).");

        var environments = lines.Where(line => line.Contains("ASPNETCORE_ENVIRONMENT", StringComparison.Ordinal)).Select(line => line.Trim()).ToList();
        environments.ShouldBe(["ASPNETCORE_ENVIRONMENT: Production"], "Production is set on one step only, never on the job or at any wider level.");

        var host = Step(WorkflowText.Steps(TheJob().Lines), "start host");
        host.ShouldContain("ASPNETCORE_ENVIRONMENT: Production");
        host.ShouldContain("nohup dotnet Csps.Server.dll > \"$RUNNER_TEMP/zap-host.log\" 2>&1 &");
        host.ShouldContain("ASPNETCORE_URLS: https://localhost:7028", "Production redirects plain HTTP to port 443, so the scan targets the HTTPS address directly (Pattern 5).");
    }

    [Fact]
    public void EveryStartupValidatedSettingIsSetOnTheHostStepFromAThrowawayValue()
    {
        var host = Step(WorkflowText.Steps(TheJob().Lines), "start host");
        foreach (var setting in HostSettings)
        {
            host.ShouldContain(line => line.StartsWith(setting, StringComparison.Ordinal), $"The host step must set {setting.TrimEnd(':')}: the host refuses to start without it.");
        }

        foreach (var setting in ThrowawayHostSettings)
        {
            host.Single(line => line.StartsWith(setting, StringComparison.Ordinal))
                .ShouldContain("${{ env.ZAP_CI_", Case.Sensitive, $"{setting.TrimEnd(':')} comes from a value made in the job, never from the repository (T-14-21).");
        }

        host.ShouldContain("Smtp__Host: smtp.invalid", "No mail can leave the job (14 D-04).");
        host.ShouldContain("App__PublicBaseUrl: https://localhost:7028");
        host.ShouldNotContain(line => line.Contains("Cloudinary", StringComparison.Ordinal), "No photo service is configured in CI.");
    }

    [Fact]
    public void ThrowawayValuesAreMaskedBeforeUse()
    {
        var blocks = WorkflowText.RunBlocks(WorkflowText.Lines(ZapPath));
        var generated = 0;
        foreach (var block in blocks)
        {
            var lines = block.Split('\n').Select(line => line.Trim()).ToList();
            for (var i = 0; i < lines.Count; i++)
            {
                var match = RandomAssignment.Match(lines[i]);
                if (!match.Success)
                {
                    continue;
                }

                generated++;
                var name = match.Groups["name"].Value;
                var next = lines.Skip(i + 1).FirstOrDefault(line => line.Length > 0);
                IsMaskLine(next, name).ShouldBeTrue($"The line after '{name}=$(openssl rand ...)' must mask it before any use (T-14-21); found: {next}");
            }

            var exported = lines.Where(line => line.EndsWith(">> \"$GITHUB_ENV\"", StringComparison.Ordinal)).ToList();
            foreach (var line in exported)
            {
                var index = lines.IndexOf(line);
                foreach (var name in VariableUse.Matches(line).Select(match => match.Groups["name"].Value).Where(name => name != "GITHUB_ENV" && name != "RUNNER_TEMP"))
                {
                    lines.Take(index).ShouldContain(candidate => IsMaskLine(candidate, name), $"'{name}' reaches $GITHUB_ENV, so it must be masked first (T-14-21).");
                }
            }
        }

        generated.ShouldBeGreaterThanOrEqualTo(4, "The job makes its own signing key, code key, PFX password and Kestrel password with openssl rand.");

        IsMaskLine("echo \"::add-mask::$key\"", "key").ShouldBeTrue();
        IsMaskLine("echo \"::add-mask::${key}\"", "key").ShouldBeTrue();
        IsMaskLine("echo \"$key\"", "key").ShouldBeFalse();
        IsMaskLine("echo \"::add-mask::$other\"", "key").ShouldBeFalse();
        IsMaskLine(null, "key").ShouldBeFalse();
        RandomAssignment.IsMatch("key=\"$(openssl rand -hex 24)\"").ShouldBeTrue();
        RandomAssignment.IsMatch("key=$(openssl rand -base64 32 | tr -d '\\n')").ShouldBeTrue();
    }

    [Fact]
    public void TheScannerIsTheApprovedImageByDigestAndNoThirdPartyAction()
    {
        var lines = WorkflowText.Lines(ZapPath);
        var code = lines.Where(line => !line.TrimStart().StartsWith('#')).ToList();

        code.Select(line => line.Trim()).ShouldContain($"ZAP_IMAGE: {ZapImage}", "14 D-45: the one approved image, exactly as the owner approved it.");
        code.Where(line => line.Contains("zaproxy", StringComparison.OrdinalIgnoreCase)).ToList()
            .ShouldAllBe(line => line.Contains(ZapImage, StringComparison.Ordinal), "No other ZAP image or tag may appear (T-14-23).");
        WorkflowText.UsesValues(lines).ShouldNotContain(value => value.Contains("zap", StringComparison.OrdinalIgnoreCase), "No third-party ZAP action (T-14-23).");

        var scan = StepText("zap scan");
        scan.ShouldContain("docker run --rm --network host");
        scan.ShouldContain("\"$ZAP_IMAGE\"");
        scan.ShouldContain("/zap/plan/ci-plan.yaml");
        scan.ShouldContain("-cmd -autorun");
        scan.ShouldContain(":/zap/plan:ro", Case.Sensitive, "The plan folder is mounted read only.");
        scan.ShouldContain("chmod 777", Case.Sensitive, "The work folder must be writable by the container's own user (Pitfall 11).");
        scan.ShouldNotContain("--privileged");
        scan.ShouldNotContain("ZAP_AUTH_HEADER", Case.Sensitive, "The CI scan here is signed out; the signed-in part is plan 14-19.");
    }

    [Fact]
    public void ThePlanIsPassiveSignedOutAndLocalOnly()
    {
        var files = PlanFiles();
        files.ShouldContain(PlanPath, $"{PlanPath} is the CI plan (14 D-01).");

        foreach (var file in files)
        {
            var code = CodeLines(file);
            code.ShouldNotContain(line => ActiveScanJob.IsMatch(line), $"{file}: no active scan job, ever (14 D-01, D-04).");
            code.SelectMany(line => AnyUrl.Matches(line).Select(match => match.Value))
                .ShouldAllBe(url => url == Target || url.StartsWith(Target + "/", StringComparison.Ordinal) || url.StartsWith(Target + ".", StringComparison.Ordinal), $"{file}: the scanner only ever talks to {Target} (14 D-04).");
        }

        ActiveScanJob.IsMatch("  - type: activeScan").ShouldBeTrue();
        ActiveScanJob.IsMatch("  - type: activeScan-config").ShouldBeTrue();
        ActiveScanJob.IsMatch("  - type: passiveScan-config").ShouldBeFalse();

        var plan = CodeLines(PlanPath).Select(line => line.Trim()).ToList();
        plan.ShouldContain("processForm: false", "The spider fills in no form (Pitfall 11).");
        plan.ShouldContain("postForm: false", "The spider posts no form (Pitfall 11).");
        plan.ShouldContain("- type: spider");
        plan.ShouldContain("- type: requestor");
        plan.ShouldContain("- type: passiveScan-config");
        plan.ShouldContain("- type: passiveScan-wait");
        plan.ShouldContain("- type: report");
        plan.Where(line => line.StartsWith("- type:", StringComparison.Ordinal)).ToList()
            .ShouldBe(["- type: spider", "- type: requestor", "- type: passiveScan-config", "- type: passiveScan-wait", "- type: report", "- type: report"], "The jobs run in this order and no other job exists (one report job per template).");
        plan.ShouldContain($"- {Target}");
        plan.ShouldContain("template: traditional-json");
        plan.ShouldContain("template: traditional-md");
        plan.ShouldContain("reportDir: /zap/wrk");
    }

    [Fact]
    public void EveryRequestCarriesTheExactScannerUserAgent()
    {
        var plan = CodeLines(PlanPath).Select(line => line.Trim()).ToList();
        var agents = plan.Where(line => line.Contains("user-agent", StringComparison.OrdinalIgnoreCase) || line.StartsWith("userAgent", StringComparison.Ordinal)).ToList();

        agents.ShouldNotBeEmpty();
        agents.ShouldAllBe(line => line.Contains(ScannerUserAgent, StringComparison.Ordinal), "14 D-06: the one scanner user agent, character for character.");
        plan.ShouldContain(line => line.StartsWith("userAgent:", StringComparison.Ordinal), "The spider sets it.");

        var urls = plan.Where(line => line.StartsWith("- url:", StringComparison.Ordinal)).ToList();
        urls.Count.ShouldBeGreaterThanOrEqualTo(11, "The requestor job asks for the eleven seed pages and files.");
        agents.Count(line => line.StartsWith("- \"User-Agent:", StringComparison.Ordinal)).ShouldBe(urls.Count, "Every requestor request names the scanner.");
        foreach (var path in new[] { "/", "/products", "/gallery", "/contact", "/privacy", "/terms", "/accessibility", "/admin/login", "/robots.txt", "/sitemap.xml", "/health" })
        {
            urls.ShouldContain($"- url: {Target}{path}", $"The seed list must name {path}.");
        }
    }

    [Fact]
    public void TheReportIsSecretScannedAndUploadedLastForSevenDaysAtMost()
    {
        var steps = WorkflowText.Steps(TheJob().Lines);
        var upload = Step(steps, "upload report");
        upload.ShouldContain(line => line.StartsWith("uses: actions/upload-artifact@", StringComparison.Ordinal));
        upload.ShouldContain("name: zap-ci-report");
        upload.ShouldContain("retention-days: 7", "The report is kept for 7 days at most (T-14-22).");
        upload.ShouldContain(line => line.StartsWith("if: ${{ !cancelled() && steps.leaks.outcome == 'success' }}", StringComparison.Ordinal), "A report that failed the secret scan is never uploaded (T-14-22).");

        var leaks = Step(steps, "report secret scan");
        leaks.ShouldContain("id: leaks");
        var text = string.Join('\n', leaks);
        text.ShouldContain("gitleaks dir \"$RUNNER_TEMP/zap-wrk\" --redact --no-banner --verbose");

        // T-14-22: the same pinned gitleaks 8.30.1 tarball and SHA-256 as the Hygiene workflow, checked before use.
        var hygiene = string.Join('\n', WorkflowText.Lines(HygienePath));
        Regex.Match(text, @"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value
            .ShouldBe(Regex.Match(hygiene, @"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value, "Same tarball as the Hygiene scan.");
        Regex.Match(text, @"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value
            .ShouldBe(Regex.Match(hygiene, @"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value, "Same SHA-256 as the Hygiene scan.");
        text.IndexOf("sha256sum -c", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("tar -xzf", StringComparison.Ordinal), "The tarball is checked before it is unpacked.");
    }

    [Fact]
    public void TheHostIsStoppedAtTheEndEvenWhenTheJobFailed()
    {
        var stop = Step(WorkflowText.Steps(TheJob().Lines), "stop host");
        stop.ShouldContain("if: ${{ always() }}");
        var script = string.Join('\n', stop);
        script.ShouldContain("zap-host.pid", Case.Sensitive, "Only the process this job started is stopped.");
        script.ShouldNotContain("pkill");
        script.ShouldNotContain("killall");
    }

    [Fact]
    public void WeeklyCallsTheScanWithReadOnlyRights()
    {
        var lines = WorkflowText.Lines(WeeklyPath);
        var jobs = WorkflowText.Jobs(lines);
        jobs.Select(job => job.Id).ToList().ShouldBe(["all-engines", "zap"], "14 D-02: the weekly run has the all-engine CI run and the ZAP scan.");

        var job = jobs.Single(candidate => candidate.Id == "zap");
        var text = job.Lines.Select(line => line.Trim()).ToList();
        text.ShouldContain(line => line == "uses: ./.github/workflows/zap.yml" || line.StartsWith("uses: ./.github/workflows/zap.yml # zizmor: ignore[self-repository] ", StringComparison.Ordinal));
        text.ShouldContain("name: weekly zap scan");
        WorkflowText.Section(job.Lines, "permissions").Select(line => line.Trim()).ToList()
            .ShouldBe(["contents: read"], "The caller grants what zap.yml's job asks for, and no more.");
        text.ShouldNotContain(line => line.StartsWith("with:", StringComparison.Ordinal) || line.StartsWith("secrets:", StringComparison.Ordinal), "The scan takes no input and no secret.");

        WorkflowText.Section(lines, "on").Select(line => line.Trim()).ToList()
            .ShouldBe(["schedule:", "- cron: \"0 18 * * 0\"", "workflow_dispatch:"], "The weekly triggers stay as they were.");
    }

    [Fact]
    public void TriageRunsAfterTheScanAndBeforeTheReportIsScannedAndUploaded()
    {
        var names = WorkflowText.StepNames(TheJob().Lines).ToList();
        string[] order = ["zap scan", "triage", "report secret scan", "upload report", "stop host"];
        var positions = order.Select(name => names.IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A step of the report path is missing.");
        positions.ShouldBe([.. positions.Order()], "14 D-03: scan, then triage, then the secret scan, then the upload.");

        var triage = Step(WorkflowText.Steps(TheJob().Lines), "triage");
        triage.ShouldContain("if: ${{ !cancelled() }}", "A failed scan still shows what the report holds.");
        triage.ShouldContain("run: node web/scripts/zap-triage.mjs \"$RUNNER_TEMP/zap-wrk/zap-report.json\" .github/zap/rules.tsv https://localhost:7028 5 \"$RUNNER_TEMP/zap-wrk/zap.log\"");
    }

    [Fact]
    public void TheRulesFileHasItsHeaderAndOnlyValidRows()
    {
        var code = CodeLines(RulesPath);
        code.ShouldNotBeEmpty($"{RulesPath} must exist (14 D-03).");
        code[0].ShouldBe("ruleId\toutcome\treason", "The first row is the header.");

        var ids = new List<string>();
        foreach (var row in code.Skip(1))
        {
            var columns = row.Split('\t');
            columns.Length.ShouldBe(3, $"A rules row has three tab-separated columns: {row}");
            columns[0].ShouldMatch("^[0-9]+$");
            columns[1].ShouldBeOneOf("fixed", "accepted", "false-alarm");
            columns[2].Trim().ShouldNotBeEmpty($"Every rule needs a reason (14 D-03): {columns[0]}");
            ids.Add(columns[0]);
        }

        ids.Distinct().Count().ShouldBe(ids.Count, "A rule id appears once.");
    }

    [Fact]
    public void TheCiGuideDescribesTheScan()
    {
        var guide = string.Join('\n', WorkflowText.Lines("docs/operations/ci.md"));
        foreach (var phrase in new[] { "ZAP scan", "zap.yml", "rules.tsv", "Run workflow", "zap-ci-report", "14 D-" })
        {
            guide.ShouldContain(phrase, Case.Sensitive, $"docs/operations/ci.md must explain: {phrase}.");
        }
    }

    private static int IndentOf(string line) => line.Length - line.TrimStart(' ').Length;

    private static bool IsMaskLine(string? line, string name) =>
        line is not null && (line == $"echo \"::add-mask::${name}\"" || line == $"echo \"::add-mask::${{{name}}}\"");

    private static WorkflowJob TheJob()
    {
        var job = WorkflowText.Jobs(WorkflowText.Lines(ZapPath)).SingleOrDefault(candidate => candidate.Id == "zap-ci");
        job.ShouldNotBeNull($"{ZapPath} needs a job with the id zap-ci.");
        return job;
    }

    private static List<string> Step(IReadOnlyList<IReadOnlyList<string>> steps, string name)
    {
        var step = steps.SingleOrDefault(candidate => WorkflowText.StepName(candidate) == name);
        step.ShouldNotBeNull($"{ZapPath} needs a step named {name}.");
        return step.Select(line => line.Trim()).ToList();
    }

    private static string StepText(string name) => string.Join('\n', Step(WorkflowText.Steps(TheJob().Lines), name));

    // Every file in .github/zap, as repo-relative paths.
    private static List<string> PlanFiles()
    {
        var directory = RepoRoot.PathOf(PlanFolder);
        return Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .Select(path => $"{PlanFolder}/{Path.GetRelativePath(directory, path).Replace('\\', '/')}")
                .Order(StringComparer.Ordinal)
                .ToList()
            : [];
    }

    private static List<string> CodeLines(string path) =>
        WorkflowText.Lines(path).Where(line => line.Trim().Length > 0 && !line.TrimStart().StartsWith('#')).ToList();
}
