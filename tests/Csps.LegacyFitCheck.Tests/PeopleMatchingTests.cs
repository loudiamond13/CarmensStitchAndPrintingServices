using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Mapping;

namespace Csps.LegacyFitCheck.Tests;

public sealed class PeopleMatchingTests
{
    private const string AdminName = "SENTINEL-USER-1@example.invalid";

    [Theory]
    [InlineData("SENTINEL-USER-1@example.invalid")]
    [InlineData(" sentinel-user-1@EXAMPLE.invalid ")]
    public void ANameMatchesIgnoringCaseAndSpaces(string text)
    {
        var people = Build([User("u1", AdminName)], [Role("r-admin", "Admin")], [Link("u1", "r-admin")]);

        var match = people.Resolve(text);

        match.IsHolder.ShouldBeFalse();
        match.UserId.ShouldBe(people.TrialStaff.ShouldHaveSingleItem().Id);
        match.RuleKey.ShouldBeNull();
    }

    [Fact]
    public void TwoAdminsGetNumberedPseudonymsInLegacyIdOrder()
    {
        var people = Build(
            [User("b", "SENTINEL-USER-2@example.invalid"), User("a", "SENTINEL-USER-1@example.invalid")],
            [Role("r-admin", "Admin")],
            [Link("a", "r-admin"), Link("b", "r-admin")]);

        people.TrialStaff.Select(static staff => staff.Pseudonym).ShouldBe(["Legacy staff 1", "Legacy staff 2"]);
        people.TrialStaff.Select(static staff => staff.Email).ShouldBe(["legacy-staff-1@example.invalid", "legacy-staff-2@example.invalid"]);
        people.TrialStaff.Select(static staff => staff.Id).Distinct().Count().ShouldBe(2);
        people.Resolve("SENTINEL-USER-1@example.invalid").UserId.ShouldBe(people.TrialStaff[0].Id);
        people.Resolve("SENTINEL-USER-2@example.invalid").UserId.ShouldBe(people.TrialStaff[1].Id);
    }

    [Theory]
    [InlineData("Company")]
    [InlineData("Employee")]
    [InlineData("Manager")]
    public void ARoleWithoutACspsMatchUsesTheHolderAndNamesTheRole(string roleName)
    {
        var people = Build([User("u1", AdminName)], [Role("r1", roleName)], [Link("u1", "r1")]);

        var match = people.Resolve(AdminName);

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.role-no-match");
        match.ListValue.ShouldBe(roleName);
        people.TrialStaff.ShouldBeEmpty();
    }

    [Fact]
    public void AUserWithNoRoleUsesTheHolderWithNoRoleName()
    {
        var people = Build([User("u1", AdminName)], [Role("r-admin", "Admin")], []);

        var match = people.Resolve(AdminName);

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.role-no-match");
        match.ListValue.ShouldBeNull();
        people.TrialStaff.ShouldBeEmpty();
    }

