namespace Csps.LegacyMigration.Reconciliation;

/// <summary>One order for the owner to check by eye, with the figures to expect.</summary>
/// <param name="Number">The CSPS order number.</param>
/// <param name="Reason">Why it was picked.</param>
/// <param name="Total">The total to expect.</param>
/// <param name="Paid">The paid amount to expect.</param>
/// <param name="Balance">The balance to expect.</param>
internal sealed record SampleOrder(string Number, string Reason, decimal Total, decimal Paid, decimal Balance);

/// <summary>Picks the mixed orders of 17 D-06. The same rows always give the same list.</summary>
internal static class SampleOrders
{
    private const int Size = 10;

    /// <summary>
    /// Picks up to 10 orders: one for each case first, then more spread evenly by legacy id. A case whose orders are all picked already is
    /// added to the reason of the first of them.
    /// </summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="orders">The figures of each legacy order.</param>
    /// <returns>The orders to check, in the order they were picked.</returns>
    public static IReadOnlyList<SampleOrder> Pick(LegacySide legacy, IReadOnlyList<OrderFigureRow> orders)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(orders);

        var dates = legacy.Orders.Where(static order => order.OrderDate is not null).ToDictionary(static order => order.OrderId, static order => order.OrderDate.GetValueOrDefault());
        var eligible = orders.Where(row => row.Number is not null && dates.ContainsKey(row.LegacyId)).OrderBy(static row => row.LegacyId).ToList();
        var discounted = legacy.Discounts.Select(static row => row.OrderId).ToHashSet();
        var paymentDeleted = legacy.Payments.Where(static row => row.IsDeleted == true).Select(static row => row.OrderId).ToHashSet();
        var spent = legacy.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).Select(static row => row.OrderId.GetValueOrDefault()).ToHashSet();
        var picks = new List<(OrderFigureRow Row, string Reason)>();

        Take("oldest", eligible.OrderBy(row => dates[row.LegacyId]).ThenBy(static row => row.LegacyId).Take(1));
        Take("newest", eligible.OrderByDescending(row => dates[row.LegacyId]).ThenByDescending(static row => row.LegacyId).Take(1));
        Take("has a discount", eligible.Where(row => discounted.Contains(row.LegacyId)));
        Take("has a deleted payment kept as a note", eligible.Where(row => paymentDeleted.Contains(row.LegacyId)));
        Take("has expenses", eligible.Where(row => spent.Contains(row.LegacyId)));
        Take("has an unpaid balance", eligible.Where(static row => row.ExpectedBalance > 0));

        var rest = eligible.Where(row => !Picked(row)).ToList();
        var wanted = Math.Min(Size - picks.Count, rest.Count);
        for (var slot = 0; slot < wanted; slot++)
        {
            // The middle of each of the equal parts of what is left.
            picks.Add((rest[((2 * slot) + 1) * rest.Count / (2 * wanted)], "spread across the list"));
        }

        return [.. picks.Select(static pick => new SampleOrder(pick.Row.Number!, pick.Reason, pick.Row.ExpectedTotal, pick.Row.ExpectedPaid, pick.Row.ExpectedBalance))];

        bool Picked(OrderFigureRow row) => picks.Exists(pick => pick.Row.LegacyId == row.LegacyId);

        void Take(string reason, IEnumerable<OrderFigureRow> fitting)
        {
            var rows = fitting.ToList();
            if (rows.Count == 0)
            {
                return;
            }

            if (rows.Find(row => !Picked(row)) is { } free)
            {
                picks.Add((free, reason));
                return;
            }

            var index = picks.FindIndex(pick => pick.Row.LegacyId == rows[0].LegacyId);
            picks[index] = (picks[index].Row, $"{picks[index].Reason}, {reason}");
        }
    }
}
