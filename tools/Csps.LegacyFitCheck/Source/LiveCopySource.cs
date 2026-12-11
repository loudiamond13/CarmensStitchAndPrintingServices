using Microsoft.Data.SqlClient;

namespace Csps.LegacyFitCheck.Source;

/// <summary>The one private live copy the review verb may read, and the guard that refuses everything else (D-13, D-21). Pure: it never opens a connection.</summary>
internal static class LiveCopySource
{
    public const string DatabaseName = "CSPS_RestoreDrill";

    /// <summary>The fixed live copy: the drill database on the default LocalDB instance. Built from constants only.</summary>
    public static string ConnectionString { get; } = new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = DatabaseName,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = LegacySource.ApplicationName,
    }.ConnectionString;

    public static LegacySourceCheck Check(string? connectionString) => new(false, "Not implemented.");

    public static string Prepare(string connectionString) => connectionString;
}
