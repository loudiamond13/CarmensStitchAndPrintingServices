using System.Globalization;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration;

// The lines of the target guard and the reconcile verb. Like the rest of the run log, each line is a fixed sentence: no exception text and no connection string.
internal sealed partial class RunLog
{
    /// <summary>Shows the server and database of a remote target, so the owner can see where the run goes (16 D-21).</summary>
    /// <param name="server">The server name.</param>
    /// <param name="database">The database name.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task TargetShownAsync(string server, string database)
    {
        await output.WriteLineAsync("Target server: " + server).ConfigureAwait(false);
        await output.WriteLineAsync("Target database: " + database).ConfigureAwait(false);
    }

    /// <summary>Asks the owner to type the database name back before a real run goes on.</summary>
    /// <returns>A task that completes when the line is written.</returns>
    public Task TypeNameAsync() => output.WriteLineAsync("Type the database name to continue:");

    /// <summary>Prints a fixed sentence that does not stop the run, as it is.</summary>
    /// <param name="line">The sentence.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task NoticeAsync(string line) => output.WriteLineAsync(line);

    /// <summary>
    /// Prints what the reconcile verb found: the counts-only summary lines of the result, then for each report either that it was written or
    /// why it was not. A refusal names its kind and its section, never a value.
    /// </summary>
    /// <param name="outcome">The outcome of the reconcile step.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task ReconciledAsync(ReconcileOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        foreach (var line in outcome.Result.SummaryLines())
        {
            await output.WriteLineAsync(line).ConfigureAwait(false);
        }

        await ReportLineAsync("private report", outcome.PrivateReport).ConfigureAwait(false);
        await ReportLineAsync("committed summary", outcome.Summary).ConfigureAwait(false);
    }

    private async Task ReportLineAsync(string name, ReportWriteResult? report)
    {
        if (report is null)
        {
            return;
        }

        if (report.Written)
        {
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Written: the {name}.")).ConfigureAwait(false);
            return;
        }

        var why = report.Refusal switch
        {
            ReportRefusal.FolderOutsideLocal => "its folder is not inside the private _local folder",
            ReportRefusal.LocalFolderIsALink => "the private _local folder is a link to another place, which is refused on purpose",
            _ => "it would hold a value the run read",
        };
        var where = report.Section is { Length: > 0 } section ? string.Create(CultureInfo.InvariantCulture, $" Section: {section}.") : string.Empty;
        await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Not written: the {name}, because {why}.{where}")).ConfigureAwait(false);
    }
}
