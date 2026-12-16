using Csps.Application.Common;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Application.Users;
using Csps.Domain.Auditing;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Auditing;
using Csps.Infrastructure.Expenses;
using Csps.Infrastructure.Identity;
using Csps.Infrastructure.Images;
using Csps.Infrastructure.IntegrationTests.Auditing;
using Csps.Infrastructure.Orders;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.Infrastructure.IntegrationTests.Identity;

/// <summary>
/// P5 (15 D-50), 15 D-35, 16 D-30: the hidden Legacy holder reads "Legacy import" as a recorder, last changer, status changer
/// or audit actor, and keeps "Legacy / unassigned" on money fields.
/// </summary>
public sealed class LegacyImportLabelTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private const string LegacyOrderNumber = "ORD-2025-L0007";
    private static readonly Guid StaffId = new("5b0e0b6e-3f5c-4a53-9c1e-0d7d3c1f2a10");
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 10, 28);
    private static readonly Guid JerseyId = OrderListSeed.ProductTypes.Single(row => row.Name == "Basketball Jersey").Id;
    private static readonly Guid MethodId = OrderListSeed.PaymentMethods[0].Id;

    [Fact]
    public void TheHolderReadsLegacyImportEvenWhenItsJoinedNamesArePresent()
    {
        var actor = ActorRefs.Named(LegacyHolder.Id, LegacyHolder.FirstName, LegacyHolder.LastName, false);

        actor.ShouldBe(new ActorRef(LegacyHolder.Id, "Legacy import", false));
    }

    [Fact]
    public void AStaffMemberKeepsTheirOwnNameAndFormerFlag()
    {
        ActorRefs.Named(StaffId, "Mina", "Mercado", false).ShouldBe(new ActorRef(StaffId, "Mina Mercado", false));
        ActorRefs.Named(StaffId, "Mina", "Mercado", true).ShouldBe(new ActorRef(StaffId, "Mina Mercado", true));
    }

    [Fact]
    public void NoIdOrNoUserRowGivesNothing()
    {
        ActorRefs.Named(null, "Mina", "Mercado", false).ShouldBeNull();
        ActorRefs.Named(StaffId, null, null, false).ShouldBeNull();
        ActorRefs.Named(LegacyHolder.Id, null, null, false).ShouldBeNull();
    }

    [Fact]
    public async Task AnOrderRecordedAndChangedByTheHolderShowsLegacyImportButItsMoneyFieldsKeepTheHoldersOwnName()
    {
        var id = await SeedOrderAsync(LegacyHolder.Id);

        var detail = (await ReadOrderAsync(id)).ShouldNotBeNull();

        detail.RecordedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        detail.LastChangedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        var item = detail.Items.ShouldHaveSingleItem();
        item.RecordedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        item.LastChangedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        var payment = detail.Payments.ShouldHaveSingleItem();
        payment.RecordedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        payment.LastChangedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        payment.ReceivedBy.Name.ShouldBe("Legacy / unassigned");
        detail.StatusHistory.ShouldHaveSingleItem().ChangedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
    }

    [Fact]
    public async Task AnOrderRecordedByAStaffMemberStillShowsTheirName()
    {
        var id = await SeedOrderAsync(null);

        var detail = (await ReadOrderAsync(id)).ShouldNotBeNull();

        detail.RecordedBy.ShouldNotBeNull().Name.ShouldBe("Mina Mercado");
        detail.Items.ShouldHaveSingleItem().RecordedBy.ShouldNotBeNull().Name.ShouldBe("Mina Mercado");
        detail.StatusHistory.ShouldHaveSingleItem().ChangedBy.ShouldNotBeNull().Name.ShouldBe("Mina Mercado");
        detail.Payments.ShouldHaveSingleItem().ReceivedBy.Name.ShouldBe("Mina Mercado");
    }

    [Fact]
    public async Task ACompanyExpenseRecordedByTheHolderShowsLegacyImportAndItsPayerKeepsTheHoldersOwnName()
    {
        await database.ResetAsync();
        var expenseId = await SeedExpenseAsync();
        await using var context = database.CreateContext();
        var reader = new CompanyExpenseReader(context);

        var detail = (await reader.GetDetailAsync(expenseId, TestContext.Current.CancellationToken)).ShouldNotBeNull();

        detail.RecordedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        detail.LastChangedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        detail.PaidBy.Name.ShouldBe("Legacy / unassigned");
        var page = await reader.ListAsync(
            new CompanyExpenseListQuery(Today.AddDays(-1), Today.AddDays(1), null, null, 1, 10), TestContext.Current.CancellationToken);
        var row = page.Items.ShouldHaveSingleItem();
        row.RecordedBy.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        row.PaidBy.Name.ShouldBe("Legacy / unassigned");
    }

    [Fact]
    public async Task AnAuditEntryByTheHolderListsItsActorAsLegacyImportAndKeepsALegacyOrderNumber()
    {
        await database.ResetAsync();
        var request = new FixedRequestContext { UserId = LegacyHolder.Id };
        var time = new FakeTimeProvider(Now);
        await AuditLogSql.AppendAsync(
            database,
            time,
            request,
            AuditActions.OrderDeleted,
            "Order",
            Guid.NewGuid().ToString("D"),
            $"number={LegacyOrderNumber};status=cancelled;subtotal=100.00;discount=0.00;total=100.00;paid=0.00;refunded=0.00;balance=100.00;expenses=0.00;receivers=;payers=;refunders=");
        await using var context = database.CreateContext();

        var page = await new AuditLogReader(context).ListAsync(
            new AuditLogQuery(Now.AddDays(-1), Now.AddDays(1), new AuditActorFilter(LegacyHolder.Id), null, null, 1, 100),
            TestContext.Current.CancellationToken);

        var entry = page.Items.Single(item => item.Reference == request.CorrelationId);
        entry.Actor.ShouldNotBeNull().Name.ShouldBe("Legacy import");
        entry.OrderNumber.ShouldBe(LegacyOrderNumber);
        entry.OrderSnapshot.ShouldNotBeNull().Number.ShouldBe(LegacyOrderNumber);
    }

    private async Task<OrderDetailResponse?> ReadOrderAsync(Guid id)
    {
        await using var context = database.CreateContext();
        return await new OrderReader(context, new FixedBusinessCalendar(Now), new TestingImageDelivery()).GetDetailAsync(id, TestContext.Current.CancellationToken);
    }

    // The order, its item, its payment and its first status change belong to the holder, or to a staff member when holder is null.
    private async Task<Guid> SeedOrderAsync(Guid? holder)
    {
        await database.ResetAsync();
        await using var context = database.CreateContext();
        var staff = new ApplicationUser
        {
            Id = StaffId,
            UserName = "mina.legacy.label@example.com",
            NormalizedUserName = "MINA.LEGACY.LABEL@EXAMPLE.COM",
            Email = "mina.legacy.label@example.com",
            NormalizedEmail = "MINA.LEGACY.LABEL@EXAMPLE.COM",
            FirstName = "Mina",
            LastName = "Mercado",
            SecurityStamp = Guid.NewGuid().ToString("N"),
            CreatedAtUtc = Now,
        };
        context.Users.Add(staff);
        var person = holder ?? StaffId;
        var order = Order.Create(
            new NewOrder(new OrderDetails("Juan Dela Cruz", "Ballers", "0917 123 4567", null, null, Today, Today.AddDays(14), null), OrderStatus.Pending, [new NewOrderItem(JerseyId, "Jersey top", null, 2, 650.00m)]),
            person,
            Now).Value;
        order.AssignNumber(holder is null ? "ORD-2026-0001" : LegacyOrderNumber);
        order.AddPayment(new NewOrderPayment(Today, 500m, MethodId, null, null, person), Today, Now).IsSuccess.ShouldBeTrue();
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await context.Orders.Where(row => row.Id == order.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.CreatedById, (Guid?)person).SetProperty(row => row.UpdatedById, (Guid?)person), TestContext.Current.CancellationToken);
        await context.Set<OrderItem>().Where(row => row.OrderId == order.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.CreatedById, (Guid?)person).SetProperty(row => row.UpdatedById, (Guid?)person), TestContext.Current.CancellationToken);
        await context.Set<OrderPayment>().Where(row => row.OrderId == order.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.CreatedById, (Guid?)person).SetProperty(row => row.UpdatedById, (Guid?)person), TestContext.Current.CancellationToken);
        return order.Id;
    }

    private async Task<Guid> SeedExpenseAsync()
    {
        await using var context = database.CreateContext();
        var categoryId = ExpenseCategorySeed.Rows.Single(row => row.Name == "Supplies").Id;
        var expense = CompanyExpense.Create(Today, categoryId, "Thread", 250m, LegacyHolder.Id, null, Today, Now).Value;
        context.CompanyExpenses.Add(expense);
        var entry = context.Entry(expense);
        entry.Property(row => row.CreatedById).CurrentValue = LegacyHolder.Id;
        entry.Property(row => row.UpdatedById).CurrentValue = LegacyHolder.Id;
        entry.Property(row => row.UpdatedAtUtc).CurrentValue = Now;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return expense.Id;
    }
}
