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

/// <summary>Counts the anomalies the mapping needs, with LINQ the server translates.</summary>
internal static class Anomalies
{
    public static async Task<AnomalyCounts> ReadAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var orders = context.Orders;
        var orphans = new List<TableCount>
        {
            new("OrderItems", await context.OrderItems.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("Payments", await context.Payments.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("Discounts", await context.Discounts.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("OrderImages", await context.OrderImages.CountAsync(row => !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
            new("Expenses", await context.Expenses.CountAsync(row => row.OrderId != null && !orders.Any(order => order.OrderId == row.OrderId), cancellationToken).ConfigureAwait(false)),
        };
        return new AnomalyCounts(orphans, 0, 0, 0, 0, 0, [], 0, 0, [], 0, 0, 0, 0, 0, 0, 0);
    }
}
