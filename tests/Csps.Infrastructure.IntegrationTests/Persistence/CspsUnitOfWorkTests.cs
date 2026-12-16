using System.Security.Cryptography;
using Csps.Application.Common;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Infrastructure.Idempotency;
using Csps.Infrastructure.Persistence;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.Infrastructure.IntegrationTests.Persistence;

/// <summary>
/// SEC-07, AUTH-09: inside an outer transaction (the idempotency gate's), each <c>InTransactionAsync</c> attempt runs in
/// its own savepoint, so a failed attempt leaves nothing behind and a retry starts clean.
/// </summary>
public sealed class CspsUnitOfWorkTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AFailedAttemptInsideAnOuterTransactionRollsBackEverythingItWrote()
    {
        var keyA = Guid.NewGuid();
        var keyB = Guid.NewGuid();
        await using var context = database.CreateContext();
        var unitOfWork = new CspsUnitOfWork(context);
        var original = await ReadContactPhoneAsync(database);
        var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await using (transaction)
        {
            await Should.ThrowAsync<ConcurrencyConflictException>(() => unitOfWork.InTransactionAsync<int>(
                async cancellationToken =>
                {
                    var settings = await context.SiteSettings.SingleAsync(cancellationToken);
                    context.IdempotencyRecords.Add(NewRecord(keyA));
                    await unitOfWork.SaveChangesAsync(cancellationToken);

                    // A competing write on the same connection moves the row version under the tracked entity.
                    await context.SiteSettings.ExecuteUpdateAsync(set => set.SetProperty(s => s.ContactPhone, "changed by the attempt"), cancellationToken);
                    context.Entry(settings).Property(s => s.BusinessName).CurrentValue = "Lost the race";
                    return await unitOfWork.SaveChangesAsync(cancellationToken);
                },
                TestContext.Current.CancellationToken));

            (await context.IdempotencyRecords.AsNoTracking().AnyAsync(r => r.Key == keyA, TestContext.Current.CancellationToken)).ShouldBeFalse();
            (await context.SiteSettings.AsNoTracking().Select(s => s.ContactPhone).SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(original);

            await unitOfWork.InTransactionAsync(
                async cancellationToken =>
                {
                    context.IdempotencyRecords.Add(NewRecord(keyB));
                    return await unitOfWork.SaveChangesAsync(cancellationToken);
                },
                TestContext.Current.CancellationToken);

            await transaction.CommitAsync(TestContext.Current.CancellationToken);
        }

        await using var fresh = database.CreateContext();
        (await fresh.IdempotencyRecords.AsNoTracking().AnyAsync(r => r.Key == keyA, TestContext.Current.CancellationToken)).ShouldBeFalse();
        (await fresh.IdempotencyRecords.AsNoTracking().AnyAsync(r => r.Key == keyB, TestContext.Current.CancellationToken)).ShouldBeTrue();
    }

    [Fact]
    public async Task NestedAttemptsRollBackIndependently()
    {
        var keyMiddle = Guid.NewGuid();
        var keyInner = Guid.NewGuid();
        await using var context = database.CreateContext();
        var unitOfWork = new CspsUnitOfWork(context);
        var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await using (transaction)
        {
            await unitOfWork.InTransactionAsync(
                async cancellationToken =>
                {
                    context.IdempotencyRecords.Add(NewRecord(keyMiddle));
                    await unitOfWork.SaveChangesAsync(cancellationToken);

                    try
                    {
                        await unitOfWork.InTransactionAsync<int>(
                            async innerToken =>
                            {
                                context.IdempotencyRecords.Add(NewRecord(keyInner));
                                await unitOfWork.SaveChangesAsync(innerToken);
                                throw new InvalidOperationException("The inner attempt failed.");
                            },
                            cancellationToken);
                    }
                    catch (InvalidOperationException)
                    {
                        // The middle attempt carries on after the inner one is undone.
                    }

                    return 0;
                },
                TestContext.Current.CancellationToken);

            await transaction.CommitAsync(TestContext.Current.CancellationToken);
        }

        await using var fresh = database.CreateContext();
        (await fresh.IdempotencyRecords.AsNoTracking().AnyAsync(r => r.Key == keyMiddle, TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await fresh.IdempotencyRecords.AsNoTracking().AnyAsync(r => r.Key == keyInner, TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task ADeadlockVictimIsALostRaceAndTheOtherSaveGoesThrough()
    {
        var firstId = await SaveCategoryAsync($"Dead A {Guid.NewGuid():N}"[..24]);
        var secondId = await SaveCategoryAsync($"Dead B {Guid.NewGuid():N}"[..24]);
        await using var contextOne = database.CreateContext();
        await using var contextTwo = database.CreateContext();
        var oneFirst = await contextOne.ExpenseCategories.SingleAsync(row => row.Id == firstId, TestContext.Current.CancellationToken);
        var oneSecond = await contextOne.ExpenseCategories.SingleAsync(row => row.Id == secondId, TestContext.Current.CancellationToken);
        var twoFirst = await contextTwo.ExpenseCategories.SingleAsync(row => row.Id == firstId, TestContext.Current.CancellationToken);
        var twoSecond = await contextTwo.ExpenseCategories.SingleAsync(row => row.Id == secondId, TestContext.Current.CancellationToken);
        var unitOne = new CspsUnitOfWork(contextOne);
        var unitTwo = new CspsUnitOfWork(contextTwo);
        var transactionOne = await contextOne.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        var transactionTwo = await contextTwo.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await using (transactionOne)
        await using (transactionTwo)
        {
            // Each transaction locks one row, then reaches for the other one's row.
            oneFirst.Rename($"Dead A1 {Guid.NewGuid():N}"[..24]).IsSuccess.ShouldBeTrue();
            await unitOne.SaveChangesAsync(TestContext.Current.CancellationToken);
            twoSecond.Rename($"Dead B1 {Guid.NewGuid():N}"[..24]).IsSuccess.ShouldBeTrue();
            await unitTwo.SaveChangesAsync(TestContext.Current.CancellationToken);

            oneSecond.Rename($"Dead B2 {Guid.NewGuid():N}"[..24]).IsSuccess.ShouldBeTrue();
            twoFirst.Rename($"Dead A2 {Guid.NewGuid():N}"[..24]).IsSuccess.ShouldBeTrue();
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            limit.CancelAfter(TimeSpan.FromSeconds(60));
            var outcomes = await Task.WhenAll(
                CaptureAsync(() => unitOne.SaveChangesAsync(limit.Token)),
                CaptureAsync(() => unitTwo.SaveChangesAsync(limit.Token)));

            outcomes.Count(static outcome => outcome is ConcurrencyConflictException).ShouldBe(1, string.Join(" | ", outcomes.Select(static outcome => outcome?.GetType().Name ?? "saved")));
            outcomes.Count(static outcome => outcome is null).ShouldBe(1);
        }
    }

    [Fact]
    public async Task AnUntranslatedSaveFailureLeavesTheChangeTrackerEmptySoTheNextSaveStoresOnlyItsOwnRows()
    {
        var day = new DateOnly(2026, 10, 15);
        var bad = NewExpense($"Bad payer {Guid.NewGuid():N}", Guid.NewGuid(), day);
        var good = NewExpense($"Good payer {Guid.NewGuid():N}", LegacyHolder.Id, day);
        await using var context = database.CreateContext();
        var unitOfWork = new CspsUnitOfWork(context);
        Track(context, bad);

        await Should.ThrowAsync<DbUpdateException>(() => unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken));

        context.ChangeTracker.Entries().ShouldBeEmpty();
        Track(context, good);
        await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        await using var fresh = database.CreateContext();
        var stored = await fresh.CompanyExpenses.IgnoreQueryFilters().AsNoTracking()
            .Where(row => row.Id == bad.Id || row.Id == good.Id)
            .Select(row => row.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        stored.ShouldBe([good.Id]);
    }

    [Fact]
    public async Task ACancelledSaveLeavesTheChangeTrackerEmptyAndTheNextSaveStoresOnlyItsOwnRows()
    {
        var day = new DateOnly(2026, 10, 15);
        var cancelledRow = NewExpense($"Cancelled {Guid.NewGuid():N}", LegacyHolder.Id, day);
        var good = NewExpense($"Good {Guid.NewGuid():N}", LegacyHolder.Id, day);
        await using var context = database.CreateContext();
        var unitOfWork = new CspsUnitOfWork(context);
        Track(context, cancelledRow);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => unitOfWork.SaveChangesAsync(cancelled.Token));

        context.ChangeTracker.Entries().ShouldBeEmpty();
        Track(context, good);
        await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        await AssertStoredOnlyAsync(good.Id, cancelledRow.Id);
    }

    [Fact]
    public async Task AnImportRefusalLeavesTheChangeTrackerEmptyAndTheNextSaveStoresOnlyItsOwnRows()
    {
        var day = new DateOnly(2026, 10, 15);
        var refused = NewImportedExpense(day);
        var good = NewExpense($"Good {Guid.NewGuid():N}", LegacyHolder.Id, day);
        var stamp = new RecordStampInterceptor(new NoCurrentActor(), TimeProvider.System, new NoImportStampScope());
        await using var context = database.CreateContext(stamp);
        var unitOfWork = new CspsUnitOfWork(context);
        context.CompanyExpenses.Add(refused);

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken));

        thrown.Message.ShouldBe("An imported record was saved outside an import.");
        context.ChangeTracker.Entries().ShouldBeEmpty();
        context.CompanyExpenses.Add(good);
        await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        await AssertStoredOnlyAsync(good.Id, refused.Id);
    }

    private async Task AssertStoredOnlyAsync(Guid expectedId, Guid missingId)
    {
        await using var fresh = database.CreateContext();
        var stored = await fresh.CompanyExpenses.IgnoreQueryFilters().AsNoTracking()
            .Where(row => row.Id == expectedId || row.Id == missingId)
            .Select(row => row.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        stored.ShouldBe([expectedId]);
    }

    private static CompanyExpense NewImportedExpense(DateOnly day)
    {
        var attribution = new ImportedAttribution(LegacyHolder.Id, Now, null, null);
        var imported = CompanyExpense.Import(
            RandomNumberGenerator.GetInt32(1, int.MaxValue), day, ExpenseCategorySeed.OthersId, "Imported expense", 10.00m, LegacyHolder.Id, null, attribution, Now);
        imported.IsSuccess.ShouldBeTrue();
        return imported.Value;
    }

    private static CompanyExpense NewExpense(string description, Guid paidBy, DateOnly day) =>
        CompanyExpense.Create(day, ExpenseCategorySeed.OthersId, description, 10.00m, paidBy, null, day, Now).Value;

    // The test context has no stamp interceptor, so the recorder is set by hand.
    private static void Track(CspsDbContext context, CompanyExpense expense)
    {
        context.CompanyExpenses.Add(expense);
        var entry = context.Entry(expense);
        entry.Property(row => row.CreatedById).CurrentValue = LegacyHolder.Id;
        entry.Property(row => row.CreatedAtUtc).CurrentValue = Now;
    }

    private static async Task<Exception?> CaptureAsync(Func<Task<int>> save)
    {
        try
        {
            await save();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    private async Task<Guid> SaveCategoryAsync(string name)
    {
        var category = ExpenseCategory.Create(name, CategoryTones.Info, Now).Value;
        await using var context = database.CreateContext();
        context.ExpenseCategories.Add(category);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return category.Id;
    }

    private static async Task<string> ReadContactPhoneAsync(CspsDatabase database)
    {
        await using var context = database.CreateContext();
        return await context.SiteSettings.AsNoTracking().Select(s => s.ContactPhone).SingleAsync(TestContext.Current.CancellationToken);
    }

    private static IdempotencyRecord NewRecord(Guid key) =>
        IdempotencyRecord.Create(key, null, "POST /api/v1/test", new byte[32], 200, null, null, null, Now);
}
