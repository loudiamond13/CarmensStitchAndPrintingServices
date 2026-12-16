namespace Csps.LegacyMigration.Reconciliation;

/// <summary>What the reconcile step needs. The report paths are for plan 16-18; this step writes no file.</summary>
/// <param name="SourceConnection">The legacy restore.</param>
/// <param name="TargetConnection">The migrated target.</param>
/// <param name="PrivateReportFolder">Where the private report goes, or null.</param>
/// <param name="SummaryPath">Where the committed summary goes, or null.</param>
internal sealed record ReconcileRequest(string SourceConnection, string TargetConnection, string? PrivateReportFolder, string? SummaryPath);

/// <summary>What the reconcile step found.</summary>
/// <param name="ExitCode">0 when everything is explained, 2 when anything is not.</param>
/// <param name="Result">The full result. Its summary lines hold counts and pass or fail only.</param>
internal sealed record ReconcileOutcome(int ExitCode, ReconciliationResult Result);

/// <summary>
/// The reconcile step (MIG-07, 16 D-14): reads the legacy restore and the target again, compares them and exits 2 on any unexplained
/// difference. It uses nothing the import produced. A failure to read throws, and the host turns it into exit 1.
/// </summary>
internal static class ReconcileCommand
{
    /// <summary>The exit code when every difference is explained.</summary>
    public const int Passed = 0;

    /// <summary>The exit code when anything is unexplained.</summary>
    public const int Unexplained = 2;

    /// <summary>Reads both sides and compares them.</summary>
    /// <param name="request">The two databases.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The exit code and the result.</returns>
    public static async Task<ReconcileOutcome> RunAsync(ReconcileRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var legacy = await LegacySide.ReadAsync(request.SourceConnection, cancellationToken).ConfigureAwait(false);
        CspsSide csps;
        var target = await TargetReadContext.OpenAsync(request.TargetConnection, cancellationToken).ConfigureAwait(false);
        await using (target.ConfigureAwait(false))
        {
            csps = await CspsSide.ReadAsync(target, cancellationToken).ConfigureAwait(false);
        }

        var result = Reconciler.Compare(legacy, csps);
        return new ReconcileOutcome(result.Passed ? Passed : Unexplained, result);
    }
}
