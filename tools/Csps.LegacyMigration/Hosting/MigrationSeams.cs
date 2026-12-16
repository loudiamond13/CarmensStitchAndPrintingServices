using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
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
/// <param name="Files">The backup, the restore receipt and the dry-run receipt the source guards use (16 D-06, D-07).</param>
internal sealed record MigrationSeams(string SourceConnection, string LocalTargetConnection, TimeProvider Time, RunFiles Files)
{
    /// <summary>The start of the verified backup's SHA-256, as committed in <c>.planning/LEGACY-SCHEMA.md</c> (16 D-07).</summary>
    internal const string VerifiedHashPrefix = "c9100fb0a39086fc";

    internal const string ApplicationName = "Csps.LegacyMigration";

    internal const string RehearsalDatabaseName = "CSPS_Rehearsal";

    /// <summary>Gets the people pairs the run treats as confirmed (16 D-46). Only tests change it.</summary>
    public ConfirmedPeople ConfirmedPeople { get; init; } = ConfirmedPeople.OwnerConfirmed;

    /// <summary>Gets how many orders a real import saves before it stops cleanly; null for no limit (<c>--stop-after-orders</c>).</summary>
    public int? StopAfterOrders { get; init; }

    /// <summary>The defaults on the owner's PC: the legacy restore and the rehearsal database on the default LocalDB instance, and the files in <c>_local</c>.</summary>
    /// <returns>The seams <c>Main</c> uses.</returns>
    public static MigrationSeams ForOwnerPc() =>
        new(OnLocalDb(LegacySource.DatabaseName), OnLocalDb(RehearsalDatabaseName), TimeProvider.System, RunFiles.OnOwnerPc(VerifiedHashPrefix));

    private static string OnLocalDb(string database) => new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = database,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = ApplicationName,
    }.ConnectionString;
}
