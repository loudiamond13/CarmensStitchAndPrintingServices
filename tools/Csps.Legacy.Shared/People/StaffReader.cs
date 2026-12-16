using Csps.Application.Money;
using Csps.Infrastructure.Money;
using Csps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Csps.Legacy.Shared.People;

/// <summary>Reads the staff of a CSPS database. Read only.</summary>
internal static class StaffReader
{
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
