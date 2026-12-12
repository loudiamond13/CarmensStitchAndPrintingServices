namespace Csps.LegacyFitCheck.Findings;

/// <summary>The outcome of the privacy self-check.</summary>
internal enum PrivacyVerdict
{
    /// <summary>No personal value was found in the summary.</summary>
    Clean,

    /// <summary>The summary holds a value the run read, so it must not be written.</summary>
    HeldPersonalValue,
}

/// <summary>The privacy verdict, and the section of the first clash when it is a refusal.</summary>
/// <param name="Verdict">Clean, or a refusal.</param>
/// <param name="Section">The heading path of the clash, never the value; null when clean.</param>
internal readonly record struct PrivacyReport(PrivacyVerdict Verdict, string? Section);

/// <summary>
/// The last guard before the counts-only summary is written (D-02): it looks for every personal-ish text the run read. A read value
/// shorter than three characters is too short to search for, a value that is an allowed list word may appear, and a value only
/// counts when it stands as a whole word (D-21). Any peso sign also refuses, because amounts stay in _local (D-08).
/// </summary>
internal static class PrivacySelfCheck
{
    private const int MinimumLength = 3;
    private const char PesoSign = '₱';
    private const string NoHeading = "a heading line";

    /// <summary>Checks the rendered summary against the values the run read.</summary>
    /// <param name="renderedSummary">The summary text.</param>
    /// <param name="readValues">Every personal-ish value the run read.</param>
    /// <param name="allowedWords">The list words that may appear in the summary.</param>
    /// <returns>Refused when any read value appears in the summary as a whole word (any letter case), or a peso sign appears.</returns>
    public static PrivacyVerdict Check(string renderedSummary, IEnumerable<string?> readValues, IEnumerable<string> allowedWords) =>
        Examine(renderedSummary, readValues, allowedWords).Verdict;

    /// <summary>
    /// The same check, and on a refusal it also names the section of the first clash in the text (D-22). The section is a heading the
    /// renderer printed, never the value, its length, its letters or its position.
    /// </summary>
    /// <param name="renderedSummary">The summary text.</param>
    /// <param name="readValues">Every personal-ish value the run read.</param>
    /// <param name="allowedWords">The list words that may appear in the summary.</param>
    /// <returns>The verdict, and the section heading when it is a refusal.</returns>
    public static PrivacyReport Examine(string renderedSummary, IEnumerable<string?> readValues, IEnumerable<string> allowedWords)
    {
        ArgumentNullException.ThrowIfNull(renderedSummary);
        ArgumentNullException.ThrowIfNull(readValues);
        ArgumentNullException.ThrowIfNull(allowedWords);

        var first = renderedSummary.IndexOf(PesoSign, StringComparison.Ordinal);
        var allowed = new HashSet<string>(allowedWords.Select(static word => word.Trim()), StringComparer.OrdinalIgnoreCase);
        foreach (var value in readValues.Select(static value => value?.Trim()).Where(static value => value is { Length: >= MinimumLength }).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (allowed.Contains(value!))
            {
                continue;
            }

            var at = IndexOfWholeWord(renderedSummary, value!);
            if (at >= 0 && (first < 0 || at < first))
            {
                first = at;
            }
        }

        return first < 0 ? new PrivacyReport(PrivacyVerdict.Clean, null) : new PrivacyReport(PrivacyVerdict.HeldPersonalValue, SectionAt(renderedSummary, first));
    }

    // A hit counts only when the characters just outside it are not letters or digits (D-21). A value that starts or ends with
    // punctuation is already bounded on that side, so it needs no check there. Returns the index of the first such hit, or -1.
    private static int IndexOfWholeWord(string text, string value)
    {
        var checkBefore = char.IsLetterOrDigit(value[0]);
        var checkAfter = char.IsLetterOrDigit(value[^1]);
        var from = 0;
        while (from <= text.Length - value.Length)
        {
            var at = text.IndexOf(value, from, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                return -1;
            }

            var end = at + value.Length;
            if ((!checkBefore || at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (!checkAfter || end == text.Length || !char.IsLetterOrDigit(text[end])))
            {
                return at;
            }

            from = at + 1;
        }

        return -1;
    }

    // The heading path at a position: the last "##" heading, then the "###" under it. A hit on a heading line itself names no heading,
    // because the heading would repeat the value. Text before any "##" is under the "#" title.
    private static string SectionAt(string text, int position)
    {
        string? title = null;
        string? major = null;
        string? minor = null;
        var lineStart = 0;
        while (lineStart <= position && lineStart < text.Length)
        {
            var lineEnd = text.IndexOf('\n', lineStart);
            if (lineEnd < 0)
            {
                lineEnd = text.Length;
            }

            var line = text.AsSpan(lineStart, lineEnd - lineStart).TrimEnd('\r');
            var isHeading = line.StartsWith("# ", StringComparison.Ordinal) || line.StartsWith("## ", StringComparison.Ordinal) || line.StartsWith("### ", StringComparison.Ordinal);
            if (isHeading && position < lineEnd)
            {
                return NoHeading;
            }

            if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                minor = line[4..].Trim().ToString();
            }
            else if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                major = line[3..].Trim().ToString();
                minor = null;
            }
            else if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                title = line[2..].Trim().ToString();
                major = null;
                minor = null;
            }

            lineStart = lineEnd + 1;
        }

        return major is null ? title ?? NoHeading : minor is null ? major : $"{major} > {minor}";
    }
}
