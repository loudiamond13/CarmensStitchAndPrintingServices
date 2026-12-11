using System.Globalization;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the Phase 15 legacy schema record (MIG-01, SC2) and the legacy mapping (MIG-02, SC3). The repo is public, so
/// both docs hold counts and schema names only: these checks keep their shape, their timestamp line and their privacy.
/// </summary>
public sealed class LegacyDocsTests
{
    private const string SchemaPath = ".planning/LEGACY-SCHEMA.md";
    private const string MappingPath = ".planning/LEGACY-MAPPING.md";
    private const string NotMigrated = "Not migrated:";
    private const string RunbookPath = "docs/operations/legacy-fit-check.md";
    private const string RunbookHeading = "## Discovery runs (Phase 15)";
    private const string TablesHeading = "## Tables";
    private const char PesoSign = '₱';

    private static readonly string[] RequiredSections =
    [
        "## How this record was made",
        "## Database",
        "## Tables",
        "## Columns",
        "## Keys and links",
        "## Other objects",
        "## Value shapes",
        "## People in records",
        "## User accounts",
        "## Anomalies",
        "## Image storage",
        "## What this record leaves out",
    ];

    private static readonly string[] RequiredTables =["Orders", "MoneyTransfers", "OrderImages", "__EFMigrationsHistory"];

    [Fact]
    public void LegacySchemaHasItsTimestampLine()
    {
        MarkdownDoc.HasTimestampLine(MarkdownDoc.Read(SchemaPath)).ShouldBeTrue(
            "LEGACY-SCHEMA.md needs the '*Created: ... · Updated: ...*' line under its title.");
    }

    [Fact]
    public void LegacySchemaHoldsNoPrivateDetail()
    {
        var text = MarkdownDoc.Read(SchemaPath);

        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty("The schema record is public: no email, path, server, address or host.");
        text.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The schema record holds no amount, so no peso sign.");
    }

    [Fact]
    public void LegacySchemaHasEverySectionInOrder()
    {
        var headings = MarkdownDoc.Lines(MarkdownDoc.Read(SchemaPath))
            .Where(static line => line.StartsWith("## ", StringComparison.Ordinal))
            .Select(static line => line.Trim())
            .ToList();

        headings.ShouldBe(RequiredSections, ignoreOrder: false, customMessage: "LEGACY-SCHEMA.md must hold these twelve sections once each, in this order.");
    }

    [Fact]
    public void LegacySchemaListsSeventeenTablesWithRowCounts()
    {
        var (header, rows) = MarkdownDoc.TableAfter(MarkdownDoc.Read(SchemaPath), TablesHeading);

        string.Join(" | ", header).ShouldBe("Table | Rows");
        rows.Count.ShouldBe(17, "The legacy database has 17 tables.");
        foreach (var row in rows)
        {
            long.TryParse(row[1], NumberStyles.None, CultureInfo.InvariantCulture, out _).ShouldBeTrue(
                $"The row count of '{row[0]}' must be a whole number, not '{row[1]}'.");
        }

        var names = rows.Select(static row => row[0]).ToList();
        names.Distinct(StringComparer.Ordinal).Count().ShouldBe(17, "Each table is listed once.");
        foreach (var required in RequiredTables)
        {
            names.ShouldContain(required);
        }
    }

    [Fact]
    public void RunbookExplainsBothDiscoveryVerbs()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var section = string.Join('\n', MarkdownDoc.SectionAfter(runbook, RunbookHeading));

        foreach (var phrase in new[] { "-- schema", "-- review", "legacy-discovery", "people-overrides.md", "Restore-BackupDrill.ps1 -Drop", "Nothing to drop." })
        {
            section.ShouldContain(phrase, Case.Sensitive, $"The Phase 15 runbook section must mention '{phrase}'.");
        }

