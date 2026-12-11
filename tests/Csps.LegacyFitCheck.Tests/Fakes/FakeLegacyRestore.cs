using Csps.LegacyFitCheck.Source;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Tests.Fakes;

/// <summary>A throwaway database built from the full discovery model and filled with made-up rows only.</summary>
internal sealed class FakeLegacyRestore : IAsyncDisposable
{
    public const string SentinelName = "SENTINEL-NAME-7Q";

    private readonly CspsDatabase _database;

    private FakeLegacyRestore(CspsDatabase database) => _database = database;

    public string ConnectionString => _database.ConnectionString;

    /// <summary>Creates the empty tables of the full model.</summary>
    public static async Task<FakeLegacyRestore> CreateAsync(CancellationToken cancellationToken)
    {
        var database = await CspsDatabase.CreateEmptyAsync(150).ConfigureAwait(false);
        var fake = new FakeLegacyRestore(database);
        try
        {
            var context = fake.OpenWrite();
            await using (context.ConfigureAwait(false))
            {
                await context.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
            }

            return fake;
        }
        catch
        {
            await fake.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Adds one made-up row.</summary>
    public async Task AddRowAsync<T>(T row, CancellationToken cancellationToken)
        where T : class
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
            context.Add(row);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Counts the rows of one modeled table.</summary>
    public async Task<int> CountAsync<T>(CancellationToken cancellationToken)
        where T : class
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
            return await context.Set<T>().CountAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Reads the name of one order, for tests that prove a write did not land.</summary>
    public async Task<string?> OrderNameAsync(int orderId, CancellationToken cancellationToken)
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
            return await context.Set<FullOrdersRow>().Where(row => row.OrderId == orderId).Select(row => row.OrderName).SingleAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Runs one test-only statement, such as altering a fake table to stand for drift.</summary>
    public async Task ExecuteTestSqlAsync(string statement, CancellationToken cancellationToken)
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
#pragma warning disable EF1002 // Test-only statement written in the test itself, never user input.
            await context.Database.ExecuteSqlRawAsync(statement, cancellationToken).ConfigureAwait(false);
#pragma warning restore EF1002
        }
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private WriteContext OpenWrite() => new(new DbContextOptionsBuilder<WriteContext>().UseSqlServer(ConnectionString).Options);

    /// <summary>A test-only context over the full model that can save.</summary>
    private sealed class WriteContext(DbContextOptions<WriteContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => LegacyFullModel.Configure(modelBuilder);
    }
}
