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
/// <param name="Transfers">The money transfers saved by this run.</param>
/// <param name="Skipped">The rows the plan leaves out on purpose.</param>
/// <param name="Transformed">The rows the map changed on purpose.</param>
internal sealed record RunCounts(int Orders, int Items, int Payments, int Discounts, int OrderExpenses, int CompanyExpenses, int Transfers, int Skipped, int Transformed)
{
    /// <summary>Gets a value indicating whether the run saved at least one record.</summary>
    public bool WroteRecords => Orders + CompanyExpenses + Transfers > 0;

    /// <summary>Counts what a real run saved: the orders it saved with their parts, the company expenses and the money transfers.</summary>
    /// <param name="plan">The plan of the run.</param>
    /// <param name="savedOrderIds">The legacy ids of the orders the run saved.</param>
    /// <param name="companyExpensesSaved">How many company expenses the run saved.</param>
    /// <param name="transfersSaved">How many money transfers the run saved.</param>
    /// <returns>The counts.</returns>
    public static RunCounts Of(ImportPlan plan, IReadOnlyCollection<int> savedOrderIds, int companyExpensesSaved, int transfersSaved)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(savedOrderIds);

        var saved = plan.Orders
            .Where(order => savedOrderIds.Contains(order.LegacyId))
            .Select(static order => order.Snapshot)
            .OfType<OrderImportSnapshot>()
            .ToList();
        return new RunCounts(
            savedOrderIds.Count,
            saved.Sum(static snapshot => snapshot.Items.Count),
            saved.Sum(static snapshot => snapshot.Payments.Count),
            saved.Sum(static snapshot => snapshot.Discounts.Count),
            saved.Sum(static snapshot => snapshot.Expenses.Count),
            companyExpensesSaved,
            transfersSaved,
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
            $"started={startedAtUtc.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss'Z'}; orders={counts.Orders}; items={counts.Items}; payments={counts.Payments}; discounts={counts.Discounts}; order-expenses={counts.OrderExpenses}; company-expenses={counts.CompanyExpenses}; transfers={counts.Transfers}; skipped={counts.Skipped}; transformed={counts.Transformed}");
    }

}

/// <summary>
/// The audit entry of a real run, saved in the same transaction as the last unit of records (16 D-72): the money transfers, else the last
/// batch of company expenses, else the last order. The unit's own save runs inside an outer transaction and the entry is saved before that transaction commits, so either both
/// are kept or neither is. The unit is chosen from what the target held at the start of the write. The entry counts the orders the run really
/// saved, which the order step tells it one by one. With a reachable stop limit the order step ends at the closing order, saved or skipped.
/// </summary>
internal sealed class ClosingEntry
{
    private readonly int? _closingOrderId;
    private readonly int? _closingExpenseId;
    private readonly Func<IReadOnlyCollection<int>, int, int, RunCounts> _countsOf;
    private readonly DateTimeOffset _startedAtUtc;
    private readonly Func<Task> _beforeSave;
    private readonly bool _endsRunAtClosingOrder;
    private readonly HashSet<int> _savedOrderIds = [];

    /// <summary>Initializes a new instance of the <see cref="ClosingEntry"/> class.</summary>
    /// <param name="closingOrderId">The legacy id of the order that closes the run, or null.</param>
    /// <param name="closingExpenseId">The highest legacy id of the company expenses still to save, which marks the closing batch, or null.</param>
    /// <param name="closesTransfers">True when the money transfers close the run.</param>
    /// <param name="countsOf">Gives the counts of the run from the legacy ids of the orders, the number of company expenses and the number of money transfers saved so far.</param>
    /// <param name="startedAtUtc">The start of the run.</param>
    /// <param name="beforeSave">Runs after the unit's records are saved and before the entry is saved; a test seam.</param>
    /// <param name="endsRunAtClosingOrder">True when the order step ends at the closing order, because the stop limit of the run can be reached.</param>
    public ClosingEntry(
        int? closingOrderId,
        int? closingExpenseId,
        bool closesTransfers,
        Func<IReadOnlyCollection<int>, int, int, RunCounts> countsOf,
        DateTimeOffset startedAtUtc,
        Func<Task> beforeSave,
        bool endsRunAtClosingOrder = false)
    {
        ArgumentNullException.ThrowIfNull(countsOf);
        ArgumentNullException.ThrowIfNull(beforeSave);

        _closingOrderId = closingOrderId;
        _closingExpenseId = closingExpenseId;
        ClosesTransfers = closesTransfers;
        _countsOf = countsOf;
        _startedAtUtc = startedAtUtc;
        _beforeSave = beforeSave;
        _endsRunAtClosingOrder = endsRunAtClosingOrder;
    }

