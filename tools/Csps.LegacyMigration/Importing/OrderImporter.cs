using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>Why a run stopped on one record. It holds the legacy id, an error code and field paths, never a value.</summary>
/// <param name="Entity">The legacy table of the record, one of the <see cref="LegacyReasons"/> table names.</param>
/// <param name="LegacyId">The legacy id of the record, or of the first record of the batch.</param>
/// <param name="Code">The application's error code.</param>
/// <param name="Paths">The field paths the error names.</param>
internal sealed record ImportFailure(string Entity, int LegacyId, string Code, IReadOnlyList<string> Paths);

/// <summary>What one kind of record did in a run.</summary>
/// <param name="Imported">How many were saved, or would be saved in a dry run.</param>
/// <param name="Skipped">How many were already in the target.</param>
/// <param name="Failure">The record the run stopped on, or null.</param>
internal sealed record ImportCounts(int Imported, int Skipped, ImportFailure? Failure = null);

/// <summary>
/// Imports the mapped orders one at a time, each in its own scope and transaction with all its parts (16 D-04), in legacy id order. An order whose
/// number is already in the target is skipped, so a second run changes nothing. A dry run only counts.
/// </summary>
internal static class OrderImporter
{
    /// <summary>Imports the orders, or counts them in a dry run. Stops on the first order the handler refuses.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="orders">The mapped orders; each must carry a snapshot.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="cancellationToken">Cancels the run between and during orders.</param>
    /// <returns>The counts, and the failure when the run stopped.</returns>
    public static async Task<ImportCounts> RunAsync(IServiceProvider provider, IEnumerable<MappedOrder> orders, bool dryRun, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(orders);

        var imported = 0;
        var skipped = 0;
        foreach (var order in orders.OrderBy(static order => order.LegacyId))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var snapshot = order.Snapshot ?? throw new InvalidOperationException("A rejected order reached the import.");
            if (await NumberTakenAsync(provider, snapshot.Number, cancellationToken).ConfigureAwait(false))
            {
                skipped++;
                continue;
            }

            if (dryRun)
            {
                imported++;
                continue;
            }

            var result = await ImportOneAsync(provider, snapshot, cancellationToken).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                imported++;
            }
            else if (result.Error.Code == OrderErrors.NumberTakenCode)
            {
                skipped++;
            }
            else
            {
                return new ImportCounts(imported, skipped, new ImportFailure(LegacyReasons.Orders, order.LegacyId, result.Error.Code, [.. result.Error.FieldErrors?.Keys ?? []]));
            }
        }

        return new ImportCounts(imported, skipped);
    }

    // A busy answer is tried once more, like a staff member pressing Save again. Each attempt has its own scope, so a failed save cannot touch the retry.
    private static async Task<Result<Guid>> ImportOneAsync(IServiceProvider provider, OrderImportSnapshot snapshot, CancellationToken cancellationToken)
    {
        var result = await AttemptAsync(provider, snapshot, cancellationToken).ConfigureAwait(false);
        return result.IsFailure && result.Error.Code == OrderErrors.BusyCode
            ? await AttemptAsync(provider, snapshot, cancellationToken).ConfigureAwait(false)
            : result;
    }

    private static async Task<Result<Guid>> AttemptAsync(IServiceProvider provider, OrderImportSnapshot snapshot, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var handler = scope.ServiceProvider.GetRequiredService<ImportOrderHandler>();
            return await handler.HandleAsync(snapshot, OrderImportRules.Default, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<bool> NumberTakenAsync(IServiceProvider provider, string number, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            return await scope.ServiceProvider.GetRequiredService<IOrders>().NumberTakenAsync(number, cancellationToken).ConfigureAwait(false);
        }
    }
}
