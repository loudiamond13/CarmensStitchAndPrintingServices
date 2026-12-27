using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Importing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-46: the import refuses a run whose people pairs or counts differ from the pairs the owner confirmed (15 D-30). The pairs are pinned by
/// shape only: pseudonym, whether matched, how, the role check, ambiguity and the CSPS role (17 D-35). No real id, name or email is in a tracked file. Made-up people only.
/// </summary>
public sealed class PeopleGateTests
{
    private static readonly Guid StaffGuid = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OtherStaffGuid = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [Fact]
    public void TheOwnerConfirmedPairsAreTheFiveOfD30()
    {
        var confirmed = ConfirmedPeople.OwnerConfirmed;

        confirmed.Pairs.Select(static pair => pair.Pseudonym).ShouldBe(["Legacy staff 1", "Legacy staff 2", "Legacy staff 3", "Legacy staff 4", "Legacy staff 5"]);
        confirmed.Pairs.Take(4).ShouldAllBe(static pair => !pair.Matched && pair.MatchedBy == PeopleMatchedBy.None && pair.RoleCheck == PeopleRoleCheck.NotApplicable && !pair.Ambiguous);
        confirmed.Pairs[4].ShouldBe(new ConfirmedPair("Legacy staff 5", true, PeopleMatchedBy.Email, PeopleRoleCheck.Passes, false, Roles.Manager));
        confirmed.Counts.ShouldBe(new PeopleCounts(1, 0, 0, 4, 0, 0, 0));
    }

