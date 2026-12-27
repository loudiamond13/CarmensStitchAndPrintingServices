using System.Globalization;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>The 10 orders the owner checks by eye (17 D-06). The picker reads made-up legacy rows and the figures to expect.</summary>
public sealed class SampleOrdersTests
{
    private const string Oldest = "oldest";
    private const string Newest = "newest";
    private const string Discount = "has a discount";
    private const string DeletedPayment = "has a deleted payment kept as a note";
    private const string Expenses = "has expenses";
    private const string Unpaid = "has an unpaid balance";
    private const string Spread = "spread across the list";

    [Fact]
    public void TwentyOrdersGiveTenDifferentOrdersInTheFixedOrderOfReasons()
    {
        var picks = Mixed().Pick();

        picks.Select(static pick => (pick.Number, pick.Reason)).ShouldBe(
            [
                (Number(7), Oldest),
                (Number(13), Newest),
                (Number(4), Discount),
                (Number(11), DeletedPayment),
                (Number(15), Expenses),
                (Number(16), Unpaid),
                (Number(2), Spread),
                (Number(8), Spread),
                (Number(12), Spread),
                (Number(19), Spread),
            ]);
    }

    [Fact]
    public void TheFiguresAreTheExpectedOnesOfTheOrder()
    {
        var picks = Mixed().Pick();

        picks[0].ShouldBe(new SampleOrder(Number(7), Oldest, 1007m, 107m, 0m));
        picks[5].ShouldBe(new SampleOrder(Number(16), Unpaid, 1016m, 116m, 450m));
    }

    [Fact]
    public void AReasonWhoseOnlyOrderIsAlreadyPickedJoinsThatOrderAndTheListIsStillTen()
    {
        var made = Made.With(20);
        made.Discount(1);

        var picks = made.Pick();

        picks[0].Reason.ShouldBe($"{Oldest}, {Discount}");
        picks.Count.ShouldBe(10);
        picks.Select(static pick => pick.Number).Distinct().Count().ShouldBe(10);
        picks.Count(static pick => pick.Reason == Spread).ShouldBe(8);
    }

    [Fact]
    public void AReasonTakesTheNextFittingOrderWhenTheFirstIsAlreadyPicked()
    {
        var made = Made.With(20);
        made.Discount(1);
        made.Discount(9);

        var picks = made.Pick();

        picks[0].Reason.ShouldBe(Oldest);
        picks[2].ShouldSatisfyAllConditions(
            pick => pick.Number.ShouldBe(Number(9)),
            pick => pick.Reason.ShouldBe(Discount));
    }

    [Fact]
    public void WithATieTheLowestIdIsTheOldestAndTheHighestIsTheNewest()
    {
        var made = Made.With(12);
        foreach (var order in made.Orders)
        {
            order.OrderDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Unspecified);
        }

        var picks = made.Pick();

