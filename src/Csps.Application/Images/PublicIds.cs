using System.Security.Cryptography;
using System.Text;

namespace Csps.Application.Images;

/// <summary>
/// Makes the ids photos are stored under and tells whether an id is in this environment's own folders (IMG-03, D-01).
/// With public delivery the address is the only key to a customer's photo, so an id is 128 random bits from the system
/// generator, never built from the file name, a counter or a Guid.
/// </summary>
public static class PublicIds
{
    private const int RandomBytes = 16;
    private const string OrdersSegment = "orders";
    private const string ContentSegment = "content";
    private const string QuotesSegment = "quotes";
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz234567";

    /// <summary>Gets the prefix of every order photo id: the root, <c>orders</c> and a trailing slash.</summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <returns>The prefix, such as <c>csps/orders/</c>.</returns>
    public static string OrdersPrefix(string root) => Prefix(root, OrdersSegment);

    /// <summary>Gets the prefix of every content photo id: the root, <c>content</c> and a trailing slash.</summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <returns>The prefix, such as <c>csps/content/</c>.</returns>
    public static string ContentPrefix(string root) => Prefix(root, ContentSegment);

    /// <summary>Gets the prefix of every quote photo id: the root, <c>quotes</c> and a trailing slash.</summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <returns>The prefix, such as <c>csps/quotes/</c>.</returns>
    public static string QuotesPrefix(string root) => Prefix(root, QuotesSegment);

    /// <summary>Gets the three folders this environment owns, in the order orders, content, quotes. The sweep lists them and the removal job accepts them.</summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <returns>The three prefixes, each with a trailing slash.</returns>
    public static IReadOnlyList<string> OwnFolders(string root) => [OrdersPrefix(root), ContentPrefix(root), QuotesPrefix(root)];

    /// <summary>
    /// Tells whether a public id sits inside one of this environment's own folders (Phase 9 D-07). The match is ordinal and the prefix
    /// ends with a slash. Every part after the folder must start with an ASCII letter or digit and hold only ASCII letters, digits,
    /// <c>.</c>, <c>_</c> and <c>-</c>, so a bare folder and an empty, <c>.</c>, <c>..</c>, escaped or spaced part are refused.
    /// </summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <param name="publicId">The public id to check.</param>
    /// <returns><see langword="true"/> when the id starts with one of the own folders and names a file inside it.</returns>
    public static bool IsInOwnFolder(string root, string publicId)
    {
        ArgumentNullException.ThrowIfNull(publicId);
        return OwnFolders(root).Any(folder =>
            publicId.Length > folder.Length
            && publicId.StartsWith(folder, StringComparison.Ordinal)
            && publicId[folder.Length..].Split('/').All(IsAllowedPart));
    }

    /// <summary>Gets the storage folder of an order's photos.</summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <param name="orderId">The order id.</param>
    /// <returns>The folder, without a trailing slash.</returns>
    public static string Folder(string root, Guid orderId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        return $"{root}/{OrdersSegment}/{orderId:D}";
    }

    /// <summary>Makes a new random public id inside the order's folder.</summary>
    /// <param name="root">The environment's root folder.</param>
    /// <param name="orderId">The order id.</param>
    /// <returns>The folder, a slash and 26 lowercase base32 characters.</returns>
    public static string New(string root, Guid orderId) => $"{Folder(root, orderId)}/{Base32(RandomNumberGenerator.GetBytes(RandomBytes))}";

    /// <summary>Gets the storage folder of a quote request's photos. It sits beside <c>orders</c> and <c>content</c>, so the stray sweep tells the three apart.</summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <param name="requestId">The quote request id.</param>
    /// <returns>The folder, without a trailing slash.</returns>
    public static string QuoteFolder(string root, Guid requestId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        return $"{root}/{QuotesSegment}/{requestId:D}";
    }

    /// <summary>Makes a new random public id inside the quote request's folder.</summary>
    /// <param name="root">The environment's root folder.</param>
    /// <param name="requestId">The quote request id.</param>
    /// <returns>The folder, a slash and 26 lowercase base32 characters.</returns>
    public static string NewQuote(string root, Guid requestId) => $"{QuoteFolder(root, requestId)}/{Base32(RandomNumberGenerator.GetBytes(RandomBytes))}";

    /// <summary>
    /// Gets the storage folder of the content photos of one owner, such as a product line. Content photos live under <c>{root}/content/</c>,
    /// never under the orders folder, so the stray sweep tells them apart (IMG-03, RESEARCH P-9).
    /// </summary>
    /// <param name="root">The environment's root folder, such as <c>csps</c>.</param>
    /// <param name="area">The kind of content, lowercase letters only, such as <c>lines</c>.</param>
    /// <param name="ownerId">The id of the thing the photos belong to.</param>
    /// <returns>The folder, without a trailing slash.</returns>
    public static string ContentFolder(string root, string area, Guid ownerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        ArgumentException.ThrowIfNullOrWhiteSpace(area);
        if (!area.All(char.IsAsciiLetterLower))
        {
            throw new ArgumentException("The area must be lowercase letters.", nameof(area));
        }

        return $"{root}/{ContentSegment}/{area}/{ownerId:D}";
    }

    /// <summary>Makes a new random public id inside the owner's content folder.</summary>
    /// <param name="root">The environment's root folder.</param>
    /// <param name="area">The kind of content, such as <c>lines</c>.</param>
    /// <param name="ownerId">The id of the thing the photo belongs to.</param>
    /// <returns>The folder, a slash and 26 lowercase base32 characters.</returns>
    public static string NewContent(string root, string area, Guid ownerId) =>
        $"{ContentFolder(root, area, ownerId)}/{Base32(RandomNumberGenerator.GetBytes(RandomBytes))}";

    private static string Prefix(string root, string segment)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        return $"{root}/{segment}/";
    }

    private static bool IsAllowedPart(string part) =>
        part.Length > 0
        && char.IsAsciiLetterOrDigit(part[0])
        && part.All(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-');

    // RFC 4648 base32 in lowercase without padding: 16 bytes make 26 characters.
    private static string Base32(ReadOnlySpan<byte> bytes)
    {
        var text = new StringBuilder((bytes.Length * 8 / 5) + 1);
        var buffer = 0;
        var bits = 0;
        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                text.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }

            buffer &= (1 << bits) - 1;
        }

        if (bits > 0)
        {
            text.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return text.ToString();
    }
}
