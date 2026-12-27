using System.Globalization;
using Csps.Application.Security;
using Csps.Legacy.Shared.People;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// One legacy user's pair as the owner confirmed it, by shape only: no legacy id, no staff id, no name, no email. The shape is enough to see
/// that a pair moved to someone else, stopped matching or has another role, and it keeps real people out of tracked files.
/// </summary>
/// <param name="Pseudonym">"Legacy staff N", numbered in legacy id order.</param>
/// <param name="Matched">True when a staff account is paired.</param>
/// <param name="MatchedBy">The rule that found the pair.</param>
/// <param name="RoleCheck">The role rule result.</param>
/// <param name="Ambiguous">True when the owner would have to choose.</param>
/// <param name="StaffRole">The CSPS role of the paired account, or null when no account is paired (17 D-35).</param>
internal sealed record ConfirmedPair(string Pseudonym, bool Matched, PeopleMatchedBy MatchedBy, PeopleRoleCheck RoleCheck, bool Ambiguous, string? StaffRole)
{
    /// <summary>Reads the shape of a pair.</summary>
    /// <param name="pair">The pair from the matcher.</param>
    /// <returns>Its shape.</returns>
    public static ConfirmedPair Of(PeoplePair pair)
    {
        ArgumentNullException.ThrowIfNull(pair);

        return new ConfirmedPair(pair.Pseudonym, pair.MatchedStaffId is not null, pair.MatchedBy, pair.RoleCheck, pair.Ambiguous, pair.StaffRole);
    }
}

/// <summary>
/// The people pairs and counts the owner confirmed (16 D-46, 17 D-35). A run whose pairs or counts differ is refused before anything is
/// written, so the owner confirms again before money or records go to a different person.
/// </summary>
/// <param name="Pairs">One pair per legacy user, in pseudonym order.</param>
/// <param name="Counts">The counts of the pairs.</param>
internal sealed record ConfirmedPeople(IReadOnlyList<ConfirmedPair> Pairs, PeopleCounts Counts)
{
    /// <summary>
    /// Gets the pairs of 17 D-35 (LEGACY-MAPPING.md, People): Legacy staff 1, 2 and 4 are matched by email and are Admins; Legacy staff 5 is matched
    /// by email and is the Manager; Legacy staff 3 has no account and goes to the Legacy holder. An inactive account still counts (17 D-39).
    /// </summary>
    public static ConfirmedPeople OwnerConfirmed { get; } = new(
        [
            ByEmail(1, Roles.Admin),
            ByEmail(2, Roles.Admin),
            Unmatched(3),
            ByEmail(4, Roles.Admin),
            ByEmail(5, Roles.Manager),
        ],
        new PeopleCounts(4, 0, 0, 1, 0, 0, 0));

    /// <summary>Compares the confirmed set with the pairs the matcher finds now.</summary>
    /// <param name="actual">The people of this run.</param>
    /// <returns>Plain sentences, empty when the pairs and counts are the confirmed ones. They hold pseudonyms and counts only.</returns>
    public IReadOnlyList<string> Differences(LegacyPeople actual)
    {
        ArgumentNullException.ThrowIfNull(actual);

        var lines = new List<string>();
        if (actual.Pairs.Count != Pairs.Count)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"There are {actual.Pairs.Count} legacy users; the owner confirmed {Pairs.Count}."));
        }

        for (var index = 0; index < Math.Min(Pairs.Count, actual.Pairs.Count); index++)
        {
            var found = ConfirmedPair.Of(actual.Pairs[index]);
            var confirmed = Pairs[index];
            if (found with { StaffRole = confirmed.StaffRole } != confirmed)
            {
                lines.Add($"{found.Pseudonym} is paired differently from the confirmed pair.");
            }

            // The counts do not show the role, so it gets its own line.
            if (found.Matched && confirmed.Matched && found.StaffRole != confirmed.StaffRole)
            {
                lines.Add($"{found.Pseudonym} has the role {found.StaffRole ?? "none"}, not the confirmed role {confirmed.StaffRole ?? "none"}.");
            }
        }

        if (lines.Count > 0 || actual.Counts != Counts)
        {
            lines.Add("Counts found: " + Describe(actual.Counts) + ".");
            lines.Add("Counts confirmed: " + Describe(Counts) + ".");
        }

        return lines;
    }

    private static ConfirmedPair ByEmail(int number, string staffRole) =>
        new(string.Create(CultureInfo.InvariantCulture, $"Legacy staff {number}"), true, PeopleMatchedBy.Email, PeopleRoleCheck.Passes, false, staffRole);

    private static ConfirmedPair Unmatched(int number) =>
        new(string.Create(CultureInfo.InvariantCulture, $"Legacy staff {number}"), false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null);

    /// <summary>Words the counts of the pairs, every one of them, so two sets that differ always read differently.</summary>
    /// <param name="counts">The counts.</param>
    /// <returns>The counts as one phrase.</returns>
    internal static string Describe(PeopleCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"by email {counts.ByEmail}, by user name {counts.ByUserName}, by display name {counts.ByDisplayName}, unmatched {counts.Unmatched}, ambiguous {counts.Ambiguous}, role flags {counts.RoleFlags}, overrides {counts.OverridesApplied}");
    }
}
