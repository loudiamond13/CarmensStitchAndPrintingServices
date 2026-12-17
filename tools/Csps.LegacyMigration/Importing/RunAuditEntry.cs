using System.Globalization;
using Csps.Application.Ports;
using Csps.Domain.Auditing;
using Csps.Domain.Orders;
using Csps.LegacyMigration.Planning;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>What one real run saved and left out. Counts only: no name, amount or note (16 D-29).</summary>
/// <param name="Orders">The orders saved by this run.</param>
/// <param name="Items">The items of those orders.</param>
/// <param name="Payments">The payments of those orders.</param>
/// <param name="Discounts">The discounts of those orders.</param>
/// <param name="OrderExpenses">The expenses of those orders.</param>
/// <param name="CompanyExpenses">The company expenses saved by this run.</param>
/// <param name="Skipped">The rows the plan leaves out on purpose.</param>
/// <param name="Transformed">The rows the map changed on purpose.</param>
internal sealed record RunCounts(int Orders, int Items, int Payments, int Discounts, int OrderExpenses, int CompanyExpenses, int Skipped, int Transformed)
{
    /// <summary>Gets a value indicating whether the run saved at least one order or company expense.</summary>
    public bool WroteRecords => Orders + CompanyExpenses > 0;

    /// <summary>Counts what a real run saved. The run saves the orders that were not in the target yet, in legacy id order.</summary>
    /// <param name="plan">The plan of the run.</param>
    /// <param name="alreadyThere">The legacy order numbers the target held before the run.</param>
    /// <param name="ordersSaved">How many orders the run saved.</param>
    /// <param name="companyExpensesSaved">How many company expenses the run saved.</param>
    /// <returns>The counts.</returns>
    public static RunCounts Of(ImportPlan plan, IReadOnlySet<string> alreadyThere, int ordersSaved, int companyExpensesSaved)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(alreadyThere);

        var saved = plan.Orders
            .OrderBy(static order => order.LegacyId)
            .Select(static order => order.Snapshot)
            .OfType<OrderImportSnapshot>()
            .Where(snapshot => !alreadyThere.Contains(snapshot.Number))
            .Take(ordersSaved)
            .ToList();
        return new RunCounts(
            ordersSaved,
            saved.Sum(static snapshot => snapshot.Items.Count),
            saved.Sum(static snapshot => snapshot.Payments.Count),
            saved.Sum(static snapshot => snapshot.Discounts.Count),
            saved.Sum(static snapshot => snapshot.Expenses.Count),
            companyExpensesSaved,
            plan.Skipped.Count,
            plan.Transformed.Count);
    }
}

/// <summary>
/// The one summary audit entry of a real run (16 D-29): the run start time and the counts, as fixed key=value text. The actor is the Legacy holder
/// through the tool's request context (16 D-30), and the correlation id is the run id. No target, no name, no amount.
/// </summary>
internal static class RunAuditEntry
{
    /// <summary>Builds the detail text.</summary>
    /// <param name="counts">The counts of the run.</param>
    /// <param name="startedAtUtc">The start of the run.</param>
    /// <returns>The detail, well under the audit limit.</returns>
    public static string Detail(RunCounts counts, DateTimeOffset startedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(counts);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"started={startedAtUtc.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss'Z'}; orders={counts.Orders}; items={counts.Items}; payments={counts.Payments}; discounts={counts.Discounts}; order-expenses={counts.OrderExpenses}; company-expenses={counts.CompanyExpenses}; skipped={counts.Skipped}; transformed={counts.Transformed}");
    }

    /// <summary>Writes the entry through the audit trail in its own scope and saves it.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="counts">The counts of the run.</param>
    /// <param name="startedAtUtc">The start of the run.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A task that completes when the entry is saved.</returns>
    public static async Task RecordAsync(IServiceProvider provider, RunCounts counts, DateTimeOffset startedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);

        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            scope.ServiceProvider.GetRequiredService<IAuditTrail>().Record(AuditActions.LegacyImportCompleted, null, null, Detail(counts, startedAtUtc));
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
