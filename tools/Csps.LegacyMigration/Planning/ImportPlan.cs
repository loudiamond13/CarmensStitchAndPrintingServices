using Csps.Application.Expenses;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Money;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.LegacyMigration.Reading;

namespace Csps.LegacyMigration.Planning;

/// <summary>
/// Every legacy row checked before anything is written (16 D-01). The plan maps each order, company expense and money transfer (17 D-36), builds
/// each one with the same pure domain calls the import uses (<c>Order.Import</c>, <c>CompanyExpense.Import</c>, <c>MoneyTransfer.Import</c>,
/// 16 D-53), compares the stored totals with the computed ones (15 D-06), and collects four lists: what the map changed, what is left out on
/// purpose, what is listed without blocking, and what is rejected. Any rejected row stops the run before a write. It touches no database.
/// </summary>
internal sealed class ImportPlan
{
    private ImportPlan(
        IReadOnlyList<MappedOrder> orders,
        IReadOnlyList<MappedCompanyExpense> companyExpenses,
        IReadOnlyList<MappedMoneyTransfer> transfers,
        IReadOnlyList<PlanNote> transformed,
        IReadOnlyList<PlanNote> explained,
        IReadOnlyList<PlanNote> listed,
        IReadOnlyList<SkippedRow> skipped,
        IReadOnlyList<PlanNote> rejected)
    {
        Orders = orders;
        CompanyExpenses = companyExpenses;
        Transfers = transfers;
        Transformed = transformed;
        Explained = explained;
        Listed = listed;
        Skipped = skipped;
        Rejected = rejected;
    }

    /// <summary>Gets the orders in legacy id order; each carries a snapshot unless the plan rejects it.</summary>
    public IReadOnlyList<MappedOrder> Orders { get; }

    /// <summary>Gets the company expenses in legacy id order; each carries an import unless the plan rejects it.</summary>
    public IReadOnlyList<MappedCompanyExpense> CompanyExpenses { get; }

    /// <summary>Gets the money transfers in legacy id order; each carries an import unless the plan rejects it.</summary>
    public IReadOnlyList<MappedMoneyTransfer> Transfers { get; }

    /// <summary>Gets the rows the map changed on purpose: trimmed text and two-decimal money (16 D-02), each with its reason.</summary>
    public IReadOnlyList<PlanNote> Transformed { get; }

    /// <summary>Gets the facts the map names and the reports list as explained.</summary>
    public IReadOnlyList<PlanNote> Explained { get; }

    /// <summary>Gets the rows listed without blocking, such as an order that stores no total (15 D-44).</summary>
    public IReadOnlyList<PlanNote> Listed { get; }

    /// <summary>Gets the rows the import leaves out on purpose, each with its owner ruling.</summary>
    public IReadOnlyList<SkippedRow> Skipped { get; }

    /// <summary>Gets the rows that stop the run (16 D-01), sorted by table and legacy id.</summary>
    public IReadOnlyList<PlanNote> Rejected { get; }

