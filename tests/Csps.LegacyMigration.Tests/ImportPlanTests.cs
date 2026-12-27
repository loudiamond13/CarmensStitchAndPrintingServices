using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Planning;
using Csps.LegacyMigration.Reading;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-01, D-02, D-38, D-47, D-52, D-53, 15 D-06, D-41, D-44 and 17 D-36: the plan checks every legacy row before any write, over in-memory rows
/// and no database. Made-up rows only.
/// </summary>
public sealed partial class ImportPlanTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly Guid Garments = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid StaffAda = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StaffBea = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTime OrderDate = new(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);

    private static readonly IReadOnlyDictionary<int, string?> Statuses = new Dictionary<int, string?> { [1] = "Open", [2] = "In Progress", [3] = "Completed" };

    [Fact]
    public void AnEmptyLegacySetGivesEmptyListsAndNoRejection()
    {
        var plan = Plan(Set());

        plan.Orders.ShouldBeEmpty();
        plan.CompanyExpenses.ShouldBeEmpty();
        plan.Transformed.ShouldBeEmpty();
        plan.Listed.ShouldBeEmpty();
        plan.Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void AGoodSetGivesTheOrdersInLegacyIdOrderAndNoRejection()
    {
        var set = Set(
            orders: [Order(3), Order(1), Order(2)],
            items: [Item(1, 3), Item(2, 1), Item(3, 2)]);

        var plan = Plan(set);

        plan.Rejected.ShouldBeEmpty();
        plan.Orders.Select(static order => order.LegacyId).ShouldBe([1, 2, 3]);
        plan.Orders.ShouldAllBe(static order => order.Snapshot != null);
    }

    [Fact]
    public void AStoredBalanceOffByOneCentavoIsRejectedNamingTheFigureAndNotTheAmount()
    {
        var order = Order(1);
        order.TotalBalance += 0.01m;

        var plan = Plan(Set(orders: [order], items: [Item(1, 1)]));

        var note = plan.Rejected.ShouldHaveSingleItem();
        note.ShouldBe(new PlanNote(LegacyReasons.Orders, 1, PlanReasons.TotalsDiffer, "balance"));
        note.Detail.ShouldNotBeNull().ShouldNotContain("0.01");
    }

    [Theory]
    [InlineData("total")]
    [InlineData("discount")]
    [InlineData("paid")]
    [InlineData("balance")]
    [InlineData("expenses")]
    public void EachStoredFigureThatDiffersIsNamed(string figure)
    {
        var order = Order(1);
        switch (figure)
        {
            case "total": order.TotalAmount += 1m; break;
            case "discount": order.TotalDiscount += 1m; break;
            case "paid": order.PaidAmount += 1m; break;
            case "balance": order.TotalBalance += 1m; break;
            default: order.TotalExpenses += 1m; break;
        }

        var plan = Plan(Set(orders: [order], items: [Item(1, 1)]));

        plan.Rejected.ShouldBe([new PlanNote(LegacyReasons.Orders, 1, PlanReasons.TotalsDiffer, figure)]);
    }

    [Fact]
    public void MatchingStoredTotalsPassAndTrailingZerosDoNotMatter()
    {
        var order = Order(1);
        order.TotalAmount = 300.0000m;
        order.TotalBalance = 300.00m;

        Plan(Set(orders: [order], items: [Item(1, 1)])).Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderThatStoresNoTotalIsListedAsItsOwnLineAndDoesNotBlock()
    {
        var order = Order(1);
        order.TotalAmount = null;

        var plan = Plan(Set(orders: [order], items: [Item(1, 1)]));

        plan.Rejected.ShouldBeEmpty();
        plan.Listed.ShouldBe([new PlanNote(LegacyReasons.Orders, 1, PlanReasons.TotalsNotStored)]);
    }

    [Fact]
    public void ASoftDeletedOrderIsARejectedRow()
    {
        var order = Order(7);
        order.IsDeleted = true;

        var plan = Plan(Set(orders: [order], items: [Item(1, 7)]));

        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Orders, 7, LegacyReasons.OrderDeleted));
    }

    [Fact]
    public void AnOrderOfAnotherTypeThanTheMostCarriedOneIsRefused()
    {
        var other = Order(1);
        other.OrderTypeId = 2;

        var plan = Plan(Set(orders: [other, Order(2)], items: [Item(1, 1), Item(2, 2)]));

        plan.Rejected.ShouldBe([new PlanNote(LegacyReasons.Orders, 1, LegacyReasons.OrderTypeNotGarments)]);
    }

    [Fact]
    public void WhenEveryOrderCarriesTheSecondTypeThatTypeIsUsedAndNothingIsRefused()
    {
        var plan = Plan(Set(orders: [Order(1, type: 2), Order(2, type: 2)], items: [Item(1, 1), Item(2, 2)]));

        plan.Rejected.ShouldBeEmpty();
        plan.Skipped.Where(static row => row.Entity == PlanReasons.OrderTypes).Select(static row => row.Key).ShouldBe(["1"]);
    }

    [Fact]
    public void TheTypeTheMostOrdersCarryIsUsedAndTheOtherOrdersAreRefused()
    {
        var plan = Plan(Set(orders: [Order(1, type: 1), Order(2, type: 2), Order(3, type: 1)], items: [Item(1, 1), Item(2, 2), Item(3, 3)]));

        plan.Rejected.ShouldBe([new PlanNote(LegacyReasons.Orders, 2, LegacyReasons.OrderTypeNotGarments)]);
        plan.Skipped.Where(static row => row.Entity == PlanReasons.OrderTypes).Select(static row => row.Key).ShouldBe(["2"]);
    }

    [Fact]
    public void AOneToOneTieGoesToTheLowestTypeId()
    {
        var plan = Plan(Set(orders: [Order(1, type: 2), Order(2, type: 1)], items: [Item(1, 1), Item(2, 2)]));

        plan.Rejected.ShouldBe([new PlanNote(LegacyReasons.Orders, 1, LegacyReasons.OrderTypeNotGarments)]);
    }

    [Fact]
    public void AnOrderWithNoTypeOrAnUnknownTypeIsRefused()
    {
        var none = Order(2);
        none.OrderTypeId = null;

        var plan = Plan(Set(orders: [Order(1), none, Order(3, type: 9)], items: [Item(1, 1), Item(2, 2), Item(3, 3)]));

        plan.Rejected.ShouldBe([new PlanNote(LegacyReasons.Orders, 2, LegacyReasons.OrderTypeNotGarments), new PlanNote(LegacyReasons.Orders, 3, LegacyReasons.OrderTypeNotGarments)]);
    }

    [Fact]
    public void OnlyAStatusThatHadACategoryIsListedAsCategoryDropped()
    {
        var plan = Plan(Set(orders: [Order(1)], items: [Item(1, 1)], statusIdsWithCategory: [3]));

        plan.Skipped.Where(static row => row.Entity == PlanReasons.Statuses).ShouldBe([new SkippedRow(PlanReasons.Statuses, "3", PlanReasons.StatusCategoryDropped, "15 D-18")]);
    }

    [Fact]
    public void WithNoStatusCategoryNoStatusIsListed()
    {
        var plan = Plan(Set(orders: [Order(1)], items: [Item(1, 1)], statusIdsWithCategory: []));

        plan.Skipped.ShouldNotContain(static row => row.Entity == PlanReasons.Statuses);
    }

    [Fact]
    public void WithNoOrderTypeInTheRestoreEveryOrderIsRefused()
    {
        var plan = Plan(Set(orders: [Order(1)], items: [Item(1, 1)], orderTypes: []));

        plan.Rejected.ShouldBe([new PlanNote(LegacyReasons.Orders, 1, LegacyReasons.OrderTypeNotGarments)]);
    }

    [Fact]
    public void GoodTransfersAreInThePlanInLegacyIdOrderWithTheirAmountsAtTwoDecimals()
    {
        var plan = TransferPlan(Transfer(9, "bea", "ada", 20.5000m), Transfer(4, "ada", "bea", 10m));

        plan.Rejected.ShouldBeEmpty();
        plan.Skipped.ShouldNotContain(static row => row.Entity == LegacyReasons.Transfers);
        plan.Transfers.Select(static transfer => transfer.LegacyId).ShouldBe([4, 9]);
        plan.Transfers.Select(static transfer => transfer.Import.ShouldNotBeNull().Amount).ShouldBe([10m, 20.5m]);
        plan.Transformed.ShouldBe([new PlanNote(LegacyReasons.Transfers, 9, LegacyReasons.MoneyTwoDecimals)]);
    }

    [Fact]
    public void ATransferWithoutTwoMatchedPeopleIsRejectedAndNeverLeftOut()
    {
        var plan = TransferPlan(Transfer(1, "nobody-a", "nobody-b", 10m), Transfer(2, "ada", "nobody-b", 10m), Transfer(3, "ada", "ada", 10m), Transfer(4, "ada", "bea", 10m));

        plan.Skipped.ShouldNotContain(static row => row.Entity == LegacyReasons.Transfers);
        plan.Rejected.ShouldBe(
        [
            new PlanNote(LegacyReasons.Transfers, 1, "transfer.not-two-people"),
            new PlanNote(LegacyReasons.Transfers, 2, "transfer.not-two-people"),
            new PlanNote(LegacyReasons.Transfers, 3, "transfer.not-two-people"),
        ]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void ATransferTheDomainRefusesIsRejectedWithItsCodeAndFieldAndNoAmount(int amount)
    {
        var note = TransferPlan(Transfer(1, "ada", "bea", amount)).Rejected.ShouldHaveSingleItem();

        (note.Entity, note.LegacyId, note.ReasonKey).ShouldBe((LegacyReasons.Transfers, 1, PlanReasons.TransferRulesRefused));
        note.Detail.ShouldNotBeNull().ShouldEndWith(": amount");
        PrintableDetail().IsMatch(note.Detail).ShouldBeTrue(note.Detail);
    }

    [Fact]
    public void ATransferDatedAfterTheRunIsRejected()
    {
        var late = Transfer(1, "ada", "bea", 10m);
        late.TransferDate = Now.UtcDateTime.AddSeconds(1);

        TransferPlan(late).Rejected.ShouldBe([new PlanNote(LegacyReasons.Transfers, 1, LegacyReasons.TimeAfterRunStart)]);
    }

    [Fact]
    public void TrimmedTextAndTwoDecimalMoneyAreListedAsTransformedWithTheirReasons()
    {
        var order = Order(1, name: "  Team  ");
        var item = Item(1, 1);
        item.Price = 100.0000m;

        var plan = Plan(Set(orders: [order], items: [item]));

        plan.Rejected.ShouldBeEmpty();
        plan.Transformed.ShouldContain(new PlanNote(LegacyReasons.Orders, 1, LegacyReasons.TextTrimmed));
        plan.Transformed.ShouldContain(new PlanNote(LegacyReasons.OrderItems, 1, LegacyReasons.MoneyTwoDecimals));
    }

    [Fact]
    public void ImagesUsersDoneFlagsStatusCategoriesAndTheUnusedOrderTypeAreSkippedWithTheirRulings()
    {
        var done = Item(1, 1);
        done.IsDone = true;
        var set = Set(orders: [Order(1)], items: [done], images: [new FullOrderImagesRow { ImageId = 4, OrderId = 1 }]);

        var plan = Plan(set);

        plan.Skipped.ShouldContain(new SkippedRow(PlanReasons.Images, "4", PlanReasons.ImageNotImported, "15 D-17"));
        plan.Skipped.ShouldContain(new SkippedRow(PlanReasons.Users, "Legacy staff 1", PlanReasons.UserNotImported, "17 D-35"));
        plan.Skipped.ShouldContain(new SkippedRow(LegacyReasons.OrderItems, "1", LegacyReasons.ItemDoneFlagDropped, "15 D-40"));
        plan.Skipped.ShouldContain(new SkippedRow(PlanReasons.Statuses, "1", PlanReasons.StatusCategoryDropped, "15 D-18"));
        plan.Skipped.ShouldContain(new SkippedRow(PlanReasons.OrderTypes, "2", PlanReasons.OrderTypeUnused, "15 D-41"));
        plan.Skipped.ShouldNotContain(static row => row.Entity == PlanReasons.OrderTypes && row.Key == "1");
    }

    [Fact]
    public void ACompanyExpenseThatNamesAnOrderAndPartsOfAnOrderOutsideTheSetAreRejected()
    {
        var company = Expense(1, orderId: 1, company: true);
        var set = Set(
            orders: [Order(1)],
            items: [Item(1, 1), Item(2, 99)],
            payments: [Payment(3, 99)],
            discounts: [Discount(4, 99)],
            expenses: [company, Expense(5, orderId: 99, company: false)]);

        var plan = Plan(set);

        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Expenses, 1, LegacyReasons.ExpenseCompanyHasOrder));
        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.OrderItems, 2, LegacyReasons.ItemNoOrder));
        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Payments, 3, LegacyReasons.PaymentNoOrder));
        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Discounts, 4, LegacyReasons.DiscountNoOrder));
        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Expenses, 5, LegacyReasons.ExpenseNoOrder));
    }

    [Fact]
    public void ATimeBeforeTheEarliestYearOrAfterTheRunStartAndAnUpdateBeforeCreationAreRejected()
    {
        var early = Order(1);
        early.OrderDate = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var late = Order(2);
        late.OrderDate = new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Unspecified);
        var updated = Item(3, 3);
        updated.CreatedDate = new DateTime(2025, 6, 2, 0, 0, 0, DateTimeKind.Unspecified);
        updated.UpdatedBy = "bea";
        updated.UpdatedDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var plan = Plan(Set(orders: [early, late, Order(3)], items: [Item(1, 1), Item(2, 2), updated]));

        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Orders, 1, LegacyReasons.TimeBeforeEarliest));
        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.Orders, 2, LegacyReasons.TimeAfterRunStart));
        plan.Rejected.ShouldContain(new PlanNote(LegacyReasons.OrderItems, 3, LegacyReasons.RowUpdatedBeforeCreated));
    }

    [Fact]
    public void ACompanyExpenseOutsideTheWindowIsRejected()
    {
        var early = Expense(1, orderId: null, company: true);
        early.SpentDate = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        Plan(Set(expenses: [early])).Rejected.ShouldBe([new PlanNote(LegacyReasons.Expenses, 1, LegacyReasons.TimeBeforeEarliest)]);
    }

    [Fact]
    public void AnOrderTheDomainRefusesIsRejectedWithItsCodeAndFieldPathsAndNoText()
    {
        var item = Item(1, 1);
        item.Price = -5m;

        var plan = Plan(Set(orders: [Order(1)], items: [item]));

        var note = plan.Rejected.ShouldHaveSingleItem();
        note.Entity.ShouldBe(LegacyReasons.Orders);
        note.LegacyId.ShouldBe(1);
        note.ReasonKey.ShouldBe(PlanReasons.OrderRulesRefused);
        note.Detail.ShouldNotBeNull().ShouldContain("items[0]");
        PrintableDetail().IsMatch(note.Detail).ShouldBeTrue(note.Detail);
    }

    [Fact]
    public void ACompanyExpenseTheDomainRefusesIsRejectedWithItsCodeAndFieldPaths()
    {
        var expense = Expense(1, orderId: null, company: true);
        expense.Amount = 0m;

        var plan = Plan(Set(expenses: [expense]));

        var note = plan.Rejected.ShouldHaveSingleItem();
        note.ReasonKey.ShouldBe(PlanReasons.ExpenseRulesRefused);
        note.Detail.ShouldNotBeNull();
        PrintableDetail().IsMatch(note.Detail).ShouldBeTrue(note.Detail);
    }

    [Fact]
    public void AMatchedStaffMemberReadsAsFirstLastInTheNoteLines()
    {
        var deleted = Payment(1, 1);
        deleted.IsDeleted = true;
        deleted.DeletedBy = "ada";
        deleted.PaidTo = "ada";
        var order = Order(1);
        order.TotalBalance = 300m;
        var names = StaffDisplayNames.Build([new LiveStaff(StaffAda, "ada@example.invalid", "Zed", "Zero", "Manager", true, false)]);

        var plan = ImportPlan.Build(Set(orders: [order], items: [Item(1, 1)], payments: [deleted]), People(), names, Garments, Now, Today);

        plan.Rejected.ShouldBeEmpty();
        plan.Orders.Single().Snapshot.ShouldNotBeNull().Details.Notes.ShouldNotBeNull().ShouldContain("received by Zed Zero, removed by Zed Zero.");
    }

    [Fact]
    public void ThePlanCarriesTheGarmentsIdOnEveryItem()
    {
        var plan = Plan(Set(orders: [Order(1)], items: [Item(1, 1)]));

        plan.Orders.Single().Snapshot.ShouldNotBeNull().Items.ShouldAllBe(static item => item.ProductTypeId == Garments);
    }

    [Fact]
    public void TheEarliestYearConstantIsTheFirstYearTheLegacySchemaListsForAnyDateColumn()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot(), ".planning", "LEGACY-SCHEMA.md"));

        var firstYears = YearsCell().Matches(text).Select(static match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();

        firstYears.ShouldNotBeEmpty();
        LegacyTimeWindow.EarliestYear.ShouldBe(firstYears.Min());
    }

    [Fact]
    public void TheFigureNamesAreThePlainWordsTheReportUses() =>
        TotalsCheck.FigureNames.ShouldBe(["total", "discount", "paid", "balance", "expenses"]);

    // The map does not re-check that a part belongs to its order, because the one caller groups each part by its own order id.
    [Fact]
    public void EveryPartIsGroupedUnderItsOwnOrderId()
    {
        var set = Set(
            orders: [Order(1), Order(2)],
            items: [Item(10, 1), Item(11, 2), Item(12, 2), Item(13, 99)],
            payments: [Payment(20, 2)],
            discounts: [Discount(30, 1)],
            expenses: [Expense(40, 2, company: false), Expense(41, 1, company: true), Expense(42, null, company: true)]);

        var parts = set.PartsByOrder();

        parts.Keys.ShouldBe([1, 2], ignoreOrder: true);
        parts[1].Items.Select(static row => row.OrderItemId).ShouldBe([10]);
        parts[2].Items.Select(static row => row.OrderItemId).ShouldBe([11, 12]);
        parts[2].Payments.Select(static row => row.PaymentId).ShouldBe([20]);
        parts[1].Discounts.Select(static row => row.OrderDiscountId).ShouldBe([30]);
        parts[2].Expenses.Select(static row => row.ExpenseId).ShouldBe([40]);
        parts[1].Expenses.ShouldBeEmpty();
        parts.Values.SelectMany(static group => group.Items).ShouldNotContain(static row => row.OrderItemId == 13);
    }

    private static ImportPlan Plan(LegacyImportSet set) => ImportPlan.Build(set, People(), new Dictionary<Guid, string>(), Garments, Now, Today);

    private static ImportPlan TransferPlan(params FullMoneyTransfersRow[] transfers)
    {
        var people = LegacyPeople.Build(
            [
                new FullAspNetUsersRow { Id = "a", UserName = "ada", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Example" },
                new FullAspNetUsersRow { Id = "b", UserName = "bea", Email = "bea@example.invalid", FirstName = "Bea", LastName = "Example" },
            ],
            [],
            [],
            [
                new LiveStaff(StaffAda, "ada@example.invalid", "Zed", "Zero", "Manager", true, false),
                new LiveStaff(StaffBea, "bea@example.invalid", "Yan", "One", "Admin", true, false),
            ]);
        return ImportPlan.Build(Set(transfers: transfers), people, new Dictionary<Guid, string>(), Garments, Now, Today);
    }

    private static FullMoneyTransfersRow Transfer(int id, string from, string to, decimal amount) =>
        new() { MoneyTransfersId = id, TransferFrom = from, TransferTo = to, TransferDate = OrderDate, TransferAmount = amount };

    private static LegacyPeople People() => LegacyPeople.Build(
        [
            new FullAspNetUsersRow { Id = "a", UserName = "ada", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Example" },
        ],
        [],
        [],
        [new LiveStaff(StaffAda, "ada@example.invalid", "Zed", "Zero", "Manager", true, false)]);

    private static LegacyImportSet Set(
        IReadOnlyList<FullOrdersRow>? orders = null,
        IReadOnlyList<FullOrderItemsRow>? items = null,
        IReadOnlyList<FullPaymentsRow>? payments = null,
        IReadOnlyList<FullDiscountsRow>? discounts = null,
        IReadOnlyList<FullExpensesRow>? expenses = null,
        IReadOnlyList<FullMoneyTransfersRow>? transfers = null,
        IReadOnlyList<FullOrderImagesRow>? images = null,
        IReadOnlyList<int>? orderTypes = null,
        IReadOnlyList<int>? statusIdsWithCategory = null) =>
        new(
            orders ?? [],
            items ?? [],
            payments ?? [],
            discounts ?? [],
            expenses ?? [],
            transfers ?? [],
            images ?? [],
            [new FullAspNetUsersRow { Id = "a", UserName = "ada", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Example" }],
            [],
            [],
            Statuses,
            orderTypes ?? [1, 2],
            statusIdsWithCategory ?? [1]);

    // One item of 3 pieces at 100: stored figures that match what CSPS works out.
    private static FullOrdersRow Order(int id, string name = "Test Team", int type = 1) => new()
    {
        OrderId = id,
        OrderName = name,
        OrderDate = OrderDate.AddDays(id),
        TotalAmount = 300m,
        PaidAmount = 0m,
        TotalDiscount = 0m,
        TotalBalance = 300m,
        TotalExpenses = 0m,
        IsDeleted = false,
        CreatedBy = "ada",
        OrderTypeId = type,
        StatusId = 2,
    };

    private static FullOrderItemsRow Item(int id, int orderId) => new() { OrderItemId = id, OrderId = orderId, Description = "Jersey", Quantity = 3, Price = 100m, CreatedBy = "ada" };

    private static FullPaymentsRow Payment(int id, int orderId) => new()
    {
        PaymentId = id,
        OrderId = orderId,
        PaymentDate = new DateTime(2025, 3, 10, 3, 0, 0, DateTimeKind.Unspecified),
        PaidBy = "Payer",
        PaidTo = "ada",
        CreatedBy = "ada",
        Amount = 50m,
        IsDeleted = false,
    };

    private static FullDiscountsRow Discount(int id, int orderId) => new() { OrderDiscountId = id, OrderId = orderId, Description = "Loyal", Amount = 10m, DiscountedBy = "ada" };

    private static FullExpensesRow Expense(int id, int? orderId, bool company) => new()
    {
        ExpenseId = id,
        OrderId = orderId,
        Description = "Thread",
        SpentDate = new DateTime(2025, 3, 5, 3, 0, 0, DateTimeKind.Unspecified),
        IsCompanyExpenses = company,
        Amount = 20m,
        PaidBy = "ada",
    };

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    [GeneratedRegex(@"\|\s*(\d{4})-\d{4}\s*\|", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex YearsCell();

    [GeneratedRegex(@"^[A-Za-z0-9_.\[\]\-:, ]{1,200}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex PrintableDetail();
}
