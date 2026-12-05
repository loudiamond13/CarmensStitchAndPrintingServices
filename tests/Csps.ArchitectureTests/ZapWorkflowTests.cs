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
                "- web/scripts/zap-signin.mjs",
                "- web/scripts/zap-requests.mjs",
                "- tools/Csps.CiMailbox/**",
                "- tools/Csps.BootstrapManager/**",
                "- src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs",
            ],
            "D-91: only a change to the ZAP files, or to what the signed-in scan runs (IN-01), starts it on a pull request. The path filter is deliberate: this check is not required on main.");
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
        migrate.ShouldContain("dotnet restore Csps.slnx --locked-mode");
        migrate.IndexOf("dotnet restore Csps.slnx --locked-mode", StringComparison.Ordinal)
            .ShouldBeLessThan(
                migrate.IndexOf("dotnet ef database update", StringComparison.Ordinal),
                "dotnet ef reads the restored project files, so the locked restore runs first (14 D-156).");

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
            block => block.Contains("-c Debug", StringComparison.Ordinal) || block.Contains("--configuration Debug", StringComparison.Ordinal),
            "A Debug build refuses to start as Production, so the host is always the Release publish (Pattern 5).");
        WorkflowText.RunBlocks(lines).SelectMany(block => block.Split('\n')).Where(line => line.Contains("dotnet run", StringComparison.Ordinal)).ToList()
            .ShouldAllBe(
                line => line.Contains("--project tools/", StringComparison.Ordinal) && line.Contains("--configuration Release", StringComparison.Ordinal),
                "The host is never started with dotnet run. Only a tool under tools/ may be, and only in Release (14 D-36).");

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

    // 14 D-04, D-36, D-102: the signed-in scan. A test Manager is made on the empty CI database, signs in the real way, and ZAP
    // reads the GET answers with that token. The steps sit after the signed-out upload and before the host is stopped.
    [Fact]
    public void TheSignedInStepsFollowTheSignedOutUploadAndComeBeforeTheHostIsStopped()
    {
        var names = WorkflowText.StepNames(TheJob().Lines).ToList();
        string[] order =
        [
            "upload report",
            "build mailbox tool",
            "bootstrap manager",
            "sign in",
            "signed-in plan",
            "signed-in zap scan",
            "signed-in triage",
            "signed-in secret scan",
            "upload signed-in report",
            "stop host",
        ];

        var positions = order.Select(name => names.IndexOf(name)).ToList();
        positions.ShouldAllBe(position => position >= 0, "A step of the signed-in scan is missing.");
        positions.ShouldBe([.. positions.Order()], "14 D-04: the signed-in scan runs after the signed-out upload and before the host is stopped.");
    }

    [Fact]
    public void TheTestManagerIsMadeByTheBootstrapToolOnTheCiDatabaseOnly()
    {
        var bootstrap = Step(WorkflowText.Steps(TheJob().Lines), "bootstrap manager");
        var code = bootstrap.Where(line => !line.StartsWith('#')).ToList();
        var text = string.Join('\n', code);

        text.ShouldContain("dotnet run --project tools/Csps.BootstrapManager --configuration Release --");
        text.ShouldContain("--email zap-manager@example.test");
        text.ShouldContain("--first-name ZAP");
        text.ShouldContain("--last-name Scanner");
        text.ShouldContain("--confirm-database CSPS_Zap", Case.Sensitive, "14 D-102: the guard still needs the database named a second time.");
        text.ShouldContain("--public-base-url https://localhost:7028");

        var connection = code.Single(line => line.StartsWith("CSPS_BOOTSTRAP_CONNECTION:", StringComparison.Ordinal));
        connection.ShouldContain("Server=127.0.0.1,1433;", Case.Sensitive, "14 D-102: the tool allows CSPS_Zap only on a loopback server with a port.");
        connection.ShouldContain("Database=CSPS_Zap;", Case.Sensitive);
        connection.ShouldContain("${{ env.SQL_SA_PASSWORD }}");
        code.ShouldContain(line => line.StartsWith("DataProtection__CertificateBase64: ${{ env.ZAP_CI_DP_CERT }}", StringComparison.Ordinal), "The invite is protected with the job's own Data Protection certificate.");
        code.ShouldContain(line => line.StartsWith("DataProtection__CertificatePassword: ${{ env.ZAP_CI_DP_PASSWORD }}", StringComparison.Ordinal));

        EveryStepExcept("bootstrap manager").ShouldNotContain(
            step => step.Lines.Any(line => line.Contains("CSPS_BOOTSTRAP_CONNECTION", StringComparison.Ordinal)),
            "The bootstrap connection is set on that one step only (T-14-33).");
        WorkflowText.Lines(ZapPath).Where(line => line.Contains("--confirm-database", StringComparison.Ordinal)).ToList()
            .ShouldAllBe(line => line.Contains("--confirm-database CSPS_Zap", StringComparison.Ordinal), "Only CSPS_Zap is ever named as the target (14 D-102).");
    }

    [Fact]
    public void TheSignInStepMasksEveryValueBeforeUseAndKeepsTheTokenOutOfUploadedFolders()
    {
        var steps = WorkflowText.Steps(TheJob().Lines);
        var signIn = Step(steps, "sign in");
        var code = signIn.Where(line => !line.StartsWith('#')).ToList();
        var text = string.Join('\n', code);

        var mailbox = code.Single(line => line.StartsWith("CSPS_CI_MAILBOX_CONNECTION:", StringComparison.Ordinal));
        mailbox.ShouldContain("Database=CSPS_Zap;", Case.Sensitive);
        mailbox.ShouldContain("Server=127.0.0.1,1433;", Case.Sensitive);
        EveryStepExcept("sign in").ShouldNotContain(
            step => step.Lines.Any(line => line.Contains("CSPS_CI_MAILBOX_CONNECTION", StringComparison.Ordinal)),
            "The mailbox connection is set on the sign-in step only (T-14-33).");

        text.ShouldContain("node web/scripts/zap-signin.mjs --origin https://localhost:7028 --email zap-manager@example.test");
        text.ShouldContain("ZAP_MANAGER_PASSWORD=\"$password\" node web/scripts/zap-signin.mjs", Case.Sensitive, "The password reaches the one command that needs it and no other process.");
        EveryStepExcept("sign in").ShouldNotContain(
            step => step.Lines.Any(line => line.Contains("ZAP_MANAGER_PASSWORD", StringComparison.Ordinal)),
            "The password is never set for another step.");

        var lines = text.Split('\n').Select(line => line.Trim()).ToList();
        var passwordAt = lines.FindIndex(line => RandomAssignment.IsMatch(line) && line.StartsWith("password=", StringComparison.Ordinal));
        passwordAt.ShouldBeGreaterThanOrEqualTo(0, "The password is made in this step with openssl rand.");
        IsMaskLine(lines[passwordAt + 1], "password").ShouldBeTrue("The password is masked on the very next line.");

        var uses = lines.Select((line, index) => (line, index)).Where(entry => entry.line.Contains("$token", StringComparison.Ordinal) || entry.line.Contains("${token}", StringComparison.Ordinal)).ToList();
        uses.ShouldNotBeEmpty();
        IsMaskLine(uses[0].line, "token").ShouldBeTrue("The first use of the token after it is read is the mask line.");
        lines.ShouldNotContain(line => line.StartsWith("echo ", StringComparison.Ordinal) && !line.StartsWith("echo \"::add-mask::", StringComparison.Ordinal), "Nothing else is echoed in the sign-in step.");
        text.ShouldNotContain("set -x");
        text.ShouldNotContain("GITHUB_ENV", Case.Sensitive, "The token and the password never go to the job environment: later steps would all see them.");
        text.ShouldNotContain("GITHUB_OUTPUT", Case.Sensitive);
        text.ShouldContain("$RUNNER_TEMP/zap-secrets", Case.Sensitive, "The token file sits under the runner temp folder, outside every uploaded folder.");
        text.ShouldNotContain("zap-wrk");
        text.ShouldNotContain("artifacts/");

        var all = string.Join('\n', WorkflowText.Lines(ZapPath));
        all.ShouldNotContain("rejectUnauthorized", Case.Sensitive, "TLS is checked against the job's own certificate, never switched off.");
        all.ShouldNotContain("NODE_TLS_REJECT_UNAUTHORIZED", Case.Sensitive);
    }

    [Fact]
    public void TheKestrelCertificatesPublicPartIsKeptSoTheSignInChecksTls()
    {
        var secrets = StepText("throwaway secrets");
        secrets.ShouldContain("echo \"ZAP_CI_KESTREL_CERT=$RUNNER_TEMP/zap-certs/kestrel.crt\" >> \"$GITHUB_ENV\"", Case.Sensitive);
        secrets.Split('\n').Where(line => line.TrimStart().StartsWith("rm -f", StringComparison.Ordinal)).ToList()
            .ShouldAllBe(line => !line.Contains("kestrel.crt", StringComparison.Ordinal), "The public certificate stays; the private keys and the PFX files are removed.");
        secrets.ShouldContain("kestrel.key", Case.Sensitive);
        secrets.Split('\n').Single(line => line.TrimStart().StartsWith("rm -f", StringComparison.Ordinal)).ShouldContain("$certs/kestrel.key", Case.Sensitive, "The Kestrel private key is still removed.");
    }

    [Fact]
    public void TheSignedInScanSendsTheTokenToLocalhostOnlyAndOnlyOnItsOwnStep()
    {
        var steps = WorkflowText.Steps(TheJob().Lines);
        var scan = Step(steps, "signed-in zap scan").Where(line => !line.StartsWith('#')).ToList();
        var text = string.Join('\n', scan);

        text.ShouldContain("ZAP_AUTH_HEADER_VALUE=\"Bearer $(cat \"$RUNNER_TEMP/zap-secrets/token\")\"", Case.Sensitive, "The token is read from the file on this step only.");
        text.ShouldContain("-e ZAP_AUTH_HEADER_VALUE", Case.Sensitive, "The value is passed to the container by name, never written in the command line.");
        text.ShouldContain("-e ZAP_AUTH_HEADER_SITE=localhost:7028", Case.Sensitive, "14 D-04: the header goes to localhost:7028 only.");

        // WR-03: the plan's own requests also carry the token through ${ZAP_ACCESS_TOKEN}, so the scan does not rest on one
        // ZAP feature. The value is read from the file here and handed over by name only.
        text.ShouldContain("ZAP_ACCESS_TOKEN=\"$(cat \"$RUNNER_TEMP/zap-secrets/token\")\"", Case.Sensitive, "The token is read from the file on this step only.");
        text.ShouldContain("export ZAP_AUTH_HEADER_VALUE ZAP_ACCESS_TOKEN", Case.Sensitive);
        text.ShouldContain("-e ZAP_ACCESS_TOKEN ", Case.Sensitive, "The value is passed to the container by name, never written in the command line.");
        text.ShouldNotContain("-e ZAP_ACCESS_TOKEN=", Case.Sensitive);
        EveryStepExcept("signed-in zap scan").ShouldNotContain(
            step => step.Lines.Any(line => line.Contains("ZAP_ACCESS_TOKEN", StringComparison.Ordinal)),
            "Only the signed-in scan step holds the token in its environment (T-14-33).");
        text.ShouldContain("docker run --rm --network host");
        text.ShouldContain("\"$ZAP_IMAGE\"");
        text.ShouldContain("/zap/plan/ci-signed-in-plan.yaml");
        text.ShouldContain("-cmd -autorun");
        text.ShouldContain("artifacts/zap-plan:/zap/plan:ro", Case.Sensitive, "The finished plan is mounted read only.");
        text.ShouldContain("$RUNNER_TEMP/zap-wrk-signed-in", Case.Sensitive, "The signed-in report has its own folder, apart from the token and the signed-out report.");
        text.ShouldContain("chmod 777", Case.Sensitive);
        text.ShouldNotContain("--privileged");
        text.ShouldNotContain("zap-secrets/token\" >", Case.Sensitive);

        EveryStepExcept("signed-in zap scan").ShouldNotContain(
            step => step.Lines.Any(line => line.Contains("ZAP_AUTH_HEADER", StringComparison.Ordinal)),
            "Only the signed-in scan step knows the auth header (T-14-33).");
        WorkflowText.Lines(ZapPath).Where(line => !line.TrimStart().StartsWith('#')).ToList()
            .ShouldNotContain(line => line.Contains("ZAP_AUTH_HEADER", StringComparison.Ordinal) && !line.Contains("ZAP_AUTH_HEADER_VALUE", StringComparison.Ordinal) && !line.Contains("ZAP_AUTH_HEADER_SITE=localhost:7028", StringComparison.Ordinal), "Only the value and the site are set.");

        var plan = Step(steps, "signed-in plan");
        plan.ShouldContain("run: node web/scripts/zap-requests.mjs");
    }

    [Fact]
    public void TheSignedInReportIsTriagedSecretScannedAndUploadedLikeTheSignedOutOne()
    {
        var steps = WorkflowText.Steps(TheJob().Lines);

        var triage = Step(steps, "signed-in triage");
        triage.ShouldContain("if: ${{ !cancelled() }}", "A failed scan still shows what the report holds.");
        triage.ShouldContain("run: node web/scripts/zap-triage.mjs \"$RUNNER_TEMP/zap-wrk-signed-in/zap-report.json\" .github/zap/rules.tsv https://localhost:7028 0 0", "No spider runs here, so no URL count is needed (14 D-03).");

        var leaks = Step(steps, "signed-in secret scan");
        leaks.ShouldContain("id: leaks_signed_in");
        leaks.ShouldContain("if: ${{ !cancelled() }}");
        var text = string.Join('\n', leaks);
        text.ShouldContain("gitleaks dir \"$RUNNER_TEMP/zap-wrk-signed-in\" --redact --no-banner --verbose");
        var signedOut = string.Join('\n', Step(steps, "report secret scan"));
        Regex.Match(text, @"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value
            .ShouldBe(Regex.Match(signedOut, @"https://github\.com/gitleaks/gitleaks/releases/download/v[0-9.]+/gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value, "The same pinned tarball.");
        Regex.Match(text, @"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value
            .ShouldBe(Regex.Match(signedOut, @"[0-9a-f]{64}  gitleaks_[0-9.]+_linux_x64\.tar\.gz").Value, "The same SHA-256.");
        text.IndexOf("sha256sum -c", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("tar -xzf", StringComparison.Ordinal), "The tarball is checked before it is unpacked.");

        var upload = Step(steps, "upload signed-in report");
        upload.ShouldContain(line => line.StartsWith("uses: actions/upload-artifact@", StringComparison.Ordinal));
        upload.ShouldContain("name: zap-ci-signed-in-report");
        upload.ShouldContain("retention-days: 7");
        upload.ShouldContain("path: ${{ runner.temp }}/zap-wrk-signed-in", "Only the signed-in report folder leaves the runner; the token file is elsewhere.");
        upload.ShouldContain(line => line.StartsWith("if: ${{ !cancelled() && steps.leaks_signed_in.outcome == 'success' }}", StringComparison.Ordinal), "A report that failed the secret scan is never uploaded (T-14-22).");
    }

    [Fact]
    public void TheSignedInScanAddsNoWriteRightNoSecretAndNoNewImage()
    {
        var lines = WorkflowText.Lines(ZapPath);
        WorkflowText.Section(TheJob().Lines, "permissions").Select(line => line.Trim()).ToList().ShouldBe(["contents: read"]);
        lines.ShouldNotContain(line => line.Contains("secrets.", StringComparison.Ordinal), "Only values made in the job are used, so a fork pull request run is unchanged (14 D-91).");
        lines.Where(line => !line.TrimStart().StartsWith('#') && line.Contains("docker run", StringComparison.Ordinal)).Count().ShouldBe(3, "The SQL container, the signed-out scan and the signed-in scan are the only containers.");
    }

    private static List<(string Name, List<string> Lines)> EveryStepExcept(string name) =>
        WorkflowText.Steps(TheJob().Lines)
            .Select(step => (Name: WorkflowText.StepName(step) ?? string.Empty, Lines: step.Select(line => line.Trim()).Where(line => !line.StartsWith('#')).ToList()))
            .Where(step => step.Name != name)
            .ToList();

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
