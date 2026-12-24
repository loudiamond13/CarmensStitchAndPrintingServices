using Csps.LegacyMigration.Reports;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>The kind of database a run describes.</summary>
internal enum ReconcileDatabase
{
    /// <summary>A database on this PC.</summary>
    Rehearsal,

    /// <summary>The live database on another server.</summary>
    Live,
}

/// <summary>What the reconcile step needs.</summary>
/// <param name="SourceConnection">The legacy restore.</param>
/// <param name="TargetConnection">The migrated target.</param>
/// <param name="PrivateReportFolder">Where the private report goes (a folder inside <c>_local</c>), or null to write none.</param>
/// <param name="SummaryPath">Where the committed summary goes, or null to write none.</param>
/// <param name="Clock">The clock the report timestamps come from; the system clock when null.</param>
/// <param name="RepositoryRoot">The repository root that holds <c>_local</c>; null finds the folder that holds the solution file.</param>
/// <param name="Database">The kind of database the target is.</param>
internal sealed record ReconcileRequest(string SourceConnection, string TargetConnection, string? PrivateReportFolder, string? SummaryPath, TimeProvider? Clock = null, string? RepositoryRoot = null, ReconcileDatabase Database = ReconcileDatabase.Rehearsal);

/// <summary>What the reconcile step found.</summary>
/// <param name="ExitCode">2 when anything is unexplained (even if a report was refused too), else 1 when a report was refused, else 0.</param>
/// <param name="Result">The full result. Its summary lines hold counts and pass or fail only.</param>
/// <param name="Summary">What the committed summary writer did, or null when no path was given.</param>
/// <param name="PrivateReport">What the private report writer did, or null when no folder was given.</param>
internal sealed record ReconcileOutcome(int ExitCode, ReconciliationResult Result, ReportWriteResult? Summary = null, ReportWriteResult? PrivateReport = null)
{
    /// <summary>Gets a value indicating whether a report was refused. It is true even when the exit code is 2, so both can be reported.</summary>
    public bool ReportsRefused => PrivateReport is { Written: false } || Summary is { Written: false };
}

/// <summary>
/// The reconcile step (MIG-07, 16 D-14): reads the legacy restore and the target again, compares them and exits 2 on any unexplained
/// difference. It uses nothing the import produced. A failure to read throws, and the host turns it into exit 1.
/// </summary>
internal static class ReconcileCommand
{
    /// <summary>The exit code when every difference is explained.</summary>
    public const int Passed = 0;

    /// <summary>The exit code when nothing is unexplained but a report was refused (the folder is outside the repository's <c>_local</c>, or the summary held a value the run read).</summary>
    public const int ReportRefused = 1;

    /// <summary>The exit code when anything is unexplained. It wins over a refused report.</summary>
    public const int Unexplained = 2;

    /// <summary>Reads both sides, compares them and writes the reports the request asks for.</summary>
    /// <param name="request">The two databases and the report paths.</param>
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

        return Finish(request, legacy, csps);
    }

    /// <summary>Does everything after the two reads: compares, builds the row lists, writes the reports the request asks for and picks the exit code.</summary>
    /// <param name="request">The report paths and connections.</param>
    /// <param name="legacy">The legacy side.</param>
    /// <param name="csps">The target side.</param>
    /// <param name="plantedRows">Row lists to use instead of the compared ones, for tests; null builds them from the two sides.</param>
    /// <returns>The exit code and the result.</returns>
    internal static ReconcileOutcome Finish(ReconcileRequest request, LegacySide legacy, CspsSide csps, RowComparisonResult? plantedRows = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var result = Reconciler.Compare(legacy, csps);
        var now = (request.Clock ?? TimeProvider.System).GetLocalNow();
        var rows = plantedRows ?? RowComparison.Compare(legacy, csps, result);

        ReportWriteResult? privateReport = null;
        if (request.PrivateReportFolder is { } folder)
        {
            privateReport = PrivateReport.Save(folder, result, rows, csps.UserNames, now, request.RepositoryRoot);
        }

        ReportWriteResult? summary = null;
        if (request.SummaryPath is { } summaryPath)
        {
            summary = CommittedSummary.Save(summaryPath, result, rows, ReadValues(legacy, csps, request), now, request.Database);
        }

        var outcome = new ReconcileOutcome(Passed, result, summary, privateReport);
        var exit = !result.Passed ? Unexplained : outcome.ReportsRefused ? ReportRefused : Passed;
        return outcome with { ExitCode = exit };
    }

    /// <summary>Builds every value the run read: the legacy side, the target side and the server and database of both connections.</summary>
    /// <param name="legacy">The legacy side.</param>
    /// <param name="csps">The target side.</param>
    /// <param name="request">The request that holds the two connection strings.</param>
    /// <returns>The values; some may be blank.</returns>
    internal static IEnumerable<string?> ReadValues(LegacySide legacy, CspsSide csps, ReconcileRequest request) =>
        legacy.ReadValues().Concat(csps.ReadValues()).Concat(ConnectionFacts(request));

    // The server and database names of both connections are read values too: the summary must never name them.
    private static IEnumerable<string> ConnectionFacts(ReconcileRequest request) =>
        new[] { request.SourceConnection, request.TargetConnection }
            .Select(static text => new SqlConnectionStringBuilder(text))
            .SelectMany(static builder => new[] { builder.DataSource, builder.InitialCatalog });
}
