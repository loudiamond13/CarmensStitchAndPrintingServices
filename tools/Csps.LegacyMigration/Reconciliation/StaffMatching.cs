using System.Globalization;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>An Admin or Manager account of the target, as the people list of the private report sees it.</summary>
/// <param name="Id">The account id.</param>
/// <param name="Email">The email, or null.</param>
/// <param name="FirstName">The first name.</param>
/// <param name="LastName">The last name.</param>
/// <param name="IsActive">False once the account is deactivated.</param>
/// <param name="IsDeleted">True once the account is soft-deleted.</param>
internal sealed record StaffAccount(Guid Id, string? Email, string FirstName, string LastName, bool IsActive, bool IsDeleted);

/// <summary>Which rule paired a legacy user with a staff account.</summary>
internal enum StaffMatchedBy
{
    /// <summary>No rule found an account.</summary>
    None,

    /// <summary>The legacy email equals the account email.</summary>
    Email,

    /// <summary>The legacy user name equals the account email.</summary>
    UserName,

    /// <summary>The legacy first and last name equal the account first and last name.</summary>
    DisplayName,
}

/// <summary>One legacy user and the staff account the approved rules pair them with.</summary>
/// <param name="Pseudonym">"Legacy staff N", numbered by ordinal user id.</param>
/// <param name="UserId">The legacy user id.</param>
/// <param name="StaffId">The paired account, or null.</param>
/// <param name="MatchedBy">The rule that found an account or candidates.</param>
/// <param name="Ambiguous">True when more than one account fits, or another user claims the same account.</param>
/// <param name="DeletedAccountOnly">True when the user is unpaired only because the account that fits is deleted.</param>
internal sealed record UserMatch(string Pseudonym, string UserId, Guid? StaffId, StaffMatchedBy MatchedBy, bool Ambiguous, bool DeletedAccountOnly);

/// <summary>
/// Pairs legacy users with staff accounts by the approved people rules (15 D-07, D-58), written here from the rules so the reconciler needs no
/// code the import uses. A user is matched by email, then by user name against the account email, then by first and last name, each trimmed
/// and ignoring letter case. A deleted account is never matched; an inactive one is. An account two users would get, or two accounts one user
/// could mean, is ambiguous and goes to nobody. It only reads and creates no account.
/// </summary>
internal static class UserMatcher
{
    private const string PseudonymPrefix = "Legacy staff ";

    /// <summary>Pairs every legacy user.</summary>
    /// <param name="users">The legacy users, with id, user name, email and names.</param>
    /// <param name="staff">The staff accounts of the target.</param>
    /// <returns>One match per legacy user, in pseudonym order.</returns>
    public static IReadOnlyList<UserMatch> Match(IEnumerable<FullAspNetUsersRow> users, IReadOnlyList<StaffAccount> staff)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(staff);

        var ordered = users.OrderBy(static user => user.Id, StringComparer.Ordinal).ToList();
        var matches = Pair(ordered, staff.Where(static account => !account.IsDeleted).ToList());
        var deleted = staff.Where(static account => account.IsDeleted).Select(static account => account.Id).ToHashSet();
        var onlyDeleted = deleted.Count == 0 ? [] : UsersWhoseOnlyFitIsDeleted(ordered, staff, matches, deleted);

        return
        [
            .. matches.Select(match => new UserMatch(match.Pseudonym, match.UserId, match.StaffId, match.MatchedBy, match.Ambiguous, onlyDeleted.Contains(match.UserId))),
        ];
    }

    private static List<Pairing> Pair(List<FullAspNetUsersRow> users, List<StaffAccount> matchable)
    {
        var byEmail = matchable.Where(static account => Clean(account.Email).Length > 0).ToLookup(static account => Clean(account.Email), StringComparer.OrdinalIgnoreCase);
        var byName = matchable.Where(static account => NameKey(account.FirstName, account.LastName).Length > 0).ToLookup(static account => NameKey(account.FirstName, account.LastName), StringComparer.OrdinalIgnoreCase);

        var rows = new List<Pairing>();
        foreach (var user in users)
        {
            var pseudonym = PseudonymPrefix + (rows.Count + 1).ToString(CultureInfo.InvariantCulture);
            rows.Add(PairOne(new Pairing(pseudonym, user.Id), user, byEmail, byName));
        }

        foreach (var claimed in rows.Where(static row => row.StaffId is not null).GroupBy(static row => row.StaffId!.Value).Where(static group => group.Count() > 1).ToList())
        {
            foreach (var row in claimed)
            {
                row.StaffId = null;
                row.Ambiguous = true;
            }
        }

        return rows;
    }

    private static Pairing PairOne(Pairing row, FullAspNetUsersRow user, ILookup<string, StaffAccount> byEmail, ILookup<string, StaffAccount> byName)
    {
        var steps = new (StaffMatchedBy By, string Key, ILookup<string, StaffAccount> Index)[]
        {
            (StaffMatchedBy.Email, Clean(user.Email), byEmail),
            (StaffMatchedBy.UserName, Clean(user.UserName), byEmail),
            (StaffMatchedBy.DisplayName, NameKey(user.FirstName, user.LastName), byName),
        };

        foreach (var (by, key, index) in steps)
        {
            if (key.Length == 0)
            {
                continue;
            }

            var found = index[key].Select(static account => account.Id).Distinct().ToList();
            if (found.Count == 0)
            {
                continue;
            }

            row.MatchedBy = by;
            row.Candidates = found;
            if (found.Count == 1)
            {
                row.StaffId = found[0];
            }
            else
            {
                row.Ambiguous = true;
            }

            return row;
        }

        return row;
    }

    // Matches again with the deleted accounts allowed, to name the unpaired users whose only fit is a deleted account.
    private static HashSet<string> UsersWhoseOnlyFitIsDeleted(List<FullAspNetUsersRow> users, IReadOnlyList<StaffAccount> staff, List<Pairing> matches, HashSet<Guid> deleted)
    {
        var open = staff.Select(static account => account with { IsDeleted = false }).ToList();
        var unpaired = matches.Where(static row => row.StaffId is null && !row.Ambiguous).Select(static row => row.UserId).ToHashSet(StringComparer.Ordinal);
        return Pair(users, open)
            .Where(row => unpaired.Contains(row.UserId) && row.Candidates.Any(deleted.Contains))
            .Select(static row => row.UserId)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static string Clean(string? value) => value?.Trim() ?? string.Empty;

    private static string NameKey(string? first, string? last)
    {
        var firstName = Clean(first);
        var lastName = Clean(last);
        return firstName.Length == 0 && lastName.Length == 0 ? string.Empty : firstName + "\n" + lastName;
    }

    private sealed class Pairing(string pseudonym, string userId)
    {
        public string Pseudonym { get; } = pseudonym;

        public string UserId { get; } = userId;

        public Guid? StaffId { get; set; }

        public StaffMatchedBy MatchedBy { get; set; }

        public bool Ambiguous { get; set; }

        public IReadOnlyList<Guid> Candidates { get; set; } = [];
    }
}
