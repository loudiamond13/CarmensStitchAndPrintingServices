using System.Globalization;
using System.Text;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>Turns the schema facts into counts-only markdown. It prints names and counts and nothing the tables hold.</summary>
internal static class SchemaFactsRenderer
{
    public static string Render(SchemaFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var stamp = now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        var text = new StringBuilder()
            .Append("# Legacy schema facts (counts only)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {stamp} · Updated: {stamp}*\n")
            .Append('\n')
            .Append("## Database\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Database: {Cell(facts.DatabaseName)}\n")
            .Append(CultureInfo.InvariantCulture, $"Tables: {facts.Tables.Count}\n")
            .Append(CultureInfo.InvariantCulture, $"Total rows: {facts.TotalRows}\n")
            .Append("Write evidence: unchanged\n")
            .Append('\n')
            .Append("## Tables and row counts\n")
            .Append('\n')
            .Append("| Table | Rows |\n")
            .Append("|---|---|\n");
        foreach (var table in facts.Tables)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {Cell(table.Name)} | {table.Rows} |\n");
        }

        return text.ToString();
    }

    private static string Cell(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
}
