using System.Reflection;
using System.Text.RegularExpressions;
using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Legacy.Shared.Mapping;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>Writes one batch of company expenses in its own scope and transaction. A test passes its own to prove the stop line.</summary>
/// <param name="provider">The tool's service provider.</param>
/// <param name="batch">The batch to write.</param>
/// <param name="cancellationToken">Cancels the write.</param>
/// <returns>How many were saved and skipped, or the application's refusal.</returns>
internal delegate Task<Result<CompanyExpenseImportResult>> ExpenseWriter(IServiceProvider provider, IReadOnlyList<CompanyExpenseImport> batch, CancellationToken cancellationToken);

/// <summary>
/// Imports the mapped company expenses in batches of 50 (16 D-04), in legacy id order. Each batch has its own scope, so a failed save cannot
/// leave tracked rows for the next batch. A legacy id already in the target is skipped by the handler, so a second run changes nothing.
/// A dry run only counts. When the handler refuses a batch, the failure names the first bad row by its own legacy id and carries the approved
/// "Legacy expense {id}: " messages.
/// </summary>
internal static partial class CompanyExpenseImporter
{
    /// <summary>How many expenses one handler call carries.</summary>
    public const int BatchSize = 50;

    // The fixed sentences of the expense rules and the import attribution: every public constant text that ends in a full stop.
    private static readonly HashSet<string> ApprovedSentences = new(
        new[] { typeof(ExpenseRules), typeof(ImportedAttribution) }
            .SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(static field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .Select(static field => (string)field.GetRawConstantValue()!)
            .Where(static text => text.EndsWith('.')),
        StringComparer.Ordinal);

    /// <summary>Imports the company expenses, or counts them in a dry run. Stops on the first batch the handler refuses.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="expenses">The mapped company expenses; each must carry an import.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="progress">Where the run notes the batch it reached.</param>
    /// <param name="cancellationToken">Cancels the run between and during batches.</param>
    /// <param name="writer">How one batch is written; the handler call when null. A writer given here ignores <paramref name="closing"/>.</param>
    /// <param name="closing">The audit entry saved in the transaction of the batch that closes the run; null for none.</param>
    /// <param name="ordersSaved">How many orders the run saved before the expenses, for the counts of the audit entry.</param>
    /// <returns>The counts, and the failure when the run stopped.</returns>
    public static async Task<ImportCounts> RunAsync(
        IServiceProvider provider,
        IEnumerable<MappedCompanyExpense> expenses,
        bool dryRun,
        RunProgress progress,
        CancellationToken cancellationToken,
        ExpenseWriter? writer = null,
        ClosingEntry? closing = null,
        int ordersSaved = 0)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(expenses);
        ArgumentNullException.ThrowIfNull(progress);

        var rows = expenses
            .OrderBy(static expense => expense.LegacyId)
            .Select(static expense => expense.Import ?? throw new InvalidOperationException("A rejected company expense reached the import."))
            .ToList();
        var imported = 0;
        var skipped = 0;
        foreach (var batch in Batches(rows))
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress.Reach(LegacyReasons.Expenses, batch[0].LegacyId);
            if (dryRun)
            {
                var present = await CountPresentAsync(provider, batch, cancellationToken).ConfigureAwait(false);
                imported += batch.Count - present;
                skipped += present;
                continue;
            }

            var write = writer ?? WriterFor(closing, batch, ordersSaved, imported);
            var result = await write(provider, batch, cancellationToken).ConfigureAwait(false);
            if (result.IsFailure)
            {
                return new ImportCounts(imported, skipped, Describe(batch, result.Error));
            }

            imported += result.Value.Saved;
            skipped += result.Value.Skipped;
            progress.CompanyExpensesWereSaved(result.Value.Saved);
        }

