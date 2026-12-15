using Csps.Legacy.Shared.Guards;
using Microsoft.Data.SqlClient;

namespace Csps.Legacy.Shared.Source;

/// <summary>The verdict on a source connection string.</summary>
/// <param name="Allowed">True when the tool may read this source.</param>
/// <param name="Reason">A fixed sentence. It never repeats the connection string.</param>
internal sealed record LegacySourceCheck(bool Allowed, string Reason);

/// <summary>
/// The one legacy restore the tool may read, and the guard that refuses everything else (D-07). Pure: it never opens a connection.
/// The check itself is <see cref="LegacySourceGuard"/>: the restore on LocalDB, or a disposable <c>CSPS_Test_{guid}</c> fake.
/// </summary>
internal static class LegacySource
{
    public const string DatabaseName = "CSPS_Legacy_Restore";
    public const string LocalDbInstance = LegacySourceGuard.LocalDbInstance;
    public const string ApplicationName = "Csps.LegacyFitCheck";

    private static readonly SourceWording Wording = new(
        @"The legacy source must be the (localdb)\MSSQLLocalDB instance, or a SQL Server container on this machine "
        + "addressed as 127.0.0.1,<port> or localhost,<port> (tests only).",
        "The legacy restore.",
        "The legacy source must be the restore on LocalDB or a disposable CSPS_Test database. Every other database is refused.");

    /// <summary>The fixed source: the restore on the default LocalDB instance. Built from constants only.</summary>
    public static string ConnectionString { get; } = new SqlConnectionStringBuilder
    {
        DataSource = LocalDbInstance,
        InitialCatalog = DatabaseName,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = ApplicationName,
    }.ConnectionString;

    public static LegacySourceCheck Check(string? connectionString) =>
        LegacySourceGuard.Check(connectionString, DatabaseName, Wording);

    /// <summary>Forces no pooling and the tool's application name on an allowed connection string.</summary>
    public static string Prepare(string connectionString)
    {
        ArgumentNullException.ThrowIfNull(connectionString);
        return new SqlConnectionStringBuilder(connectionString)
        {
            Pooling = false,
            ApplicationName = ApplicationName,
        }.ConnectionString;
    }
}
