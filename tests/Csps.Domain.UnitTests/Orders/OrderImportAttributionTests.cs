using Csps.Domain.Common;
using Csps.Domain.Orders;

namespace Csps.Domain.UnitTests.Orders;

/// <summary>
/// MIG-10, P3: an imported order and each of its parts carry their own legacy creator, created time, updater and updated time, and
/// are marked as import-stamped. MIG-09: the payment figures come through unchanged. An import with no attribution is unchanged.
/// </summary>
public sealed class OrderImportAttributionTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 10, 28);
    private static readonly Guid JerseyType = Guid.Parse("01a17fce-7800-7f5d-bc6c-5d14ceeca0c6");
    private static readonly Guid Cash = Guid.Parse("01a17fce-7806-77e1-91b7-d3b852f2fd1d");
    private static readonly Guid Fabric = Guid.Parse("01a17fce-780b-75d1-89e0-5b3b9b185a2c");
    private static readonly Guid Admin = Guid.Parse("7c1e0b52-3d94-4a8e-b6f0-9a2d5e8c1f43");
    private static readonly Guid Manager = Guid.Parse("2f9a6d10-58b3-4c7e-8a41-d03e7b95c628");
    private static readonly Guid Maker = Guid.Parse("5b8d3e71-0c24-4f69-9a1e-72c4d8f06b35");

    private static readonly ImportedAttribution OrderStamp =
        new(Admin, new DateTimeOffset(2025, 3, 4, 2, 30, 0, 1, TimeSpan.Zero), Manager, new DateTimeOffset(2025, 3, 5, 8, 0, 0, TimeSpan.Zero));

    private static readonly ImportedAttribution ItemStamp =
        new(Manager, new DateTimeOffset(2025, 3, 4, 2, 31, 0, 2, TimeSpan.Zero), null, null);

    private static readonly ImportedAttribution PaymentStamp =
        new(Admin, new DateTimeOffset(2025, 3, 4, 9, 45, 30, 3, TimeSpan.FromHours(7)), Maker, new DateTimeOffset(2025, 3, 6, 10, 15, 0, 4, TimeSpan.FromHours(-6)));

    [Fact]
    public void TheOrderTheItemAndThePaymentEachHoldTheirOwnStampsAndAreMarked()
    {
        var snapshot = Valid() with
        {
            Attribution = OrderStamp,
            ItemAttributions = [ItemStamp],
            PaymentAttributions = [PaymentStamp],
        };

        var order = Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;

        AssertStamp(order, OrderStamp);
        AssertStamp(order.Items.Single(), ItemStamp);
        AssertStamp(order.Payments.Single(), PaymentStamp);
    }

    [Fact]
    public void MillisecondsAreKeptAndTheInstantsAreStoredAtOffsetZero()
    {
        var snapshot = Valid() with { Attribution = OrderStamp, ItemAttributions = [ItemStamp], PaymentAttributions = [PaymentStamp] };

        var order = Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;
        var payment = order.Payments.Single();

        order.CreatedAtUtc.Millisecond.ShouldBe(1);
        order.Items.Single().CreatedAtUtc.Millisecond.ShouldBe(2);
        payment.CreatedAtUtc.Millisecond.ShouldBe(3);
        payment.UpdatedAtUtc.ShouldNotBeNull().Millisecond.ShouldBe(4);
        order.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        payment.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        payment.UpdatedAtUtc.ShouldNotBeNull().Offset.ShouldBe(TimeSpan.Zero);
        payment.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 4, 2, 45, 30, 3, TimeSpan.Zero));
        payment.UpdatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 6, 16, 15, 0, 4, TimeSpan.Zero));
    }

    [Fact]
    public void TheStampsOfTwoChildrenOneMillisecondApartKeepTheirOrder()
    {
        var first = new ImportedAttribution(Admin, new DateTimeOffset(2025, 3, 4, 2, 30, 0, 500, TimeSpan.Zero), null, null);
        var second = first with { CreatedAtUtc = first.CreatedAtUtc.AddMilliseconds(1) };
        var snapshot = Valid() with { Items = [Item(), Item()], Payments = [], Attribution = OrderStamp, ItemAttributions = [first, second] };

        var order = Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;

        (order.Items[1].CreatedAtUtc - order.Items[0].CreatedAtUtc).ShouldBe(TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public void ThePaymentFiguresComeThroughUnchangedWhenAStampIsAdded()
    {
        var plain = Order.Import(Valid(), OrderImportRules.Default, Now, Today).Value.Payments.Single();
        var snapshot = Valid() with { Attribution = OrderStamp, ItemAttributions = [ItemStamp], PaymentAttributions = [PaymentStamp] };

        var stamped = Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;
        var payment = stamped.Payments.Single();

        payment.Amount.ShouldBe(plain.Amount);
        payment.PaymentDate.ShouldBe(plain.PaymentDate);
        payment.PaymentMethodId.ShouldBe(plain.PaymentMethodId);
        payment.ReceivedByUserId.ShouldBe(plain.ReceivedByUserId);
        payment.OrderId.ShouldBe(stamped.Id);
        payment.Amount.ShouldBe(2500.00m);
        payment.PaymentDate.ShouldBe(Today.AddDays(-3));
        payment.PaymentMethodId.ShouldBe(Cash);
        payment.ReceivedByUserId.ShouldBe(Admin);
    }

    [Fact]
    public void AnImportWithNoAttributionMarksNothingAndSetsNothing()
    {
        var order = Order.Import(Valid(), OrderImportRules.Default, Now, Today).Value;

        AssertUnstamped(order);
        AssertUnstamped(order.Items.Single());
        AssertUnstamped(order.Payments.Single());
    }

    [Fact]
    public void EveryKindOfChildCarriesItsOwnStampByPosition()
    {
        var order = Order.Import(Full(), OrderImportRules.Default, Now, Today).Value;

        AssertStamp(order, OrderStamp);
        for (var position = 0; position < 2; position++)
        {
            AssertStamp(order.Items[position], Stamp(10 + position));
            AssertStamp(order.Discounts[position], Stamp(20 + position));
            AssertStamp(order.Payments[position], Stamp(30 + position));
            AssertStamp(order.Refunds[position], Stamp(40 + position));
            AssertStamp(order.Expenses[position], Stamp(50 + position));
        }
    }

    [Fact]
    public void ChildrenKeepTheirPositionAndTheirOwnFigures()
    {
        var order = Order.Import(Full(), OrderImportRules.Default, Now, Today).Value;

        order.Discounts.Select(static discount => discount.Position).ShouldBe([0, 1]);
        order.Refunds.Select(static refund => refund.Position).ShouldBe([0, 1]);
        order.Expenses.Select(static expense => expense.Position).ShouldBe([0, 1]);
        order.Refunds.Select(static refund => refund.Amount).ShouldBe([50.00m, 60.00m]);
        order.Expenses.Select(static expense => expense.Amount).ShouldBe([70.00m, 80.00m]);
    }

    [Fact]
    public void AnOrderNeverUpdatedKeepsNoUpdaterAndNoUpdateTime()
    {
        var snapshot = Full() with { Attribution = OrderStamp with { UpdatedById = null, UpdatedAtUtc = null } };

        var order = Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;

        order.CarriesImportStamp.ShouldBeTrue();
        order.UpdatedById.ShouldBeNull();
        order.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void AnOrderWithNoChildrenOfAKindNeedsNoStampsForThatKind()
    {
        var snapshot = Valid() with { Items = [], Payments = [], Attribution = OrderStamp };

        var result = Order.Import(snapshot, OrderImportRules.Default, Now, Today);

        result.IsSuccess.ShouldBeTrue();
        AssertStamp(result.Value, OrderStamp);
    }

    [Fact]
    public void AListWhoseLengthDiffersFromItsChildrenIsRefusedWhetherShorterOrLonger()
    {
        foreach (var (kind, field) in Kinds)
        {
            ShouldRefuseOn(Order.Import(Full(kind, Stamps(kind).Take(1).ToList()), OrderImportRules.Default, Now, Today), field, $"{kind} shorter");
            ShouldRefuseOn(Order.Import(Full(kind, [.. Stamps(kind), Stamp(99)]), OrderImportRules.Default, Now, Today), field, $"{kind} longer");
            ShouldRefuseOn(Order.Import(Full(kind, []), OrderImportRules.Default, Now, Today), field, $"{kind} empty");
        }
    }

    [Fact]
    public void AMismatchIsRefusedInPlainWords()
    {
        var result = Order.Import(Full("item", [Stamp(10)]), OrderImportRules.Default, Now, Today);

        result.Error.FieldErrors.ShouldNotBeNull()["itemAttributions"].ShouldBe(["Give one stamp for each item."]);
    }

    [Fact]
    public void ChildStampsWithNoOrderStampAreRefused()
    {
        foreach (var (kind, field) in Kinds)
        {
            var snapshot = Swap(Unstamped(), kind, Stamps(kind));

            var result = Order.Import(snapshot, OrderImportRules.Default, Now, Today);

            ShouldRefuseOn(result, field, kind);
            result.Error.FieldErrors.ShouldNotBeNull()[field].ShouldBe(["Give the order a stamp before stamping its parts."]);
        }
    }

    [Fact]
    public void ANoOrderStampSnapshotWithEmptyListsStaysUnstamped()
    {
        var order = Order.Import(Unstamped(), OrderImportRules.Default, Now, Today).Value;

        AssertUnstamped(order);
        order.Discounts.ShouldAllBe(static discount => !discount.CarriesImportStamp);
        order.Refunds.ShouldAllBe(static refund => !refund.CarriesImportStamp);
        order.Expenses.ShouldAllBe(static expense => !expense.CarriesImportStamp);
    }

    [Fact]
    public void AStampWithNoCreatorIsRefusedOnTheOrderAndOnEveryKindOfChild()
    {
        var noCreator = Stamp(60) with { CreatedById = Guid.Empty };

        ShouldRefuseOn(Order.Import(Full() with { Attribution = noCreator }, OrderImportRules.Default, Now, Today), "attribution.createdById", "order");
        foreach (var (kind, field) in Kinds)
        {
            var stamps = Stamps(kind);
            stamps[1] = noCreator;

            ShouldRefuseOn(Order.Import(Full(kind, stamps), OrderImportRules.Default, Now, Today), $"{field}[1].createdById", kind);
        }
    }

    [Fact]
    public void AnUpdaterWithNoUpdateTimeIsRefusedOnTheOrderAndOnEveryKindOfChild()
    {
        var noTime = Stamp(61) with { UpdatedById = Manager, UpdatedAtUtc = null };

        ShouldRefuseOn(Order.Import(Full() with { Attribution = noTime }, OrderImportRules.Default, Now, Today), "attribution.updatedAtUtc", "order");
        foreach (var (kind, field) in Kinds)
        {
            var stamps = Stamps(kind);
            stamps[0] = noTime;

            ShouldRefuseOn(Order.Import(Full(kind, stamps), OrderImportRules.Default, Now, Today), $"{field}[0].updatedAtUtc", kind);
        }
    }

    [Fact]
    public void AStampWithADefaultCreatedTimeIsRefusedOnTheOrderAndOnEveryKindOfChild()
    {
        var noTime = Stamp(62) with { CreatedAtUtc = default };

        AssertRefusedEverywhere(noTime, "createdAtUtc", ImportedAttribution.CreatedAtRequired);
    }

    [Fact]
    public void AnUpdateTimeWithNoUpdaterIsRefusedOnTheOrderAndOnEveryKindOfChild()
    {
        var noUpdater = Stamp(63) with { UpdatedById = null, UpdatedAtUtc = Stamp(63).CreatedAtUtc.AddDays(1) };

        AssertRefusedEverywhere(noUpdater, "updatedById", ImportedAttribution.UpdaterRequired);
    }

    [Fact]
    public void AnAllZeroUpdaterIsRefusedOnTheOrderAndOnEveryKindOfChild()
    {
        var zeroUpdater = Stamp(64) with { UpdatedById = Guid.Empty, UpdatedAtUtc = Stamp(64).CreatedAtUtc.AddDays(1) };

        AssertRefusedEverywhere(zeroUpdater, "updatedById", ImportedAttribution.UpdaterRequired);
    }

    [Fact]
    public void AnUpdateBeforeTheCreationIsRefusedOnTheOrderAndOnEveryKindOfChild()
    {
        var before = Stamp(65) with { UpdatedById = Maker, UpdatedAtUtc = Stamp(65).CreatedAtUtc.AddMilliseconds(-1) };

        AssertRefusedEverywhere(before, "updatedAtUtc", ImportedAttribution.UpdateBeforeCreation);
    }

    [Fact]
    public void AnUpdateAtTheSameInstantAsTheCreationIsAccepted()
    {
        var same = Stamp(66) with { UpdatedById = Maker, UpdatedAtUtc = Stamp(66).CreatedAtUtc };

        var order = Order.Import(Full() with { Attribution = same }, OrderImportRules.Default, Now, Today);

        order.IsSuccess.ShouldBeTrue();
        AssertStamp(order.Value, same);
    }

    [Fact]
    public void TheCreatedTimeIsCheckedBeforeTheUpdateTime()
    {
        var both = Stamp(67) with { CreatedAtUtc = default, UpdatedById = Maker, UpdatedAtUtc = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero) };

        ShouldRefuseOn(Order.Import(Full() with { Attribution = both }, OrderImportRules.Default, Now, Today), "attribution.createdAtUtc", "order");
    }

    [Fact]
    public void TheRefusalsUseTheOwnerApprovedWords()
    {
        ImportedAttribution.CreatedAtRequired.ShouldBe("An imported record needs the time it was created.");
        ImportedAttribution.UpdaterRequired.ShouldBe("An imported update needs the person who made it.");
        ImportedAttribution.UpdateBeforeCreation.ShouldBe("An imported update can't be earlier than the record's creation.");
        ImportedAttribution.PersonNotFound.ShouldBe("This person has no CSPS account.");
        ImportedAttribution.CreatedAtField.ShouldBe("createdAtUtc");
        ImportedAttribution.UpdatedByField.ShouldBe("updatedById");
    }

    private static void AssertRefusedEverywhere(ImportedAttribution broken, string field, string message)
    {
        var order = Order.Import(Full() with { Attribution = broken }, OrderImportRules.Default, Now, Today);
        ShouldRefuseOn(order, $"attribution.{field}", "order");
        order.Error.FieldErrors![$"attribution.{field}"].ShouldBe([message]);
        foreach (var (kind, list) in Kinds)
        {
            var stamps = Stamps(kind);
            stamps[1] = broken;

            var result = Order.Import(Full(kind, stamps), OrderImportRules.Default, Now, Today);

            ShouldRefuseOn(result, $"{list}[1].{field}", kind);
            result.Error.FieldErrors![$"{list}[1].{field}"].ShouldBe([message]);
        }
    }

    [Fact]
    public void ANullStampListIsAProgrammingError()
    {
        Should.Throw<ArgumentNullException>(() => Order.Import(Valid() with { ItemAttributions = null! }, OrderImportRules.Default, Now, Today));
        Should.Throw<ArgumentNullException>(() => Order.Import(Valid() with { DiscountAttributions = null! }, OrderImportRules.Default, Now, Today));
        Should.Throw<ArgumentNullException>(() => Order.Import(Valid() with { PaymentAttributions = null! }, OrderImportRules.Default, Now, Today));
        Should.Throw<ArgumentNullException>(() => Order.Import(Valid() with { RefundAttributions = null! }, OrderImportRules.Default, Now, Today));
        Should.Throw<ArgumentNullException>(() => Order.Import(Valid() with { ExpenseAttributions = null! }, OrderImportRules.Default, Now, Today));
    }

    private static void ShouldRefuseOn(Result<Order> result, string path, string context)
    {
        result.IsFailure.ShouldBeTrue(context);
        result.Error.Kind.ShouldBe(ErrorKind.Validation, context);
        result.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe([path], context);
    }

    private static ImportedAttribution Stamp(int number) =>
        new(
            number % 2 == 0 ? Admin : Manager,
            new DateTimeOffset(2025, 3, 4, 2, 30, 0, number, TimeSpan.Zero),
            number % 2 == 0 ? Maker : null,
            number % 2 == 0 ? new DateTimeOffset(2025, 3, 5, 8, 0, 0, number, TimeSpan.Zero) : null);

    private static List<ImportedAttribution> Stamps(string kind) => kind switch
    {
        "item" => [Stamp(10), Stamp(11)],
        "discount" => [Stamp(20), Stamp(21)],
        "payment" => [Stamp(30), Stamp(31)],
        "refund" => [Stamp(40), Stamp(41)],
        _ => [Stamp(50), Stamp(51)],
    };

    // Two of every kind of child, each with its own stamp. One list can be swapped for another to break the match.
    private static OrderImportSnapshot Full(string? kind = null, List<ImportedAttribution>? swapped = null)
    {
        var snapshot = new OrderImportSnapshot("ORD-2026-0148", Details(), OrderStatus.InProduction, [Item(), Item()])
        {
            Discounts = [new NewOrderDiscount(DiscountKind.Fixed, 100.00m, "Team deal"), new NewOrderDiscount(DiscountKind.Percentage, 5.00m, "Club")],
            Payments = [Payment(), Payment()],
            Refunds = [new NewOrderRefund(Today.AddDays(-1), 50.00m, "Order changed", Admin), new NewOrderRefund(Today.AddDays(-1), 60.00m, "Order changed", Admin)],
            Expenses = [new NewOrderExpense(Today.AddDays(-2), 70.00m, Fabric, null, Admin), new NewOrderExpense(Today.AddDays(-2), 80.00m, Fabric, null, Admin)],
            Attribution = OrderStamp,
            ItemAttributions = Stamps("item"),
            DiscountAttributions = Stamps("discount"),
            PaymentAttributions = Stamps("payment"),
            RefundAttributions = Stamps("refund"),
            ExpenseAttributions = Stamps("expense"),
        };
        return kind is null ? snapshot : Swap(snapshot, kind, swapped!);
    }

    private static OrderImportSnapshot Swap(OrderImportSnapshot snapshot, string kind, List<ImportedAttribution> stamps) => kind switch
    {
        "item" => snapshot with { ItemAttributions = stamps },
        "discount" => snapshot with { DiscountAttributions = stamps },
        "payment" => snapshot with { PaymentAttributions = stamps },
        "refund" => snapshot with { RefundAttributions = stamps },
        _ => snapshot with { ExpenseAttributions = stamps },
    };

    private static OrderImportSnapshot Unstamped() =>
        Full() with { Attribution = null, ItemAttributions = [], DiscountAttributions = [], PaymentAttributions = [], RefundAttributions = [], ExpenseAttributions = [] };

    private static readonly (string Kind, string Field)[] Kinds =
    [
        ("item", "itemAttributions"),
        ("discount", "discountAttributions"),
        ("payment", "paymentAttributions"),
        ("refund", "refundAttributions"),
        ("expense", "expenseAttributions"),
    ];

    private static void AssertStamp<T>(T record, ImportedAttribution expected)
        where T : IAttributedRecord, IImportStamped
    {
        record.CarriesImportStamp.ShouldBeTrue();
        record.CreatedById.ShouldBe(expected.CreatedById);
        record.CreatedAtUtc.ShouldBe(expected.CreatedAtUtc);
        record.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        record.UpdatedById.ShouldBe(expected.UpdatedById);
        record.UpdatedAtUtc.ShouldBe(expected.UpdatedAtUtc);
        record.UpdatedAtUtc?.Offset.ShouldBe(TimeSpan.Zero);
    }

    private static void AssertUnstamped<T>(T record)
        where T : IAttributedRecord, IImportStamped
    {
        record.CarriesImportStamp.ShouldBeFalse();
        record.CreatedById.ShouldBeNull();
        record.CreatedAtUtc.ShouldBe(default);
        record.UpdatedById.ShouldBeNull();
        record.UpdatedAtUtc.ShouldBeNull();
    }

    private static OrderDetails Details() =>
        new("Juan Dela Cruz", "Brgy. San Roque Ballers", "0917 123 4567", "juan.dc@example.com", "Brgy. San Roque", Today.AddDays(-10), Today.AddDays(4), "Rush");

    private static NewOrderItem Item() => new(JerseyType, "Jersey top", "S-XL", 15, 650.00m);

    private static NewOrderPayment Payment() => new(Today.AddDays(-3), 2500.00m, Cash, null, null, Admin);

    private static OrderImportSnapshot Valid() =>
        new("ORD-2026-0148", Details(), OrderStatus.InProduction, [Item()]) { Payments = [Payment()] };
}
