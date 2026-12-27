using System.Globalization;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// A mutable pair of in-memory snapshots that agree with each other: two orders, a company expense, one deleted payment, one discount per
/// order, one order expense per order, one image and a second order type no order uses. A fact edits one value and compares.
/// </summary>
internal sealed class ReconcileTestSides
{
    public static readonly Guid Staff = new("11111111-1111-1111-1111-111111111111");

    public static readonly Guid Ada = new("22222222-2222-2222-2222-222222222222");

    public static readonly Guid Bea = new("33333333-3333-3333-3333-333333333333");

    public List<FullOrdersRow> Orders { get; } = [];

    public List<FullOrderItemsRow> Items { get; } = [];

    public List<FullPaymentsRow> Payments { get; } = [];

    public List<FullDiscountsRow> Discounts { get; } = [];

    public List<FullExpensesRow> Expenses { get; } = [];

    public static Guid CashId { get; } = OrderListSeed.PaymentMethods.Single(static row => row.Name == "Cash").Id;

    public List<FullMoneyTransfersRow> Transfers { get; } = [];

    public List<CspsTransfer> CspsTransfers { get; } = [];

    public List<int> OrderTypeIds { get; } = [1, 2];

    public List<FullStatusesRow> Statuses { get; } =
    [
        new() { StatusId = 1, StatusName = "Open" },
        new() { StatusId = 2, StatusName = "In Progress" },
        new() { StatusId = 3, StatusName = "Completed" },
    ];

    public List<CspsOrder> Csps { get; } = [];

    public List<CspsCompanyExpense> Company { get; } = [];

    public List<string> MalformedLegacyNumbers { get; } = [];

    public List<FullAspNetUsersRow> Users { get; } = [];

    public List<StaffAccount> StaffAccounts { get; } = [];

    public Dictionary<Guid, string> UserNames { get; } = [];

    public static string RemovedLine(string date, string amount, string receiver = "Legacy import", string remover = "Legacy import") =>
        $"Legacy payment removed: {date}, \u20b1{amount}, received by {receiver}, removed by {remover}.";

    public static string DiscountLine(string reason, string giver = "Legacy import") => $"Legacy discount \"{reason}\" given by {giver}.";

