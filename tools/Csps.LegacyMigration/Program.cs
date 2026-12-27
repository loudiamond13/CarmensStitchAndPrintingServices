using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Rehearsal;

namespace Csps.LegacyMigration;

/// <summary>
/// The legacy import tool (Phase 16). Exit codes: 0 done, 1 failed or cancelled, 2 refused before anything was written, 64 usage error.
/// The first argument is a verb from the verb table; <c>--dry-run</c> alone is the same as the <c>dry-run</c> verb. No option takes a connection
/// string: the databases come from <see cref="MigrationSeams"/>, so nothing typed on the command line can point the tool somewhere else.
/// Nothing the tool prints holds exception text, a server or database name, or a stack trace.
/// </summary>
internal static class Program
{
    public const int Succeeded = 0;
    public const int Failed = 1;
    public const int Refused = 2;
    public const int UsageError = 64;

    /// <summary>The flag the import verbs take.</summary>
    public const string DryRunOption = "--dry-run";

    /// <summary>The option that stops a real import cleanly after a number of orders; it takes a whole number above zero.</summary>
    public const string StopAfterOrdersOption = "--stop-after-orders";

    /// <summary>The option that sends the run to the live database; the connection string comes from the hidden prompt (16 D-17, D-19).</summary>
    public const string LiveOption = "--live";

    /// <summary>The sentence shown when <c>--stop-after-orders</c> is combined with <c>--live</c> (16 D-55).</summary>
    public const string StopAfterLiveRefusal = "--stop-after-orders works only on the local rehearsal database, not with --live.";

    /// <summary>The runbook warning shown with the usage line (16 D-45).</summary>
    public const string RunbookLine = "Never run the import against a database staff have started using.";

    private const string CancelledMessage = "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved.";

    private const string FailedBeforeWritesMessage = "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Fix the problem named by the step and run the dry run again. If it fails the same way, ask for help.";

    private const string FailedMessage = "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Run the import again to finish: what is already saved is skipped. If it asks for a dry run first, do that and then run the import. If it fails the same way, ask for help.";

    private const string FailedReconcileMessage = "The reconcile failed with an unexpected error. No details are printed. Check that both databases can be reached and run it again.";

    private const string RehearsalReadyMessage = "Rehearsal database ready.";

    private const string RehearsalLevelMessage = "The rehearsal database's compatibility level is not 170.";

    private const string RehearsalResetFailedMessage = "The rehearsal database could not be reset. No details are printed. Check that LocalDB is running and that nothing else is using the rehearsal database, then run it again.";

    private const string RehearsalResetStoppedMessage = "The reset was stopped. Run rehearsal-reset again before the next step.";

    private const string AdminsFileReadyMessage = "Admins file: 3 people, ready.";

    private const string AdminsAddedMessage = "Admins added: 3.";

    private const string AdminsFailedMessage = "The Admins could not be added to the rehearsal database, so none was added. No details are printed, because they can hold names or emails. Check that no email in the Admins file is also the Manager's email, then start the rehearsal again.";

    private const string AdminsStoppedMessage = "The command was stopped. Start the rehearsal again.";

    // Verb name to its handler and the options it accepts. Each verb says whether it writes without --dry-run.
    internal static readonly IReadOnlyDictionary<string, Verb> Verbs = new Dictionary<string, Verb>(StringComparer.Ordinal)
    {
        ["dry-run"] = new([DryRunOption, LiveOption], static (_, seams, output, error, progress, token) => ImportCommand.RunAsync(seams, dryRun: true, progress, output, error, token), WritesWithoutDryRun: false),
        ["import"] = new([DryRunOption, StopAfterOrdersOption, LiveOption], static (options, seams, output, error, progress, token) => ImportCommand.RunAsync(seams, options.Contains(DryRunOption), progress, output, error, token), WritesWithoutDryRun: true),
        ["reconcile"] = new([LiveOption], static (_, seams, output, error, progress, token) => ReconcileAsync(seams, output, error, progress, token), WritesWithoutDryRun: false),
        ["rehearsal-admins"] = new([DryRunOption], static (options, seams, output, error, _, token) => RehearsalAdminsAsync(seams, options.Contains(DryRunOption), output, error, token), WritesWithoutDryRun: true),
        ["rehearsal-reset"] = new([], static (_, seams, output, error, _, token) => RehearsalResetAsync(seams, RehearsalDatabase.ReadLevelAsync, output, error, token), WritesWithoutDryRun: true),
    };

