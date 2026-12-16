using Microsoft.EntityFrameworkCore;

namespace Csps.Legacy.Shared.Source;

/// <summary>The one base of both legacy read contexts: every save path is refused.</summary>
internal abstract class ReadOnlyLegacyContext(DbContextOptions options) : DbContext(options)
{
    public override int SaveChanges() => throw ReadOnly();

    public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw ReadOnly();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw ReadOnly();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) => throw ReadOnly();

    private static InvalidOperationException ReadOnly() => new("The legacy restore is read-only.");
}
