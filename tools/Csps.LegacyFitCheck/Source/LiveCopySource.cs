using Csps.Legacy.Shared.Guards;
using Csps.Legacy.Shared.Source;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyFitCheck.Source;

/// <summary>
/// The one private live copy the review verb may read, and the guard that refuses everything else (D-13). The name is the restore-drill
/// database that owner ruling D-21 gives. Pure: it never opens a connection. The check itself is <see cref="LegacySourceGuard"/>: the
/// drill copy on LocalDB, or a disposable <c>CSPS_Test_{guid}</c> fake.
/// </summary>
internal static class LiveCopySource
{
    public const string DatabaseName = "CSPS_RestoreDrill";

    private static readonly SourceWording Wording = new(
        @"The live copy must be on the (localdb)\MSSQLLocalDB instance, or a SQL Server container on this machine "
        + "addressed as 127.0.0.1,<port> or localhost,<port> (tests only).",
        "The live copy.",
        $"The live copy must be {DatabaseName} on LocalDB or a disposable CSPS_Test database. Every other database is refused.");

    /// <summary>The fixed live copy: the drill database on the default LocalDB instance. Built from constants only.</summary>
    public static string ConnectionString { get; } = new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = DatabaseName,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = LegacySource.ApplicationName,
    }.ConnectionString;

    public static LegacySourceCheck Check(string? connectionString) =>
        LegacySourceGuard.Check(connectionString, DatabaseName, Wording);

    /// <summary>Forces no pooling and the tool's application name on an allowed connection string.</summary>
    public static string Prepare(string connectionString) => LegacySource.Prepare(connectionString);
}
