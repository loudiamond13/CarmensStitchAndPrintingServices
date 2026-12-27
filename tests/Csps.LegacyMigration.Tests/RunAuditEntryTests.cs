using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Auditing;
using Csps.Domain.Common;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>16 D-29, D-30: each real run that writes records leaves one counts-only audit entry by the Legacy holder, and nothing else in the audit log.</summary>
public sealed partial class RunAuditEntryTests
{
    private static readonly DateTimeOffset Started = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheDetailIsFixedKeysAndCountsOnly()
    {
        var detail = RunAuditEntry.Detail(new RunCounts(12, 40, 30, 3, 5, 10, 6, 17, 60), Started);

        detail.ShouldBe("started=2026-12-20T10:00:00Z; orders=12; items=40; payments=30; discounts=3; order-expenses=5; company-expenses=10; transfers=6; skipped=17; transformed=60");
    }

    [Fact]
    public void TheDetailUsesUtcWhateverTheOffsetOfTheStartTime()
    {
        var detail = RunAuditEntry.Detail(new RunCounts(0, 0, 0, 0, 0, 0, 0, 0, 0), new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.FromHours(8)));

        detail.ShouldStartWith("started=2026-12-20T10:00:00Z;");
    }

    [Fact]
    public void TheLargestCountsStillFitTheAuditLimit()
    {
        var detail = RunAuditEntry.Detail(new RunCounts(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue), DateTimeOffset.MaxValue);

        detail.Length.ShouldBeLessThanOrEqualTo(AuditEntry.DetailMaxLength);
    }

    [Fact]
    public async Task ARealRunLeavesExactlyOneEntryByTheLegacyHolderWithTheCountsOfTheRun()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var before = TimeProvider.System.GetUtcNow().AddSeconds(-1);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var rows = await AuditRowsAsync(harness);
            var entry = rows.ShouldHaveSingleItem();
            entry.Action.ShouldBe(AuditActions.LegacyImportCompleted);
            entry.ActorUserId.ShouldBe(LegacyHolder.Id);
            entry.TargetType.ShouldBeNull();
            entry.TargetId.ShouldBeNull();
            entry.CorrelationId.Length.ShouldBe(AuditEntry.CorrelationIdLength);
            var detail = Parse(entry.Detail);
            var expected = await TargetCountsAsync(harness);
            detail["orders"].ShouldBe(expected.Orders);
            detail["items"].ShouldBe(expected.Items);
            detail["payments"].ShouldBe(expected.Payments);
            detail["discounts"].ShouldBe(expected.Discounts);
            detail["order-expenses"].ShouldBe(expected.OrderExpenses);
            detail["company-expenses"].ShouldBe(expected.CompanyExpenses);
            detail["skipped"].ShouldBe(SkippedLines(run.Output));
            detail["transformed"].ShouldBe(TransformedRows(run.Output));
            detail["orders"].ShouldBeGreaterThan(0);
            StartedOf(entry.Detail).ShouldBeInRange(before, TimeProvider.System.GetUtcNow().AddSeconds(1));
            entry.OccurredAtUtc.ShouldBeGreaterThanOrEqualTo(StartedOf(entry.Detail));
        }
    }

    [Fact]
    public async Task TheDetailHoldsNoNameAmountNoteOrAddress()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var detail = (await AuditRowsAsync(harness)).ShouldHaveSingleItem().Detail.ShouldNotBeNull();

            DetailShape().IsMatch(detail).ShouldBeTrue(detail);
            detail.ShouldNotContain("SENTINEL");
            detail.ShouldNotContain("example.invalid");
            detail.ShouldNotContain("Legacy");
        }
    }

    [Fact]
    public async Task ADryRunLeavesNoEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ARunRefusedAsAlreadyFullLeavesNoSecondEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var again = await harness.ImportAsync();

            again.ExitCode.ShouldBe(Program.Refused);
            (await AuditRowsAsync(harness)).Count.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ARunRefusedBeforeItStartsLeavesNoEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.CorruptBackupAsync();

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ARunThatWritesNothingLeavesNoEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            foreach (var table in new[] { "OrderImages", "MoneyTransfers", "Payments", "Discounts", "Expenses", "OrderItems", "Orders" })
            {
                await harness.Restore.ExecuteTestSqlAsync($"DELETE FROM [{table}]", TestContext.Current.CancellationToken);
            }

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Orders: 0 imported, 0 skipped.");
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task AResumedRunLeavesItsOwnEntryWithItsOwnCounts()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "1")).ExitCode.ShouldBe(Program.Succeeded);
            var afterFirst = await TargetCountsAsync(harness);

            var second = await harness.ImportAsync();

            second.ExitCode.ShouldBe(Program.Succeeded, second.Error);
            var rows = await AuditRowsAsync(harness);
            rows.Count.ShouldBe(2);
            var first = Parse(rows[0].Detail);
            var resumed = Parse(rows[1].Detail);
            first["orders"].ShouldBe(1);
            first["items"].ShouldBe(afterFirst.Items);
            first["company-expenses"].ShouldBe(0);
            var total = await TargetCountsAsync(harness);
            resumed["orders"].ShouldBe(total.Orders - afterFirst.Orders);
            resumed["items"].ShouldBe(total.Items - afterFirst.Items);
            resumed["payments"].ShouldBe(total.Payments - afterFirst.Payments);
            resumed["discounts"].ShouldBe(total.Discounts - afterFirst.Discounts);
            resumed["order-expenses"].ShouldBe(total.OrderExpenses - afterFirst.OrderExpenses);
            resumed["company-expenses"].ShouldBe(total.CompanyExpenses);
            rows.ShouldAllBe(static row => row.ActorUserId == LegacyHolder.Id);
        }
    }

    [Fact]
    public async Task ALastBatchThatFailsToSaveItsAuditEntryLeavesNeitherTheBatchNorTheEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var failed = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import");

            failed.ExitCode.ShouldBe(Program.Failed);
            failed.Error.ShouldContain("unexpected error");
            var afterFailure = await TargetCountsAsync(harness);
            afterFailure.Orders.ShouldBeGreaterThan(0);
            afterFailure.CompanyExpenses.ShouldBe(0);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            var entry = (await AuditRowsAsync(harness)).ShouldHaveSingleItem();
            var detail = Parse(entry.Detail);
            detail["orders"].ShouldBe(0);
            detail["company-expenses"].ShouldBe(1);
            (await TargetCountsAsync(harness)).CompanyExpenses.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ALastOrderThatFailsToSaveItsAuditEntryLeavesNeitherTheOrderNorTheEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await RemoveCompanyExpensesAsync(harness);
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var failed = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import");

            failed.ExitCode.ShouldBe(Program.Failed);
            var afterFailure = await TargetCountsAsync(harness);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            var detail = Parse((await AuditRowsAsync(harness)).ShouldHaveSingleItem().Detail);
            detail["orders"].ShouldBe(1);
            (await TargetCountsAsync(harness)).Orders.ShouldBe(afterFailure.Orders + 1);
        }
    }

    [Fact]
    public async Task ARunThatStopsAfterAskedOrdersClosesOnThatOrder()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var failed = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import", "--stop-after-orders", "2");

            failed.ExitCode.ShouldBe(Program.Failed);
            (await TargetCountsAsync(harness)).Orders.ShouldBe(1);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();

            var finished = await harness.ImportAsync("--stop-after-orders", "2");

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            Parse((await AuditRowsAsync(harness)).ShouldHaveSingleItem().Detail)["orders"].ShouldBe(2);
        }
    }

    [Fact]
    public async Task AnOrderSkippedBeforeTheClosingOrderLeavesAnEntryThatCountsEveryOrderTheRunSaved()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(PlantingOrder(harness, 1), "import", "--stop-after-orders", "2");

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var target = await TargetCountsAsync(harness);
            target.Orders.ShouldBe(2);
            var detail = Parse((await AuditRowsAsync(harness)).ShouldHaveSingleItem().Detail);
            detail["orders"].ShouldBe(target.Orders - 1);
            detail["items"].ShouldBe(target.Items - 1);
            detail["payments"].ShouldBe(target.Payments);
            detail["discounts"].ShouldBe(target.Discounts);
            detail["order-expenses"].ShouldBe(target.OrderExpenses);
            detail["company-expenses"].ShouldBe(0);
            target.CompanyExpenses.ShouldBe(0);
            run.Output.ShouldContain("The run stopped after 1 orders");
        }
    }

    [Fact]
    public async Task AStopLimitRunThatSavesNothingPrintsTheStopLineAndLeavesNoEntry()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(PlantingOrder(harness, 1, 2), "import", "--stop-after-orders", "2");

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("The run stopped after 0 orders, as asked.");
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
            var target = await TargetCountsAsync(harness);
            target.Orders.ShouldBe(2);
            target.CompanyExpenses.ShouldBe(0);
        }
    }

    [Fact]
    public async Task AClosingUnitThatIsSkippedOnAStopLimitRunEndsTheRunWithOnlyTheEntryNotSavedSentence()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(PlantingOrder(harness, 3), "import", "--stop-after-orders", "3");

            run.ExitCode.ShouldBe(Program.Failed, run.Error);
            run.Error.Trim().ShouldBe("The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again.");
            run.Output.ShouldNotContain("as asked");
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
            var target = await TargetCountsAsync(harness);
            target.Orders.ShouldBe(3);
            target.CompanyExpenses.ShouldBe(0);
        }
    }

    [Fact]
    public async Task AClosingUnitThatIsSkippedOnAFullRunEndsTheRunWithTheEntryNotSavedSentence()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await RemoveCompanyExpensesAsync(harness);
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(PlantingOrder(harness, 3), "import");

            run.ExitCode.ShouldBe(Program.Failed, run.Error);
            run.Error.Trim().ShouldBe("The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again.");
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
            var target = await TargetCountsAsync(harness);
            target.Orders.ShouldBe(3);
            target.CompanyExpenses.ShouldBe(0);
        }
    }

    [Fact]
    public async Task AnExceptionInTheClosingUnitStillPrintsTheExistingFailedRunSentence()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var failed = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import");

            failed.ExitCode.ShouldBe(Program.Failed);
            failed.Error.ShouldContain("unexpected error");
            failed.Error.ShouldNotContain(RunLog.EntryNotSaved);
            (await TargetCountsAsync(harness)).CompanyExpenses.ShouldBe(0);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task TheFinalEntryCheckFindsARunThatSavedRecordsWithoutItsEntry()
    {
        var unrecorded = Closing();
        var recorded = Closing();
        await recorded.SaveWithEntryAsync(CommittingServices(commit: true), static _ => Task.FromResult(Result.Success(1)), static _ => (1, 0, 0), TestContext.Current.CancellationToken);

        ImportCommand.EntryWasLost(unrecorded, new ImportCounts(2, 0), new ImportCounts(1, 0), new ImportCounts(0, 0)).ShouldBeTrue();
        ImportCommand.EntryWasLost(unrecorded, new ImportCounts(0, 0), new ImportCounts(1, 0), new ImportCounts(0, 0)).ShouldBeTrue();
        ImportCommand.EntryWasLost(unrecorded, new ImportCounts(0, 0), new ImportCounts(0, 0), new ImportCounts(2, 0)).ShouldBeTrue();
        ImportCommand.EntryWasLost(unrecorded, new ImportCounts(0, 2), new ImportCounts(0, 0), new ImportCounts(0, 0)).ShouldBeFalse();
        ImportCommand.EntryWasLost(recorded, new ImportCounts(2, 0), new ImportCounts(1, 0), new ImportCounts(0, 0)).ShouldBeFalse();
        ImportCommand.EntryWasLost(null, new ImportCounts(2, 0), new ImportCounts(1, 0), new ImportCounts(0, 0)).ShouldBeFalse();
    }

    [Fact]
    public async Task AnEntryIsMarkedRecordedOnlyAfterTheCommit()
    {
        var token = TestContext.Current.CancellationToken;
        var failing = Closing();

        await Should.ThrowAsync<InvalidOperationException>(
            () => failing.SaveWithEntryAsync(CommittingServices(commit: false), static _ => Task.FromResult(Result.Success(1)), static _ => (1, 0, 0), token));

        failing.Recorded.ShouldBeFalse();

        var committing = Closing();
        var result = await committing.SaveWithEntryAsync(CommittingServices(commit: true), static _ => Task.FromResult(Result.Success(1)), static _ => (1, 0, 0), token);

        result.IsSuccess.ShouldBeTrue();
        committing.Recorded.ShouldBeTrue();

        var refused = Closing();
        var refusal = await refused.SaveWithEntryAsync(CommittingServices(commit: true), static _ => Task.FromResult(Result.Failure<int>(OrderErrors.Busy)), static _ => (1, 0, 0), token);

        refusal.IsFailure.ShouldBeTrue();
        refused.Recorded.ShouldBeFalse();
    }

    [Fact]
    public async Task TheEntryHoldsTheOrdersTheRunSavedAndTheOneThatClosesIt()
    {
        var token = TestContext.Current.CancellationToken;
        (int[] Orders, int Expenses, int Transfers)? seen = null;
        ClosingEntry Capturing(int? closingOrder, int? closingExpense, bool closesTransfers) => new(
            closingOrder,
            closingExpense,
            closesTransfers,
            (saved, expenses, transfers) =>
            {
                seen = ([.. saved.Order()], expenses, transfers);
                return new RunCounts(saved.Count, 0, 0, 0, 0, expenses, transfers, 0, 0);
            },
            Started,
            static () => Task.CompletedTask);

        var orderUnit = Capturing(3, null, false);
        orderUnit.OrderWasSaved(1);
        orderUnit.OrderWasSaved(2);
        (await orderUnit.SaveWithEntryAsync(CommittingServices(commit: true), static _ => Task.FromResult(Result.Success(1)), static _ => (3, 0, 0), token)).IsSuccess.ShouldBeTrue();

        seen.ShouldNotBeNull().Orders.ShouldBe([1, 2, 3]);
        seen.Value.Expenses.ShouldBe(0);

        var expenseUnit = Capturing(null, 8, false);
        expenseUnit.OrderWasSaved(1);
        expenseUnit.OrderWasSaved(2);
        (await expenseUnit.SaveWithEntryAsync(CommittingServices(commit: true), static _ => Task.FromResult(Result.Success(1)), static _ => (null, 4, 0), token)).IsSuccess.ShouldBeTrue();

        seen.ShouldNotBeNull().Orders.ShouldBe([1, 2]);
        seen.Value.Expenses.ShouldBe(4);

        var transferUnit = Capturing(null, null, true);
        transferUnit.OrderWasSaved(1);
        (await transferUnit.SaveWithEntryAsync(CommittingServices(commit: true), static _ => Task.FromResult(Result.Success(1)), static _ => (null, 4, 2), token)).IsSuccess.ShouldBeTrue();

        seen.ShouldNotBeNull().Orders.ShouldBe([1]);
        (seen.Value.Expenses, seen.Value.Transfers).ShouldBe((4, 2));
    }

    [Fact]
    public void TheOrderStepEndsAtTheClosingOrderOnlyWhenTheEntryIsBuiltForAReachableStopLimit()
    {
        ClosingEntry Entry(bool ends) => new(2, null, false, static (saved, expenses, transfers) => new RunCounts(saved.Count, 0, 0, 0, 0, expenses, transfers, 0, 0), Started, static () => Task.CompletedTask, ends);

        Entry(ends: true).EndsRunAfterOrder(2).ShouldBeTrue();
        Entry(ends: true).EndsRunAfterOrder(1).ShouldBeFalse();
        Entry(ends: false).EndsRunAfterOrder(2).ShouldBeFalse();
    }

    [Theory]
    [InlineData(null, 3, false)]
    [InlineData(0, 3, false)]
    [InlineData(-1, 3, false)]
    [InlineData(1, 3, true)]
    [InlineData(3, 3, true)]
    [InlineData(4, 3, false)]
    [InlineData(1, 0, false)]
    public void AStopLimitAppliesOnlyWhenTheOrdersLeftCanReachIt(int? stopAfter, int ordersLeft, bool applies) =>
        ClosingEntry.StopLimitApplies(stopAfter, ordersLeft).ShouldBe(applies);

    private static ClosingEntry Closing() =>
        new(1, null, false, static (saved, expenses, transfers) => new RunCounts(saved.Count, 0, 0, 0, 0, expenses, transfers, 0, 0), Started, static () => Task.CompletedTask);

    private static ServiceProvider CommittingServices(bool commit) =>
        new ServiceCollection()
            .AddSingleton<IUnitOfWork>(new FakeUnitOfWork(commit))
            .AddSingleton<IAuditTrail, FakeAuditTrail>()
            .BuildServiceProvider();

    // Puts orders of the run into the target under their own numbers just before the first save, so the run skips them as taken.
    private static MigrationSeams PlantingOrder(ToolHarness harness, params int[] legacyNumbers)
    {
        var planted = false;
        return harness.Seams with
        {
            BeforeFirstSave = async () =>
            {
                if (planted)
                {
                    return;
                }

                planted = true;
                var token = TestContext.Current.CancellationToken;
                var provider = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, Guid.NewGuid().ToString("N"), dryRun: false);
                await using (provider.ConfigureAwait(false))
                {
                    var garments = await GarmentsProductType.FindAsync(provider, token) ?? throw new InvalidOperationException("Garments was not made before the first save.");
                    foreach (var legacyNumber in legacyNumbers)
                    {
                        var snapshot = new OrderImportSnapshot(
                            string.Create(CultureInfo.InvariantCulture, $"ORD-2025-L{legacyNumber:D4}"),
                            new OrderDetails("Test Team", null, null, null, null, new DateOnly(2025, 3, 1), null, null),
                            OrderStatus.Pending,
                            [new NewOrderItem(garments, "Jersey", null, 1, 100m)]);
                        var scope = provider.CreateAsyncScope();
                        await using (scope.ConfigureAwait(false))
                        {
                            var result = await scope.ServiceProvider.GetRequiredService<ImportOrderHandler>().HandleAsync(snapshot, OrderImportRules.Default, token);
                            result.IsSuccess.ShouldBeTrue();
                        }
                    }
                }
            },
        };
    }

    // A unit of work whose transaction runs the work and then commits, or fails at the commit.
    private sealed class FakeUnitOfWork(bool commit) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => Task.FromResult(0);

        public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken)
        {
            var result = await work(cancellationToken);
            return commit ? result : throw new InvalidOperationException("The commit failed.");
        }
    }

    private sealed class FakeAuditTrail : IAuditTrail
    {
        public void Record(string action, string? targetType, string? targetId, string? detail)
        {
        }

        public ValueTask RecordIndependentlyAsync(string action, string? targetType, string? targetId, string? detail, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    [Fact]
    public async Task AStopLimitAboveTheOrdersLeftClosesOnTheCompanyExpenses()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var failed = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import", "--stop-after-orders", "99");

            failed.ExitCode.ShouldBe(Program.Failed);
            var afterFailure = await TargetCountsAsync(harness);
            afterFailure.Orders.ShouldBeGreaterThan(0);
            afterFailure.CompanyExpenses.ShouldBe(0);
            (await AuditRowsAsync(harness)).ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3 }, new int[0], false, null, 3, null, false)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 7, 8 }, false, null, null, 8, false)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, false, 2, 2, null, false)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, false, 3, 3, null, false)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, false, 4, null, 8, false)]
    [InlineData(new[] { 1, 2, 3 }, new int[0], false, 5, 3, null, false)]
    [InlineData(new int[0], new[] { 8 }, false, 1, null, 8, false)]
    [InlineData(new int[0], new int[0], false, null, null, null, false)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 7, 8 }, true, null, null, null, true)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, true, 2, 2, null, false)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, true, 4, null, null, true)]
    [InlineData(new int[0], new int[0], true, null, null, null, true)]
    public void TheClosingUnitIsTheLastRecordTheRunWillSave(int[] ordersLeft, int[] expensesLeft, bool transfersLeft, int? stopAfter, int? closingOrder, int? closingExpense, bool closesTransfers) =>
        ClosingEntry.Choose(ordersLeft, expensesLeft, transfersLeft, stopAfter).ShouldBe((closingOrder, closingExpense, closesTransfers));

    [Fact]
    public async Task TheRealRunHostResolvesTheAuditTrail()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var provider = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "real", dryRun: false);
            await using (provider)
            {
                var scope = provider.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    scope.ServiceProvider.GetRequiredService<IAuditTrail>().ShouldNotBeNull();
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>().ShouldNotBeNull();
                }
            }
        }
    }

    private static MigrationSeams FailingAuditSave(ToolHarness harness) =>
        harness.Seams with { BeforeAuditSave = static () => throw new InvalidOperationException("The audit save was refused by the test.") };

    private static async Task RemoveCompanyExpensesAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        await harness.Restore.ExecuteTestSqlAsync("DELETE FROM [Expenses] WHERE [IsCompanyExpenses] = 1", token);
    }

    private static async Task<List<AuditEntry>> AuditRowsAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.AuditLog.AsNoTracking().OrderBy(static row => row.Id).ToListAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task<TargetCounts> TargetCountsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return new TargetCounts(
                await context.Orders.AsNoTracking().CountAsync(token),
                await context.Set<OrderItem>().AsNoTracking().CountAsync(token),
                await context.Set<OrderPayment>().AsNoTracking().CountAsync(token),
                await context.Set<OrderDiscount>().AsNoTracking().CountAsync(token),
                await context.Set<OrderExpense>().AsNoTracking().CountAsync(token),
                await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(token));
        }
    }

    private static Dictionary<string, int> Parse(string? detail) =>
        detail.ShouldNotBeNull()
            .Split("; ")
            .Skip(1)
            .Select(static part => part.Split('='))
            .ToDictionary(static pair => pair[0], static pair => int.Parse(pair[1], CultureInfo.InvariantCulture), StringComparer.Ordinal);

    private static DateTimeOffset StartedOf(string? detail) =>
        DateTimeOffset.ParseExact(detail.ShouldNotBeNull().Split("; ")[0]["started=".Length..], "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static int SkippedLines(string output) => output.Split('\n').Count(static line => line.StartsWith("Skipped: ", StringComparison.Ordinal));

    private static int TransformedRows(string output) =>
        output.Split('\n')
            .Where(static line => line.StartsWith("Transformed: ", StringComparison.Ordinal))
            .Sum(static line => RowCount().Match(line) is { Success: true } match ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 1);

    [GeneratedRegex(@", (\d+) rows \(", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex RowCount();

    [GeneratedRegex(@"^started=\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z(; [a-z-]+=\d+)+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex DetailShape();

    private sealed record TargetCounts(int Orders, int Items, int Payments, int Discounts, int OrderExpenses, int CompanyExpenses);
}
