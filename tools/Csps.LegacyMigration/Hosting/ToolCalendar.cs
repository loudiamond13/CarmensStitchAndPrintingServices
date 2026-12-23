using Csps.Application.Ports;
using Csps.Domain.Time;

namespace Csps.LegacyMigration.Hosting;

/// <summary>The business calendar of the import: the given clock in the Asia/Manila business zone.</summary>
/// <param name="time">The clock.</param>
internal sealed class ToolCalendar(TimeProvider time) : IBusinessCalendar
{
    private static readonly (TimeZoneInfo Zone, ZoneSource Source) Business = TimeZoneResolver.Resolve(TimeZoneResolver.DefaultIana);

    /// <inheritdoc />
    public ValueTask<BusinessClock> GetClockAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(new BusinessClock(Business.Zone, Business.Source, time.GetUtcNow()));
}
