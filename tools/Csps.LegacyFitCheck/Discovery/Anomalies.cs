using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>A count of rows in one table.</summary>
internal sealed record TableCount(string Table, int Rows);

/// <summary>Counts of rows that break an expected rule. Counts only: no id, name, value or amount is held here.</summary>
internal sealed record AnomalyCounts(
    IReadOnlyList<TableCount> OrphanRows,
    int TieGroups,
    int TiedOrders,
    int OrdersWithChildAfter,
    int ChildRowsBefore,
    int DiscountsWithNoDate,
    IReadOnlyList<TableCount> DeletedRows,
    int ItemsDone,
    int CompletedWithBalance,
    IReadOnlyList<OrderTypeUse> OrderTypeUse,
    int PaymentsWithNoMethod,
    int CompanyExpenses,
    int OrderExpenses,
    int OrderExpensesWithNoOrder,
    int Transfers,
    int TransfersWithBlankSide,
    int TransfersWithSamePerson);

/// <summary>How many items and orders use one order type row. A null id is orders with no order type.</summary>
internal sealed record OrderTypeUse(int? OrderTypeId, int Items, int Orders);

/// <summary>
/// Counts the anomalies the mapping needs, with LINQ the server translates. Dates are compared as stored: a later child date is
/// any child date after the order's own stored date.
/// </summary>
internal static class Anomalies
{
    private const string CompletedStatusName = "Completed";

    public static async Task<AnomalyCounts> ReadAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var orders = context.Orders;
        var items = context.OrderItems;
        var payments = context.Payments;
        var discounts = context.Discounts;
        var expenses = context.Expenses;
        var transfers = context.MoneyTransfers;

        var orphans = new List<TableCount>
        {
            new("OrderItems", await items.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("Payments", await payments.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("Discounts", await discounts.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("OrderImages", await context.OrderImages.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("Expenses", await expenses.CountAsync(row => row.OrderId != null && !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
        };

        var ties = await orders
            .Where(order => order.OrderDate != null)
            .GroupBy(order => order.OrderDate)
            .Where(group => group.Count() > 1)
            .Select(group => group.Count())
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var ordersWithChildAfter = await orders.CountAsync(
            order => order.OrderDate != null
                && (items.Any(row => row.OrderId == order.OrderId && (row.CreatedDate > order.OrderDate || row.UpdatedDate > order.OrderDate))
                    || payments.Any(row => row.OrderId == order.OrderId && (row.PaymentDate > order.OrderDate || row.UpdatedDate > order.OrderDate))
                    || discounts.Any(row => row.OrderId == order.OrderId && (row.DiscountDate > order.OrderDate || row.UpdateDate > order.OrderDate))
                    || expenses.Any(row => row.OrderId == order.OrderId && (row.SpentDate > order.OrderDate || row.UpdatedDate > order.OrderDate))),
            cancellationToken).ConfigureAwait(false);

        // Each child's own date: created, payment, discount and spent.
        var childRowsBefore =
            await items.CountAsync(row => orders.Any(order => order.OrderId == row.OrderId && order.OrderDate > row.CreatedDate), cancellationToken).ConfigureAwait(false)
            + await payments.CountAsync(row => orders.Any(order => order.OrderId == row.OrderId && order.OrderDate > row.PaymentDate), cancellationToken).ConfigureAwait(false)
            + await discounts.CountAsync(row => orders.Any(order => order.OrderId == row.OrderId && order.OrderDate > row.DiscountDate), cancellationToken).ConfigureAwait(false)
            + await expenses.CountAsync(row => orders.Any(order => order.OrderId == row.OrderId && order.OrderDate > row.SpentDate), cancellationToken).ConfigureAwait(false);

        // Only the tables with a deleted flag in the model; a test fails when the model gains another.
        var deleted = new List<TableCount>
        {
            new("Orders", await orders.CountAsync(order => order.IsDeleted == true, cancellationToken).ConfigureAwait(false)),
            new("Payments", await payments.CountAsync(row => row.IsDeleted == true, cancellationToken).ConfigureAwait(false)),
        };

        var statuses = context.Statuses;
        return new AnomalyCounts(
            orphans,
            ties.Count,
            ties.Sum(),
            ordersWithChildAfter,
            childRowsBefore,
            await discounts.CountAsync(row => row.DiscountDate == null, cancellationToken).ConfigureAwait(false),
            deleted,
            await items.CountAsync(row => row.IsDone == true, cancellationToken).ConfigureAwait(false),
            await orders.CountAsync(order => order.TotalBalance > 0 && statuses.Any(status => status.StatusId == order.StatusId && status.StatusName == CompletedStatusName), cancellationToken).ConfigureAwait(false),
            await OrderTypeUseAsync(context, cancellationToken).ConfigureAwait(false),
            await payments.CountAsync(row => row.IsDeleted != true, cancellationToken).ConfigureAwait(false),
            await expenses.CountAsync(row => row.IsCompanyExpenses, cancellationToken).ConfigureAwait(false),
            await expenses.CountAsync(row => !row.IsCompanyExpenses, cancellationToken).ConfigureAwait(false),
            await expenses.CountAsync(row => !row.IsCompanyExpenses && row.OrderId == null, cancellationToken).ConfigureAwait(false),
            await transfers.CountAsync(cancellationToken).ConfigureAwait(false),
            await transfers.CountAsync(row => row.TransferFrom.Trim() == string.Empty || row.TransferTo.Trim() == string.Empty, cancellationToken).ConfigureAwait(false),
            await transfers.CountAsync(row => row.TransferFrom.Trim() != string.Empty && row.TransferFrom.Trim() == row.TransferTo.Trim(), cancellationToken).ConfigureAwait(false));
    }

    // Every order type row is listed, used or not, then orders with no type last. Ids only: the type names are never read.
    private static async Task<IReadOnlyList<OrderTypeUse>> OrderTypeUseAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        var orders = context.Orders;
        var typeIds = await context.OrderTypes.Select(type => type.OrderTypeId).ToListAsync(cancellationToken).ConfigureAwait(false);
        var itemCounts = await context.OrderItems
            .Join(orders, item => item.OrderId, order => order.OrderId, (item, order) => order.OrderTypeId)
            .GroupBy(typeId => typeId)
            .Select(group => new { TypeId = group.Key, Rows = group.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var orderCounts = await orders
            .GroupBy(order => order.OrderTypeId)
            .Select(group => new { TypeId = group.Key, Rows = group.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var ids = typeIds
            .Concat(itemCounts.Select(count => count.TypeId).OfType<int>())
            .Concat(orderCounts.Select(count => count.TypeId).OfType<int>())
            .Distinct()
            .Order()
            .Select(static id => (int?)id)
            .ToList();
        if (itemCounts.Any(static count => count.TypeId is null) || orderCounts.Any(static count => count.TypeId is null))
        {
            ids.Add(null);
        }

        return [.. ids.Select(id => new OrderTypeUse(
            id,
            itemCounts.Where(count => count.TypeId == id).Sum(static count => count.Rows),
            orderCounts.Where(count => count.TypeId == id).Sum(static count => count.Rows)))];
    }
}
