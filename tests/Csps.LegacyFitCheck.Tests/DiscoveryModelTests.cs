using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The discovery model covers every legacy table and marks its secrets and person columns, and the context refuses every write. Made-up rows in a throwaway database only.</summary>
public sealed class DiscoveryModelTests
{
    private static readonly string[] ToolFolders = ["tools/Csps.LegacyFitCheck", "tools/Csps.Legacy.Shared"];
    private const string ModelFile = "tools/Csps.Legacy.Shared/Source/LegacyFullModel.cs";

    private static readonly string[] LegacyTables =
    [
        "AspNetRoleClaims",
        "AspNetRoles",
        "AspNetUserClaims",
        "AspNetUserLogins",
        "AspNetUserRoles",
        "AspNetUserTokens",
        "AspNetUsers",
        "Discounts",
        "Expenses",
        "MoneyTransfers",
        "OrderImages",
        "OrderItems",
        "OrderTypes",
        "Orders",
        "Payments",
        "Statuses",
        "__EFMigrationsHistory",
    ];

    private static readonly string[] CredentialColumns =
    [
        "AspNetRoles.ConcurrencyStamp",
        "AspNetUserTokens.Value",
        "AspNetUsers.ConcurrencyStamp",
        "AspNetUsers.LoginVerificationCode",
        "AspNetUsers.PasswordHash",
        "AspNetUsers.SecurityStamp",
    ];

    private static readonly string[] PersonColumns =
    [
        "Discounts.DiscountedBy",
        "Discounts.UpdatedBy",
        "Expenses.PaidBy",
        "Expenses.UpdatedBy",
        "MoneyTransfers.TransferBy",
        "MoneyTransfers.TransferFrom",
        "MoneyTransfers.TransferTo",
        "MoneyTransfers.UpdatedBy",
        "OrderItems.CreatedBy",
        "OrderItems.UpdatedBy",
        "Orders.CreatedBy",
        "Orders.DeletedBy",
        "Orders.UpdatedBy",
        "Payments.CreatedBy",
        "Payments.DeletedBy",
        "Payments.PaidBy",
        "Payments.PaidTo",
        "Payments.UpdatedBy",
    ];

    // The credential column names that no tool file other than the model may hold. The token Value column is too common a word to scan for.
    private static readonly string[] ScannedCredentialNames = ["PasswordHash", "SecurityStamp", "ConcurrencyStamp", "LoginVerificationCode"];

    [Fact]
    public void EveryLegacyTableHasOneRowType()
    {
        var tables = ModelColumns().Select(static column => column.Table).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

        tables.ShouldBe(LegacyTables);
        using var context = OpenModelOnly();
        var mappedEntities = context.Model.GetEntityTypes().Where(static entityType => entityType.GetTableName() is not null).ToList();
        mappedEntities.Count.ShouldBe(LegacyTables.Length);
    }

