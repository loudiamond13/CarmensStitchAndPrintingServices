using System.Data;
using Csps.Domain.Expenses;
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

    /// <summary>Gets every product type.</summary>
    public IQueryable<ProductType> ProductTypes => Context.ProductTypes;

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
