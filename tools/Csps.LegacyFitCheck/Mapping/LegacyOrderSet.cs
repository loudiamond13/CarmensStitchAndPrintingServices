using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Mapping;

/// <summary>
/// The legacy orders as the 7.1 fit check reads and maps them, shared with the review verb. <see cref="Mapped"/> follows
/// <see cref="Orders"/> one for one, in legacy id order.
/// </summary>
/// <param name="Orders">Every order row, soft-deleted ones included.</param>
/// <param name="Mapped">The draft mapping of each order.</param>
/// <param name="TypeNames">The legacy order type words by id.</param>
/// <param name="StatusNames">The legacy status words by id.</param>
/// <param name="People">The people matching built from the legacy users and roles.</param>
/// <param name="Lists">The product type matches.</param>
/// <param name="Items">The order items by order id.</param>
/// <param name="Discounts">The discounts by order id.</param>
/// <param name="Payments">The payments by order id, deleted ones included.</param>
/// <param name="LinkedExpenses">Every expense that belongs to an order id, whether or not that order exists.</param>
/// <param name="Users">The legacy user rows.</param>
/// <param name="Roles">The legacy role rows.</param>
internal sealed record LegacyOrderSet(
    IReadOnlyList<LegacyOrderRow> Orders,
    IReadOnlyList<MappedOrder> Mapped,
    IReadOnlyDictionary<int, string?> TypeNames,
    IReadOnlyDictionary<int, string?> StatusNames,
    PeopleMatching People,
    ListMatches Lists,
    ILookup<int, LegacyOrderItemRow> Items,
    ILookup<int, LegacyDiscountRow> Discounts,
    ILookup<int, LegacyPaymentRow> Payments,
    IReadOnlyList<LegacyExpenseRow> LinkedExpenses,
    IReadOnlyList<LegacyUserRow> Users,
    IReadOnlyList<LegacyRoleRow> Roles)
{
    /// <summary>Reads the order tables, the lists and the people from the restore, and maps every order. Reads only.</summary>
    /// <param name="source">The read context over the restore.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The orders with their draft mapping.</returns>
    public static async Task<LegacyOrderSet> ReadAsync(LegacyDbContext source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);

        var types = await source.OrderTypes.ToDictionaryAsync(static row => row.OrderTypeId, static row => row.OrderTypeName, cancellationToken).ConfigureAwait(false);
        var statuses = await source.Statuses.ToDictionaryAsync(static row => row.StatusId, static row => row.StatusName, cancellationToken).ConfigureAwait(false);
        var orders = await source.Orders.OrderBy(static row => row.OrderId).ToListAsync(cancellationToken).ConfigureAwait(false);
        var items = (await source.OrderItems.OrderBy(static row => row.OrderItemId).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToLookup(static row => row.OrderId);

        var discounts = (await source.Discounts.OrderBy(static row => row.OrderDiscountId).ToListAsync(cancellationToken).ConfigureAwait(false)).ToLookup(static row => row.OrderId);
        var payments = (await source.Payments.OrderBy(static row => row.PaymentId).ToListAsync(cancellationToken).ConfigureAwait(false)).ToLookup(static row => row.OrderId);
        var linkedRows = await source.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId != null).OrderBy(static row => row.ExpenseId).ToListAsync(cancellationToken).ConfigureAwait(false);
        var expenses = linkedRows.ToLookup(static row => row.OrderId!.Value);

        var users = await source.Users.ToListAsync(cancellationToken).ConfigureAwait(false);
        var roles = await source.Roles.ToListAsync(cancellationToken).ConfigureAwait(false);
        var people = PeopleMatching.Build(users, roles, await source.UserRoles.ToListAsync(cancellationToken).ConfigureAwait(false));
        var typeWords = orders.Select(order => order.OrderTypeId is { } id && types.TryGetValue(id, out var word) ? word : null);
        var lists = ListMatching.ForProductTypes(typeWords);
        var mapped = orders
            .Select(order => DraftMapping.MapOrder(order, new LegacyOrderParts([.. items[order.OrderId]], [.. discounts[order.OrderId]], [.. payments[order.OrderId]], [.. expenses[order.OrderId]]), types, statuses, lists, people))
            .ToList();

        return new LegacyOrderSet(orders, mapped, types, statuses, people, lists, items, discounts, payments, linkedRows, users, roles);
    }
}
