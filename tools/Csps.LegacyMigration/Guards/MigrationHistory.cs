using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Csps.LegacyMigration.Guards;

/// <summary>One row of the target's migration history table: the id of an applied migration.</summary>
internal sealed class AppliedMigration
{
    /// <summary>Gets or sets the id of the migration.</summary>
    public string MigrationId { get; set; } = string.Empty;
}

/// <summary>
/// A read of the target's applied migrations (16 D-22). The context is built for this one read and is under the shared read-only guard, so any
/// command that is not a LINQ read is refused. The migrations this build carries come from its own model and need no connection.
/// </summary>
/// <param name="options">The context options.</param>
internal sealed class MigrationHistory(DbContextOptions<MigrationHistory> options) : DbContext(options)
{
    // SQL Server error 208: the object named in the command does not exist, here the history table of a database with no migration applied.
    private const int InvalidObjectName = 208;

    /// <summary>Gets the applied migrations.</summary>
    public IQueryable<AppliedMigration> Applied => Set<AppliedMigration>();

    /// <summary>Opens the history of a target under the read-only guard.</summary>
    /// <param name="connectionString">The target.</param>
    /// <returns>The context. Dispose it after the read.</returns>
    public static MigrationHistory Open(string connectionString) =>
        new(new DbContextOptionsBuilder<MigrationHistory>()
            .UseSqlServer(connectionString)
            .AddInterceptors(new ReadOnlyCommandGuard())
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options);

    /// <summary>Lists the migrations this build carries. No connection is opened.</summary>
    /// <param name="connectionString">The target, used only to build the context.</param>
    /// <returns>The migration ids.</returns>
    public static IReadOnlyList<string> Carried(string connectionString)
    {
        var options = new DbContextOptionsBuilder<CspsDbContext>();
        CspsDbContextOptions.Configure(options, connectionString);
        using var context = new CspsDbContext(options.Options);
        return [.. context.Database.GetMigrations()];
    }

    /// <summary>Lists the migrations the target has applied. A database with no history table has applied none.</summary>
    /// <param name="connectionString">The target.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The migration ids.</returns>
    public static async Task<IReadOnlyList<string>> AppliedAsync(string connectionString, CancellationToken cancellationToken)
    {
        var history = Open(connectionString);
        await using (history.ConfigureAwait(false))
        {
            try
            {
                return await history.Applied.Select(static row => row.MigrationId).ToListAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (SqlException error) when (error.Number == InvalidObjectName)
            {
                return [];
            }
        }
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<AppliedMigration>(entity =>
        {
            entity.HasNoKey();
            entity.ToTable(HistoryRepository.DefaultTableName);
        });
}
