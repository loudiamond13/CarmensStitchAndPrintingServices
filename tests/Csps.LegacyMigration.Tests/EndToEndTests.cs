using System.Linq.Expressions;
using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Domain.Auditing;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Identity;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Csps.LegacyMigration.Tests;

/// <summary>The tool end to end: the fake legacy restore in, a migrated throwaway target out.</summary>
public sealed class EndToEndTests
{
    private static readonly DateTimeOffset TiedCreatedAt = new(FakeLegacyRestore.TiedOrderDate, TimeSpan.Zero);

    private static readonly DateTimeOffset ItemCreatedAt = new(2025, 3, 5, 1, 0, 0, TimeSpan.Zero);

    private const int MatchedCompanyExpenseId = 100;

    // Every column the people and times check reads, for one row of each kind (D-07, D-14). The second order has one of each row.
    private static readonly CheckedColumn[] CheckedColumns =
    [
        Column("order", SecondOrder, static row => row.CreatedById, OtherPerson),
        Column("order", SecondOrder, static row => row.CreatedAtUtc, OtherTime),
        Column("order", SecondOrder, static row => row.UpdatedById, OtherPerson),
        Column("order", SecondOrder, static row => row.UpdatedAtUtc, OtherTime),
        Column("order", SecondOrder, static row => row.StatusChangedAtUtc, OtherTime),
        Column("status history", SecondHistory, static row => row.ChangedById, OtherPerson),
        Column("status history", SecondHistory, static row => row.ChangedAtUtc, OtherTime),
        Column("status history", SecondHistory, static row => row.FromStatus, static (_, _) => OrderStatus.Pending),
        Column("status history", SecondHistory, static row => row.ToStatus, static (_, _) => OrderStatus.Completed),
        Column("item", SecondOrderItem, static row => row.CreatedById, OtherPerson),
        Column("item", SecondOrderItem, static row => row.CreatedAtUtc, OtherTime),
        Column("item", SecondOrderItem, static row => row.UpdatedById, OtherPerson),
        Column("item", SecondOrderItem, static row => row.UpdatedAtUtc, OtherTime),
        Column("payment", SecondOrderPayment, static row => row.CreatedById, OtherPerson),
        Column("payment", SecondOrderPayment, static row => row.CreatedAtUtc, OtherTime),
        Column("payment", SecondOrderPayment, static row => row.UpdatedById, OtherPerson),
        Column("payment", SecondOrderPayment, static row => row.UpdatedAtUtc, OtherTime),
        Column("payment", SecondOrderPayment, static row => row.ReceivedByUserId, OtherPerson),
        Column("discount", SecondOrderDiscount, static row => row.CreatedById, OtherPerson),
        Column("discount", SecondOrderDiscount, static row => row.CreatedAtUtc, OtherTime),
        Column("discount", SecondOrderDiscount, static row => row.UpdatedById, OtherPerson),
        Column("discount", SecondOrderDiscount, static row => row.UpdatedAtUtc, OtherTime),
        Column("order expense", SecondOrderExpense, static row => row.CreatedById, OtherPerson),
        Column("order expense", SecondOrderExpense, static row => row.CreatedAtUtc, OtherTime),
        Column("order expense", SecondOrderExpense, static row => row.UpdatedById, OtherPerson),
        Column("order expense", SecondOrderExpense, static row => row.UpdatedAtUtc, OtherTime),
        Column("order expense", SecondOrderExpense, static row => row.PaidByUserId, OtherPerson),
        Column("company expense", MatchedCompanyExpense, static row => row.CreatedById, OtherPerson),
        Column("company expense", MatchedCompanyExpense, static row => row.CreatedAtUtc, OtherTime),
        Column("company expense", MatchedCompanyExpense, static row => row.UpdatedById, OtherPerson),
        Column("company expense", MatchedCompanyExpense, static row => row.UpdatedAtUtc, OtherTime),
        Column("company expense", MatchedCompanyExpense, static row => row.PaidByUserId, OtherPerson),
    ];

