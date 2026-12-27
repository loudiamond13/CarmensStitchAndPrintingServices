using Csps.Domain.Common;
using Csps.Legacy.Shared.Mapping;
using Csps.LegacyMigration.Planning;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-36, D-38: the match says whether none, all or some of the old money transfers are in the target. Made-up rows only.</summary>
public sealed class TransferPresenceTests
{
    private static readonly Guid Ana = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid Ben = Guid.Parse("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid Other = Guid.Parse("00000000-0000-0000-0000-00000000000c");
    private static readonly DateTimeOffset OldTime = new(2025, 5, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = new(2025, 6, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly MoneyTransferImport First = new(1, Ana, Ben, 10m, new DateOnly(2025, 5, 1), new ImportedAttribution(Ana, OldTime, Ben, OldTime.AddDays(1)));
    private static readonly MoneyTransferImport Second = new(2, Ben, Ana, 20.5m, new DateOnly(2025, 5, 2), new ImportedAttribution(Ben, OldTime.AddDays(1), null, null));

    [Fact]
    public void APlanWithNoTransferHasNothingLeftToImport() =>
        TransferPresence.Of([], [Twin(First)]).ShouldBe(TransferState.All);

    [Fact]
    public void AnEmptyTargetHoldsNone() =>
        TransferPresence.Of([First, Second], []).ShouldBe(TransferState.None);

    [Fact]
    public void ATransferStaffMadeWithTheSameValuesAtItsOwnTimeDoesNotCount()
    {
        var made = Twin(First) with { CreatedAtUtc = Later };

        TransferPresence.Of([First], [made]).ShouldBe(TransferState.None);
        TransferPresence.Of([First], [made with { IsDeleted = true }]).ShouldBe(TransferState.None);
        TransferPresence.Of([First], [Twin(First), made]).ShouldBe(TransferState.All);
    }

    [Fact]
    public void EveryTransferWithItsExactTwinIsAll()
    {
        TransferPresence.Of([First, Second], [Twin(Second), Twin(First)]).ShouldBe(TransferState.All);
        TransferPresence.Of([First], [Twin(First) with { Amount = 10.00m, CreatedAtUtc = OldTime.ToOffset(TimeSpan.FromHours(8)) }]).ShouldBe(TransferState.All);
    }

    [Fact]
    public void AMissingTwinIsSome()
    {
        TransferPresence.Of([First, Second], [Twin(First)]).ShouldBe(TransferState.Some);
        TransferPresence.Of([First, Second], [Twin(Second) with { IsDeleted = true }]).ShouldBe(TransferState.Some);
    }

    [Fact]
    public void TwoOldRowsWithTheSameValuesNeedTwoTwins()
    {
        var same = First with { LegacyId = 3 };

        TransferPresence.Of([First, same], [Twin(First)]).ShouldBe(TransferState.Some);
        TransferPresence.Of([First, same], [Twin(First), Twin(First)]).ShouldBe(TransferState.All);
        TransferPresence.Of([First, same], [Twin(First), Deleted(First)]).ShouldBe(TransferState.All);
        TransferPresence.Of([First, same], [Twin(First), Twin(First), Twin(First)]).ShouldBe(TransferState.Some);
    }

    [Fact]
    public void ATransferThatIsThereTwiceIsSome()
    {
        TransferPresence.Of([First, Second], [Twin(First), Twin(Second), Twin(Second)]).ShouldBe(TransferState.Some);
        TransferPresence.Of([First, Second], [Twin(First), Twin(Second), Deleted(Second)]).ShouldBe(TransferState.Some);
        TransferPresence.Of([First, Second], [Twin(First), Twin(First)]).ShouldBe(TransferState.Some);
    }

    [Theory]
    [InlineData("from")]
    [InlineData("to")]
    [InlineData("amount")]
    [InlineData("date")]
    [InlineData("note")]
    [InlineData("hand-over")]
    [InlineData("creator")]
    [InlineData("updater")]
    [InlineData("updated time")]
    public void ATwinWithOneChangedValueIsSome(string field)
    {
        TransferPresence.Of([First], [Changed(Twin(First), field)]).ShouldBe(TransferState.Some);
        TransferPresence.Of([First, Second], [Changed(Twin(First), field), Twin(Second)]).ShouldBe(TransferState.Some);
    }

    [Fact]
    public void ATwinWithAnotherCreatedTimeIsNotATwin()
    {
        var moved = Twin(First) with { CreatedAtUtc = OldTime.AddTicks(1) };

        TransferPresence.Of([First], [moved]).ShouldBe(TransferState.None);
        TransferPresence.Of([First, Second], [moved, Twin(Second)]).ShouldBe(TransferState.Some);
    }

    [Theory]
    [InlineData("from", false)]
    [InlineData("to", false)]
    [InlineData("amount", false)]
    [InlineData("date", false)]
    [InlineData("note", false)]
    [InlineData("hand-over", false)]
    [InlineData("creator", false)]
    [InlineData("updater", true)]
    [InlineData("updated time", true)]
    public void ADeletedTwinIsMatchedOnEverythingButWhoAndWhenItWasUpdated(string field, bool matches) =>
        TransferPresence.Of([First], [Changed(Twin(First) with { IsDeleted = true }, field)]).ShouldBe(matches ? TransferState.All : TransferState.Some);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALiveTwinTakesItsOwnRowBeforeADeletedOneTakesTheRest(bool deletedFirst)
    {
        var plain = First with { LegacyId = 3, Attribution = First.Attribution with { UpdatedById = null, UpdatedAtUtc = null } };
        StoredTransfer[] stored = deletedFirst ? [Deleted(plain), Twin(First)] : [Twin(First), Deleted(plain)];

        TransferPresence.Of([First, plain], stored).ShouldBe(TransferState.All);
        TransferPresence.Of([plain, First], stored).ShouldBe(TransferState.All);
    }

    private static StoredTransfer Twin(MoneyTransferImport row) =>
        new(row.FromUserId, row.ToUserId, row.Amount, row.TransferDate, null, false, row.Attribution.CreatedById, row.Attribution.CreatedAtUtc, row.Attribution.UpdatedById, row.Attribution.UpdatedAtUtc, false);

    // As the app leaves it: the delete also writes who and when into the updater.
    private static StoredTransfer Deleted(MoneyTransferImport row) => Twin(row) with { UpdatedById = Other, UpdatedAtUtc = Later, IsDeleted = true };

    private static StoredTransfer Changed(StoredTransfer row, string field) => field switch
    {
        "from" => row with { FromUserId = Other },
        "to" => row with { ToUserId = Other },
        "amount" => row with { Amount = row.Amount + 0.01m },
        "date" => row with { TransferDate = row.TransferDate.AddDays(1) },
        "note" => row with { Note = "Test note" },
        "hand-over" => row with { IsHandover = true },
        "creator" => row with { CreatedById = Other },
        "updater" => row with { UpdatedById = Other },
        "updated time" => row with { UpdatedAtUtc = Later },
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    };
}
