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

    /// <summary>The legacy user would pair to a staff account that is deleted (15 D-58), so the Legacy holder stands in.</summary>
    public const string DeletedAccount = "person.deleted-account";

    private readonly IReadOnlyList<FullAspNetUsersRow> _users;
    private readonly Dictionary<string, PeoplePair> _pairs;
    private readonly HashSet<string> _deletedAccountUsers;
    private readonly PeopleProposalResult _proposal;

    private LegacyPeople(IReadOnlyList<FullAspNetUsersRow> users, PeopleProposalResult proposal, HashSet<string> deletedAccountUsers)
    {
        _users = users;
        _proposal = proposal;
        _deletedAccountUsers = deletedAccountUsers;
        _pairs = new Dictionary<string, PeoplePair>(StringComparer.Ordinal);
        foreach (var pair in proposal.Pairs)
        {
            _pairs.TryAdd(pair.LegacyUserId, pair);
        }
    }

    /// <summary>Gets every reason key a result can carry, in one place, so reports can count them.</summary>
    public static IReadOnlyList<string> ReasonKeys { get; } = [Matched, Blank, UnknownName, EmailOnly, Ambiguous, Unmatched, DeletedAccount];

    /// <summary>Gets the pair of every legacy user, in pseudonym order: the staff account (or none), which rule found it and the role check (15 D-46).</summary>
    public IReadOnlyList<PeoplePair> Pairs => _proposal.Pairs;

    /// <summary>Gets the counts of the pairs: by email, user name and display name, unmatched, ambiguous and role flags (15 D-46).</summary>
    public PeopleCounts Counts => _proposal.Counts;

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
        var roles = legacyRoles.ToList();
        var userRoles = legacyUserRoles.ToList();
        var proposal = PeopleProposal.Build(users, roles, userRoles, staff, PeopleOverrides.Empty);
        return new LegacyPeople(users, proposal, UsersOfDeletedAccounts(users, roles, userRoles, staff, proposal));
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

        if (pair.Ambiguous)
        {
            return Holder(Ambiguous);
        }

        return Holder(_deletedAccountUsers.Contains(found.UserId) ? DeletedAccount : Unmatched);
    }

    // Matches again with the deleted accounts allowed, to name the unpaired legacy users whose only fit is a deleted account.
    private static HashSet<string> UsersOfDeletedAccounts(
        List<FullAspNetUsersRow> users,
        List<FullAspNetRolesRow> roles,
        List<FullAspNetUserRolesRow> userRoles,
        IReadOnlyList<LiveStaff> staff,
        PeopleProposalResult proposal)
    {
        var deleted = staff.Where(static account => account.IsDeleted).Select(static account => account.Id).ToHashSet();
        if (deleted.Count == 0)
        {
            return [];
        }

        var open = staff.Select(static account => account with { IsDeleted = false }).ToList();
        var withDeleted = PeopleProposal.Build(users, roles, userRoles, open, PeopleOverrides.Empty);
        var unpaired = proposal.Pairs.Where(static pair => pair.MatchedStaffId is null && !pair.Ambiguous).Select(static pair => pair.LegacyUserId).ToHashSet(StringComparer.Ordinal);
        return withDeleted.Pairs
            .Where(pair => unpaired.Contains(pair.LegacyUserId) && ((pair.MatchedStaffId is { } id && deleted.Contains(id)) || pair.CandidateStaffIds.Any(deleted.Contains)))
            .Select(static pair => pair.LegacyUserId)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static LegacyPersonResult Holder(string reasonKey) => new(LegacyHolder.Id, reasonKey, false);

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();
}
