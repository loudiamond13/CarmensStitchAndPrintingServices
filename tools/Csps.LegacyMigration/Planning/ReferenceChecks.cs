using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Legacy.Shared.Mapping;
using Csps.LegacyMigration.Importing;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Planning;

/// <summary>
/// The read-only reference lookups of the import, run without writing (16 D-53): every list entry and every person the mapped rows name must
/// exist in the target, as the import handlers check them. Both the dry run and the real run do this at the plan step, so a dry run says
/// "would be imported" only for rows the import would accept. A product type that is still the pending stand-in id is not asked: Garments does not exist
/// until the real run creates it.
/// </summary>
internal static class ReferenceChecks
{
    /// <summary>The detail for a missing payment method.</summary>
    public const string PaymentMethod = "payment-method";

    /// <summary>The detail for a missing order expense category.</summary>
    public const string OrderExpenseCategory = "order-expense-category";

    /// <summary>The detail for a missing product type.</summary>
    public const string ProductType = "product-type";

    /// <summary>The detail for a missing company expense category.</summary>
    public const string CompanyExpenseCategory = "company-expense-category";

    /// <summary>Looks up every reference the mapped rows hold.</summary>
    /// <param name="provider">The tool's service provider over the target.</param>
    /// <param name="orders">The mapped orders; a rejected one has no snapshot and is not asked.</param>
    /// <param name="companyExpenses">The mapped company expenses; a rejected one has no import and is not asked.</param>
    /// <param name="transfers">The mapped money transfers; a rejected one has no import and is not asked.</param>
    /// <param name="cancellationToken">Cancels the lookups.</param>
    /// <returns>One rejected note for each row that names something the target does not hold.</returns>
    public static async Task<IReadOnlyList<PlanNote>> FindMissingAsync(
        IServiceProvider provider,
        IReadOnlyList<MappedOrder> orders,
        IReadOnlyList<MappedCompanyExpense> companyExpenses,
        IReadOnlyList<MappedMoneyTransfer> transfers,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(companyExpenses);
        ArgumentNullException.ThrowIfNull(transfers);

        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var lists = scope.ServiceProvider.GetRequiredService<IOrderLists>();
            var staff = scope.ServiceProvider.GetRequiredService<IStaffDirectory>();
            var categories = scope.ServiceProvider.GetRequiredService<IExpenseCategories>();
            var snapshots = orders.Where(static order => order.Snapshot is not null).ToList();
            var imports = companyExpenses.Where(static expense => expense.Import is not null).ToList();
            var placed = transfers.Where(static transfer => transfer.Import is not null).ToList();

            var missingMethods = await MissingAsync(lists, OrderListKind.PaymentMethod, snapshots.SelectMany(static order => order.Snapshot!.Payments.Select(static payment => payment.PaymentMethodId)), cancellationToken).ConfigureAwait(false);
            var missingCategories = await MissingAsync(lists, OrderListKind.OrderExpenseCategory, snapshots.SelectMany(static order => order.Snapshot!.Expenses.Select(static expense => expense.OrderExpenseCategoryId)), cancellationToken).ConfigureAwait(false);
            var missingTypes = await MissingAsync(lists, OrderListKind.ProductType, snapshots.SelectMany(static order => order.Snapshot!.Items.Select(static item => item.ProductTypeId)).Where(static id => id != GarmentsProductType.PendingId), cancellationToken).ConfigureAwait(false);
            var missingPeople = await MissingPeopleAsync(staff, snapshots.SelectMany(static order => PeopleOf(order)).Concat(imports.SelectMany(static expense => PeopleOf(expense))).Concat(placed.SelectMany(static transfer => PeopleOf(transfer))), cancellationToken).ConfigureAwait(false);
            var missingCompanyCategories = new HashSet<Guid>();
            foreach (var id in imports.Select(static expense => expense.Import!.CategoryId).Distinct())
            {
                if (await categories.GetStateAsync(id, cancellationToken).ConfigureAwait(false) is null)
                {
                    missingCompanyCategories.Add(id);
                }
            }

            var missing = new List<PlanNote>();
            foreach (var order in snapshots)
            {
                var snapshot = order.Snapshot!;
                Add(missing, LegacyReasons.Orders, order.LegacyId, PlanReasons.ListEntryMissing, PaymentMethod, snapshot.Payments.Any(payment => missingMethods.Contains(payment.PaymentMethodId)));
                Add(missing, LegacyReasons.Orders, order.LegacyId, PlanReasons.ListEntryMissing, OrderExpenseCategory, snapshot.Expenses.Any(expense => missingCategories.Contains(expense.OrderExpenseCategoryId)));
                Add(missing, LegacyReasons.Orders, order.LegacyId, PlanReasons.ListEntryMissing, ProductType, snapshot.Items.Any(item => missingTypes.Contains(item.ProductTypeId)));
                Add(missing, LegacyReasons.Orders, order.LegacyId, PlanReasons.PersonMissing, null, PeopleOf(order).Any(missingPeople.Contains));
            }

            foreach (var expense in imports)
            {
                Add(missing, LegacyReasons.Expenses, expense.LegacyId, PlanReasons.ListEntryMissing, CompanyExpenseCategory, missingCompanyCategories.Contains(expense.Import!.CategoryId));
                Add(missing, LegacyReasons.Expenses, expense.LegacyId, PlanReasons.PersonMissing, null, PeopleOf(expense).Any(missingPeople.Contains));
            }

            foreach (var transfer in placed)
            {
                Add(missing, LegacyReasons.Transfers, transfer.LegacyId, PlanReasons.PersonMissing, null, PeopleOf(transfer).Any(missingPeople.Contains));
            }

            return missing;
        }
    }

    private static void Add(List<PlanNote> notes, string entity, int legacyId, string reason, string? detail, bool applies)
    {
        if (applies)
        {
            notes.Add(new PlanNote(entity, legacyId, reason, detail));
        }
    }

    private static async Task<HashSet<Guid>> MissingAsync(IOrderLists lists, OrderListKind kind, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        var found = (await lists.GetStatesAsync(kind, wanted, cancellationToken).ConfigureAwait(false)).Select(static state => state.Id).ToHashSet();
        return [.. wanted.Where(id => !found.Contains(id))];
    }

    // The Legacy holder is never asked: the directory treats it as unknown on purpose (07 D-37).
    private static async Task<HashSet<Guid>> MissingPeopleAsync(IStaffDirectory staff, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var missing = new HashSet<Guid>();
        foreach (var id in ids.Where(static id => id != LegacyHolder.Id).Distinct())
        {
            if (await staff.GetStaffStateAsync(id, cancellationToken).ConfigureAwait(false) is null)
            {
                missing.Add(id);
            }
        }

        return missing;
    }

    private static IEnumerable<Guid> PeopleOf(MappedOrder order)
    {
        var snapshot = order.Snapshot!;
        IEnumerable<Guid> stamped = snapshot.Attribution is { } own ? Stamp(own) : [];
        foreach (var stamp in snapshot.ItemAttributions.Concat(snapshot.DiscountAttributions).Concat(snapshot.PaymentAttributions).Concat(snapshot.RefundAttributions).Concat(snapshot.ExpenseAttributions))
        {
            stamped = stamped.Concat(Stamp(stamp));
        }

        return stamped
            .Concat(snapshot.Payments.Select(static payment => payment.ReceivedByUserId))
            .Concat(snapshot.Expenses.Select(static expense => expense.PaidByUserId))
            .Concat(snapshot.StatusHistory.Select(static change => change.ChangedById).OfType<Guid>());
    }

    private static IEnumerable<Guid> PeopleOf(MappedCompanyExpense expense)
    {
        var import = expense.Import!;
        return Stamp(import.Attribution).Append(import.PaidByUserId);
    }

    private static IEnumerable<Guid> PeopleOf(MappedMoneyTransfer transfer)
    {
        var import = transfer.Import!;
        return Stamp(import.Attribution).Append(import.FromUserId).Append(import.ToUserId);
    }

    private static IEnumerable<Guid> Stamp(Csps.Domain.Common.ImportedAttribution stamp) =>
        stamp.UpdatedById is { } updater ? [stamp.CreatedById, updater] : [stamp.CreatedById];
}
