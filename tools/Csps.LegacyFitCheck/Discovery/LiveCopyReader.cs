using Csps.Infrastructure.Money;
using Csps.Infrastructure.Persistence;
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

/// <summary>Reads the private live copy through a CSPS context that only lets LINQ reads through.</summary>
internal static class LiveCopyReader
{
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
}
