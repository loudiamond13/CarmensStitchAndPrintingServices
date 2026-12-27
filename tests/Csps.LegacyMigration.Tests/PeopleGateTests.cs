using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Importing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-46: the import refuses a run whose people pairs or counts differ from the pairs the owner confirmed (17 D-35). The pairs are pinned by
/// shape only: pseudonym, whether matched, how, the role check, ambiguity and the CSPS role. No real id, name or email is in a tracked file. Made-up people only.
/// </summary>
public sealed class PeopleGateTests
{
    private static readonly Guid StaffGuid = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OtherStaffGuid = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [Fact]
    public void TheOwnerConfirmedPairsAreFourAccountsByEmailAndOnePersonWithNone()
    {
        var confirmed = ConfirmedPeople.OwnerConfirmed;

        confirmed.Pairs.ShouldBe(
        [
            MatchedByEmail(1, Roles.Admin),
            MatchedByEmail(2, Roles.Admin),
            Unmatched(3),
            MatchedByEmail(4, Roles.Admin),
            MatchedByEmail(5, Roles.Manager),
        ]);
        confirmed.Counts.ShouldBe(new PeopleCounts(4, 0, 0, 1, 0, 0, 0));
    }

    [Fact]
    public void TheConfirmedCountsAgreeWithTheApprovedMappingDocument()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot(), ".planning", "LEGACY-MAPPING.md"));

        text.ShouldContain("4 matched by email, 0 by user name, 0 by display name, 1 unmatched, 0 ambiguous, 0 role-rule flags and 0 overrides.");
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

    [Fact]
    public async Task AnImportGoesAheadWithTheFourAccountsTheOwnerNamedAndChangesNoAccount()
    {
        var harness = await CreateFivePeopleHarnessAsync();
        await using (harness)
        {
            await AddTheFourAccountsAsync(harness);
            var before = await AccountsAsync(harness);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            (await AccountsAsync(harness)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task AnAccountThatIsNotActiveIsStillTheConfirmedPersonAndStaysInactive()
    {
        var harness = await CreateFivePeopleHarnessAsync();
        await using (harness)
        {
            await AddTheFourAccountsAsync(harness, activeAdmins: false);
            var before = await AccountsAsync(harness);

            foreach (var run in new[] { await harness.DryRunAsync(), await harness.ImportAsync() })
            {
                run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            }

            (await AccountsAsync(harness)).ShouldBe(before);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public async Task StaffOneTwoAndFourMustBeAdmins(int number)
    {
        var harness = await CreateFivePeopleHarnessAsync();
        await using (harness)
        {
            foreach (var other in new[] { 1, 2, 4, 5 })
            {
                await AddStaffAsync(harness, FivePeopleEmail(other), other == number || other == 5 ? Roles.Manager : Roles.Admin);
            }

            await AssertRefusedAsync(harness, $"Legacy staff {number} has the role Manager, not the confirmed role Admin.");
        }
    }

    [Theory]
    [InlineData("an Admin account is missing", "Legacy staff 2 is paired differently from the confirmed pair.")]
    [InlineData("an Admin account has another email", "Legacy staff 4 is paired differently from the confirmed pair.")]
    [InlineData("the Manager is an Admin", "Legacy staff 5 has the role Admin, not the confirmed role Manager.")]
    [InlineData("the person with no account has one", "Legacy staff 3 is paired differently from the confirmed pair.")]
    public async Task OneAccountThatDiffersStopsTheRunBeforeAnythingIsWritten(string difference, string line)
    {
        var harness = await CreateFivePeopleHarnessAsync();
        await using (harness)
        {
            await AddStaffAsync(harness, FivePeopleEmail(1), Roles.Admin);
            if (difference != "an Admin account is missing")
            {
                await AddStaffAsync(harness, FivePeopleEmail(2), Roles.Admin);
            }

            await AddStaffAsync(harness, difference == "an Admin account has another email" ? "typed-wrong@example.invalid" : FivePeopleEmail(4), Roles.Admin);
            await AddStaffAsync(harness, FivePeopleEmail(5), difference == "the Manager is an Admin" ? Roles.Admin : Roles.Manager);
            if (difference == "the person with no account has one")
            {
                await AddStaffAsync(harness, FivePeopleEmail(3), Roles.Manager);
            }

            await AssertRefusedAsync(harness, line);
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

    private static string FivePeopleEmail(int number) => $"sentinel-{number}@example.invalid";

    // The owner's own pairs over five made-up old users: 1, 2, 4 and 5 were Admins and 3 was Company. No account is there yet.
    private static async Task<ToolHarness> CreateFivePeopleHarnessAsync()
    {
        var token = TestContext.Current.CancellationToken;
        var harness = await ToolHarness.CreateAsync(ConfirmedPeople.OwnerConfirmed);
        await SetOldRoleAsync(harness, FakeLegacyRestore.EmployeeUserId, FakeLegacyRestore.CompanyRoleId);
        await SetOldRoleAsync(harness, FakeLegacyRestore.CompanyUserId, FakeLegacyRestore.AdminRoleId);
        foreach (var number in new[] { 4, 5 })
        {
            var email = FivePeopleEmail(number);
            await harness.Restore.ExecuteTestSqlAsync(
                "INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], [FirstName], [LastName]) "
                + $"SELECT 'SENTINEL-USER-{number}', '{email}', UPPER('{email}'), '{email}', UPPER('{email}'), 1, [PasswordHash], [SecurityStamp], [ConcurrencyStamp], 0, 0, 0, 0, 'SENTINEL-{number}', 'SENTINEL-MORE' FROM [AspNetUsers] WHERE [Id] = '{FakeLegacyRestore.AdminUserId}'",
                token);
            await harness.Restore.ExecuteTestSqlAsync($"INSERT INTO [AspNetUserRoles] ([UserId], [RoleId]) VALUES ('SENTINEL-USER-{number}', '{FakeLegacyRestore.AdminRoleId}')", token);
        }

        return harness;
    }

    private static Task SetOldRoleAsync(ToolHarness harness, string userId, string roleId) =>
        harness.Restore.ExecuteTestSqlAsync($"UPDATE [AspNetUserRoles] SET [RoleId] = '{roleId}' WHERE [UserId] = '{userId}'", TestContext.Current.CancellationToken);

    private static async Task AddTheFourAccountsAsync(ToolHarness harness, bool activeAdmins = true)
    {
        foreach (var number in new[] { 1, 2, 4 })
        {
            await AddStaffAsync(harness, FivePeopleEmail(number), Roles.Admin, activeAdmins);
        }

        await AddStaffAsync(harness, FivePeopleEmail(5), Roles.Manager);
    }

    // The dry run and the import both stop, name only this one difference and leave the records and the accounts as they were.
    private static async Task AssertRefusedAsync(ToolHarness harness, string line)
    {
        var records = await RowCountsAsync(harness);
        var accounts = await AccountsAsync(harness);

        foreach (var run in new[] { await harness.DryRunAsync(), await harness.ImportAsync() })
        {
            run.ExitCode.ShouldBe(Program.Refused);
            run.Output.ShouldBeEmpty();
            run.Error.ShouldStartWith("The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written." + Environment.NewLine);
            run.Error.Split(Environment.NewLine).Where(static text => text.StartsWith("Legacy staff", StringComparison.Ordinal)).ShouldBe([line]);
            run.Error.ShouldNotContain("SENTINEL", Case.Insensitive);
            run.Error.ShouldNotContain("example.invalid");
        }

        (await RowCountsAsync(harness)).ShouldBe(records);
        (await AccountsAsync(harness)).ShouldBe(accounts);
    }

    private static async Task<List<string>> AccountsAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var rows = await (
                from user in context.Users.AsNoTracking().IgnoreQueryFilters()
                join link in context.UserRoles on user.Id equals link.UserId into links
                from link in links.DefaultIfEmpty()
                select new { user.Id, user.Email, user.IsActive, user.PasswordHash, RoleId = (Guid?)link.RoleId }).ToListAsync(TestContext.Current.CancellationToken);
            return [.. rows.Select(static row => row.ToString()!).Order(StringComparer.Ordinal)];
        }
    }

    private static ConfirmedPeople ConfirmedPeopleWithFirstMatched() =>
        new([MatchedByEmail(1, Roles.Admin), Unmatched(2), Unmatched(3)], new PeopleCounts(1, 0, 0, 2, 0, 0, 0));

    private static async Task<int[]> RowCountsAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            return
            [
                await context.Orders.IgnoreQueryFilters().CountAsync(token),
                await context.CompanyExpenses.IgnoreQueryFilters().CountAsync(token),
                await context.MoneyTransfers.IgnoreQueryFilters().CountAsync(token),
                await context.ProductTypes.CountAsync(token),
                await context.Users.IgnoreQueryFilters().CountAsync(token),
                await context.AuditLog.CountAsync(token),
            ];
        }
    }

    private static async Task AddStaffAsync(ToolHarness harness, string email, string roleName, bool isActive = true)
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
                IsActive = isActive,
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

    // Five old users in the shape the owner confirmed: the third was Company and has no account, and the fifth has the role named by the argument.
    private static LegacyPeople BuildFive(string roleOfFifth) =>
        LegacyPeople.Build(
            Enumerable.Range(1, 5).Select(static number => User($"U{number}", $"user-{number}", $"user-{number}@example.invalid", $"First{number}", "Example")).ToList(),
            [new FullAspNetRolesRow { Id = "R", Name = "Admin" }, new FullAspNetRolesRow { Id = "C", Name = "Company" }],
            Enumerable.Range(1, 5).Select(static number => new FullAspNetUserRolesRow { UserId = $"U{number}", RoleId = number == 3 ? "C" : "R" }).ToList(),
            [
                Staff(Guid.NewGuid(), "user-1@example.invalid", Roles.Admin),
                Staff(Guid.NewGuid(), "user-2@example.invalid", Roles.Admin),
                Staff(Guid.NewGuid(), "user-4@example.invalid", Roles.Admin),
                Staff(StaffGuid, "user-5@example.invalid", roleOfFifth),
            ]);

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
