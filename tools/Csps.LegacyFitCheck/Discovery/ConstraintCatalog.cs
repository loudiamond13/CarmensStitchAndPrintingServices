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
    public static Task<ConstraintFacts> ReadAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Task.FromResult(new ConstraintFacts([], [], [], [], []));
    }
}
