using Csps.Application.Ports;
using Csps.Domain.Money;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// Imports the mapped money transfers (17 D-36), all in one transaction, in legacy id order. The staff money lock is taken first, as the app does,
/// so no balance changes while they are written. A dry run only counts.
/// </summary>
internal static class TransferImporter
{
    /// <summary>Imports the money transfers, or counts them in a dry run.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="transfers">The mapped money transfers; each must carry an import.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="progress">Where the run notes the transfer it reached.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The counts.</returns>
    public static async Task<ImportCounts> RunAsync(
        IServiceProvider provider,
        IEnumerable<MappedMoneyTransfer> transfers,
        bool dryRun,
        RunProgress progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(transfers);
        ArgumentNullException.ThrowIfNull(progress);

        var rows = transfers
            .OrderBy(static transfer => transfer.LegacyId)
            .Select(static transfer => transfer.Import ?? throw new InvalidOperationException("A rejected money transfer reached the import."))
            .ToList();
        if (dryRun || rows.Count == 0)
        {
            return new ImportCounts(rows.Count, 0);
        }

        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<CspsDbContext>();
            var unitOfWork = services.GetRequiredService<IUnitOfWork>();
            var moneyLock = services.GetRequiredService<IStaffMoneyLock>();
            var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
            await unitOfWork.InTransactionAsync(
                async token =>
                {
                    await moneyLock.LockAsync(token).ConfigureAwait(false);
                    foreach (var row in rows)
                    {
                        progress.Reach(LegacyReasons.Transfers, row.LegacyId);
                        context.MoneyTransfers.Add(Build(row, now));
                    }

                    return await unitOfWork.SaveChangesAsync(token).ConfigureAwait(false);
                },
                cancellationToken).ConfigureAwait(false);
        }

        progress.TransfersWereSaved(rows.Count);
        return new ImportCounts(rows.Count, 0);
    }

    // The plan made the same call before any write, so a refusal here is a fault of the tool.
    private static MoneyTransfer Build(MoneyTransferImport row, DateTimeOffset now)
    {
        var built = MoneyTransfer.Import(row.FromUserId, row.ToUserId, row.Amount, row.TransferDate, null, row.Attribution, now);
        return built.IsSuccess ? built.Value : throw new InvalidOperationException("A money transfer the plan accepted was refused by the domain.");
    }
}
