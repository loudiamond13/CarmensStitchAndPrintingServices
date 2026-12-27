using Csps.Application.Security;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-36: the check compares every old money transfer with CSPS. Made-up people only.</summary>
public sealed class ReconcileTransferTests
{
    private const string Transfers = "Money transfers";
    private const string People = "People and times";

    private static readonly DateTimeOffset Other = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);

    // Each field of a transfer, the area its difference is reported in, and a change to that field alone.
    private static readonly Dictionary<string, (string Area, Func<CspsTransfer, CspsTransfer> Change)> Fields = new(StringComparer.Ordinal)
    {
        ["amount"] = (Transfers, static row => row with { Amount = row.Amount + 0.01m }),
        ["date"] = (Transfers, static row => row with { TransferDate = row.TransferDate.AddDays(-1) }),
        ["note"] = (Transfers, static row => row with { Note = "a note" }),
        ["hand-over flag"] = (Transfers, static row => row with { IsHandover = true }),
        ["removed"] = (Transfers, static row => row with { Deleted = true }),
        ["from"] = (People, static row => row with { FromUserId = ReconcileTestSides.Staff }),
        ["to"] = (People, static row => row with { ToUserId = ReconcileTestSides.Staff }),
        ["created by"] = (People, static row => row with { CreatedById = ReconcileTestSides.Ada }),
        ["created time"] = (People, static row => row with { CreatedAtUtc = row.CreatedAtUtc.AddMilliseconds(1) }),
        ["last changed by"] = (People, static row => row with { UpdatedById = ReconcileTestSides.Ada }),
        ["last changed time"] = (People, static row => row with { UpdatedAtUtc = null }),
    };

    public static TheoryData<string> FieldNames => [.. Fields.Keys];

    [Fact]
    public void TransfersThatAgreePassAndAreInThePeopleAndTimesCount()
    {
        var sides = ReconcileTestSides.WithTransfers();

        sides.Compare().Unexplained.ShouldBeEmpty();
        // The 12 records without transfers, and the 3 transfers.
        sides.Compare().PeopleAndTimesCompared.ShouldBe(15);
        sides.CspsTransfers.RemoveAt(1);
        sides.Compare().PeopleAndTimesCompared.ShouldBe(14);
    }

    [Theory]
    [MemberData(nameof(FieldNames))]
    public void EachChangedFieldOfATransferIsNamed(string field)
    {
        var sides = ReconcileTestSides.WithTransfers();
        var (area, change) = Fields[field];
        sides.CspsTransfers[1] = change(sides.CspsTransfers[1]);

        var outcome = ReconcileCommand.Finish(new ReconcileRequest(string.Empty, string.Empty, null, null), sides.BuildLegacy(), sides.BuildCsps());

        outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
        // A changed amount also changes the sum, and money that moved changes the money on hand.
        outcome.Result.Unexplained.Where(static line => line.Area is not ReconcileArea.Sums and not ReconcileArea.MoneyOnHand).ShouldBe([new UnexplainedLine(area, "Legacy transfer 2", $"transfer: {field} differs")]);
        outcome.Result.Sums.Single(static sum => sum.Name == Transfers).Matches.ShouldBe(field != "amount");
    }

    [Fact]
    public void FromAndToSwappedAreBothNamed()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { FromUserId = ReconcileTestSides.Ada, ToUserId = ReconcileTestSides.Bea };

        sides.Compare().Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe([new UnexplainedLine(People, "Legacy transfer 2", "transfer: from, to differ")]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASideGivenToTheLegacyHolderFailsAlsoWhenThePersonHasNoAccount(bool matched)
    {
        var sides = ReconcileTestSides.WithTransfers();
        if (!matched)
        {
            sides.StaffAccounts.RemoveAll(static account => account.Id == ReconcileTestSides.Bea);
        }

        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { FromUserId = LegacyHolder.Id, UpdatedById = matched ? ReconcileTestSides.Bea : LegacyHolder.Id };

        sides.Compare().Unexplained.ShouldContain(new UnexplainedLine(People, "Legacy transfer 2", "transfer: from differs"));
    }

    [Fact]
    public void ATransferStoredTwiceFails()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.CspsTransfers.Add(sides.CspsTransfers[1]);

        sides.Compare().Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe(
        [
            new UnexplainedLine("Counts", Transfers, "differs by 1"),
            new UnexplainedLine("Sums", Transfers, "legacy and CSPS differ"),
            new UnexplainedLine(Transfers, "CSPS transfer", "not in the old system"),
        ]);
    }

    [Fact]
    public void TwoOldTransfersWithTheSameValuesNeedTwoRows()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.CspsTransfers.RemoveAt(2);

        sides.Compare().Unexplained.ShouldContain(new UnexplainedLine(Transfers, "Legacy transfer 3", "missing in CSPS"));
    }

    [Fact]
    public void AChangedRowIsPairedWithTheOldTransferItIsMostLike()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.CspsTransfers.RemoveAt(2);
        sides.CspsTransfers.RemoveAt(0);
        sides.CspsTransfers[0] = sides.CspsTransfers[0] with { Note = "a note" };

        sides.Compare().Unexplained.Where(static line => line.Area is Transfers or People).ShouldBe(
        [
            new UnexplainedLine(Transfers, "Legacy transfer 1", "missing in CSPS"),
            new UnexplainedLine(Transfers, "Legacy transfer 2", "transfer: note differs"),
            new UnexplainedLine(Transfers, "Legacy transfer 3", "missing in CSPS"),
        ]);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("  ", false)]
    [InlineData("nobody known", false)]
    [InlineData("ada.user", true)]
    [InlineData("ADA  alpha", true)]
    public void TheCreatorIsTheMatchedAccountOrTheHolder(string? transferBy, bool matched)
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.Transfers[1].TransferBy = transferBy;
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { CreatedById = matched ? ReconcileTestSides.Ada : LegacyHolder.Id };

        sides.Compare().Unexplained.ShouldBeEmpty();
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { CreatedById = matched ? LegacyHolder.Id : ReconcileTestSides.Ada };
        sides.Compare().Unexplained.ShouldBe([new UnexplainedLine(People, "Legacy transfer 2", "transfer: created by differs")]);
    }

    [Fact]
    public void AnUpdaterWithNoTimeTakesTheCreatedTimeAndATimeWithNoUpdaterTakesTheHolder()
    {
        var sides = ReconcileTestSides.WithTransfers();
        var stored = sides.CspsTransfers[1];

        sides.Transfers[1].UpdatedDate = null;
        sides.CspsTransfers[1] = stored with { UpdatedAtUtc = stored.CreatedAtUtc };
        sides.Compare().Unexplained.ShouldBeEmpty();

        sides.Transfers[1].UpdatedBy = null;
        sides.Transfers[1].UpdatedDate = Other.UtcDateTime;
        sides.CspsTransfers[1] = stored with { UpdatedById = LegacyHolder.Id, UpdatedAtUtc = Other };
        sides.Compare().Unexplained.ShouldBeEmpty();
    }

    [Fact]
    public void AnEmptyCreatorIsAlsoAnAttributionGap()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { CreatedById = null };

        var result = sides.Compare();

        result.AttributionGaps.ShouldBe([new AttributionGap("Transfer created by", "Legacy transfer 2")]);
        result.Unexplained.ShouldBe(
        [
            new UnexplainedLine(People, "Legacy transfer 2", "transfer: created by differs"),
            new UnexplainedLine("Attribution", "Legacy transfer 2", "Transfer created by"),
        ]);
    }

    [Fact]
    public void ALineHoldsFieldNamesOnlyWhenEveryFieldDiffers()
    {
        var sides = ReconcileTestSides.WithTransfers();
        sides.CspsTransfers[1] = Fields.Values.Aggregate(sides.CspsTransfers[1], static (row, field) => field.Change(row));

        sides.Compare().Unexplained.Where(static line => line.Area is Transfers or People).ShouldBe(
        [
            new UnexplainedLine(Transfers, "Legacy transfer 2", "transfer: amount, date, note, hand-over flag, removed differ"),
            new UnexplainedLine(People, "Legacy transfer 2", "transfer: from, to, created by, created time, last changed by, last changed time differ"),
        ]);
    }

    [Fact]
    public async Task AfterARealImportTheTransfersAreCountedSummedAndCompared()
    {
        var harness = await ImportedAsync();
        await using (harness)
        {
            var outcome = await ReconcileAsync(harness);

            outcome.Result.Passed.ShouldBeTrue(string.Join(Environment.NewLine, outcome.Result.Unexplained));
            outcome.ExitCode.ShouldBe(ReconcileCommand.Passed);
            var lines = outcome.Result.SummaryLines();
            lines.ShouldContain("Money transfers: legacy 2, CSPS 2, explained 0, unexplained 0.");
            lines.ShouldContain("Sum of money transfers: match.");
            lines.ShouldContain("People and times: 16 records compared, 0 differences.");
            outcome.Result.Explained.ShouldNotContain(static line => line.Class.Decision == "15 D-36");
        }
    }

    [Fact]
    public async Task ATransferDeletedFromTheTargetFailsTheCountAndTheSum()
    {
        var harness = await ImportedAsync();
        await using (harness)
        {
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.MoneyTransfers.Where(static row => row.Amount == 125.5m).ExecuteDeleteAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe(
            [
                new UnexplainedLine("Counts", Transfers, "differs by 1"),
                new UnexplainedLine("Sums", Transfers, "legacy and CSPS differ"),
                new UnexplainedLine(Transfers, "Legacy transfer 2", "missing in CSPS"),
            ]);
        }
    }

    // The import writes no note, hand-over flag or removal, so this shows that the check reads the stored ones.
    [Fact]
    public async Task AStoredNoteHandOverFlagAndRemovalAreReadFromTheTarget()
    {
        var harness = await ImportedAsync();
        await using (harness)
        {
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var changed = await context.MoneyTransfers.Where(static row => row.Amount == 500m).ExecuteUpdateAsync(
                    static set => set
                        .SetProperty(static row => row.Note, "a note")
                        .SetProperty(static row => row.IsHandover, true)
                        .SetProperty(static row => row.DeletedAtUtc, Other)
                        .SetProperty(static row => row.DeletedById, static row => row.FromUserId),
                    TestContext.Current.CancellationToken);
                changed.ShouldBe(1);
            }

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe([new UnexplainedLine(Transfers, "Legacy transfer 1", "transfer: note, hand-over flag, removed differ")]);
        }
    }

    // Transfer 2 falls on the next day in Manila, has no recorder and was changed later, so each of those rules is used.
    private static async Task<ToolHarness> ImportedAsync()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
        await harness.Restore.ExecuteTestSqlAsync(
            $"UPDATE [MoneyTransfers] SET [TransferDate] = '2025-05-02T17:30:00', [TransferBy] = NULL, [UpdatedBy] = '{FakeLegacyRestore.AdminUserName}', [UpdatedDate] = '2025-05-04T01:02:03' WHERE [MoneyTransfersId] = 2",
            TestContext.Current.CancellationToken);
        var run = await harness.ImportAsync();
        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        return harness;
    }

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness) =>
        ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken);
}
