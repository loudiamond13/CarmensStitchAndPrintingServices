using Csps.Domain.Common;
using Csps.Domain.Identity;
using Csps.Domain.Money;

namespace Csps.Domain.UnitTests.Money;

/// <summary>P4 (15 D-49): the transfer import factory keeps the rule that the two sides differ, skips the balance, active and future-date checks, and carries the import stamp.</summary>
public sealed class MoneyTransferImportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CreatedAt = new(2019, 3, 14, 9, 26, 53, 589, TimeSpan.Zero);
    private static readonly DateTimeOffset UpdatedAt = new(2021, 7, 2, 16, 5, 11, 123, TimeSpan.Zero);
    private static readonly DateOnly Date = new(2019, 3, 14);
    private static readonly Guid Sender = Guid.Parse("c0a1b2c3-0001-4000-8000-000000000001");
    private static readonly Guid Recipient = Guid.Parse("c0a1b2c3-0002-4000-8000-000000000002");
    private static readonly Guid Updater = Guid.Parse("c0a1b2c3-0003-4000-8000-000000000003");

    [Fact]
    public void TwoDifferentPeopleImportWithTheFourStampValuesAndTheMarker()
    {
        var attribution = new ImportedAttribution(Sender, CreatedAt, Updater, UpdatedAt);

        var result = Import(attribution: attribution, note: "  Cash for the fabric run  ");

        result.IsSuccess.ShouldBeTrue();
        var transfer = result.Value;
        transfer.FromUserId.ShouldBe(Sender);
        transfer.ToUserId.ShouldBe(Recipient);
        transfer.Amount.ShouldBe(2000.00m);
        transfer.TransferDate.ShouldBe(Date);
        transfer.Note.ShouldBe("Cash for the fabric run");
        transfer.IsHandover.ShouldBeFalse();
        transfer.IsDeleted.ShouldBeFalse();
        transfer.CreatedById.ShouldBe(Sender);
        transfer.CreatedAtUtc.ShouldBe(CreatedAt);
        transfer.UpdatedById.ShouldBe(Updater);
        transfer.UpdatedAtUtc.ShouldBe(UpdatedAt);
        transfer.CarriesImportStamp.ShouldBeTrue();
        transfer.Id.Version.ShouldBe(7);
        transfer.RowVersion.ShouldBeEmpty();
    }

    [Fact]
    public void AnImportWithNoUpdaterLeavesTheUpdateStampsEmpty()
    {
        var transfer = Import().Value;

        transfer.UpdatedById.ShouldBeNull();
        transfer.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void StampTimesAreKeptInUtc()
    {
        var local = new DateTimeOffset(2019, 3, 14, 17, 26, 53, TimeSpan.FromHours(8));

        var transfer = Import(attribution: new ImportedAttribution(Sender, local, Updater, local.AddDays(1))).Value;

        transfer.CreatedAtUtc.Offset.ShouldBe(TimeSpan.Zero);
        transfer.CreatedAtUtc.ShouldBe(local);
        transfer.UpdatedAtUtc!.Value.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void ATransferMadeByRecordDoesNotCarryTheMarker()
    {
        var carmen = new MoneyParty(Sender, "Carmen Reyes", MoneyPartyStatus.Active, 8450.00m);
        var liza = new MoneyParty(Recipient, "Liza Mercado", MoneyPartyStatus.Active, 100.00m);

        var recorded = MoneyTransfer.Record(carmen, liza, 10m, new DateOnly(2026, 11, 5), null, callerIsManager: false, new DateOnly(2026, 11, 5), Now);

        recorded.Value.CarriesImportStamp.ShouldBeFalse();
    }

    [Fact]
    public void TheSamePersonOnBothSidesIsRefusedAsSelf()
    {
        ShouldFail(Import(to: Sender), "toUserId", MoneyRules.ToSelf);
    }

    [Fact]
    public void TheLegacyHolderOnBothSidesIsRefusedAsSelf()
    {
        ShouldFail(Import(from: LegacyHolder.Id, to: LegacyHolder.Id), "toUserId", MoneyRules.ToSelf);
    }

    [Fact]
    public void AMissingRecipientIsRefused()
    {
        ShouldFail(Import(to: Guid.Empty), "toUserId", MoneyRules.ToRequired);
    }

    [Fact]
    public void AMissingSenderIsRefused()
    {
        ShouldFail(Import(from: Guid.Empty), "fromUserId", MoneyRules.FromRequired);
    }

    [Fact]
    public void ADateMoreThanThirtyDaysAheadIsAccepted()
    {
        var result = Import(date: new DateOnly(2099, 1, 1));

        result.IsSuccess.ShouldBeTrue();
        result.Value.TransferDate.ShouldBe(new DateOnly(2099, 1, 1));
    }

    [Fact]
    public void AnAmountLargerThanAnyBalanceIsAccepted()
    {
        Import(amount: 99_999_999.99m).IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0.00)]
    [InlineData(-5.00)]
    public void AnAmountOfZeroOrLessIsRefused(double amount)
    {
        ShouldFail(Import(amount: (decimal)amount), "amount", MoneyRules.AmountTooSmall);
    }

    [Fact]
    public void AnAmountWithMoreThanTwoDecimalsIsRefused()
    {
        ShouldFail(Import(amount: 10.005m), "amount", MoneyRules.AmountDecimals);
    }

    [Fact]
    public void ANoteOfTwoHundredCharactersIsAcceptedAndTwoHundredAndOneIsRefused()
    {
        Import(note: new string('n', MoneyRules.NoteMaxLength)).IsSuccess.ShouldBeTrue();
        ShouldFail(Import(note: new string('n', MoneyRules.NoteMaxLength + 1)), "note", MoneyRules.NoteTooLong);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ABlankNoteBecomesNull(string? note)
    {
        Import(note: note).Value.Note.ShouldBeNull();
    }

    [Fact]
    public void AnAttributionWithNoCreatorIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(Guid.Empty, CreatedAt, null, null));

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ImportedAttribution.InvalidCode);
        result.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe([ImportedAttribution.CreatedByField]);
    }

    [Fact]
    public void ADefaultCreatedTimeIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(Sender, default, null, null));

        ShouldFailAttribution(result, ImportedAttribution.CreatedAtField, ImportedAttribution.CreatedAtRequired);
    }

    [Fact]
    public void AnUpdateTimeWithNoUpdaterIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(Sender, CreatedAt, null, UpdatedAt));

        ShouldFailAttribution(result, ImportedAttribution.UpdatedByField, ImportedAttribution.UpdaterRequired);
    }

    [Fact]
    public void AnAllZeroUpdaterIsRefused()
    {
        var result = Import(attribution: new ImportedAttribution(Sender, CreatedAt, Guid.Empty, UpdatedAt));

        ShouldFailAttribution(result, ImportedAttribution.UpdatedByField, ImportedAttribution.UpdaterRequired);
    }

    [Fact]
    public void AnUpdateOneMillisecondBeforeTheCreationIsRefusedAndTheSameInstantIsAccepted()
    {
        var before = Import(attribution: new ImportedAttribution(Sender, CreatedAt, Updater, CreatedAt.AddMilliseconds(-1)));
        var same = Import(attribution: new ImportedAttribution(Sender, CreatedAt, Updater, CreatedAt));

        ShouldFailAttribution(before, ImportedAttribution.UpdatedAtField, ImportedAttribution.UpdateBeforeCreation);
        same.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void ANullAttributionThrows()
    {
        Should.Throw<ArgumentNullException>(() => MoneyTransfer.Import(Sender, Recipient, 10m, Date, null, null!, Now));
    }

    private static Result<MoneyTransfer> Import(
        Guid? from = null,
        Guid? to = null,
        decimal amount = 2000.00m,
        DateOnly? date = null,
        string? note = null,
        ImportedAttribution? attribution = null) =>
        MoneyTransfer.Import(
            from ?? Sender,
            to ?? Recipient,
            amount,
            date ?? Date,
            note,
            attribution ?? new ImportedAttribution(Sender, CreatedAt, null, null),
            Now);

    private static void ShouldFail(Result<MoneyTransfer> result, string field, string message)
    {
        result.IsFailure.ShouldBeTrue();
        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe(MoneyRules.InvalidCode);
        result.Error.FieldErrors.ShouldNotBeNull().Keys.ShouldBe([field]);
        result.Error.FieldErrors[field].ShouldBe([message]);
    }

    private static void ShouldFailAttribution(Result<MoneyTransfer> result, string field, string message)
    {
        result.IsFailure.ShouldBeTrue();
        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe(ImportedAttribution.InvalidCode);
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe([field]);
        fields[field].ShouldBe([message]);
    }
}
