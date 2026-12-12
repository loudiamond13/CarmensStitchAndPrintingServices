using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>Column detail, compatibility level and the read-only flag, read from a fake restore. Made-up rows only.</summary>
public sealed class SchemaCatalogTests
{
    [Fact]
    public async Task AColumnGivesItsTypeNullabilityAndLength()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyDatabase.CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var facts = await ReadAsync(fake, token);
            var orders = facts.Tables.Single(static table => table.Name == "Orders");

            var total = orders.Columns.Single(static column => column.Name == "TotalAmount");
            total.DataType.ShouldBe("money");

            var name = orders.Columns.Single(static column => column.Name == "OrderName");
            name.IsNullable.ShouldBeTrue();
            name.Length.ShouldBe(100);

            orders.Columns.Single(static column => column.Name == "OrderId").IsNullable.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task ColumnsComeBackInOrdinalPositionOrder()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyDatabase.CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var facts = await ReadAsync(fake, token);

            foreach (var table in facts.Tables)
            {
                var positions = table.Columns.Select(static column => column.Position).ToList();
                positions.ShouldBe([.. positions.Order()], table.Name);
            }

            facts.Tables.Single(static table => table.Name == "Orders").Columns[0].Name.ShouldBe("OrderId");
        }
    }

    [Fact]
    public async Task AnEmptyTableStillListsItsColumns()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyDatabase.CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var facts = await ReadAsync(fake, token);
            var empty = facts.Tables.Single(static table => table.Name == "AspNetUserRoles");

            empty.Rows.ShouldBe(0);
            empty.Columns.ShouldNotBeEmpty();
        }
    }

    [Fact]
    public async Task TheFakeRestoreIsNotReadOnlyAndKeepsItsCompatibilityLevel()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyDatabase.CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var facts = await ReadAsync(fake, token);

            facts.IsReadOnly.ShouldBeFalse();
            facts.CompatibilityLevel.ShouldBe((byte)150);
        }
    }

    [Fact]
    public void TheFactsHoldAColumnsSectionAndTheReadOnlyLine()
    {
        var facts = new SchemaFacts(
            "CSPS_Test_fake",
            [
                new SchemaTable("Orders", 1, [
                    new SchemaColumn("OrderId", "int", false, null, 10, 0, 1),
                    new SchemaColumn("Note", "nvarchar", true, -1, null, null, 2),
                    new SchemaColumn("OrderDate", "datetime", true, null, null, null, 3),
                ]),
                new SchemaTable("Payments", 0, []),
            ],
            150,
            true);

        var lines = SchemaFactsRenderer.Render(facts, new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero)).Split('\n');

        lines.ShouldContain("Compatibility level: 150");
        lines.ShouldContain("Read-only: yes");
        lines.ShouldContain("## Columns");
        lines.ShouldContain("### Orders");
        lines.ShouldContain("### Payments");
        lines.ShouldContain("| # | Column | Type | Null | Length | Precision | Scale |");
        lines.ShouldContain("| 1 | OrderId | int | no |  | 10 | 0 |");
        lines.ShouldContain("| 2 | Note | nvarchar | yes | max |  |  |");
        lines.ShouldContain("| 3 | OrderDate | datetime | yes |  |  |  |");
    }

    [Fact]
    public void ARestoreThatIsNotReadOnlyRendersReadOnlyNo()
    {
        var facts = new SchemaFacts("CSPS_Test_fake", [], 150, false);

        SchemaFactsRenderer.Render(facts, new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero)).Split('\n').ShouldContain("Read-only: no");
    }

    private static async Task<SchemaFacts> ReadAsync(FakeLegacyDatabase fake, CancellationToken token)
    {
        var databaseName = new SqlConnectionStringBuilder(fake.ConnectionString).InitialCatalog;
        var context = LegacyDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await SchemaCatalog.ReadAsync(context, databaseName, token);
        }
    }
}
