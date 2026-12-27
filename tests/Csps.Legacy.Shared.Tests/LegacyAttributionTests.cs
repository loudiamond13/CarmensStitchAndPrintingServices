using Csps.Domain.Identity;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.Source;
using static Csps.Legacy.SharedTests.MappingTestData;

namespace Csps.Legacy.SharedTests;

/// <summary>MIG-10: who made each imported record and when, by the approved tables and 16 D-36. Made-up rows only.</summary>
public sealed class LegacyAttributionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly DateTimeOffset OrderCreated = new(2025, 3, 4, 2, 30, 0, TimeSpan.Zero);

    [Fact]
    public void AnOrderIsCreatedByTheMatchedCreatorAtTheStoredOrderDate()
    {
        var order = LegacyOrder(createdBy: "ada", updatedBy: null);

        var stamp = Snapshot(order, Parts(items: [LegacyItem()])).Attribution.ShouldNotBeNull();

        stamp.CreatedById.ShouldBe(StaffAda);
        stamp.CreatedAtUtc.ShouldBe(OrderCreated);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nobody here")]
    [InlineData("cy")]
    public void ABlankOrUnmatchedCreatorGivesTheLegacyHolder(string? createdBy)
    {
        var order = LegacyOrder(createdBy: createdBy, updatedBy: null);

        Snapshot(order, Parts(items: [LegacyItem(createdBy: createdBy ?? string.Empty)])).Attribution.ShouldNotBeNull().CreatedById.ShouldBe(LegacyHolder.Id);
        Snapshot(order, Parts(items: [LegacyItem(createdBy: createdBy ?? string.Empty)])).ItemAttributions.Single().CreatedById.ShouldBe(LegacyHolder.Id);
    }

    [Fact]
    public void AnOrderWithNoUpdaterGetsNoUpdatedStamp()
    {
        var order = LegacyOrder(updatedBy: null);

        var stamp = Snapshot(order, Parts(items: [LegacyItem()])).Attribution.ShouldNotBeNull();

        stamp.UpdatedById.ShouldBeNull();
        stamp.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void AnOrderWithAnUpdaterIsUpdatedByThemAtTheLatestPartTime()
    {
        var order = LegacyOrder(updatedBy: "bea");
        var parts = Parts(
            items: [LegacyItem()],
            payments: [LegacyPayment(date: new DateTime(2025, 3, 6, 4, 0, 0, DateTimeKind.Unspecified))]);

        var stamp = Snapshot(order, parts).Attribution.ShouldNotBeNull();

        stamp.UpdatedById.ShouldBe(StaffBea);
        stamp.UpdatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 6, 4, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void AnItemTakesItsOwnCreatedDateElseTheOrdersCreatedTime()
    {
        var order = LegacyOrder();
        var dated = LegacyItem(id: 1);
        dated.CreatedDate = new DateTime(2025, 3, 4, 5, 0, 0, 250, DateTimeKind.Unspecified);
        var undated = LegacyItem(id: 2);

        var stamps = Snapshot(order, Parts(items: [dated, undated])).ItemAttributions;

        stamps[0].CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 4, 5, 0, 0, 250, TimeSpan.Zero));
        stamps[1].CreatedAtUtc.ShouldBe(OrderCreated);
    }

    [Fact]
    public void APaymentIsCreatedByItsCreatorAtItsPaymentDate()
    {
        var order = LegacyOrder();
        var payment = LegacyPayment(createdBy: "bea", date: new DateTime(2025, 3, 4, 9, 45, 30, 123, DateTimeKind.Unspecified));

        var stamp = Snapshot(order, Parts(payments: [payment])).PaymentAttributions.ShouldHaveSingleItem();

        stamp.CreatedById.ShouldBe(StaffBea);
        stamp.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 4, 9, 45, 30, 123, TimeSpan.Zero));
        stamp.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        stamp.CreatedAtUtc.Millisecond.ShouldBe(123);
    }

    [Fact]
    public void ADiscountIsCreatedByTheHolderAtTheOrdersCreatedTime()
    {
        var order = LegacyOrder();

        var stamp = Snapshot(order, Parts(discounts: [LegacyDiscount(givenBy: "ada")])).DiscountAttributions.ShouldHaveSingleItem();

        stamp.CreatedById.ShouldBe(LegacyHolder.Id);
        stamp.CreatedAtUtc.ShouldBe(OrderCreated);
    }

    [Fact]
    public void ADiscountWithADateKeepsIt()
    {
        var order = LegacyOrder();
        var discount = LegacyDiscount();
        discount.DiscountDate = new DateTime(2025, 3, 5, 1, 0, 0, DateTimeKind.Unspecified);

        var stamp = Snapshot(order, Parts(discounts: [discount])).DiscountAttributions.ShouldHaveSingleItem();

        stamp.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 5, 1, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void AnExpenseIsCreatedByTheHolderAtItsSpentDate()
    {
        var order = LegacyOrder();
        var expense = LegacyExpense(spent: new DateTime(2025, 3, 5, 3, 0, 0, DateTimeKind.Unspecified), paidBy: "ada");

        var stamp = Snapshot(order, Parts(expenses: [expense])).ExpenseAttributions.ShouldHaveSingleItem();

        stamp.CreatedById.ShouldBe(LegacyHolder.Id);
        stamp.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 5, 3, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void AnUpdatedNameWithNoUpdatedTimeGivesTheRecordsOwnCreatedTime()
    {
        var order = LegacyOrder();
        var payment = LegacyPayment();
        payment.UpdatedBy = "bea";
        var expense = LegacyExpense();
        expense.UpdatedBy = "ada";
        var item = LegacyItem();
        item.UpdatedBy = "bea";

        var snapshot = Snapshot(order, Parts(items: [item], payments: [payment], expenses: [expense]));

        var paymentStamp = snapshot.PaymentAttributions.Single();
        paymentStamp.UpdatedById.ShouldBe(StaffBea);
        paymentStamp.UpdatedAtUtc.ShouldBe(paymentStamp.CreatedAtUtc);
        var expenseStamp = snapshot.ExpenseAttributions.Single();
        expenseStamp.UpdatedById.ShouldBe(StaffAda);
        expenseStamp.UpdatedAtUtc.ShouldBe(expenseStamp.CreatedAtUtc);
        var itemStamp = snapshot.ItemAttributions.Single();
        itemStamp.UpdatedAtUtc.ShouldBe(OrderCreated);
    }

    [Fact]
    public void AnUpdatedTimeWithNoUpdatedNameGivesTheHolderAsUpdater()
    {
        var order = LegacyOrder();
        var expense = LegacyExpense();
        expense.UpdatedDate = new DateTime(2025, 3, 9, 6, 0, 0, 500, DateTimeKind.Unspecified);

        var stamp = Snapshot(order, Parts(expenses: [expense])).ExpenseAttributions.Single();

        stamp.UpdatedById.ShouldBe(LegacyHolder.Id);
        stamp.UpdatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 9, 6, 0, 0, 500, TimeSpan.Zero));
    }

    [Fact]
    public void AnUpdatedNameAndTimeAreBothKept()
    {
        var order = LegacyOrder();
        var item = LegacyItem();
        item.UpdatedBy = "bea";
        item.UpdatedDate = new DateTime(2025, 3, 8, 6, 0, 0, DateTimeKind.Unspecified);

        var stamp = Snapshot(order, Parts(items: [item])).ItemAttributions.Single();

        stamp.UpdatedById.ShouldBe(StaffBea);
        stamp.UpdatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 8, 6, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void ARecordWithNeitherAnUpdatedNameNorTimeGetsNoUpdatedStamp()
    {
        var order = LegacyOrder();

        var snapshot = Snapshot(order, Parts(items: [LegacyItem()], payments: [LegacyPayment()], discounts: [LegacyDiscount()], expenses: [LegacyExpense()]));

        var stamps = snapshot.ItemAttributions.Concat(snapshot.PaymentAttributions).Concat(snapshot.DiscountAttributions).Concat(snapshot.ExpenseAttributions).ToList();
        stamps.Count.ShouldBe(4);
        foreach (var stamp in stamps)
        {
            stamp.UpdatedById.ShouldBeNull();
            stamp.UpdatedAtUtc.ShouldBeNull();
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("cy")]
    public void ATransferWithNoMatchedRecorderIsCreatedByTheHolderAtItsTransferDate(string? recordedBy)
    {
        var stamp = LegacyAttribution.ForTransfer(LegacyTransfer(recordedBy: recordedBy), People());

        stamp.ShouldBe(new Domain.Common.ImportedAttribution(LegacyHolder.Id, new DateTimeOffset(2025, 3, 5, 3, 0, 0, TimeSpan.Zero), null, null));
    }

    [Fact]
    public void ATransferIsCreatedByItsRecorderAndUpdatedByTheSameRuleAsACompanyExpense()
    {
        var updated = new DateTime(2025, 3, 9, 6, 0, 0, DateTimeKind.Unspecified);
        var named = LegacyTransfer(recordedBy: "bea");
        named.UpdatedBy = "ada";
        var dated = LegacyTransfer(recordedBy: "bea");
        dated.UpdatedDate = updated;
        var both = LegacyTransfer(recordedBy: "bea");
        both.UpdatedBy = "ada";
        both.UpdatedDate = updated;

        var stamps = new[] { named, dated, both }.Select(static row => LegacyAttribution.ForTransfer(row, People())).ToList();

        stamps.ShouldAllBe(static stamp => stamp.CreatedById == StaffBea);
        stamps.Select(static stamp => (stamp.UpdatedById, stamp.UpdatedAtUtc)).ShouldBe(
        [
            (StaffAda, stamps[0].CreatedAtUtc),
            (LegacyHolder.Id, LegacyAttribution.AsUtc(updated)),
            (StaffAda, LegacyAttribution.AsUtc(updated)),
        ]);
    }

    [Fact]
    public void ThreeOrdersWithOneStoredDateGetOneMillisecondApartInLegacyIdOrder()
    {
        var created = TieOffsets.Assign([(42, StoredOrderDate), (7, StoredOrderDate), (99, StoredOrderDate)]);

        created[7].ShouldBe(OrderCreated);
        created[42].ShouldBe(OrderCreated.AddMilliseconds(1));
        created[99].ShouldBe(OrderCreated.AddMilliseconds(2));
    }

    [Fact]
    public void OrdersWithDistinctDatesGetNoOffset()
    {
        var other = StoredOrderDate.AddMinutes(1);

        var created = TieOffsets.Assign([(1, StoredOrderDate), (2, other)]);

        created[1].ShouldBe(OrderCreated);
        created[2].ShouldBe(OrderCreated.AddMinutes(1));
    }

    [Fact]
    public void TiedOrdersKeepTheirOrderInTheMappedCreatedTimes()
    {
        var first = LegacyOrder(id: 41);
        var second = LegacyOrder(id: 42);
        var context = Context(first, second);

        var a = LegacyImportMapping.MapOrder(first, Parts(items: [LegacyItem(orderId: 41)]), context).Snapshot.ShouldNotBeNull();
        var b = LegacyImportMapping.MapOrder(second, Parts(items: [LegacyItem(orderId: 42)]), context).Snapshot.ShouldNotBeNull();

        a.Attribution.ShouldNotBeNull().CreatedAtUtc.ShouldBe(OrderCreated);
        b.Attribution.ShouldNotBeNull().CreatedAtUtc.ShouldBe(OrderCreated.AddMilliseconds(1));
        b.ItemAttributions.Single().CreatedAtUtc.ShouldBe(OrderCreated.AddMilliseconds(1));
    }

    [Fact]
    public void TheStatusHistoryHasOneRowAtTheLatestPartTimeMadeByTheMatchedUpdater()
    {
        var order = LegacyOrder(updatedBy: "bea");
        var item = LegacyItem();
        item.UpdatedDate = new DateTime(2025, 3, 10, 1, 0, 0, DateTimeKind.Unspecified);
        var payment = LegacyPayment(date: new DateTime(2025, 3, 6, 4, 0, 0, DateTimeKind.Unspecified));
        payment.UpdatedDate = new DateTime(2025, 3, 12, 8, 0, 0, 5, DateTimeKind.Unspecified);
        var discount = LegacyDiscount();
        discount.UpdateDate = new DateTime(2025, 3, 11, 1, 0, 0, DateTimeKind.Unspecified);
        var expense = LegacyExpense(spent: new DateTime(2025, 3, 7, 1, 0, 0, DateTimeKind.Unspecified));

        var row = Snapshot(order, Parts(items: [item], payments: [payment], discounts: [discount], expenses: [expense])).StatusHistory.ShouldHaveSingleItem();

        row.FromStatus.ShouldBeNull();
        row.ToStatus.ShouldBe(OrderStatus.InProduction);
        row.ChangedById.ShouldBe(StaffBea);
        row.ChangedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 12, 8, 0, 0, 5, TimeSpan.Zero));
    }

    [Fact]
    public void TheStatusRowIsNeverEarlierThanTheOrderAndTheHolderMakesItWhenThereIsNoUpdater()
    {
        var order = LegacyOrder(updatedBy: null);
        var early = LegacyPayment(date: new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Unspecified));

        var row = Snapshot(order, Parts(payments: [early])).StatusHistory.ShouldHaveSingleItem();

        row.ChangedAtUtc.ShouldBe(OrderCreated);
        row.ChangedById.ShouldBe(LegacyHolder.Id);
    }

    [Fact]
    public void ADeletedPaymentDoesNotMoveTheStatusTime()
    {
        var order = LegacyOrder();
        var deleted = LegacyPayment(date: new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified));
        deleted.IsDeleted = true;

        var row = Snapshot(order, Parts(items: [LegacyItem()], payments: [deleted])).StatusHistory.ShouldHaveSingleItem();

        row.ChangedAtUtc.ShouldBe(OrderCreated);
    }

    [Fact]
    public void EveryStampOfARichOrderHasACreatorACreatedTimeAndATimeForEachUpdater()
    {
        var order = LegacyOrder(updatedBy: "bea");
        var item = LegacyItem();
        item.UpdatedBy = "bea";
        var payment = LegacyPayment();
        payment.UpdatedDate = new DateTime(2025, 3, 8, 0, 0, 0, DateTimeKind.Unspecified);
        var discount = LegacyDiscount();
        var expense = LegacyExpense();
        expense.UpdatedBy = "ada";
        expense.UpdatedDate = new DateTime(2025, 3, 9, 0, 0, 0, DateTimeKind.Unspecified);

        var snapshot = Snapshot(order, Parts(items: [item], payments: [payment], discounts: [discount], expenses: [expense]));

        var stamps = new[] { snapshot.Attribution.ShouldNotBeNull() }
            .Concat(snapshot.ItemAttributions)
            .Concat(snapshot.PaymentAttributions)
            .Concat(snapshot.DiscountAttributions)
            .Concat(snapshot.ExpenseAttributions)
            .ToList();
        stamps.Count.ShouldBe(5);
        foreach (var stamp in stamps)
        {
            stamp.CreatedAtUtc.ShouldNotBe(default);
            stamp.CreatedById.ShouldNotBe(Guid.Empty);
            stamp.UpdatedById.ShouldNotBe(Guid.Empty);
            (stamp.UpdatedAtUtc is not null).ShouldBe(stamp.UpdatedById is not null);
            if (stamp.UpdatedAtUtc is { } updated)
            {
                updated.ShouldBeGreaterThanOrEqualTo(stamp.CreatedAtUtc);
            }
        }
    }

    [Fact]
    public void TheStampedSnapshotGoesThroughOrderImport()
    {
        var order = LegacyOrder(updatedBy: "bea");
        var payment = LegacyPayment();
        payment.UpdatedBy = "bea";
        var snapshot = Snapshot(order, Parts(items: [LegacyItem()], payments: [payment], discounts: [LegacyDiscount()], expenses: [LegacyExpense()]));

        var imported = Domain.Orders.Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;

        imported.CreatedById.ShouldBe(StaffAda);
        imported.CreatedAtUtc.ShouldBe(OrderCreated);
        imported.UpdatedById.ShouldBe(StaffBea);
        imported.Payments.Single().UpdatedAtUtc.ShouldBe(imported.Payments.Single().CreatedAtUtc);
        imported.StatusChanges.ShouldHaveSingleItem().ChangedById.ShouldBe(StaffBea);
        imported.Discounts.Single().CreatedById.ShouldBe(LegacyHolder.Id);
        imported.Expenses.Single().CreatedById.ShouldBe(LegacyHolder.Id);
    }

    private static OrderImportSnapshot Snapshot(FullOrdersRow order, LegacyOrderParts parts) =>
        LegacyImportMapping.MapOrder(order, parts, Context(order)).Snapshot.ShouldNotBeNull();
}
