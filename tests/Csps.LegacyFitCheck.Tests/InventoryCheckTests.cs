using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The model coverage check on a fake restore built from the full model.</summary>
public sealed class InventoryCheckTests
{
    [Fact]
    public async Task ARestoreBuiltFromTheModelHasNothingUnknownAndNothingMissing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var result = await CompareAsync(fake, token);

            result.UnknownTables.ShouldBeEmpty();
            result.UnknownColumns.ShouldBeEmpty();
            result.MissingColumns.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ALegacyColumnAddedToARestoreIsListedByName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("ALTER TABLE [Orders] ADD [SentinelExtra] int NULL", token);

            var result = await CompareAsync(fake, token);

            result.UnknownColumns.ShouldBe(["Orders.SentinelExtra"]);
            result.UnknownTables.ShouldBeEmpty();
            result.MissingColumns.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task AModelColumnDroppedFromARestoreIsListedByName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("ALTER TABLE [Orders] DROP COLUMN [Note]", token);

            var result = await CompareAsync(fake, token);

            result.MissingColumns.ShouldBe(["Orders.Note"]);
            result.UnknownColumns.ShouldBeEmpty();
            result.UnknownTables.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ATableTheModelDoesNotMapIsListedAsUnknownAndItsColumnsAreNotCounted()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE TABLE [SentinelTable] ([SentinelId] int NOT NULL)", token);

            var result = await CompareAsync(fake, token);

            result.UnknownTables.ShouldBe(["SentinelTable"]);
            result.UnknownColumns.ShouldBeEmpty();
            result.MissingColumns.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ATableTheModelMapsButTheRestoreLacksListsEveryColumnAsMissing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("DROP TABLE [Orders]", token);

            var result = await CompareAsync(fake, token);

            result.MissingColumns.Count.ShouldBe(15);
            result.MissingColumns.ShouldContain("Orders.OrderId");
            result.UnknownTables.ShouldBeEmpty();
            result.UnknownColumns.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task AColumnThatDiffersOnlyInLetterCaseIsBothUnknownAndMissing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("EXEC sp_rename 'Orders.Note', 'note', 'COLUMN'", token);

            var result = await CompareAsync(fake, token);

            result.UnknownColumns.ShouldBe(["Orders.note"]);
            result.MissingColumns.ShouldBe(["Orders.Note"]);
        }
    }

    private static async Task<InventoryResult> CompareAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await InventoryCheck.CompareAsync(context, token);
        }
    }
}
