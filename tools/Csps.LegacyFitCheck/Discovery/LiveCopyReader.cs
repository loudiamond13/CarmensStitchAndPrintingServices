using Csps.Application.Money;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Infrastructure.Money;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>One CSPS staff account on the live copy.</summary>
/// <param name="Id">The account id.</param>
/// <param name="Email">The sign-in address; null when the account has none.</param>
/// <param name="FirstName">The first name.</param>
/// <param name="LastName">The last name.</param>
/// <param name="Role">The staff role, Admin or Manager.</param>
/// <param name="IsActive">False once the account is deactivated.</param>
/// <param name="IsDeleted">True once the account is soft-deleted.</param>
internal sealed record LiveStaff(Guid Id, string? Email, string FirstName, string LastName, string Role, bool IsActive, bool IsDeleted);

/// <summary>Which list entries and which holder the live copy already has. Yes or no facts only.</summary>
/// <param name="HolderPresent">The Legacy holder account exists (D-10).</param>
/// <param name="GarmentsPresent">A Garments product type exists (D-14), active or retired.</param>
/// <param name="GarmentsRetired">The Garments product type exists and is retired.</param>
/// <param name="CashPresent">The seeded Cash payment method exists (D-15).</param>
/// <param name="OrderExpenseOthersPresent">The seeded order expense Others category exists (D-16).</param>
/// <param name="CompanyExpenseOthersPresent">The seeded company expense Others category exists (D-16).</param>
internal sealed record LiveListFacts(
    bool HolderPresent,
    bool GarmentsPresent,
    bool GarmentsRetired,
    bool CashPresent,
    bool OrderExpenseOthersPresent,
    bool CompanyExpenseOthersPresent);

/// <summary>Reads the private live copy through a CSPS context that only lets LINQ reads through.</summary>
internal static class LiveCopyReader
{
    private const string GarmentsName = "Garments";
    private const string CashName = "Cash";

    /// <summary>Opens a read-only CSPS context on the given connection string. No logging is attached.</summary>
    public static CspsDbContext Open(string connectionString)
    {
        var builder = new DbContextOptionsBuilder<CspsDbContext>();
        CspsDbContextOptions.Configure(builder, connectionString);
        builder.AddInterceptors(new ReadOnlyCommandGuard());
        builder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        return new CspsDbContext(builder.Options);
    }

    /// <summary>
    /// Reads the Admin and Manager accounts the way the ledger page does, through the same staff reader, then adds each account's address and
    /// names. The Legacy holder is never read.
    /// </summary>
    public static async Task<IReadOnlyList<LiveStaff>> ReadStaffAsync(CspsDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var people = await new StaffMoneyReader(context).ListStaffPeopleAsync(cancellationToken).ConfigureAwait(false);
        if (people.Count == 0)
        {
            return [];
        }

        var ids = people.Select(static person => person.Id).ToArray();
        var users = await context.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .Select(static user => new { user.Id, user.Email, user.FirstName, user.LastName })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var byId = users.ToDictionary(static user => user.Id);

        return
        [
            .. people.Select(person =>
            {
                var user = byId[person.Id];
                return new LiveStaff(person.Id, user.Email, user.FirstName, user.LastName, person.Role, person.IsActive, person.IsDeleted);
            }),
        ];
    }

    /// <summary>Reads each account's money sums through the ledger's own reader, so money on hand is worked out the way the ledger page does.</summary>
    public static async Task<IReadOnlyList<StaffMoneySums>> ReadSumsAsync(CspsDbContext context, IReadOnlyCollection<Guid> staffIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(staffIds);

        return staffIds.Count == 0
            ? []
            : await new StaffMoneyReader(context).GetSumsAsync(staffIds, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Checks, with LINQ reads only, which list entries and which holder the live copy already has.</summary>
    public static async Task<LiveListFacts> ReadListFactsAsync(CspsDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var cashId = OrderListSeed.PaymentMethods.Single(static row => row.Name == CashName).Id;
        var garments = OrderListEntry.Normalize(GarmentsName);

        var holder = await context.Users.AsNoTracking().AnyAsync(static user => user.Id == LegacyHolder.Id, cancellationToken).ConfigureAwait(false);
        var garmentsPresent = await context.ProductTypes.AsNoTracking().AnyAsync(entry => entry.NormalizedName == garments, cancellationToken).ConfigureAwait(false);
        var garmentsActive = await context.ProductTypes.AsNoTracking().AnyAsync(entry => entry.NormalizedName == garments && entry.RetiredAtUtc == null, cancellationToken).ConfigureAwait(false);
        var cash = await context.PaymentMethods.AsNoTracking().AnyAsync(entry => entry.Id == cashId, cancellationToken).ConfigureAwait(false);
        var orderOthers = await context.OrderExpenseCategories.AsNoTracking().AnyAsync(static entry => entry.Id == OrderListSeed.OrderExpenseOthersId, cancellationToken).ConfigureAwait(false);
        var companyOthers = await context.ExpenseCategories.AsNoTracking().AnyAsync(static entry => entry.Id == ExpenseCategorySeed.OthersId, cancellationToken).ConfigureAwait(false);

        return new LiveListFacts(holder, garmentsPresent, garmentsPresent && !garmentsActive, cash, orderOthers, companyOthers);
    }
}
