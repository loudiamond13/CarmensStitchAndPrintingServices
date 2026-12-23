namespace Csps.Legacy.Shared.Mapping;

/// <summary>
/// The times a legacy record may carry (16 D-52): not before the earliest year in the legacy data, so the 1900-01-01 placeholder is caught,
/// and not after the start of the run. Nothing outside it is re-dated; the row is refused and listed.
/// </summary>
/// <param name="Earliest">The first instant allowed.</param>
/// <param name="RunStart">The last instant allowed.</param>
internal sealed record LegacyTimeWindow(DateTimeOffset Earliest, DateTimeOffset RunStart)
{
    /// <summary>
    /// The earliest year the legacy data holds. A reviewed constant: the Years column of .planning/LEGACY-SCHEMA.md starts at 2025
    /// (a test reads that file), so any earlier time is a placeholder or a typing slip.
    /// </summary>
    public const int EarliestYear = 2025;

    /// <summary>Gets a window with no bounds.</summary>
    public static LegacyTimeWindow Open { get; } = new(DateTimeOffset.MinValue, DateTimeOffset.MaxValue);

    /// <summary>Gets the first instant of <see cref="EarliestYear"/>, in UTC.</summary>
    public static DateTimeOffset EarliestInstant { get; } = new(EarliestYear, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Builds the window of one run.</summary>
    /// <param name="runStart">The start of the run.</param>
    /// <returns>The window from the earliest year to the run start.</returns>
    public static LegacyTimeWindow ForRun(DateTimeOffset runStart) => new(EarliestInstant, runStart);

    /// <summary>Gets the reason key when an instant is outside the window, or null when it is inside.</summary>
    /// <param name="instant">The created or updated time.</param>
    /// <returns><see cref="LegacyReasons.TimeBeforeEarliest"/>, <see cref="LegacyReasons.TimeAfterRunStart"/> or null.</returns>
    public string? Check(DateTimeOffset instant)
    {
        if (instant < Earliest)
        {
            return LegacyReasons.TimeBeforeEarliest;
        }

        return instant > RunStart ? LegacyReasons.TimeAfterRunStart : null;
    }
}
