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

    private static Domain.Orders.Order ImportIt(OrderImportSnapshot snapshot) =>
        Domain.Orders.Order.Import(snapshot, OrderImportRules.Default, Now, Today).Value;
}
