using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// Compares each order's date and status, and every item, kept payment, discount and order expense as a whole row (16 D-132), so a changed value cannot
/// hide behind an equal count and sum. Child rows carry no legacy id in the target, so they are compared as a multiset per order.
/// </summary>
internal static class OrderRowComparison
{
    private static readonly Guid CashId = OrderListSeed.PaymentMethods.Single(static row => row.Name == "Cash").Id;

    /// <summary>Compares every legacy order that is in the target.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>One line per order and kind of row that differs. A reason names the fields, never a value.</returns>
    public static List<UnexplainedLine> Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var lines = new List<UnexplainedLine>();
        var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);
        var statuses = legacy.Statuses.ToDictionary(static row => row.StatusId, static row => row.StatusName);
        var items = legacy.Items.ToLookup(static row => row.OrderId);
        var payments = legacy.Payments.Where(static row => row.IsDeleted != true).ToLookup(static row => row.OrderId);
        var discounts = legacy.Discounts.ToLookup(static row => row.OrderId);
        var expenses = legacy.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).ToLookup(static row => row.OrderId.GetValueOrDefault());

        foreach (var order in legacy.Orders.OrderBy(static order => order.OrderId))
        {
            var number = BusinessDates.ExpectedNumber(order);
            if (number is null || !byNumber.TryGetValue(number, out var target))
            {
                continue;
            }

            var reasons = new List<string?>
            {
                ManilaDate(order.OrderDate) == target.OrderDate ? null : "order date differs",
                ExpectedStatus(order, statuses) is { } status && status == target.Status ? null : "order status differs",
                Differs("item", items[order.OrderId].Select(Values), target.Items.Select(Values), "quantity", "price"),
                Differs("payment", payments[order.OrderId].Select(Values), target.Payments.Select(Values), "date", "amount", "method", "reference"),
                Differs("discount", discounts[order.OrderId].Select(Values), target.Discounts.Select(Values), "amount"),
                Differs("order expense", expenses[order.OrderId].Select(Values), target.Expenses.Select(Values), "date", "amount", "category"),
            };
            lines.AddRange(reasons.OfType<string>().Select(reason => new UnexplainedLine(ReconcileArea.OrderRows, number, reason)));
        }

        return lines;
    }

    // The compared values of each kind of row, as the legacy row calls for them and as the target stores them. The last value is the text.
    internal static object?[] Values(FullOrderItemsRow row) => [row.Quantity, Money(row.Price), Text(row.Description)];

    internal static object?[] Values(CspsItem row) => [row.Quantity, row.UnitPrice, row.Description];

    internal static object?[] Values(FullPaymentsRow row) => [ManilaDate(row.PaymentDate), Money(row.Amount), CashId, null, Text(row.PaidBy)];

    internal static object?[] Values(CspsPayment row) => [row.PaymentDate, row.Amount, row.MethodId, row.Reference, row.Note ?? string.Empty];

    internal static object?[] Values(FullDiscountsRow row) => [Money(row.Amount), Text(row.Description)];

    internal static object?[] Values(CspsDiscount row) => [row.Value, row.Reason];

    internal static object?[] Values(FullExpensesRow row) => [ManilaDate(row.SpentDate), Money(row.Amount), OrderExpenseCategory.OthersId, Text(row.Description)];

    internal static object?[] Values(CspsOrderExpense row) => [row.ExpenseDate, row.Amount, row.CategoryId, row.Description ?? string.Empty];

    // Null when both sides hold the same rows. The last value of each row is its text; a difference in text alone is reported by the text area.
    private static string? Differs(string kind, IEnumerable<object?[]> expected, IEnumerable<object?[]> stored, params string[] fields)
    {
        var left = expected.ToList();
        var right = stored.ToList();
        if (RowMultiset.Same(left, right, static row => new RowKey(row)))
        {
            return null;
        }

        var names = fields.Append("text").Where((_, index) => !RowMultiset.Same(left, right, row => new RowKey([row[index]]))).ToList();
        if (names is ["text"] && RowMultiset.Same(left, right, static row => new RowKey(row[..^1])))
        {
            return null;
        }

        return names is [] or ["text"]
            ? $"{kind} rows differ: {string.Join(", ", names.Prepend("values are on other rows"))}"
            : $"{kind} rows differ: {string.Join(", ", names)}";
    }

    // Open is Pending, In Progress is In Production and Completed is Completed; any other word has no CSPS status.
    internal static OrderStatus? ExpectedStatus(FullOrdersRow order, Dictionary<int, string?> names) =>
        order.StatusId is { } id && names.TryGetValue(id, out var name)
            ? name?.Trim().ToUpperInvariant() switch
            {
                "OPEN" => OrderStatus.Pending,
                "IN PROGRESS" => OrderStatus.InProduction,
                "COMPLETED" => OrderStatus.Completed,
                _ => null,
            }
            : null;

    private static DateOnly? ManilaDate(DateTime? stored) => stored is { } time ? BusinessDates.ManilaDate(time) : null;

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Text(string? value) => value?.Trim() ?? string.Empty;
}
