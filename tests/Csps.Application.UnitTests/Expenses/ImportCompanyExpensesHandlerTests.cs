using Csps.Application.Expenses;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Application.Staff;
using Csps.Application.UnitTests.Auth;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.Time;
using NSubstitute;

namespace Csps.Application.UnitTests.Expenses;

/// <summary>
/// MIG-04, 16 D-04, D-05, D-45, D-49: the import handler skips stored legacy ids, checks every category, payer and stamp person
/// before anything is added, refuses a bad batch whole with every bad row named by index and legacy id, and saves the rest once in
/// one transaction.
/// </summary>
public sealed class ImportCompanyExpensesHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid PayerId = Guid.Parse("5b8e2c71-4d90-4a3f-8c16-0f7d3a9e6b24");
    private static readonly Guid CategoryId = Guid.Parse("447ad32e-1433-4b70-8786-72e3dc3f9937");
    private static readonly Guid RetiredCategoryId = Guid.Parse("8e2c5a47-1d93-4b60-a7f4-6c0d9b3e5a12");
    private static readonly Guid UnknownId = Guid.Parse("c0de0b13-72a4-4f58-8c1d-3a5b7e9f0c26");
    private static readonly Guid LeftId = Guid.Parse("d6e90b13-72a4-4f58-8c1d-3a5b7e9f0c26");
    private static readonly Guid UpdaterId = Guid.Parse("2f9a6d10-58b3-4c7e-8a41-d03e7b95c628");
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

    // The refusal order is fixed: an empty row, then a repeated legacy id, then the rules, then the id lookups.
    [Fact]
    public async Task AnEmptyRowIsReportedBeforeARepeatedLegacyId()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([Row(1), null!, Row(1)], TestContext.Current.CancellationToken);

        result.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe(["[1]"]);
        harness.Expenses.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task AnEmptyRowIsReportedBeforeARuleFailureAndTheRuleIsNotChecked()
    {
        var harness = new Harness();
        var tooLong = Row(2) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

        var result = await harness.Handler.HandleAsync([Row(1), null!, tooLong], TestContext.Current.CancellationToken);

        result.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe(["[1]"]);
        harness.Expenses.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ARepeatedLegacyIdIsReportedBeforeARuleFailure()
    {
        var harness = new Harness();
        var tooLong = Row(1) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

        var result = await harness.Handler.HandleAsync([Row(1), tooLong], TestContext.Current.CancellationToken);

        result.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe(["[1].legacyId"]);
        harness.Expenses.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ARowWithARuleFailureAndAnUnknownCategoryReportsOnlyTheRuleAndAsksNothingAboutIt()
    {
        var harness = new Harness();
        var both = Row(2) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1), CategoryId = UnknownId, PaidByUserId = UnknownId };

        var result = await harness.Handler.HandleAsync([both, Row(3) with { PaidByUserId = UnknownId }], TestContext.Current.CancellationToken);

        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.Order(StringComparer.Ordinal).ShouldBe(["[0].description", "[1].paidByUserId"]);
        fields["[0].description"].ShouldBe([$"Legacy expense 2: {ExpenseRules.DescriptionTooLong}"]);
        await harness.Categories.DidNotReceive().GetStateAsync(UnknownId, Arg.Any<CancellationToken>());
        harness.Added.ShouldBeEmpty();
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task ARowThatBreaksARuleSavesNothingOfTheBatch()
    {
        var harness = new Harness();
        var tooLong = Row(2) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

        var result = await harness.Handler.HandleAsync([Row(1), tooLong, Row(3)], TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ExpenseErrors.ValidationCode);
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe(["[1].description"]);
        fields["[1].description"].ShouldBe([$"Legacy expense 2: {ExpenseRules.DescriptionTooLong}"]);
        harness.Expenses.DidNotReceiveWithAnyArgs().Add(default!);
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task EveryBadRowComesBackTogetherWithItsIndexAndLegacyId()
    {
        var harness = new Harness();
        var tooLong = Row(21) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };
        var noAmount = Row(22) with { Amount = 0m };

        var result = await harness.Handler.HandleAsync([Row(20), tooLong, noAmount], TestContext.Current.CancellationToken);

        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe(ExpenseErrors.ValidationCode);
        result.Error.Message.ShouldBe(ExpenseErrors.ValidationMessage);
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.Order(StringComparer.Ordinal).ShouldBe(["[1].description", "[2].amount"]);
        fields["[1].description"].ShouldBe([$"Legacy expense 21: {ExpenseRules.DescriptionTooLong}"]);
        fields["[2].amount"].ShouldBe([$"Legacy expense 22: {ExpenseRules.AmountTooSmall}"]);
        harness.Expenses.DidNotReceiveWithAnyArgs().Add(default!);
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task ANullRowIsA400OnItsIndexNotAnException()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([Row(1), null!, Row(3), null!], TestContext.Current.CancellationToken);

        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe(ExpenseErrors.ValidationCode);
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.Order(StringComparer.Ordinal).ShouldBe(["[1]", "[3]"]);
        fields["[1]"].ShouldBe(["This row is empty."]);
        fields["[3]"].ShouldBe(["This row is empty."]);
        harness.Expenses.ReceivedCalls().ShouldBeEmpty();
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task AnUnknownCategoryIsRefusedOnItsRowAndNothingIsAdded()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([Row(1), Row(2) with { CategoryId = UnknownId }], TestContext.Current.CancellationToken);

        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe(["[1].categoryId"]);
        fields["[1].categoryId"].ShouldBe([$"Legacy expense 2: {ExpenseRules.CategoryRequired}"]);
        result.Error.Code.ShouldBe(ExpenseErrors.ValidationCode);
        harness.Expenses.DidNotReceiveWithAnyArgs().Add(default!);
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task AnUnknownPayerIsRefusedOnItsRowAndNothingIsAdded()
    {
        var harness = new Harness();

        var result = await harness.Handler.HandleAsync([Row(7) with { PaidByUserId = UnknownId }, Row(8)], TestContext.Current.CancellationToken);

        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe(["[0].paidByUserId"]);
        fields["[0].paidByUserId"].ShouldBe([$"Legacy expense 7: {ExpenseRules.PaidByRequired}"]);
        harness.Expenses.DidNotReceiveWithAnyArgs().Add(default!);
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task AStampCreatorOrUpdaterWithNoAccountIsRefusedOnItsRowWithTheApprovedMessage()
    {
        var harness = new Harness();
        var stamp = new ImportedAttribution(UnknownId, Attribution.CreatedAtUtc, UnknownId, Attribution.CreatedAtUtc.AddDays(1));
        var onlyUpdater = new ImportedAttribution(PayerId, Attribution.CreatedAtUtc, UnknownId, Attribution.CreatedAtUtc.AddDays(1));

        var result = await harness.Handler.HandleAsync([Row(1), Row(2) with { Attribution = stamp }, Row(3) with { Attribution = onlyUpdater }], TestContext.Current.CancellationToken);

        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.Order(StringComparer.Ordinal).ShouldBe(["[1].createdById", "[1].updatedById", "[2].updatedById"]);
        fields["[1].createdById"].ShouldBe(["Legacy expense 2: This person has no CSPS account."]);
        fields["[1].updatedById"].ShouldBe(["Legacy expense 2: This person has no CSPS account."]);
        fields["[2].updatedById"].ShouldBe(["Legacy expense 3: This person has no CSPS account."]);
        harness.Expenses.DidNotReceiveWithAnyArgs().Add(default!);
        harness.Unit.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task ARetiredCategoryAndAPersonWhoLeftPass()
    {
        var harness = new Harness();
        var stamp = new ImportedAttribution(LeftId, Attribution.CreatedAtUtc, LeftId, Attribution.CreatedAtUtc);

        var result = await harness.Handler.HandleAsync([Row(1) with { CategoryId = RetiredCategoryId, PaidByUserId = LeftId, Attribution = stamp }], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(1, 0));
    }

    [Fact]
    public async Task TheLegacyHolderPassesWithoutALookup()
    {
        var harness = new Harness();
        var stamp = new ImportedAttribution(LegacyHolder.Id, Attribution.CreatedAtUtc, LegacyHolder.Id, Attribution.CreatedAtUtc);

        var result = await harness.Handler.HandleAsync([Row(1) with { PaidByUserId = LegacyHolder.Id, Attribution = stamp }], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(1, 0));
        await harness.Staff.DidNotReceive().GetStaffStateAsync(LegacyHolder.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EachDistinctIdIsLookedUpOnceAndRowsAlreadyStoredAreNotLookedUp()
    {
        var harness = new Harness(present: [3]);
        var stamp = new ImportedAttribution(PayerId, Attribution.CreatedAtUtc, UpdaterId, Attribution.CreatedAtUtc.AddDays(1));
        var stored = Row(3) with { CategoryId = UnknownId, PaidByUserId = UnknownId };

        var result = await harness.Handler.HandleAsync([Row(1), Row(2) with { Attribution = stamp }, stored], TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new CompanyExpenseImportResult(2, 1));
        await harness.Categories.Received(1).GetStateAsync(CategoryId, Arg.Any<CancellationToken>());
        await harness.Categories.DidNotReceive().GetStateAsync(UnknownId, Arg.Any<CancellationToken>());
        await harness.Staff.Received(1).GetStaffStateAsync(PayerId, Arg.Any<CancellationToken>());
        await harness.Staff.Received(1).GetStaffStateAsync(UpdaterId, Arg.Any<CancellationToken>());
        await harness.Staff.DidNotReceive().GetStaffStateAsync(UnknownId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ARuleFailureDoesNoLookup()
    {
        var harness = new Harness();
        var tooLong = Row(2) with { Description = new string('x', ExpenseRules.DescriptionMaxLength + 1) };

        _ = await harness.Handler.HandleAsync([tooLong], TestContext.Current.CancellationToken);

        harness.Categories.ReceivedCalls().ShouldBeEmpty();
        harness.Staff.ReceivedCalls().ShouldBeEmpty();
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
            Categories = Substitute.For<IExpenseCategories>();
            Categories.GetStateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var id = call.Arg<Guid>();
                ExpenseCategoryState? state = id == CategoryId || id == RetiredCategoryId ? new ExpenseCategoryState(id, "Thread", id == RetiredCategoryId) : null;
                return Task.FromResult(state);
            });
            Staff = Substitute.For<IStaffDirectory>();
            Staff.GetStaffStateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var id = call.Arg<Guid>();
                StaffState? state = id == PayerId || id == UpdaterId
                    ? new StaffState(id, "Mina Mercado", Roles.Manager, true, false, false, true)
                    : id == LeftId ? new StaffState(id, "Dee Dizon", Roles.Admin, false, false, true, true) : null;
                return Task.FromResult(state);
            });
            Handler = new ImportCompanyExpensesHandler(Expenses, Categories, Staff, new FixedCalendar(), Unit);
        }

        public IExpenseCategories Categories { get; }

        public IStaffDirectory Staff { get; }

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
