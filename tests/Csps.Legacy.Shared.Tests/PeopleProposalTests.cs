using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.SharedTests;

/// <summary>D-07 and D-08 people matching as pure functions. Made-up values only (@example.invalid).</summary>
public sealed class PeopleProposalTests
{
    private const string Admin = "Admin";
    private const string Manager = "Manager";
    private const string Company = "Company";
    private const string Employee = "Employee";

    private static readonly Guid StaffOne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StaffTwo = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void TheMatcherAndTheLegacyReadersLiveInTheSharedLibrary()
    {
        typeof(PeopleProposal).Assembly.GetName().Name.ShouldBe("Csps.Legacy.Shared");
        typeof(StaffReader).Assembly.GetName().Name.ShouldBe("Csps.Legacy.Shared");
        typeof(LegacyPersonResolver).Assembly.GetName().Name.ShouldBe("Csps.Legacy.Shared");
        typeof(LegacyDates).Assembly.GetName().Name.ShouldBe("Csps.Legacy.Shared");
    }

    [Fact]
    public void PseudonymsAreNumberedInOrdinalOrderOfTheLegacyUserId()
    {
        var result = Build(
            users: [User("b"), User("a"), User("c")],
            roles: [],
            userRoles: [],
            staff: []);

        result.Pairs.Select(static pair => (pair.Pseudonym, pair.LegacyUserId)).ShouldBe(
            [("Legacy staff 1", "a"), ("Legacy staff 2", "b"), ("Legacy staff 3", "c")]);
    }

    [Fact]
    public void AnEmailMatchIgnoresCaseAndSurroundingSpaces()
    {
        var result = Build([User("a", email: "  Ada@Example.Invalid ")], staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero", Admin)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.MatchedStaffId.ShouldBe(StaffOne);
        pair.MatchedBy.ShouldBe(PeopleMatchedBy.Email);
        pair.Ambiguous.ShouldBeFalse();
    }

    [Fact]
    public void EmailBeatsUserNameAndDisplayName()
    {
        var result = Build(
            [User("a", userName: "two@example.invalid", email: "one@example.invalid", first: "Bea", last: "Two")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Admin)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.MatchedStaffId.ShouldBe(StaffOne);
        pair.MatchedBy.ShouldBe(PeopleMatchedBy.Email);
    }

    [Fact]
    public void UserNameThatIsACspsEmailMatchesWhenTheLegacyEmailIsBlank()
    {
        var result = Build([User("a", userName: "ONE@example.invalid", email: "", first: "Bea", last: "Two")], staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Admin)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.MatchedStaffId.ShouldBe(StaffOne);
        pair.MatchedBy.ShouldBe(PeopleMatchedBy.UserName);
    }

    [Fact]
    public void DisplayNameMatchesFirstAndLastNameIgnoringCaseAndSpaces()
    {
        var result = Build([User("a", userName: "nobody", first: " bea ", last: "TWO ")], staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Manager)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.MatchedStaffId.ShouldBe(StaffTwo);
        pair.MatchedBy.ShouldBe(PeopleMatchedBy.DisplayName);
        pair.StaffRole.ShouldBe(Manager);
    }

    [Fact]
    public void AnUnmatchedUserAndOneWithBlankValuesGoToTheLegacyHolder()
    {
        var result = Build(
            [User("a", userName: "stranger", email: "stranger@example.invalid", first: "Sam", last: "Nobody"), User("b", userName: " ", email: null, first: "", last: "")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "", "", Manager)]);

        result.Pairs.ShouldAllBe(static pair => pair.MatchedStaffId == null && pair.MatchedBy == PeopleMatchedBy.None && !pair.Ambiguous && pair.RoleCheck == PeopleRoleCheck.NotApplicable);
    }

    [Fact]
    public void TwoLegacyUsersThatMatchTheSameAccountAreBothAmbiguousAndNeitherIsMerged()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b", userName: "one@example.invalid", email: null), User("c", email: "two@example.invalid")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Manager)]);

        var first = result.Pairs[0];
        var second = result.Pairs[1];
        var third = result.Pairs[2];
        foreach (var pair in new[] { first, second })
        {
            pair.Ambiguous.ShouldBeTrue();
            pair.MatchedStaffId.ShouldBeNull();
            pair.CandidateStaffIds.ShouldBe([StaffOne]);
            pair.RoleCheck.ShouldBe(PeopleRoleCheck.NotApplicable);
        }

        third.Ambiguous.ShouldBeFalse();
        third.MatchedStaffId.ShouldBe(StaffTwo);
    }

