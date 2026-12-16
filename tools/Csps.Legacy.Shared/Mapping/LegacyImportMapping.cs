using System.Globalization;
using Csps.Application.Expenses;
using Csps.Domain.Expenses;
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
    /// <param name="parts">The legacy rows of the order.</param>
    /// <param name="context">The people, status names and list ids.</param>
    /// <returns>The mapped order; the snapshot is null when any row of it is rejected.</returns>
    public static MappedOrder MapOrder(FullOrdersRow order, LegacyOrderParts parts, LegacyMappingContext context)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(context);

        var notes = new RowNotes();
        var id = order.OrderId;
        if (order.IsDeleted == true)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderDeleted);
        }

        if (order.OrderDate is null)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderNoDate);
        }

        var status = ReadStatus(order.StatusId, context.StatusNames);
        if (status is null)
        {
            notes.Reject(LegacyReasons.Orders, id, LegacyReasons.OrderStatusUnknown);
        }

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

        if (notes.Rejected.Count > 0 || order.OrderDate is not { } stored || status is null)
        {
            return new MappedOrder(id, null, notes.Transformed, notes.Rejected, notes.Explained);
        }

        var orderDate = LegacyDates.ToManilaDate(stored);
        var number = string.Create(CultureInfo.InvariantCulture, $"ORD-{orderDate.Year:D4}-L{id:D4}");
        var details = new OrderDetails(customerName, null, null, null, null, orderDate, null, orderNotes);
        var createdAt = context.OrderCreatedAt.TryGetValue(id, out var tied) ? tied : LegacyAttribution.AsUtc(stored);
        var statusChangedAt = LegacyAttribution.StatusChangedAt(createdAt, parts);
        var people = context.People;

        var snapshot = new OrderImportSnapshot(number, details, status.Value, items)
        {
            Discounts = discounts,
            Payments = payments,
            Expenses = expenses,
            StatusHistory = [new ImportedStatusChange(null, status.Value, people.Resolve(order.UpdatedBy).UserId, statusChangedAt)],
            Attribution = LegacyAttribution.ForOrder(order, people, createdAt, statusChangedAt),
            ItemAttributions = [.. parts.Items.OrderBy(static item => item.OrderItemId).Select(item => LegacyAttribution.ForItem(item, people, createdAt))],
            PaymentAttributions = [.. KeptPayments(parts).Select(payment => LegacyAttribution.ForPayment(payment, people))],
            DiscountAttributions = [.. parts.Discounts.OrderBy(static discount => discount.OrderDiscountId).Select(discount => LegacyAttribution.ForDiscount(discount, people, createdAt))],
            ExpenseAttributions = [.. keptExpenses.Where(static expense => expense.SpentDate is not null).Select(expense => LegacyAttribution.ForExpense(expense, expense.SpentDate.GetValueOrDefault(), people))],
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