    /// <summary>What a verb does with the options it was given.</summary>
    /// <param name="options">The options after the verb; each is one the verb accepts.</param>
    /// <param name="seams">The databases and the clock.</param>
    /// <param name="output">Where the progress lines go.</param>
    /// <param name="error">Where the problem lines go.</param>
    /// <param name="progress">Where the verb notes its step and the last record it reached.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    internal delegate Task<int> VerbHandler(IReadOnlySet<string> options, MigrationSeams seams, TextWriter output, TextWriter error, RunProgress progress, CancellationToken cancellationToken);

    /// <summary>One entry of the verb table.</summary>
    /// <param name="AllowedOptions">The options the verb accepts.</param>
    /// <param name="Handler">The verb's work.</param>
    /// <param name="WritesWithoutDryRun">True when the verb writes to the target unless <c>--dry-run</c> is given (the import). Every verb states it.</param>
    internal sealed record Verb(IReadOnlyCollection<string> AllowedOptions, VerbHandler Handler, bool WritesWithoutDryRun);

    public static async Task<int> Main(string[] args)
    {
        using var cancel = new CancellationTokenSource();
        ConsoleCancelEventHandler onCancel = (_, eventArgs) => eventArgs.Cancel = KeepRunning(cancel);
        Console.CancelKeyPress += onCancel;
        try
        {
            return await RunAsync(args, MigrationSeams.ForOwnerPc().WithPromptsStoppedBy(cancel.Token), Console.Out, Console.Error, cancel.Token).ConfigureAwait(false);
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
        }
    }

    /// <summary>
    /// Handles one Ctrl+C. The first press asks the run to stop and keeps the process alive so it can finish cleanly; a second press lets the
    /// process end, for a run that is slow to stop.
    /// </summary>
    /// <param name="cancel">The source that cancels the run.</param>
    /// <returns>True to keep the process alive (the first press), false to let it end.</returns>
    internal static bool KeepRunning(CancellationTokenSource cancel)
    {
        ArgumentNullException.ThrowIfNull(cancel);

        var first = !cancel.IsCancellationRequested;
        cancel.Cancel();
        return first;
    }

    public static Task<int> RunAsync(string[] args, MigrationSeams seams, TextWriter output, TextWriter error, CancellationToken cancellationToken) =>
        RunAsync(args, Verbs, seams, output, error, cancellationToken);

    /// <summary>Runs the tool with a given verb table, so a test can add a verb that fails.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="verbs">The verb table.</param>
    /// <param name="seams">The databases and the clock.</param>
    /// <param name="output">Where the progress lines go.</param>
    /// <param name="error">Where the problem lines go.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    internal static async Task<int> RunAsync(
        string[] args,
        IReadOnlyDictionary<string, Verb> verbs,
        MigrationSeams seams,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(verbs);
        ArgumentNullException.ThrowIfNull(seams);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var chosen = ChooseVerb(args, verbs);
        if (chosen is not { } found)
        {
            await error.WriteLineAsync(UsageText(verbs)).ConfigureAwait(false);
            return UsageError;
        }

        var live = found.Options.Contains(LiveOption);
        if (live && found.StopAfterOrders is not null)
        {
            await error.WriteLineAsync(StopAfterLiveRefusal).ConfigureAwait(false);
            return UsageError;
        }

