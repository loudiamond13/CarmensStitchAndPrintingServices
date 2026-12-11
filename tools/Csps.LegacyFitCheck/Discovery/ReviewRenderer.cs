using System.Globalization;
using System.Text;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>What the review verb counted. Counts only: nothing a table holds.</summary>
/// <param name="LegacyUsers">The user rows in the legacy restore.</param>
/// <param name="LiveStaff">The staff accounts on the live copy.</param>
/// <param name="ListFacts">Which list entries and which holder the live copy already has.</param>
internal sealed record ReviewSummary(int LegacyUsers, int LiveStaff, LiveListFacts ListFacts);

/// <summary>Turns the review counts into counts-only markdown.</summary>
internal static class ReviewRenderer
{
    public static string RenderSummary(ReviewSummary summary, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var facts = summary.ListFacts;
        var stamp = now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        return new StringBuilder()
            .Append("# Legacy review summary (counts only)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {stamp} · Updated: {stamp}*\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Legacy users: {summary.LegacyUsers}\n")
            .Append(CultureInfo.InvariantCulture, $"CSPS staff on the live copy: {summary.LiveStaff}\n")
            .Append(CultureInfo.InvariantCulture, $"Legacy holder present: {YesNo(facts.HolderPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Garments product type: {Garments(facts)}\n")
            .Append(CultureInfo.InvariantCulture, $"Cash payment method: {YesNo(facts.CashPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Others (order expenses): {YesNo(facts.OrderExpenseOthersPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Others (company expenses): {YesNo(facts.CompanyExpenseOthersPresent)}\n")
            .ToString();
    }

    private static string YesNo(bool value) => value ? "yes" : "no";

    private static string Garments(LiveListFacts facts) =>
        !facts.GarmentsPresent ? "absent" : facts.GarmentsRetired ? "present and retired" : "present";
}
