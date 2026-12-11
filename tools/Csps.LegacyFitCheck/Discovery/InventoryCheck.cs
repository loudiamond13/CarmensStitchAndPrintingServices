using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>How the full model and the restore agree. Every entry is a name, never a value.</summary>
/// <param name="UnknownTables">Restore tables the model does not map.</param>
/// <param name="UnknownColumns">Restore columns (as Table.Column) in a mapped table that the model does not map.</param>
/// <param name="MissingColumns">Model columns (as Table.Column) the restore does not have.</param>
internal sealed record InventoryResult(IReadOnlyList<string> UnknownTables, IReadOnlyList<string> UnknownColumns, IReadOnlyList<string> MissingColumns);

/// <summary>Compares the full model with the restore's catalog, column for column.</summary>
internal static class InventoryCheck
{
    public static Task<InventoryResult> CompareAsync(DbContext context, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
