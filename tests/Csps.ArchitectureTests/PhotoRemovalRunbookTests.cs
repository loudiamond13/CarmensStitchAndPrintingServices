using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// 14 D-84 (R-36): the maintenance runbook has a read-only step to count the queued photo removals stuck as
/// <c>outside-folder</c> before the first live run (Cloudinary removals cannot be undone), and the "still failing" row gives
/// <c>outside-folder</c> its own action (13 review WR-01). Threat T-14-70.
/// </summary>
public sealed partial class PhotoRemovalRunbookTests
{
    private const string RunbookPath = "docs/operations/maintenance.md";
    private const string CountHeading = "### Count the stuck photo removals before the first live run (14 D-84)";
    private const string PhotoJobsHeading = "## What the photo jobs do";
    private const string ScheduleHeading = "## The daily schedule and Run now";
    private const string FailingRowStart = "| Photo removals still failing: n |";

    [Fact]
    public void TheCountStepSitsUnderThePhotoJobsAndBeforeTheSchedule()
    {
        var text = MarkdownDoc.Read(RunbookPath);
        var count = HeadingIndex(text, CountHeading);
        count.ShouldBeGreaterThan(HeadingIndex(text, PhotoJobsHeading), "The count step belongs to 'What the photo jobs do'.");
        count.ShouldBeLessThan(HeadingIndex(text, ScheduleHeading), "The owner reads the count step before the schedule and Run now.");
    }

    [Fact]
    public void TheCountStepIsReadOnlyAndSaysWhy()
    {
        var section = CountSection();

        foreach (var phrase in new[] { "read-only", "`outside-folder`", "cannot be undone", "before the first", "orders", "content", "quotes", "`ImageDeletions`", "`LastFailureCode`", "`PublicId`" })
        {
            section.ShouldContain(phrase, Case.Sensitive, $"The count step must say: {phrase}.");
        }

        section.ShouldContain("stop", Case.Sensitive, "Say what to do when a folder looks wrong.");
    }

    [Fact]
    public void TheCountQueryOnlyReads()
    {
        var query = CodeBlocks(CountSection()).First();

        query.ShouldStartWith("SELECT", Case.Sensitive, "The count is a SELECT only.");
        query.ShouldContain("ImageDeletions", Case.Sensitive);
        query.ShouldContain("LastFailureCode = 'outside-folder'", Case.Sensitive);
        query.ShouldContain("GROUP BY", Case.Sensitive, "The count is by folder.");
    }

    // The owner pastes these, so every fenced block in the step is checked, not only the first.
    [Fact]
    public void EveryBlockInTheCountStepIsASelectThatChangesNothing()
    {
        foreach (var block in CodeBlocks(CountSection()))
        {
            block.ShouldStartWith("SELECT", Case.Sensitive, "Every query in the count step is a SELECT only.");
            WriteKeyword().IsMatch(block).ShouldBeFalse($"The count step changes nothing in the database: {block}");
        }
    }

    [Fact]
    public void TheBlockReaderReturnsEveryFencedBlockWhateverItsLanguage()
    {
        const string section = "```sql\nSELECT 1;\n```\n\nThen:\n\n```sql\nDELETE FROM dbo.ImageDeletions;\n```\n\n```\nUPDATE dbo.ImageDeletions SET Attempts = 0;\n```\n";

        var blocks = CodeBlocks(section);

        blocks.ShouldBe(["SELECT 1;", "DELETE FROM dbo.ImageDeletions;", "UPDATE dbo.ImageDeletions SET Attempts = 0;"]);
        blocks.Count(block => WriteKeyword().IsMatch(block)).ShouldBe(2);
    }

    [Fact]
    public void TheCountStepNamesTheReleaseAndWhenToSkipTheQuery()
    {
        var section = CountSection();

        section.ShouldContain("The 2026-11-26 release already holds the fix", Case.Sensitive);
        section.ShouldContain("skip the query", Case.Sensitive);
    }

