using System.Globalization;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Guards;

/// <summary>Where the owner asked the run to go.</summary>
internal enum TargetChoice
{
    /// <summary>The local rehearsal database from the seams.</summary>
    Local,

    /// <summary>The live database, from the hidden prompt (16 D-17, D-19).</summary>
    Live,
}

/// <summary>
/// The result of <see cref="TargetGuard.Resolve"/>: the connection to use, or the refusal line. It never prints the connection string.
/// </summary>
internal sealed record TargetResolution
{
    /// <summary>Gets the connection string the run uses, or null when the target was refused.</summary>
    public string? Connection { get; init; }

    /// <summary>Gets the refusal line, or null when the target is allowed.</summary>
    public string? Refusal { get; init; }

    /// <summary>Gets a value indicating whether the target is on another server (so its name is shown and a real run asks for the name).</summary>
    public bool Remote { get; init; }

    /// <summary>Gets the server name to show for a remote target.</summary>
    public string Server { get; init; } = string.Empty;

    /// <summary>Gets the database name to show for a remote target.</summary>
    public string Database { get; init; } = string.Empty;

    /// <summary>Gets the warning line to print, or null.</summary>
    public string? Warning { get; init; }

    /// <summary>Gets a value indicating whether the owner must type the database name back before the run goes on.</summary>
    public bool NeedsTypedName { get; init; }

    /// <summary>Gives only the type name: a record would print the connection string.</summary>
    /// <returns>The type name.</returns>
    public override string ToString() => nameof(TargetResolution);
}

/// <summary>
/// Decides which database a run may use before any connection is opened (16 D-21, D-39). On this PC the tool writes only to the one allowed
/// database, and a deny list wins over the seams. A server that is not this PC needs <c>--live</c>. Lines hold no connection text.
/// </summary>
internal static class TargetGuard
{
    /// <summary>The database is not the one the tool may use.</summary>
    public const string NotRehearsal = "Refusing: this database is not the rehearsal database.";

    /// <summary>A server that is not on this PC was named without <c>--live</c>.</summary>
    public const string NeedsLive = "Refusing: a server that is not on this PC needs --live.";

    /// <summary>The connection string could not be read.</summary>
    public const string Unreadable = "Refusing: the connection string could not be read.";

    /// <summary>The connection string names a file to attach.</summary>
    public const string AttachFileNotAllowed = "Refusing: AttachDBFilename is not allowed.";

    /// <summary>The connection string names a failover partner.</summary>
    public const string FailoverPartnerNotAllowed = "Refusing: Failover Partner is not allowed.";

    /// <summary>The hidden prompt gave nothing (empty, or the input is redirected).</summary>
    public const string NoneEntered = "No connection string was entered.";

    /// <summary>The connection string names no database.</summary>
    public const string NoDatabase = "Refusing: the connection string must name the database.";

    /// <summary>The live connection is not encrypted (16 D-39).</summary>
    public const string NotEncrypted = "Refusing: the live connection must be encrypted (Encrypt=True or Strict).";

    /// <summary>The typed name is not the database name.</summary>
    public const string NameMismatch = "Refusing: the typed name is not the database name.";

    /// <summary>The server certificate is not checked; the owner records the choice (16 D-39).</summary>
    public const string TrustWarning = "Warning: the server certificate is not checked (TrustServerCertificate=True). Record this choice.";

    private const string BetsPrefix = "BetsLLC_";

    private static readonly string[] DeniedNames = ["CSPS_Dev", "CSPS_E2E", "CSPS_Legacy_Restore"];

    /// <summary>Tells whether a database name is on the deny list: the development and end-to-end databases, the legacy restore and any BetsLLC database.</summary>
    /// <param name="database">The database name.</param>
    /// <returns>True when the name is denied.</returns>
    public static bool IsDenied(string database)
    {
        ArgumentNullException.ThrowIfNull(database);

        var name = database.Trim();
        return name.StartsWith(BetsPrefix, StringComparison.OrdinalIgnoreCase) || DeniedNames.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Resolves the target of a run.</summary>
    /// <param name="choice">Local, or live after <c>--live</c>.</param>
    /// <param name="seams">The seams that hold the target and the allowed name.</param>
    /// <param name="realImport">True for a real import, which asks for the typed name on a remote target.</param>
    /// <returns>The connection to use, or the refusal.</returns>
    public static TargetResolution Resolve(TargetChoice choice, MigrationSeams seams, bool realImport)
    {
        ArgumentNullException.ThrowIfNull(seams);

        if (choice == TargetChoice.Local)
        {
            return Check(seams.LocalTargetConnection, seams, fromPrompt: false, realImport);
        }

        var typed = seams.PromptForConnection();
        return string.IsNullOrWhiteSpace(typed) ? Refuse(NoneEntered) : Check(typed, seams, fromPrompt: true, realImport);
    }

    /// <summary>Tells whether the typed line is exactly the database name of the target (16 D-21).</summary>
    /// <param name="resolution">The resolved target.</param>
    /// <param name="typed">The line the owner typed.</param>
    /// <returns>True when the name matches.</returns>
    public static bool Confirms(TargetResolution resolution, string? typed)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        return typed is not null && resolution.Database.Length > 0 && string.Equals(typed.Trim(), resolution.Database, StringComparison.Ordinal);
    }

