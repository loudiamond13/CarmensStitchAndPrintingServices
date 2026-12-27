using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Planning;

/// <summary>Which of the old money transfers a target holds.</summary>
internal enum TransferState
{
    /// <summary>No old transfer is there.</summary>
    None,

    /// <summary>Every old transfer is there, or the plan has none.</summary>
    All,

    /// <summary>Some are there, or not as they were imported (17 D-38).</summary>
    Some,
}

/// <summary>One money transfer of the target, as the match reads it.</summary>
/// <param name="FromUserId">The sender.</param>
/// <param name="ToUserId">The recipient.</param>
/// <param name="Amount">The amount.</param>
/// <param name="TransferDate">The business date.</param>
/// <param name="Note">The note.</param>
/// <param name="IsHandover">True for a hand-over.</param>
/// <param name="CreatedById">The creator.</param>
/// <param name="CreatedAtUtc">When it was created; for an imported transfer the old transfer date.</param>
/// <param name="UpdatedById">Who changed it last.</param>
/// <param name="UpdatedAtUtc">When it was changed last.</param>
/// <param name="IsDeleted">True once it was deleted in the app.</param>
internal sealed record StoredTransfer(
    Guid FromUserId,
    Guid ToUserId,
    decimal Amount,
    DateOnly TransferDate,
    string? Note,
    bool IsHandover,
    Guid? CreatedById,
    DateTimeOffset CreatedAtUtc,
    Guid? UpdatedById,
    DateTimeOffset? UpdatedAtUtc,
    bool IsDeleted);

/// <summary>
/// Tells whether the old money transfers are already in the target (17 D-36). A transfer has no legacy id, so its created time marks it: an
/// imported one keeps the old transfer date, which no transfer made in CSPS has. Every marked row must then be the exact twin of one old transfer.
/// </summary>
internal static class TransferPresence
{
    /// <summary>Reads every transfer of the target, deleted ones included.</summary>
    /// <param name="context">The context over the target.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The transfers.</returns>
    public static async Task<IReadOnlyList<StoredTransfer>> ReadAsync(CspsDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        return await context.MoneyTransfers.AsNoTracking().IgnoreQueryFilters()
            .Select(static row => new StoredTransfer(
                row.FromUserId,
                row.ToUserId,
                row.Amount,
                row.TransferDate,
                row.Note,
                row.IsHandover,
                row.CreatedById,
                row.CreatedAtUtc,
                row.UpdatedById,
                row.UpdatedAtUtc,
                row.DeletedAtUtc != null))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Compares the old transfers with the ones in the target, as counted sets over every value. A delete in the app writes the updater and the
    /// updated time, so these two are left out for a deleted row.
    /// </summary>
    /// <param name="planned">The transfers of the plan.</param>
    /// <param name="stored">The transfers of the target, deleted ones included.</param>
    /// <returns>None, all or some.</returns>
    public static TransferState Of(IReadOnlyCollection<MoneyTransferImport> planned, IReadOnlyCollection<StoredTransfer> stored)
    {
        ArgumentNullException.ThrowIfNull(planned);
        ArgumentNullException.ThrowIfNull(stored);

        if (planned.Count == 0)
        {
            return TransferState.All;
        }

        var times = planned.Select(static row => row.Attribution.CreatedAtUtc).ToHashSet();
        var marked = stored.Where(row => times.Contains(row.CreatedAtUtc)).ToList();
        if (marked.Count == 0)
        {
            return TransferState.None;
        }

        // Live rows go first: they match on every value, so a deleted row cannot take the old transfer of a live one.
        var left = planned.Select(AsStored).ToList();
        var matched = marked.OrderBy(static row => row.IsDeleted).All(row => Take(left, row));
        return matched && left.Count == 0 ? TransferState.All : TransferState.Some;
    }

    private static bool Take(List<StoredTransfer> left, StoredTransfer row)
    {
        var index = row.IsDeleted ? left.FindIndex(old => WithoutUpdate(old) == WithoutUpdate(row)) : left.IndexOf(row);
        if (index < 0)
        {
            return false;
        }

        left.RemoveAt(index);
        return true;
    }

    private static StoredTransfer AsStored(MoneyTransferImport row) => new(
        row.FromUserId,
        row.ToUserId,
        row.Amount,
        row.TransferDate,
        null,
        false,
        row.Attribution.CreatedById,
        row.Attribution.CreatedAtUtc,
        row.Attribution.UpdatedById,
        row.Attribution.UpdatedAtUtc,
        false);

    private static StoredTransfer WithoutUpdate(StoredTransfer row) => row with { UpdatedById = null, UpdatedAtUtc = null, IsDeleted = false };
}
