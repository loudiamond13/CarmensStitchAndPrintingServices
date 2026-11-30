using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// The shared reader for the hand-written markdown docs the doc tests check (the security review and the security
/// checklist): sections, tables, back-ticked names, the timestamp line and the private-detail detectors.
/// </summary>
internal static partial class MarkdownDoc
{
    // Each detector paired with a sample it must catch, so a broken pattern cannot pass silently.
    public static readonly (Regex Pattern, string Sample)[] PrivateDetails =
    [
        (EmailAddress(), "owner@example.invalid"),
        (UserProfilePath(), "C:/Users/someone/project"),
        (UserProfilePath(), "C:\\Users\\someone\\project"),
        (ConnectionString(), "Server=db1;Database=x"),
        (ConnectionString(), "Data Source=db1"),
        (LocalDbName(), "(localdb)\\MSSQLLocalDB"),
    ];

    /// <summary>Reads a doc by its repository path, with LF line ends whatever the checkout wrote.</summary>
    public static string Read(string relativePath)
    {
        var path = RepoRoot.PathOf(relativePath);
        File.Exists(path).ShouldBeTrue($"{relativePath} is missing.");
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    /// <summary>The lines under a <c>## </c> heading, up to the next <c>## </c> heading.</summary>
    public static List<string> SectionAfter(string text, string heading)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var start = Array.FindIndex(lines, line => string.Equals(line.Trim(), heading, StringComparison.Ordinal));
        start.ShouldBeGreaterThanOrEqualTo(0, $"The doc has no '{heading}' section.");

        return lines.Skip(start + 1).TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal)).ToList();
    }

    /// <summary>The first markdown table under a heading: its header cells and its rows.</summary>
    public static (List<string> Header, List<List<string>> Rows) TableAfter(string text, string heading)
    {
        var tableLines = SectionAfter(text, heading)
            .SkipWhile(line => !line.TrimStart().StartsWith('|'))
            .TakeWhile(line => line.TrimStart().StartsWith('|'))
            .ToList();
        tableLines.Count.ShouldBeGreaterThanOrEqualTo(2, $"The '{heading}' section has no markdown table.");
        TableSeparator().IsMatch(tableLines[1]).ShouldBeTrue($"The '{heading}' table's second line must be its |---| separator.");

        var header = Cells(tableLines[0]);
        var rows = new List<List<string>>();
        foreach (var line in tableLines.Skip(2))
        {
            var row = Cells(line);
            row.Count.ShouldBe(header.Count, $"A row in '{heading}' has {row.Count} cells instead of {header.Count}: {line.Trim()}");
            rows.Add(row);
        }

        return (header, rows);
    }

    /// <summary>The trimmed cells of one table line. An escaped pipe stays inside its cell. A lone pipe has no cells.</summary>
    public static List<string> Cells(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length < 2)
        {
            return [];
        }

        var inner = trimmed.Substring(1, trimmed.EndsWith('|') ? trimmed.Length - 2 : trimmed.Length - 1);
        return UnescapedPipe().Split(inner).Select(cell => cell.Trim()).ToList();
    }

    /// <summary>Whether the doc has the <c>*Created: ... · Updated: ...*</c> line.</summary>
    public static bool HasTimestampLine(string text) => TimestampLine().IsMatch(text.ReplaceLineEndings("\n"));

    /// <summary>Every email, local path, connection string or database name the detectors find in the text.</summary>
    public static List<string> PrivateDetailsIn(string text) =>
        PrivateDetails.Select(detector => detector.Pattern).Distinct()
            .SelectMany(pattern => pattern.Matches(text).Select(match => match.Value))
            .ToList();

    [GeneratedRegex(@"`(?<name>[^`]+)`", RegexOptions.CultureInvariant)]
    public static partial Regex BackTicked();

    [GeneratedRegex(@"^\*Created: \d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2} · Updated: \d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}\*$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex TimestampLine();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+\.[A-Za-z0-9.-]+", RegexOptions.CultureInvariant)]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"[A-Za-z]:[\\/]+Users[\\/]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UserProfilePath();

    [GeneratedRegex(@"\b(Server|Data Source|Initial Catalog|Database)\s*=", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ConnectionString();

    [GeneratedRegex(@"\(localdb\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LocalDbName();

    [GeneratedRegex(@"^\s*\|(\s*:?-{3,}:?\s*\|)+\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"(?<!\\)\|", RegexOptions.CultureInvariant)]
    private static partial Regex UnescapedPipe();
}
