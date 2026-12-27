using System.Globalization;
using Csps.Application.Expenses;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.Shared.Mapping;

/// <summary>
/// The approved legacy mapping (15 D-55) as pure functions: legacy rows in, an import snapshot out, with the row's "transformed" and
/// "rejected" notes. It touches no database and copies no stored legacy total (15 D-06). Only trimming and two-decimal storage are
/// automatic (16 D-02); every other misfit is a rejected row (16 D-01).
/// </summary>
internal static class LegacyImportMapping
{
    private static readonly Guid CashId = OrderListSeed.PaymentMethods.Single(static row => row.Name == "Cash").Id;

    /// <summary>Maps one legacy order with its items, payments, discounts and order expenses to an import snapshot.</summary>
    /// <param name="order">The legacy order row.</param>
    /// <param name="parts">The legacy rows of the order; the caller groups each part by its own order id, as <c>LegacyImportSet.PartsByOrder</c> does.</param>
    /// <param name="context">The people, status names and list ids.</param>
    /// <returns>The mapped order; the snapshot is null when any row of it is rejected.</returns>
    public static MappedOrder MapOrder(FullOrdersRow order, LegacyOrderParts parts, LegacyMappingContext context)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(context);

        var notes = new RowNotes();
        var id = order.OrderId;
        var status = CheckOrderRow(order, context, notes);

        var customerName = notes.RequiredText(LegacyReasons.Orders, id, order.OrderName, OrderRules.CustomerNameMaxLength);
        var originalNote = notes.Text(LegacyReasons.Orders, id, order.Note, OrderRules.NotesMaxLength);
        var items = MapItems(parts, context, notes);
        var (payments, removedPayments) = MapPayments(parts, context, notes);
        var (discounts, discountGivers) = MapDiscounts(parts, context, notes);
        var keptExpenses = parts.Expenses.Where(static expense => !expense.IsCompanyExpenses).OrderBy(static expense => expense.ExpenseId).ToList();
        var expenses = MapExpenses(keptExpenses, context, notes);

