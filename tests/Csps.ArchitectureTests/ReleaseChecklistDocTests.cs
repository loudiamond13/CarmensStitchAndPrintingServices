using System.Globalization;
using System.Text.RegularExpressions;
using static Csps.ArchitectureTests.MarkdownDoc;

namespace Csps.ArchitectureTests;

/// <summary>
/// 14 D-76 (R-28): the release checklist (<c>docs/web/release-gates.md</c>) lists the live setup and checks only the owner can
/// do after the release deploy as six numbered steps with a result cell each, in the safe order (the count of stuck photo
/// removals comes before the first Run now). The security checklist stays Pending until they are done (14 D-79, 14 D-76).
/// Threats T-14-71 and T-14-72.
/// </summary>
public sealed partial class ReleaseChecklistDocTests
{
    private const string GatesPath = "docs/web/release-gates.md";
    private const string MaintenancePath = "docs/operations/maintenance.md";
    private const string SectionHeading = "## 5. After the release deploy: live setup and checks";
    private const string CountHeading = "### Count the stuck photo removals before the first live run (14 D-84)";
    private const string EnvironmentHeading = "### What the workflow needs in GitHub";

    private static readonly string[] ExpectedColumns = ["Step", "What to do", "Where it is explained", "Result"];

    // The words each numbered step must carry, in step order (14 D-76).
    private static readonly string[][] StepWords =
    [
        ["MAINTENANCE_KEY", "maintenance` environment", "Maintenance__Key", "SITE_ORIGIN"],
        ["outside-folder", "read-only", "Count the stuck photo removals before the first live run"],
        ["Run now"],
        ["--check", "21"],
        ["Quote alerts", "Send Test Email", "Gallery", "CSP"],
        ["Device checks"],
    ];

    [Fact]
    public void TheLiveStepsAreSixNumberedRowsInTheSafeOrder()
    {
        var table = TableAfter(Gates(), SectionHeading);

        string.Join(" | ", table.Header).ShouldBe(string.Join(" | ", ExpectedColumns), "The live steps table columns must be: Step | What to do | Where it is explained | Result.");
        table.Rows.Select(row => row[0]).ShouldBe(["1", "2", "3", "4", "5", "6"], "Six owner steps, numbered 1 to 6, in this order (14 D-76).");

        for (var index = 0; index < StepWords.Length; index++)
        {
            var text = table.Rows[index][1] + " " + table.Rows[index][2];
            foreach (var word in StepWords[index])
            {
                text.ShouldContain(word, Case.Sensitive, $"Step {index + 1} must name '{word}'.");
            }
        }
    }

    [Fact]
    public void TheCountComesBeforeTheFirstRunNow()
    {
        var rows = TableAfter(Gates(), SectionHeading).Rows;
        var count = rows.FindIndex(row => row[1].Contains("outside-folder", StringComparison.Ordinal));
        var firstRun = rows.FindIndex(row => row[1].StartsWith("Press Run now", StringComparison.Ordinal));

        count.ShouldBeGreaterThanOrEqualTo(0);
        firstRun.ShouldBeGreaterThanOrEqualTo(0);
        count.ShouldBeLessThan(firstRun, "The first run removes the stuck photos for good, so the count step comes first (14 D-84).");
    }

    [Fact]
    public void TheCountStepLinksTheHeadingThatExistsInTheMaintenanceRunbook()
    {
        var maintenance = Read(MaintenancePath);
        Lines(maintenance).Count(line => line == CountHeading).ShouldBe(1, "plan 14-37 added the count heading to maintenance.md.");
        Lines(maintenance).Count(line => line == EnvironmentHeading).ShouldBe(1, "plan 14-36 added the environment heading to maintenance.md.");

        var rows = TableAfter(Gates(), SectionHeading).Rows;
        rows[1][2].ShouldContain("maintenance.md#" + Anchor(CountHeading), Case.Sensitive, "Step 2 links the count heading.");
        rows[0][2].ShouldContain("maintenance.md#" + Anchor(EnvironmentHeading), Case.Sensitive, "Step 1 links the environment steps.");
    }

