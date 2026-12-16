using Csps.Application.Money;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Mapping;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The preview math, pure: made-up rows in, balances out. No database.</summary>
public sealed class BalancePreviewTests
{
    private static readonly Guid FirstStaff = new("00000000-0000-0000-0000-0000000000a1");

    private static readonly Guid SecondStaff = new("00000000-0000-0000-0000-0000000000a2");

    private static readonly HashSet<int> AllOrders = [10, 11, 12];

    private static readonly FullAspNetUsersRow[] Users =
    [
        User("SENTINEL-USER-1", "sentinel-1@example.invalid", "SENTINEL-ADA", "SENTINEL-ONE"),
        User("SENTINEL-USER-2", "sentinel-2@example.invalid", "SENTINEL-BEN", "SENTINEL-TWO"),
        User("SENTINEL-USER-3", "sentinel-3@example.invalid", "SENTINEL-CAL", "SENTINEL-THREE"),
    ];

    [Fact]
    public void LegacyMoneyIsAddedToThePairedStaffMemberWithTheLedgerFormula()
    {
        var money = new LegacyMoney(
            [Payment(1, 10, "sentinel-1@example.invalid", 250.50m)],
            [Expense(1, 10, false, "sentinel-1@example.invalid", 100.25m), Expense(2, null, true, "sentinel-1@example.invalid", 50.00m)],
            [Transfer(1, "sentinel-3@example.invalid", "sentinel-1@example.invalid", 10.00m)],
            new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff", received: 1000.00m)], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        var row = result.Rows.ShouldHaveSingleItem();
        row.StaffId.ShouldBe(FirstStaff);
        row.Name.ShouldBe("First Staff");
        row.Now.ShouldBe(1000.00m);
        row.Legacy.ShouldBe(110.25m);
        row.After.ShouldBe(1110.25m);
        result.HolderTotal.ShouldBe(-10.00m);
    }

    [Fact]
    public void ADeletedPaymentAndAPaymentOnADeletedOrderAreLeftOutAndCounted()
    {
        var money = new LegacyMoney(
            [
                Payment(1, 10, "sentinel-1@example.invalid", 400m, isDeleted: true),
                Payment(2, 11, "sentinel-1@example.invalid", 300m),
                Payment(3, 12, "sentinel-1@example.invalid", 20m),
                Payment(4, 11, "sentinel-1@example.invalid", 500m, isDeleted: true),
            ],
            [],
            [],
            new HashSet<int> { 11 }, AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.DeletedPaymentsLeftOut.ShouldBe(3);
        result.Rows.Single().After.ShouldBe(20m);
    }

    [Fact]
    public void AnOrderExpenseOnADeletedOrderIsLeftOutButACompanyExpenseIsKept()
    {
        var money = new LegacyMoney(
            [],
            [Expense(1, 11, false, "sentinel-1@example.invalid", 70m), Expense(2, 11, true, "sentinel-1@example.invalid", 5m), Expense(3, 12, false, "sentinel-1@example.invalid", 1m)],
            [],
            new HashSet<int> { 11 }, AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().After.ShouldBe(-6m);
    }

    [Fact]
    public void AnOrderExpenseWithNoDateIsLeftOutAndCountedButACompanyExpenseWithNoDateIsKept()
    {
        var money = new LegacyMoney(
            [],
            [Expense(1, 10, false, "sentinel-1@example.invalid", 70m, undated: true), Expense(2, null, true, "sentinel-1@example.invalid", 5m, undated: true), Expense(3, 10, false, "sentinel-1@example.invalid", 1m)],
            [],
            new HashSet<int>(),
            AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().After.ShouldBe(-6m);
        result.UndatedOrderExpensesLeftOut.ShouldBe(1);
    }

    [Fact]
    public void AnOrderExpenseOnAnOrderThatWillNotImportIsLeftOutAndCountedOnItsOwn()
    {
        var money = new LegacyMoney(
            [],
            [
                Expense(1, 10, false, "sentinel-1@example.invalid", 1m),
                Expense(2, 13, false, "sentinel-1@example.invalid", 70m),
                Expense(3, 99, false, "sentinel-1@example.invalid", 80m),
                Expense(4, 13, false, "sentinel-1@example.invalid", 90m, undated: true),
                Expense(5, null, true, "sentinel-1@example.invalid", 5m),
            ],
            [],
            new HashSet<int>(),
            AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().After.ShouldBe(-6m);
        result.UnplacedOrderExpensesLeftOut.ShouldBe(2);
        result.UndatedOrderExpensesLeftOut.ShouldBe(1);
    }

    [Fact]
    public void APaymentOnAnOrderThatWillNotImportIsLeftOutAndCounted()
    {
        var money = new LegacyMoney(
            [
                Payment(1, 10, "sentinel-1@example.invalid", 20m),
                Payment(2, 13, "sentinel-1@example.invalid", 300m),
                Payment(3, 99, "sentinel-1@example.invalid", 400m),
            ],
            [],
            [],
            new HashSet<int>(),
            AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().After.ShouldBe(20m);
        result.HolderTotal.ShouldBe(0m);
        result.UnplacedPaymentsLeftOut.ShouldBe(2);
        result.DeletedPaymentsLeftOut.ShouldBe(0);
    }

    [Fact]
    public void ATransferWhoseTwoSidesAreTheSameStaffMemberIsSkippedNotCounted()
    {
        var money = new LegacyMoney(
            [],
            [],
            [Transfer(1, "sentinel-1@example.invalid", "SENTINEL-ADA SENTINEL-ONE", 25m), Transfer(2, "sentinel-1@example.invalid", "sentinel-2@example.invalid", 5m)],
            new HashSet<int>(),
            AllOrders);
        var pairs = new[] { PairTo("SENTINEL-USER-1", FirstStaff), Pair("SENTINEL-USER-2", null, ambiguous: false) };

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], pairs, Users, money);

        result.TransfersSkipped.ShouldBe(1);
        result.TransfersCounted.ShouldBe(1);
        result.Rows.Single().After.ShouldBe(-5m);
        result.HolderTotal.ShouldBe(5m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("SENTINEL-NOBODY")]
    public void APaymentWhoseReceiverIsBlankOrUnknownGoesToTheHolderNotToAStaffRow(string? receiver)
    {
        var money = new LegacyMoney([Payment(1, 10, receiver, 75m)], [], [], new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff", received: 5m)], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.HolderTotal.ShouldBe(75m);
        var row = result.Rows.ShouldHaveSingleItem();
        row.Now.ShouldBe(5m);
        row.After.ShouldBe(5m);
        row.Legacy.ShouldBe(0m);
    }

    [Fact]
    public void ALegacyUserWithNoCspsStaffGoesToTheHolder()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-2@example.invalid", 60m)], [], [], new HashSet<int>(), AllOrders);
        var pairs = new[] { PairTo("SENTINEL-USER-1", FirstStaff), Pair("SENTINEL-USER-2", null, ambiguous: false) };

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], pairs, Users, money);

        result.HolderTotal.ShouldBe(60m);
        result.Rows.Single().After.ShouldBe(0m);
    }

    [Fact]
    public void AnAmbiguousPairGoesToTheHolderEvenWithAStaffIdOnIt()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-2@example.invalid", 60m)], [], [], new HashSet<int>(), AllOrders);
        var pairs = new[] { Pair("SENTINEL-USER-2", FirstStaff, ambiguous: true) };

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], pairs, Users, money);

        result.HolderTotal.ShouldBe(60m);
        result.Rows.Single().After.ShouldBe(0m);
    }

