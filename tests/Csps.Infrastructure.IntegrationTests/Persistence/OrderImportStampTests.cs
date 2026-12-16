using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.Money;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.Infrastructure.IntegrationTests.Persistence;

/// <summary>
/// SEC-08, MIG-10, 16 D-40, D-48 (WR2-03): an imported order graph goes through the real stamp interceptor. With the import scope off
/// the whole graph is refused and nothing is written. With it on, the order and each of the five part kinds keep their legacy
/// stamps, and a part added by staff code in the same save is stamped from the actor and the clock.
/// </summary>
public sealed class OrderImportStampTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 16);
    private static readonly Guid ProductTypeId = OrderListSeed.ProductTypes[0].Id;
    private static readonly Guid CashId = OrderListSeed.PaymentMethods.Single(row => row.Name == "Cash").Id;
    private static readonly Guid ExpenseCategoryId = OrderListSeed.OrderExpenseCategories[0].Id;

    private static readonly Type[] MarkedTypes =
    [
        typeof(Order), typeof(OrderItem), typeof(OrderDiscount), typeof(OrderPayment), typeof(OrderRefund), typeof(OrderExpense),
        typeof(CompanyExpense), typeof(MoneyTransfer),
    ];

    [Fact]
    public async Task WithTheScopeOffTheWholeGraphIsRefusedAndNothingIsWritten()
    {
        var order = NewStampedOrder();
        await using var context = CreateContext(new NoImportStampScope());
        context.Orders.Add(order);

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));

        thrown.Message.ShouldBe("An imported record was saved outside an import.");
        await AssertNothingWrittenAsync(order.Id);
    }

    [Fact]
    public async Task WithTheScopeOnTheOrderAndEveryKindOfPartKeepTheirLegacyStamps()
    {
        var order = NewStampedOrder();
        await using (var context = CreateContext(new ActiveScope()))
        {
            context.Orders.Add(order);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reading = database.CreateContext();
        var cancellation = TestContext.Current.CancellationToken;
        AssertStamp(await reading.Orders.AsNoTracking().SingleAsync(row => row.Id == order.Id, cancellation), OrderStamp);
        AssertStamp(await reading.Set<OrderItem>().AsNoTracking().SingleAsync(row => row.OrderId == order.Id, cancellation), ItemStamp);
        AssertStamp(await reading.Set<OrderDiscount>().AsNoTracking().SingleAsync(row => row.OrderId == order.Id, cancellation), DiscountStamp);
        AssertStamp(await reading.Set<OrderPayment>().AsNoTracking().SingleAsync(row => row.OrderId == order.Id, cancellation), PaymentStamp);
        AssertStamp(await reading.Set<OrderRefund>().AsNoTracking().SingleAsync(row => row.OrderId == order.Id, cancellation), RefundStamp);
        AssertStamp(await reading.Set<OrderExpense>().AsNoTracking().SingleAsync(row => row.OrderId == order.Id, cancellation), ExpenseStamp);
    }

    [Fact]
    public async Task AnItemAddedByStaffCodeInTheSameSaveStillMeansRefusedWithTheScopeOff()
    {
        var order = NewStampedOrder();
        order.AddItem(new NewOrderItem(ProductTypeId, "Late addition", null, 1, 100.00m), Now).IsSuccess.ShouldBeTrue();
        await using var context = CreateContext(new NoImportStampScope());
        context.Orders.Add(order);

        await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));

        await AssertNothingWrittenAsync(order.Id);
    }

    [Fact]
    public async Task AnItemAddedByStaffCodeInTheSameSaveGetsTheActorAndTheClockWhileEveryImportedStampIsKept()
    {
        var actor = await OrderSeeding.AddStaffAsync(database, "Mina", Now);
        var order = NewStampedOrder();
        var added = order.AddItem(new NewOrderItem(ProductTypeId, "Late addition", null, 1, 100.00m), Now);
        added.IsSuccess.ShouldBeTrue();
        await using (var context = CreateContext(new ActiveScope(), actor))
        {
            context.Orders.Add(order);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reading = database.CreateContext();
        var items = await reading.Set<OrderItem>().AsNoTracking().Where(row => row.OrderId == order.Id).ToListAsync(TestContext.Current.CancellationToken);
        items.Count.ShouldBe(2);
        AssertStamp(items.Single(row => row.Id != added.Value.Id), ItemStamp);
        var staffItem = items.Single(row => row.Id == added.Value.Id);
        staffItem.CreatedById.ShouldBe(actor);
        staffItem.CreatedAtUtc.ShouldBe(Now);
        staffItem.UpdatedById.ShouldBeNull();
        AssertStamp(await reading.Orders.AsNoTracking().SingleAsync(row => row.Id == order.Id, TestContext.Current.CancellationToken), OrderStamp);
    }

    [Fact]
    public async Task NoMarkedTypeMapsAnImportMarkerColumn()
    {
        await using var context = database.CreateContext();

        foreach (var type in MarkedTypes)
        {
            var entity = context.Model.FindEntityType(type).ShouldNotBeNull(type.Name);
            entity.FindProperty(nameof(IImportStamped.CarriesImportStamp)).ShouldBeNull(type.Name);
            entity.GetProperties().Select(static property => property.Name).ShouldNotContain("_carriesImportStamp", type.Name);
        }
    }

    private static ImportedAttribution OrderStamp { get; } = Stamp(1);

    private static ImportedAttribution ItemStamp { get; } = Stamp(2);

    private static ImportedAttribution DiscountStamp { get; } = Stamp(3);

    private static ImportedAttribution PaymentStamp { get; } = Stamp(4);

    private static ImportedAttribution RefundStamp { get; } = Stamp(5);

    private static ImportedAttribution ExpenseStamp { get; } = Stamp(6);

    // Each record gets its own created and update instants, down to the millisecond, so a mix-up between records shows.
    private static ImportedAttribution Stamp(int number) =>
        new(
            LegacyHolder.Id,
            new DateTimeOffset(2019, 3, number, 9, 26, 53, number, TimeSpan.Zero),
            LegacyHolder.Id,
            new DateTimeOffset(2019, 5, number, 16, 4, 11, 100 + number, TimeSpan.Zero));

    private static Order NewStampedOrder()
    {
        var snapshot = new OrderImportSnapshot(
            $"LEG-{Guid.NewGuid():N}"[..16],
            new OrderDetails("Juan Dela Cruz", null, "0917 123 4567", null, null, new DateOnly(2019, 3, 1), new DateOnly(2019, 4, 1), null),
            OrderStatus.Pending,
            [new NewOrderItem(ProductTypeId, "Jersey top", null, 2, 650.00m)])
        {
            Discounts = [new NewOrderDiscount(DiscountKind.Fixed, 100.00m, "Team deal")],
            Payments = [new NewOrderPayment(new DateOnly(2019, 3, 2), 500.00m, CashId, null, null, LegacyHolder.Id)],
            Refunds = [new NewOrderRefund(new DateOnly(2019, 3, 3), 50.00m, "Order changed", LegacyHolder.Id)],
            Expenses = [new NewOrderExpense(new DateOnly(2019, 3, 4), 70.00m, ExpenseCategoryId, null, LegacyHolder.Id)],
            Attribution = OrderStamp,
            ItemAttributions = [ItemStamp],
            DiscountAttributions = [DiscountStamp],
            PaymentAttributions = [PaymentStamp],
            RefundAttributions = [RefundStamp],
            ExpenseAttributions = [ExpenseStamp],
        };
        var built = Order.Import(snapshot, OrderImportRules.Default, Now, Today);
        built.IsSuccess.ShouldBeTrue();
        return built.Value;
    }

    private CspsDbContext CreateContext(IImportStampScope scope, Guid? actor = null) =>
        database.CreateContext(new RecordStampInterceptor(actor is { } id ? new FixedActor(id) : new NoCurrentActor(), new FakeTimeProvider(Now), scope));

    private async Task AssertNothingWrittenAsync(Guid orderId)
    {
        var token = TestContext.Current.CancellationToken;
        await using var reading = database.CreateContext();
        (await reading.Orders.AnyAsync(row => row.Id == orderId, token)).ShouldBeFalse();
        (await reading.Set<OrderItem>().AnyAsync(row => row.OrderId == orderId, token)).ShouldBeFalse();
        (await reading.Set<OrderDiscount>().AnyAsync(row => row.OrderId == orderId, token)).ShouldBeFalse();
        (await reading.Set<OrderPayment>().AnyAsync(row => row.OrderId == orderId, token)).ShouldBeFalse();
        (await reading.Set<OrderRefund>().AnyAsync(row => row.OrderId == orderId, token)).ShouldBeFalse();
        (await reading.Set<OrderExpense>().AnyAsync(row => row.OrderId == orderId, token)).ShouldBeFalse();
    }

    private static void AssertStamp<T>(T row, ImportedAttribution expected)
        where T : IAttributedRecord
    {
        row.CreatedById.ShouldBe(expected.CreatedById);
        row.CreatedAtUtc.ShouldBe(expected.CreatedAtUtc);
        row.UpdatedById.ShouldBe(expected.UpdatedById);
        row.UpdatedAtUtc.ShouldBe(expected.UpdatedAtUtc);
    }

    private sealed class ActiveScope : IImportStampScope
    {
        public bool IsActive => true;
    }

    private sealed class FixedActor(Guid id) : ICurrentActor
    {
        public Guid? UserId => id;
    }
}