    [Fact]
    public void TheAnchorFollowsGitHubsRules() =>
        Anchor(CountHeading).ShouldBe("count-the-stuck-photo-removals-before-the-first-live-run-14-d-84");

    [Fact]
    public void EveryResultReadsNotRunDoneWithADateOrFailWithAReason()
    {
        var problems = TableAfter(Gates(), SectionHeading).Rows
            .Where(row => !ResultCell().IsMatch(row[3]) || !HasRealDate(row[3]))
            .Select(row => $"Step {row[0]} has the result '{row[3]}'; use 'Not run', 'Done yyyy-MM-dd' or 'Fail: <reason>'.")
            .ToList();

        problems.ShouldBeEmpty();
    }

    [Fact]
    public void TheResultRuleCatchesItsSamples()
    {
        foreach (var good in new[] { "Not run", "Done 2026-12-04", "Fail: the test email never arrived" })
        {
            (ResultCell().IsMatch(good) && HasRealDate(good)).ShouldBeTrue(good);
        }

        foreach (var bad in new[] { "", "Done", "done 2026-12-04", "Done 2026-13-45", "Done 04/12/2026", "Fail:", "Fail: ", "Pass", "Not run yet", "Pending" })
        {
            (ResultCell().IsMatch(bad) && HasRealDate(bad)).ShouldBeFalse($"'{bad}' must be rejected.");
        }
    }

    [Fact]
    public void TheSectionHoldsNoEmailPhoneNumberOrLocalPath()
    {
        var section = string.Join('\n', SectionAfter(Gates(), SectionHeading));
        string[] samples = ["someone@example.com", "0917 123 4567", "+63 917 123 4567", "C:/Users/someone/project", "C:\\Users\\someone\\project"];

        foreach (var sample in samples)
        {
            PrivateDetail().IsMatch(sample).ShouldBeTrue($"The detector must catch: {sample}");
        }

        PrivateDetail().Matches(section).Select(match => match.Value).ShouldBeEmpty("The checklist is public: no email, phone number or local user path.");
    }

    [Fact]
    public void SectionThreeStepSevenPointsToTheLiveSteps()
    {
        var step = Lines(Gates()).Single(line => line.StartsWith("7. Before a release:", StringComparison.Ordinal));

        step.ShouldContain("section 5", Case.Sensitive, "After the live audit, the owner goes on to section 5.");
    }

    [Fact]
    public void TheReleaseChecklistKeepsItsTimestampsAndUsesNoLongDash()
    {
        HasTimestampLine(Gates()).ShouldBeTrue("Under the title: *Created: <ISO 8601 with offset> · Updated: <ISO 8601 with offset>*.");

        var section = string.Join('\n', SectionAfter(Gates(), SectionHeading));
        section.Where(character => character is '\u2014' or '\u2013').ShouldBeEmpty("Plain punctuation only in the new section: no em dash or en dash.");
    }

    // GitHub's heading anchor: lower case, punctuation dropped (hyphens kept), spaces turned into hyphens.
    private static string Anchor(string heading) =>
        NotAnchorCharacter().Replace(heading.TrimStart('#', ' ').ToLowerInvariant(), "").Replace(' ', '-');

    private static bool HasRealDate(string result) =>
        !result.StartsWith("Done ", StringComparison.Ordinal)
        || DateOnly.TryParseExact(result["Done ".Length..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static string Gates() => Read(GatesPath);

    [GeneratedRegex(@"^(Not run|Done \d{4}-\d{2}-\d{2}|Fail: \S.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex ResultCell();

    [GeneratedRegex(@"[^a-z0-9 \-]", RegexOptions.CultureInvariant)]
    private static partial Regex NotAnchorCharacter();

    // An email address, a Philippine mobile number (09xx or +63 9xx) or a local user profile path.
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}|(?<![\d\-])(?:\+?63|0)[\s\-]?9\d{2}[\s\-]?\d{3}[\s\-]?\d{4}(?![\d\-])|[A-Za-z]:[\\/]+Users[\\/]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PrivateDetail();
}
