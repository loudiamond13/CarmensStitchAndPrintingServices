using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>One item of a legacy-numbered order in the target.</summary>
/// <param name="Quantity">The quantity.</param>
/// <param name="UnitPrice">The unit price.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="Description">The stored description.</param>
/// <param name="CreatedAtUtc">When it was created; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
internal sealed record CspsItem(int Quantity, decimal UnitPrice, Guid? CreatedById, string Description = "", DateTimeOffset CreatedAtUtc = default, Guid? UpdatedById = null, DateTimeOffset? UpdatedAtUtc = null);

/// <summary>One payment of a legacy-numbered order in the target.</summary>
/// <param name="Amount">The amount.</param>
/// <param name="ReceivedByUserId">Who received it.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="Note">The stored note, which holds the legacy payer text, or null when there is none.</param>
/// <param name="PaymentDate">The stored payment date; the default date stands for a value that was not read.</param>
/// <param name="MethodId">The stored payment method; the empty id stands for a value that was not read.</param>
/// <param name="Reference">The stored reference, or null when there is none.</param>
/// <param name="CreatedAtUtc">When it was created; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
internal sealed record CspsPayment(decimal Amount, Guid ReceivedByUserId, Guid? CreatedById, string? Note = null, DateOnly PaymentDate = default, Guid MethodId = default, string? Reference = null, DateTimeOffset CreatedAtUtc = default, Guid? UpdatedById = null, DateTimeOffset? UpdatedAtUtc = null);

/// <summary>One discount of a legacy-numbered order in the target.</summary>
/// <param name="IsFixed">True for a fixed amount, which is the only kind a legacy discount becomes.</param>
/// <param name="Value">The value.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="Reason">The stored reason.</param>
/// <param name="CreatedAtUtc">When it was created; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
internal sealed record CspsDiscount(bool IsFixed, decimal Value, Guid? CreatedById, string Reason = "", DateTimeOffset CreatedAtUtc = default, Guid? UpdatedById = null, DateTimeOffset? UpdatedAtUtc = null);

/// <summary>One order expense of a legacy-numbered order in the target.</summary>
/// <param name="Amount">The amount.</param>
/// <param name="PaidByUserId">Who paid it.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="Description">The stored description, or null when it is blank.</param>
/// <param name="ExpenseDate">The stored expense date; the default date stands for a value that was not read.</param>
/// <param name="CategoryId">The stored category; the empty id stands for a value that was not read.</param>
/// <param name="CreatedAtUtc">When it was created; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
internal sealed record CspsOrderExpense(decimal Amount, Guid PaidByUserId, Guid? CreatedById, string? Description = "", DateOnly ExpenseDate = default, Guid CategoryId = default, DateTimeOffset CreatedAtUtc = default, Guid? UpdatedById = null, DateTimeOffset? UpdatedAtUtc = null);

/// <summary>One row of an order's status history in the target.</summary>
/// <param name="FromStatus">The status the order left, or null for the first row.</param>
/// <param name="ToStatus">The status the order entered.</param>
/// <param name="ChangedById">Who moved it, or null.</param>
/// <param name="ChangedAtUtc">When it moved.</param>
internal sealed record CspsStatusChange(OrderStatus? FromStatus, OrderStatus ToStatus, Guid? ChangedById, DateTimeOffset ChangedAtUtc);

/// <summary>One order of the target whose number is in the legacy form, with its stored figures and child rows.</summary>
/// <param name="Number">The order number.</param>
/// <param name="LegacyId">The legacy order id read back out of the number.</param>
/// <param name="Deleted">True when the order is soft-deleted.</param>
/// <param name="Total">The stored total.</param>
/// <param name="PaidTotal">The stored paid total.</param>
/// <param name="Balance">The stored balance.</param>
/// <param name="DiscountTotal">The stored discount total.</param>
/// <param name="ExpensesTotal">The stored expenses total.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="Items">Its items.</param>
/// <param name="Payments">Its payments.</param>
/// <param name="Discounts">Its discounts.</param>
/// <param name="Expenses">Its order expenses.</param>
/// <param name="ImageCount">How many images it holds.</param>
/// <param name="CustomerName">The stored customer name.</param>
/// <param name="Notes">The stored order notes, or null when there are none.</param>
/// <param name="OrderDate">The stored order date; the default date stands for a value that was not read.</param>
/// <param name="Status">The stored status, or null when it was not read.</param>
/// <param name="CreatedAtUtc">When it was created; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
/// <param name="StatusChangedAtUtc">When its status last changed; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="StatusChanges">Its status history, or null when it was not read.</param>
internal sealed record CspsOrder(
    string Number,
    int LegacyId,
    bool Deleted,
    decimal Total,
    decimal PaidTotal,
    decimal Balance,
    decimal DiscountTotal,
    decimal ExpensesTotal,
    Guid? CreatedById,
    IReadOnlyList<CspsItem> Items,
    IReadOnlyList<CspsPayment> Payments,
    IReadOnlyList<CspsDiscount> Discounts,
    IReadOnlyList<CspsOrderExpense> Expenses,
    int ImageCount,
    string CustomerName = "",
    string? Notes = null,
    DateOnly OrderDate = default,
    OrderStatus? Status = null,
    DateTimeOffset CreatedAtUtc = default,
    Guid? UpdatedById = null,
    DateTimeOffset? UpdatedAtUtc = null,
    DateTimeOffset StatusChangedAtUtc = default,
    IReadOnlyList<CspsStatusChange>? StatusChanges = null)
{
    /// <summary>Gets how many refunds it holds. The import makes none.</summary>
    public int RefundCount { get; init; }
}

