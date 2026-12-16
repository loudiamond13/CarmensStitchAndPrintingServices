using System.Globalization;
using Csps.Legacy.Shared.People;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// One legacy user's pair as the owner confirmed it, by shape only: no legacy id, no staff id, no name, no email. The shape is enough to see
/// that a pair moved to someone else or stopped matching, and it keeps real people out of tracked files.
/// </summary>
/// <param name="Pseudonym">"Legacy staff N", numbered in legacy id order.</param>
/// <param name="Matched">True when a staff account is paired.</param>
/// <param name="MatchedBy">The rule that found the pair.</param>
/// <param name="RoleCheck">The role rule result.</param>
/// <param name="Ambiguous">True when the owner would have to choose.</param>
internal sealed record ConfirmedPair(string Pseudonym, bool Matched, PeopleMatchedBy MatchedBy, PeopleRoleCheck RoleCheck, bool Ambiguous)
{
    /// <summary>Reads the shape of a pair.</summary>
    /// <param name="pair">The pair from the matcher.</param>
    /// <returns>Its shape.</returns>
    public static ConfirmedPair Of(PeoplePair pair)
    {
        ArgumentNullException.ThrowIfNull(pair);

        return new ConfirmedPair(pair.Pseudonym, pair.MatchedStaffId is not null, pair.MatchedBy, pair.RoleCheck, pair.Ambiguous);
    }
}

/// <summary>
/// The people pairs and counts the owner confirmed (16 D-46, 15 D-30). A run whose pairs or counts differ is refused before anything is
/// written, so the owner confirms again before money or records go to a different person.
/// </summary>
/// <param name="Pairs">One pair per legacy user, in pseudonym order.</param>
/// <param name="Counts">The counts of the pairs.</param>
internal sealed record ConfirmedPeople(IReadOnlyList<ConfirmedPair> Pairs, PeopleCounts Counts)
{
    /// <summary>
    /// Gets the pairs of 15 D-30 (LEGACY-MAPPING.md, People): Legacy staff 1 to 4 are unmatched and go to the Legacy holder; Legacy staff 5 is matched
    /// by email and keeps the role rule. Counts: 1 by email, 0 by user name, 0 by display name, 4 unmatched, 0 ambiguous, 0 role flags, 0 overrides.
    /// </summary>
    public static ConfirmedPeople OwnerConfirmed { get; } = new(
        [
            Unmatched(1),
            Unmatched(2),
            Unmatched(3),
            Unmatched(4),
            new ConfirmedPair("Legacy staff 5", true, PeopleMatchedBy.Email, PeopleRoleCheck.Passes, false),
        ],
        new PeopleCounts(1, 0, 0, 4, 0, 0, 0));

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
            if (ConfirmedPair.Of(actual.Pairs[index]) != Pairs[index])
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"{actual.Pairs[index].Pseudonym} is paired differently from the confirmed pair."));
            }
        }

        if (lines.Count > 0 || actual.Counts != Counts)
        {
            lines.Add("Counts found: " + Describe(actual.Counts) + ".");
            lines.Add("Counts confirmed: " + Describe(Counts) + ".");
        }

        return lines;
    }

    private static ConfirmedPair Unmatched(int number) =>
        new(string.Create(CultureInfo.InvariantCulture, $"Legacy staff {number}"), false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false);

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
