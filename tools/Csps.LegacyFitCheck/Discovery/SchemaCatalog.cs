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

    public static async Task<SchemaFacts> ReadAsync(LegacyDbContext context, string databaseName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var tables = await (
            from table in context.CatalogTables.Where(static table => !table.IsMsShipped)
            join partition in context.CatalogPartitions.Where(static partition => partition.IndexId == HeapIndexId || partition.IndexId == ClusteredIndexId)
                on table.ObjectId equals partition.ObjectId into partitions
            select new SchemaTable(table.Name, partitions.Sum(static partition => partition.Rows), Array.Empty<SchemaColumn>()))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return new SchemaFacts(databaseName, [.. tables.OrderBy(static table => table.Name, StringComparer.Ordinal)], 0, false);
    }
}