    /// <summary>
    /// Reads who the target is: <c>server|database|create date</c>, the date from <c>sys.databases</c> in round-trip form. A database dropped and
    /// built again under the same name has a new date, so a dry run on the old one is refused (T-16-47).
    /// </summary>
    /// <param name="connectionString">The target.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The identity text.</returns>
    public static async Task<string> IdentityAsync(string connectionString, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var builder = new SqlConnectionStringBuilder(connectionString);
        var database = builder.InitialCatalog;
        var context = DiscoveryDbContext.Open(connectionString);
        await using (context.ConfigureAwait(false))
        {
            var created = await context.CatalogDatabases
                .Where(row => row.Name == database)
                .Select(static row => row.CreateDate)
                .Take(2)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            return created.Count == 1
                ? builder.DataSource + "|" + database + "|" + created[0].ToString("O", CultureInfo.InvariantCulture)
                : throw new InvalidOperationException("The target database is not in the catalog.");
        }
    }

    /// <summary>Counts the migrations the target has not applied yet and the ones it holds that this build does not carry (16 D-22). A database that cannot be reached is a failure, not a refusal.</summary>
    /// <param name="connectionString">The target.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The migrations still to apply, and the applied ones this build does not know.</returns>
    public static async Task<(int Pending, int Unknown)> MigrationDifferencesAsync(string connectionString, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var carried = MigrationHistory.Carried(connectionString);
        var applied = await MigrationHistory.AppliedAsync(connectionString, cancellationToken).ConfigureAwait(false);
        return (carried.Except(applied, StringComparer.Ordinal).Count(), applied.Except(carried, StringComparer.Ordinal).Count());
    }

    // The checks every target passes: readable, named, not denied, then the local rules or the remote rules by its data source.
    private static TargetResolution Check(string connection, MigrationSeams seams, bool fromPrompt, bool realImport)
    {
        if (Parse(connection) is not { } builder)
        {
            return Refuse(Unreadable);
        }

        if (!string.IsNullOrEmpty(builder.AttachDBFilename))
        {
            return Refuse(AttachFileNotAllowed);
        }

        if (!string.IsNullOrEmpty(builder.FailoverPartner))
        {
            return Refuse(FailoverPartnerNotAllowed);
        }

        if (IsDenied(builder.InitialCatalog))
        {
            return Refuse(NotRehearsal);
        }

        if (IsLocal(builder, seams))
        {
            return IsDenied(seams.AllowedLocalTarget) || !string.Equals(builder.InitialCatalog, seams.AllowedLocalTarget, StringComparison.OrdinalIgnoreCase)
                ? Refuse(NotRehearsal)
                : new TargetResolution { Connection = connection };
        }

        if (!fromPrompt)
        {
            return Refuse(NeedsLive);
        }

        if (builder.InitialCatalog.Length == 0)
        {
            return Refuse(NoDatabase);
        }

        if (builder.Encrypt != SqlConnectionEncryptOption.Mandatory && builder.Encrypt != SqlConnectionEncryptOption.Strict)
        {
            return Refuse(NotEncrypted);
        }

        return new TargetResolution
        {
            Connection = connection,
            Remote = true,
            Server = builder.DataSource,
            Database = builder.InitialCatalog,
            Warning = builder.TrustServerCertificate ? TrustWarning : null,
            NeedsTypedName = realImport,
        };
    }

    private static bool IsLocal(SqlConnectionStringBuilder builder, MigrationSeams seams) =>
        string.Equals(builder.DataSource, seams.LocalDataSource, StringComparison.OrdinalIgnoreCase);

    private static TargetResolution Refuse(string line) => new() { Refusal = line };

    private static SqlConnectionStringBuilder? Parse(string text)
    {
        try
        {
            return new SqlConnectionStringBuilder(text);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}