        return new ImportCounts(imported, skipped);
    }

    /// <summary>Splits the rows into batches of <see cref="BatchSize"/>, the last one possibly smaller.</summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="rows">The rows, in the order they are sent.</param>
    /// <returns>The batches.</returns>
    public static IReadOnlyList<IReadOnlyList<T>> Batches<T>(IReadOnlyList<T> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        return [.. rows.Chunk(BatchSize).Select(static chunk => (IReadOnlyList<T>)chunk)];
    }

    private static async Task<int> CountPresentAsync(IServiceProvider provider, IReadOnlyList<CompanyExpenseImport> batch, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var present = await scope.ServiceProvider.GetRequiredService<ICompanyExpenses>()
                .FindPresentLegacyIdsAsync([.. batch.Select(static row => row.LegacyId)], cancellationToken).ConfigureAwait(false);
            return present.Count;
        }
    }

    // The closing batch saves its audit entry in its own transaction; every other batch is a plain handler call.
    private static ExpenseWriter WriterFor(ClosingEntry? closing, IReadOnlyList<CompanyExpenseImport> batch, int ordersSaved, int expensesSavedBefore) =>
        closing is not null && closing.ClosesBatch(batch)
            ? (provider, rows, cancellationToken) => WriteAsync(provider, rows, closing, ordersSaved, expensesSavedBefore, cancellationToken)
            : (provider, rows, cancellationToken) => WriteAsync(provider, rows, null, 0, 0, cancellationToken);

    private static async Task<Result<CompanyExpenseImportResult>> WriteAsync(
        IServiceProvider provider,
        IReadOnlyList<CompanyExpenseImport> batch,
        ClosingEntry? closing,
        int ordersSaved,
        int expensesSavedBefore,
        CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var handler = scope.ServiceProvider.GetRequiredService<ImportCompanyExpensesHandler>();
            return closing is null
                ? await handler.HandleAsync(batch, cancellationToken).ConfigureAwait(false)
                : await closing.SaveWithEntryAsync(
                    scope.ServiceProvider,
                    token => handler.HandleAsync(batch, token),
                    saved => (ordersSaved, expensesSavedBefore + saved.Saved),
                    cancellationToken).ConfigureAwait(false);
        }
    }

    // The handler keys each failure "[index].field" and puts the approved "Legacy expense {id}: " sentence in each message. The stop line names the
    // first bad row by its own legacy id, the fields without the batch index, and prints only messages that carry that approved prefix.
    private static ImportFailure Describe(IReadOnlyList<CompanyExpenseImport> batch, Error error)
    {
        var keys = error.FieldErrors?.Keys.ToList() ?? [];
        var firstIndex = keys.Select(RowIndex).OfType<int>().DefaultIfEmpty(-1).Min();
        var legacyId = firstIndex >= 0 && firstIndex < batch.Count ? batch[firstIndex].LegacyId : batch[0].LegacyId;
        var fields = keys.Select(static key => key.Contains('.', StringComparison.Ordinal) ? key[(key.IndexOf('.', StringComparison.Ordinal) + 1)..] : key).Distinct(StringComparer.Ordinal).ToList();
        var messages = (error.FieldErrors?.OrderBy(static pair => RowIndex(pair.Key) ?? int.MaxValue).SelectMany(static pair => pair.Value) ?? [])
            .Where(static message => IsApproved(message))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return new ImportFailure(LegacyReasons.Expenses, legacyId, error.Code, fields, messages);
    }

    // A message is printed only when it is "Legacy expense {id}: " followed by exactly one of the fixed sentences the domain and the handler use.
    private static bool IsApproved(string message)
    {
        var match = ApprovedMessage().Match(message);
        return match.Success && ApprovedSentences.Contains(match.Groups["sentence"].Value);
    }

    private static int? RowIndex(string key)
    {
        var match = KeyIndex().Match(key);
        return match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : null;
    }

    [GeneratedRegex(@"^\[(\d{1,6})\]", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex KeyIndex();

    [GeneratedRegex(@"^Legacy expense \d{1,9}: (?<sentence>[^\r\n]{1,200})$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex ApprovedMessage();
}
