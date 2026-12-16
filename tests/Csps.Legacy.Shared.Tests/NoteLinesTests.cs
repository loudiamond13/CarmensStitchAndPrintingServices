using System.Globalization;
using Csps.Legacy.Shared.Mapping;

namespace Csps.Legacy.SharedTests;

/// <summary>Proposal P9 (15 D-34, D-54): the exact order-note lines for a removed payment and a discount giver, in the en-PH forms.</summary>
public sealed class NoteLinesTests
{
    [Fact]
    public void ARemovedPaymentReadsExactlyAsApproved()
    {
        var line = NoteLines.RemovedPayment(new DateOnly(2026, 10, 6), 1250m, "Zed Zero", "Legacy import");

        line.ShouldBe("Legacy payment removed: Oct 6, 2026, ₱1,250.00, received by Zed Zero, removed by Legacy import.");
    }

    [Theory]
    [InlineData("12450", "₱12,450.00")]
    [InlineData("12450.5000", "₱12,450.50")]
    [InlineData("0.5", "₱0.50")]
    [InlineData("1000000", "₱1,000,000.00")]
    public void TheAmountHasThePesoSignThousandsCommasAndTwoDecimals(string amount, string expected)
    {
        var line = NoteLines.RemovedPayment(new DateOnly(2026, 1, 1), decimal.Parse(amount, CultureInfo.InvariantCulture), "A", "B");

        line.ShouldContain(", " + expected + ", received by");
    }

    [Theory]
    [InlineData(1, "Jan")]
    [InlineData(2, "Feb")]
    [InlineData(3, "Mar")]
    [InlineData(4, "Apr")]
    [InlineData(5, "May")]
    [InlineData(6, "Jun")]
    [InlineData(7, "Jul")]
    [InlineData(8, "Aug")]
    [InlineData(9, "Sep")]
    [InlineData(10, "Oct")]
    [InlineData(11, "Nov")]
    [InlineData(12, "Dec")]
    public void TheDateUsesTheShortEnglishMonthWithNoLeadingZero(int month, string name)
    {
        var line = NoteLines.RemovedPayment(new DateOnly(2026, month, 5), 1m, "A", "B");

        line.ShouldStartWith($"Legacy payment removed: {name} 5, 2026, ");
    }

    [Fact]
    public void TheLineDoesNotChangeWithTheMachineCulture()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            NoteLines.RemovedPayment(new DateOnly(2026, 3, 9), 12450m, "A", "B").ShouldBe("Legacy payment removed: Mar 9, 2026, ₱12,450.00, received by A, removed by B.");
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void ADiscountGiverReadsExactlyAsApproved()
    {
        NoteLines.DiscountGiver("Loyal team", "Zed Zero").ShouldBe("Legacy discount \"Loyal team\" given by Zed Zero.");
    }

    [Fact]
    public void TheOriginalNoteComesFirstThenRemovedPaymentsThenDiscountGivers()
    {
        var note = NoteLines.Compose("Rush job", ["removed 1", "removed 2"], ["giver 1", "giver 2"]);

        note.ShouldBe("Rush job\nremoved 1\nremoved 2\ngiver 1\ngiver 2");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WithNoOriginalNoteTheLinesStandAlone(string? original)
    {
        NoteLines.Compose(original, ["removed 1"], ["giver 1"]).ShouldBe("removed 1\ngiver 1");
    }

    [Fact]
    public void TheOriginalNoteIsTrimmed()
    {
        NoteLines.Compose("  Rush job \n", [], ["giver 1"]).ShouldBe("Rush job\ngiver 1");
    }

    [Fact]
    public void WithNothingToSayTheNoteIsNull()
    {
        NoteLines.Compose(null, [], []).ShouldBeNull();
        NoteLines.Compose("  ", [], []).ShouldBeNull();
    }
}