    /// <summary>Gets a value indicating whether the entry was saved and its transaction committed.</summary>
    public bool Recorded { get; private set; }

    /// <summary>Gets a value indicating whether the money transfers are the closing unit.</summary>
    public bool ClosesTransfers { get; }

    /// <summary>Tells whether a stop limit can be reached: it is at least 1 and not above the orders left.</summary>
    /// <param name="stopAfterOrders">The stop limit of the run, or null.</param>
    /// <param name="ordersLeft">How many orders the run will save or skip.</param>
    /// <returns>True when the limit-th order left closes the run.</returns>
    internal static bool StopLimitApplies(int? stopAfterOrders, int ordersLeft) => stopAfterOrders is { } limit && limit >= 1 && limit <= ordersLeft;

    /// <summary>Notes that the run saved an order.</summary>
    /// <param name="legacyId">The legacy id of the order.</param>
    public void OrderWasSaved(int legacyId) => _savedOrderIds.Add(legacyId);

    /// <summary>Tells whether the order step ends right after this order, whether it was saved or skipped.</summary>
    /// <param name="legacyId">The legacy id of the order.</param>
    /// <returns>True for the closing order of a run with a reachable stop limit.</returns>
    public bool EndsRunAfterOrder(int legacyId) => _endsRunAtClosingOrder && _closingOrderId == legacyId;

    /// <summary>Chooses the closing unit of a run: the limit-th order left when the stop limit can be reached, else the money transfers, else the batch holding the highest company expense left, else the last order left.</summary>
    /// <param name="orderIdsLeft">The legacy ids of the orders the run will save, in the order they are saved.</param>
    /// <param name="expenseIdsLeft">The legacy ids of the company expenses the run will save.</param>
    /// <param name="transfersLeft">True when the run will save the money transfers.</param>
    /// <param name="stopAfterOrders">The stop limit of the run, or null.</param>
    /// <returns>The closing order, the closing expense id, the transfers, or none of them when nothing is left.</returns>
    public static (int? OrderId, int? ExpenseId, bool Transfers) Choose(IReadOnlyList<int> orderIdsLeft, IReadOnlyList<int> expenseIdsLeft, bool transfersLeft, int? stopAfterOrders)
    {
        ArgumentNullException.ThrowIfNull(orderIdsLeft);
        ArgumentNullException.ThrowIfNull(expenseIdsLeft);

        if (StopLimitApplies(stopAfterOrders, orderIdsLeft.Count))
        {
            return (orderIdsLeft[stopAfterOrders!.Value - 1], null, false);
        }

        if (transfersLeft)
        {
            return (null, null, true);
        }

        if (expenseIdsLeft.Count > 0)
        {
            return (null, expenseIdsLeft.Max(), false);
        }

        return orderIdsLeft.Count > 0 ? (orderIdsLeft[^1], null, false) : (null, null, false);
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
        var transfersLeft = existing.TransferStateOf(plan) == TransferState.None;
        var (orderId, expenseId, transfers) = Choose(ordersLeft, expensesLeft, transfersLeft, stopAfterOrders);
        return orderId is null && expenseId is null && !transfers
            ? null
            : new ClosingEntry(
                orderId,
                expenseId,
                transfers,
                (saved, expenses, transfersSaved) => RunCounts.Of(plan, saved, expenses, transfersSaved),
                startedAtUtc,
                beforeSave,
                endsRunAtClosingOrder: StopLimitApplies(stopAfterOrders, ordersLeft.Count));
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
    /// <param name="countsAfter">Gives the legacy id of the order the unit saved, or null, and the company expenses and money transfers saved by the run including this unit.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The unit's result.</returns>
    public async Task<Result<T>> SaveWithEntryAsync<T>(
        IServiceProvider scoped,
        Func<CancellationToken, Task<Result<T>>> save,
        Func<T, (int? OrderLegacyId, int CompanyExpenses, int Transfers)> countsAfter,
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

                    var (orderLegacyId, companyExpenses, transfers) = countsAfter(result.Value);
                    await RecordAsync(scoped, orderLegacyId, companyExpenses, transfers, token).ConfigureAwait(false);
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

    private async Task RecordAsync(IServiceProvider scoped, int? orderLegacyId, int companyExpensesSaved, int transfersSaved, CancellationToken cancellationToken)
    {
        var saved = new HashSet<int>(_savedOrderIds);
        if (orderLegacyId is { } own)
        {
            saved.Add(own);
        }

        var counts = _countsOf(saved, companyExpensesSaved, transfersSaved);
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
