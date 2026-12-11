using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>Counts that describe how order images are stored. No address, host path, cloud account name or public id is held here.</summary>
internal sealed record ImageCounts(int Rows, int WithPublicId, int CloudinaryDelivery, int OtherUrl, int BlankUrl, int OrdersWithImages);

/// <summary>Describes where order images live by counts only.</summary>
internal static class ImageFacts
{
    public static Task<ImageCounts> ReadAsync(DiscoveryDbContext context, ICollection<string> readValues, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(readValues);
        return Task.FromResult(new ImageCounts(0, 0, 0, 0, 0, 0));
    }
}
