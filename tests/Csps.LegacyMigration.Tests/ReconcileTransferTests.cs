using Csps.Application.Security;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-36: the check compares every old money transfer with CSPS. Made-up people only.</summary>
public sealed class ReconcileTransferTests
{
    private const string Transfers = "Money transfers";

    [Fact]
    public async Task AfterARealImportTheTransfersAreCountedSummedAndCompared()
    {
        var harness = await ImportedAsync();
        await using (harness)
        {
            var outcome = await ReconcileAsync(harness);

            outcome.Result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, outcome.Result.Unexplained));
            outcome.ExitCode.ShouldBe(ReconcileCommand.Passed);
            var lines = outcome.Result.SummaryLines();
            lines.ShouldContain("Money transfers: legacy 2, CSPS 2, explained 0, unexplained 0.");
            lines.ShouldContain("Sum of money transfers: match.");
            outcome.Result.Explained.ShouldNotContain(static line => line.Class.Decision == "15 D-36");
        }
    }

    [Fact]
    public async Task ATransferDeletedFromTheTargetFailsTheCountAndTheSum()
    {
        var harness = await ImportedAsync();
        await using (harness)
        {
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.MoneyTransfers.Where(static row => row.Amount == 125.5m).ExecuteDeleteAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.ShouldBe(
            [
                new UnexplainedLine("Counts", Transfers, "differs by 1"),
                new UnexplainedLine("Sums", Transfers, "legacy and CSPS differ"),
                new UnexplainedLine(Transfers, "Legacy transfer 2", "missing in CSPS"),
            ]);
        }
    }

    // Transfer 2 falls on the next day in Manila, has no recorder and was changed later, so each of those rules is used.
    private static async Task<ToolHarness> ImportedAsync()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
        await harness.Restore.ExecuteTestSqlAsync(
            $"UPDATE [MoneyTransfers] SET [TransferDate] = '2025-05-02T17:30:00', [TransferBy] = NULL, [UpdatedBy] = '{FakeLegacyRestore.AdminUserName}', [UpdatedDate] = '2025-05-04T01:02:03' WHERE [MoneyTransfersId] = 2",
            TestContext.Current.CancellationToken);
        var run = await harness.ImportAsync();
        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        return harness;
    }

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness) =>
        ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken);
}
