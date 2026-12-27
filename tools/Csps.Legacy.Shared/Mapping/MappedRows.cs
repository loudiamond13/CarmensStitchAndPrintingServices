using Csps.Application.Expenses;
using Csps.Domain.Common;
using Csps.Domain.Identity;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.Shared.Mapping;

/// <summary>A note about one legacy row. It holds the table, the legacy id and a reason key, never a name, an amount or text (T-16-23).</summary>
/// <param name="Entity">The legacy table, one of <see cref="LegacyReasons"/> entity names.</param>
/// <param name="LegacyId">The row's id in the old system.</param>
/// <param name="ReasonKey">One of <see cref="LegacyReasons.All"/>.</param>
internal sealed record RowNote(string Entity, int LegacyId, string ReasonKey);

/// <summary>One legacy order after the approved mapping.</summary>
/// <param name="LegacyId">The legacy order id.</param>
/// <param name="Snapshot">The order ready for the import, or null when any row of it is rejected.</param>
/// <param name="Transformed">Rows changed by trimming or by two-decimal storage (16 D-02).</param>
/// <param name="Rejected">Rows the map does not accept; any one stops the run (16 D-01).</param>
/// <param name="Explained">Facts the map names and the report lists as explained (15 D-40, D-34).</param>
internal sealed record MappedOrder(
    int LegacyId,
    OrderImportSnapshot? Snapshot,
    IReadOnlyList<RowNote> Transformed,
    IReadOnlyList<RowNote> Rejected,
    IReadOnlyList<RowNote> Explained);

/// <summary>One legacy company expense after the approved mapping.</summary>
/// <param name="LegacyId">The legacy expense id.</param>
/// <param name="Import">The expense ready for the import, or null when the row is rejected.</param>
/// <param name="Transformed">Rows changed by trimming or by two-decimal storage (16 D-02).</param>
/// <param name="Rejected">Rows the map does not accept (16 D-01).</param>
internal sealed record MappedCompanyExpense(
    int LegacyId,
    CompanyExpenseImport? Import,
    IReadOnlyList<RowNote> Transformed,
    IReadOnlyList<RowNote> Rejected);

/// <summary>One old money transfer ready for the import. The old table has no note.</summary>
/// <param name="LegacyId">The legacy transfer id.</param>
/// <param name="FromUserId">The account that gave the money.</param>
/// <param name="ToUserId">The account that got the money.</param>
/// <param name="Amount">The amount.</param>
/// <param name="TransferDate">The Manila date of the transfer.</param>
/// <param name="Attribution">Who recorded and changed it, and when.</param>
internal sealed record MoneyTransferImport(int LegacyId, Guid FromUserId, Guid ToUserId, decimal Amount, DateOnly TransferDate, ImportedAttribution Attribution);

/// <summary>One legacy money transfer after the approved mapping (17 D-36).</summary>
/// <param name="LegacyId">The legacy transfer id.</param>
/// <param name="Import">The transfer ready for the import, or null when the row is rejected.</param>
/// <param name="Transformed">Rows changed by two-decimal storage (16 D-02).</param>
/// <param name="Rejected">Rows the map does not accept (16 D-01).</param>
internal sealed record MappedMoneyTransfer(
    int LegacyId,
    MoneyTransferImport? Import,
    IReadOnlyList<RowNote> Transformed,
    IReadOnlyList<RowNote> Rejected);

/// <summary>The legacy rows that hang off one legacy order.</summary>
/// <param name="Items">The order items.</param>
/// <param name="Payments">The payments, deleted ones included.</param>
/// <param name="Discounts">The discounts.</param>
/// <param name="Expenses">The expenses of the order.</param>
internal sealed record LegacyOrderParts(
    IReadOnlyList<FullOrderItemsRow> Items,
    IReadOnlyList<FullPaymentsRow> Payments,
    IReadOnlyList<FullDiscountsRow> Discounts,
    IReadOnlyList<FullExpensesRow> Expenses)
{
    /// <summary>Gets an order with no children.</summary>
    public static LegacyOrderParts None { get; } = new([], [], [], []);
}

/// <summary>What the mapping needs besides the rows.</summary>
/// <param name="People">Resolves a legacy person text to a staff id or the Legacy holder.</param>
/// <param name="StatusNames">The legacy status names by id.</param>
/// <param name="GarmentsProductTypeId">The id of the retired Garments product type (15 D-14, P7).</param>
/// <param name="StaffNames">The display names of the staff accounts, for the note lines; anyone missing reads "Legacy import".</param>
/// <param name="OrderCreatedAt">The created instant of each legacy order after ties (<see cref="TieOffsets.Assign"/>); a missing order uses its stored date.</param>
/// <param name="Window">The times a record may carry (16 D-52); pass <see cref="LegacyTimeWindow.Open"/> to accept any time, on purpose.</param>
/// <param name="UsedOrderTypeId">The one order type every order must use (15 D-41); pass null to skip the check, on purpose.</param>
internal sealed record LegacyMappingContext(
    LegacyPeople People,
    IReadOnlyDictionary<int, string?> StatusNames,
    Guid GarmentsProductTypeId,
    IReadOnlyDictionary<Guid, string> StaffNames,
    IReadOnlyDictionary<int, DateTimeOffset> OrderCreatedAt,
    LegacyTimeWindow Window,
    int? UsedOrderTypeId)
{
    /// <summary>Gets the name a note line shows for a person: the staff display name, or "Legacy import" for the holder and anyone unknown.</summary>
    public string NameOf(Guid userId) =>
        userId != LegacyHolder.Id && StaffNames.TryGetValue(userId, out var name) && !string.IsNullOrWhiteSpace(name) ? name : NoteLines.LegacyImportName;
}

