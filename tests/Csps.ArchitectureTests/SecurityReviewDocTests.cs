using System.Globalization;
using System.Text.RegularExpressions;
using static Csps.ArchitectureTests.MarkdownDoc;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the SEC-05 security review (<c>docs/operations/security-review.md</c>). The review is written by hand, so
/// these rules keep it honest: the CWE Top 25 (2025) rows are all there in rank order, the ATT&amp;CK techniques are all
/// there, the Phase 14 controls and the Phase 9 accepted risks have their rows, every row has a valid status and names test
/// files that exist, and the review holds no personal or machine details.
/// </summary>
public sealed partial class SecurityReviewDocTests
{
    private const string ReviewPath = "docs/operations/security-review.md";
    private const string CweHeading = "## CWE Top 25 (2025)";
    private const string AttackHeading = "## ATT&CK techniques";
    private const string Phase14Heading = "## Phase 14 additions";
    private const string AcceptedRisksHeading = "## Accepted risks (Phase 9)";
    private const string PhaseHeading = "## Per-phase records";
    private const string CheckedHeading = "## Checked on";
    private const string UnsafeCitation = "NoUnsafeCodeTests.cs";
    private const string ChecklistPath = "docs/operations/security-checklist.md";
    private const string Phase9RecordPath = ".planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md";

    private static readonly string[] ExpectedCweColumns = ["Rank", "CWE", "Name", "Status", "Mitigation", "Tests"];

    private static readonly string[] ExpectedAttackColumns = ["Technique", "Name", "Status", "Mitigation", "Tests"];

    private static readonly string[] ExpectedPhase14Columns = ["Control", "Name", "Status", "Mitigation", "Tests"];

    private static readonly string[] ExpectedAcceptedRiskColumns = ["Risk", "Threat", "What is accepted", "Sign-off"];

    // The controls Phase 14 added (plan 14-25): four CWE entries off the Top 25, the scanners and the CI mailbox tool.
    private static readonly string[] Phase14Controls =
    [
        "CWE-1021", "CWE-295", "CWE-524", "CWE-614", "Scanner traffic", "CI ZAP scan", "Live audit", "CI mailbox",
    ];

    private static readonly string[] ValidStatuses = ["Mitigated", "Not applicable"];

    // The MITRE CWE Top 25 of 2025 in rank order (cwe.mitre.org/top25/archive/2025/2025_cwe_top25.html).
    private static readonly string[] CweTop25Of2025 =
    [
        "CWE-79", "CWE-89", "CWE-352", "CWE-862", "CWE-787", "CWE-22", "CWE-416", "CWE-125", "CWE-78", "CWE-94",
        "CWE-120", "CWE-434", "CWE-476", "CWE-121", "CWE-502", "CWE-122", "CWE-863", "CWE-20", "CWE-284", "CWE-200",
        "CWE-306", "CWE-918", "CWE-77", "CWE-639", "CWE-770",
    ];

    private static readonly string[] MemorySafetyRows = ["CWE-787", "CWE-416", "CWE-125", "CWE-120", "CWE-476", "CWE-121", "CWE-122"];

    // PRD section 11.2 plus the techniques added in the Phase 14 research.
    private static readonly string[] ExpectedTechniques =
    [
        "T1110", "T1110.003", "T1110.004", "T1078", "T1190", "T1539", "T1556", "T1566", "T1499", "T1552", "T1195",
        "T1550.001", "T1621", "T1098", "T1531", "T1485", "T1565", "T1070", "T1505.003", "T1530",
    ];

    // One SECURITY.md per earlier phase, by phase number.
    private static readonly string[] EarlierPhases =
    [
        "01", "02", "03", "04", "05", "06", "07", "07.1", "08", "09", "10", "11", "12", "12.1", "13",
    ];

    private static readonly string[] TestRoots = ["tests", "web/src", "web/scripts", "web/e2e"];

    private static readonly Lazy<HashSet<string>> TestFileNames = new(IndexTestFiles);

    [Fact]
    public void TheCweTableHasTheExpectedColumns() =>
        string.Join(" | ", TableAfter(ReadReview(), CweHeading).Header)
            .ShouldBe(string.Join(" | ", ExpectedCweColumns), "The CWE table columns must be: Rank | CWE | Name | Status | Mitigation | Tests.");

