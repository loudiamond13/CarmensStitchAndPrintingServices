using Csps.LegacyMigration.Hosting;
using Microsoft.Data.SqlClient;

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

        _ = realImport;
        return choice == TargetChoice.Local ? ResolveLocal(seams) : Refuse(NeedsLive);
    }

    private static TargetResolution ResolveLocal(MigrationSeams seams)
    {
        if (Parse(seams.LocalTargetConnection) is not { } builder)
        {
            return Refuse(Unreadable);
        }

        if (IsDenied(builder.InitialCatalog))
        {
            return Refuse(NotRehearsal);
        }

        if (!IsLocal(builder, seams))
        {
            return Refuse(NeedsLive);
        }

        return IsDenied(seams.AllowedLocalTarget) || !string.Equals(builder.InitialCatalog, seams.AllowedLocalTarget, StringComparison.OrdinalIgnoreCase)
            ? Refuse(NotRehearsal)
            : new TargetResolution { Connection = seams.LocalTargetConnection };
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
        catch (ArgumentException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
