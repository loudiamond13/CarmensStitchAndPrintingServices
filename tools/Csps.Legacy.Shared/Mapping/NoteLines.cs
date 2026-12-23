using System.Globalization;

namespace Csps.Legacy.Shared.Mapping;

/// <summary>The order-note lines of proposal P9 (15 D-34, D-54). Dates and pesos use the en-PH forms, written out so no machine setting changes them.</summary>
internal static class NoteLines
{
    /// <summary>The name a note line shows for the Legacy holder and for anyone with no staff match.</summary>
    public const string LegacyImportName = "Legacy import";

    private const string LineBreak = "\n";
    private const string Peso = "₱";

    private static readonly string[] Months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    /// <summary>The line for a deleted payment: <c>Legacy payment removed: Oct 6, 2026, ₱1,250.00, received by {name}, removed by {name}.</c></summary>
    /// <param name="date">The payment date, as a Manila date.</param>
    /// <param name="amount">The payment amount, at two decimals.</param>
    /// <param name="receivedBy">The receiver's name, or "Legacy import".</param>
    /// <param name="removedBy">Who removed it, or "Legacy import".</param>
    /// <returns>The note line.</returns>
    public static string RemovedPayment(DateOnly date, decimal amount, string receivedBy, string removedBy) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Legacy payment removed: {Months[date.Month - 1]} {date.Day}, {date.Year}, {Peso}{amount:N2}, received by {receivedBy}, removed by {removedBy}.");

    /// <summary>The line for a discount giver: <c>Legacy discount "{reason}" given by {name}.</c></summary>
    /// <param name="reason">The trimmed discount reason.</param>
    /// <param name="givenBy">The giver's name, or "Legacy import".</param>
    /// <returns>The note line.</returns>
    public static string DiscountGiver(string reason, string givenBy) => $"Legacy discount \"{reason}\" given by {givenBy}.";

    /// <summary>Joins the trimmed original note, then the removed-payment lines, then the discount lines, with line breaks.</summary>
    /// <param name="original">The legacy order note; blank means none.</param>
    /// <param name="removedPayments">The removed-payment lines, in payment id order.</param>
    /// <param name="discountGivers">The discount lines, in discount id order.</param>
    /// <returns>The order notes, or null when there is nothing to say.</returns>
    public static string? Compose(string? original, IEnumerable<string> removedPayments, IEnumerable<string> discountGivers)
    {
        ArgumentNullException.ThrowIfNull(removedPayments);
        ArgumentNullException.ThrowIfNull(discountGivers);

        var lines = new List<string>();
        if (!string.IsNullOrWhiteSpace(original))
        {
            lines.Add(original.Trim());
        }

        lines.AddRange(removedPayments);
        lines.AddRange(discountGivers);
        return lines.Count == 0 ? null : string.Join(LineBreak, lines);
    }
}