    [Fact]
    public void AnAdminWhoAlsoHasAnotherRoleStillBecomesTrialStaff()
    {
        var people = Build([User("u1", AdminName)], [Role("r-admin", "admin"), Role("r-co", "Company")], [Link("u1", "r-admin"), Link("u1", "r-co")]);

        people.Resolve(AdminName).IsHolder.ShouldBeFalse();
        people.TrialStaff.ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankTextUsesTheHolderWithTheBlankReason(string? text)
    {
        var people = Build([User("u1", AdminName)], [Role("r-admin", "Admin")], [Link("u1", "r-admin")]);

        var match = people.Resolve(text);

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.blank");
        match.ListValue.ShouldBeNull();
    }

    [Fact]
    public void AnUnknownNameUsesTheHolderAndKeepsTheTrimmedTextForTheLocalFile()
    {
        var people = Build([User("u1", AdminName)], [Role("r-admin", "Admin")], [Link("u1", "r-admin")]);

        var match = people.Resolve(" SENTINEL-NOBODY ");

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.unknown-name");
        match.ListValue.ShouldBe("SENTINEL-NOBODY");
    }

    [Fact]
    public void TheEmptyMatchingSendsEveryNameToTheHolder()
    {
        PeopleMatching.Empty.Resolve(AdminName).RuleKey.ShouldBe("person.unknown-name");
        PeopleMatching.Empty.TrialStaff.ShouldBeEmpty();
    }

    [Fact]
    public void ThePseudonymHoldsNoPartOfTheLegacyUser()
    {
        var people = Build(
            [new LegacyUserRow { Id = "u1", UserName = AdminName, Email = "SENTINEL-MAIL@example.invalid" }],
            [Role("r-admin", "Admin")],
            [Link("u1", "r-admin")]);

        var staff = people.TrialStaff.ShouldHaveSingleItem();

        foreach (var part in new[] { "SENTINEL", "USER", "MAIL" })
        {
            staff.Pseudonym.ShouldNotContain(part, Case.Insensitive);
            staff.Email.ShouldNotContain(part, Case.Insensitive);
        }
    }

    [Theory]
    [InlineData("SENTINEL-ADA SENTINEL-ONE")]
    [InlineData("  sentinel-ada   SENTINEL-one ")]
    public void AUniqueDisplayNameMatchesTheUserWhenNoUserNameDoes(string text)
    {
        var people = Build([UserWithNames("u1", "sentinel-login", "SENTINEL-ADA", "SENTINEL-ONE")], [Role("r-admin", "Admin")], [Link("u1", "r-admin")]);

        var match = people.Resolve(text);

        match.IsHolder.ShouldBeFalse();
        match.UserId.ShouldBe(people.TrialStaff.ShouldHaveSingleItem().Id);
    }

    [Fact]
    public void ADisplayNameTwoLegacyUsersShareGoesToTheHolderAsAnUnknownName()
    {
        var people = Build(
            [UserWithNames("u1", "login-1", "SENTINEL-ADA", "SENTINEL-ONE"), UserWithNames("u2", "login-2", "SENTINEL-ADA", "SENTINEL-ONE")],
            [Role("r-admin", "Admin")],
            [Link("u1", "r-admin"), Link("u2", "r-admin")]);

        var match = people.Resolve("SENTINEL-ADA SENTINEL-ONE");

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.unknown-name");
        match.ListValue.ShouldBe("SENTINEL-ADA SENTINEL-ONE");
    }

    [Fact]
    public void AUserNameHeldByTwoLegacyUsersGoesToTheHolderNotToTheFirst()
    {
        var people = Build(
            [UserWithNames("u1", "dup", "A", "B"), UserWithNames("u2", "DUP", "C", "D")],
            [Role("r-admin", "Admin")],
            [Link("u1", "r-admin"), Link("u2", "r-admin")]);

        var match = people.Resolve("dup");

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.unknown-name");
    }

    [Fact]
    public void AUserNameBeatsADisplayNameThatSomeoneElseHas()
    {
        var people = Build(
            [UserWithNames("u1", "same text", "A", "B"), UserWithNames("u2", "other", "same", "text")],
            [Role("r-admin", "Admin"), Role("r-co", "Company")],
            [Link("u1", "r-admin"), Link("u2", "r-co")]);

        var match = people.Resolve("same text");

        match.UserId.ShouldBe(people.TrialStaff.ShouldHaveSingleItem().Id);
    }

    [Fact]
    public void ADisplayNameMatchOnAUserWithoutAnAdminRoleNamesTheRole()
    {
        var people = Build([UserWithNames("u1", "login", "SENTINEL-ADA", "SENTINEL-ONE")], [Role("r1", "Company")], [Link("u1", "r1")]);

        var match = people.Resolve("SENTINEL-ADA SENTINEL-ONE");

        match.UserId.ShouldBe(LegacyHolder.Id);
        match.RuleKey.ShouldBe("person.role-no-match");
        match.ListValue.ShouldBe("Company");
    }

    [Theory]
    [InlineData("login-1")]
    [InlineData("SENTINEL-ADA SENTINEL-ONE")]
    [InlineData("SENTINEL-CAL SENTINEL-TWO")]
    [InlineData("dup")]
    [InlineData("same")]
    [InlineData("SENTINEL-NOBODY")]
    [InlineData("")]
    public void TheTrialMatchingAndThePreviewResolverAgreeOnWhoIsFound(string text)
    {
        LegacyUserRow[] users =
        [
            UserWithNames("u1", "login-1", "SENTINEL-ADA", "SENTINEL-ONE"),
            UserWithNames("u2", "dup", "SENTINEL-BEN", "SENTINEL-TWO"),
            UserWithNames("u3", "DUP", "SENTINEL-CAL", "SENTINEL-TWO"),
            UserWithNames("u4", "login-4", "SENTINEL-CAL", "SENTINEL-TWO"),
            UserWithNames("u5", "same", "SENTINEL-EVE", "SENTINEL-FIVE"),
            UserWithNames("u6", "login-6", "same", string.Empty),
        ];
        var people = Build(users, [Role("r-admin", "Admin")], [.. users.Select(static user => Link(user.Id, "r-admin"))]);

        people.Resolve(text).IsHolder.ShouldBe(LegacyPersonResolver.Resolve(text, users) is null);
    }

    private static LegacyUserRow UserWithNames(string id, string userName, string first, string last) =>
        new() { Id = id, UserName = userName, Email = null, FirstName = first, LastName = last };

    private static PeopleMatching Build(LegacyUserRow[] users, LegacyRoleRow[] roles, LegacyUserRoleRow[] links) =>
        PeopleMatching.Build(users, roles, links);

    private static LegacyUserRow User(string id, string userName) => new() { Id = id, UserName = userName, Email = userName };

    private static LegacyRoleRow Role(string id, string name) => new() { Id = id, Name = name };

    private static LegacyUserRoleRow Link(string userId, string roleId) => new() { UserId = userId, RoleId = roleId };
}
