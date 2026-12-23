using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>The primary key of one table, columns in key order.</summary>
internal sealed record PrimaryKeyFact(string Table, IReadOnlyList<string> Columns);

/// <summary>One column pair of a foreign key. DeleteRule is CASCADE, NO ACTION, SET NULL or SET DEFAULT.</summary>
internal sealed record ForeignKeyFact(string ChildTable, string ChildColumn, string ParentTable, string ParentColumn, string DeleteRule);

/// <summary>One unique index that is not a primary key, columns in key order.</summary>
internal sealed record UniqueIndexFact(string Table, string Name, IReadOnlyList<string> Columns);

/// <summary>An id-named column that is not a key and has no foreign key.</summary>
internal sealed record UnlinkedIdColumn(string Table, string Column);

/// <summary>A user object other than a table, by kind (Procedure, View, Function or Trigger) and name.</summary>
internal sealed record ObjectFact(string Kind, string Name);

/// <summary>Keys, links and other objects of the restore, each list sorted with ordinal comparison.</summary>
internal sealed record ConstraintFacts(
    IReadOnlyList<PrimaryKeyFact> PrimaryKeys,
    IReadOnlyList<ForeignKeyFact> ForeignKeys,
    IReadOnlyList<UniqueIndexFact> UniqueIndexes,
    IReadOnlyList<UnlinkedIdColumn> UnlinkedIdColumns,
    IReadOnlyList<ObjectFact> Objects);

/// <summary>Reads keys, foreign keys, unique indexes and object names from catalog views with LINQ only. It never reads an object body.</summary>
internal static class ConstraintCatalog
{
    private const string DboSchema = "dbo";
    private const string PrimaryKeyType = "PRIMARY KEY";
    private const string ForeignKeyObjectType = "F";

    private static readonly string[] IdTypes = ["int", "bigint", "smallint", "tinyint", "uniqueidentifier"];
    private static readonly string[] ObjectTypes = ["P", "V", "FN", "IF", "TF", "TR"];
    private static readonly string[] ObjectKinds = ["Procedure", "View", "Function", "Trigger"];

