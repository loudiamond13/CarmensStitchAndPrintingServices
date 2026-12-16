using Csps.Legacy.Shared.Source;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Guards;

/// <summary>What the catalog says about the legacy restore: the row count of every table and whether the database is read-only.</summary>
/// <param name="TableRows">The row count of each table, by <c>Schema.Table</c>, counted the way the restore script counts for the receipt.</param>
/// <param name="IsReadOnly">True when the database is marked read-only.</param>
internal sealed record RestoreFacts(IReadOnlyDictionary<string, long> TableRows, bool IsReadOnly)
{
    private const int HeapIndexId = 0;

    private const int ClusteredIndexId = 1;

    /// <summary>Reads the facts through the shared read-only context with LINQ over the catalog views. No table's own rows are read.</summary>
    /// <param name="connectionString">The legacy restore.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The facts.</returns>
    public static async Task<RestoreFacts> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        var context = DiscoveryDbContext.Open(connectionString);
        await using (context.ConfigureAwait(false))
        {
            var tables = await (
                from table in context.CatalogTables
                join schema in context.Set<CatalogSchemaRow>() on table.SchemaId equals schema.SchemaId
                join partition in context.CatalogPartitions.Where(static partition => partition.IndexId == HeapIndexId || partition.IndexId == ClusteredIndexId)
                    on table.ObjectId equals partition.ObjectId into partitions
                select new { Schema = schema.Name, Table = table.Name, Rows = partitions.Sum(static partition => partition.Rows) })
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            var flags = await context.CatalogDatabases
                .Where(database => database.Name == databaseName)
                .Select(static database => database.IsReadOnly)
                .Take(2)
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            return new RestoreFacts(
                tables.ToDictionary(static row => row.Schema + "." + row.Table, static row => row.Rows, StringComparer.Ordinal),
                flags.Count == 1 && flags[0]);
        }
    }
}
