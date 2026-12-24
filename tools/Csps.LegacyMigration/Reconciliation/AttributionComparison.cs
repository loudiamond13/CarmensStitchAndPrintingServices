using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>What the people and times check compared and found.</summary>
/// <param name="Compared">How many records it compared.</param>
/// <param name="Lines">One line per record that differs.</param>
internal sealed record AttributionCheck(int Compared, IReadOnlyList<UnexplainedLine> Lines);

/// <summary>
/// Compares who each imported record is credited to, and when (D-07). The expected values come from the raw legacy rows and the approved rules.
/// Times are compared exactly. No difference has an explained class.
/// </summary>
internal static class AttributionComparison
{
    private static readonly TimeSpan TieStep = TimeSpan.FromMilliseconds(1);

    /// <summary>Compares the people and times of every legacy order that is in the target.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>The number of orders compared and, per order, one line for its own fields and one for its status history. A reason names the fields, never a value.</returns>
    public static AttributionCheck Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var people = new LegacyPersonLookup(legacy.Users, csps.Staff);
        var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);
        var createdTimes = CreatedTimes(legacy.Orders);
        var statuses = legacy.Statuses.ToDictionary(static row => row.StatusId, static row => row.StatusName);
        var items = legacy.Items.ToLookup(static row => row.OrderId);
        var payments = legacy.Payments.Where(static row => row.IsDeleted != true).ToLookup(static row => row.OrderId);
        var discounts = legacy.Discounts.ToLookup(static row => row.OrderId);
        var expenses = legacy.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).ToLookup(static row => row.OrderId.GetValueOrDefault());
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
            var created = createdTimes[order.OrderId];
            var statusChanged = Latest(
                created,
                items[order.OrderId].SelectMany(static row => new[] { row.CreatedDate, row.UpdatedDate })
                    .Concat(payments[order.OrderId].SelectMany(static row => new DateTime?[] { row.PaymentDate, row.UpdatedDate }))
                    .Concat(discounts[order.OrderId].Select(static row => row.UpdateDate))
                    .Concat(expenses[order.OrderId].SelectMany(static row => new[] { row.SpentDate, row.UpdatedDate })));
            // A named updater changed the order when its status last changed; with no name the order was never changed.
            Guid? updatedBy = string.IsNullOrWhiteSpace(order.UpdatedBy) ? null : people.IdFor(order.UpdatedBy);

            Report(
                lines,
                number,
                "order",
                (target.CreatedById == people.IdFor(order.CreatedBy), "created by"),
                (target.CreatedAtUtc == created, "created time"),
                (target.UpdatedById == updatedBy, "last changed by"),
                (target.UpdatedAtUtc == (updatedBy is null ? null : statusChanged), "last changed time"),
                (target.StatusChangedAtUtc == statusChanged, "status-changed time"));

            // The history holds one row, from nothing to the legacy status, by the updater or else the holder (D-14).
            if (target.StatusChanges is [var history])
            {
                Report(
                    lines,
                    number,
                    "status history",
                    (history.FromStatus is null, "from status"),
                    (history.ToStatus == OrderRowComparison.ExpectedStatus(order, statuses), "to status"),
                    (history.ChangedById == people.IdFor(order.UpdatedBy), "person"),
                    (history.ChangedAtUtc == statusChanged, "time"));
            }
            else
            {
                Report(lines, number, "status history", (false, "row count"));
            }
        }

        return new AttributionCheck(compared, lines);
    }

    // Orders that share a stored time are stepped apart in legacy id order. The step shrinks so that the group stays below the next stored time.
    private static Dictionary<int, DateTimeOffset> CreatedTimes(IEnumerable<FullOrdersRow> orders)
    {
        var groups = orders.Where(static order => order.OrderDate is not null)
            .GroupBy(static order => order.OrderDate.GetValueOrDefault())
            .OrderBy(static group => group.Key)
            .ToList();
        var created = new Dictionary<int, DateTimeOffset>();
        for (var index = 0; index < groups.Count; index++)
        {
            var tied = groups[index].OrderBy(static order => order.OrderId).ToList();
            var step = index + 1 < groups.Count
                ? Math.Min(TieStep.Ticks, (groups[index + 1].Key - groups[index].Key).Ticks / tied.Count)
                : TieStep.Ticks;
            for (var position = 0; position < tied.Count; position++)
            {
                created[tied[position].OrderId] = AsUtc(groups[index].Key).AddTicks(step * position);
            }
        }

        return created;
    }

    // The latest of the order's created time and the stored times of its parts.
    private static DateTimeOffset Latest(DateTimeOffset created, IEnumerable<DateTime?> stored) =>
        stored.OfType<DateTime>().Select(AsUtc).Aggregate(created, static (latest, time) => time > latest ? time : latest);

    // A stored legacy time is read as UTC, with its milliseconds.
    private static DateTimeOffset AsUtc(DateTime stored) => new(DateTime.SpecifyKind(stored, DateTimeKind.Utc));

    // One line that names every field of the record that does not match; none when all match.
    private static void Report(List<UnexplainedLine> lines, string subject, string record, params (bool Matches, string Field)[] checks)
    {
        var fields = checks.Where(static check => !check.Matches).Select(static check => check.Field).ToList();
        if (fields.Count > 0)
        {
            lines.Add(new UnexplainedLine(ReconcileArea.PeopleAndTimes, subject, $"{record}: {string.Join(", ", fields)} {(fields.Count == 1 ? "differs" : "differ")}"));
        }
    }
}
