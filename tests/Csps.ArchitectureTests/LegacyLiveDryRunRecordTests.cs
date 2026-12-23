using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the 16-23 live dry run record (16 D-22, D-23, D-39; threats T-16-57, T-16-59). The record is written by hand
/// from the owner's pasted result, so these rules keep its sections and keep every live detail out of it.
/// </summary>
public sealed partial class LegacyLiveDryRunRecordTests
{
    private const string RecordPath = ".planning/phases/16-legacy-data-import/16-LIVE-DRY-RUN.md";

    private static readonly string[] Forbidden = ["₱", "@", "Password=", "User ID="];

    [Fact]
    public void RecordHasTimestampsAndNamesTheOwnersSteps()
    {
        var text = MarkdownDoc.Read(RecordPath);

        MarkdownDoc.HasTimestampLine(text).ShouldBeTrue("The live dry run record needs its Created and Updated line.");
        text.ShouldContain("legacy-live-dry-run.md", Case.Sensitive);
    }

    [Theory]
    [InlineData("## Result")]
    [InlineData("## Encryption")]
    [InlineData("## Schema")]
    [InlineData("## Read rights")]
    [InlineData("## Network")]
    public void EachSectionIsFilledIn(string heading)
    {
        MarkdownDoc.SectionAfter(MarkdownDoc.Read(RecordPath), heading)
            .ShouldContain(line => !string.IsNullOrWhiteSpace(line), $"{heading} needs its text.");
    }

    [Fact]
    public void RecordHoldsNoLiveDetail()
    {
        var text = MarkdownDoc.Read(RecordPath);

        Forbidden.Where(token => text.Contains(token, StringComparison.OrdinalIgnoreCase)).ToList().ShouldBeEmpty("The record must hold no amount, email or credential.");
        UnmaskedHost().IsMatch(text).ShouldBeFalse("The record names the host without the masked form.");
        UnmaskedDatabase().IsMatch(text).ShouldBeFalse("The record names the database without the masked form.");
        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty("The record must hold no private detail.");
    }

    [Fact]
    public void DetectorsCatchTheirSamples()
    {
        UnmaskedHost().IsMatch("sql1234.site4now.net").ShouldBeTrue();
        UnmaskedHost().IsMatch("sql####.site4now.net").ShouldBeFalse();
        UnmaskedDatabase().IsMatch("db_abc123_cspsdb").ShouldBeTrue();
        UnmaskedDatabase().IsMatch("db_…_cspsdb").ShouldBeFalse();
    }

    // A site4now host whose server number is real digits, not the masked form.
    [GeneratedRegex(@"\w*\d\w*\.site4now\.net", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UnmaskedHost();

    [GeneratedRegex(@"\bdb_\w+_cspsdb\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UnmaskedDatabase();
}
