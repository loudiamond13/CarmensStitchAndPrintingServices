using System.Security.Cryptography;
using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Expenses;
using Csps.Infrastructure.Orders;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.Infrastructure.IntegrationTests.Persistence;

/// <summary>
/// MIG-04, MIG-10, 16 D-45 (P2-05): an import saves each record once. A marked record saved a second time is a staff edit, so the
/// interceptor would replace its legacy updater with the actor and the clock. With the real handlers and an active scope, every marked
/// record the save seam sees is Added, is seen in one save only, and is never Modified.
/// </summary>
public sealed class ImportSavesOnceTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LegacyCreated = new(2019, 3, 14, 9, 26, 53, 589, TimeSpan.Zero);
    private static readonly DateTimeOffset LegacyUpdated = new(2019, 5, 2, 16, 4, 11, 120, TimeSpan.Zero);
    private static int _lastNumber;
    private static readonly ImportedAttribution Stamp = new(LegacyHolder.Id, LegacyCreated, LegacyHolder.Id, LegacyUpdated);

    [Fact]
    public async Task TwoOrderImportsSaveEveryMarkedRecordOnceAsAdded()
    {
        var recorder = new SaveRecorder();
        await using var provider = Compose(recorder);

        (await ImportOrderAsync(provider, Number())).IsSuccess.ShouldBeTrue();
        (await ImportOrderAsync(provider, Number())).IsSuccess.ShouldBeTrue();

        AssertSavedOnce(recorder);
        recorder.Seen.Count(static seen => seen.Entity is Order).ShouldBe(2);
        foreach (var kind in new[] { typeof(OrderItem), typeof(OrderDiscount), typeof(OrderPayment), typeof(OrderRefund), typeof(OrderExpense) })
        {
            recorder.Seen.Count(seen => seen.Entity.GetType() == kind).ShouldBe(2, kind.Name);
        }
    }

    [Fact]
    public async Task AnExpenseBatchAndItsRerunSaveEveryMarkedRecordOnceAsAdded()
    {
        var recorder = new SaveRecorder();
        await using var provider = Compose(recorder);
        var first = RandomNumberGenerator.GetInt32(1, 1_000_000);
        var batch = new[] { Row(first), Row(first + 1), Row(first + 2) };

        var run = await ImportExpensesAsync(provider, batch);
        var again = await ImportExpensesAsync(provider, batch);

        run.Value.ShouldBe(new CompanyExpenseImportResult(3, 0));
        again.Value.ShouldBe(new CompanyExpenseImportResult(0, 3));
        AssertSavedOnce(recorder);
        recorder.Seen.Count(static seen => seen.Entity is CompanyExpense).ShouldBe(3);
        recorder.Seen.Select(static seen => ((CompanyExpense)seen.Entity).LegacyId).Order().ShouldBe([first, first + 1, first + 2]);
    }

    [Fact]
    public async Task TheStoredRowsKeepTheirLegacyUpdaterBecauseNothingSavedThemTwice()
    {
        var recorder = new SaveRecorder();
        await using var provider = Compose(recorder);
        var legacyId = RandomNumberGenerator.GetInt32(1_000_000, 2_000_000);

        await ImportExpensesAsync(provider, [Row(legacyId)]);
        await ImportExpensesAsync(provider, [Row(legacyId)]);

        await using var reading = database.CreateContext();
        var saved = await reading.CompanyExpenses.AsNoTracking().SingleAsync(row => row.LegacyId == legacyId, TestContext.Current.CancellationToken);
        saved.UpdatedById.ShouldBe(LegacyHolder.Id);
        saved.UpdatedAtUtc.ShouldBe(LegacyUpdated);
    }

    private static void AssertSavedOnce(SaveRecorder recorder)
    {
        recorder.Seen.ShouldNotBeEmpty();
        recorder.Seen.ShouldAllBe(static seen => seen.State == EntityState.Added);
        recorder.Seen.GroupBy(static seen => seen.Entity, ReferenceEqualityComparer.Instance).ShouldAllBe(static group => group.Count() == 1);
    }

    private static string Number() => $"ORD-2019-{Interlocked.Increment(ref _lastNumber):0000}";

    private static CompanyExpenseImport Row(int legacyId) => new(
        legacyId, new DateOnly(2019, 3, 14), ExpenseCategorySeed.OthersId, $"Imported expense {legacyId}", 250.50m, LegacyHolder.Id, null, Stamp);

    private ServiceProvider Compose(SaveRecorder recorder)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IImportStampScope, ActiveScope>();
        services.AddCspsPersistence(database.ConnectionString);
        services.AddCspsOrders();
        services.AddCspsExpenses();
        services.ConfigureDbContext<CspsDbContext>(options => options.AddInterceptors(recorder));
        services.AddSingleton<IBusinessCalendar>(new FixedBusinessCalendar(Now));
        services.AddScoped<IUnitOfWork, CspsUnitOfWork>();
        services.AddScoped<ImportOrderHandler>();
        services.AddScoped<ImportCompanyExpensesHandler>();
        return services.BuildServiceProvider();
    }

    // A fresh scope per run, like the tool, which opens one per order and per batch.
    private static async Task<Result<Guid>> ImportOrderAsync(ServiceProvider provider, string number)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(true))
        {
            var snapshot = new OrderImportSnapshot(
                number,
                new OrderDetails("Juan Dela Cruz", null, "0917 123 4567", null, null, new DateOnly(2019, 3, 1), new DateOnly(2019, 4, 1), null),
                OrderStatus.Pending,
                [new NewOrderItem(OrderListSeed.ProductTypes[0].Id, "Jersey top", null, 2, 650.00m)])
            {
                Discounts = [new NewOrderDiscount(DiscountKind.Fixed, 100.00m, "Team deal")],
                Payments = [new NewOrderPayment(new DateOnly(2019, 3, 2), 500.00m, OrderListSeed.PaymentMethods.Single(row => row.Name == "Cash").Id, null, null, LegacyHolder.Id)],
                Refunds = [new NewOrderRefund(new DateOnly(2019, 3, 3), 50.00m, "Order changed", LegacyHolder.Id)],
                Expenses = [new NewOrderExpense(new DateOnly(2019, 3, 4), 70.00m, OrderListSeed.OrderExpenseCategories[0].Id, null, LegacyHolder.Id)],
                Attribution = Stamp,
                ItemAttributions = [Stamp],
                DiscountAttributions = [Stamp],
                PaymentAttributions = [Stamp],
                RefundAttributions = [Stamp],
                ExpenseAttributions = [Stamp],
            };
            var handler = scope.ServiceProvider.GetRequiredService<ImportOrderHandler>();
            return await handler.HandleAsync(snapshot, OrderImportRules.Default, TestContext.Current.CancellationToken);
        }
    }

    private static async Task<Result<CompanyExpenseImportResult>> ImportExpensesAsync(ServiceProvider provider, CompanyExpenseImport[] batch)
    {
        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(true))
        {
            var handler = scope.ServiceProvider.GetRequiredService<ImportCompanyExpensesHandler>();
            return await handler.HandleAsync(batch, TestContext.Current.CancellationToken);
        }
    }

    private sealed class ActiveScope : IImportStampScope
    {
        public bool IsActive => true;
    }

    // Records each marked entity as the save seam sees it, before the stamp interceptor runs.
    private sealed class SaveRecorder : SaveChangesInterceptor
    {
        public List<(object Entity, EntityState State)> Seen { get; } = [];

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Record(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Record(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void Record(DbContext? context)
        {
            if (context is null)
            {
                return;
            }

            foreach (var entry in context.ChangeTracker.Entries<IImportStamped>())
            {
                if (entry.Entity.CarriesImportStamp)
                {
                    Seen.Add((entry.Entity, entry.State));
                }
            }
        }
    }
}
