using Csps.LegacyFitCheck.Discovery;

namespace Csps.LegacyFitCheck;

/// <summary>
/// The legacy fit check (Phase 7.1) and its discovery verbs. Exit codes: 0 done, 1 failed, 2 refused, 64 usage error. With no
/// arguments it runs the fit check; the two verbs are <c>schema</c> and <c>review</c>. No verb takes a value: the legacy restore and the trial server are
/// constants in <see cref="FitCheckTargets"/> and <see cref="DiscoveryTargets"/>, so nothing typed or set in the environment can
/// point it somewhere else. Full findings go under _local only.
/// </summary>
internal static class Program
{
    public const int Succeeded = 0;
    public const int Failed = 1;
    public const int Refused = 2;
    public const int UsageError = 64;

    private const string SolutionFile = "Csps.slnx";

    public static Task<int> Main(string[] args) =>
        RunAsync(args, Console.Out, Console.Error, CancellationToken.None);

    public static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (!Accepts(args))
        {
            await error.WriteLineAsync("Usage: dotnet run --project tools/Csps.LegacyFitCheck [-- schema | -- review] (no argument runs the fit check; schema writes the counts-only schema facts; review writes the counts-only review summary).").ConfigureAwait(false);
            return UsageError;
        }

        var root = FindRepoRoot(AppContext.BaseDirectory);
        if (root is null)
        {
            await error.WriteLineAsync("Failed: the repository folder was not found.").ConfigureAwait(false);
            return Failed;
        }

        var localRoot = Path.Combine(root, "_local");
        return args switch
        {
            ["schema"] => await DiscoveryRunner.SchemaAsync(DiscoveryTargets.Real, localRoot, TimeProvider.System, output, error, cancellationToken).ConfigureAwait(false),
            ["review"] => await ReviewRunner.RunAsync(DiscoveryTargets.Real, localRoot, TimeProvider.System, output, error, cancellationToken).ConfigureAwait(false),
            _ => await FitCheckRunner.RunAsync(FitCheckTargets.Real, localRoot, TimeProvider.System, output, error, cancellationToken).ConfigureAwait(false),
        };
    }

    /// <summary>True for the argument lists the tool runs: none, or exactly one fixed verb.</summary>
    internal static bool Accepts(string[] args) => args is [] or ["schema"] or ["review"];

    private static string? FindRepoRoot(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
            {
                return directory.FullName;
            }
        }

        return null;
    }
}
