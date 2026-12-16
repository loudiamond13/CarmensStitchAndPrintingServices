using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.Shared.People;

/// <summary>The legacy user a person value means.</summary>
/// <param name="UserId">The legacy user id, or null.</param>
/// <param name="Shared">True when more than one legacy user fits the value.</param>
internal readonly record struct LegacyPersonLookup(string? UserId, bool Shared);

/// <summary>
/// Finds the legacy user a person value in a money row means. The balance preview and the trial mapping both call it, so they agree (D-59, D-60).
/// </summary>
internal static partial class LegacyPersonResolver
{
    /// <summary>Matches the user name first, then a display name held by exactly one legacy user.</summary>
    /// <typeparam name="T">The legacy user row type.</typeparam>
    /// <param name="value">The person text on a money row.</param>
    /// <param name="legacyUsers">The legacy users.</param>
    /// <returns>The legacy user id, or null when the value is blank, unknown or shared.</returns>
    public static string? Resolve<T>(string? value, IReadOnlyList<T> legacyUsers)
        where T : ILegacyPerson => Find(value, legacyUsers).UserId;

    /// <summary>The same match as <see cref="Resolve{T}"/>, also telling a shared value from an unknown one.</summary>
    /// <typeparam name="T">The legacy user row type.</typeparam>
    /// <param name="value">The person text on a money row.</param>
    /// <param name="legacyUsers">The legacy users.</param>
    /// <returns>The legacy user id, or null with Shared true when more than one legacy user fits.</returns>
    public static LegacyPersonLookup Find<T>(string? value, IReadOnlyList<T> legacyUsers)
        where T : ILegacyPerson
    {
        ArgumentNullException.ThrowIfNull(legacyUsers);

        var wanted = Normalize(value);
        if (wanted.Length == 0)
        {
            return new LegacyPersonLookup(null, false);
        }

        var byUserName = legacyUsers.Where(user => Normalize(user.UserName).Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byUserName.Count > 0)
        {
            return byUserName.Count == 1 ? new LegacyPersonLookup(byUserName[0].Id, false) : new LegacyPersonLookup(null, true);
        }

        var byDisplayName = legacyUsers.Where(user => Normalize($"{user.FirstName} {user.LastName}").Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        return byDisplayName.Count switch
        {
            0 => new LegacyPersonLookup(null, false),
            1 => new LegacyPersonLookup(byDisplayName[0].Id, false),
            _ => new LegacyPersonLookup(null, true),
        };
    }

    private static string Normalize(string? value) => value is null ? string.Empty : Whitespace().Replace(value.Trim(), " ");

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();
}
