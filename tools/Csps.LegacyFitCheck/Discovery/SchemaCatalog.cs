using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>One column of a user table.</summary>
internal sealed record SchemaColumn(string Name, string DataType, bool IsNullable, int? Length, int? Precision, int? Scale, int Position);

/// <summary>One user table, its row count and its columns.</summary>
internal sealed record SchemaTable(string Name, long Rows, IReadOnlyList<SchemaColumn> Columns);

/// <summary>What the catalog says about the restore: its user tables, sorted by name, and the database's compatibility level and read-only flag.</summary>
internal sealed record SchemaFacts(string DatabaseName, IReadOnlyList<SchemaTable> Tables, byte CompatibilityLevel, bool IsReadOnly)
{
    public long TotalRows => Tables.Sum(static table => table.Rows);
}

/// <summary>Reads the catalog views with LINQ only. It never reads a table's own rows.</summary>
internal static class SchemaCatalog
{
    private const int HeapIndexId = 0;
    private const int ClusteredIndexId = 1;
    private const string DboSchema = "dbo";

    public static async Task<SchemaFacts> ReadAsync(DbContext context, string databaseName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var tables = await (
            from table in context.Set<CatalogTableRow>().Where(static table => !table.IsMsShipped)
            join partition in context.Set<CatalogPartitionRow>().Where(static partition => partition.IndexId == HeapIndexId || partition.IndexId == ClusteredIndexId)
                on table.ObjectId equals partition.ObjectId into partitions
            select new { table.Name, Rows = partitions.Sum(static partition => partition.Rows) })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var columns = await context.Set<LegacyColumn>()
            .Where(static column => column.TableSchema == DboSchema)
            .OrderBy(static column => column.TableName)
            .ThenBy(static column => column.OrdinalPosition)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var columnsByTable = columns.ToLookup(static column => column.TableName, StringComparer.Ordinal);

        var databases = await context.Set<CatalogDatabaseRow>()
            .Where(database => database.Name == databaseName)
            .Select(static database => new { database.CompatibilityLevel, database.IsReadOnly })
            .Take(2)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var database = databases.Count == 1
            ? databases[0]
            : throw new InvalidOperationException("The database is not in the server's database list, so its settings cannot be read.");

        return new SchemaFacts(
            databaseName,
            [.. tables
                .OrderBy(static table => table.Name, StringComparer.Ordinal)
                .Select(table => new SchemaTable(table.Name, table.Rows, [.. columnsByTable[table.Name].OrderBy(static column => column.OrdinalPosition).Select(ToColumn)]))],
            database.CompatibilityLevel,
            database.IsReadOnly);
    }

    private static SchemaColumn ToColumn(LegacyColumn column) =>
        new(
            column.ColumnName,
            column.DataType,
            string.Equals(column.IsNullable, "YES", StringComparison.Ordinal),
            column.CharacterMaximumLength,
            column.NumericPrecision ?? (int?)column.DatetimePrecision,
            column.NumericScale,
            column.OrdinalPosition);
}