    [Fact]
    public void TheConfirmedCountsAgreeWithTheApprovedMappingDocument()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot(), ".planning", "LEGACY-MAPPING.md"));

        text.ShouldContain("1 matched by email, 0 by user name, 0 by display name, 4 unmatched, 0 ambiguous, 0 role-rule flags and 0 overrides.");
    }

    [Fact]
    public void TheCountsPhraseHoldsEveryCountSoSetsThatDifferOnlyInOverridesReadDifferently()
    {
        var none = ConfirmedPeople.Describe(new PeopleCounts(1, 0, 0, 4, 0, 0, 0));
        var one = ConfirmedPeople.Describe(new PeopleCounts(1, 0, 0, 4, 0, 0, 1));

        none.ShouldNotBe(one);
        none.ShouldEndWith("overrides 0");
        one.ShouldEndWith("overrides 1");
    }

    [Fact]
    public void PairsThatMatchTheConfirmedSetHaveNoDifferences() =>
        Confirmed(Unmatched(1), Unmatched(2), MatchedByEmail(3), counts: new PeopleCounts(1, 0, 0, 2, 0, 0, 0))
            .Differences(Build(Staff(StaffGuid, "c@example.invalid", Roles.Manager)))
            .ShouldBeEmpty();

    [Fact]
    public void AUserWhoWasUnmatchedAndNowMatchesByUserNameIsADifference()
    {
        var people = Build(Staff(StaffGuid, "c@example.invalid", Roles.Manager), Staff(OtherStaffGuid, "a-user", Roles.Admin));

        var differences = Confirmed(Unmatched(1), Unmatched(2), MatchedByEmail(3), counts: new PeopleCounts(1, 0, 0, 2, 0, 0, 0)).Differences(people);

        differences.ShouldNotBeEmpty();
        differences.ShouldContain(static line => line.Contains("Legacy staff 1", StringComparison.Ordinal));
        differences.ShouldContain(static line => line.Contains("Counts found", StringComparison.Ordinal));
    }

    [Fact]
    public void AMatchThatBreaksTheRoleRuleIsADifferenceAndShowsInTheCounts()
    {
        var people = Build(Staff(StaffGuid, "c@example.invalid", Roles.Admin), legacyRoleOfThird: "Company");

        var differences = Confirmed(Unmatched(1), Unmatched(2), MatchedByEmail(3), counts: new PeopleCounts(1, 0, 0, 2, 0, 0, 0)).Differences(people);

        differences.ShouldContain(static line => line.Contains("Legacy staff 3", StringComparison.Ordinal));
        differences.ShouldContain(static line => line.Contains("role flags 1", StringComparison.Ordinal));
    }

    [Fact]
    public void ADisplayNameOnlyMatchIsADifference()
    {
        var staff = new LiveStaff(OtherStaffGuid, "x@example.invalid", "Bea", "Example", Roles.Admin, true, false);

        var differences = Confirmed(Unmatched(1), Unmatched(2), MatchedByEmail(3), counts: new PeopleCounts(1, 0, 0, 2, 0, 0, 0)).Differences(Build(staff));

        differences.ShouldNotBeEmpty();
    }

    [Fact]
    public void AnExtraLegacyUserIsADifference()
    {
        var people = LegacyPeople.Build(
            [User("U1", "a-user", "a@example.invalid", "Ada", "Example"), User("U2", "b-user", "b@example.invalid", "Bea", "Example"), User("U3", "c-user", "c@example.invalid", "Cy", "Example"), User("U4", "d-user", "d@example.invalid", "Di", "Example")],
            [new FullAspNetRolesRow { Id = "R", Name = "Admin" }],
            [new FullAspNetUserRolesRow { UserId = "U3", RoleId = "R" }],
            [Staff(StaffGuid, "c@example.invalid", Roles.Manager)]);

        var differences = Confirmed(Unmatched(1), Unmatched(2), MatchedByEmail(3), counts: new PeopleCounts(1, 0, 0, 2, 0, 0, 0)).Differences(people);

        differences.ShouldContain(static line => line.Contains("4 legacy users", StringComparison.Ordinal));
    }

    [Fact]
    public void TheDifferencesHoldNoEmailNameOrId()
    {
        var people = Build(Staff(StaffGuid, "c@example.invalid", Roles.Manager), Staff(OtherStaffGuid, "a-user", Roles.Admin));

        var differences = Confirmed(Unmatched(1), Unmatched(2), MatchedByEmail(3), counts: new PeopleCounts(1, 0, 0, 2, 0, 0, 0)).Differences(people);

        foreach (var line in differences)
        {
            line.ShouldNotContain("example.invalid");
            line.ShouldNotContain("a-user");
            line.ShouldNotContain(StaffGuid.ToString());
            line.ShouldNotContain(OtherStaffGuid.ToString());
            line.ShouldNotContain("U1");
        }
    }

    [Fact]
    public async Task AnImportRefusesAChangedPairAndWritesNothing()
    {
        var harness = await ToolHarness.CreateAsync(ConfirmedPeopleWithFirstMatched());
        await using (harness)
        {
            var before = await RowCountsAsync(harness);

            var import = await harness.ImportAsync();
            var dry = await harness.DryRunAsync();

            foreach (var run in new[] { import, dry })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Output.ShouldBeEmpty();
                run.Error.ShouldContain("not the ones the owner confirmed");
                run.Error.ShouldContain("Legacy staff 1");
                run.Error.ShouldNotContain("SENTINEL");
                run.Error.ShouldNotContain("example.invalid");
            }

            (await RowCountsAsync(harness)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task AnImportRefusesWhenAStaffAccountNowMatchesALegacyUser()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await AddStaffAsync(harness, FakeLegacyEmail, Roles.Admin);
            var before = await RowCountsAsync(harness);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.ShouldContain("not the ones the owner confirmed");
            run.Error.ShouldNotContain(FakeLegacyEmail);
            (await RowCountsAsync(harness)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task AnImportGoesAheadWhenThePairsAreTheConfirmedOnes()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        }
    }

    [Fact]
    public async Task AnOldAdminMatchedToAManagerAccountIsRefused()
    {
        var harness = await ToolHarness.CreateAsync(ConfirmedPeopleWithFirstMatched());
        await using (harness)
        {
            await AddStaffAsync(harness, FakeLegacyEmail, Roles.Manager);
            var before = await RowCountsAsync(harness);

            var dry = await harness.DryRunAsync();
            var import = await harness.ImportAsync();

            foreach (var run in new[] { dry, import })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Output.ShouldBeEmpty();
                run.Error.ShouldContain("not the ones the owner confirmed");
                run.Error.ShouldContain("Legacy staff 1 has the role Manager, not the confirmed role Admin.");
                run.Error.ShouldNotContain("paired differently");
                run.Error.ShouldNotContain("SENTINEL", Case.Insensitive);
                run.Error.ShouldNotContain("example.invalid");
            }

            (await RowCountsAsync(harness)).ShouldBe(before);
        }
    }

    [Theory]
    [InlineData(Roles.Manager, false)]
    [InlineData(Roles.Admin, true)]
    public void LegacyStaffFiveIsConfirmedAsManagerAndAnAdminAccountIsADifference(string role, bool differs)
    {
        var differences = ConfirmedPeople.OwnerConfirmed.Differences(BuildFive(role));

        differences.Contains("Legacy staff 5 has the role Admin, not the confirmed role Manager.").ShouldBe(differs);
        (differences.Count > 0).ShouldBe(differs);
        foreach (var secret in new[] { "example.invalid", "Zed", "Example", "U5", StaffGuid.ToString() })
        {
            string.Join('\n', differences).ShouldNotContain(secret);
        }
    }

    private const string FakeLegacyEmail = "sentinel-1@example.invalid";

    private static ConfirmedPeople ConfirmedPeopleWithFirstMatched() =>
        new([MatchedByEmail(1, Roles.Admin), Unmatched(2), Unmatched(3)], new PeopleCounts(1, 0, 0, 2, 0, 0, 0));

    private static async Task<int> RowCountsAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            return await context.Orders.AsNoTracking().CountAsync(token)
                + await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(token)
                + (1000 * await context.ProductTypes.AsNoTracking().CountAsync(token));
        }
    }

    private static async Task AddStaffAsync(ToolHarness harness, string email, string roleName)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var roleId = await context.Roles.Where(role => role.Name == roleName).Select(static role => role.Id).SingleAsync(token);
            var id = Guid.NewGuid();
            context.Users.Add(new ApplicationUser
            {
                Id = id,
                FirstName = "Zed",
                LastName = "Zero",
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                EmailConfirmed = true,
                PasswordHash = "AAAA",
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId });
            await context.SaveChangesAsync(token);
        }
    }

    private static ConfirmedPeople Confirmed(ConfirmedPair first, ConfirmedPair second, ConfirmedPair third, PeopleCounts counts) => new([first, second, third], counts);

    private static ConfirmedPair Unmatched(int number) => new($"Legacy staff {number}", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null);

    private static ConfirmedPair MatchedByEmail(int number, string role = Roles.Manager) => new($"Legacy staff {number}", true, PeopleMatchedBy.Email, PeopleRoleCheck.Passes, false, role);

    private static LiveStaff Staff(Guid id, string email, string role) => new(id, email, "Zed", "Zero", role, true, false);

    private static FullAspNetUsersRow User(string id, string userName, string email, string first, string last) =>
        new() { Id = id, UserName = userName, Email = email, FirstName = first, LastName = last };

    // Three legacy users: U1 and U2 have no staff, U3 has the email c@example.invalid and the legacy role named by the argument.
    private static LegacyPeople Build(LiveStaff staff, string legacyRoleOfThird = "Admin") =>
        Build([staff], legacyRoleOfThird);

    private static LegacyPeople Build(LiveStaff first, LiveStaff second) => Build([first, second], "Admin");

    private static LegacyPeople Build(IReadOnlyList<LiveStaff> staff, string legacyRoleOfThird) =>
        LegacyPeople.Build(
            [User("U1", "a-user", "a@example.invalid", "Ada", "Example"), User("U2", "b-user", "b@example.invalid", "Bea", "Example"), User("U3", "c-user", "c@example.invalid", "Cy", "Example")],
            [new FullAspNetRolesRow { Id = "R", Name = legacyRoleOfThird }],
            [new FullAspNetUserRolesRow { UserId = "U3", RoleId = "R" }],
            staff);

    // Five old Admins, of whom only the fifth has an account, with the role named by the argument.
    private static LegacyPeople BuildFive(string staffRole) =>
        LegacyPeople.Build(
            Enumerable.Range(1, 5).Select(static number => User($"U{number}", $"user-{number}", $"user-{number}@example.invalid", $"First{number}", "Example")).ToList(),
            [new FullAspNetRolesRow { Id = "R", Name = "Admin" }],
            Enumerable.Range(1, 5).Select(static number => new FullAspNetUserRolesRow { UserId = $"U{number}", RoleId = "R" }).ToList(),
            [Staff(StaffGuid, "user-5@example.invalid", staffRole)]);

    private static string RepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (Csps.slnx) was not found.");
    }
}
