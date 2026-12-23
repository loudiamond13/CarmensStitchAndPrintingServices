using Csps.Legacy.Shared.Source;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.Legacy.Testing;

/// <summary>
/// A throwaway database built from the full discovery model and filled with one standard made-up dataset: three orders (completed with a stored
/// balance, in progress, open), two orders on the exact same date, a trailing-space name, a deleted payment, a payment with no payer, discounts given
/// by display name, order and company expenses, two transfers, one image, three users with three roles, and one stored procedure.
/// Every value is a SENTINEL value or ends in example.invalid. Later plans read the ids below and never edit this file.
/// </summary>
internal sealed class FakeLegacyRestore : IAsyncDisposable
{
    public const string SentinelName = "SENTINEL-NAME-7Q";

    public const string CompletedOrderName = SentinelName + " Club";

    public const string TrailingSpaceName = SentinelName + " ";

    public const int CompletedOrderId = 1;

    public const int InProgressOrderId = 2;

    public const int OpenOrderId = 3;

    public const int TrailingSpaceOrderId = OpenOrderId;

    public const int OpenStatusId = 1;

    public const int InProgressStatusId = 2;

    public const int CompletedStatusId = 3;

    public const int FirstOrderTypeId = 1;

    public const int SecondOrderTypeId = 2;

    public const int ActivePaymentId = 1;

    public const int DeletedPaymentId = 2;

    public const int NoPayerPaymentId = 3;

    public const int FirstDiscountId = 1;

    public const int SecondDiscountId = 2;

    public const int CompanyExpenseId = 1;

    public const int FirstOrderExpenseId = 2;

    public const int SecondOrderExpenseId = 3;

    public const int FirstTransferId = 1;

    public const int SecondTransferId = 2;

    public const int ImageId = 1;

    public const string ImageUrl = "https://example.invalid/sentinel/image-1.jpg";

    public const string AdminUserId = "SENTINEL-USER-1";

    public const string CompanyUserId = "SENTINEL-USER-2";

    public const string EmployeeUserId = "SENTINEL-USER-3";

    public const string AdminUserName = "sentinel-1@example.invalid";

    public const string CompanyUserName = "sentinel-2@example.invalid";

    public const string EmployeeUserName = "sentinel-3@example.invalid";

    public const string AdminDisplayName = "SENTINEL-ADA SENTINEL-ONE";

    public const string CompanyDisplayName = "SENTINEL-BEN SENTINEL-TWO";

    public const string EmployeeDisplayName = "SENTINEL-CAL SENTINEL-THREE";

    public const string AdminRoleId = "SENTINEL-ROLE-ADMIN";

    public const string CompanyRoleId = "SENTINEL-ROLE-COMPANY";

    public const string EmployeeRoleId = "SENTINEL-ROLE-EMPLOYEE";

    public const string ProcedureName = "OpenOrdersSummary";

    /// <summary>The exact order date shared by the completed and the in-progress order.</summary>
    public static readonly DateTime TiedOrderDate = new(2025, 3, 4, 2, 30, 0, DateTimeKind.Unspecified);

    private readonly CspsDatabase _database;
    private bool _autoCloseIsOff;

    private FakeLegacyRestore(CspsDatabase database) => _database = database;

    public string ConnectionString => _database.ConnectionString;

