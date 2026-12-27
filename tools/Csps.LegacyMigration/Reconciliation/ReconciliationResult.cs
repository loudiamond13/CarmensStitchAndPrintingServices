using System.Globalization;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>The fixed names of the entities the reconciler counts.</summary>
internal static class ReconcileEntity
{
    public const string Orders = "Orders";
    public const string OrderItems = "Order items";
    public const string Payments = "Payments";
    public const string Discounts = "Discounts";
    public const string OrderExpenses = "Order expenses";
    public const string CompanyExpenses = "Company expenses";
    public const string Transfers = "Money transfers";
    public const string Images = "Order images";
    public const string Users = "User accounts";
    public const string OrderTypes = "Order types";
    public const string ItemDoneFlags = "Item done flags";
    public const string StatusCategories = "Status categories";
}

/// <summary>The fixed names of the areas an unexplained line can name. They are printed in the reports, so the summary treats each as one of its own words.</summary>
internal static class ReconcileArea
{
    public const string Counts = "Counts";
    public const string Sums = "Sums";
    public const string OrderFigures = "Order figures";
    public const string ExtraOrders = "Extra orders";
    public const string Attribution = "Attribution";
    public const string CompanyExpenses = "Company expenses";
    public const string Text = "Text";
    public const string OrderTypes = "Order types";
    public const string OrderRows = "Order rows";
    public const string PeopleAndTimes = "People and times";
    public const string Transfers = "Money transfers";
    public const string MoneyOnHand = "Money on hand";

    /// <summary>Gets every area name.</summary>
    public static IReadOnlyList<string> All { get; } = [Counts, Sums, OrderFigures, ExtraOrders, Attribution, CompanyExpenses, Text, OrderTypes, OrderRows, PeopleAndTimes, Transfers, MoneyOnHand];
}

/// <summary>The fixed names of the sums the reconciler compares.</summary>
internal static class ReconcileSum
{
    public const string Items = "Items";
    public const string PaymentsKept = "Payments kept";
    public const string Discounts = "Discounts";
    public const string OrderExpenses = "Order expenses";
    public const string CompanyExpenses = "Company expenses";
    public const string Transfers = "Money transfers";
}

/// <summary>One entity's counts. A line with no CSPS side is "by design, not measured".</summary>
/// <param name="Entity">The entity name.</param>
/// <param name="Legacy">The legacy count.</param>
/// <param name="Csps">The count in the target, 0 when the entity is not measured.</param>
/// <param name="Measured">False when the target has no side to count.</param>
/// <param name="ExplainedClass">The class that explains part of the difference, if any.</param>
/// <param name="ExplainedCount">How many legacy rows the class accounts for.</param>
internal sealed record EntityLine(string Entity, int Legacy, int Csps, bool Measured, ExplainedClass? ExplainedClass, int ExplainedCount)
{
    /// <summary>Gets what no class accounts for: the legacy count less the explained rows less the target count.</summary>
    public int Unexplained => Measured ? Math.Abs(Legacy - ExplainedCount - Csps) : 0;
}

/// <summary>One sum, compared. The figures stay in memory for the private report and are never printed.</summary>
/// <param name="Name">The sum name.</param>
/// <param name="Legacy">The sum computed from the raw legacy rows.</param>
/// <param name="Csps">The sum read from the target.</param>
internal sealed record SumLine(string Name, decimal Legacy, decimal Csps)
{
    /// <summary>Gets a value indicating whether the two sums are equal.</summary>
    public bool Matches => Legacy == Csps;
}

/// <summary>
/// One legacy order's figures on every side. The legacy figures are the stored ones; the CSPS figures are the stored columns. The expected
/// figures are computed from the raw rows, and the recomputed ones from the CSPS child rows. A null CSPS figure means the order is missing.
/// </summary>
/// <param name="LegacyId">The legacy order id.</param>
/// <param name="Number">The CSPS number the order should have, or null when the legacy order has no date.</param>
/// <param name="LegacyTotal">The stored legacy total, or null when none is stored.</param>
/// <param name="LegacyPaid">The stored legacy paid amount.</param>
/// <param name="LegacyBalance">The stored legacy balance.</param>
/// <param name="ExpectedTotal">The total computed from the raw rows.</param>
/// <param name="ExpectedPaid">The paid amount computed from the raw rows.</param>
/// <param name="ExpectedBalance">The balance computed from the raw rows.</param>
/// <param name="CspsTotal">The stored CSPS total.</param>
/// <param name="CspsPaid">The stored CSPS paid total.</param>
/// <param name="CspsBalance">The stored CSPS balance.</param>
/// <param name="RecomputedTotal">The CSPS total recomputed from its child rows.</param>
/// <param name="RecomputedPaid">The CSPS paid total recomputed from its child rows.</param>
/// <param name="RecomputedBalance">The CSPS balance recomputed from its child rows.</param>
/// <param name="Differences">The names of the figures that differ, empty when the order matches.</param>
internal sealed record OrderFigureRow(
    int LegacyId,
    string? Number,
    decimal? LegacyTotal,
    decimal LegacyPaid,
    decimal LegacyBalance,
    decimal ExpectedTotal,
    decimal ExpectedPaid,
    decimal ExpectedBalance,
    decimal? CspsTotal,
    decimal? CspsPaid,
    decimal? CspsBalance,
    decimal? RecomputedTotal,
    decimal? RecomputedPaid,
    decimal? RecomputedBalance,
    IReadOnlyList<string> Differences)
{
    /// <summary>Gets a value indicating whether every figure agrees.</summary>
    public bool Matches => Differences.Count == 0;
}

