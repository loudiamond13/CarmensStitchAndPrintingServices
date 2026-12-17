using System.Globalization;
using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Domain.Auditing;
using Csps.Domain.Common;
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

}

/// <summary>
/// The audit entry of a real run, saved in the same transaction as the last unit of records (16 D-72): the last order, or the last batch of
/// company expenses. The unit's own save runs inside an outer transaction and the entry is saved before that transaction commits, so either both
/// are kept or neither is. The unit is chosen from what the target held at the start of the write.
/// </summary>
internal sealed class ClosingEntry
{
    private readonly int? _closingOrderId;
    private readonly int? _closingExpenseId;
    private readonly Func<int, int, RunCounts> _countsOf;
    private readonly DateTimeOffset _startedAtUtc;
    private readonly Func<Task> _beforeSave;

    /// <summary>Initializes a new instance of the <see cref="ClosingEntry"/> class.</summary>
    /// <param name="closingOrderId">The legacy id of the order that closes the run, or null.</param>
    /// <param name="closingExpenseId">The highest legacy id of the company expenses still to save, which marks the closing batch, or null.</param>
    /// <param name="countsOf">Gives the counts of the run from the orders and company expenses saved so far.</param>
    /// <param name="startedAtUtc">The start of the run.</param>
    /// <param name="beforeSave">Runs after the unit's records are saved and before the entry is saved; a test seam.</param>
    public ClosingEntry(int? closingOrderId, int? closingExpenseId, Func<int, int, RunCounts> countsOf, DateTimeOffset startedAtUtc, Func<Task> beforeSave)
    {
        ArgumentNullException.ThrowIfNull(countsOf);
        ArgumentNullException.ThrowIfNull(beforeSave);

        _closingOrderId = closingOrderId;
        _closingExpenseId = closingExpenseId;
        _countsOf = countsOf;
        _startedAtUtc = startedAtUtc;
        _beforeSave = beforeSave;
    }

    /// <summary>Gets a value indicating whether the entry was saved and its transaction committed.</summary>
    public bool Recorded { get; private set; }

    /// <summary>Chooses the closing unit of a run: the n-th order left when the stop limit is not above the orders left, else the batch holding the highest company expense left, else the last order left.</summary>
    /// <param name="orderIdsLeft">The legacy ids of the orders the run will save, in the order they are saved.</param>
    /// <param name="expenseIdsLeft">The legacy ids of the company expenses the run will save.</param>
    /// <param name="stopAfterOrders">The stop limit of the run, or null.</param>
    /// <returns>The closing order, the closing expense id, or neither when nothing is left.</returns>
    public static (int? OrderId, int? ExpenseId) Choose(IReadOnlyList<int> orderIdsLeft, IReadOnlyList<int> expenseIdsLeft, int? stopAfterOrders)
    {
        ArgumentNullException.ThrowIfNull(orderIdsLeft);
        ArgumentNullException.ThrowIfNull(expenseIdsLeft);

        if (stopAfterOrders is { } limit && limit >= 1 && limit <= orderIdsLeft.Count)
        {
            return (orderIdsLeft[limit - 1], null);
        }

        if (expenseIdsLeft.Count > 0)
        {
            return (null, expenseIdsLeft.Max());
        }

        return orderIdsLeft.Count > 0 ? (orderIdsLeft[^1], null) : (null, null);
    }

    /// <summary>Builds the closing entry of a real run.</summary>
    /// <param name="plan">The plan the run writes.</param>
    /// <param name="existing">What the target held when the write started.</param>
    /// <param name="startedAtUtc">The start of the run.</param>
    /// <param name="stopAfterOrders">The stop limit of the run, or null.</param>
    /// <param name="beforeSave">The test seam run before the entry is saved.</param>
    /// <returns>The closing entry, or null when the run has nothing left to save.</returns>
    public static ClosingEntry? For(ImportPlan plan, TargetFacts existing, DateTimeOffset startedAtUtc, int? stopAfterOrders, Func<Task> beforeSave)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(existing);

