using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Importing;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyMigration.Hosting;

/// <summary>
/// What the tool needs from the machine it runs on, so tests can point it at throwaway databases. The connection strings are never read from
/// the command line and never printed.
/// </summary>
/// <param name="SourceConnection">The legacy restore the tool reads.</param>
/// <param name="LocalTargetConnection">The local rehearsal database the tool writes to.</param>
/// <param name="Time">The clock.</param>
internal sealed record MigrationSeams(string SourceConnection, string LocalTargetConnection, TimeProvider Time)
{
    /// <summary>Gets the people pairs the run treats as confirmed (16 D-46). Only tests change it.</summary>
    public ConfirmedPeople ConfirmedPeople { get; init; } = ConfirmedPeople.OwnerConfirmed;

    /// <summary>Gets how many orders a real import saves before it stops cleanly; null for no limit (<c>--stop-after-orders</c>).</summary>
    public int? StopAfterOrders { get; init; }

    internal const string ApplicationName = "Csps.LegacyMigration";

    internal const string RehearsalDatabaseName = "CSPS_Rehearsal";

    /// <summary>The defaults on the owner's PC: the legacy restore and the rehearsal database on the default LocalDB instance.</summary>
    /// <returns>The seams <c>Main</c> uses.</returns>
    public static MigrationSeams ForOwnerPc() =>
        new(OnLocalDb(LegacySource.DatabaseName), OnLocalDb(RehearsalDatabaseName), TimeProvider.System);

    private static string OnLocalDb(string database) => new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = database,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = ApplicationName,
    }.ConnectionString;
}
