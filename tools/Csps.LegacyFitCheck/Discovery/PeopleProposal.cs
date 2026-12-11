using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>How a legacy user was matched to a CSPS account.</summary>
internal enum PeopleMatchedBy
{
    /// <summary>No account matched, so the Legacy holder stands in.</summary>
    None,

    /// <summary>The legacy email equals a CSPS email.</summary>
    Email,

    /// <summary>The legacy user name equals a CSPS email.</summary>
    UserName,

    /// <summary>The legacy first and last name equal a CSPS account's names.</summary>
    DisplayName,

    /// <summary>The owner named the account (or none) in the overrides file.</summary>
    OwnerOverride,
}

/// <summary>The outcome of the D-08 role rule for one pair.</summary>
internal enum PeopleRoleCheck
{
    /// <summary>No account is matched, so there is no role to check.</summary>
    NotApplicable,

    /// <summary>The pair keeps the role rule.</summary>
    Passes,

    /// <summary>The pair breaks the role rule, so the owner must look at it.</summary>
    Flagged,
}

/// <summary>One legacy user and the CSPS account proposed for them.</summary>
/// <param name="Pseudonym">"Legacy staff N", numbered in ordinal order of the legacy user id.</param>
/// <param name="LegacyUserId">The legacy user id.</param>
/// <param name="MatchedStaffId">The proposed CSPS account, or null for the Legacy holder or an ambiguous pair.</param>
/// <param name="MatchedBy">Which rule found the account.</param>
/// <param name="RoleCheck">The D-08 role rule result.</param>
/// <param name="Ambiguous">True when the owner must choose between accounts or between legacy users.</param>
/// <param name="LegacyRoles">The legacy role names of the user, in ordinal order.</param>
/// <param name="StaffRole">The CSPS role of the matched account, or null.</param>
/// <param name="CandidateStaffIds">The accounts an ambiguous pair could mean.</param>
internal sealed record PeoplePair(
    string Pseudonym,
    string LegacyUserId,
    Guid? MatchedStaffId,
    PeopleMatchedBy MatchedBy,
    PeopleRoleCheck RoleCheck,
    bool Ambiguous,
    IReadOnlyList<string> LegacyRoles,
    string? StaffRole,
    IReadOnlyList<Guid> CandidateStaffIds);

/// <summary>Counts of the proposal. Numbers only.</summary>
/// <param name="ByEmail">Pairs matched by email.</param>
/// <param name="ByUserName">Pairs matched by user name.</param>
/// <param name="ByDisplayName">Pairs matched by display name.</param>
/// <param name="Unmatched">Pairs that go to the Legacy holder.</param>
/// <param name="Ambiguous">Pairs the owner must choose.</param>
/// <param name="RoleFlags">Pairs that break the role rule.</param>
/// <param name="OverridesApplied">Owner overrides that were applied.</param>
internal sealed record PeopleCounts(int ByEmail, int ByUserName, int ByDisplayName, int Unmatched, int Ambiguous, int RoleFlags, int OverridesApplied);

/// <summary>Why an override line could not be applied.</summary>
internal enum OverrideProblemKind
{
    /// <summary>The line names an email that no CSPS staff account has.</summary>
    UnknownStaff,

    /// <summary>The line names a legacy staff number that does not exist.</summary>
    UnknownPseudonym,
}

/// <summary>An override line that could not be applied. Holds the line number only, never the text.</summary>
/// <param name="Line">The 1-based line number in the overrides file.</param>
/// <param name="Kind">Why it failed.</param>
internal sealed record OverrideProblem(int Line, OverrideProblemKind Kind);

/// <summary>The proposed pairs, the overrides that were applied and the override lines that could not be.</summary>
/// <param name="Pairs">One pair per legacy user, in pseudonym order.</param>
/// <param name="OverridesApplied">How many override lines changed a pair.</param>
/// <param name="Problems">Override lines that named no staff account or no legacy user.</param>
internal sealed record PeopleProposalResult(IReadOnlyList<PeoplePair> Pairs, int OverridesApplied, IReadOnlyList<OverrideProblem> Problems)
{
    /// <summary>Gets the counts for the summary.</summary>
    public PeopleCounts Counts => new(0, 0, 0, 0, 0, 0, OverridesApplied);
}

/// <summary>One owner correction: a legacy staff number and a CSPS email, or none for the Legacy holder.</summary>
/// <param name="Number">The N of "Legacy staff N".</param>
/// <param name="Email">The CSPS email, or null for none.</param>
/// <param name="Line">The 1-based line number in the overrides file.</param>
internal sealed record PeopleOverride(int Number, string? Email, int Line);

/// <summary>An overrides line in a form the tool does not accept. Holds the line number only.</summary>
/// <param name="line">The 1-based line number.</param>
internal sealed class PeopleOverridesFormatException(int line) : FormatException($"Line {line} is not in the form `Legacy staff N: email or none`.")
{
    /// <summary>Gets the 1-based line number.</summary>
    public int Line { get; } = line;
}

/// <summary>The owner's corrections from the private overrides file.</summary>
internal sealed class PeopleOverrides
{
    private PeopleOverrides(IReadOnlyList<PeopleOverride> entries) => Entries = entries;

    /// <summary>Gets an overrides set with no lines.</summary>
    public static PeopleOverrides Empty { get; } = new([]);

    /// <summary>Gets the override lines in file order.</summary>
    public IReadOnlyList<PeopleOverride> Entries { get; }

    /// <summary>Reads the file text. A line in another form throws with its line number only.</summary>
    public static PeopleOverrides Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Empty;
    }
}

/// <summary>Proposes a CSPS account for each legacy user (D-07) and checks each pair against the role rule (D-08). Pure: no database, nothing written.</summary>
internal static class PeopleProposal
{
    /// <summary>Builds the proposal.</summary>
    public static PeopleProposalResult Build(
        IEnumerable<FullAspNetUsersRow> legacyUsers,
        IEnumerable<FullAspNetRolesRow> legacyRoles,
        IEnumerable<FullAspNetUserRolesRow> legacyUserRoles,
        IReadOnlyList<LiveStaff> liveStaff,
        PeopleOverrides overrides)
    {
        ArgumentNullException.ThrowIfNull(legacyUsers);
        ArgumentNullException.ThrowIfNull(legacyRoles);
        ArgumentNullException.ThrowIfNull(legacyUserRoles);
        ArgumentNullException.ThrowIfNull(liveStaff);
        ArgumentNullException.ThrowIfNull(overrides);
        return new PeopleProposalResult([], 0, []);
    }
}
