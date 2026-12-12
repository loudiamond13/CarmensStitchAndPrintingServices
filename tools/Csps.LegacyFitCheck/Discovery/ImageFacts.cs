using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>Counts that describe how order images are stored. No address, host path, cloud account name or public id is held here.</summary>
internal sealed record ImageCounts(int Rows, int WithPublicId, int CloudinaryDelivery, int OtherUrl, int BlankUrl, int OrdersWithImages);

/// <summary>
/// Describes where order images live by counts only. The few address and public id values are read into memory so the privacy check
/// can refuse a facts file that would print one (D-17).
/// </summary>
internal static class ImageFacts
{
    private const string CloudinaryHost = "res.cloudinary.com";

    // The resource type that follows the cloud name in a delivery address. It is a fixed word, and "image" is also a heading word.
    private static readonly string[] ResourceTypes = ["image", "video", "raw"];

    public static async Task<ImageCounts> ReadAsync(DiscoveryDbContext context, ICollection<string> readValues, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(readValues);

        var images = context.OrderImages;
        var rows = await images.CountAsync(cancellationToken).ConfigureAwait(false);
        var withPublicId = await images.CountAsync(row => row.PublicId != null && row.PublicId.Trim() != string.Empty, cancellationToken).ConfigureAwait(false);
        var blankUrl = await images.CountAsync(row => row.ImageUrl == null || row.ImageUrl.Trim() == string.Empty, cancellationToken).ConfigureAwait(false);
        var ordersWithImages = await images.Select(row => row.OrderId).Distinct().CountAsync(cancellationToken).ConfigureAwait(false);

        var stored = await images
            .Select(row => new { row.ImageUrl, row.PublicId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var cloudinary = 0;
        var other = 0;
        foreach (var image in stored)
        {
            if (!string.IsNullOrWhiteSpace(image.ImageUrl))
            {
                if (IsCloudinaryDelivery(image.ImageUrl))
                {
                    cloudinary++;
                }
                else
                {
                    other++;
                }

                AddUrlValues(readValues, image.ImageUrl.Trim());
            }

            if (!string.IsNullOrWhiteSpace(image.PublicId))
            {
                var publicId = image.PublicId.Trim();
                readValues.Add(publicId);
                foreach (var part in publicId.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    readValues.Add(part);
                }
            }
        }

        return new ImageCounts(rows, withPublicId, cloudinary, other, blankUrl, ordersWithImages);
    }

    private static bool IsCloudinaryDelivery(string url) =>
        Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && string.Equals(uri.Host, CloudinaryHost, StringComparison.OrdinalIgnoreCase);

    private static void AddUrlValues(ICollection<string> readValues, string url)
    {
        readValues.Add(url);
        var cloudinary = IsCloudinaryDelivery(url);
        string[] segments;
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            if (!cloudinary)
            {
                readValues.Add(uri.Host);
            }

            segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        else
        {
            segments = url.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        for (var index = 0; index < segments.Length; index++)
        {
            var segment = Uri.UnescapeDataString(segments[index]);
            if (cloudinary && index == 1 && ResourceTypes.Contains(segment, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            readValues.Add(segment);
        }
    }
}
