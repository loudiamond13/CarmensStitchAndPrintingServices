using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Domain.Identity;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-33 and D-36: the check works out each person's money on hand from the old data and compares it with CSPS. Made-up people only.</summary>
public sealed class ReconcileMoneyOnHandTests
{
    private const string Area = "Money on hand";
    private const string Matched = "one matched person";
    private const string NotMatched = "one account with no old user";

    private static readonly Guid Ada = ReconcileTestSides.Ada;
    private static readonly Guid Bea = ReconcileTestSides.Bea;

    // Each kind of record, given to the other person in CSPS, and the figures that then differ for both.
    private static readonly Dictionary<string, (string Figures, Action<ReconcileTestSides> Move)> Moves = new(StringComparer.Ordinal)
    {
        ["payment"] = ("received differs", static sides => sides.Csps[0] = sides.Csps[0] with { Payments = [sides.Csps[0].Payments[0] with { ReceivedByUserId = Bea }] }),
        ["order expense"] = ("paid differs", static sides => sides.Csps[0] = sides.Csps[0] with { Expenses = [sides.Csps[0].Expenses[0] with { PaidByUserId = Ada }] }),
        ["company expense"] = ("paid differs", static sides => sides.Company[0] = sides.Company[0] with { PaidByUserId = Bea }),
        ["transfer"] = ("transfers in, transfers out differ", static sides => sides.CspsTransfers[1] = sides.CspsTransfers[1] with { FromUserId = Ada, ToUserId = Bea }),
    };

    public static TheoryData<string> Kinds => [.. Moves.Keys];

    [Fact]
    public void EachFigureAndTheChangeAreTheOnesWorkedOutByHand()
    {
        var result = WithMoney().Compare();

        result.Unexplained.ShouldBeEmpty();
        // Ada received 800.00, paid the rent of 120.00, got 125.50 and sent 500.00 twice: 800 - 120 + 125.50 - 1000.
        // Bea received 100.00, paid the thread of 200.00, got 500.00 twice and sent 125.50: 100 - 200 + 1000 - 125.50.
        Figures(result).ShouldBe([(Ada, 800m, 120m, 125.5m, 1000m, -194.5m), (Bea, 100m, 200m, 1000m, 125.5m, 774.5m)]);
        result.SummaryLines().ShouldContain("Money on hand: 2 people compared, 0 differences.");
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ARecordGivenToTheOtherPersonFailsForBoth(string kind)
    {
        var sides = WithMoney();
        var (figures, move) = Moves[kind];
        move(sides);

        var outcome = ReconcileCommand.Finish(new ReconcileRequest(string.Empty, string.Empty, null, null), sides.BuildLegacy(), sides.BuildCsps());

        outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
        var line = new UnexplainedLine(Area, Matched, $"money on hand: {figures}");
        Lines(outcome.Result).ShouldBe([line, line]);
        outcome.Result.SummaryLines().ShouldContain("Money on hand: 2 people compared, 2 differences.");
    }

    [Fact]
    public void TwoWrongFiguresThatCancelOutStillFail()
    {
        var sides = WithMoney();
        sides.Csps[0] = sides.Csps[0] with { Payments = [sides.Csps[0].Payments[0] with { Amount = 810m }] };
        sides.Company[0] = sides.Company[0] with { Amount = 130m };

        var result = sides.Compare();

        Lines(result).ShouldBe([new UnexplainedLine(Area, Matched, "money on hand: received, paid differ")]);
        result.PersonMoney.Single(static person => person.UserId == Ada).Change.ShouldBe(-194.5m);
    }

    [Fact]
    public void MoneyGivenToAnAccountWithNoOldUserFails()
    {
        var sides = WithMoney();
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { ToUserId = ReconcileTestSides.Staff };

        var result = sides.Compare();

        Lines(result).ShouldBe(
            [
                new UnexplainedLine(Area, Matched, "money on hand: transfers in differs"),
                new UnexplainedLine(Area, NotMatched, "money on hand: transfers in differs"),
            ],
            ignoreOrder: true);
        result.PersonMoney.Select(static person => person.UserId).ShouldBe([ReconcileTestSides.Staff, Ada, Bea], ignoreOrder: true);
    }

    // The old payment of 400.00 to Ada is a removed one, so WithMoney already holds that side of it.
    [Fact]
    public void ARemovedPaymentOrTransferDoesNotCountOnEitherSide()
    {
        var sides = WithMoney();
        sides.Payments[0].IsDeleted = true;
        sides.Csps[0] = sides.Csps[0] with { Payments = [] };
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { Deleted = true };

        var result = sides.Compare();

        Figures(result).ShouldBe([(Ada, 0m, 120m, 0m, 1000m, -1120m), (Bea, 100m, 200m, 1000m, 0m, 900m)]);
        // The old system has no removed transfer, so the missing 125.50 is a difference for both.
        Lines(result).Select(static line => line.Reason).ShouldBe(["money on hand: transfers in differs", "money on hand: transfers out differs"], ignoreOrder: true);
    }

    [Fact]
    public void TheMoneyOfADeletedOrderDoesNotCountOnEitherSide()
    {
        var sides = WithMoney();
        sides.Orders[0].IsDeleted = true;
        sides.Csps[0] = sides.Csps[0] with { Deleted = true };

        var result = sides.Compare();

        Lines(result).ShouldBeEmpty();
        Figures(result).ShouldBe([(Ada, 0m, 120m, 125.5m, 1000m, -994.5m), (Bea, 100m, 0m, 1000m, 125.5m, 974.5m)]);
    }

    [Fact]
    public void AMatchedPersonWithNoRecordIsListedWithZeros()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.Transfers.Clear();
        sides.CspsTransfers.Clear();

        var result = sides.Compare();

        Figures(result).ShouldBe([(Ada, 0m, 0m, 0m, 0m, 0m), (Bea, 0m, 0m, 0m, 0m, 0m)]);
        result.SummaryLines().ShouldContain("Money on hand: 2 people compared, 0 differences.");
    }

