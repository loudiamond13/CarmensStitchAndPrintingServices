using System.Text;
using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Findings;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Reports;

/// <summary>
/// The counts-only summary that is committed (16 D-09, D-11). It is written from a fixed template: counts, class keys, 15 D-numbers and the
/// words match, differ, pass, fail, rehearsal and live. A sum is never shown as a figure. Before it is written, the privacy self-check looks for every value
/// the run read and for a peso sign, and a clash means no file is written (T-16-41). A read value made only of digits, such as an order named
/// "2026", cannot identify a person, so it is skipped before the check (16 D-66). The skip is only here (16 D-70): the shared check and the
/// Phase 15 fit-check still search such values.
/// </summary>
internal static partial class CommittedSummary
{
    private const string Title = "# Legacy reconciliation summary";

    private static readonly Lazy<IReadOnlyList<string>> OwnWords = new(TemplateWords);

    /// <summary>Saves the summary, keeping the <c>Created</c> value of a file that is already there, or refuses when it holds a value the run read.</summary>
    /// <param name="path">The summary file.</param>
    /// <param name="result">The reconciliation result.</param>
    /// <param name="rows">The row lists, of which only the counts are used.</param>
    /// <param name="readValues">Every name, email, id, note, description and server or database name the run read.</param>
    /// <param name="now">The local time, with the PC's offset.</param>
    /// <param name="database">The kind of database the summary describes.</param>
    /// <returns>The file written, or the refusal with the section of the clash. A refusal leaves any earlier file as it was.</returns>
    public static ReportWriteResult Save(string path, ReconciliationResult result, RowComparisonResult rows, IEnumerable<string?> readValues, DateTimeOffset now, ReconcileDatabase database = ReconcileDatabase.Rehearsal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(readValues);

        var created = KeptCreated(path) ?? ReportFormat.Stamp(now);
        var text = Render(result, rows, created, ReportFormat.Stamp(now), database);

        var privacy = PrivacySelfCheck.Examine(text, readValues.Where(static value => !DigitsOnly(value)), OwnWords.Value);
        if (privacy.Verdict != PrivacyVerdict.Clean)
        {
            return ReportWriteResult.Refused(ReportRefusal.HeldPersonalValue, privacy.Section);
        }

        ReportFormat.Save(path, text);
        return ReportWriteResult.Done(path);
    }

    /// <summary>Renders the summary text.</summary>
    /// <param name="result">The reconciliation result.</param>
    /// <param name="rows">The row lists.</param>
    /// <param name="created">The created stamp.</param>
    /// <param name="updated">The updated stamp.</param>
    /// <param name="database">The kind of database the summary describes.</param>
    /// <returns>The text.</returns>
    internal static string Render(ReconciliationResult result, RowComparisonResult rows, string created, string updated, ReconcileDatabase database = ReconcileDatabase.Rehearsal)
    {
        var text = new StringBuilder();
        Line(text, Title);
        Line(text, $"*Created: {created} · Updated: {updated}*");
        Line(text);
        Line(text, "This file holds counts only. It has no amounts, names, emails or order numbers (16 D-09, D-11). The full report is private.");
        Line(text);
        Line(text, result.Passed ? "Result: pass" : "Result: fail");
        Line(text, "Database: " + Word(database));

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
        Line(text, $"| Transformed | {Count(rows.Transformed.Count)} |");
        Line(text, $"| Skipped | {Count(result.Explained.Sum(static line => line.Count))} |");
        Line(text, $"| Rejected | {Count(result.Unexplained.Count)} |");
        Line(text);
        Line(text, result.OrderRowsLine);
        Line(text);
        Line(text, result.PeopleAndTimesLine);
        Line(text);
        Line(text, result.MoneyOnHandLine);

        Line(text);
        Line(text, "## Transformed by reason");
        Line(text);
        Line(text, "| Reason | Rows |");
        Line(text, "|---|---|");
        foreach (var reason in rows.Transformed.GroupBy(static row => row.ReasonKey, StringComparer.Ordinal).OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            Line(text, $"| {reason.Key} | {Count(reason.Count())} |");
        }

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

    // The words and phrases the template itself prints. A value the run read that is exactly one of them is not a leak: it is the template's own word.
    private static IReadOnlyList<string> TemplateWords()
    {
        var empty = Reconciler.Compare(LegacySide.Empty, CspsSide.Empty);
        var fixedText = Render(empty, RowComparisonResult.Empty, string.Empty, string.Empty);
        string[] reasons = [RowComparison.TextTrimmed, RowComparison.TextChanged, RowComparison.NotesLinesAdded, RowComparison.MoneyTwoDecimals];

        return
        [
            .. Letters().Matches(fixedText).Select(static match => match.Value)
                .Concat(reasons.SelectMany(static key => Letters().Matches(key).Select(static match => match.Value)))
                .Concat(Enum.GetValues<ReconcileDatabase>().Select(Word))
                .Concat(empty.Entities.Select(static entity => entity.Entity))
                .Concat(empty.Sums.Select(static sum => sum.Name))
                .Concat(ReconcileArea.All)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    // The only words that say which database the summary describes. A real name is never printed.
    private static string Word(ReconcileDatabase database) => database == ReconcileDatabase.Live ? "live" : "rehearsal";

    private static string? KeptCreated(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var match = CreatedStamp().Match(File.ReadAllText(path));
        return match.Success ? match.Groups["created"].Value : null;
    }

    // True for a value that, trimmed, is not empty and holds digits only.
    private static bool DigitsOnly(string? value) =>
        value?.Trim() is { Length: > 0 } trimmed && trimmed.All(char.IsDigit);

    private static string Count(int value) => ReportFormat.Count(value);

    private static void Line(StringBuilder text, string line = "") => text.Append(line).Append('\n');

    [GeneratedRegex(@"^\*Created: (?<created>\S+) · Updated: \S+\*\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex CreatedStamp();

    [GeneratedRegex(@"\p{L}+", RegexOptions.CultureInvariant)]
    private static partial Regex Letters();
}
