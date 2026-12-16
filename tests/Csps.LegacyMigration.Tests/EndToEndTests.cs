using Csps.Domain.Identity;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Testing;
using Microsoft.EntityFrameworkCore;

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
