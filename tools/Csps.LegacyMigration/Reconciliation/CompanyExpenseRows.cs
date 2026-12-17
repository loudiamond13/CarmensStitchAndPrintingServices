using System.Globalization;
using Csps.Domain.Expenses;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// Compares every company expense row by row on amount, date and category (16 D-57), so a changed value cannot hide behind an equal count
/// and sum. The legacy and target rows are paired by legacy id. Every company expense imports as Others (15 D-16).
/// </summary>
internal static class CompanyExpenseRows
{
    private const string AmountDiffers = "amount differs";
    private const string DateDiffers = "date differs";
    private const string CategoryDiffers = "category differs";
    private const string MissingInTarget = "missing in the target";
    private const string NoLegacyTwin = "no legacy company expense has this id";

    /// <summary>Compares the legacy company expenses with the target rows.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>One line per row that differs, is missing or has no legacy twin. A reason names the field, never a value.</returns>
    public static List<UnexplainedLine> Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var lines = new List<UnexplainedLine>();
        var stored = csps.CompanyExpenses.ToLookup(static expense => expense.LegacyId);
        var legacyIds = new HashSet<int>();
        foreach (var row in legacy.Expenses.Where(static expense => expense.IsCompanyExpenses).OrderBy(static expense => expense.ExpenseId))
        {
            legacyIds.Add(row.ExpenseId);
            var targets = stored[row.ExpenseId].ToList();
            if (targets.Count == 0)
            {
                lines.Add(Line(row.ExpenseId, MissingInTarget));
                continue;
            }

            var expectedDate = row.SpentDate is { } spent ? BusinessDates.ManilaDate(spent) : (DateOnly?)null;
            foreach (var target in targets)
            {
                var reasons = new List<string>();
                if (target.Amount != row.Amount)
                {
                    reasons.Add(AmountDiffers);
                }

                if (expectedDate != target.ExpenseDate)
                {
                    reasons.Add(DateDiffers);
                }

                if (target.CategoryId != ExpenseCategory.OthersId)
                {
                    reasons.Add(CategoryDiffers);
                }

                if (reasons.Count > 0)
                {
                    lines.Add(Line(row.ExpenseId, string.Join(", ", reasons)));
                }
            }
        }

        lines.AddRange(csps.CompanyExpenses.Where(expense => !legacyIds.Contains(expense.LegacyId)).OrderBy(static expense => expense.LegacyId).Select(static expense => Line(expense.LegacyId, NoLegacyTwin)));
        return lines;
    }

    private static UnexplainedLine Line(int legacyId, string reason) =>
        new(ReconcileArea.CompanyExpenses, string.Create(CultureInfo.InvariantCulture, $"Company expense {legacyId}"), reason);
}
