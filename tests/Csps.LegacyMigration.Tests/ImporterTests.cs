using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Domain.Auditing;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-53 and D-72: the importers stop on the first refused order or batch, retry a busy order once, skip a taken
/// number, check for a missing snapshot before the first write, carry the closing audit entry in the transaction of the last batch, and the stop line holds ids, codes and approved sentences only.
/// </summary>
public sealed class ImporterTests
{
    private const string SentinelName = "SENTINEL-NAME-7Q Club";

    [Fact]
    public async Task ABusyOrderIsTriedOnceMoreAndASecondBusyStopsTheRun()
    {
        await using var run = await Provider.CreateAsync();
        var calls = new List<string>();

        var retried = await OrderImporter.RunAsync(
            run.Services,
            [Order(1)],
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, snapshot, _) =>
            {
                calls.Add(snapshot.Number);
                return Task.FromResult(calls.Count == 1 ? Result.Failure<Guid>(OrderErrors.Busy) : Result.Success(Guid.NewGuid()));
            });

        retried.Imported.ShouldBe(1);
        retried.Failure.ShouldBeNull();
        calls.Count.ShouldBe(2);

        calls.Clear();
        var stuck = await OrderImporter.RunAsync(
            run.Services,
            [Order(1), Order(2)],
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, snapshot, _) =>
            {
                calls.Add(snapshot.Number);
                return Task.FromResult(Result.Failure<Guid>(OrderErrors.Busy));
            });

        calls.Count.ShouldBe(2);
        stuck.Imported.ShouldBe(0);
        stuck.Failure.ShouldNotBeNull().LegacyId.ShouldBe(1);
        stuck.Failure.Code.ShouldBe(OrderErrors.BusyCode);
    }

    [Fact]
    public async Task ANumberTakenAtSaveIsSkippedAndTheRunGoesOn()
    {
        await using var run = await Provider.CreateAsync();
        var written = new List<string>();

        var counts = await OrderImporter.RunAsync(
            run.Services,
            [Order(1), Order(2), Order(3)],
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, snapshot, _) =>
            {
                written.Add(snapshot.Number);
                return Task.FromResult(snapshot.Number.EndsWith("L0002", StringComparison.Ordinal) ? Result.Failure<Guid>(OrderErrors.NumberTaken) : Result.Success(Guid.NewGuid()));
            });

        counts.ShouldBe(new ImportCounts(2, 1));
        written.Count.ShouldBe(3);
    }

    [Fact]
    public async Task AClosingOrderWhoseNumberIsTakenAtSaveEndsTheRunThere()
    {
        await using var run = await Provider.CreateAsync();
        var written = new List<string>();
        var closing = new ClosingEntry(
            2,
            null,
            false,
            static (saved, expenses, transfers) => new RunCounts(saved.Count, 0, 0, 0, 0, expenses, transfers, 0, 0),
            new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero),
            static () => Task.CompletedTask,
            endsRunAtClosingOrder: true);

        var counts = await OrderImporter.RunAsync(
            run.Services,
            [Order(1), Order(2), Order(3)],
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            stopAfter: 2,
            writer: (_, snapshot, _) =>
            {
                written.Add(snapshot.Number);
                return Task.FromResult(snapshot.Number.EndsWith("L0002", StringComparison.Ordinal) ? Result.Failure<Guid>(OrderErrors.NumberTaken) : Result.Success(Guid.NewGuid()));
            },
            closing: closing);

        counts.ShouldBe(new ImportCounts(1, 1, null, StoppedEarly: true));
        written.ShouldBe(["ORD-2025-L0001", "ORD-2025-L0002"]);
    }

    [Fact]
    public async Task ARefusedOrderStopsTheRunAndTheStopLineHoldsOnlyTheIdTheCodeAndPlainPaths()
    {
        await using var run = await Provider.CreateAsync();
        var refusal = Error.Validation(
            "orders.invalid-request",
            "The customer " + SentinelName + " is not allowed.",
            new Dictionary<string, string[]>
            {
                ["items[0].productTypeId"] = ["Choose a product type for " + SentinelName + "."],
                [SentinelName] = ["secret"],
            });
        var calls = 0;

        var counts = await OrderImporter.RunAsync(
            run.Services,
            [Order(1), Order(2), Order(3)],
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, _, _) => Task.FromResult(++calls == 2 ? Result.Failure<Guid>(refusal) : Result.Success(Guid.NewGuid())));

        counts.Imported.ShouldBe(1);
        calls.ShouldBe(2);
        var failure = counts.Failure.ShouldNotBeNull();
        failure.LegacyId.ShouldBe(2);
        using var output = new StringWriter();
        using var error = new StringWriter();
        await new RunLog(output, error, dryRun: false).StoppedAsync(failure);

        var text = error.ToString();
        text.ShouldContain("The run stopped on Orders 2 (orders.invalid-request).");
        text.ShouldContain("items[0].productTypeId");
        text.ShouldContain(FieldPaths.Hidden);
        text.ShouldNotContain("SENTINEL");
        text.ShouldNotContain("allowed");
        text.ShouldNotContain("Choose");
        output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task AMissingSnapshotIsFoundBeforeAnyOrderIsWritten()
    {
        await using var run = await Provider.CreateAsync();
        var calls = 0;

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => OrderImporter.RunAsync(
            run.Services,
            [Order(1), new MappedOrder(2, null, [], [], [])],
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, _, _) =>
            {
                calls++;
                return Task.FromResult(Result.Success(Guid.NewGuid()));
            }));

        thrown.ShouldNotBeNull();
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task TheRunStopsCleanlyAfterTheAskedNumberOfSavedOrders()
    {
        await using var run = await Provider.CreateAsync();
        var progress = new RunProgress();

        var counts = await OrderImporter.RunAsync(
            run.Services,
            [Order(3), Order(1), Order(2)],
            dryRun: false,
            progress,
            TestContext.Current.CancellationToken,
            stopAfter: 2,
            writer: (_, _, _) => Task.FromResult(Result.Success(Guid.NewGuid())));

        counts.ShouldBe(new ImportCounts(2, 0, null, StoppedEarly: true));
        progress.OrdersSaved.ShouldBe(2);
        progress.LastLegacyId.ShouldBe(2);
    }

    [Fact]
    public async Task ARefusedBatchNamesTheBadRowByItsOwnLegacyIdAndPrintsOnlyTheApprovedSentence()
    {
        await using var run = await Provider.CreateAsync();
        var rows = Enumerable.Range(101, 5).Select(id => Expense(id)).ToList();
        var refusal = Error.Validation(
            ExpenseErrors.ValidationCode,
            ExpenseErrors.ValidationMessage,
            new Dictionary<string, string[]>
            {
                ["[2].categoryId"] = ["Legacy expense 103: " + ExpenseRules.CategoryRequired],
                ["[3].description"] = ["Legacy expense 104: " + ExpenseRules.DescriptionRequired, "Legacy expense 104: " + SentinelName + " is not an approved sentence", "Legacy expense 104: " + ExpenseRules.DescriptionRequired + " " + SentinelName, SentinelName + " has no prefix"],
            });

        var counts = await CompanyExpenseImporter.RunAsync(
            run.Services,
            rows.Select(static row => new MappedCompanyExpense(row.LegacyId, row, [], [])),
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, _, _) => Task.FromResult(Result.Failure<CompanyExpenseImportResult>(refusal)));

        var failure = counts.Failure.ShouldNotBeNull();
        failure.LegacyId.ShouldBe(103);
        failure.Paths.ShouldBe(["categoryId", "description"]);
        using var output = new StringWriter();
        using var error = new StringWriter();
        await new RunLog(output, error, dryRun: false).StoppedAsync(failure);

        var text = error.ToString();
        text.ShouldContain("The run stopped on Expenses 103 (");
        text.ShouldContain("Legacy expense 103: " + ExpenseRules.CategoryRequired);
        text.ShouldContain("Legacy expense 104: " + ExpenseRules.DescriptionRequired);
        text.ShouldNotContain("SENTINEL");
        text.ShouldNotContain("[2]");
        text.ShouldNotContain("101");
    }

    [Fact]
    public async Task AnExpenseBatchRunStopsOnTheFirstRefusedBatchAndLaterBatchesAreNotSent()
    {
        await using var run = await Provider.CreateAsync();
        var rows = Enumerable.Range(1, 120).Select(id => Expense(id)).ToList();
        var sizes = new List<int>();

        var counts = await CompanyExpenseImporter.RunAsync(
            run.Services,
            rows.Select(static row => new MappedCompanyExpense(row.LegacyId, row, [], [])),
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            writer: (_, batch, _) =>
            {
                sizes.Add(batch.Count);
                return Task.FromResult(sizes.Count == 2
                    ? Result.Failure<CompanyExpenseImportResult>(Error.Validation(ExpenseErrors.ValidationCode, ExpenseErrors.ValidationMessage, new Dictionary<string, string[]> { ["[0].amount"] = ["Legacy expense 51: Enter an amount."] }))
                    : Result.Success(new CompanyExpenseImportResult(batch.Count, 0)));
            });

        sizes.ShouldBe([50, 50]);
        counts.Imported.ShouldBe(50);
        counts.Failure.ShouldNotBeNull().LegacyId.ShouldBe(51);
    }

    [Fact]
    public async Task TheClosingEntryRidesOnlyInTheBatchThatHoldsTheHighestIdLeft()
    {
        await using var run = await Provider.CreateAsync();
        var rows = Enumerable.Range(1, 120).Select(id => Expense(id)).ToList();
        var seen = new List<int>();
        var closing = Closing(null, 120, () =>
        {
            seen.Add(1);
            return Task.CompletedTask;
        });
        closing.OrderWasSaved(1);
        closing.OrderWasSaved(2);
        closing.OrderWasSaved(3);

        var counts = await CompanyExpenseImporter.RunAsync(
            run.Services,
            rows.Select(static row => new MappedCompanyExpense(row.LegacyId, row, [], [])),
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            closing: closing);

        counts.Imported.ShouldBe(120);
        closing.Recorded.ShouldBeTrue();
        seen.Count.ShouldBe(1);
        var entry = (await run.AuditRowsAsync()).ShouldHaveSingleItem();
        entry.Detail.ShouldNotBeNull().ShouldContain("orders=3; ");
        entry.Detail.ShouldContain("company-expenses=120;");
        (await run.CompanyExpenseCountAsync()).ShouldBe(120);
    }

    [Fact]
    public async Task AClosingEntryWhoseMarkerIsNeverReachedIsNotRecorded()
    {
        await using var run = await Provider.CreateAsync();
        var rows = Enumerable.Range(1, 60).Select(id => Expense(id)).ToList();
        var closing = Closing(null, 999, static () => Task.CompletedTask);

        var counts = await CompanyExpenseImporter.RunAsync(
            run.Services,
            rows.Select(static row => new MappedCompanyExpense(row.LegacyId, row, [], [])),
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            closing: closing);

        counts.Imported.ShouldBe(60);
        closing.Recorded.ShouldBeFalse();
        (await run.AuditRowsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task AClosingBatchThatTheApplicationRefusesRecordsNothing()
    {
        await using var run = await Provider.CreateAsync();
        var rows = Enumerable.Range(1, 3).Select(id => id == 2 ? Expense(id) with { CategoryId = Guid.NewGuid() } : Expense(id)).ToList();
        var closing = Closing(null, 3, static () => Task.CompletedTask);

        var counts = await CompanyExpenseImporter.RunAsync(
            run.Services,
            rows.Select(static row => new MappedCompanyExpense(row.LegacyId, row, [], [])),
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            closing: closing);

        counts.Failure.ShouldNotBeNull();
        closing.Recorded.ShouldBeFalse();
        (await run.AuditRowsAsync()).ShouldBeEmpty();
        (await run.CompanyExpenseCountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task AClosingBatchWhoseAuditSaveFailsLeavesNoExpenses()
    {
        await using var run = await Provider.CreateAsync();
        var rows = Enumerable.Range(1, 3).Select(id => Expense(id)).ToList();
        var closing = Closing(null, 3, static () => throw new InvalidOperationException("The audit save was refused by the test."));

        await Should.ThrowAsync<InvalidOperationException>(() => CompanyExpenseImporter.RunAsync(
            run.Services,
            rows.Select(static row => new MappedCompanyExpense(row.LegacyId, row, [], [])),
            dryRun: false,
            new RunProgress(),
            TestContext.Current.CancellationToken,
            closing: closing));

        (await run.CompanyExpenseCountAsync()).ShouldBe(0);
        (await run.AuditRowsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task TheReferenceLookupsFindAnUnknownPaymentMethodAndAnUnknownPersonWithoutWriting()
    {
        await using var run = await Provider.CreateAsync();
        var good = Order(1);
        var badMethod = Order(2, snapshot => snapshot with { Payments = [new NewOrderPayment(new DateOnly(2025, 3, 1), 10m, Guid.NewGuid(), null, null, LegacyHolder.Id)] });
        var badPerson = Order(3, snapshot => snapshot with { Payments = [new NewOrderPayment(new DateOnly(2025, 3, 1), 10m, OrderListSeed.PaymentMethods[0].Id, null, null, Guid.NewGuid())] });

        var missing = await ReferenceChecks.FindMissingAsync(run.Services, [good, badMethod, badPerson], [], [], TestContext.Current.CancellationToken);

        missing.ShouldBe(
            [
                new PlanNote(LegacyReasons.Orders, 2, PlanReasons.ListEntryMissing, ReferenceChecks.PaymentMethod),
                new PlanNote(LegacyReasons.Orders, 3, PlanReasons.PersonMissing),
            ]);
    }

    [Fact]
    public async Task TheReferenceLookupsFindAnUnknownCompanyExpenseCategory()
    {
        await using var run = await Provider.CreateAsync();
        var bad = Expense(7) with { CategoryId = Guid.NewGuid() };

        var missing = await ReferenceChecks.FindMissingAsync(run.Services, [], [new MappedCompanyExpense(7, bad, [], []), new MappedCompanyExpense(8, Expense(8), [], [])], [], TestContext.Current.CancellationToken);

        missing.ShouldBe([new PlanNote(LegacyReasons.Expenses, 7, PlanReasons.ListEntryMissing, ReferenceChecks.CompanyExpenseCategory)]);
    }

    [Fact]
    public async Task APendingGarmentsIdIsNotLookedUp()
    {
        await using var run = await Provider.CreateAsync();

        var missing = await ReferenceChecks.FindMissingAsync(run.Services, [Order(1)], [], [], TestContext.Current.CancellationToken);

        missing.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("items[0].productTypeId", true)]
    [InlineData("[3].legacyId", true)]
    [InlineData("orders.invalid-request", true)]
    [InlineData("SENTINEL-NAME-7Q Club", false)]
    [InlineData("Ada Example", false)]
    [InlineData("", false)]
    [InlineData("a=b", false)]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890", false)]
    public void OnlyShortPlainPathsAndCodesArePrintable(string text, bool printable)
    {
        FieldPaths.IsPrintable(text).ShouldBe(printable);
        FieldPaths.Printable(text).ShouldBe(printable ? text : FieldPaths.Hidden);
    }

    [Fact]
    public void ARunProgressNamesItsStepsInFixedWords()
    {
        var names = Enum.GetValues<RunStep>().Select(RunProgress.NameOf).ToList();

        names.Distinct(StringComparer.Ordinal).Count().ShouldBe(names.Count);
        names.ShouldAllBe(static name => name.All(static letter => char.IsLower(letter) || letter == ' ' || letter == 'G'));
    }

    [Fact]
    public async Task AnInterruptedRunPrintsTheStepTheLastLegacyIdAndTheSavedCountsOnly()
    {
        var progress = new RunProgress();
        progress.Enter(RunStep.SavingOrders);
        progress.Reach(LegacyReasons.Orders, 17);
        progress.OrdersWereSaved(4);
        progress.CompanyExpensesWereSaved(3);
        progress.TransfersWereSaved(2);
        using var output = new StringWriter();
        using var error = new StringWriter();

        await new RunLog(output, error, dryRun: false).InterruptedAsync(progress);

        error.ToString().Trim().ShouldBe("The run was in the step \"saving orders\". Last legacy record reached: Orders 17. Saved so far: 4 orders, 3 company expenses, 2 money transfers.");
    }

    [Fact]
    public async Task ARunThatHasReachedNothingSaysSo()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        await new RunLog(output, error, dryRun: false).InterruptedAsync(new RunProgress());

        error.ToString().ShouldContain("Last legacy record reached: none yet.");
    }

    [Fact]
    public async Task TheEntryNotSavedSentenceIsWordedAsTheOwnerApproved()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        await new RunLog(output, error, dryRun: false).EntryNotSavedAsync();

        output.ToString().ShouldBeEmpty();
        error.ToString().ShouldBe("The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again." + Environment.NewLine);
    }

    private static MappedOrder Order(int legacyId, Func<OrderImportSnapshot, OrderImportSnapshot>? change = null)
    {
        var snapshot = new OrderImportSnapshot(
            $"ORD-2025-L{legacyId:D4}",
            new OrderDetails("Test Team", null, null, null, null, new DateOnly(2025, 3, 1), null, null),
            OrderStatus.Pending,
            [new NewOrderItem(GarmentsProductType.PendingId, "Jersey", null, 1, 100m)]);
        return new MappedOrder(legacyId, change is null ? snapshot : change(snapshot), [], [], []);
    }

    private static CompanyExpenseImport Expense(int legacyId) =>
        new(legacyId, new DateOnly(2025, 3, 1), ExpenseCategorySeed.OthersId, "Thread", 10m, LegacyHolder.Id, null, new ImportedAttribution(LegacyHolder.Id, new DateTimeOffset(2025, 3, 1, 0, 0, 0, TimeSpan.Zero), null, null));

    private static ClosingEntry Closing(int? closingOrder, int? closingExpense, Func<Task> beforeSave) =>
        new(closingOrder, closingExpense, false, static (saved, expenses, transfers) => new RunCounts(saved.Count, 0, 0, 0, 0, expenses, transfers, 0, 0), new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero), beforeSave);

    // A throwaway migrated target and the tool's service provider over it; both go when the test ends.
    private sealed class Provider : IAsyncDisposable
    {
        private readonly ToolHarness _harness;
        private readonly ServiceProvider _services;

        private Provider(ToolHarness harness, ServiceProvider services)
        {
            _harness = harness;
            _services = services;
        }

        public IServiceProvider Services => _services;

        public async Task<List<AuditEntry>> AuditRowsAsync()
        {
            var context = _harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                return await context.AuditLog.AsNoTracking().OrderBy(static row => row.Id).ToListAsync(TestContext.Current.CancellationToken);
            }
        }

        public async Task<int> CompanyExpenseCountAsync()
        {
            var context = _harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                return await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken);
            }
        }

        public static async Task<Provider> CreateAsync()
        {
            var harness = await ToolHarness.CreateAsync();
            return new Provider(harness, MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, Guid.NewGuid().ToString("N"), dryRun: false));
        }

        public async ValueTask DisposeAsync()
        {
            await _services.DisposeAsync();
            await _harness.DisposeAsync();
        }
    }
}
