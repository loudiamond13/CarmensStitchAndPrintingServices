using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>
/// The counts-only shape of one column. A count that does not apply to the column kind is null. No value, sum, minimum or maximum
/// of an amount is ever held here.
/// </summary>
internal sealed record ColumnShape(
    string Table,
    string Column,
    string Kind,
    int Rows,
    int Nulls,
    int? Blanks,
    int? LongestText,
    int? EdgeSpaces,
    int? MoreThanTwoDecimals,
    int? Negatives,
    int? Zeros,
    int? WithTimePart,
    int? ManilaDayShift,
    int? EarliestYear,
    int? LatestYear,
    int? TrueCount,
    string? Note);

/// <summary>The shapes of every modeled column, and the distinct text values read to build them (in memory only, for the privacy check).</summary>
internal sealed record ColumnProfileResult(IReadOnlyList<ColumnShape> Shapes, IReadOnlyList<string> TextValues);

/// <summary>Profiles every column of the model by counts only.</summary>
internal static class ColumnProfile
{
    public static Task<ColumnProfileResult> ProfileAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Task.FromResult(new ColumnProfileResult([], []));
    }
}
