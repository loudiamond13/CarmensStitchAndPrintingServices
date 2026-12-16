using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Mapping;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The unfinished-order list and the totals counts on the fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class UnfinishedOrdersTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 29, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 10, 29);

    [Fact]
    public async Task TheInProgressAndOpenOrdersAreListedByLegacyIdWithTheirComputedBalance()
    {
        var result = await BuildAsync(static (_, _) => Task.CompletedTask);

        result.Rows.Select(static row => row.LegacyId).ShouldBe([FakeLegacyRestore.InProgressOrderId, FakeLegacyRestore.OpenOrderId]);
        var inProgress = result.Rows[0];
        inProgress.OrderDate.ShouldBe(new DateOnly(2025, 3, 4));
        inProgress.LegacyStatus.ShouldBe("In Progress");
        inProgress.Balance.ShouldBe(450m);
        inProgress.FullyPaid.ShouldBeFalse();
        var open = result.Rows[1];
        open.OrderDate.ShouldBe(new DateOnly(2025, 4, 10));
        open.LegacyStatus.ShouldBe("Open");
        open.Balance.ShouldBe(250m);
        result.Unfinished.ShouldBe(2);
        result.CouldNotCompute.ShouldBeEmpty();
    }

    [Fact]
    public async Task TheCompletedOrderIsNotListedEvenWhenItsStatusWordHasOtherCaseOrSpaces()
    {
        var result = await BuildAsync(async (restore, token) =>
        {
            await restore.AddRowAsync(new FullStatusesRow { StatusId = 9, StatusName = "  completed ", StatusCategory = "Closed" }, token);
            await AddOrderAsync(restore, 10, statusId: 9, price: 100m, paid: 0m, token);
        });

        result.Rows.Select(static row => row.LegacyId).ShouldNotContain(10);
        result.CountsByStatus.ShouldBe([new StatusCount("In Progress", 1), new StatusCount("Open", 1)]);
    }

    [Fact]
    public async Task AnUnfinishedOrderWhosePaymentsCoverItsTotalIsFullyPaidAndTheRestAreOwing()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.InProgressStatusId, price: 100m, paid: 100m, token));

        result.Rows.Select(static row => row.LegacyId).ShouldBe([2, 3, 10]);
        result.Rows.Single(static row => row.LegacyId == 10).FullyPaid.ShouldBeTrue();
        result.Rows.Single(static row => row.LegacyId == 10).Balance.ShouldBe(0m);
        result.FullyPaid.ShouldBe(1);
        result.Owing.ShouldBe(2);
        result.CountsByStatus.ShouldBe([new StatusCount("In Progress", 2), new StatusCount("Open", 1)]);
    }

    [Fact]
    public async Task AnUnfinishedOrderTheImportRulesRefuseIsCountedAndNamedByLegacyIdAndCodeOnly()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.OpenStatusId, price: 100m, paid: 0m, token, orderName: "   "));

        result.Rows.Select(static row => row.LegacyId).ShouldBe([2, 3]);
        var refused = result.CouldNotCompute.ShouldHaveSingleItem();
        refused.LegacyId.ShouldBe(10);
        refused.Code.ShouldNotBeNullOrWhiteSpace();
        result.Unfinished.ShouldBe(3);
        result.CountsByStatus.ShouldBe([new StatusCount("In Progress", 1), new StatusCount("Open", 2)]);
        (result.FullyPaid + result.Owing).ShouldBe(2);
    }

    [Fact]
    public async Task TheFakeRestoreStoresTotalsThatIgnoreItsDiscountsSoTwoOrdersDifferFromCsps()
    {
        var result = await BuildAsync(static (_, _) => Task.CompletedTask);

        result.TotalsDifferences.ShouldBe(2);
    }

    [Fact]
    public async Task AnOrderWhoseStoredTotalsAllMatchAddsNoDifference()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.OpenStatusId, price: 100m, paid: 0m, token));

        result.TotalsDifferences.ShouldBe(2);
    }

    [Fact]
    public async Task AnOrderWithSeveralDifferingTotalsCountsOnce()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(
            restore,
            10,
            FakeLegacyRestore.OpenStatusId,
            price: 100m,
            paid: 0m,
            token,
            tweak: static row => { row.TotalAmount = 999m; row.TotalDiscount = 5m; row.PaidAmount = 7m; row.TotalBalance = 1m; row.TotalExpenses = 3m; }));

        result.TotalsDifferences.ShouldBe(3);
    }

    [Fact]
    public async Task AnOrderTheImportRulesRefuseIsNotCountedAsATotalsDifference()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.OpenStatusId, price: 100m, paid: 0m, token, orderName: "   "));

        result.TotalsDifferences.ShouldBe(2);
    }

    [Fact]
    public async Task ACompletedOrderWithAComputedBalanceAboveZeroIsCounted()
    {
        var result = await BuildAsync(static (_, _) => Task.CompletedTask);

        result.CompletedWithBalance.ShouldBe(1);
    }

    [Fact]
    public async Task AFullyPaidCompletedOrderIsNotCountedAsCompletedWithABalance()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.CompletedStatusId, price: 100m, paid: 100m, token));

        result.CompletedWithBalance.ShouldBe(1);
    }

    [Fact]
    public async Task ADeletedOrderIsCountedAndDoesNotTakePartInTheOtherCounts()
    {
        var plain = await BuildAsync(static (_, _) => Task.CompletedTask);
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.OpenStatusId, price: 100m, paid: 0m, token, tweak: static row => row.IsDeleted = true));

        plain.DeletedOrders.ShouldBe(0);
        result.DeletedOrders.ShouldBe(1);
        result.TotalsDifferences.ShouldBe(plain.TotalsDifferences);
        result.Unfinished.ShouldBe(plain.Unfinished);
    }

    [Fact]
    public async Task AnOrderWithNoDateIsNamedAsNotListedAndIsNotInTheOtherLists()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.OpenStatusId, price: 100m, paid: 0m, token, tweak: static row => row.OrderDate = null));

        result.NotListed.ShouldBe([10]);
        result.Rows.Select(static row => row.LegacyId).ShouldBe([2, 3]);
        result.CouldNotCompute.ShouldBeEmpty();
        result.Unfinished.ShouldBe(2);
    }

    [Fact]
    public async Task AnOrderWithAStatusWordOutsideTheThreeKnownOnesIsNamedAsNotListed()
    {
        var result = await BuildAsync(async (restore, token) =>
        {
            await restore.AddRowAsync(new FullStatusesRow { StatusId = 9, StatusName = "SENTINEL-Archived", StatusCategory = "Closed" }, token);
            await AddOrderAsync(restore, 10, statusId: 9, price: 100m, paid: 0m, token);
        });

        result.NotListed.ShouldBe([10]);
        result.Rows.Select(static row => row.LegacyId).ShouldBe([2, 3]);
        result.CountsByStatus.ShouldBe([new StatusCount("In Progress", 1), new StatusCount("Open", 1)]);
    }

    [Fact]
    public async Task ADeletedOrderWithNoDateIsNotNamedAsNotListed()
    {
        var result = await BuildAsync((restore, token) => AddOrderAsync(restore, 10, FakeLegacyRestore.OpenStatusId, price: 100m, paid: 0m, token, tweak: static row => { row.OrderDate = null; row.IsDeleted = true; }));

        result.NotListed.ShouldBeEmpty();
        result.DeletedOrders.ShouldBe(1);
    }

    [Fact]
    public async Task WhenEveryOrderCanBeMappedNothingIsNotListed()
    {
        var result = await BuildAsync(static (_, _) => Task.CompletedTask);

        result.NotListed.ShouldBeEmpty();
    }

    private static async Task<UnfinishedOrdersResult> BuildAsync(Func<FakeLegacyRestore, CancellationToken, Task> arrange)
    {
        var token = TestContext.Current.CancellationToken;
        var restore = await FakeLegacyRestore.CreateAsync(token);
        await using (restore.ConfigureAwait(true))
        {
            await arrange(restore, token);
            var context = LegacyDbContext.Open(LegacySource.Prepare(restore.ConnectionString));
            await using (context.ConfigureAwait(true))
            {
                var set = await LegacyOrderSet.ReadAsync(context, token);
                return UnfinishedOrders.Build(set, Now, Today);
            }
        }
    }

    private static async Task AddOrderAsync(FakeLegacyRestore restore, int orderId, int statusId, decimal price, decimal paid, CancellationToken token, string orderName = FakeLegacyRestore.SentinelName + " Extra", Action<FullOrdersRow>? tweak = null)
    {
        var order = new FullOrdersRow
        {
            OrderId = orderId,
            OrderName = orderName,
            OrderDate = new DateTime(2025, 6, 1, 3, 0, 0, DateTimeKind.Unspecified),
            TotalAmount = price,
            IsDeleted = false,
            PaidAmount = paid,
            TotalBalance = price - paid,
            OrderTypeId = FakeLegacyRestore.FirstOrderTypeId,
            StatusId = statusId,
        };
        tweak?.Invoke(order);
        await restore.AddRowAsync(order, token);
        await restore.AddRowAsync(new FullOrderItemsRow { OrderItemId = orderId, OrderId = orderId, Description = "Sample extra", Quantity = 1, Price = price, CreatedDate = new DateTime(2025, 6, 1, 3, 0, 0, DateTimeKind.Unspecified) }, token);
        if (paid > 0m)
        {
            await restore.AddRowAsync(new FullPaymentsRow { PaymentId = orderId, OrderId = orderId, PaymentDate = new DateTime(2025, 6, 2, 3, 0, 0, DateTimeKind.Unspecified), IsDeleted = false, Amount = paid }, token);
        }
    }
}
