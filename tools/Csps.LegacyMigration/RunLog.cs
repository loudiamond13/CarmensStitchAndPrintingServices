using System.Globalization;
using Csps.Legacy.Shared.Mapping;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Planning;

namespace Csps.LegacyMigration;

/// <summary>
/// The one place the tool words its progress (T-16-29, CWE-532). Every line is a fixed sentence with counts, legacy ids and reason keys only:
/// never a name, an amount, note text, a URL, a connection string or exception text.
/// </summary>
/// <param name="output">Where the progress lines go.</param>
/// <param name="error">Where the problem lines go.</param>
/// <param name="dryRun">True when nothing is written, so the sentences say "would be".</param>
internal sealed partial class RunLog(TextWriter output, TextWriter error, bool dryRun)
{
    /// <summary>The sentence a real run prints when it saved records and its closing audit entry was not recorded (16 D-86).</summary>
    public const string EntryNotSaved = "The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again.";

    /// <summary>Says how many orders were saved (or would be) and how many were already there.</summary>
    /// <param name="counts">The counts of the orders.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task OrdersAsync(ImportCounts counts) => Counts("Orders", counts);

    /// <summary>Says how many company expenses were saved (or would be) and how many were already there.</summary>
    /// <param name="counts">The counts of the company expenses.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task CompanyExpensesAsync(ImportCounts counts) => Counts("Company expenses", counts);

    /// <summary>Says how many money transfers were saved (or would be) and how many were already there.</summary>
    /// <param name="counts">The counts of the money transfers.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task TransfersAsync(ImportCounts counts) => Counts("Money transfers", counts);