/// <summary>One company expense of the target that carries a legacy id.</summary>
/// <param name="LegacyId">The legacy expense id.</param>
/// <param name="Amount">The amount.</param>
/// <param name="PaidByUserId">Who paid it.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="ExpenseDate">The stored expense date; the default date stands for a value that was not read, and never equals a real one.</param>
/// <param name="CategoryId">The stored category; the empty id stands for a value that was not read, and never equals a real one.</param>
/// <param name="Description">The stored description.</param>
/// <param name="CreatedAtUtc">When it was created; the default time stands for a value that was not read, and never equals a real one.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
/// <param name="Deleted">True when it is soft-deleted.</param>
internal sealed record CspsCompanyExpense(int LegacyId, decimal Amount, Guid PaidByUserId, Guid? CreatedById, DateOnly ExpenseDate = default, Guid CategoryId = default, string Description = "", DateTimeOffset CreatedAtUtc = default, Guid? UpdatedById = null, DateTimeOffset? UpdatedAtUtc = null, bool Deleted = false);

/// <summary>One money transfer of the target. It carries no legacy id.</summary>
/// <param name="FromUserId">Who sent it.</param>
/// <param name="ToUserId">Who received it.</param>
/// <param name="Amount">The amount.</param>
/// <param name="TransferDate">The stored transfer date.</param>
/// <param name="Note">The stored note, or null when there is none.</param>
/// <param name="IsHandover">True when it is marked as a hand-over.</param>
/// <param name="Deleted">True when it is soft-deleted.</param>
/// <param name="CreatedById">Who created it, or null.</param>
/// <param name="CreatedAtUtc">When it was created.</param>
/// <param name="UpdatedById">Who last changed it, or null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed, or null when it never was.</param>
internal sealed record CspsTransfer(Guid FromUserId, Guid ToUserId, decimal Amount, DateOnly TransferDate, string? Note, bool IsHandover, bool Deleted, Guid? CreatedById, DateTimeOffset CreatedAtUtc, Guid? UpdatedById, DateTimeOffset? UpdatedAtUtc);

/// <summary>The target as the reconciler sees it: what the import is expected to have written, read fresh.</summary>
/// <param name="Orders">The orders whose number is in the legacy form, soft-deleted ones included.</param>
/// <param name="CompanyExpenses">The company expenses that carry a legacy id, soft-deleted ones included.</param>
/// <param name="GarmentsCount">How many "Garments" product types there are.</param>
internal sealed record CspsSide(IReadOnlyList<CspsOrder> Orders, IReadOnlyList<CspsCompanyExpense> CompanyExpenses, int GarmentsCount)
{
    /// <summary>Gets a target with nothing imported.</summary>
    public static CspsSide Empty { get; } = new([], [], 0);

    /// <summary>Gets every money transfer, soft-deleted ones included.</summary>
    public IReadOnlyList<CspsTransfer> Transfers { get; init; } = [];

    /// <summary>Gets the Admin and Manager accounts, for the people list of the private report.</summary>
    public IReadOnlyList<StaffAccount> Staff { get; init; } = [];

    /// <summary>Gets the order numbers that hold the legacy marker but are not a valid legacy number. Each counts as an extra order.</summary>
    public IReadOnlyList<string> MalformedLegacyNumbers { get; init; } = [];

    /// <summary>Gets the display name of every account by id, for the money-on-hand list of the private report.</summary>
    public IReadOnlyDictionary<Guid, string> UserNames { get; init; } = new Dictionary<Guid, string>();

    /// <summary>Reads the target through the read-only context.</summary>
    /// <param name="target">The open read context.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The orders, company expenses, money transfers and Garments count.</returns>
    public static async Task<CspsSide> ReadAsync(TargetReadContext target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);

        var rows = await target.Orders
            .Where(static order => order.Number.Contains("-L"))
            .Include(static order => order.Items)
            .Include(static order => order.Payments)
            .Include(static order => order.Discounts)
            .Include(static order => order.Expenses)
            .Include(static order => order.StatusChanges)
            .Include(static order => order.Images)
            .Include(static order => order.Refunds)
            .AsSplitQuery()
            .OrderBy(static order => order.Number)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var orders = new List<CspsOrder>();
        var malformed = new List<string>();
        foreach (var row in rows)
        {
            if (OrderNumber.TryParseLegacy(row.Number, out _, out var legacyId))
            {
                orders.Add(Map(row, legacyId));
            }
            else
            {
                malformed.Add(row.Number);
            }
        }

