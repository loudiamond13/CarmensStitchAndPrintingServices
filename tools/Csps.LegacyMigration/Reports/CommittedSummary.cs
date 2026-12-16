using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Reports;

/// <summary>
/// The counts-only summary that is committed (16 D-09, D-11). It is written from a fixed template: counts, class keys, 15 D-numbers and the
/// words match, differ, pass and fail. A sum is never shown as a figure.
/// </summary>
internal static partial class CommittedSummary
{
    private const string Title = "# Legacy reconciliation summary";

    /// <summary>Saves the summary and keeps the <c>Created</c> value of a file that is already there.</summary>
    /// <param name="path">The summary file.</param>
    /// <param name="result">The reconciliation result.</param>
    /// <param name="now">The local time, with the PC's offset.</param>
    /// <returns>The file written.</returns>
    public static ReportWriteResult Save(string path, ReconciliationResult result, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(result);

        var created = KeptCreated(path) ?? Stamp(now);
        var text = Render(result, created, Stamp(now));
        var folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(path, text, new UTF8Encoding(false));
        return ReportWriteResult.Done(path);
    }

    /// <summary>Renders the summary text.</summary>
    /// <param name="result">The reconciliation result.</param>
    /// <param name="created">The created stamp.</param>
    /// <param name="updated">The updated stamp.</param>
    /// <returns>The text.</returns>
    internal static string Render(ReconciliationResult result, string created, string updated)
    {
        var text = new StringBuilder();
        Line(text, Title);
        Line(text, string.Create(CultureInfo.InvariantCulture, $"*Created: {created} · Updated: {updated}*"));
        Line(text);
        Line(text, "This file holds counts only. It has no amounts, names, emails or order numbers (16 D-09, D-11). The full report is private.");
        Line(text);
        Line(text, result.Passed ? "Result: pass" : "Result: fail");

        Line(text);
        Line(text, "## Counts per entity");
        Line(text);
        Line(text, "| Entity | Legacy | CSPS | Explained | Unexplained |");
        Line(text, "|---|---|---|---|---|");
        foreach (var entity in result.Entities)
        {
            var csps = entity.Measured ? Count(entity.Csps) : "not measured";
            Line(text, $"| {entity.Entity} | {Count(entity.Legacy)} | {csps} | {Count(entity.ExplainedCount)} | {Count(entity.Unexplained)} |");
        }

        Line(text);
        Line(text, "## Explained classes");
        Line(text);
        Line(text, "| Class | Ruling | Rows |");
        Line(text, "|---|---|---|");
        foreach (var explained in result.Explained)
        {
            Line(text, $"| {explained.Class.Key} | {explained.Class.Decision} | {Count(explained.Count)} |");
        }

        Line(text);
        Line(text, "## Sums");
        Line(text);
        Line(text, "| Sum | Result |");
        Line(text, "|---|---|");
        foreach (var sum in result.Sums)
        {
            Line(text, $"| {sum.Name} | {(sum.Matches ? "match" : "differ")} |");
        }

        Line(text);
        Line(text, "## Rows");
        Line(text);
        Line(text, "| Outcome | Rows |");
        Line(text, "|---|---|");
        Line(text, $"| Orders compared | {Count(result.Orders.Count)} |");
        Line(text, $"| Orders matching | {Count(result.Orders.Count(static row => row.Matches))} |");
        Line(text, $"| Orders differing | {Count(result.Orders.Count(static row => !row.Matches))} |");
        Line(text, $"| Skipped | {Count(result.Explained.Sum(static line => line.Count))} |");
        Line(text, $"| Rejected | {Count(result.Unexplained.Count)} |");

        Line(text);
        Line(text, "## Rejected by area");
        Line(text);
        Line(text, "| Area | Rows |");
        Line(text, "|---|---|");
        foreach (var area in result.Unexplained.GroupBy(static line => line.Area, StringComparer.Ordinal).OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            Line(text, $"| {area.Key} | {Count(area.Count())} |");
        }

        Line(text);
        Line(text, "## Rounding to two decimals");
        Line(text);
        Line(text, "| Entity | Normalized | Changed |");
        Line(text, "|---|---|---|");
        foreach (var rounding in result.Rounding)
        {
            Line(text, $"| {rounding.Entity} | {Count(rounding.Normalized)} | {Count(rounding.Changed)} |");
        }

        return text.ToString();
    }

    /// <summary>Formats a time as ISO 8601 with its offset.</summary>
    /// <param name="now">The time.</param>
    /// <returns>The stamp.</returns>
    internal static string Stamp(DateTimeOffset now) => now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    private static string? KeptCreated(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var match = CreatedStamp().Match(File.ReadAllText(path));
        return match.Success ? match.Groups["created"].Value : null;
    }

    private static string Count(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static void Line(StringBuilder text, string line = "") => text.Append(line).Append('\n');

    [GeneratedRegex(@"^\*Created: (?<created>\S+) · Updated: \S+\*\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex CreatedStamp();
}
