using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-01, D-02, D-05, D-08, D-34, D-47, D-52 and MIG-04: the run checks every row before it writes, lists what it changed and left out,
/// resumes after an interruption, lists staff orders and refuses a second full import. A fake restore and a throwaway target only.
/// </summary>
public sealed class RunGuardsTests
{
    private const int LongNoteOrderId = 10;

    [Fact]
    public async Task OneBadRowStopsTheRealRunAndTheDryRunAndNothingIsWritten()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await AddOrderWithLongNoteAsync(harness);

            var import = await harness.ImportAsync();
            var dry = await harness.DryRunAsync();

            foreach (var run in new[] { import, dry })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.ShouldContain($"Rejected: Orders {LongNoteOrderId} (notes.too-long).");
                run.Error.ShouldContain("Rejected rows: 1. Nothing was written.");
                run.Output.ShouldBeEmpty();
            }

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.Orders.AsNoTracking().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
                (await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
            }

            await harness.Restore.ExecuteTestSqlAsync($"DELETE FROM [Payments] WHERE [OrderId] = {LongNoteOrderId}", TestContext.Current.CancellationToken);
            var fixedRun = await harness.ImportAsync();

            fixedRun.ExitCode.ShouldBe(Program.Succeeded, fixedRun.Error);
            fixedRun.Output.ShouldContain("Orders: 4 imported, 0 skipped.");
        }
    }

    [Fact]
    public async Task EveryRejectedRowIsListedNotOnlyTheFirst()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await AddOrderWithLongNoteAsync(harness);
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [TotalBalance] = 801 WHERE [OrderId] = 1", TestContext.Current.CancellationToken);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.ShouldContain("Rejected: Orders 1 (totals.differ: balance).");
            run.Error.ShouldContain($"Rejected: Orders {LongNoteOrderId} (notes.too-long).");
            run.Error.ShouldContain("Rejected rows: 2. Nothing was written.");
        }
    }

    [Fact]
    public async Task ADifferenceOfOneCentavoInAStoredTotalBlocksTheRunAndThePrintedLineHoldsNoAmount()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [TotalBalance] = 800.01 WHERE [OrderId] = 1", TestContext.Current.CancellationToken);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.ShouldContain("Rejected: Orders 1 (totals.differ: balance).");
            run.Error.ShouldNotContain("800");
            run.Error.ShouldNotContain("0.01");
        }
    }

    [Fact]
    public async Task AnOrderThatStoresNoTotalIsListedAndTheRunGoesOn()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [TotalAmount] = NULL WHERE [OrderId] = 3", TestContext.Current.CancellationToken);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Listed: Orders 3 (totals.not-stored).");
        }
    }

    [Theory]
    [InlineData("UPDATE [Orders] SET [OrderTypeId] = 2 WHERE [OrderId] = 3", "Rejected: Orders 3 (order.type-not-garments).")]
    [InlineData("UPDATE [Orders] SET [OrderDate] = '1900-01-01' WHERE [OrderId] = 3", "Rejected: Orders 3 (time.before-earliest).")]
    [InlineData("UPDATE [Orders] SET [OrderDate] = '2999-01-01' WHERE [OrderId] = 3", "Rejected: Orders 3 (time.after-run-start).")]
    [InlineData("UPDATE [OrderItems] SET [UpdatedBy] = 'x', [UpdatedDate] = '2025-01-02' WHERE [OrderItemId] = 4", "Rejected: OrderItems 4 (row.updated-before-created).")]
    [InlineData("UPDATE [Orders] SET [IsDeleted] = 1 WHERE [OrderId] = 3", "Rejected: Orders 3 (order.deleted).")]
    public async Task EachNamedRuleRefusesItsRowAndWritesNothing(string statement, string expectedLine)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.Restore.ExecuteTestSqlAsync(statement, TestContext.Current.CancellationToken);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.ShouldContain(expectedLine);
            await AssertNothingWrittenAsync(harness);
        }
    }

    [Fact]
    public async Task TheDryRunRefusesAnOrderTheDomainRulesRefuseAndWritesNothing()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [OrderItems] SET [Price] = -5 WHERE [OrderItemId] = 4", TestContext.Current.CancellationToken);

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Refused);
            dry.Error.ShouldContain("Rejected: Orders 3 (order.rules-refused: ");
            dry.Output.ShouldBeEmpty();
            await AssertNothingWrittenAsync(harness);
        }
    }

    [Fact]
    public async Task TheStandardTransfersAreSkippedAndListedByLegacyId()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Skipped: MoneyTransfers 1 (transfer.both-holder, 15 D-36).");
            run.Output.ShouldContain("Skipped: MoneyTransfers 2 (transfer.both-holder, 15 D-36).");
        }
    }

    [Fact]
    public async Task TheRunListsWhatItChangedAndWhatItLeavesOutWithoutAnyValue()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Transformed: Orders 3 (text.trimmed).");
            dry.Output.ShouldContain("Transformed: OrderItems, 4 rows (money.two-decimals).");
            dry.Output.ShouldContain("Skipped: OrderImages 1 (image.not-imported, 15 D-17).");
            dry.Output.ShouldContain("Skipped: Statuses 1 (status.category-dropped, 15 D-18).");
            dry.Output.ShouldContain("Skipped: OrderTypes 2 (order-type.unused, 15 D-41).");
            dry.Output.ShouldContain("Skipped: OrderItems 2 (item.done-flag-dropped, 15 D-40).");
            dry.Output.ShouldContain("Skipped: AspNetUsers Legacy staff 1 (user.not-imported, 15 D-30).");
            dry.Output.ShouldContain("Orders: 3 would be imported, 0 skipped.");
            dry.Output.ShouldNotContain("SENTINEL");
            dry.Output.ShouldNotContain("example.invalid");
        }
    }

    [Fact]
    public async Task AnEmptyLegacyRestoreGivesADryRunAndAnImportThatBothExitZeroWithEveryCountZero()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            foreach (var table in new[] { "OrderImages", "MoneyTransfers", "Payments", "Discounts", "Expenses", "OrderItems", "Orders" })
            {
                await harness.Restore.ExecuteTestSqlAsync($"DELETE FROM [{table}]", TestContext.Current.CancellationToken);
            }

            var dry = await harness.DryRunAsync();
            var import = await harness.ImportAsync();
            var again = await harness.ImportAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Orders: 0 would be imported, 0 skipped.");
            dry.Output.ShouldContain("Company expenses: 0 would be imported, 0 skipped.");
            import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
            import.Output.ShouldContain("Orders: 0 imported, 0 skipped.");
            import.Output.ShouldContain("Company expenses: 0 imported, 0 skipped.");
            again.ExitCode.ShouldBe(Program.Succeeded, again.Error);
        }
    }

    [Fact]
    public async Task AnInterruptedImportResumesAtTheNextOrderInLegacyIdOrder()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var first = await harness.ImportAsync("--stop-after-orders", "1");

            first.ExitCode.ShouldBe(Program.Succeeded, first.Error);
            first.Output.ShouldContain("Orders: 1 imported, 0 skipped.");
            first.Output.ShouldContain("The run stopped after 1 orders, as asked.");
            first.Output.ShouldNotContain("Company expenses:");
            (await OrderNumbersAsync(harness)).ShouldBe(["ORD-2025-L0001"]);

            var second = await harness.ImportAsync();

            second.ExitCode.ShouldBe(Program.Succeeded, second.Error);
            second.Output.ShouldContain("Orders: 2 imported, 1 skipped.");
            second.Output.ShouldContain("Company expenses: 1 imported, 0 skipped.");
            (await OrderNumbersAsync(harness)).ShouldBe(["ORD-2025-L0001", "ORD-2025-L0002", "ORD-2025-L0003"]);
        }
    }

    [Fact]
    public async Task ARunStoppedAfterTheLastOrderIsNotRefusedAsFullBecauseTheExpensesAreMissing()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "3")).ExitCode.ShouldBe(Program.Succeeded);

            var resumed = await harness.ImportAsync();

            resumed.ExitCode.ShouldBe(Program.Succeeded, resumed.Error);
            resumed.Output.ShouldContain("Orders: 0 imported, 3 skipped.");
            resumed.Output.ShouldContain("Company expenses: 1 imported, 0 skipped.");
        }
    }

    [Fact]
    public async Task AStaffOrderInTheTargetIsListedBeforeARealRunAndTheRunGoesOn()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var now = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
            var staff = await OrderSeeding.AddStaffAsync(harness.Target, "Zed", now);
            await OrderSeeding.AddAsync(harness.Target, new SeedOrder("ORD-2026-0001", OrderStatus.Pending), staff, now);

            var import = await harness.ImportAsync();

            import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
            import.Output.ShouldContain("Staff orders already in the target (not legacy orders), 1:");
            import.Output.ShouldContain("ORD-2026-0001");
            import.Output.ShouldContain("Orders: 3 imported, 0 skipped.");
        }
    }

    [Fact]
    public async Task ADryRunDoesNotListStaffOrders()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var now = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
            var staff = await OrderSeeding.AddStaffAsync(harness.Target, "Zed", now);
            await OrderSeeding.AddAsync(harness.Target, new SeedOrder("ORD-2026-0001", OrderStatus.Pending), staff, now);

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldNotContain("ORD-2026-0001");
        }
    }

    [Fact]
    public async Task ADatabaseWithAStaffOrderButNoLegacyOrderIsNotRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var now = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
            var staff = await OrderSeeding.AddStaffAsync(harness.Target, "Zed", now);
            await OrderSeeding.AddAsync(harness.Target, new SeedOrder("ORD-2026-0001", OrderStatus.Pending), staff, now);

            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);
        }
    }

    [Theory]
    [InlineData("--stop-after-orders")]
    [InlineData("--stop-after-orders", "0")]
    [InlineData("--stop-after-orders", "-1")]
    [InlineData("--stop-after-orders", "two")]
    public async Task TheStopAfterOptionNeedsAWholeNumberAboveZero(params string[] extra)
    {
        var run = await Program.RunAsync(["import", .. extra], new Csps.LegacyMigration.Hosting.MigrationSeams("dummy-source", "dummy-target", TimeProvider.System, new Csps.LegacyMigration.Guards.RunFiles("dummy.bak", "dummy-receipt.md", "0000000000000000", "dummy-dry-run.txt")), TextWriter.Null, new StringWriter(), TestContext.Current.CancellationToken);

        run.ShouldBe(Program.UsageError);
    }

    [Fact]
    public async Task TheStopAfterOptionBelongsToTheImportVerbOnly()
    {
        using var error = new StringWriter();

        var run = await Program.RunAsync(["dry-run", "--stop-after-orders", "1"], new Csps.LegacyMigration.Hosting.MigrationSeams("dummy-source", "dummy-target", TimeProvider.System, new Csps.LegacyMigration.Guards.RunFiles("dummy.bak", "dummy-receipt.md", "0000000000000000", "dummy-dry-run.txt")), TextWriter.Null, error, TestContext.Current.CancellationToken);

        run.ShouldBe(Program.UsageError);
        error.ToString().ShouldStartWith("Usage:");
    }

    private static async Task AddOrderWithLongNoteAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        await harness.Restore.AddRowAsync(
            new FullOrdersRow
            {
                OrderId = LongNoteOrderId,
                OrderName = "SENTINEL-NAME-7Q Long",
                OrderDate = new DateTime(2025, 5, 1, 4, 0, 0, DateTimeKind.Unspecified),
                TotalAmount = 100m,
                TotalBalance = 100m,
                Note = new string('n', 100),
                IsDeleted = false,
                CreatedBy = FakeLegacyRestore.AdminUserName,
                OrderTypeId = FakeLegacyRestore.FirstOrderTypeId,
                StatusId = FakeLegacyRestore.OpenStatusId,
            },
            token);
        await harness.Restore.AddRowAsync(
            new FullOrderItemsRow { OrderItemId = LongNoteOrderId, OrderId = LongNoteOrderId, Description = "Sample long", Quantity = 1, Price = 100m, CreatedBy = FakeLegacyRestore.AdminUserName, CreatedDate = new DateTime(2025, 5, 1, 5, 0, 0, DateTimeKind.Unspecified) },
            token);
        // The legacy note column holds 100 characters, so the order note passes 2000 only through many removed-payment lines.
        for (var id = 100; id < 125; id++)
        {
            await harness.Restore.AddRowAsync(
                new FullPaymentsRow
                {
                    PaymentId = id,
                    OrderId = LongNoteOrderId,
                    PaymentDate = new DateTime(2025, 5, 2, 3, 0, 0, DateTimeKind.Unspecified),
                    PaidBy = "Payer",
                    CreatedBy = FakeLegacyRestore.AdminUserName,
                    DeletedBy = FakeLegacyRestore.CompanyUserName,
                    IsDeleted = true,
                    Amount = 5m,
                    PaidTo = FakeLegacyRestore.CompanyUserName,
                },
                token);
        }
    }

    private static async Task AssertNothingWrittenAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            (await context.Orders.AsNoTracking().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
            (await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
            (await context.ProductTypes.AsNoTracking().CountAsync(static type => type.Name == "Garments", TestContext.Current.CancellationToken)).ShouldBe(0);
        }
    }

    private static async Task<List<string>> OrderNumbersAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Orders.AsNoTracking().OrderBy(static order => order.Number).Select(static order => order.Number).ToListAsync(TestContext.Current.CancellationToken);
        }
    }
}
