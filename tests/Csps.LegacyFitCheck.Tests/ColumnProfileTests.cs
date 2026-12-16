using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Mapping;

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

    [Fact]
    public async Task AMoneyColumnCountsMoreThanTwoDecimalsNegativesAndZerosOnly()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 92, TotalAmount = 10.005m }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 93, TotalAmount = -5m }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 94, TotalAmount = 0m }, token);

            var shape = Shape(await ProfileAsync(fake, token), "Orders", "TotalAmount");

            shape.Kind.ShouldBe("decimal");
            shape.Rows.ShouldBe(6);
            shape.Nulls.ShouldBe(0);
            shape.MoreThanTwoDecimals.ShouldBe(1);
            shape.Negatives.ShouldBe(1);
            shape.Zeros.ShouldBe(1);
            shape.Blanks.ShouldBeNull();
            shape.LongestText.ShouldBeNull();
            shape.EdgeSpaces.ShouldBeNull();
        }
    }

    [Fact]
    public async Task ANonNullableMoneyColumnIsCountedTheSameWay()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var shape = Shape(await ProfileAsync(fake, token), "Orders", "PaidAmount");

            shape.Rows.ShouldBe(3);
            shape.Nulls.ShouldBe(0);
            shape.MoreThanTwoDecimals.ShouldBe(0);
            shape.Negatives.ShouldBe(0);
            shape.Zeros.ShouldBe(1);
        }
    }

    [Fact]
    public async Task AWholeNumberColumnCountsNegativesAndZeros()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrderItemsRow { OrderItemId = 90, OrderId = FakeLegacyRestore.CompletedOrderId, Quantity = -2 }, token);
            await fake.AddRowAsync(new FullOrderItemsRow { OrderItemId = 91, OrderId = FakeLegacyRestore.CompletedOrderId, Quantity = 0 }, token);

            var shape = Shape(await ProfileAsync(fake, token), "OrderItems", "Quantity");

            shape.Kind.ShouldBe("int");
            shape.Rows.ShouldBe(6);
            shape.Negatives.ShouldBe(1);
            shape.Zeros.ShouldBe(1);
            shape.Nulls.ShouldBe(0);
        }
    }

    [Fact]
    public async Task ADateColumnSeparatesTheTimePartAndTheManilaDayShiftAtTheBoundary()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var beforeBoundary = new DateTime(2025, 12, 31, 15, 59, 59, DateTimeKind.Unspecified);
            var atBoundary = new DateTime(2025, 12, 31, 16, 0, 0, DateTimeKind.Unspecified);
            LegacyDates.Differs(beforeBoundary).ShouldBeFalse();
            LegacyDates.Differs(atBoundary).ShouldBeTrue();
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 95, OrderDate = beforeBoundary }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 96, OrderDate = atBoundary }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 97, OrderDate = new DateTime(2019, 6, 1, 0, 0, 0, DateTimeKind.Unspecified) }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 98 }, token);

            var shape = Shape(await ProfileAsync(fake, token), "Orders", "OrderDate");

            shape.Kind.ShouldBe("datetime");
            shape.Rows.ShouldBe(7);
            shape.Nulls.ShouldBe(1);
            shape.WithTimePart.ShouldBe(5);
            shape.ManilaDayShift.ShouldBe(1);
            shape.EarliestYear.ShouldBe(2019);
            shape.LatestYear.ShouldBe(2025);
        }
    }

    [Fact]
    public async Task ADayShiftCountMatchesTheMappingRuleForEveryHourOfTheDay()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var stored = Enumerable.Range(0, 24).Select(static hour => new DateTime(2025, 6, 15, hour, 30, 0, DateTimeKind.Unspecified)).ToList();
            var id = 200;
            foreach (var time in stored)
            {
                await fake.AddRowAsync(new FullPaymentsRow { PaymentId = id++, OrderId = FakeLegacyRestore.CompletedOrderId, PaymentDate = time }, token);
            }

            var shape = Shape(await ProfileAsync(fake, token), "Payments", "PaymentDate");

            var seeded = new[] { new DateTime(2025, 3, 10, 3, 0, 0), new DateTime(2025, 3, 12, 3, 0, 0), new DateTime(2025, 3, 20, 3, 0, 0) };
            shape.ManilaDayShift.ShouldBe(stored.Concat(seeded).Count(LegacyDates.Differs));
            shape.Nulls.ShouldBe(0);
        }
    }

    [Fact]
    public async Task AFlagColumnCountsTheTrueRows()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 99, IsDeleted = true }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 100 }, token);

            var result = await ProfileAsync(fake, token);
            var nullable = Shape(result, "Orders", "IsDeleted");
            var plain = Shape(result, "Expenses", "isCompanyExpenses");

            nullable.Kind.ShouldBe("bool");
            nullable.Rows.ShouldBe(5);
            nullable.TrueCount.ShouldBe(1);
            nullable.Nulls.ShouldBe(1);
            plain.TrueCount.ShouldBe(1);
            plain.Nulls.ShouldBe(0);
        }
    }

    [Fact]
    public async Task ASecretColumnShowsRowsAndNullsOnlyAndItsValuesAreNeverRead()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var result = await ProfileAsync(fake, token);
            var secrets = result.Shapes.Where(static shape => shape.Kind == "secret").ToList();

            secrets.Count.ShouldBe(6);
            var code = secrets.Single(static shape => shape.Table == "AspNetUsers" && shape.Nulls == 2);
            code.Rows.ShouldBe(3);
            secrets.ShouldAllBe(static shape => shape.Blanks == null && shape.LongestText == null && shape.EdgeSpaces == null && shape.MoreThanTwoDecimals == null && shape.Negatives == null && shape.Zeros == null);
            result.TextValues.ShouldNotContain(static value => value.StartsWith("SENTINEL-HASH", StringComparison.Ordinal) || value.StartsWith("SENTINEL-STAMP", StringComparison.Ordinal) || value.StartsWith("SENTINEL-CONCURRENCY", StringComparison.Ordinal) || value.StartsWith("SENTINEL-CODE", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task APersonColumnIsProfiledLikeTextAndNoted()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var shape = Shape(await ProfileAsync(fake, token), "Orders", "CreatedBy");

            shape.Kind.ShouldBe("text");
            shape.Note.ShouldBe("person column");
            shape.Rows.ShouldBe(3);
            shape.Nulls.ShouldBe(0);
            shape.LongestText.ShouldBe(FakeLegacyRestore.CompanyUserName.Length);
        }
    }

    [Fact]
    public async Task AnEmptyTableListsEveryColumnWithZeroRows()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var shapes = (await ProfileAsync(fake, token)).Shapes.Where(static shape => shape.Table == "AspNetUserClaims").ToList();

            shapes.Select(static shape => shape.Column).ShouldBe(["Id", "UserId", "ClaimType", "ClaimValue"], ignoreOrder: true);
            shapes.ShouldAllBe(static shape => shape.Rows == 0 && shape.Nulls == 0);
            shapes.Single(static shape => shape.Column == "ClaimType").LongestText.ShouldBeNull();
        }
    }

    [Fact]
    public async Task EveryColumnOfEveryTableIsListedOnce()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var result = await ProfileAsync(fake, token);

            result.Shapes.Select(static shape => shape.Table).Distinct(StringComparer.Ordinal).Count().ShouldBe(17);
            result.Shapes.Count.ShouldBe(result.Shapes.Select(static shape => (shape.Table, shape.Column)).Distinct().Count());
            result.Shapes.Count(static shape => shape.Table == "AspNetUsers").ShouldBe(19);
            result.Shapes.Single(static shape => shape.Table == "AspNetUsers" && shape.Column == "LockoutEnd").Kind.ShouldBe("datetimeoffset");
        }
    }

    [Fact]
    public async Task ShortNumbersAreNotKeptForThePrivacyCheck()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 101, OrderName = "1234" }, token);
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 102, OrderName = "0917123456789" }, token);

            var result = await ProfileAsync(fake, token);

            result.TextValues.ShouldNotContain("1234");
            result.TextValues.ShouldContain("0917123456789");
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
