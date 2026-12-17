using Csps.Application.Security;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The row comparison behind the transformed, skipped and rejected lists (MIG-05 to MIG-07). The facts run on small in-memory snapshots of both
/// sides, so each rule is checked by itself.
/// </summary>
public sealed class RowComparisonTests
{
    private static readonly Guid StaffId = new("11111111-1111-1111-1111-111111111111");
    private static readonly TransformedRow LinesAdded = new(ReconcileEntity.Orders, 1, RowComparison.NotesLinesAdded);

    [Fact]
    public void TextWithEdgeSpacesThatIsStoredTrimmedIsListedAsTrimmed()
    {
        var side = new Sides();
        side.Legacy.Orders[0].OrderName = "Team ";
        side.Legacy.Items[0].Description = " Polo";
        side.Legacy.Discounts[0].Description = "Club ";
        side.Legacy.Expenses[0].Description = " Rent";
        side.Legacy.Expenses[1].Description = "Thread ";
        side.Csps.Orders[0] = side.Csps.Orders[0] with { CustomerName = "Team" };

        var rows = side.Rows().Transformed;

        rows.ShouldBe(
            [
                new TransformedRow(ReconcileEntity.CompanyExpenses, 1, RowComparison.TextTrimmed),
                new TransformedRow(ReconcileEntity.Discounts, 1, RowComparison.TextTrimmed),
                new TransformedRow(ReconcileEntity.OrderExpenses, 2, RowComparison.TextTrimmed),
                new TransformedRow(ReconcileEntity.OrderItems, 1, RowComparison.TextTrimmed),
                LinesAdded,
                new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.TextTrimmed),
            ]);
    }

    [Fact]
    public void TextWithNoEdgeSpacesListsOnlyTheNoteLinesTheDiscountAdds()
    {
        new Sides().Rows().Transformed.ShouldBe([LinesAdded]);
    }

    [Fact]
    public void AStoredNameThatIsNeitherTheLegacyNameNorItsTrimmedFormIsListedAsChanged()
    {
        var side = new Sides();
        side.Csps.Orders[0] = side.Csps.Orders[0] with { CustomerName = "Other" };

        side.Rows().Transformed.ShouldBe([LinesAdded, new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.TextChanged)]);
    }

    [Theory]
    [InlineData(null, "Legacy discount \"Club\" given by Legacy import.", RowComparison.NotesLinesAdded)]
    [InlineData("n", "n\nLegacy discount \"Club\" given by Legacy import.", RowComparison.NotesLinesAdded)]
    [InlineData("  ", "Legacy discount \"Club\" given by Legacy import.", RowComparison.NotesLinesAdded)]
    [InlineData("n", "n", RowComparison.TextChanged)]
    [InlineData(null, null, RowComparison.TextChanged)]
    [InlineData("n", "other", RowComparison.TextChanged)]
    [InlineData("n", null, RowComparison.TextChanged)]
    public void TheStoredNotesAreComparedWithTheLegacyNote(string? legacyNote, string? storedNotes, string expectedReason)
    {
        var side = new Sides();
        side.Legacy.Orders[0].Note = legacyNote;
        side.Csps.Orders[0] = side.Csps.Orders[0] with { Notes = storedNotes };

        side.Rows().Transformed.ShouldBe([new TransformedRow(ReconcileEntity.Orders, 1, expectedReason)]);
    }

    [Fact]
    public void ANoteWithEdgeSpacesStoredTrimmedIsListedAsTrimmed()
    {
        var side = new Sides();
        side.Legacy.Orders[0].Note = " n ";
        side.Csps.Orders[0] = side.Csps.Orders[0] with { Notes = "n\n" + ReconcileTestSides.DiscountLine("Club") };

        side.Rows().Transformed.ShouldBe([LinesAdded, new TransformedRow(ReconcileEntity.Orders, 1, RowComparison.TextTrimmed)]);
    }

    [Fact]
    public void OnlyAMoneyValueThatRoundingChangesIsListedAndTheRestAreCountedElsewhere()
    {
        var side = new Sides();
        side.Legacy.Items[0].Price = 10.005m;
        side.Legacy.Payments[0].Amount = 12.5000m;

        var rows = side.Rows(side.Compare()).Transformed;

        rows.ShouldBe([new TransformedRow(ReconcileEntity.OrderItems, 1, RowComparison.MoneyTwoDecimals), LinesAdded]);
    }

    [Fact]
    public void EveryListIsSortedByEntityThenLegacyId()
    {
        var side = new Sides();
        side.Legacy.Items.Add(new FullOrderItemsRow { OrderItemId = 0, OrderId = 1, Description = " Cap", Quantity = 1, Price = 1m });
        side.Legacy.Items[0].Description = "Polo ";
        side.Legacy.Orders[0].OrderName = "Team ";
        side.Csps.Orders[0] = side.Csps.Orders[0] with { CustomerName = "Team", Items = [.. side.Csps.Orders[0].Items, new CspsItem(1, 1m, StaffId, "Cap")] };

        var rows = side.Rows().Transformed;

        rows.Select(static row => (row.Entity, row.LegacyId)).ShouldBe([(ReconcileEntity.OrderItems, 0), (ReconcileEntity.OrderItems, 1), (ReconcileEntity.Orders, 1), (ReconcileEntity.Orders, 1)]);
    }

    [Fact]
    public void ImagesCarryTheirLegacyOrderAndTheCspsNumber()
    {
        var side = new Sides();
        side.Legacy.Images.Add(new LegacyImageRef(7, 1));
        side.Legacy.Images.Add(new LegacyImageRef(3, 99));

        var images = side.Rows().Images;

        images.ShouldBe([new ImageRow(3, 99, null), new ImageRow(7, 1, "ORD-2025-L0001")]);
    }

    [Fact]
    public void SkippedRowsNameTheTransfersTheDeletedPaymentsTheDoneFlagsAndTheUnusedTypes()
    {
        var side = new Sides();
        side.Legacy.TransferIds.AddRange([5, 2]);
        side.Legacy.Payments[0].IsDeleted = true;
        side.Legacy.Items[0].IsDone = true;
        side.Legacy.OrderTypeIds.Add(9);

        var skipped = side.Rows().Skipped;

        skipped.Select(static row => (row.Class.Key, row.LegacyId)).ShouldBe(
            [
                (ExplainedClasses.Transfers.Key, 2),
                (ExplainedClasses.Transfers.Key, 5),
                (ExplainedClasses.DeletedPayments.Key, 1),
                (ExplainedClasses.DoneFlags.Key, 1),
                (ExplainedClasses.UnusedOrderType.Key, 9),
            ],
            ignoreOrder: true);
        var payment = skipped.Single(static row => row.Class == ExplainedClasses.DeletedPayments);
        payment.LegacyOrderId.ShouldBe(1);
        payment.CspsNumber.ShouldBe("ORD-2025-L0001");
        payment.Amount.ShouldBe(side.Legacy.Payments[0].Amount);
    }

    [Fact]
    public void EachLegacyUserIsListedWithTheStaffAccountOrTheHolder()
    {
        var side = new Sides();
        side.Legacy.Users.AddRange(
            [
                new FullAspNetUsersRow { Id = "U2", UserName = "b-user", Email = "b@example.invalid", FirstName = "Bea", LastName = "Example" },
                new FullAspNetUsersRow { Id = "U1", UserName = "a-user", Email = "a@example.invalid", FirstName = "Ada", LastName = "Example" },
            ]);
        side.Staff.Add(new LiveStaff(StaffId, "b@example.invalid", "Bea", "Example", Roles.Admin, true, false));

        var users = side.Rows().Users;

        users.Select(static user => (user.Pseudonym, user.LegacyUserName, user.StaffId)).ShouldBe(
            [("Legacy staff 1", "a-user", (Guid?)null), ("Legacy staff 2", "b-user", StaffId)]);
        users[1].MatchedBy.ShouldBe(PeopleMatchedBy.Email);
        users[0].LegacyName.ShouldBe("Ada Example");
    }

    [Fact]
    public void ALegacyUserWhoseOnlyStaffMatchIsADeletedAccountIsCounted()
    {
        var side = new Sides();
        side.Legacy.Users.Add(new FullAspNetUsersRow { Id = "U1", UserName = "a-user", Email = "a@example.invalid", FirstName = "Ada", LastName = "Example" });
        side.Legacy.Users.Add(new FullAspNetUsersRow { Id = "U2", UserName = "b-user", Email = "b@example.invalid", FirstName = "Bea", LastName = "Example" });
        side.Staff.Add(new LiveStaff(StaffId, "a@example.invalid", "Ada", "Example", Roles.Admin, true, true));

        var rows = side.Rows();

        rows.DeletedAccountUsers.ShouldBe(1);
        rows.Users.Single(static user => user.LegacyUserName == "a-user").StaffId.ShouldBeNull();
    }

    /// <summary>A small pair of snapshots that agree: one order with an item, a payment, a discount and two expenses.</summary>
    private sealed class Sides
    {
        public Sides()
        {
            var date = new DateTime(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);
            Legacy.Orders.Add(new FullOrdersRow { OrderId = 1, OrderName = "Team", OrderDate = date, TotalAmount = 90m, PaidAmount = 10m, TotalDiscount = 10m, TotalBalance = 80m, TotalExpenses = 5m, OrderTypeId = 1, IsDeleted = false });
            Legacy.Items.Add(new FullOrderItemsRow { OrderItemId = 1, OrderId = 1, Description = "Polo", Quantity = 10, Price = 10m });
            Legacy.Payments.Add(new FullPaymentsRow { PaymentId = 1, OrderId = 1, Amount = 10m, IsDeleted = false });
            Legacy.Discounts.Add(new FullDiscountsRow { OrderDiscountId = 1, OrderId = 1, Description = "Club", Amount = 10m });
            Legacy.Expenses.Add(new FullExpensesRow { ExpenseId = 1, IsCompanyExpenses = true, Description = "Rent", Amount = 3m, SpentDate = date });
            Legacy.Expenses.Add(new FullExpensesRow { ExpenseId = 2, OrderId = 1, Description = "Thread", Amount = 5m });
            Legacy.OrderTypeIds.Add(1);
            Csps.Orders.Add(new CspsOrder(
                "ORD-2025-L0001", 1, false, 90m, 10m, 80m, 10m, 5m, StaffId,
                [new CspsItem(10, 10m, StaffId, "Polo")],
                [new CspsPayment(10m, LegacyHolder.Id, StaffId)],
                [new CspsDiscount(true, 10m, StaffId, "Club")],
                [new CspsOrderExpense(5m, LegacyHolder.Id, StaffId, "Thread")],
                0,
                "Team",
                ReconcileTestSides.DiscountLine("Club")));
            Csps.CompanyExpenses.Add(new CspsCompanyExpense(1, 3m, LegacyHolder.Id, StaffId, new DateOnly(2025, 3, 4), ExpenseCategory.OthersId, "Rent"));
        }

        public LegacyLists Legacy { get; } = new();

        public CspsLists Csps { get; } = new();

        public List<LiveStaff> Staff { get; } = [];

        public ReconciliationResult Compare() => Reconciler.Compare(BuildLegacy(), BuildCsps());

        public RowComparisonResult Rows(ReconciliationResult? result = null) =>
            RowComparison.Compare(BuildLegacy(), BuildCsps(), result ?? Compare());

        private LegacySide BuildLegacy() =>
            new(Legacy.Orders, Legacy.Items, Legacy.Payments, Legacy.Discounts, Legacy.Expenses, Legacy.OrderTypeIds, Legacy.TransferIds.Count, Legacy.Images.Count, Legacy.Users.Count, 0)
            {
                Images = Legacy.Images,
                TransferIds = Legacy.TransferIds,
                Users = Legacy.Users,
            };

        private CspsSide BuildCsps() => new(Csps.Orders, Csps.CompanyExpenses, 1) { Staff = Staff };
    }

    private sealed class LegacyLists
    {
        public List<FullOrdersRow> Orders { get; } = [];

        public List<FullOrderItemsRow> Items { get; } = [];

        public List<FullPaymentsRow> Payments { get; } = [];

        public List<FullDiscountsRow> Discounts { get; } = [];

        public List<FullExpensesRow> Expenses { get; } = [];

        public List<int> OrderTypeIds { get; } = [];

        public List<int> TransferIds { get; } = [];

        public List<LegacyImageRef> Images { get; } = [];

        public List<FullAspNetUsersRow> Users { get; } = [];
    }

    private sealed class CspsLists
    {
        public List<CspsOrder> Orders { get; } = [];

        public List<CspsCompanyExpense> CompanyExpenses { get; } = [];
    }
}
