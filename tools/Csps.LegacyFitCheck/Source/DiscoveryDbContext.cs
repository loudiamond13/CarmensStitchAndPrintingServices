using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Source;

/// <summary>The legacy restore as discovery reads it, over the full model: LINQ reads only, no tracking, and every save is refused.</summary>
internal sealed class DiscoveryDbContext(DbContextOptions<DiscoveryDbContext> options) : DbContext(options)
{
    public IQueryable<FullOrdersRow> Orders => Set<FullOrdersRow>();

    public IQueryable<FullOrderItemsRow> OrderItems => Set<FullOrderItemsRow>();

    public IQueryable<FullPaymentsRow> Payments => Set<FullPaymentsRow>();

    public IQueryable<FullDiscountsRow> Discounts => Set<FullDiscountsRow>();

    public IQueryable<FullExpensesRow> Expenses => Set<FullExpensesRow>();

    public IQueryable<FullMoneyTransfersRow> MoneyTransfers => Set<FullMoneyTransfersRow>();

    public IQueryable<FullOrderImagesRow> OrderImages => Set<FullOrderImagesRow>();

    public IQueryable<FullOrderTypesRow> OrderTypes => Set<FullOrderTypesRow>();

    public IQueryable<FullStatusesRow> Statuses => Set<FullStatusesRow>();

    public IQueryable<FullAspNetUsersRow> AspNetUsers => Set<FullAspNetUsersRow>();

    public IQueryable<FullAspNetRolesRow> AspNetRoles => Set<FullAspNetRolesRow>();

    public IQueryable<FullAspNetUserRolesRow> AspNetUserRoles => Set<FullAspNetUserRolesRow>();

    public IQueryable<FullAspNetUserClaimsRow> AspNetUserClaims => Set<FullAspNetUserClaimsRow>();

    public IQueryable<FullAspNetRoleClaimsRow> AspNetRoleClaims => Set<FullAspNetRoleClaimsRow>();

    public IQueryable<FullAspNetUserLoginsRow> AspNetUserLogins => Set<FullAspNetUserLoginsRow>();

    public IQueryable<FullAspNetUserTokensRow> AspNetUserTokens => Set<FullAspNetUserTokensRow>();

    public IQueryable<FullEfMigrationsHistoryRow> EfMigrationsHistory => Set<FullEfMigrationsHistoryRow>();

    public IQueryable<CatalogDatabaseRow> CatalogDatabases => Set<CatalogDatabaseRow>();

    public IQueryable<CatalogTableRow> CatalogTables => Set<CatalogTableRow>();

    public IQueryable<CatalogPartitionRow> CatalogPartitions => Set<CatalogPartitionRow>();

    public IQueryable<CatalogIndexUsageRow> CatalogIndexUsage => Set<CatalogIndexUsageRow>();

    public IQueryable<LegacyColumn> Columns => Set<LegacyColumn>();

    /// <summary>Opens a read context on the given connection string. No logging is attached.</summary>
    public static DiscoveryDbContext Open(string connectionString) =>
        new(new DbContextOptionsBuilder<DiscoveryDbContext>()
            .UseSqlServer(connectionString)
            .AddInterceptors(new ReadOnlyCommandGuard())
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options);

    public override int SaveChanges() => throw ReadOnly();

    public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw ReadOnly();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw ReadOnly();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) => throw ReadOnly();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        LegacyFullModel.Configure(modelBuilder);
        CatalogViews.Configure(modelBuilder);
    }

    private static InvalidOperationException ReadOnly() => new("The legacy restore is read-only.");
}