    // The ink of 55.25 was paid by an old user with no account.
    [Fact]
    public void RecordsOfSomeoneWithoutAnAccountAreNotListedAndAreNotADifference()
    {
        var result = WithMoney().Compare();

        result.PersonMoney.Select(static person => person.UserId).ShouldBe([Ada, Bea]);
        Lines(result).ShouldBeEmpty();
    }

    // The import makes no refund, and the figures of the check leave them out, so each one is a difference by itself.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EachRefundOnAnImportedOrderIsADifference(bool deleted)
    {
        var sides = WithMoney();
        sides.Orders[0].IsDeleted = deleted;
        sides.Csps[0] = sides.Csps[0] with { RefundCount = 2, Deleted = deleted };

        var outcome = ReconcileCommand.Finish(new ReconcileRequest(string.Empty, string.Empty, null, null), sides.BuildLegacy(), sides.BuildCsps());

        outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
        var line = new UnexplainedLine(Area, sides.Csps[0].Number, "money on hand: a refund was handed back");
        Lines(outcome.Result).ShouldBe([line, line]);
        outcome.Result.SummaryLines().ShouldContain("Money on hand: 2 people compared, 2 differences.");
    }

    [Fact]
    public async Task ARefundMadeInTheAppFailsTheCheckWithNoNameOrAmountShown()
    {
        var (harness, _, second) = await ImportedAsync();
        await using (harness)
        {
            await RefundAsync(harness, second, 321.09m);

            var run = await harness.ReconcileAsync();

            run.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            run.Output.ShouldContain("Money on hand: 2 people compared, 1 differences.");
            var summary = await File.ReadAllTextAsync(harness.SummaryPath, TestContext.Current.CancellationToken);
            ReportTempFolder.Section(summary, "Rejected by area").ShouldContain("| Money on hand | 1 |");
            foreach (var text in new[] { run.Output, run.Error, summary })
            {
                text.ShouldNotContain("321.09");
                text.ShouldNotContain("ORD-2025");
                text.ShouldNotContain("Handed back in the test");
            }
        }
    }

    [Fact]
    public async Task AfterARealImportTheFiguresAreTheOnesTheAppShows()
    {
        var (harness, first, second) = await ImportedAsync();
        await using (harness)
        {
            var result = await ReconcileAsync(harness);

            result.Unexplained.ShouldBeEmpty();
            Figures(result).ShouldBe(await AppFiguresAsync(harness, first, second));
            Figures(result).ShouldBe([(first, 0m, 120m, 125.5m, 500m, -494.5m), (second, 800m, 200m, 500m, 125.5m, 974.5m)], ignoreOrder: true);
            result.SummaryLines().ShouldContain("Money on hand: 2 people compared, 0 differences.");
        }
    }

    [Fact]
    public async Task AfterDeletesInTheTargetTheFiguresAreStillTheOnesTheAppShowsAndTheCheckFails()
    {
        var (harness, first, second) = await ImportedAsync();
        await using (harness)
        {
            await DeleteRecordsAsync(harness);

            var result = await ReconcileAsync(harness);

            Figures(result).ShouldBe(await AppFiguresAsync(harness, first, second));
            Figures(result).ShouldBe([(first, 0m, 0m, 0m, 500m, -500m), (second, 0m, 0m, 500m, 0m, 500m)], ignoreOrder: true);
            Lines(result).Select(static line => line.Reason).ShouldBe(["money on hand: paid, transfers in differ", "money on hand: received, paid, transfers out differ"], ignoreOrder: true);
        }
    }

