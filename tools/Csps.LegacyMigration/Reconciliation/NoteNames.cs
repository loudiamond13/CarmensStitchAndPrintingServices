using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// The staff name each note line must show (16 D-77, D-65), worked out from the raw legacy rows and the reconciler's own people rules, written
/// from the approved rules and sharing no code with the import. A person text names a legacy user by user name first, then by a display name
/// held by exactly one user, whitespace collapsed and letter case ignored. A user the reconciler's own matcher pairs with a staff account shows
/// as that account's "First Last", trimmed as a whole. Anyone else reads "Legacy import".
/// </summary>
internal sealed partial class NoteNames
{
    /// <summary>The name a note line shows for anyone with no staff match, and for an account with no name.</summary>
    internal const string LegacyImport = "Legacy import";

    private readonly List<FullAspNetUsersRow> _users;
    private readonly Dictionary<string, string> _staffNameByUser = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="NoteNames"/> class.</summary>
    /// <param name="users">The legacy users, with id, user name, email and names.</param>
    /// <param name="staff">The staff accounts of the target.</param>
    public NoteNames(IEnumerable<FullAspNetUsersRow> users, IReadOnlyList<StaffAccount> staff)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(staff);

        _users = [.. users];
        var accountNames = staff.ToDictionary(static account => account.Id, static account => $"{account.FirstName} {account.LastName}".Trim());
        foreach (var match in UserMatcher.Match(_users, staff))
        {
            if (match.StaffId is { } id && accountNames.TryGetValue(id, out var name) && name.Length > 0)
            {
                _staffNameByUser[match.UserId] = name;
            }
        }
    }

    /// <summary>Gives the name a note line must show for a person text on a legacy row.</summary>
    /// <param name="personText">The text of <c>PaidTo</c>, <c>DeletedBy</c> or <c>DiscountedBy</c>.</param>
    /// <returns>The staff name, or "Legacy import".</returns>
    public string For(string? personText)
    {
        var userId = FindUser(Normalize(personText));
        return userId is not null && _staffNameByUser.TryGetValue(userId, out var name) ? name : LegacyImport;
    }

    private string? FindUser(string wanted)
    {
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

    private static string Normalize(string? value) => value is null ? string.Empty : Whitespace().Replace(value.Trim(), " ");

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex Whitespace();
}
