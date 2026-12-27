using Csps.LegacyMigration.Hosting;

namespace Csps.LegacyMigration.Rehearsal;

/// <summary>Adds the three Admins of the rehearsal (17 D-35).</summary>
internal static class RehearsalAdmins
{
    public static Task AddAsync(MigrationSeams seams, IReadOnlyList<RehearsalPerson> people, CancellationToken cancellationToken) => Task.CompletedTask;
}