/// <summary>A migrated record with no receiver, payer or creator (SC6, SC7).</summary>
/// <param name="Kind">Which attribution is missing, for example "Payment received by".</param>
/// <param name="Record">The order number, or the legacy id of a company expense or a transfer.</param>
internal sealed record AttributionGap(string Kind, string Record);

/// <summary>The figures that make one person's money on hand.</summary>
/// <param name="Received">The payments the person received.</param>
/// <param name="Paid">The order and company expenses the person paid.</param>
/// <param name="TransfersIn">The transfers sent to the person.</param>
/// <param name="TransfersOut">The transfers the person sent.</param>
internal sealed record MoneyFigures(decimal Received, decimal Paid, decimal TransfersIn, decimal TransfersOut);

/// <summary>One person's money on hand from the imported records (17 D-33, D-36), as CSPS holds it. No name, only the account id.</summary>
/// <param name="UserId">The staff account id.</param>
/// <param name="Received">The payments the person received.</param>
/// <param name="Paid">The order and company expenses the person paid.</param>
/// <param name="TransfersIn">The transfers sent to the person.</param>
/// <param name="TransfersOut">The transfers the person sent.</param>
/// <param name="Expected">The same figures, worked out from the old data.</param>
internal sealed record PersonMoney(Guid UserId, decimal Received, decimal Paid, decimal TransfersIn, decimal TransfersOut, MoneyFigures Expected)
{
    /// <summary>Gets the change: received less paid, plus transfers in, less transfers out.</summary>
    public decimal Change => Received - Paid + TransfersIn - TransfersOut;

    /// <summary>Gets each figure by name, with whether it is the same as in the old data.</summary>
    public (bool Matches, string Figure)[] Checks =>
    [
        (Received == Expected.Received, "received"),
        (Paid == Expected.Paid, "paid"),
        (TransfersIn == Expected.TransfersIn, "transfers in"),
        (TransfersOut == Expected.TransfersOut, "transfers out"),
    ];

    /// <summary>Gets the names of the figures that differ, empty when all are the same.</summary>
    public IReadOnlyList<string> Differences => [.. Checks.Where(static check => !check.Matches).Select(static check => check.Figure)];
}

/// <summary>How many money values of one entity were stored at more than two decimals, and how many of those rounding changed (16 D-47).</summary>
/// <param name="Entity">The entity name.</param>
/// <param name="Normalized">The values whose extra decimals were all zero.</param>
/// <param name="Changed">The values rounding to two decimals would change.</param>
/// <param name="ChangedLegacyIds">The legacy ids of the changed values.</param>
internal sealed record RoundingLine(string Entity, int Normalized, int Changed, IReadOnlyList<int> ChangedLegacyIds);

/// <summary>One difference no explained class accounts for. It blocks cutover.</summary>
/// <param name="Area">Where it was found, for example "Counts" or "Order figures".</param>
/// <param name="Subject">The entity, sum or order it concerns.</param>
/// <param name="Reason">What differs, with no money figure.</param>
internal sealed record UnexplainedLine(string Area, string Subject, string Reason);

/// <summary>One explained class with its count.</summary>
/// <param name="Class">The class.</param>
/// <param name="Count">How many legacy rows it accounts for.</param>
/// <param name="Measured">False when the target has no side to measure it against.</param>
internal sealed record ExplainedLine(ExplainedClass Class, int Count, bool Measured);

