using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck;

/// <summary>The databases the discovery verbs read.</summary>
/// <param name="LegacyConnectionString">The legacy restore, read only.</param>
/// <param name="LiveCopyConnectionString">The private live copy that the review verb reads, read only. Empty for verbs that do not use it.</param>
internal sealed record DiscoveryTargets(string LegacyConnectionString, string LiveCopyConnectionString = "")
{
    /// <summary>The real target. It is a constant: no argument or environment value can change it.</summary>
    public static DiscoveryTargets Real { get; } = new(LegacySource.ConnectionString, LiveCopySource.ConnectionString);
}
