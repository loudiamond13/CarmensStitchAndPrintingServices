using System.Globalization;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the 16-22 rehearsal record (16 D-26 to D-28; threats T-16-55, T-16-56). The log is written by hand from
/// the owner's pasted run tables, so these rules keep its shape, tie it to the owner's dated sign-off and keep it and the
/// tool-written summary counts-only.
/// </summary>
public sealed partial class LegacyRehearsalRecordTests
{
    private const string LogPath = ".planning/phases/16-legacy-data-import/16-REHEARSAL-LOG.md";
    private const string SummaryPath = ".planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md";
    private const string ContextPath = ".planning/phases/16-legacy-data-import/16-CONTEXT.md";

    // The D-26 steps. A resumed run splits dry run and import into "(stopped)" and "(resume)" rows.
    private static readonly string[] TimedSteps = ["restore and fingerprint", "schema", "dry run", "import", "reconciliation"];

    private static readonly string[] Forbidden = ["₱", "@", "Password=", "User ID="];

    [Fact]
    public void LogHasTimestamps()
    {
        MarkdownDoc.HasTimestampLine(MarkdownDoc.Read(LogPath)).ShouldBeTrue("The rehearsal log needs its Created and Updated line.");
    }

    [Theory]
    [InlineData("## Run 1 (clean)")]
    [InlineData("## Run 2 (clean)")]
    [InlineData("## Run 3 (interrupted and resumed)")]
    public void EachRunHasItsStepTimesAndAFullReconciliation(string heading)
    {
        var section = MarkdownDoc.SectionAfter(MarkdownDoc.Read(LogPath), heading);
        var rows = section.Where(MarkdownDoc.IsTableLike).Select(MarkdownDoc.Cells).Where(cells => cells.Count >= 3).ToList();

        var missing = TimedSteps.Where(step => !rows.Any(cells => IsStep(cells[0], step) && IsSeconds(cells[1]))).ToList();
        missing.ShouldBeEmpty($"{heading} needs a time for every D-26 step.");
        section.ShouldContain(line => line.Contains("Reconciliation: 100%", StringComparison.Ordinal), $"{heading} needs its Reconciliation: 100% line.");

        if (heading.Contains("interrupted", StringComparison.Ordinal))
        {
            rows.ShouldContain(cells => cells[0] == "import (stopped)", "The interrupted run needs its stopped import row.");
            rows.ShouldContain(cells => cells[0] == "import (resume)", "The interrupted run needs its resumed import row.");
        }
    }

    [Fact]
    public void LogCitesTheOwnersSignOffRuling()
    {
        var cited = SignOffCitation().Match(MarkdownDoc.Read(LogPath));
        cited.Success.ShouldBeTrue("The log must cite the owner's sign-off as 'Signed off: 16 D-NN'.");

        var id = "D-" + cited.Groups["n"].Value;
        var ruling = MarkdownDoc.Lines(MarkdownDoc.Read(ContextPath)).FirstOrDefault(line => line.StartsWith($"- **{id}:**", StringComparison.Ordinal));
        ruling.ShouldNotBeNull($"{id} is cited by the log but is not a ruling in 16-CONTEXT.md.");
        ruling.ShouldContain("signed off", Case.Insensitive);
        ruling.ShouldContain("(owner, ");
    }

    [Theory]
    [InlineData(LogPath)]
    [InlineData(SummaryPath)]
    public void RecordIsCountsOnly(string path)
    {
        var text = MarkdownDoc.Read(path);

        Forbidden.Where(token => text.Contains(token, StringComparison.Ordinal)).ToList().ShouldBeEmpty($"{path} must hold no amount, email or credential.");
        UnmaskedHost().IsMatch(text).ShouldBeFalse($"{path} names the host without the masked form.");
        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty($"{path} must hold no private detail.");
    }

    [Fact]
    public void SummaryReadsPass()
    {
        MarkdownDoc.Lines(MarkdownDoc.Read(SummaryPath)).ShouldContain("Result: pass");
    }

    [Fact]
    public void DetectorsCatchTheirSamples()
    {
        SignOffCitation().IsMatch("Signed off: 16 D-126").ShouldBeTrue();
        UnmaskedHost().IsMatch("sql1234.site4now.net").ShouldBeTrue();
        UnmaskedHost().IsMatch("sqlNNNN.site4now.net").ShouldBeFalse();
    }

    private static bool IsStep(string cell, string step) =>
        cell == step || cell.StartsWith(step + " (", StringComparison.Ordinal);

    private static bool IsSeconds(string cell) =>
        decimal.TryParse(cell, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _);

    [GeneratedRegex(@"Signed off: 16 D-(?<n>\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex SignOffCitation();

    // A site4now host whose server number is real digits, not the masked NNNN form.
    [GeneratedRegex(@"\w*\d\w*\.site4now\.net", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UnmaskedHost();
}
