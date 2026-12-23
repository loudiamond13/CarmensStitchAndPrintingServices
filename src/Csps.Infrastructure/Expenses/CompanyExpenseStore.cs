using Csps.Application.Ports;
using Csps.Domain.Expenses;
using Csps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Csps.Infrastructure.Expenses;

/// <summary><see cref="ICompanyExpenses"/> over EF: tracked rows, saved by the unit of work.</summary>
internal sealed class CompanyExpenseStore(CspsDbContext context) : ICompanyExpenses
{
    private const string SoftDeleteFilter = "SoftDelete";

    public void Add(CompanyExpense expense)
    {
        ArgumentNullException.ThrowIfNull(expense);
        context.CompanyExpenses.Add(expense);
    }

    public void Remove(CompanyExpense expense)
    {
        ArgumentNullException.ThrowIfNull(expense);
        context.CompanyExpenses.Remove(expense);
    }

    public async Task<CompanyExpense?> FindAsync(Guid id, bool includeDeleted, CancellationToken cancellationToken)
    {
        var query = includeDeleted
            ? context.CompanyExpenses.IgnoreQueryFilters([SoftDeleteFilter])
            : context.CompanyExpenses.AsQueryable();
        return await query.SingleOrDefaultAsync(expense => expense.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<int>> FindPresentLegacyIdsAsync(IReadOnlyCollection<int> legacyIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(legacyIds);

        var ids = legacyIds.Select(static id => (int?)id).ToList();
        var present = await context.CompanyExpenses.IgnoreQueryFilters([SoftDeleteFilter])
            .Where(expense => ids.Contains(expense.LegacyId))
            .Select(static expense => expense.LegacyId!.Value)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return present.ToHashSet();
    }
}