        var progress = new RunProgress();
        var isDryRun = found.Name == "dry-run" || found.Options.Contains(DryRunOption);
        try
        {
            var log = new RunLog(output, error, dryRun: false);
            var target = TargetGuard.Resolve(live ? TargetChoice.Live : TargetChoice.Local, seams, realImport: found.Verb.WritesWithoutDryRun && !isDryRun);
            if (live)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (target.Refusal is { } refusal)
            {
                await log.RefusedAsync(refusal).ConfigureAwait(false);
                return Refused;
            }

            if (target.Remote)
            {
                await log.TargetShownAsync(target.Server, target.Database).ConfigureAwait(false);
                if (target.Warning is { } warning)
                {
                    await log.NoticeAsync(warning).ConfigureAwait(false);
                }

                if (target.NeedsTypedName)
                {
                    await log.TypeNameAsync().ConfigureAwait(false);
                    var typedName = seams.ReadConfirmation();
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!TargetGuard.Confirms(target, typedName))
                    {
                        await log.RefusedAsync(TargetGuard.NameMismatch).ConfigureAwait(false);
                        return Refused;
                    }
                }
            }

            // The resolved target picks the summary file, not the option: --live can point at this PC.
            var run = seams with
            {
                LocalTargetConnection = target.Connection!,
                Database = target.Remote ? ReconcileDatabase.Live : ReconcileDatabase.Rehearsal,
                SummaryPath = target.Remote ? seams.LiveSummaryPath : seams.SummaryPath,
            };
            if (found.StopAfterOrders is { } limit)
            {
                run = run with { StopAfterOrders = limit };
            }

