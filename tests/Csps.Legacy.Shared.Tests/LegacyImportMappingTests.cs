using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.Source;
using static Csps.Legacy.SharedTests.MappingTestData;

namespace Csps.Legacy.SharedTests;

/// <summary>MIG-04, MIG-09: the approved legacy mapping turns legacy rows into snapshots the domain accepts. Made-up rows only.</summary>
public sealed class LegacyImportMappingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly Guid Cash = OrderListSeed.PaymentMethods.Single(static row => row.Name == "Cash").Id;

    [Fact]
    public void ALegacyOrderWithOneItemAndOnePaymentMapsToASnapshotTheDomainAccepts()
    {
        var order = LegacyOrder();
        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment()]), Context(order));

        mapped.Rejected.ShouldBeEmpty();
        var snapshot = mapped.Snapshot.ShouldNotBeNull();
        snapshot.Number.ShouldBe("ORD-2025-L0042");
        snapshot.Status.ShouldBe(OrderStatus.InProduction);
        snapshot.Details.CustomerName.ShouldBe("Test Team");
        snapshot.Details.OrderDate.ShouldBe(new DateOnly(2025, 3, 4));

        var item = snapshot.Items.ShouldHaveSingleItem();
        item.ProductTypeId.ShouldBe(Garments);
        item.Description.ShouldBe("Jersey");
        item.SizeVariant.ShouldBeNull();
        item.Quantity.ShouldBe(2);
        item.UnitPrice.ShouldBe(450m);

        var payment = snapshot.Payments.ShouldHaveSingleItem();
        payment.PaymentMethodId.ShouldBe(Cash);
        payment.ReceivedByUserId.ShouldBe(StaffAda);
        payment.Notes.ShouldBe("Team Captain");
        payment.Reference.ShouldBeNull();
        payment.PaymentDate.ShouldBe(new DateOnly(2025, 3, 4));
        payment.Amount.ShouldBe(500m);

        var imported = ImportIt(snapshot);
        imported.Number.ShouldBe("ORD-2025-L0042");
        imported.Items.Single().Position.ShouldBe(0);
    }

    [Fact]
    public void AFiveDigitLegacyIdKeepsAllItsDigits()
    {
        var order = LegacyOrder(id: 12345);
        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem(orderId: 12345)]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Number.ShouldBe("ORD-2025-L12345");
    }

    [Theory]
    [InlineData(2025, 12, 31, 15, 59, 59, 2025)]
    [InlineData(2025, 12, 31, 16, 0, 0, 2026)]
    [InlineData(2026, 1, 1, 0, 0, 0, 2026)]
    [InlineData(2024, 12, 31, 16, 0, 0, 2025)]
    public void TheYearOfTheNumberFollowsTheManilaDate(int year, int month, int day, int hour, int minute, int second, int expectedYear)
    {
        var order = LegacyOrder(date: new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified));
        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Number.ShouldBe($"ORD-{expectedYear}-L0042");
    }

    [Fact]
    public void TwoOrdersWithTheSameNameAndDateBothMapToDifferentNumbers()
    {
        var first = LegacyOrder(id: 41);
        var second = LegacyOrder(id: 42);
        var context = Context(first, second);

        var a = LegacyImportMapping.MapOrder(first, Parts(items: [LegacyItem(orderId: 41)]), context);
        var b = LegacyImportMapping.MapOrder(second, Parts(items: [LegacyItem(orderId: 42)]), context);

        a.Snapshot.ShouldNotBeNull().Number.ShouldBe("ORD-2025-L0041");
        b.Snapshot.ShouldNotBeNull().Number.ShouldBe("ORD-2025-L0042");
    }

    [Theory]
    [InlineData(1, OrderStatus.Pending)]
    [InlineData(2, OrderStatus.InProduction)]
    [InlineData(3, OrderStatus.Completed)]
    public void TheLegacyStatusWordsMapOneToOne(int statusId, OrderStatus expected)
    {
        var order = LegacyOrder(status: statusId);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Status.ShouldBe(expected);
    }

    [Fact]
    public void NoStoredLegacyTotalReachesTheOrder()
    {
        var order = LegacyOrder();
        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment()]), Context(order));

        var imported = ImportIt(mapped.Snapshot.ShouldNotBeNull());

        imported.Total.ShouldBe(900m);
        imported.PaidTotal.ShouldBe(500m);
        imported.Balance.ShouldBe(400m);
        imported.DiscountTotal.ShouldBe(0m);
        imported.ExpensesTotal.ShouldBe(0m);
    }

    [Fact]
    public void ItemsTakeTheirPositionFromTheLegacyIdOrder()
    {
        var order = LegacyOrder();
        var mapped = LegacyImportMapping.MapOrder(
            order,
            Parts(items: [LegacyItem(id: 9, description: "Third"), LegacyItem(id: 3, description: "First"), LegacyItem(id: 5, description: "Second")]),
            Context(order));

        mapped.Snapshot.ShouldNotBeNull().Items.Select(static item => item.Description).ShouldBe(["First", "Second", "Third"]);
    }

    [Fact]
    public void PayerTextOfExactly500CharactersGoesIntoThePaymentNoteAnd501IsARejectedRow()
    {
        var order = LegacyOrder();

        var kept = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment(paidBy: new string('p', 500))]), Context(order));
        var over = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment(id: 7, paidBy: new string('p', 501))]), Context(order));

        kept.Snapshot.ShouldNotBeNull().Payments.Single().Notes.ShouldBe(new string('p', 500));
        over.Snapshot.ShouldBeNull();
        over.Rejected.ShouldBe([new RowNote(LegacyReasons.Payments, 7, LegacyReasons.TextTooLong)]);
    }

    [Fact]
    public void AKeptAndADeletedPaymentOnOneOrderImportAsCashAndAsOneNoteLine()
    {
        var order = LegacyOrder();
        var kept = LegacyPayment(id: 1, amount: 500m);
        var deleted = LegacyPayment(id: 2, amount: 1250m, paidTo: "ada", date: new DateTime(2026, 10, 6, 1, 0, 0, DateTimeKind.Unspecified));
        deleted.IsDeleted = true;
        deleted.DeletedBy = "bea";

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [kept, deleted]), Context(order));

        var snapshot = mapped.Snapshot.ShouldNotBeNull();
        snapshot.Payments.ShouldHaveSingleItem().Amount.ShouldBe(500m);
        snapshot.Details.Notes.ShouldBe("Legacy payment removed: Oct 6, 2026, ₱1,250.00, received by Zed Zero, removed by Yan One.");
        mapped.Explained.ShouldBe([new RowNote(LegacyReasons.Payments, 2, LegacyReasons.PaymentDeletedKeptAsNote)]);
        ImportIt(snapshot).Notes.ShouldBe(snapshot.Details.Notes);
    }

    [Fact]
    public void ANameThatMatchesNoStaffReadsLegacyImportInTheNoteLine()
    {
        var order = LegacyOrder();
        var deleted = LegacyPayment(paidTo: "cy");
        deleted.IsDeleted = true;
        deleted.DeletedBy = null;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [deleted]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Details.Notes.ShouldEndWith("received by Legacy import, removed by Legacy import.");
    }

    [Fact]
    public void ABlankPaidToGivesTheHolderAndABlankPaidByWritesNoPaymentNote()
    {
        var order = LegacyOrder();
        var payment = LegacyPayment(paidBy: "   ", paidTo: string.Empty);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [payment]), Context(order));

        var imported = mapped.Snapshot.ShouldNotBeNull().Payments.ShouldHaveSingleItem();
        imported.ReceivedByUserId.ShouldBe(Domain.Identity.LegacyHolder.Id);
        imported.Notes.ShouldBeNull();
    }

    [Fact]
    public void PayerTextWithNonAsciiLettersAndThePesoSignIsKeptExactlyAfterEdgeTrimming()
    {
        var order = LegacyOrder();
        var payment = LegacyPayment(paidBy: "  Ñandú ₱500 田中 ");

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [payment]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Payments.Single().Notes.ShouldBe("Ñandú ₱500 田中");
        mapped.Transformed.ShouldBe([new RowNote(LegacyReasons.Payments, 1, LegacyReasons.TextTrimmed)]);
    }

    [Fact]
    public void PaymentsTakeTheirPositionByPaymentIdAndRemovedLinesFollowPaymentIdOrder()
    {
        var order = LegacyOrder();
        var late = LegacyPayment(id: 30, amount: 30m);
        var early = LegacyPayment(id: 10, amount: 10m);
        var removedLate = LegacyPayment(id: 40, amount: 4m);
        removedLate.IsDeleted = true;
        var removedEarly = LegacyPayment(id: 20, amount: 2m);
        removedEarly.IsDeleted = true;

        var snapshot = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [late, removedLate, early, removedEarly]), Context(order)).Snapshot.ShouldNotBeNull();

        snapshot.Payments.Select(static payment => payment.Amount).ShouldBe([10m, 30m]);
        var lines = snapshot.Details.Notes.ShouldNotBeNull().Split('\n');
        lines.Length.ShouldBe(2);
        lines[0].ShouldContain("₱2.00");
        lines[1].ShouldContain("₱4.00");
    }

    [Fact]
    public void AMoneyValueWithZerosInTheExtraDecimalsIsKeptAtTwoAndListedAndANonzeroOneIsRejected()
    {
        var order = LegacyOrder();

        var transformed = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment(id: 5, amount: 12.3400m)]), Context(order));
        var rejected = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [LegacyPayment(id: 6, amount: 12.3450m)]), Context(order));

        transformed.Snapshot.ShouldNotBeNull().Payments.Single().Amount.ShouldBe(12.34m);
        transformed.Transformed.ShouldBe([new RowNote(LegacyReasons.Payments, 5, LegacyReasons.MoneyTwoDecimals)]);
        rejected.Snapshot.ShouldBeNull();
        rejected.Rejected.ShouldBe([new RowNote(LegacyReasons.Payments, 6, LegacyReasons.MoneyExtraDecimals)]);
    }

    [Fact]
    public void ADiscountIsAFixedAmountWithATrimmedReasonAndOneGiverLinePerDiscountInIdOrder()
    {
        var order = LegacyOrder();
        var second = LegacyDiscount(id: 2, description: "  Second  ", amount: 20m, givenBy: "bea");
        var first = LegacyDiscount(id: 1, description: "First", amount: 10m, givenBy: "nobody");

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], discounts: [second, first]), Context(order));

        var snapshot = mapped.Snapshot.ShouldNotBeNull();
        snapshot.Discounts.Select(static discount => (discount.Kind, discount.Value, discount.Reason)).ShouldBe(
        [
            (DiscountKind.Fixed, 10m, "First"),
            (DiscountKind.Fixed, 20m, "Second"),
        ]);
        snapshot.Details.Notes.ShouldBe("Legacy discount \"First\" given by Legacy import.\nLegacy discount \"Second\" given by Yan One.");
        mapped.Transformed.ShouldBe([new RowNote(LegacyReasons.Discounts, 2, LegacyReasons.TextTrimmed)]);
    }

    [Fact]
    public void ADiscountReasonOfExactly100CharactersIsKeptAnd101IsRejected()
    {
        var order = LegacyOrder();

        var kept = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], discounts: [LegacyDiscount(description: new string('r', 100))]), Context(order));
        var over = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], discounts: [LegacyDiscount(id: 3, description: new string('r', 101))]), Context(order));

        kept.Snapshot.ShouldNotBeNull();
        over.Snapshot.ShouldBeNull();
        over.Rejected.ShouldBe([new RowNote(LegacyReasons.Discounts, 3, LegacyReasons.TextTooLong)]);
    }

    [Fact]
    public void TheNoteIsTheTrimmedOriginalThenRemovedPaymentLinesThenDiscountLines()
    {
        var order = LegacyOrder();
        order.Note = "  Rush job ";
        var deleted = LegacyPayment(id: 2, amount: 100m, date: new DateTime(2025, 3, 4, 1, 0, 0, DateTimeKind.Unspecified));
        deleted.IsDeleted = true;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], payments: [deleted], discounts: [LegacyDiscount()]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Details.Notes.ShouldBe(
            "Rush job\nLegacy payment removed: Mar 4, 2025, ₱100.00, received by Zed Zero, removed by Legacy import.\nLegacy discount \"Loyal team\" given by Zed Zero.");
        mapped.Transformed.ShouldBe([new RowNote(LegacyReasons.Orders, 42, LegacyReasons.TextTrimmed)]);
    }

    [Fact]
    public void NotesOver2000CharactersAfterTheLinesAreARejectedRow()
    {
        var order = LegacyOrder();
        order.Note = new string('n', 1990);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], discounts: [LegacyDiscount()]), Context(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 42, LegacyReasons.NotesTooLong)]);
    }

    [Fact]
    public void NotesOfExactly2000CharactersAreKept()
    {
        var order = LegacyOrder();
        var line = NoteLines.DiscountGiver("Loyal team", "Zed Zero");
        order.Note = new string('n', 2000 - line.Length - 1);

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], discounts: [LegacyDiscount()]), Context(order));

        var snapshot = mapped.Snapshot.ShouldNotBeNull();
        snapshot.Details.Notes.ShouldNotBeNull().Length.ShouldBe(2000);
        ImportIt(snapshot);
    }

    [Fact]
    public void AnOrderExpenseIsOthersPaidByTheMatchedPersonOnTheManilaDate()
    {
        var order = LegacyOrder();
        var expense = LegacyExpense(spent: new DateTime(2025, 3, 5, 17, 0, 0, DateTimeKind.Unspecified), paidBy: "bea", description: "  Thread ");

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], expenses: [expense]), Context(order));

        var imported = mapped.Snapshot.ShouldNotBeNull().Expenses.ShouldHaveSingleItem();
        imported.OrderExpenseCategoryId.ShouldBe(OrderListSeed.OrderExpenseOthersId);
        imported.PaidByUserId.ShouldBe(StaffBea);
        imported.ExpenseDate.ShouldBe(new DateOnly(2025, 3, 6));
        imported.Description.ShouldBe("Thread");
        imported.Amount.ShouldBe(120m);
        mapped.Transformed.ShouldBe([new RowNote(LegacyReasons.Expenses, 1, LegacyReasons.TextTrimmed)]);
    }

    [Fact]
    public void ACompanyExpenseInTheOrdersRowsIsNeverAnOrderExpense()
    {
        var order = LegacyOrder();

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], expenses: [LegacyExpense(orderId: null, company: true)]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Expenses.ShouldBeEmpty();
    }

    [Fact]
    public void ACompanyExpenseMapsToTheImportWithOthersAndTheHolderAsCreator()
    {
        var expense = LegacyExpense(id: 77, orderId: null, company: true, amount: 300.5000m, description: " Rent ", spent: new DateTime(2025, 3, 5, 17, 0, 0, DateTimeKind.Unspecified), paidBy: "ada");

        var mapped = LegacyImportMapping.MapCompanyExpense(expense, Context());

        var import = mapped.Import.ShouldNotBeNull();
        import.LegacyId.ShouldBe(77);
        import.Date.ShouldBe(new DateOnly(2025, 3, 6));
        import.CategoryId.ShouldBe(Domain.Expenses.ExpenseCategorySeed.OthersId);
        import.Description.ShouldBe("Rent");
        import.Amount.ShouldBe(300.50m);
        import.PaidByUserId.ShouldBe(StaffAda);
        import.Notes.ShouldBeNull();
        import.Attribution.CreatedById.ShouldBe(Domain.Identity.LegacyHolder.Id);
        import.Attribution.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 5, 17, 0, 0, TimeSpan.Zero));
        mapped.Transformed.ShouldBe(
            [new RowNote(LegacyReasons.Expenses, 77, LegacyReasons.TextTrimmed), new RowNote(LegacyReasons.Expenses, 77, LegacyReasons.MoneyTwoDecimals)],
            ignoreOrder: true);
    }

    [Fact]
    public void ACompanyExpenseWithNoSpentDateOrWithAnOrderIsRejected()
    {
        var undated = LegacyExpense(id: 1, orderId: null, company: true);
        undated.SpentDate = null;
        var placed = LegacyExpense(id: 2, orderId: 42, company: true);

        var a = LegacyImportMapping.MapCompanyExpense(undated, Context());
        var b = LegacyImportMapping.MapCompanyExpense(placed, Context());

        a.Import.ShouldBeNull();
        a.Rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 1, LegacyReasons.ExpenseNoDate)]);
        b.Import.ShouldBeNull();
        b.Rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 2, LegacyReasons.ExpenseCompanyHasOrder)]);
    }

    [Fact]
    public void AnOrderExpenseRowGivenToTheCompanyMapperIsAProgrammingError()
    {
        Should.Throw<ArgumentException>(() => LegacyImportMapping.MapCompanyExpense(LegacyExpense(company: false), Context()));
    }

    [Fact]
    public void AMoneyTransferMapsToItsTwoPeopleTheManilaDateAndItsRecorder()
    {
        var transfer = LegacyTransfer(id: 7, amount: 300.5000m, date: new DateTime(2025, 3, 5, 17, 0, 0, DateTimeKind.Unspecified), recordedBy: "bea");

        var mapped = LegacyImportMapping.MapTransfer(transfer, Context());

        mapped.LegacyId.ShouldBe(7);
        mapped.Rejected.ShouldBeEmpty();
        mapped.Import.ShouldBe(new MoneyTransferImport(
            7,
            StaffAda,
            StaffBea,
            300.50m,
            new DateOnly(2025, 3, 6),
            new Domain.Common.ImportedAttribution(StaffBea, new DateTimeOffset(2025, 3, 5, 17, 0, 0, TimeSpan.Zero), null, null)));
        mapped.Transformed.ShouldBe([new RowNote(LegacyReasons.Transfers, 7, LegacyReasons.MoneyTwoDecimals)]);
    }

    // "cy" is an old user with no account, and "Ada Example" is the display name of "ada".
    [Theory]
    [InlineData("nobody here", "cy")]
    [InlineData("cy", "cy")]
    [InlineData("ada", "cy")]
    [InlineData("nobody here", "bea")]
    [InlineData("", "bea")]
    [InlineData("ada", "   ")]
    [InlineData("ada", "ada")]
    [InlineData("ada", "Ada Example")]
    public void ATransferWithoutTwoDifferentMatchedPeopleIsRejected(string from, string to)
    {
        var mapped = LegacyImportMapping.MapTransfer(LegacyTransfer(id: 7, from: from, to: to), Context());

        mapped.Import.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Transfers, 7, "transfer.not-two-people")]);
    }

    [Theory]
    [InlineData("2024-12-31T23:59:59", null, LegacyReasons.TimeBeforeEarliest)]
    [InlineData("2026-12-15T00:00:01", null, LegacyReasons.TimeAfterRunStart)]
    [InlineData("2025-03-05T03:00:00", "2026-12-15T00:00:01", LegacyReasons.TimeAfterRunStart)]
    [InlineData("2025-03-05T03:00:00", "2025-03-05T02:59:59", LegacyReasons.RowUpdatedBeforeCreated)]
    public void ATransferTimeOutsideTheRunOrAnUpdateBeforeTheTransferIsRejected(string date, string? updated, string reason)
    {
        var transfer = LegacyTransfer(id: 7, date: Stored(date));
        transfer.UpdatedDate = updated is null ? null : Stored(updated);

        var mapped = LegacyImportMapping.MapTransfer(transfer, Context() with { Window = LegacyTimeWindow.ForRun(Now) });

        mapped.Import.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Transfers, 7, reason)]);
    }

    [Fact]
    public void ATransferWithAThirdDecimalIsRejectedAndNeverRounded()
    {
        var mapped = LegacyImportMapping.MapTransfer(LegacyTransfer(id: 7, amount: 10.005m), Context());

        mapped.Import.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Transfers, 7, LegacyReasons.MoneyExtraDecimals)]);
    }

    [Fact]
    public void ASoftDeletedOrderIsARejectedRow()
    {
        var order = LegacyOrder();
        order.IsDeleted = true;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()]), Context(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 42, LegacyReasons.OrderDeleted)]);
    }

    [Fact]
    public void AnOrderWithNoDateOrAnUnknownStatusIsRejectedForEachReason()
    {
        var undated = LegacyOrder(id: 1);
        undated.OrderDate = null;
        var unknown = LegacyOrder(id: 2, status: 99);
        var noStatus = LegacyOrder(id: 3);
        noStatus.StatusId = null;

        var a = LegacyImportMapping.MapOrder(undated, Parts(items: [LegacyItem(orderId: 1)]), Context());
        var b = LegacyImportMapping.MapOrder(unknown, Parts(items: [LegacyItem(orderId: 2)]), Context());
        var c = LegacyImportMapping.MapOrder(noStatus, Parts(items: [LegacyItem(orderId: 3)]), Context());

        a.Snapshot.ShouldBeNull();
        a.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 1, LegacyReasons.OrderNoDate)]);
        b.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 2, LegacyReasons.OrderStatusUnknown)]);
        c.Rejected.ShouldBe([new RowNote(LegacyReasons.Orders, 3, LegacyReasons.OrderStatusUnknown)]);
    }

    [Fact]
    public void SeveralProblemsOnOneOrderAreAllListed()
    {
        var order = LegacyOrder(status: 99);
        order.IsDeleted = true;
        order.OrderDate = null;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()]), Context());

        mapped.Rejected.Select(static note => note.ReasonKey).ShouldBe([LegacyReasons.OrderDeleted, LegacyReasons.OrderNoDate, LegacyReasons.OrderStatusUnknown]);
    }

    [Fact]
    public void AnOrderExpenseWithNoSpentDateIsRejectedAndNeverDropped()
    {
        var order = LegacyOrder();
        var expense = LegacyExpense(id: 9);
        expense.SpentDate = null;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem()], expenses: [expense]), Context(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 9, LegacyReasons.ExpenseNoDate)]);
    }

    [Fact]
    public void ExpensesWhoseOrderIsNotInTheSetAreRejectedWithTheNoOrderReason()
    {
        var orderIds = new HashSet<int> { 42 };
        var placed = LegacyExpense(id: 1, orderId: 42);
        var missing = LegacyExpense(id: 2, orderId: 4242);
        var none = LegacyExpense(id: 3, orderId: null);
        var company = LegacyExpense(id: 4, orderId: null, company: true);

        var rejected = LegacyImportMapping.FindUnplacedRows(orderIds, [], [], [], [placed, missing, none, company]);

        rejected.ShouldBe([new RowNote(LegacyReasons.Expenses, 2, LegacyReasons.ExpenseNoOrder), new RowNote(LegacyReasons.Expenses, 3, LegacyReasons.ExpenseNoOrder)]);
    }

    [Fact]
    public void ItemsPaymentsAndDiscountsWhoseOrderIsNotInTheSetAreRejectedToo()
    {
        var orderIds = new HashSet<int> { 42 };

        var rejected = LegacyImportMapping.FindUnplacedRows(
            orderIds,
            [LegacyItem(id: 1, orderId: 42), LegacyItem(id: 2, orderId: 5)],
            [LegacyPayment(id: 3, orderId: 6)],
            [LegacyDiscount(id: 4, orderId: 7)],
            []);

        rejected.ShouldBe(
        [
            new RowNote(LegacyReasons.OrderItems, 2, LegacyReasons.ItemNoOrder),
            new RowNote(LegacyReasons.Payments, 3, LegacyReasons.PaymentNoOrder),
            new RowNote(LegacyReasons.Discounts, 4, LegacyReasons.DiscountNoOrder),
        ]);
    }

    [Fact]
    public void ALimitExceededOnAnyFieldIsRejectedNeverCut()
    {
        var order = LegacyOrder(name: new string('c', 101));
        var item = LegacyItem(id: 5, description: new string('d', 201));
        var expense = LegacyExpense(id: 6, description: new string('e', 201));

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [item], expenses: [expense]), Context(order));

        mapped.Snapshot.ShouldBeNull();
        mapped.Rejected.ShouldBe(
        [
            new RowNote(LegacyReasons.Orders, 42, LegacyReasons.TextTooLong),
            new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.TextTooLong),
            new RowNote(LegacyReasons.Expenses, 6, LegacyReasons.TextTooLong),
        ]);
    }

    [Fact]
    public void RequiredTextThatIsEmptyIsRejected()
    {
        var order = LegacyOrder(name: "   ");
        var item = LegacyItem(id: 5, description: string.Empty);
        var discount = LegacyDiscount(id: 6, description: "  ");

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [item], discounts: [discount]), Context(order));

        mapped.Rejected.ShouldBe(
        [
            new RowNote(LegacyReasons.Orders, 42, LegacyReasons.TextRequired),
            new RowNote(LegacyReasons.OrderItems, 5, LegacyReasons.TextRequired),
            new RowNote(LegacyReasons.Discounts, 6, LegacyReasons.TextRequired),
        ]);
    }

    [Fact]
    public void TheDoneFlagIsDroppedAndCountedAsExplainedAndTheItemStillImports()
    {
        var order = LegacyOrder();
        var done = LegacyItem(id: 8);
        done.IsDone = true;

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [done, LegacyItem(id: 9)]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Items.Count.ShouldBe(2);
        mapped.Explained.ShouldBe([new RowNote(LegacyReasons.OrderItems, 8, LegacyReasons.ItemDoneFlagDropped)]);
        mapped.Transformed.ShouldBeEmpty();
        mapped.Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void TrimmedOrderAndItemTextIsListedAsTransformed()
    {
        var order = LegacyOrder(name: "  Test Team ");

        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem(id: 3, description: " Jersey")]), Context(order));

        mapped.Snapshot.ShouldNotBeNull().Details.CustomerName.ShouldBe("Test Team");
        mapped.Transformed.ShouldBe([new RowNote(LegacyReasons.Orders, 42, LegacyReasons.TextTrimmed), new RowNote(LegacyReasons.OrderItems, 3, LegacyReasons.TextTrimmed)]);
    }

    [Fact]
    public void RowNotesCarryOnlyATableAnIdAndAKnownReasonKeyAndNeverTheValue()
    {
        var order = LegacyOrder(name: "  Secret Team Name ");
        var deleted = LegacyPayment(id: 2, amount: 12.3450m, paidBy: new string('p', 501));
        deleted.IsDeleted = true;
        var mapped = LegacyImportMapping.MapOrder(order, Parts(items: [LegacyItem(description: " Secret item ")], payments: [LegacyPayment(paidBy: new string('x', 600)), deleted]), Context(order));

        var notes = mapped.Transformed.Concat(mapped.Rejected).Concat(mapped.Explained).ToList();

        notes.ShouldNotBeEmpty();
        typeof(RowNote).GetProperties().Select(static property => property.Name).ShouldBe(["Entity", "LegacyId", "ReasonKey"], ignoreOrder: true);
        foreach (var note in notes)
        {
            LegacyReasons.All.ShouldContain(note.ReasonKey);
            note.ToString().ShouldNotContain("Secret");
            note.ToString().ShouldNotContain("12.34");
        }
    }

    [Fact]
    public void EveryReasonKeyIsListedOnceWithItsOwnShape()
    {
        LegacyReasons.All.Distinct(StringComparer.Ordinal).Count().ShouldBe(LegacyReasons.All.Count);
        LegacyReasons.All.ShouldAllBe(static key => key.Contains('.', StringComparison.Ordinal) && key.All(static letter => !char.IsUpper(letter)));
    }

    [Fact]
    public void ARichOrderWithEveryKindOfRowGoesThroughTheDomainAndKeepsItsComputedFigures()
    {
        var order = LegacyOrder();
        var deleted = LegacyPayment(id: 3, amount: 70m);
        deleted.IsDeleted = true;

        var mapped = LegacyImportMapping.MapOrder(
            order,
            Parts(
                items: [LegacyItem(id: 1, quantity: 2, price: 450m), LegacyItem(id: 2, quantity: 1, price: 100.0000m)],
                payments: [LegacyPayment(id: 1, amount: 500m), LegacyPayment(id: 2, amount: 200.5000m), deleted],
                discounts: [LegacyDiscount(amount: 50m)],
                expenses: [LegacyExpense(amount: 120m)]),
            Context(order));

        var imported = ImportIt(mapped.Snapshot.ShouldNotBeNull());
        imported.Subtotal.ShouldBe(1000m);
        imported.DiscountTotal.ShouldBe(50m);
        imported.Total.ShouldBe(950m);
        imported.PaidTotal.ShouldBe(700.50m);
        imported.Balance.ShouldBe(249.50m);
        imported.ExpensesTotal.ShouldBe(120m);
    }

    private static DateTime Stored(string text) => DateTime.ParseExact(text, "yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    private static Domain.Orders.Order ImportIt(OrderImportSnapshot snapshot) =>
        Domain.Orders.Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;
}
