namespace Csps.LegacyFitCheck.Discovery;

/// <summary>The review verb: reads the legacy restore and the private live copy, read-only, and writes a counts-only summary.</summary>
internal static class ReviewRunner
{
    public static Task<int> RunAsync(
        DiscoveryTargets targets,
        string localRoot,
        TimeProvider time,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken,
        FitCheckHooks? hooks = null) =>
        Task.FromResult(Program.Failed);
}
