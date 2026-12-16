using System.Globalization;
using System.Text;

namespace Csps.LegacyMigration.Reports;

/// <summary>Small formatting rules both reports share.</summary>
internal static class ReportFormat
{
    private const string Peso = "\u20b1";

    /// <summary>Formats a time as ISO 8601 with its offset.</summary>
    /// <param name="now">The time.</param>
    /// <returns>The stamp.</returns>
    public static string Stamp(DateTimeOffset now) => now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    /// <summary>Formats a count.</summary>
    /// <param name="value">The count.</param>
    /// <returns>The digits.</returns>
    public static string Count(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Formats an amount in the en-PH form: <c>₱12,450.00</c>, with a hyphen minus for a negative amount.</summary>
    /// <param name="value">The amount.</param>
    /// <returns>The text.</returns>
    public static string Money(decimal value) =>
        (value < 0 ? "-" : string.Empty) + Peso + Math.Abs(value).ToString("N2", CultureInfo.InvariantCulture);

    /// <summary>Formats a date as <c>Oct 6, 2026</c>.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The text.</returns>
    public static string Date(DateOnly date) => date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    /// <summary>Makes a value safe for one Markdown table cell: no line breaks and no bar.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The cell text.</returns>
    public static string Cell(string? value) =>
        (value ?? string.Empty).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Replace("|", "\\|", StringComparison.Ordinal).Trim();

    /// <summary>Writes a file as UTF-8 with no byte order mark, making its folder first.</summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text.</param>
    public static void Save(string path, string text)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(path, text, new UTF8Encoding(false));
    }
}
