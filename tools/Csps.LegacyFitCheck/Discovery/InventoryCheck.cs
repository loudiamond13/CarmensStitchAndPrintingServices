using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>How the full model and the restore agree. Every entry is a name, never a value.</summary>
/// <param name="UnknownTables">Restore tables the model does not map.</param>
/// <param name="UnknownColumns">Restore columns (as Table.Column) in a mapped table that the model does not map.</param>
/// <param name="MissingColumns">Model columns (as Table.Column) the restore does not have.</param>
internal sealed record InventoryResult(IReadOnlyList<string> UnknownTables, IReadOnlyList<string> UnknownColumns, IReadOnlyList<string> MissingColumns);

/// <summary>Compares the full model with the restore's catalog, column for column, so no column is left out of the map unnoticed.</summary>
internal static class InventoryCheck
{
    private const string DboSchema = "dbo";

    public static async Task<InventoryResult> CompareAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Keyless catalog views have a view name and no table name, so only mapped tables are left.
        var mapped = context.Model.GetEntityTypes()
            .Where(static entityType => entityType.GetTableName() is not null)
            .GroupBy(static entityType => entityType.GetTableName()!, StringComparer.Ordinal)
            .ToDictionary(
                static group => group.Key,
                static group => group.SelectMany(static entityType => entityType.GetProperties()).Select(static property => property.GetColumnName()).ToHashSet(StringComparer.Ordinal),
                StringComparer.Ordinal);

        var tables = await context.Set<CatalogTableRow>()
            .Where(static table => !table.IsMsShipped)
            .Select(static table => table.Name)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var columns = await context.Set<LegacyColumn>()
            .Where(static column => column.TableSchema == DboSchema)
            .Select(static column => new { column.TableName, column.ColumnName })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var tableNames = tables.ToHashSet(StringComparer.Ordinal);
        var restoreColumns = columns
            .Where(column => tableNames.Contains(column.TableName))
            .Select(static column => (column.TableName, column.ColumnName))
            .ToHashSet();

        var unknownTables = tables.Where(table => !mapped.ContainsKey(table));
        var unknownColumns = restoreColumns
            .Where(column => mapped.TryGetValue(column.TableName, out var known) && !known.Contains(column.ColumnName))
            .Select(static column => $"{column.TableName}.{column.ColumnName}");
        var missingColumns = mapped
            .SelectMany(static table => table.Value.Select(column => (Table: table.Key, Column: column)))
            .Where(column => !restoreColumns.Contains((column.Table, column.Column)))
            .Select(static column => $"{column.Table}.{column.Column}");

        return new InventoryResult(Sorted(unknownTables), Sorted(unknownColumns), Sorted(missingColumns));
    }

    private static List<string> Sorted(IEnumerable<string> names) => [.. names.Order(StringComparer.Ordinal)];
}