    public static ReconcileTestSides Clean()
    {
        var date = new DateTime(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);
        var sides = new ReconcileTestSides();
        // A part with no date of its own is created with its order; the others at their own date.
        var first = new DateTimeOffset(2025, 3, 4, 2, 30, 0, TimeSpan.Zero);
        var second = first.AddMilliseconds(1);
        sides.Orders.AddRange(
            new FullOrdersRow { OrderId = 1, OrderName = "A", OrderDate = date, TotalAmount = 1600m, PaidAmount = 800m, TotalDiscount = 100m, TotalBalance = 800m, TotalExpenses = 200m, OrderTypeId = 1, StatusId = 3, IsDeleted = false },
            new FullOrdersRow { OrderId = 2, OrderName = "B", OrderDate = date, TotalAmount = 550m, PaidAmount = 100m, TotalDiscount = 50m, TotalBalance = 450m, TotalExpenses = 55.25m, OrderTypeId = 1, StatusId = 2, IsDeleted = false });
        sides.Items.AddRange(
            new FullOrderItemsRow { OrderItemId = 1, OrderId = 1, Description = "Polo", Quantity = 10, Price = 150m },
            new FullOrderItemsRow { OrderItemId = 2, OrderId = 1, Description = "Cap", Quantity = 5, Price = 40m, IsDone = true },
            new FullOrderItemsRow { OrderItemId = 3, OrderId = 2, Description = "Shirt", Quantity = 3, Price = 200m });
        sides.Payments.AddRange(
            new FullPaymentsRow { PaymentId = 1, OrderId = 1, PaidBy = "Payer One", Amount = 800m, IsDeleted = false, PaymentDate = date.AddDays(1) },
            new FullPaymentsRow { PaymentId = 2, OrderId = 1, PaidBy = "Payer Gone", Amount = 400m, IsDeleted = true, PaymentDate = date },
            new FullPaymentsRow { PaymentId = 3, OrderId = 2, Amount = 100m, IsDeleted = false, PaymentDate = date.AddDays(2) });
        sides.Discounts.AddRange(
            new FullDiscountsRow { OrderDiscountId = 1, OrderId = 1, Description = "Club", Amount = 100m },
            new FullDiscountsRow { OrderDiscountId = 2, OrderId = 2, Description = "Promo", Amount = 50m });
        sides.Expenses.AddRange(
            new FullExpensesRow { ExpenseId = 1, IsCompanyExpenses = true, Description = "Rent", Amount = 120m, SpentDate = date },
            new FullExpensesRow { ExpenseId = 2, OrderId = 1, Description = "Thread", Amount = 200m, SpentDate = date.AddDays(3) },
            new FullExpensesRow { ExpenseId = 3, OrderId = 2, Description = "Ink", Amount = 55.25m, SpentDate = date.AddDays(4) });
        sides.Csps.AddRange(
            new CspsOrder(
                "ORD-2025-L0001", 1, false, 1600m, 800m, 800m, 100m, 200m, LegacyHolder.Id,
                [new CspsItem(10, 150m, LegacyHolder.Id, "Polo", first), new CspsItem(5, 40m, LegacyHolder.Id, "Cap", first)],
                [new CspsPayment(800m, LegacyHolder.Id, LegacyHolder.Id, "Payer One", new DateOnly(2025, 3, 5), CashId, CreatedAtUtc: first.AddDays(1))],
                [new CspsDiscount(true, 100m, LegacyHolder.Id, "Club", first)],
                [new CspsOrderExpense(200m, LegacyHolder.Id, LegacyHolder.Id, "Thread", new DateOnly(2025, 3, 7), OrderExpenseCategory.OthersId, first.AddDays(3))],
                0,
                "A",
                RemovedLine("Mar 4, 2025", "400.00") + "\n" + DiscountLine("Club"),
                new DateOnly(2025, 3, 4),
                OrderStatus.Completed,
                CreatedAtUtc: new DateTimeOffset(2025, 3, 4, 2, 30, 0, TimeSpan.Zero),
                StatusChangedAtUtc: new DateTimeOffset(2025, 3, 7, 2, 30, 0, TimeSpan.Zero),
                StatusChanges: [new CspsStatusChange(null, OrderStatus.Completed, LegacyHolder.Id, new DateTimeOffset(2025, 3, 7, 2, 30, 0, TimeSpan.Zero))]),
            new CspsOrder(
                "ORD-2025-L0002", 2, false, 550m, 100m, 450m, 50m, 55.25m, LegacyHolder.Id,
                [new CspsItem(3, 200m, LegacyHolder.Id, "Shirt", second)],
                [new CspsPayment(100m, LegacyHolder.Id, LegacyHolder.Id, null, new DateOnly(2025, 3, 6), CashId, CreatedAtUtc: first.AddDays(2))],
                [new CspsDiscount(true, 50m, LegacyHolder.Id, "Promo", second)],
                [new CspsOrderExpense(55.25m, LegacyHolder.Id, LegacyHolder.Id, "Ink", new DateOnly(2025, 3, 8), OrderExpenseCategory.OthersId, first.AddDays(4))],
                0,
                "B",
                DiscountLine("Promo"),
                new DateOnly(2025, 3, 4),
                OrderStatus.InProduction,
                // The two orders share a stored time, so the second is created one millisecond later.
                CreatedAtUtc: new DateTimeOffset(2025, 3, 4, 2, 30, 0, 1, TimeSpan.Zero),
                StatusChangedAtUtc: new DateTimeOffset(2025, 3, 8, 2, 30, 0, TimeSpan.Zero),
                StatusChanges: [new CspsStatusChange(null, OrderStatus.InProduction, LegacyHolder.Id, new DateTimeOffset(2025, 3, 8, 2, 30, 0, TimeSpan.Zero))]));
        sides.Company.Add(new CspsCompanyExpense(1, 120m, LegacyHolder.Id, LegacyHolder.Id, new DateOnly(2025, 3, 4), ExpenseCategory.OthersId, "Rent", first));
        return sides;
    }

