using Csps.Domain.Expenses;
using Csps.Domain.OrderLists;
using Csps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Importing;

/// <summary>
/// The retired "Garments" product type every legacy item uses (15 D-14, P7). An existing one, active or retired, is reused and left as it is.
/// If there is none, it is created and retired in one save, by the Legacy holder, with no audit entry (16 D-29).
/// </summary>
internal static class GarmentsProductType
{
    /// <summary>The name of the product type.</summary>
    public const string Name = "Garments";

    /// <summary>
    /// The stand-in id the plan uses for the pure checks while Garments does not exist yet. It never reaches a write: a real run creates
    /// Garments and rebuilds the plan with its real id before the first order is saved, and the reference lookups skip this id.
    /// </summary>
    public static readonly Guid PendingId = new("00000000-0000-0000-0000-00000000a001");

    /// <summary>Finds the product type by its name, whether it is active or retired.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Its id, or null when there is none.</returns>
    public static async Task<Guid?> FindAsync(IServiceProvider provider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);

        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var context = scope.ServiceProvider.GetRequiredService<CspsDbContext>();
            return await FindAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Finds the product type, or creates it retired in one save.</summary>
    /// <param name="provider">The tool's service provider.</param>
    /// <param name="time">The clock.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The id of the product type.</returns>
    public static async Task<Guid> EnsureAsync(IServiceProvider provider, TimeProvider time, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(time);

        var scope = provider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var context = scope.ServiceProvider.GetRequiredService<CspsDbContext>();
            if (await FindAsync(context, cancellationToken).ConfigureAwait(false) is { } existing)
            {
                return existing;
            }

            var now = time.GetUtcNow();
            var created = ProductType.Create(Name, CategoryTones.Neutral, now);
            if (created.IsFailure || created.Value.Retire(now).IsFailure)
            {
                throw new InvalidOperationException("The Garments product type was refused by the domain.");
            }

            context.ProductTypes.Add(created.Value);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return created.Value.Id;
        }
    }

    private static async Task<Guid?> FindAsync(CspsDbContext context, CancellationToken cancellationToken)
    {
        var normalized = OrderListEntry.Normalize(Name);
        return await context.ProductTypes.AsNoTracking()
            .Where(entry => entry.NormalizedName == normalized)
            .Select(static entry => (Guid?)entry.Id)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