            return await found.Verb.Handler(found.Options, run, output, error, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // Whatever the failure was (a cancelled SQL call can surface as another exception type), a requested cancel is reported as a cancel.
            await error.WriteLineAsync(CancelledMessage).ConfigureAwait(false);
            await new RunLog(output, error, dryRun: false).InterruptedAsync(progress).ConfigureAwait(false);
            return Failed;
        }
        catch (Exception)
        {
            await error.WriteLineAsync(FailureAdvice(progress, isDryRun)).ConfigureAwait(false);
            await new RunLog(output, error, dryRun: false).InterruptedAsync(progress).ConfigureAwait(false);
            return Failed;
        }
    }

    // Reads both databases again, compares them and writes the private report and the committed summary. The reports are printed as written or as refused.
    private static async Task<int> ReconcileAsync(MigrationSeams seams, TextWriter output, TextWriter error, RunProgress progress, CancellationToken cancellationToken)
    {
        progress.Enter(RunStep.Reconciling);
        var outcome = await ReconcileCommand.RunAsync(new ReconcileRequest(seams.SourceConnection, seams.LocalTargetConnection, seams.PrivateReportFolder, seams.SummaryPath, seams.Time, seams.RepositoryRoot, seams.Database), cancellationToken).ConfigureAwait(false);
        await new RunLog(output, error, dryRun: false).ReconciledAsync(outcome).ConfigureAwait(false);
        return outcome.ExitCode;
    }

    /// <summary>Drops the rehearsal database and creates it empty, then checks its level. The target guard has already limited the run to the one allowed database.</summary>
    /// <param name="seams">The seams that hold the target.</param>
    /// <param name="readLevel">Reads the level of the new database.</param>
    /// <param name="output">Where the progress line goes.</param>
    /// <param name="error">Where the problem line goes.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    internal static async Task<int> RehearsalResetAsync(MigrationSeams seams, Func<string, CancellationToken, Task<int?>> readLevel, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        bool levelOk;
        try
        {
            levelOk = await RehearsalDatabase.ResetAsync(seams.LocalTargetConnection, seams.AllowedLocalTarget, seams.LocalDataSource, readLevel, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            await error.WriteLineAsync(RehearsalResetStoppedMessage).ConfigureAwait(false);
            return Failed;
        }
        catch (Exception)
        {
            await error.WriteLineAsync(RehearsalResetFailedMessage).ConfigureAwait(false);
            return Failed;
        }

        if (!levelOk)
        {
            await error.WriteLineAsync(RehearsalLevelMessage).ConfigureAwait(false);
            return Failed;
        }

        await output.WriteLineAsync(RehearsalReadyMessage).ConfigureAwait(false);
        return Succeeded;
    }

    /// <summary>The <c>rehearsal-admins</c> verb: adds the three Admins of the private file to the rehearsal database (17 D-35), or only checks the file. Nothing it prints holds text from the file.</summary>
    /// <param name="seams">The seams that hold the target and the file.</param>
    /// <param name="dryRun">True to check the file and connect to nothing.</param>
    /// <param name="output">Where the progress line goes.</param>
    /// <param name="error">Where the problem line goes.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    internal static async Task<int> RehearsalAdminsAsync(MigrationSeams seams, bool dryRun, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        try
        {
            var file = await RehearsalAdminsFile.ReadAsync(seams.RehearsalAdminsPath, cancellationToken).ConfigureAwait(false);
            if ((file.Refusal ?? await file.SameEmailAsManagerAsync(seams.RehearsalManagerPath, cancellationToken).ConfigureAwait(false)) is { } refusal)
            {
                await error.WriteLineAsync(refusal).ConfigureAwait(false);
                return Refused;
            }

            if (!dryRun)
            {
                await RehearsalAdmins.AddAsync(seams, file.People, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            await error.WriteLineAsync(AdminsStoppedMessage).ConfigureAwait(false);
            return Failed;
        }
        catch (Exception)
        {
            await error.WriteLineAsync(AdminsFailedMessage).ConfigureAwait(false);
            return Failed;
        }

        await output.WriteLineAsync(dryRun ? AdminsFileReadyMessage : AdminsAddedMessage).ConfigureAwait(false);
        return Succeeded;
    }

    // The advice after an unexpected error depends on where the run was: a reconcile, a dry run or a failure before any write, or a failure after writes began.
    private static string FailureAdvice(RunProgress progress, bool isDryRun) =>
        progress.Step == RunStep.Reconciling ? FailedReconcileMessage
        : isDryRun || progress.Step < RunStep.SavingOrders ? FailedBeforeWritesMessage
        : FailedMessage;

    // "--dry-run" alone means the dry-run verb. Any option the verb does not accept is a usage error. "--stop-after-orders" takes one whole number above zero.
    private static (string Name, Verb Verb, HashSet<string> Options, int? StopAfterOrders)? ChooseVerb(string[] args, IReadOnlyDictionary<string, Verb> verbs)
    {
        if (args.Length == 0)
        {
            return null;
        }

        var name = args[0] == DryRunOption && args.Length == 1 ? "dry-run" : args[0];
        if (!verbs.TryGetValue(name, out var verb))
        {
            return null;
        }

        var options = new HashSet<string>(StringComparer.Ordinal);
        int? stopAfter = null;
        for (var index = 1; index < args.Length; index++)
        {
            var option = args[index];
            if (!verb.AllowedOptions.Contains(option) || options.Contains(option))
            {
                return null;
            }

            options.Add(option);
            if (option == StopAfterOrdersOption)
            {
                if (index + 1 >= args.Length || !int.TryParse(args[index + 1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var count) || count < 1)
                {
                    return null;
                }

                stopAfter = count;
                index++;
            }
        }

        return (name, verb, options, stopAfter);
    }

    private static string UsageText(IReadOnlyDictionary<string, Verb> verbs) =>
        $"Usage: dotnet run --project tools/Csps.LegacyMigration -- <{string.Join('|', verbs.Keys.Order(StringComparer.Ordinal))}> [{DryRunOption}] [{StopAfterOrdersOption} <n>] [{LiveOption}]." + Environment.NewLine + RunbookLine;
}
