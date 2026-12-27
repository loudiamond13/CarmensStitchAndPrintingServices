using System.Globalization;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the Phase 17 cutover records (17 D-07, D-12, D-14). The log is written by hand from what the owner pastes, so these rules
/// tie it to the owner's sign-off, name the rehearsed commit and keep it counts-only. The lines of an undone try never open a gate.
/// </summary>
public sealed partial class LegacyCutoverRecordTests
{
    private const string PhaseFolder = ".planning/phases/17-legacy-data-cutover";
    private const string LogPath = PhaseFolder + "/17-CUTOVER-LOG.md";
    private const string ContextPath = PhaseFolder + "/17-CONTEXT.md";
    private const string RehearsalSummaryPath = PhaseFolder + "/17-REHEARSAL-RECONCILIATION.md";
    private const string LiveSummaryPath = PhaseFolder + "/17-RECONCILIATION-SUMMARY.md";

    private static readonly string[] Forbidden = ["₱", "@", "Password=", "User ID="];
    private static readonly string[] SignOffLines = ["Live report signed off: 17 D-", "Point of no return: 17 D-"];

    [Fact]
    public void TheRehearsalSummaryPassed()
    {
        var lines = MarkdownDoc.Lines(MarkdownDoc.Read(RehearsalSummaryPath));

        lines.ShouldContain("Result: pass");
        lines.ShouldContain("Database: rehearsal");
        lines.ShouldContain("People and times: 958 records compared, 0 differences.");
        lines.ShouldContain("Money on hand: 4 people compared, 0 differences.");
    }

    [Fact]
    public void TheLogCitesTheRehearsalSignOff()
    {
        var cited = RehearsalSignOff().Match(MarkdownDoc.Read(LogPath).ReplaceLineEndings("\n"));
        cited.Success.ShouldBeTrue("The log must hold the line 'Rehearsal signed off: 17 D-NN'.");

        var id = "D-" + cited.Groups["n"].Value;
        var ruling = MarkdownDoc.Lines(MarkdownDoc.Read(ContextPath)).FirstOrDefault(line => line.StartsWith($"- **{id}:**", StringComparison.Ordinal));
        ruling.ShouldNotBeNull($"{id} is cited by the log but is not a ruling in 17-CONTEXT.md.");
        ruling.ShouldContain("signed off", Case.Insensitive);
        ruling.ShouldContain("(owner, ");
    }

    // The import changed after D-39, so an older sign-off covers another tool.
    [Fact]
    public void TheRehearsalSignOffIsTheOneOfTheChangedTool()
    {
        var context = MarkdownDoc.Read(ContextPath);
        SignsTheChangedTool("Rehearsal signed off: 17 D-22\n", context).ShouldBeFalse("The sign-off of 2026-12-24 is for the tool before the change.");
        SignsTheChangedTool("Rehearsal signed off: 17 D-40\n", context).ShouldBeFalse("A newer ruling that signs no rehearsal opens nothing.");

        SignsTheChangedTool(MarkdownDoc.Read(LogPath), context).ShouldBeTrue("The log must cite a ruling newer than D-39 that says 'The rehearsal of (date) is signed off'.");
    }

    [Fact]
    public void TheLogNamesTheRehearsalCommit()
    {
        var lines = MarkdownDoc.Lines(MarkdownDoc.Read(LogPath)).Where(static line => line.StartsWith("Rehearsal commit: ", StringComparison.Ordinal)).ToList();

        CommitLine().IsMatch(lines.ShouldHaveSingleItem()).ShouldBeTrue("The rehearsal commit is one line with 40 hexadecimal characters.");
    }

    [Fact]
    public void AnUndoneAttemptOpensNoGate()
    {
        const string clean = "## The cutover\n\n| Step | Date | Evidence | Checked by Claude |\n|---|---|---|---|\n\n## Undone attempt 1 (2027-01-01)\n\nThe import stopped twice.\n";
        const string retried = "## The cutover\n\n| Step | Date | Evidence | Checked by Claude |\n|---|---|---|---|\n| Live import | 2027-01-02 | 91 | Yes |\n\n## Undone attempt 1 (2027-01-01)\n\nStopped.\n";
        OpenGates(clean, liveSummaryExists: false).ShouldBeEmpty();
        OpenGates(retried, liveSummaryExists: true).ShouldBeEmpty();
        OpenGates(clean, liveSummaryExists: true).Count.ShouldBe(1);
        OpenGates(clean + "| Live import | 2027-01-01 | stopped | Yes |\n", liveSummaryExists: false).Count.ShouldBe(1);
        foreach (var line in SignOffLines)
        {
            OpenGates(clean + line + "30\n", liveSummaryExists: false).Count.ShouldBe(1);
        }

        OpenGates(MarkdownDoc.Read(LogPath), File.Exists(RepoRoot.PathOf(LiveSummaryPath))).ShouldBeEmpty("The lines of an undone try must not open a gate of the next try.");
    }

