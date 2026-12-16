using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Legacy.Shared.Mapping;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// Imports the mapped company expenses in batches of 50 (16 D-04), in legacy id order. Each batch has its own scope, so a failed save cannot
/// leave tracked rows for the next batch. A legacy id already in the target is skipped by the handler, so a second run changes nothing.
/// A dry run only counts.
/// </summary>
internal static class CompanyExpenseImporter
{
    /// <summary>How many expenses one handler call carries.</summary>
    public const int BatchSize = 50;

    /// <summary>Imports the company expenses, or counts them in a dry run. Stops on the first batch the handler refuses.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="expenses">The mapped company expenses; each must carry an import.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="cancellationToken">Cancels the run between and during batches.</param>
    /// <returns>The counts, and the failure when the run stopped.</returns>
    public static async Task<ImportCounts> RunAsync(IServiceProvider provider, IEnumerable<MappedCompanyExpense> expenses, bool dryRun, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(expenses);

        var rows = expenses
            .OrderBy(static expense => expense.LegacyId)
            .Select(static expense => expense.Import ?? throw new InvalidOperationException("A rejected company expense reached the import."))
            .ToList();
        var imported = 0;
        var skipped = 0;
        foreach (var batch in Batches(rows))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var scope = provider.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                if (dryRun)
                {
                    var present = await scope.ServiceProvider.GetRequiredService<ICompanyExpenses>()
                        .FindPresentLegacyIdsAsync([.. batch.Select(static row => row.LegacyId)], cancellationToken).ConfigureAwait(false);
                    imported += batch.Count - present.Count;
                    skipped += present.Count;
                    continue;
                }

                var result = await scope.ServiceProvider.GetRequiredService<ImportCompanyExpensesHandler>().HandleAsync(batch, cancellationToken).ConfigureAwait(false);
                if (result.IsFailure)
                {
                    return new ImportCounts(imported, skipped, new ImportFailure(LegacyReasons.Expenses, batch[0].LegacyId, result.Error.Code, [.. result.Error.FieldErrors?.Keys ?? []]));
                }

                imported += result.Value.Saved;
                skipped += result.Value.Skipped;
            }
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
}
