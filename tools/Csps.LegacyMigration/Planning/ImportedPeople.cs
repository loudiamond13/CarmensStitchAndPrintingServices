using System.Globalization;
using Csps.Application.Expenses;
using Csps.Domain.Common;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Planning;

/// <summary>What kind of record a <see cref="RecordPeople"/> is about.</summary>
internal enum RecordKind
{
    /// <summary>An order; its key is the order number, as for every part of it.</summary>
    Order,

    /// <summary>An item of an order.</summary>
    Item,

    /// <summary>A payment of an order.</summary>
    Payment,

    /// <summary>A discount of an order.</summary>
    Discount,

    /// <summary>An expense of an order.</summary>
    OrderExpense,

    /// <summary>One row of the status history of an order.</summary>
    StatusChange,

    /// <summary>A company expense; its key is the legacy id.</summary>
    CompanyExpense,
}

/// <summary>The accounts one record names, and the times that tell which record it is.</summary>
/// <param name="Kind">The kind of record.</param>
/// <param name="Key">The order number, or the legacy id of a company expense.</param>
/// <param name="CreatedById">Who made it.</param>
/// <param name="CreatedAtUtc">When it was made; an imported record keeps the old time.</param>
/// <param name="UpdatedById">Who changed it last.</param>
/// <param name="UpdatedAtUtc">When it was changed last.</param>
/// <param name="MoneyPersonId">Who received or paid the money, or null for a record without money.</param>
internal sealed record RecordPeople(RecordKind Kind, string Key, Guid? CreatedById, DateTimeOffset CreatedAtUtc, Guid? UpdatedById = null, DateTimeOffset? UpdatedAtUtc = null, Guid? MoneyPersonId = null);

/// <summary>
/// Compares the accounts on the orders and company expenses already in the target with the accounts this run would give them. They differ when
/// an account was replaced after a first import. A name or a switched-off account does not matter: only the account ids are compared.
/// </summary>
internal static class ImportedPeople
{
    /// <summary>Reads the accounts on every order, every part of an order and every imported company expense, deleted ones included.</summary>
    /// <param name="context">The context over the target.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>One entry for each record.</returns>
    public static async Task<IReadOnlyList<RecordPeople>> ReadAsync(CspsDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var orders = context.Orders.AsNoTracking().IgnoreQueryFilters();
        var expenses = context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().Where(static row => row.LegacyId != null);
        IQueryable<RecordPeople>[] queries =
        [
            orders.Select(static order => new RecordPeople(RecordKind.Order, order.Number, order.CreatedById, order.CreatedAtUtc, order.UpdatedById, order.UpdatedAtUtc, null)),
            orders.SelectMany(static order => order.Items, static (order, row) => new RecordPeople(RecordKind.Item, order.Number, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, null)),
            orders.SelectMany(static order => order.Payments, static (order, row) => new RecordPeople(RecordKind.Payment, order.Number, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, row.ReceivedByUserId)),
            orders.SelectMany(static order => order.Discounts, static (order, row) => new RecordPeople(RecordKind.Discount, order.Number, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, null)),
            orders.SelectMany(static order => order.Expenses, static (order, row) => new RecordPeople(RecordKind.OrderExpense, order.Number, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, row.PaidByUserId)),
            orders.SelectMany(static order => order.StatusChanges, static (order, row) => new RecordPeople(RecordKind.StatusChange, order.Number, row.ChangedById, row.ChangedAtUtc, null, null, null)),
            expenses.Select(static row => new RecordPeople(RecordKind.CompanyExpense, LegacyKey(row.LegacyId.GetValueOrDefault()), row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc, row.PaidByUserId)),
        ];

        var people = new List<RecordPeople>();
        foreach (var query in queries)
        {
            people.AddRange(await query.ToListAsync(cancellationToken).ConfigureAwait(false));
        }

        return people;
    }

