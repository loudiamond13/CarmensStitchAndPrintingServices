namespace Csps.LegacyMigration.Guards;

/// <summary>
/// The files the source guards read and write (16 D-06, D-07). There is no default: every caller names all four, so a guard can never be
/// switched off by leaving a path out. The paths never come from the command line.
/// </summary>
/// <param name="BackupPath">The verified <c>.bak</c> the legacy restore came from.</param>
/// <param name="ReceiptPath">The Phase 3 restore receipt, with the backup hash and the table row counts.</param>
/// <param name="ExpectedHashPrefix">The start of the backup's SHA-256 that is committed in the schema page.</param>
/// <param name="DryRunReceiptPath">The file a passing dry run writes and a real run reads.</param>
internal sealed record RunFiles(string BackupPath, string ReceiptPath, string ExpectedHashPrefix, string DryRunReceiptPath)
{
    internal const string LocalFolder = "_local";

    internal const string BackupFileName = "legacy-20261006.bak";

    internal const string ReceiptFileName = "legacy-receipt.md";

    internal const string DryRunFolder = "legacy-migration";

    internal const string DryRunFileName = "dry-run.txt";

    /// <summary>The files on the owner's PC, all inside the git-ignored <c>_local</c> folder of the repository.</summary>
    /// <param name="expectedHashPrefix">The committed start of the backup hash.</param>
    /// <returns>The four paths.</returns>
    public static RunFiles OnOwnerPc(string expectedHashPrefix)
    {
        var local = Path.Combine(RepositoryRoot(), LocalFolder);
        return new RunFiles(
            Path.Combine(local, BackupFileName),
            Path.Combine(local, ReceiptFileName),
            expectedHashPrefix,
            Path.Combine(local, DryRunFolder, DryRunFileName));
    }

    // The folder that holds Csps.slnx, found from where the tool runs; the current folder when there is none, so the files are then simply missing.
    internal static string RepositoryRoot()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
                {
                    return directory.FullName;
                }
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
