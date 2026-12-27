using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Money;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Csps.LegacyMigration.Planning;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// Imports the mapped money transfers (17 D-36), all in one transaction with the closing audit entry, in legacy id order. The staff money lock is
/// taken first, as the app does. The target is read again after the lock, and the transfers are added only when none of them is there. A dry run
/// only counts.
/// </summary>
internal static class TransferImporter
{
    private static readonly Error AlreadyThere = Error.Conflict("transfers.already-there", "The money transfers are already there.");
    private static readonly Error PartlyThere = Error.Conflict("transfers.partly-there", TargetFacts.TransfersPartlyThereSentence);

    /// <summary>Imports the money transfers, or counts them in a dry run.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="transfers">The mapped money transfers; each must carry an import.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="progress">Where the run notes the transfer it reached.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <param name="closing">The closing entry of the run. The transfers are written only when they are its closing unit; otherwise they were already there.</param>
    /// <param name="existing">What the target held when it was read; a dry run counts from it.</param>
    /// <returns>The counts, and a failure when only some of the transfers are there (17 D-38).</returns>
    public static async Task<ImportCounts> RunAsync(
        IServiceProvider provider,
        IEnumerable<MappedMoneyTransfer> transfers,
        bool dryRun,
        RunProgress progress,
        CancellationToken cancellationToken,
        ClosingEntry? closing = null,
        TransferState existing = TransferState.None)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(transfers);
        ArgumentNullException.ThrowIfNull(progress);

        cancellationToken.ThrowIfCancellationRequested();
        var rows = transfers
            .OrderBy(static transfer => transfer.LegacyId)
            .Select(static transfer => transfer.Import ?? throw new InvalidOperationException("A rejected money transfer reached the import."))
            .ToList();
        if (dryRun && existing == TransferState.None)
        {
            return new ImportCounts(rows.Count, 0);
        }

        if (dryRun || closing is not { ClosesTransfers: true })
        {
            return new ImportCounts(0, rows.Count);
        }

        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var result = await closing.SaveWithEntryAsync(
                scope.ServiceProvider,
                token => AddAllAsync(scope.ServiceProvider, rows, progress, token),
                saved => (null, progress.CompanyExpensesSaved, saved),
                cancellationToken).ConfigureAwait(false);
            if (result.IsFailure)
            {
                return result.Error == PartlyThere
                    ? new ImportCounts(0, 0, new ImportFailure(LegacyReasons.Transfers, rows[0].LegacyId, PartlyThere.Code, []))
                    : new ImportCounts(0, rows.Count);
            }
        }

        progress.TransfersWereSaved(rows.Count);
        return new ImportCounts(rows.Count, 0);
    }

    // Another run can have saved them since this run read the target. The lock keeps that out from here to the commit.
    private static async Task<Result<int>> AddAllAsync(IServiceProvider services, List<MoneyTransferImport> rows, RunProgress progress, CancellationToken cancellationToken)
    {
        var context = services.GetRequiredService<CspsDbContext>();
        await services.GetRequiredService<IStaffMoneyLock>().LockAsync(cancellationToken).ConfigureAwait(false);
        var state = TransferPresence.Of(rows, await TransferPresence.ReadAsync(context, cancellationToken).ConfigureAwait(false));
        if (state != TransferState.None)
        {
            return Result.Failure<int>(state == TransferState.All ? AlreadyThere : PartlyThere);
        }

        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        foreach (var row in rows)
        {
            progress.Reach(LegacyReasons.Transfers, row.LegacyId);
            context.MoneyTransfers.Add(Build(row, now));
        }

        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(rows.Count);
    }

    // The plan made the same call before any write, so a refusal here is a fault of the tool.
    private static MoneyTransfer Build(MoneyTransferImport row, DateTimeOffset now)
    {
        var built = MoneyTransfer.Import(row.FromUserId, row.ToUserId, row.Amount, row.TransferDate, null, row.Attribution, now);
        return built.IsSuccess ? built.Value : throw new InvalidOperationException("A money transfer the plan accepted was refused by the domain.");
    }
}
