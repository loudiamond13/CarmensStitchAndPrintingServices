using System.Globalization;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Planning;
using Csps.LegacyMigration.Reading;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The import and the reconciler each work out the used order type and the statuses whose category is dropped (16 D-69), without calling each
/// other. These facts feed both the same made-up rows and require the same answers.
/// </summary>
public sealed class ReconcileAgreementTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly DateTime OrderDate = new(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);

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

        var legacy = new LegacySide(orders, [], [], [], [], typeIds, 0, 0, 0, withCategory.Count);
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
}
