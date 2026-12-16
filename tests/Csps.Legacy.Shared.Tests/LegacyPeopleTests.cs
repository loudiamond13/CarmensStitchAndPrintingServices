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
    public void ADeletedAccountIsNeverMatched()
    {
        var people = Build(
            [User("a", userName: "ada", email: "ada@example.invalid")],
            staff: [Staff(StaffOne, "ada@example.invalid", "Zed", "Zero", isDeleted: true)]);

        var result = people.Resolve("ada");

        result.UserId.ShouldBe(LegacyHolder.Id);
        result.ReasonKey.ShouldBe(LegacyPeople.Unmatched);
        result.InactiveAccount.ShouldBeFalse();
    }

    [Fact]
    public void ThePeopleWhoMatchAreTheSameOnesTheLegacyPersonResolverFinds()
    {
        var users = new[]
        {
            User("a", userName: "ada", email: "ada@example.invalid", first: "Ada", last: "Example"),
            User("b", userName: "bea", email: "bea@example.invalid", first: "Bea", last: "Example"),
            User("c", userName: "bea", email: "cy@example.invalid", first: "Cy", last: "Example"),
        };
        var people = Build(
            users,
            staff:
            [
                Staff(StaffOne, "ada@example.invalid", "Zed", "Zero"),
                Staff(StaffTwo, "bea@example.invalid", "Yan", "One"),
            ]);

        foreach (var text in new[] { "ada", "Ada Example", "bea", "Cy Example", "ADA@example.invalid", "", "someone else" })
        {
            var found = LegacyPersonResolver.Resolve(text, users);
            if (found is null)
            {
                people.Resolve(text).UserId.ShouldBe(LegacyHolder.Id, text);
            }
        }

        people.Resolve("Cy Example").ReasonKey.ShouldBe(LegacyPeople.Unmatched);
    }

    [Fact]
    public void EveryReasonKeyIsListedOnceAndUsed()
    {
        LegacyPeople.ReasonKeys.ShouldBe(
            [LegacyPeople.Matched, LegacyPeople.Blank, LegacyPeople.UnknownName, LegacyPeople.EmailOnly, LegacyPeople.Ambiguous, LegacyPeople.Unmatched],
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