    // Adds two matched people and three transfers between them. The second falls on the next day in Manila, has no recorder and was changed later.
    // The third has the same values as the first.
    public static ReconcileTestSides WithTransfers()
    {
        var sides = Clean();
        sides.Users.AddRange(
            [
                new FullAspNetUsersRow { Id = "U1", UserName = "ada.user", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Alpha" },
                new FullAspNetUsersRow { Id = "U2", UserName = "bea.user", Email = "bea@example.invalid", FirstName = "Bea", LastName = "Beta" },
            ]);
        sides.StaffAccounts.AddRange(
            [
                new StaffAccount(Ada, "ada@example.invalid", "Ada", "Alpha", true, false),
                new StaffAccount(Bea, "bea@example.invalid", "Bea", "Beta", true, false),
            ]);
        var sent = new DateTime(2025, 5, 1, 10, 0, 0, DateTimeKind.Unspecified);
        var late = new DateTime(2025, 5, 2, 17, 30, 0, DateTimeKind.Unspecified);
        sides.Transfers.AddRange(
            [
                new FullMoneyTransfersRow { MoneyTransfersId = 1, TransferFrom = "ada.user", TransferTo = "bea.user", TransferDate = sent, TransferAmount = 500m, TransferBy = "Ada Alpha" },
                new FullMoneyTransfersRow { MoneyTransfersId = 2, TransferFrom = "bea.user", TransferTo = "ada.user", TransferDate = late, TransferAmount = 125.5m, UpdatedBy = "bea.user", UpdatedDate = late.AddDays(1) },
                new FullMoneyTransfersRow { MoneyTransfersId = 3, TransferFrom = "ada.user", TransferTo = "bea.user", TransferDate = sent, TransferAmount = 500m, TransferBy = "Ada Alpha" },
            ]);
        var sentUtc = new DateTimeOffset(sent, TimeSpan.Zero);
        var lateUtc = new DateTimeOffset(late, TimeSpan.Zero);
        var first = new CspsTransfer(Ada, Bea, 500m, new DateOnly(2025, 5, 1), null, false, false, Ada, sentUtc, null, null);
        sides.CspsTransfers.AddRange([first, new CspsTransfer(Bea, Ada, 125.5m, new DateOnly(2025, 5, 3), null, false, false, LegacyHolder.Id, lateUtc, Bea, lateUtc.AddDays(1)), first]);
        return sides;
    }

    // The history row carries the status-changed time, so it moves with it. So do the items and discounts created with the order.
    public void Stamp(int index, DateTimeOffset created, DateTimeOffset statusChanged)
    {
        var order = Csps[index];
        Csps[index] = order with
        {
            CreatedAtUtc = created,
            StatusChangedAtUtc = statusChanged,
            StatusChanges = [.. (order.StatusChanges ?? []).Select(row => row with { ChangedAtUtc = statusChanged })],
            Items = [.. order.Items.Select(row => row.CreatedAtUtc == order.CreatedAtUtc ? row with { CreatedAtUtc = created } : row)],
            Discounts = [.. order.Discounts.Select(row => row.CreatedAtUtc == order.CreatedAtUtc ? row with { CreatedAtUtc = created } : row)],
        };
    }

    public LegacySide BuildLegacy() => new(Orders, Items, Payments, Discounts, Expenses, OrderTypeIds, Transfers, 1, 3, 3) { Users = Users, Statuses = Statuses };

    public CspsSide BuildCsps() => new(Csps, Company, 1) { Transfers = CspsTransfers, MalformedLegacyNumbers = MalformedLegacyNumbers, Staff = StaffAccounts, UserNames = UserNames };

    public RowComparisonResult Rows() => RowComparison.Compare(BuildLegacy(), BuildCsps(), Compare());

    public ReconciliationResult Compare() => Reconciler.Compare(BuildLegacy(), BuildCsps());
}

/// <summary>A temp folder that holds its own <c>_local</c> folder, for report files. It is deleted on disposal and is never the real <c>_local/</c>.</summary>
internal sealed class ReportTempFolder : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "csps-report-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));

    public string PrivateFolder => Path.Combine(Root, "_local", "legacy-migration");

    public string SummaryPath => Path.Combine(Root, "committed", "17-REHEARSAL-RECONCILIATION.md");

    // A clock that reads the given instant and shows it at -06:00, so the report timestamps are fixed.
    public static FakeTimeProvider Clock(DateTimeOffset now)
    {
        var clock = new FakeTimeProvider(now);
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(-6), "Test", "Test"));
        return clock;
    }

    public ReconcileRequest RequestFor(string source, string target, DateTimeOffset now) =>
        new(source, target, PrivateFolder, SummaryPath, Clock(now), Root);

    public async Task<string> ReadPrivateAsync()
    {
        var file = Directory.GetFiles(PrivateFolder, "reconciliation-*.md").ShouldHaveSingleItem();
        return await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken);
    }

    // The text under one "## " heading, up to the next one.
    public static string Section(string text, string heading)
    {
        var start = text.IndexOf($"\n## {heading}\n", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"The report has no '{heading}' section.");
        var next = text.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        return next < 0 ? text[start..] : text[start..next];
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            RemoveLinks(Root);
            Directory.Delete(Root, recursive: true);
        }
    }

    // A directory link is removed on its own, so deleting the folder never follows it.
    private static void RemoveLinks(string folder)
    {
        foreach (var directory in Directory.GetDirectories(folder))
        {
            if (new DirectoryInfo(directory).LinkTarget is not null)
            {
                Directory.Delete(directory);
            }
            else
            {
                RemoveLinks(directory);
            }
        }
    }
}
