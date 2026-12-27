using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyMigration.Hosting;

/// <summary>
/// What the tool needs from the machine it runs on, so tests can point it at throwaway databases. The connection strings are never read from
/// the command line and never printed.
/// </summary>
/// <param name="SourceConnection">The legacy restore the tool reads.</param>
/// <param name="LocalTargetConnection">The database the tool writes to: the local rehearsal database, or the live database after <c>--live</c> resolved it.</param>
/// <param name="Time">The clock.</param>
/// <param name="Files">The backup, the restore receipt and the dry-run receipt the source guards use (16 D-06, D-07).</param>
internal sealed record MigrationSeams(string SourceConnection, string LocalTargetConnection, TimeProvider Time, RunFiles Files)
{
    /// <summary>The start of the verified backup's SHA-256, as committed in <c>.planning/LEGACY-SCHEMA.md</c> (16 D-07).</summary>
    internal const string VerifiedHashPrefix = "c9100fb0a39086fc";

    internal const string ApplicationName = "Csps.LegacyMigration";

    internal const string RehearsalDatabaseName = "CSPS_Rehearsal";

    /// <summary>Gets the one local database the tool may write to (16 D-21). The deny list of <see cref="TargetGuard"/> still wins over it.</summary>
    public string AllowedLocalTarget { get; init; } = RehearsalDatabaseName;

    /// <summary>Gets the data source that counts as this PC. Any other data source is remote and needs <c>--live</c>.</summary>
    public string LocalDataSource { get; init; } = LegacySource.LocalDbInstance;

    /// <summary>Gets what asks for the live connection string and returns it, or null when nothing was typed (16 D-19). The default asks for nothing.</summary>
    public Func<string?> PromptForConnection { get; init; } = static () => null;

    /// <summary>Gets what reads the line the owner types back to confirm a live database name (16 D-21). The default reads nothing.</summary>
    public Func<string?> ReadConfirmation { get; init; } = static () => null;

    /// <summary>Gets the folder the private reconciliation report goes into; it must sit inside the git-ignored <c>_local</c> folder.</summary>
    public string PrivateReportFolder { get; init; } = string.Empty;

    /// <summary>Gets the repository root that holds the <c>_local</c> folder the private report must be inside; null finds the folder that holds the solution file. Only tests set it.</summary>
    public string? RepositoryRoot { get; init; }

    /// <summary>Gets the file the committed reconciliation summary of a rehearsal goes to.</summary>
    public string SummaryPath { get; init; } = string.Empty;

    /// <summary>Gets the file the committed summary of a run on the live database goes to.</summary>
    public string LiveSummaryPath { get; init; } = string.Empty;

    /// <summary>Gets the private file with the three Admins of the rehearsal (17 D-35). It is fixed on the owner's PC; only tests change it.</summary>
    public string RehearsalAdminsPath { get; init; } = string.Empty;

    /// <summary>Gets the private file with the Manager of the rehearsal. The rehearsal script checks it; the tool only compares its email with the Admins file. Only tests change it.</summary>
    public string RehearsalManagerPath { get; init; } = string.Empty;

    /// <summary>Gets which kind of database the run is on.</summary>
    public ReconcileDatabase Database { get; init; } = ReconcileDatabase.Rehearsal;

    /// <summary>Gets the people pairs the run treats as confirmed (16 D-46). Only tests change it.</summary>
    public ConfirmedPeople ConfirmedPeople { get; init; } = ConfirmedPeople.OwnerConfirmed;

    /// <summary>Gets how many orders a real import saves before it stops cleanly; null for no limit (<c>--stop-after-orders</c>).</summary>
    public int? StopAfterOrders { get; init; }

    /// <summary>Gets what runs inside the check before the first write of a real run, after the guard's own source checks and right before the fresh read of the restore, the people and the target. Only tests set it.</summary>
    public Func<Task> AfterPrepare { get; init; } = static () => Task.CompletedTask;

    /// <summary>Gets what runs in a real run after the closing unit is chosen and before the first record is saved. Only tests set it.</summary>
    public Func<Task> BeforeFirstSave { get; init; } = static () => Task.CompletedTask;

    /// <summary>Gets what runs inside the closing unit of a real run, after its records are saved and before the audit entry is saved. Only tests set it.</summary>
    public Func<Task> BeforeAuditSave { get; init; } = static () => Task.CompletedTask;

    /// <summary>The defaults on the owner's PC: the legacy restore and the rehearsal database on the default LocalDB instance, the files in <c>_local</c>, and the hidden prompt.</summary>
    /// <returns>The seams <c>Main</c> uses.</returns>
    public static MigrationSeams ForOwnerPc()
    {
        var root = RunFiles.RepositoryRoot();
        var phase = Path.Combine(root, ".planning", "phases", "17-legacy-data-cutover");
        return new MigrationSeams(OnLocalDb(LegacySource.DatabaseName), OnLocalDb(RehearsalDatabaseName), TimeProvider.System, RunFiles.OnOwnerPc(VerifiedHashPrefix))
        {
            PromptForConnection = static () => HiddenPrompt.ReadFromConsole(CancellationToken.None),
            ReadConfirmation = static () => HiddenPrompt.ReadTypedLine(CancellationToken.None),
            PrivateReportFolder = Path.Combine(root, RunFiles.LocalFolder, RunFiles.DryRunFolder),
            RehearsalAdminsPath = Path.Combine(root, RunFiles.LocalFolder, RunFiles.DryRunFolder, "rehearsal-admins.txt"),
            RehearsalManagerPath = Path.Combine(root, RunFiles.LocalFolder, RunFiles.DryRunFolder, "rehearsal-manager.txt"),
            SummaryPath = Path.Combine(phase, "17-REHEARSAL-RECONCILIATION.md"),
            LiveSummaryPath = Path.Combine(phase, "17-RECONCILIATION-SUMMARY.md"),
        };
    }

    /// <summary>Makes both prompts stop waiting when the token is cancelled.</summary>
    /// <param name="cancellationToken">The token of the run.</param>
    /// <returns>These seams with prompts that a cancel stops.</returns>
    public MigrationSeams WithPromptsStoppedBy(CancellationToken cancellationToken) =>
        this with
        {
            PromptForConnection = () => HiddenPrompt.ReadFromConsole(cancellationToken),
            ReadConfirmation = () => HiddenPrompt.ReadTypedLine(cancellationToken),
        };

    /// <summary>Gives only the type name: a record would print the connection strings.</summary>
    /// <returns>The type name.</returns>
    public override string ToString() => nameof(MigrationSeams);

    private static string OnLocalDb(string database) => new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = database,
        IntegratedSecurity = true,
        Pooling = false,
        ApplicationName = ApplicationName,
    }.ConnectionString;
}
