using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Domain.Common;
using Csps.Domain.Identity;
using Csps.Domain.Money;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Planning;
using Csps.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-36: the old money transfers land between the two matched people and count in their money on hand. Made-up people only.</summary>
public sealed class TransferImportTests
{
    [Fact]
    public async Task TheTwoOldTransfersAreImportedBetweenTheMatchedPeopleAndCountInTheirMoneyOnHand()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            var first = await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
            var second = await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);

            // 17:30 UTC is already the next day in Manila, and no name means the holder.
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [MoneyTransfers] SET [TransferDate] = '2025-05-02T17:30:00', [TransferBy] = NULL WHERE [MoneyTransfersId] = 2", token);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Money transfers: 2 imported, 0 skipped.");
            run.Output.IndexOf("Money transfers:", StringComparison.Ordinal).ShouldBeGreaterThan(run.Output.IndexOf("Company expenses:", StringComparison.Ordinal));
            run.Output.ShouldNotContain("Skipped: MoneyTransfers");

            var rows = await TransfersAsync(harness);
            rows.Count.ShouldBe(2);
            AssertTransfer(rows[0], first, second, 500m, new DateOnly(2025, 5, 1), first, new DateTimeOffset(2025, 5, 1, 10, 0, 0, TimeSpan.Zero));
            AssertTransfer(rows[1], second, first, 125.5m, new DateOnly(2025, 5, 3), LegacyHolder.Id, new DateTimeOffset(2025, 5, 2, 17, 30, 0, TimeSpan.Zero));

            var provider = MigrationHost.Build(harness.Target.ConnectionString, TimeProvider.System, "test", dryRun: true);
            await using (provider.ConfigureAwait(false))
            {
                await using var scope = provider.CreateAsyncScope();
                var sums = await scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>().GetSumsAsync([first, second], token);
                var ofFirst = sums.Single(row => row.UserId == first);
                (ofFirst.TransfersIn, ofFirst.TransfersOut).ShouldBe((125.5m, 500m));
                var ofSecond = sums.Single(row => row.UserId == second);
                (ofSecond.TransfersIn, ofSecond.TransfersOut).ShouldBe((500m, 125.5m));
            }
        }
    }

    [Fact]
    public async Task AnImportAddsNoAccountAndChangesNone()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await using (harness)
        {
            await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
            await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
            var before = await AccountsAsync(harness);

            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            // The two people and the Legacy holder.
            before.Count.ShouldBe(3);
            (await AccountsAsync(harness)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task ADryRunCountsTheTransfersAndWritesNone()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await using (harness)
        {
            await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
            await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);

            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Money transfers: 2 would be imported, 0 skipped.");
            (await TransfersAsync(harness)).ShouldBeEmpty();
            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Fact]
    public async Task OneTransferWithASideThatHasNoAccountStopsTheRunBeforeAnythingIsWritten()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await using (harness)
        {
            await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
            await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
            await harness.Restore.ExecuteTestSqlAsync($"UPDATE [MoneyTransfers] SET [TransferTo] = '{FakeLegacyRestore.EmployeeUserName}' WHERE [MoneyTransfersId] = 2", TestContext.Current.CancellationToken);

            foreach (var run in new[] { await harness.DryRunAsync(), await harness.ImportAsync() })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Output.ShouldBeEmpty();
                run.Error.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).ShouldBe(
                [
                    "Rejected: MoneyTransfers 2 (transfer.not-two-people).",
                    "Rejected rows: 1. Nothing was written.",
                ]);
            }

            (await TransfersAsync(harness)).ShouldBeEmpty();
            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Theory]
    [InlineData("from")]
    [InlineData("to")]
    [InlineData("creator")]
    [InlineData("updater")]
    public async Task APersonOfATransferWhoIsNoLongerInTheTargetIsAMissingReference(string side)
    {
        await using var target = await CspsDatabase.CreateAsync();
        var provider = MigrationHost.Build(target.ConnectionString, TimeProvider.System, "test", dryRun: true);
        await using (provider.ConfigureAwait(false))
        {
            var gone = Guid.NewGuid();
            var at = new DateTimeOffset(2025, 5, 1, 10, 0, 0, TimeSpan.Zero);
            Guid Of(string name) => name == side ? gone : LegacyHolder.Id;
            var import = new MoneyTransferImport(7, Of("from"), Of("to"), 10m, new DateOnly(2025, 5, 1), new ImportedAttribution(Of("creator"), at, Of("updater"), at));
            var rejected = new MappedMoneyTransfer(8, null, [], []);

            var missing = await ReferenceChecks.FindMissingAsync(provider, [], [], [new MappedMoneyTransfer(7, import, [], []), rejected], TestContext.Current.CancellationToken);

            missing.ShouldBe([new PlanNote(LegacyReasons.Transfers, 7, PlanReasons.PersonMissing)]);
        }
    }

    private static void AssertTransfer(MoneyTransfer row, Guid from, Guid to, decimal amount, DateOnly date, Guid creator, DateTimeOffset createdAt)
    {
        row.FromUserId.ShouldBe(from);
        row.ToUserId.ShouldBe(to);
        row.Amount.ShouldBe(amount);
        row.TransferDate.ShouldBe(date);
        row.Note.ShouldBeNull();
        row.IsHandover.ShouldBeFalse();
        row.CreatedById.ShouldBe(creator);
        row.CreatedAtUtc.ShouldBe(createdAt);
        row.UpdatedById.ShouldBeNull();
        row.UpdatedAtUtc.ShouldBeNull();
        row.DeletedAtUtc.ShouldBeNull();
    }

    // Every account row with its role links, in id order.
    private static async Task<List<string>> AccountsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var links = await context.UserRoles.AsNoTracking().ToListAsync(token);
            var users = await context.Users.AsNoTracking().IgnoreQueryFilters().OrderBy(static user => user.Id).ToListAsync(token);
            return users.ConvertAll(user => string.Join('|', user.Id, user.Email, user.FirstName, user.LastName, user.IsActive, user.PasswordHash, user.SecurityStamp, string.Join(',', links.Where(link => link.UserId == user.Id).Select(static link => link.RoleId).Order())));
        }
    }

    private static async Task<List<MoneyTransfer>> TransfersAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.MoneyTransfers.AsNoTracking().IgnoreQueryFilters().OrderBy(static row => row.CreatedAtUtc).ToListAsync(TestContext.Current.CancellationToken);
        }
    }
}

