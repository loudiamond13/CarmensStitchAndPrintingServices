using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-71, D-62 and D-34: right before the first write a real run reads the restore, the people and the target again, compares the hashes of that
/// one read with the dry-run receipt, and writes the rows of that read. Changes that keep every table count are caught. Made-up data only.
/// </summary>
public sealed class FreshReadTests
{
    private const string FakeLegacyEmail = "sentinel-3@example.invalid";

    [Fact]
    public async Task ADeletedAndAnInsertedOrderThatKeepTheCountsAreRefusedAtTheFirstWrite()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var swapped = false;
            var seams = harness.Seams with
            {
                AfterPrepare = async () =>
                {
                    if (swapped)
                    {
                        return;
                    }

                    swapped = true;
                    await SwapAnOrderAsync(harness);
                },
            };

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "import");

            swapped.ShouldBeTrue();
            run.ExitCode.ShouldBe(Program.Refused, run.Error);
            run.Error.Trim().ShouldBe(RunGuard.NoFreshDryRun);
            run.Error.ShouldNotContain(RunGuard.RestoreDiffers);
            (await harness.OrderCountAsync()).ShouldBe(0);
            (await AuditCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task ARowAddedAfterTheGuardsSourceChecksIsCaughtByTheFreshReadHash()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var added = false;
            var seams = harness.Seams with
            {
                AfterPrepare = async () =>
                {
                    if (added)
                    {
                        return;
                    }

                    added = true;
                    await AddAnOrderAsync(harness);
                },
            };

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "import");

            added.ShouldBeTrue();
            run.ExitCode.ShouldBe(Program.Refused, run.Error);
            run.Error.Trim().ShouldBe(RunGuard.NoFreshDryRun);
            run.Error.ShouldNotContain(RunGuard.RestoreDiffers);
            (await harness.OrderCountAsync()).ShouldBe(0);
            (await AuditCountAsync(harness)).ShouldBe(0);
        }
    }

    // Adds a new order 4 with one item, so the table counts change, and leaves the restore read-only.
    private static async Task AddAnOrderAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        await harness.SwitchRestoreWritableAsync(token);
        await harness.Restore.AddRowAsync(
            new FullOrdersRow
            {
                OrderId = 4,
                OrderName = "Sample added team",
                OrderDate = new DateTime(2025, 4, 11, 9, 15, 0, DateTimeKind.Unspecified),
                TotalAmount = 250m,
                IsDeleted = false,
                CreatedBy = FakeLegacyRestore.EmployeeUserName,
                TotalBalance = 250m,
                OrderTypeId = FakeLegacyRestore.FirstOrderTypeId,
                StatusId = FakeLegacyRestore.OpenStatusId,
            },
            token);
        await harness.Restore.AddRowAsync(
            new FullOrderItemsRow
            {
                OrderItemId = 5,
                OrderId = 4,
                Description = "Sample added vest",
                Quantity = 1,
                Price = 250m,
                CreatedBy = FakeLegacyRestore.EmployeeUserName,
                CreatedDate = new DateTime(2025, 3, 5, 1, 0, 0, DateTimeKind.Unspecified),
            },
            token);
        await harness.SwitchRestoreReadOnlyAsync(token);
    }

    [Fact]
    public async Task ASwappedStaffAccountAfterTheFirstCheckIsRefusedAtTheFirstWrite()
    {
        var harness = await ToolHarness.CreateAsync(new ConfirmedPeople([Unmatched(1), Unmatched(2), Matched(3)], new PeopleCounts(0, 1, 0, 2, 0, 0, 0)));
        await using (harness)
        {
            await AddAdminAsync(harness, FakeLegacyEmail);
            await harness.PrepareRealRunAsync();
            var swapped = false;
            var seams = harness.Seams with
            {
                AfterPrepare = async () =>
                {
                    if (swapped)
                    {
                        return;
                    }

                    swapped = true;
                    await RenameAccountAsync(harness, FakeLegacyEmail, "moved@example.invalid");
                    await AddAdminAsync(harness, FakeLegacyEmail);
                },
            };

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "import");

            swapped.ShouldBeTrue();
            run.ExitCode.ShouldBe(Program.Refused, run.Error);
            run.Error.Trim().ShouldBe(RunGuard.StaffChanged);
            run.Error.ShouldNotContain(FakeLegacyEmail);
            (await harness.OrderCountAsync()).ShouldBe(0);
            (await AuditCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task TheRowsSavedAreTheOnesOfTheFreshRead()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var changed = false;
            var seams = harness.Seams with
            {
                AfterPrepare = async () =>
                {
                    if (changed)
                    {
                        return;
                    }

                    changed = true;
                    var token = TestContext.Current.CancellationToken;
                    await harness.SwitchRestoreWritableAsync(token);
                    await harness.Restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [OrderName] = 'Fresh read team' WHERE [OrderId] = 2", token);
                    await harness.SwitchRestoreReadOnlyAsync(token);
                },
            };

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "import");

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var names = await context.Orders.AsNoTracking().Select(static order => order.CustomerName).ToListAsync(TestContext.Current.CancellationToken);
                names.ShouldContain("Fresh read team");
                names.ShouldNotContain(static name => name.Contains("SENTINEL-NAME-7Q Team", StringComparison.Ordinal));
            }
        }
    }

    // Replaces order 3 by a new order 4 with the same number of item rows, so no table count changes.
    private static async Task SwapAnOrderAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        await harness.SwitchRestoreWritableAsync(token);
        await harness.Restore.ExecuteTestSqlAsync("DELETE FROM [OrderItems] WHERE [OrderId] = 3", token);
        await harness.Restore.ExecuteTestSqlAsync("DELETE FROM [Orders] WHERE [OrderId] = 3", token);
        await harness.Restore.AddRowAsync(
            new FullOrdersRow
            {
                OrderId = 4,
                OrderName = "Sample swapped team",
                OrderDate = new DateTime(2025, 4, 11, 9, 15, 0, DateTimeKind.Unspecified),
                TotalAmount = 250m,
                IsDeleted = false,
                CreatedBy = FakeLegacyRestore.EmployeeUserName,
                TotalBalance = 250m,
                OrderTypeId = FakeLegacyRestore.FirstOrderTypeId,
                StatusId = FakeLegacyRestore.OpenStatusId,
            },
            token);
        await harness.Restore.AddRowAsync(
            new FullOrderItemsRow
            {
                OrderItemId = 5,
                OrderId = 4,
                Description = "Sample swapped vest",
                Quantity = 1,
                Price = 250m,
                CreatedBy = FakeLegacyRestore.EmployeeUserName,
                CreatedDate = new DateTime(2025, 3, 5, 1, 0, 0, DateTimeKind.Unspecified),
            },
            token);
        await harness.SwitchRestoreReadOnlyAsync(token);
    }

    private static async Task<int> AuditCountAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.AuditLog.AsNoTracking().CountAsync(TestContext.Current.CancellationToken);
        }
    }

    private static ConfirmedPair Matched(int number) => new($"Legacy staff {number}", true, PeopleMatchedBy.UserName, PeopleRoleCheck.Passes, false, Roles.Admin);

    private static ConfirmedPair Unmatched(int number) => new($"Legacy staff {number}", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null);

    private static async Task RenameAccountAsync(ToolHarness harness, string email, string newEmail)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var user = await context.Users.SingleAsync(candidate => candidate.Email == email, token);
            user.Email = newEmail;
            user.NormalizedEmail = newEmail.ToUpperInvariant();
            user.UserName = newEmail;
            user.NormalizedUserName = newEmail.ToUpperInvariant();
            await context.SaveChangesAsync(token);
        }
    }

    private static async Task AddAdminAsync(ToolHarness harness, string email)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var roleId = await context.Roles.Where(static role => role.Name == Roles.Admin).Select(static role => role.Id).SingleAsync(token);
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
}