    /// <summary>Creates the tables of the full model and fills them with the standard sentinel dataset.</summary>
    public static async Task<FakeLegacyRestore> CreateAsync(CancellationToken cancellationToken)
    {
        var database = await CspsDatabase.CreateEmptyAsync(150).ConfigureAwait(false);
        var fake = new FakeLegacyRestore(database);
        try
        {
            var context = fake.OpenWrite();
            await using (context.ConfigureAwait(false))
            {
                await context.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
                Seed(context);
                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }

            await fake.ExecuteTestSqlAsync($"CREATE PROCEDURE [{ProcedureName}] AS SELECT 1 AS [Total]", cancellationToken).ConfigureAwait(false);
            return fake;
        }
        catch
        {
            await fake.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Adds one made-up row.</summary>
    public async Task AddRowAsync<T>(T row, CancellationToken cancellationToken)
        where T : class
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
            context.Add(row);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Counts the rows of one modeled table.</summary>
    public async Task<int> CountAsync<T>(CancellationToken cancellationToken)
        where T : class
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
            return await context.Set<T>().CountAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Reads the name of one order, for tests that prove a write did not land.</summary>
    public async Task<string?> OrderNameAsync(int orderId, CancellationToken cancellationToken)
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
            return await context.Set<FullOrdersRow>().Where(row => row.OrderId == orderId).Select(row => row.OrderName).SingleAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Runs one test-only statement, such as altering a fake table to stand for drift. The one raw SQL helper allowed in the fakes (owner ruling D-64), run only on throwaway CSPS_Test databases.</summary>
    public async Task ExecuteTestSqlAsync(string statement, CancellationToken cancellationToken)
    {
        var context = OpenWrite();
        await using (context.ConfigureAwait(false))
        {
#pragma warning disable EF1002 // Test-only statement written in the test itself, never user input.
            await context.Database.ExecuteSqlRawAsync(statement, cancellationToken).ConfigureAwait(false);
#pragma warning restore EF1002
        }
    }

    /// <summary>Marks this fake restore read-only, as <c>Restore-LegacyReceipt.ps1 -MakeReadOnly</c> does for the real one (P10). Test-only; the name is the throwaway database's own.</summary>
    public async Task MakeReadOnlyAsync(CancellationToken cancellationToken)
    {
        if (!TestDatabaseName.IsDisposable(_database.DatabaseName))
        {
            throw new InvalidOperationException("Only a throwaway CSPS_Test database may be marked read-only.");
        }

        // LocalDB closes an idle database by itself, and then the read-only flag can read as off for a moment. The setting stays, and a read-only
        // database refuses the change, so it is sent once, before the first switch.
        if (!_autoCloseIsOff)
        {
            await ExecuteOnMasterAsync($"ALTER DATABASE [{_database.DatabaseName}] SET AUTO_CLOSE OFF", cancellationToken).ConfigureAwait(false);
            _autoCloseIsOff = true;
        }

        await ExecuteOnMasterAsync($"ALTER DATABASE [{_database.DatabaseName}] SET READ_ONLY WITH ROLLBACK IMMEDIATE", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Makes this fake restore writable again, so a test can change it after it was marked read-only.</summary>
    public async Task MakeWritableAsync(CancellationToken cancellationToken)
    {
        if (!TestDatabaseName.IsDisposable(_database.DatabaseName))
        {
            throw new InvalidOperationException("Only a throwaway CSPS_Test database may be changed this way.");
        }

        await ExecuteOnMasterAsync($"ALTER DATABASE [{_database.DatabaseName}] SET READ_WRITE WITH ROLLBACK IMMEDIATE", cancellationToken).ConfigureAwait(false);
    }

    // The database's own connections are closed by ROLLBACK IMMEDIATE, so the switch runs from the master database on a connection that is not pooled.
    private async Task ExecuteOnMasterAsync(string statement, CancellationToken cancellationToken)
    {
        var master = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master", Pooling = false }.ConnectionString;
        var context = new DbContext(new DbContextOptionsBuilder<DbContext>().UseSqlServer(master).Options);
        await using (context.ConfigureAwait(false))
        {
#pragma warning disable EF1002 // Test-only statement built from a validated throwaway database name.
            await context.Database.ExecuteSqlRawAsync(statement, cancellationToken).ConfigureAwait(false);
#pragma warning restore EF1002
        }
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private static void Seed(WriteContext context)
    {
        context.AddRange(
            new FullOrderTypesRow { OrderTypeId = FirstOrderTypeId, OrderTypeName = "Polo Shirt" },
            new FullOrderTypesRow { OrderTypeId = SecondOrderTypeId, OrderTypeName = "Jersey" });
        context.AddRange(
            new FullStatusesRow { StatusId = OpenStatusId, StatusName = "Open", StatusCategory = "Active" },
            new FullStatusesRow { StatusId = InProgressStatusId, StatusName = "In Progress", StatusCategory = "Active" },
            new FullStatusesRow { StatusId = CompletedStatusId, StatusName = "Completed", StatusCategory = "Closed" });

        context.AddRange(
            new FullOrdersRow
            {
                OrderId = CompletedOrderId,
                OrderName = CompletedOrderName,
                OrderDate = TiedOrderDate,
                TotalAmount = 1700m,
                IsDeleted = false,
                CreatedBy = AdminUserName,
                UpdatedBy = CompanyUserName,
                PaidAmount = 800m,
                TotalDiscount = 100m,
                TotalBalance = 800m,
                TotalExpenses = 200m,
                OrderTypeId = FirstOrderTypeId,
                StatusId = CompletedStatusId,
            },
            new FullOrdersRow
            {
                OrderId = InProgressOrderId,
                OrderName = SentinelName + " Team",
                OrderDate = TiedOrderDate,
                TotalAmount = 600m,
                IsDeleted = false,
                CreatedBy = CompanyUserName,
                PaidAmount = 100m,
                TotalDiscount = 50m,
                TotalBalance = 450m,
                TotalExpenses = 55.25m,
                OrderTypeId = SecondOrderTypeId,
                StatusId = InProgressStatusId,
            },
            new FullOrdersRow
            {
                OrderId = OpenOrderId,
                OrderName = TrailingSpaceName,
                OrderDate = new DateTime(2025, 4, 10, 9, 15, 0, DateTimeKind.Unspecified),
                TotalAmount = 250m,
                IsDeleted = false,
                CreatedBy = EmployeeUserName,
                TotalBalance = 250m,
                OrderTypeId = FirstOrderTypeId,
                StatusId = OpenStatusId,
            });

        var itemDate = new DateTime(2025, 3, 5, 1, 0, 0, DateTimeKind.Unspecified);
        context.AddRange(
            new FullOrderItemsRow { OrderItemId = 1, OrderId = CompletedOrderId, Description = "Sample polo", Quantity = 10, Price = 150m, IsDone = false, CreatedBy = AdminUserName, CreatedDate = itemDate },
            new FullOrderItemsRow { OrderItemId = 2, OrderId = CompletedOrderId, Description = "Sample cap", Quantity = 5, Price = 40m, IsDone = true, CreatedBy = AdminUserName, UpdatedBy = CompanyUserName, CreatedDate = itemDate, UpdatedDate = itemDate.AddDays(1) },
            new FullOrderItemsRow { OrderItemId = 3, OrderId = InProgressOrderId, Description = "Sample jersey", Quantity = 3, Price = 200m, CreatedBy = CompanyUserName, CreatedDate = itemDate },
            new FullOrderItemsRow { OrderItemId = 4, OrderId = OpenOrderId, Description = "Sample vest", Quantity = 1, Price = 250m, CreatedBy = EmployeeUserName, CreatedDate = itemDate });

        context.AddRange(
            new FullPaymentsRow
            {
                PaymentId = ActivePaymentId,
                OrderId = CompletedOrderId,
                PaymentDate = new DateTime(2025, 3, 10, 3, 0, 0, DateTimeKind.Unspecified),
                PaidBy = AdminDisplayName,
                CreatedBy = AdminUserName,
                IsDeleted = false,
                Amount = 800m,
                PaidTo = CompanyUserName,
            },
            new FullPaymentsRow
            {
                PaymentId = DeletedPaymentId,
                OrderId = CompletedOrderId,
                PaymentDate = new DateTime(2025, 3, 12, 3, 0, 0, DateTimeKind.Unspecified),
                PaidBy = AdminDisplayName,
                CreatedBy = AdminUserName,
                UpdatedBy = CompanyUserName,
                DeletedBy = CompanyUserName,
                IsDeleted = true,
                Amount = 400m,
                PaidTo = CompanyUserName,
                UpdatedDate = new DateTime(2025, 3, 13, 3, 0, 0, DateTimeKind.Unspecified),
            },
            new FullPaymentsRow
            {
                PaymentId = NoPayerPaymentId,
                OrderId = InProgressOrderId,
                PaymentDate = new DateTime(2025, 3, 20, 3, 0, 0, DateTimeKind.Unspecified),
                CreatedBy = CompanyUserName,
                IsDeleted = false,
                Amount = 100m,
                PaidTo = EmployeeUserName,
            });

        context.AddRange(
            new FullDiscountsRow { OrderDiscountId = FirstDiscountId, OrderId = CompletedOrderId, Description = "Club discount", Amount = 100m, DiscountedBy = AdminDisplayName },
            new FullDiscountsRow { OrderDiscountId = SecondDiscountId, OrderId = InProgressOrderId, Description = "Team discount", Amount = 50m, DiscountedBy = CompanyDisplayName });

        context.AddRange(
            new FullExpensesRow { ExpenseId = CompanyExpenseId, Description = "Sample thread", SpentDate = new DateTime(2025, 3, 15, 4, 0, 0, DateTimeKind.Unspecified), IsCompanyExpenses = true, Amount = 120m, PaidBy = AdminUserName },
            new FullExpensesRow { ExpenseId = FirstOrderExpenseId, OrderId = CompletedOrderId, Description = "Sample fabric", SpentDate = new DateTime(2025, 3, 16, 4, 0, 0, DateTimeKind.Unspecified), Amount = 200m, PaidBy = CompanyUserName },
            new FullExpensesRow { ExpenseId = SecondOrderExpenseId, OrderId = InProgressOrderId, Description = "Sample ink", SpentDate = new DateTime(2025, 3, 21, 4, 0, 0, DateTimeKind.Unspecified), Amount = 55.25m, PaidBy = EmployeeUserName, UpdatedBy = CompanyUserName, UpdatedDate = new DateTime(2025, 3, 22, 4, 0, 0, DateTimeKind.Unspecified) });

        context.AddRange(
            new FullMoneyTransfersRow { MoneyTransfersId = FirstTransferId, TransferFrom = AdminUserName, TransferTo = CompanyUserName, TransferDate = new DateTime(2025, 5, 1, 10, 0, 0, DateTimeKind.Unspecified), TransferAmount = 500m, TransferBy = AdminUserName },
            new FullMoneyTransfersRow { MoneyTransfersId = SecondTransferId, TransferFrom = CompanyUserName, TransferTo = AdminUserName, TransferDate = new DateTime(2025, 5, 2, 11, 30, 0, DateTimeKind.Unspecified), TransferAmount = 125.5m, TransferBy = CompanyUserName });

        context.Add(new FullOrderImagesRow { ImageId = ImageId, OrderId = CompletedOrderId, ImageUrl = ImageUrl, PublicId = "sentinel/image-1" });

        AddUser(context, new FullAspNetUsersRow { Id = AdminUserId, UserName = AdminUserName, NormalizedUserName = AdminUserName.ToUpperInvariant(), Email = AdminUserName, NormalizedEmail = AdminUserName.ToUpperInvariant(), EmailConfirmed = true, FirstName = "SENTINEL-ADA", LastName = "SENTINEL-ONE" }, hasCode: false);
        AddUser(context, new FullAspNetUsersRow { Id = CompanyUserId, UserName = CompanyUserName, NormalizedUserName = CompanyUserName.ToUpperInvariant(), Email = CompanyUserName, NormalizedEmail = CompanyUserName.ToUpperInvariant(), EmailConfirmed = true, LockoutEnabled = true, FirstName = "SENTINEL-BEN", LastName = "SENTINEL-TWO" }, hasCode: true);
        AddUser(context, new FullAspNetUsersRow { Id = EmployeeUserId, UserName = EmployeeUserName, NormalizedUserName = EmployeeUserName.ToUpperInvariant(), Email = string.Empty, NormalizedEmail = string.Empty, FirstName = "SENTINEL-CAL", LastName = "SENTINEL-THREE" }, hasCode: false);

        AddRole(context, new FullAspNetRolesRow { Id = AdminRoleId, Name = "Admin", NormalizedName = "ADMIN" });
        AddRole(context, new FullAspNetRolesRow { Id = CompanyRoleId, Name = "Company", NormalizedName = "COMPANY" });
        AddRole(context, new FullAspNetRolesRow { Id = EmployeeRoleId, Name = "Employee", NormalizedName = "EMPLOYEE" });
        context.AddRange(
            new FullAspNetUserRolesRow { UserId = AdminUserId, RoleId = AdminRoleId },
            new FullAspNetUserRolesRow { UserId = CompanyUserId, RoleId = CompanyRoleId },
            new FullAspNetUserRolesRow { UserId = EmployeeUserId, RoleId = EmployeeRoleId });

        context.Add(new FullEfMigrationsHistoryRow { MigrationId = "20250101000000_SentinelInitial", ProductVersion = "8.0.0" });
    }

    // The secret columns have no row property, so their placeholder values are set through the entry.
    private static void AddUser(WriteContext context, FullAspNetUsersRow user, bool hasCode)
    {
        var entry = context.Add(user);
        entry.Property("PasswordHash").CurrentValue = "SENTINEL-HASH-" + user.Id;
        entry.Property("SecurityStamp").CurrentValue = "SENTINEL-STAMP-" + user.Id;
        entry.Property("ConcurrencyStamp").CurrentValue = "SENTINEL-CONCURRENCY-" + user.Id;
        entry.Property("LoginVerificationCode").CurrentValue = hasCode ? "SENTINEL-CODE-" + user.Id : null;
    }

    private static void AddRole(WriteContext context, FullAspNetRolesRow role)
    {
        var entry = context.Add(role);
        entry.Property("ConcurrencyStamp").CurrentValue = "SENTINEL-CONCURRENCY-" + role.Id;
    }

    private WriteContext OpenWrite() => new(new DbContextOptionsBuilder<WriteContext>().UseSqlServer(ConnectionString).Options);

    /// <summary>A test-only context over the full model that can save.</summary>
    private sealed class WriteContext(DbContextOptions<WriteContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => LegacyFullModel.Configure(modelBuilder);
    }
}
