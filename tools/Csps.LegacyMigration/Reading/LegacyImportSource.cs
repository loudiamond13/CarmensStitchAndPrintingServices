using System.Data;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Reading;

/// <summary>Everything the import reads from the legacy restore, in legacy id order.</summary>
/// <param name="Orders">Every legacy order.</param>
/// <param name="Items">Every order item.</param>
/// <param name="Payments">Every payment, deleted ones included.</param>
/// <param name="Discounts">Every discount.</param>
/// <param name="Expenses">Every expense, company and order.</param>
/// <param name="Transfers">Every money transfer (not imported, kept for the reports).</param>
/// <param name="Images">Every order image (not imported, kept for the reports).</param>
/// <param name="Users">Every legacy user.</param>
/// <param name="Roles">Every legacy role.</param>
/// <param name="UserRoles">Every legacy user-to-role link.</param>
/// <param name="StatusNames">The legacy status names by id.</param>
/// <param name="OrderTypeIds">The ids of the legacy order types. The import uses the one the most orders carry, a tie going to the lowest id (15 D-41, 16 D-69).</param>
/// <param name="StatusIdsWithCategory">The ids of the statuses that carry a category (15 D-18); null reads as none.</param>
internal sealed record LegacyImportSet(
    IReadOnlyList<FullOrdersRow> Orders,
    IReadOnlyList<FullOrderItemsRow> Items,
    IReadOnlyList<FullPaymentsRow> Payments,
    IReadOnlyList<FullDiscountsRow> Discounts,
    IReadOnlyList<FullExpensesRow> Expenses,
    IReadOnlyList<FullMoneyTransfersRow> Transfers,
    IReadOnlyList<FullOrderImagesRow> Images,
    IReadOnlyList<FullAspNetUsersRow> Users,
    IReadOnlyList<FullAspNetRolesRow> Roles,
    IReadOnlyList<FullAspNetUserRolesRow> UserRoles,
    IReadOnlyDictionary<int, string?> StatusNames,
    IReadOnlyList<int>? OrderTypeIds = null,
    IReadOnlyList<int>? StatusIdsWithCategory = null)
{
    /// <summary>Gets the company expenses (15 D-16), in legacy id order.</summary>
    public IReadOnlyList<FullExpensesRow> CompanyExpenses => [.. Expenses.Where(static expense => expense.IsCompanyExpenses)];

    /// <summary>Groups the child rows of each order, so each order finds its parts by id.</summary>
    /// <returns>The parts of each legacy order id.</returns>
    public IReadOnlyDictionary<int, LegacyOrderParts> PartsByOrder()
    {
        var items = Items.ToLookup(static row => row.OrderId);
        var payments = Payments.ToLookup(static row => row.OrderId);
        var discounts = Discounts.ToLookup(static row => row.OrderId);
        var expenses = Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).ToLookup(static row => row.OrderId.GetValueOrDefault());
        return Orders.ToDictionary(
            static order => order.OrderId,
            order => new LegacyOrderParts([.. items[order.OrderId]], [.. payments[order.OrderId]], [.. discounts[order.OrderId]], [.. expenses[order.OrderId]]));
    }
}

/// <summary>Reads the legacy restore through the read-only context. Nothing is tracked and nothing is committed.</summary>
internal static class LegacyImportSource
{
    /// <summary>Reads every table the import needs, inside one read transaction that is never committed.</summary>
    /// <param name="source">The read-only context over the restore.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The rows of the restore.</returns>
    public static async Task<LegacyImportSet> ReadAsync(DiscoveryDbContext source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);

        var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            var statuses = await source.Statuses.ToDictionaryAsync(static row => row.StatusId, static row => row.StatusName, cancellationToken).ConfigureAwait(false);
            return new LegacyImportSet(
                await source.Orders.OrderBy(static row => row.OrderId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.OrderItems.OrderBy(static row => row.OrderItemId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.Payments.OrderBy(static row => row.PaymentId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.Discounts.OrderBy(static row => row.OrderDiscountId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.Expenses.OrderBy(static row => row.ExpenseId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.MoneyTransfers.OrderBy(static row => row.MoneyTransfersId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.OrderImages.OrderBy(static row => row.ImageId).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.AspNetUsers.OrderBy(static row => row.Id).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.AspNetRoles.OrderBy(static row => row.Id).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.AspNetUserRoles.OrderBy(static row => row.UserId).ThenBy(static row => row.RoleId).ToListAsync(cancellationToken).ConfigureAwait(false),
                statuses,
                await source.OrderTypes.Select(static row => row.OrderTypeId).OrderBy(static id => id).ToListAsync(cancellationToken).ConfigureAwait(false),
                await source.Statuses.Where(static row => row.StatusCategory != null && row.StatusCategory != string.Empty).Select(static row => row.StatusId).OrderBy(static id => id).ToListAsync(cancellationToken).ConfigureAwait(false));
        }
    }
}
