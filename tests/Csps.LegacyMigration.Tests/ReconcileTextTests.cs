using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// Imported text is compared (16 D-65): order names and notes, payment notes, and item, discount and expense descriptions. Only trimmed edge spaces and the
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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Payer Two")]
    [InlineData("payer one")]
    [InlineData("Payer Gone")]
    public void ALostOrChangedPaymentNoteIsUnexplained(string? stored)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Payments = [sides.Csps[0].Payments[0] with { Note = stored }] };

        TextLines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.Text, FirstOrder, "payment note differs")]);
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Payments, 1, RowComparison.TextChanged));
        sides.Compare().Passed.ShouldBeFalse();
    }

    [Fact]
    public void ANoteOnAPaymentWhoseLegacyPayerIsBlankIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[1] = sides.Csps[1] with { Payments = [sides.Csps[1].Payments[0] with { Note = "Payer Two" }] };

        TextLines(sides).ShouldBe([new UnexplainedLine(ReconcileArea.Text, "ORD-2025-L0002", "payment note differs")]);
    }

    [Theory]
    [InlineData(" Payer One")]
    [InlineData("Payer One ")]
    public void APayerTextStoredTrimmedIsExplainedAndListedAsTrimmed(string legacy)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Payments[0].PaidBy = legacy;

        TextLines(sides).ShouldBeEmpty();
        sides.Rows().Transformed.ShouldContain(new TransformedRow(ReconcileEntity.Payments, 1, RowComparison.TextTrimmed));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ABlankLegacyPayerEqualsNoStoredNote(string legacy)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Payments[2].PaidBy = legacy;

        TextLines(sides).ShouldBeEmpty();
        sides.Rows().Transformed.ShouldNotContain(static row => row.Entity == ReconcileEntity.Payments);
    }

    [Fact]
    public void TheNoteOfARemovedPaymentIsNotComparedBecauseItBecomesANoteLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Payments[1].PaidBy = " Other ";

        TextLines(sides).ShouldBeEmpty();
        sides.Rows().Transformed.ShouldNotContain(static row => row.Entity == ReconcileEntity.Payments);
    }

    [Fact]
    public void ThePaymentNotesAreAmongTheValuesTheCommittedSummaryMustNotHold() =>
        ReconcileTestSides.Clean().BuildCsps().ReadValues().ShouldContain("Payer One");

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
    public void ANameInTheNoteLinesThatIsNotTheExpectedNameIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00", "Ada Example", "Bea Example") + "\n" + ReconcileTestSides.DiscountLine("Club", "Ada Example") };
        TextLines(sides).Select(static line => line.Reason).ShouldBe(["removed payment note lines differ", "order notes differ"], ignoreOrder: true);

        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00") + "\n" + ReconcileTestSides.DiscountLine("Club").Replace("given by", "granted by", StringComparison.Ordinal) };
        TextLines(sides).Select(static line => line.Reason).ShouldBe(["order notes differ"]);
    }

    [Fact]
    public void AMatchedUserReadsAsTheStaffNameInEveryNoteLine()
    {
        var sides = WithPeople();
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00", "Ada Example", "Legacy import") + "\n" + ReconcileTestSides.DiscountLine("Club", "Ada Example") };

        TextLines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("receiver")]
    [InlineData("remover")]
    [InlineData("giver")]
    public void AWrongStaffNameInANoteLineIsUnexplained(string place)
    {
        var sides = WithPeople();
        var receiver = place == "receiver" ? "Legacy import" : "Ada Example";
        var remover = place == "remover" ? "Ada Example" : "Legacy import";
        var giver = place == "giver" ? "Legacy import" : "Ada Example";
        sides.Csps[0] = sides.Csps[0] with { Notes = ReconcileTestSides.RemovedLine("Mar 4, 2025", "400.00", receiver, remover) + "\n" + ReconcileTestSides.DiscountLine("Club", giver) };

        TextLines(sides).Select(static line => line.Reason).ShouldContain("order notes differ");
        TextLines(sides).Select(static line => line.Reason).Contains("removed payment note lines differ").ShouldBe(place != "giver");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nobody known")]
    [InlineData("shared name")]
    [InlineData("cat@example.invalid")]
    [InlineData("zed@example.invalid")]
    [InlineData("Zed Unmatched")]
    [InlineData("Amy Ambiguous")]
    [InlineData("Dee Deleted")]
    public void APersonTextThatNamesNoMatchedStaffReadsAsLegacyImport(string text)
    {
        var names = new NoteNames(PeopleUsers(), PeopleStaff());

        names.For(text).ShouldBe("Legacy import");
    }

    [Theory]
    [InlineData("ada@example.invalid", "Ada Example")]
    [InlineData("  ADA@example.invalid ", "Ada Example")]
    [InlineData("Ada Example", "Ada Example")]
    [InlineData("ada   example", "Ada Example")]
    [InlineData("old.cat", "Cat Inactive")]
    public void APersonTextThatNamesAMatchedUserReadsAsTheStaffName(string text, string expected)
    {
        var names = new NoteNames(PeopleUsers(), PeopleStaff());

        names.For(text).ShouldBe(expected);
    }

    [Fact]
    public void TwoPeopleWhoseNamesDifferOnlyInLetterCaseOrSpacesEachReadAsTheirOwnAccountInTheNotesOfBothSides()
    {
        FullAspNetUsersRow[] users =
        [
            new() { Id = "U1", UserName = "ana.one", Email = "ana-1@example.invalid", FirstName = "Ana", LastName = "Reyes" },
            new() { Id = "U2", UserName = "ana.two", Email = "ana-2@example.invalid", FirstName = "ANA ", LastName = "reyes" },
        ];
        StaffAccount[] staff =
        [
            new(Guid.NewGuid(), "ana-1@example.invalid", "Ana", "Reyes", true, false),
            new(Guid.NewGuid(), "ana-2@example.invalid", "ANA", " reyes", true, false),
        ];
        var live = staff.Select(static account => new LiveStaff(account.Id, account.Email, account.FirstName, account.LastName, "Admin", true, false)).ToList();
        var people = LegacyPeople.Build(users, [], [], live);
        var importNames = StaffDisplayNames.Build(live);
        var names = new NoteNames(users, staff);

        // The old display name fits both, so it stands for neither. The inner spaces of an account name stay as they are.
        foreach (var (text, expected) in new[] { ("ana.one", "Ana Reyes"), ("ana.two", "ANA  reyes"), ("Ana Reyes", "Legacy import"), ("ana  REYES", "Legacy import") })
        {
            names.For(text).ShouldBe(expected);
            importNames.GetValueOrDefault(people.Resolve(text).UserId, "Legacy import").ShouldBe(expected);
        }
    }

    [Fact]
    public void AMatchedAccountWithNoNameReadsAsLegacyImportAndStrayNameSpacesAreTrimmedAsAWhole()
    {
        var users = new[]
        {
            new FullAspNetUsersRow { Id = "U1", UserName = "blank.name", Email = "blank@example.invalid" },
            new FullAspNetUsersRow { Id = "U2", UserName = "spaced.name", Email = "spaced@example.invalid" },
        };
        var staff = new[]
        {
            new StaffAccount(Guid.NewGuid(), "blank@example.invalid", string.Empty, "  ", true, false),
            new StaffAccount(Guid.NewGuid(), "spaced@example.invalid", " Sam", "Spaced ", true, false),
        };

        var names = new NoteNames(users, staff);

        names.For("blank.name").ShouldBe("Legacy import");
        names.For("spaced.name").ShouldBe("Sam Spaced");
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

    // The users and staff the people facts share: a matched user, an inactive one, an unmatched one, two the rules cannot tell apart, one whose
    // only account is deleted, and a display name two users hold.
    private static List<FullAspNetUsersRow> PeopleUsers() =>
    [
        new() { Id = "U1", UserName = "ada@example.invalid", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Example" },
        new() { Id = "U2", UserName = "old.cat", Email = "cat@example.invalid", FirstName = "Cat", LastName = "Inactive" },
        new() { Id = "U3", UserName = "zed.user", Email = "zed@example.invalid", FirstName = "Zed", LastName = "Unmatched" },
        new() { Id = "U4", UserName = "amy.one", FirstName = "Amy", LastName = "Ambiguous" },
        new() { Id = "U5", UserName = "dee.user", Email = "dee@example.invalid", FirstName = "Dee", LastName = "Deleted" },
        new() { Id = "U6", UserName = "shared.one", FirstName = "Shared", LastName = "Name" },
        new() { Id = "U7", UserName = "shared.two", FirstName = "Shared", LastName = "Name" },
    ];

    private static List<StaffAccount> PeopleStaff() =>
    [
        new(Guid.NewGuid(), "ada@example.invalid", "Ada", "Example", true, false),
        new(Guid.NewGuid(), "cat@example.invalid", "Cat", "Inactive", false, false),
        new(Guid.NewGuid(), null, "Amy", "Ambiguous", true, false),
        new(Guid.NewGuid(), null, "Amy", "Ambiguous", true, false),
        new(Guid.NewGuid(), "dee@example.invalid", "Dee", "Deleted", true, true),
    ];

    // The first order's removed payment and discount name the matched user by user name; the second order's discount stays blank.
    private static ReconcileTestSides WithPeople()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Users.AddRange(PeopleUsers());
        sides.StaffAccounts.AddRange(PeopleStaff());
        sides.Payments[1].PaidTo = "ada@example.invalid";
        sides.Payments[1].DeletedBy = "nobody known";
        sides.Discounts[0].DiscountedBy = "Ada Example";
        return sides;
    }

    private static List<UnexplainedLine> TextLines(ReconcileTestSides sides) =>
        [.. sides.Compare().Unexplained.Where(static line => line.Area == ReconcileArea.Text)];
}
