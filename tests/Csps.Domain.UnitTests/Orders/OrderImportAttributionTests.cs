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
        var snapshot = Valid() with { Items = [Item(), Item()], Attribution = OrderStamp, ItemAttributions = [first, second], PaymentAttributions = [] };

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
