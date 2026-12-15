using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.Infrastructure.IntegrationTests.Persistence;

/// <summary>MIG-03, MIG-10: an imported company expense keeps its legacy id and stamps, and the filtered unique index refuses a repeated legacy id.</summary>
public sealed class CompanyExpenseLegacyIdTests
{
    private static readonly DateOnly Today = new(2026, 10, 25);
    private static readonly DateTimeOffset Now = new(2026, 10, 24, 20, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LegacyCreated = new(2019, 3, 14, 9, 26, 53, 589, TimeSpan.Zero);

    [Fact]
    public async Task AnImportedExpenseSavesWithItsLegacyId()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            await SaveImportAsync(database, 7);

            var reading = database.CreateContext();
            await using (reading)
            {
                var saved = await reading.CompanyExpenses.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
                saved.LegacyId.ShouldBe(7);
                saved.CreatedById.ShouldBe(LegacyHolder.Id);
                saved.CreatedAtUtc.ShouldBe(LegacyCreated);
                saved.UpdatedById.ShouldBeNull();
                saved.UpdatedAtUtc.ShouldBeNull();
            }
        }
    }

    [Fact]
    public async Task ADuplicateLegacyIdIsRefusedByTheDatabase()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            await SaveImportAsync(database, 7);

            await Should.ThrowAsync<DbUpdateException>(() => SaveImportAsync(database, 7));
        }
    }

    [Fact]
    public async Task ANeighbouringLegacyIdSavesNextToIt()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            await SaveImportAsync(database, 7);
            await SaveImportAsync(database, 8);

            var reading = database.CreateContext();
            await using (reading)
            {
                var ids = await reading.CompanyExpenses.AsNoTracking().Select(expense => expense.LegacyId).ToListAsync(TestContext.Current.CancellationToken);
                ids.Order().ShouldBe([7, 8]);
            }
        }
    }

    [Fact]
    public async Task StaffExpensesWithNoLegacyIdSaveSideBySide()
    {
        var database = await CspsDatabase.CreateAsync();
        await using (database)
        {
            var writing = database.CreateContext();
            await using (writing)
            {
                for (var index = 0; index < 3; index++)
                {
                    var created = CompanyExpense.Create(
                        Today, ExpenseCategorySeed.OthersId, $"Staff expense {index}", 100m + index, LegacyHolder.Id, null, Today, Now);
                    created.IsSuccess.ShouldBeTrue();
                    writing.CompanyExpenses.Add(created.Value);
                }

                await writing.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var reading = database.CreateContext();
            await using (reading)
            {
                var saved = await reading.CompanyExpenses.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
                saved.Count.ShouldBe(3);
                saved.ShouldAllBe(expense => expense.LegacyId == null);
            }
        }
    }

    private static async Task SaveImportAsync(CspsDatabase database, int legacyId)
    {
        var attribution = new ImportedAttribution(LegacyHolder.Id, LegacyCreated, null, null);
        var imported = CompanyExpense.Import(
            legacyId, Today, ExpenseCategorySeed.OthersId, $"Imported expense {legacyId}", 250.50m, LegacyHolder.Id, null, attribution, Now);
        imported.IsSuccess.ShouldBeTrue();

        var writing = database.CreateContext();
        await using (writing)
        {
            writing.CompanyExpenses.Add(imported.Value);
            await writing.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }
}
