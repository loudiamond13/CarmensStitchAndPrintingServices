using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.Legacy.SharedTests;

/// <summary>Made-up legacy rows and people for the mapping tests. Emails use @example.invalid only.</summary>
internal static class MappingTestData
{
    public static readonly Guid StaffAda = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid StaffBea = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid Garments = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static readonly DateTime StoredOrderDate = new(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);

    public static readonly IReadOnlyDictionary<int, string?> StatusNames = new Dictionary<int, string?>
    {
        [1] = "Open",
        [2] = "In Progress",
        [3] = "Completed",
    };

    public static LegacyPeople People() => LegacyPeople.Build(
        [
            new FullAspNetUsersRow { Id = "a", UserName = "ada", Email = "ada@example.invalid", FirstName = "Ada", LastName = "Example" },
            new FullAspNetUsersRow { Id = "b", UserName = "bea", Email = "bea@example.invalid", FirstName = "Bea", LastName = "Example" },
            new FullAspNetUsersRow { Id = "c", UserName = "cy", Email = "cy@example.invalid", FirstName = "Cy", LastName = "Example" },
        ],
        [],
        [],
        [
            new LiveStaff(StaffAda, "ada@example.invalid", "Zed", "Zero", "Manager", true, false),
            new LiveStaff(StaffBea, "bea@example.invalid", "Yan", "One", "Admin", true, false),
        ]);

    public static IReadOnlyDictionary<Guid, string> StaffNames { get; } = new Dictionary<Guid, string>
    {
        [StaffAda] = "Zed Zero",
        [StaffBea] = "Yan One",
    };

    public static LegacyMappingContext Context(params FullOrdersRow[] ties) => new(
        People(),
        StatusNames,
        Garments,
        StaffNames,
        TieOffsets.Assign(ties.Where(static order => order.OrderDate is not null).Select(static order => (order.OrderId, order.OrderDate!.Value))),
        LegacyTimeWindow.Open,
        null);

    public static FullOrdersRow LegacyOrder(int id = 42, DateTime? date = null, int status = 2, string name = "Test Team", string? createdBy = "ada", string? updatedBy = "bea") => new()
    {
        OrderId = id,
        OrderName = name,
        OrderDate = date ?? StoredOrderDate,
        Note = null,
        CreatedBy = createdBy,
        UpdatedBy = updatedBy,
        IsDeleted = false,
        OrderTypeId = 1,
        StatusId = status,
        TotalAmount = 9999.99m,
        PaidAmount = 8888.88m,
        TotalDiscount = 7777.77m,
        TotalBalance = 6666.66m,
        TotalExpenses = 5555.55m,
    };

    public static FullOrderItemsRow LegacyItem(int id = 1, int orderId = 42, string description = "Jersey", int quantity = 2, decimal price = 450m, string createdBy = "ada") => new()
    {
        OrderItemId = id,
        OrderId = orderId,
        Description = description,
        Quantity = quantity,
        Price = price,
        CreatedBy = createdBy,
    };

    public static FullPaymentsRow LegacyPayment(int id = 1, int orderId = 42, decimal amount = 500m, string? paidBy = "Team Captain", string paidTo = "ada", DateTime? date = null, string createdBy = "ada") => new()
    {
        PaymentId = id,
        OrderId = orderId,
        PaymentDate = date ?? new DateTime(2025, 3, 4, 9, 45, 30, DateTimeKind.Unspecified),
        PaidBy = paidBy,
        PaidTo = paidTo,
        CreatedBy = createdBy,
        Amount = amount,
        IsDeleted = false,
    };

    public static FullDiscountsRow LegacyDiscount(int id = 1, int orderId = 42, string description = "Loyal team", decimal amount = 50m, string givenBy = "ada") => new()
    {
        OrderDiscountId = id,
        OrderId = orderId,
        Description = description,
        Amount = amount,
        DiscountedBy = givenBy,
    };

    public static FullExpensesRow LegacyExpense(int id = 1, int? orderId = 42, bool company = false, decimal amount = 120m, string description = "Thread", DateTime? spent = null, string paidBy = "ada") => new()
    {
        ExpenseId = id,
        OrderId = orderId,
        Description = description,
        SpentDate = spent ?? new DateTime(2025, 3, 5, 3, 0, 0, DateTimeKind.Unspecified),
        IsCompanyExpenses = company,
        Amount = amount,
        PaidBy = paidBy,
    };

    public static FullMoneyTransfersRow LegacyTransfer(int id = 1, string from = "ada", string to = "bea", decimal amount = 300m, DateTime? date = null, string? recordedBy = "ada") => new()
    {
        MoneyTransfersId = id,
        TransferFrom = from,
        TransferTo = to,
        TransferDate = date ?? new DateTime(2025, 3, 5, 3, 0, 0, DateTimeKind.Unspecified),
        TransferAmount = amount,
        TransferBy = recordedBy,
    };

    public static LegacyOrderParts Parts(
        IEnumerable<FullOrderItemsRow>? items = null,
        IEnumerable<FullPaymentsRow>? payments = null,
        IEnumerable<FullDiscountsRow>? discounts = null,
        IEnumerable<FullExpensesRow>? expenses = null) => new([.. items ?? []], [.. payments ?? []], [.. discounts ?? []], [.. expenses ?? []]);
}
