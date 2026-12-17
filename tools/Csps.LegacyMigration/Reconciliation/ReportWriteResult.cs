namespace Csps.LegacyMigration.Reconciliation;

/// <summary>Why a report was not written.</summary>
internal enum ReportRefusal
{
    /// <summary>Nothing was refused.</summary>
    None,

    /// <summary>The private folder is not inside the repository's own <c>_local</c> folder, so the private report would leave the private area (T-16-42).</summary>
    FolderOutsideLocal,

    /// <summary>The repository's own <c>_local</c> folder is a link to another place, which is refused on purpose (T-16-87).</summary>
    LocalFolderIsALink,

    /// <summary>The committed summary held a value the run read, or a peso sign (T-16-41).</summary>
    HeldPersonalValue,
}

/// <summary>What a report writer did. A refusal names the section of the clash, never the value.</summary>
/// <param name="Path">The file written, or null when the writer refused.</param>
/// <param name="Refusal">Why nothing was written, or None.</param>
/// <param name="Section">The heading path of the clash for a privacy refusal, or null.</param>
internal sealed record ReportWriteResult(string? Path, ReportRefusal Refusal, string? Section)
{
    /// <summary>Gets a value indicating whether the file was written.</summary>
    public bool Written => Refusal == ReportRefusal.None;

    /// <summary>Builds the result of a file that was written.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The result.</returns>
    public static ReportWriteResult Done(string path) => new(path, ReportRefusal.None, null);

    /// <summary>Builds the result of a refusal.</summary>
    /// <param name="refusal">Why.</param>
    /// <param name="section">The section of the clash, or null.</param>
    /// <returns>The result.</returns>
    public static ReportWriteResult Refused(ReportRefusal refusal, string? section = null) => new(null, refusal, section);
}
