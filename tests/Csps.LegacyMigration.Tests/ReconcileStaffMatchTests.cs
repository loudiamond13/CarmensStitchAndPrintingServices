using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The reconciler's own people matcher (MIG-06). It is written from the approved rules and shares no code with the import, and a cross-check
/// fact proves the two agree on the same made-up users.
/// </summary>
public sealed class ReconcileStaffMatchTests
{
    private static readonly Guid AccountA = new("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid AccountB = new("aaaaaaaa-0000-0000-0000-000000000002");
    private static readonly Guid AccountC = new("aaaaaaaa-0000-0000-0000-000000000003");

    [Theory]
    [InlineData("  ADA@example.invalid ", "other", "Email")]
    [InlineData("", "ada@example.invalid", "UserName")]
    public void AUserIsMatchedByEmailThenByUserNameAgainstTheAccountEmail(string email, string userName, string by)
    {
        var user = new FullAspNetUsersRow { Id = "U1", Email = email, UserName = userName, FirstName = "Nobody", LastName = "Known" };

        var match = UserMatcher.Match([user], [Account(AccountA, "ada@example.invalid", "Ada", "Alpha")]).Single();

        (match.StaffId, match.MatchedBy, match.Ambiguous).ShouldBe((AccountA, Enum.Parse<StaffMatchedBy>(by), false));
    }

    [Fact]
    public void AUserIsMatchedByTrimmedDisplayNameIgnoringLetterCase()
    {
        var user = new FullAspNetUsersRow { Id = "U1", UserName = "u1", FirstName = " ada ", LastName = "ALPHA" };

        var match = UserMatcher.Match([user], [Account(AccountA, null, "Ada", "Alpha")]).Single();

        (match.StaffId, match.MatchedBy).ShouldBe((AccountA, StaffMatchedBy.DisplayName));
    }

    [Fact]
    public void EmailBeatsUserNameAndUserNameBeatsDisplayName()
    {
        var user = new FullAspNetUsersRow { Id = "U1", Email = "a@example.invalid", UserName = "b@example.invalid", FirstName = "Cleo", LastName = "Gamma" };
        var staff = new[]
        {
            Account(AccountA, "a@example.invalid", "X", "X"),
            Account(AccountB, "b@example.invalid", "Y", "Y"),
            Account(AccountC, null, "Cleo", "Gamma"),
        };

        UserMatcher.Match([user], staff).Single().StaffId.ShouldBe(AccountA);
        user.Email = null;
        UserMatcher.Match([user], staff).Single().StaffId.ShouldBe(AccountB);
        user.UserName = null;
        UserMatcher.Match([user], staff).Single().StaffId.ShouldBe(AccountC);
    }

    [Fact]
    public void TwoAccountsWithOneDisplayNameAreAmbiguousAndMatchedToNeither()
    {
        var user = new FullAspNetUsersRow { Id = "U1", UserName = "u1", FirstName = "Dana", LastName = "Delta" };

        var match = UserMatcher.Match([user], [Account(AccountA, null, "Dana", "Delta"), Account(AccountB, null, "Dana", "Delta")]).Single();

        (match.StaffId, match.Ambiguous, match.MatchedBy).ShouldBe((null, true, StaffMatchedBy.DisplayName));
    }

    [Fact]
    public void AnAccountTwoLegacyUsersClaimIsAmbiguousForBothAndMatchedToNeither()
    {
        var users = new[]
        {
            new FullAspNetUsersRow { Id = "U1", Email = "e@example.invalid", UserName = "u1" },
            new FullAspNetUsersRow { Id = "U2", Email = "E@example.invalid", UserName = "u2" },
        };

        var matches = UserMatcher.Match(users, [Account(AccountA, "e@example.invalid", "E", "E")]);

        matches.ShouldAllBe(static match => match.StaffId == null && match.Ambiguous);
    }

    [Fact]
    public void ADeletedAccountIsNeverMatchedAndAUserWhoseOnlyFitIsDeletedIsCounted()
    {
        var users = new[]
        {
            new FullAspNetUsersRow { Id = "U1", Email = "gone@example.invalid", UserName = "u1" },
            new FullAspNetUsersRow { Id = "U2", Email = "nobody@example.invalid", UserName = "u2" },
        };

        var matches = UserMatcher.Match(users, [Account(AccountA, "gone@example.invalid", "G", "G", deleted: true)]);

        matches.Select(static match => (match.StaffId, match.DeletedAccountOnly)).ShouldBe([((Guid?)null, true), (null, false)]);
    }

    [Fact]
    public void AnInactiveAccountIsMatched()
    {
        var user = new FullAspNetUsersRow { Id = "U1", Email = "off@example.invalid", UserName = "u1" };

        UserMatcher.Match([user], [new StaffAccount(AccountA, "off@example.invalid", "O", "O", false, false)]).Single().StaffId.ShouldBe(AccountA);
    }

    [Fact]
    public void PseudonymsAreNumberedByOrdinalUserId()
    {
        var users = new[] { new FullAspNetUsersRow { Id = "b", UserName = "ub" }, new FullAspNetUsersRow { Id = "a", UserName = "ua" }, new FullAspNetUsersRow { Id = "B", UserName = "uB" } };

        UserMatcher.Match(users, []).Select(static match => (match.UserId, match.Pseudonym)).ShouldBe([("B", "Legacy staff 1"), ("a", "Legacy staff 2"), ("b", "Legacy staff 3")]);
    }

    [Fact]
    public void TheReconcilersMatcherAgreesWithTheSharedOneOnTheSameUsers()
    {
        var gone = new Guid("aaaaaaaa-0000-0000-0000-0000000000f1");
        var users = new[]
        {
            new FullAspNetUsersRow { Id = "U1", UserName = "u1", Email = "a@example.invalid", FirstName = "Ada", LastName = "Alpha" },
            new FullAspNetUsersRow { Id = "U2", UserName = "b@example.invalid", FirstName = "Bea", LastName = "Beta" },
            new FullAspNetUsersRow { Id = "U3", UserName = "u3", FirstName = "Cleo", LastName = "Gamma" },
            new FullAspNetUsersRow { Id = "U4", UserName = "u4", FirstName = "Dana", LastName = "Delta" },
            new FullAspNetUsersRow { Id = "U5", UserName = "u5", Email = "e@example.invalid" },
            new FullAspNetUsersRow { Id = "U6", UserName = "u6", Email = "E@example.invalid" },
            new FullAspNetUsersRow { Id = "U7", UserName = "u7", Email = "f@example.invalid" },
            new FullAspNetUsersRow { Id = "U8", UserName = "u8", Email = "g@example.invalid" },
            new FullAspNetUsersRow { Id = "U9", UserName = "u9", FirstName = "Nobody", LastName = "Known" },
        };
        var staff = new[]
        {
            new StaffAccount(AccountA, "a@example.invalid", "A", "A", true, false),
            new StaffAccount(AccountB, "b@example.invalid", "B", "B", true, false),
            new StaffAccount(AccountC, null, "Cleo", "Gamma", true, false),
            new StaffAccount(Guid.NewGuid(), null, "Dana", "Delta", true, false),
            new StaffAccount(Guid.NewGuid(), null, "Dana", "Delta", true, false),
            new StaffAccount(Guid.NewGuid(), "e@example.invalid", "E", "E", true, false),
            new StaffAccount(gone, "f@example.invalid", "F", "F", true, true),
            new StaffAccount(Guid.NewGuid(), "g@example.invalid", "G", "G", false, false),
        };

        var own = UserMatcher.Match(users, staff);
        var people = LegacyPeople.Build(users, [], [], [.. staff.Select(static account => new LiveStaff(account.Id, account.Email, account.FirstName, account.LastName, "Admin", account.IsActive, account.IsDeleted))]);

        own.Count.ShouldBe(people.Pairs.Count);
        for (var index = 0; index < own.Count; index++)
        {
            var mine = own[index];
            var shared = people.Pairs[index];
            (mine.Pseudonym, mine.UserId, mine.StaffId, mine.Ambiguous, mine.MatchedBy.ToString()).ShouldBe((shared.Pseudonym, shared.LegacyUserId, shared.MatchedStaffId, shared.Ambiguous, shared.MatchedBy.ToString()));
            var user = users.Single(row => row.Id == mine.UserId);
            var asked = new[] { user.UserName, $"{user.FirstName} {user.LastName}".Trim(), user.Email }.First(static text => !string.IsNullOrWhiteSpace(text));
            mine.DeletedAccountOnly.ShouldBe(people.Resolve(asked).ReasonKey == LegacyPeople.DeletedAccount, mine.Pseudonym);
        }

        own.Count(static match => match.DeletedAccountOnly).ShouldBe(1);
    }

    private static StaffAccount Account(Guid id, string? email, string first, string last, bool deleted = false) => new(id, email, first, last, true, deleted);
}