        picks[0].ShouldSatisfyAllConditions(pick => pick.Number.ShouldBe(Number(1)), pick => pick.Reason.ShouldBe(Oldest));
        picks[1].ShouldSatisfyAllConditions(pick => pick.Number.ShouldBe(Number(12)), pick => pick.Reason.ShouldBe(Newest));
    }

    [Fact]
    public void FewerThanTenOrdersGiveEveryOrderOnce()
    {
        var picks = Made.With(4).Pick();

        picks.Select(static pick => pick.Number).ShouldBe([Number(1), Number(4), Number(2), Number(3)]);
    }

    [Fact]
    public void OneOrderIsBothTheOldestAndTheNewest()
    {
        var picks = Made.With(1).Pick();

        picks.ShouldHaveSingleItem().Reason.ShouldBe($"{Oldest}, {Newest}");
    }

    [Fact]
    public void NoOrdersGiveAnEmptyList() => Made.With(0).Pick().ShouldBeEmpty();

    [Fact]
    public void AnOrderWithoutADateOrANumberIsNeverPicked()
    {
        var made = Made.With(5);
        made.Orders[0].OrderDate = null;
        made.Rows[0] = made.Rows[0] with { Number = null };
        made.Rows[1] = made.Rows[1] with { Number = null };
        made.Orders[2].OrderDate = null;
        made.Discount(1);
        made.Discount(2);
        made.Discount(3);

        var picks = made.Pick();

        picks.Select(static pick => pick.Number).ShouldBe([Number(4), Number(5)]);
        picks.ShouldAllBe(static pick => !pick.Reason.Contains(Discount));
    }

    [Fact]
    public void ShuffledRowsGiveTheSameList()
    {
        var expected = Mixed().Pick();
        var shuffled = Mixed();
        Shuffle(shuffled.Orders);
        Shuffle(shuffled.Rows);
        Shuffle(shuffled.Payments);
        Shuffle(shuffled.Discounts);
        Shuffle(shuffled.Expenses);

        var picks = shuffled.Pick();

        picks.Count.ShouldBe(10);
        picks.ShouldBe(expected);
    }

    [Fact]
    public void TheRowComparisonCarriesTheListWithTheFiguresToExpect()
    {
        var picks = ReconcileTestSides.Clean().Rows().SampleOrders;

        picks.ShouldBe(
            [
                new SampleOrder("ORD-2025-L0001", $"{Oldest}, {Discount}, {DeletedPayment}, {Expenses}, {Unpaid}", 1600m, 800m, 800m),
                new SampleOrder("ORD-2025-L0002", Newest, 550m, 100m, 450m),
            ]);
    }

    private static string Number(int id) => string.Create(CultureInfo.InvariantCulture, $"ORD-2025-L{id:D4}");

    private static void Shuffle<T>(List<T> rows)
    {
        var moved = rows.Select(static (row, index) => (row, key: (index * 7 + 3) % 23)).OrderBy(static pair => pair.key).Select(static pair => pair.row).ToList();
        rows.Clear();
        rows.AddRange(moved);
    }

    // Twenty orders: 7 is the oldest, 13 the newest, and each other case has a row that must not be taken for it.
    private static Made Mixed()
    {
        var made = Made.With(20);
        made.Orders[6].OrderDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        made.Orders[12].OrderDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        made.Discount(9);
        made.Discount(4);
        made.Payment(2, deleted: false);
        made.Payment(11, deleted: true);
        made.Expense(1, company: true);
        made.Expense(15, company: false);
        made.Rows[17] = made.Rows[17] with { ExpectedBalance = 20m };
        made.Rows[15] = made.Rows[15] with { ExpectedBalance = 450m };
        return made;
    }

    private sealed class Made
    {
        public List<FullOrdersRow> Orders { get; } = [];

        public List<FullPaymentsRow> Payments { get; } = [];

        public List<FullDiscountsRow> Discounts { get; } = [];

        public List<FullExpensesRow> Expenses { get; } = [];

        public List<OrderFigureRow> Rows { get; } = [];

        // Orders 1 to count, one day apart. Only the expected figures are the ones the list may show.
        public static Made With(int count)
        {
            var made = new Made();
            for (var id = 1; id <= count; id++)
            {
                made.Orders.Add(new FullOrdersRow { OrderId = id, OrderDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Unspecified).AddDays(id) });
                made.Rows.Add(new OrderFigureRow(id, Number(id), 1m, 1m, 1m, 1000m + id, 100m + id, 0m, 2m, 2m, 2m, 3m, 3m, 3m, []));
            }

            return made;
        }

        public void Discount(int orderId) => Discounts.Add(new FullDiscountsRow { OrderDiscountId = Discounts.Count + 1, OrderId = orderId, Amount = 1m });

        public void Payment(int orderId, bool deleted) => Payments.Add(new FullPaymentsRow { PaymentId = Payments.Count + 1, OrderId = orderId, Amount = 1m, IsDeleted = deleted });

        public void Expense(int orderId, bool company) => Expenses.Add(new FullExpensesRow { ExpenseId = Expenses.Count + 1, OrderId = orderId, IsCompanyExpenses = company, Amount = 1m });

        public IReadOnlyList<SampleOrder> Pick() => SampleOrders.Pick(new LegacySide(Orders, [], Payments, Discounts, Expenses, [], [], 0, 0, 0), Rows);
    }
}
