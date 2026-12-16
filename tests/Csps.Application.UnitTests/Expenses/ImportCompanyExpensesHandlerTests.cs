using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Application.UnitTests.Auth;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Time;
using NSubstitute;

namespace Csps.Application.UnitTests.Expenses;

/// <summary>MIG-04, 16 D-04, D-05: the import handler skips stored legacy ids, refuses a bad batch whole, and saves the rest once in one transaction.</summary>
public sealed class ImportCompanyExpensesHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid PayerId = Guid.Parse("5b8e2c71-4d90-4a3f-8c16-0f7d3a9e6b24");
    private static readonly Guid CategoryId = Guid.Parse("447ad32e-1433-4b70-8786-72e3dc3f9937");
    private static readonly ImportedAttribution Attribution = new(PayerId, new DateTimeOffset(2019, 3, 14, 9, 0, 0, TimeSpan.Zero), null, null);

    [Fact]
    public async Task ANullBatchThrows()
    {
        var harness = new Harness();

        await Should.ThrowAsync<ArgumentNullException>(() => harness.Handler.HandleAsync(null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnEmptyBatchDoesNothingAndOpensNoTransaction()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(0, 0));
        harness.Unit.Commits.ShouldBe(0);
        harness.Unit.Rollbacks.ShouldBe(0);
        harness.Expenses.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ARepeatedLegacyIdInOneBatchIsRefusedBeforeAnyWrite()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([Row(1), Row(2), Row(1)], TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.FieldErrors!.Keys.ShouldBe(["[2].legacyId"]);
        harness.Unit.Commits.ShouldBe(0);
        harness.Unit.Saves.ShouldBe(0);
        harness.Expenses.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ARowThatBreaksARuleSavesNothingOfTheBatch()
    {
        var harness = new Harness();
        var tooLong = Row(2) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

        var result = await harness.Handler.HandleAsync([Row(1), tooLong, Row(3)], TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Error.FieldErrors!.Keys.ShouldBe([ExpenseRules.DescriptionField]);
        harness.Expenses.DidNotReceiveWithAnyArgs().Add(default!);
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task ARowThatIsAlreadyStoredIsSkippedEvenWhenItWouldBreakARule()
    {
        var harness = new Harness(present: [2]);
        var tooLong = Row(2) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

        var result = await harness.Handler.HandleAsync([Row(1), tooLong], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(1, 1));
        harness.Added.Select(static expense => expense.LegacyId).ShouldBe([1]);
        harness.Unit.Saves.ShouldBe(1);
    }

    [Fact]
    public async Task EveryNewRowIsAddedWithItsStampsAndSavedOnceInOneTransaction()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([Row(1), Row(2), Row(3)], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(3, 0));
        harness.Added.Select(static expense => expense.LegacyId).ShouldBe([1, 2, 3]);
        harness.Added.ShouldAllBe(static expense => expense.CarriesImportStamp && expense.CreatedById == PayerId);
        harness.Unit.Saves.ShouldBe(1);
        harness.Unit.Commits.ShouldBe(1);
        await harness.Expenses.Received(1).FindPresentLegacyIdsAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 3 && ids.Contains(1) && ids.Contains(2) && ids.Contains(3)), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AWholeBatchAlreadyStoredSavesNothing()
    {
        var harness = new Harness(present: [1, 2]);

        var result = await harness.Handler.HandleAsync([Row(1), Row(2)], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(0, 2));
        harness.Added.ShouldBeEmpty();
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task AFailedSaveKeepsNoRowAndTheErrorReachesTheCaller()
    {
        var harness = new Harness();
        harness.Unit.ThrowOnSave(new InvalidOperationException("save failed"));

        await Should.ThrowAsync<InvalidOperationException>(() => harness.Handler.HandleAsync([Row(1), Row(2)], TestContext.Current.CancellationToken));

        harness.Unit.Rollbacks.ShouldBe(1);
        harness.Unit.Commits.ShouldBe(0);
    }

    private static CompanyExpenseImport Row(int legacyId) =>
        new(legacyId, new DateOnly(2019, 3, 14), CategoryId, $"Thread {legacyId}", 120.50m, PayerId, null, Attribution);

    private sealed class Harness
    {
        public Harness(int[]? present = null)
        {
            Expenses = Substitute.For<ICompanyExpenses>();
            Expenses.FindPresentLegacyIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult<IReadOnlySet<int>>((present ?? []).ToHashSet()));
            Expenses.When(store => store.Add(Arg.Any<CompanyExpense>())).Do(call => Added.Add(call.Arg<CompanyExpense>()));
            Handler = new ImportCompanyExpensesHandler(Expenses, new FixedCalendar(), Unit);
        }

        public ICompanyExpenses Expenses { get; }

        public FakeUnitOfWork Unit { get; } = new();

        public List<CompanyExpense> Added { get; } = [];

        public ImportCompanyExpensesHandler Handler { get; }
    }

    private sealed class FixedCalendar : IBusinessCalendar
    {
        private static readonly TimeZoneInfo Manila = TimeZoneInfo.CreateCustomTimeZone("Manila", TimeSpan.FromHours(8), "Manila", "Manila");

        public ValueTask<BusinessClock> GetClockAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult(new BusinessClock(Manila, ZoneSource.Stored, Now));
    }
}
