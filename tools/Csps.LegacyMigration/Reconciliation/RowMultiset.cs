namespace Csps.LegacyMigration.Reconciliation;

/// <summary>Compares rows that share no id, as multisets.</summary>
internal static class RowMultiset
{
    /// <summary>Tells whether two lists hold the same rows, in any order.</summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="left">The first list.</param>
    /// <param name="right">The second list.</param>
    /// <param name="keyOf">The values of a row that are compared.</param>
    /// <returns>True when both hold each key the same number of times.</returns>
    public static bool Same<T>(IReadOnlyCollection<T> left, IReadOnlyCollection<T> right, Func<T, RowKey> keyOf)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(keyOf);

        var counts = left.CountBy(keyOf).ToDictionary();
        return left.Count == right.Count && right.CountBy(keyOf).All(pair => counts.GetValueOrDefault(pair.Key) == pair.Value);
    }
}

/// <summary>The values of a row, equal when every value is equal. Text is compared exactly.</summary>
internal readonly struct RowKey(object?[] values) : IEquatable<RowKey>
{
    private readonly object?[] _values = values;

    /// <inheritdoc/>
    public bool Equals(RowKey other) => _values.SequenceEqual(other._values);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is RowKey other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var value in _values)
        {
            hash.Add(value);
        }

        return hash.ToHashCode();
    }
}
