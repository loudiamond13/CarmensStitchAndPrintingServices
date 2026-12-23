using Microsoft.EntityFrameworkCore;

namespace Csps.Legacy.Shared.Source;

/// <summary>The legacy restore as the check reads it: LINQ reads only, no tracking, and every save is refused.</summary>
internal sealed class LegacyDbContext(DbContextOptions<LegacyDbContext> options) : ReadOnlyLegacyContext(options)
{
    public IQueryable<LegacyOrderRow> Orders => Set<LegacyOrderRow>();

    public IQueryable<LegacyOrderItemRow> OrderItems => Set<LegacyOrderItemRow>();

    public IQueryable<LegacyPaymentRow> Payments => Set<LegacyPaymentRow>();

    public IQueryable<LegacyDiscountRow> Discounts => Set<LegacyDiscountRow>();

    public IQueryable<LegacyExpenseRow> Expenses => Set<LegacyExpenseRow>();

    public IQueryable<LegacyUserRow> Users => Set<LegacyUserRow>();

    public IQueryable<LegacyRoleRow> Roles => Set<LegacyRoleRow>();

    public IQueryable<LegacyUserRoleRow> UserRoles => Set<LegacyUserRoleRow>();

    public IQueryable<LegacyOrderTypeRow> OrderTypes => Set<LegacyOrderTypeRow>();

    public IQueryable<LegacyStatusRow> Statuses => Set<LegacyStatusRow>();

    public IQueryable<CatalogDatabaseRow> CatalogDatabases => Set<CatalogDatabaseRow>();

    public IQueryable<CatalogTableRow> CatalogTables => Set<CatalogTableRow>();

    public IQueryable<CatalogPartitionRow> CatalogPartitions => Set<CatalogPartitionRow>();

    public IQueryable<CatalogIndexUsageRow> CatalogIndexUsage => Set<CatalogIndexUsageRow>();

    public IQueryable<LegacyColumn> Columns => Set<LegacyColumn>();

    /// <summary>Opens a read context on the given connection string. No logging is attached.</summary>
    public static LegacyDbContext Open(string connectionString) =>
        new(new DbContextOptionsBuilder<LegacyDbContext>()
            .UseSqlServer(connectionString)
            .AddInterceptors(new ReadOnlyCommandGuard())
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        LegacyModel.Configure(modelBuilder);
        CatalogViews.Configure(modelBuilder);
    }
}