    /// <summary>Builds the plan over every legacy row.</summary>
    /// <param name="set">The rows of the legacy restore.</param>
    /// <param name="people">The people of this run.</param>
    /// <param name="staffNames">The "First Last" name of each staff account, for note lines (16 D-47).</param>
    /// <param name="garmentsProductTypeId">The id of the Garments product type, or the pending stand-in id before it exists.</param>
    /// <param name="now">The start of the run: no record may be dated after it (16 D-52).</param>
    /// <param name="today">The business date of the run.</param>
    /// <returns>The plan.</returns>
    public static ImportPlan Build(
        LegacyImportSet set,
        LegacyPeople people,
        IReadOnlyDictionary<Guid, string> staffNames,
        Guid garmentsProductTypeId,
        DateTimeOffset now,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(staffNames);

        var typeIds = set.OrderTypeIds ?? [];
        var usedType = UsedOrderType(set.Orders, typeIds);
        var created = TieOffsets.Assign(set.Orders.Where(static order => order.OrderDate is not null).Select(static order => (order.OrderId, order.OrderDate.GetValueOrDefault())));
        var context = new LegacyMappingContext(people, set.StatusNames, garmentsProductTypeId, staffNames, created, LegacyTimeWindow.ForRun(now), usedType);
        var parts = set.PartsByOrder();

        var rejected = new List<PlanNote>();
        var listed = new List<PlanNote>();
        var orders = new List<MappedOrder>();
        foreach (var row in set.Orders.OrderBy(static order => order.OrderId))
        {
            var mapped = LegacyImportMapping.MapOrder(row, parts[row.OrderId], context);
            rejected.AddRange(mapped.Rejected.Select(PlanNote.From));
            if (mapped.Snapshot is { } snapshot)
            {
                CheckBuiltOrder(row, snapshot, now, today, rejected, listed);
            }

            orders.Add(mapped);
        }

        var expenses = new List<MappedCompanyExpense>();
        foreach (var row in set.CompanyExpenses.OrderBy(static expense => expense.ExpenseId))
        {
            var mapped = LegacyImportMapping.MapCompanyExpense(row, context);
            rejected.AddRange(mapped.Rejected.Select(PlanNote.From));
            if (mapped.Import is { } import)
            {
                CheckBuiltExpense(import, now, rejected);
            }

            expenses.Add(mapped);
        }

        var transfers = new List<MappedMoneyTransfer>();
        foreach (var row in set.Transfers.OrderBy(static transfer => transfer.MoneyTransfersId))
        {
            var mapped = LegacyImportMapping.MapTransfer(row, context);
            rejected.AddRange(mapped.Rejected.Select(PlanNote.From));
            if (mapped.Import is { } import)
            {
                CheckBuiltTransfer(import, now, rejected);
            }

            transfers.Add(mapped);
        }

        rejected.AddRange(LegacyImportMapping.FindUnplacedRows(set.Orders.Select(static order => order.OrderId).ToHashSet(), set.Items, set.Payments, set.Discounts, set.Expenses).Select(PlanNote.From));

        return new ImportPlan(
            orders,
            expenses,
            transfers,
            [.. orders.SelectMany(static order => order.Transformed).Concat(expenses.SelectMany(static expense => expense.Transformed)).Concat(transfers.SelectMany(static transfer => transfer.Transformed)).Select(PlanNote.From)],
            [.. orders.SelectMany(static order => order.Explained).Select(PlanNote.From)],
            Sort(listed),
            [.. LeftOut(set, people, orders, typeIds, usedType)],
            Sort(rejected));
    }

    /// <summary>Gets a plan with more rejected rows, for the checks that need the target database.</summary>
    /// <param name="more">The extra rejected rows.</param>
    /// <returns>A plan with the same lists and the extra rows in the rejected list.</returns>
    public ImportPlan WithRejected(IEnumerable<PlanNote> more)
    {
        ArgumentNullException.ThrowIfNull(more);

        return new ImportPlan(Orders, CompanyExpenses, Transfers, Transformed, Explained, Listed, Skipped, Sort([.. Rejected, .. more]));
    }

    // The used order type is the listed type the most orders carry, a tie going to the lowest id (16 D-69). With no such order there is no
    // used type: the stand-in matches nothing, so every order is refused.
    private static int UsedOrderType(IReadOnlyList<Legacy.Shared.Source.FullOrdersRow> orders, IReadOnlyList<int> typeIds)
    {
        var listed = typeIds.ToHashSet();
        var carried = orders.Where(order => order.OrderTypeId is { } id && listed.Contains(id))
            .GroupBy(static order => order.OrderTypeId.GetValueOrDefault())
            .Select(static group => (Id: group.Key, Count: group.Count()))
            .ToList();
        return carried.Count == 0 ? int.MinValue : carried.OrderByDescending(static type => type.Count).ThenBy(static type => type.Id).First().Id;
    }

    private static IReadOnlyList<PlanNote> Sort(IEnumerable<PlanNote> notes) =>
        [.. notes.OrderBy(static note => note.Entity, StringComparer.Ordinal).ThenBy(static note => note.LegacyId).ThenBy(static note => note.ReasonKey, StringComparer.Ordinal)];

