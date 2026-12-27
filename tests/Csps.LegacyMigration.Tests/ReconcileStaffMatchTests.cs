using Csps.Application.Security;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reconciliation;
using CheckPeople = Csps.LegacyMigration.Reconciliation.LegacyPersonLookup;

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

    [Fact]
    public void TheReconcilersNoteNamesAgreeWithTheSharedPeopleCodeForEveryKindOfText()
    {
        var users = new[]
        {
            new FullAspNetUsersRow { Id = "U1", UserName = "u1", Email = "a@example.invalid", FirstName = "Ada", LastName = "Alpha" },
            new FullAspNetUsersRow { Id = "U2", UserName = "b@example.invalid", FirstName = "Bea", LastName = "Beta" },
            new FullAspNetUsersRow { Id = "U3", UserName = "u3", FirstName = "Cleo", LastName = "Gamma" },
            new FullAspNetUsersRow { Id = "U4", UserName = "u4", FirstName = "Dana", LastName = "Delta" },
            new FullAspNetUsersRow { Id = "U5", UserName = "u5", Email = "e@example.invalid", FirstName = "Eve", LastName = "Epsilon" },
            new FullAspNetUsersRow { Id = "U6", UserName = "u6", Email = "f@example.invalid", FirstName = "Fay", LastName = "Zeta" },
            new FullAspNetUsersRow { Id = "U7", UserName = "u7", Email = "g@example.invalid", FirstName = "Gus", LastName = "Eta" },
            new FullAspNetUsersRow { Id = "U8", UserName = "u8", FirstName = "Twin", LastName = "Name" },
            new FullAspNetUsersRow { Id = "U9", UserName = "u9", FirstName = "Twin", LastName = "Name" },
            new FullAspNetUsersRow { Id = "U10", UserName = "u10", Email = "h@example.invalid", FirstName = "Hal", LastName = "Theta" },
        };
        var staff = new[]
        {
            new StaffAccount(AccountA, "a@example.invalid", " Ada", "Alpha ", true, false),
            new StaffAccount(AccountB, "b@example.invalid", "Bea", "Beta", true, false),
            new StaffAccount(AccountC, null, "Cleo", "Gamma", true, false),
            new StaffAccount(Guid.NewGuid(), null, "Dana", "Delta", true, false),
            new StaffAccount(Guid.NewGuid(), null, "Dana", "Delta", true, false),
            new StaffAccount(Guid.NewGuid(), "f@example.invalid", "Fay", "Zeta", false, false),
            new StaffAccount(Guid.NewGuid(), "g@example.invalid", "Gus", "Eta", true, true),
            new StaffAccount(Guid.NewGuid(), "h@example.invalid", string.Empty, string.Empty, true, false),
        };
        var texts = new[]
        {
            "U1", "u1", "  U1 ", "Ada Alpha", "ada   alpha", "a@example.invalid", "b@example.invalid", "Bea Beta", "Cleo Gamma", "Dana Delta",
            "e@example.invalid", "Eve Epsilon", "Fay Zeta", "f@example.invalid", "Gus Eta", "g@example.invalid", "Twin Name", "twin name", "u10", "h@example.invalid",
            string.Empty, "   ", "nobody", "Nobody Known", "5",
        };

        var own = new NoteNames(users, staff);
        var live = staff.Select(static account => new LiveStaff(account.Id, account.Email, account.FirstName, account.LastName, "Admin", account.IsActive, account.IsDeleted)).ToList();
        var people = LegacyPeople.Build(users, [], [], live);
        var sharedNames = StaffDisplayNames.Build(live);

        foreach (var text in texts)
        {
            var found = people.Resolve(text).UserId;
            var expected = found != LegacyHolder.Id && sharedNames.TryGetValue(found, out var name) && !string.IsNullOrWhiteSpace(name) ? name : "Legacy import";

            own.For(text).ShouldBe(expected, $"text: '{text}'");
        }
    }

    [Fact]
    public void TheImportAndTheCheckGiveTheSameAccountForEveryKindOfPersonText()
    {
        var inactive = new Guid("aaaaaaaa-0000-0000-0000-000000000004");
        var twin = new Guid("aaaaaaaa-0000-0000-0000-000000000005");
        var shared = new Guid("aaaaaaaa-0000-0000-0000-000000000006");
        var users = new[]
        {
            User("U01", "ada.user", "a@example.invalid", "Ada", "Alpha"),
            User("U02", "b@example.invalid", null, "Bea", "Beta"),
            User("U03", "cleo.user", null, "Cleo", "Gamma"),
            User("U04", "dana.user", null, "Dana", "Delta"),
            User("U05", "eve.user", "e@example.invalid", "Eve", "Epsilon"),
            User("U06", "eva.user", "E@example.invalid", "Eva", "Epsilon"),
            User("U07", "gus.user", "g@example.invalid", "Gus", "Eta"),
            User("U08", "ina.user", "i@example.invalid", "Ina", "Iota"),
            User("U09", "nil.user", null, "Nil", "Known"),
            User("U10", "twin.one", "t@example.invalid", "Twin", "Name"),
            User("U11", "twin.two", null, "Twin", "Name"),
            User("U12", "Zoe Shared", "s@example.invalid", "Sam", "Sigma"),
            User("U13", "zoe.user", null, "Zoe", "Shared"),
            User("U14", "dup.user", null, "One", "Dup"),
            User("U15", "DUP.user", null, "Two", "Dup"),
        };
        var staff = new[]
        {
            new StaffAccount(AccountA, "a@example.invalid", "A", "A", true, false),
            new StaffAccount(AccountB, "b@example.invalid", "B", "B", true, false),
            new StaffAccount(AccountC, null, "Cleo", "Gamma", true, false),
            new StaffAccount(Guid.NewGuid(), null, "Dana", "Delta", true, false),
            new StaffAccount(Guid.NewGuid(), null, "Dana", "Delta", true, false),
            new StaffAccount(Guid.NewGuid(), "e@example.invalid", "E", "E", true, false),
            new StaffAccount(Guid.NewGuid(), "g@example.invalid", "G", "G", true, true),
            new StaffAccount(inactive, "i@example.invalid", "I", "I", false, false),
            new StaffAccount(twin, "t@example.invalid", "T", "T", true, false),
            new StaffAccount(shared, "s@example.invalid", "S", "S", true, false),
        };
        var holder = LegacyHolder.Id;
        (string? Text, Guid Expected)[] texts =
        [
            (null, holder), (string.Empty, holder), ("   ", holder), ("nobody", holder), ("5", holder), ("a@example.invalid", holder),
            ("ada.user", AccountA), ("  ADA.USER ", AccountA), ("Ada Alpha", AccountA), ("ada   alpha", AccountA),
            ("b@example.invalid", AccountB), ("Bea Beta", AccountB),
            ("cleo.user", AccountC), ("Cleo Gamma", AccountC),
            ("dana.user", holder), ("Dana Delta", holder),
            ("eve.user", holder), ("eva.user", holder),
            ("gus.user", holder), ("Gus Eta", holder),
            ("ina.user", inactive), ("Ina Iota", inactive),
            ("nil.user", holder),
            ("twin.one", twin), ("twin.two", holder), ("Twin Name", holder),
            ("Zoe Shared", shared),
            ("dup.user", holder),
        ];

        var people = LegacyPeople.Build(users, [], [], [.. staff.Select(static account => new LiveStaff(account.Id, account.Email, account.FirstName, account.LastName, "Admin", account.IsActive, account.IsDeleted))]);
        var check = new CheckPeople(users, staff);

        foreach (var (text, expected) in texts)
        {
            people.Resolve(text).UserId.ShouldBe(expected, $"the import, text: '{text}'");
            check.IdFor(text).ShouldBe(expected, $"the check, text: '{text}'");
        }

        texts.Select(row => people.Resolve(row.Text).ReasonKey).Distinct().ShouldBe(LegacyPeople.ReasonKeys, ignoreOrder: true);
    }

    [Fact]
    public void TheFivePeopleTheOwnerConfirmedGetTheSameAccountsFromTheImportAndTheCheck()
    {
        var fourth = new Guid("aaaaaaaa-0000-0000-0000-000000000004");
        var users = Enumerable.Range(1, 5).Select(static number => User($"U{number}", $"person-{number}@example.invalid", number == 3 ? string.Empty : $"Person-{number}@example.invalid", $"Old{number}", "Person")).ToList();
        FullAspNetRolesRow[] roles = [new() { Id = "R1", Name = "Admin" }, new() { Id = "R2", Name = "Company" }];
        var userRoles = users.ConvertAll(static user => new FullAspNetUserRolesRow { UserId = user.Id, RoleId = user.Id == "U3" ? "R2" : "R1" });
        LiveStaff[] live =
        [
            new(fourth, "person-5@example.invalid", "New5", "Person", Roles.Manager, true, false),
            new(AccountC, "person-4@example.invalid", "New4", "Person", Roles.Admin, true, false),
            new(AccountB, "person-2@example.invalid", "New2", "Person", Roles.Admin, true, false),
            new(AccountA, "person-1@example.invalid", "New1", "Person", Roles.Admin, true, false),
        ];

        var people = LegacyPeople.Build(users, roles, userRoles, live);
        var own = UserMatcher.Match(users, [.. live.Select(static account => new StaffAccount(account.Id, account.Email, account.FirstName, account.LastName, account.IsActive, account.IsDeleted))]);

        ConfirmedPeople.OwnerConfirmed.Differences(people).ShouldBeEmpty();
        Guid?[] expected = [AccountA, AccountB, null, AccountC, fourth];
        people.Pairs.Select(static pair => pair.MatchedStaffId).ShouldBe(expected);
        own.Select(static match => match.StaffId).ShouldBe(expected);
    }

    [Theory]
    [InlineData("ana.one", 1)]
    [InlineData(" ANA.ONE ", 1)]
    [InlineData("ana.two", 2)]
    [InlineData("Ana Reyes", 0)]
    [InlineData("ANA   REYES", 0)]
    [InlineData("ana\treyes", 0)]
    [InlineData("ANA\u00a0REYES", 0)]
    [InlineData("AnaReyes", 0)]
    public void TwoPeopleWhoseNamesDifferOnlyInLetterCaseOrSpacesResolveTheSameOnBothSides(string text, int person)
    {
        FullAspNetUsersRow[] users =
        [
            User("U1", "ana.one", "ana-1@example.invalid", "Ana", "Reyes"),
            User("U2", "ana.two", "ana-2@example.invalid", " ANA ", " reyes"),
        ];
        StaffAccount[] staff = [Account(AccountA, "ana-1@example.invalid", "Ana", "Reyes"), Account(AccountB, "ana-2@example.invalid", "ANA", "reyes ")];
        var expected = person switch { 1 => AccountA, 2 => AccountB, _ => LegacyHolder.Id };

        LegacyPeople.Build(users, [], [], Live(staff)).Resolve(text).UserId.ShouldBe(expected);
        new CheckPeople(users, staff).IdFor(text).ShouldBe(expected);
    }

    // With no email the account is found by its name, so two accounts with one name stay unmatched and the inner spaces of a name count.
    [Theory]
    [InlineData("Mary Ann", "MARY ANN", true)]
    [InlineData("Mary Ann", " mary ann ", true)]
    [InlineData("Mary Ann", "Mary  Ann", false)]
    [InlineData("Mary Ann", "MaryAnn", false)]
    public void TwoAccountsWhoseNamesDifferOnlyInLetterCaseOrSpacesPairTheSameOnBothSides(string first, string second, bool same)
    {
        FullAspNetUsersRow[] users = [User("U1", "mary.user", null, "Mary Ann", "Cruz")];
        StaffAccount[] staff = [Account(AccountA, null, first, "Cruz"), Account(AccountB, null, second, "cruz")];
        Guid? expected = same ? null : AccountA;

        var pair = LegacyPeople.Build(users, [], [], Live(staff)).Pairs.ShouldHaveSingleItem();
        var match = UserMatcher.Match(users, staff).ShouldHaveSingleItem();

        (pair.MatchedStaffId, pair.Ambiguous).ShouldBe((expected, same));
        (match.StaffId, match.Ambiguous).ShouldBe((expected, same));
    }

    private static List<LiveStaff> Live(IEnumerable<StaffAccount> staff) =>
        [.. staff.Select(static account => new LiveStaff(account.Id, account.Email, account.FirstName, account.LastName, "Admin", account.IsActive, account.IsDeleted))];

    private static FullAspNetUsersRow User(string id, string userName, string? email, string first, string last) =>
        new() { Id = id, UserName = userName, Email = email, FirstName = first, LastName = last };

    private static StaffAccount Account(Guid id, string? email, string first, string last, bool deleted = false) => new(id, email, first, last, true, deleted);
}
