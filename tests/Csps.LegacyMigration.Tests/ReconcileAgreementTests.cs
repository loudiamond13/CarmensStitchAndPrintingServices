using System.Globalization;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.Money;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Planning;
using Csps.LegacyMigration.Reading;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The import and the reconciler each work out the used order type, the statuses whose category is dropped (16 D-69) and the times and people of
/// every record (D-07), without calling each other. These facts feed both the same made-up rows and require the same answers.
/// </summary>
public sealed class ReconcileAgreementTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly DateTime OrderDate = new(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);

    // The staff account "ada.user" is matched to. "bea.user" has none, so that person is the holder.
    private static readonly Guid Ada = new("aaaaaaaa-0000-0000-0000-000000000001");

    // The second matched person of a transfer.
    private static readonly Guid Cam = new("aaaaaaaa-0000-0000-0000-000000000003");

    public static TheoryData<string, int?[], int[], string?[]> Cases => new()
    {
        { "one type used", [1, 1, 1], [1, 2], [] },
        { "the second type is the one used", [2, 2], [1, 2], [] },
        { "a majority", [1, 2, 2, 2, 1], [1, 2, 3], [] },
        { "a tie", [2, 1, 2, 1], [1, 2], [] },
        { "a null type", [1, null, 1], [1, 2], [] },
        { "an unknown id", [1, 9, 1], [1, 2], [] },
        { "no type rows", [1, 1], [], [] },
        { "no orders", [], [1, 2], [] },
        { "no listed type carried", [8, 9], [1, 2], [] },
        { "blank, space-only and real categories", [1, 1], [1], [null, string.Empty, "   ", " x ", "Active"] },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheImportAndTheReconcilerAgreeOnTheUsedTypeTheRejectedOrdersAndTheStatuses(string name, int?[] orderTypes, int[] typeIds, string?[] categories)
    {
        _ = name;
        var orders = orderTypes.Select(static (type, index) => Order(index + 1, type)).ToList();
        var statusIds = categories.Select(static (_, index) => index + 1).ToList();
        var withCategory = statusIds.Where(id => HasCategory(categories[id - 1])).ToList();

        var plan = ImportPlan.Build(
            new LegacyImportSet(orders, orders.Select(static order => Item(order.OrderId)).ToList(), [], [], [], [], [], [], [], [], statusIds.ToDictionary(static id => id, static id => (string?)"S"), typeIds, withCategory),
            LegacyPeople.Build([], [], [], []),
            new Dictionary<Guid, string>(),
            Guid.NewGuid(),
            Now,
            Today);

        var legacy = new LegacySide(orders, [], [], [], [], typeIds, [], 0, 0, withCategory.Count);
        var result = Reconciler.Compare(legacy, CspsSide.Empty);
        var rows = RowComparison.Compare(legacy, CspsSide.Empty, result);

        Ids(plan.Skipped.Where(static row => row.Entity == PlanReasons.OrderTypes).Select(static row => row.Key))
            .ShouldBe([.. rows.Skipped.Where(static row => row.Class == ExplainedClasses.UnusedOrderType).Select(static row => row.LegacyId).Order()]);
        plan.Rejected.Where(static note => note.ReasonKey == LegacyReasons.OrderTypeNotGarments).Select(static note => note.LegacyId).Order().ToList()
            .ShouldBe([.. result.Unexplained.Where(static line => line.Area == ReconcileArea.OrderTypes).Select(static line => LegacyOrderId(line.Subject)).Order()]);
        plan.Skipped.Count(static row => row.Entity == PlanReasons.Statuses).ShouldBe(result.Entities.Single(static line => line.Entity == ReconcileEntity.StatusCategories).Legacy);
    }

    [Fact]
    public async Task TheImportReaderAndTheReconcilerReaderAgreeOnTheStatusesAndTheTypeIdsOfTheFakeRestore()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            foreach (var (first, second, third, expected) in new[]
            {
                ("NULL", "''", "'   '", 0),
                ("NULL", "''", "'Real'", 1),
                ("'   '", "'Real'", "' x '", 2),
            })
            {
                await harness.Restore.ExecuteTestSqlAsync(
                    $"WITH s AS (SELECT [StatusCategory], ROW_NUMBER() OVER (ORDER BY [StatusId]) AS n FROM [Statuses]) UPDATE s SET [StatusCategory] = CASE n WHEN 1 THEN {first} WHEN 2 THEN {second} ELSE {third} END",
                    token);

                var source = DiscoveryDbContext.Open(harness.Restore.ConnectionString);
                LegacyImportSet set;
                await using (source.ConfigureAwait(false))
                {
                    set = await LegacyImportSource.ReadAsync(source, token);
                }

                var side = await LegacySide.ReadAsync(harness.Restore.ConnectionString, token);

                set.StatusIdsWithCategory.ShouldNotBeNull().Count.ShouldBe(side.StatusCategoryCount);
                side.StatusCategoryCount.ShouldBe(expected);
                set.OrderTypeIds.ShouldNotBeNull().ShouldBe(side.OrderTypeIds);
            }
        }
    }

    // Each row of the data is an order's stored time, in ticks after the first one. Orders with the same number share it.
    [Theory]
    [InlineData("a tie with a later order far away", new long[] { 0, 0, 0, 864_000_000_000 }, new long[] { 0, 10_000, 20_000, 864_000_000_000 })]
    [InlineData("a tie with the next order one millisecond later", new long[] { 0, 0, 0, 10_000 }, new long[] { 0, 3_333, 6_666, 10_000 })]
    [InlineData("two ties in a row", new long[] { 0, 0, 10_000, 10_000 }, new long[] { 0, 5_000, 10_000, 20_000 })]
    [InlineData("the last group is a tie", new long[] { 0, 50_000, 50_000 }, new long[] { 0, 50_000, 60_000 })]
    public void TheImportAndTheReconcilerAgreeOnTheCreatedTimesOfTiedOrders(string name, long[] stored, long[] created)
    {
        var rows = new MadeUp();
        // Legacy ids run against the list, so the tie is stepped by id and not by position.
        for (var index = stored.Length - 1; index >= 0; index--)
        {
            rows.AddOrder(index + 1, OrderDate.AddTicks(stored[index]));
        }

        var written = ShouldAgree(rows);

        written.Orders.OrderBy(static order => order.LegacyId).Select(static order => order.CreatedAtUtc)
            .ShouldBe(created.Select(static ticks => Utc(OrderDate).AddTicks(ticks)), name);
    }

    [Theory]
    [InlineData("ada.user", true)]
    [InlineData("ada.user", false)]
    [InlineData("bea.user", false)]
    [InlineData(null, true)]
    [InlineData("   ", true)]
    [InlineData(null, false)]
    public void TheImportAndTheReconcilerAgreeOnTheLastChangedPair(string? updatedBy, bool timed)
    {
        var spent = OrderDate.AddDays(2);
        DateTime? changed = timed ? OrderDate.AddDays(5) : null;
        var rows = new MadeUp();
        rows.AddOrder(1, OrderDate).UpdatedBy = updatedBy;
        rows.Items.Add(new FullOrderItemsRow { OrderItemId = 1, OrderId = 1, Description = "Jersey", Quantity = 3, Price = 100m, CreatedBy = "ada.user", CreatedDate = spent, UpdatedBy = updatedBy, UpdatedDate = changed });
        rows.Payments.Add(new FullPaymentsRow { PaymentId = 1, OrderId = 1, Amount = 50m, PaymentDate = spent, IsDeleted = false, CreatedBy = "ada.user", PaidTo = "ada.user", UpdatedBy = updatedBy, UpdatedDate = changed });
        rows.Discounts.Add(new FullDiscountsRow { OrderDiscountId = 1, OrderId = 1, Description = "Club", Amount = 10m, DiscountDate = spent, UpdatedBy = updatedBy, UpdateDate = changed });
        rows.Expenses.Add(new FullExpensesRow { ExpenseId = 1, OrderId = 1, Description = "Thread", Amount = 20m, SpentDate = spent, PaidBy = "ada.user", UpdatedBy = updatedBy, UpdatedDate = changed });
        rows.Expenses.Add(new FullExpensesRow { ExpenseId = 2, IsCompanyExpenses = true, Description = "Rent", Amount = 30m, SpentDate = spent, PaidBy = "bea.user", UpdatedBy = updatedBy, UpdatedDate = changed });

        var written = ShouldAgree(rows);

        // A name with no time takes the record's own created time, a time with no name takes the holder, and neither means no stamp.
        var named = !string.IsNullOrWhiteSpace(updatedBy);
        Guid? updater = named ? (updatedBy == "ada.user" ? Ada : LegacyHolder.Id) : changed is null ? null : LegacyHolder.Id;
        DateTimeOffset? at = changed is { } time ? Utc(time) : named ? Utc(spent) : null;
        var order = written.Orders.ShouldHaveSingleItem();
        var item = order.Items.ShouldHaveSingleItem();
        var payment = order.Payments.ShouldHaveSingleItem();
        var discount = order.Discounts.ShouldHaveSingleItem();
        var expense = order.Expenses.ShouldHaveSingleItem();
        var company = written.CompanyExpenses.ShouldHaveSingleItem();
        (item.UpdatedById, item.UpdatedAtUtc).ShouldBe((updater, at));
        (payment.UpdatedById, payment.UpdatedAtUtc).ShouldBe((updater, at));
        (discount.UpdatedById, discount.UpdatedAtUtc).ShouldBe((updater, at));
        (expense.UpdatedById, expense.UpdatedAtUtc).ShouldBe((updater, at));
        (company.UpdatedById, company.UpdatedAtUtc).ShouldBe((updater, at));
        // The order stores no updated time: a named updater takes the status-changed time.
        (order.UpdatedById, order.UpdatedAtUtc).ShouldBe(named ? (updater, order.StatusChangedAtUtc) : (null, (DateTimeOffset?)null));
        (item.CreatedById, payment.ReceivedByUserId, expense.PaidByUserId, company.PaidByUserId).ShouldBe((Ada, Ada, Ada, LegacyHolder.Id));
    }

    [Theory]
    [InlineData("item created", true)]
    [InlineData("item changed", true)]
    [InlineData("payment date", true)]
    [InlineData("payment changed", true)]
    [InlineData("discount changed", true)]
    [InlineData("expense spent", true)]
    [InlineData("expense changed", true)]
    [InlineData("deleted payment", false)]
    [InlineData("discount date", false)]
    [InlineData("company expense", false)]
    [InlineData("every part before the order", false)]
    public void TheImportAndTheReconcilerAgreeOnTheStatusChangedTime(string latest, bool counts)
    {
        var early = latest == "every part before the order" ? OrderDate.AddDays(-2) : OrderDate.AddDays(2);
        var late = latest == "every part before the order" ? OrderDate.AddDays(-1) : OrderDate.AddDays(30);
        DateTime At(string part) => latest == part ? late : early;
        DateTime? Changed(string part) => latest == part ? late : null;
        var rows = new MadeUp();
        rows.AddOrder(1, OrderDate);
        rows.Items.Add(new FullOrderItemsRow { OrderItemId = 1, OrderId = 1, Description = "Jersey", Quantity = 3, Price = 100m, CreatedDate = At("item created"), UpdatedDate = Changed("item changed") });
        rows.Payments.Add(new FullPaymentsRow { PaymentId = 1, OrderId = 1, Amount = 50m, IsDeleted = false, PaymentDate = At("payment date"), UpdatedDate = Changed("payment changed") });
        rows.Payments.Add(new FullPaymentsRow { PaymentId = 2, OrderId = 1, Amount = 60m, IsDeleted = true, PaymentDate = At("deleted payment"), UpdatedDate = Changed("deleted payment") });
        rows.Discounts.Add(new FullDiscountsRow { OrderDiscountId = 1, OrderId = 1, Description = "Club", Amount = 10m, DiscountDate = At("discount date"), UpdateDate = Changed("discount changed") });
        rows.Expenses.Add(new FullExpensesRow { ExpenseId = 1, OrderId = 1, Description = "Thread", Amount = 20m, SpentDate = At("expense spent"), UpdatedDate = Changed("expense changed") });
        rows.Expenses.Add(new FullExpensesRow { ExpenseId = 2, IsCompanyExpenses = true, Description = "Rent", Amount = 30m, SpentDate = At("company expense") });
        if (latest == "every part before the order")
        {
            // Each part keeps its own early date, so only the order's created time can be the answer.
            rows.Items[0].UpdatedDate = late;
        }

        var written = ShouldAgree(rows);

        written.Orders.ShouldHaveSingleItem().StatusChangedAtUtc
            .ShouldBe(Utc(latest == "every part before the order" ? OrderDate : counts ? late : early), latest);
    }

    // The last case is 11:30 in the evening UTC, which is the next day in Manila.
    [Theory]
    [InlineData("cam.user", null, false, 4)]
    [InlineData(null, null, false, 4)]
    [InlineData("   ", "ada.user", true, 4)]
    [InlineData("bea.user", "bea.user", true, 4)]
    [InlineData("ada.user", "cam.user", false, 4)]
    [InlineData("nobody", null, true, 4)]
    [InlineData("  ADA.USER ", "Cam Gamma", true, 23)]
    public void TheImportAndTheReconcilerAgreeOnEveryFieldOfATransfer(string? enteredBy, string? updatedBy, bool timed, int hour)
    {
        var at = new DateTime(2025, 5, 31, hour, 30, 0, 123, DateTimeKind.Unspecified);
        DateTime? changed = timed ? at.AddDays(3) : null;
        FullAspNetUsersRow[] users =
        [
            new() { Id = "U1", UserName = "ada.user", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Alpha" },
            new() { Id = "U2", UserName = "bea.user", FirstName = "Bea", LastName = "Beta" },
            new() { Id = "U3", UserName = "cam.user", Email = "cam@example.invalid", FirstName = "Cam", LastName = "Gamma" },
        ];
        StaffAccount[] staff = [new(Ada, "ada@example.invalid", "Ada", "Alpha", true, false), new(Cam, "cam@example.invalid", "Cam", "Gamma", true, false)];
        FullMoneyTransfersRow[] rows =
        [
            new() { MoneyTransfersId = 1, TransferFrom = "ada.user", TransferTo = "cam.user", TransferDate = at, TransferAmount = 125.5m, TransferBy = enteredBy, UpdatedBy = updatedBy, UpdatedDate = changed },
        ];

        var plan = ImportPlan.Build(
            new LegacyImportSet([], [], [], [], [], rows, [], users, [], [], new Dictionary<int, string?>(), [1], []),
            LegacyPeople.Build(users, [], [], [.. staff.Select(static account => new LiveStaff(account.Id, account.Email, account.FirstName, account.LastName, "Admin", true, false))]),
            new Dictionary<Guid, string>(),
            Guid.NewGuid(),
            Now,
            Today);
        plan.Rejected.ShouldBeEmpty();
        var import = plan.Transfers.ShouldHaveSingleItem().Import.ShouldNotBeNull();
        var row = MoneyTransfer.Import(import.FromUserId, import.ToUserId, import.Amount, import.TransferDate, null, import.Attribution, Now).Value;
        var stored = new CspsTransfer(row.FromUserId, row.ToUserId, row.Amount, row.TransferDate, row.Note, row.IsHandover, row.DeletedAtUtc is not null, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc);

        // The check compares every field of the stored row, so no line means the same answer in each.
        var check = TransferComparison.Compare(
            new LegacySide([], [], [], [], [], [1], rows, 0, users.Length, 0) { Users = users },
            new CspsSide([], [], 1) { Transfers = [stored], Staff = staff });
        check.Lines.ShouldBeEmpty();
        check.Gaps.ShouldBeEmpty();
        check.Compared.ShouldBe(1);

        Guid Person(string? text) => text?.Trim().ToUpperInvariant() switch { "ADA.USER" => Ada, "CAM.USER" or "CAM GAMMA" => Cam, _ => LegacyHolder.Id };
        var named = !string.IsNullOrWhiteSpace(updatedBy);
        stored.ShouldBe(new CspsTransfer(
            Ada,
            Cam,
            125.5m,
            hour == 23 ? new DateOnly(2025, 6, 1) : new DateOnly(2025, 5, 31),
            null,
            false,
            false,
            Person(enteredBy),
            Utc(at),
            named || timed ? Person(updatedBy) : null,
            changed is { } time ? Utc(time) : named ? Utc(at) : null));
    }

    // Builds what the import writes for these rows, then asks the reconciler to compare the same rows with it.
    private static CspsSide ShouldAgree(MadeUp rows)
    {
        rows.FillStoredTotals();
        FullAspNetUsersRow[] users =
        [
            new() { Id = "U1", UserName = "ada.user", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Alpha" },
            new() { Id = "U2", UserName = "bea.user", FirstName = "Bea", LastName = "Beta" },
        ];
        var staff = new StaffAccount(Ada, "ada@example.invalid", "Ada", "Alpha", true, false);
        var statusNames = new Dictionary<int, string?> { [2] = "In Progress" };
        var plan = ImportPlan.Build(
            new LegacyImportSet(rows.Orders, rows.Items, rows.Payments, rows.Discounts, rows.Expenses, [], [], users, [], [], statusNames, [1], []),
            LegacyPeople.Build(users, [], [], [new LiveStaff(staff.Id, staff.Email, staff.FirstName, staff.LastName, "Admin", true, false)]),
            new Dictionary<Guid, string>(),
            Guid.NewGuid(),
            Now,
            Today);
        plan.Rejected.ShouldBeEmpty();

        var orders = plan.Orders.Select(mapped => Written(Domain.Orders.Order.Import(mapped.Snapshot.ShouldNotBeNull(), OrderImportRules.Default, Now, Today).Value, mapped.LegacyId)).ToList();
        var expenses = plan.CompanyExpenses.Select(static mapped => Written(mapped.Import.ShouldNotBeNull())).ToList();
        var written = new CspsSide(orders, expenses, 1) { Staff = [staff] };
        var legacy = new LegacySide(rows.Orders, rows.Items, rows.Payments, rows.Discounts, rows.Expenses, [1], [], 0, users.Length, 0)
        {
            Users = users,
            Statuses = [new FullStatusesRow { StatusId = 2, StatusName = "In Progress" }],
        };

        // The values of every row match, so a person or time that sits on another row would show too.
        OrderRowComparison.Compare(legacy, written).ShouldBeEmpty();
        var check = AttributionComparison.Compare(legacy, written);
        check.Lines.ShouldBeEmpty();
        check.Compared.ShouldBe(rows.Orders.Count + rows.Items.Count + rows.Payments.Count(static row => row.IsDeleted != true) + rows.Discounts.Count + rows.Expenses.Count);
        return written;
    }

    private static CspsOrder Written(Domain.Orders.Order order, int legacyId) =>
        new(
            order.Number,
            legacyId,
            order.IsDeleted,
            order.Total,
            order.PaidTotal,
            order.Balance,
            order.DiscountTotal,
            order.ExpensesTotal,
            order.CreatedById,
            [.. order.Items.Select(static row => new CspsItem(row.Quantity, row.UnitPrice, row.CreatedById, row.Description, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc))],
            [.. order.Payments.Select(static row => new CspsPayment(row.Amount, row.ReceivedByUserId, row.CreatedById, row.Notes, row.PaymentDate, row.PaymentMethodId, row.Reference, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc))],
            [.. order.Discounts.Select(static row => new CspsDiscount(row.Kind == DiscountKind.Fixed, row.Value, row.CreatedById, row.Reason, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc))],
            [.. order.Expenses.Select(static row => new CspsOrderExpense(row.Amount, row.PaidByUserId, row.CreatedById, row.Description, row.ExpenseDate, row.OrderExpenseCategoryId, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc))],
            0,
            order.CustomerName,
            order.Notes,
            order.OrderDate,
            order.Status,
            order.CreatedAtUtc,
            order.UpdatedById,
            order.UpdatedAtUtc,
            order.StatusChangedAtUtc,
            [.. order.StatusChanges.Select(static row => new CspsStatusChange(row.FromStatus, row.ToStatus, row.ChangedById, row.ChangedAtUtc))]);

    private static CspsCompanyExpense Written(Application.Expenses.CompanyExpenseImport import)
    {
        var row = CompanyExpense.Import(import.LegacyId, import.Date, import.CategoryId, import.Description, import.Amount, import.PaidByUserId, import.Notes, import.Attribution, Now).Value;
        return new CspsCompanyExpense(row.LegacyId.GetValueOrDefault(), row.Amount, row.PaidByUserId, row.CreatedById, row.ExpenseDate, row.CategoryId, row.Description, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc);
    }

    private static DateTimeOffset Utc(DateTime stored) => new(DateTime.SpecifyKind(stored, DateTimeKind.Utc));

    // What the database's own "not null and not empty" test counts: SQL Server ignores trailing spaces, so a space-only value is empty.
    private static bool HasCategory(string? category) => category is not null && category.TrimEnd(' ').Length > 0;

    private static List<int> Ids(IEnumerable<string> keys) => [.. keys.Select(static key => int.Parse(key, CultureInfo.InvariantCulture)).Order()];

    private static int LegacyOrderId(string subject) => int.Parse(subject["legacy order ".Length..], CultureInfo.InvariantCulture);

    private static FullOrdersRow Order(int id, int? type) => new()
    {
        OrderId = id,
        OrderName = "Test Team",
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

    private static FullOrderItemsRow Item(int orderId) => new() { OrderItemId = orderId, OrderId = orderId, Description = "Jersey", Quantity = 3, Price = 100m, CreatedBy = "ada" };

    // Made-up legacy rows. An order starts with no parts and its stored totals are filled from the parts it ends with.
    private sealed class MadeUp
    {
        public List<FullOrdersRow> Orders { get; } = [];

        public List<FullOrderItemsRow> Items { get; } = [];

        public List<FullPaymentsRow> Payments { get; } = [];

        public List<FullDiscountsRow> Discounts { get; } = [];

        public List<FullExpensesRow> Expenses { get; } = [];

        public FullOrdersRow AddOrder(int id, DateTime stored)
        {
            var row = new FullOrdersRow { OrderId = id, OrderName = "Test Team", OrderDate = stored, IsDeleted = false, CreatedBy = "ada.user", OrderTypeId = 1, StatusId = 2 };
            Orders.Add(row);
            return row;
        }

        public void FillStoredTotals()
        {
            foreach (var order in Orders)
            {
                var discount = Discounts.Where(row => row.OrderId == order.OrderId).Sum(static row => row.Amount);
                var total = Items.Where(row => row.OrderId == order.OrderId).Sum(static row => row.Quantity * row.Price) - discount;
                var paid = Payments.Where(row => row.OrderId == order.OrderId && row.IsDeleted != true).Sum(static row => row.Amount);
                order.TotalAmount = total;
                order.TotalDiscount = discount;
                order.PaidAmount = paid;
                order.TotalBalance = total - paid;
                order.TotalExpenses = Expenses.Where(row => !row.IsCompanyExpenses && row.OrderId == order.OrderId).Sum(static row => row.Amount);
            }
        }
    }
}
