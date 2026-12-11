using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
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
