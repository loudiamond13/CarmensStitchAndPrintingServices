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
    /// <summary>Picks up to 10 orders.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="orders">The figures of each legacy order.</param>
    /// <returns>The orders to check, in the order they were picked.</returns>
    public static IReadOnlyList<SampleOrder> Pick(LegacySide legacy, IReadOnlyList<OrderFigureRow> orders)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(orders);

        return [];
    }
}
