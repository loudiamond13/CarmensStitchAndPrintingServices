using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;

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

    /// <summary>The one option the import verbs take.</summary>
    public const string DryRunOption = "--dry-run";

    /// <summary>The runbook warning shown with the usage line (16 D-45, P2-06).</summary>
    public const string RunbookLine = "Never run the import against a database staff have started using.";

    private const string CancelledMessage = "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved.";

    private const string FailedMessage = "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Run the dry run again, and if it fails the same way, ask for help.";

    // Verb name to its handler and the options it accepts. Later plans add their verbs here.
    private static readonly IReadOnlyDictionary<string, Verb> Verbs = new Dictionary<string, Verb>(StringComparer.Ordinal)
    {
        ["dry-run"] = new([DryRunOption], static (_, seams, output, error, token) => ImportCommand.RunAsync(seams, dryRun: true, output, error, token)),
        ["import"] = new([DryRunOption], static (options, seams, output, error, token) => ImportCommand.RunAsync(seams, options.Contains(DryRunOption), output, error, token)),
    };

    /// <summary>What a verb does with the options it was given.</summary>
    /// <param name="options">The options after the verb; each is one the verb accepts.</param>
    /// <param name="seams">The databases and the clock.</param>
    /// <param name="output">Where the progress lines go.</param>
    /// <param name="error">Where the problem lines go.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The exit code.</returns>
    internal delegate Task<int> VerbHandler(IReadOnlySet<string> options, MigrationSeams seams, TextWriter output, TextWriter error, CancellationToken cancellationToken);

    /// <summary>One entry of the verb table.</summary>
    /// <param name="AllowedOptions">The options the verb accepts.</param>
    /// <param name="Handler">The verb's work.</param>
    internal sealed record Verb(IReadOnlyCollection<string> AllowedOptions, VerbHandler Handler);

    public static async Task<int> Main(string[] args)
    {
        using var cancel = new CancellationTokenSource();
        ConsoleCancelEventHandler onCancel = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancel.Cancel();
        };
        Console.CancelKeyPress += onCancel;
        try
        {
            return await RunAsync(args, MigrationSeams.ForOwnerPc(), Console.Out, Console.Error, cancel.Token).ConfigureAwait(false);
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
        }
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

        try
        {
            return await found.Verb.Handler(found.Options, seams, output, error, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await error.WriteLineAsync(CancelledMessage).ConfigureAwait(false);
            return Failed;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            await error.WriteLineAsync(FailedMessage).ConfigureAwait(false);
            return Failed;
        }
    }

    // "--dry-run" alone means the dry-run verb. Any option the verb does not accept is a usage error.
    private static (Verb Verb, HashSet<string> Options)? ChooseVerb(string[] args, IReadOnlyDictionary<string, Verb> verbs)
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

        var options = args[1..].ToHashSet(StringComparer.Ordinal);
        if (args.Length - 1 != options.Count || options.Any(option => !verb.AllowedOptions.Contains(option)))
        {
            return null;
        }

        return (verb, options);
    }

    private static string UsageText(IReadOnlyDictionary<string, Verb> verbs) =>
        $"Usage: dotnet run --project tools/Csps.LegacyMigration -- <{string.Join('|', verbs.Keys.Order(StringComparer.Ordinal))}> [{DryRunOption}]." + Environment.NewLine + RunbookLine;
}
