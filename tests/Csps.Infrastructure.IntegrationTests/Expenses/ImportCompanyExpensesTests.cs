using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Infrastructure.Expenses;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.Infrastructure.IntegrationTests.Expenses;

/// <summary>MIG-04, MIG-10, 16 D-04, D-05, D-29: company expenses import in one batch with their legacy stamps, a re-run saves nothing new, and no audit entry is written.</summary>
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
    public async Task AStampUserThatDoesNotExistFailsTheSaveAndNothingOfTheBatchIsKept()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database.ConfigureAwait(true))
        {
            var unknown = Row(12) with { Attribution = new ImportedAttribution(Guid.NewGuid(), LegacyCreated, null, null) };

            await Should.ThrowAsync<DbUpdateException>(() => ImportAsync(database, Row(11), unknown));

            (await ReadAsync(database)).ShouldBeEmpty();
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
    private static async Task<Result<CompanyExpenseImportResult>> ImportAsync(CspsDatabase database, params CompanyExpenseImport[] batch)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IImportStampScope, ActiveScope>();
        services.AddCspsPersistence(database.ConnectionString);
        services.AddCspsExpenses();
        services.AddSingleton<IBusinessCalendar>(new FixedBusinessCalendar(Now));
        services.AddScoped<IUnitOfWork, CspsUnitOfWork>();
        services.AddScoped<ImportCompanyExpensesHandler>();
        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(true))
        {
            var scope = provider.CreateAsyncScope();
            await using (scope.ConfigureAwait(true))
            {
                var handler = scope.ServiceProvider.GetRequiredService<ImportCompanyExpensesHandler>();
                return await handler.HandleAsync(batch, TestContext.Current.CancellationToken);
            }
        }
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
}
