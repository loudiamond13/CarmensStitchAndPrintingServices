using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// The shared reader for the hand-written markdown docs the doc tests check (the security review and the security
/// checklist): sections, tables, back-ticked names, the timestamp line and the private-detail detectors.
/// </summary>
internal static partial class MarkdownDoc
{
    /// <summary>
    /// The only hosts a public doc may name: the reference sites it cites, the reserved example domain and the local
    /// machine. A "www." prefix is allowed too. Any other host or URL fails, so a real server or site name is not published.
    /// </summary>
    public static readonly string[] AllowedHosts =
    [
        "github.com", "learn.microsoft.com", "owasp.org", "cwe.mitre.org", "capec.mitre.org", "attack.mitre.org", "example.com", "localhost",
    ];

    // Each detector's samples are in MarkdownDocTests: one it must catch and one look-alike it must leave alone.
    private static readonly (string Name, Regex Pattern)[] PrivateDetectors =
    [
        ("email", EmailAddress()),
        ("user profile path", UserProfilePath()),
        ("work path", WorkPath()),
        ("home path", HomePath()),
        ("connection string", ConnectionString()),
        ("LocalDB name", LocalDbName()),
        ("IPv4 address", Ipv4Address()),
        ("URL host", UrlHost()),
        ("host name", HostName()),
    ];

