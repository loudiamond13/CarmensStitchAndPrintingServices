using System.Globalization;
using Csps.Application.Security;
using Csps.Domain.Auditing;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-36, D-38: whatever point a run stopped at, the runs after it leave each old money transfer in the target once. Made-up people only.</summary>
public sealed class TransferResumeTests
{
    [Fact]
    public async Task ARunThatBreaksWhileSavingTheTransfersLeavesNoneAndTheNextRunSavesEachOnce()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var broken = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import");

            broken.ExitCode.ShouldBe(Program.Failed);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 0));
            (await EntriesAsync(harness)).ShouldBeEmpty();

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Money transfers: 2 would be imported, 0 skipped.");

            var finished = await harness.RunAsync("import");

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            (await EntriesAsync(harness)).ShouldHaveSingleItem()["transfers"].ShouldBe(2);

            var third = await harness.ImportAsync();

            third.ExitCode.ShouldBe(Program.Refused);
            third.Error.Trim().ShouldBe("This database already holds the full legacy import.");
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            (await EntriesAsync(harness)).Count.ShouldBe(1);
        }
    }

    // A harness with the two fake transfers and an account for each of their people.
    private static async Task<ToolHarness> CreateAsync()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
        return harness;
    }

    private static MigrationSeams FailingAuditSave(ToolHarness harness) =>
        harness.Seams with { BeforeAuditSave = static () => throw new InvalidOperationException("The audit save was refused by the test.") };

    // The rows in the database, deleted ones included.
    private static async Task<Target> TargetAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return new Target(
                await context.Orders.AsNoTracking().IgnoreQueryFilters().CountAsync(token),
                await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(token),
                await context.MoneyTransfers.AsNoTracking().IgnoreQueryFilters().CountAsync(token));
        }
    }

    // The counts of each closing entry, oldest first.
    private static async Task<List<Dictionary<string, int>>> EntriesAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var details = await context.AuditLog.AsNoTracking()
                .Where(static row => row.Action == AuditActions.LegacyImportCompleted)
                .OrderBy(static row => row.Id)
                .Select(static row => row.Detail)
                .ToListAsync(TestContext.Current.CancellationToken);
            return
            [
                .. details.Select(static detail => detail.ShouldNotBeNull()
                    .Split("; ")
                    .Skip(1)
                    .Select(static part => part.Split('='))
                    .ToDictionary(static pair => pair[0], static pair => int.Parse(pair[1], CultureInfo.InvariantCulture), StringComparer.Ordinal)),
            ];
        }
    }

    private sealed record Target(int Orders, int CompanyExpenses, int Transfers);
}
