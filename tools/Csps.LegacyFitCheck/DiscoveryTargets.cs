using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck;

/// <summary>The one database the discovery verbs read.</summary>
/// <param name="LegacyConnectionString">The legacy restore, read only.</param>
internal sealed record DiscoveryTargets(string LegacyConnectionString)
{
    /// <summary>The real target. It is a constant: no argument or environment value can change it.</summary>
    public static DiscoveryTargets Real { get; } = new(LegacySource.ConnectionString);
}
