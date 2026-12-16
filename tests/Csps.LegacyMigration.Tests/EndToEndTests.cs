using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Csps.LegacyMigration.Tests;

/// <summary>The tool end to end: the fake legacy restore in, a migrated throwaway target out.</summary>
public sealed class EndToEndTests
{
    private static readonly DateTimeOffset TiedCreatedAt = new(FakeLegacyRestore.TiedOrderDate, TimeSpan.Zero);

    private static readonly DateTimeOffset ItemCreatedAt = new(2025, 3, 5, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ADryRunWritesNothing()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var before = await CountsAsync(harness);

            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            (await CountsAsync(harness)).ShouldBe(before);
            before.Orders.ShouldBe(0);
        }
    }

    [Fact]
    public async Task AnImportLandsOneLegacyOrderWithItsStamps()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var order = await context.Orders.AsNoTracking()
                    .Include(static row => row.Items)
                    .Include(static row => row.Payments)
                    .Include(static row => row.Discounts)
                    .Include(static row => row.Expenses)
                    .SingleAsync(static row => row.Number == "ORD-2025-L0001", token);

                order.Items.Count.ShouldBe(2);
                order.Payments.Count.ShouldBe(1);
                order.Discounts.Count.ShouldBe(1);
                order.Expenses.Count.ShouldBe(1);
                order.CreatedById.ShouldBe(LegacyHolder.Id);
                order.CreatedAtUtc.ShouldBe(TiedCreatedAt);
                order.Items.OrderBy(static item => item.Position).First().CreatedAtUtc.ShouldBe(ItemCreatedAt);
                order.Items.ShouldAllBe(static item => item.CreatedById == LegacyHolder.Id);
                order.Payments.Single().ReceivedByUserId.ShouldBe(LegacyHolder.Id);
                order.Notes.ShouldNotBeNull().ShouldContain("Legacy payment removed:");

                (await context.Orders.AsNoTracking().CountAsync(token)).ShouldBe(3);
                (await context.OrderNumberCounters.AsNoTracking().CountAsync(token)).ShouldBe(0);
            }
        }
    }

    [Fact]
    public async Task AnImportLandsTheCompanyExpenseWithItsLegacyIdPayerAndStamps()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var expense = await context.CompanyExpenses.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);

                expense.LegacyId.ShouldBe(FakeLegacyRestore.CompanyExpenseId);
                expense.CategoryId.ShouldBe(ExpenseCategorySeed.OthersId);
                expense.Amount.ShouldBe(120m);
                expense.PaidByUserId.ShouldBe(LegacyHolder.Id);
                expense.CreatedById.ShouldBe(LegacyHolder.Id);
                expense.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 15, 4, 0, 0, TimeSpan.Zero));
                expense.UpdatedById.ShouldBeNull();
            }
        }
    }

    [Fact]
    public async Task GarmentsIsCreatedRetiredByTheHolderAndWritesNoAuditRow()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var before = await CountsAsync(harness);

            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var garments = await context.ProductTypes.AsNoTracking().SingleAsync(static entry => entry.Name == "Garments", token);
                garments.IsRetired.ShouldBeTrue();
                garments.CreatedById.ShouldBe(LegacyHolder.Id);
                (await CountsAsync(harness)).ProductTypes.ShouldBe(before.ProductTypes + 1);
                (await CountsAsync(harness)).AuditEntries.ShouldBe(before.AuditEntries);
                var itemTypes = await context.Set<OrderItem>().AsNoTracking().Select(static item => item.ProductTypeId).Distinct().ToListAsync(token);
                itemTypes.ShouldBe([garments.Id]);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnExistingGarmentsIsReusedAndLeftAsItIs(bool retired)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
            var existing = ProductType.Create(" garments ", CategoryTones.Info, now).Value;
            if (retired)
            {
                existing.Retire(now).IsSuccess.ShouldBeTrue();
            }

            var seed = harness.Target.CreateContext();
            await using (seed.ConfigureAwait(false))
            {
                seed.ProductTypes.Add(existing);
                await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var before = await CountsAsync(harness);

            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            (await CountsAsync(harness)).ProductTypes.ShouldBe(before.ProductTypes);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var stored = await context.ProductTypes.AsNoTracking().SingleAsync(entry => entry.Id == existing.Id, token);
                stored.IsRetired.ShouldBe(retired);
                stored.Tone.ShouldBe(CategoryTones.Info);
                var itemTypes = await context.Set<OrderItem>().AsNoTracking().Select(static item => item.ProductTypeId).Distinct().ToListAsync(token);
                itemTypes.ShouldBe([existing.Id]);
            }
        }
    }

    [Fact]
    public async Task ManyCompanyExpensesAllLandAcrossBatches()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            const int Extra = 60;
            for (var id = 100; id < 100 + Extra; id++)
            {
                await harness.Restore.AddRowAsync(
                    new FullExpensesRow { ExpenseId = id, Description = "Sample item " + id, SpentDate = new DateTime(2025, 6, 1, 4, 0, 0, DateTimeKind.Unspecified), IsCompanyExpenses = true, Amount = 10m, PaidBy = FakeLegacyRestore.AdminUserName },
                    TestContext.Current.CancellationToken);
            }

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain($"Company expenses: {Extra + 1} imported, 0 skipped.");
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.CompanyExpenses.AsNoTracking().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(Extra + 1);
            }
        }
    }

    [Theory]
    [InlineData(0, new int[0])]
    [InlineData(1, new[] { 1 })]
    [InlineData(50, new[] { 50 })]
    [InlineData(51, new[] { 50, 1 })]
    [InlineData(120, new[] { 50, 50, 20 })]
    public void CompanyExpensesAreSentInBatchesOfFifty(int total, int[] sizes) =>
        CompanyExpenseImporter.Batches(Enumerable.Range(1, total).ToList()).Select(static batch => batch.Count).ShouldBe(sizes);

    [Fact]
    public async Task TheBuiltHostResolvesEveryServiceTheToolUsesAndLogsNowhere()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var provider = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "run-1");
            await using (provider)
            {
                var scope = provider.CreateAsyncScope();
                await using (scope)
                {
                    var services = scope.ServiceProvider;
                    services.GetRequiredService<ImportOrderHandler>().ShouldNotBeNull();
                    services.GetRequiredService<ImportCompanyExpensesHandler>().ShouldNotBeNull();
                    services.GetRequiredService<CspsDbContext>().ShouldNotBeNull();
                    services.GetRequiredService<IStaffMoneyReader>().ShouldNotBeNull();
                    services.GetRequiredService<IUnitOfWork>().ShouldNotBeNull();
                    services.GetRequiredService<IBusinessCalendar>().ShouldNotBeNull();
                    services.GetRequiredService<IImportStampScope>().IsActive.ShouldBeTrue();
                    services.GetRequiredService<ICurrentActor>().UserId.ShouldBe(LegacyHolder.Id);
                    var context = services.GetRequiredService<IRequestContext>();
                    context.UserId.ShouldBe(LegacyHolder.Id);
                    context.CorrelationId.ShouldBe("run-1");
                    services.GetRequiredService<ILoggerFactory>().ShouldNotBeNull();
                    services.GetServices<ILoggerProvider>().ShouldBeEmpty();
                }
            }
        }
    }

    private static async Task<Counts> CountsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return new Counts(
                await context.Orders.AsNoTracking().CountAsync(token),
                await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(token),
                await context.ProductTypes.AsNoTracking().CountAsync(token),
                await context.OrderNumberCounters.AsNoTracking().CountAsync(token),
                await context.AuditLog.AsNoTracking().CountAsync(token));
        }
    }

    private sealed record Counts(int Orders, int CompanyExpenses, int ProductTypes, int OrderNumberCounters, int AuditEntries);
}
