using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// Imported text is compared (16 D-65): order names and notes, and item, discount and expense descriptions. Only trimmed edge spaces and the
/// approved note lines are explained; any other difference is unexplained. Removed payments must appear as their note lines (16 D-57).
/// </summary>
public sealed class ReconcileTextTests
{
    private const string FirstOrder = "ORD-2025-L0001";

    [Fact]
    public void CleanSnapshotsHaveNoTextLineAndOnlyTheNoteLinesAreListed()
    {
        var sides = ReconcileTestSides.Clean();

        TextLines(sides).ShouldBeEmpty();
        sides.Rows().Transformed.ShouldBe(
            [
                new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.NotesLinesAdded),
                new TransformedRow(ReconcileEntity.Orders, 2, RowComparison.NotesLinesAdded),
            ]);
    }

    [Fact]
    public void ANameStoredTrimmedIsExplainedAndListedAsTrimmed()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].OrderName = " A ";

        TextLines(sides).ShouldBeEmpty();
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.TextTrimmed));
    }

    [Theory]
    [InlineData("Other")]
    [InlineData("")]
    [InlineData("a")]
    public void AnyOtherStoredNameIsUnexplainedAndListedAsChanged(string stored)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CustomerName = stored };

        TextLines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.Text, FirstOrder, "customer name differs")]);
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.TextChanged));
        sides.Compare().Passed.ShouldBeFalse();
    }

    [Fact]
    public void TextCollapsedInsideTheTextIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].OrderName = "Red  Team";
        sides.Csps[0] = sides.Csps[0] with { CustomerName = "Red Team" };

        TextLines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.Text, FirstOrder, "customer name differs")]);
    }

    [Fact]
    public void NamesSwappedBetweenTwoOrdersAreUnexplainedForBoth()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CustomerName = "B" };
        sides.Csps[1] = sides.Csps[1] with { CustomerName = "A" };

        TextLines(sides).Select(static line => line.Subject).ShouldBe([FirstOrder, "ORD-2025-L0002"]);
    }

    [Fact]
    public void AStoredNameLeftAtItsDefaultIsComparedAndDiffers()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[1] = new CspsOrder("ORD-2025-L0002", 2, false, 550m, 100m, 450m, 50m, 55.25m, ReconcileTestSides.Staff, sides.Csps[1].Items, sides.Csps[1].Payments, sides.Csps[1].Discounts, sides.Csps[1].Expenses, 0);

        TextLines(sides).Select(static line => line.Reason).ShouldBe(["customer name differs", "order notes differ"]);
    }

    [Theory]
    [InlineData("item", "item text differs", RowComparison.TextChanged, ReconcileEntity.OrderItems, 1)]
    [InlineData("discount", "discount text differs", RowComparison.TextChanged, ReconcileEntity.Discounts, 1)]
    [InlineData("expense", "order expense text differs", RowComparison.TextChanged, ReconcileEntity.OrderExpenses, 2)]
    public void ADifferentChildDescriptionIsUnexplained(string child, string reason, string key, string entity, int legacyId)
    {
        var sides = ReconcileTestSides.Clean();
        var order = sides.Csps[0];
        switch (child)
        {
            case "item":
                sides.Csps[0] = order with { Items = [order.Items[0] with { Description = "Pole" }, order.Items[1]] };
                break;
            case "discount":
                sides.Csps[0] = order with { Discounts = [order.Discounts[0] with { Reason = "Clubs" }] };
                break;
            default:
                sides.Csps[0] = order with { Expenses = [order.Expenses[0] with { Description = "Threads" }] };
                break;
        }

        var lines = TextLines(sides);

        lines.Select(static line => (line.Subject, line.Reason)).ToList().ShouldContain((FirstOrder, reason));
        sides.Rows().Transformed.ShouldContain(new TransformedRow(entity, legacyId, key));
    }

    [Fact]
    public void ADiscountReasonThatDiffersFromTheLegacyOneIsOnlyADiscountTextLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Discounts = [sides.Csps[0].Discounts[0] with { Reason = "Clubs" }] };

        TextLines(sides).Select(static line => line.Reason).ShouldBe(["discount text differs"]);
    }

    [Fact]
    public void ChildTextIsComparedAsAMultisetPerOrderSoASwapBetweenOrdersIsCaught()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Items = [sides.Csps[0].Items[0] with { Description = "Shirt" }, sides.Csps[0].Items[1]] };
        sides.Csps[1] = sides.Csps[1] with { Items = [sides.Csps[1].Items[0] with { Description = "Polo" }] };

        TextLines(sides).Select(static line => (line.Subject, line.Reason)).ShouldBe([(FirstOrder, "item text differs"), ("ORD-2025-L0002", "item text differs")]);
    }

    [Fact]
    public void ChildTextWithEdgeSpacesStoredTrimmedIsListedAsTrimmed()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Items[0].Description = " Polo";
        sides.Discounts[0].Description = "Club ";
        sides.Expenses[1].Description = " Thread ";
        sides.Expenses[0].Description = "Rent ";

        TextLines(sides).ShouldBeEmpty();
        var rows = sides.Rows().Transformed;
        rows.ShouldContain(new TransformedRow(ReconcileEntity.OrderItems, 1, RowComparison.TextTrimmed));
        rows.ShouldContain(new TransformedRow(ReconcileEntity.Discounts, 1, RowComparison.TextTrimmed));
        rows.ShouldContain(new TransformedRow(ReconcileEntity.OrderExpenses, 2, RowComparison.TextTrimmed));
        rows.ShouldContain(new TransformedRow(ReconcileEntity.CompanyExpenses, 1, RowComparison.TextTrimmed));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ABlankLegacyExpenseDescriptionEqualsAStoredNullOrBlank(string legacy)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Expenses[1].Description = legacy;
        sides.Csps[0] = sides.Csps[0] with { Expenses = [sides.Csps[0].Expenses[0] with { Description = null }] };

        TextLines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void ACompanyExpenseDescriptionThatDiffersIsUnexplainedById()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company[0] = sides.Company[0] with { Description = "Rant" };

        TextLines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.Text, "Company expense 1", "company expense text differs")]);
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.CompanyExpenses, 1, RowComparison.TextChanged));
    }

    [Fact]
    public void ATextFieldLeftAtItsDefaultInTheSnapshotDiffers()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Items = [new CspsItem(10, 150m, ReconcileTestSides.Staff), sides.Csps[0].Items[1]] };

        TextLines(sides).Select(static line => line.Reason).ShouldBe(["item text differs"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("n")]
    [InlineData(" n ")]
    public void TheNoteIsTheTrimmedLegacyNoteThenTheApprovedLines(string? legacyNote)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].Note = legacyNote;
        var prefix = string.IsNullOrWhiteSpace(legacyNote) ? string.Empty : legacyNote.Trim() + "\n";
        sides.Csps[0] = sides.Csps[0] with { Notes = prefix + sides.Csps[0].Notes };

        TextLines(sides).ShouldBeEmpty();
        var rows = sides.Rows().Transformed.Where(static row => row.LegacyId == 1).Select(static row => row.ReasonKey).ToList();
        rows.ShouldContain(RowComparison.NotesLinesAdded);
        rows.Contains(RowComparison.TextTrimmed).ShouldBe(legacyNote == " n ");
    }

    [Fact]
    public void AnOrderWithNoAddedLinesStoresExactlyTheTrimmedLegacyNote()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Discounts.RemoveAt(1);
        sides.Orders[1].Note = " memo ";
        sides.Csps[1] = sides.Csps[1] with { Notes = "memo", Discounts = [] };

        TextLines(sides).ShouldBeEmpty();
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Orders, 2, RowComparison.TextTrimmed));
        sides.Rows().Transformed.ShouldNotContain(new TransformedRow(ReconcileEntity.Orders, 2, RowComparison.NotesLinesAdded));
    }

    [Fact]
    public void ALegacyNoteThatIsEmptyWithAnyStoredNoteIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Discounts.RemoveAt(1);
        sides.Csps[1] = sides.Csps[1] with { Notes = "something", Discounts = [] };

        TextLines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.Text, "ORD-2025-L0002", "order notes differ")]);
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Orders, 2, RowComparison.TextChanged));
    }

    [Fact]
    public void ANameInTheNoteLinesMayDifferButTheFixedWordsMayNot()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00", "Ada Example", "Bea Example") + "\n" + ReconcileTestSides.DiscountLine("Club", "Ada Example") };
        TextLines(sides).ShouldBeEmpty();

        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00") + "\n" + ReconcileTestSides.DiscountLine("Club").Replace("given by", "granted by", StringComparison.Ordinal) };
        TextLines(sides).Select(static line => line.Reason).ShouldBe(["order notes differ"]);
    }

    [Theory]
    [InlineData("extra")]
    [InlineData("reorder")]
    [InlineData("blank")]
    [InlineData("other")]
    [InlineData("lineBreakInName")]
    public void AnExtraReorderedOrOtherStoredNoteIsUnexplained(string change)
    {
        var sides = ReconcileTestSides.Clean();
        var removed = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00");
        var discount = ReconcileTestSides.DiscountLine("Club");
        var notes = change switch
        {
            "extra" => removed + "\n" + discount + "\nmore",
            "reorder" => discount + "\n" + removed,
            "blank" => string.Empty,
            "lineBreakInName" => ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00", "Ada\nExample") + "\n" + discount,
            _ => "unrelated",
        };
        sides.Csps[0] = sides.Csps[0] with { Notes = notes };

        TextLines(sides).Select(static line => line.Reason).ShouldContain("order notes differ");
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.TextChanged));
    }

    [Fact]
    public void AMissingRemovedPaymentLineIsUnexplainedAsBothTheLineAndTheNote()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.DiscountLine("Club") };

        TextLines(sides).Select(static line => (line.Subject, line.Reason)).ShouldBe([(FirstOrder, "removed payment note lines differ"), (FirstOrder, "order notes differ")], ignoreOrder: true);
    }

    [Theory]
    [InlineData("Mar 5, 2025", "400.00")]
    [InlineData("Mar 4, 2025", "401.00")]
    public void AnAlteredRemovedPaymentLineIsUnexplained(string date, string amount)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine(date, amount) + "\n" + ReconcileTestSides.DiscountLine("Club") };

        TextLines(sides).Select(static line => line.Reason).ShouldContain("removed payment note lines differ");
    }

    [Fact]
    public void AnExtraRemovedPaymentLineIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        var removed = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00");
        sides.Csps[0] = sides.Csps[0] with { Notes = removed + "\n" + removed + "\n" + ReconcileTestSides.DiscountLine("Club") };

        TextLines(sides).Select(static line => line.Reason).ShouldContain("removed payment note lines differ");
    }

    [Fact]
    public void ADeletedPaymentOnTheManilaNextDayIsExpectedWithTheNextDay()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Payments[1].PaymentDate = new DateTime(2025, 3, 4, 17, 0, 0, DateTimeKind.Unspecified);
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 5, 2025", "400.00") + "\n" + ReconcileTestSides.DiscountLine("Club") };

        TextLines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderMissingInTheTargetAddsNoTextLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps.RemoveAt(1);

        TextLines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void ANoteCheckThatTimesOutIsNotAMatch()
    {
        var pattern = new Regex("^(a+)+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(1));

        TextComparison.Matches(pattern, new string('a', 60) + "b").ShouldBeFalse();
        TextComparison.Matches(pattern, "aaa").ShouldBeTrue();
    }

    private static List<UnexplainedLine> TextLines(ReconcileTestSides sides) =>
        [.. sides.Compare().Unexplained.Where(static line => line.Area == ReconcileArea.Text)];
}