    [Fact]
    public async Task ADryRunWritesNothing()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var before = await CountsAsync(harness);

            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            (await CountsAsync(harness)).ShouldBe(before);
            before.Orders.ShouldBe(0);
        }
    }

    [Fact]
    public async Task AnImportLandsOneLegacyOrderWithItsStamps()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var order = await context.Orders.AsNoTracking()
                    .Include(static row => row.Items)
                    .Include(static row => row.Payments)
                    .Include(static row => row.Discounts)
                    .Include(static row => row.Expenses)
                    .SingleAsync(static row => row.Number == "ORD-2025-L0001", token);

                order.Items.Count.ShouldBe(2);
                order.Payments.Count.ShouldBe(1);
                order.Discounts.Count.ShouldBe(1);
                order.Expenses.Count.ShouldBe(1);
                order.CreatedById.ShouldBe(LegacyHolder.Id);
                order.CreatedAtUtc.ShouldBe(TiedCreatedAt);
                order.Items.OrderBy(static item => item.Position).First().CreatedAtUtc.ShouldBe(ItemCreatedAt);
                order.Items.ShouldAllBe(static item => item.CreatedById == LegacyHolder.Id);
                order.Payments.Single().ReceivedByUserId.ShouldBe(LegacyHolder.Id);
                order.Notes.ShouldNotBeNull().ShouldContain("Legacy payment removed:");

                (await context.Orders.AsNoTracking().CountAsync(token)).ShouldBe(3);
                (await context.OrderNumberCounters.AsNoTracking().CountAsync(token)).ShouldBe(0);
            }
        }
    }

    [Fact]
    public async Task AnImportLandsTheCompanyExpenseWithItsLegacyIdPayerAndStamps()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var expense = await context.CompanyExpenses.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);

                expense.LegacyId.ShouldBe(FakeLegacyRestore.CompanyExpenseId);
                expense.CategoryId.ShouldBe(ExpenseCategorySeed.OthersId);
                expense.Amount.ShouldBe(120m);
                expense.PaidByUserId.ShouldBe(LegacyHolder.Id);
                expense.CreatedById.ShouldBe(LegacyHolder.Id);
                expense.CreatedAtUtc.ShouldBe(new DateTimeOffset(2025, 3, 15, 4, 0, 0, TimeSpan.Zero));
                expense.UpdatedById.ShouldBeNull();
            }
        }
    }

    [Fact]
    public async Task GarmentsIsCreatedRetiredByTheHolderAndWritesNoAuditRowOfItsOwn()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var before = await CountsAsync(harness);

            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var garments = await context.ProductTypes.AsNoTracking().SingleAsync(static entry => entry.Name == "Garments", token);
                garments.IsRetired.ShouldBeTrue();
                garments.CreatedById.ShouldBe(LegacyHolder.Id);
                (await CountsAsync(harness)).ProductTypes.ShouldBe(before.ProductTypes + 1);
                (await CountsAsync(harness)).AuditEntries.ShouldBe(before.AuditEntries + 1, "Only the one summary entry of the run (16 D-29).");
                (await context.AuditLog.AsNoTracking().SingleAsync(token)).Action.ShouldBe(AuditActions.LegacyImportCompleted);
                var itemTypes = await context.Set<OrderItem>().AsNoTracking().Select(static item => item.ProductTypeId).Distinct().ToListAsync(token);
                itemTypes.ShouldBe([garments.Id]);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnExistingGarmentsIsReusedAndLeftAsItIs(bool retired)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
            var existing = ProductType.Create(" garments ", CategoryTones.Info, now).Value;
            if (retired)
            {
                existing.Retire(now).IsSuccess.ShouldBeTrue();
            }

            var seed = harness.Target.CreateContext();
            await using (seed.ConfigureAwait(false))
            {
                seed.ProductTypes.Add(existing);
                await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var before = await CountsAsync(harness);

            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            (await CountsAsync(harness)).ProductTypes.ShouldBe(before.ProductTypes);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var stored = await context.ProductTypes.AsNoTracking().SingleAsync(entry => entry.Id == existing.Id, token);
                stored.IsRetired.ShouldBe(retired);
                stored.Tone.ShouldBe(CategoryTones.Info);
                var itemTypes = await context.Set<OrderItem>().AsNoTracking().Select(static item => item.ProductTypeId).Distinct().ToListAsync(token);
                itemTypes.ShouldBe([existing.Id]);
            }
        }
    }

    [Fact]
    public async Task ManyCompanyExpensesAllLandAcrossBatches()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            const int Extra = 60;
            for (var id = 100; id < 100 + Extra; id++)
            {
                await harness.Restore.AddRowAsync(
                    new FullExpensesRow { ExpenseId = id, Description = "Sample item " + id, SpentDate = new DateTime(2025, 6, 1, 4, 0, 0, DateTimeKind.Unspecified), IsCompanyExpenses = true, Amount = 10m, PaidBy = FakeLegacyRestore.AdminUserName },
                    TestContext.Current.CancellationToken);
            }

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain($"Company expenses: {Extra + 1} imported, 0 skipped.");
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.CompanyExpenses.AsNoTracking().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(Extra + 1);
            }
        }
    }

    [Theory]
    [InlineData(0, new int[0])]
    [InlineData(1, new[] { 1 })]
    [InlineData(50, new[] { 50 })]
    [InlineData(51, new[] { 50, 1 })]
    [InlineData(120, new[] { 50, 50, 20 })]
    public void CompanyExpensesAreSentInBatchesOfFifty(int total, int[] sizes) =>
        CompanyExpenseImporter.Batches(Enumerable.Range(1, total).ToList()).Select(static batch => batch.Count).ShouldBe(sizes);

    [Fact]
    public async Task TheBuiltHostResolvesEveryServiceTheToolUsesAndLogsNowhere()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var provider = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "run-1", dryRun: false);
            await using (provider)
            {
                var scope = provider.CreateAsyncScope();
                await using (scope)
                {
                    var services = scope.ServiceProvider;
                    services.GetRequiredService<ImportOrderHandler>().ShouldNotBeNull();
                    services.GetRequiredService<ImportCompanyExpensesHandler>().ShouldNotBeNull();
                    services.GetRequiredService<CspsDbContext>().ShouldNotBeNull();
                    services.GetRequiredService<IStaffMoneyReader>().ShouldNotBeNull();
                    services.GetRequiredService<IUnitOfWork>().ShouldNotBeNull();
                    services.GetRequiredService<IBusinessCalendar>().ShouldNotBeNull();
                    services.GetRequiredService<IImportStampScope>().IsActive.ShouldBeTrue();
                    services.GetRequiredService<ICurrentActor>().UserId.ShouldBe(LegacyHolder.Id);
                    var context = services.GetRequiredService<IRequestContext>();
                    context.UserId.ShouldBe(LegacyHolder.Id);
                    context.CorrelationId.ShouldBe("run-1");
                    services.GetRequiredService<ILoggerFactory>().ShouldNotBeNull();
                    services.GetServices<ILoggerProvider>().ShouldBeEmpty();
                }
            }
        }
    }

    [Fact]
    public async Task ASecondRunIsRefusedWithTheSentenceAndChangesNothing()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var afterFirst = await CountsAsync(harness);

            var second = await harness.ImportAsync();

            second.ExitCode.ShouldBe(Program.Refused);
            second.Error.ShouldContain("This database already holds the full legacy import.");
            second.Output.ShouldBeEmpty();
            (await CountsAsync(harness)).ShouldBe(afterFirst);
            afterFirst.Orders.ShouldBe(3);
            afterFirst.CompanyExpenses.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ADryRunAfterAnImportCountsEverythingAsSkipped()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var before = await CountsAsync(harness);

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Orders: 0 would be imported, 3 skipped.");
            dry.Output.ShouldContain("Company expenses: 0 would be imported, 1 skipped.");
            (await CountsAsync(harness)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task TheLogHoldsOnlyCountsAndLegacyIds()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var runs = new[] { await harness.DryRunAsync(), await harness.ImportAsync(), await harness.DryRunAsync() };

            foreach (var run in runs)
            {
                run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
                NoSecretsIn(harness, run.Output + run.Error);
            }
        }
    }

    [Fact]
    public async Task ARejectedRowStopsTheRunBeforeAnyWriteAndNamesOnlyItsLegacyId()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.Restore.AddRowAsync(
                new FullOrdersRow { OrderId = 99, OrderName = "SENTINEL-NAME-7Q Deleted", OrderDate = FakeLegacyRestore.TiedOrderDate, IsDeleted = true, OrderTypeId = FakeLegacyRestore.FirstOrderTypeId, StatusId = FakeLegacyRestore.OpenStatusId },
                TestContext.Current.CancellationToken);
            var before = await CountsAsync(harness);

            var import = await harness.ImportAsync();
            var dry = await harness.DryRunAsync();

            foreach (var run in new[] { import, dry })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.ShouldContain("Rejected: Orders 99 (order.deleted).");
                run.Error.ShouldContain("Rejected rows: 1. Nothing was written.");
                run.Output.ShouldBeEmpty();
                NoSecretsIn(harness, run.Output + run.Error);
            }

            (await CountsAsync(harness)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task TheDryRunOptionMatchesTheDryRunVerb()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var before = await CountsAsync(harness);

            var verb = await harness.DryRunAsync();
            var withImport = await harness.ImportAsync("--dry-run");
            var alone = await harness.RunAsync("--dry-run");

            verb.ExitCode.ShouldBe(Program.Succeeded, verb.Error);
            verb.Output.ShouldContain("would be imported");
            withImport.ShouldBe(verb);
            alone.ShouldBe(verb);
            (await CountsAsync(harness)).ShouldBe(before);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    public async Task ACancelledRunLeavesNoPartialOrderAndTheNextRunFinishesTheJob(int cancelAtClockRead)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            using var source = new CancellationTokenSource();

            var run = await harness.RunDirectAsync(() => harness.Seams with { Time = new CancelOnNthRead(cancelAtClockRead, source) }, ["import"], source.Token);

            source.IsCancellationRequested.ShouldBeTrue("The case number is beyond the clock reads of a run, so nothing was cancelled.");
            run.ExitCode.ShouldBe(Program.Failed, "A run that is cancelled before its last check must stop, not finish.");
            run.Error.ShouldContain("cancelled");
            run.Error.ShouldContain("The run was in the step");

            await AssertNoPartialOrderAsync(harness);
            (await CountsAsync(harness)).Orders.ShouldBeLessThan(3, "The cancelled run must not have saved everything.");

            var rerun = await harness.ImportAsync();

            rerun.ExitCode.ShouldBe(Program.Succeeded, rerun.Error);
            var counts = await CountsAsync(harness);
            counts.Orders.ShouldBe(3);
            counts.Items.ShouldBe(4);
            counts.CompanyExpenses.ShouldBe(1);
        }
    }

    [Fact]
    public async Task AFullRunReadsTheClockAtLeastAsOftenAsTheCancelCasesAssume()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var counter = new CountingClock();

            var run = await harness.RunDirectAsync(() => harness.Seams with { Time = counter }, ["import"], TestContext.Current.CancellationToken);

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            counter.Reads.ShouldBeGreaterThanOrEqualTo(11);
        }
    }

    [Fact]
    public async Task MovingAnyOneCheckedColumnFailsARealReconcileAndPuttingItBackPasses()
    {
        // The third fake user has a staff account. They received a payment, paid an order expense and paid the added company expense.
        // The other two users have no account, so the harness leaves their money transfers out.
        var harness = await ToolHarness.CreateAsync(new ConfirmedPeople(
            [
                new ConfirmedPair("Legacy staff 1", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
                new ConfirmedPair("Legacy staff 2", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
                new ConfirmedPair("Legacy staff 3", true, PeopleMatchedBy.UserName, PeopleRoleCheck.Passes, false, Roles.Admin),
            ],
            new PeopleCounts(0, 1, 0, 2, 0, 0, 0)));
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            var staff = await AddStaffAsync(harness, FakeLegacyRestore.EmployeeUserName, Roles.Admin);
            await harness.Restore.AddRowAsync(
                new FullExpensesRow
                {
                    ExpenseId = MatchedCompanyExpenseId,
                    IsCompanyExpenses = true,
                    Description = "Sample rent",
                    Amount = 10m,
                    SpentDate = new DateTime(2025, 6, 1, 4, 0, 0, DateTimeKind.Unspecified),
                    PaidBy = FakeLegacyRestore.EmployeeUserName,
                    UpdatedBy = FakeLegacyRestore.CompanyUserName,
                    UpdatedDate = new DateTime(2025, 6, 2, 4, 0, 0, DateTimeKind.Unspecified),
                },
                token);
            var import = await harness.ImportAsync();
            import.ExitCode.ShouldBe(Program.Succeeded, import.Error);

            var kept = await CountsAsync(harness);
            var records = kept.Orders + kept.Items + kept.Payments + kept.Discounts + kept.OrderExpenses + kept.CompanyExpenses;
            records.ShouldBe(15);
            var clean = await harness.ReconcileAsync();
            clean.ExitCode.ShouldBe(ReconcileCommand.Passed, clean.Output + clean.Error);
            clean.Output.ShouldContain($"People and times: {records} records compared, 0 differences.");

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await SecondOrderPayment(context).Select(static row => row.ReceivedByUserId).SingleAsync(token)).ShouldBe(staff);
                (await SecondOrderExpense(context).Select(static row => row.PaidByUserId).SingleAsync(token)).ShouldBe(staff);
                (await MatchedCompanyExpense(context).Select(static row => row.PaidByUserId).SingleAsync(token)).ShouldBe(staff);

                foreach (var column in CheckedColumns)
                {
                    var putBack = await column.MoveAsync(context, staff, token);
                    File.Delete(harness.SummaryPath);
                    var moved = await harness.ReconcileAsync();

                    moved.ExitCode.ShouldBe(ReconcileCommand.Unexplained, column.Name);
                    // A receiver or a payer that moves also takes the money off the matched person.
                    var money = column.Name.EndsWith("ReceivedByUserId", StringComparison.Ordinal) || column.Name.EndsWith("PaidByUserId", StringComparison.Ordinal);
                    moved.Output.ShouldContain($"Reconciliation: {(money ? 2 : 1)} unexplained differences.", customMessage: column.Name);
                    moved.Output.ShouldContain($"Money on hand: 1 people compared, {(money ? 1 : 0)} differences.", customMessage: column.Name);
                    moved.Output.ShouldContain($"People and times: {records} records compared, 1 differences.", customMessage: column.Name);
                    var summary = await File.ReadAllTextAsync(harness.SummaryPath, token);
                    ReportTempFolder.Section(summary, "Rejected by area").Split('\n').Where(static line => line.StartsWith("| ", StringComparison.Ordinal))
                        .ShouldBe(money ? ["| Area | Rows |", "| Money on hand | 1 |", "| People and times | 1 |"] : ["| Area | Rows |", "| People and times | 1 |"], column.Name);

                    await putBack();
                    var restored = await harness.ReconcileAsync();

                    restored.ExitCode.ShouldBe(ReconcileCommand.Passed, column.Name);
                    TestContext.Current.TestOutputHelper?.WriteLine($"{column.Name}: moved, exit {moved.ExitCode}; put back, exit {restored.ExitCode}.");
                }
            }
        }
    }

    private static IQueryable<Order> SecondOrder(CspsDbContext context) => context.Orders.Where(static order => order.Number == "ORD-2025-L0002");

    private static IQueryable<OrderStatusChange> SecondHistory(CspsDbContext context) =>
        context.Set<OrderStatusChange>().Where(static row => row.Order.Number == "ORD-2025-L0002");

    private static IQueryable<OrderItem> SecondOrderItem(CspsDbContext context) =>
        context.Set<OrderItem>().Where(row => SecondOrder(context).Any(order => order.Id == row.OrderId));

    private static IQueryable<OrderPayment> SecondOrderPayment(CspsDbContext context) =>
        context.Set<OrderPayment>().Where(row => SecondOrder(context).Any(order => order.Id == row.OrderId));

    private static IQueryable<OrderDiscount> SecondOrderDiscount(CspsDbContext context) =>
        context.Set<OrderDiscount>().Where(row => SecondOrder(context).Any(order => order.Id == row.OrderId));

    private static IQueryable<OrderExpense> SecondOrderExpense(CspsDbContext context) =>
        context.Set<OrderExpense>().Where(row => SecondOrder(context).Any(order => order.Id == row.OrderId));

    private static IQueryable<CompanyExpense> MatchedCompanyExpense(CspsDbContext context) =>
        context.CompanyExpenses.Where(static row => row.LegacyId == MatchedCompanyExpenseId);

    // Another person: the holder for a real account, else the given account, so lost and invented credit are both tried.
    private static Guid OtherPerson(Guid stored, Guid account) => stored == LegacyHolder.Id ? account : LegacyHolder.Id;

    private static Guid? OtherPerson(Guid? stored, Guid account) => stored == LegacyHolder.Id ? account : LegacyHolder.Id;

    private static DateTimeOffset OtherTime(DateTimeOffset stored, Guid account) => stored.AddMilliseconds(1);

    // A record that was never changed gets a change time.
    private static DateTimeOffset? OtherTime(DateTimeOffset? stored, Guid account) => stored?.AddMilliseconds(1) ?? ItemCreatedAt;

    // One column of the one row the query gives. Moving it returns the step that puts the stored value back.
    private static CheckedColumn Column<TRow, TValue>(
        string kind,
        Func<CspsDbContext, IQueryable<TRow>> rows,
        Expression<Func<TRow, TValue>> column,
        Func<TValue, Guid, TValue> move)
        where TRow : class =>
        new($"{kind} {((MemberExpression)column.Body).Member.Name}", async (context, account, token) =>
        {
            var query = rows(context);
            var stored = await query.AsNoTracking().Select(column).SingleAsync(token);
            var moved = move(stored, account);
            moved.ShouldNotBe(stored);
            (await query.ExecuteUpdateAsync(set => set.SetProperty(column, moved), token)).ShouldBe(1);
            return async () => (await query.ExecuteUpdateAsync(set => set.SetProperty(column, stored), token)).ShouldBe(1);
        });

    // A staff account a fake legacy user is matched to by email.
    private static async Task<Guid> AddStaffAsync(ToolHarness harness, string email, string roleName)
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

    // No name, amount, note text, database name or connection text of the fake restore may appear in what the tool printed.
    private static void NoSecretsIn(ToolHarness harness, string text)
    {
        string[] secrets =
        [
            "SENTINEL",
            "Sample",
            "Club discount",
            "Team discount",
            "example.invalid",
            "Data Source",
            "Server=",
            "CSPS_",
            harness.RestoreDatabaseName,
            harness.TargetDatabaseName,
        ];
        foreach (var secret in secrets)
        {
            text.ShouldNotContain(secret, Case.Insensitive);
        }

        var withoutHashes = FakeAmounts.WithoutHashes(text);
        foreach (var amount in FakeAmounts.All)
        {
            FakeAmounts.HoldsWholeNumber(withoutHashes, amount).ShouldBeFalse($"The printed text holds the amount {amount}.");
        }
    }

    // Every order in the target has all the parts the fake restore gives it: no order is ever half saved.
    private static async Task AssertNoPartialOrderAsync(ToolHarness harness)
    {
        var expected = new Dictionary<string, (int Items, int Payments, int Discounts, int Expenses)>
        {
            ["ORD-2025-L0001"] = (2, 1, 1, 1),
            ["ORD-2025-L0002"] = (1, 1, 1, 1),
            ["ORD-2025-L0003"] = (1, 0, 0, 0),
        };
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var orders = await context.Orders.AsNoTracking()
                .Include(static row => row.Items)
                .Include(static row => row.Payments)
                .Include(static row => row.Discounts)
                .Include(static row => row.Expenses)
                .Include(static row => row.StatusChanges)
                .ToListAsync(TestContext.Current.CancellationToken);
            foreach (var order in orders)
            {
                var want = expected[order.Number];
                (order.Items.Count, order.Payments.Count, order.Discounts.Count, order.Expenses.Count).ShouldBe(want);
                order.StatusChanges.Count.ShouldBe(1);
            }
        }
    }

    private static async Task<Counts> CountsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return new Counts(
                await context.Orders.AsNoTracking().CountAsync(token),
                await context.Set<OrderItem>().AsNoTracking().CountAsync(token),
                await context.Set<OrderPayment>().AsNoTracking().CountAsync(token),
                await context.Set<OrderDiscount>().AsNoTracking().CountAsync(token),
                await context.Set<OrderExpense>().AsNoTracking().CountAsync(token),
                await context.Set<OrderStatusChange>().AsNoTracking().CountAsync(token),
                await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(token),
                await context.ProductTypes.AsNoTracking().CountAsync(token),
                await context.OrderNumberCounters.AsNoTracking().CountAsync(token),
                await context.AuditLog.AsNoTracking().CountAsync(token));
        }
    }

    private sealed record Counts(
        int Orders,
        int Items,
        int Payments,
        int Discounts,
        int OrderExpenses,
        int StatusChanges,
        int CompanyExpenses,
        int ProductTypes,
        int OrderNumberCounters,
        int AuditEntries);

    private sealed record CheckedColumn(string Name, Func<CspsDbContext, Guid, CancellationToken, Task<Func<Task>>> MoveAsync);

    private sealed class CountingClock : TimeProvider
    {
        private int _reads;

        public int Reads => _reads;

        public override DateTimeOffset GetUtcNow()
        {
            Interlocked.Increment(ref _reads);
            return base.GetUtcNow();
        }
    }

    // Cancels the run on its Nth clock read, which lands at a different step of the import for each N.
    private sealed class CancelOnNthRead(int nth, CancellationTokenSource source) : TimeProvider
    {
        private int _reads;

        public override DateTimeOffset GetUtcNow()
        {
            if (Interlocked.Increment(ref _reads) == nth)
            {
                source.Cancel();
            }

            return base.GetUtcNow();
        }
    }
}
