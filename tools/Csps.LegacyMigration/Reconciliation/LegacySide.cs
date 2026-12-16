using System.Data;
using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// The legacy restore as the reconciler sees it: the raw rows the figures come from, and counts for the tables whose rows are not needed.
/// User, transfer and image rows are only counted, so no secret column and no name is ever read into memory.
/// </summary>
/// <param name="Orders">Every legacy order.</param>
/// <param name="Items">Every order item.</param>
/// <param name="Payments">Every payment, deleted ones included.</param>
/// <param name="Discounts">Every discount.</param>
/// <param name="Expenses">Every expense, company and order.</param>
/// <param name="OrderTypeIds">The id of every legacy order type.</param>
/// <param name="TransferCount">How many money transfers there are.</param>
/// <param name="ImageCount">How many order images there are.</param>
/// <param name="UserCount">How many user accounts there are.</param>
/// <param name="StatusCategoryCount">How many statuses carry a category.</param>
internal sealed record LegacySide(
    IReadOnlyList<FullOrdersRow> Orders,
    IReadOnlyList<FullOrderItemsRow> Items,
    IReadOnlyList<FullPaymentsRow> Payments,
    IReadOnlyList<FullDiscountsRow> Discounts,
    IReadOnlyList<FullExpensesRow> Expenses,
    IReadOnlyList<int> OrderTypeIds,
    int TransferCount,
    int ImageCount,
    int UserCount,
    int StatusCategoryCount)
{
    /// <summary>Gets a restore with nothing in it.</summary>
    public static LegacySide Empty { get; } = new([], [], [], [], [], [], 0, 0, 0, 0);

    /// <summary>Reads the restore through the read-only context, in one read-uncommitted transaction that is never committed.</summary>
    /// <param name="connectionString">The legacy restore.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The raw rows and counts.</returns>
    public static async Task<LegacySide> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(connectionString);
        await using (source.ConfigureAwait(false))
        {
            var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadUncommitted, cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                return new LegacySide(
                    await source.Orders.OrderBy(static row => row.OrderId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.OrderItems.OrderBy(static row => row.OrderItemId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.Payments.OrderBy(static row => row.PaymentId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.Discounts.OrderBy(static row => row.OrderDiscountId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.Expenses.OrderBy(static row => row.ExpenseId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.OrderTypes.OrderBy(static row => row.OrderTypeId).Select(static row => row.OrderTypeId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.MoneyTransfers.CountAsync(cancellationToken).ConfigureAwait(false),
                    await source.OrderImages.CountAsync(cancellationToken).ConfigureAwait(false),
                    await source.AspNetUsers.CountAsync(cancellationToken).ConfigureAwait(false),
                    await source.Statuses.CountAsync(static row => row.StatusCategory != null && row.StatusCategory != string.Empty, cancellationToken).ConfigureAwait(false));
            }
        }
    }
}