    /// <summary>Tells whether any record in the target names another account than the plan gives the same record.</summary>
    /// <param name="plan">The plan of this run.</param>
    /// <param name="stored">The records of the target.</param>
    /// <returns>True when at least one differs.</returns>
    public static bool Differ(ImportPlan plan, IReadOnlyCollection<RecordPeople> stored)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return Differ(Planned(plan), stored);
    }

    /// <summary>
    /// Compares two lists of records. A record is found by its kind, key and created time, so one that staff added in the app is left out. A
    /// record that staff changed has another updated time, and its updater and money person may be theirs: only its creator is compared.
    /// </summary>
    /// <param name="planned">The records as this run would write them.</param>
    /// <param name="stored">The records of the target.</param>
    /// <returns>True when at least one differs.</returns>
    internal static bool Differ(IEnumerable<RecordPeople> planned, IEnumerable<RecordPeople> stored)
    {
        ArgumentNullException.ThrowIfNull(planned);
        ArgumentNullException.ThrowIfNull(stored);

        var places = planned.ToLookup(PlaceOf);
        return stored.GroupBy(PlaceOf).Any(rows => places.Contains(rows.Key) && !AllFound([.. places[rows.Key]], [.. rows]));
    }

    // Unchanged rows go first: they match on every value, so a changed row cannot take the planned row of an unchanged one.
    private static bool AllFound(List<RecordPeople> left, List<RecordPeople> rows)
    {
        var times = left.Select(static row => row.UpdatedAtUtc).ToHashSet();
        foreach (var row in rows.OrderBy(row => !times.Contains(row.UpdatedAtUtc)))
        {
            var index = times.Contains(row.UpdatedAtUtc) ? left.IndexOf(row) : left.FindIndex(old => old.CreatedById == row.CreatedById);
            if (index < 0)
            {
                return false;
            }

            left.RemoveAt(index);
        }

        return true;
    }

    private static (RecordKind Kind, string Key, DateTimeOffset CreatedAtUtc) PlaceOf(RecordPeople row) => (row.Kind, row.Key, row.CreatedAtUtc);

    private static IEnumerable<RecordPeople> Planned(ImportPlan plan)
    {
        foreach (var order in plan.Orders.Select(static order => order.Snapshot).OfType<OrderImportSnapshot>())
        {
            var parts = order.ItemAttributions.Select(stamp => Of(RecordKind.Item, order.Number, stamp, null))
                .Concat(order.Payments.Zip(order.PaymentAttributions, (row, stamp) => Of(RecordKind.Payment, order.Number, stamp, row.ReceivedByUserId)))
                .Concat(order.DiscountAttributions.Select(stamp => Of(RecordKind.Discount, order.Number, stamp, null)))
                .Concat(order.Expenses.Zip(order.ExpenseAttributions, (row, stamp) => Of(RecordKind.OrderExpense, order.Number, stamp, row.PaidByUserId)))
                .Concat(order.StatusHistory.Select(row => new RecordPeople(RecordKind.StatusChange, order.Number, row.ChangedById, row.ChangedAtUtc)));
            foreach (var part in order.Attribution is { } own ? parts.Prepend(Of(RecordKind.Order, order.Number, own, null)) : parts)
            {
                yield return part;
            }
        }

        foreach (var row in plan.CompanyExpenses.Select(static expense => expense.Import).OfType<CompanyExpenseImport>())
        {
            yield return Of(RecordKind.CompanyExpense, LegacyKey(row.LegacyId), row.Attribution, row.PaidByUserId);
        }
    }

    private static RecordPeople Of(RecordKind kind, string key, ImportedAttribution stamp, Guid? moneyPersonId) =>
        new(kind, key, stamp.CreatedById, stamp.CreatedAtUtc, stamp.UpdatedById, stamp.UpdatedAtUtc, moneyPersonId);

    private static string LegacyKey(int legacyId) => legacyId.ToString(CultureInfo.InvariantCulture);
}