        var expenses = await target.CompanyExpenses
            .Where(static expense => expense.LegacyId != null)
            .OrderBy(static expense => expense.LegacyId)
            .Select(static expense => new CspsCompanyExpense(expense.LegacyId.GetValueOrDefault(), expense.Amount, expense.PaidByUserId, expense.CreatedById, expense.ExpenseDate, expense.CategoryId, expense.Description, expense.CreatedAtUtc, expense.UpdatedById, expense.UpdatedAtUtc, expense.DeletedAtUtc != null))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var garments = OrderListEntry.Normalize("Garments");
        var garmentsCount = await target.ProductTypes.CountAsync(entry => entry.NormalizedName == garments, cancellationToken).ConfigureAwait(false);
        return new CspsSide(orders, expenses, garmentsCount)
        {
            MalformedLegacyNumbers = malformed,
            Transfers = await target.MoneyTransfers
                .OrderBy(static row => row.CreatedAtUtc).ThenBy(static row => row.Id)
                .Select(static row => new CspsTransfer(row.FromUserId, row.ToUserId, row.Amount, row.TransferDate, row.Note, row.IsHandover, row.DeletedAtUtc != null, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false),
            Staff = await target.ReadStaffAsync(cancellationToken).ConfigureAwait(false),
            UserNames = await target.ReadUserNamesAsync(cancellationToken).ConfigureAwait(false),
        };
    }

    /// <summary>Gets every text value the run read from the target: order numbers, customer names, note lines, payment notes and references, descriptions, transfer notes, staff emails and names. The committed summary must hold none of them.</summary>
    /// <returns>The values; some may be blank.</returns>
    public IEnumerable<string?> ReadValues() =>
        Orders.SelectMany(static order => new[] { order.Number, order.CustomerName }.Concat(order.Notes?.Split('\n') ?? []))
            .Concat(Orders.SelectMany(static order => order.Items.Select(static item => item.Description)))
            .Concat(Orders.SelectMany(static order => order.Payments.SelectMany(static payment => new[] { payment.Note, payment.Reference })))
            .Concat(Orders.SelectMany(static order => order.Discounts.Select(static discount => discount.Reason)))
            .Concat(Orders.SelectMany(static order => order.Expenses.Select(static expense => expense.Description)))
            .Concat(CompanyExpenses.Select(static expense => expense.Description))
            .Concat(Transfers.Select(static transfer => transfer.Note))
            .Concat(MalformedLegacyNumbers)
            .Concat(UserNames.Values)
            .Concat(Staff.SelectMany(static staff => new[] { staff.Email, staff.FirstName, staff.LastName }));

    private static CspsOrder Map(Order row, int legacyId) =>
        new(
            row.Number,
            legacyId,
            row.IsDeleted,
            row.Total,
            row.PaidTotal,
            row.Balance,
            row.DiscountTotal,
            row.ExpensesTotal,
            row.CreatedById,
            [.. row.Items.Select(static item => new CspsItem(item.Quantity, item.UnitPrice, item.CreatedById, item.Description, item.CreatedAtUtc, item.UpdatedById, item.UpdatedAtUtc))],
            [.. row.Payments.Select(static payment => new CspsPayment(payment.Amount, payment.ReceivedByUserId, payment.CreatedById, payment.Notes, payment.PaymentDate, payment.PaymentMethodId, payment.Reference, payment.CreatedAtUtc, payment.UpdatedById, payment.UpdatedAtUtc))],
            [.. row.Discounts.Select(static discount => new CspsDiscount(discount.Kind == DiscountKind.Fixed, discount.Value, discount.CreatedById, discount.Reason, discount.CreatedAtUtc, discount.UpdatedById, discount.UpdatedAtUtc))],
            [.. row.Expenses.Select(static expense => new CspsOrderExpense(expense.Amount, expense.PaidByUserId, expense.CreatedById, expense.Description, expense.ExpenseDate, expense.OrderExpenseCategoryId, expense.CreatedAtUtc, expense.UpdatedById, expense.UpdatedAtUtc))],
            row.Images.Count,
            row.CustomerName,
            row.Notes,
            row.OrderDate,
            row.Status,
            row.CreatedAtUtc,
            row.UpdatedById,
            row.UpdatedAtUtc,
            row.StatusChangedAtUtc,
            [.. row.StatusChanges.Select(static change => new CspsStatusChange(change.FromStatus, change.ToStatus, change.ChangedById, change.ChangedAtUtc))])
        {
            RefundCount = row.Refunds.Count,
        };
}
