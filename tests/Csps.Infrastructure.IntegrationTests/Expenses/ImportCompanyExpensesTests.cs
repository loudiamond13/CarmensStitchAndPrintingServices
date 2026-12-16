using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Infrastructure.Expenses;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.Infrastructure.IntegrationTests.Expenses;

/// <summary>
/// MIG-04, MIG-10, 16 D-04, D-05, D-29, D-45: company expenses import in one batch with their legacy stamps, a re-run saves nothing new,
/// an unknown id is a plain 400 before any save, and no audit entry is written.
/// </summary>
public sealed class ImportCompanyExpensesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LegacyCreated = new(2019, 3, 14, 9, 26, 53, 589, TimeSpan.Zero);
    private static readonly DateTimeOffset LegacyUpdated = new(2019, 5, 2, 16, 4, 11, 120, TimeSpan.Zero);
    private static readonly DateOnly Spent = new(2019, 3, 14);

    [Fact]
    public async Task ABatchSavesEveryRowWithItsLegacyIdPayerAndStamps()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var result = await ImportAsync(database, Row(11), Row(12, updated: true));

            result.IsSuccess.ShouldBeTrue();
            result.Value.ShouldBe(new CompanyExpenseImportResult(2, 0));
            var rows = await ReadAsync(database);
            rows.Select(static row => row.LegacyId).Order().ShouldBe([11, 12]);
            var first = rows.Single(static row => row.LegacyId == 11);
            first.PaidByUserId.ShouldBe(LegacyHolder.Id);
            first.Description.ShouldBe("Imported expense 11");
            first.Amount.ShouldBe(250.50m);
            first.CreatedById.ShouldBe(LegacyHolder.Id);
            first.CreatedAtUtc.ShouldBe(LegacyCreated);
            first.UpdatedById.ShouldBeNull();
            first.UpdatedAtUtc.ShouldBeNull();
            var second = rows.Single(static row => row.LegacyId == 12);
            second.UpdatedById.ShouldBe(LegacyHolder.Id);
            second.UpdatedAtUtc.ShouldBe(LegacyUpdated);
        }
    }

    [Fact]
    public async Task ARunAgainSavesNothingNewAndKeepsTheRowCount()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            await ImportAsync(database, Row(11), Row(12));

            var again = await ImportAsync(database, Row(11), Row(12));

            again.Value.ShouldBe(new CompanyExpenseImportResult(0, 2));
            (await ReadAsync(database)).Count.ShouldBe(2);
        }
    }

    [Fact]
    public async Task ARunAgainSavesOnlyTheRowsThatAreMissing()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            await ImportAsync(database, Row(11));

            var again = await ImportAsync(database, Row(11), Row(12));

            again.Value.ShouldBe(new CompanyExpenseImportResult(1, 1));
            (await ReadAsync(database)).Select(static row => row.LegacyId).Order().ShouldBe([11, 12]);
        }
    }

    [Fact]
    public async Task ARowStaffDeletedAfterTheImportIsNeverCreatedAgain()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            await ImportAsync(database, Row(11), Row(12));
            await SoftDeleteAsync(database, 11);

            var again = await ImportAsync(database, Row(11), Row(12));

            again.Value.ShouldBe(new CompanyExpenseImportResult(0, 2));
            (await ReadAsync(database)).Count.ShouldBe(2);
        }
    }

    [Fact]
    public async Task ImportingWritesNoAuditEntry()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var before = await CountAuditAsync(database);

            await ImportAsync(database, Row(11), Row(12));
            await ImportAsync(database, Row(11), Row(12));

            (await CountAuditAsync(database)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task AStampUserThatDoesNotExistIsA400ThatNamesTheRowAndNothingOfTheBatchIsKept()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var unknown = Row(12) with { Attribution = new ImportedAttribution(Guid.NewGuid(), LegacyCreated, null, null) };

            var result = await ImportAsync(database, Row(11), unknown);

            result.IsFailure.ShouldBeTrue();
            result.Error.Kind.ShouldBe(ErrorKind.Validation);
            result.Error.Code.ShouldBe(ExpenseErrors.ValidationCode);
            var fields = result.Error.FieldErrors.ShouldNotBeNull();
            fields.Keys.ShouldBe(["[1].createdById"]);
            fields["[1].createdById"].ShouldBe(["Legacy expense 12: This person has no CSPS account."]);
            (await ReadAsync(database)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task AnUnknownCategoryAndAnUnknownPayerAreBothReportedInOne400AndNothingIsSaved()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var result = await ImportAsync(database, Row(11) with { CategoryId = Guid.NewGuid() }, Row(12) with { PaidByUserId = Guid.NewGuid() });

            var fields = result.Error.FieldErrors.ShouldNotBeNull();
            fields.Keys.Order(StringComparer.Ordinal).ShouldBe(["[0].categoryId", "[1].paidByUserId"]);
            fields["[0].categoryId"].ShouldBe(["Legacy expense 11: Choose a category."]);
            fields["[1].paidByUserId"].ShouldBe(["Legacy expense 12: Choose who paid."]);
            (await ReadAsync(database)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task AStaffMadeExpenseWithNoLegacyIdIsLeftAloneAndDoesNotChangeTheCounts()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var staffId = await AddStaffExpenseAsync(database);

            var first = await ImportAsync(database, Row(11), Row(12));
            var again = await ImportAsync(database, Row(11), Row(12));

            first.Value.ShouldBe(new CompanyExpenseImportResult(2, 0));
            again.Value.ShouldBe(new CompanyExpenseImportResult(0, 2));
            var rows = await ReadAsync(database);
            rows.Count.ShouldBe(3);
            var staff = rows.Single(row => row.Id == staffId);
            staff.LegacyId.ShouldBeNull();
            staff.Description.ShouldBe("Staff made expense");
            staff.Amount.ShouldBe(99.00m);
        }
    }

    [Fact]
    public async Task ABatchRefusedUpFrontIsFollowedByAGoodBatchInTheSameScopeThatSavesOnlyItself()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var unknown = Row(12) with { PaidByUserId = Guid.NewGuid() };

            var results = await ImportEachInOneScopeAsync(database, [Row(11), unknown], [Row(13)]);

            results[0].IsFailure.ShouldBeTrue();
            results[1].Value.ShouldBe(new CompanyExpenseImportResult(1, 0));
            (await ReadAsync(database)).Select(static row => row.LegacyId).ShouldBe([13]);
        }
    }

    // The unknown ids are caught before the save, so the tracker proof needs a save that fails: another writer takes legacy id 11 in the
    // moment before the save, and the unique index refuses the batch. Without the tracker clear the next save would add row 11 again.
    [Fact]
    public async Task ARefusedBatchLeavesNothingBehindForTheNextBatchInTheSameScope()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var rival = new FirstSaveHook(() => AddRivalExpenseAsync(database, 11));
            var provider = BuildProvider(database, services => services.ConfigureDbContext<CspsDbContext>(options => options.AddInterceptors(rival)));
            await using (provider.ConfigureAwait(true))
            {
                var scope = provider.CreateAsyncScope();
                await using (scope.ConfigureAwait(true))
                {
                    var handler = scope.ServiceProvider.GetRequiredService<ImportCompanyExpensesHandler>();

                    await Should.ThrowAsync<DbUpdateException>(() => handler.HandleAsync([Row(11), Row(12)], TestContext.Current.CancellationToken));
                    var next = await handler.HandleAsync([Row(13)], TestContext.Current.CancellationToken);

                    next.Value.ShouldBe(new CompanyExpenseImportResult(1, 0));
                }
            }

            (await ReadAsync(database)).Select(static row => row.LegacyId).Order().ShouldBe([11, 13]);
            (await ReadAsync(database)).Single(static row => row.LegacyId == 11).Description.ShouldBe("Rival expense 11");
        }
    }

    [Fact]
    public async Task ABatchRefusedByTheRulesSavesNothing()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var tooLong = Row(12) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

            var result = await ImportAsync(database, Row(11), tooLong);

            result.IsFailure.ShouldBeTrue();
            (await ReadAsync(database)).ShouldBeEmpty();
        }
    }

    private static CompanyExpenseImport Row(int legacyId, bool updated = false) => new(
        legacyId,
        Spent,
        ExpenseCategorySeed.OthersId,
        $"Imported expense {legacyId}",
        250.50m,
        LegacyHolder.Id,
        null,
        updated
            ? new ImportedAttribution(LegacyHolder.Id, LegacyCreated, LegacyHolder.Id, LegacyUpdated)
            : new ImportedAttribution(LegacyHolder.Id, LegacyCreated, null, null));

    // A fresh scope per run, like a tool process that runs the import again. The active scope is registered before persistence, as the tool does.
    private static async Task<Result<CompanyExpenseImportResult>> ImportAsync(CspsDatabase database, params CompanyExpenseImport[] batch) =>
        (await ImportEachInOneScopeAsync(database, batch))[0];

    // Every batch runs in the same scope, so one run could leave tracked rows for the next.
    private static async Task<List<Result<CompanyExpenseImportResult>>> ImportEachInOneScopeAsync(CspsDatabase database, params CompanyExpenseImport[][] batches)
    {
        var provider = BuildProvider(database);
        await using (provider.ConfigureAwait(true))
        {
            var scope = provider.CreateAsyncScope();
            await using (scope.ConfigureAwait(true))
            {
                var handler = scope.ServiceProvider.GetRequiredService<ImportCompanyExpensesHandler>();
                var results = new List<Result<CompanyExpenseImportResult>>();
                foreach (var batch in batches)
                {
                    results.Add(await handler.HandleAsync(batch, TestContext.Current.CancellationToken));
                }

                return results;
            }
        }
    }

    private static ServiceProvider BuildProvider(CspsDatabase database, Action<IServiceCollection>? extra = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IImportStampScope, ActiveScope>();
        services.AddCspsPersistence(database.ConnectionString);
        services.AddCspsExpenses();
        services.AddSingleton<IBusinessCalendar>(new FixedBusinessCalendar(Now));
        services.AddScoped<IUnitOfWork, CspsUnitOfWork>();
        services.AddScoped<ImportCompanyExpensesHandler>();
        extra?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static async Task AddRivalExpenseAsync(CspsDatabase database, int legacyId)
    {
        var rival = CompanyExpense.Import(
            legacyId, Spent, ExpenseCategorySeed.OthersId, $"Rival expense {legacyId}", 99.00m, LegacyHolder.Id, null,
            new ImportedAttribution(LegacyHolder.Id, LegacyCreated, null, null), Now).Value;
        var context = database.CreateContext();
        await using (context.ConfigureAwait(true))
        {
            context.CompanyExpenses.Add(rival);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task<Guid> AddStaffExpenseAsync(CspsDatabase database)
    {
        var expense = CompanyExpense.Create(Spent, ExpenseCategorySeed.OthersId, "Staff made expense", 99.00m, LegacyHolder.Id, null, Spent, Now).Value;
        var context = database.CreateContext();
        await using (context.ConfigureAwait(true))
        {
            context.CompanyExpenses.Add(expense);
            var entry = context.Entry(expense);
            entry.Property(row => row.CreatedById).CurrentValue = LegacyHolder.Id;
            entry.Property(row => row.CreatedAtUtc).CurrentValue = Now;
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        return expense.Id;
    }

    private static async Task<List<CompanyExpense>> ReadAsync(CspsDatabase database)
    {
        var context = database.CreateContext();
        await using (context.ConfigureAwait(true))
        {
            return await context.CompanyExpenses.IgnoreQueryFilters().AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task SoftDeleteAsync(CspsDatabase database, int legacyId)
    {
        var context = database.CreateContext();
        await using (context.ConfigureAwait(true))
        {
            var row = await context.CompanyExpenses.SingleAsync(expense => expense.LegacyId == legacyId, TestContext.Current.CancellationToken);
            row.SoftDelete(LegacyHolder.Id, Now).ShouldBeTrue();
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    private static async Task<int> CountAuditAsync(CspsDatabase database)
    {
        var context = database.CreateContext();
        await using (context.ConfigureAwait(true))
        {
            return await context.AuditLog.CountAsync(TestContext.Current.CancellationToken);
        }
    }

    private sealed class ActiveScope : IImportStampScope
    {
        public bool IsActive => true;
    }

    // Runs the action once, in the moment before the first save reaches the database.
    private sealed class FirstSaveHook(Func<Task> action) : SaveChangesInterceptor
    {
        private bool _fired;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_fired)
            {
                _fired = true;
                await action().ConfigureAwait(false);
            }

            return await base.SavingChangesAsync(eventData, result, cancellationToken).ConfigureAwait(false);
        }
    }
}
