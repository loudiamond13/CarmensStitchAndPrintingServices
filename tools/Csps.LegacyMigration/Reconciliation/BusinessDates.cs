using System.Globalization;
using Csps.Domain.Time;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// The two date rules the reconciler applies to the raw legacy rows: the Manila date of a stored time, and the order number a legacy order
/// should have. A stored legacy time is read as UTC (07.1 D-24).
/// </summary>
internal static class BusinessDates
{
    private static readonly TimeZoneInfo BusinessZone = TimeZoneResolver.Resolve(null).Zone;

    /// <summary>Gets the Manila date of a stored legacy time.</summary>
    /// <param name="stored">The stored time, read as UTC.</param>
    /// <returns>The Manila date.</returns>
    public static DateOnly ManilaDate(DateTime stored) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(stored, DateTimeKind.Utc), BusinessZone));

    /// <summary>Gets the number a legacy order should have: <c>ORD-{Manila year of the order date}-L{id}</c>.</summary>
    /// <param name="order">The legacy order.</param>
    /// <returns>The number, or null when the order has no date.</returns>
    public static string? ExpectedNumber(FullOrdersRow order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return order.OrderDate is { } date
            ? string.Create(CultureInfo.InvariantCulture, $"ORD-{ManilaDate(date).Year:D4}-L{order.OrderId:D4}")
            : null;
    }
}
