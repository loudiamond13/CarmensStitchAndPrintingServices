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
/// read-only reference lookups (16 D-53); a rejected row stops the run. A real run is also refused when the target already holds every legacy
/// order and company expense (16 D-34). The dry run then counts. The import lists the staff orders in the target (16 D-08) and writes: Garments
/// first, then each order in its own transaction in legacy id order, then the company expenses in batches. Before anything is read, the backup
/// file, the restore and its read-only flag are checked (16 D-07, P10). A real run also needs a passing dry run from the last hour on the same
/// backup, target and rows (16 D-06); a passing dry run saves that receipt. A real run that saved at least one record ends with one summary audit
/// entry of counts only (16 D-29).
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
            return prepared.ExitCode ?? await WriteAsync(run, prepared, cancellationToken).ConfigureAwait(false);
        }
    }

    // Everything before the first write: the people gate, the plan, the reference lookups, the D-34 refusal and the lists.
    private static async Task<Prepared> PrepareAsync(RunContext run, CancellationToken cancellationToken)
    {
        run.Progress.Enter(RunStep.ReadingPeople);
        var (people, staff) = await ReadPeopleAsync(run.Provider, run.Set, cancellationToken).ConfigureAwait(false);
        var differences = run.Seams.ConfirmedPeople.Differences(people);
        if (differences.Count > 0)
        {
            await run.Log.PeopleChangedAsync(differences).ConfigureAwait(false);
            return Prepared.Stop(Program.Refused);
        }

        run.Progress.Enter(RunStep.CheckingRows);
        var names = StaffDisplayNames.Build(staff);
        var garments = await GarmentsProductType.FindAsync(run.Provider, cancellationToken).ConfigureAwait(false) ?? GarmentsProductType.PendingId;
        var plan = ImportPlan.Build(run.Set, people, names, garments, run.Clock.UtcNow, run.Clock.Today);
        plan = plan.WithRejected(await ReferenceChecks.FindMissingAsync(run.Provider, plan.Orders, plan.CompanyExpenses, cancellationToken).ConfigureAwait(false));
        if (plan.Rejected.Count > 0)
        {
            await run.Log.RejectedAsync(plan.Rejected).ConfigureAwait(false);
            return Prepared.Stop(Program.Refused);
        }

        var facts = await ReadFactsAsync(run.Provider, cancellationToken).ConfigureAwait(false);
        if (!run.DryRun && facts.HoldsFullImport(plan))
        {
            await run.Log.AlreadyImportedAsync().ConfigureAwait(false);
            return Prepared.Stop(Program.Refused);
        }

        var runFacts = new RunFacts(RunFingerprints.PlanHash(plan, facts), RunFingerprints.StaffFingerprint(people));
        if (!run.DryRun && await run.Guard.BeforeFirstWriteAsync(runFacts, cancellationToken).ConfigureAwait(false) is { } notReady)
        {
            await run.Log.RefusedAsync(notReady).ConfigureAwait(false);
            return Prepared.Stop(Program.Refused);
        }

        await run.Log.TransformedAsync(plan.Transformed).ConfigureAwait(false);
        await run.Log.ListedAsync(plan.Listed).ConfigureAwait(false);
        await run.Log.SkippedAsync(plan.Skipped).ConfigureAwait(false);
        if (!run.DryRun)
        {
            await run.Log.StaffOrdersAsync(facts.StaffOrderNumbers).ConfigureAwait(false);
        }

        return new Prepared(plan, people, names, runFacts, facts.LegacyOrderNumbers, null);
    }

    // The writes of a real run, or the counts of a dry run: orders in legacy id order, then the company expenses.
    private static async Task<int> WriteAsync(RunContext run, Prepared prepared, CancellationToken cancellationToken)
    {
        var plan = prepared.Plan;
        if (!run.DryRun)
        {
            if (await run.Guard.BeforeFirstWriteAsync(prepared.Facts, cancellationToken).ConfigureAwait(false) is { } notReady)
            {
                await run.Log.RefusedAsync(notReady).ConfigureAwait(false);
                return Program.Refused;
            }

            run.Progress.Enter(RunStep.PreparingGarments);
            var garments = await GarmentsProductType.EnsureAsync(run.Provider, run.Seams.Time, cancellationToken).ConfigureAwait(false);
            plan = ImportPlan.Build(run.Set, prepared.People, prepared.StaffNames, garments, run.Clock.UtcNow, run.Clock.Today);
        }

        run.Progress.Enter(RunStep.SavingOrders);
        var orders = await OrderImporter.RunAsync(run.Provider, plan.Orders, run.DryRun, run.Progress, cancellationToken, run.Seams.StopAfterOrders).ConfigureAwait(false);
        await run.Log.OrdersAsync(orders).ConfigureAwait(false);
        if (orders.Failure is { } failure)
        {
            await run.Log.StoppedAsync(failure).ConfigureAwait(false);
            return Program.Failed;
        }

        if (orders.StoppedEarly)
        {
            await run.Log.StoppedAfterAsync(orders.Imported).ConfigureAwait(false);
            await RecordRunAsync(run, plan, prepared, orders, new ImportCounts(0, 0), cancellationToken).ConfigureAwait(false);
            return Program.Succeeded;
        }

        run.Progress.Enter(RunStep.SavingCompanyExpenses);
        var expenses = await CompanyExpenseImporter.RunAsync(run.Provider, plan.CompanyExpenses, run.DryRun, run.Progress, cancellationToken).ConfigureAwait(false);
        await run.Log.CompanyExpensesAsync(expenses).ConfigureAwait(false);
        if (expenses.Failure is { } expenseFailure)
        {
            await run.Log.StoppedAsync(expenseFailure).ConfigureAwait(false);
            return Program.Failed;
        }

        if (run.DryRun && await run.Guard.AfterDryRunAsync(prepared.Facts, cancellationToken).ConfigureAwait(false) is { } notSaved)
        {
            await run.Log.RefusedAsync(notSaved).ConfigureAwait(false);
            return Program.Failed;
        }

        await RecordRunAsync(run, plan, prepared, orders, expenses, cancellationToken).ConfigureAwait(false);
        run.Progress.Enter(RunStep.Finished);
        return Program.Succeeded;
    }

    // One summary audit entry for a real run that saved at least one record (16 D-29). A dry run, and a run that saved nothing, write none.
    private static async Task RecordRunAsync(RunContext run, ImportPlan plan, Prepared prepared, ImportCounts orders, ImportCounts expenses, CancellationToken cancellationToken)
    {
        if (run.DryRun)
        {
            return;
        }

        var counts = RunCounts.Of(plan, prepared.ExistingOrderNumbers, orders.Imported, expenses.Imported);
        if (!counts.WroteRecords)
        {
            return;
        }

        run.Progress.Enter(RunStep.WritingAuditEntry);
        await RunAuditEntry.RecordAsync(run.Provider, counts, run.Clock.UtcNow, cancellationToken).ConfigureAwait(false);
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

    private sealed record Prepared(ImportPlan Plan, LegacyPeople People, IReadOnlyDictionary<Guid, string> StaffNames, RunFacts Facts, IReadOnlySet<string> ExistingOrderNumbers, int? ExitCode)
    {
        public static Prepared Stop(int exitCode) => new(null!, null!, null!, null!, null!, exitCode);
    }
}
