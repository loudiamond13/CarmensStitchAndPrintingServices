using Csps.Application.Ports;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Reading;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// The <c>dry-run</c> and <c>import</c> verbs. Both read the legacy restore, read the people of the target, and map every row with the approved
/// mapping. Both stop before anything is written if the people pairs are not the confirmed ones (16 D-46). A dry run then counts. An import
/// then writes: Garments first, then each order in its own transaction in legacy id order, then the company expenses in batches.
/// </summary>
internal static class ImportCommand
{
    /// <summary>Runs one verb.</summary>
    /// <param name="seams">The source and target databases and the clock.</param>
    /// <param name="dryRun">True to write nothing.</param>
    /// <param name="output">Where the progress lines go.</param>
    /// <param name="error">Where the problem lines go.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(MigrationSeams seams, bool dryRun, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(seams);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var log = new RunLog(output, error, dryRun);
        var set = await ReadSourceAsync(seams.SourceConnection, cancellationToken).ConfigureAwait(false);
        var provider = MigrationHost.Build(seams.LocalTargetConnection, seams.Time, Guid.NewGuid().ToString("N"));
        await using (provider.ConfigureAwait(false))
        {
            var people = await ReadPeopleAsync(provider, set, cancellationToken).ConfigureAwait(false);
            var differences = seams.ConfirmedPeople.Differences(people);
            if (differences.Count > 0)
            {
                await log.PeopleChangedAsync(differences).ConfigureAwait(false);
                return Program.Refused;
            }

            var garments = await GarmentsProductType.FindAsync(provider, cancellationToken).ConfigureAwait(false) ?? Guid.Empty;
            var mapped = Map(set, people, garments);
            if (mapped.Rejected.Count > 0)
            {
                await log.RejectedAsync(mapped.Rejected).ConfigureAwait(false);
                return Program.Refused;
            }

            if (!dryRun)
            {
                garments = await GarmentsProductType.EnsureAsync(provider, seams.Time, cancellationToken).ConfigureAwait(false);
                mapped = Map(set, people, garments);
            }

            var orders = await OrderImporter.RunAsync(provider, mapped.Orders, dryRun, cancellationToken).ConfigureAwait(false);
            await log.OrdersAsync(orders).ConfigureAwait(false);
            if (orders.Failure is { } failure)
            {
                await log.StoppedAsync(failure).ConfigureAwait(false);
                return Program.Failed;
            }

            var expenses = await CompanyExpenseImporter.RunAsync(provider, mapped.CompanyExpenses, dryRun, cancellationToken).ConfigureAwait(false);
            await log.CompanyExpensesAsync(expenses).ConfigureAwait(false);
            if (expenses.Failure is { } expenseFailure)
            {
                await log.StoppedAsync(expenseFailure).ConfigureAwait(false);
                return Program.Failed;
            }

            return Program.Succeeded;
        }
    }

    private static async Task<LegacyImportSet> ReadSourceAsync(string connection, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(connection);
        await using (source.ConfigureAwait(false))
        {
            return await LegacyImportSource.ReadAsync(source, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<LegacyPeople> ReadPeopleAsync(ServiceProvider provider, LegacyImportSet set, CancellationToken cancellationToken)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var staff = await StaffReader.ReadStaffAsync(
                scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>(),
                scope.ServiceProvider.GetRequiredService<CspsDbContext>(),
                cancellationToken).ConfigureAwait(false);
            return LegacyPeople.Build(set.Users, set.Roles, set.UserRoles, staff);
        }
    }

    // Pure: every legacy row to its mapped form, and every row the map does not accept.
    private static MappedSet Map(LegacyImportSet set, LegacyPeople people, Guid garmentsProductTypeId)
    {
        var created = TieOffsets.Assign(set.Orders.Where(static order => order.OrderDate is not null).Select(static order => (order.OrderId, order.OrderDate.GetValueOrDefault())));
        var context = new LegacyMappingContext(people, set.StatusNames, garmentsProductTypeId, new Dictionary<Guid, string>(), created);
        var parts = set.PartsByOrder();
        var orders = set.Orders.Select(order => LegacyImportMapping.MapOrder(order, parts[order.OrderId], context)).ToList();
        var expenses = set.CompanyExpenses.Select(expense => LegacyImportMapping.MapCompanyExpense(expense, context)).ToList();
        var unplaced = LegacyImportMapping.FindUnplacedRows(set.Orders.Select(static order => order.OrderId).ToHashSet(), set.Items, set.Payments, set.Discounts, set.Expenses);
        RowNote[] rejected = [.. orders.SelectMany(static order => order.Rejected), .. expenses.SelectMany(static expense => expense.Rejected), .. unplaced];
        return new MappedSet(orders, expenses, rejected);
    }

    private sealed record MappedSet(IReadOnlyList<MappedOrder> Orders, IReadOnlyList<MappedCompanyExpense> CompanyExpenses, IReadOnlyList<RowNote> Rejected);
}
