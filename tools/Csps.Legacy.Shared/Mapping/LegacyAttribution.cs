namespace Csps.Legacy.Shared.Mapping;

/// <summary>The who-and-when rules of the approved mapping (MIG-10, 15 D-10, D-18, D-32, D-33, 16 D-36).</summary>
internal static class LegacyAttribution
{
    /// <summary>Reads a stored legacy time as UTC, keeping milliseconds, at offset zero.</summary>
    public static DateTimeOffset AsUtc(DateTime stored) => new(DateTime.SpecifyKind(stored, DateTimeKind.Utc));
}
