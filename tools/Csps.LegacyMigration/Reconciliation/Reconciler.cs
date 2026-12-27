using System.Globalization;
using Csps.Domain.Identity;
using Csps.Domain.Time;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// Compares the legacy side with the target side (MIG-07, 16 D-14). It is pure: it holds no connection and shares nothing with the import.
/// Every expectation is computed here from the raw legacy rows, so an import bug cannot hide itself.
/// </summary>
internal static class Reconciler
{
    private const string MissingInTarget = "Missing in the target";

    /// <summary>Compares the two sides.</summary>
    /// <param name="legacy">The legacy rows, read fresh.</param>
    /// <param name="csps">The target, read fresh.</param>
    /// <returns>Every count, sum and per-order figure, with what no explained class accounts for.</returns>
    public static ReconciliationResult Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var entities = EntityLines(legacy, csps);
        var sums = Sums(legacy, csps);
        var (rows, extras) = OrderRows(legacy, csps);
        var transfers = TransferComparison.Compare(legacy, csps);
        List<AttributionGap> gaps = [.. AttributionGaps(csps), .. transfers.Gaps];
        var attribution = AttributionComparison.Compare(legacy, csps);
        var missingStored = legacy.Orders.Where(static order => order.TotalAmount is null).Select(static order => order.OrderId).ToList();

        var unexplained = new List<UnexplainedLine>();
        unexplained.AddRange(entities.Where(static line => line.Unexplained > 0).Select(static line => new UnexplainedLine(ReconcileArea.Counts, line.Entity, Text($"differs by {line.Unexplained}"))));
        unexplained.AddRange(sums.Where(static sum => !sum.Matches).Select(static sum => new UnexplainedLine(ReconcileArea.Sums, sum.Name, "legacy and CSPS differ")));
        unexplained.AddRange(rows.Where(static row => !row.Matches).Select(static row => new UnexplainedLine(ReconcileArea.OrderFigures, row.Number ?? Text($"legacy order {row.LegacyId}"), string.Join(", ", row.Differences))));
        unexplained.AddRange(extras.Select(static number => new UnexplainedLine(ReconcileArea.ExtraOrders, number, "no legacy order has this number")));
        unexplained.AddRange(OrderRowComparison.Compare(legacy, csps));
        unexplained.AddRange(CompanyExpenseRows.Compare(legacy, csps));
        unexplained.AddRange(transfers.Lines);
        unexplained.AddRange(TextComparison.Compare(legacy, csps).Unexplained);
        unexplained.AddRange(attribution.Lines);
        unexplained.AddRange(OrderTypeLines(legacy));
        unexplained.AddRange(gaps.Select(static gap => new UnexplainedLine(ReconcileArea.Attribution, gap.Record, gap.Kind)));

