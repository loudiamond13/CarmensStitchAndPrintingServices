using Csps.Application.Ports;
using Csps.Domain.Time;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Planning;
using Csps.LegacyMigration.Reading;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// The <c>dry-run</c> and <c>import</c> verbs. Both read the legacy restore and the people of the target, then stop before anything is written
/// if the people pairs are not the confirmed ones (16 D-46). Both then build the <see cref="ImportPlan"/> over every row (16 D-01) and run the
/// read-only reference lookups (16 D-53); a rejected row stops the run, and so does a record of an earlier import that names another account than this
/// run would give it. A real run is also refused when the target already holds every legacy
/// order, company expense and money transfer (16 D-34). The dry run then counts. The import lists the staff orders in the target (16 D-08) and writes: Garments
/// first, then each order in its own transaction in legacy id order, then the company expenses in batches, then all money transfers at once
/// (17 D-36). Before anything is read, the backup file, the restore and its read-only flag are checked (16 D-07, P10). A real run also needs a passing dry run from the last hour on the same
/// backup, target and rows (16 D-06); a passing dry run saves that receipt. Right before the first write a real run reads everything again,
/// compares that read with the receipt and writes the rows of that read (16 D-71). A real run that saves at least one record writes one summary
/// audit entry of counts only (16 D-29), saved in the transaction of its last unit (16 D-72).
/// </summary>
internal static class ImportCommand
{
    /// <summary>Runs one verb.</summary>
    /// <param name="seams">The source and target databases, the clock and the run settings.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="progress">Where the run notes its step and the last record it reached.</param>
    /// <param name="output">Where the progress lines go.</param>
    /// <param name="error">Where the problem lines go.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(MigrationSeams seams, bool dryRun, RunProgress progress, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(seams);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var log = new RunLog(output, error, dryRun);
        var guard = new RunGuard(seams);
        progress.Enter(RunStep.CheckingBackup);
        var refusal = dryRun ? await guard.BeforeDryRunAsync(cancellationToken).ConfigureAwait(false) : await guard.BeforeImportAsync(cancellationToken).ConfigureAwait(false);
        if (refusal is not null)
        {
            await log.RefusedAsync(refusal).ConfigureAwait(false);
            return Program.Refused;
        }

        if (guard.Warning is { } warning)
        {
            await log.WarnedAsync(warning).ConfigureAwait(false);
        }

