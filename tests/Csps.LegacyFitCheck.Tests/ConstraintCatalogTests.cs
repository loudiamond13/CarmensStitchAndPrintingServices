using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>Keys, links and object names read from a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class ConstraintCatalogTests
{
    private const string AddOrderLink =
        "ALTER TABLE OrderItems ADD CONSTRAINT FK_OrderItems_Orders_Sentinel FOREIGN KEY (OrderId) REFERENCES Orders (OrderId) ON DELETE CASCADE";

    [Fact]
    public async Task AForeignKeyInTheRestoreComesBackWithItsDeleteRule()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync(AddOrderLink, token);

            var facts = await ReadAsync(fake, token);

            facts.ForeignKeys.ShouldHaveSingleItem().ShouldBe(new ForeignKeyFact("OrderItems", "OrderId", "Orders", "OrderId", "CASCADE"));
        }
    }

    [Fact]
    public async Task TheFactsFileNamesTheLinkAndItsDeleteRuleOnTheChildTable()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync(AddOrderLink, token);

            var lines = await SchemaRunLinesAsync(fake, token);

            lines.ShouldContain("## Keys and links");
            lines.ShouldContain("| Table | Primary key | Foreign keys | Unique indexes |");
            lines.ShouldContain("| OrderItems | OrderItemId | OrderId -> Orders.OrderId (CASCADE) | none |");
        }
    }

    [Fact]
    public async Task ATableWithNoLinkIsStillListedWithNone()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var lines = await SchemaRunLinesAsync(fake, token);

            lines.ShouldContain("| OrderItems | OrderItemId | none | none |");
        }
    }

    private static async Task<ConstraintFacts> ReadAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await ConstraintCatalog.ReadAsync(context, token);
        }
    }

    private static async Task<string[]> SchemaRunLinesAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var localRoot = Path.Combine(Path.GetTempPath(), $"csps-constraints-{Guid.NewGuid():N}", "_local");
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
            var root = Path.GetDirectoryName(localRoot)!;
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
