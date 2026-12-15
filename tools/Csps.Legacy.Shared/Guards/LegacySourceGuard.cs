using System.Globalization;
using Csps.Legacy.Shared.Source;
using Microsoft.Data.SqlClient;

namespace Csps.Legacy.Shared.Guards;

/// <summary>The sentences one source uses when it refuses a connection or accepts it.</summary>
/// <param name="ServerRefusal">Said when the server is not LocalDB or a loopback container.</param>
/// <param name="AcceptedReason">Said when the named database on LocalDB is accepted.</param>
/// <param name="DatabaseRefusal">Said when the database is neither the named one nor a disposable test database.</param>
internal sealed record SourceWording(string ServerRefusal, string AcceptedReason, string DatabaseRefusal);

/// <summary>
/// The one check behind every legacy source (D-07, D-13, IN-04). Pure: it never opens a connection. Server first (the default LocalDB
/// instance, or a loopback container in tests), then the database: the one allowed name on LocalDB, or a disposable
/// <c>CSPS_Test_{guid}</c> fake.
/// </summary>
internal static class LegacySourceGuard
{
    public const string LocalDbInstance = @"(localdb)\MSSQLLocalDB";

    private static readonly string[] ContainerHosts = ["127.0.0.1", "localhost"];

    public static LegacySourceCheck Check(string? connectionString, string allowedDatabaseName, SourceWording wording)
    {
        ArgumentNullException.ThrowIfNull(wording);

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

        var onLocalDb = string.Equals(builder.DataSource.Trim(), LocalDbInstance, StringComparison.OrdinalIgnoreCase);
        if (!onLocalDb && !IsContainerAddress(builder.DataSource))
        {
            return Refused(wording.ServerRefusal);
        }

        var database = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database))
        {
            return Refused("The connection string names no database (Initial Catalog or Database).");
        }

        if (onLocalDb && string.Equals(database, allowedDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            return new LegacySourceCheck(true, wording.AcceptedReason);
        }

        if (TrialDatabaseName.IsDisposable(database))
        {
            return new LegacySourceCheck(true, "A disposable test database.");
        }

        return Refused(wording.DatabaseRefusal);
    }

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
