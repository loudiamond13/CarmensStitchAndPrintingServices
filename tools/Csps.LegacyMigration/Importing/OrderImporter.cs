using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>Why a run stopped on one record. It holds the legacy id, an error code, field paths and approved messages, never a value.</summary>
/// <param name="Entity">The legacy table of the record, one of the <see cref="LegacyReasons"/> table names.</param>
/// <param name="LegacyId">The legacy id of the record the application refused.</param>
/// <param name="Code">The application's error code.</param>
/// <param name="Paths">The field paths the error names.</param>
/// <param name="RowMessages">Approved one-line sentences to print under the stop line; empty for an order, whose messages are not approved wording.</param>
internal sealed record ImportFailure(string Entity, int LegacyId, string Code, IReadOnlyList<string> Paths, IReadOnlyList<string>? RowMessages = null);

/// <summary>What one kind of record did in a run.</summary>
/// <param name="Imported">How many were saved, or would be saved in a dry run.</param>
/// <param name="Skipped">How many were already in the target.</param>
/// <param name="Failure">The record the run stopped on, or null.</param>
/// <param name="StoppedEarly">True when the run stopped on purpose after the number of orders it was asked for.</param>
internal sealed record ImportCounts(int Imported, int Skipped, ImportFailure? Failure = null, bool StoppedEarly = false);

/// <summary>Writes one order in its own scope and transaction. A test passes its own to prove the retry and the stops.</summary>
/// <param name="provider">The tool's service provider.</param>
/// <param name="snapshot">The order to write.</param>
/// <param name="cancellationToken">Cancels the write.</param>
/// <returns>The new order id, or the application's refusal.</returns>
internal delegate Task<Result<Guid>> OrderWriter(IServiceProvider provider, OrderImportSnapshot snapshot, CancellationToken cancellationToken);

/// <summary>
/// Imports the mapped orders one at a time, each in its own scope and transaction with all its parts (16 D-04), in legacy id order. An order whose
/// number is already in the target is skipped, so a second run changes nothing. A dry run only counts.
/// </summary>
internal static class OrderImporter
{
    /// <summary>Imports the orders, or counts them in a dry run. Stops on the first order the handler refuses.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="orders">The mapped orders; each must carry a snapshot, which is checked before the first write.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="progress">Where the run notes the order it reached.</param>
    /// <param name="cancellationToken">Cancels the run between and during orders.</param>
    /// <param name="stopAfter">Without a closing entry, stops cleanly after this many orders were saved. With one that ends at its order, the run ends at that order, saved or skipped. Null for no limit; a dry run ignores it.</param>
    /// <param name="writer">How one order is written; the handler call when null. A writer given here ignores <paramref name="closing"/>.</param>
    /// <param name="closing">The audit entry saved in the transaction of the order that closes the run; null for none.</param>
    /// <returns>The counts, and the failure when the run stopped.</returns>
    public static async Task<ImportCounts> RunAsync(
        IServiceProvider provider,
        IEnumerable<MappedOrder> orders,
        bool dryRun,
        RunProgress progress,
        CancellationToken cancellationToken,
        int? stopAfter = null,
        OrderWriter? writer = null,
        ClosingEntry? closing = null)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(progress);

        var rows = orders
            .OrderBy(static order => order.LegacyId)
            .Select(static order => (order.LegacyId, Snapshot: order.Snapshot ?? throw new InvalidOperationException("A rejected order reached the import.")))
            .ToList();
        var imported = 0;
        var skipped = 0;
        foreach (var (legacyId, snapshot) in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress.Reach(LegacyReasons.Orders, legacyId);
            if (await NumberTakenAsync(provider, snapshot.Number, cancellationToken).ConfigureAwait(false))
            {
                skipped++;
                if (closing?.EndsRunAfterOrder(legacyId) == true)
                {
                    return new ImportCounts(imported, skipped, null, StoppedEarly: true);
                }

                continue;
            }

            if (dryRun)
            {
                imported++;
                continue;
            }

            var write = writer ?? WriterFor(closing, legacyId);
            var result = await ImportOneAsync(provider, snapshot, write, cancellationToken).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                imported++;
                closing?.OrderWasSaved(legacyId);
                progress.OrdersWereSaved(1);
                if ((stopAfter is { } limit && imported >= limit) || closing?.EndsRunAfterOrder(legacyId) == true)
                {
                    return new ImportCounts(imported, skipped, null, StoppedEarly: true);
                }
            }
            else if (result.Error.Code == OrderErrors.NumberTakenCode)
            {
                skipped++;
                if (closing?.EndsRunAfterOrder(legacyId) == true)
                {
                    return new ImportCounts(imported, skipped, null, StoppedEarly: true);
                }
            }
            else
            {
                return new ImportCounts(imported, skipped, new ImportFailure(LegacyReasons.Orders, legacyId, result.Error.Code, [.. result.Error.FieldErrors?.Keys ?? []]));
            }
        }

        return new ImportCounts(imported, skipped);
    }

    // A busy answer is tried once more, like a staff member pressing Save again. Each attempt has its own scope, so a failed save cannot touch the retry.
    private static async Task<Result<Guid>> ImportOneAsync(IServiceProvider provider, OrderImportSnapshot snapshot, OrderWriter write, CancellationToken cancellationToken)
    {
        var result = await write(provider, snapshot, cancellationToken).ConfigureAwait(false);
        return result.IsFailure && result.Error.Code == OrderErrors.BusyCode
            ? await write(provider, snapshot, cancellationToken).ConfigureAwait(false)
            : result;
    }

    // The closing order saves its audit entry in its own transaction; every other order is a plain handler call.
    private static OrderWriter WriterFor(ClosingEntry? closing, int legacyId) =>
        closing is not null && closing.ClosesOrder(legacyId)
            ? (provider, snapshot, cancellationToken) => AttemptAsync(provider, snapshot, closing, legacyId, cancellationToken)
            : (provider, snapshot, cancellationToken) => AttemptAsync(provider, snapshot, null, legacyId, cancellationToken);

    private static async Task<Result<Guid>> AttemptAsync(IServiceProvider provider, OrderImportSnapshot snapshot, ClosingEntry? closing, int legacyId, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var handler = scope.ServiceProvider.GetRequiredService<ImportOrderHandler>();
            return closing is null
                ? await handler.HandleAsync(snapshot, OrderImportRules.Default, cancellationToken).ConfigureAwait(false)
                : await closing.SaveWithEntryAsync(
                    scope.ServiceProvider,
                    token => handler.HandleAsync(snapshot, OrderImportRules.Default, token),
                    _ => (legacyId, 0, 0),
                    cancellationToken).ConfigureAwait(false);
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