    // The two people of the transfers, with a payment, an order expense or a company expense each. The old payment that was removed was Ada's too.
    internal static ReconcileTestSides WithMoney()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.Payments[0].PaidTo = "ada.user";
        sides.Payments[1].PaidTo = "ada.user";
        sides.Payments[2].PaidTo = "Bea Beta";
        sides.Expenses[0].PaidBy = "ada.user";
        sides.Expenses[1].PaidBy = "BEA.USER";
        sides.Expenses[2].PaidBy = "cal.user";
        sides.Users.Add(new FullAspNetUsersRow { Id = "U3", UserName = "cal.user", FirstName = "Cal", LastName = "Gamma" });
        var first = sides.Csps[0];
        sides.Csps[0] = first with
        {
            Payments = [first.Payments[0] with { ReceivedByUserId = Ada }],
            Expenses = [first.Expenses[0] with { PaidByUserId = Bea }],
            Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00", "Ada Alpha") + "\n" + ReconcileTestSides.DiscountLine("Club"),
        };
        var second = sides.Csps[1];
        sides.Csps[1] = second with { Payments = [second.Payments[0] with { ReceivedByUserId = Bea }] };
        sides.Company[0] = sides.Company[0] with { PaidByUserId = Ada };
        return sides;
    }

    private static List<UnexplainedLine> Lines(ReconciliationResult result) => [.. result.Unexplained.Where(static line => line.Area == Area)];

    private static List<(Guid UserId, decimal Received, decimal Paid, decimal In, decimal Out, decimal Change)> Figures(ReconciliationResult result) =>
        [.. result.PersonMoney.Select(static person => (person.UserId, person.Received, person.Paid, person.TransfersIn, person.TransfersOut, person.Change))];

    // The app's own reader, in the order of the ids, as the check lists them.
    private static async Task<List<(Guid UserId, decimal Received, decimal Paid, decimal In, decimal Out, decimal Change)>> AppFiguresAsync(ToolHarness harness, params Guid[] people)
    {
        var provider = MigrationHost.Build(harness.Target.ConnectionString, TimeProvider.System, "test", dryRun: true);
        await using (provider.ConfigureAwait(false))
        {
            await using var scope = provider.CreateAsyncScope();
            var sums = await scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>().GetSumsAsync(people, TestContext.Current.CancellationToken);
            return [.. sums.OrderBy(static row => row.UserId).Select(static row => (row.UserId, row.Received, row.OrderExpensesPaid + row.CompanyExpensesPaid, row.TransfersIn, row.TransfersOut, row.Balance()))];
        }
    }

    // Deletes order 1, the company expense and the second transfer, as staff would on the site.
    private static async Task DeleteRecordsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var at = new DateTimeOffset(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var orders = await context.Orders.Where(static row => row.Number == "ORD-2025-L0001").ExecuteUpdateAsync(
                set => set.SetProperty(static row => row.DeletedAtUtc, at).SetProperty(static row => row.DeletedById, LegacyHolder.Id), token);
            var expenses = await context.CompanyExpenses.ExecuteUpdateAsync(
                set => set.SetProperty(static row => row.DeletedAtUtc, at).SetProperty(static row => row.DeletedById, LegacyHolder.Id), token);
            var transfers = await context.MoneyTransfers.Where(static row => row.Amount == 125.5m).ExecuteUpdateAsync(
                set => set.SetProperty(static row => row.DeletedAtUtc, at).SetProperty(static row => row.DeletedById, LegacyHolder.Id), token);
            (orders, expenses, transfers).ShouldBe((1, 1, 1));
        }
    }

    // Cancels the paid order and hands some of its money back, through the order itself.
    private static async Task RefundAsync(ToolHarness harness, Guid person, decimal amount)
    {
        var token = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var order = await context.Orders.Include(static row => row.Items).Include(static row => row.Payments).Include(static row => row.Discounts).Include(static row => row.Expenses).Include(static row => row.Refunds).Include(static row => row.StatusChanges)
                .AsSplitQuery().SingleAsync(static row => row.Number == "ORD-2025-L0001", token);
            order.ChangeStatus(OrderStatus.Pending, person, now.AddMinutes(-1));
            order.ChangeStatus(OrderStatus.Cancelled, person, now).IsSuccess.ShouldBeTrue();
            order.AddRefund(new NewOrderRefund(new DateOnly(2026, 1, 2), amount, "Handed back in the test", person), new DateOnly(2026, 1, 2), now).IsSuccess.ShouldBeTrue();
            await context.SaveChangesAsync(token);
        }
    }

    private static async Task<(ToolHarness Harness, Guid First, Guid Second)> ImportedAsync()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        var first = await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
        var second = await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
        var run = await harness.ImportAsync();
        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        return (harness, first, second);
    }

    private static async Task<ReconciliationResult> ReconcileAsync(ToolHarness harness) =>
        (await ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken)).Result;
}
