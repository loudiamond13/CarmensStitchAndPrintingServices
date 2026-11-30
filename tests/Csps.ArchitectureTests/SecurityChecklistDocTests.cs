using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using static Csps.ArchitectureTests.MarkdownDoc;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the SEC-05 pre-release security checklist (<c>docs/operations/security-checklist.md</c>, PRD 11.5,
/// 14 D-22 to D-24). Every required check has one row with a valid status, every evidence path exists from the repository
/// root, a Done row cites a test or a workflow, a Pending row names the plan that finishes it, and the Sign-off section
/// holds only <c>Signed: owner, YYYY-MM-DD</c>, never while a row is Pending (threat T-14-49).
/// </summary>
public sealed partial class SecurityChecklistDocTests
{
    private const string ChecklistPath = "docs/operations/security-checklist.md";
    private const string ChecksHeading = "## Checks";
    private const string AlertsHeading = "## CodeQL alerts";
    private const string HowToSignHeading = "## How to sign";
    private const string SignOffHeading = "## Sign-off";
    private const string AuditExceptionsPath = "docs/audit-exceptions.json";
    private const string ContextPath = ".planning/phases/14-hardening-release-readiness/14-CONTEXT.md";
    private const string Phase9RecordPath = ".planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md";
    private const string WorkflowFolder = ".github/workflows/";
    private const string NotYet = "Not yet";
    private const string Done = "Done";
    private const string Pending = "Pending";
    private const string SignedTemplate = "`Signed: owner, YYYY-MM-DD`";
    private const string NotApplicable = "N/A";
    private const string TestEvidence = "`tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs`";

    private static readonly string[] ExpectedColumns = ["Check", "Evidence", "Status", "Date"];

    private static readonly string[] ExpectedAlertColumns = ["Alert", "Rule", "Location", "Outcome"];

    private static readonly string[] ValidStatuses = [Done, Pending, NotApplicable];

    // Required checks that may be N/A. None today: adding one needs the owner's ruling.
    private static readonly string[] RequiredMayBeNotApplicable = [];

    private static readonly DateOnly FixtureLatestDate = new(2026, 12, 31);

    private static readonly Lazy<Dictionary<string, List<string>>> ContextRulings = new(() => OwnerRulings(Read(ContextPath)));

    // The 11 open code-scanning alerts plan 14-03 gave an outcome.
    private static readonly string[] CodeqlAlerts = ["3", "4", "5", "13", "14", "15", "16", "17", "18", "19", "23"];

    // Each id must appear in the Check column of exactly one row, and that row must cite each listed evidence (a file name,
    // with #job for a workflow job). An id is not matched inside a longer id (CAPEC-1 vs CAPEC-112).
    private static readonly RequiredCheck[] FixedRequiredChecks =
    [
        new("CWE Top 25 and ATT&CK review", ["security-review.md", "SecurityReviewDocTests.cs"]),
        new("Per-phase security reviews", ["security-review.md", "SecurityReviewDocTests.cs"]),
        new("The owner reads the review sentences", ["security-review.md"], OwnerAcceptance: true),
        new("CodeQL runs on every pull request", ["codeql.yml#analyze", "SecurityWorkflowTests.cs"]),
        new("CodeQL has zero open alerts", ["codeql.yml#analyze"]),
        new("Gitleaks scans for secrets", ["hygiene.yml#secrets", "ci.yml#gate", "HygieneWorkflowTests.cs"]),
        new("Secret scanning has zero open alerts", ["hygiene.yml#secrets"]),
        new("Dependency gate", ["ci.yml#gate", "audit-exceptions.json", "audit-policy.test.ts", "BuildConfigTests.cs"]),
        new("License gate", ["ci.yml#gate", "license-exceptions.json", "license-policy.test.ts"]),
        new("Dependency review", ["hygiene.yml#dependency-review", "SecurityWorkflowTests.cs"]),
        new("New packages need a recorded approval", ["DependencyRegistryTests.cs", "package-check.test.ts"]),
        new("CI ZAP scan, signed out", ["zap.yml#zap-ci", "ZapWorkflowTests.cs", "zap-triage.test.ts"]),
        new("CI ZAP scan, signed in", ["zap.yml#zap-ci", "zap-signin.test.ts", "CiMailboxTargetGuardTests.cs"]),
        new("A deploy needs a passing ZAP scan", ["deploy.test.ts"]),
        new("The deploy keeps certificate checks on", ["deploy.test.ts"]),
        new("Live ZAP scan", ["live-audit.yml#live-audit", "LiveAuditWorkflowTests.cs"]),
        new("CAPEC-66", ["NoInlineSqlTests.cs"]),
        new("CAPEC-63", ["lint-rules.node.test.ts", "SecurityHeadersTests.cs", "ShellHeadTests.cs"]),
        new("CAPEC-62", ["CsrfHeaderTests.cs", "VerifyCodeEndpointTests.cs"]),
        new("CAPEC-112", ["LockoutTests.cs", "RateLimitTests.cs", "CrossTicketCapTests.cs"]),
        new("CAPEC-593", ["RefreshRotationTests.cs", "SessionRevocationTests.cs", "RefreshEndpointTests.cs"]),
        new("CAPEC-1", ["AuthorizationCoverageTests.cs"]),
        new("Authorization matrix", ["AuthorizationMatrixTests.cs"]),
        new("Security headers", ["SecurityHeadersTests.cs", "WebConfigTests.cs"]),
        new("The live site sends one X-Frame-Options DENY", ["live-audit.yml#live-audit", "live-checks.test.ts"]),
        new("OpenAPI and Scalar answer 404 in Production", ["OpenApiExposureTests.cs", "live-audit.yml#live-audit"]),
        new("Data Protection keys are encrypted with the host certificate", ["DataProtectionTests.cs"]),
        new("Service worker cache rule", ["pwa-build.test.ts", "pwa.spec.ts"]),
        new("Scanner traffic", ["AnalyticsBotsTests.cs"]),
        new("Restore drill", ["Restore-BackupDrill.ps1", "RestoreDrillScriptTests.cs"]),
        new("LEGAL-06 runbooks", ["OperationsRunbookTests.cs"]),
    ];

    // The Phase 9 accepted risks come from 09-SECURITY.md, so a risk added there needs its own row here too (14 D-83).
    private static readonly Lazy<RequiredCheck[]> AllRequiredChecks = new(() =>
        [.. FixedRequiredChecks, .. AcceptedRiskIds(Read(Phase9RecordPath)).Select(id => new RequiredCheck(id, ["09-SECURITY.md"], OwnerAcceptance: true))]);

    private static RequiredCheck[] RequiredChecks => AllRequiredChecks.Value;

    [Fact]
    public void ThePhase9AcceptedRisksAreRequiredRows()
    {
        var recorded = AcceptedRiskIds(Read(Phase9RecordPath));
        recorded.ShouldNotBeEmpty("09-SECURITY.md lists its accepted risks as AR-09-NN table rows.");
        RequiredChecks.Where(check => check.OwnerAcceptance && check.Id.StartsWith("AR-09-", StringComparison.Ordinal)).Select(check => check.Id)
            .ShouldBe(recorded, "Every accepted risk in 09-SECURITY.md is a required owner acceptance row (14 D-83).");
    }

    [Fact]
    public void TheChecksTableHasTheExpectedColumns() =>
        string.Join(" | ", TableAfter(ReadChecklist(), ChecksHeading).Header)
            .ShouldBe(string.Join(" | ", ExpectedColumns), "The Checks table columns must be: Check | Evidence | Status | Date.");

    [Fact]
    public void EveryRequiredCheckHasExactlyOneRow() =>
        RequiredRowProblems(TableAfter(ReadChecklist(), ChecksHeading).Rows, RequiredChecks)
            .ShouldBeEmpty("PRD 11.5 and 14 D-22 to D-24, D-38, D-39, D-83, D-86, D-107: every pre-release check has its own row and evidence.");

    [Fact]
    public void ARequiredRowThatDropsItsEvidenceOrNamesTwoChecksIsCaught()
    {
        RequiredCheck[] required = [new("OpenAPI and Scalar answer 404", ["OpenApiExposureTests.cs", "live-audit.yml#live-audit"]), new("AR-09-01", ["09-SECURITY.md"]), new("AR-09-02", ["09-SECURITY.md"])];
        const string openApi = "OpenAPI and Scalar answer 404 in Production";
        const string both = "`tests/Csps.Server.IntegrationTests/Http/OpenApiExposureTests.cs`, `.github/workflows/live-audit.yml#live-audit`";
        const string phase9 = "`.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`";

        RequiredRowProblems([[openApi, both, Pending, NotYet], ["AR-09-01", phase9, Pending, NotYet], ["AR-09-02", phase9, Pending, NotYet]], required).ShouldBeEmpty();

        RequiredRowProblems([[openApi, "`tests/Csps.Server.IntegrationTests/Http/OpenApiExposureTests.cs`", Pending, NotYet], ["AR-09-01", phase9, Pending, NotYet], ["AR-09-02", phase9, Pending, NotYet]], required)
            .ShouldHaveSingleItem().ShouldContain("live-audit.yml#live-audit");
        RequiredRowProblems([[openApi, "`.github/workflows/live-audit.yml#zap`, OpenApiExposureTests.cs", Pending, NotYet], ["AR-09-01", phase9, Pending, NotYet], ["AR-09-02", phase9, Pending, NotYet]], required)
            .Count.ShouldBe(2, "A file named outside back-ticks or under another job does not count.");
        RequiredRowProblems([[openApi, both, Pending, NotYet], ["AR-09-01 and AR-09-02", phase9, Pending, NotYet]], required)
            .ShouldHaveSingleItem().ShouldContain("more than one required check");
        RequiredRowProblems([["AR-09-01", phase9, Pending, NotYet], ["AR-09-02", phase9, Pending, NotYet]], required)
            .ShouldHaveSingleItem().ShouldContain("found 0");
    }

    [Fact]
    public void EveryRowHasAValidStatus() =>
        StatusProblems(TableAfter(ReadChecklist(), ChecksHeading).Rows, RequiredChecks.Select(check => check.Id), RequiredMayBeNotApplicable).ShouldBeEmpty();

    // A required check, the evidence its row must cite, and whether only an owner ruling can finish it.
    private sealed record RequiredCheck(string Id, string[] Evidence, bool OwnerAcceptance = false);

    private static List<string> RequiredRowProblems(List<List<string>> rows, IReadOnlyCollection<RequiredCheck> required)
    {
        var problems = new List<string>();
        foreach (var check in required)
        {
            var matching = rows.Where(row => ContainsId(row[0], check.Id)).ToList();
            if (matching.Count != 1)
            {
                problems.Add($"'{check.Id}' must be in exactly one Check cell (found {matching.Count}).");
                continue;
            }

            var tokens = BackTicked().Matches(matching[0][1]).Select(match => match.Groups["name"].Value).ToList();
            foreach (var evidence in check.Evidence.Where(evidence => !tokens.Any(token => token == evidence || token.EndsWith("/" + evidence, StringComparison.Ordinal))))
            {
                problems.Add($"'{check.Id}' must cite `{evidence}` in its Evidence cell.");
            }
        }

        foreach (var row in rows)
        {
            var ids = required.Where(check => ContainsId(row[0], check.Id)).Select(check => check.Id).ToList();
            if (ids.Count > 1)
            {
                problems.Add($"'{row[0]}' matches more than one required check ({string.Join(", ", ids)}); give each its own row.");
            }
        }

        return problems;
    }

    [Fact]
    public void EveryEvidencePathExistsFromTheRepositoryRoot()
    {
        var problems = TableAfter(ReadChecklist(), ChecksHeading).Rows
            .SelectMany(row => EvidenceProblems(row[1]).Select(problem => $"{row[0]}: {problem}"))
            .ToList();

        problems.ShouldBeEmpty("Evidence names repository files and workflow jobs that exist (SEC-05).");
    }

    [Fact]
    public void AnEvidenceCellNamingAMadeUpPathOrJobIsCaught()
    {
        EvidenceProblems("`tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs`").ShouldBeEmpty();
        EvidenceProblems("`.github/workflows/zap.yml#zap-ci`").ShouldBeEmpty();

        EvidenceProblems("`tests/Csps.ArchitectureTests/NoSuchChecklistTests.cs`").ShouldHaveSingleItem().ShouldContain("does not exist");
        EvidenceProblems("`.github/workflows/zap.yml#no-such-job`").ShouldHaveSingleItem().ShouldContain("has no job");
        EvidenceProblems("`tests/Csps.ArchitectureTests/RepoRoot.cs#a-job`").ShouldHaveSingleItem().ShouldContain("only a workflow");
        EvidenceProblems("`SecurityChecklistDocTests.cs`").ShouldHaveSingleItem().ShouldContain("does not exist");
        EvidenceProblems("`../outside/file.cs`").ShouldHaveSingleItem().ShouldContain("repository path");
        EvidenceProblems("`C:/outside/file.cs`").ShouldHaveSingleItem().ShouldContain("repository path");
        EvidenceProblems("Plan 14-27 only").ShouldHaveSingleItem().ShouldContain("no evidence");
    }

    // Windows ignores letter case and a trailing space, Linux CI does not, so a path must match the name on disk exactly.
    [Fact]
    public void AnEvidencePathMayBeARootFileAndMustMatchTheLetterCase()
    {
        EvidenceProblems("`Directory.Packages.props`").ShouldBeEmpty();

        EvidenceProblems("`directory.packages.props`").ShouldHaveSingleItem().ShouldContain("does not exist");
        EvidenceProblems("`tests/csps.ArchitectureTests/RepoRoot.cs`").ShouldHaveSingleItem().ShouldContain("does not exist");
        EvidenceProblems("`tests/Csps.ArchitectureTests/reporoot.cs`").ShouldHaveSingleItem().ShouldContain("does not exist");
        EvidenceProblems("`tests/Csps.ArchitectureTests/RepoRoot.cs `").ShouldHaveSingleItem().ShouldContain("does not exist");
    }

    [Fact]
    public void ALonePipeLineIsReportedAsAShortRowNotACrash()
    {
        Cells("|").ShouldBeEmpty();
        Cells("  |  ").ShouldBeEmpty();
        Cells("| a | b |").ShouldBe(["a", "b"]);

        var text = string.Join('\n', ChecksHeading, "", "| Check | Evidence | Status | Date |", "|---|---|---|---|", "|", "");
        Should.Throw<ShouldAssertException>(() => TableAfter(text, ChecksHeading)).Message.ShouldContain("0 cells instead of 4");
    }

    [Fact]
    public void ADoneRowCitesATestOrAWorkflowAndARealDate()
    {
        var rows = TableAfter(ReadChecklist(), ChecksHeading).Rows;
        var problems = DoneEvidenceProblems(rows, RequiredChecks);
        problems.AddRange(DateProblems(rows, LatestAllowedToday()));

        problems.ShouldBeEmpty("14 D-22: a check is Done only with its evidence.");
    }

    // An owner acceptance (D-86, AR-09-01 to AR-09-05) is proven only by the owner's dated ruling in 14-CONTEXT.md.
    [Fact]
    public void AnOwnerAcceptanceRowIsDoneOnlyWithAnOwnerRuling()
    {
        RequiredCheck[] required = [new("AR-09-01", ["09-SECURITY.md"], OwnerAcceptance: true), new("CAPEC-66", ["NoInlineSqlTests.cs"])];
        const string phase9 = "`.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`";
        const string ruling = "`.planning/phases/14-hardening-release-readiness/14-CONTEXT.md#D-68`";
        const string test = "`tests/Csps.ArchitectureTests/NoInlineSqlTests.cs`";

        DoneEvidenceProblems([["AR-09-01 photo addresses", $"{phase9}, {ruling}", Done, "2026-11-30"]], required).ShouldBeEmpty();
        DoneEvidenceProblems([["CAPEC-66 SQL injection", test, Done, "2026-11-30"]], required).ShouldBeEmpty();

        DoneEvidenceProblems([["AR-09-01 photo addresses", phase9, Done, "2026-11-30"]], required).ShouldHaveSingleItem().ShouldContain("owner ruling");
        DoneEvidenceProblems([["AR-09-01 photo addresses", $"{phase9}, {test}", Done, "2026-11-30"]], required).ShouldHaveSingleItem().ShouldContain("owner ruling");
        DoneEvidenceProblems([["CAPEC-66 SQL injection", ruling, Done, "2026-11-30"]], required).ShouldHaveSingleItem().ShouldContain("test file or workflow");
    }

    [Fact]
    public void ARulingCitedAsEvidenceMustExistAndBeMarkedAsTheOwners()
    {
        var rulings = OwnerRulings(string.Join('\n',
            "- **D-114 (a fixture):** the owner accepts it. (owner, 2026-12-01)",
            "- **D-115:** **Not an owner ruling:**",
            "- **D-116 (a fixture):** a bad date. (owner, 2026-13-45)"));
        const string context = "`.planning/phases/14-hardening-release-readiness/14-CONTEXT.md";

        EvidenceProblems($"{context}#D-114`", rulings).ShouldBeEmpty();

        EvidenceProblems($"{context}#D-999`", rulings).ShouldHaveSingleItem().ShouldContain("no ruling D-999");
        EvidenceProblems($"{context}#D-115`", rulings).ShouldHaveSingleItem().ShouldContain("(owner, YYYY-MM-DD)");
        EvidenceProblems($"{context}#D-116`", rulings).ShouldHaveSingleItem().ShouldContain("(owner, YYYY-MM-DD)");
        EvidenceProblems("`docs/operations/security-review.md#D-114`", rulings).ShouldHaveSingleItem().ShouldContain("14-CONTEXT.md");

        // The real 14-CONTEXT.md: D-68 is an owner ruling, D-22 is a discuss-phase decision with no owner mark.
        EvidenceProblems($"{context}#D-68`").ShouldBeEmpty();
        EvidenceProblems($"{context}#D-22`").ShouldHaveSingleItem().ShouldContain("(owner, YYYY-MM-DD)");
    }

    [Fact]
    public void APendingRowNamesThePlanThatFinishesItAndHasNoDate()
    {
        var problems = new List<string>();
        foreach (var row in TableAfter(ReadChecklist(), ChecksHeading).Rows.Where(row => row[2] == Pending))
        {
            if (!PlanReference().IsMatch(row[1]))
            {
                problems.Add($"'{row[0]}' is Pending but its Evidence does not say which plan finishes it (Plan 14-NN: reason).");
            }

            if (row[3] != NotYet)
            {
                problems.Add($"'{row[0]}' is Pending, so its date must read '{NotYet}'.");
            }
        }

        problems.ShouldBeEmpty();
    }

    [Fact]
    public void TheDependencyRowNamesEachAuditExceptionAndItsReviewDate()
    {
        var row = TableAfter(ReadChecklist(), ChecksHeading).Rows.Single(candidate => ContainsId(candidate[0], "Dependency gate"));
        var text = row[0] + " " + row[1];

        using var exceptions = JsonDocument.Parse(File.ReadAllText(RepoRoot.PathOf(AuditExceptionsPath)));
        var entries = exceptions.RootElement.GetProperty("npmAuditExceptions").EnumerateArray().ToList();
        entries.ShouldNotBeEmpty();

        foreach (var entry in entries)
        {
            var id = entry.GetProperty("id").GetString()!;
            var reviewBy = entry.GetProperty("reviewBy").GetString()!;
            text.ShouldContain(id, Case.Sensitive, $"The dependency row must name the accepted advisory {id} (14 D-47).");
            text.ShouldContain(reviewBy, Case.Sensitive, $"The dependency row must give the review date {reviewBy} for {id}.");
        }

        text.ShouldContain("14 D-47");
        text.ShouldContain("Dependabot alert 6", Case.Sensitive, "14 D-47 also dismissed Dependabot alert 6 (minimatch) with the owner's yes.");
    }

    [Fact]
    public void TheCodeqlAlertTableGivesAnOutcomeForEachOfTheElevenAlerts()
    {
        var table = TableAfter(ReadChecklist(), AlertsHeading);

        string.Join(" | ", table.Header).ShouldBe(string.Join(" | ", ExpectedAlertColumns));
        table.Rows.Select(row => row[0]).ShouldBe(CodeqlAlerts, ignoreOrder: true, "Plan 14-03's 11 alerts, each once.");
        table.Rows.Where(row => row[3].Length == 0).Select(row => row[0]).ShouldBeEmpty("Every alert has an outcome.");
    }

    [Fact]
    public void TheHowToSignSectionGivesTheOwnersStepsAndTheExactLine()
    {
        var section = string.Join('\n', SectionAfter(ReadChecklist(), HowToSignHeading));

        section.ShouldContain("\"signed\"", Case.Sensitive, "The owner replies \"signed\" in chat (14 D-22).");
        section.ShouldContain("Signed: owner, YYYY-MM-DD", Case.Sensitive);
    }

    [Fact]
    public void TheHowToSignStepsNameEveryPlanThatFinishesAPendingRow()
    {
        var text = ReadChecklist();
        var section = string.Join('\n', SectionAfter(text, HowToSignHeading));
        var plans = TableAfter(text, ChecksHeading).Rows.Where(row => row[2] == Pending)
            .SelectMany(row => PlanReference().Matches(row[1]).Select(match => match.Value["Plan ".Length..]))
            .Distinct(StringComparer.Ordinal);

        foreach (var plan in plans)
        {
            section.ShouldContain(plan, Case.Sensitive, $"A Pending row is finished by plan {plan}, so 'How to sign' names it.");
        }

        ReadChecklist().ShouldContain("job id", Case.Sensitive, "The part after # is the job id (the key under jobs:), not the name GitHub shows.");
    }

    [Fact]
    public void TheSignOffSectionFollowsTheRule() =>
        SignOffProblems(ReadChecklist(), LatestAllowedToday()).ShouldBeEmpty("Only 'Signed: owner, YYYY-MM-DD', and only when no row is Pending (14 D-22).");

    [Fact]
    public void ASignedLineMustReadSignedOwnerAndARealDate()
    {
        SignOffProblems(Fixture(Done, "")).ShouldBeEmpty();
        SignOffProblems(Fixture(Done, "Signed: owner, 2026-12-01")).ShouldBeEmpty();

        SignOffProblems(Fixture(Done, "Signed: Jane Doe, 2026-12-01")).ShouldHaveSingleItem().ShouldContain("Signed: owner, YYYY-MM-DD");
        SignOffProblems(Fixture(Done, "Signed: owner, 2026-13-45")).ShouldHaveSingleItem().ShouldContain("real date");
        SignOffProblems(Fixture(Done, "Signed: owner, 2026-12-01 by phone")).ShouldHaveSingleItem().ShouldContain("Signed: owner, YYYY-MM-DD");
        SignOffProblems(Fixture(Done, "Signed: owner, 2026-12-01\nSigned: owner, 2026-12-02")).ShouldHaveSingleItem().ShouldContain("one Signed line");
    }

    [Fact]
    public void NoTableLineSitsOutsideTheNamedTables() =>
        StrayTableLines(ReadChecklist(), ChecksHeading, AlertsHeading).ShouldBeEmpty("Every row belongs to the Checks or the CodeQL alerts table.");

    [Fact]
    public void ATableLineOutsideTheChecksTableFails()
    {
        var done = Row("A check", TestEvidence, Done, "2026-11-30");
        var pending = Row("A late check", TestEvidence, Pending, NotYet);
        const string signed = "Signed: owner, 2026-12-01";

        SignOffProblems(Fixture([done], signed)).ShouldBeEmpty();

        // A blank line splits the table: the Pending row under it was dropped by the old reader.
        Should.Throw<ShouldAssertException>(() => SignOffProblems(Fixture([done, "", pending], signed)))
            .Message.ShouldContain("outside the '## Checks' table");

        // A row after the table, in another section, as a quote, or in a table with no leading pipe.
        SignOffProblems(Fixture([done], signed, "## Notes", "", pending, "")).ShouldContain(problem => problem.Contains("outside", StringComparison.Ordinal));
        SignOffProblems(Fixture([done], signed, "## Notes", "", "> " + pending, "")).ShouldContain(problem => problem.Contains("outside", StringComparison.Ordinal));
        SignOffProblems(Fixture([done], signed, "## Notes", "", "Check | Status", "--- | ---", "A late check | Pending", ""))
            .ShouldContain(problem => problem.Contains("outside", StringComparison.Ordinal));
    }

    [Fact]
    public void ASignedLineAnywhereButTheStartOfALineInSignOffFails()
    {
        const string signed = "Signed: owner, 2026-12-01";
        var done = Row("A check", TestEvidence, Done, "2026-11-30");
        static void Outside(List<string> problems) => problems.ShouldHaveSingleItem().ShouldContain("outside the Sign-off section");

        // The how-to sentence may quote the exact form in back-ticks.
        SignOffProblems(Fixture([done], "", "## Notes", "", "Add exactly `Signed: owner, YYYY-MM-DD` under Sign-off.", "")).ShouldBeEmpty();

        // In another section, in a comment, in a code fence, as a quote or in lower case.
        Outside(SignOffProblems(Fixture([done], "", "## Notes", "", signed, "")));
        Outside(SignOffProblems(Fixture([done], "", "## Notes", "", $"<!-- {signed} -->", "")));
        Outside(SignOffProblems(Fixture([done], "", "## Notes", "", "```", signed, "```", "")));
        Outside(SignOffProblems(Fixture([done], "", "## Notes", "", "> " + signed, "")));
        Outside(SignOffProblems(Fixture([done], "", "## Notes", "", "signed: owner, 2026-12-01", "")));

        // Indented four spaces it renders as code, not as a signature.
        SignOffProblems(Fixture(Done, "    " + signed)).ShouldHaveSingleItem().ShouldContain("indented");

        // A top-level heading ends the Sign-off section.
        Outside(SignOffProblems(Fixture(Done, $"{signed}\n\n# Appendix\n\nSigned: owner, 2026-12-02")));

        // A second Sign-off heading is refused.
        Should.Throw<ShouldAssertException>(() => SignOffProblems(Fixture(Done, $"{signed}\n\n{SignOffHeading}\n\n{signed}")))
            .Message.ShouldContain("exactly one");
    }

    [Fact]
    public void AStatusThatIsNotExactlyDonePendingOrNotApplicableStopsTheSigning()
    {
        foreach (var status in new[] { "Pendng", "done", "DONE", "N/a", "Done.", "Pending?", "" })
        {
            SignOffProblems(Fixture(status, "Signed: owner, 2026-12-01"))
                .ShouldContain(problem => problem.Contains("not Done or N/A", StringComparison.Ordinal), $"Status '{status}'.");
        }
    }

    [Fact]
    public void ANotApplicableRowNeedsAReasonAndARequiredRowMayNotBeNotApplicable()
    {
        const string signed = "Signed: owner, 2026-12-01";
        const string reason = "N/A: this check covers a feature the app does not have.";

        SignOffProblems(Fixture([Row("A check", $"{reason} {TestEvidence}", "N/A", "2026-11-30")], signed)).ShouldBeEmpty();

        SignOffProblems(Fixture([Row("A check", TestEvidence, "N/A", "2026-11-30")], signed))
            .ShouldHaveSingleItem().ShouldContain("no reason");
        SignOffProblems(Fixture([Row("A check", $"N/A: none. {TestEvidence}", "N/A", "2026-11-30")], signed))
            .ShouldHaveSingleItem().ShouldContain("no reason");
        SignOffProblems(Fixture([Row("CAPEC-66 SQL injection", $"{reason} {TestEvidence}", "N/A", "2026-11-30")], signed))
            .ShouldHaveSingleItem().ShouldContain("may not be N/A");

        // A required check the test lists as allowed may be N/A with its reason.
        List<List<string>> rows = [["CAPEC-66 SQL injection", reason, "N/A", "2026-11-30"]];
        StatusProblems(rows, ["CAPEC-66"], ["CAPEC-66"]).ShouldBeEmpty();
        StatusProblems(rows, ["CAPEC-66"], []).ShouldHaveSingleItem().ShouldContain("may not be N/A");
    }

    // The fixtures run on a fixed clock: the latest allowed date is 2026-12-31.
    [Fact]
    public void ADoneDateOrASignedDateInTheFutureFails()
    {
        SignOffProblems(Fixture([Row("A check", TestEvidence, Done, "2026-12-31")], "Signed: owner, 2026-12-31")).ShouldBeEmpty();

        SignOffProblems(Fixture([Row("A check", TestEvidence, Done, "2027-01-01")], "")).ShouldHaveSingleItem().ShouldContain("future");
        SignOffProblems(Fixture([Row("A check", $"N/A: the feature is not built. {TestEvidence}", NotApplicable, "2099-01-01")], ""))
            .ShouldHaveSingleItem().ShouldContain("future");
        SignOffProblems(Fixture(Done, "Signed: owner, 2027-01-01")).ShouldHaveSingleItem().ShouldContain("future");
    }

    [Fact]
    public void ASignedLineWhileAnyRowIsPendingFails()
    {
        SignOffProblems(Fixture(Pending, "")).ShouldBeEmpty();
        SignOffProblems(Fixture(Pending, "Signed: owner, 2026-12-01")).ShouldHaveSingleItem().ShouldContain("Pending");
    }

    [Fact]
    public void ItCarriesCreatedAndUpdatedTimestamps() =>
        HasTimestampLine(ReadChecklist()).ShouldBeTrue("Under the title: *Created: <ISO 8601 with offset> · Updated: <ISO 8601 with offset>*.");

    // A Windows clone with core.autocrlf checks the doc out with CRLF line ends.
    [Fact]
    public void TheTimestampCheckReadsLfAndCrlfText()
    {
        var text = ReadChecklist();
        HasTimestampLine(text.ReplaceLineEndings("\n")).ShouldBeTrue("LF text");
        HasTimestampLine(text.ReplaceLineEndings("\r\n")).ShouldBeTrue("CRLF text");
    }

    [Fact]
    public void ItHoldsNoPersonalOrMachineDetails()
    {
        foreach (var (pattern, sample) in PrivateDetails)
        {
            pattern.IsMatch(sample).ShouldBeTrue($"Detector {pattern} must catch: {sample}");
        }

        PrivateDetailsIn(ReadChecklist()).ShouldBeEmpty("The checklist is public: no email, local path, server or database name.");
    }

    [Fact]
    public void ItUsesNoLongDash() =>
        ReadChecklist().Where(character => character is '\u2014' or '\u2013').ShouldBeEmpty("Plain punctuation only: no em dash or en dash.");

    // In-memory fixtures use the fixed clock; the real-doc test passes the latest date allowed today.
    private static List<string> SignOffProblems(string text, DateOnly? latestAllowed = null)
    {
        var latest = latestAllowed ?? FixtureLatestDate;
        var rows = TableAfter(text, ChecksHeading).Rows;
        var notReady = rows.Any(row => row[2] is not (Done or NotApplicable));
        var all = Lines(text);
        var (start, end) = SectionRange(all, SignOffHeading);
        var lines = all[start..end].Select(line => line.TrimEnd()).Where(line => line.Length > 0).ToList();
        var problems = StrayTableLines(text, TableHeadings(text))
            .Select(line => $"'{line}' is a table line outside the Checks and CodeQL alerts tables, so no rule reads it.")
            .ToList();
        problems.AddRange(StatusProblems(rows, RequiredChecks.Select(check => check.Id), RequiredMayBeNotApplicable));
        problems.AddRange(DateProblems(rows, latest));
        problems.AddRange(DoneEvidenceProblems(rows, RequiredChecks));

        // Anywhere else, even in a comment, a code block or a quote, a Signed line fails. The how-to may quote the form in back-ticks.
        for (var index = 0; index < all.Length; index++)
        {
            if ((index < start || index >= end) && SignedWord().IsMatch(all[index].Replace(SignedTemplate, "", StringComparison.Ordinal)))
            {
                problems.Add($"Line {index + 1} '{all[index].Trim()}' is a Signed line outside the Sign-off section.");
            }
        }

        foreach (var line in lines)
        {
            var match = SignedLine().Match(line);
            if (char.IsWhiteSpace(line[0]))
            {
                problems.Add($"'{line}' is indented, so it shows as code. A Signed line starts at the beginning of the line.");
            }
            else if (!match.Success)
            {
                problems.Add($"'{line}' is not 'Signed: owner, YYYY-MM-DD'. The Sign-off section holds that one line and nothing else: no comment, code fence or note.");
            }
            else if (!IsRealDate(match.Groups["date"].Value))
            {
                problems.Add($"'{line}' does not give a real date.");
            }
            else if (ParseDate(match.Groups["date"].Value) > latest)
            {
                problems.Add($"'{line}' is dated in the future (after {latest:yyyy-MM-dd}).");
            }
        }

        if (lines.Count > 1)
        {
            problems.Add($"The Sign-off section holds one Signed line at most (found {lines.Count} lines).");
        }

        if (lines.Count > 0 && notReady)
        {
            problems.Add("The checklist is signed while a row is not Done or N/A (still Pending, or a status that is not valid).");
        }

        return problems;
    }

    // The status is exactly Done, Pending or N/A. An N/A row gives its reason, and a required check may be N/A only if listed.
    private static List<string> StatusProblems(List<List<string>> rows, IEnumerable<string> requiredIds, IReadOnlyCollection<string> mayBeNotApplicable)
    {
        var problems = new List<string>();
        foreach (var row in rows)
        {
            if (!ValidStatuses.Contains(row[2], StringComparer.Ordinal))
            {
                problems.Add($"'{row[0]}' has status '{row[2]}'; use exactly Done, Pending or N/A.");
            }
            else if (row[2] == NotApplicable)
            {
                var reason = NotApplicableReason().Match(row[1]);
                if (!reason.Success || reason.Groups["reason"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 3)
                {
                    problems.Add($"'{row[0]}' is N/A but gives no reason: write 'N/A: <reason of three words or more>' in the Evidence cell.");
                }

                var required = requiredIds.FirstOrDefault(id => ContainsId(row[0], id));
                if (required is not null && !mayBeNotApplicable.Contains(required, StringComparer.Ordinal))
                {
                    problems.Add($"'{row[0]}' is the required check '{required}', which may not be N/A.");
                }
            }
        }

        return problems;
    }

    // An Evidence cell holds back-ticked repository paths; a workflow path may add #job. Prose outside the back-ticks is free.
    // A Done row cites a test or a workflow. An owner acceptance row cites the owner's ruling instead, since no test can prove it.
    private static List<string> DoneEvidenceProblems(List<List<string>> rows, IReadOnlyCollection<RequiredCheck> required)
    {
        var problems = new List<string>();
        foreach (var row in rows.Where(row => row[2] == Done))
        {
            var acceptance = required.Any(check => check.OwnerAcceptance && ContainsId(row[0], check.Id));
            var tokens = BackTicked().Matches(row[1]).Select(match => match.Groups["name"].Value).ToList();
            if (acceptance && !tokens.Any(token => RulingToken().IsMatch(token)))
            {
                problems.Add($"'{row[0]}' is an owner acceptance, so it is Done only with the owner ruling as evidence: `{ContextPath}#D-NNN`.");
            }
            else if (!acceptance && !EvidencePaths(row[1]).Any(IsTestOrWorkflow))
            {
                problems.Add($"'{row[0]}' is Done but cites no test file or workflow.");
            }
        }

        return problems;
    }

    // Each ruling bullet in 14-CONTEXT.md by its id (D-NNN), as the lines that start it.
    private static Dictionary<string, List<string>> OwnerRulings(string contextText) =>
        Lines(contextText).Select(line => (Line: line, Match: RulingBullet().Match(line))).Where(entry => entry.Match.Success)
            .GroupBy(entry => entry.Match.Groups["id"].Value, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(entry => entry.Line).ToList(), StringComparer.Ordinal);

    private static List<string> EvidenceProblems(string cell) => EvidenceProblems(cell, ContextRulings.Value);

    private static List<string> EvidenceProblems(string cell, Dictionary<string, List<string>> rulings)
    {
        var tokens = BackTicked().Matches(cell).Select(match => match.Groups["name"].Value).ToList();
        if (tokens.Count == 0)
        {
            return ["names no evidence in back-ticks"];
        }

        var root = RepoRoot.Find();
        var problems = new List<string>();
        foreach (var token in tokens)
        {
            var hash = token.IndexOf('#', StringComparison.Ordinal);
            var path = hash < 0 ? token : token[..hash];
            var job = hash < 0 ? null : token[(hash + 1)..];

            if (!IsRepositoryPath(path, root))
            {
                problems.Add($"'{token}' must be a repository path such as tests/... or .github/workflows/...");
            }
            else if (!ExistsWithExactName(path))
            {
                problems.Add($"'{path}' does not exist in the repository (the letter case must match too)");
            }
            else if (job is not null && path == ContextPath)
            {
                problems.AddRange(RulingProblems(job, rulings));
            }
            else if (job is not null && !path.StartsWith(WorkflowFolder, StringComparison.Ordinal))
            {
                problems.Add($"'{token}': a #job may follow only a workflow file, and a #D-NNN ruling only {ContextPath}");
            }
            else if (job is not null && !WorkflowJobs(path).Contains(job, StringComparer.Ordinal))
            {
                problems.Add($"'{path}' has no job '{job}'");
            }
        }

        return problems;
    }

    // The ruling exists once in 14-CONTEXT.md and its line is marked "(owner, YYYY-MM-DD)" with a real date.
    private static List<string> RulingProblems(string id, Dictionary<string, List<string>> rulings)
    {
        if (!RulingId().IsMatch(id) || !rulings.TryGetValue(id, out var lines))
        {
            return [$"{ContextPath} has no ruling {id}"];
        }

        if (lines.Count != 1)
        {
            return [$"{ContextPath} has {lines.Count} rulings numbered {id}"];
        }

        var mark = OwnerMark().Match(lines[0]);
        return mark.Success && IsRealDate(mark.Groups["date"].Value)
            ? []
            : [$"Ruling {id} is not marked as the owner's with a real date, written (owner, YYYY-MM-DD)"];
    }

    private static bool IsRepositoryPath(string path, string root)
    {
        if (path.Length == 0 || path.Contains('\\', StringComparison.Ordinal)
            || path.StartsWith('/') || path.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        var full = RepoRoot.PathOf(path);
        return full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    // Walks the path one name at a time and compares each name to the one on disk with an ordinal match.
    private static bool ExistsWithExactName(string path)
    {
        var current = RepoRoot.Find();
        foreach (var name in path.Split('/'))
        {
            if (!Directory.Exists(current))
            {
                return false;
            }

            var entry = Directory.EnumerateFileSystemEntries(current)
                .FirstOrDefault(candidate => string.Equals(Path.GetFileName(candidate), name, StringComparison.Ordinal));
            if (entry is null)
            {
                return false;
            }

            current = entry;
        }

        return File.Exists(current);
    }

    private static List<string> EvidencePaths(string cell) =>
        BackTicked().Matches(cell).Select(match => match.Groups["name"].Value.Split('#')[0]).ToList();

    private static bool IsTestOrWorkflow(string path) =>
        (path.StartsWith("tests/", StringComparison.Ordinal) && path.EndsWith(".cs", StringComparison.Ordinal))
        || path.EndsWith(".test.ts", StringComparison.Ordinal)
        || path.EndsWith(".spec.ts", StringComparison.Ordinal)
        || (path.StartsWith(WorkflowFolder, StringComparison.Ordinal) && path.EndsWith(".yml", StringComparison.Ordinal));

    // Top-level keys under jobs: in a workflow file (two-space indent).
    private static List<string> WorkflowJobs(string workflowPath)
    {
        var lines = File.ReadAllLines(RepoRoot.PathOf(workflowPath));
        var start = Array.FindIndex(lines, line => string.Equals(line.TrimEnd(), "jobs:", StringComparison.Ordinal));
        if (start < 0)
        {
            return [];
        }

        return lines.Skip(start + 1)
            .TakeWhile(line => line.Length == 0 || char.IsWhiteSpace(line[0]) || line[0] == '#')
            .Select(line => JobKey().Match(line))
            .Where(match => match.Success)
            .Select(match => match.Groups["job"].Value)
            .ToList();
    }

    private static bool IsRealDate(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static DateOnly ParseDate(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    // One day past today in UTC, so a date written in any time zone today is allowed.
    private static DateOnly LatestAllowedToday() => DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime).AddDays(1);

    // A Done or N/A row has a real date that is not in the future.
    private static List<string> DateProblems(List<List<string>> rows, DateOnly latest)
    {
        var problems = new List<string>();
        foreach (var row in rows.Where(row => row[2] is Done or NotApplicable))
        {
            if (!IsRealDate(row[3]))
            {
                problems.Add($"'{row[0]}' is {row[2]} but its date '{row[3]}' is not a real yyyy-MM-dd date.");
            }
            else if (ParseDate(row[3]) > latest)
            {
                problems.Add($"'{row[0]}' is {row[2]} but its date '{row[3]}' is in the future (after {latest:yyyy-MM-dd}).");
            }
        }

        return problems;
    }

    private static string Fixture(string status, string signOff) =>
        Fixture([Row("A check", TestEvidence, status, "2026-11-30")], signOff);

    // An in-memory checklist: the Checks table with the given rows, any extra lines, then the Sign-off section.
    private static string Fixture(IEnumerable<string> rows, string signOff, params string[] extra)
    {
        List<string> lines = ["# Fixture", "", ChecksHeading, "", "| Check | Evidence | Status | Date |", "|-------|----------|--------|------|"];
        lines.AddRange(rows);
        lines.Add("");
        lines.AddRange(extra);
        lines.AddRange([SignOffHeading, "", signOff, ""]);
        return string.Join('\n', lines);
    }

    private static string Row(string check, string evidence, string status, string date) => $"| {check} | {evidence} | {status} | {date} |";

    // The checklist's two tables. An in-memory fixture may leave out the CodeQL alerts section.
    private static string[] TableHeadings(string text) =>
        Lines(text).Any(line => string.Equals(line.Trim(), AlertsHeading, StringComparison.Ordinal)) ? [ChecksHeading, AlertsHeading] : [ChecksHeading];

    private static string ReadChecklist() => Read(ChecklistPath);

    [GeneratedRegex(@"^Signed: owner, (?<date>\d{4}-\d{2}-\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex SignedLine();

    [GeneratedRegex(@"^- \*\*(?<id>D-\d+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex RulingBullet();

    [GeneratedRegex(@"^D-\d+$", RegexOptions.CultureInvariant)]
    private static partial Regex RulingId();

    [GeneratedRegex(@"^\.planning/phases/14-hardening-release-readiness/14-CONTEXT\.md#D-\d+$", RegexOptions.CultureInvariant)]
    private static partial Regex RulingToken();

    [GeneratedRegex(@"\(owner, (?<date>\d{4}-\d{2}-\d{2})\)", RegexOptions.CultureInvariant)]
    private static partial Regex OwnerMark();

    [GeneratedRegex(@"\bN/A: (?<reason>[^`]+)", RegexOptions.CultureInvariant)]
    private static partial Regex NotApplicableReason();

    [GeneratedRegex(@"\bsigned\s*:", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex SignedWord();

    [GeneratedRegex(@"\bPlan 14-\d{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PlanReference();

    [GeneratedRegex(@"^  (?<job>[A-Za-z0-9_-]+):\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex JobKey();
}