/// <summary>Every legacy table name and reason key a row note can carry, in one place.</summary>
internal static class LegacyReasons
{
    /// <summary>The legacy Orders table.</summary>
    public const string Orders = "Orders";

    /// <summary>The legacy OrderItems table.</summary>
    public const string OrderItems = "OrderItems";

    /// <summary>The legacy Payments table.</summary>
    public const string Payments = "Payments";

    /// <summary>The legacy Discounts table.</summary>
    public const string Discounts = "Discounts";

    /// <summary>The legacy Expenses table.</summary>
    public const string Expenses = "Expenses";

    /// <summary>The legacy MoneyTransfers table.</summary>
    public const string Transfers = "MoneyTransfers";

    /// <summary>A soft-deleted legacy order (16 D-38).</summary>
    public const string OrderDeleted = "order.deleted";

    /// <summary>A legacy order with no date.</summary>
    public const string OrderNoDate = "order.no-date";

    /// <summary>A legacy order whose status is not Open, In Progress or Completed.</summary>
    public const string OrderStatusUnknown = "order.status-unknown";

    /// <summary>A legacy item with no order in the set.</summary>
    public const string ItemNoOrder = "item.no-order";

    /// <summary>A legacy payment with no order in the set.</summary>
    public const string PaymentNoOrder = "payment.no-order";

    /// <summary>A legacy discount with no order in the set.</summary>
    public const string DiscountNoOrder = "discount.no-order";

    /// <summary>A legacy order expense with no order in the set.</summary>
    public const string ExpenseNoOrder = "expense.no-order";

    /// <summary>A legacy expense with no spent date.</summary>
    public const string ExpenseNoDate = "expense.no-date";

    /// <summary>A legacy company expense that also names an order.</summary>
    public const string ExpenseCompanyHasOrder = "expense.company-has-order";

    /// <summary>A legacy money transfer whose two sides are not two different matched people (17 D-36).</summary>
    public const string TransferNotTwoPeople = "transfer.not-two-people";

    /// <summary>An item's done flag is dropped; the item still imports (15 D-40).</summary>
    public const string ItemDoneFlagDropped = "item.done-flag-dropped";

    /// <summary>A deleted payment kept as a note line on its order (15 D-34).</summary>
    public const string PaymentDeletedKeptAsNote = "payment.deleted-kept-as-note";

    /// <summary>Text with spaces at its edges, trimmed (16 D-02).</summary>
    public const string TextTrimmed = "text.trimmed";

    /// <summary>Text that is empty where CSPS needs a value.</summary>
    public const string TextRequired = "text.required";

    /// <summary>Text longer than its CSPS limit; never cut (16 D-02).</summary>
    public const string TextTooLong = "text.too-long";

    /// <summary>A money value with zeros beyond two decimals, kept at two (16 D-02).</summary>
    public const string MoneyTwoDecimals = "money.two-decimals";

    /// <summary>A money value with a nonzero third or fourth decimal; never rounded (16 D-02).</summary>
    public const string MoneyExtraDecimals = "money.extra-decimals";

    /// <summary>Order notes that pass 2000 characters once the P9 lines are added (16 D-01).</summary>
    public const string NotesTooLong = "notes.too-long";

    /// <summary>A legacy order whose type is not the one type every order uses (15 D-41).</summary>
    public const string OrderTypeNotGarments = "order.type-not-garments";

    /// <summary>A row whose update time is earlier than its creation time; never re-dated (16 D-47, D-02).</summary>
    public const string RowUpdatedBeforeCreated = "row.updated-before-created";

    /// <summary>A created or updated time before the earliest year in the legacy data (16 D-52).</summary>
    public const string TimeBeforeEarliest = "time.before-earliest";

    /// <summary>A created or updated time later than the start of the run (16 D-52).</summary>
    public const string TimeAfterRunStart = "time.after-run-start";

    /// <summary>Gets every reason key, once each.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        OrderDeleted,
        OrderNoDate,
        OrderStatusUnknown,
        ItemNoOrder,
        PaymentNoOrder,
        DiscountNoOrder,
        ExpenseNoOrder,
        ExpenseNoDate,
        ExpenseCompanyHasOrder,
        TransferNotTwoPeople,
        ItemDoneFlagDropped,
        PaymentDeletedKeptAsNote,
        TextTrimmed,
        TextRequired,
        TextTooLong,
        MoneyTwoDecimals,
        MoneyExtraDecimals,
        NotesTooLong,
        OrderTypeNotGarments,
        RowUpdatedBeforeCreated,
        TimeBeforeEarliest,
        TimeAfterRunStart,
    ];
}
