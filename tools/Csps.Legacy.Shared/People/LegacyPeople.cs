using System.Text.RegularExpressions;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.Shared.People;

/// <summary>Who a legacy name resolved to.</summary>
/// <param name="UserId">The CSPS staff id, or the Legacy holder id.</param>
/// <param name="ReasonKey">One of <see cref="LegacyPeople.ReasonKeys"/>.</param>
/// <param name="InactiveAccount">True when the matched staff account is switched off (15 D-43). The match stays.</param>
internal sealed record LegacyPersonResult(Guid UserId, string ReasonKey, bool InactiveAccount);

/// <summary>
/// Turns legacy name text into a CSPS staff id or the Legacy holder (MIG-06). Only the approved rules decide who is credited: the legacy user is
/// found by <see cref="LegacyPersonResolver"/> and paired to staff by <see cref="PeopleProposal"/> (15 D-07, D-08, D-58, D-59). It only reads;
/// it never creates an account, a password or an email (15 D-09).
/// </summary>
internal sealed partial class LegacyPeople
{
    /// <summary>A legacy user paired to a staff account.</summary>
    public const string Matched = "person.matched";

    /// <summary>The text is empty or only spaces.</summary>
    public const string Blank = "person.blank";

    /// <summary>No legacy user has this user name or display name.</summary>
    public const string UnknownName = "person.unknown-name";

    /// <summary>The text equals a legacy email and nothing else about a user.</summary>
    public const string EmailOnly = "person.email-only";

    /// <summary>More than one legacy user, or more than one staff account, fits.</summary>
    public const string Ambiguous = "person.ambiguous";

    /// <summary>The legacy user is known but no staff account is paired to them.</summary>
    public const string Unmatched = "person.unmatched";

    private readonly IReadOnlyList<FullAspNetUsersRow> _users;
    private readonly Dictionary<string, PeoplePair> _pairs;

    private LegacyPeople(IReadOnlyList<FullAspNetUsersRow> users, Dictionary<string, PeoplePair> pairs)
    {
        _users = users;
        _pairs = pairs;
    }

    /// <summary>Gets every reason key a result can carry, in one place, so reports can count them.</summary>
    public static IReadOnlyList<string> ReasonKeys { get; } = [Matched, Blank, UnknownName, EmailOnly, Ambiguous, Unmatched];

    /// <summary>Builds the resolver from the legacy users, roles and role links and the staff of the target database.</summary>
    public static LegacyPeople Build(
        IEnumerable<FullAspNetUsersRow> legacyUsers,
        IEnumerable<FullAspNetRolesRow> legacyRoles,
        IEnumerable<FullAspNetUserRolesRow> legacyUserRoles,
        IReadOnlyList<LiveStaff> staff)
    {
        ArgumentNullException.ThrowIfNull(legacyUsers);
        ArgumentNullException.ThrowIfNull(legacyRoles);
        ArgumentNullException.ThrowIfNull(legacyUserRoles);
        ArgumentNullException.ThrowIfNull(staff);

        var users = legacyUsers.ToList();
        var proposal = PeopleProposal.Build(users, legacyRoles, legacyUserRoles, staff, PeopleOverrides.Empty);
        var pairs = new Dictionary<string, PeoplePair>(StringComparer.Ordinal);
        foreach (var pair in proposal.Pairs)
        {
            pairs.TryAdd(pair.LegacyUserId, pair);
        }

        return new LegacyPeople(users, pairs);
    }

    /// <summary>Resolves a legacy receiver or payer text to a staff account, or to the Legacy holder with a reason key.</summary>
    public LegacyPersonResult Resolve(string? text)
    {
        var wanted = Whitespace().Replace(text?.Trim() ?? string.Empty, " ");
        if (wanted.Length == 0)
        {
            return Holder(Blank);
        }

        var found = LegacyPersonResolver.Find(wanted, _users);
        if (found.UserId is null)
        {
            if (found.Shared)
            {
                return Holder(Ambiguous);
            }

            return _users.Any(user => Whitespace().Replace(user.Email?.Trim() ?? string.Empty, " ").Equals(wanted, StringComparison.OrdinalIgnoreCase))
                ? Holder(EmailOnly)
                : Holder(UnknownName);
        }

        if (!_pairs.TryGetValue(found.UserId, out var pair))
        {
            return Holder(Unmatched);
        }

        if (pair.MatchedStaffId is { } staffId)
        {
            return new LegacyPersonResult(staffId, Matched, pair.AccountInactive);
        }

        return Holder(pair.Ambiguous ? Ambiguous : Unmatched);
    }

    private static LegacyPersonResult Holder(string reasonKey) => new(LegacyHolder.Id, reasonKey, false);

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();
}
