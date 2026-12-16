using Csps.Domain.Common;
using Csps.Domain.Expenses;

namespace Csps.Domain.UnitTests.Expenses;

/// <summary>
/// MIG-03, MIG-10, P4: the import factory keeps every Create rule except the future-date limit, never cuts text, carries the legacy
/// id and the four stamp values, and marks the row so the stamp seam keeps them. Create stays as it was.
/// </summary>
public sealed class CompanyExpenseImportTests
{
    private const string LegacyIdMessage = "The legacy id must be 1 or more.";

    private static readonly DateOnly Today = new(2026, 10, 25);
    private static readonly DateTimeOffset Now = new(2026, 10, 24, 20, 30, 0, TimeSpan.Zero);
    private static readonly Guid CategoryId = Guid.Parse("447ad32e-1433-4b70-8786-72e3dc3f9937");
    private static readonly Guid PayerId = Guid.Parse("5b8e2c71-4d90-4a3f-8c16-0f7d3a9e6b24");
    private static readonly Guid CreatorId = Guid.Parse("0c4d7a52-91be-4e03-a6f8-3d1b5e9c7a40");
    private static readonly Guid UpdaterId = Guid.Parse("a8e3f1d6-27c0-4b95-9d41-6e0c8b2f5a13");
    private static readonly DateTimeOffset CreatedAt = new(2019, 3, 14, 9, 26, 53, 589, TimeSpan.Zero);
    private static readonly DateTimeOffset UpdatedAt = new(2021, 7, 2, 16, 5, 11, 123, TimeSpan.Zero);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ALegacyIdBelowOneIsRefused(int legacyId)
    {
        ShouldFail(Import(legacyId: legacyId), "legacyId", LegacyIdMessage);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(int.MaxValue)]
    public void ALegacyIdOfOneOrMoreIsKept(int legacyId)
    {
        var result = Import(legacyId: legacyId);

        result.IsSuccess.ShouldBeTrue();
        result.Value.LegacyId.ShouldBe(legacyId);
    }

    [Fact]
    public void ADateFarInTheFutureIsAcceptedByImportButRefusedByCreate()
    {
        var date = Today.AddDays(400);

        var imported = Import(date: date);
        var created = CompanyExpense.Create(date, CategoryId, "Thread", 10m, PayerId, null, Today, Now);

        imported.IsSuccess.ShouldBeTrue();
        imported.Value.ExpenseDate.ShouldBe(date);
        created.IsFailure.ShouldBeTrue();
        created.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe([ExpenseRules.DateField]);
    }

    [Fact]
    public void APastDateIsKept()
    {
        var date = new DateOnly(2008, 1, 31);

        Import(date: date).Value.ExpenseDate.ShouldBe(date);
    }

    [Fact]
    public void ADescriptionOfExactlyTwoHundredCharactersIsKeptWhole()
    {
        var description = new string('d', 200);

        var result = Import(description: description);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Description.ShouldBe(description);
    }

