using Csps.Domain.Identity;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using static Csps.Legacy.SharedTests.MappingTestData;

namespace Csps.Legacy.SharedTests;

/// <summary>
/// 16 D-47 (5, 6), D-52, 15 D-41, IN5-01 and IN5-05: the map refuses implausible times, an update before its creation, an order of another type
/// and a part of another order, and never re-dates or moves a row. Made-up rows only.
/// </summary>
public sealed class LegacyTimeRulesTests
{
    private static readonly DateTimeOffset RunStart = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTime Placeholder = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static readonly DateTime Future = new(2026, 12, 16, 0, 0, 0, DateTimeKind.Unspecified);

    private static LegacyMappingContext Windowed(params FullOrdersRow[] ties) =>
        Context(ties) with { Window = LegacyTimeWindow.ForRun(RunStart), UsedOrderTypeId = 1 };

    [Fact]
    public void TheEarliestYearIsTheReviewedConstant()
    {
        LegacyTimeWindow.EarliestYear.ShouldBe(2025);
        LegacyTimeWindow.EarliestInstant.ShouldBe(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void AGoodRowInsideTheWindowIsAccepted()
    {
        var order = LegacyOrder();

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment()]), Windowed(order));

        mapped.Rejected.ShouldBeEmpty();
        mapped.Snapshot.ShouldNotBeNull();
    }

    [Fact]
    public void ATimeExactlyAtTheEdgesOfTheWindowIsAccepted()
    {
        var first = LegacyOrder(date: LegacyTimeWindow.EarliestInstant.UtcDateTime);
        var last = LegacyOrder(id: 43, date: RunStart.UtcDateTime);

        LegacyImportMapping.MapOrder(first, Parts(items: [LegacyItem()]), Windowed(first)).Rejected.ShouldBeEmpty();
        LegacyImportMapping.MapOrder(last, Parts(items: [LegacyItem(orderId: 43)]), Windowed(last)).Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderDatedBeforeTheEarliestYearOrAfterTheRunStartIsRefusedAndListed()
    {
        var early = LegacyOrder(id: 1, date: Placeholder);
        var late = LegacyOrder(id: 2, date: Future);

        var a = LegacyImportMapping.MapOrder(early, Parts(items: [LegacyItem(orderId: 1)]), Windowed(early, late));
        var b = LegacyImportMapping.MapOrder(late, Parts(items: [LegacyItem(orderId: 2)]), Windowed(early, late));

        a.Snapshot.ShouldBeNull();
        a.Rejected.ShouldContain(new RowNote(LegacyReasons.Orders, 1, LegacyReasons.TimeBeforeEarliest));
        b.Snapshot.ShouldBeNull();
        b.Rejected.ShouldContain(new RowNote(LegacyReasons.Orders, 2, LegacyReasons.TimeAfterRunStart));
    }

    [Fact]
    public void EachPartKindIsHeldToTheWindowByItsOwnId()
    {
        var order = LegacyOrder();
        var item = LegacyItem(id: 5);
        item.CreatedDate = Placeholder;
        var payment = LegacyPayment(id: 6, date: Future);
        var discount = LegacyDiscount(id: 7);
        discount.DiscountDate = Placeholder;
        var expense = LegacyExpense(id: 8, spent: Placeholder);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [item], payments: [payment], discounts: [discount], expenses: [expense]), Windowed(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldContain(new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.TimeBeforeEarliest));
        mapped.Rejected.ShouldContain(new RowNote(LegacyReasons.Payments, 6, LegacyReasons.TimeAfterRunStart));
        mapped.Rejected.ShouldContain(new RowNote(LegacyReasons.Discounts, 7, LegacyReasons.TimeBeforeEarliest));
        mapped.Rejected.ShouldContain(new RowNote(LegacyReasons.Expenses, 8, LegacyReasons.TimeBeforeEarliest));
    }

    [Fact]
    public void AnUpdatedTimeOutsideTheWindowIsRefusedToo()
    {
        var order = LegacyOrder();
        var item = LegacyItem(id: 5);
        item.UpdatedBy = "bea";
        item.UpdatedDate = Future;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [item]), Windowed(order));

        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.TimeAfterRunStart)]);
    }

    [Fact]
    public void ADeletedPaymentDatedOutsideTheWindowIsRefusedBecauseItsDateIsPrintedInTheNote()
    {
        var order = LegacyOrder();
        var deleted = LegacyPayment(id: 9, date: Placeholder);
        deleted.IsDeleted = true;
        deleted.DeletedBy = "ada";

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [deleted]), Windowed(order));

        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Payments, 9, LegacyReasons.TimeBeforeEarliest)]);
    }

    [Fact]
    public void ACompanyExpenseOutsideTheWindowIsRefused()
    {
        var early = LegacyImportMapping.MapCompanyExpense(LegacyExpense(id: 3, orderId: null, company: true, spent: Placeholder), Windowed());
        var late = LegacyImportMapping.MapCompanyExpense(LegacyExpense(id: 4, orderId: null, company: true, spent: Future), Windowed());

        early.Import.ShouldBeNull();
        early.Rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 3, LegacyReasons.TimeBeforeEarliest)]);
        late.Rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 4, LegacyReasons.TimeAfterRunStart)]);
    }

    [Fact]
    public void AnUpdateBeforeItsCreationIsRefusedForItemsPaymentsDiscountsAndExpenses()
    {
        var order = LegacyOrder();
        var item = LegacyItem(id: 5);
        item.CreatedDate = new DateTime(2025, 6, 2, 0, 0, 0, DateTimeKind.Unspecified);
        item.UpdatedBy = "bea";
        item.UpdatedDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var payment = LegacyPayment(id: 6);
        payment.UpdatedBy = "bea";
        payment.UpdatedDate = payment.PaymentDate.AddDays(-1);
        var discount = LegacyDiscount(id: 7);
        discount.DiscountDate = new DateTime(2025, 6, 2, 0, 0, 0, DateTimeKind.Unspecified);
        discount.UpdateDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var expense = LegacyExpense(id: 8);
        expense.UpdatedBy = "bea";
        expense.UpdatedDate = expense.SpentDate!.Value.AddDays(-1);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [item], payments: [payment], discounts: [discount], expenses: [expense]), Windowed(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldBe(
            [
                new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.RowUpdatedBeforeCreated),
                new RowNote(LegacyReasons.Payments, 6, LegacyReasons.RowUpdatedBeforeCreated),
                new RowNote(LegacyReasons.Discounts, 7, LegacyReasons.RowUpdatedBeforeCreated),
                new RowNote(LegacyReasons.Expenses, 8, LegacyReasons.RowUpdatedBeforeCreated),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public void AnItemUpdatedBeforeItsOrderWasCreatedIsRefusedWhenItHasNoCreatedDate()
    {
        var order = LegacyOrder();
        var item = LegacyItem(id: 5);
        item.UpdatedBy = "bea";
        item.UpdatedDate = StoredOrderDate.AddDays(-1);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [item]), Windowed(order));

        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.RowUpdatedBeforeCreated)]);
    }

    [Fact]
    public void ACompanyExpenseUpdatedBeforeItsDateIsRefused()
    {
        var expense = LegacyExpense(id: 4, orderId: null, company: true);
        expense.UpdatedBy = "bea";
        expense.UpdatedDate = expense.SpentDate!.Value.AddHours(-1);

        var mapped = LegacyImportMapping.MapCompanyExpense(expense, Windowed());

        mapped.Import.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 4, LegacyReasons.RowUpdatedBeforeCreated)]);
    }

    [Fact]
    public void AnUpdateAtTheSameInstantAsTheCreationIsAccepted()
    {
        var order = LegacyOrder();
        var item = LegacyItem(id: 5);
        item.CreatedDate = new DateTime(2025, 6, 2, 0, 0, 0, DateTimeKind.Unspecified);
        item.UpdatedBy = "bea";
        item.UpdatedDate = item.CreatedDate;

        LegacyImportMapping.MapOrder(order, Parts(items: [item]), Windowed(order)).Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderOfAnotherTypeIsRefusedAndTheUsedTypeIsAccepted()
    {
        var other = LegacyOrder(id: 1);
        other.OrderTypeId = 2;
        var none = LegacyOrder(id: 2);
        none.OrderTypeId = null;
        var used = LegacyOrder(id: 3);

        var a = LegacyImportMapping.MapOrder(other, Parts(items: [LegacyItem(orderId: 1)]), Windowed(other, none, used));
        var b = LegacyImportMapping.MapOrder(none, Parts(items: [LegacyItem(orderId: 2)]), Windowed(other, none, used));
        var c = LegacyImportMapping.MapOrder(used, Parts(items: [LegacyItem(orderId: 3)]), Windowed(other, none, used));

        a.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 1, LegacyReasons.OrderTypeNotGarments)]);
        b.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 2, LegacyReasons.OrderTypeNotGarments)]);
        c.Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void PartsThatNameAnotherOrderAreRefusedByTheirOwnIds()
    {
        var order = LegacyOrder();
        var expense = LegacyExpense(id: 8, orderId: 99);

        var mapped = LegacyImportMapping.MapOrder(
            order,
            Parts(items: [LegacyItem(id: 5, orderId: 99)], payments: [LegacyPayment(id: 6, orderId: 99)], discounts: [LegacyDiscount(id: 7, orderId: 99)], expenses: [expense]),
            Windowed(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldBe(
            [
                new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.PartNotInOrder),
                new RowNote(LegacyReasons.Payments, 6, LegacyReasons.PartNotInOrder),
                new RowNote(LegacyReasons.Discounts, 7, LegacyReasons.PartNotInOrder),
                new RowNote(LegacyReasons.Expenses, 8, LegacyReasons.PartNotInOrder),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public void ATieGroupStaysBelowTheNextStoredTime()
    {
        var tied = new DateTime(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);
        var next = tied.AddMilliseconds(2);

        var created = TieOffsets.Assign([(1, tied), (2, tied), (3, tied), (4, next)]);

        var nextInstant = new DateTimeOffset(DateTime.SpecifyKind(next, DateTimeKind.Utc));
        created[1].ShouldBe(new DateTimeOffset(DateTime.SpecifyKind(tied, DateTimeKind.Utc)));
        created[1].ShouldBeLessThan(created[2]);
        created[2].ShouldBeLessThan(created[3]);
        created[3].ShouldBeLessThan(nextInstant);
        created[4].ShouldBe(nextInstant);
    }

    [Fact]
    public void ATieGroupWithRoomKeepsTheOneMillisecondStep()
    {
        var tied = new DateTime(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);

        var created = TieOffsets.Assign([(1, tied), (2, tied), (3, tied), (4, tied.AddMinutes(1))]);

        (created[2] - created[1]).ShouldBe(TieOffsets.Step);
        (created[3] - created[2]).ShouldBe(TieOffsets.Step);
    }

    [Fact]
    public void StaffNamesReadFirstLastAndLeaveOutAnAccountWithNoName()
    {
        var named = new LiveStaff(StaffAda, "ada@example.invalid", "Zed", "Zero", "Manager", true, false);
        var blank = new LiveStaff(StaffBea, "bea@example.invalid", " ", string.Empty, "Admin", true, false);

        var names = StaffDisplayNames.Build([named, blank]);

        names.ShouldBe(new Dictionary<Guid, string> { [StaffAda] = "Zed Zero" });
    }

    [Fact]
    public void ANoteLineShowsTheMatchedStaffAsFirstLast()
    {
        var order = LegacyOrder();
        var deleted = LegacyPayment(id: 9, paidTo: "ada");
        deleted.IsDeleted = true;
        deleted.DeletedBy = "bea";
        var context = Windowed(order) with { StaffNames = StaffDisplayNames.Build([new LiveStaff(StaffAda, "ada@example.invalid", "Zed", "Zero", "Manager", true, false), new LiveStaff(StaffBea, "bea@example.invalid", "Yan", "One", "Admin", true, false)]) };

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [deleted]), context);

        mapped.Snapshot.ShouldNotBeNull().Details.Notes.ShouldNotBeNull().ShouldContain("received by Zed Zero, removed by Yan One.");
        LegacyHolder.Id.ShouldNotBe(StaffAda);
    }
}
