using System.Globalization;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>What the people and times check compared and found.</summary>
/// <param name="Compared">How many records it compared.</param>
/// <param name="Lines">The lines for the records that differ.</param>
internal sealed record AttributionCheck(int Compared, IReadOnlyList<UnexplainedLine> Lines);

/// <summary>
/// Compares who each imported record is credited to, and when (D-07). The expected values come from the raw legacy rows and the approved rules.
/// Times are compared exactly. No difference has an explained class.
/// </summary>
internal static class AttributionComparison
{
    private static readonly TimeSpan TieStep = TimeSpan.FromMilliseconds(1);
    private static readonly string[] StampFields = ["created by", "created time", "last changed by", "last changed time"];
    private static readonly string[] PaymentFields = [.. StampFields, "received by"];
    private static readonly string[] ExpenseFields = [.. StampFields, "paid by"];

    /// <summary>Compares the people and times of every legacy order that is in the target, of the rows inside it, and of every company expense.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>
    /// The number of records compared and, per order, one line for its own fields, one for its status history and one for each kind of row,
    /// then one per company expense. A reason names the fields, never a value.
    /// </returns>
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

            compared += CompareRows(
                lines,
                number,
                "item",
                [.. items[order.OrderId].Select(row => new ChildRow(
                    OrderRowComparison.Values(row),
                    Stamps(people, people.IdFor(row.CreatedBy), row.CreatedDate is { } date ? AsUtc(date) : created, row.UpdatedBy, row.UpdatedDate)))],
                [.. target.Items.Select(static row => new ChildRow(OrderRowComparison.Values(row), [row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc]))],
                StampFields);
            compared += CompareRows(
                lines,
                number,
                "payment",
                [.. payments[order.OrderId].Select(row => new ChildRow(
                    OrderRowComparison.Values(row),
                    [.. Stamps(people, people.IdFor(row.CreatedBy), AsUtc(row.PaymentDate), row.UpdatedBy, row.UpdatedDate), people.IdFor(row.PaidTo)]))],
                [.. target.Payments.Select(static row => new ChildRow(OrderRowComparison.Values(row), [row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, row.ReceivedByUserId]))],
                PaymentFields);
            compared += CompareRows(
                lines,
                number,
                "discount",
                [.. discounts[order.OrderId].Select(row => new ChildRow(
                    OrderRowComparison.Values(row),
                    Stamps(people, LegacyHolder.Id, row.DiscountDate is { } date ? AsUtc(date) : created, row.UpdatedBy, row.UpdateDate)))],
                [.. target.Discounts.Select(static row => new ChildRow(OrderRowComparison.Values(row), [row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc]))],
                StampFields);
            compared += CompareRows(
                lines,
                number,
                "order expense",
                [.. expenses[order.OrderId].Select(row => new ChildRow(OrderRowComparison.Values(row), ExpenseStamps(people, row)))],
                [.. target.Expenses.Select(static row => new ChildRow(OrderRowComparison.Values(row), [row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, row.PaidByUserId]))],
                ExpenseFields);
        }

        compared += CompareCompanyExpenses(lines, people, legacy, csps);
        return new AttributionCheck(compared, lines);
    }

    // The rows of one kind in one order, which carry no legacy id in the target. A count that differs is left to the count check.
    private static int CompareRows(List<UnexplainedLine> lines, string number, string kind, List<ChildRow> expected, List<ChildRow> stored, string[] fields)
    {
        if (expected.Count != stored.Count)
        {
            return 0;
        }

        var names = fields.Where((_, index) => !RowMultiset.Same(expected, stored, row => new RowKey([row.People[index]]))).ToList();
        // Each person and time is there, but on another row. Without the text too, so that rows which differ only in text still show it.
        if (names.Count == 0 && (PeopleMoved(expected, stored, static row => row.Values[..^1]) || PeopleMoved(expected, stored, static row => row.Values)))
        {
            names.Add("values are on other rows");
        }

        if (names.Count > 0)
        {
            lines.Add(new UnexplainedLine(ReconcileArea.PeopleAndTimes, number, $"{kind} rows differ: {string.Join(", ", names)}"));
        }

        return expected.Count;
    }

    // Company expenses carry their legacy id, so they are compared field by field. An id on one side only is left to the company expense check.
    private static int CompareCompanyExpenses(List<UnexplainedLine> lines, LegacyPersonLookup people, LegacySide legacy, CspsSide csps)
    {
        var stored = csps.CompanyExpenses.ToLookup(static expense => expense.LegacyId);
        var compared = 0;
        foreach (var row in legacy.Expenses.Where(static row => row.IsCompanyExpenses).OrderBy(static row => row.ExpenseId))
        {
            var expected = ExpenseStamps(people, row);
            foreach (var target in stored[row.ExpenseId])
            {
                compared++;
                object?[] found = [target.CreatedById, target.CreatedAtUtc, target.UpdatedById, target.UpdatedAtUtc, target.PaidByUserId];
                Report(
                    lines,
                    string.Create(CultureInfo.InvariantCulture, $"Company expense {row.ExpenseId}"),
                    "company expense",
                    [.. ExpenseFields.Select((field, index) => (Equals(expected[index], found[index]), field))]);
            }
        }

        return compared;
    }

    // True when the two sides agree on the values but not on the values together with the people and times.
    private static bool PeopleMoved(List<ChildRow> expected, List<ChildRow> stored, Func<ChildRow, object?[]> values) =>
        RowMultiset.Same(expected, stored, row => new RowKey(values(row)))
        && !RowMultiset.Same(expected, stored, row => new RowKey([.. values(row), .. row.People]));

    // Who and when for one row: created by, created time, last changed by and last changed time (16 D-36).
    // A name with no time takes the row's created time, a time with no name takes the holder, and neither means no last change.
    internal static object?[] Stamps(LegacyPersonLookup people, Guid createdBy, DateTimeOffset? createdAt, string? updatedBy, DateTime? updatedDate)
    {
        var named = !string.IsNullOrWhiteSpace(updatedBy);
        Guid? updater = named ? people.IdFor(updatedBy) : updatedDate is null ? null : LegacyHolder.Id;
        DateTimeOffset? updatedAt = updatedDate is { } time ? AsUtc(time) : named ? createdAt : null;
        return [createdBy, createdAt, updater, updatedAt];
    }

    // An expense is made by the holder at its spent date, and paid by the person it names. With no spent date no created time can be right.
    private static object?[] ExpenseStamps(LegacyPersonLookup people, FullExpensesRow row) =>
        [.. Stamps(people, LegacyHolder.Id, row.SpentDate is { } spent ? AsUtc(spent) : null, row.UpdatedBy, row.UpdatedDate), people.IdFor(row.PaidBy)];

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
    internal static DateTimeOffset AsUtc(DateTime stored) => new(DateTime.SpecifyKind(stored, DateTimeKind.Utc));

    // One line that names every field of the record that does not match; none when all match.
    private static void Report(List<UnexplainedLine> lines, string subject, string record, params (bool Matches, string Field)[] checks) =>
        Report(lines, ReconcileArea.PeopleAndTimes, subject, record, checks);

    internal static void Report(List<UnexplainedLine> lines, string area, string subject, string record, (bool Matches, string Field)[] checks)
    {
        var fields = checks.Where(static check => !check.Matches).Select(static check => check.Field).ToList();
        if (fields.Count > 0)
        {
            lines.Add(new UnexplainedLine(area, subject, $"{record}: {string.Join(", ", fields)} {(fields.Count == 1 ? "differs" : "differ")}"));
        }
    }

    // One row inside an order: the values the row check compares, with the text last, and its people and times.
    private sealed record ChildRow(object?[] Values, object?[] People);
}
