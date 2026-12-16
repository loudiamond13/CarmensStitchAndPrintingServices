using System.Text.RegularExpressions;

namespace Csps.LegacyMigration;

/// <summary>
/// Decides which field paths and error codes may be printed (IN6-07). The application names fields by fixed paths, but nothing else pins
/// that, so a path or code is printed only when it is short and made of plain characters; anything else reads "(field hidden)".
/// </summary>
internal static partial class FieldPaths
{
    /// <summary>The text shown in place of a path that does not pass.</summary>
    public const string Hidden = "(field hidden)";

    /// <summary>Gets a value indicating whether the text may be printed as a path or code.</summary>
    /// <param name="text">The path or code.</param>
    /// <returns>True when it is 1 to 60 letters, digits, dots, hyphens, underscores or square brackets.</returns>
    public static bool IsPrintable(string? text) => text is not null && Allowed().IsMatch(text);

    /// <summary>Gets the printable form of a path or code.</summary>
    /// <param name="text">The path or code.</param>
    /// <returns>The text itself, or <see cref="Hidden"/>.</returns>
    public static string Printable(string? text) => IsPrintable(text) ? text! : Hidden;

    /// <summary>Joins paths for a line, each one made printable, in the order given and without repeats.</summary>
    /// <param name="paths">The field paths.</param>
    /// <returns>The joined text, empty when there are no paths.</returns>
    public static string Join(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        return string.Join(", ", paths.Select(Printable).Distinct(StringComparer.Ordinal));
    }

    [GeneratedRegex(@"^[A-Za-z0-9_.\[\]-]{1,60}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex Allowed();
}
