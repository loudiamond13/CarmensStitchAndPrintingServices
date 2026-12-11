using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The discovery context refuses every write, exactly like the fit-check context. Made-up rows in a throwaway database only.</summary>
public sealed class DiscoveryModelTests
{
    [Fact]
    public async Task ALinqReadOnTheDiscoveryContextWorks()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                (await context.Orders.CountAsync(token)).ShouldBe(1);
            }
        }
    }

    [Fact]
    public async Task SaveChangesIsRefused()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                var message = (await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(token))).Message;
                message.ShouldBe("The legacy restore is read-only.");
                await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(acceptAllChangesOnSuccess: false, token));
                Should.Throw<InvalidOperationException>(() => context.SaveChanges()).Message.ShouldBe("The legacy restore is read-only.");
                Should.Throw<InvalidOperationException>(() => context.SaveChanges(acceptAllChangesOnSuccess: false)).Message.ShouldBe("The legacy restore is read-only.");
            }

            (await fake.CountAsync<FullOrdersRow>(token)).ShouldBe(1);
        }
    }

    [Fact]
    public async Task BulkDeleteAndBulkUpdateAreRefusedAndChangeNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                await Should.ThrowAsync<InvalidOperationException>(() => context.Orders.ExecuteDeleteAsync(token));
                await Should.ThrowAsync<InvalidOperationException>(
                    () => context.Orders.ExecuteUpdateAsync(set => set.SetProperty(row => row.OrderName, "changed"), token));
            }

            (await fake.CountAsync<FullOrdersRow>(token)).ShouldBe(1);
            (await fake.OrderNameAsync(1, token)).ShouldBe(FakeLegacyRestore.SentinelName + " Club");
        }
    }

    [Fact]
    public async Task RawSqlCommandsAreRefusedAndChangeNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                // Raw SQL appears here only to prove the guard refuses it; the tool itself holds none.
                await Should.ThrowAsync<InvalidOperationException>(() => context.Database.ExecuteSqlRawAsync("DELETE FROM [Orders]", token));
                await Should.ThrowAsync<InvalidOperationException>(async () => await context.Set<FullOrdersRow>().FromSqlRaw("SELECT * FROM [Orders]").ToListAsync(token));
                await Should.ThrowAsync<InvalidOperationException>(async () => await context.Database.SqlQueryRaw<int>("SELECT 1 AS [Value]").ToListAsync(token));
            }

            (await fake.CountAsync<FullOrdersRow>(token)).ShouldBe(1);
        }
    }

    private static async Task<FakeLegacyRestore> CreateWithOneOrderAsync(CancellationToken token)
    {
        var fake = await FakeLegacyRestore.CreateAsync(token);
        try
        {
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 1, OrderName = FakeLegacyRestore.SentinelName + " Club", CreatedBy = "SENTINEL-USER-7Q" }, token);
            return fake;
        }
        catch
        {
            await fake.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
