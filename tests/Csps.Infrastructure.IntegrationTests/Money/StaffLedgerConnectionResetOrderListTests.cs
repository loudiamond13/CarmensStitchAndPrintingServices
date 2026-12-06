using Csps.Application.Ports;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Images;
using Csps.Infrastructure.Money;
using Csps.Infrastructure.Orders;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Csps.Infrastructure.IntegrationTests.Money;

/// <summary>
/// The harm behind a connection left at serializable (14 D-151): the order list that borrows it next waits on a writer instead of
/// reading the last committed rows, and in a busy burst it deadlocks. A short command timeout turns the wait into a failure.
/// </summary>
public sealed class StaffLedgerConnectionResetOrderListTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 10, 28);

    [Fact]
    public async Task TheOrderListAfterALedgerReadOnTheSamePoolDoesNotWaitForAnUncommittedInsert()
    {
        var person = await OrderSeeding.AddStaffAsync(database, "Ana", Now);
        using var ledgerPool = new PoolOfItsOwn(database);
        using var cleanPool = new PoolOfItsOwn(database);
        await WarmUpAsync(person, cleanPool);

        // The ledger read goes first: at serializable it would itself wait on the insert that comes next.
        await using (var ledger = ledgerPool.CreateContext())
        {
            await new StaffMoneyReader(ledger).GetLedgerPageAsync(person, 1, 10, false, TestContext.Current.CancellationToken);
        }

        await using var writer = database.CreateContext();
        await using var insert = await InsertWithoutCommitAsync(writer, person, "ORD-2026-0001");

        // The ledger pool goes first: another fixture closing its database clears every pool in the process, and the sooner the list
        // borrows the ledger's idle connection the smaller the chance that it is gone.
        var afterTheLedger = await Record.ExceptionAsync(() => ListAsync(ledgerPool));
        var control = await Record.ExceptionAsync(() => ListAsync(cleanPool));

        control.ShouldBeNull("setup: a pool the ledger never used must list orders while an insert is uncommitted");
        afterTheLedger.ShouldBeNull("the order list on the connection the ledger read used waited on the uncommitted insert, so that connection is still serializable");
    }

    // Runs the insert and the list once beforehand (the insert is rolled back), so the first run of their code does not stretch
    // the time the ledger's connection sits idle in the pool.
    private async Task WarmUpAsync(Guid person, PoolOfItsOwn pool)
    {
        await using var writer = database.CreateContext();
        await using var insert = await InsertWithoutCommitAsync(writer, person, "ORD-2026-0099");
        await ListAsync(pool);
        await insert.RollbackAsync(TestContext.Current.CancellationToken);
    }

    // Writes one order inside a transaction that stays open, so its rows are locked and not yet visible to other readers.
    private static async Task<IDbContextTransaction> InsertWithoutCommitAsync(CspsDbContext writer, Guid callerId, string number)
    {
        var insert = await writer.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        writer.Orders.Add(NewOrder(callerId, number));
        await writer.SaveChangesAsync(TestContext.Current.CancellationToken);
        return insert;
    }

    // Lists the committed orders on a pool with a three second command timeout. The uncommitted insert is not visible at read committed.
    private static async Task ListAsync(PoolOfItsOwn pool)
    {
        await using var context = pool.CreateContext();
        context.Database.SetCommandTimeout(3);
        var query = new OrderListQuery(null, OrderListScope.All, null, null, null, null, false, OrderListSort.Due, 1, 20);

        var page = await new OrderReader(context, new FixedBusinessCalendar(Now), new TestingImageDelivery()).ListAsync(query, Now, TestContext.Current.CancellationToken);

        page.Total.ShouldBe(0);
    }

    private static Order NewOrder(Guid callerId, string number)
    {
        var order = Order.Create(
            new NewOrder(
                new OrderDetails("Juan Dela Cruz", null, "0917 123 4567", null, null, Today, Today.AddDays(14), null),
                OrderStatus.Pending,
                [new NewOrderItem(OrderListSeed.ProductTypes[0].Id, "Jersey top", null, 1, 1000.00m)]),
            callerId,
            Now).Value;
        order.AssignNumber(number);
        return order;
    }
}
