namespace Csps.LegacyFitCheck.Discovery;

/// <summary>Skeleton for the RED commit: the schema verb is not built yet.</summary>
internal static class DiscoveryRunner
{
    public static Task<int> SchemaAsync(
        DiscoveryTargets targets,
        string localRoot,
        TimeProvider time,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken,
        FitCheckHooks? hooks = null) =>
        Task.FromResult(Program.Failed);
}