    [Fact]
    public void TheLogHasTheCutoverTable()
    {
        MarkdownDoc.TableAfter(MarkdownDoc.Read(LogPath), "## The cutover").Header.ShouldBe(["Step", "Date", "Evidence", "Checked by Claude"]);
    }

    [Theory]
    [InlineData(LogPath)]
    [InlineData(RehearsalSummaryPath)]
    public void TheRecordsAreCountsOnly(string path)
    {
        var text = MarkdownDoc.Read(path);

        MarkdownDoc.HasTimestampLine(text).ShouldBeTrue($"{path} needs its Created and Updated line.");
        Forbidden.Where(token => text.Contains(token, StringComparison.OrdinalIgnoreCase)).ToList().ShouldBeEmpty($"{path} must hold no amount, email or credential.");
        UnmaskedHost().IsMatch(text).ShouldBeFalse($"{path} names the host without the masked form.");
        UnmaskedDatabase().IsMatch(text).ShouldBeFalse($"{path} names the database without the masked form.");
        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty($"{path} must hold no private detail.");
    }

    [Fact]
    public void DetectorsCatchTheirSamples()
    {
        UnmaskedHost().IsMatch("sql1234.site4now.net").ShouldBeTrue();
        UnmaskedHost().IsMatch("sql####.site4now.net").ShouldBeFalse();
        UnmaskedDatabase().IsMatch("db_abc123_cspsdb").ShouldBeTrue();
        UnmaskedDatabase().IsMatch("db_…_cspsdb").ShouldBeFalse();
        CommitLine().IsMatch("Rehearsal commit: 909edbdc").ShouldBeFalse();
    }

    private static bool SignsTheChangedTool(string log, string context)
    {
        var cited = RehearsalSignOff().Match(log.ReplaceLineEndings("\n"));
        return cited.Success
            && int.Parse(cited.Groups["n"].Value, CultureInfo.InvariantCulture) > 39
            && MarkdownDoc.Lines(context).Any(line => line.StartsWith($"- **D-{cited.Groups["n"].Value}:**", StringComparison.Ordinal) && SignedRehearsal().IsMatch(line));
    }

    // What an undone try leaves behind that a later check could read as done.
    private static List<string> OpenGates(string log, bool liveSummaryExists)
    {
        var problems = new List<string>();
        var undone = MarkdownDoc.Lines(log).Where(static line => line.StartsWith("## Undone attempt", StringComparison.Ordinal)).ToList();
        foreach (var heading in undone)
        {
            var section = MarkdownDoc.SectionAfter(log, heading);
            if (section.Exists(MarkdownDoc.IsTableLike))
            {
                problems.Add($"{heading} holds a table row.");
            }

            problems.AddRange(SignOffLines.Where(sign => section.Exists(line => line.Contains(sign, StringComparison.Ordinal))).Select(sign => $"{heading} holds '{sign}'."));
        }

        if (undone.Count > 0 && liveSummaryExists && !MarkdownDoc.TableAfter(log, "## The cutover").Rows.Exists(static row => row[0] == "Live import"))
        {
            problems.Add("The live summary is from an undone try.");
        }

        return problems;
    }

    [GeneratedRegex(@"^Rehearsal signed off: 17 D-(?<n>\d+)\b", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex RehearsalSignOff();

    [GeneratedRegex(@"The rehearsal of 20\d{2}-\d{2}-\d{2} is signed off", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex SignedRehearsal();

    [GeneratedRegex(@"^Rehearsal commit: [0-9a-f]{40}$", RegexOptions.CultureInvariant)]
    private static partial Regex CommitLine();

    // A site4now host whose server number is real digits, not the masked form.
    [GeneratedRegex(@"\w*\d\w*\.site4now\.net", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UnmaskedHost();

    [GeneratedRegex(@"\bdb_\w+_cspsdb\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UnmaskedDatabase();
}
