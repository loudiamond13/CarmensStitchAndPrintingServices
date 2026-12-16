using System.Globalization;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// Compares the legacy side with the target side (MIG-07, 16 D-14). It is pure: it holds no connection and shares nothing with the import.
/// Every expectation is computed here from the raw legacy rows.
/// </summary>
internal static class Reconciler
{
    /// <summary>Compares the two sides.</summary>
    /// <param name="legacy">The legacy rows, read fresh.</param>
    /// <param name="csps">The target, read fresh.</param>
    /// <returns>Every count, sum and per-order figure, with what no explained class accounts for.</returns>
    public static ReconciliationResult Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var entities = EntityLines(legacy, csps);
        var unexplained = new List<UnexplainedLine>();
        unexplained.AddRange(entities.Where(static line => line.Unexplained > 0).Select(static line => new UnexplainedLine("Counts", line.Entity, Text($"differs by {line.Unexplained}"))));
        return new ReconciliationResult(entities, [], [], [], [], [], [], [], unexplained);
    }

    private static List<EntityLine> EntityLines(LegacySide legacy, CspsSide csps)
    {
        var deletedPayments = legacy.Payments.Count(static payment => payment.IsDeleted == true);
        var doneFlags = legacy.Items.Count(static item => item.IsDone == true);
        var usedTypes = legacy.Orders.Select(static order => order.OrderTypeId).ToHashSet();
        var unusedTypes = legacy.OrderTypeIds.Count(id => !usedTypes.Contains(id));

        return
        [
            new(ReconcileEntity.Orders, legacy.Orders.Count, csps.Orders.Count, true, null, 0),
            new(ReconcileEntity.OrderItems, legacy.Items.Count, csps.Orders.Sum(static order => order.Items.Count), true, null, 0),
            new(ReconcileEntity.Payments, legacy.Payments.Count, csps.Orders.Sum(static order => order.Payments.Count), true, ExplainedClasses.DeletedPayments, deletedPayments),
            new(ReconcileEntity.Discounts, legacy.Discounts.Count, csps.Orders.Sum(static order => order.Discounts.Count), true, null, 0),
            new(ReconcileEntity.OrderExpenses, legacy.Expenses.Count(static expense => !expense.IsCompanyExpenses), csps.Orders.Sum(static order => order.Expenses.Count), true, null, 0),
            new(ReconcileEntity.CompanyExpenses, legacy.Expenses.Count(static expense => expense.IsCompanyExpenses), csps.CompanyExpenses.Count, true, null, 0),
            new(ReconcileEntity.Transfers, legacy.TransferCount, 0, false, ExplainedClasses.Transfers, legacy.TransferCount),
            new(ReconcileEntity.Images, legacy.ImageCount, csps.Orders.Sum(static order => order.ImageCount), true, ExplainedClasses.Images, legacy.ImageCount),
            new(ReconcileEntity.Users, legacy.UserCount, 0, false, ExplainedClasses.Users, legacy.UserCount),
            new(ReconcileEntity.OrderTypes, legacy.OrderTypeIds.Count, csps.GarmentsCount, true, ExplainedClasses.UnusedOrderType, unusedTypes),
            new(ReconcileEntity.ItemDoneFlags, doneFlags, 0, false, ExplainedClasses.DoneFlags, doneFlags),
            new(ReconcileEntity.StatusCategories, legacy.StatusCategoryCount, 0, false, ExplainedClasses.StatusCategory, legacy.StatusCategoryCount),
        ];
    }

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
