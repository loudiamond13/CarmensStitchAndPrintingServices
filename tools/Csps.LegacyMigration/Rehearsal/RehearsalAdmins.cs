using Csps.Application.Auth;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.LegacyMigration.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Rehearsal;

/// <summary>
/// Adds the three Admins of the rehearsal (17 D-35), all or none, so the people check finds them by email. It is for the rehearsal database
/// only: accounts on the live site are made by hand on the Users page. The accounts get no password and no email, so nobody can sign in with them.
/// </summary>
internal static class RehearsalAdmins
{
    /// <summary>Checks the target again, then adds the people in one transaction.</summary>
    /// <param name="seams">The seams that hold the target and the clock.</param>
    /// <param name="people">The people of the Admins file.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>A task that completes when all accounts are saved.</returns>
    /// <exception cref="InvalidOperationException">The target is not the rehearsal database. Nothing is opened first.</exception>
    public static async Task AddAsync(MigrationSeams seams, IReadOnlyList<RehearsalPerson> people, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(seams);
        ArgumentNullException.ThrowIfNull(people);

        RehearsalDatabase.RequireAllowed(seams.LocalTargetConnection, seams.AllowedLocalTarget, seams.LocalDataSource);
        var provider = MigrationHost.Build(seams.LocalTargetConnection, seams.Time, "rehearsal-admins", dryRun: false, static services => services.AddCspsIdentity());
        await using (provider.ConfigureAwait(false))
        {
            var scope = provider.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                var accounts = scope.ServiceProvider.GetRequiredService<IUserAccounts>();
                await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().InTransactionAsync(
                    async token =>
                    {
                        foreach (var person in people)
                        {
                            await accounts.CreateAsync(new NewUserAccount(person.Email, person.FirstName, person.LastName, Roles.Admin, Password: null), token).ConfigureAwait(false);
                        }

                        return people.Count;
                    },
                    cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
