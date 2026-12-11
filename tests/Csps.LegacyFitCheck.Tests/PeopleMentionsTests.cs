using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>How person columns name people, and the user account counts, on a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class PeopleMentionsTests
{
    private const string UnknownPerson = "SENTINEL-UNKNOWN-9";

    [Fact]
    public async Task AUserNameInAPersonColumnCountsAsAUserName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var count = Column(await CountAsync(fake, token), "Payments", "PaidTo");

            count.UserName.ShouldBe(3);
            count.DisplayName.ShouldBe(0);
            count.Blank.ShouldBe(0);
            count.Other.ShouldBe(0);
        }
    }

    [Fact]
    public async Task ADisplayNameInAPersonColumnCountsAsADisplayName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var count = Column(await CountAsync(fake, token), "Discounts", "DiscountedBy");

            count.DisplayName.ShouldBe(2);
            count.UserName.ShouldBe(0);
        }
    }

    [Fact]
    public async Task ABlankOrMissingValueCountsAsBlankAndAStrangerAsOther()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 300, OrderId = FakeLegacyRestore.OpenOrderId, PaymentDate = FakeLegacyRestore.TiedOrderDate, PaidTo = UnknownPerson }, token);
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 301, OrderId = FakeLegacyRestore.OpenOrderId, PaymentDate = FakeLegacyRestore.TiedOrderDate, PaidTo = "   " }, token);

            var result = await CountAsync(fake, token);
            var paidTo = Column(result, "Payments", "PaidTo");
            var paidBy = Column(result, "Payments", "PaidBy");

            paidTo.UserName.ShouldBe(3);
            paidTo.Blank.ShouldBe(1);
            paidTo.Other.ShouldBe(1);
            paidBy.DisplayName.ShouldBe(2);
            paidBy.Blank.ShouldBe(3);
        }
    }

    [Fact]
    public async Task MatchingTrimsAndIgnoresCaseAndAFirstNameAloneIsADisplayName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullDiscountsRow { OrderDiscountId = 300, OrderId = FakeLegacyRestore.OpenOrderId, DiscountedBy = "SENTINEL-CAL" }, token);
            await fake.AddRowAsync(new FullDiscountsRow { OrderDiscountId = 301, OrderId = FakeLegacyRestore.OpenOrderId, DiscountedBy = "  sentinel-ada sentinel-one  " }, token);
            await fake.AddRowAsync(new FullDiscountsRow { OrderDiscountId = 302, OrderId = FakeLegacyRestore.OpenOrderId, DiscountedBy = FakeLegacyRestore.EmployeeUserName.ToUpperInvariant() }, token);

            var count = Column(await CountAsync(fake, token), "Discounts", "DiscountedBy");

            count.DisplayName.ShouldBe(4);
            count.UserName.ShouldBe(1);
            count.Other.ShouldBe(0);
        }
    }

    [Fact]
    public async Task EveryPersonColumnIsCountedAndTheNamesReadAreReturnedForThePrivacyCheck()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var result = await CountAsync(fake, token);

            result.Columns.Count.ShouldBe(18);
            result.Columns.ShouldAllBe(static count => count.UserName + count.DisplayName + count.Blank + count.Other > 0);
            result.ReadValues.ShouldContain(FakeLegacyRestore.AdminUserName);
            result.ReadValues.ShouldContain(FakeLegacyRestore.AdminDisplayName);
            result.ReadValues.ShouldContain("SENTINEL-ADA");
            result.ReadValues.ShouldNotContain("Admin");
            result.ReadValues.ShouldNotContain(static value => value.StartsWith("SENTINEL-HASH", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task TheUserAccountsAreCountedByRoleAndBySettings()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var accounts = (await CountAsync(fake, token)).Accounts;

            accounts.Users.ShouldBe(3);
            accounts.PerRole.Select(static role => (role.Role, role.Users)).ShouldBe([("Admin", 1), ("Company", 1), ("Employee", 1)]);
            accounts.NoRole.ShouldBe(0);
            accounts.MoreThanOneRole.ShouldBe(0);
            accounts.EmailConfirmed.ShouldBe(2);
            accounts.LockoutSet.ShouldBe(0);
            accounts.LockoutEnabled.ShouldBe(1);
            accounts.TwoFactor.ShouldBe(0);
            accounts.PasswordPresent.ShouldBe(3);
        }
    }

    [Fact]
    public async Task AUserWithNoRoleAndAUserWithTwoRolesAreCounted()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(
                new FullAspNetUsersRow { Id = "SENTINEL-USER-4", UserName = "sentinel-4@example.invalid", TwoFactorEnabled = true, LockoutEnd = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero), FirstName = "SENTINEL-DEE", LastName = "SENTINEL-FOUR" },
                token);
            await fake.AddRowAsync(new FullAspNetUserRolesRow { UserId = FakeLegacyRestore.AdminUserId, RoleId = FakeLegacyRestore.CompanyRoleId }, token);

            var accounts = (await CountAsync(fake, token)).Accounts;

            accounts.Users.ShouldBe(4);
            accounts.NoRole.ShouldBe(1);
            accounts.MoreThanOneRole.ShouldBe(1);
            accounts.PerRole.Select(static role => (role.Role, role.Users)).ShouldBe([("Admin", 1), ("Company", 2), ("Employee", 1)]);
            accounts.TwoFactor.ShouldBe(1);
            accounts.LockoutSet.ShouldBe(1);
            accounts.PasswordPresent.ShouldBe(3);
        }
    }

    [Fact]
    public async Task ARestoreWithNoUsersGivesZeroCounts()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("DELETE FROM [AspNetUserRoles]; DELETE FROM [AspNetUsers];", token);

            var accounts = (await CountAsync(fake, token)).Accounts;

            accounts.Users.ShouldBe(0);
            accounts.NoRole.ShouldBe(0);
            accounts.PasswordPresent.ShouldBe(0);
            accounts.PerRole.Select(static role => role.Users).ShouldBe([0, 0, 0]);
            Column(await CountAsync(fake, token), "Payments", "PaidTo").UserName.ShouldBe(0);
            Column(await CountAsync(fake, token), "Payments", "PaidTo").Other.ShouldBe(3);
        }
    }

    private static async Task<PeopleMentionsResult> CountAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await PeopleMentions.CountAsync(context, token);
        }
    }

    private static PersonColumnCount Column(PeopleMentionsResult result, string table, string column) =>
        result.Columns.Single(count => count.Table == table && count.Column == column);
}
