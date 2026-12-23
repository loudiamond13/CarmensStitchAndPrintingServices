using Csps.Domain.Expenses;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Reports;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The order's date and status, and every item, payment, discount and order expense as a whole row (16 D-132): a changed value fails the result even
/// when every count and sum still agrees, and so do two values swapped between rows.
/// </summary>
public sealed class ReconcileOrderRowTests
{
    private const string FirstOrder = "ORD-2025-L0001";
    private const string SecondOrder = "ORD-2025-L0002";

    [Fact]
    public void SidesThatAgreeHaveNoRowLine() => Lines(ReconcileTestSides.Clean()).ShouldBeEmpty();

    [Fact]
    public void BothOutputsSayHowManyOrdersTheRowCheckComparedAndHowManyDiffer()
    {
        var sides = ReconcileTestSides.Clean();
        ShouldSay(sides, "Order rows: 2 orders compared, 0 differ.");

        sides.Csps[0] = sides.Csps[0] with { OrderDate = new DateOnly(2025, 3, 5), Status = OrderStatus.Pending };
        ShouldSay(sides, "Order rows: 2 orders compared, 1 differ.");

        sides.Csps.RemoveAt(1);
        ShouldSay(sides, "Order rows: 1 orders compared, 1 differ.");
    }

    private static void ShouldSay(ReconcileTestSides sides, string sentence)
    {
        sides.Compare().SummaryLines().ShouldContain(sentence);
        CommittedSummary.Render(sides.Compare(), sides.Rows(), "x", "y").Split('\n').ShouldContain(sentence);
    }

    [Fact]
    public void AMovedOrderDateIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { OrderDate = new DateOnly(2025, 3, 5) };

