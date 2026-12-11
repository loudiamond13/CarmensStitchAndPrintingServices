using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The counts-only value profile of every column, on a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class ColumnProfileTests
{
    [Fact]
    public async Task ATextColumnShowsRowsNullsBlanksLongestAndEdgeSpaces()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var shape = Shape(await ProfileAsync(fake, token), "Orders", "OrderName");

            shape.Kind.ShouldBe("text");
            shape.Rows.ShouldBe(3);
            shape.Nulls.ShouldBe(0);
            shape.Blanks.ShouldBe(0);
            shape.LongestText.ShouldBe(FakeLegacyRestore.CompletedOrderName.Length);
            shape.EdgeSpaces.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ABlankNameRaisesTheBlankCountByOne()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 90, OrderName = "   " }, token);

            var shape = Shape(await ProfileAsync(fake, token), "Orders", "OrderName");

            shape.Rows.ShouldBe(4);
            shape.Blanks.ShouldBe(1);
            shape.Nulls.ShouldBe(0);
        }
    }

    [Fact]
    public async Task TheLongestTextCountsTrailingSpaces()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var padded = new string('x', 30) + "     ";
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 91, OrderName = padded }, token);

            var shape = Shape(await ProfileAsync(fake, token), "Orders", "OrderName");

            shape.LongestText.ShouldBe(padded.Length);
            shape.EdgeSpaces.ShouldBe(2);
        }
    }

    [Fact]
    public async Task ANullTextValueCountsAsNullAndNotBlank()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var shape = Shape(await ProfileAsync(fake, token), "Orders", "Note");

            shape.Rows.ShouldBe(3);
            shape.Nulls.ShouldBe(3);
            shape.Blanks.ShouldBe(0);
            shape.LongestText.ShouldBeNull();
        }
    }

    [Fact]
    public async Task TheTextValuesReadAreReturnedForThePrivacyCheck()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var result = await ProfileAsync(fake, token);

            result.TextValues.ShouldContain(FakeLegacyRestore.CompletedOrderName);
            result.TextValues.ShouldContain(FakeLegacyRestore.AdminUserName);
        }
    }

    internal static async Task<ColumnProfileResult> ProfileAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await ColumnProfile.ProfileAsync(context, token);
        }
    }

    internal static ColumnShape Shape(ColumnProfileResult result, string table, string column) =>
        result.Shapes.Single(shape => shape.Table == table && shape.Column == column);
}
