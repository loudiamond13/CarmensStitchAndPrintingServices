namespace Csps.LegacyMigration.Reconciliation;

/// <summary>What the people and times check compared and found.</summary>
/// <param name="Compared">How many records it compared.</param>
/// <param name="Lines">One line per record that differs.</param>
internal sealed record AttributionCheck(int Compared, IReadOnlyList<UnexplainedLine> Lines);

/// <summary>
/// Compares who each imported record is credited to (D-07). The expected person comes from the raw legacy rows and the approved people rules.
/// No difference has an explained class.
/// </summary>
internal static class AttributionComparison
{
    /// <summary>Compares the creator of every legacy order that is in the target.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>The number of orders compared and one line per difference. A reason names the field, never a value.</returns>
    public static AttributionCheck Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var people = new LegacyPersonLookup(legacy.Users, csps.Staff);
        var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);
        var lines = new List<UnexplainedLine>();
        var compared = 0;

        foreach (var order in legacy.Orders.OrderBy(static order => order.OrderId))
        {
            var number = BusinessDates.ExpectedNumber(order);
            if (number is null || !byNumber.TryGetValue(number, out var target))
            {
                continue;
            }

            compared++;
            if (target.CreatedById != people.IdFor(order.CreatedBy))
            {
                lines.Add(new UnexplainedLine(ReconcileArea.PeopleAndTimes, number, "order: created by differs"));
            }
        }

        return new AttributionCheck(compared, lines);
    }
}
