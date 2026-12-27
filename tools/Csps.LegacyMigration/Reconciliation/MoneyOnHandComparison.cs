using Csps.Domain.Identity;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>What the money on hand check compared and found.</summary>
/// <param name="People">Each person compared, in account id order.</param>
/// <param name="Lines">One line for each person whose figures differ, and one for each refund on an imported order.</param>
internal sealed record MoneyOnHandCheck(IReadOnlyList<PersonMoney> People, IReadOnlyList<UnexplainedLine> Lines);

/// <summary>
/// Compares each person's money on hand with the old data (17 D-33, D-36). Both sides are added up here from their own rows. A removed payment,
/// a removed transfer, a removed company expense and the money of a deleted order do not count, as on the money page of the site. The site also takes
/// off the refunds a person handed back. The import makes none, so any refund on an imported order is a difference and is left out of the figures.
/// </summary>
internal static class MoneyOnHandComparison
{
    private const string MatchedSubject = "one matched person";
    private const string UnmatchedSubject = "one account with no old user";
    private const string RefundReason = "money on hand: a refund was handed back";

    private static readonly MoneyFigures Nothing = new(0m, 0m, 0m, 0m);

    /// <summary>Compares the figures of every matched person, and of every other account that holds imported money.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>The people and the lines. A line names the figures or the order of a refund, never the person or an amount.</returns>
    public static MoneyOnHandCheck Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var lookup = new LegacyPersonLookup(legacy.Users, csps.Staff);
        var expected = Totals(Expected(legacy, lookup));
        var stored = Totals(Stored(csps));
        var people = new List<PersonMoney>();
        var lines = new List<UnexplainedLine>();
        foreach (var id in lookup.Accounts.Union(stored.Keys).Order())
        {
            var found = stored.GetValueOrDefault(id, Nothing);
            var person = new PersonMoney(id, found.Received, found.Paid, found.TransfersIn, found.TransfersOut, expected.GetValueOrDefault(id, Nothing));
            people.Add(person);
            AttributionComparison.Report(lines, ReconcileArea.MoneyOnHand, lookup.Accounts.Contains(id) ? MatchedSubject : UnmatchedSubject, "money on hand", person.Checks);
        }

        lines.AddRange(csps.Orders.SelectMany(static order => Enumerable.Repeat(new UnexplainedLine(ReconcileArea.MoneyOnHand, order.Number, RefundReason), order.RefundCount)));
        return new MoneyOnHandCheck(people, lines);
    }

    private static IEnumerable<(Guid Person, MoneyFigures Part)> Expected(LegacySide legacy, LegacyPersonLookup people)
    {
        var deleted = legacy.Orders.Where(static order => order.IsDeleted == true).Select(static order => order.OrderId).ToHashSet();
        return legacy.Payments.Where(row => row.IsDeleted != true && !deleted.Contains(row.OrderId)).Select(row => Received(people.IdFor(row.PaidTo), row.Amount))
            .Concat(legacy.Expenses.Where(row => row.IsCompanyExpenses || row.OrderId is not { } order || !deleted.Contains(order)).Select(row => Paid(people.IdFor(row.PaidBy), row.Amount)))
            .Concat(legacy.Transfers.SelectMany(row => Moved(people.IdFor(row.TransferFrom), people.IdFor(row.TransferTo), row.TransferAmount)));
    }

    private static IEnumerable<(Guid Person, MoneyFigures Part)> Stored(CspsSide csps)
    {
        var orders = csps.Orders.Where(static order => !order.Deleted).ToList();
        return orders.SelectMany(static order => order.Payments).Select(static row => Received(row.ReceivedByUserId, row.Amount))
            .Concat(orders.SelectMany(static order => order.Expenses).Select(static row => Paid(row.PaidByUserId, row.Amount)))
            .Concat(csps.CompanyExpenses.Where(static row => !row.Deleted).Select(static row => Paid(row.PaidByUserId, row.Amount)))
            .Concat(csps.Transfers.Where(static row => !row.Deleted).SelectMany(static row => Moved(row.FromUserId, row.ToUserId, row.Amount)));
    }

    private static (Guid Person, MoneyFigures Part) Received(Guid person, decimal amount) => (person, Nothing with { Received = amount });

    private static (Guid Person, MoneyFigures Part) Paid(Guid person, decimal amount) => (person, Nothing with { Paid = amount });

    private static (Guid Person, MoneyFigures Part)[] Moved(Guid from, Guid to, decimal amount) =>
        [(from, Nothing with { TransfersOut = amount }), (to, Nothing with { TransfersIn = amount })];

    // The Legacy holder is nobody's money page, and an empty id is reported under Attribution.
    private static Dictionary<Guid, MoneyFigures> Totals(IEnumerable<(Guid Person, MoneyFigures Part)> parts) =>
        parts.Where(static part => part.Person != Guid.Empty && part.Person != LegacyHolder.Id)
            .GroupBy(static part => part.Person, static part => part.Part)
            .ToDictionary(static person => person.Key, static person => person.Aggregate(Nothing, Add));

    private static MoneyFigures Add(MoneyFigures sum, MoneyFigures part) =>
        new(sum.Received + part.Received, sum.Paid + part.Paid, sum.TransfersIn + part.TransfersIn, sum.TransfersOut + part.TransfersOut);
}