    // Runs the domain's own import check on the mapped order, then compares the stored totals with the computed ones.
    private static void CheckBuiltOrder(Legacy.Shared.Source.FullOrdersRow row, OrderImportSnapshot snapshot, DateTimeOffset now, DateOnly today, List<PlanNote> rejected, List<PlanNote> listed)
    {
        var built = Order.Import(snapshot, OrderImportRules.Default, now, today);
        if (built.IsFailure)
        {
            rejected.Add(new PlanNote(LegacyReasons.Orders, row.OrderId, PlanReasons.OrderRulesRefused, Describe(built.Error)));
            return;
        }

        var totals = TotalsCheck.Compare(row, built.Value);
        if (totals.Differing.Count > 0)
        {
            rejected.Add(new PlanNote(LegacyReasons.Orders, row.OrderId, PlanReasons.TotalsDiffer, string.Join(", ", totals.Differing)));
        }

        if (totals.TotalNotStored)
        {
            listed.Add(new PlanNote(LegacyReasons.Orders, row.OrderId, PlanReasons.TotalsNotStored));
        }
    }

    private static void CheckBuiltExpense(CompanyExpenseImport import, DateTimeOffset now, List<PlanNote> rejected)
    {
        var built = CompanyExpense.Import(import.LegacyId, import.Date, import.CategoryId, import.Description, import.Amount, import.PaidByUserId, import.Notes, import.Attribution, now);
        if (built.IsFailure)
        {
            rejected.Add(new PlanNote(LegacyReasons.Expenses, import.LegacyId, PlanReasons.ExpenseRulesRefused, Describe(built.Error)));
        }
    }

    private static void CheckBuiltTransfer(MoneyTransferImport import, DateTimeOffset now, List<PlanNote> rejected)
    {
        var built = MoneyTransfer.Import(import.FromUserId, import.ToUserId, import.Amount, import.TransferDate, null, import.Attribution, now);
        if (built.IsFailure)
        {
            rejected.Add(new PlanNote(LegacyReasons.Transfers, import.LegacyId, PlanReasons.TransferRulesRefused, Describe(built.Error)));
        }
    }

    // The error code and the field paths, never the message text: the text is not approved wording and may hold values.
    private static string Describe(Error error)
    {
        var paths = error.FieldErrors is { Count: > 0 } fields ? ": " + FieldPaths.Join(fields.Keys) : string.Empty;
        return FieldPaths.Printable(error.Code) + paths;
    }

    // Images, legacy users, the item done flag, the status category and the unused order types: left out on purpose, each with its ruling.
    // Only a status that had a category is listed as dropping one.
    private static IEnumerable<SkippedRow> LeftOut(LegacyImportSet set, LegacyPeople people, List<MappedOrder> orders, IReadOnlyList<int> typeIds, int usedType)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var image in set.Images.OrderBy(static image => image.ImageId))
        {
            yield return new SkippedRow(PlanReasons.Images, image.ImageId.ToString(culture), PlanReasons.ImageNotImported, "15 D-17");
        }

        foreach (var pair in people.Pairs)
        {
            yield return new SkippedRow(PlanReasons.Users, pair.Pseudonym, PlanReasons.UserNotImported, "17 D-35");
        }

        foreach (var note in orders.SelectMany(static order => order.Explained).Where(static note => note.ReasonKey == LegacyReasons.ItemDoneFlagDropped).OrderBy(static note => note.LegacyId))
        {
            yield return new SkippedRow(note.Entity, note.LegacyId.ToString(culture), note.ReasonKey, "15 D-40");
        }

        foreach (var status in (set.StatusIdsWithCategory ?? []).Order())
        {
            yield return new SkippedRow(PlanReasons.Statuses, status.ToString(culture), PlanReasons.StatusCategoryDropped, "15 D-18");
        }

        foreach (var type in typeIds.Where(type => type != usedType).Order())
        {
            yield return new SkippedRow(PlanReasons.OrderTypes, type.ToString(culture), PlanReasons.OrderTypeUnused, "15 D-41");
        }
    }
}
