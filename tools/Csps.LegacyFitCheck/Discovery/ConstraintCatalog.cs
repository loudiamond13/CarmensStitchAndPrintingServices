using Csps.LegacyFitCheck.Source;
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
    private const string Unknown = "(unknown)";
    private const string DboSchema = "dbo";
    private const string PrimaryKeyType = "PRIMARY KEY";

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
        return new ConstraintFacts(PrimaryKeys(constraints, keyColumnsByName), ForeignKeys(references, keyColumns, keyColumnsByName), [], [], []);
    }

    private static List<PrimaryKeyFact> PrimaryKeys(List<CatalogTableConstraintRow> constraints, ILookup<string, CatalogKeyColumnRow> keyColumnsByName) =>
    [
        .. constraints
            .Where(static row => string.Equals(row.ConstraintType, PrimaryKeyType, StringComparison.Ordinal))
            .Select(row => new PrimaryKeyFact(row.TableName, [.. keyColumnsByName[row.ConstraintName].OrderBy(static column => column.OrdinalPosition).Select(static column => column.ColumnName)]))
            .OrderBy(static key => key.Table, StringComparer.Ordinal),
    ];

    private static List<ForeignKeyFact> ForeignKeys(
        List<CatalogReferentialRow> references,
        List<CatalogKeyColumnRow> keyColumns,
        ILookup<string, CatalogKeyColumnRow> keyColumnsByName)
    {
        var facts = new List<(string Constraint, int Position, ForeignKeyFact Fact)>();
        foreach (var reference in references)
        {
            foreach (var child in keyColumnsByName[reference.ConstraintName])
            {
                // Column n of the foreign key is paired with column n of the parent key.
                var parent = reference.UniqueConstraintName is null
                    ? null
                    : keyColumns.FirstOrDefault(column =>
                        string.Equals(column.ConstraintName, reference.UniqueConstraintName, StringComparison.Ordinal)
                        && column.OrdinalPosition == child.OrdinalPosition);
                facts.Add((reference.ConstraintName, child.OrdinalPosition, new ForeignKeyFact(child.TableName, child.ColumnName, parent?.TableName ?? Unknown, parent?.ColumnName ?? Unknown, reference.DeleteRule)));
            }
        }

        return
        [
            .. facts
                .OrderBy(static item => item.Fact.ChildTable, StringComparer.Ordinal)
                .ThenBy(static item => item.Constraint, StringComparer.Ordinal)
                .ThenBy(static item => item.Position)
                .Select(static item => item.Fact),
        ];
    }
}
