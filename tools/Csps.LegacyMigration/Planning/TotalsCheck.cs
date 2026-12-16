using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Planning;

/// <summary>What the stored-versus-computed comparison of one order found.</summary>
/// <param name="Differing">The names of the figures that differ, such as "balance". Never an amount.</param>
/// <param name="TotalNotStored">True when the legacy order stores no total, so that figure was not compared (15 D-44).</param>
internal sealed record TotalsResult(IReadOnlyList<string> Differing, bool TotalNotStored);

/// <summary>
/// The stored-versus-computed check of 15 D-06. The legacy figures are read only to compare with the ones CSPS works out from the mapped parts;
/// they are never copied. Any difference, even one centavo, is a rejected row with the reason key <c>totals.differ</c>.
/// </summary>
internal static class TotalsCheck
{
    /// <summary>The figure names, in the order they are compared.</summary>
    public static IReadOnlyList<string> FigureNames { get; } = ["total", "discount", "paid", "balance", "expenses"];

    /// <summary>Compares the five stored figures with the ones of the order the domain built, by decimal value.</summary>
    /// <param name="stored">The legacy order row with its stored figures.</param>
    /// <param name="computed">The order the domain built from the mapped parts.</param>
    /// <returns>The figures that differ, and whether the total was stored at all.</returns>
    public static TotalsResult Compare(FullOrdersRow stored, Order computed)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(computed);

        var differing = new List<string>();
        if (stored.TotalAmount is { } total && total != computed.Total)
        {
            differing.Add("total");
        }

        if (stored.TotalDiscount != computed.DiscountTotal)
        {
            differing.Add("discount");
        }

        if (stored.PaidAmount != computed.PaidTotal)
        {
            differing.Add("paid");
        }

        if (stored.TotalBalance != computed.Balance)
        {
            differing.Add("balance");
        }

        if (stored.TotalExpenses != computed.ExpensesTotal)
        {
            differing.Add("expenses");
        }

        return new TotalsResult(differing, stored.TotalAmount is null);
    }
}
