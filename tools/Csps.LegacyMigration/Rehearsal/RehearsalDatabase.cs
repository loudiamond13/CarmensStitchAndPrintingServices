using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Csps.LegacyMigration.Rehearsal;

/// <summary>
/// Drops and creates the empty rehearsal database through EF (16 D-24). The tables come afterwards from the reviewed idempotent script, run by
/// the rehearsal script (16 D-37). The caller passes the allowed name and the local data source it gave the target guard. Before any connection this
/// repeats the name, the deny list, the server, the allowed name, an attached file and a failover partner, so none of them is ever dropped.
/// </summary>
internal static class RehearsalDatabase
{
    /// <summary>The compatibility level the rehearsal database must have, the level the host runs at.</summary>
    public const int RequiredLevel = SqlCompatibility.Level;

    /// <summary>Reads the compatibility level of a database, or null when the catalog has no such database.</summary>
    /// <param name="connectionString">The database to read.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The level, or null.</returns>
    public static async Task<int?> ReadLevelAsync(string connectionString, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        var catalog = DiscoveryDbContext.Open(connectionString);
        await using (catalog.ConfigureAwait(false))
        {
            return await catalog.CatalogDatabases
                .Where(row => row.Name == database)
                .Select(static row => (int?)row.CompatibilityLevel)
                .SingleOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }
    }

    /// <summary>Throws unless the target is the rehearsal database on this PC. The reset and the Admins command both call it right before they write.</summary>
    /// <param name="connectionString">The target.</param>
    /// <param name="allowedName">The one database name the rehearsal may write to.</param>
    /// <param name="localDataSource">The data source that counts as this PC.</param>
    /// <exception cref="InvalidOperationException">The name is empty or denied, the allowed name is denied, the server is not the local one, the name is not the allowed one, or the connection sets an attached file or a failover partner. Nothing is opened.</exception>
    public static void RequireAllowed(string connectionString, string allowedName, string localDataSource)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(allowedName);
        ArgumentNullException.ThrowIfNull(localDataSource);

        var target = new SqlConnectionStringBuilder(connectionString);
        var name = target.InitialCatalog;
        if (name.Length == 0
            || TargetGuard.IsDenied(name)
            || TargetGuard.IsDenied(allowedName)
            || !string.Equals(target.DataSource, localDataSource, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(name, allowedName, StringComparison.OrdinalIgnoreCase)
            || target.AttachDBFilename.Length > 0
            || target.FailoverPartner.Length > 0)
        {
            throw new InvalidOperationException("The database is not one the rehearsal may drop.");
        }
    }

    /// <summary>Drops the database if it exists, creates it empty and reads its level.</summary>
    /// <param name="connectionString">The target the guard allowed.</param>
    /// <param name="allowedName">The one database name the reset may drop.</param>
    /// <param name="localDataSource">The data source that counts as this PC.</param>
    /// <param name="readLevel">Reads the level of the new database. Tests replace it.</param>
    /// <param name="cancellationToken">Cancels the reset.</param>
    /// <returns>True when the new database has the required level.</returns>
    /// <exception cref="InvalidOperationException"><see cref="RequireAllowed"/> refuses the target. Nothing is opened first.</exception>
    public static async Task<bool> ResetAsync(string connectionString, string allowedName, string localDataSource, Func<string, CancellationToken, Task<int?>> readLevel, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(readLevel);
        RequireAllowed(connectionString, allowedName, localDataSource);

        var options = new DbContextOptionsBuilder<CspsDbContext>();
        CspsDbContextOptions.Configure(options, connectionString);
        var context = new CspsDbContext(options.Options);
        await using (context.ConfigureAwait(false))
        {
            SqlConnection.ClearAllPools();
            await context.Database.EnsureDeletedAsync(cancellationToken).ConfigureAwait(false);
            await context.GetService<IRelationalDatabaseCreator>().CreateAsync(cancellationToken).ConfigureAwait(false);
        }

        SqlConnection.ClearAllPools();
        return await readLevel(connectionString, cancellationToken).ConfigureAwait(false) == RequiredLevel;
    }
}
