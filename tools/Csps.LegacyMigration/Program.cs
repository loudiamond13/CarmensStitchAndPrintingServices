using Csps.LegacyMigration.Hosting;

namespace Csps.LegacyMigration;

/// <summary>
/// The legacy import tool (Phase 16). Exit codes: 0 done, 1 failed, 2 refused, 64 usage error. The first argument is a verb from the verb table.
/// No option takes a connection string: the databases come from <see cref="MigrationSeams"/>, so nothing typed on the command line can point
/// the tool somewhere else.
/// </summary>
internal static class Program
{
    public const int Succeeded = 0;
    public const int Failed = 1;
    public const int Refused = 2;
    public const int UsageError = 64;

    // Verb name to handler. Later plans add their verbs here.
    private static readonly Dictionary<string, VerbHandler> Verbs = new(StringComparer.Ordinal);

    private delegate Task<int> VerbHandler(string[] args, MigrationSeams seams, TextWriter output, TextWriter error, CancellationToken cancellationToken);

    public static Task<int> Main(string[] args) =>
        RunAsync(args, MigrationSeams.ForOwnerPc(), Console.Out, Console.Error, CancellationToken.None);

    public static async Task<int> RunAsync(string[] args, MigrationSeams seams, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(seams);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (args.Length > 0 && Verbs.TryGetValue(args[0], out var handler))
        {
            return await handler(args[1..], seams, output, error, cancellationToken).ConfigureAwait(false);
        }

        await error.WriteLineAsync(UsageLine()).ConfigureAwait(false);
        return UsageError;
    }

    private static string UsageLine() =>
        Verbs.Count == 0
            ? "Usage: dotnet run --project tools/Csps.LegacyMigration -- <verb>. No verbs are available yet."
            : $"Usage: dotnet run --project tools/Csps.LegacyMigration -- <{string.Join('|', Verbs.Keys.Order(StringComparer.Ordinal))}>.";
}