    public static async Task<ConstraintFacts> ReadAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var constraints = await context.Set<CatalogTableConstraintRow>()
            .Where(static row => row.TableSchema == DboSchema)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var keyColumns = await context.Set<CatalogKeyColumnRow>()
            .Where(static row => row.TableSchema == DboSchema)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var references = await context.Set<CatalogReferentialRow>()
            .Where(static row => row.ConstraintSchema == DboSchema)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var keyColumnsByName = keyColumns.ToLookup(static row => row.ConstraintName, StringComparer.Ordinal);
        var primaryKeys = PrimaryKeys(constraints, keyColumnsByName);
        var foreignKeys = ForeignKeys(references, await ForeignKeyColumnsAsync(context, cancellationToken).ConfigureAwait(false));
        var uniqueIndexes = await UniqueIndexesAsync(context, cancellationToken).ConfigureAwait(false);
        var unlinked = await UnlinkedIdColumnsAsync(context, primaryKeys, foreignKeys, cancellationToken).ConfigureAwait(false);
        var objects = await ObjectsAsync(context, cancellationToken).ConfigureAwait(false);
        return new ConstraintFacts(primaryKeys, foreignKeys, uniqueIndexes, unlinked, objects);
    }

    private static async Task<List<UniqueIndexFact>> UniqueIndexesAsync(DbContext context, CancellationToken cancellationToken)
    {
        var rows = await (
            from index in context.Set<CatalogIndexRow>().Where(static index => index.IsUnique && !index.IsPrimaryKey)
            join table in context.Set<CatalogTableRow>().Where(static table => !table.IsMsShipped) on index.ObjectId equals table.ObjectId
            join indexColumn in context.Set<CatalogIndexColumnRow>().Where(static indexColumn => indexColumn.KeyOrdinal > 0)
                on new { index.ObjectId, index.IndexId } equals new { indexColumn.ObjectId, indexColumn.IndexId }
            join column in context.Set<CatalogColumnRow>() on new { indexColumn.ObjectId, indexColumn.ColumnId } equals new { column.ObjectId, column.ColumnId }
            select new { Table = table.Name, IndexName = index.Name ?? string.Empty, Column = column.Name, indexColumn.KeyOrdinal })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return
        [
            .. rows
                .GroupBy(static row => (row.Table, row.IndexName))
                .OrderBy(static group => group.Key.Table, StringComparer.Ordinal)
                .ThenBy(static group => group.Key.IndexName, StringComparer.Ordinal)
                .Select(static group => new UniqueIndexFact(group.Key.Table, group.Key.IndexName, [.. group.OrderBy(static row => row.KeyOrdinal).Select(static row => row.Column)])),
        ];
    }

    private static async Task<List<UnlinkedIdColumn>> UnlinkedIdColumnsAsync(
        DbContext context,
        List<PrimaryKeyFact> primaryKeys,
        List<ForeignKeyFact> foreignKeys,
        CancellationToken cancellationToken)
    {
        var tableNames = (await context.Set<CatalogTableRow>().Where(static table => !table.IsMsShipped).Select(static table => table.Name).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.Ordinal);
        var columns = await context.Set<LegacyColumn>()
            .Where(static column => column.TableSchema == DboSchema && IdTypes.Contains(column.DataType) && column.ColumnName.EndsWith("Id"))
            .OrderBy(static column => column.TableName)
            .ThenBy(static column => column.OrdinalPosition)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var keyed = primaryKeys.SelectMany(static key => key.Columns.Select(column => (key.Table, Column: column))).ToHashSet();
        var linked = foreignKeys.Select(static key => (Table: key.ChildTable, Column: key.ChildColumn)).ToHashSet();
        return
        [
            .. columns
                .Where(column => tableNames.Contains(column.TableName) && !keyed.Contains((column.TableName, column.ColumnName)) && !linked.Contains((column.TableName, column.ColumnName)))
                .OrderBy(static column => column.TableName, StringComparer.Ordinal)
                .ThenBy(static column => column.OrdinalPosition)
                .Select(static column => new UnlinkedIdColumn(column.TableName, column.ColumnName)),
        ];
    }

    private static async Task<List<ObjectFact>> ObjectsAsync(DbContext context, CancellationToken cancellationToken)
    {
        var rows = await context.Set<CatalogObjectRow>()
            .Where(static row => !row.IsMsShipped && ObjectTypes.Contains(row.Type))
            .Select(static row => new { row.Name, row.Type })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return
        [
            .. rows
                .Select(static row => new ObjectFact(KindOf(row.Type.Trim()), row.Name))
                .OrderBy(static fact => Array.IndexOf(ObjectKinds, fact.Kind))
                .ThenBy(static fact => fact.Name, StringComparer.Ordinal),
        ];
    }

    private static string KindOf(string type) => type switch
    {
        "P" => "Procedure",
        "V" => "View",
        "TR" => "Trigger",
        _ => "Function",
    };

    private static List<PrimaryKeyFact> PrimaryKeys(List<CatalogTableConstraintRow> constraints, ILookup<string, CatalogKeyColumnRow> keyColumnsByName) =>
    [
        .. constraints
            .Where(static row => string.Equals(row.ConstraintType, PrimaryKeyType, StringComparison.Ordinal))
            .Select(row => new PrimaryKeyFact(row.TableName, [.. keyColumnsByName[row.ConstraintName].OrderBy(static column => column.OrdinalPosition).Select(static column => column.ColumnName)]))
            .OrderBy(static key => key.Table, StringComparer.Ordinal),
    ];

    // Pairs come from sys.foreign_key_columns, child column id to referenced column id, so the order the parent key lists its columns in does not matter.
    // Only foreign keys of a dbo table and in the dbo schema are read, because a constraint name is unique per schema, not per database.
    private static async Task<List<ForeignKeyPair>> ForeignKeyColumnsAsync(DbContext context, CancellationToken cancellationToken) =>
        await (
            from link in context.Set<CatalogForeignKeyColumnRow>()
            join constraint in context.Set<CatalogObjectRow>().Where(static row => row.Type == ForeignKeyObjectType) on link.ConstraintObjectId equals constraint.ObjectId
            join childTable in context.Set<CatalogTableRow>() on link.ChildObjectId equals childTable.ObjectId
            join schema in context.Set<CatalogSchemaRow>().Where(static row => row.Name == DboSchema) on childTable.SchemaId equals schema.SchemaId
            where constraint.SchemaId == schema.SchemaId
            join childColumn in context.Set<CatalogColumnRow>() on new { ObjectId = link.ChildObjectId, ColumnId = link.ChildColumnId } equals new { childColumn.ObjectId, childColumn.ColumnId }
            join parentTable in context.Set<CatalogTableRow>() on link.ReferencedObjectId equals parentTable.ObjectId
            join parentColumn in context.Set<CatalogColumnRow>() on new { ObjectId = link.ReferencedObjectId, ColumnId = link.ReferencedColumnId } equals new { parentColumn.ObjectId, parentColumn.ColumnId }
            select new ForeignKeyPair(constraint.Name, link.ConstraintColumnId, childTable.Name, childColumn.Name, parentTable.Name, parentColumn.Name))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    private static List<ForeignKeyFact> ForeignKeys(List<CatalogReferentialRow> references, List<ForeignKeyPair> pairs)
    {
        var deleteRules = references.ToDictionary(static row => row.ConstraintName, static row => row.DeleteRule, StringComparer.Ordinal);
        return
        [
            .. pairs
                .Where(pair => deleteRules.ContainsKey(pair.Constraint))
                .OrderBy(static pair => pair.ChildTable, StringComparer.Ordinal)
                .ThenBy(static pair => pair.Constraint, StringComparer.Ordinal)
                .ThenBy(static pair => pair.Position)
                .Select(pair => new ForeignKeyFact(pair.ChildTable, pair.ChildColumn, pair.ParentTable, pair.ParentColumn, deleteRules[pair.Constraint])),
        ];
    }

    private sealed record ForeignKeyPair(string Constraint, int Position, string ChildTable, string ChildColumn, string ParentTable, string ParentColumn);
}
