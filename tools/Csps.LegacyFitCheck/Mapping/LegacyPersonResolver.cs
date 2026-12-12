using System.Text.RegularExpressions;
using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Mapping;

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
        where T : ILegacyPerson
    {
        ArgumentNullException.ThrowIfNull(legacyUsers);

        var wanted = Normalize(value);
        if (wanted.Length == 0)
        {
            return null;
        }

        var byUserName = legacyUsers.Where(user => Normalize(user.UserName).Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byUserName.Count > 0)
        {
            return byUserName.Count == 1 ? byUserName[0].Id : null;
        }

        var byDisplayName = legacyUsers.Where(user => Normalize($"{user.FirstName} {user.LastName}").Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        return byDisplayName.Count == 1 ? byDisplayName[0].Id : null;
    }

    private static string Normalize(string? value) => value is null ? string.Empty : Whitespace().Replace(value.Trim(), " ");

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();
}
