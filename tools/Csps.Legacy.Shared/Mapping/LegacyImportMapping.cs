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

        var snapshot = new OrderImportSnapshot(number, details, status.Value, items) { Payments = payments };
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
