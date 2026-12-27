using Csps.Domain.Common;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.Shared.Mapping;

/// <summary>The who-and-when rules of the approved mapping (MIG-10, 15 D-10, D-18, D-32, D-33, 16 D-36).</summary>
internal static class LegacyAttribution
{
    /// <summary>Reads a stored legacy time as UTC, keeping milliseconds, at offset zero.</summary>
    public static DateTimeOffset AsUtc(DateTime stored) => new(DateTime.SpecifyKind(stored, DateTimeKind.Utc));

    /// <summary>The order: its creator (else the holder) at its created instant. A named updater gets the status-changed time (15 D-32); no name means no updated stamp.</summary>
    public static ImportedAttribution ForOrder(FullOrdersRow order, LegacyPeople people, DateTimeOffset createdAt, DateTimeOffset statusChangedAt)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(people);

        var creator = people.Resolve(order.CreatedBy).UserId;
        return string.IsNullOrWhiteSpace(order.UpdatedBy)
            ? new ImportedAttribution(creator, createdAt, null, null)
            : new ImportedAttribution(creator, createdAt, people.Resolve(order.UpdatedBy).UserId, statusChangedAt);
    }

    /// <summary>An item: created at its own date, else its order's created time (15 D-33).</summary>
    public static ImportedAttribution ForItem(FullOrderItemsRow item, LegacyPeople people, DateTimeOffset orderCreatedAt)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(people);

        var createdAt = item.CreatedDate is { } date ? AsUtc(date) : orderCreatedAt;
        return Stamp(people.Resolve(item.CreatedBy).UserId, createdAt, item.UpdatedBy, item.UpdatedDate, people);
    }

    /// <summary>A payment: created at its payment date (15 D-33).</summary>
    public static ImportedAttribution ForPayment(FullPaymentsRow payment, LegacyPeople people)
    {
        ArgumentNullException.ThrowIfNull(payment);
        ArgumentNullException.ThrowIfNull(people);

        return Stamp(people.Resolve(payment.CreatedBy).UserId, AsUtc(payment.PaymentDate), payment.UpdatedBy, payment.UpdatedDate, people);
    }

    /// <summary>A discount: the holder made it, at its own date if it has one, else its order's created time (15 D-33).</summary>
    public static ImportedAttribution ForDiscount(FullDiscountsRow discount, LegacyPeople people, DateTimeOffset orderCreatedAt)
    {
        ArgumentNullException.ThrowIfNull(discount);
        ArgumentNullException.ThrowIfNull(people);

        var createdAt = discount.DiscountDate is { } date ? AsUtc(date) : orderCreatedAt;
        return Stamp(LegacyHolder.Id, createdAt, discount.UpdatedBy, discount.UpdateDate, people);
    }

    /// <summary>An order expense or a company expense: the holder made it, at its spent date (15 D-33).</summary>
    public static ImportedAttribution ForExpense(FullExpensesRow expense, DateTime spent, LegacyPeople people)
    {
        ArgumentNullException.ThrowIfNull(expense);
        ArgumentNullException.ThrowIfNull(people);

        return Stamp(LegacyHolder.Id, AsUtc(spent), expense.UpdatedBy, expense.UpdatedDate, people);
    }

    /// <summary>A money transfer: the person who recorded it, else the holder, at its transfer date (15 D-33, 17 D-36).</summary>
    public static ImportedAttribution ForTransfer(FullMoneyTransfersRow transfer, LegacyPeople people)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(people);

        return Stamp(people.Resolve(transfer.TransferBy).UserId, AsUtc(transfer.TransferDate), transfer.UpdatedBy, transfer.UpdatedDate, people);
    }

    /// <summary>
    /// The status-changed time of an order (15 D-32): the latest date on its own parts (items, kept payments, discounts, order expenses),
    /// never earlier than the order's created time. A deleted payment is not a part of the imported order and does not count.
    /// </summary>
    public static DateTimeOffset StatusChangedAt(DateTimeOffset orderCreatedAt, LegacyOrderParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var times = parts.Items.SelectMany(static item => new[] { item.CreatedDate, item.UpdatedDate })
            .Concat(parts.Payments.Where(static payment => payment.IsDeleted != true).SelectMany(static payment => new DateTime?[] { payment.PaymentDate, payment.UpdatedDate }))
            .Concat(parts.Discounts.Select(static discount => discount.UpdateDate))
            .Concat(parts.Expenses.Where(static expense => !expense.IsCompanyExpenses).SelectMany(static expense => new[] { expense.SpentDate, expense.UpdatedDate }))
            .OfType<DateTime>()
            .Select(AsUtc);
        return times.Aggregate(orderCreatedAt, static (latest, time) => time > latest ? time : latest);
    }

    // 16 D-36: a name with no time takes the record's own created time; a time with no name takes the holder; neither means no updated stamp.
    private static ImportedAttribution Stamp(Guid createdBy, DateTimeOffset createdAt, string? updatedBy, DateTime? updatedDate, LegacyPeople people)
    {
        var named = !string.IsNullOrWhiteSpace(updatedBy);
        if (!named && updatedDate is null)
        {
            return new ImportedAttribution(createdBy, createdAt, null, null);
        }

        var updater = named ? people.Resolve(updatedBy).UserId : LegacyHolder.Id;
        return new ImportedAttribution(createdBy, createdAt, updater, updatedDate is { } time ? AsUtc(time) : createdAt);
    }
}
