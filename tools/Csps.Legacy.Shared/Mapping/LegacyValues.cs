namespace Csps.Legacy.Shared.Mapping;

/// <summary>What the mapping did with one value.</summary>
internal enum ValueState
{
    /// <summary>The value fits as it is.</summary>
    Kept,

    /// <summary>The value was changed by an automatic fix the map names (16 D-02): trimmed edges, or zeros past two decimals dropped.</summary>
    Transformed,

    /// <summary>The value does not fit and is not changed; the row is rejected (16 D-01).</summary>
    Rejected,
}

/// <summary>A value after the mapping's check.</summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="Value">The value to use: the fixed one when Transformed, the given one otherwise.</param>
/// <param name="State">What happened to it.</param>
/// <param name="ReasonKey">The reason key for Transformed and Rejected; null when Kept.</param>
internal readonly record struct LegacyValue<T>(T Value, ValueState State, string? ReasonKey);

/// <summary>The only two automatic fixes the map allows (16 D-02): trim the edges of text, and keep money at two decimals when the rest are zeros.</summary>
internal static class LegacyValues
{
    private const int MoneyScale = 2;

    /// <summary>Keeps money at two decimals. Zeros past the second decimal are dropped and listed; a nonzero third or fourth decimal is rejected, never rounded.</summary>
    /// <param name="amount">The legacy amount, as read.</param>
    /// <returns>The kept, transformed or rejected amount.</returns>
    public static LegacyValue<decimal> Money(decimal amount)
    {
        var rounded = decimal.Round(amount, MoneyScale, MidpointRounding.AwayFromZero);
        if (rounded != amount)
        {
            return new LegacyValue<decimal>(amount, ValueState.Rejected, LegacyReasons.MoneyExtraDecimals);
        }

        return amount.Scale > MoneyScale
            ? new LegacyValue<decimal>(rounded, ValueState.Transformed, LegacyReasons.MoneyTwoDecimals)
            : new LegacyValue<decimal>(amount, ValueState.Kept, null);
    }

    /// <summary>Trims the edges of text and refuses text that is still longer than its CSPS limit. Text is never cut and its letters are never changed.</summary>
    /// <param name="text">The legacy text; null reads as empty.</param>
    /// <param name="max">The CSPS limit in characters, measured after trimming.</param>
    /// <returns>The kept, transformed or rejected text; the value is the trimmed text.</returns>
    public static LegacyValue<string> Text(string? text, int max)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length > max)
        {
            return new LegacyValue<string>(trimmed, ValueState.Rejected, LegacyReasons.TextTooLong);
        }

        return text is not null && trimmed.Length != text.Length
            ? new LegacyValue<string>(trimmed, ValueState.Transformed, LegacyReasons.TextTrimmed)
            : new LegacyValue<string>(trimmed, ValueState.Kept, null);
    }
}
