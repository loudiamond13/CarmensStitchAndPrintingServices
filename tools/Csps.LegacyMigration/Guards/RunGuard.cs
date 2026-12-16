using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Csps.LegacyMigration.Hosting;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyMigration.Guards;

/// <summary>What a real run checks against its dry run: the rows still to import and the matched staff accounts, as two hashes.</summary>
/// <param name="PlanHash">The hash from <see cref="RunFingerprints.PlanHash"/>.</param>
/// <param name="StaffFingerprint">The hash from <see cref="RunFingerprints.StaffFingerprint"/>.</param>
internal sealed record RunFacts(string PlanHash, string StaffFingerprint);

/// <summary>
/// Every check made before a write, in one place (16 D-06, D-07, P10). Each hook returns the refusal line, or null when the check passes; the
/// caller prints it and exits 2. The lines hold no name, amount, hash or connection text. The backup is hashed once per run, as a stream.
/// </summary>
/// <param name="seams">The databases, the clock and the four files.</param>
internal sealed partial class RunGuard(MigrationSeams seams)
{
    /// <summary>The backup file is not the file the Phase 3 receipt and the schema page name (16 D-07).</summary>
    public const string NotVerified = "This backup is not the verified file.";

    /// <summary>The table row counts of the restore are not the receipt's (the restore is not the verified backup).</summary>
    public const string RestoreDiffers = "The restore does not match the receipt.";

    /// <summary>The restore is not read-only (P10).</summary>
    public const string NotReadOnly = "The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first.";

    /// <summary>No passing dry run matches this backup, target and plan within the window (16 D-06).</summary>
    public const string NoFreshDryRun = "Run a dry run first: no recent passing dry run matches this backup and target.";

    /// <summary>The backup file or the restore receipt is missing or is not in the expected shape.</summary>
    public const string Unreadable = "The backup file or its receipt could not be read.";

    /// <summary>The matched staff accounts differ from the ones the dry run saw (16 D-51).</summary>
    public const string StaffChanged = "The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people.";

    /// <summary>The dry run passed but its receipt could not be saved.</summary>
    public const string ReceiptNotSaved = "The dry run passed, but its receipt could not be saved, so a real run will be refused.";

    private const int MinimumPrefixLength = 16;

    private string? _backupHash;

    /// <summary>Gets a warning to print and go on with, or null. A dry run on a restore that is not read-only sets it.</summary>
    public string? Warning { get; private set; }

    /// <summary>The checks before a dry run reads the restore: the backup, the table counts, and a warning when the restore is not read-only.</summary>
    /// <param name="cancellationToken">Cancels the checks.</param>
    /// <returns>The refusal line, or null.</returns>
    public async Task<string?> BeforeDryRunAsync(CancellationToken cancellationToken)
    {
        var restore = await CheckSourceAsync(cancellationToken).ConfigureAwait(false);
        if (restore.Refusal is not null)
        {
            return restore.Refusal;
        }

        Warning = restore.IsReadOnly ? null : NotReadOnly;
        return null;
    }

    /// <summary>The checks before a real run reads the restore: the same as a dry run, and the restore must be read-only.</summary>
    /// <param name="cancellationToken">Cancels the checks.</param>
    /// <returns>The refusal line, or null.</returns>
    public async Task<string?> BeforeImportAsync(CancellationToken cancellationToken)
    {
        var restore = await CheckSourceAsync(cancellationToken).ConfigureAwait(false);
        return restore.Refusal ?? (restore.IsReadOnly ? null : NotReadOnly);
    }

    /// <summary>The last check before the first write: a dry run passed less than the window ago on this backup, target and plan, with these staff accounts.</summary>
    /// <param name="facts">The hashes of this run.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>The refusal line, or null.</returns>
    public async Task<string?> BeforeFirstWriteAsync(RunFacts facts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var saved = await DryRunReceipt.ReadAsync(seams.Files.DryRunReceiptPath, cancellationToken).ConfigureAwait(false);
        if (saved is null
            || _backupHash is null
            || !saved.IsFreshAt(seams.Time.GetUtcNow())
            || saved.BackupSha256 != _backupHash
            || saved.Target != TargetIdentity(seams.LocalTargetConnection)
            || saved.PlanHash != facts.PlanHash)
        {
            return NoFreshDryRun;
        }

        return saved.StaffFingerprint == facts.StaffFingerprint ? null : StaffChanged;
    }

    /// <summary>Saves the receipt of a passing dry run.</summary>
    /// <param name="facts">The hashes of this run.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A line to print when the receipt could not be saved, or null.</returns>
    public async Task<string?> AfterDryRunAsync(RunFacts facts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var receipt = new DryRunReceipt(
            seams.Time.GetUtcNow(),
            _backupHash ?? throw new InvalidOperationException("The backup was not checked before the dry run passed."),
            TargetIdentity(seams.LocalTargetConnection),
            facts.PlanHash,
            facts.StaffFingerprint);
        try
        {
            await receipt.SaveAsync(seams.Files.DryRunReceiptPath, cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (IOException)
        {
            return ReceiptNotSaved;
        }
        catch (UnauthorizedAccessException)
        {
            return ReceiptNotSaved;
        }
    }

    // The target as "server|database". A later plan adds the database's create date (16-19).
    private static string TargetIdentity(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        return builder.DataSource + "|" + builder.InitialCatalog;
    }

    private async Task<(string? Refusal, bool IsReadOnly)> CheckSourceAsync(CancellationToken cancellationToken)
    {
        var files = seams.Files;
        var prefix = files.ExpectedHashPrefix.ToLowerInvariant();
        if (prefix.Length < MinimumPrefixLength || !HexText().IsMatch(prefix))
        {
            return (NotVerified, false);
        }

        var receipt = await RestoreReceipt.ReadAsync(files.ReceiptPath, cancellationToken).ConfigureAwait(false);
        var hash = await HashFileAsync(files.BackupPath, cancellationToken).ConfigureAwait(false);
        if (receipt is null || hash is null)
        {
            return (Unreadable, false);
        }

        if (hash != receipt.Sha256 || !hash.StartsWith(prefix, StringComparison.Ordinal))
        {
            return (NotVerified, false);
        }

        _backupHash = hash;
        var restore = await RestoreFacts.ReadAsync(seams.SourceConnection, cancellationToken).ConfigureAwait(false);
        return restore.TableRows.Count == receipt.TableRows.Count && restore.TableRows.All(row => receipt.TableRows.TryGetValue(row.Key, out var rows) && rows == row.Value)
            ? (null, restore.IsReadOnly)
            : (RestoreDiffers, false);
    }

    // The streamed SHA-256 of the file as 64 lowercase hex characters, or null when it cannot be read.
    private static async Task<string?> HashFileAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1 << 20, useAsync: true);
            await using (stream.ConfigureAwait(false))
            {
                return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false));
            }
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

    [GeneratedRegex("^[0-9a-f]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex HexText();
}
