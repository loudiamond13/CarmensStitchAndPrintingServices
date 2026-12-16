namespace Csps.Legacy.Shared.Mapping;

/// <summary>Separates legacy orders that share one stored order date (15 D-05, D-42).</summary>
internal static class TieOffsets
{
    /// <summary>The offset step between orders that share a stored date.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromMilliseconds(1);

    /// <summary>
    /// Gives each order its created instant: the stored value read as UTC, plus one millisecond for each earlier order (by legacy id) that
    /// has exactly the same stored value. Orders with a date of their own get no offset. A group never reaches the next stored time: when
    /// one millisecond per order would, the step shrinks so the whole group stays below it.
    /// </summary>
    /// <param name="orders">The legacy order ids with their stored order dates.</param>
    /// <returns>The created instant of each legacy order id.</returns>
    public static IReadOnlyDictionary<int, DateTimeOffset> Assign(IEnumerable<(int LegacyId, DateTime Stored)> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        var created = new Dictionary<int, DateTimeOffset>();
        var groups = orders.GroupBy(static order => order.Stored).OrderBy(static group => group.Key).ToList();
        for (var index = 0; index < groups.Count; index++)
        {
            var tied = groups[index].OrderBy(static order => order.LegacyId).ToList();
            var step = tied.Count > 1 && index + 1 < groups.Count
                ? TimeSpan.FromTicks(Math.Min(Step.Ticks, (groups[index + 1].Key - groups[index].Key).Ticks / tied.Count))
                : Step;
            for (var position = 0; position < tied.Count; position++)
            {
                created[tied[position].LegacyId] = LegacyAttribution.AsUtc(tied[position].Stored) + (step * position);
            }
        }

        return created;
    }
}
