using System.Globalization;
using System.Text;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>What the review verb counted. Counts only: nothing a table holds.</summary>
/// <param name="LegacyUsers">The user rows in the legacy restore.</param>
/// <param name="LiveStaff">The staff accounts on the live copy.</param>
internal sealed record ReviewSummary(int LegacyUsers, int LiveStaff);

/// <summary>Turns the review counts into counts-only markdown.</summary>
internal static class ReviewRenderer
{
    public static string RenderSummary(ReviewSummary summary, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var stamp = now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        return new StringBuilder()
            .Append("# Legacy review summary (counts only)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {stamp} · Updated: {stamp}*\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Legacy users: {summary.LegacyUsers}\n")
            .Append(CultureInfo.InvariantCulture, $"CSPS staff on the live copy: {summary.LiveStaff}\n")
            .ToString();
    }
}