        progress.Enter(RunStep.ReadingLegacy);
        var set = await ReadSourceAsync(seams.SourceConnection, cancellationToken).ConfigureAwait(false);
        var clock = await new ToolCalendar(seams.Time).GetClockAsync(cancellationToken).ConfigureAwait(false);
        var provider = MigrationHost.Build(seams.LocalTargetConnection, seams.Time, Guid.NewGuid().ToString("N"), dryRun);
        await using (provider.ConfigureAwait(false))
        {
            var run = new RunContext(provider, seams, set, clock, dryRun, log, progress, guard);
            var prepared = await PrepareAsync(run, cancellationToken).ConfigureAwait(false);
            return prepared.ExitCode ?? await WriteAsync(run, prepared.Reading, cancellationToken).ConfigureAwait(false);
        }
    }

    // Everything before the first write: the people gate, the plan, the reference lookups, the D-34 refusal and the lists.
    private static async Task<Prepared> PrepareAsync(RunContext run, CancellationToken cancellationToken)
    {
        var reading = await ReadAllAsync(run, run.Set, cancellationToken).ConfigureAwait(false);
        if (await RefuseAsync(run, reading).ConfigureAwait(false) is { } refused)
        {
            return Prepared.Stop(refused);
        }

        // These hashes were just built from this read, so the check has nothing to compute again.
        if (!run.DryRun && await run.Guard.BeforeFirstWriteAsync(reading.Hashes, null, cancellationToken).ConfigureAwait(false) is { } notReady)
        {
            await run.Log.RefusedAsync(notReady).ConfigureAwait(false);
            return Prepared.Stop(Program.Refused);
        }

        await run.Log.TransformedAsync(reading.Plan.Transformed).ConfigureAwait(false);
        await run.Log.ListedAsync(reading.Plan.Listed).ConfigureAwait(false);
        await run.Log.SkippedAsync(reading.Plan.Skipped).ConfigureAwait(false);
        if (!run.DryRun)
        {
            await run.Log.StaffOrdersAsync(reading.Existing.StaffOrderNumbers).ConfigureAwait(false);
        }

        return new Prepared(reading, null);
    }

    // The writes of a real run, or the counts of a dry run: orders in legacy id order, the company expenses, then the money transfers. A real run reads everything again
    // first and writes the plan of that read.
    private static async Task<int> WriteAsync(RunContext run, Reading reading, CancellationToken cancellationToken)
    {
        var plan = reading.Plan;
        var existing = reading.Existing;
        if (!run.DryRun)
        {
            // The fresh read is the guard's recompute, so it runs after the guard's backup, count and read-only checks and just before the receipt compare.
            Reading? read = null;
            var notReady = await run.Guard.BeforeFirstWriteAsync(
                reading.Hashes,
                async token =>
                {
                    await run.Seams.AfterPrepare().ConfigureAwait(false);
                    read = await ReadAllAsync(run, await ReadSourceAsync(run.Seams.SourceConnection, token).ConfigureAwait(false), token).ConfigureAwait(false);
                    return read.PeopleDifferences.Count > 0 ? new RunFacts(string.Empty, string.Empty) : read.Hashes;
                },
                cancellationToken).ConfigureAwait(false);
            if (read is not null && await RefuseAsync(run, read).ConfigureAwait(false) is { } refused)
            {
                return refused;
            }

            if (notReady is not null)
            {
                await run.Log.RefusedAsync(notReady).ConfigureAwait(false);
                return Program.Refused;
            }

            var fresh = read ?? throw new InvalidOperationException("The first-write check passed without the fresh read.");
            run.Progress.Enter(RunStep.PreparingGarments);
            var garments = await GarmentsProductType.EnsureAsync(run.Provider, run.Seams.Time, cancellationToken).ConfigureAwait(false);
            plan = ImportPlan.Build(fresh.Set, fresh.People, fresh.StaffNames, garments, run.Clock.UtcNow, run.Clock.Today);
            existing = fresh.Existing;
        }

        var closing = run.DryRun ? null : ClosingEntry.For(plan, existing, run.Clock.UtcNow, run.Seams.StopAfterOrders, run.Seams.BeforeAuditSave);
        if (!run.DryRun)
        {
            await run.Seams.BeforeFirstSave().ConfigureAwait(false);
        }

        run.Progress.Enter(RunStep.SavingOrders);
        var orders = await OrderImporter.RunAsync(run.Provider, plan.Orders, run.DryRun, run.Progress, cancellationToken, run.Seams.StopAfterOrders, closing: closing).ConfigureAwait(false);
        await run.Log.OrdersAsync(orders).ConfigureAwait(false);
        if (orders.Failure is { } failure)
        {
            await run.Log.StoppedAsync(failure).ConfigureAwait(false);
            return Program.Failed;
        }

        if (orders.StoppedEarly)
        {
            if (await EntryWasLostAsync(run, closing, orders, new ImportCounts(0, 0), new ImportCounts(0, 0)).ConfigureAwait(false))
            {
                return Program.Failed;
            }

            await run.Log.StoppedAfterAsync(orders.Imported).ConfigureAwait(false);
            return Program.Succeeded;
        }

        run.Progress.Enter(RunStep.SavingCompanyExpenses);
        var expenses = await CompanyExpenseImporter.RunAsync(run.Provider, plan.CompanyExpenses, run.DryRun, run.Progress, cancellationToken, closing: closing).ConfigureAwait(false);
        await run.Log.CompanyExpensesAsync(expenses).ConfigureAwait(false);
        if (expenses.Failure is { } expenseFailure)
        {
            await run.Log.StoppedAsync(expenseFailure).ConfigureAwait(false);
            return Program.Failed;
        }

        run.Progress.Enter(RunStep.SavingTransfers);
        var transfers = await TransferImporter.RunAsync(run.Provider, plan.Transfers, run.DryRun, run.Progress, cancellationToken, closing, existing.TransferStateOf(plan)).ConfigureAwait(false);
        if (transfers.Failure is not null)
        {
            // The only refusal of this step: some of the transfers came into the target during the run.
            await run.Log.RefusedAsync(TargetFacts.TransfersPartlyThereSentence).ConfigureAwait(false);
            await EntryWasLostAsync(run, closing, orders, expenses, transfers).ConfigureAwait(false);
            return Program.Failed;
        }

        await run.Log.TransfersAsync(transfers).ConfigureAwait(false);

        if (run.DryRun && await run.Guard.AfterDryRunAsync(reading.Hashes, cancellationToken).ConfigureAwait(false) is { } notSaved)
        {
            await run.Log.RefusedAsync(notSaved).ConfigureAwait(false);
            return Program.Failed;
        }

        if (await EntryWasLostAsync(run, closing, orders, expenses, transfers).ConfigureAwait(false))
        {
            return Program.Failed;
        }

        run.Progress.Enter(RunStep.Finished);
        return Program.Succeeded;
    }

    /// <summary>
    /// Tells whether a real run saved records and ended without its summary entry (16 D-29): the closing unit was not saved, for example because
    /// the target changed under the run.
    /// </summary>
    /// <param name="closing">The closing entry of the run, or null for a dry run or a run with nothing left to save.</param>
    /// <param name="orders">What the order step saved.</param>
    /// <param name="expenses">What the company expense step saved.</param>
    /// <param name="transfers">What the money transfer step saved.</param>
    /// <returns>True when records were saved and the entry was not recorded.</returns>
    internal static bool EntryWasLost(ClosingEntry? closing, ImportCounts orders, ImportCounts expenses, ImportCounts transfers)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(expenses);
        ArgumentNullException.ThrowIfNull(transfers);

        return closing is { Recorded: false } && orders.Imported + expenses.Imported + transfers.Imported > 0;
    }

    // A run that lost its entry says so in the approved sentence and fails closed (16 D-86).
    private static async Task<bool> EntryWasLostAsync(RunContext run, ClosingEntry? closing, ImportCounts orders, ImportCounts expenses, ImportCounts transfers)
    {
        if (!EntryWasLost(closing, orders, expenses, transfers))
        {
            return false;
        }

        await run.Log.EntryNotSavedAsync().ConfigureAwait(false);
        return true;
    }

    // One read of everything a run decides on: the people gate, the plan with its reference lookups and the target facts. The first read and the
    // fresh read before the first write both come through here, so the two cannot drift.
    private static async Task<Reading> ReadAllAsync(RunContext run, LegacyImportSet set, CancellationToken cancellationToken)
    {
        run.Progress.Enter(RunStep.ReadingPeople);
        var (people, staff) = await ReadPeopleAsync(run.Provider, set, cancellationToken).ConfigureAwait(false);
        var differences = run.Seams.ConfirmedPeople.Differences(people);
        if (differences.Count > 0)
        {
            return Reading.PeopleChanged(differences);
        }

        run.Progress.Enter(RunStep.CheckingRows);
        var names = StaffDisplayNames.Build(staff);
        var garments = await GarmentsProductType.FindAsync(run.Provider, cancellationToken).ConfigureAwait(false) ?? GarmentsProductType.PendingId;
        var plan = ImportPlan.Build(set, people, names, garments, run.Clock.UtcNow, run.Clock.Today);
        plan = plan.WithRejected(await ReferenceChecks.FindMissingAsync(run.Provider, plan.Orders, plan.CompanyExpenses, plan.Transfers, cancellationToken).ConfigureAwait(false));
        var facts = await ReadFactsAsync(run.Provider, cancellationToken).ConfigureAwait(false);
        return new Reading(set, people, names, plan, facts, new RunFacts(RunFingerprints.PlanHash(plan, facts), RunFingerprints.StaffFingerprint(people)), []);
    }

    // The refusals a read can lead to, in order: the people changed, a rejected row, only some of the old transfers in the target, records there on another account, and (real run only) a target that already holds everything.
    private static async Task<int?> RefuseAsync(RunContext run, Reading reading)
    {
        if (reading.PeopleDifferences.Count > 0)
        {
            await run.Log.PeopleChangedAsync(reading.PeopleDifferences).ConfigureAwait(false);
            return Program.Refused;
        }

        if (reading.Plan.Rejected.Count > 0)
        {
            await run.Log.RejectedAsync(reading.Plan.Rejected).ConfigureAwait(false);
            return Program.Refused;
        }

        if (reading.Existing.TransferStateOf(reading.Plan) == TransferState.Some)
        {
            await run.Log.RefusedAsync(TargetFacts.TransfersPartlyThereSentence).ConfigureAwait(false);
            return Program.Refused;
        }

        if (ImportedPeople.Differ(reading.Plan, reading.Existing.People))
        {
            await run.Log.RefusedAsync(TargetFacts.OtherAccountSentence).ConfigureAwait(false);
            return Program.Refused;
        }

        if (!run.DryRun && reading.Existing.HoldsFullImport(reading.Plan))
        {
            await run.Log.AlreadyImportedAsync().ConfigureAwait(false);
            return Program.Refused;
        }

        return null;
    }

    private static async Task<LegacyImportSet> ReadSourceAsync(string connection, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(connection);
        await using (source.ConfigureAwait(false))
        {
            return await LegacyImportSource.ReadAsync(source, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<(LegacyPeople People, IReadOnlyList<LiveStaff> Staff)> ReadPeopleAsync(ServiceProvider provider, LegacyImportSet set, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var staff = await StaffReader.ReadStaffAsync(
                scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>(),
                scope.ServiceProvider.GetRequiredService<CspsDbContext>(),
                cancellationToken).ConfigureAwait(false);
            return (LegacyPeople.Build(set.Users, set.Roles, set.UserRoles, staff), staff);
        }
    }

    private static async Task<TargetFacts> ReadFactsAsync(ServiceProvider provider, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            return await TargetFacts.ReadAsync(scope.ServiceProvider.GetRequiredService<CspsDbContext>(), cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed record RunContext(ServiceProvider Provider, MigrationSeams Seams, LegacyImportSet Set, BusinessClock Clock, bool DryRun, RunLog Log, RunProgress Progress, RunGuard Guard);

    // What one read found: the rows, the people and the target as they were at that moment, and the two hashes of them.
    private sealed record Reading(
        LegacyImportSet Set,
        LegacyPeople People,
        IReadOnlyDictionary<Guid, string> StaffNames,
        ImportPlan Plan,
        TargetFacts Existing,
        RunFacts Hashes,
        IReadOnlyList<string> PeopleDifferences)
    {
        public static Reading PeopleChanged(IReadOnlyList<string> differences) => new(null!, null!, null!, null!, null!, null!, differences);
    }

    private sealed record Prepared(Reading Reading, int? ExitCode)
    {
        public static Prepared Stop(int exitCode) => new(null!, exitCode);
    }
}
