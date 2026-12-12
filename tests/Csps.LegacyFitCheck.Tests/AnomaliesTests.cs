using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>Anomaly counts on a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class AnomaliesTests
{
    private const int MissingOrderId = 999;

    [Fact]
    public async Task OnThePlainFakeEveryOrphanCountIsZero()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var counts = await ReadAsync(fake, token);

            counts.OrphanRows.Select(static row => row.Table).ShouldBe(["OrderItems", "Payments", "Discounts", "OrderImages", "Expenses"]);
            counts.OrphanRows.ShouldAllBe(static row => row.Rows == 0);
        }
    }

    [Fact]
    public async Task APaymentWhoseOrderDoesNotExistIsCountedAloneUnderPayments()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 300, OrderId = MissingOrderId, PaymentDate = FakeLegacyRestore.TiedOrderDate }, token);

            var counts = await ReadAsync(fake, token);

            Orphans(counts, "Payments").ShouldBe(1);
            counts.OrphanRows.Where(static row => row.Table != "Payments").ShouldAllBe(static row => row.Rows == 0);
        }
    }

    [Fact]
    public async Task EveryChildTableCountsItsOwnOrphansAndACompanyExpenseIsNotOne()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrderItemsRow { OrderItemId = 300, OrderId = MissingOrderId, Description = "Sample item", CreatedBy = "sentinel" }, token);
            await fake.AddRowAsync(new FullDiscountsRow { OrderDiscountId = 300, OrderId = MissingOrderId }, token);
            await fake.AddRowAsync(new FullDiscountsRow { OrderDiscountId = 301, OrderId = MissingOrderId }, token);
            await fake.AddRowAsync(new FullOrderImagesRow { ImageId = 300, OrderId = MissingOrderId }, token);
            await fake.AddRowAsync(new FullExpensesRow { ExpenseId = 300, OrderId = MissingOrderId, Description = "Sample extra", IsCompanyExpenses = false }, token);

            var counts = await ReadAsync(fake, token);

            Orphans(counts, "OrderItems").ShouldBe(1);
            Orphans(counts, "Payments").ShouldBe(0);
            Orphans(counts, "Discounts").ShouldBe(2);
            Orphans(counts, "OrderImages").ShouldBe(1);
            Orphans(counts, "Expenses").ShouldBe(1);
        }
    }

    [Fact]
    public async Task TheFactsFileHoldsTheAnomaliesSectionAndStillPassesThePrivacyCheck()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 300, OrderId = MissingOrderId, PaymentDate = FakeLegacyRestore.TiedOrderDate }, token);

            var lines = await FactsAsync(fake, token);

            lines.ShouldContain("## Anomalies");
            lines.ShouldContain("Orphan rows (OrderItems): 0");
            lines.ShouldContain("Orphan rows (Payments): 1");
            lines.ShouldContain("Orphan rows (Discounts): 0");
            lines.ShouldContain("Orphan rows (OrderImages): 0");
            lines.ShouldContain("Orphan rows (Expenses): 0");
        }
    }

    [Fact]
    public async Task TheFakesTwoOrdersOnTheSameDateAreOneTieGroupAndAThirdJoinsIt()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var plain = await ReadAsync(fake, token);
            plain.TieGroups.ShouldBe(1);
            plain.TiedOrders.ShouldBe(2);

            await fake.AddRowAsync(new FullOrdersRow { OrderId = 10, OrderDate = FakeLegacyRestore.TiedOrderDate }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 11, OrderDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified) }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 12 }, token);

            var counts = await ReadAsync(fake, token);

            counts.TieGroups.ShouldBe(1);
            counts.TiedOrders.ShouldBe(3);
        }
    }

    [Fact]
    public async Task AChildDatedAfterItsOrderIsCountedPerOrderAndAChildDatedBeforeItIsCountedPerRow()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var plain = await ReadAsync(fake, token);
            plain.OrdersWithChildAfter.ShouldBe(2);
            plain.ChildRowsBefore.ShouldBe(1);

            var openDate = new DateTime(2025, 4, 10, 9, 15, 0, DateTimeKind.Unspecified);
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 310, OrderId = FakeLegacyRestore.OpenOrderId, PaymentDate = openDate.AddDays(1) }, token);
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 311, OrderId = FakeLegacyRestore.OpenOrderId, PaymentDate = openDate.AddDays(2) }, token);

            var afterPayments = await ReadAsync(fake, token);
            afterPayments.OrdersWithChildAfter.ShouldBe(3);
            afterPayments.ChildRowsBefore.ShouldBe(1);

            await fake.AddRowAsync(new FullOrderItemsRow { OrderItemId = 310, OrderId = FakeLegacyRestore.CompletedOrderId, Description = "Sample early", CreatedBy = "sentinel", CreatedDate = FakeLegacyRestore.TiedOrderDate.AddDays(-1) }, token);
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 312, OrderId = FakeLegacyRestore.CompletedOrderId, PaymentDate = FakeLegacyRestore.TiedOrderDate.AddDays(-2) }, token);

            var counts = await ReadAsync(fake, token);
            counts.OrdersWithChildAfter.ShouldBe(3);
            counts.ChildRowsBefore.ShouldBe(3);
        }
    }

    [Fact]
    public async Task AnUpdatedDateAfterTheOrderCountsAsALaterChildDate()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 20, OrderDate = new DateTime(2025, 7, 1, 0, 0, 0, DateTimeKind.Unspecified) }, token);
            await fake.AddRowAsync(new FullExpensesRow { ExpenseId = 320, OrderId = 20, Description = "Sample extra", SpentDate = new DateTime(2025, 7, 1, 0, 0, 0, DateTimeKind.Unspecified), UpdatedDate = new DateTime(2025, 7, 9, 0, 0, 0, DateTimeKind.Unspecified) }, token);

            var counts = await ReadAsync(fake, token);

            counts.OrdersWithChildAfter.ShouldBe(3);
            counts.ChildRowsBefore.ShouldBe(1);
        }
    }

    [Fact]
    public async Task EveryFakeDiscountHasNoDateAndTheDeletedPaymentIsTheOnlyDeletedRow()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var counts = await ReadAsync(fake, token);

            counts.DiscountsWithNoDate.ShouldBe(2);
            counts.DeletedRows.Select(static row => (row.Table, row.Rows)).ShouldBe([("Orders", 0), ("Payments", 1)]);
        }
    }

    [Fact]
    public async Task OnlyTablesWithADeletedFlagInTheModelAreListedAsDeletedRows()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(false))
            {
                var flagged = context.Model.GetEntityTypes()
                    .Where(static entity => entity.GetProperties().Any(static property => property.GetColumnName() == "IsDeleted"))
                    .Select(static entity => entity.GetTableName()!)
                    .Order(StringComparer.Ordinal)
                    .ToList();

                flagged.ShouldBe((await ReadAsync(fake, token)).DeletedRows.Select(static row => row.Table));
            }
        }
    }

    [Fact]
    public async Task ItemsDoneAndCompletedOrdersWithABalanceMatchTheFakeAndFollowAddedRows()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var plain = await ReadAsync(fake, token);
            plain.ItemsDone.ShouldBe(1);
            plain.CompletedWithBalance.ShouldBe(1);

            await fake.AddRowAsync(new FullOrdersRow { OrderId = 30, StatusId = FakeLegacyRestore.CompletedStatusId, TotalBalance = 0m }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 31, StatusId = FakeLegacyRestore.CompletedStatusId, TotalBalance = 10m }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 32, StatusId = FakeLegacyRestore.OpenStatusId, TotalBalance = 10m }, token);

            (await ReadAsync(fake, token)).CompletedWithBalance.ShouldBe(2);
        }
    }

    [Fact]
    public async Task ItemsAndOrdersAreCountedPerOrderTypeRowIncludingUnusedRowsAndOrdersWithNoType()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            (await ReadAsync(fake, token)).OrderTypeUse.Select(static use => (use.OrderTypeId, use.Items, use.Orders))
                .ShouldBe([((int?)1, 3, 2), (2, 1, 1)]);

            await fake.AddRowAsync(new FullOrderTypesRow { OrderTypeId = 3, OrderTypeName = "Sample unused" }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 40 }, token);
            await fake.AddRowAsync(new FullOrderItemsRow { OrderItemId = 340, OrderId = 40, Description = "Sample none", CreatedBy = "sentinel" }, token);

            (await ReadAsync(fake, token)).OrderTypeUse.Select(static use => (use.OrderTypeId, use.Items, use.Orders))
                .ShouldBe([((int?)1, 3, 2), (2, 1, 1), (3, 0, 0), (null, 1, 1)]);
        }
    }

    [Fact]
    public async Task PaymentsWithNoMethodAreTheOnesThatAreNotDeleted()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            (await ReadAsync(fake, token)).PaymentsWithNoMethod.ShouldBe(2);
        }
    }

    [Fact]
    public async Task CompanyExpensesOrderExpensesAndOrderExpensesWithNoOrderAreCounted()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var plain = await ReadAsync(fake, token);
            plain.CompanyExpenses.ShouldBe(1);
            plain.OrderExpenses.ShouldBe(2);
            plain.OrderExpensesWithNoOrder.ShouldBe(0);

            await fake.AddRowAsync(new FullExpensesRow { ExpenseId = 350, Description = "Sample loose", IsCompanyExpenses = false }, token);

            var counts = await ReadAsync(fake, token);
            counts.CompanyExpenses.ShouldBe(1);
            counts.OrderExpenses.ShouldBe(3);
            counts.OrderExpensesWithNoOrder.ShouldBe(1);
        }
    }

    [Fact]
    public async Task TransfersWithABlankSideOrTheSamePersonOnBothSidesAreCounted()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var plain = await ReadAsync(fake, token);
            plain.Transfers.ShouldBe(2);
            plain.TransfersWithBlankSide.ShouldBe(0);
            plain.TransfersWithSamePerson.ShouldBe(0);

            var date = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
            await fake.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 360, TransferFrom = "  sentinel-9@example.invalid", TransferTo = "SENTINEL-9@EXAMPLE.INVALID ", TransferDate = date }, token);
            await fake.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 361, TransferFrom = "   ", TransferTo = FakeLegacyRestore.AdminUserName, TransferDate = date }, token);
            await fake.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 362, TransferFrom = string.Empty, TransferTo = string.Empty, TransferDate = date }, token);

            var counts = await ReadAsync(fake, token);
            counts.Transfers.ShouldBe(5);
            counts.TransfersWithBlankSide.ShouldBe(2);
            counts.TransfersWithSamePerson.ShouldBe(1);
        }
    }

    [Fact]
    public async Task TheFactsFileListsEveryAnomalyLineInTheDocumentedOrder()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var lines = await FactsAsync(fake, token);

            var section = lines.SkipWhile(static line => line != "## Anomalies").Skip(2).TakeWhile(static line => line.Length > 0).ToList();
            section.ShouldBe(
            [
                "Orphan rows (OrderItems): 0",
                "Orphan rows (Payments): 0",
                "Orphan rows (Discounts): 0",
                "Orphan rows (OrderImages): 0",
                "Orphan rows (Expenses): 0",
                "Orders sharing an order date: 1 groups, 2 orders",
                "Orders with a child dated after the order: 2",
                "Child rows dated before their order: 1",
                "Discounts with no date: 2",
                "Deleted rows (Orders): 0",
                "Deleted rows (Payments): 1",
                "Items marked done: 1",
                "Completed orders with a stored balance above zero: 1",
                "Items per order type row: 1 3, 2 1",
                "Orders per order type row: 1 2, 2 1",
                "Payments with no method: 2",
                "Company expenses: 1",
                "Order expenses: 2",
                "Order expenses with no order: 0",
                "Transfers: 2",
                "Transfers with a blank side: 0",
                "Transfers with the same person on both sides: 0",
            ]);
        }
    }

    private static async Task<AnomalyCounts> ReadAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await Anomalies.ReadAsync(context, token);
        }
    }

    private static int Orphans(AnomalyCounts counts, string table) => counts.OrphanRows.Single(row => row.Table == table).Rows;

    private static async Task<string[]> FactsAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var localRoot = Path.Combine(Path.GetTempPath(), $"csps-discovery-{Guid.NewGuid():N}", "_local");
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero));
            var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, time, output, error, token);

            exit.ShouldBe(Program.Succeeded, error.ToString());
            var file = Directory.EnumerateFiles(Path.Combine(localRoot, "legacy-discovery"), "schema-facts-*.md").ShouldHaveSingleItem();
            return await File.ReadAllLinesAsync(file, token);
        }
        finally
        {
            var root = Path.GetDirectoryName(localRoot);
            if (root is not null && Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