    [Fact]
    public void TheCweTableListsTheTwentyFiveEntriesOfTheTwentyTwentyFiveListInRankOrder()
    {
        var rows = TableAfter(ReadReview(), CweHeading).Rows;

        rows.Select(row => row[1]).ShouldBe(CweTop25Of2025, "The CWE column must be the 2025 Top 25 in rank order, with no gap, extra or repeat.");
        rows.Select(row => row[0]).ShouldBe(Enumerable.Range(1, 25).Select(rank => rank.ToString(CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void TheAttackTableHasTheExpectedColumns() =>
        string.Join(" | ", TableAfter(ReadReview(), AttackHeading).Header)
            .ShouldBe(string.Join(" | ", ExpectedAttackColumns), "The ATT&CK table columns must be: Technique | Name | Status | Mitigation | Tests.");

    [Fact]
    public void TheAttackTableListsEachRequiredTechniqueExactlyOnce() =>
        TableAfter(ReadReview(), AttackHeading).Rows.Select(row => row[0])
            .ShouldBe(ExpectedTechniques, ignoreOrder: true, "Every required technique needs exactly one row.");

    [Fact]
    public void EveryRowHasAValidStatus()
    {
        var problems = new List<string>();
        problems.AddRange(StatusProblems(TableAfter(ReadReview(), CweHeading).Rows, idColumn: 1, statusColumn: 3));
        problems.AddRange(StatusProblems(TableAfter(ReadReview(), AttackHeading).Rows, idColumn: 0, statusColumn: 2));
        problems.AddRange(StatusProblems(TableAfter(ReadReview(), Phase14Heading).Rows, idColumn: 0, statusColumn: 2));

        problems.ShouldBeEmpty();
    }

    [Fact]
    public void ThePhase14TableHasTheExpectedColumns() =>
        string.Join(" | ", TableAfter(ReadReview(), Phase14Heading).Header)
            .ShouldBe(string.Join(" | ", ExpectedPhase14Columns), "The Phase 14 table columns must be: Control | Name | Status | Mitigation | Tests.");

    [Fact]
    public void ThePhase14TableListsEachPhase14ControlExactlyOnce() =>
        TableAfter(ReadReview(), Phase14Heading).Rows.Select(row => row[0])
            .ShouldBe(Phase14Controls, ignoreOrder: true, "Every control Phase 14 added needs exactly one row.");

    [Fact]
    public void NoTableLineSitsOutsideTheNamedTables() =>
        StrayTableLines(ReadReview(), CweHeading, AttackHeading, Phase14Heading, AcceptedRisksHeading)
            .ShouldBeEmpty("Every row belongs to one of the four named tables.");

    [Fact]
    public void ARowSplitFromItsTableFails()
    {
        string Doc(params string[] rows) =>
            string.Join('\n', [Phase14Heading, "", "| Control | Name | Status | Mitigation | Tests |", "|---|---|---|---|---|", .. rows, ""]);
        const string row = "| CWE-1 | A control | Mitigated | A line. | `NoInlineSqlTests.cs` |";

        TableAfter(Doc(row), Phase14Heading).Rows.ShouldHaveSingleItem();
        Should.Throw<ShouldAssertException>(() => TableAfter(Doc(row, "", row), Phase14Heading)).Message.ShouldContain("outside");
        Should.Throw<ShouldAssertException>(() => TableAfter(Doc(row, "Some text.", "> " + row), Phase14Heading)).Message.ShouldContain("outside");
    }

    [Fact]
    public void TheAcceptedRisksTableListsEveryPhase9AcceptedRiskAndTheChecklistHasARowForEach()
    {
        var table = TableAfter(ReadReview(), AcceptedRisksHeading);
        string.Join(" | ", table.Header).ShouldBe(string.Join(" | ", ExpectedAcceptedRiskColumns));

        AcceptedRiskProblems(table.Rows, Read(Phase9RecordPath), Read(ChecklistPath)).ShouldBeEmpty();
    }

    // The count comes from 09-SECURITY.md, and each id needs its own Check cell in the checklist, not a mention elsewhere.
    [Fact]
    public void TheAcceptedRiskCheckCountsFromThePhase9RecordAndNeedsAChecklistRowForEach()
    {
        static string Record(params string[] ids) => string.Join('\n', ids.Select(id => $"| {id} | T-09-01 | A risk. | owner |"));
        static List<List<string>> Rows(params string[] ids) => ids.Select(id => new List<string> { id, "T-09-01", "A risk.", "At the checklist signing, plan 14-29 (14 D-83)" }).ToList();
        static string Checklist(params string[] checks) =>
            string.Join('\n', ["## Checks", "", "| Check | Evidence | Status | Date |", "|---|---|---|---|", .. checks.Select(check => $"| {check} | `x.md` | Pending | Not yet |"), ""]);

        string[] six = ["AR-09-01", "AR-09-02", "AR-09-03", "AR-09-04", "AR-09-05", "AR-09-06"];
        AcceptedRiskProblems(Rows(six), Record(six), Checklist([.. six.Select(id => $"Accepted risk {id}")])).ShouldBeEmpty();

        // AR-09-02 only in prose after the table: not a row of its own.
        AcceptedRiskProblems(Rows("AR-09-01", "AR-09-02"), Record("AR-09-01", "AR-09-02"), Checklist("Accepted risk AR-09-01") + "\n## Notes\n\nAR-09-02 is covered above.\n")
            .ShouldHaveSingleItem().ShouldContain("AR-09-02");
        AcceptedRiskProblems(Rows("AR-09-01"), Record("AR-09-01", "AR-09-02"), Checklist("Accepted risk AR-09-01", "Accepted risk AR-09-02"))
            .ShouldNotBeEmpty();
    }

    private static List<string> AcceptedRiskProblems(List<List<string>> rows, string phase9Record, string checklist)
    {
        var problems = new List<string>();
        var recorded = AcceptedRiskIds(phase9Record);
        if (recorded.Count == 0)
        {
            problems.Add("09-SECURITY.md lists no accepted risk (AR-09-NN rows), so the table cannot be checked.");
        }

        if (!rows.Select(row => row[0]).Order(StringComparer.Ordinal).SequenceEqual(recorded.Order(StringComparer.Ordinal)))
        {
            problems.Add($"Each Phase 9 accepted risk in 09-SECURITY.md ({string.Join(", ", recorded)}) needs one row here (14 D-83).");
        }

        var checks = TableAfter(checklist, "## Checks").Rows.Select(row => row[0]).ToList();
        foreach (var row in rows)
        {
            var count = checks.Count(check => ContainsId(check, row[0]));
            if (count != 1)
            {
                problems.Add($"The security checklist needs exactly one Check cell for {row[0]}, signed at plan 14-29 (14 D-83) (found {count}).");
            }

            if (!row[3].Contains("14 D-83", StringComparison.Ordinal))
            {
                problems.Add($"{row[0]} says when the owner signs it.");
            }
        }

        return problems;
    }

    [Fact]
    public void EveryRowNamesTestFilesThatExist()
    {
        var problems = new List<string>();
        foreach (var row in TableAfter(ReadReview(), CweHeading).Rows)
        {
            problems.AddRange(MissingTestFiles(row[5], TestFileNames.Value).Select(problem => $"{row[1]}: {problem}"));
        }

        foreach (var row in TableAfter(ReadReview(), AttackHeading).Rows)
        {
            problems.AddRange(MissingTestFiles(row[4], TestFileNames.Value).Select(problem => $"{row[0]}: {problem}"));
        }

        foreach (var row in TableAfter(ReadReview(), Phase14Heading).Rows)
        {
            problems.AddRange(MissingTestFiles(row[4], TestFileNames.Value).Select(problem => $"{row[0]}: {problem}"));
        }

        problems.ShouldBeEmpty("A mitigation is listed only with a test file that exists (SEC-05).");
    }

    [Fact]
    public void ACellNamingAMissingFileOrNoFileIsCaught()
    {
        HashSet<string> known = new(["NoInlineSqlTests.cs"], StringComparer.Ordinal);

        MissingTestFiles("`NoInlineSqlTests.cs`", known).ShouldBeEmpty();
        MissingTestFiles("`NoInlineSqlTests.cs`, `NoSuchTests.cs`", known).ShouldHaveSingleItem().ShouldContain("NoSuchTests.cs");
        MissingTestFiles("", known).ShouldHaveSingleItem().ShouldContain("no test file");
        MissingTestFiles("an unquoted name", known).ShouldHaveSingleItem().ShouldContain("no test file");
        MissingTestFiles("`tests/NoInlineSqlTests.cs`", known).ShouldHaveSingleItem().ShouldContain("file name only");
    }

    [Fact]
    public void TheMemorySafetyRowsAreNotApplicableAndCiteTheNoUnsafeCodeTest()
    {
        var rows = TableAfter(ReadReview(), CweHeading).Rows.ToDictionary(row => row[1], StringComparer.Ordinal);

        foreach (var cwe in MemorySafetyRows)
        {
            rows[cwe][3].ShouldBe("Not applicable", $"{cwe} is a memory-safety row.");
            rows[cwe][5].ShouldContain(UnsafeCitation, customMessage: $"{cwe} must cite {UnsafeCitation}.");
        }
    }

    [Fact]
    public void TheServerSideRequestForgeryRowNamesEveryOutboundTarget()
    {
        var row = TableAfter(ReadReview(), CweHeading).Rows.Single(candidate => candidate[1] == "CWE-918");

        foreach (var target in new[] { "Cloudinary", "breached-password range lookup", "mail host from settings" })
        {
            row[4].ShouldContain(target, Case.Sensitive, $"The CWE-918 row must name the outbound target '{target}'.");
        }
    }

    [Fact]
    public void EveryEarlierPhaseSecurityRecordIsLinkedAndTheLinkResolves()
    {
        var section = SectionAfter(ReadReview(), PhaseHeading);
        var targets = PhaseLink().Matches(string.Join('\n', section)).Select(match => match.Groups["target"].Value).ToList();
        var reviewDirectory = Path.GetDirectoryName(RepoRoot.PathOf(ReviewPath))!;
        var problems = new List<string>();

        foreach (var phase in EarlierPhases)
        {
            var matching = targets.Where(target => Path.GetFileName(target) == $"{phase}-SECURITY.md").ToList();
            if (matching.Count != 1)
            {
                problems.Add($"Phase {phase} must be linked exactly once as {phase}-SECURITY.md (found {matching.Count}).");
            }
        }

        foreach (var target in targets)
        {
            var path = Path.GetFullPath(Path.Combine(reviewDirectory, target.Replace('/', Path.DirectorySeparatorChar)));
            if (!File.Exists(path))
            {
                problems.Add($"The link '{target}' does not resolve to a file.");
            }
        }

        problems.ShouldBeEmpty();
    }

    [Fact]
    public void ItRecordsTheDateTheListsWereChecked()
    {
        var section = string.Join('\n', SectionAfter(ReadReview(), CheckedHeading));
        var date = CheckedDate().Match(section);

        date.Success.ShouldBeTrue("The 'Checked on' section must give the check date as yyyy-MM-dd.");
        DateOnly.TryParseExact(date.Groups["date"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            .ShouldBeTrue("The check date must be a real date.");
        section.ShouldContain("2025");
        section.ShouldContain("attack.mitre.org");
    }

    [Fact]
    public void ItCarriesCreatedAndUpdatedTimestamps() =>
        HasTimestampLine(ReadReview()).ShouldBeTrue("Under the title: *Created: <ISO 8601 with offset> · Updated: <ISO 8601 with offset>*.");

    // A Windows clone with core.autocrlf checks the doc out with CRLF line ends.
    [Fact]
    public void TheTimestampCheckReadsLfAndCrlfText()
    {
        var text = ReadReview();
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

        PrivateDetailsIn(ReadReview()).ShouldBeEmpty("The review names controls and test files only: no email, local path, server or database name.");
    }

    private static List<string> StatusProblems(List<List<string>> rows, int idColumn, int statusColumn)
    {
        var problems = new List<string>();
        foreach (var row in rows)
        {
            if (!ValidStatuses.Contains(row[statusColumn], StringComparer.Ordinal))
            {
                problems.Add($"{row[idColumn]} has status '{row[statusColumn]}'; use Mitigated or Not applicable.");
            }
        }

        return problems;
    }

    // A Tests cell is a comma list of back-ticked file names. Each must be a bare file name that exists in the test trees.
    private static List<string> MissingTestFiles(string cell, HashSet<string> known)
    {
        var names = BackTicked().Matches(cell).Select(match => match.Groups["name"].Value).ToList();
        if (names.Count == 0)
        {
            return ["names no test file in back-ticks"];
        }

        var problems = new List<string>();
        foreach (var name in names)
        {
            if (name.Contains('/') || name.Contains('\\'))
            {
                problems.Add($"'{name}' must be a file name only");
            }
            else if (!known.Contains(name))
            {
                problems.Add($"'{name}' does not exist under tests, web/src, web/scripts or web/e2e");
            }
        }

        return problems;
    }

    private static HashSet<string> IndexTestFiles()
    {
        HashSet<string> names = new(StringComparer.Ordinal);
        foreach (var root in TestRoots)
        {
            var path = RepoRoot.PathOf(root);
            if (!Directory.Exists(path))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories))
            {
                var segments = file.Split('/', '\\');
                if (!segments.Any(segment => segment is "bin" or "obj" or "node_modules"))
                {
                    names.Add(Path.GetFileName(file));
                }
            }
        }

        return names;
    }

    private static string ReadReview() => Read(ReviewPath);

    [GeneratedRegex(@"\]\((?<target>[^)\s]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex PhaseLink();

    [GeneratedRegex(@"\b(?<date>\d{4}-\d{2}-\d{2})\b", RegexOptions.CultureInvariant)]
    private static partial Regex CheckedDate();
}