/// <summary>Everything the reconciler found. Figures stay in memory for the private report; the summary lines hold counts and pass or fail only (16 D-11).</summary>
/// <param name="Entities">The counts per entity.</param>
/// <param name="Sums">The six sums.</param>
/// <param name="Orders">One row per legacy order.</param>
/// <param name="ExtraTargetOrders">The numbers of legacy-form orders in the target that match no legacy order.</param>
/// <param name="MissingStoredTotals">The legacy ids of orders that store no total (16 D-44, non-blocking).</param>
/// <param name="AttributionGaps">The records with no receiver, payer or creator.</param>
/// <param name="PersonMoney">The money on hand per person compared.</param>
/// <param name="Rounding">The rounding counts per entity.</param>
/// <param name="Unexplained">Every difference no class accounts for.</param>
internal sealed record ReconciliationResult(
    IReadOnlyList<EntityLine> Entities,
    IReadOnlyList<SumLine> Sums,
    IReadOnlyList<OrderFigureRow> Orders,
    IReadOnlyList<string> ExtraTargetOrders,
    IReadOnlyList<int> MissingStoredTotals,
    IReadOnlyList<AttributionGap> AttributionGaps,
    IReadOnlyList<PersonMoney> PersonMoney,
    IReadOnlyList<RoundingLine> Rounding,
    IReadOnlyList<UnexplainedLine> Unexplained)
{
    /// <summary>Gets a value indicating whether nothing is unexplained.</summary>
    public bool Passed => Unexplained.Count == 0;

    /// <summary>Gets how many records the people and times check compared.</summary>
    public int PeopleAndTimesCompared { get; init; }

    /// <summary>Gets the explained classes that apply, each with its count.</summary>
    public IReadOnlyList<ExplainedLine> Explained =>
        [.. Entities.Where(static line => line.ExplainedClass is not null).Select(static line => new ExplainedLine(line.ExplainedClass!, line.ExplainedCount, line.Measured))];

    /// <summary>Gets the line that says the row check ran: how many orders it found in the target, and how many of them differ.</summary>
    public string OrderRowsLine =>
        Text($"Order rows: {Orders.Count(static row => row.CspsTotal is not null)} orders compared, {Unexplained.Where(static line => line.Area == ReconcileArea.OrderRows).DistinctBy(static line => line.Subject).Count()} differ.");

    /// <summary>Gets the line that says the people and times check ran: how many records it compared, and how many differences it found.</summary>
    public string PeopleAndTimesLine =>
        Text($"People and times: {PeopleAndTimesCompared} records compared, {Unexplained.Count(static line => line.Area == ReconcileArea.PeopleAndTimes)} differences.");

    /// <summary>Gets the line that says the money on hand check ran: how many people it compared, and how many differences it found.</summary>
    public string MoneyOnHandLine =>
        Text($"Money on hand: {PersonMoney.Count} people compared, {Unexplained.Count(static line => line.Area == ReconcileArea.MoneyOnHand)} differences.");

    /// <summary>Writes the committed summary: counts and pass or fail only, never a peso figure, name or legacy id (16 D-11).</summary>
    /// <returns>The summary lines.</returns>
    public IReadOnlyList<string> SummaryLines()
    {
        var lines = new List<string>
        {
            Passed
                ? "Reconciliation: passed. Every difference is explained."
                : Text($"Reconciliation: {Unexplained.Count} unexplained differences. Cutover is blocked."),
        };

        foreach (var line in Entities)
        {
            lines.Add(line.Measured
                ? Text($"{line.Entity}: legacy {line.Legacy}, CSPS {line.Csps}, explained {line.ExplainedCount}, unexplained {line.Unexplained}.")
                : Text($"{line.Entity}: legacy {line.Legacy}, explained {line.ExplainedCount} ({line.ExplainedClass?.Decision}), by design, not measured."));
        }

        foreach (var sum in Sums)
        {
            lines.Add(Text($"Sum of {sum.Name.ToLowerInvariant()}: {(sum.Matches ? "match" : "differ")}."));
        }

        lines.Add(Text($"Order figures: {Orders.Count} orders compared, {Orders.Count(static row => !row.Matches)} differ."));
        lines.Add(OrderRowsLine);
        lines.Add(PeopleAndTimesLine);
        lines.Add(Text($"Orders in the target that match no legacy order: {ExtraTargetOrders.Count}."));
        lines.Add(Text($"Orders with no stored legacy total: {MissingStoredTotals.Count}."));
        lines.Add(Text($"Records with no receiver, payer or creator: {AttributionGaps.Count}."));
        lines.Add(MoneyOnHandLine);
        foreach (var rounding in Rounding)
        {
            lines.Add(Text($"Rounding to two decimals, {rounding.Entity.ToLowerInvariant()}: {rounding.Normalized} normalized, {rounding.Changed} changed."));
        }

        return lines;
    }

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