    [Fact]
    public void ADescriptionOfTwoHundredAndOneCharactersIsRefusedNotCut()
    {
        ShouldFail(Import(description: new string('d', 201)), ExpenseRules.DescriptionField, ExpenseRules.DescriptionTooLong);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ABlankDescriptionIsRefused(string description)
    {
        ShouldFail(Import(description: description), ExpenseRules.DescriptionField, ExpenseRules.DescriptionRequired);
    }

    [Fact]
    public void NotesOfOneThousandAndOneCharactersAreRefusedNotCut()
    {
        ShouldFail(Import(notes: new string('n', 1001)), ExpenseRules.NotesField, ExpenseRules.NotesTooLong);
    }

    [Fact]
    public void NotesOfExactlyOneThousandCharactersAreKeptWhole()
    {
        var notes = new string('n', 1000);

        Import(notes: notes).Value.Notes.ShouldBe(notes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyNotesAreStoredAsNone(string? notes)
    {
        Import(notes: notes).Value.Notes.ShouldBeNull();
    }

    [Fact]
    public void TextIsTrimmedAtTheEdgesOnly()
    {
        var result = Import(description: "  Thread  and needles  ", notes: "  two  lines  ");

        result.Value.Description.ShouldBe("Thread  and needles");
        result.Value.Notes.ShouldBe("two  lines");
    }

    [Fact]
    public void NonAsciiTextAndThePesoSignComeBackExactlyAsGiven()
    {
        const string Text = "Niño pagó ₱500 por seda";

        var result = Import(description: $"  {Text}  ", notes: $" {Text} ");

        result.Value.Description.ShouldBe(Text);
        result.Value.Notes.ShouldBe(Text);
    }

    [Theory]
    [InlineData("0.00")]
    [InlineData("-1.00")]
    public void AnAmountOfZeroOrLessIsRefused(string text)
    {
        ShouldFail(Import(amount: Parse(text)), ExpenseRules.AmountField, ExpenseRules.AmountTooSmall);
    }

    [Fact]
    public void AnAmountWithMoreThanTwoDecimalsIsRefusedNotRounded()
    {
        ShouldFail(Import(amount: 0.001m), ExpenseRules.AmountField, ExpenseRules.AmountDecimals);
        ShouldFail(Import(amount: 1234.505m), ExpenseRules.AmountField, ExpenseRules.AmountDecimals);
    }

    [Fact]
    public void AnAmountOverTheCapIsRefusedAndTheCapItselfIsKept()
    {
        ShouldFail(Import(amount: 1_000_000.01m), ExpenseRules.AmountField, ExpenseRules.AmountTooLarge);
        Import(amount: 1_000_000.00m).Value.Amount.ShouldBe(1_000_000.00m);
    }

    [Fact]
    public void AnAmountKeepsItsExactTwoDecimals()
    {
        Import(amount: 1234.50m).Value.Amount.ShouldBe(1234.50m);
        Import(amount: 0.01m).Value.Amount.ShouldBe(0.01m);
    }

    [Fact]
    public void AMissingCategoryOrPayerIsRefused()
    {
        ShouldFail(Import(categoryId: Guid.Empty), ExpenseRules.CategoryField, ExpenseRules.CategoryRequired);
        ShouldFail(Import(paidByUserId: Guid.Empty), ExpenseRules.PaidByField, ExpenseRules.PaidByRequired);
    }

    [Fact]
    public void ACreatorOfNobodyIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(Guid.Empty, CreatedAt, null, null));

        ShouldFailAttribution(result, ImportedAttribution.CreatedByField, ImportedAttribution.CreatorRequired);
    }

    [Fact]
    public void AnUpdaterWithNoUpdateTimeIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(CreatorId, CreatedAt, UpdaterId, null));

