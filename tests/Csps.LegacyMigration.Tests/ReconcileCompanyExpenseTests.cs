using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// Company expenses are compared row by row on amount, date and category (16 D-57), and a target order number that holds the legacy marker but
/// is not a valid legacy number counts as an extra order (16 D-68).
/// </summary>
public sealed class ReconcileCompanyExpenseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AMovedCompanyExpenseDateFailsTheReconcileWithTheCountAndSumUnchanged()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var clean = new ReportTempFolder();
            (await ReconcileAsync(harness, clean)).ExitCode.ShouldBe(ReconcileCommand.Passed);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var moved = await context.CompanyExpenses.ExecuteUpdateAsync(
                    static setters => setters.SetProperty(static expense => expense.ExpenseDate, static expense => expense.ExpenseDate.AddDays(1)),
                    TestContext.Current.CancellationToken);
                moved.ShouldBe(1);
            }

            using var folder = new ReportTempFolder();
            var outcome = await ReconcileAsync(harness, folder);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            var expected = new UnexplainedLine(ReconcileArea.CompanyExpenses, $"Company expense {FakeLegacyRestore.CompanyExpenseId}", "date differs");
            outcome.Result.Unexplained.ShouldBe([expected]);
            outcome.Result.Sums.ShouldAllBe(static sum => sum.Matches);
            outcome.Result.Entities.ShouldAllBe(static line => line.Unexplained == 0);

            var report = await folder.ReadPrivateAsync();
            ReportTempFolder.Section(report, "Rejected").ShouldContain($"| Company expenses | Company expense {FakeLegacyRestore.CompanyExpenseId} | date differs |");

            var summary = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
            ReportTempFolder.Section(summary, "Rejected by area").ShouldContain("| Company expenses | 1 |");
            summary.ShouldNotContain($"Company expense {FakeLegacyRestore.CompanyExpenseId}");
            summary.ShouldNotContain("2025-03");
            summary.ShouldNotContain("₱");
        }
    }

    [Fact]
    public async Task AnImportedOrderNumberThatIsNotAValidLegacyNumberFailsTheReconcile()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var renamed = await context.Orders.Where(static order => order.Number == "ORD-2025-L0003")
                    .ExecuteUpdateAsync(static setters => setters.SetProperty(static order => order.Number, "ORD-2025-L03"), TestContext.Current.CancellationToken);
                renamed.ShouldBe(1);
            }

            using var folder = new ReportTempFolder();
            var outcome = await ReconcileAsync(harness, folder);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.ExtraTargetOrders.ShouldBe(["ORD-2025-L03"]);
            outcome.Result.Unexplained.ShouldContain(new UnexplainedLine(ReconcileArea.ExtraOrders, "ORD-2025-L03", "no legacy order has this number"));
            outcome.Result.Orders.Single(static row => row.LegacyId == FakeLegacyRestore.OpenOrderId).Differences.ShouldContain("Missing in the target");
        }
    }

    [Fact]
    public void CleanSnapshotsHaveNoCompanyExpenseLine() => Lines(ReconcileTestSides.Clean()).ShouldBeEmpty();

    [Fact]
    public void AStoredAmountThatDiffersReadsAmountDiffers()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company[0] = sides.Company[0] with { Amount = 121m };

        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 1", "amount differs")]);
    }

    [Fact]
    public void AStoredCategoryOtherThanOthersReadsCategoryDiffers()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company[0] = sides.Company[0] with { CategoryId = Guid.NewGuid() };

        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 1", "category differs")]);
    }

    [Fact]
    public void TwoDifferencesOnOneRowAreJoinedWithACommaAndASpace()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company[0] = sides.Company[0] with { Amount = 5m, ExpenseDate = new DateOnly(2025, 3, 6) };

        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 1", "amount differs, date differs")]);
    }

    [Fact]
    public void TwoRowsThatSwapTheirAmountsKeepTheSumAndGiveTwoLines()
    {
        var sides = ReconcileTestSides.Clean();
        var date = new DateTime(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);
        sides.Expenses.Add(new FullExpensesRow { ExpenseId = 4, IsCompanyExpenses = true, Amount = 30m, SpentDate = date });
        sides.Company.Add(new CspsCompanyExpense(4, 30m, LegacyHolder.Id, ReconcileTestSides.Staff, new DateOnly(2025, 3, 4), ExpenseCategory.OthersId));
        sides.Company[0] = sides.Company[0] with { Amount = 30m };
        sides.Company[1] = sides.Company[1] with { Amount = 120m };

        var result = sides.Compare();

        result.Sums.ShouldAllBe(static sum => sum.Matches);
        Lines(sides).ShouldBe(
            [
                new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 1", "amount differs"),
                new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 4", "amount differs"),
            ]);
    }

    [Fact]
    public void ALegacyIdWithNoTargetRowReadsMissingInTheTarget()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company.Clear();

        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 1", "missing in the target")]);
    }

    [Fact]
    public void ATargetIdWithNoLegacyCompanyExpenseIsListedAsHavingNoLegacyTwin()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company.Add(sides.Company[0] with { LegacyId = 77 });

        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 77", "no legacy company expense has this id")]);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void ASpentDateAt1700UtcExpectsTheNextManilaDay(int storedDay, bool clean)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Expenses[0].SpentDate = new DateTime(2025, 3, 4, 17, 0, 0, DateTimeKind.Unspecified);
        sides.Company[0] = sides.Company[0] with { ExpenseDate = new DateOnly(2025, 3, storedDay) };

        Lines(sides).Count.ShouldBe(clean ? 0 : 1);
    }

    [Fact]
    public void AnUnsetStoredDateAndCategoryAreComparedAndDiffer()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company[0] = new CspsCompanyExpense(1, 120m, LegacyHolder.Id, ReconcileTestSides.Staff);

        Lines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.CompanyExpenses, "Company expense 1", "date differs, category differs")]);
    }

    [Fact]
    public void AMalformedLegacyStyleNumberIsAnExtraOrderAndItsLegacyOrderIsMissing()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps.RemoveAt(1);
        sides.MalformedLegacyNumbers.Add("ORD-2025-L02");

        var result = sides.Compare();

        result.ExtraTargetOrders.ShouldBe(["ORD-2025-L02"]);
        result.Unexplained.ShouldContain(new UnexplainedLine(ReconcileArea.ExtraOrders, "ORD-2025-L02", "no legacy order has this number"));
        result.Orders[1].Differences.ShouldBe(["Missing in the target"]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void TheAreaNamesAreTheOnesTheReportsAlreadyPrint()
    {
        ReconcileArea.All.ShouldBe(["Counts", "Sums", "Order figures", "Extra orders", "Attribution", "Company expenses", "Text", "Order types", "Order rows", "People and times", "Money transfers", "Money on hand"]);
    }

    private static List<UnexplainedLine> Lines(ReconcileTestSides sides) =>
        [.. sides.Compare().Unexplained.Where(static line => line.Area == ReconcileArea.CompanyExpenses)];

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness, ReportTempFolder folder) =>
        ReconcileCommand.RunAsync(folder.RequestFor(harness.Restore.ConnectionString, harness.Target.ConnectionString, Now), TestContext.Current.CancellationToken);
}
