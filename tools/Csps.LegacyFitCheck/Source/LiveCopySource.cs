using System.Globalization;
using Csps.LegacyFitCheck.Trial;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyFitCheck.Source;

/// <summary>
/// The one private live copy the review verb may read, and the guard that refuses everything else (D-13). The name is the restore-drill
/// database that owner ruling D-21 gives. Pure: it never opens a connection. Server first (the default LocalDB instance, or a loopback
/// container in tests), then the database: the drill copy on LocalDB, or a disposable <c>CSPS_Test_{guid}</c> fake.
/// </summary>
internal static class LiveCopySource
{
    public const string DatabaseName = "CSPS_RestoreDrill";

    private const string ServerRefusal =
        @"The live copy must be on the (localdb)\MSSQLLocalDB instance, or a SQL Server container on this machine "
        + "addressed as 127.0.0.1,<port> or localhost,<port> (tests only).";

    private static readonly string[] ContainerHosts = ["127.0.0.1", "localhost"];

    /// <summary>The fixed live copy: the drill database on the default LocalDB instance. Built from constants only.</summary>
    public static string ConnectionString { get; } = new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = DatabaseName,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = LegacySource.ApplicationName,
    }.ConnectionString;

    public static LegacySourceCheck Check(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Refused("No connection string was given.");
        }

        SqlConnectionStringBuilder builder;
        try
        {
            builder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (Exception error) when (error is ArgumentException or FormatException or KeyNotFoundException or InvalidOperationException)
        {
            return Refused("The connection string could not be read.");
        }

        if (!string.IsNullOrEmpty(builder.AttachDBFilename))
        {
            return Refused("AttachDBFilename is not allowed. Name the database with Initial Catalog instead.");
        }

        if (!string.IsNullOrEmpty(builder.FailoverPartner))
        {
            return Refused("Failover Partner is not allowed: it names a second server. Remove it.");
        }

        var onLocalDb = string.Equals(builder.DataSource.Trim(), LegacySource.LocalDbInstance, StringComparison.OrdinalIgnoreCase);
        if (!onLocalDb && !IsContainerAddress(builder.DataSource))
        {
            return Refused(ServerRefusal);
        }

        var database = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database))
        {
            return Refused("The connection string names no database (Initial Catalog or Database).");
        }

        if (onLocalDb && string.Equals(database, DatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            return new LegacySourceCheck(true, "The live copy.");
        }

        if (TrialDatabaseName.IsDisposable(database))
        {
            return new LegacySourceCheck(true, "A disposable test database.");
        }

        return Refused($"The live copy must be {DatabaseName} on LocalDB or a disposable CSPS_Test database. Every other database is refused.");
    }

    /// <summary>Forces no pooling and the tool's application name on an allowed connection string.</summary>
    public static string Prepare(string connectionString) => LegacySource.Prepare(connectionString);

    private static bool IsContainerAddress(string dataSource)
    {
        var parts = dataSource.Trim().Split(',');
        return parts.Length == 2
            && ContainerHosts.Contains(parts[0], StringComparer.OrdinalIgnoreCase)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var port)
            && port is >= 1 and <= 65535;
    }

    private static LegacySourceCheck Refused(string reason) => new(false, reason);
}
