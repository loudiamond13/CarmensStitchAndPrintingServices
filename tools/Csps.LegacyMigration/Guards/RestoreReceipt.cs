using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Csps.LegacyMigration.Guards;

/// <summary>
/// The Phase 3 restore receipt as <c>Restore-LegacyReceipt.ps1</c> writes it: the backup's SHA-256 and the row count of every table
/// (<c>| Schema.Table | n |</c>, groups of thousands with a comma). It holds names and counts only.
/// </summary>
/// <param name="Sha256">The backup hash, 64 lowercase hex characters.</param>
/// <param name="TableRows">The row count of each table, by <c>Schema.Table</c>.</param>
internal sealed partial record RestoreReceipt(string Sha256, IReadOnlyDictionary<string, long> TableRows)
{
    private const string HashRow = "| .bak SHA-256 |";

    private const string TotalRow = "| Total rows |";

    private const string TablesHeading = "## Tables";

    /// <summary>Reads the receipt text strictly: one hash row, a table list with no repeated name, and a total that equals the sum of the tables.</summary>
    /// <param name="text">The file text.</param>
    /// <returns>The receipt, or null when the text does not have that shape.</returns>
    public static RestoreReceipt? TryParse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var lines = text.Split('\n').Select(static line => line.TrimEnd('\r')).ToList();
        var hashes = lines.Where(static line => line.StartsWith(HashRow, StringComparison.Ordinal)).Select(static line => Cell(line, HashRow)).ToList();
        var totals = lines.Where(static line => line.StartsWith(TotalRow, StringComparison.Ordinal)).Select(static line => Cell(line, TotalRow)).ToList();
        var headingAt = lines.IndexOf(TablesHeading);
        if (hashes.Count != 1 || !Hash().IsMatch(hashes[0]) || totals.Count != 1 || ParseCount(totals[0]) is not { } total || headingAt < 0)
        {
            return null;
        }

        var tables = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var line in lines.Skip(headingAt + 1).Where(static line => line.StartsWith('|')))
        {
            var row = TableRow().Match(line);
            if (!row.Success)
            {
                continue;
            }

            if (ParseCount(row.Groups["rows"].Value) is not { } rows || !tables.TryAdd(row.Groups["name"].Value, rows))
            {
                return null;
            }
        }

        return tables.Count > 0 && tables.Values.Sum() == total ? new RestoreReceipt(hashes[0], tables) : null;
    }

    /// <summary>Reads the receipt file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The receipt, or null when the file is missing, unreadable or not a receipt.</returns>
    public static async Task<RestoreReceipt?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            return TryParse(await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false));
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Cell(string line, string prefix) => line[prefix.Length..].Trim().TrimEnd('|').Trim();

    private static long? ParseCount(string text) =>
        long.TryParse(text.Trim(), NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var count) && count >= 0 ? count : null;

    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex Hash();

    // "| Schema.Table | 1,234 |": the heading row "| Schema.Table | Rows |" and the divider row do not match, because their last cell is not a number.
    [GeneratedRegex(@"^\|\s*(?<name>[^|\s][^|]*?)\s*\|\s*(?<rows>[0-9][0-9,]*)\s*\|\s*$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex TableRow();
}