        var ordersLeft = plan.Orders
            .OrderBy(static order => order.LegacyId)
            .Where(order => order.Snapshot is { } snapshot && !existing.LegacyOrderNumbers.Contains(snapshot.Number))
            .Select(static order => order.LegacyId)
            .ToList();
        var expensesLeft = plan.CompanyExpenses
            .Where(expense => !existing.CompanyExpenseLegacyIds.Contains(expense.LegacyId))
            .Select(static expense => expense.LegacyId)
            .ToList();
        var (orderId, expenseId) = Choose(ordersLeft, expensesLeft, stopAfterOrders);
        return orderId is null && expenseId is null
            ? null
            : new ClosingEntry(orderId, expenseId, (orders, expenses) => RunCounts.Of(plan, existing.LegacyOrderNumbers, orders, expenses), startedAtUtc, beforeSave);
    }

    /// <summary>Tells whether the order is the closing unit.</summary>
    /// <param name="legacyId">The legacy id of the order.</param>
    /// <returns>True for the closing order.</returns>
    public bool ClosesOrder(int legacyId) => _closingOrderId == legacyId;

    /// <summary>Tells whether the batch of company expenses is the closing unit.</summary>
    /// <param name="batch">The batch.</param>
    /// <returns>True when the batch holds the marked expense.</returns>
    public bool ClosesBatch(IReadOnlyList<CompanyExpenseImport> batch)
    {
        ArgumentNullException.ThrowIfNull(batch);

        return _closingExpenseId is { } marked && batch.Any(row => row.LegacyId == marked);
    }

    /// <summary>
    /// Saves one unit with the entry. The unit runs in an outer transaction; when it succeeds the entry is saved in that transaction before it commits,
    /// and when the unit is refused or anything fails the transaction is rolled back and nothing is kept.
    /// </summary>
    /// <typeparam name="T">The unit's result value.</typeparam>
    /// <param name="scoped">The scope the unit runs in.</param>
    /// <param name="save">The unit's own save.</param>
    /// <param name="countsAfter">Gives the orders and company expenses saved by the run including this unit.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The unit's result.</returns>
    public async Task<Result<T>> SaveWithEntryAsync<T>(
        IServiceProvider scoped,
        Func<CancellationToken, Task<Result<T>>> save,
        Func<T, (int Orders, int CompanyExpenses)> countsAfter,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scoped);
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(countsAfter);

        try
        {
            var saved = await scoped.GetRequiredService<IUnitOfWork>().InTransactionAsync(
                async token =>
                {
                    var result = await save(token).ConfigureAwait(false);
                    if (result.IsFailure)
                    {
                        throw new RefusedUnitException<T>(result);
                    }

                    var (orders, companyExpenses) = countsAfter(result.Value);
                    await RecordAsync(scoped, orders, companyExpenses, token).ConfigureAwait(false);
                    return result;
                },
                cancellationToken).ConfigureAwait(false);
            Recorded = true;
            return saved;
        }
        catch (RefusedUnitException<T> refused)
        {
            return refused.Result;
        }
    }

    private async Task RecordAsync(IServiceProvider scoped, int ordersSaved, int companyExpensesSaved, CancellationToken cancellationToken)
    {
        var counts = _countsOf(ordersSaved, companyExpensesSaved);
        await _beforeSave().ConfigureAwait(false);
        scoped.GetRequiredService<IAuditTrail>().Record(AuditActions.LegacyImportCompleted, null, null, RunAuditEntry.Detail(counts, _startedAtUtc));
        await scoped.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    // Carries a refused result out of the outer transaction so it rolls back instead of committing.
    private sealed class RefusedUnitException<T>(Result<T> result) : Exception
    {
        public Result<T> Result { get; } = result;
    }
}
