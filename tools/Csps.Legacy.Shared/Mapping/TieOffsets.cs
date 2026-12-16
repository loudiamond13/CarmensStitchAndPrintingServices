namespace Csps.Legacy.Shared.Mapping;

/// <summary>Separates legacy orders that share one stored order date (15 D-05, D-42).</summary>
internal static class TieOffsets
{
    /// <summary>The offset step between orders that share a stored date.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromMilliseconds(1);

    /// <summary>
    /// Gives each order its created instant: the stored value read as UTC, plus one millisecond for each earlier order (by legacy id) that
    /// has exactly the same stored value. Orders with a date of their own get no offset.
    /// </summary>
    /// <param name="orders">The legacy order ids with their stored order dates.</param>
    /// <returns>The created instant of each legacy order id.</returns>
    public static IReadOnlyDictionary<int, DateTimeOffset> Assign(IEnumerable<(int LegacyId, DateTime Stored)> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        var created = new Dictionary<int, DateTimeOffset>();
        foreach (var tied in orders.GroupBy(static order => order.Stored))
        {
            var step = 0;
            foreach (var order in tied.OrderBy(static order => order.LegacyId))
            {
                created[order.LegacyId] = LegacyAttribution.AsUtc(order.Stored) + (Step * step);
                step++;
            }
        }

        return created;
    }
}
