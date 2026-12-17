namespace Csps.LegacyMigration.Reports;

/// <summary>
/// Tells whether a report folder is inside the repository's own <c>_local</c> folder, the one place the private report may go. Both paths are
/// fully resolved first, links included, so a link, a <c>..</c> segment or an outside folder that happens to be named <c>_local</c> cannot pass.
/// </summary>
internal static class LocalFolder
{
    private const string LocalSegment = "_local";
    private const string SolutionFile = "Csps.slnx";
    private const int MaxLinkDepth = 32;

    /// <summary>Tells whether the folder equals or lies under <c>{repositoryRoot}/_local</c> after both are resolved through links.</summary>
    /// <param name="folder">The report folder; it may not exist yet.</param>
    /// <param name="repositoryRoot">The repository root, or null to find the folder that holds the solution file.</param>
    /// <returns>True when the folder is inside; false when it is outside or no repository root is found.</returns>
    public static bool IsInside(string folder, string? repositoryRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        var root = repositoryRoot ?? FindRepositoryRoot();
        if (string.IsNullOrWhiteSpace(root))
        {
            return false;
        }

        var local = Resolve(Path.Combine(root, LocalSegment), 0);
        var target = Resolve(folder, 0);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var inside = target.Equals(local, comparison) || target.StartsWith(local + Path.DirectorySeparatorChar, comparison);
        return inside && target.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(segment => segment.Equals(LocalSegment, comparison));
    }

    /// <summary>Tells whether the repository's own <c>_local</c> folder is itself a link to another place. The private report is refused then, on purpose.</summary>
    /// <param name="repositoryRoot">The repository root, or null to find the folder that holds the solution file.</param>
    /// <returns>True when <c>_local</c> is a link; false when it is a plain folder, does not exist, or no repository root is found.</returns>
    public static bool IsItselfALink(string? repositoryRoot)
    {
        var root = repositoryRoot ?? FindRepositoryRoot();
        if (string.IsNullOrWhiteSpace(root))
        {
            return false;
        }

        var local = Path.Combine(root, LocalSegment);
        return Directory.Exists(local) && new DirectoryInfo(local).ResolveLinkTarget(returnFinalTarget: false) is not null;
    }

    /// <summary>Finds the folder that holds the solution file, looking up from the current folder and then from the app folder.</summary>
    /// <returns>The repository root, or null when none holds the solution file.</returns>
    public static string? FindRepositoryRoot() => FindRepositoryRoot([Environment.CurrentDirectory, AppContext.BaseDirectory]);

    /// <summary>Finds the folder that holds the solution file, looking up from each start folder in turn.</summary>
    /// <param name="starts">The folders to start from.</param>
    /// <returns>The repository root, or null when none holds the solution file.</returns>
    internal static string? FindRepositoryRoot(IEnumerable<string> starts)
    {
        foreach (var start in starts)
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }
        }

        return null;
    }

    // Walks the path from its root. A segment that is a link is replaced by its final target; segments that do not exist yet are kept as written.
    private static string Resolve(string path, int depth)
    {
        var full = Path.GetFullPath(path);
        var current = Path.GetPathRoot(full) ?? string.Empty;
        var segments = full[current.Length..].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < segments.Length; index++)
        {
            var next = Path.Combine(current, segments[index]);
            if (!Directory.Exists(next))
            {
                return Path.Combine([current, .. segments[index..]]);
            }

            var link = depth < MaxLinkDepth ? new DirectoryInfo(next).ResolveLinkTarget(returnFinalTarget: true) : null;
            current = link is null ? next : Resolve(link.FullName, depth + 1);
        }

        return current;
    }
}
