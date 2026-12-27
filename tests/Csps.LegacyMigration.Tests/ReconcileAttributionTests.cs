using Csps.Domain.Identity;
using Csps.Domain.Orders;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Reports;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The people and times check (D-07): an imported record credited to the wrong person fails the result, on screen, in both reports and in the
/// exit code.
/// </summary>
public sealed class ReconcileAttributionTests
{
    private const string Area = "People and times";
    private const string FirstOrder = "ORD-2025-L0001";
    private const string SecondOrder = "ORD-2025-L0002";
    private const string CompanyExpense = "Company expense 1";
    private const string WrongCreator = "order: created by differs";
    private const string Email = "ada@example.invalid";

    private static readonly Guid Account = new("33333333-3333-3333-3333-333333333333");
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AWrongOrderCreatorIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff };

        var result = sides.Compare();

        result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
        result.Passed.ShouldBeFalse();
        result.SummaryLines().ShouldContain("Reconciliation: 1 unexplained differences. Cutover is blocked.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nobody")]
    public void ABlankCreatorBelongsToTheHolder(string? createdBy)
    {
        var sides = WithAMatchedUser(createdBy);

        Lines(sides).ShouldBeEmpty();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = Account };
        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
    }

    [Theory]
    [InlineData("ada.user")]
    [InlineData("  ADA.USER ")]
    [InlineData("Ada Alpha")]
    [InlineData("ada   alpha")]
    public void AMatchedCreatorIsTheStaffAccount(string createdBy) => ShouldExpectTheAccount(WithAMatchedUser(createdBy));

    [Fact]
    public void AStaffAccountWithABlankNameIsStillTheCreator()
    {
        var sides = WithAMatchedUser("ada.user");
        sides.StaffAccounts[0] = sides.StaffAccounts[0] with { FirstName = string.Empty, LastName = string.Empty };

        ShouldExpectTheAccount(sides);
    }

    [Fact]
    public void ADisplayNameTwoUsersHoldBelongsToTheHolder()
    {
        var sides = WithAMatchedUser("Ada Alpha");
        // Another surname on the account, so only the email pairs it and the second user claims nothing.
        sides.StaffAccounts[0] = sides.StaffAccounts[0] with { LastName = "Other" };
        sides.Users.Add(new FullAspNetUsersRow { Id = "U2", UserName = "second.user", FirstName = "Ada", LastName = "Alpha" });

        Lines(sides).ShouldBeEmpty();
        sides.Orders[0].CreatedBy = "ada.user";
        ShouldExpectTheAccount(sides);
    }

    [Fact]
    public void TheCheckCountsTheRecordsItCompared()
    {
        var sides = ReconcileTestSides.Clean();

        // 2 orders, 3 items, 2 kept payments, 2 discounts, 2 order expenses and 1 company expense.
        sides.Compare().PeopleAndTimesCompared.ShouldBe(12);
        Reconciler.Compare(LegacySide.Empty, CspsSide.Empty).PeopleAndTimesCompared.ShouldBe(0);
        sides.Csps.RemoveAt(1);
        sides.Compare().PeopleAndTimesCompared.ShouldBe(7);
    }

    [Fact]
    public void TheCountLineSaysHowManyRecordsWereCompared()
    {
        var sides = ReconcileTestSides.Clean();

        ShouldSay(sides.Compare(), sides.Rows(), "People and times: 12 records compared, 0 differences.");
        ShouldSay(Reconciler.Compare(LegacySide.Empty, CspsSide.Empty), RowComparisonResult.Empty, "People and times: 0 records compared, 0 differences.");
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff };
        ShouldSay(sides.Compare(), sides.Rows(), "People and times: 12 records compared, 1 differences.");
    }

    [Theory]
    [InlineData("created time")]
    [InlineData("last changed by")]
    [InlineData("last changed time")]
    [InlineData("status-changed time")]
    public void AStampOfAnOrderThatDiffersByItselfIsNamed(string field)
    {
        var sides = ReconcileTestSides.Clean();
        // A person text that matches nobody: the holder changed the order, at its status-changed time.
        sides.Orders[0].UpdatedBy = "nobody";
        var order = sides.Csps[0] with { UpdatedById = LegacyHolder.Id, UpdatedAtUtc = sides.Csps[0].StatusChangedAtUtc };
        sides.Csps[0] = order;
        Lines(sides).ShouldBeEmpty();
        var millisecond = TimeSpan.FromMilliseconds(1);

        sides.Csps[0] = field switch
        {
            "created time" => order with { CreatedAtUtc = order.CreatedAtUtc + millisecond },
            "last changed by" => order with { UpdatedById = ReconcileTestSides.Staff },
            "last changed time" => order with { UpdatedAtUtc = order.UpdatedAtUtc + millisecond },
            _ => order with { StatusChangedAtUtc = order.StatusChangedAtUtc + millisecond },
        };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, $"order: {field} differs")]);
    }

    [Fact]
    public void TwoWrongFieldsOfAnOrderShareOneLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff, CreatedAtUtc = default };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, "order: created by, created time differ")]);
    }

    [Fact]
    public void OrdersThatShareAStoredTimeStepInLegacyIdOrder()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders.Reverse();
        Lines(sides).ShouldBeEmpty();

        sides.Stamp(1, sides.Csps[0].CreatedAtUtc, sides.Csps[1].StatusChangedAtUtc);

        Lines(sides).ShouldBe(CreatedTimeLines(SecondOrder));
    }

    [Fact]
    public void ATiedGroupStaysBelowTheNextStoredTime()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders.Add(new FullOrdersRow { OrderId = 3, OrderDate = sides.Orders[0].OrderDate.GetValueOrDefault().AddMilliseconds(1) });

        // Two orders share the time and the next one is 1 ms later, so the step is half of that.
        Lines(sides).ShouldBe(CreatedTimeLines(SecondOrder));
        sides.Stamp(1, sides.Csps[0].CreatedAtUtc.AddTicks(TimeSpan.TicksPerMillisecond / 2), sides.Csps[1].StatusChangedAtUtc);
        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void ANamedUpdaterIsExpectedAtTheStatusChangedTime()
    {
        var sides = WithAMatchedUser(null);
        sides.Orders[0].UpdatedBy = "   ";
        Lines(sides).ShouldBeEmpty();
        sides.Orders[0].UpdatedBy = "ada.user";

        Lines(sides).ShouldBe(
        [
            new UnexplainedLine(Area, FirstOrder, "order: last changed by, last changed time differ"),
            new UnexplainedLine(Area, FirstOrder, "status history: person differs"),
        ]);
        sides.Csps[0] = sides.Csps[0] with { UpdatedById = Account, UpdatedAtUtc = sides.Csps[0].StatusChangedAtUtc };
        // The same person made the status history line.
        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, "status history: person differs")]);
        var row = sides.Csps[0].StatusChanges.ShouldNotBeNull().ShouldHaveSingleItem();
        sides.Csps[0] = sides.Csps[0] with { StatusChanges = [row with { ChangedById = Account }] };
        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("item created")]
    [InlineData("item changed")]
    [InlineData("payment date")]
    [InlineData("payment changed")]
    [InlineData("discount changed")]
    [InlineData("expense spent")]
    [InlineData("expense changed")]
    public void TheLatestDateOnAPartOfAnOrderIsItsStatusChangedTime(string part)
    {
        var sides = ReconcileTestSides.Clean();
        var later = new DateTime(2025, 6, 1, 8, 0, 0, DateTimeKind.Unspecified);
        SetDate(sides, part, later);
        var time = new DateTimeOffset(later, TimeSpan.Zero);

        Lines(sides).ShouldBe(
        [
            new UnexplainedLine(Area, FirstOrder, "order: status-changed time differs"),
            new UnexplainedLine(Area, FirstOrder, "status history: time differs"),
            new UnexplainedLine(Area, FirstOrder, PartReason(part)),
        ]);
        sides.Stamp(0, sides.Csps[0].CreatedAtUtc, time);
        StampPart(sides, part, time);
        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("deleted payment")]
    [InlineData("discount date")]
    [InlineData("company expense")]
    public void ADateThatIsNoPartOfTheImportedOrderDoesNotCount(string part)
    {
        var sides = ReconcileTestSides.Clean();
        var later = new DateTime(2025, 6, 1, 8, 0, 0, DateTimeKind.Unspecified);
        SetDate(sides, part, later);
        // A discount or a company expense is created at its own date; that is its own stamp, not the order's.
        var time = new DateTimeOffset(later, TimeSpan.Zero);
        if (part == "discount date")
        {
            var order = sides.Csps[0];
            sides.Csps[0] = order with { Discounts = [order.Discounts[0] with { CreatedAtUtc = time }] };
        }
        else if (part == "company expense")
        {
            sides.Company[0] = sides.Company[0] with { CreatedAtUtc = time };
        }

        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderWithNoDateOrNoTargetOrderGivesNoLineHere()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].OrderDate = null;
        sides.Csps[0] = sides.Csps[0] with { CreatedAtUtc = default };
        sides.Csps.RemoveAt(1);

        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("person", "person")]
    [InlineData("time", "time")]
    [InlineData("from status", "from status")]
    [InlineData("to status", "to status")]
    [InlineData("no row", "row count")]
    [InlineData("two rows", "row count")]
    [InlineData("not read", "row count")]
    public void AStatusHistoryThatDiffersNamesThePart(string change, string part)
    {
        var sides = ReconcileTestSides.Clean();
        var row = sides.Csps[0].StatusChanges.ShouldNotBeNull().ShouldHaveSingleItem();

        sides.Csps[0] = sides.Csps[0] with
        {
            StatusChanges = change switch
            {
                "person" => [row with { ChangedById = ReconcileTestSides.Staff }],
                "time" => [row with { ChangedAtUtc = row.ChangedAtUtc + TimeSpan.FromMilliseconds(1) }],
                "from status" => [row with { FromStatus = OrderStatus.Pending }],
                "to status" => [row with { ToStatus = OrderStatus.Pending }],
                "no row" => [],
                "two rows" => [row, row],
                _ => null,
            },
        };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, $"status history: {part} differs")]);
    }

    [Fact]
    public void AnOrderStatusThatDiffersByItselfIsReportedByTheRowCheckOnly()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Status = OrderStatus.Pending };

        sides.Compare().Unexplained.ShouldBe([new UnexplainedLine("Order rows", FirstOrder, "order status differs")]);
    }

    // The import writes the order and its history row from one status, so a wrong mapping changes both.
    [Fact]
    public void AStatusThatIsWrongOnTheOrderAndItsHistoryRowGivesOneLineInEachArea()
    {
        var sides = ReconcileTestSides.Clean();
        var order = sides.Csps[0];
        var row = order.StatusChanges.ShouldNotBeNull().ShouldHaveSingleItem();
        sides.Csps[0] = order with { Status = OrderStatus.Pending, StatusChanges = [row with { ToStatus = OrderStatus.Pending }] };

        sides.Compare().Unexplained.ShouldBe(
        [
            new UnexplainedLine("Order rows", FirstOrder, "order status differs"),
            new UnexplainedLine(Area, FirstOrder, "status history: to status differs"),
        ]);
    }

    [Theory]
    [InlineData(500, 300, "Payer One")]
    [InlineData(400, 400, "Payer Two")]
    public void SwappedReceiversOnTwoPaymentsAreUnexplained(int firstAmount, int secondAmount, string secondPayer)
    {
        var sides = WithAMatchedUser(null);
        var paid = sides.Payments[0];
        paid.Amount = firstAmount;
        sides.Payments.Add(new FullPaymentsRow { PaymentId = 4, OrderId = 1, PaidBy = secondPayer, PaidTo = "ada.user", Amount = secondAmount, IsDeleted = false, PaymentDate = paid.PaymentDate });
        var order = sides.Csps[0];
        var first = order.Payments[0] with { Amount = firstAmount };
        var second = first with { Amount = secondAmount, Note = secondPayer, ReceivedByUserId = Account };
        sides.Csps[0] = order with { Payments = [first, second] };
        sides.Compare().Unexplained.ShouldBeEmpty();

        sides.Csps[0] = order with { Payments = [first with { ReceivedByUserId = Account }, second with { ReceivedByUserId = LegacyHolder.Id }] };

        sides.Compare().Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe([new UnexplainedLine(Area, FirstOrder, "payment rows differ: values are on other rows")]);
    }

    [Fact]
    public void ASwapIsStillReportedWhenATextAlsoChanged()
    {
        var sides = ReconcileTestSides.Clean();
        var order = sides.Csps[0];
        var item = order.Items[0];
        var other = order.Items[1];

        // The two items trade their last-changed person while one description also moves, which the text area reports.
        sides.Items[0].UpdatedBy = "nobody";
        sides.Csps[0] = order with { Items = [item with { Description = "Other" }, other with { UpdatedById = LegacyHolder.Id, UpdatedAtUtc = other.CreatedAtUtc }] };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, "item rows differ: values are on other rows")]);
    }

    [Theory]
    [InlineData("item", "created by")]
    [InlineData("item", "created time")]
    [InlineData("item", "last changed by")]
    [InlineData("item", "last changed time")]
    [InlineData("payment", "created by")]
    [InlineData("payment", "created time")]
    [InlineData("payment", "last changed by")]
    [InlineData("payment", "last changed time")]
    [InlineData("payment", "received by")]
    [InlineData("discount", "created by")]
    [InlineData("discount", "created time")]
    [InlineData("discount", "last changed by")]
    [InlineData("discount", "last changed time")]
    [InlineData("order expense", "created by")]
    [InlineData("order expense", "created time")]
    [InlineData("order expense", "last changed by")]
    [InlineData("order expense", "last changed time")]
    [InlineData("order expense", "paid by")]
    public void AWrongPersonOrTimeOnARowOfAnOrderIsNamed(string kind, string field)
    {
        var sides = ReconcileTestSides.Clean();
        var order = sides.Csps[0];
        var item = order.Items[0];
        var payment = order.Payments[0];
        var discount = order.Discounts[0];
        var expense = order.Expenses[0];
        var staff = ReconcileTestSides.Staff;
        var millisecond = TimeSpan.FromMilliseconds(1);

        sides.Csps[0] = (kind, field) switch
        {
            ("item", "created by") => order with { Items = [item with { CreatedById = staff }, order.Items[1]] },
            ("item", "created time") => order with { Items = [item with { CreatedAtUtc = item.CreatedAtUtc + millisecond }, order.Items[1]] },
            ("item", "last changed by") => order with { Items = [item with { UpdatedById = staff }, order.Items[1]] },
            ("item", "last changed time") => order with { Items = [item with { UpdatedAtUtc = item.CreatedAtUtc }, order.Items[1]] },
            ("payment", "created by") => order with { Payments = [payment with { CreatedById = staff }] },
            ("payment", "created time") => order with { Payments = [payment with { CreatedAtUtc = payment.CreatedAtUtc + millisecond }] },
            ("payment", "last changed by") => order with { Payments = [payment with { UpdatedById = staff }] },
            ("payment", "last changed time") => order with { Payments = [payment with { UpdatedAtUtc = payment.CreatedAtUtc }] },
            ("payment", "received by") => order with { Payments = [payment with { ReceivedByUserId = staff }] },
            ("discount", "created by") => order with { Discounts = [discount with { CreatedById = staff }] },
            ("discount", "created time") => order with { Discounts = [discount with { CreatedAtUtc = discount.CreatedAtUtc + millisecond }] },
            ("discount", "last changed by") => order with { Discounts = [discount with { UpdatedById = staff }] },
            ("discount", "last changed time") => order with { Discounts = [discount with { UpdatedAtUtc = discount.CreatedAtUtc }] },
            ("order expense", "created by") => order with { Expenses = [expense with { CreatedById = staff }] },
            ("order expense", "created time") => order with { Expenses = [expense with { CreatedAtUtc = expense.CreatedAtUtc + millisecond }] },
            ("order expense", "last changed by") => order with { Expenses = [expense with { UpdatedById = staff }] },
            ("order expense", "last changed time") => order with { Expenses = [expense with { UpdatedAtUtc = expense.CreatedAtUtc }] },
            ("order expense", "paid by") => order with { Expenses = [expense with { PaidByUserId = staff }] },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Not a checked field."),
        };

        var result = sides.Compare();

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, $"{kind} rows differ: {field}")]);
        result.Passed.ShouldBeFalse();
    }

    [Theory]
    [InlineData("ada.user", false)]
    [InlineData(null, true)]
    [InlineData("   ", false)]
    public void ALastChangedStampTakesWhatTheLegacyRowLacks(string? updatedBy, bool timed)
    {
        var sides = WithAMatchedUser(null);
        var changed = new DateTime(2025, 3, 5, 6, 0, 0, DateTimeKind.Unspecified);
        sides.Expenses[1].UpdatedBy = updatedBy;
        sides.Expenses[1].UpdatedDate = timed ? changed : null;
        var order = sides.Csps[0];
        var expense = order.Expenses[0];
        var line = new UnexplainedLine(Area, FirstOrder, "order expense rows differ: last changed by, last changed time");

        // A name with no time takes the row's own created time, a time with no name takes the holder, and neither means no stamp.
        CspsOrderExpense? expected = (updatedBy?.Trim(), timed) switch
        {
            ("ada.user", false) => expense with { UpdatedById = Account, UpdatedAtUtc = expense.CreatedAtUtc },
            (null, true) => expense with { UpdatedById = LegacyHolder.Id, UpdatedAtUtc = new DateTimeOffset(changed, TimeSpan.Zero) },
            _ => null,
        };

        if (expected is null)
        {
            Lines(sides).ShouldBeEmpty();
            sides.Csps[0] = order with { Expenses = [expense with { UpdatedById = LegacyHolder.Id, UpdatedAtUtc = expense.CreatedAtUtc }] };
            Lines(sides).ShouldBe([line]);
        }
        else
        {
            Lines(sides).ShouldBe([line]);
            sides.Csps[0] = order with { Expenses = [expected] };
            Lines(sides).ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData("item")]
    [InlineData("discount")]
    public void AnItemOrDiscountIsCreatedAtItsOwnDateElseAtItsOrdersCreatedTime(string kind)
    {
        var sides = ReconcileTestSides.Clean();
        var order = sides.Csps[1];
        var line = new UnexplainedLine(Area, SecondOrder, $"{kind} rows differ: created time");
        CspsOrder CreatedAt(DateTimeOffset time) => kind == "item"
            ? order with { Items = [order.Items[0] with { CreatedAtUtc = time }] }
            : order with { Discounts = [order.Discounts[0] with { CreatedAtUtc = time }] };

        // Without a date of its own it shares its order's created time, the tie step included.
        sides.Csps[1] = CreatedAt(sides.Csps[0].CreatedAtUtc);
        Lines(sides).ShouldBe([line]);

        var own = new DateTime(2025, 3, 5, 9, 0, 0, DateTimeKind.Unspecified);
        if (kind == "item")
        {
            sides.Items[2].CreatedDate = own;
        }
        else
        {
            sides.Discounts[1].DiscountDate = own;
        }

        sides.Csps[1] = order;
        Lines(sides).ShouldBe([line]);
        sides.Csps[1] = CreatedAt(new DateTimeOffset(own, TimeSpan.Zero));
        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void AnExpenseWithNoSpentDateDiffersAndDoesNotStopTheCheck()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Expenses[1].SpentDate = null;

        Lines(sides).ShouldContain(new UnexplainedLine(Area, FirstOrder, "order expense rows differ: created time"));
    }

    [Theory]
    [InlineData("item price")]
    [InlineData("item text")]
    [InlineData("payment amount")]
    [InlineData("payment date")]
    [InlineData("payment text")]
    [InlineData("discount amount")]
    [InlineData("discount text")]
    [InlineData("expense amount")]
    [InlineData("expense date")]
    [InlineData("expense text")]
    public void AMovedAmountDateOrTextGivesNoLineHere(string change)
    {
        var sides = ReconcileTestSides.Clean();
        var order = sides.Csps[0];
        var item = order.Items[0];
        var payment = order.Payments[0];
        var discount = order.Discounts[0];
        var expense = order.Expenses[0];

        sides.Csps[0] = change switch
        {
            "item price" => order with { Items = [item with { UnitPrice = item.UnitPrice + 1m }, order.Items[1]] },
            "item text" => order with { Items = [item with { Description = "Other" }, order.Items[1]] },
            "payment amount" => order with { Payments = [payment with { Amount = payment.Amount + 1m }] },
            "payment date" => order with { Payments = [payment with { PaymentDate = payment.PaymentDate.AddDays(1) }] },
            "payment text" => order with { Payments = [payment with { Note = "Other" }] },
            "discount amount" => order with { Discounts = [discount with { Value = discount.Value + 1m }] },
            "discount text" => order with { Discounts = [discount with { Reason = "Other" }] },
            "expense amount" => order with { Expenses = [expense with { Amount = expense.Amount + 1m }] },
            "expense date" => order with { Expenses = [expense with { ExpenseDate = expense.ExpenseDate.AddDays(1) }] },
            "expense text" => order with { Expenses = [expense with { Description = "Other" }] },
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Not a moved value."),
        };

        Lines(sides).ShouldBeEmpty();
        sides.Compare().Passed.ShouldBeFalse();
    }

    [Theory]
    [InlineData("missing item", 2)]
    [InlineData("extra payment", 1)]
    [InlineData("missing discount", 1)]
    [InlineData("extra order expense", 1)]
    public void AMissingOrExtraRowGivesNoLineHereAndItsKindIsNotCounted(string change, int skipped)
    {
        var sides = ReconcileTestSides.Clean();
        var compared = sides.Compare().PeopleAndTimesCompared;
        var order = sides.Csps[0];
        var staff = ReconcileTestSides.Staff;

        // A wrong creator on a remaining row shows that the whole kind is left to the count check.
        sides.Csps[0] = change switch
        {
            "missing item" => order with { Items = [order.Items[1] with { CreatedById = staff }] },
            "extra payment" => order with { Payments = [order.Payments[0], order.Payments[0] with { CreatedById = staff }] },
            "missing discount" => order with { Discounts = [] },
            "extra order expense" => order with { Expenses = [order.Expenses[0], order.Expenses[0] with { CreatedById = staff }] },
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Not a changed row count."),
        };

        Lines(sides).ShouldBeEmpty();
        sides.Compare().PeopleAndTimesCompared.ShouldBe(compared - skipped);
    }

    [Theory]
    [InlineData("created by")]
    [InlineData("created time")]
    [InlineData("last changed by")]
    [InlineData("last changed time")]
    [InlineData("paid by")]
    public void AWrongPersonOrTimeOnACompanyExpenseIsNamed(string field)
    {
        var sides = ReconcileTestSides.Clean();
        var expense = sides.Company[0];
        var staff = ReconcileTestSides.Staff;

        sides.Company[0] = field switch
        {
            "created by" => expense with { CreatedById = staff },
            "created time" => expense with { CreatedAtUtc = expense.CreatedAtUtc + TimeSpan.FromMilliseconds(1) },
            "last changed by" => expense with { UpdatedById = staff },
            "last changed time" => expense with { UpdatedAtUtc = expense.CreatedAtUtc },
            "paid by" => expense with { PaidByUserId = staff },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Not a checked field."),
        };

        var result = sides.Compare();

        Lines(sides).ShouldBe([new UnexplainedLine(Area, CompanyExpense, $"company expense: {field} differs")]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public void TwoWrongFieldsOfACompanyExpenseShareOneLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Company[0] = sides.Company[0] with { CreatedById = ReconcileTestSides.Staff, PaidByUserId = ReconcileTestSides.Staff };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, CompanyExpense, "company expense: created by, paid by differ")]);
    }

    [Fact]
    public void ACompanyExpenseWithNoSpentDateDiffersAndDoesNotStopTheCheck()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Expenses[0].SpentDate = null;

        Lines(sides).ShouldBe([new UnexplainedLine(Area, CompanyExpense, "company expense: created time differs")]);
    }

    [Fact]
    public void AnotherCompanyExpenseValueOrIdGivesNoLineHere()
    {
        var sides = ReconcileTestSides.Clean();
        var expense = sides.Company[0];

        sides.Company[0] = expense with { Amount = 1m, ExpenseDate = expense.ExpenseDate.AddDays(1), Description = "Other" };
        Lines(sides).ShouldBeEmpty();

        // The count and row checks report an id that has no twin on the other side.
        sides.Company[0] = expense with { LegacyId = 77, CreatedById = ReconcileTestSides.Staff };
        Lines(sides).ShouldBeEmpty();
        sides.Compare().PeopleAndTimesCompared.ShouldBe(11);
    }

    [Fact]
    public async Task AnImportedCompanyExpensesPeopleAndTimesAreReadFromTheTarget()
    {
        const int legacyId = 100;
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            await harness.Restore.AddRowAsync(
                new FullExpensesRow
                {
                    ExpenseId = legacyId,
                    IsCompanyExpenses = true,
                    Description = "Sample rent",
                    Amount = 10m,
                    SpentDate = new DateTime(2025, 6, 1, 4, 0, 0, DateTimeKind.Unspecified),
                    PaidBy = FakeLegacyRestore.AdminUserName,
                    UpdatedBy = FakeLegacyRestore.CompanyUserName,
                    UpdatedDate = new DateTime(2025, 6, 2, 4, 0, 0, DateTimeKind.Unspecified),
                },
                token);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var other = await AddAccountAsync(harness);
            var request = new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null);
            var clean = await ReconcileCommand.RunAsync(request, token);
            clean.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, clean.Result.Unexplained));

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var rows = context.CompanyExpenses.Where(static expense => expense.LegacyId == legacyId);
                var stored = await rows.AsNoTracking().SingleAsync(token);
                var target = await TargetReadContext.OpenAsync(harness.Target.ConnectionString, token);
                await using (target.ConfigureAwait(false))
                {
                    var read = (await CspsSide.ReadAsync(target, token)).CompanyExpenses.Single(static expense => expense.LegacyId == legacyId);

                    stored.UpdatedById.ShouldNotBeNull();
                    stored.UpdatedAtUtc.ShouldNotBeNull();
                    (read.CreatedById, read.CreatedAtUtc, read.UpdatedById, read.UpdatedAtUtc)
                        .ShouldBe((stored.CreatedById, stored.CreatedAtUtc, stored.UpdatedById, stored.UpdatedAtUtc));
                }

                await rows.ExecuteUpdateAsync(
                    set => set.SetProperty(static expense => expense.CreatedById, other).SetProperty(static expense => expense.CreatedAtUtc, Now)
                        .SetProperty(static expense => expense.UpdatedById, other).SetProperty(static expense => expense.UpdatedAtUtc, Now)
                        .SetProperty(static expense => expense.PaidByUserId, other),
                    token);
            }

            var outcome = await ReconcileCommand.RunAsync(request, token);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe(
            [
                new UnexplainedLine(Area, "Company expense 100", "company expense: created by, created time, last changed by, last changed time, paid by differ"),
            ]);
        }
    }

    [Fact]
    public async Task AMovedPersonOrTimeOnEachRowOfAnImportedOrderMakesTheReconcileExitTwo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var other = await AddAccountAsync(harness);
            var request = new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null);
            (await ReconcileCommand.RunAsync(request, token)).ExitCode.ShouldBe(ReconcileCommand.Passed);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var order = await context.Orders.Where(static order => order.Number == FirstOrder).Select(static order => order.Id).SingleAsync(token);
                await context.Set<OrderItem>().Where(row => row.OrderId == order).ExecuteUpdateAsync(
                    set => set.SetProperty(static row => row.CreatedById, other).SetProperty(static row => row.CreatedAtUtc, Now)
                        .SetProperty(static row => row.UpdatedById, other).SetProperty(static row => row.UpdatedAtUtc, Now),
                    token);
                await context.Set<OrderPayment>().Where(row => row.OrderId == order).ExecuteUpdateAsync(
                    set => set.SetProperty(static row => row.CreatedById, other).SetProperty(static row => row.CreatedAtUtc, Now)
                        .SetProperty(static row => row.UpdatedById, other).SetProperty(static row => row.UpdatedAtUtc, Now)
                        .SetProperty(static row => row.ReceivedByUserId, other),
                    token);
                await context.Set<OrderDiscount>().Where(row => row.OrderId == order).ExecuteUpdateAsync(
                    set => set.SetProperty(static row => row.CreatedById, other).SetProperty(static row => row.CreatedAtUtc, Now)
                        .SetProperty(static row => row.UpdatedById, other).SetProperty(static row => row.UpdatedAtUtc, Now),
                    token);
                await context.Set<OrderExpense>().Where(row => row.OrderId == order).ExecuteUpdateAsync(
                    set => set.SetProperty(static row => row.CreatedById, other).SetProperty(static row => row.CreatedAtUtc, Now)
                        .SetProperty(static row => row.UpdatedById, other).SetProperty(static row => row.UpdatedAtUtc, Now)
                        .SetProperty(static row => row.PaidByUserId, other),
                    token);
            }

            var outcome = await ReconcileCommand.RunAsync(request, token);

            const string stamps = "created by, created time, last changed by, last changed time";
            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.Where(static line => line.Area != ReconcileArea.MoneyOnHand).ShouldBe(
            [
                new UnexplainedLine(Area, FirstOrder, $"item rows differ: {stamps}"),
                new UnexplainedLine(Area, FirstOrder, $"payment rows differ: {stamps}, received by"),
                new UnexplainedLine(Area, FirstOrder, $"discount rows differ: {stamps}"),
                new UnexplainedLine(Area, FirstOrder, $"order expense rows differ: {stamps}, paid by"),
            ]);
        }
    }

    [Fact]
    public async Task AMovedStatusHistoryRowOfAnImportedOrderMakesTheReconcileExitTwo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var other = await AddAccountAsync(harness);
            var request = new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null);
            (await ReconcileCommand.RunAsync(request, token)).ExitCode.ShouldBe(ReconcileCommand.Passed);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var history = context.Set<OrderStatusChange>().Where(static change => change.Order.Number == FirstOrder);
                var row = await history.AsNoTracking().SingleAsync(token);

                (await history.ExecuteUpdateAsync(set => set.SetProperty(static change => change.ChangedById, other), token)).ShouldBe(1);
                await ShouldExitTwoAsync(request, "status history: person differs");

                var later = row.ChangedAtUtc + TimeSpan.FromMilliseconds(1);
                await history.ExecuteUpdateAsync(set => set.SetProperty(static change => change.ChangedById, row.ChangedById).SetProperty(static change => change.ChangedAtUtc, later), token);
                await ShouldExitTwoAsync(request, "status history: time differs");
            }
        }
    }

    [Fact]
    public async Task AnImportedOrdersStampsAreReadFromTheTarget()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var stored = await context.Orders.AsNoTracking().SingleAsync(static order => order.Number == FirstOrder, token);
                var target = await TargetReadContext.OpenAsync(harness.Target.ConnectionString, token);
                await using (target.ConfigureAwait(false))
                {
                    var read = (await CspsSide.ReadAsync(target, token)).Orders.Single(static order => order.Number == FirstOrder);

                    stored.UpdatedById.ShouldNotBeNull();
                    stored.UpdatedAtUtc.ShouldNotBeNull();
                    (read.CreatedAtUtc, read.UpdatedById, read.UpdatedAtUtc, read.StatusChangedAtUtc)
                        .ShouldBe((stored.CreatedAtUtc, stored.UpdatedById, stored.UpdatedAtUtc, stored.StatusChangedAtUtc));
                }
            }
        }
    }

    [Fact]
    public async Task AWrongCreatorOnAnImportedOrderMakesTheReconcileExitTwo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var other = await AddAccountAsync(harness);
            using var folder = new ReportTempFolder();
            var request = folder.RequestFor(harness.Restore.ConnectionString, harness.Target.ConnectionString, Now);
            var clean = await ReconcileCommand.RunAsync(request with { PrivateReportFolder = null }, token);
            clean.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, clean.Result.Unexplained));
            (await File.ReadAllTextAsync(folder.SummaryPath, token)).Split('\n').ShouldContain("People and times: 14 records compared, 0 differences.");

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var moved = await context.Orders.Where(static order => order.Number == FirstOrder)
                    .ExecuteUpdateAsync(set => set.SetProperty(static order => order.CreatedById, other), token);
                moved.ShouldBe(1);
            }

            var outcome = await ReconcileCommand.RunAsync(request, token);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
            AreaCells(ReportTempFolder.Section(await folder.ReadPrivateAsync(), "Rejected")).ShouldBe([Area]);
            var summary = await File.ReadAllTextAsync(folder.SummaryPath, token);
            AreaCells(ReportTempFolder.Section(summary, "Rejected by area")).ShouldBe([Area]);
            summary.Split('\n').ShouldContain("People and times: 14 records compared, 1 differences.");
        }
    }

    private static async Task ShouldExitTwoAsync(ReconcileRequest request, string reason)
    {
        var outcome = await ReconcileCommand.RunAsync(request, TestContext.Current.CancellationToken);

        outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
        outcome.Result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, reason)]);
    }

    // Gives one dated part of the first order the given date. The deleted payment and the company expense are no part of the imported order.
    private static void SetDate(ReconcileTestSides sides, string part, DateTime date)
    {
        switch (part)
        {
            case "item created":
                sides.Items[0].CreatedDate = date;
                break;
            case "item changed":
                sides.Items[0].UpdatedDate = date;
                break;
            case "payment date":
                sides.Payments[0].PaymentDate = date;
                break;
            case "payment changed":
                sides.Payments[0].UpdatedDate = date;
                break;
            case "deleted payment":
                sides.Payments[1].PaymentDate = date;
                sides.Payments[1].UpdatedDate = date;
                break;
            case "discount changed":
                sides.Discounts[0].UpdateDate = date;
                break;
            case "discount date":
                sides.Discounts[0].DiscountDate = date;
                break;
            case "expense spent":
                sides.Expenses[1].SpentDate = date;
                break;
            case "expense changed":
                sides.Expenses[1].UpdatedDate = date;
                break;
            case "company expense":
                sides.Expenses[0].OrderId = 1;
                sides.Expenses[0].SpentDate = date;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(part), part, "Not a dated part.");
        }
    }

    // The line of the row whose date SetDate moved.
    private static string PartReason(string part) => part switch
    {
        "item created" => "item rows differ: created time",
        "item changed" => "item rows differ: last changed by, last changed time",
        "payment date" => "payment rows differ: created time",
        "payment changed" => "payment rows differ: last changed by, last changed time",
        "discount changed" => "discount rows differ: last changed by, last changed time",
        "expense spent" => "order expense rows differ: created time",
        "expense changed" => "order expense rows differ: last changed by, last changed time",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Not a dated part."),
    };

    // Stamps the stored row that goes with the date SetDate moved. A time with no name takes the holder.
    private static void StampPart(ReconcileTestSides sides, string part, DateTimeOffset time)
    {
        var order = sides.Csps[0];
        var holder = LegacyHolder.Id;
        sides.Csps[0] = part switch
        {
            "item created" => order with { Items = [order.Items[0] with { CreatedAtUtc = time }, order.Items[1]] },
            "item changed" => order with { Items = [order.Items[0] with { UpdatedById = holder, UpdatedAtUtc = time }, order.Items[1]] },
            "payment date" => order with { Payments = [order.Payments[0] with { CreatedAtUtc = time }] },
            "payment changed" => order with { Payments = [order.Payments[0] with { UpdatedById = holder, UpdatedAtUtc = time }] },
            "discount changed" => order with { Discounts = [order.Discounts[0] with { UpdatedById = holder, UpdatedAtUtc = time }] },
            "expense spent" => order with { Expenses = [order.Expenses[0] with { CreatedAtUtc = time }] },
            "expense changed" => order with { Expenses = [order.Expenses[0] with { UpdatedById = holder, UpdatedAtUtc = time }] },
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Not a dated part."),
        };
    }

    // What a wrong created time on an order gives: the order, and the parts that were created with it.
    private static List<UnexplainedLine> CreatedTimeLines(string order) =>
    [
        new(Area, order, "order: created time differs"),
        new(Area, order, "item rows differ: created time"),
        new(Area, order, "discount rows differ: created time"),
    ];

    // The same line on screen, in the committed summary and in the private report's Summary.
    private static void ShouldSay(ReconciliationResult result, RowComparisonResult rows, string line)
    {
        result.SummaryLines().ShouldContain(line);
        CommittedSummary.Render(result, rows, "created", "updated").Split('\n').ShouldContain(line);
        var report = PrivateReport.Render(result, rows, new Dictionary<Guid, string>(), "stamp");
        ReportTempFolder.Section(report, "Summary").Split('\n').ShouldContain("- " + line);
    }

    // The clean pair with one legacy user paired to a staff account, and the first order's creator text set.
    private static ReconcileTestSides WithAMatchedUser(string? createdBy)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Users.Add(new FullAspNetUsersRow { Id = "U1", UserName = "ada.user", Email = Email, FirstName = "Ada", LastName = "Alpha" });
        sides.StaffAccounts.Add(new StaffAccount(Account, Email, "Ada", "Alpha", true, false));
        sides.Orders[0].CreatedBy = createdBy;
        return sides;
    }

    // The holder is wrong for the first order, and the matched account is right.
    private static void ShouldExpectTheAccount(ReconcileTestSides sides)
    {
        sides.Csps[0] = sides.Csps[0] with { CreatedById = LegacyHolder.Id };
        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
        sides.Csps[0] = sides.Csps[0] with { CreatedById = Account };
        Lines(sides).ShouldBeEmpty();
    }

    private static List<UnexplainedLine> Lines(ReconcileTestSides sides) =>
        [.. sides.Compare().Unexplained.Where(static line => line.Area == Area)];

    // The first cell of every table row under the header row.
    private static List<string> AreaCells(string section) =>
        [.. section.Split('\n').Where(static line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(1).Select(static line => line.Split('|')[1].Trim())];

    // A second account in the target that no legacy person matches, so a creator can be moved to it.
    private static async Task<Guid> AddAccountAsync(ToolHarness harness)
    {
        const string email = "zed@example.invalid";
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var id = Guid.NewGuid();
            context.Users.Add(new ApplicationUser
            {
                Id = id,
                FirstName = "Zed",
                LastName = "Zero",
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            return id;
        }
    }
}
