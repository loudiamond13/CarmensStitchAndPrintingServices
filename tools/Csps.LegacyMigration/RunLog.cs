using System.Globalization;
using Csps.Legacy.Shared.Mapping;
using Csps.LegacyMigration.Importing;

namespace Csps.LegacyMigration;

/// <summary>
/// The one place the tool words its progress (T-16-29, CWE-532). Every line is a fixed sentence with counts, legacy ids and reason keys only:
/// never a name, an amount, note text, a URL, a connection string or exception text.
/// </summary>
/// <param name="output">Where the progress lines go.</param>
/// <param name="error">Where the problem lines go.</param>
/// <param name="dryRun">True when nothing is written, so the sentences say "would be".</param>
internal sealed class RunLog(TextWriter output, TextWriter error, bool dryRun)
{
    /// <summary>Says how many orders were saved (or would be) and how many were already there.</summary>
    /// <param name="counts">The counts of the orders.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task OrdersAsync(ImportCounts counts) => Counts("Orders", counts);

    /// <summary>Says how many company expenses were saved (or would be) and how many were already there.</summary>
    /// <param name="counts">The counts of the company expenses.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task CompanyExpensesAsync(ImportCounts counts) => Counts("Company expenses", counts);

    /// <summary>Says which record the run stopped on, by table, legacy id, error code and field paths.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task StoppedAsync(ImportFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        var paths = failure.Paths.Count == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $" Fields: {string.Join(", ", failure.Paths)}.");
        return error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"The run stopped on {failure.Entity} {failure.LegacyId} ({failure.Code}).{paths} Run it again after fixing the cause: what is already saved is skipped."));
    }

    /// <summary>Says that the rows the map does not accept stopped the run before anything was written.</summary>
    /// <param name="rejected">The rejected rows.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task RejectedAsync(IReadOnlyList<RowNote> rejected)
    {
        ArgumentNullException.ThrowIfNull(rejected);

        foreach (var note in rejected.OrderBy(static note => note.Entity, StringComparer.Ordinal).ThenBy(static note => note.LegacyId))
        {
            await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Rejected: {note.Entity} {note.LegacyId} ({note.ReasonKey}).")).ConfigureAwait(false);
        }

        await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Rejected rows: {rejected.Count}. Nothing was written.")).ConfigureAwait(false);
    }

    /// <summary>Says that the people pairs changed, so the run stopped before anything was written (16 D-46).</summary>
    /// <param name="differences">The differences, pseudonyms and counts only.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task PeopleChangedAsync(IReadOnlyList<string> differences)
    {
        ArgumentNullException.ThrowIfNull(differences);

        await error.WriteLineAsync("The people pairs are not the ones the owner confirmed (15 D-30). Nothing was written.").ConfigureAwait(false);
        foreach (var line in differences)
        {
            await error.WriteLineAsync(line).ConfigureAwait(false);
        }

        await error.WriteLineAsync("Ask the owner to confirm the new pairs, then run again.").ConfigureAwait(false);
    }

    private Task Counts(string what, ImportCounts counts)
    {
        var verb = dryRun ? "would be imported" : "imported";
        return output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"{what}: {counts.Imported} {verb}, {counts.Skipped} skipped."));
    }
}
