using System.Text.RegularExpressions;
using Csps.Domain.Identity;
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
                .ShouldBe([("15 D-34", 1), ("15 D-17", 1), ("15 D-41", 1), ("15 D-09", 3), ("15 D-40", 1), ("15 D-18", 3)], ignoreOrder: true);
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
        var result = ReconcileTestSides.Clean().Compare();

        result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, result.Unexplained));
        result.Unexplained.ShouldBeEmpty();
        result.Sums.Select(static sum => sum.Name).ShouldBe([ReconcileSum.Items, ReconcileSum.PaymentsKept, ReconcileSum.Discounts, ReconcileSum.OrderExpenses, ReconcileSum.CompanyExpenses, ReconcileSum.Transfers]);
        result.Sums.ShouldAllBe(static sum => sum.Matches);
        result.Orders.ShouldAllBe(static row => row.Matches);
        var first = result.Orders[0];
        (first.ExpectedTotal, first.ExpectedPaid, first.ExpectedBalance).ShouldBe((1600m, 800m, 800m));
        (first.CspsTotal, first.CspsPaid, first.CspsBalance).ShouldBe((1600m, 800m, 800m));
        (first.RecomputedTotal, first.RecomputedPaid, first.RecomputedBalance).ShouldBe((1600m, 800m, 800m));
        (first.LegacyTotal, first.LegacyPaid, first.LegacyBalance).ShouldBe((1600m, 800m, 800m));
    }

    [Fact]
    public void OnlyTheSixNamedClassesExistEachWithItsDecision()
    {
        ExplainedClasses.All.Select(static item => item.Decision).ShouldBe(["15 D-34", "15 D-17", "15 D-09", "15 D-40", "15 D-18", "15 D-41"]);
        ExplainedClasses.All.Select(static item => item.Key).Distinct().Count().ShouldBe(6);
    }

    [Fact]
    public void EachClassIsListedWithItsCountAndThreeHaveNoTargetSide()
    {
        var explained = ReconcileTestSides.Clean().Compare().Explained.ToDictionary(static line => line.Class.Decision);

        explained.Keys.ShouldBe(ExplainedClasses.All.Select(static item => item.Decision), ignoreOrder: true);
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
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Payments = [.. snapshot.Csps[0].Payments, new CspsPayment(400m, ReconcileTestSides.Staff, ReconcileTestSides.Staff)] };

        var result = snapshot.Compare();

        result.Passed.ShouldBeFalse();
        result.Entities.Single(static line => line.Entity == ReconcileEntity.Payments).Unexplained.ShouldBe(1);
    }

    [Fact]
    public void ASumThatDiffersMakesTheOrderRowAndTheRunFail()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Items = [new CspsItem(10, 150m, ReconcileTestSides.Staff), new CspsItem(5, 41m, ReconcileTestSides.Staff)] };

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
        var snapshot = ReconcileTestSides.Clean();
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
        var snapshot = ReconcileTestSides.Clean();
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
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[0].TotalAmount = 1700m;
        snapshot.Orders[0].PaidAmount = 801m;

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldBe(["Total (legacy stored)", "Paid (legacy stored)"]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void ANullStoredLegacyTotalIsItsOwnNonBlockingLine()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[1].TotalAmount = null;

        var result = snapshot.Compare();

        result.MissingStoredTotals.ShouldBe([2]);
        result.Orders[1].LegacyTotal.ShouldBeNull();
        result.Passed.ShouldBeTrue();
    }

    [Fact]
    public void ALegacyOrderWithNoMatchingTargetOrderIsMissing()
    {
        var snapshot = ReconcileTestSides.Clean();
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
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Csps.Add(snapshot.Csps[1] with { Number = "ORD-2025-L0099", LegacyId = 99 });

        var result = snapshot.Compare();

        result.ExtraTargetOrders.ShouldBe(["ORD-2025-L0099"]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void ASoftDeletedTargetOrderOfALiveLegacyOrderDiffers()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Deleted = true };

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldBe(["Deleted state"]);
    }

    [Fact]
    public void ANonFixedTargetDiscountDiffers()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Discounts = [new CspsDiscount(false, 100m, ReconcileTestSides.Staff)] };

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldContain("Discount kind");
    }

    [Fact]
    public void TheNumberYearFollowsTheManilaDateAtTheNewYear()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[0].OrderDate = new DateTime(2025, 12, 31, 17, 0, 0, DateTimeKind.Unspecified);
        snapshot.Csps[0] = snapshot.Csps[0] with { Number = "ORD-2026-L0001", OrderDate = new DateOnly(2026, 1, 1) };
        // Order 1 is now later than every part of it, and order 2 no longer shares its stored time.
        var moved = new DateTimeOffset(2025, 12, 31, 17, 0, 0, TimeSpan.Zero);
        snapshot.Stamp(0, moved, moved);
        snapshot.Stamp(1, new DateTimeOffset(2025, 3, 4, 2, 30, 0, TimeSpan.Zero), snapshot.Csps[1].StatusChangedAtUtc);

        var result = snapshot.Compare();

        result.Orders[0].Number.ShouldBe("ORD-2026-L0001");
        result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, result.Unexplained));
    }

    [Fact]
    public void AnOrderWithTheWrongYearInItsNumberIsMissingAndExtra()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Csps[0] = snapshot.Csps[0] with { Number = "ORD-2024-L0001" };

        var result = snapshot.Compare();

        result.Orders[0].Differences.ShouldBe(["Missing in the target"]);
        result.ExtraTargetOrders.ShouldBe(["ORD-2024-L0001"]);
    }

    [Fact]
    public void ALegacyOrderWithNoDateHasNoNumberAndIsMissing()
    {
        var snapshot = ReconcileTestSides.Clean();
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
        var snapshot = ReconcileTestSides.Clean();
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
        var snapshot = ReconcileTestSides.Clean();
        var other = new Guid("22222222-2222-2222-2222-222222222222");
        snapshot.Csps[0] = snapshot.Csps[0] with { Payments = [new CspsPayment(800m, ReconcileTestSides.Staff, ReconcileTestSides.Staff)] };
        snapshot.Csps[1] = snapshot.Csps[1] with { Payments = [new CspsPayment(100m, LegacyHolder.Id, ReconcileTestSides.Staff)], Expenses = [new CspsOrderExpense(55.25m, other, ReconcileTestSides.Staff)] };
        snapshot.Company[0] = snapshot.Company[0] with { PaidByUserId = ReconcileTestSides.Staff };

        var result = snapshot.Compare();
        var money = result.PersonMoney;

        money.Select(static person => (person.UserId, person.Received, person.Paid, person.Change)).ToList()
            .ShouldBe([(ReconcileTestSides.Staff, 800m, 120m, 680m), (other, 0m, 55.25m, -55.25m)], ignoreOrder: true);
        // No old user is matched to either account, so none of their money comes from the old data.
        result.Unexplained.Count(static line => line is { Area: "Money on hand", Subject: "one account with no old user" }).ShouldBe(2);
    }

    [Fact]
    public void RoundingIsCountedPerEntityWithTheChangedLegacyIds()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Items[0].Price = 150.0000m;
        snapshot.Items[1].Price = 40.0050m;
        snapshot.Payments[2].Amount = 100.0000m;

        var result = snapshot.Compare();

        var items = result.Rounding.Single(static line => line.Entity == ReconcileEntity.OrderItems);
        (items.Normalized, items.Changed).ShouldBe((1, 1));
        items.ChangedLegacyIds.ShouldBe([2]);
        var payments = result.Rounding.Single(static line => line.Entity == ReconcileEntity.Payments);
        (payments.Normalized, payments.Changed, payments.ChangedLegacyIds.Count).ShouldBe((1, 0, 0));
        result.Rounding.Select(static line => line.Entity).ShouldBe([ReconcileEntity.OrderItems, ReconcileEntity.Payments, ReconcileEntity.Discounts, ReconcileEntity.OrderExpenses, ReconcileEntity.CompanyExpenses, ReconcileEntity.Transfers]);
    }

    [Fact]
    public void RoundingOfTheTransfersIsCountedAndPrintedWithTheChangedLegacyIds()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.Transfers[0].TransferAmount = 500.0000m;
        sides.Transfers[1].TransferAmount += 0.0010m;

        var result = sides.Compare();

        var line = result.Rounding.Single(static line => line.Entity == ReconcileEntity.Transfers);
        (line.Normalized, line.Changed).ShouldBe((1, 1));
        line.ChangedLegacyIds.ShouldBe([sides.Transfers[1].MoneyTransfersId]);
        result.SummaryLines().ShouldContain($"Rounding to two decimals, {ReconcileEntity.Transfers.ToLowerInvariant()}: 1 normalized, 1 changed.");
        sides.Rows().Transformed.ShouldContain(row => row.Entity == ReconcileEntity.Transfers && row.LegacyId == sides.Transfers[1].MoneyTransfersId);
    }

    [Fact]
    public void ARowTheTargetDoesNotHoldBecauseTheImportRefusedItIsUnexplained()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[1].IsDeleted = true;
        snapshot.Csps.RemoveAt(1);

        var result = snapshot.Compare();

        result.Passed.ShouldBeFalse();
        result.Unexplained.ShouldContain(static line => line.Subject == ReconcileEntity.Orders);
    }

    [Fact]
    public void AnOrderOutsideTheMostCarriedTypeIsUnexplainedAndATieGoesToTheLowestId()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[1].OrderTypeId = 2;

        var result = snapshot.Compare();

        result.Unexplained.ShouldContain(new UnexplainedLine(ReconcileArea.OrderTypes, "legacy order 2", "uses an order type the import leaves out"));
        result.Unexplained.Count(static line => line.Area == ReconcileArea.OrderTypes).ShouldBe(1);
        result.Entities.Single(static line => line.Entity == ReconcileEntity.OrderTypes).Unexplained.ShouldBe(0);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void TheTypeTheMostOrdersCarryIsTheUsedOneAndTheOthersAreTheUnusedClass()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[0].OrderTypeId = 2;
        snapshot.Orders[1].OrderTypeId = 2;

        var result = snapshot.Compare();

        Reconciler.UsedOrderType(snapshot.BuildLegacy()).ShouldBe(2);
        result.Unexplained.ShouldNotContain(static line => line.Area == ReconcileArea.OrderTypes);
        snapshot.Rows().Skipped.Where(static row => row.Class == ExplainedClasses.UnusedOrderType).Select(static row => row.LegacyId).ShouldBe([1]);
    }

    [Fact]
    public void AnOrderWithNoTypeOrAnUnknownTypeIsUnexplained()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.Orders[0].OrderTypeId = null;
        snapshot.Orders[1].OrderTypeId = 9;

        var subjects = snapshot.Compare().Unexplained.Where(static line => line.Area == ReconcileArea.OrderTypes).Select(static line => line.Subject).ToList();

        subjects.ShouldBe(["legacy order 1", "legacy order 2"]);
    }

    [Fact]
    public void WithNoOrderTypeRowEveryOrderIsUnexplainedAndNoTypeIsUsed()
    {
        var snapshot = ReconcileTestSides.Clean();
        snapshot.OrderTypeIds.Clear();

        var result = snapshot.Compare();

        Reconciler.UsedOrderType(snapshot.BuildLegacy()).ShouldBeNull();
        result.Unexplained.Count(static line => line.Area == ReconcileArea.OrderTypes).ShouldBe(2);
    }


    [Fact]
    public void TheSummaryHoldsCountsAndPassOrFailOnly()
    {
        var snapshot = ReconcileTestSides.Clean();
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

    /// <summary>A test-only context over the full legacy model that can save.</summary>
    private sealed class LegacyEditor(DbContextOptions<LegacyEditor> options) : DbContext(options)
    {
        public static LegacyEditor Open(string connectionString) => new(new DbContextOptionsBuilder<LegacyEditor>().UseSqlServer(connectionString).Options);

        protected override void OnModelCreating(ModelBuilder modelBuilder) => LegacyFullModel.Configure(modelBuilder);
    }
}
