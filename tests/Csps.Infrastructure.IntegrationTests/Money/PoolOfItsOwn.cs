using System.Globalization;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Csps.Infrastructure.IntegrationTests.Money;

/// <summary>
/// A SQL Server connection pool that no other test shares: the test database's connection string with its own application name.
/// Nobody else can poison it or clean it, so the isolation level of its connections shows only what the test did.
/// </summary>
internal sealed class PoolOfItsOwn : IDisposable
{
    /// <summary>The level a connection starts with, and the one the application expects every request to run at.</summary>
    public const int ReadCommitted = 2;

    public PoolOfItsOwn(CspsDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        ConnectionString = new SqlConnectionStringBuilder(database.ConnectionString)
        {
            ApplicationName = "csps-pool-" + Guid.NewGuid().ToString("N"),
        }.ConnectionString;
    }

    public string ConnectionString { get; }

    public CspsDbContext CreateContext(params IInterceptor[] extra)
    {
        ArgumentNullException.ThrowIfNull(extra);
        var builder = new DbContextOptionsBuilder<CspsDbContext>();
        CspsDbContextOptions.Configure(builder, ConnectionString);
        if (extra.Length > 0)
        {
            builder.AddInterceptors(extra);
        }

        return new CspsDbContext(builder.Options);
    }

    /// <summary>Borrows a connection from this pool and reads the isolation level it runs at (2 is read committed, 4 is serializable).</summary>
    public Task<int> NextBorrowerLevelAsync(CancellationToken cancellationToken) => LevelOnAsync(ConnectionString, cancellationToken);

    public static async Task<int> LevelOnAsync(string connectionString, CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(connectionString);
        await using (connection)
        {
            await connection.OpenAsync(cancellationToken);
            var command = connection.CreateCommand();
            await using (command)
            {
                command.CommandText = "SELECT transaction_isolation_level FROM sys.dm_exec_sessions WHERE session_id = @@SPID;";
                var level = await command.ExecuteScalarAsync(cancellationToken);
                return Convert.ToInt32(level, CultureInfo.InvariantCulture);
            }
        }
    }

    public void Dispose()
    {
        using var connection = new SqlConnection(ConnectionString);
        SqlConnection.ClearPool(connection);
    }
}
