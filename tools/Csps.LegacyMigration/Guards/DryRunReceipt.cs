using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Csps.LegacyMigration.Guards;

/// <summary>
/// What a passing dry run leaves for the real run (16 D-06, D-51): when it passed, the backup hash, the target, a hash of the rows still to import
/// and a hash of the matched staff accounts. Five fixed lines of times, hashes and the target identity; no name, amount or connection text.
/// The file sits in the git-ignored local folder.
/// </summary>
/// <param name="PassedAtUtc">When the dry run passed.</param>
/// <param name="BackupSha256">The SHA-256 of the backup file the dry run read (64 lowercase hex characters).</param>
/// <param name="Target">The target as <c>server|database|create date</c>.</param>
/// <param name="PlanHash">The hash of the legacy order numbers and company expense ids still to import (64 lowercase hex characters).</param>
/// <param name="StaffFingerprint">The hash of the matched staff account ids (64 lowercase hex characters).</param>
internal sealed partial record DryRunReceipt(DateTimeOffset PassedAtUtc, string BackupSha256, string Target, string PlanHash, string StaffFingerprint)
{
    /// <summary>How long a passing dry run counts for a real run.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(60);

    internal const string PassedAtKey = "passed-at-utc=";

    internal const string BackupKey = "backup-sha256=";

    internal const string TargetKey = "target=";

    internal const string PlanKey = "plan-hash=";

    internal const string StaffKey = "staff-fingerprint=";

    private const string TimeFormat = "O";

    /// <summary>Tells whether the dry run passed no more than the window ago and not in the future.</summary>
    /// <param name="now">The time of the real run.</param>
    /// <returns>True when the receipt is fresh.</returns>
    public bool IsFreshAt(DateTimeOffset now) => now >= PassedAtUtc && now - PassedAtUtc <= Window;

    /// <summary>Words the receipt as the lines of the file.</summary>
    /// <returns>The five lines, each ending in a newline.</returns>
    public string Format() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{PassedAtKey}{PassedAtUtc.ToUniversalTime().ToString(TimeFormat, CultureInfo.InvariantCulture)}\n{BackupKey}{BackupSha256}\n{TargetKey}{Target}\n{PlanKey}{PlanHash}\n{StaffKey}{StaffFingerprint}\n");

    /// <summary>Reads a receipt strictly: the five keys once each, in order, with well-formed values, and nothing else.</summary>
    /// <param name="text">The file text.</param>
    /// <returns>The receipt, or null when the text is anything else.</returns>
    public static DryRunReceipt? TryParse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var lines = text.Split('\n').Select(static line => line.TrimEnd('\r')).ToList();
        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        if (lines.Count != 5
            || Value(lines[0], PassedAtKey) is not { } passedText
            || !DateTimeOffset.TryParseExact(passedText, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var passedAt)
            || passedAt.Offset != TimeSpan.Zero
            || Value(lines[1], BackupKey) is not { } backup
            || Value(lines[2], TargetKey) is not { Length: > 0 } target
            || Value(lines[3], PlanKey) is not { } plan
            || Value(lines[4], StaffKey) is not { } staff
            || !Hash().IsMatch(backup)
            || !Hash().IsMatch(plan)
            || !Hash().IsMatch(staff))
        {
            return null;
        }

        return new DryRunReceipt(passedAt, backup, target, plan, staff);
    }

    /// <summary>Reads the receipt file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The receipt, or null when the file is missing, unreadable or not a receipt.</returns>
    public static async Task<DryRunReceipt?> ReadAsync(string path, CancellationToken cancellationToken)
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

    /// <summary>Saves the receipt, creating its folder when it is missing. The file is replaced in one move, so a real run never reads half a receipt.</summary>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A task that completes when the file is in place.</returns>
    public async Task SaveAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var folder = Path.GetDirectoryName(Path.GetFullPath(path)) ?? throw new IOException("The receipt path has no folder.");
        Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        await File.WriteAllTextAsync(temporary, Format(), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        File.Move(temporary, path, overwrite: true);
    }

    private static string? Value(string line, string key) => line.StartsWith(key, StringComparison.Ordinal) ? line[key.Length..] : null;

    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex Hash();
}
