using System.Text.RegularExpressions;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The reconciler (MIG-07, 16 D-14): it reads the legacy restore and the target fresh and compares them. Most facts run on in-memory snapshots
/// of both sides; a few run the whole chain over the fake restore and a migrated throwaway target.
/// </summary>
public sealed partial class ReconcilerTests
{
    [Fact]
    public async Task AfterAnImportTheReconcilerPassesOnEqualCounts()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, outcome.Result.SummaryLines()));
            Counts(outcome.Result, ReconcileEntity.Orders).ShouldBe((3, 3));
            Counts(outcome.Result, ReconcileEntity.OrderItems).ShouldBe((4, 4));
            Counts(outcome.Result, ReconcileEntity.Payments).ShouldBe((3, 2));
            Counts(outcome.Result, ReconcileEntity.Discounts).ShouldBe((2, 2));
            Counts(outcome.Result, ReconcileEntity.OrderExpenses).ShouldBe((2, 2));
            Counts(outcome.Result, ReconcileEntity.CompanyExpenses).ShouldBe((1, 1));
        }
    }

    [Fact]
    public async Task AnEmptyRestoreAndAnEmptyTargetReconcileWithEveryCountZero()
    {
        var restore = await CspsDatabase.CreateEmptyAsync(150);
        await using (restore)
        {
            var editor = LegacyEditor.Open(restore.ConnectionString);
            await using (editor.ConfigureAwait(false))
            {
                await editor.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            }

            var target = await CspsDatabase.CreateAsync();
            await using (target)
            {
                var outcome = await ReconcileCommand.RunAsync(new ReconcileRequest(restore.ConnectionString, target.ConnectionString, null, null), TestContext.Current.CancellationToken);

                outcome.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, outcome.Result.SummaryLines()));
                outcome.Result.Entities.ShouldAllBe(static line => line.Legacy == 0 && line.Csps == 0 && line.Unexplained == 0);
            }
        }
    }

    [Fact]
    public async Task TheTargetContextRefusesAnAddedEntityAndANonSelectCommand()
    {
        var target = await CspsDatabase.CreateAsync();
        await using (target)
        {
            var token = TestContext.Current.CancellationToken;
            var read = await TargetReadContext.OpenAsync(target.ConnectionString, token);
            await using (read.ConfigureAwait(false))
            {
                var type = ProductType.Create("Refused", CategoryTones.Neutral, DateTimeOffset.UnixEpoch).Value;
                read.Context.ProductTypes.Add(type);

                var save = await Should.ThrowAsync<DbUpdateException>(() => read.Context.SaveChangesAsync(token));
                save.InnerException.ShouldBeOfType<InvalidOperationException>();
                await Should.ThrowAsync<InvalidOperationException>(() => read.Context.ProductTypes.ExecuteDeleteAsync(token));
            }

            var check = target.CreateContext();
            await using (check.ConfigureAwait(false))
            {
                (await check.ProductTypes.AnyAsync(row => row.Name == "Refused", token)).ShouldBeFalse();
                (await check.ProductTypes.CountAsync(token)).ShouldBe(6);
            }
        }
    }

    [Fact]
    public async Task AfterAnImportEverySumAndEveryOrderFigureMatchesAndTheClassesAreCounted()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var result = (await ReconcileAsync(harness)).Result;

            result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, result.SummaryLines()));
            result.Sums.ShouldAllBe(static sum => sum.Matches);
            result.Orders.ShouldAllBe(static row => row.Matches);
            result.Orders.Count.ShouldBe(3);
            result.ExtraTargetOrders.ShouldBeEmpty();
            result.AttributionGaps.ShouldBeEmpty();
            result.Explained.Select(static line => (line.Class.Decision, line.Count)).ToList()
                .ShouldBe([("15 D-34", 1), ("15 D-17", 1), ("15 D-41", 1), ("15 D-36", 2), ("15 D-09", 3), ("15 D-40", 1), ("15 D-18", 3)], ignoreOrder: true);
            result.Rounding.Single(static line => line.Entity == ReconcileEntity.OrderItems).Changed.ShouldBe(0);
        }
    }

    [Fact]
    public async Task ARealStoredTotalsDifferenceIsStillCaught()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await EditLegacyOrderAsync(harness, FakeLegacyRestore.OpenOrderId, static order => order.TotalAmount = 9999m);

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Orders.Single(static row => !row.Matches).Differences.ShouldBe(["Total (legacy stored)"]);
        }
    }

    [Fact]
    public async Task MovingOnePaymentToTheNeighbouringOrderKeepsTheSumsButFailsBothOrders()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var first = await context.Orders.Where(static order => order.Number == "ORD-2025-L0001").Select(static order => order.Id).SingleAsync(token);
                var second = await context.Orders.Where(static order => order.Number == "ORD-2025-L0002").Select(static order => order.Id).SingleAsync(token);
                var moved = await context.Set<OrderPayment>().Where(payment => payment.OrderId == second).ExecuteUpdateAsync(
                    setters => setters.SetProperty(payment => payment.OrderId, first).SetProperty(payment => payment.Position, 2),
                    token);
                moved.ShouldBe(1);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Sums.ShouldAllBe(static sum => sum.Matches);
            outcome.Result.Orders.Where(static row => !row.Matches).Select(static row => row.LegacyId).ShouldBe([1, 2], ignoreOrder: true);
        }
    }

    [Fact]
    public async Task DeletingOneImportedPaymentChangesTheCountAndTheSum()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.Set<OrderPayment>().Where(static payment => payment.Amount == 100m).ExecuteDeleteAsync(token)).ShouldBe(1);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Entities.Single(static line => line.Entity == ReconcileEntity.Payments).Unexplained.ShouldBe(1);
            outcome.Result.Sums.Single(static sum => sum.Name == ReconcileSum.PaymentsKept).Matches.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task AnImportedOrderWithNoCreatorIsAnAttributionGap()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                await context.Orders.Where(static order => order.Number == "ORD-2025-L0003").ExecuteUpdateAsync(static setters => setters.SetProperty(static order => order.CreatedById, (Guid?)null), token);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.AttributionGaps.ShouldBe([new AttributionGap("Order created by", "ORD-2025-L0003")]);
        }
    }

    [Fact]
    public void CleanSnapshotsPass()
    {
        var result = Snapshot.Clean().Compare();

        result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, result.Unexplained));
        result.Unexplained.ShouldBeEmpty();
        result.Sums.Select(static sum => sum.Name).ShouldBe([ReconcileSum.Items, ReconcileSum.PaymentsKept, ReconcileSum.Discounts, ReconcileSum.OrderExpenses, ReconcileSum.CompanyExpenses]);
        result.Sums.ShouldAllBe(static sum => sum.Matches);
        result.Orders.ShouldAllBe(static row => row.Matches);
        var first = result.Orders[0];
        (first.ExpectedTotal, first.ExpectedPaid, first.ExpectedBalance).ShouldBe((1600m, 800m, 800m));
        (first.CspsTotal, first.CspsPaid, first.CspsBalance).ShouldBe((1600m, 800m, 800m));
        (first.RecomputedTotal, first.RecomputedPaid, first.RecomputedBalance).ShouldBe((1600m, 800m, 800m));
        (first.LegacyTotal, first.LegacyPaid, first.LegacyBalance).ShouldBe((1600m, 800m, 800m));
    }

    [Fact]
    public void OnlyTheSevenNamedClassesExistEachWithItsDecision()
    {
        ExplainedClasses.All.Select(static item => item.Decision).ShouldBe(["15 D-36", "15 D-34", "15 D-17", "15 D-09", "15 D-40", "15 D-18", "15 D-41"]);
        ExplainedClasses.All.Select(static item => item.Key).Distinct().Count().ShouldBe(7);
    }

    [Fact]
    public void EachClassIsListedWithItsCountAndFourHaveNoTargetSide()
    {
        var explained = Snapshot.Clean().Compare().Explained.ToDictionary(static line => line.Class.Decision);

        explained.Keys.ShouldBe(ExplainedClasses.All.Select(static item => item.Decision), ignoreOrder: true);
        explained["15 D-36"].ShouldBe(new ExplainedLine(ExplainedClasses.Transfers, 2, false));
        explained["15 D-34"].ShouldBe(new ExplainedLine(ExplainedClasses.DeletedPayments, 1, true));
        explained["15 D-17"].ShouldBe(new ExplainedLine(ExplainedClasses.Images, 1, true));
        explained["15 D-09"].ShouldBe(new ExplainedLine(ExplainedClasses.Users, 3, false));
        explained["15 D-40"].ShouldBe(new ExplainedLine(ExplainedClasses.DoneFlags, 1, false));
        explained["15 D-18"].ShouldBe(new ExplainedLine(ExplainedClasses.StatusCategory, 3, false));
        explained["15 D-41"].ShouldBe(new ExplainedLine(ExplainedClasses.UnusedOrderType, 1, true));
    }

    [Fact]
    public void ADeletedPaymentTheTargetKeptIsNotExplained()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Payments = [.. snapshot.Csps[0].Payments, new CspsPayment(400m, Snapshot.Staff, Snapshot.Staff)] };

        var result = snapshot.Compare();

        result.Passed.ShouldBeFalse();
        result.Entities.Single(static line => line.Entity == ReconcileEntity.Payments).Unexplained.ShouldBe(1);
    }

    [Fact]
    public void ASumThatDiffersMakesTheOrderRowAndTheRunFail()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Items = [new CspsItem(10, 150m, Snapshot.Staff), new CspsItem(5, 41m, Snapshot.Staff)] };

        var result = snapshot.Compare();

        result.Sums.Single(static sum => sum.Name == ReconcileSum.Items).Matches.ShouldBeFalse();
        result.Orders[0].Differences.ShouldContain("Total (CSPS child rows)");
        result.Passed.ShouldBeFalse();
    }

    [Theory]
    [InlineData("Total (CSPS stored)")]
    [InlineData("Paid (CSPS stored)")]
    [InlineData("Balance (CSPS stored)")]
    [InlineData("Discount (CSPS stored)")]
    [InlineData("Expenses (CSPS stored)")]
    public void EachStoredTargetFigureThatDiffersIsAnUnexplainedOrderRow(string figure)
    {
        var snapshot = Snapshot.Clean();
        var order = snapshot.Csps[1];
        snapshot.Csps[1] = figure switch
        {
            "Total (CSPS stored)" => order with { Total = order.Total + 1m },
            "Paid (CSPS stored)" => order with { PaidTotal = order.PaidTotal + 1m },
            "Balance (CSPS stored)" => order with { Balance = order.Balance + 1m },
            "Discount (CSPS stored)" => order with { DiscountTotal = order.DiscountTotal + 1m },
            _ => order with { ExpensesTotal = order.ExpensesTotal + 1m },
        };

        var result = snapshot.Compare();

        result.Orders[1].Differences.ShouldBe([figure]);
        result.Unexplained.ShouldContain(static line => line.Area == "Order figures");
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void APaymentMovedToTheNeighbouringOrderKeepsTheSumsAndFailsBothOrders()
    {
        var snapshot = Snapshot.Clean();
        var moved = snapshot.Csps[1].Payments[0];
        snapshot.Csps[1] = snapshot.Csps[1] with { Payments = [] };
        snapshot.Csps[0] = snapshot.Csps[0] with { Payments = [.. snapshot.Csps[0].Payments, moved] };

        var result = snapshot.Compare();

        result.Sums.ShouldAllBe(static sum => sum.Matches);
        result.Entities.Where(static line => line.Measured).ShouldAllBe(static line => line.Unexplained == 0);
        result.Orders.ShouldAllBe(static row => !row.Matches);
        result.Orders[0].Differences.ShouldContain("Payment count");
        result.Orders[0].Differences.ShouldContain("Paid (CSPS child rows)");
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void ALegacyStoredFigureThatDiffersFromTheComputedOneIsUnexplained()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Orders[0].TotalAmount = 1700m;
        snapshot.Orders[0].PaidAmount = 801m;

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldBe(["Total (legacy stored)", "Paid (legacy stored)"]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void ANullStoredLegacyTotalIsItsOwnNonBlockingLine()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Orders[1].TotalAmount = null;

        var result = snapshot.Compare();

        result.MissingStoredTotals.ShouldBe([2]);
        result.Orders[1].LegacyTotal.ShouldBeNull();
        result.Passed.ShouldBeTrue();
    }

    [Fact]
    public void ALegacyOrderWithNoMatchingTargetOrderIsMissing()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps.RemoveAt(1);

        var result = snapshot.Compare();

        result.Orders[1].Differences.ShouldBe(["Missing in the target"]);
        result.Orders[1].CspsTotal.ShouldBeNull();
        result.Entities.Single(static line => line.Entity == ReconcileEntity.Orders).Unexplained.ShouldBe(1);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void ATargetOrderWithALegacyNumberAndNoLegacyOrderIsExtra()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps.Add(snapshot.Csps[1] with { Number = "ORD-2025-L0099", LegacyId = 99 });

        var result = snapshot.Compare();

        result.ExtraTargetOrders.ShouldBe(["ORD-2025-L0099"]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void ASoftDeletedTargetOrderOfALiveLegacyOrderDiffers()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Deleted = true };

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldBe(["Deleted state"]);
    }

    [Fact]
    public void ANonFixedTargetDiscountDiffers()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Discounts = [new CspsDiscount(false, 100m, Snapshot.Staff)] };

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldContain("Discount kind");
    }

    [Fact]
    public void TheNumberYearFollowsTheManilaDateAtTheNewYear()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Orders[0].OrderDate = new DateTime(2025, 12, 31, 17, 0, 0, DateTimeKind.Unspecified);
        snapshot.Csps[0] = snapshot.Csps[0] with { Number = "ORD-2026-L0001" };

        var result = snapshot.Compare();

        result.Orders[0].Number.ShouldBe("ORD-2026-L0001");
        result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, result.Unexplained));
    }

    [Fact]
    public void AnOrderWithTheWrongYearInItsNumberIsMissingAndExtra()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Number = "ORD-2024-L0001" };

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldBe(["Missing in the target"]);
        result.ExtraTargetOrders.ShouldBe(["ORD-2024-L0001"]);
    }

    [Fact]
    public void ALegacyOrderWithNoDateHasNoNumberAndIsMissing()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Orders[0].OrderDate = null;

        var result = snapshot.Compare();

        result.Orders[0].Number.ShouldBeNull();
        result.Orders[0].Differences.ShouldContain("Missing in the target");
    }

    [Theory]
    [InlineData("Order created by")]
    [InlineData("Item created by")]
    [InlineData("Payment created by")]
    [InlineData("Payment received by")]
    [InlineData("Discount created by")]
    [InlineData("Order expense created by")]
    [InlineData("Order expense paid by")]
    [InlineData("Company expense created by")]
    [InlineData("Company expense paid by")]
    public void AMissingReceiverPayerOrCreatorIsAnUnexplainedGap(string kind)
    {
        var snapshot = Snapshot.Clean();
        var order = snapshot.Csps[0];
        var company = snapshot.Company[0];
        switch (kind)
        {
            case "Order created by":
                snapshot.Csps[0] = order with { CreatedById = null };
                break;
            case "Item created by":
                snapshot.Csps[0] = order with { Items = [order.Items[0] with { CreatedById = null }, order.Items[1]] };
                break;
            case "Payment created by":
                snapshot.Csps[0] = order with { Payments = [order.Payments[0] with { CreatedById = null }] };
                break;
            case "Payment received by":
                snapshot.Csps[0] = order with { Payments = [order.Payments[0] with { ReceivedByUserId = Guid.Empty }] };
                break;
            case "Discount created by":
                snapshot.Csps[0] = order with { Discounts = [order.Discounts[0] with { CreatedById = null }] };
                break;
            case "Order expense created by":
                snapshot.Csps[0] = order with { Expenses = [order.Expenses[0] with { CreatedById = null }] };
                break;
            case "Order expense paid by":
                snapshot.Csps[0] = order with { Expenses = [order.Expenses[0] with { PaidByUserId = Guid.Empty }] };
                break;
            case "Company expense created by":
                snapshot.Company[0] = company with { CreatedById = null };
                break;
            default:
                snapshot.Company[0] = company with { PaidByUserId = Guid.Empty };
                break;
        }

        var result = snapshot.Compare();

        result.AttributionGaps.Count.ShouldBe(1);
        result.AttributionGaps[0].Kind.ShouldBe(kind);
        result.Unexplained.ShouldContain(static line => line.Area == "Attribution");
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void TheHolderAndAnEmptyIdAreLeftOutOfEachPersonsMoney()
    {
        var snapshot = Snapshot.Clean();
        var other = new Guid("22222222-2222-2222-2222-222222222222");
        snapshot.Csps[0] = snapshot.Csps[0] with { Payments = [new CspsPayment(800m, Snapshot.Staff, Snapshot.Staff)] };
        snapshot.Csps[1] = snapshot.Csps[1] with { Payments = [new CspsPayment(100m, LegacyHolder.Id, Snapshot.Staff)], Expenses = [new CspsOrderExpense(55.25m, other, Snapshot.Staff)] };
        snapshot.Company[0] = snapshot.Company[0] with { PaidByUserId = Snapshot.Staff };

        var money = snapshot.Compare().PersonMoney;

        money.Select(static person => (person.UserId, person.Received, person.Paid, person.Change)).ToList()
            .ShouldBe([(Snapshot.Staff, 800m, 120m, 680m), (other, 0m, 55.25m, -55.25m)], ignoreOrder: true);
    }

    [Fact]
    public void RoundingIsCountedPerEntityWithTheChangedLegacyIds()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Items[0].Price = 150.0000m;
        snapshot.Items[1].Price = 40.0050m;
        snapshot.Payments[2].Amount = 100.0000m;

        var result = snapshot.Compare();

        var items = result.Rounding.Single(static line => line.Entity == ReconcileEntity.OrderItems);
        (items.Normalized, items.Changed, items.ChangedLegacyIds).ShouldBe((1, 1, (IReadOnlyList<int>)[2]));
        var payments = result.Rounding.Single(static line => line.Entity == ReconcileEntity.Payments);
        (payments.Normalized, payments.Changed, payments.ChangedLegacyIds.Count).ShouldBe((1, 0, 0));
        result.Rounding.Select(static line => line.Entity).ShouldBe([ReconcileEntity.OrderItems, ReconcileEntity.Payments, ReconcileEntity.Discounts, ReconcileEntity.OrderExpenses, ReconcileEntity.CompanyExpenses]);
    }

    [Fact]
    public void ARowTheTargetDoesNotHoldBecauseTheImportRefusedItIsUnexplained()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Orders[1].IsDeleted = true;
        snapshot.Csps.RemoveAt(1);

        var result = snapshot.Compare();

        result.Passed.ShouldBeFalse();
        result.Unexplained.ShouldContain(static line => line.Subject == ReconcileEntity.Orders);
    }

    [Fact]
    public void WhenEveryOrderTypeIsUsedTheMissingSecondTypeIsUnexplained()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Orders[1].OrderTypeId = 2;

        var result = snapshot.Compare();

        result.Entities.Single(static line => line.Entity == ReconcileEntity.OrderTypes).Unexplained.ShouldBe(1);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void TheSummaryHoldsCountsAndPassOrFailOnly()
    {
        var snapshot = Snapshot.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Total = 5555.55m };

        var lines = snapshot.Compare().SummaryLines();

        lines.ShouldContain(static line => line.Contains("unexplained differences", StringComparison.Ordinal));
        lines.ShouldContain("Sum of items: match.");
        lines.ShouldContain(static line => line.Contains("by design, not measured", StringComparison.Ordinal));
        lines.ShouldAllBe(static line => !line.Contains('\u20b1', StringComparison.Ordinal) && !line.Contains("ORD-", StringComparison.Ordinal) && !DecimalFigure().IsMatch(line));
    }

    [GeneratedRegex(@"\d\.\d", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalFigure();

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness) =>
        ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken);

    private static (int Legacy, int Csps) Counts(ReconciliationResult result, string entity)
    {
        var line = result.Entities.Single(candidate => candidate.Entity == entity);
        return (line.Legacy, line.Csps);
    }

    // The standard fake stores the subtotal as the total of orders 1 and 2 and gives order 2 the second order type. A real import never
    // sees that, so tests that need a consistent restore fix it here, through EF, before the import.
    private static async Task MakeTheFakeRestoreConsistentAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var editor = LegacyEditor.Open(harness.Restore.ConnectionString);
        await using (editor.ConfigureAwait(false))
        {
            var orders = await editor.Set<FullOrdersRow>().Where(static row => row.OrderId == FakeLegacyRestore.CompletedOrderId || row.OrderId == FakeLegacyRestore.InProgressOrderId).ToListAsync(token);
            foreach (var order in orders)
            {
                if (order.OrderId == FakeLegacyRestore.CompletedOrderId)
                {
                    order.TotalAmount = 1600m;
                }
                else
                {
                    order.TotalAmount = 550m;
                    order.OrderTypeId = FakeLegacyRestore.FirstOrderTypeId;
                }
            }

            await editor.SaveChangesAsync(token);
        }
    }

    private static async Task EditLegacyOrderAsync(ToolHarness harness, int orderId, Action<FullOrdersRow> edit)
    {
        var token = TestContext.Current.CancellationToken;
        var editor = LegacyEditor.Open(harness.Restore.ConnectionString);
        await using (editor.ConfigureAwait(false))
        {
            var order = await editor.Set<FullOrdersRow>().SingleAsync(row => row.OrderId == orderId, token);
            edit(order);
            await editor.SaveChangesAsync(token);
        }
    }

    /// <summary>A mutable pair of snapshots that agree with each other: two orders, a company expense, one deleted payment, two transfers and one image.</summary>
    private sealed class Snapshot
    {
        public static readonly Guid Staff = new("11111111-1111-1111-1111-111111111111");

        public List<FullOrdersRow> Orders { get; } = [];

        public List<FullOrderItemsRow> Items { get; } = [];

        public List<FullPaymentsRow> Payments { get; } = [];

        public List<FullDiscountsRow> Discounts { get; } = [];

        public List<FullExpensesRow> Expenses { get; } = [];

        public List<CspsOrder> Csps { get; } = [];

        public List<CspsCompanyExpense> Company { get; } = [];

        public static Snapshot Clean()
        {
            var date = new DateTime(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);
            var snapshot = new Snapshot();
            snapshot.Orders.AddRange(
                new FullOrdersRow { OrderId = 1, OrderName = "A", OrderDate = date, TotalAmount = 1600m, PaidAmount = 800m, TotalDiscount = 100m, TotalBalance = 800m, TotalExpenses = 200m, OrderTypeId = 1, IsDeleted = false },
                new FullOrdersRow { OrderId = 2, OrderName = "B", OrderDate = date, TotalAmount = 550m, PaidAmount = 100m, TotalDiscount = 50m, TotalBalance = 450m, TotalExpenses = 55.25m, OrderTypeId = 1, IsDeleted = false });
            snapshot.Items.AddRange(
                new FullOrderItemsRow { OrderItemId = 1, OrderId = 1, Quantity = 10, Price = 150m },
                new FullOrderItemsRow { OrderItemId = 2, OrderId = 1, Quantity = 5, Price = 40m, IsDone = true },
                new FullOrderItemsRow { OrderItemId = 3, OrderId = 2, Quantity = 3, Price = 200m });
            snapshot.Payments.AddRange(
                new FullPaymentsRow { PaymentId = 1, OrderId = 1, Amount = 800m, IsDeleted = false },
                new FullPaymentsRow { PaymentId = 2, OrderId = 1, Amount = 400m, IsDeleted = true },
                new FullPaymentsRow { PaymentId = 3, OrderId = 2, Amount = 100m, IsDeleted = false });
            snapshot.Discounts.AddRange(
                new FullDiscountsRow { OrderDiscountId = 1, OrderId = 1, Amount = 100m },
                new FullDiscountsRow { OrderDiscountId = 2, OrderId = 2, Amount = 50m });
            snapshot.Expenses.AddRange(
                new FullExpensesRow { ExpenseId = 1, IsCompanyExpenses = true, Amount = 120m },
                new FullExpensesRow { ExpenseId = 2, OrderId = 1, Amount = 200m },
                new FullExpensesRow { ExpenseId = 3, OrderId = 2, Amount = 55.25m });
            snapshot.Csps.AddRange(
                new CspsOrder(
                    "ORD-2025-L0001", 1, false, 1600m, 800m, 800m, 100m, 200m, Staff,
                    [new CspsItem(10, 150m, Staff), new CspsItem(5, 40m, Staff)],
                    [new CspsPayment(800m, LegacyHolder.Id, Staff)],
                    [new CspsDiscount(true, 100m, Staff)],
                    [new CspsOrderExpense(200m, LegacyHolder.Id, Staff)],
                    0),
                new CspsOrder(
                    "ORD-2025-L0002", 2, false, 550m, 100m, 450m, 50m, 55.25m, Staff,
                    [new CspsItem(3, 200m, Staff)],
                    [new CspsPayment(100m, LegacyHolder.Id, Staff)],
                    [new CspsDiscount(true, 50m, Staff)],
                    [new CspsOrderExpense(55.25m, LegacyHolder.Id, Staff)],
                    0));
            snapshot.Company.Add(new CspsCompanyExpense(1, 120m, LegacyHolder.Id, Staff));
            return snapshot;
        }

        public ReconciliationResult Compare() =>
            Reconciler.Compare(
                new LegacySide(Orders, Items, Payments, Discounts, Expenses, [1, 2], 2, 1, 3, 3),
                new CspsSide(Csps, Company, 1));
    }

    /// <summary>A test-only context over the full legacy model that can save.</summary>
    private sealed class LegacyEditor(DbContextOptions<LegacyEditor> options) : DbContext(options)
    {
        public static LegacyEditor Open(string connectionString) => new(new DbContextOptionsBuilder<LegacyEditor>().UseSqlServer(connectionString).Options);

        protected override void OnModelCreating(ModelBuilder modelBuilder) => LegacyFullModel.Configure(modelBuilder);
    }
}
