using System.Text.RegularExpressions;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// The legacy user and staff account a person text on a legacy row stands for, by the reconciler's own people rules, written from the approved
/// rules and sharing no code with the import. A person text names a legacy user by user name first, then by a display name held by exactly one
/// user, whitespace collapsed and letter case ignored.
/// </summary>
internal sealed partial class LegacyPersonLookup
{
    private readonly List<FullAspNetUsersRow> _users;
    private readonly Dictionary<string, Guid> _staffIdByUser = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="LegacyPersonLookup"/> class.</summary>
    /// <param name="users">The legacy users, with id, user name, email and names.</param>
    /// <param name="staff">The staff accounts of the target.</param>
    public LegacyPersonLookup(IEnumerable<FullAspNetUsersRow> users, IReadOnlyList<StaffAccount> staff)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(staff);

        _users = [.. users];
        foreach (var match in UserMatcher.Match(_users, staff))
        {
            if (match.StaffId is { } id)
            {
                _staffIdByUser[match.UserId] = id;
            }
        }
    }

    /// <summary>Gets the id of every staff account paired with a legacy user.</summary>
    public IReadOnlyCollection<Guid> Accounts => _staffIdByUser.Values;

    /// <summary>Gives the legacy user a person text names.</summary>
    /// <param name="personText">A person text of a legacy row.</param>
    /// <returns>The legacy user id, or null when the text names no user or more than one.</returns>
    public string? FindUser(string? personText)
    {
        var wanted = Normalize(personText);
        if (wanted.Length == 0)
        {
            return null;
        }

        var byUserName = _users.Where(user => Normalize(user.UserName).Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byUserName.Count > 0)
        {
            return byUserName.Count == 1 ? byUserName[0].Id : null;
        }

        var byDisplayName = _users.Where(user => Normalize($"{user.FirstName} {user.LastName}").Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        return byDisplayName.Count == 1 ? byDisplayName[0].Id : null;
    }

    /// <summary>Gives the account a person text stands for.</summary>
    /// <param name="personText">A person text of a legacy row.</param>
    /// <returns>The paired staff account id, or the Legacy holder's id.</returns>
    public Guid IdFor(string? personText) =>
        FindUser(personText) is { } userId && _staffIdByUser.TryGetValue(userId, out var id) ? id : LegacyHolder.Id;

    private static string Normalize(string? value) => value is null ? string.Empty : Whitespace().Replace(value.Trim(), " ");

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex Whitespace();
}
