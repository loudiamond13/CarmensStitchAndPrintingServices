using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Application.Security;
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
/// <param name="AccountInactive">True when the matched account is switched off (D-58). The match stays; the private pairs file marks it.</param>
internal sealed record PeoplePair(
    string Pseudonym,
    string LegacyUserId,
    Guid? MatchedStaffId,
    PeopleMatchedBy MatchedBy,
    PeopleRoleCheck RoleCheck,
    bool Ambiguous,
    IReadOnlyList<string> LegacyRoles,
    string? StaffRole,
    IReadOnlyList<Guid> CandidateStaffIds,
    bool AccountInactive = false);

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

    /// <summary>The line names a CSPS staff account that another legacy user also ends up with.</summary>
    SharedStaff,
}

/// <summary>An override line that could not be applied. Holds the line number only, never the text.</summary>
/// <param name="Line">The 1-based line number in the overrides file.</param>
/// <param name="Kind">Why it failed.</param>
internal sealed record OverrideProblem(int Line, OverrideProblemKind Kind);

/// <summary>The proposed pairs, the overrides that were applied and the override lines that could not be.</summary>
/// <param name="Pairs">One pair per legacy user, in pseudonym order.</param>
/// <param name="OverridesApplied">How many override lines changed a pair.</param>
/// <param name="Problems">Override lines that named no staff account, no legacy user, or an account another legacy user also has, in line order.</param>
internal sealed record PeopleProposalResult(IReadOnlyList<PeoplePair> Pairs, int OverridesApplied, IReadOnlyList<OverrideProblem> Problems)
{
    /// <summary>Gets the counts for the summary. The matched-by counts cover automatic matches that no override replaced.</summary>
    public PeopleCounts Counts => new(
        Pairs.Count(static pair => pair.MatchedStaffId is not null && pair.MatchedBy == PeopleMatchedBy.Email),
        Pairs.Count(static pair => pair.MatchedStaffId is not null && pair.MatchedBy == PeopleMatchedBy.UserName),
        Pairs.Count(static pair => pair.MatchedStaffId is not null && pair.MatchedBy == PeopleMatchedBy.DisplayName),
        Pairs.Count(static pair => pair.MatchedStaffId is null && !pair.Ambiguous),
        Pairs.Count(static pair => pair.Ambiguous),
        Pairs.Count(static pair => pair.RoleCheck == PeopleRoleCheck.Flagged),
        OverridesApplied);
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
internal sealed partial class PeopleOverrides
{
    private PeopleOverrides(IReadOnlyList<PeopleOverride> entries) => Entries = entries;

    /// <summary>Gets an overrides set with no lines.</summary>
    public static PeopleOverrides Empty { get; } = new([]);

    /// <summary>Gets the override lines in file order.</summary>
    public IReadOnlyList<PeopleOverride> Entries { get; }

    /// <summary>
    /// Reads the file text: one `Legacy staff N: email or none` line each. Blank lines and lines starting with # or * (a title and the
    /// timestamp line) are skipped. Any other line throws with its line number only, never its text.
    /// </summary>
    public static PeopleOverrides Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var entries = new List<PeopleOverride>();
        var seen = new HashSet<int>();
        var lines = text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length == 0 || line[0] is '#' or '*')
            {
                continue;
            }

            var lineNumber = index + 1;
            var match = EntryLine().Match(line);
            if (!match.Success || !int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || !seen.Add(number))
            {
                throw new PeopleOverridesFormatException(lineNumber);
            }

            var value = match.Groups[2].Value;
            if (string.Equals(value, "none", StringComparison.OrdinalIgnoreCase))
            {
                entries.Add(new PeopleOverride(number, null, lineNumber));
                continue;
            }

            var at = value.IndexOf('@', StringComparison.Ordinal);
            if (at < 1 || at == value.Length - 1 || at != value.LastIndexOf('@'))
            {
                throw new PeopleOverridesFormatException(lineNumber);
            }

