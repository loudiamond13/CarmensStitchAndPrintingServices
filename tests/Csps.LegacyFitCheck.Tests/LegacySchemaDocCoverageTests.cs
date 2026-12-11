using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The schema record names every legacy table and every column of the discovery model, so no field goes undocumented. Reads the committed doc and the model only; no database is opened.</summary>
public sealed class LegacySchemaDocCoverageTests
{
    private const string DocPath = ".planning/LEGACY-SCHEMA.md";
    private const string ColumnsHeading = "## Columns";

    [Fact]
    public void EveryModeledTableAndColumnIsInTheSchemaDoc()
    {
        var lines = File.ReadAllText(Path.Combine(FindRepoRoot(), DocPath)).ReplaceLineEndings("\n").Split('\n');
        var sections = ColumnSections(lines);
        var modeled = ModeledColumns();

        modeled.Count.ShouldBe(17, "The discovery model covers the 17 legacy tables.");
        foreach (var (table, columns) in modeled)
        {
            sections.ShouldContainKey(table, $"LEGACY-SCHEMA.md has no '### {table}' heading under '{ColumnsHeading}'.");
            var documented = sections[table];
            foreach (var column in columns)
            {
                documented.ShouldContain(column, $"LEGACY-SCHEMA.md does not name the column {table}.{column}.");
            }
        }
    }

    // The column names in each '### Table' section under '## Columns': the second cell of every table row.
    private static Dictionary<string, HashSet<string>> ColumnSections(string[] lines)
    {
        var sections = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var start = Array.FindIndex(lines, static line => line.Trim() == ColumnsHeading);
        start.ShouldBeGreaterThanOrEqualTo(0, $"LEGACY-SCHEMA.md has no '{ColumnsHeading}' heading.");

        HashSet<string>? current = null;
        for (var index = start + 1; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                break;
            }

            if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                current = [];
                sections[line[4..].Trim()] = current;
            }
            else if (current is not null && line.StartsWith('|'))
            {
                var cells = line.Trim().Trim('|').Split('|', StringSplitOptions.TrimEntries);
                if (cells.Length > 1)
                {
                    current.Add(cells[1]);
                }
            }
        }

        return sections;
    }

    // Builds the model without a connection: the context only reads its metadata.
    private static Dictionary<string, List<string>> ModeledColumns()
    {
        using var context = DiscoveryDbContext.Open("Server=model-only.invalid;Database=ModelOnly;Integrated Security=true");
        return context.Model.GetEntityTypes()
            .Where(static entityType => entityType.GetTableName() is not null)
            .ToDictionary(
                static entityType => entityType.GetTableName()!,
                static entityType => entityType.GetProperties().Select(static property => property.GetColumnName()).ToList(),
                StringComparer.Ordinal);
    }

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (Csps.slnx) was not found.");
    }
}
