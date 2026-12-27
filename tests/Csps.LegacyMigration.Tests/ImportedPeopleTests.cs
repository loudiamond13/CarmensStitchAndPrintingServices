using Csps.Application.Security;
using Csps.Domain.Identity;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Planning;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 17 D-33: a run that finishes an earlier one is refused when the records already there name another account than this run would give them, so
/// one person's records never end up on two accounts. Made-up people only.
/// </summary>
public sealed class ImportedPeopleTests
{
    private const string OtherAccount = "Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again.";

    /// <summary>The first person made the first order; the second only changed it, got its payment and paid its expense.</summary>
    /// <param name="email">Whose account is replaced.</param>
    /// <returns>A task that completes when the runs are checked.</returns>
    [Theory]
    [InlineData(FakeLegacyRestore.AdminUserName)]
    [InlineData(FakeLegacyRestore.CompanyUserName)]
    public async Task AReplacedAccountStopsTheDryRunAndTheImportBeforeAnythingIsWritten(string email)
    {
        var harness = await TransferResumeTests.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "1")).ExitCode.ShouldBe(Program.Succeeded);
            await ReplaceAccountAsync(harness, email);

            await AssertRefusedAsync(harness);
        }
    }

    [Fact]
    public async Task AReplacedAccountOnACompanyExpenseAloneStopsTheRunToo()
    {
        var harness = await TransferResumeTests.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var broken = harness.Seams with { BeforeAuditSave = static () => throw new InvalidOperationException("The audit save was refused by the test.") };
            (await harness.RunWithSeamsOnReadOnlyRestoreAsync(broken, "import")).ExitCode.ShouldBe(Program.Failed);
            await ChangeAsync(harness, static (context, token) => context.Orders.IgnoreQueryFilters().ExecuteDeleteAsync(token));
            await ReplaceAccountAsync(harness, FakeLegacyRestore.AdminUserName);

            await AssertRefusedAsync(harness);
        }
    }

    [Fact]
    public async Task AnAccountReplacedJustBeforeTheFreshReadStopsTheImport()
    {
        var harness = await TransferResumeTests.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "1")).ExitCode.ShouldBe(Program.Succeeded);
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { AfterPrepare = () => ReplaceAccountAsync(harness, FakeLegacyRestore.AdminUserName) }, "import");

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(OtherAccount);
            (await harness.OrderCountAsync()).ShouldBe(1);
        }
    }

    [Fact]
    public async Task ARenamedAndAnInactiveAccountDoNotStopTheRunThatFinishes()
    {
        var harness = await TransferResumeTests.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "1")).ExitCode.ShouldBe(Program.Succeeded);
            await ChangeAsync(harness, static (context, token) => context.Users.Where(static user => user.Email == FakeLegacyRestore.AdminUserName)
                .ExecuteUpdateAsync(static set => set.SetProperty(static user => user.FirstName, "Quilla").SetProperty(static user => user.LastName, "Renamed"), token));
            await ChangeAsync(harness, static (context, token) => context.Users.Where(static user => user.Email == FakeLegacyRestore.CompanyUserName)
                .ExecuteUpdateAsync(static set => set.SetProperty(static user => user.IsActive, false), token));

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            (await harness.OrderCountAsync()).ShouldBe(3);
        }
    }

    // A staff edit writes its own person and time, so the row no longer tells who the import gave it to.
    [Fact]
    public async Task AStaffEditOfAnImportedOrderDoesNotStopTheRunThatFinishes()
    {
        var harness = await TransferResumeTests.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "1")).ExitCode.ShouldBe(Program.Succeeded);
            var now = TimeProvider.System.GetUtcNow();
            await ChangeAsync(harness, (context, token) => context.Orders.SelectMany(static order => order.Payments)
                .ExecuteUpdateAsync(set => set.SetProperty(static row => row.ReceivedByUserId, LegacyHolder.Id).SetProperty(static row => row.UpdatedById, LegacyHolder.Id).SetProperty(static row => row.UpdatedAtUtc, now), token));

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            (await harness.OrderCountAsync()).ShouldBe(3);
        }
    }

    [Fact]
    public void RecordsOfOneMomentAreCountedForEachAccountAndARecordOfAnotherMomentIsLeftOut()
    {
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        var at = new DateTimeOffset(2025, 3, 1, 8, 0, 0, TimeSpan.Zero);
        RecordPeople Item(Guid person, int minutes = 0) => new(RecordKind.Item, "ORD-2025-L0001", person, at.AddMinutes(minutes));
        RecordPeople[] planned = [Item(first), Item(first), Item(second)];

        ImportedPeople.Differ(planned, [Item(second), Item(first), Item(first), Item(Guid.NewGuid(), 1)]).ShouldBeFalse();
        ImportedPeople.Differ(planned, [Item(first), Item(second), Item(second)]).ShouldBeTrue();
    }

    private static async Task AssertRefusedAsync(ToolHarness harness)
    {
        var before = await CountsAsync(harness);
        File.Delete(harness.DryRunReceiptPath);

        foreach (var run in new[] { await harness.DryRunAsync(), await harness.RunAsync("import") })
        {
            run.ExitCode.ShouldBe(Program.Refused);
            run.Output.ShouldBeEmpty();
            run.Error.Trim().ShouldBe(OtherAccount);
        }

        File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
        (await CountsAsync(harness)).ShouldBe(before);
    }

    // The app's delete keeps the row and frees the email; then a new account takes that email.
    private static async Task ReplaceAccountAsync(ToolHarness harness, string email)
    {
        var gone = $"gone-{Guid.NewGuid():N}@example.invalid";
        await ChangeAsync(harness, (context, token) => context.Users.Where(user => user.Email == email).ExecuteUpdateAsync(
            set => set
                .SetProperty(static user => user.Email, gone)
                .SetProperty(static user => user.UserName, gone)
                .SetProperty(static user => user.NormalizedEmail, gone.ToUpperInvariant())
                .SetProperty(static user => user.NormalizedUserName, gone.ToUpperInvariant())
                .SetProperty(static user => user.DeletedAtUtc, TimeProvider.System.GetUtcNow()),
            token));
        await TransferPeople.AddStaffAsync(harness, email, Roles.Admin);
    }

    private static async Task ChangeAsync(ToolHarness harness, Func<Csps.Infrastructure.Persistence.CspsDbContext, CancellationToken, Task<int>> change)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            (await change(context, TestContext.Current.CancellationToken)).ShouldBeGreaterThan(0);
        }
    }

    private static async Task<int[]> CountsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return
            [
                await context.Orders.IgnoreQueryFilters().CountAsync(token),
                await context.CompanyExpenses.IgnoreQueryFilters().CountAsync(token),
                await context.MoneyTransfers.IgnoreQueryFilters().CountAsync(token),
                await context.Users.IgnoreQueryFilters().CountAsync(token),
                await context.ProductTypes.CountAsync(token),
                await context.AuditLog.CountAsync(token),
            ];
        }
    }
}