            entries.Add(new PeopleOverride(number, value, lineNumber));
        }

        return new PeopleOverrides(entries);
    }

    [GeneratedRegex(@"^Legacy staff ([1-9][0-9]{0,5}):[ \t]*(\S+)$", RegexOptions.CultureInvariant)]
    private static partial Regex EntryLine();
}

/// <summary>Proposes a CSPS account for each legacy user (D-07) and checks each pair against the role rule (D-08). Pure: no database, nothing written.</summary>
internal static class PeopleProposal
{
    private const string PseudonymPrefix = "Legacy staff ";
    private const string LegacyAdmin = "Admin";
    private const string LegacyCompany = "Company";
    private const string LegacyEmployee = "Employee";

    /// <summary>
    /// Builds the proposal. Each legacy user is matched by email, then user name, then display name. An account that two legacy users
    /// would both get, or two accounts one user could mean, is marked ambiguous and merged with nobody. Owner overrides apply last.
    /// </summary>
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

        var roleNames = legacyRoles.ToDictionary(static role => role.Id, static role => role.Name?.Trim() ?? string.Empty, StringComparer.Ordinal);
        var rolesByUser = legacyUserRoles
            .Where(link => roleNames.ContainsKey(link.RoleId))
            .ToLookup(static link => link.UserId, link => roleNames[link.RoleId], StringComparer.Ordinal);

        // A deleted account is never matched (D-58); an inactive one can be, and the pair says so.
        var matchable = liveStaff.Where(static staff => !staff.IsDeleted).ToList();
        var staffById = matchable.ToDictionary(static staff => staff.Id);
        var byEmail = matchable.Where(static staff => Clean(staff.Email).Length > 0).ToLookup(static staff => Clean(staff.Email), StringComparer.OrdinalIgnoreCase);
        var byName = matchable.Where(static staff => DisplayKey(staff.FirstName, staff.LastName).Length > 0).ToLookup(static staff => DisplayKey(staff.FirstName, staff.LastName), StringComparer.OrdinalIgnoreCase);

        var rows = new List<Row>();
        foreach (var user in legacyUsers.OrderBy(static user => user.Id, StringComparer.Ordinal))
        {
            var number = (rows.Count + 1).ToString(CultureInfo.InvariantCulture);
            var roles = rolesByUser[user.Id].Where(static name => name.Length > 0).Order(StringComparer.Ordinal).ToList();
            rows.Add(Match(new Row(PseudonymPrefix + number, user.Id, roles), user, byEmail, byName));
        }

        // An account claimed by two legacy users is never merged: both wait for the owner.
        foreach (var claimed in rows.Where(static row => row.StaffId is not null).GroupBy(static row => row.StaffId!.Value).Where(static group => group.Count() > 1).ToList())
        {
            foreach (var row in claimed)
            {
                row.Candidates = [claimed.Key];
                row.StaffId = null;
                row.Ambiguous = true;
            }
        }

        var applied = 0;
        var problems = new List<OverrideProblem>();
        foreach (var entry in overrides.Entries)
        {
            if (entry.Number > rows.Count)
            {
                problems.Add(new OverrideProblem(entry.Line, OverrideProblemKind.UnknownPseudonym));
                continue;
            }

            var row = rows[entry.Number - 1];
            if (entry.Email is null)
            {
                row.StaffId = null;
            }
            else
            {
                var found = byEmail[Clean(entry.Email)].ToList();
                if (found.Count != 1)
                {
                    problems.Add(new OverrideProblem(entry.Line, OverrideProblemKind.UnknownStaff));
                    continue;
                }

                row.StaffId = found[0].Id;
            }

            row.MatchedBy = PeopleMatchedBy.OwnerOverride;
            row.Ambiguous = false;
            row.Candidates = [];
            row.OverrideLine = entry.Line;
            applied++;
        }