    [Fact]
    public void TheCountStepHasAnOptionalQueryOfEveryQueuedRowByFolder()
    {
        var blocks = CodeBlocks(CountSection());

        blocks.Count.ShouldBe(2, "The count step has the outside-folder count and one optional count of every queued row.");
        blocks[1].ShouldContain("FROM dbo.ImageDeletions", Case.Sensitive);
        blocks[1].ShouldContain("GROUP BY", Case.Sensitive);
        blocks[1].ShouldNotContain("WHERE", Case.Sensitive, "The optional count covers every queued row, whatever its code.");
    }

    // The owner reads the body; ruling ids stay in the heading.
    [Fact]
    public void TheCountStepBodyUsesNoInternalNames()
    {
        var section = CountSection();
        var body = section[(section.IndexOf('\n', StringComparison.Ordinal) + 1)..];

        foreach (var internalName in new[] { "13-27", "Phases 11 and 13", "D-84", "D-115" })
        {
            body.ShouldNotContain(internalName, Case.Sensitive, $"Say what happened in plain words instead of '{internalName}'.");
        }

        body.ShouldContain("the fix of 2026-11-26", Case.Sensitive);
    }

    [Fact]
    public void TheStillFailingRowSplitsTheActionByCode()
    {
        var action = FailingRowAction();

        action.ShouldContain("`transient` or `refused`", Case.Sensitive);
        action.ShouldContain("Press Run now later", Case.Sensitive, "transient and refused rows can clear on a later run.");
        action.ShouldContain("`outside-folder`", Case.Sensitive);
        action.ShouldContain("Running again will not help", Case.Sensitive, "13 review WR-01: an outside-folder row never clears by running again.");
        action.IndexOf("`outside-folder`:", StringComparison.Ordinal).ShouldBeGreaterThan(action.IndexOf("Press Run now later", StringComparison.Ordinal),
            "The Run now advice must not read as the action for outside-folder.");
    }

    private static string CountSection()
    {
        var text = MarkdownDoc.Read(RunbookPath);
        var start = HeadingIndex(text, CountHeading);
        var end = text.IndexOf("\n#", start + CountHeading.Length, StringComparison.Ordinal);
        return end < 0 ? text[start..] : text[start..end];
    }

    private static int HeadingIndex(string text, string heading)
    {
        var matches = Regex.Matches(text, "^" + Regex.Escape(heading) + "$", RegexOptions.Multiline | RegexOptions.CultureInvariant);
        matches.Count.ShouldBe(1, $"{RunbookPath} must have the heading '{heading}' exactly once.");
        return matches[0].Index;
    }

    // Every fenced block in the text, in order, whatever its language tag.
    private static List<string> CodeBlocks(string section)
    {
        var blocks = FencedBlock().Matches(section).Select(match => match.Groups["body"].Value.Trim()).ToList();
        blocks.ShouldNotBeEmpty("The count step needs its query in a ```sql block.");
        return blocks;
    }

    private static string FailingRowAction()
    {
        var rows = MarkdownDoc.Lines(MarkdownDoc.Read(RunbookPath)).Where(line => line.StartsWith(FailingRowStart, StringComparison.Ordinal)).ToList();
        rows.Count.ShouldBe(1, $"{RunbookPath} must keep one '{FailingRowStart}' row.");
        var cells = MarkdownDoc.Cells(rows[0]);
        cells.Count.ShouldBe(4, "The row has four cells: line, red, meaning and action.");
        return cells[3];
    }

    [GeneratedRegex(@"\b(INSERT|UPDATE|DELETE|MERGE|DROP|ALTER|TRUNCATE|CREATE|EXEC|EXECUTE|INTO)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex WriteKeyword();

    [GeneratedRegex("^```[A-Za-z]*\n(?<body>.*?)\n```", RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex FencedBlock();
}
