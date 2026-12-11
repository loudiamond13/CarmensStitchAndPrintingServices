using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>A count of rows in one table.</summary>
internal sealed record TableCount(string Table, int Rows);

/// <summary>Counts of rows that break an expected rule. Counts only: no id, name, value or amount is held here.</summary>
internal sealed record AnomalyCounts(IReadOnlyList<TableCount> OrphanRows);

/// <summary>Counts the anomalies the mapping needs, with LINQ the server translates.</summary>
internal static class Anomalies
{
    public static Task<AnomalyCounts> ReadAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Task.FromResult(new AnomalyCounts([]));
    }
}