        // An override must not leave two legacy users on one account, whether the other holds it by override or by automatic match.
        foreach (var shared in rows.Where(static row => row.StaffId is not null).GroupBy(static row => row.StaffId!.Value).Where(static group => group.Count() > 1))
        {
            problems.AddRange(shared.Where(static row => row.OverrideLine is not null).Select(static row => new OverrideProblem(row.OverrideLine!.Value, OverrideProblemKind.SharedStaff)));
        }

        return new PeopleProposalResult([.. rows.Select(row => row.ToPair(staffById))], applied, [.. problems.OrderBy(static problem => problem.Line)]);
    }

    private static Row Match(Row row, FullAspNetUsersRow user, ILookup<string, LiveStaff> byEmail, ILookup<string, LiveStaff> byName)
    {
        var steps = new (PeopleMatchedBy By, string Key, ILookup<string, LiveStaff> Index)[]
        {
            (PeopleMatchedBy.Email, Clean(user.Email), byEmail),
            (PeopleMatchedBy.UserName, Clean(user.UserName), byEmail),
            (PeopleMatchedBy.DisplayName, DisplayKey(user.FirstName, user.LastName), byName),
        };
        foreach (var (by, key, index) in steps)
        {
            if (key.Length == 0)
            {
                continue;
            }

            var found = index[key].Select(static staff => staff.Id).Distinct().ToList();
            if (found.Count == 0)
            {
                continue;
            }

            row.MatchedBy = by;
            if (found.Count == 1)
            {
                row.StaffId = found[0];
            }
            else
            {
                row.Ambiguous = true;
                row.Candidates = found;
            }

            return row;
        }

        return row;
    }

    private static string Clean(string? value) => value?.Trim() ?? string.Empty;

    private static string DisplayKey(string? first, string? last)
    {
        var firstName = Clean(first);
        var lastName = Clean(last);
        return firstName.Length == 0 && lastName.Length == 0 ? string.Empty : firstName + "\n" + lastName;
    }

    // D-08: legacy Company is a CSPS Manager, legacy Employee is a CSPS Admin, a legacy Admin may be any staff role.
    private static PeopleRoleCheck CheckRole(IReadOnlyList<string> legacyRoles, string? staffRole)
    {
        var isManager = string.Equals(staffRole, Roles.Manager, StringComparison.OrdinalIgnoreCase);
        var isAdmin = string.Equals(staffRole, Roles.Admin, StringComparison.OrdinalIgnoreCase);
        var keeps = legacyRoles.Any(role =>
            (string.Equals(role, LegacyAdmin, StringComparison.OrdinalIgnoreCase) && (isAdmin || isManager))
            || (string.Equals(role, LegacyCompany, StringComparison.OrdinalIgnoreCase) && isManager)
            || (string.Equals(role, LegacyEmployee, StringComparison.OrdinalIgnoreCase) && isAdmin));
        return keeps ? PeopleRoleCheck.Passes : PeopleRoleCheck.Flagged;
    }

    private sealed class Row(string pseudonym, string legacyUserId, IReadOnlyList<string> legacyRoles)
    {
        public Guid? StaffId { get; set; }

        public PeopleMatchedBy MatchedBy { get; set; }

        public bool Ambiguous { get; set; }

        public int? OverrideLine { get; set; }

        public IReadOnlyList<Guid> Candidates { get; set; } = [];

        public PeoplePair ToPair(Dictionary<Guid, LiveStaff> staffById)
        {
            var staffRole = StaffId is { } id ? staffById[id].Role : null;
            var check = StaffId is null ? PeopleRoleCheck.NotApplicable : CheckRole(legacyRoles, staffRole);
            var inactive = StaffId is { } matched && !staffById[matched].IsActive;
            return new PeoplePair(pseudonym, legacyUserId, StaffId, MatchedBy, check, Ambiguous, legacyRoles, staffRole, Candidates, inactive);
        }
    }
}
