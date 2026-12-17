using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Application.Ports;
using Csps.Domain.Auditing;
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
        var detail = RunAuditEntry.Detail(new RunCounts(12, 40, 30, 3, 5, 10, 17, 60), Started);

        detail.ShouldBe("started=2026-12-20T10:00:00Z; orders=12; items=40; payments=30; discounts=3; order-expenses=5; company-expenses=10; skipped=17; transformed=60");
    }

    [Fact]
    public void TheDetailUsesUtcWhateverTheOffsetOfTheStartTime()
    {
        var detail = RunAuditEntry.Detail(new RunCounts(0, 0, 0, 0, 0, 0, 0, 0), new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.FromHours(8)));

        detail.ShouldStartWith("started=2026-12-20T10:00:00Z;");
    }

    [Fact]
    public void TheLargestCountsStillFitTheAuditLimit()
    {
        var detail = RunAuditEntry.Detail(new RunCounts(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue), DateTimeOffset.MaxValue);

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
    [InlineData(new[] { 1, 2, 3 }, new int[0], null, 3, null)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 7, 8 }, null, null, 8)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, 2, 2, null)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, 3, 3, null)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8 }, 4, null, 8)]
    [InlineData(new[] { 1, 2, 3 }, new int[0], 5, 3, null)]
    [InlineData(new int[0], new[] { 8 }, 1, null, 8)]
    [InlineData(new int[0], new int[0], null, null, null)]
    public void TheClosingUnitIsTheLastRecordTheRunWillSave(int[] ordersLeft, int[] expensesLeft, int? stopAfter, int? closingOrder, int? closingExpense) =>
        ClosingEntry.Choose(ordersLeft, expensesLeft, stopAfter).ShouldBe((closingOrder, closingExpense));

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
