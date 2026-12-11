using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The legacy mapping gives every column of the discovery model a CSPS target or a "Not migrated:" reason, so no column is left out of the map. Reads the committed doc and the model only; no database is opened.</summary>
public sealed class LegacyMappingDocCoverageTests
{
    private const string DocPath = ".planning/LEGACY-MAPPING.md";
    private const string NotMigrated = "Not migrated:";
    private const string ExpectedHeader = "Legacy column | CSPS target | Rule";

    [Fact]
    public void EveryModeledColumnHasATargetOrAReasonInTheMap()
    {
        var sections = TableSections(File.ReadAllText(Path.Combine(FindRepoRoot(), DocPath)).ReplaceLineEndings("\n").Split('\n'));
        var modeled = ModeledColumns();

        modeled.Count.ShouldBe(17, "The discovery model covers the 17 legacy tables.");
        foreach (var (table, columns) in modeled)
        {
            sections.ShouldContainKey(table, $"LEGACY-MAPPING.md has no '## {table}' section with a table.");
            var section = sections[table];
            section.Header.ShouldBe(ExpectedHeader, $"The '{table}' table must have the columns '{ExpectedHeader}'.");

            var rows = section.Rows.ToDictionary(static row => row.Column, static row => row.Target, StringComparer.Ordinal);
            section.Rows.Select(static row => row.Column).Distinct(StringComparer.Ordinal).Count().ShouldBe(section.Rows.Count, $"A column is mapped twice in '{table}'.");
            foreach (var column in columns)
            {
                rows.ShouldContainKey(column, $"LEGACY-MAPPING.md does not map the column {table}.{column}.");
                HasTargetOrReason(rows[column]).ShouldBeTrue($"{table}.{column} needs a CSPS target or 'Not migrated: <reason>' in the map.");
            }

            rows.Keys.Except(columns, StringComparer.Ordinal).ShouldBeEmpty($"'{table}' maps a column the model does not have.");
        }
    }

    // A target is any non-empty cell. A "Not migrated:" cell must also say why.
    private static bool HasTargetOrReason(string target) =>
        !string.IsNullOrWhiteSpace(target)
        && (!target.StartsWith(NotMigrated, StringComparison.Ordinal) || target[NotMigrated.Length..].Trim().Length > 0);

    // The first table of each '## Name' section: its header cells joined by ' | ' and its rows as (column, target).
    private static Dictionary<string, MapTable> TableSections(string[] lines)
    {
        var sections = new Dictionary<string, MapTable>(StringComparer.Ordinal);
        MapTable? current = null;
        var finished = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                current = new MapTable();
                finished = false;
                sections[line[3..].Trim()] = current;
            }
            else if (current is not null && !finished && line.StartsWith('|'))
            {
                var cells = line.Trim().Trim('|').Split('|', StringSplitOptions.TrimEntries);
                if (current.Header.Length == 0)
                {
                    current.Header = string.Join(" | ", cells);
                }
                else if (!cells[0].StartsWith("---", StringComparison.Ordinal) && cells.Length > 1)
                {
                    current.Rows.Add((cells[0].Trim('`'), cells[1]));
                }
            }
            else if (current is not null && current.Header.Length > 0 && line.Length > 0)
            {
                finished = true;
            }
        }

        return sections.Where(static pair => pair.Value.Header.Length > 0).ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal);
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

    private sealed class MapTable
    {
        public string Header { get; set; } = string.Empty;

        public List<(string Column, string Target)> Rows { get; } = [];
    }
}