        MarkdownDoc.HasTimestampLine(runbook).ShouldBeTrue("The runbook needs its '*Created: ... · Updated: ...*' line.");
        MarkdownDoc.PrivateDetailsIn(runbook).ShouldBeEmpty("The runbook is public: no email, path, server, address or host.");
    }

    [Fact]
    public void LegacyMappingHasItsTimestampLine()
    {
        MarkdownDoc.HasTimestampLine(MarkdownDoc.Read(MappingPath)).ShouldBeTrue(
            "LEGACY-MAPPING.md needs the '*Created: ... · Updated: ...*' line under its title.");
    }

    [Fact]
    public void LegacyMappingHoldsNoPrivateDetail()
    {
        var text = MarkdownDoc.Read(MappingPath);

        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty("The mapping is public: no email, path, server, address or host.");
        text.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The mapping holds no amount, so no peso sign.");
    }

    [Fact]
    public void LegacyMappingWaitsForApprovalOrRecordsIt()
    {
        var approval = string.Join('\n', MarkdownDoc.SectionAfter(MarkdownDoc.Read(MappingPath), "## Approval"));

        var waiting = approval.Contains("Waiting for the owner", StringComparison.Ordinal);
        var approved = Regex.IsMatch(approval, @"Approved by the owner on \d{4}-\d{2}-\d{2}", RegexOptions.CultureInvariant)
            && Regex.IsMatch(approval, @"\bD-\d+\b", RegexOptions.CultureInvariant);

        (waiting || approved).ShouldBeTrue("'## Approval' must say 'Waiting for the owner' or 'Approved by the owner on <date>' with a D-number.");
    }

    [Fact]
    public void LegacyMappingMapsEveryOrdersColumn()
    {
        var modeled = SchemaColumnsOf(MarkdownDoc.Read(SchemaPath), "Orders");
        modeled.Count.ShouldBe(15, "LEGACY-SCHEMA.md lists 15 Orders columns.");

        var (header, rows) = MarkdownDoc.TableAfter(MarkdownDoc.Read(MappingPath), "## Orders");
        string.Join(" | ", header).ShouldBe("Legacy column | CSPS target | Rule");

        var mapped = rows.Select(static row => row[0].Trim('`')).ToList();
        foreach (var column in modeled)
        {
            mapped.ShouldContain(column, $"The Orders map has no row for the column {column}.");
        }

        foreach (var row in rows)
        {
            var target = row[1];
            target.ShouldNotBeNullOrWhiteSpace($"The target of Orders.{row[0]} is empty.");
            if (target.StartsWith(NotMigrated, StringComparison.Ordinal))
            {
                target[NotMigrated.Length..].Trim().ShouldNotBeEmpty($"Orders.{row[0]} says 'Not migrated:' with no reason.");
            }
        }
    }

    [Fact]
    public void LegacyMappingNamesPeopleOnlyByPseudonym()
    {
        var text = MarkdownDoc.Read(MappingPath);
        text.Contains('@', StringComparison.Ordinal).ShouldBeFalse("The mapping holds no '@': no email and no handle.");

        var rows = SubsectionLines(text, "### People").Where(static line => line.StartsWith('|')).Skip(2).Select(MarkdownDoc.Cells).ToList();
        rows.Count.ShouldBeGreaterThan(0, "'### People' needs the pseudonym table.");
        foreach (var row in rows)
        {
            Regex.IsMatch(row[0], @"^Legacy staff [1-9]\d*$", RegexOptions.CultureInvariant).ShouldBeTrue(
                $"The first cell of a People row must be 'Legacy staff N', not '{row[0]}'.");
        }
    }

    [Fact]
    public void LegacyMappingCitesEveryPhaseDecision()
    {
        var text = MarkdownDoc.Read(MappingPath);

        for (var number = 1; number <= 19; number++)
        {
            var id = $"D-{number.ToString("00", CultureInfo.InvariantCulture)}";
            MarkdownDoc.ContainsId(text, id).ShouldBeTrue($"LEGACY-MAPPING.md never cites {id}.");
        }
    }

    // The lines under a '###' heading, up to the next heading of any level. The heading must appear once.
    private static List<string> SubsectionLines(string text, string heading)
    {
        var lines = MarkdownDoc.Lines(text);
        var starts = Enumerable.Range(0, lines.Length).Where(index => string.Equals(lines[index].Trim(), heading, StringComparison.Ordinal)).ToList();
        starts.Count.ShouldBe(1, $"The doc must have exactly one '{heading}' heading (found {starts.Count}).");

        var end = starts[0] + 1;
        while (end < lines.Length && !lines[end].StartsWith('#'))
        {
            end++;
        }

        return lines[(starts[0] + 1)..end].ToList();
    }

    // The column names in the '### Table' section under '## Columns' of the schema record: the second cell of each table row.
    private static List<string> SchemaColumnsOf(string schema, string table)
    {
        var lines = MarkdownDoc.Lines(schema);
        var columns = MarkdownDoc.SectionRange(lines, "## Columns");
        var start = Enumerable.Range(columns.Start, columns.End - columns.Start)
            .First(index => string.Equals(lines[index].Trim(), $"### {table}", StringComparison.Ordinal));

        var names = new List<string>();
        for (var index = start + 1; index < columns.End && !lines[index].StartsWith('#'); index++)
        {
            if (lines[index].StartsWith('|') && !lines[index].Contains("---", StringComparison.Ordinal))
            {
                var cells = MarkdownDoc.Cells(lines[index]);
                if (cells.Count > 1 && cells[0] != "#")
                {
                    names.Add(cells[1]);
                }
            }
        }

        return names;
    }
}