    [Fact]
    public void CredentialColumnsAreMarkedAndNamedNowhereElse()
    {
        var credential = ModelColumns().Where(static column => column.IsCredential).ToList();

        credential.Select(static column => column.Name).Order(StringComparer.Ordinal).ToList().ShouldBe(CredentialColumns);
        credential.ShouldAllBe(static column => column.IsShadow, "A credential column has no property on the row type, so no code can read its value off a row.");
        credential.ShouldAllBe(static column => !column.IsPerson);

        var repoRoot = FindRepoRoot();
        var offenders = ToolFolders
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(repoRoot, folder), "*.cs", SearchOption.AllDirectories))
            .Select(file => Path.GetRelativePath(repoRoot, file).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(static relative => IsScanned(relative) && relative != ModelFile)
            .Where(relative => NamesACredentialColumn(File.ReadAllText(Path.Combine(repoRoot, relative))))
            .ToList();

        offenders.ShouldBeEmpty("Only tools/Csps.Legacy.Shared/Source/LegacyFullModel.cs names a credential column; every other file uses the annotation.");
    }

    [Theory]
    [InlineData("var hash = row.PasswordHash;", true)]
    [InlineData("// the SecurityStamp is not read", true)]
    [InlineData("EF.Property<string>(row, \"LoginVerificationCode\")", true)]
    [InlineData("property.FindAnnotation(LegacyFullModel.CredentialAnnotation)", false)]
    public void TheCredentialScannerFlagsAFileThatNamesAColumn(string text, bool expected) =>
        NamesACredentialColumn(text).ShouldBe(expected);

    [Fact]
    public void PersonColumnsAreMarked()
    {
        var person = ModelColumns().Where(static column => column.IsPerson).ToList();

        person.Select(static column => column.Name).Order(StringComparer.Ordinal).ToList().ShouldBe(PersonColumns);
    }

    [Fact]
    public async Task EveryTableReadsBackOnTheFakeRestore()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                var orders = await context.Orders.OrderBy(row => row.OrderId).ToListAsync(token);
                orders.Select(row => row.OrderId).ShouldBe([FakeLegacyRestore.CompletedOrderId, FakeLegacyRestore.InProgressOrderId, FakeLegacyRestore.OpenOrderId]);
                orders[0].OrderName.ShouldBe(FakeLegacyRestore.CompletedOrderName);
                orders[0].TotalAmount.ShouldBe(1700m);
                orders[0].TotalBalance.ShouldBe(800m);
                orders[1].TotalExpenses.ShouldBe(55.25m);
                orders[0].OrderDate.ShouldBe(FakeLegacyRestore.TiedOrderDate);
                orders[1].OrderDate.ShouldBe(FakeLegacyRestore.TiedOrderDate);
                orders[2].OrderName.ShouldBe(FakeLegacyRestore.TrailingSpaceName);
                orders[2].OrderName!.EndsWith(' ').ShouldBeTrue();

                (await context.OrderItems.CountAsync(token)).ShouldBe(4);
                (await context.OrderItems.SingleAsync(row => row.OrderItemId == 1, token)).Price.ShouldBe(150m);

                var payments = await context.Payments.OrderBy(row => row.PaymentId).ToListAsync(token);
                payments.Count.ShouldBe(3);
                payments[FakeLegacyRestore.DeletedPaymentId - 1].IsDeleted.ShouldBe(true);
                payments[FakeLegacyRestore.DeletedPaymentId - 1].DeletedBy.ShouldBe(FakeLegacyRestore.CompanyUserName);
                payments[FakeLegacyRestore.NoPayerPaymentId - 1].PaidBy.ShouldBeNull();

                var discounts = await context.Discounts.ToListAsync(token);
                discounts.Count.ShouldBe(2);
                discounts.ShouldAllBe(row => row.DiscountDate == null && row.DiscountedBy.Contains("SENTINEL-"));

                var expenses = await context.Expenses.OrderBy(row => row.ExpenseId).ToListAsync(token);
                expenses.Select(row => row.IsCompanyExpenses).ShouldBe([true, false, false]);
                expenses[0].OrderId.ShouldBeNull();

                var transfers = await context.MoneyTransfers.OrderBy(row => row.MoneyTransfersId).ToListAsync(token);
                transfers.Select(row => row.TransferAmount).ShouldBe([500m, 125.5m]);
                transfers.ShouldAllBe(row => row.TransferFrom != row.TransferTo);

                (await context.OrderImages.SingleAsync(token)).ImageUrl.ShouldBe(FakeLegacyRestore.ImageUrl);
                (await context.OrderTypes.CountAsync(token)).ShouldBe(2);
                (await context.Statuses.CountAsync(token)).ShouldBe(3);

                var users = await context.AspNetUsers.OrderBy(row => row.Id).ToListAsync(token);
                users.Select(row => row.UserName).ShouldBe([FakeLegacyRestore.AdminUserName, FakeLegacyRestore.CompanyUserName, FakeLegacyRestore.EmployeeUserName]);
                users.Count(row => string.IsNullOrEmpty(row.Email)).ShouldBe(1);
                (await context.AspNetRoles.Select(row => row.Name).OrderBy(name => name).ToListAsync(token)).ShouldBe(["Admin", "Company", "Employee"]);
                (await context.AspNetUserRoles.CountAsync(token)).ShouldBe(3);
                (await context.AspNetUserClaims.CountAsync(token)).ShouldBe(0);
                (await context.AspNetRoleClaims.CountAsync(token)).ShouldBe(0);
                (await context.AspNetUserLogins.CountAsync(token)).ShouldBe(0);
                (await context.AspNetUserTokens.CountAsync(token)).ShouldBe(0);
                (await context.EfMigrationsHistory.CountAsync(token)).ShouldBe(1);

                // Secret columns are counted on the server and never read back.
                (await context.AspNetUsers.CountAsync(row => EF.Property<string?>(row, "PasswordHash") != null, token)).ShouldBe(3);
                (await context.AspNetUsers.CountAsync(row => EF.Property<string?>(row, "LoginVerificationCode") != null, token)).ShouldBe(1);
            }
        }
    }

    [Fact]
    public async Task ALinqReadOnTheDiscoveryContextWorks()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                (await context.Orders.CountAsync(token)).ShouldBe(3);
            }
        }
    }

    [Fact]
    public async Task SaveChangesIsRefused()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                var message = (await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(token))).Message;
                message.ShouldBe("The legacy restore is read-only.");
                await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(acceptAllChangesOnSuccess: false, token));
                Should.Throw<InvalidOperationException>(() => context.SaveChanges()).Message.ShouldBe("The legacy restore is read-only.");
                Should.Throw<InvalidOperationException>(() => context.SaveChanges(acceptAllChangesOnSuccess: false)).Message.ShouldBe("The legacy restore is read-only.");
            }

            (await fake.CountAsync<FullOrdersRow>(token)).ShouldBe(3);
        }
    }

    [Fact]
    public async Task BulkDeleteAndBulkUpdateAreRefusedAndChangeNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                await Should.ThrowAsync<InvalidOperationException>(() => context.Orders.ExecuteDeleteAsync(token));
                await Should.ThrowAsync<InvalidOperationException>(
                    () => context.Orders.ExecuteUpdateAsync(set => set.SetProperty(row => row.OrderName, "changed"), token));
            }

            (await fake.CountAsync<FullOrdersRow>(token)).ShouldBe(3);
            (await fake.OrderNameAsync(1, token)).ShouldBe(FakeLegacyRestore.SentinelName + " Club");
        }
    }

    [Fact]
    public async Task RawSqlCommandsAreRefusedAndChangeNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await CreateWithOneOrderAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var context = DiscoveryDbContext.Open(fake.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                // Raw SQL appears here only to prove the guard refuses it; the tool itself holds none.
                await Should.ThrowAsync<InvalidOperationException>(() => context.Database.ExecuteSqlRawAsync("DELETE FROM [Orders]", token));
                await Should.ThrowAsync<InvalidOperationException>(async () => await context.Set<FullOrdersRow>().FromSqlRaw("SELECT * FROM [Orders]").ToListAsync(token));
                await Should.ThrowAsync<InvalidOperationException>(async () => await context.Database.SqlQueryRaw<int>("SELECT 1 AS [Value]").ToListAsync(token));
            }

            (await fake.CountAsync<FullOrdersRow>(token)).ShouldBe(3);
        }
    }

    private static Task<FakeLegacyRestore> CreateWithOneOrderAsync(CancellationToken token) => FakeLegacyRestore.CreateAsync(token);

    private static DiscoveryDbContext OpenModelOnly() => DiscoveryDbContext.Open("Server=model-only.invalid;Database=ModelOnly;Integrated Security=true");

    // Builds the model without a connection: the context only reads its metadata.
    private static List<ModelColumn> ModelColumns()
    {
        using var context = OpenModelOnly();
        return
        [
            .. context.Model.GetEntityTypes()
                .Where(static entityType => entityType.GetTableName() is not null)
                .SelectMany(static entityType => entityType.GetProperties().Select(property => new ModelColumn(
                    entityType.GetTableName()!,
                    property.GetColumnName(),
                    property.FindAnnotation(LegacyFullModel.CredentialAnnotation)?.Value is true,
                    property.FindAnnotation(LegacyFullModel.PersonAnnotation)?.Value is true,
                    property.IsShadowProperty()))),
        ];
    }

    private static bool NamesACredentialColumn(string text) =>
        ScannedCredentialNames.Any(name => text.Contains(name, StringComparison.Ordinal));

    // Bin, obj and the trial seeder are out of scope: the seeder sets placeholder values on CSPS trial users, not legacy ones.
    private static bool IsScanned(string relativePath)
    {
        var segments = relativePath.Split('/');
        return !segments.Contains("bin", StringComparer.OrdinalIgnoreCase)
            && !segments.Contains("obj", StringComparer.OrdinalIgnoreCase)
            && !segments.Contains("Trial", StringComparer.Ordinal);
    }

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (Csps.slnx) was not found.");
    }

    private sealed record ModelColumn(string Table, string Column, bool IsCredential, bool IsPerson, bool IsShadow)
    {
        public string Name => $"{Table}.{Column}";
    }
}
