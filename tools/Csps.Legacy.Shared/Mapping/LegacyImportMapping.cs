using System.Globalization;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.Shared.Mapping;

/// <summary>
/// The approved legacy mapping (15 D-55) as pure functions: legacy rows in, an import snapshot out, with the row's "transformed" and
/// "rejected" notes. It touches no database and copies no stored legacy total (15 D-06).
/// </summary>
internal static class LegacyImportMapping
{
    private static readonly Guid CashId = OrderListSeed.PaymentMethods.Single(static row => row.Name == "Cash").Id;

    /// <summary>Maps one legacy order with its items and payments to an import snapshot.</summary>
    /// <param name="order">The legacy order row.</param>
    /// <param name="parts">The legacy rows of the order.</param>
    /// <param name="context">The people, status names and list ids.</param>
    /// <returns>The mapped order; the snapshot is null when any row is rejected.</returns>
    public static MappedOrder MapOrder(FullOrdersRow order, LegacyOrderParts parts, LegacyMappingContext context)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(context);

        var rejected = new List<RowNote>();
        var status = ReadStatus(order.StatusId, context.StatusNames);
        if (status is null)
        {
            rejected.Add(new RowNote(LegacyReasons.Orders, order.OrderId, LegacyReasons.OrderStatusUnknown));
        }

        if (order.OrderDate is not { } stored || status is null)
        {
            return new MappedOrder(order.OrderId, null, [], rejected, []);
        }

        var orderDate = LegacyDates.ToManilaDate(stored);
        var number = string.Create(CultureInfo.InvariantCulture, $"ORD-{orderDate.Year:D4}-L{order.OrderId:D4}");
        var details = new OrderDetails((order.OrderName ?? string.Empty).Trim(), null, null, null, null, orderDate, null, null);
        var items = parts.Items
            .OrderBy(static item => item.OrderItemId)
            .Select(item => new NewOrderItem(context.GarmentsProductTypeId, item.Description.Trim(), null, item.Quantity, item.Price))
            .ToList();
        var payments = parts.Payments
            .Where(static payment => payment.IsDeleted != true)
            .OrderBy(static payment => payment.PaymentId)
            .Select(payment => new NewOrderPayment(
                LegacyDates.ToManilaDate(payment.PaymentDate),
                payment.Amount,
                CashId,
                null,
                string.IsNullOrWhiteSpace(payment.PaidBy) ? null : payment.PaidBy.Trim(),
                context.People.Resolve(payment.PaidTo).UserId))
            .ToList();

        var discounts = parts.Discounts
            .OrderBy(static discount => discount.OrderDiscountId)
            .Select(discount => new NewOrderDiscount(DiscountKind.Fixed, discount.Amount, discount.Description.Trim()))
            .ToList();
        var keptExpenses = parts.Expenses
            .Where(static expense => !expense.IsCompanyExpenses && expense.SpentDate is not null)
            .OrderBy(static expense => expense.ExpenseId)
            .ToList();
        var expenses = keptExpenses
            .Select(expense => new NewOrderExpense(
                LegacyDates.ToManilaDate(expense.SpentDate!.Value),
                expense.Amount,
                OrderListSeed.OrderExpenseOthersId,
                string.IsNullOrWhiteSpace(expense.Description) ? null : expense.Description.Trim(),
                context.People.Resolve(expense.PaidBy).UserId))
            .ToList();

        var createdAt = context.OrderCreatedAt.TryGetValue(order.OrderId, out var tied) ? tied : LegacyAttribution.AsUtc(stored);
        var statusChangedAt = LegacyAttribution.StatusChangedAt(createdAt, parts);
        var snapshot = new OrderImportSnapshot(number, details, status.Value, items)
        {
            Discounts = discounts,
            Payments = payments,
            Expenses = expenses,
            StatusHistory = [new ImportedStatusChange(null, status.Value, context.People.Resolve(order.UpdatedBy).UserId, statusChangedAt)],
            Attribution = LegacyAttribution.ForOrder(order, context.People, createdAt, statusChangedAt),
            ItemAttributions = [.. parts.Items.OrderBy(static item => item.OrderItemId).Select(item => LegacyAttribution.ForItem(item, context.People, createdAt))],
            PaymentAttributions = [.. parts.Payments.Where(static payment => payment.IsDeleted != true).OrderBy(static payment => payment.PaymentId).Select(payment => LegacyAttribution.ForPayment(payment, context.People))],
            DiscountAttributions = [.. parts.Discounts.OrderBy(static discount => discount.OrderDiscountId).Select(discount => LegacyAttribution.ForDiscount(discount, context.People, createdAt))],
            ExpenseAttributions = [.. keptExpenses.Select(expense => LegacyAttribution.ForExpense(expense, expense.SpentDate!.Value, context.People))],
        };
        return new MappedOrder(order.OrderId, snapshot, [], [], []);
    }

    // Open is Pending, In Progress is In Production, Completed is Completed (OD-3); anything else is not mapped.
    private static OrderStatus? ReadStatus(int? statusId, IReadOnlyDictionary<int, string?> statusNames)
    {
        var name = statusId is { } id && statusNames.TryGetValue(id, out var found) ? found?.Trim() : null;
        if (string.Equals(name, "Open", StringComparison.OrdinalIgnoreCase))
        {
            return OrderStatus.Pending;
        }

        if (string.Equals(name, "In Progress", StringComparison.OrdinalIgnoreCase))
        {
            return OrderStatus.InProduction;
        }

        return string.Equals(name, "Completed", StringComparison.OrdinalIgnoreCase) ? OrderStatus.Completed : null;
    }
}
