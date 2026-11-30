using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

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
    private const string WorkflowFolder = ".github/workflows/";
    private const string NotYet = "Not yet";
    private const string Done = "Done";
    private const string Pending = "Pending";

    private static readonly string[] ExpectedColumns = ["Check", "Evidence", "Status", "Date"];

    private static readonly string[] ExpectedAlertColumns = ["Alert", "Rule", "Location", "Outcome"];

    private static readonly string[] ValidStatuses = [Done, Pending, "N/A"];

    // The 11 open code-scanning alerts plan 14-03 gave an outcome.
    private static readonly string[] CodeqlAlerts = ["3", "4", "5", "13", "14", "15", "16", "17", "18", "19", "23"];

    // Each must appear in the Check column of exactly one row. An id is not matched inside a longer id (CAPEC-1 vs CAPEC-112).
    private static readonly string[] RequiredChecks =
    [
        "CWE Top 25 and ATT&CK review",
        "Per-phase security reviews",
        "CodeQL has zero open alerts",
        "Secret scanning has zero open alerts",
        "Dependency and license gates",
        "CI ZAP scan, signed out",
        "CI ZAP scan, signed in",
        "Live ZAP scan",
        "CAPEC-66",
        "CAPEC-63",
        "CAPEC-62",
        "CAPEC-112",
        "CAPEC-593",
        "CAPEC-1",
        "Authorization matrix",
        "Security headers",
        "Service worker cache rule",
        "Scanner traffic",
        "Restore drill",
        "LEGAL-06 runbooks",
        "OpenAPI and Scalar answer 404 in Production",
        "Data Protection keys are encrypted with the host certificate",
        "AR-09-01",
        "AR-09-02",
        "AR-09-03",
        "AR-09-04",
        "AR-09-05",
    ];

    // Each detector paired with a sample it must catch, so a broken pattern cannot pass silently.
    private static readonly (Regex Pattern, string Sample)[] PrivateDetails =
    [
        (EmailAddress(), "owner@example.invalid"),
        (UserProfilePath(), "C:/Users/someone/project"),
        (UserProfilePath(), "C:\\Users\\someone\\project"),
        (ConnectionString(), "Server=db1;Database=x"),
        (ConnectionString(), "Data Source=db1"),
        (LocalDbName(), "(localdb)\\MSSQLLocalDB"),
    ];

    [Fact]
    public void TheChecksTableHasTheExpectedColumns() =>
        string.Join(" | ", TableAfter(ReadChecklist(), ChecksHeading).Header)
            .ShouldBe(string.Join(" | ", ExpectedColumns), "The Checks table columns must be: Check | Evidence | Status | Date.");

    [Fact]
    public void EveryRequiredCheckHasExactlyOneRow()
    {
        var checks = TableAfter(ReadChecklist(), ChecksHeading).Rows.Select(row => row[0]).ToList();
        var problems = new List<string>();

        foreach (var required in RequiredChecks)
        {
            var count = checks.Count(check => ContainsId(check, required));
            if (count != 1)
            {
                problems.Add($"'{required}' must be in exactly one Check cell (found {count}).");
            }
        }

        problems.ShouldBeEmpty("PRD 11.5 and 14 D-22 to D-24, D-83: every pre-release check has its own row.");
    }

    [Fact]
    public void EveryRowHasAValidStatus()
    {
        var problems = TableAfter(ReadChecklist(), ChecksHeading).Rows
            .Where(row => !ValidStatuses.Contains(row[2], StringComparer.Ordinal))
            .Select(row => $"'{row[0]}' has status '{row[2]}'; use Done, Pending or N/A.")
            .ToList();

        problems.ShouldBeEmpty();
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
        EvidenceProblems("`SecurityChecklistDocTests.cs`").ShouldHaveSingleItem().ShouldContain("repository path");
        EvidenceProblems("`../outside/file.cs`").ShouldHaveSingleItem().ShouldContain("repository path");
        EvidenceProblems("Plan 14-27 only").ShouldHaveSingleItem().ShouldContain("no evidence");
    }

    [Fact]
    public void ADoneRowCitesATestOrAWorkflowAndARealDate()
    {
        var problems = new List<string>();
        foreach (var row in TableAfter(ReadChecklist(), ChecksHeading).Rows.Where(row => row[2] is Done or "N/A"))
        {
            if (row[2] == Done && !EvidencePaths(row[1]).Any(IsTestOrWorkflow))
            {
                problems.Add($"'{row[0]}' is Done but cites no test file or workflow.");
            }

            if (!IsRealDate(row[3]))
            {
                problems.Add($"'{row[0]}' is {row[2]} but its date '{row[3]}' is not a real yyyy-MM-dd date.");
            }
        }

        problems.ShouldBeEmpty("14 D-22: a check is Done only with its evidence.");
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
        var row = TableAfter(ReadChecklist(), ChecksHeading).Rows.Single(candidate => ContainsId(candidate[0], "Dependency and license gates"));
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
    public void TheSignOffSectionFollowsTheRule() =>
        SignOffProblems(ReadChecklist()).ShouldBeEmpty("Only 'Signed: owner, YYYY-MM-DD', and only when no row is Pending (14 D-22).");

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
    public void ASignedLineWhileAnyRowIsPendingFails()
    {
        SignOffProblems(Fixture(Pending, "")).ShouldBeEmpty();
        SignOffProblems(Fixture(Pending, "Signed: owner, 2026-12-01")).ShouldHaveSingleItem().ShouldContain("Pending");
    }

    [Fact]
    public void ItCarriesCreatedAndUpdatedTimestamps() =>
        TimestampLine().IsMatch(ReadChecklist()).ShouldBeTrue("Under the title: *Created: <ISO 8601 with offset> · Updated: <ISO 8601 with offset>*.");

    [Fact]
    public void ItHoldsNoPersonalOrMachineDetails()
    {
        foreach (var (pattern, sample) in PrivateDetails)
        {
            pattern.IsMatch(sample).ShouldBeTrue($"Detector {pattern} must catch: {sample}");
        }

        var text = ReadChecklist();
        var found = PrivateDetails.Select(detector => detector.Pattern).Distinct()
            .SelectMany(pattern => pattern.Matches(text).Select(match => match.Value))
            .ToList();

        found.ShouldBeEmpty("The checklist is public: no email, local path, server or database name.");
    }

    [Fact]
    public void ItUsesNoLongDash() =>
        ReadChecklist().Where(character => character is '\u2014' or '\u2013').ShouldBeEmpty("Plain punctuation only: no em dash or en dash.");

    private static List<string> SignOffProblems(string text)
    {
        var anyPending = TableAfter(text, ChecksHeading).Rows.Any(row => row[2] == Pending);
        var lines = SectionAfter(text, SignOffHeading).Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        var problems = new List<string>();

        foreach (var line in lines)
        {
            var match = SignedLine().Match(line);
            if (!match.Success)
            {
                problems.Add($"'{line}' is not 'Signed: owner, YYYY-MM-DD'.");
            }
            else if (!IsRealDate(match.Groups["date"].Value))
            {
                problems.Add($"'{line}' does not give a real date.");
            }
        }

        if (lines.Count > 1)
        {
            problems.Add($"The Sign-off section holds one Signed line at most (found {lines.Count} lines).");
        }

        if (lines.Count > 0 && anyPending)
        {
            problems.Add("The checklist is signed while a row is still Pending.");
        }

        return problems;
    }

    // An Evidence cell holds back-ticked repository paths; a workflow path may add #job. Prose outside the back-ticks is free.
    private static List<string> EvidenceProblems(string cell)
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
            else if (!File.Exists(RepoRoot.PathOf(path)))
            {
                problems.Add($"'{path}' does not exist in the repository");
            }
            else if (job is not null && !path.StartsWith(WorkflowFolder, StringComparison.Ordinal))
            {
                problems.Add($"'{token}': a #job may follow only a workflow file");
            }
            else if (job is not null && !WorkflowJobs(path).Contains(job, StringComparer.Ordinal))
            {
                problems.Add($"'{path}' has no job '{job}'");
            }
        }

        return problems;
    }

    private static bool IsRepositoryPath(string path, string root)
    {
        if (!path.Contains('/', StringComparison.Ordinal) || path.Contains('\\', StringComparison.Ordinal)
            || path.StartsWith('/') || path.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        var full = RepoRoot.PathOf(path);
        return full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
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

    private static bool ContainsId(string text, string id)
    {
        var index = text.IndexOf(id, StringComparison.Ordinal);
        while (index >= 0)
        {
            var end = index + id.Length;
            if (end == text.Length || !char.IsDigit(text[end]))
            {
                return true;
            }

            index = text.IndexOf(id, index + 1, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsRealDate(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static string Fixture(string status, string signOff) =>
        string.Join('\n',
            "# Fixture",
            "",
            ChecksHeading,
            "",
            "| Check | Evidence | Status | Date |",
            "|-------|----------|--------|------|",
            $"| A check | `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs` | {status} | 2026-11-30 |",
            "",
            SignOffHeading,
            "",
            signOff,
            "");

    private static string ReadChecklist()
    {
        var path = RepoRoot.PathOf(ChecklistPath);
        File.Exists(path).ShouldBeTrue($"{ChecklistPath} is missing.");
        return File.ReadAllText(path);
    }

    private static List<string> SectionAfter(string text, string heading)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var start = Array.FindIndex(lines, line => string.Equals(line.Trim(), heading, StringComparison.Ordinal));
        start.ShouldBeGreaterThanOrEqualTo(0, $"The checklist has no '{heading}' section.");

        return lines.Skip(start + 1).TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal)).ToList();
    }

    private static (List<string> Header, List<List<string>> Rows) TableAfter(string text, string heading)
    {
        var tableLines = SectionAfter(text, heading)
            .SkipWhile(line => !line.TrimStart().StartsWith('|'))
            .TakeWhile(line => line.TrimStart().StartsWith('|'))
            .ToList();
        tableLines.Count.ShouldBeGreaterThanOrEqualTo(2, $"The '{heading}' section has no markdown table.");
        TableSeparator().IsMatch(tableLines[1]).ShouldBeTrue($"The '{heading}' table's second line must be its |---| separator.");

        var header = Cells(tableLines[0]);
        var rows = tableLines.Skip(2).Select(Cells).ToList();
        foreach (var row in rows)
        {
            row.Count.ShouldBe(header.Count, $"A row in '{heading}' has {row.Count} cells instead of {header.Count}: {row[0]}");
        }

        return (header, rows);
    }

    private static List<string> Cells(string line)
    {
        var trimmed = line.Trim();
        var inner = trimmed.Substring(1, trimmed.EndsWith('|') ? trimmed.Length - 2 : trimmed.Length - 1);
        return UnescapedPipe().Split(inner).Select(cell => cell.Trim()).ToList();
    }

    [GeneratedRegex(@"^Signed: owner, (?<date>\d{4}-\d{2}-\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex SignedLine();

    [GeneratedRegex(@"\bPlan 14-\d{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PlanReference();

    [GeneratedRegex(@"^  (?<job>[A-Za-z0-9_-]+):\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex JobKey();

    [GeneratedRegex(@"`(?<name>[^`]+)`", RegexOptions.CultureInvariant)]
    private static partial Regex BackTicked();

    [GeneratedRegex(@"^\*Created: \d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2} · Updated: \d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}\*$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex TimestampLine();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+\.[A-Za-z0-9.-]+", RegexOptions.CultureInvariant)]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"[A-Za-z]:[\\/]+Users[\\/]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UserProfilePath();

    [GeneratedRegex(@"\b(Server|Data Source|Initial Catalog|Database)\s*=", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ConnectionString();

    [GeneratedRegex(@"\(localdb\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LocalDbName();

    [GeneratedRegex(@"^\s*\|(\s*:?-{3,}:?\s*\|)+\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"(?<!\\)\|", RegexOptions.CultureInvariant)]
    private static partial Regex UnescapedPipe();
}