        var orderNotes = NoteLines.Compose(originalNote, removedPayments, discountGivers);
        if (orderNotes is not null && orderNotes.Length > OrderRules.NotesMaxLength)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.NotesTooLong);
        }

        if (order.OrderDate is not { } stored || status is null)
        {
            return Rejected(id, notes);
        }

        var createdAt = context.OrderCreatedAt.TryGetValue(id, out var tied) ? tied : LegacyAttribution.AsUtc(stored);
        var stamps = BuildStamps(order, parts, keptExpenses, context, createdAt);
        CheckStamps(stamps, context.Window, notes);
        CheckDeletedPaymentTimes(parts, context.Window, notes);
        if (notes.Rejected.Count > 0)
        {
            return Rejected(id, notes);
        }

        var orderDate = LegacyDates.ToManilaDate(stored);
        var number = string.Create(CultureInfo.InvariantCulture, $"ORD-{orderDate.Year:D4}-L{id:D4}");
        var details = new OrderDetails(customerName, null, null, null, null, orderDate, null, orderNotes);
        var snapshot = new OrderImportSnapshot(number, details, status.Value, items)
        {
            Discounts = discounts,
            Payments = payments,
            Expenses = expenses,
            StatusHistory = [new ImportedStatusChange(null, status.Value, context.People.Resolve(order.UpdatedBy).UserId, stamps.StatusChangedAt)],
            Attribution = stamps.Order,
            ItemAttributions = [.. stamps.Items.Select(static row => row.Stamp)],
            PaymentAttributions = [.. stamps.Payments.Select(static row => row.Stamp)],
            DiscountAttributions = [.. stamps.Discounts.Select(static row => row.Stamp)],
            ExpenseAttributions = [.. stamps.Expenses.Select(static row => row.Stamp)],
        };
        return new MappedOrder(id, snapshot, notes.Transformed, notes.Rejected, notes.Explained);
    }

    /// <summary>Maps one legacy company expense (15 D-16, P4): category Others, the Manila date, the matched payer and the holder as creator.</summary>
    /// <param name="expense">The legacy expense row; it must be marked as a company expense.</param>
    /// <param name="context">The people and list ids.</param>
    /// <returns>The mapped expense; the import is null when the row is rejected.</returns>
    /// <exception cref="ArgumentException">The row is not a company expense.</exception>
    public static MappedCompanyExpense MapCompanyExpense(FullExpensesRow expense, LegacyMappingContext context)
    {
        ArgumentNullException.ThrowIfNull(expense);
        ArgumentNullException.ThrowIfNull(context);
        if (!expense.IsCompanyExpenses)
        {
            throw new ArgumentException("Only a company expense maps here.", nameof(expense));
        }

        var notes = new RowNotes();
        var id = expense.ExpenseId;
        if (expense.OrderId is not null)
        {
            notes.Reject(LegacyReasons.Expenses, id, LegacyReasons.ExpenseCompanyHasOrder);
        }

        if (expense.SpentDate is null)
        {
            notes.Reject(LegacyReasons.Expenses, id, LegacyReasons.ExpenseNoDate);
        }

        var description = notes.RequiredText(LegacyReasons.Expenses, id, expense.Description, ExpenseRules.DescriptionMaxLength);
        var amount = notes.Money(LegacyReasons.Expenses, id, expense.Amount);
        if (expense.SpentDate is { } spentOn)
        {
            CheckStamp(notes, LegacyReasons.Expenses, id, LegacyAttribution.ForExpense(expense, spentOn, context.People), context.Window);
        }

        if (notes.Rejected.Count > 0 || expense.SpentDate is not { } spent)
        {
            return new MappedCompanyExpense(id, null, notes.Transformed, notes.Rejected);
        }

        var import = new CompanyExpenseImport(
            id,
            LegacyDates.ToManilaDate(spent),
            ExpenseCategorySeed.OthersId,
            description,
            amount,
            context.People.Resolve(expense.PaidBy).UserId,
            null,
            LegacyAttribution.ForExpense(expense, spent, context.People));
        return new MappedCompanyExpense(id, import, notes.Transformed, notes.Rejected);
    }

    /// <summary>Maps one legacy money transfer (17 D-36): two different matched people, the Manila date and who recorded it.</summary>
    /// <param name="transfer">The legacy transfer row.</param>
    /// <param name="context">The people of this run.</param>
    /// <returns>The mapped transfer; the import is null when the row is rejected.</returns>
    public static MappedMoneyTransfer MapTransfer(FullMoneyTransfersRow transfer, LegacyMappingContext context)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(context);

        var notes = new RowNotes();
        var id = transfer.MoneyTransfersId;
        var from = context.People.Resolve(transfer.TransferFrom).UserId;
        var to = context.People.Resolve(transfer.TransferTo).UserId;
        if (from == LegacyHolder.Id || to == LegacyHolder.Id || from == to)
        {
            notes.Reject(LegacyReasons.Transfers, id, LegacyReasons.TransferNotTwoPeople);
        }

        var amount = notes.Money(LegacyReasons.Transfers, id, transfer.TransferAmount);
        var stamp = LegacyAttribution.ForTransfer(transfer, context.People);
        CheckStamp(notes, LegacyReasons.Transfers, id, stamp, context.Window);
        var import = notes.Rejected.Count > 0
            ? null
            : new MoneyTransferImport(id, from, to, amount, LegacyDates.ToManilaDate(transfer.TransferDate), stamp);
        return new MappedMoneyTransfer(id, import, notes.Transformed, notes.Rejected);
    }

    /// <summary>
    /// Finds the child rows that have no order to go to (16 D-01): an item, payment or discount whose order is not in the set, and an
    /// order expense with no order or an order that is not in the set. Company expenses are not looked at.
    /// </summary>
    /// <param name="orderIds">The legacy order ids that are in the set.</param>
    /// <param name="items">All legacy items.</param>
    /// <param name="payments">All legacy payments.</param>
    /// <param name="discounts">All legacy discounts.</param>
    /// <param name="expenses">All legacy expenses.</param>
    /// <returns>One rejected note for each row with no order.</returns>
    public static IReadOnlyList<RowNote> FindUnplacedRows(
        IReadOnlySet<int> orderIds,
        IEnumerable<FullOrderItemsRow> items,
        IEnumerable<FullPaymentsRow> payments,
        IEnumerable<FullDiscountsRow> discounts,
        IEnumerable<FullExpensesRow> expenses)
    {
        ArgumentNullException.ThrowIfNull(orderIds);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(discounts);
        ArgumentNullException.ThrowIfNull(expenses);

        return
        [
            .. items.Where(item => !orderIds.Contains(item.OrderId)).Select(static item => new RowNote(LegacyReasons.OrderItems, item.OrderItemId, LegacyReasons.ItemNoOrder)),
            .. payments.Where(payment => !orderIds.Contains(payment.OrderId)).Select(static payment => new RowNote(LegacyReasons.Payments, payment.PaymentId, LegacyReasons.PaymentNoOrder)),
            .. discounts.Where(discount => !orderIds.Contains(discount.OrderId)).Select(static discount => new RowNote(LegacyReasons.Discounts, discount.OrderDiscountId, LegacyReasons.DiscountNoOrder)),
            .. expenses
                .Where(expense => !expense.IsCompanyExpenses && (expense.OrderId is not { } orderId || !orderIds.Contains(orderId)))
                .Select(static expense => new RowNote(LegacyReasons.Expenses, expense.ExpenseId, LegacyReasons.ExpenseNoOrder)),
        ];
    }

    private static MappedOrder Rejected(int id, RowNotes notes) => new(id, null, notes.Transformed, notes.Rejected, notes.Explained);

    // The checks on the order row itself: deleted (16 D-38), no date, the one used order type (15 D-41) and a known status.
    private static OrderStatus? CheckOrderRow(FullOrdersRow order, LegacyMappingContext context, RowNotes notes)
    {
        var id = order.OrderId;
        if (order.IsDeleted == true)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderDeleted);
        }

        if (order.OrderDate is null)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderNoDate);
        }

        if (context.UsedOrderTypeId is { } used && order.OrderTypeId != used)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderTypeNotGarments);
        }

        var status = ReadStatus(order.StatusId, context.StatusNames);
        if (status is null)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderStatusUnknown);
        }

        return status;
    }

    private static OrderStamps BuildStamps(FullOrdersRow order, LegacyOrderParts parts, List<FullExpensesRow> keptExpenses, LegacyMappingContext context, DateTimeOffset createdAt)
    {
        var people = context.People;
        var statusChangedAt = LegacyAttribution.StatusChangedAt(createdAt, parts);
        return new OrderStamps(
            order.OrderId,
            LegacyAttribution.ForOrder(order, people, createdAt, statusChangedAt),
            statusChangedAt,
            [.. parts.Items.OrderBy(static item => item.OrderItemId).Select(item => (item.OrderItemId, LegacyAttribution.ForItem(item, people, createdAt)))],
            [.. KeptPayments(parts).Select(payment => (payment.PaymentId, LegacyAttribution.ForPayment(payment, people)))],
            [.. parts.Discounts.OrderBy(static discount => discount.OrderDiscountId).Select(discount => (discount.OrderDiscountId, LegacyAttribution.ForDiscount(discount, people, createdAt)))],
            [.. keptExpenses.Where(static expense => expense.SpentDate is not null).Select(expense => (expense.ExpenseId, LegacyAttribution.ForExpense(expense, expense.SpentDate.GetValueOrDefault(), people)))]);
    }

    // 16 D-52 and D-47: a created or updated time outside the window, or an update before its creation, is refused and never re-dated.
    private static void CheckStamps(OrderStamps stamps, LegacyTimeWindow window, RowNotes notes)
    {
        CheckStamp(notes, LegacyReasons.Orders, stamps.OrderId, stamps.Order with { UpdatedById = null, UpdatedAtUtc = null }, window);
        foreach (var (id, stamp) in stamps.Items)
        {
            CheckStamp(notes, LegacyReasons.OrderItems, id, stamp, window);
        }

        foreach (var (id, stamp) in stamps.Payments)
        {
            CheckStamp(notes, LegacyReasons.Payments, id, stamp, window);
        }

        foreach (var (id, stamp) in stamps.Discounts)
        {
            CheckStamp(notes, LegacyReasons.Discounts, id, stamp, window);
        }

        foreach (var (id, stamp) in stamps.Expenses)
        {
            CheckStamp(notes, LegacyReasons.Expenses, id, stamp, window);
        }
    }

    // A deleted payment is not imported as a record, but its date is printed in the order note, so its times are held to the same window.
    private static void CheckDeletedPaymentTimes(LegacyOrderParts parts, LegacyTimeWindow window, RowNotes notes)
    {
        foreach (var payment in parts.Payments.Where(static payment => payment.IsDeleted == true))
        {
            foreach (var time in new DateTime?[] { payment.PaymentDate, payment.UpdatedDate }.OfType<DateTime>())
            {
                if (window.Check(LegacyAttribution.AsUtc(time)) is { } reason)
                {
                    notes.Reject(LegacyReasons.Payments, payment.PaymentId, reason);
                }
            }
        }
    }

    private static void CheckStamp(RowNotes notes, string entity, int id, ImportedAttribution stamp, LegacyTimeWindow window)
    {
        foreach (var time in new DateTimeOffset?[] { stamp.CreatedAtUtc, stamp.UpdatedAtUtc }.OfType<DateTimeOffset>())
        {
            if (window.Check(time) is { } reason)
            {
                notes.Reject(entity, id, reason);
            }
        }

        if (stamp.UpdatedAtUtc is { } updated && updated < stamp.CreatedAtUtc)
        {
            notes.Reject(entity, id, LegacyReasons.RowUpdatedBeforeCreated);
        }
    }

    private sealed record OrderStamps(
        int OrderId,
        ImportedAttribution Order,
        DateTimeOffset StatusChangedAt,
        List<(int Id, ImportedAttribution Stamp)> Items,
        List<(int Id, ImportedAttribution Stamp)> Payments,
        List<(int Id, ImportedAttribution Stamp)> Discounts,
        List<(int Id, ImportedAttribution Stamp)> Expenses);

    private static List<NewOrderItem> MapItems(LegacyOrderParts parts, LegacyMappingContext context, RowNotes notes)
    {
        var items = new List<NewOrderItem>();
        foreach (var item in parts.Items.OrderBy(static item => item.OrderItemId))
        {
            var description = notes.RequiredText(LegacyReasons.OrderItems, item.OrderItemId, item.Description, OrderRules.ItemDescriptionMaxLength);
            var price = notes.Money(LegacyReasons.OrderItems, item.OrderItemId, item.Price);
            if (item.IsDone == true)
            {
                notes.Explain(LegacyReasons.OrderItems, item.OrderItemId, LegacyReasons.ItemDoneFlagDropped);
            }

            items.Add(new NewOrderItem(context.GarmentsProductTypeId, description, null, item.Quantity, price));
        }

        return items;
    }

    // A kept payment imports as Cash with the matched receiver and the payer text as its note; a deleted one becomes a P9 line.
    private static (List<NewOrderPayment> Payments, List<string> RemovedLines) MapPayments(LegacyOrderParts parts, LegacyMappingContext context, RowNotes notes)
    {
        var payments = new List<NewOrderPayment>();
        var removed = new List<string>();
        foreach (var payment in parts.Payments.OrderBy(static payment => payment.PaymentId))
        {
            var amount = notes.Money(LegacyReasons.Payments, payment.PaymentId, payment.Amount);
            var date = LegacyDates.ToManilaDate(payment.PaymentDate);
            var receiver = context.People.Resolve(payment.PaidTo).UserId;
            if (payment.IsDeleted == true)
            {
                var remover = context.People.Resolve(payment.DeletedBy).UserId;
                removed.Add(NoteLines.RemovedPayment(date, amount, context.NameOf(receiver), context.NameOf(remover)));
                notes.Explain(LegacyReasons.Payments, payment.PaymentId, LegacyReasons.PaymentDeletedKeptAsNote);
                continue;
            }

            var payer = notes.Text(LegacyReasons.Payments, payment.PaymentId, payment.PaidBy, OrderRules.PaymentNotesMaxLength);
            payments.Add(new NewOrderPayment(date, amount, CashId, null, payer.Length == 0 ? null : payer, receiver));
        }

        return (payments, removed);
    }

    private static (List<NewOrderDiscount> Discounts, List<string> GiverLines) MapDiscounts(LegacyOrderParts parts, LegacyMappingContext context, RowNotes notes)
    {
        var discounts = new List<NewOrderDiscount>();
        var givers = new List<string>();
        foreach (var discount in parts.Discounts.OrderBy(static discount => discount.OrderDiscountId))
        {
            var reason = notes.RequiredText(LegacyReasons.Discounts, discount.OrderDiscountId, discount.Description, OrderRules.DiscountReasonMaxLength);
            var amount = notes.Money(LegacyReasons.Discounts, discount.OrderDiscountId, discount.Amount);
            discounts.Add(new NewOrderDiscount(DiscountKind.Fixed, amount, reason));
            givers.Add(NoteLines.DiscountGiver(reason, context.NameOf(context.People.Resolve(discount.DiscountedBy).UserId)));
        }

        return (discounts, givers);
    }

    private static List<NewOrderExpense> MapExpenses(List<FullExpensesRow> rows, LegacyMappingContext context, RowNotes notes)
    {
        var expenses = new List<NewOrderExpense>();
        foreach (var expense in rows)
        {
            if (expense.SpentDate is not { } spent)
            {
                notes.Reject(LegacyReasons.Expenses, expense.ExpenseId, LegacyReasons.ExpenseNoDate);
                continue;
            }

            var description = notes.Text(LegacyReasons.Expenses, expense.ExpenseId, expense.Description, OrderRules.ExpenseDescriptionMaxLength);
            var amount = notes.Money(LegacyReasons.Expenses, expense.ExpenseId, expense.Amount);
            expenses.Add(new NewOrderExpense(
                LegacyDates.ToManilaDate(spent),
                amount,
                OrderListSeed.OrderExpenseOthersId,
                description.Length == 0 ? null : description,
                context.People.Resolve(expense.PaidBy).UserId));
        }

        return expenses;
    }

    private static IEnumerable<FullPaymentsRow> KeptPayments(LegacyOrderParts parts) =>
        parts.Payments.Where(static payment => payment.IsDeleted != true).OrderBy(static payment => payment.PaymentId);

    // Open is Pending, In Progress is In Production, Completed is Completed (OD-3); anything else is not mapped.
    private static OrderStatus? ReadStatus(int? statusId, IReadOnlyDictionary<int, string?> statusNames)
    {
        var name = statusId is { } id && statusNames.TryGetValue(id, out var found) ? found?.Trim() : null;
        if (string.Equals(name, "Open", StringComparison.OrdinalIgnoreCase))
        {
            return OrderStatus.Pending;
        }

        if (string.Equals(name, "In Progress", StringComparison.OrdinalIgnoreCase))
        {
            return OrderStatus.InProduction;
        }

        return string.Equals(name, "Completed", StringComparison.OrdinalIgnoreCase) ? OrderStatus.Completed : null;
    }

    // Collects the row notes of one mapped row. A note is listed once, however many values of the row caused it.
    private sealed class RowNotes
    {
        public List<RowNote> Transformed { get; } = [];

        public List<RowNote> Rejected { get; } = [];

        public List<RowNote> Explained { get; } = [];

        public void Reject(string entity, int id, string reason) => AddOnce(Rejected, new RowNote(entity, id, reason));

        public void Explain(string entity, int id, string reason) => AddOnce(Explained, new RowNote(entity, id, reason));

        public string Text(string entity, int id, string? raw, int max)
        {
            var value = LegacyValues.Text(raw, max);
            Record(entity, id, value);
            return value.Value;
        }

        public string RequiredText(string entity, int id, string? raw, int max)
        {
            var value = Text(entity, id, raw, max);
            if (value.Length == 0)
            {
                Reject(entity, id, LegacyReasons.TextRequired);
            }

            return value;
        }

        public decimal Money(string entity, int id, decimal amount)
        {
            var value = LegacyValues.Money(amount);
            Record(entity, id, value);
            return value.Value;
        }

        private static void AddOnce(List<RowNote> list, RowNote note)
        {
            if (!list.Contains(note))
            {
                list.Add(note);
            }
        }

        private void Record<T>(string entity, int id, LegacyValue<T> value)
        {
            if (value.State == ValueState.Kept || value.ReasonKey is null)
            {
                return;
            }

            AddOnce(value.State == ValueState.Rejected ? Rejected : Transformed, new RowNote(entity, id, value.ReasonKey));
        }
    }
}