/// <summary>The two people of the fake money transfers as old Admins with an account each, for every test that imports transfers.</summary>
internal static class TransferPeople
{
    /// <summary>Gets the confirmed pairs: Legacy staff 1 and 2 are matched by email, Legacy staff 3 has no account.</summary>
    public static ConfirmedPeople Confirmed { get; } = new(
        [
            new ConfirmedPair("Legacy staff 1", true, PeopleMatchedBy.Email, PeopleRoleCheck.Passes, false, Roles.Admin),
            new ConfirmedPair("Legacy staff 2", true, PeopleMatchedBy.Email, PeopleRoleCheck.Passes, false, Roles.Admin),
            new ConfirmedPair("Legacy staff 3", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
        ],
        new PeopleCounts(2, 0, 0, 1, 0, 0, 0));

    /// <summary>Builds a harness that keeps the two fake transfers. The accounts are not there yet: add them with <see cref="AddStaffAsync"/>.</summary>
    /// <returns>The harness, with both old people in the old role Admin.</returns>
    public static async Task<ToolHarness> CreateHarnessAsync()
    {
        var harness = await ToolHarness.CreateAsync(Confirmed, keepTransfers: true);
        await harness.Restore.ExecuteTestSqlAsync(
            $"UPDATE [AspNetUserRoles] SET [RoleId] = '{FakeLegacyRestore.AdminRoleId}' WHERE [UserId] = '{FakeLegacyRestore.CompanyUserId}'",
            TestContext.Current.CancellationToken);
        return harness;
    }

    /// <summary>Adds a staff account to the target.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="email">The email a fake old user is matched by.</param>
    /// <param name="roleName">The role of the account.</param>
    /// <returns>The id of the account.</returns>
    public static async Task<Guid> AddStaffAsync(ToolHarness harness, string email, string roleName)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var roleId = await context.Roles.Where(role => role.Name == roleName).Select(static role => role.Id).SingleAsync(token);
            var id = Guid.NewGuid();
            context.Users.Add(new ApplicationUser
            {
                Id = id,
                FirstName = "Zed",
                LastName = roleName,
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId });
            await context.SaveChangesAsync(token);
            return id;
        }
    }
}