        return new ReconciliationResult(entities, sums, rows, extras, missingStored, gaps, PersonMoneyOf(csps), Rounding(legacy), unexplained)
        {
            PeopleAndTimesCompared = attribution.Compared + transfers.Compared,
        };
    }

    /// <summary>
    /// Gets the order type the import is expected to use: of the legacy order types, the one the most orders carry, a tie going to the lowest
    /// id (16 D-69). Null when no order carries a listed type.
    /// </summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <returns>The type id, or null.</returns>
    internal static int? UsedOrderType(LegacySide legacy)
    {
        ArgumentNullException.ThrowIfNull(legacy);

        var listed = legacy.OrderTypeIds.ToHashSet();
        return legacy.Orders
            .Where(order => order.OrderTypeId is { } id && listed.Contains(id))
            .GroupBy(static order => order.OrderTypeId.GetValueOrDefault())
            .OrderByDescending(static group => group.Count())
            .ThenBy(static group => group.Key)
            .Select(static group => (int?)group.Key)
            .FirstOrDefault();
    }

    // An order of any type but the used one is left out by the import, so the target cannot hold it.
    private static List<UnexplainedLine> OrderTypeLines(LegacySide legacy)
    {
        var used = UsedOrderType(legacy);
        return
        [
            .. legacy.Orders.Where(order => used is null || order.OrderTypeId != used).OrderBy(static order => order.OrderId)
                .Select(static order => new UnexplainedLine(ReconcileArea.OrderTypes, Text($"legacy order {order.OrderId}"), "uses an order type the import leaves out")),
        ];
    }

    private static List<EntityLine> EntityLines(LegacySide legacy, CspsSide csps)
    {
        var deletedPayments = legacy.Payments.Count(static payment => payment.IsDeleted == true);
        var doneFlags = legacy.Items.Count(static item => item.IsDone == true);
        var usedType = UsedOrderType(legacy);
        var unusedTypes = legacy.OrderTypeIds.Count(id => id != usedType);

        return
        [
            new(ReconcileEntity.Orders, legacy.Orders.Count, csps.Orders.Count, true, null, 0),
            new(ReconcileEntity.OrderItems, legacy.Items.Count, csps.Orders.Sum(static order => order.Items.Count), true, null, 0),
            new(ReconcileEntity.Payments, legacy.Payments.Count, csps.Orders.Sum(static order => order.Payments.Count), true, ExplainedClasses.DeletedPayments, deletedPayments),
            new(ReconcileEntity.Discounts, legacy.Discounts.Count, csps.Orders.Sum(static order => order.Discounts.Count), true, null, 0),
            new(ReconcileEntity.OrderExpenses, legacy.Expenses.Count(static expense => !expense.IsCompanyExpenses), csps.Orders.Sum(static order => order.Expenses.Count), true, null, 0),
            new(ReconcileEntity.CompanyExpenses, legacy.Expenses.Count(static expense => expense.IsCompanyExpenses), csps.CompanyExpenses.Count, true, null, 0),
            new(ReconcileEntity.Transfers, legacy.Transfers.Count, csps.Transfers.Count, true, null, 0),
            new(ReconcileEntity.Images, legacy.ImageCount, csps.Orders.Sum(static order => order.ImageCount), true, ExplainedClasses.Images, legacy.ImageCount),
            new(ReconcileEntity.Users, legacy.UserCount, 0, false, ExplainedClasses.Users, legacy.UserCount),
            new(ReconcileEntity.OrderTypes, legacy.OrderTypeIds.Count, csps.GarmentsCount, true, ExplainedClasses.UnusedOrderType, unusedTypes),
            new(ReconcileEntity.ItemDoneFlags, doneFlags, 0, false, ExplainedClasses.DoneFlags, doneFlags),
            new(ReconcileEntity.StatusCategories, legacy.StatusCategoryCount, 0, false, ExplainedClasses.StatusCategory, legacy.StatusCategoryCount),
        ];
    }

    private static List<SumLine> Sums(LegacySide legacy, CspsSide csps) =>
    [
        new(ReconcileSum.Items, legacy.Items.Sum(static item => item.Quantity * item.Price), csps.Orders.Sum(static order => order.Items.Sum(static item => item.Quantity * item.UnitPrice))),
        new(ReconcileSum.PaymentsKept, legacy.Payments.Where(static payment => payment.IsDeleted != true).Sum(static payment => payment.Amount), csps.Orders.Sum(static order => order.Payments.Sum(static payment => payment.Amount))),
        new(ReconcileSum.Discounts, legacy.Discounts.Sum(static discount => discount.Amount), csps.Orders.Sum(static order => order.Discounts.Sum(static discount => discount.Value))),
        new(ReconcileSum.OrderExpenses, legacy.Expenses.Where(static expense => !expense.IsCompanyExpenses).Sum(static expense => expense.Amount), csps.Orders.Sum(static order => order.Expenses.Sum(static expense => expense.Amount))),
        new(ReconcileSum.CompanyExpenses, legacy.Expenses.Where(static expense => expense.IsCompanyExpenses).Sum(static expense => expense.Amount), csps.CompanyExpenses.Sum(static expense => expense.Amount)),
        new(ReconcileSum.Transfers, legacy.Transfers.Sum(static transfer => transfer.TransferAmount), csps.Transfers.Sum(static transfer => transfer.Amount)),
    ];

    private static (List<OrderFigureRow> Rows, List<string> Extras) OrderRows(LegacySide legacy, CspsSide csps)
    {
        var items = legacy.Items.ToLookup(static row => row.OrderId);
        var payments = legacy.Payments.Where(static row => row.IsDeleted != true).ToLookup(static row => row.OrderId);
        var discounts = legacy.Discounts.ToLookup(static row => row.OrderId);
        var expenses = legacy.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).ToLookup(static row => row.OrderId.GetValueOrDefault());
        var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);

        var rows = new List<OrderFigureRow>();
        var expectedNumbers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var order in legacy.Orders)
        {
            var number = BusinessDates.ExpectedNumber(order);
            if (number is not null)
            {
                expectedNumbers.Add(number);
            }

            var target = number is not null && byNumber.TryGetValue(number, out var found) ? found : null;
            rows.Add(OrderRow(order, number, items[order.OrderId].ToList(), payments[order.OrderId].ToList(), discounts[order.OrderId].ToList(), expenses[order.OrderId].ToList(), target));
        }

        var extras = csps.Orders.Where(order => !expectedNumbers.Contains(order.Number)).Select(static order => order.Number).Concat(csps.MalformedLegacyNumbers).ToList();
        return (rows, extras);
    }

    private static OrderFigureRow OrderRow(
        FullOrdersRow order,
        string? number,
        List<FullOrderItemsRow> items,
        List<FullPaymentsRow> payments,
        List<FullDiscountsRow> discounts,
        List<FullExpensesRow> expenses,
        CspsOrder? target)
    {
        var expected = new Figures(
            items.Sum(static item => item.Quantity * item.Price) - discounts.Sum(static discount => discount.Amount),
            payments.Sum(static payment => payment.Amount),
            discounts.Sum(static discount => discount.Amount),
            expenses.Sum(static expense => expense.Amount));
        var differences = new List<string>();

        if (order.TotalAmount is { } storedTotal)
        {
            Check(differences, "Total (legacy stored)", storedTotal, expected.Total);
        }

        Check(differences, "Paid (legacy stored)", order.PaidAmount, expected.Paid);
        Check(differences, "Balance (legacy stored)", order.TotalBalance, expected.Balance);
        Check(differences, "Discount (legacy stored)", order.TotalDiscount, expected.Discount);
        Check(differences, "Expenses (legacy stored)", order.TotalExpenses, expected.Expenses);

        Figures? recomputed = null;
        if (target is null)
        {
            differences.Add(MissingInTarget);
        }
        else
        {
            recomputed = new Figures(
                target.Items.Sum(static item => item.Quantity * item.UnitPrice) - target.Discounts.Sum(static discount => discount.Value),
                target.Payments.Sum(static payment => payment.Amount),
                target.Discounts.Sum(static discount => discount.Value),
                target.Expenses.Sum(static expense => expense.Amount));
            CompareTarget(differences, target, recomputed.Value, expected, order.IsDeleted == true, items.Count, payments.Count, discounts.Count, expenses.Count);
        }

        return new OrderFigureRow(
            order.OrderId,
            number,
            order.TotalAmount,
            order.PaidAmount,
            order.TotalBalance,
            expected.Total,
            expected.Paid,
            expected.Balance,
            target?.Total,
            target?.PaidTotal,
            target?.Balance,
            recomputed?.Total,
            recomputed?.Paid,
            recomputed?.Balance,
            differences);
    }

    private static void CompareTarget(List<string> differences, CspsOrder target, Figures recomputed, Figures expected, bool legacyDeleted, int items, int payments, int discounts, int expenses)
    {
        if (target.Deleted != legacyDeleted)
        {
            differences.Add("Deleted state");
        }

        Check(differences, "Total (CSPS stored)", target.Total, expected.Total);
        Check(differences, "Paid (CSPS stored)", target.PaidTotal, expected.Paid);
        Check(differences, "Balance (CSPS stored)", target.Balance, expected.Balance);
        Check(differences, "Discount (CSPS stored)", target.DiscountTotal, expected.Discount);
        Check(differences, "Expenses (CSPS stored)", target.ExpensesTotal, expected.Expenses);

        Check(differences, "Total (CSPS child rows)", recomputed.Total, expected.Total);
        Check(differences, "Paid (CSPS child rows)", recomputed.Paid, expected.Paid);
        Check(differences, "Balance (CSPS child rows)", recomputed.Balance, expected.Balance);
        Check(differences, "Discount (CSPS child rows)", recomputed.Discount, expected.Discount);
        Check(differences, "Expenses (CSPS child rows)", recomputed.Expenses, expected.Expenses);

        Check(differences, "Item count", target.Items.Count, items);
        Check(differences, "Payment count", target.Payments.Count, payments);
        Check(differences, "Discount count", target.Discounts.Count, discounts);
        Check(differences, "Expense count", target.Expenses.Count, expenses);

        if (target.Discounts.Any(static discount => !discount.IsFixed))
        {
            differences.Add("Discount kind");
        }
    }

    private static void Check(List<string> differences, string name, decimal actual, decimal expected)
    {
        if (actual != expected)
        {
            differences.Add(name);
        }
    }

    private static List<AttributionGap> AttributionGaps(CspsSide csps)
    {
        var gaps = new List<AttributionGap>();
        foreach (var order in csps.Orders)
        {
            Gap(gaps, order.CreatedById is null, "Order created by", order.Number);
            gaps.AddRange(order.Items.Where(static item => item.CreatedById is null).Select(_ => new AttributionGap("Item created by", order.Number)));
            gaps.AddRange(order.Payments.Where(static payment => payment.CreatedById is null).Select(_ => new AttributionGap("Payment created by", order.Number)));
            gaps.AddRange(order.Payments.Where(static payment => payment.ReceivedByUserId == Guid.Empty).Select(_ => new AttributionGap("Payment received by", order.Number)));
            gaps.AddRange(order.Discounts.Where(static discount => discount.CreatedById is null).Select(_ => new AttributionGap("Discount created by", order.Number)));
            gaps.AddRange(order.Expenses.Where(static expense => expense.CreatedById is null).Select(_ => new AttributionGap("Order expense created by", order.Number)));
            gaps.AddRange(order.Expenses.Where(static expense => expense.PaidByUserId == Guid.Empty).Select(_ => new AttributionGap("Order expense paid by", order.Number)));
        }

        foreach (var expense in csps.CompanyExpenses)
        {
            var record = Text($"Company expense {expense.LegacyId}");
            Gap(gaps, expense.CreatedById is null, "Company expense created by", record);
            Gap(gaps, expense.PaidByUserId == Guid.Empty, "Company expense paid by", record);
        }

        return gaps;
    }

    private static void Gap(List<AttributionGap> gaps, bool missing, string kind, string record)
    {
        if (missing)
        {
            gaps.Add(new AttributionGap(kind, record));
        }
    }

    // 16 D-15: what each real staff account received less what it paid, from the imported records. The holder and an empty id are left out.
    private static List<PersonMoney> PersonMoneyOf(CspsSide csps)
    {
        var received = csps.Orders.SelectMany(static order => order.Payments).Select(static payment => (payment.ReceivedByUserId, payment.Amount));
        var paid = csps.Orders.SelectMany(static order => order.Expenses).Select(static expense => (expense.PaidByUserId, expense.Amount))
            .Concat(csps.CompanyExpenses.Select(static expense => (expense.PaidByUserId, expense.Amount)));

        var receivedBy = received.Where(IsStaff).GroupBy(static pair => pair.ReceivedByUserId).ToDictionary(static group => group.Key, static group => group.Sum(static pair => pair.Amount));
        var paidBy = paid.Where(IsStaff).GroupBy(static pair => pair.PaidByUserId).ToDictionary(static group => group.Key, static group => group.Sum(static pair => pair.Amount));
        return
        [
            .. receivedBy.Keys.Union(paidBy.Keys).Order()
                .Select(id => new PersonMoney(id, receivedBy.GetValueOrDefault(id), paidBy.GetValueOrDefault(id))),
        ];
    }

    private static bool IsStaff((Guid UserId, decimal Amount) pair) => pair.UserId != Guid.Empty && pair.UserId != LegacyHolder.Id;

    // 16 D-47 item 1: one count per entity, never a line per row. A value is listed alone only when rounding to two decimals changes it.
    private static List<RoundingLine> Rounding(LegacySide legacy) =>
    [
        RoundingOf(ReconcileEntity.OrderItems, legacy.Items.Select(static item => (item.OrderItemId, item.Price))),
        RoundingOf(ReconcileEntity.Payments, legacy.Payments.Select(static payment => (payment.PaymentId, payment.Amount))),
        RoundingOf(ReconcileEntity.Discounts, legacy.Discounts.Select(static discount => (discount.OrderDiscountId, discount.Amount))),
        RoundingOf(ReconcileEntity.OrderExpenses, legacy.Expenses.Where(static expense => !expense.IsCompanyExpenses).Select(static expense => (expense.ExpenseId, expense.Amount))),
        RoundingOf(ReconcileEntity.CompanyExpenses, legacy.Expenses.Where(static expense => expense.IsCompanyExpenses).Select(static expense => (expense.ExpenseId, expense.Amount))),
    ];

    private static RoundingLine RoundingOf(string entity, IEnumerable<(int Id, decimal Value)> values)
    {
        var normalized = 0;
        var changed = new List<int>();
        foreach (var (id, value) in values)
        {
            if (Math.Round(value, 2, MidpointRounding.AwayFromZero) != value)
            {
                changed.Add(id);
            }
            else if (value.Scale > 2)
            {
                normalized++;
            }
        }

        return new RoundingLine(entity, normalized, changed.Count, changed);
    }

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private readonly record struct Figures(decimal Total, decimal Paid, decimal Discount, decimal Expenses)
    {
        public decimal Balance => Total - Paid;
    }
}
