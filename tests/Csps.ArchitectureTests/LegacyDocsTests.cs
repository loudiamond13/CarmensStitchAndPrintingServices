using System.Globalization;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the Phase 15 legacy schema record (MIG-01, SC2). The repo is public, so the record holds counts and
/// schema names only: these checks keep its shape, its timestamp line and its privacy.
/// </summary>
public sealed class LegacyDocsTests
{
    private const string SchemaPath = ".planning/LEGACY-SCHEMA.md";
    private const string TablesHeading = "## Tables";
    private const char PesoSign = '₱';

    private static readonly string[] RequiredTables = ["Orders", "MoneyTransfers", "OrderImages", "__EFMigrationsHistory"];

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
}