    /// <summary>Reads a doc by its repository path, with LF line ends whatever the checkout wrote.</summary>
    public static string Read(string relativePath)
    {
        var path = RepoRoot.PathOf(relativePath);
        File.Exists(path).ShouldBeTrue($"{relativePath} is missing.");
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    /// <summary>The text split into lines, whatever the line ends.</summary>
    public static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    /// <summary>The lines under a <c>## </c> heading, up to the next <c># </c> or <c>## </c> heading.</summary>
    public static List<string> SectionAfter(string text, string heading)
    {
        var lines = Lines(text);
        var (start, end) = SectionRange(lines, heading);
        return lines[start..end].ToList();
    }

    /// <summary>
    /// The line range of a section's body: from the line after its heading up to the next <c># </c> or <c>## </c> heading.
    /// The heading must appear exactly once.
    /// </summary>
    public static (int Start, int End) SectionRange(string[] lines, string heading)
    {
        var starts = Enumerable.Range(0, lines.Length)
            .Where(index => string.Equals(lines[index].Trim(), heading, StringComparison.Ordinal))
            .ToList();
        starts.Count.ShouldBe(1, $"The doc must have exactly one '{heading}' heading (found {starts.Count}).");

        var end = starts[0] + 1;
        while (end < lines.Length && !lines[end].StartsWith("# ", StringComparison.Ordinal) && !lines[end].StartsWith("## ", StringComparison.Ordinal))
        {
            end++;
        }

        return (starts[0] + 1, end);
    }

    /// <summary>
    /// The first markdown table under a heading: its header cells and its rows. Any other line in the section that a
    /// renderer could show as a table (after a blank line, in a quote, or with no leading pipe) fails, so no row is skipped.
    /// </summary>
    public static (List<string> Header, List<List<string>> Rows) TableAfter(string text, string heading)
    {
        var lines = Lines(text);
        var section = SectionRange(lines, heading);
        var (tableStart, tableEnd) = TableRange(lines, section);
        var tableLines = lines[tableStart..tableEnd];

        var stray = Enumerable.Range(section.Start, section.End - section.Start)
            .Where(index => (index < tableStart || index >= tableEnd) && IsTableLike(lines[index]))
            .Select(index => lines[index].Trim())
            .ToList();
        stray.ShouldBeEmpty($"A table line sits outside the '{heading}' table: a blank line or text splits it, or a second table follows.");

        tableLines.Length.ShouldBeGreaterThanOrEqualTo(2, $"The '{heading}' section has no markdown table.");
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

    /// <summary>Every table-looking line of the doc that is not part of the table under one of the named headings.</summary>
    public static List<string> StrayTableLines(string text, params string[] tableHeadings)
    {
        var lines = Lines(text);
        var known = new HashSet<int>();
        foreach (var heading in tableHeadings)
        {
            var (tableStart, tableEnd) = TableRange(lines, SectionRange(lines, heading));
            known.UnionWith(Enumerable.Range(tableStart, tableEnd - tableStart));
        }

        return Enumerable.Range(0, lines.Length)
            .Where(index => !known.Contains(index) && IsTableLike(lines[index]))
            .Select(index => lines[index].Trim())
            .ToList();
    }

    /// <summary>Whether a renderer could show the line as part of a table: it starts with a pipe, also inside a quote, or it is a |---| separator.</summary>
    public static bool IsTableLike(string line)
    {
        var body = line.TrimStart(' ', '\t', '>');
        return body.StartsWith('|') || DelimiterRow().IsMatch(body);
    }

    // The first block of lines that start with a pipe inside the section.
    private static (int Start, int End) TableRange(string[] lines, (int Start, int End) section)
    {
        var start = section.Start;
        while (start < section.End && !lines[start].TrimStart().StartsWith('|'))
        {
            start++;
        }

        var end = start;
        while (end < section.End && lines[end].TrimStart().StartsWith('|'))
        {
            end++;
        }

        return (start, end);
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

    /// <summary>Whether the text names the id, not as the start of a longer id (CAPEC-1 is not found in CAPEC-112).</summary>
    public static bool ContainsId(string text, string id)
    {
        var index = text.IndexOf(id, StringComparison.Ordinal);
        while (index >= 0)
        {
            var end = index + id.Length;
            if (end == text.Length || !char.IsDigit(text[end]))
            {
                return true;
            }

            index = text.IndexOf(id, index + 1, StringComparison.Ordinal);
        }

        return false;
    }

    /// <summary>The accepted risk ids (AR-09-NN) that start a table row in the Phase 9 security record, in order.</summary>
    public static List<string> AcceptedRiskIds(string phase9Record) =>
        AcceptedRiskRow().Matches(phase9Record.ReplaceLineEndings("\n")).Select(match => match.Groups["id"].Value).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>Whether the doc has the <c>*Created: ... · Updated: ...*</c> line.</summary>
    public static bool HasTimestampLine(string text) => TimestampLine().IsMatch(text.ReplaceLineEndings("\n"));

    /// <summary>
    /// Every email, local path, connection string, database name, IP address, URL or host name the detectors find in the
    /// text, as "detector: value". Hosts on <see cref="AllowedHosts"/> are skipped.
    /// </summary>
    public static List<string> PrivateDetailsIn(string text) =>
        PrivateDetectors
            .SelectMany(detector => detector.Pattern.Matches(text)
                .Where(match => !match.Groups["host"].Success || !IsAllowedHost(match.Groups["host"].Value))
                .Select(match => $"{detector.Name}: {match.Value}"))
            .ToList();

    private static bool IsAllowedHost(string host)
    {
        var name = host.ToLowerInvariant();
        name = name.StartsWith("www.", StringComparison.Ordinal) ? name[4..] : name;
        return AllowedHosts.Contains(name, StringComparer.Ordinal);
    }

    [GeneratedRegex(@"`(?<name>[^`]+)`", RegexOptions.CultureInvariant)]
    public static partial Regex BackTicked();

    [GeneratedRegex(@"^\|\s*(?<id>AR-09-\d{2})\s*\|", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex AcceptedRiskRow();

    [GeneratedRegex(@"^\*Created: \d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2} · Updated: \d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}\*$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex TimestampLine();

    // The domain must end in two or more letters, so an action or package ref such as checkout@v7.0.1 is not an email.
    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"[A-Za-z]:[\\/]+Users[\\/]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex UserProfilePath();

    [GeneratedRegex(@"[A-Za-z]:[\\/]+Work[\\/]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex WorkPath();

    // An absolute /home/<name> or /Users/<name> path, not a home or Users folder inside a repository path.
    [GeneratedRegex(@"(?<![\w.~/-])/(?:home|Users)/[^/\s`)]+", RegexOptions.CultureInvariant)]
    private static partial Regex HomePath();

    // Four dotted numbers, not part of a longer dotted number such as a version.
    [GeneratedRegex(@"(?<![\w.])(?:\d{1,3}\.){3}\d{1,3}(?!\d)(?!\.\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Ipv4Address();

    [GeneratedRegex(@"\b[A-Za-z][A-Za-z0-9+.-]*://(?<host>[^/\s:?#)>\]`'""]+)", RegexOptions.CultureInvariant)]
    private static partial Regex UrlHost();

    // A lower-case dotted name that ends in a common top-level domain. File names such as deploy.test.ts or web.config do not.
    [GeneratedRegex(@"(?<![\w@./:-])(?<host>(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\.)+(?:com|net|org|io|ph|dev|app|co|info|biz|me|us|xyz|site|online|cloud|host|tech|internal|corp|lan))(?![\w-])", RegexOptions.CultureInvariant)]
    private static partial Regex HostName();

    [GeneratedRegex(@"\b(Server|Data Source|Initial Catalog|Database)\s*=", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ConnectionString();

    [GeneratedRegex(@"\(localdb\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LocalDbName();

    [GeneratedRegex(@"^\s*\|(\s*:?-{3,}:?\s*\|)+\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"^\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)+\|?\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex DelimiterRow();

    [GeneratedRegex(@"(?<!\\)\|", RegexOptions.CultureInvariant)]
    private static partial Regex UnescapedPipe();
}