    /// <summary>
    /// Says which record the run stopped on, by table, legacy id, error code and field paths, then the approved messages the application gave for
    /// the rows (expenses only). A code or path that is not plain is printed as "(field hidden)".
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task StoppedAsync(ImportFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        var paths = failure.Paths.Count == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $" Fields: {FieldPaths.Join(failure.Paths)}.");
        await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"The run stopped on {failure.Entity} {failure.LegacyId} ({FieldPaths.Printable(failure.Code)}).{paths} Run it again after fixing the cause: what is already saved is skipped.")).ConfigureAwait(false);
        foreach (var message in failure.RowMessages ?? [])
        {
            await error.WriteLineAsync(message).ConfigureAwait(false);
        }
    }

    /// <summary>Says that the rows the plan does not accept stopped the run before anything was written.</summary>
    /// <param name="rejected">The rejected rows.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task RejectedAsync(IReadOnlyList<PlanNote> rejected)
    {
        ArgumentNullException.ThrowIfNull(rejected);

        foreach (var note in rejected)
        {
            var detail = note.Detail is null ? string.Empty : ": " + note.Detail;
            await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Rejected: {note.Entity} {note.LegacyId} ({note.ReasonKey}{detail}).")).ConfigureAwait(false);
        }

        await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Rejected rows: {rejected.Count}. Nothing was written.")).ConfigureAwait(false);
    }

    /// <summary>
    /// Lists the rows the map changed on purpose (16 D-02), each with its reason. Money kept at two decimals is one count for each table
    /// (16 D-47): no value changed, so no row is listed alone.
    /// </summary>
    /// <param name="transformed">The transformed rows.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task TransformedAsync(IReadOnlyList<PlanNote> transformed)
    {
        ArgumentNullException.ThrowIfNull(transformed);

        foreach (var group in transformed.Where(static note => note.ReasonKey == LegacyReasons.MoneyTwoDecimals).GroupBy(static note => note.Entity).OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Transformed: {group.Key}, {group.Count()} rows ({LegacyReasons.MoneyTwoDecimals}).")).ConfigureAwait(false);
        }

        foreach (var note in transformed.Where(static note => note.ReasonKey != LegacyReasons.MoneyTwoDecimals))
        {
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Transformed: {note.Entity} {note.LegacyId} ({note.ReasonKey}).")).ConfigureAwait(false);
        }
    }

    /// <summary>Lists the rows listed without blocking, such as an order that stores no total (15 D-44).</summary>
    /// <param name="listed">The listed rows.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task ListedAsync(IReadOnlyList<PlanNote> listed)
    {
        ArgumentNullException.ThrowIfNull(listed);

        foreach (var note in listed)
        {
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Listed: {note.Entity} {note.LegacyId} ({note.ReasonKey}).")).ConfigureAwait(false);
        }
    }

    /// <summary>Lists the rows the import leaves out on purpose, each with its owner ruling.</summary>
    /// <param name="skipped">The skipped rows.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task SkippedAsync(IReadOnlyList<SkippedRow> skipped)
    {
        ArgumentNullException.ThrowIfNull(skipped);

        foreach (var row in skipped)
        {
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Skipped: {row.Entity} {row.Key} ({row.ReasonKey}, {row.Decision}).")).ConfigureAwait(false);
        }
    }

    /// <summary>Lists the orders in the target that are not legacy orders, before a real run (16 D-08).</summary>
    /// <param name="numbers">The CSPS order numbers.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task StaffOrdersAsync(IReadOnlyList<string> numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);

        if (numbers.Count == 0)
        {
            return;
        }

        await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Staff orders already in the target (not legacy orders), {numbers.Count}:")).ConfigureAwait(false);
        foreach (var number in numbers)
        {
            await output.WriteLineAsync("  " + number).ConfigureAwait(false);
        }
    }

    /// <summary>Says that a second real import was refused because the target already holds every legacy order (16 D-34).</summary>
    /// <returns>A task that completes when the line is written.</returns>
    public Task AlreadyImportedAsync() => error.WriteLineAsync(TargetFacts.AlreadyImportedSentence);

    /// <summary>Says that the run stopped on purpose after a number of orders.</summary>
    /// <param name="orders">How many orders were saved.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task StoppedAfterAsync(int orders) =>
        output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"The run stopped after {orders} orders, as asked. Run import again to finish the rest."));

    /// <summary>Says that a real run saved records but not its closing audit entry: one fixed sentence, no step name.</summary>
    /// <returns>A task that completes when the line is written.</returns>
    public Task EntryNotSavedAsync() => error.WriteLineAsync(EntryNotSaved);

    /// <summary>Says where a failed or cancelled run was: a fixed step name, the last legacy record it reached and what it saved.</summary>
    /// <param name="progress">The progress of the run.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task InterruptedAsync(RunProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var reached = progress.LastLegacyId is { } id ? string.Create(CultureInfo.InvariantCulture, $"{progress.LastEntity} {id}") : "none yet";
        return error.WriteLineAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"The run was in the step \"{RunProgress.NameOf(progress.Step)}\". Last legacy record reached: {reached}. Saved so far: {progress.OrdersSaved} orders, {progress.CompanyExpensesSaved} company expenses, {progress.TransfersSaved} money transfers."));
    }

    /// <summary>Says why a guard stopped the run before anything was written: one of the fixed refusal sentences of <c>RunGuard</c>.</summary>
    /// <param name="line">The refusal sentence.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task RefusedAsync(string line) => error.WriteLineAsync(line);

    /// <summary>Warns, and the run goes on: one of the fixed sentences of <c>RunGuard</c>.</summary>
    /// <param name="line">The sentence.</param>
    /// <returns>A task that completes when the line is written.</returns>
    public Task WarnedAsync(string line) => output.WriteLineAsync("Warning: " + line);

    /// <summary>Says that the people pairs changed, so the run stopped before anything was written (16 D-46).</summary>
    /// <param name="differences">The differences, pseudonyms and counts only.</param>
    /// <returns>A task that completes when the lines are written.</returns>
    public async Task PeopleChangedAsync(IReadOnlyList<string> differences)
    {
        ArgumentNullException.ThrowIfNull(differences);

        await error.WriteLineAsync("The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written.").ConfigureAwait(false);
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
