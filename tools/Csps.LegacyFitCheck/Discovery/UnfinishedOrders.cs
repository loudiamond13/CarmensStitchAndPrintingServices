using Csps.Domain.Orders;
using Csps.LegacyFitCheck.Checks;
using Csps.LegacyFitCheck.Findings;
using Csps.LegacyFitCheck.Mapping;
using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>One unfinished legacy order with the figures CSPS computes for it.</summary>
/// <param name="LegacyId">The legacy order id.</param>
/// <param name="OrderDate">The order date in Manila time.</param>
/// <param name="LegacyStatus">The legacy status word.</param>
/// <param name="Balance">The balance CSPS works out from the order's parts.</param>
/// <param name="FullyPaid">True when CSPS counts the order as fully paid.</param>
internal sealed record UnfinishedRow(int LegacyId, DateOnly OrderDate, string LegacyStatus, decimal Balance, bool FullyPaid);

/// <summary>An unfinished order the CSPS import rules refused, so no balance could be computed.</summary>
/// <param name="LegacyId">The legacy order id.</param>
/// <param name="Code">The error code of the refusal.</param>
internal sealed record UncomputedOrder(int LegacyId, string Code);

/// <summary>How many unfinished orders carry one legacy status word.</summary>
/// <param name="Status">The status word.</param>
/// <param name="Count">The number of unfinished orders.</param>
internal sealed record StatusCount(string Status, int Count);

/// <summary>What the review found about the unfinished orders.</summary>
/// <param name="Rows">The unfinished orders with a computed balance, by legacy id.</param>
/// <param name="CountsByStatus">The unfinished orders by legacy status word, including ones that could not be computed.</param>
/// <param name="FullyPaid">How many unfinished orders CSPS counts as fully paid.</param>
/// <param name="Owing">How many unfinished orders are not fully paid.</param>
/// <param name="TotalsDifferences">How many orders store a total that differs from what CSPS computes (D-06); each order counts once.</param>
/// <param name="CompletedWithBalance">How many completed orders still have a CSPS balance above zero.</param>
/// <param name="DeletedOrders">How many orders are marked deleted in the legacy data.</param>
/// <param name="CouldNotCompute">The unfinished orders the import rules refused.</param>
/// <param name="NotListed">The legacy ids of the orders the mapping cannot place (no date, unknown status or no usable order type). They are in no other list.</param>
internal sealed record UnfinishedOrdersResult(
    IReadOnlyList<UnfinishedRow> Rows,
    IReadOnlyList<StatusCount> CountsByStatus,
    int FullyPaid,
    int Owing,
    int TotalsDifferences,
    int CompletedWithBalance,
    int DeletedOrders,
    IReadOnlyList<UncomputedOrder> CouldNotCompute,
    IReadOnlyList<int> NotListed)
{
    /// <summary>Gets how many unfinished orders there are in all.</summary>
    public int Unfinished => Rows.Count + CouldNotCompute.Count;
}

/// <summary>Works out the unfinished legacy orders (D-04) with CSPS's own order rules, in memory only. Nothing is saved.</summary>
internal static class UnfinishedOrders
{
    private const string CompletedWord = "Completed";

    public static UnfinishedOrdersResult Build(LegacyOrderSet set, DateTimeOffset now, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(set);

        var rows = new List<UnfinishedRow>();
        var refused = new List<UncomputedOrder>();
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var differences = 0;
        var completedWithBalance = 0;
        var deleted = 0;
        var notListed = new List<int>();
        for (var index = 0; index < set.Orders.Count; index++)
        {
            var order = set.Orders[index];
            var mapped = set.Mapped[index];
            if (order.IsDeleted == true)
            {
                deleted++;
            }

            var snapshot = mapped.Snapshot;
            var status = StatusWord(order, set);
            if (snapshot is null || status is null)
            {
                if (order.IsDeleted != true)
                {
                    notListed.Add(order.OrderId);
                }

                continue;
            }

            if (mapped.StoredTotals is { } stored && TotalsComparer.Check(mapped.LegacyKey, snapshot, stored, now, today).Any(static finding => finding.Type == FindingType.TotalMismatch))
            {
                differences++;
            }

            var imported = Order.Import(snapshot, OrderImportRules.Default, now, today);
            if (IsCompleted(status))
            {
                if (imported.IsSuccess && imported.Value.Balance > 0m)
                {
                    completedWithBalance++;
                }

                continue;
            }

            counts[status] = counts.GetValueOrDefault(status) + 1;
            if (imported.IsSuccess)
            {
                rows.Add(new UnfinishedRow(order.OrderId, snapshot.Details.OrderDate, status, imported.Value.Balance, imported.Value.Totals.FullyPaid));
            }
            else
            {
                refused.Add(new UncomputedOrder(order.OrderId, imported.Error.Code));
            }
        }

        rows.Sort(static (left, right) => left.LegacyId.CompareTo(right.LegacyId));
        var byStatus = counts.OrderBy(static pair => pair.Key, StringComparer.OrdinalIgnoreCase).Select(static pair => new StatusCount(pair.Key, pair.Value)).ToList();
        var fullyPaid = rows.Count(static row => row.FullyPaid);
        return new UnfinishedOrdersResult(rows, byStatus, fullyPaid, rows.Count - fullyPaid, differences, completedWithBalance, deleted, refused, notListed);
    }

    private static string? StatusWord(LegacyOrderRow order, LegacyOrderSet set) =>
        order.StatusId is { } id && set.StatusNames.TryGetValue(id, out var word) ? word?.Trim() : null;

    private static bool IsCompleted(string status) => string.Equals(status, CompletedWord, StringComparison.OrdinalIgnoreCase);
}