        ShouldFailAttribution(result, ImportedAttribution.UpdatedAtField, ImportedAttribution.UpdateTimeRequired);
    }

    [Fact]
    public void ADefaultCreatedTimeIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(CreatorId, default, null, null));

        ShouldFailAttribution(result, ImportedAttribution.CreatedAtField, ImportedAttribution.CreatedAtRequired);
    }

    [Fact]
    public void AnUpdateTimeWithNoUpdaterIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(CreatorId, CreatedAt, null, UpdatedAt));

        ShouldFailAttribution(result, ImportedAttribution.UpdatedByField, ImportedAttribution.UpdaterRequired);
    }

    [Fact]
    public void AnAllZeroUpdaterIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(CreatorId, CreatedAt, Guid.Empty, UpdatedAt));

        ShouldFailAttribution(result, ImportedAttribution.UpdatedByField, ImportedAttribution.UpdaterRequired);
    }

    [Fact]
    public void AnUpdateOneMillisecondBeforeTheCreationIsRefusedAndTheSameInstantIsAccepted()
    {
        var before = Import(attribution: new ImportedAttribution(CreatorId, CreatedAt, UpdaterId, CreatedAt.AddMilliseconds(-1)));
        var same = Import(attribution: new ImportedAttribution(CreatorId, CreatedAt, UpdaterId, CreatedAt));

        ShouldFailAttribution(before, ImportedAttribution.UpdatedAtField, ImportedAttribution.UpdateBeforeCreation);
        same.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void ANullAttributionIsAProgrammingError()
    {
        Should.Throw<ArgumentNullException>(
            () => CompanyExpense.Import(7, Today, CategoryId, "Thread", 10m, PayerId, null, null!, Now));
    }

    [Fact]
    public void TheFourStampValuesAreCarriedExactlyIncludingMillisecondsAsUtc()
    {
        var result = Import(attribution: new ImportedAttribution(CreatorId, CreatedAt, UpdaterId, UpdatedAt));

        var expense = result.Value;
        expense.CreatedById.ShouldBe(CreatorId);
        expense.CreatedAtUtc.ShouldBe(CreatedAt);
        expense.CreatedAtUtc.Millisecond.ShouldBe(589);
        expense.UpdatedById.ShouldBe(UpdaterId);
        expense.UpdatedAtUtc.ShouldBe(UpdatedAt);
        expense.UpdatedAtUtc!.Value.Millisecond.ShouldBe(123);
    }

    [Fact]
    public void ATimeWithAnOffsetIsStoredAsTheSameInstantInUtc()
    {
        var local = new DateTimeOffset(2019, 3, 14, 17, 26, 53, 589, TimeSpan.FromHours(8));

        var expense = Import(attribution: new ImportedAttribution(CreatorId, local, UpdaterId, local.AddDays(1))).Value;

        expense.CreatedAtUtc.ShouldBe(local);
        expense.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        expense.UpdatedAtUtc!.Value.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void ANeverUpdatedRecordHasNoUpdaterAndNoUpdateTime()
    {
        var expense = Import().Value;

        expense.UpdatedById.ShouldBeNull();
        expense.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void AnImportedExpenseCarriesTheMarkerAndIsNotDeleted()
    {
        var expense = Import().Value;

        expense.CarriesImportStamp.ShouldBeTrue();
        expense.IsDeleted.ShouldBeFalse();
        expense.RowVersion.ShouldBeEmpty();
        expense.Id.Version.ShouldBe(7);
    }

    [Fact]
    public void ACreatedExpenseHasNoLegacyIdAndNoMarker()
    {
        var expense = CompanyExpense.Create(Today, CategoryId, "Thread", 10m, PayerId, null, Today, Now).Value;

        expense.LegacyId.ShouldBeNull();
        expense.CarriesImportStamp.ShouldBeFalse();
        expense.CreatedById.ShouldBeNull();
        expense.UpdatedById.ShouldBeNull();
    }

    private static decimal Parse(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    private static Result<CompanyExpense> Import(
        int legacyId = 7,
        DateOnly? date = null,
        Guid? categoryId = null,
        string description = "Thread and needles",
        decimal amount = 640.00m,
        Guid? paidByUserId = null,
        string? notes = null,
        ImportedAttribution? attribution = null) =>
        CompanyExpense.Import(
            legacyId,
            date ?? Today,
            categoryId ?? CategoryId,
            description,
            amount,
            paidByUserId ?? PayerId,
            notes,
            attribution ?? new ImportedAttribution(CreatorId, CreatedAt, null, null),
            Now);

    private static void ShouldFail(Result<CompanyExpense> result, string field, string message)
    {
        result.IsFailure.ShouldBeTrue();
        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe(ExpenseRules.InvalidCode);
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe([field]);
        fields[field].ShouldBe([message]);
    }

    private static void ShouldFailAttribution(Result<CompanyExpense> result, string field, string message)
    {
        result.IsFailure.ShouldBeTrue();
        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe(ImportedAttribution.InvalidCode);
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe([field]);
        fields[field].ShouldBe([message]);
    }
}
