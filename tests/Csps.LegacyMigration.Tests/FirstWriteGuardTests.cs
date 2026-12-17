using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-06, D-07 and D-51: the check before the first write reads again what can change since the checks at the start (the backup, the restore
/// and its read-only flag, the target, the plan and the staff accounts), a dry run that starts removes the earlier receipt, and the receipt compare
/// is not a stand-in for the prefix. Made-up data only.
/// </summary>
public sealed class FirstWriteGuardTests
{
    [Fact]
    public async Task APrefixThatMatchesIsNotEnoughWhenTheFileHashDiffersFromTheReceiptHash()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrefixMatchesTheBackupButTheReceiptNamesAnotherHashAsync();

            var dry = await harness.DryRunAsync();
            var import = await harness.RunAsync("import");

            foreach (var run in new[] { dry, import })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe(RunGuard.NotVerified);
            }

            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Fact]
    public async Task TheCheckBeforeTheFirstWritePassesWhenNothingChanged()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var (guard, facts) = await ReadyAsync(harness);

            (await guard.BeforeFirstWriteAsync(facts, null, TestContext.Current.CancellationToken)).ShouldBeNull();
        }
    }

    [Fact]
    public async Task TheCheckBeforeTheFirstWriteHashesTheBackupAgain()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var (guard, facts) = await ReadyAsync(harness);
            await harness.CorruptBackupAsync();

            (await guard.BeforeFirstWriteAsync(facts, null, TestContext.Current.CancellationToken)).ShouldBe(RunGuard.NotVerified);
        }
    }

    [Fact]
    public async Task TheCheckBeforeTheFirstWriteReadsTheReadOnlyFlagAgain()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var (guard, facts) = await ReadyAsync(harness);
            await harness.Restore.MakeWritableAsync(TestContext.Current.CancellationToken);

            (await guard.BeforeFirstWriteAsync(facts, null, TestContext.Current.CancellationToken)).ShouldBe(RunGuard.NotReadOnly);
        }
    }

    [Fact]
    public async Task TheCheckBeforeTheFirstWriteReadsTheTableCountsAgain()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var (guard, facts) = await ReadyAsync(harness);
            var token = TestContext.Current.CancellationToken;
            await harness.Restore.MakeWritableAsync(token);
            await harness.Restore.ExecuteTestSqlAsync("DELETE FROM [Discounts]", token);
            await harness.Restore.MakeReadOnlyAsync(token);

            (await guard.BeforeFirstWriteAsync(facts, null, token)).ShouldBe(RunGuard.RestoreDiffers);
        }
    }

    [Fact]
    public async Task TheCheckBeforeTheFirstWriteReadsTheTargetIdentityAgain()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var (guard, facts) = await ReadyAsync(harness);
            var token = TestContext.Current.CancellationToken;
            await harness.RebuildTargetAsync();
            await harness.Restore.MakeReadOnlyAsync(token);

            (await guard.BeforeFirstWriteAsync(facts, null, token)).ShouldBe(RunGuard.NoFreshDryRun);
        }
    }

    [Fact]
    public async Task APlanOrStaffHashThatIsComputedAgainAndDiffersIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var (guard, facts) = await ReadyAsync(harness);
            var token = TestContext.Current.CancellationToken;
            var otherPlan = facts with { PlanHash = new string('0', 64) };
            var otherStaff = facts with { StaffFingerprint = new string('0', 64) };

            (await guard.BeforeFirstWriteAsync(facts, _ => Task.FromResult(facts), token)).ShouldBeNull();
            (await guard.BeforeFirstWriteAsync(facts, _ => Task.FromResult(otherPlan), token)).ShouldBe(RunGuard.NoFreshDryRun);
            (await guard.BeforeFirstWriteAsync(facts, _ => Task.FromResult(otherStaff), token)).ShouldBe(RunGuard.StaffChanged);
        }
    }

    [Fact]
    public async Task ADryRunThatStartsRemovesTheEarlierReceiptSoAFailedOneLeavesNone()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            File.Exists(harness.DryRunReceiptPath).ShouldBeTrue();
            await harness.CorruptBackupAsync();

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Refused);
            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task ADryRunRefusesWhenTheEarlierReceiptCannotBeRemoved()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only a system that refuses to delete an open file can hold the receipt.");
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var held = new FileStream(harness.DryRunReceiptPath, FileMode.Open, FileAccess.Read, FileShare.None);
            await using (held)
            {
                var dry = await harness.DryRunAsync();

                dry.ExitCode.ShouldBe(Program.Refused);
                dry.Error.Trim().ShouldBe("The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again.");
                dry.Error.Trim().ShouldBe(RunGuard.ReceiptNotRemoved);
            }

            File.Exists(harness.DryRunReceiptPath).ShouldBeTrue();
        }
    }

    [Fact]
    public async Task AnInterruptedDryRunLeavesNoReceipt()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            File.Exists(harness.DryRunReceiptPath).ShouldBeTrue();
            using var cancel = new CancellationTokenSource();
            await cancel.CancelAsync();
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync(["dry-run"], harness.Seams, output, error, cancel.Token);

            exit.ShouldBe(Program.Failed);
            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task ARetryThatReallyHappensIsCountedShownAndNeverReset()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var suiteBefore = RetryCounter.SuiteTotal;
            harness.ArmReadOnlyLoss(1);

            var first = await harness.DryRunAsync();

            first.ExitCode.ShouldBe(Program.Succeeded, first.Error);
            harness.ReadOnlyRetries.ShouldBe(1);
            RetryCounter.SuiteTotal.ShouldBeGreaterThanOrEqualTo(suiteBefore + 1);
            var line = harness.RetryLines.ShouldHaveSingleItem();
            line.ShouldContain("master read-only=");
            line.ShouldContain("restore read-only=");
            line.ShouldContain("armed by the test");
            line.ShouldNotContain("Data Source", Case.Insensitive);

            var second = await harness.DryRunAsync();

            second.ExitCode.ShouldBe(Program.Succeeded, second.Error);
            harness.ReadOnlyRetries.ShouldBe(1);
            harness.RetryLines.Count.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ASecondRetryInOneCommandFailsTheTest()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.ArmReadOnlyLoss(2);

            await Should.ThrowAsync<InvalidOperationException>(() => harness.DryRunAsync());

            harness.ReadOnlyRetries.ShouldBe(2);
        }
    }

    [Fact]
    public async Task TheReadOnlyFlagIsConfirmedThroughASeparateMasterQuery()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();

            (await harness.CatalogFactsAsync(harness.RestoreDatabaseName)).IsReadOnly.ShouldBeTrue();
            (await harness.CatalogFactsAsync(harness.TargetDatabaseName)).IsReadOnly.ShouldBeFalse();
        }
    }

    // A harness whose dry run passed and whose guard has done the checks at the start of a real run; the facts are the ones the dry run saved.
    private static async Task<(RunGuard Guard, RunFacts Facts)> ReadyAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        await harness.PrepareRealRunAsync();
        var saved = await DryRunReceipt.ReadAsync(harness.DryRunReceiptPath, token) ?? throw new InvalidOperationException("The dry run saved no receipt.");
        var guard = new RunGuard(harness.Seams);
        (await guard.BeforeImportAsync(token)).ShouldBeNull();
        return (guard, new RunFacts(saved.PlanHash, saved.StaffFingerprint));
    }
}
