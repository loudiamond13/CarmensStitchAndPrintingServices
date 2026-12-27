using System.Data;
using Csps.Application.Security;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.Money;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// The target as the reconciler reads it: the CSPS context behind <see cref="ReadOnlyCommandGuard"/> with no tracking, inside one read
/// transaction that is never committed. Query filters are ignored so soft-deleted rows count. The context cannot be subclassed, so it is wrapped.
/// </summary>
internal sealed class TargetReadContext : IAsyncDisposable
{
    private readonly IDbContextTransaction _transaction;

    private TargetReadContext(CspsDbContext context, IDbContextTransaction transaction)
    {
        Context = context;
        _transaction = transaction;
    }

    /// <summary>Gets the guarded context. Only the write-refusal test touches it directly.</summary>
    internal CspsDbContext Context { get; }

    /// <summary>Gets every order, soft-deleted ones included.</summary>
    public IQueryable<Order> Orders => Context.Orders.IgnoreQueryFilters();

    /// <summary>Gets every company expense, soft-deleted ones included.</summary>
    public IQueryable<CompanyExpense> CompanyExpenses => Context.CompanyExpenses.IgnoreQueryFilters();

    /// <summary>Gets every money transfer, soft-deleted ones included.</summary>
    public IQueryable<MoneyTransfer> MoneyTransfers => Context.MoneyTransfers.IgnoreQueryFilters();

    /// <summary>Gets every product type.</summary>
    public IQueryable<ProductType> ProductTypes => Context.ProductTypes;

    /// <summary>
    /// Reads the Admin and Manager accounts the way the ledger page lists staff: an account counts when it holds either role. The Legacy
    /// holder is left out.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The staff accounts, in id order.</returns>
    public async Task<IReadOnlyList<StaffAccount>> ReadStaffAsync(CancellationToken cancellationToken)
    {
        var rows = await Context.Users
            .Where(static user => user.Id != LegacyHolder.Id)
            .Select(user => new
            {
                user.Id,
                user.Email,
                user.FirstName,
                user.LastName,
                user.IsActive,
                Deleted = user.DeletedAtUtc != null,
                Role = (from userRole in Context.UserRoles
                        join role in Context.Roles on userRole.RoleId equals role.Id
                        where userRole.UserId == user.Id && (role.Name == Roles.Admin || role.Name == Roles.Manager)
                        orderby role.Name
                        select role.Name).FirstOrDefault(),
            })
            .Where(static row => row.Role != null)
            .OrderBy(static row => row.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. rows.Select(static row => new StaffAccount(row.Id, row.Email, row.FirstName, row.LastName, row.IsActive, row.Deleted))];
    }

    /// <summary>Reads the display name ("First Last") of every account except the Legacy holder.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The names by account id.</returns>
    public async Task<IReadOnlyDictionary<Guid, string>> ReadUserNamesAsync(CancellationToken cancellationToken)
    {
        var rows = await Context.Users
            .Where(static user => user.Id != LegacyHolder.Id)
            .Select(static user => new { user.Id, user.FirstName, user.LastName })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.ToDictionary(static row => row.Id, static row => $"{row.FirstName} {row.LastName}".Trim());
    }

    /// <summary>Opens the read context and its read transaction.</summary>
    /// <param name="connectionString">The target database.</param>
    /// <param name="cancellationToken">Cancels the open.</param>
    /// <returns>The open context.</returns>
    public static async Task<TargetReadContext> OpenAsync(string connectionString, CancellationToken cancellationToken)
    {
        var builder = new DbContextOptionsBuilder<CspsDbContext>();
        CspsDbContextOptions.Configure(builder, connectionString);
        builder.AddInterceptors(new ReadOnlyCommandGuard()).UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

        var context = new CspsDbContext(builder.Options);
        try
        {
            var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
            return new TargetReadContext(context, transaction);
        }
        catch
        {
            await context.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Rolls the read transaction back (it is never committed) and closes the context.</summary>
    /// <returns>A task that completes when both are closed.</returns>
    public async ValueTask DisposeAsync()
    {
        await _transaction.DisposeAsync().ConfigureAwait(false);
        await Context.DisposeAsync().ConfigureAwait(false);
    }
}