        ShouldFailWith(sides, FirstOrder, "order date differs");
    }

    [Fact]
    public void TheOrderDateIsTheManilaDateOfTheLegacyTime()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].OrderDate = new DateTime(2025, 3, 4, 16, 0, 0, DateTimeKind.Unspecified);

        ShouldFailWith(sides, FirstOrder, "order date differs");
        sides.Csps[0] = sides.Csps[0] with { OrderDate = new DateOnly(2025, 3, 5) };
        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Open", OrderStatus.Pending)]
    [InlineData("In Progress", OrderStatus.InProduction)]
    [InlineData(" completed ", OrderStatus.Completed)]
    public void EachLegacyStatusHasItsOneCspsStatus(string name, OrderStatus expected)
    {
        foreach (var stored in Enum.GetValues<OrderStatus>())
        {
            var sides = ReconcileTestSides.Clean();
            sides.Statuses[2].StatusName = name;
            sides.Csps[0] = sides.Csps[0] with { Status = stored };

            Lines(sides).Select(static line => line.Reason).ShouldBe(stored == expected ? [] : ["order status differs"]);
        }
    }

    [Theory]
    [InlineData("Paused", 3)]
    [InlineData(null, 3)]
    [InlineData("Completed", 9)]
    [InlineData("Completed", null)]
    public void AnUnknownLegacyStatusIsUnexplained(string? name, int? statusId)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Statuses[2].StatusName = name;
        sides.Orders[0].StatusId = statusId;

        ShouldFailWith(sides, FirstOrder, "order status differs");
    }

    [Fact]
    public void AStatusThatWasNotReadIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Status = null };

        ShouldFailWith(sides, FirstOrder, "order status differs");
    }

    [Fact]
    public void AnItemWithAnotherQuantityAndPriceButTheSameTotalIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        var items = sides.Csps[0].Items;
        sides.Csps[0] = sides.Csps[0] with { Items = [items[0] with { Quantity = 15, UnitPrice = 100m }, items[1]] };

        ShouldFailWith(sides, FirstOrder, "item rows differ: quantity, price");
        sides.Compare().Orders.ShouldAllBe(static row => row.Matches);
    }

    [Fact]
    public void ValuesSwappedBetweenTwoItemsAreUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        var items = sides.Csps[0].Items;
        sides.Csps[0] = sides.Csps[0] with { Items = [items[0] with { Description = "Cap" }, items[1] with { Description = "Polo" }] };

        ShouldFailWith(sides, FirstOrder, "item rows differ: values are on other rows");
    }

    [Theory]
    [InlineData("date", "payment rows differ: date")]
    [InlineData("method", "payment rows differ: method")]
    [InlineData("reference", "payment rows differ: reference")]
    [InlineData("blankReference", "payment rows differ: reference")]
    [InlineData("amount", "payment rows differ: amount")]
    public void AChangedPaymentFieldIsUnexplained(string field, string reason)
    {
        var sides = ReconcileTestSides.Clean();
        var payment = sides.Csps[0].Payments[0];
        sides.Csps[0] = sides.Csps[0] with
        {
            Payments =
            [
                field switch
                {
                    "date" => payment with { PaymentDate = payment.PaymentDate.AddDays(1) },
                    "method" => payment with { MethodId = OrderListSeed.PaymentMethods.First(static row => row.Name != "Cash").Id },
                    "reference" => payment with { Reference = "x" },
                    "blankReference" => payment with { Reference = string.Empty },
                    _ => payment with { Amount = 801m },
                },
            ],
        };

        ShouldFailWith(sides, FirstOrder, reason);
    }

    [Theory]
    [InlineData("date", "order expense rows differ: date")]
    [InlineData("category", "order expense rows differ: category")]
    [InlineData("amount", "order expense rows differ: amount")]
    public void AChangedOrderExpenseFieldIsUnexplained(string field, string reason)
    {
        var sides = ReconcileTestSides.Clean();
        var expense = sides.Csps[1].Expenses[0];
        sides.Csps[1] = sides.Csps[1] with
        {
            Expenses =
            [
                field switch
                {
                    "date" => expense with { ExpenseDate = expense.ExpenseDate.AddDays(-1) },
                    "category" => expense with { CategoryId = OrderListSeed.OrderExpenseCategories.First(static row => row.Id != OrderExpenseCategory.OthersId).Id },
                    _ => expense with { Amount = 55.26m },
                },
            ],
        };

        ShouldFailWith(sides, SecondOrder, reason);
    }

    [Theory]
    [InlineData(50, 100, "discount rows differ: values are on other rows")]
    [InlineData(75, 75, "discount rows differ: amount")]
    public void DiscountAmountsMovedBetweenTwoDiscountsAreUnexplained(int first, int second, string reason)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Discounts[0].Amount = 100m;
        sides.Discounts.Add(new FullDiscountsRow { OrderDiscountId = 3, OrderId = 1, Description = "Early", Amount = 50m });
        sides.Orders[0].TotalDiscount = 150m;
        var discount = sides.Csps[0].Discounts[0];

        sides.Csps[0] = sides.Csps[0] with { Discounts = [discount, discount with { Value = 50m, Reason = "Early" }] };
        Lines(sides).ShouldBeEmpty();

        sides.Csps[0] = sides.Csps[0] with { Discounts = [discount with { Value = first }, discount with { Value = second, Reason = "Early" }] };
        ShouldFailWith(sides, FirstOrder, reason);
    }

    [Fact]
    public void ValuesOnOtherRowsAreReportedEvenWhenATextDiffersToo()
    {
        var sides = ReconcileTestSides.Clean();
        var items = sides.Csps[0].Items;
        sides.Csps[0] = sides.Csps[0] with { Items = [items[0] with { UnitPrice = 40m, Description = "Pole" }, items[1] with { UnitPrice = 150m }] };

        ShouldFailWith(sides, FirstOrder, "item rows differ: values are on other rows, text");
    }

    [Fact]
    public void TheStoredReferenceIsAmongTheValuesTheCommittedSummaryMustNotHold()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Payments = [sides.Csps[0].Payments[0] with { Reference = "REF-77" }] };

        sides.BuildCsps().ReadValues().ShouldContain("REF-77");
    }

    [Fact]
    public void ALegacyExpenseWithNoDateIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Expenses[1].SpentDate = null;

        ShouldFailWith(sides, FirstOrder, "order expense rows differ: date");
    }

    [Fact]
    public void AMissingOrExtraRowIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Payments = [], Items = [.. sides.Csps[0].Items, sides.Csps[0].Items[0]] };

        Lines(sides).Select(static line => (line.Subject, line.Reason)).ShouldBe(
            [(FirstOrder, "item rows differ: quantity, price, text"), (FirstOrder, "payment rows differ: date, amount, method, reference, text")]);
    }

    [Fact]
    public void ADifferenceInTextOnlyIsLeftToTheTextArea()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Items = [sides.Csps[0].Items[0] with { Description = "Pole" }, sides.Csps[0].Items[1]] };

        Lines(sides).ShouldBeEmpty();
        sides.Compare().Passed.ShouldBeFalse();
    }

    [Fact]
    public void ARemovedPaymentAndACompanyExpenseAreNotOrderRows()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Payments[1].PaymentDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        sides.Expenses[0].SpentDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderMissingInTheTargetAddsNoRowLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps.RemoveAt(1);

        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public async Task ARealImportPassesAndEachStoredFieldMovedAfterItFails()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            (await ReconcileAsync(harness)).ExitCode.ShouldBe(ReconcileCommand.Passed);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var otherMethod = OrderListSeed.PaymentMethods.First(static row => row.Name != "Cash").Id;
                await context.Set<Order>().ExecuteUpdateAsync(static set => set.SetProperty(static row => row.OrderDate, static row => row.OrderDate.AddDays(1)), token);
                await context.Set<OrderPayment>().ExecuteUpdateAsync(set => set.SetProperty(static row => row.PaymentDate, static row => row.PaymentDate.AddDays(1)).SetProperty(static row => row.PaymentMethodId, otherMethod).SetProperty(static row => row.Reference, "x"), token);
                await context.Set<OrderExpense>().ExecuteUpdateAsync(static set => set.SetProperty(static row => row.ExpenseDate, static row => row.ExpenseDate.AddDays(1)), token);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.ShouldAllBe(static line => line.Area == ReconcileArea.OrderRows);
            outcome.Result.Unexplained.Select(static line => line.Reason).Distinct().Order(StringComparer.Ordinal).ShouldBe(
                ["order date differs", "order expense rows differ: date", "payment rows differ: date, method, reference"]);
        }
    }

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness) =>
        ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken);

    private static List<UnexplainedLine> Lines(ReconcileTestSides sides) =>
        [.. sides.Compare().Unexplained.Where(static line => line.Area == ReconcileArea.OrderRows)];

    private static void ShouldFailWith(ReconcileTestSides sides, string order, string reason)
    {
        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.OrderRows, order, reason)]);
        sides.Compare().Passed.ShouldBeFalse();
    }
}