    [Fact]
    public void OneLegacyUserWhoseNamesFitTwoAccountsIsAmbiguous()
    {
        var result = Build(
            [User("a", userName: "nobody", first: "Bea", last: "Two")],
            staff: [Staff(StaffOne, "one@example.invalid", "Bea", "Two", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Manager)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.Ambiguous.ShouldBeTrue();
        pair.MatchedStaffId.ShouldBeNull();
        pair.CandidateStaffIds.ShouldBe([StaffOne, StaffTwo], ignoreOrder: true);
    }

    [Theory]
    [InlineData(Company, Manager, "Passes")]
    [InlineData(Company, Admin, "Flagged")]
    [InlineData(Employee, Admin, "Passes")]
    [InlineData(Employee, Manager, "Flagged")]
    [InlineData(Admin, Admin, "Passes")]
    [InlineData(Admin, Manager, "Passes")]
    [InlineData("Mystery", Admin, "Flagged")]
    public void TheRoleRuleChecksEachMatchedPair(string legacyRole, string staffRole, string expected)
    {
        var result = Build(
            [User("a", email: "one@example.invalid")],
            roles: [Role("r1", legacyRole)],
            userRoles: [Link("a", "r1")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", staffRole)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.RoleCheck.ToString().ShouldBe(expected);
        pair.LegacyRoles.ShouldBe([legacyRole]);
    }

    [Fact]
    public void AMatchedUserWithNoLegacyRoleIsFlaggedAndAUserWithTwoRolesPassesWhenOneRoleFits()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b", email: "two@example.invalid")],
            roles: [Role("r1", Company), Role("r2", Employee)],
            userRoles: [Link("b", "r1"), Link("b", "r2")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Admin)]);

        result.Pairs[0].RoleCheck.ShouldBe(PeopleRoleCheck.Flagged);
        result.Pairs[1].RoleCheck.ShouldBe(PeopleRoleCheck.Passes);
        result.Pairs[1].LegacyRoles.ShouldBe([Company, Employee]);
    }

    [Fact]
    public void OverridesParseTheTwoAcceptedFormsAndSkipBlankAndHeadingLines()
    {
        var overrides = PeopleOverrides.Parse("# Owner corrections\n*Created: 2026-12-11T08:00:00-06:00 · Updated: 2026-12-11T08:00:00-06:00*\n\nLegacy staff 2: someone@example.invalid\r\n  Legacy staff 3: None  \n");

        overrides.Entries.ShouldBe([new PeopleOverride(2, "someone@example.invalid", 4), new PeopleOverride(3, null, 5)]);
    }

    [Theory]
    [InlineData("Legacy staff 2 someone@example.invalid", 1)]
    [InlineData("Legacy staff: someone@example.invalid", 1)]
    [InlineData("Legacy staff 0: none", 1)]
    [InlineData("Legacy staff 2:", 1)]
    [InlineData("Legacy staff 2: two words@example.invalid", 1)]
    [InlineData("Legacy staff 2: not-an-email", 1)]
    [InlineData("legacy staff 2: none", 1)]
    [InlineData("Legacy staff 99999999999: none", 1)]
    [InlineData("random text", 1)]
    public void ALineInAnotherFormThrowsWithItsLineNumberAndNeverItsText(string line, int expectedLine)
    {
        var exception = Should.Throw<PeopleOverridesFormatException>(() => PeopleOverrides.Parse(line));

        exception.Line.ShouldBe(expectedLine);
        exception.Message.ShouldBe($"Line {expectedLine} is not in the form `Legacy staff N: email or none`.");
    }

    [Fact]
    public void ABadLineAfterGoodOnesNamesItsOwnLineNumberOnly()
    {
        var exception = Should.Throw<PeopleOverridesFormatException>(() => PeopleOverrides.Parse("Legacy staff 1: none\n\nSENTINEL-SECRET-LINE\nLegacy staff 2: none"));

        exception.Line.ShouldBe(3);
        exception.Message.ShouldNotContain("SENTINEL", Case.Insensitive);
    }

    [Fact]
    public void TheSameLegacyStaffNumberTwiceIsAFormatError()
    {
        var exception = Should.Throw<PeopleOverridesFormatException>(() => PeopleOverrides.Parse("Legacy staff 1: none\nLegacy staff 1: one@example.invalid"));

        exception.Line.ShouldBe(2);
    }

    [Fact]
    public void AnOverrideNamesTheAccountAndIsAppliedAfterMatching()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b", email: "stranger@example.invalid")],
            roles: [Role("r1", Company)],
            userRoles: [Link("b", "r1")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Manager)],
            overrides: "Legacy staff 2: TWO@example.invalid");

        result.OverridesApplied.ShouldBe(1);
        result.Problems.ShouldBeEmpty();
        var pair = result.Pairs[1];
        pair.MatchedStaffId.ShouldBe(StaffTwo);
        pair.MatchedBy.ShouldBe(PeopleMatchedBy.OwnerOverride);
        pair.RoleCheck.ShouldBe(PeopleRoleCheck.Passes);
        result.Pairs[0].MatchedBy.ShouldBe(PeopleMatchedBy.Email);
    }

    [Fact]
    public void AnOverrideOfNoneSendsTheUserToTheLegacyHolderAndResolvesAnAmbiguousPair()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b", userName: "one@example.invalid", email: null)],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "Legacy staff 1: one@example.invalid\nLegacy staff 2: none");

        result.OverridesApplied.ShouldBe(2);
        result.Pairs[0].MatchedStaffId.ShouldBe(StaffOne);
        result.Pairs[0].Ambiguous.ShouldBeFalse();
        result.Pairs[1].MatchedStaffId.ShouldBeNull();
        result.Pairs[1].Ambiguous.ShouldBeFalse();
        result.Pairs[1].MatchedBy.ShouldBe(PeopleMatchedBy.OwnerOverride);
        result.Pairs[1].RoleCheck.ShouldBe(PeopleRoleCheck.NotApplicable);
    }

    [Fact]
    public void AnAmbiguousPairStaysAmbiguousUntilTheOwnerNamesIt()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b", userName: "one@example.invalid", email: null)],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "Legacy staff 1: one@example.invalid");

        result.Pairs[0].Ambiguous.ShouldBeFalse();
        result.Pairs[1].Ambiguous.ShouldBeTrue();
        result.Pairs[1].MatchedStaffId.ShouldBeNull();
    }

    [Fact]
    public void AnOverrideEmailThatMatchesNoLiveStaffIsReportedByLineNumberOnlyAndChangesNothing()
    {
        var result = Build(
            [User("a", email: "one@example.invalid")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "\nLegacy staff 1: ghost@example.invalid");

        result.Problems.ShouldBe([new OverrideProblem(2, OverrideProblemKind.UnknownStaff)]);
        result.OverridesApplied.ShouldBe(0);
        result.Pairs[0].MatchedBy.ShouldBe(PeopleMatchedBy.Email);
    }

    [Fact]
    public void AnOverrideForALegacyStaffNumberThatDoesNotExistIsReportedByLineNumber()
    {
        var result = Build([User("a")], staff: [], overrides: "Legacy staff 5: none");

        result.Problems.ShouldBe([new OverrideProblem(1, OverrideProblemKind.UnknownPseudonym)]);
        result.OverridesApplied.ShouldBe(0);
    }

    [Fact]
    public void TwoOverridesOnTheSameAccountAreBothReportedByLineNumber()
    {
        var result = Build(
            [User("a"), User("b")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "Legacy staff 1: one@example.invalid\nLegacy staff 2: one@example.invalid");

        result.Problems.ShouldBe([new OverrideProblem(1, OverrideProblemKind.SharedStaff), new OverrideProblem(2, OverrideProblemKind.SharedStaff)]);
    }

    [Fact]
    public void AnOverrideOnAnAccountAnotherUserGotByMatchIsReportedForTheOverrideLineOnly()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "# note\nLegacy staff 2: one@example.invalid");

        result.Problems.ShouldBe([new OverrideProblem(2, OverrideProblemKind.SharedStaff)]);
    }

    [Fact]
    public void AnAccountThatMovesFromOneUserToAnotherIsNotAClash()
    {
        var result = Build(
            [User("a", email: "one@example.invalid"), User("b")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "Legacy staff 1: none\nLegacy staff 2: one@example.invalid");

        result.Problems.ShouldBeEmpty();
        result.Pairs[1].MatchedStaffId.ShouldBe(StaffOne);
    }

    [Fact]
    public void AnOverrideThatRepeatsTheUsersOwnMatchIsNotAClash()
    {
        var result = Build(
            [User("a", email: "one@example.invalid")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "Legacy staff 1: one@example.invalid");

        result.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void TwoOverridesOnDifferentAccountsAreNotAClash()
    {
        var result = Build(
            [User("a"), User("b")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin), Staff(StaffTwo, "two@example.invalid", "Yan", "One", Admin)],
            overrides: "Legacy staff 1: one@example.invalid\nLegacy staff 2: two@example.invalid");

        result.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ProblemsComeInLineOrderWhateverTheirKind()
    {
        var result = Build(
            [User("a"), User("b"), User("c")],
            staff: [Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin)],
            overrides: "Legacy staff 3: ghost@example.invalid\nLegacy staff 1: one@example.invalid\nLegacy staff 2: one@example.invalid");

        result.Problems.ShouldBe(
            [
                new OverrideProblem(1, OverrideProblemKind.UnknownStaff),
                new OverrideProblem(2, OverrideProblemKind.SharedStaff),
                new OverrideProblem(3, OverrideProblemKind.SharedStaff),
            ]);
    }

    [Fact]
    public void TheCountsAddUpAndNameTheRuleBreakers()
    {
        var result = Build(
            [
                User("a", email: "one@example.invalid"),
                User("b", userName: "two@example.invalid", email: null),
                User("c", userName: "nobody", first: "Cal", last: "Three"),
                User("d", email: "dup@example.invalid"),
                User("e", email: "dup@example.invalid"),
                User("f", userName: "stranger", first: "Sam", last: "Nobody"),
            ],
            roles: [Role("r1", Company), Role("r2", Employee)],
            userRoles: [Link("a", "r1"), Link("b", "r2"), Link("c", "r2")],
            staff:
            [
                Staff(StaffOne, "one@example.invalid", "Zed", "Zero", Admin),
                Staff(StaffTwo, "two@example.invalid", "Bea", "Two", Admin),
                Staff(Guid.Parse("33333333-3333-3333-3333-333333333333"), "three@example.invalid", "Cal", "Three", Manager),
                Staff(Guid.Parse("44444444-4444-4444-4444-444444444444"), "dup@example.invalid", "Dee", "Dup", Manager),
            ],
            overrides: "Legacy staff 6: none");

        var counts = result.Counts;
        counts.ByEmail.ShouldBe(1);
        counts.ByUserName.ShouldBe(1);
        counts.ByDisplayName.ShouldBe(1);
        counts.Ambiguous.ShouldBe(2);
        counts.Unmatched.ShouldBe(1);
        counts.OverridesApplied.ShouldBe(1);
        counts.RoleFlags.ShouldBe(2);
    }

    [Fact]
    public void ADeletedStaffAccountIsNeverMatchedByEmailUserNameOrDisplayName()
    {
        var result = Build(
            [
                User("a", userName: "x1", email: "gone@example.invalid"),
                User("b", userName: "GONE@example.invalid", email: ""),
                User("c", userName: "x3", first: "Gina", last: "Gone"),
            ],
            staff: [new LiveStaff(StaffOne, "gone@example.invalid", "Gina", "Gone", Admin, IsActive: true, IsDeleted: true)]);

        result.Pairs.ShouldAllBe(static pair => pair.MatchedStaffId == null && !pair.Ambiguous && pair.MatchedBy == PeopleMatchedBy.None);
        result.Counts.Unmatched.ShouldBe(3);
    }

    [Fact]
    public void ADeletedAccountDoesNotMakeAnActiveAccountWithTheSameEmailAmbiguous()
    {
        var result = Build(
            [User("a", email: "same@example.invalid")],
            staff: [new LiveStaff(StaffOne, "same@example.invalid", "Old", "One", Admin, IsActive: true, IsDeleted: true), Staff(StaffTwo, "same@example.invalid", "New", "Two", Admin)]);

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.MatchedStaffId.ShouldBe(StaffTwo);
        pair.Ambiguous.ShouldBeFalse();
    }

    [Fact]
    public void AnOverrideNamingADeletedAccountIsReportedAsUnknownStaff()
    {
        var result = Build(
            [User("a")],
            staff: [new LiveStaff(StaffOne, "gone@example.invalid", "Gina", "Gone", Admin, IsActive: true, IsDeleted: true)],
            overrides: "Legacy staff 1: gone@example.invalid");

        result.Problems.ShouldHaveSingleItem().Kind.ShouldBe(OverrideProblemKind.UnknownStaff);
        result.Pairs.Single().MatchedStaffId.ShouldBeNull();
    }

    [Fact]
    public void AnInactiveAccountCanStillBeMatchedAndThePairIsMarkedInactive()
    {
        var result = Build(
            [User("a", email: "idle@example.invalid"), User("b", email: "busy@example.invalid")],
            staff: [new LiveStaff(StaffOne, "idle@example.invalid", "Ida", "Idle", Admin, IsActive: false, IsDeleted: false), Staff(StaffTwo, "busy@example.invalid", "Bo", "Busy", Admin)]);

        var idle = result.Pairs.Single(static pair => pair.LegacyUserId == "a");
        idle.MatchedStaffId.ShouldBe(StaffOne);
        idle.AccountInactive.ShouldBeTrue();
        result.Pairs.Single(static pair => pair.LegacyUserId == "b").AccountInactive.ShouldBeFalse();
    }

    [Fact]
    public void AnOwnerOverrideToAnInactiveAccountIsMarkedInactiveToo()
    {
        var result = Build(
            [User("a")],
            staff: [new LiveStaff(StaffOne, "idle@example.invalid", "Ida", "Idle", Admin, IsActive: false, IsDeleted: false)],
            overrides: "Legacy staff 1: idle@example.invalid");

        var pair = result.Pairs.ShouldHaveSingleItem();
        pair.MatchedStaffId.ShouldBe(StaffOne);
        pair.AccountInactive.ShouldBeTrue();
    }

    private static PeopleProposalResult Build(
        FullAspNetUsersRow[] users,
        FullAspNetRolesRow[]? roles = null,
        FullAspNetUserRolesRow[]? userRoles = null,
        LiveStaff[]? staff = null,
        string overrides = "") =>
        PeopleProposal.Build(users, roles ?? [], userRoles ?? [], staff ?? [], PeopleOverrides.Parse(overrides));

    private static FullAspNetUsersRow User(string id, string? userName = null, string? email = null, string first = "", string last = "") =>
        new() { Id = id, UserName = userName, Email = email, FirstName = first, LastName = last };

    private static FullAspNetRolesRow Role(string id, string name) => new() { Id = id, Name = name };

    private static FullAspNetUserRolesRow Link(string userId, string roleId) => new() { UserId = userId, RoleId = roleId };

    private static LiveStaff Staff(Guid id, string email, string first, string last, string role) => new(id, email, first, last, role, IsActive: true, IsDeleted: false);
}