    [Fact]
    public void APairedStaffIdThatIsNotOnTheLiveCopyGoesToTheHolder()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-1@example.invalid", 60m)], [], [], new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(SecondStaff, "Second Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.HolderTotal.ShouldBe(60m);
        result.Rows.Single().After.ShouldBe(0m);
    }

    [Fact]
    public void ADisplayNameResolvesWhenExactlyOneLegacyUserHasIt()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-ada sentinel-one", 90m)], [], [], new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().After.ShouldBe(90m);
        result.HolderTotal.ShouldBe(0m);
    }

    [Fact]
    public void ADisplayNameTwoLegacyUsersShareGoesToTheHolder()
    {
        FullAspNetUsersRow[] users = [.. Users, User("SENTINEL-USER-4", "sentinel-4@example.invalid", "SENTINEL-ADA", "SENTINEL-ONE")];
        var money = new LegacyMoney([Payment(1, 10, "SENTINEL-ADA SENTINEL-ONE", 90m)], [], [], new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], users, money);

        result.HolderTotal.ShouldBe(90m);
        result.Rows.Single().After.ShouldBe(0m);
    }

    [Fact]
    public void TransfersWithBothSidesOnTheHolderAreSkippedAndTheRestAreCounted()
    {
        var money = new LegacyMoney(
            [],
            [],
            [
                Transfer(1, "SENTINEL-NOBODY", "SENTINEL-ALSO-NOBODY", 40m),
                Transfer(2, "sentinel-1@example.invalid", "sentinel-2@example.invalid", 25m),
                Transfer(3, null, "sentinel-1@example.invalid", 5m),
            ],
            new HashSet<int>(), AllOrders);
        var pairs = new[] { PairTo("SENTINEL-USER-1", FirstStaff), Pair("SENTINEL-USER-2", null, ambiguous: false) };

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff")], pairs, Users, money);

        result.TransfersSkipped.ShouldBe(1);
        result.TransfersCounted.ShouldBe(2);
        result.Rows.Single().After.ShouldBe(-20m);
        result.HolderTotal.ShouldBe(20m);
    }

    [Fact]
    public void StaffWithNoLegacyMoneyKeepTheirBalanceAndNoOpeningBalanceRowIsAdded()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-1@example.invalid", 10m)], [], [], new HashSet<int>(), AllOrders);
        var live = new[] { Sums(FirstStaff, "First Staff", received: 3m), Sums(SecondStaff, "Second Staff", received: 7m, refunds: 2m) };

        var result = BalancePreview.Build(live, [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Count.ShouldBe(2);
        var second = result.Rows.Single(row => row.StaffId == SecondStaff);
        second.Now.ShouldBe(5m);
        second.After.ShouldBe(5m);
        second.Legacy.ShouldBe(0m);
        result.Rows.Single(row => row.StaffId == FirstStaff).After.ShouldBe(13m);
        result.Rows.ShouldNotContain(static row => row.StaffId == LegacyHolder.Id);
    }

    [Fact]
    public void RefundsHandedBackStayAsTheLiveCopyHasThem()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-1@example.invalid", 10m)], [], [], new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff", received: 100m, refunds: 30m)], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().Now.ShouldBe(70m);
        result.Rows.Single().After.ShouldBe(80m);
    }

    [Fact]
    public void AmountsAreAddedAsDecimalWithNoRounding()
    {
        var money = new LegacyMoney(
            [Payment(1, 10, "sentinel-1@example.invalid", 0.001m), Payment(2, 10, "sentinel-1@example.invalid", 0.002m)],
            [],
            [],
            new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff", received: 0.10m)], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.Rows.Single().After.ShouldBe(0.103m);
    }

    [Fact]
    public void TheBalanceChangesCountIsTheStaffWhoseLegacyPartIsNotZero()
    {
        var money = new LegacyMoney([Payment(1, 10, "sentinel-1@example.invalid", 10m)], [], [], new HashSet<int>(), AllOrders);

        var result = BalancePreview.Build([Sums(FirstStaff, "First Staff"), Sums(SecondStaff, "Second Staff")], [PairTo("SENTINEL-USER-1", FirstStaff)], Users, money);

        result.StaffChanged.ShouldBe(1);
    }

    [Theory]
    [InlineData("sentinel-1@example.invalid", "SENTINEL-USER-1")]
    [InlineData("  SENTINEL-1@EXAMPLE.INVALID  ", "SENTINEL-USER-1")]
    [InlineData("sentinel-cal sentinel-three", "SENTINEL-USER-3")]
    [InlineData("  SENTINEL-CAL   SENTINEL-THREE ", "SENTINEL-USER-3")]
    [InlineData("SENTINEL-NOBODY", null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void TheResolverMatchesTheUserNameThenAUniqueDisplayName(string? value, string? expected) =>
        LegacyPersonResolver.Resolve(value, Users).ShouldBe(expected);

    [Fact]
    public void AUserNameBeatsADisplayNameThatSomeoneElseHas()
    {
        FullAspNetUsersRow[] users = [User("SENTINEL-USER-1", "same text", "A", "B"), User("SENTINEL-USER-2", "other", "same", "text")];

        LegacyPersonResolver.Resolve("same text", users).ShouldBe("SENTINEL-USER-1");
    }

    [Fact]
    public void ATwiceHeldUserNameIsNotResolved()
    {
        FullAspNetUsersRow[] users = [User("SENTINEL-USER-1", "dup", "A", "B"), User("SENTINEL-USER-2", "DUP", "C", "D")];

        LegacyPersonResolver.Resolve("dup", users).ShouldBeNull();
    }

    private static FullAspNetUsersRow User(string id, string userName, string first, string last) =>
        new() { Id = id, UserName = userName, FirstName = first, LastName = last };

    private static StaffMoneySums Sums(Guid id, string name, decimal received = 0m, decimal refunds = 0m) =>
        new(id, name, received, 0m, 0m, 0m, 0m, refunds);

    private static PeoplePair PairTo(string legacyUserId, Guid staffId) => Pair(legacyUserId, staffId, ambiguous: false);

    private static PeoplePair Pair(string legacyUserId, Guid? staffId, bool ambiguous) =>
        new("Legacy staff 1", legacyUserId, staffId, staffId is null ? PeopleMatchedBy.None : PeopleMatchedBy.Email, PeopleRoleCheck.Passes, ambiguous, [], null, []);

    private static FullPaymentsRow Payment(int id, int orderId, string? paidTo, decimal amount, bool isDeleted = false) =>
        new() { PaymentId = id, OrderId = orderId, PaidTo = paidTo!, Amount = amount, IsDeleted = isDeleted };

    private static FullExpensesRow Expense(int id, int? orderId, bool company, string paidBy, decimal amount, bool undated = false) =>
        new() { ExpenseId = id, OrderId = orderId, IsCompanyExpenses = company, PaidBy = paidBy, Amount = amount, SpentDate = undated ? null : new DateTime(2025, 6, 1) };

    private static FullMoneyTransfersRow Transfer(int id, string? from, string? to, decimal amount) =>
        new() { MoneyTransfersId = id, TransferFrom = from!, TransferTo = to!, TransferAmount = amount };
}
