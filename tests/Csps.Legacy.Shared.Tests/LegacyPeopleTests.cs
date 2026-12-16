using System.Reflection;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.SharedTests;

/// <summary>MIG-06: legacy name text resolves to a CSPS staff id or the Legacy holder by the approved rules. Made-up people only (@example.invalid).</summary>
public sealed class LegacyPeopleTests
{
    private static readonly Guid StaffOne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StaffTwo = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void ALegacyUserPairedByEmailResolvesToThatStaffAccount()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid", first: "Ada", last: "Example")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(StaffOne);
        result.ReasonKey.ShouldBe(LegacyPeople.Matched);
        result.InactiveAccount.ShouldBeFalse();
    }

    [Theory]
    [InlineData("Ada Example")]
    [InlineData("  ADA   example ")]
    [InlineData("ADA")]
    public void MatchingIgnoresEdgeWhitespaceAndCase(string text)
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid", first: "Ada", last: "Example")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        people.Resolve(text).UserId.ShouldBe(StaffOne);
    }

    [Fact]
    public void ALegacyUserWithNoStaffAccountGoesToTheHolder()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid", first: "Ada", last: "Example")],
            staff: [Staff(StaffOne, "other@example.invalid", "Zed", "Zero")]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.Unmatched);
        result.InactiveAccount.ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t \n")]
    public void BlankTextGoesToTheHolder(string? text)
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        var result = people.Resolve(text);

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.Blank);
    }

    [Fact]
    public void AnUnknownNameGoesToTheHolder()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        var result = people.Resolve("nobody here");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.UnknownName);
    }

    [Fact]
    public void TextThatEqualsOnlyALegacyEmailGoesToTheHolder()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid", first: "Ada", last: "Example")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        var result = people.Resolve(" ADA@example.invalid ");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.EmailOnly);
    }

    [Fact]
    public void AUserNameHeldByTwoLegacyUsersGoesToTheHolder()
    {
        var people = Build(
            [
                User("a", userName: "pat", email: "one@example.invalid"),
                User("b", userName: "PAT", email: "two@example.invalid"),
            ],
            staff:
            [
                Staff(StaffOne, "one@example.invalid", "Zed", "Zero"),
                Staff(StaffTwo, "two@example.invalid", "Yan", "One"),
            ]);

        var result = people.Resolve("pat");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.Ambiguous);
    }

    [Fact]
    public void ADisplayNameHeldByTwoLegacyUsersGoesToTheHolder()
    {
        var people = Build(
            [
                User("a", userName: "pat1", email: "one@example.invalid", first: "Pat", last: "Same"),
                User("b", userName: "pat2", email: "two@example.invalid", first: "Pat", last: "Same"),
            ],
            staff:
            [
                Staff(StaffOne, "one@example.invalid", "Zed", "Zero"),
                Staff(StaffTwo, "two@example.invalid", "Yan", "One"),
            ]);

        var result = people.Resolve("Pat Same");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.Ambiguous);
    }

    [Fact]
    public void ALegacyUserWhoCouldMeanTwoStaffAccountsGoesToTheHolder()
    {
        var people = Build(
            [User("a", userName: "ada", first: "Ada", last: "Example")],
            staff:
            [
                Staff(StaffOne, "one@example.invalid", "Ada", "Example"),
                Staff(StaffTwo, "two@example.invalid", "Ada", "Example"),
            ]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.Ambiguous);
    }

    [Fact]
    public void AStaffAccountTwoLegacyUsersWouldGetIsNotCreditedToEither()
    {
        var people = Build(
            [
                User("a", userName: "ada", email: "ada@example.invalid"),
                User("b", userName: "bea", email: "ADA@example.invalid"),
            ],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        people.Resolve("ada").ReasonKey.ShouldBe(LegacyPeople.Ambiguous);
        people.Resolve("bea").UserId.ShouldBe(LegacyHolder.Id);
    }

    [Fact]
    public void ADeactivatedAccountIsKeptAndFlagged()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero", isActive: false)]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(StaffOne);
        result.ReasonKey.ShouldBe(LegacyPeople.Matched);
        result.InactiveAccount.ShouldBeTrue();
    }

    [Fact]
    public void ADeletedAccountIsNeverMatchedAndHasItsOwnReason()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero", isDeleted: true)]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.DeletedAccount);
        result.InactiveAccount.ShouldBeFalse();
    }

    [Fact]
    public void ALegacyUserWithNoStaffAccountAtAllIsStillUnmatchedNotDeleted()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff: [Staff(StaffOne, "other@example.invalid", "Zed", "Zero", isDeleted: true)]);

        people.Resolve("ada").ReasonKey.ShouldBe(LegacyPeople.Unmatched);
    }

    [Fact]
    public void ADeletedAndAnActiveAccountSharingAnEmailMatchTheActiveOne()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff:
            [
                Staff(StaffOne, "ada@example.invalid", "Zed", "Zero", isDeleted: true),
                Staff(StaffTwo, "ADA@example.invalid", "Yan", "One"),
            ]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(StaffTwo);
        result.ReasonKey.ShouldBe(LegacyPeople.Matched);
        people.Pairs.Single().MatchedStaffId.ShouldBe(StaffTwo);
    }

    [Fact]
    public void ADeactivatedAccountIsFlaggedWhileADeletedOneBesideItGoesToTheHolder()
    {
        var people = Build(
            [
                User("a", userName: "ada", email: "ada@example.invalid"),
                User("b", userName: "bea", email: "bea@example.invalid"),
            ],
            staff:
            [
                Staff(StaffOne, "ada@example.invalid", "Zed", "Zero", isActive: false),
                Staff(StaffTwo, "bea@example.invalid", "Yan", "One", isActive: false, isDeleted: true),
            ]);

        var kept = people.Resolve("ada");
        var dropped = people.Resolve("bea");

        kept.UserId.ShouldBe(StaffOne);
        kept.InactiveAccount.ShouldBeTrue();
        dropped.UserId.ShouldBe(LegacyHolder.Id);
        dropped.ReasonKey.ShouldBe(LegacyPeople.DeletedAccount);
    }

    [Fact]
    public void AUserNameThatEqualsAStaffEmailPairsByUserName()
    {
        var people = Build(
            [User("a", userName: "ada@example.invalid", email: "other@example.invalid")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        var result = people.Resolve("ada@example.invalid");

        result.UserId.ShouldBe(StaffOne);
        result.ReasonKey.ShouldBe(LegacyPeople.Matched);
        people.Pairs.Single().MatchedBy.ShouldBe(PeopleMatchedBy.UserName);
    }

    [Theory]
    [InlineData("ada")]
    [InlineData("Ada Example")]
    public void ADisplayNameMatchCreditsTheStaffAccountWithThatName(string text)
    {
        var people = Build(
            [User("a", userName: "ada", email: "legacy@example.invalid", first: "Ada", last: "Example")],
            staff: [Staff(StaffOne, "someone@example.invalid", "ada", "EXAMPLE")]);

        var result = people.Resolve(text);

        result.UserId.ShouldBe(StaffOne);
        result.ReasonKey.ShouldBe(LegacyPeople.Matched);
        people.Pairs.Single().MatchedBy.ShouldBe(PeopleMatchedBy.DisplayName);
    }

    [Fact]
    public void AStaffAccountWithNoEmailAndBlankNamesIsNeverMatched()
    {
        var people = Build(
            [User("a", userName: "ada"), User("b", userName: "bea", email: "bea@example.invalid")],
            staff:
            [
                new LiveStaff(StaffOne, null, string.Empty, string.Empty, "Admin", true, false),
                Staff(StaffTwo, "bea@example.invalid", "Yan", "One"),
            ]);

        people.Resolve("ada").ReasonKey.ShouldBe(LegacyPeople.Unmatched);
        people.Resolve("bea").UserId.ShouldBe(StaffTwo);
    }

    [Fact]
    public void ALegacyUserWithABlankEmailDoesNotMakeAnotherUsersEmailLookMatched()
    {
        var people = Build(
            [User("a", userName: "ada", email: ""), User("b", userName: "bea", email: "bea@example.invalid")],
            staff: [Staff(StaffOne, "bea@example.invalid", "Zed", "Zero")]);

        people.Resolve("bea@example.invalid").ReasonKey.ShouldBe(LegacyPeople.EmailOnly);
        people.Resolve("ada").ReasonKey.ShouldBe(LegacyPeople.Unmatched);
    }

    [Fact]
    public void ThePairsAndCountsAreExposedForTheConfirmationCheck()
    {
        var users = new[]
        {
            User("a", userName: "ada", email: "ada@example.invalid"),
            User("b", userName: "bea", email: "none@example.invalid", first: "Bea", last: "Example"),
            User("c", userName: "cy", email: "cy@example.invalid"),
        };
        var roles = new[] { new FullAspNetRolesRow { Id = "r1", Name = "Admin" } };
        var links = new[] { new FullAspNetUserRolesRow { UserId = "a", RoleId = "r1" }, new FullAspNetUserRolesRow { UserId = "b", RoleId = "r1" } };
        var people = LegacyPeople.Build(
            users,
            roles,
            links,
            [
                Staff(StaffOne, "ada@example.invalid", "Zed", "Zero"),
                Staff(StaffTwo, "x@example.invalid", "Bea", "Example"),
            ]);

        var pairs = people.Pairs;

        pairs.Select(static pair => pair.Pseudonym).ShouldBe(["Legacy staff 1", "Legacy staff 2", "Legacy staff 3"]);
        pairs.Select(static pair => pair.LegacyUserId).ShouldBe(["a", "b", "c"]);
        pairs.Select(static pair => pair.MatchedStaffId).ShouldBe([StaffOne, StaffTwo, null]);
        pairs.Select(static pair => pair.MatchedBy).ShouldBe([PeopleMatchedBy.Email, PeopleMatchedBy.DisplayName, PeopleMatchedBy.None]);
        people.Counts.ShouldBe(new PeopleCounts(ByEmail: 1, ByUserName: 0, ByDisplayName: 1, Unmatched: 1, Ambiguous: 0, RoleFlags: 0, OverridesApplied: 0));
    }

    [Fact]
    public void ARoleFlaggedPairShowsInTheCounts()
    {
        var users = new[] { User("a", userName: "ada", email: "ada@example.invalid") };
        var roles = new[] { new FullAspNetRolesRow { Id = "r1", Name = "Company" } };
        var links = new[] { new FullAspNetUserRolesRow { UserId = "a", RoleId = "r1" } };
        var people = LegacyPeople.Build(users, roles, links, [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero")]);

        people.Counts.RoleFlags.ShouldBe(1);
        people.Pairs.Single().RoleCheck.ShouldBe(PeopleRoleCheck.Flagged);
    }

    [Fact]
    public void ThePeopleWhoMatchAreTheSameOnesTheBalancePreviewRoutesToTheLegacyPersonResolverAndTheProposal()
    {
        var users = new[]
        {
            User("a", userName: "ada", email: "ada@example.invalid", first: "Ada", last: "Example"),
            User("b", userName: "bea", email: "bea@example.invalid", first: "Bea", last: "Example"),
            User("c", userName: "bea", email: "cy@example.invalid", first: "Cy", last: "Example"),
            User("d", userName: "dee", email: "dee@example.invalid", first: "Dee", last: "Example"),
        };
        var staff = new[]
        {
            Staff(StaffOne, "ada@example.invalid", "Zed", "Zero"),
            Staff(StaffTwo, "bea@example.invalid", "Yan", "One"),
        };
        var people = LegacyPeople.Build(users, [], [], staff);

        // The same routing as BalancePreview.Route: the resolver finds the legacy user, the proposal pairs it to staff, anything else is the holder.
        var proposal = PeopleProposal.Build(users, [], [], staff, PeopleOverrides.Empty);
        var staffByLegacyUser = proposal.Pairs
            .Where(static pair => pair.MatchedStaffId is not null)
            .ToDictionary(static pair => pair.LegacyUserId, static pair => pair.MatchedStaffId!.Value, StringComparer.Ordinal);

        var texts = new[] { "ada", "ADA", " Ada  Example ", "bea", "Bea Example", "Cy Example", "dee", "ADA@example.invalid", "dee@example.invalid", "", "   ", "someone else" };
        foreach (var text in texts)
        {
            var found = LegacyPersonResolver.Resolve(text, users);
            var expected = found is { } legacyId && staffByLegacyUser.TryGetValue(legacyId, out var staffId) ? staffId : LegacyHolder.Id;

            var result = people.Resolve(text);

            result.UserId.ShouldBe(expected, text);
            (result.ReasonKey == LegacyPeople.Matched).ShouldBe(expected != LegacyHolder.Id, text);
            if (found is not null)
            {
                result.ReasonKey.ShouldBeOneOf([LegacyPeople.Matched, LegacyPeople.Unmatched, LegacyPeople.Ambiguous], text);
            }
            else
            {
                result.ReasonKey.ShouldBeOneOf([LegacyPeople.Blank, LegacyPeople.UnknownName, LegacyPeople.EmailOnly, LegacyPeople.Ambiguous], text);
            }
        }

        people.Resolve("Cy Example").ReasonKey.ShouldBe(LegacyPeople.Unmatched);
        people.Resolve("bea").ReasonKey.ShouldBe(LegacyPeople.Ambiguous);
    }

    [Fact]
    public void EveryReasonKeyIsListedOnceAndUsed()
    {
        LegacyPeople.ReasonKeys.ShouldBe(
            [LegacyPeople.Matched, LegacyPeople.Blank, LegacyPeople.UnknownName, LegacyPeople.EmailOnly, LegacyPeople.Ambiguous, LegacyPeople.Unmatched, LegacyPeople.DeletedAccount],
            ignoreOrder: true);
        LegacyPeople.ReasonKeys.Distinct(StringComparer.Ordinal).Count().ShouldBe(LegacyPeople.ReasonKeys.Count);
        LegacyPeople.ReasonKeys.ShouldAllBe(static key => key.StartsWith("person.", StringComparison.Ordinal));
    }

    [Fact]
    public void TheResolverHasNoMemberThatCanWrite()
    {
        var members = typeof(LegacyPeople).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Cast<MethodBase>()
            .Concat(typeof(LegacyPeople).GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
        var forbidden = new[] { "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore.Identity", "Csps.Infrastructure.Persistence" };

        var offenders = members
            .SelectMany(static method => method.GetParameters().Select(static parameter => parameter.ParameterType))
            .Concat(typeof(LegacyPeople).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Select(static field => field.FieldType))
            .Where(type => forbidden.Any(prefix => (type.Namespace ?? string.Empty).StartsWith(prefix, StringComparison.Ordinal)))
            .Select(static type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty();
    }

    private static LegacyPeople Build(FullAspNetUsersRow[] users, LiveStaff[]? staff = null) =>
        LegacyPeople.Build(users, [], [], staff ?? []);

    private static FullAspNetUsersRow User(string id, string? userName = null, string? email = null, string first = "", string last = "") =>
        new() { Id = id, UserName = userName, Email = email, FirstName = first, LastName = last };

    private static LiveStaff Staff(Guid id, string email, string first, string last, bool isActive = true, bool isDeleted = false) =>
        new(id, email, first, last, "Admin", isActive, isDeleted);
}
