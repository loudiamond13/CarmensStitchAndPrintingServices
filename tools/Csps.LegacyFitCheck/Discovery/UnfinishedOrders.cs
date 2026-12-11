using Csps.LegacyFitCheck.Mapping;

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
/// <param name="CouldNotCompute">The unfinished orders the import rules refused.</param>
internal sealed record UnfinishedOrdersResult(
    IReadOnlyList<UnfinishedRow> Rows,
    IReadOnlyList<StatusCount> CountsByStatus,
    int FullyPaid,
    int Owing,
    IReadOnlyList<UncomputedOrder> CouldNotCompute)
{
    /// <summary>Gets how many unfinished orders there are in all.</summary>
    public int Unfinished => Rows.Count + CouldNotCompute.Count;
}

/// <summary>Works out the unfinished legacy orders (D-04) with CSPS's own order rules, in memory only.</summary>
internal static class UnfinishedOrders
{
    public static UnfinishedOrdersResult Build(LegacyOrderSet set, DateTimeOffset now, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(set);

        return new UnfinishedOrdersResult([], [], 0, 0, []);
    }
}
