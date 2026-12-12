using System.Globalization;
using System.Text;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>Turns the schema facts into counts-only markdown. It prints names and counts and nothing the tables hold.</summary>
internal static class SchemaFactsRenderer
{
    /// <summary>The fixed words the facts print as headings and kinds. A value equal to one of them reveals nothing, so the privacy check lets them stand.</summary>
    public static readonly IReadOnlyList<string> Vocabulary =
    [
        "Table", "Column", "Kind", "Rows", "Nulls", "Blanks", "Longest", "Edge", "spaces", "decimals", "Negative", "Zero", "Time", "part", "Manila", "day", "shift", "Years", "True",
        "text", "decimal", "int", "datetime", "bool", "secret", "person", "column", "none", "User", "name", "Display", "Blank", "Other", "Users", "role", "Email", "Lockout", "set", "enabled", "Completed",
        "Database", "Tables", "Total", "rows", "Write", "evidence", "unchanged", "Compatibility", "level", "Read-only",
        "CSPS", "Legacy", "Restore", "Read", "only", "yes",
    ];

    public static string Render(SchemaFacts facts, DateTimeOffset now, InventoryResult? coverage = null, ConstraintFacts? constraints = null, IReadOnlyList<ColumnShape>? shapes = null, PeopleMentionsResult? people = null, AnomalyCounts? anomalies = null, ImageCounts? images = null)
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
            .Append(CultureInfo.InvariantCulture, $"Compatibility level: {facts.CompatibilityLevel}\n")
            .Append(facts.IsReadOnly ? "Read-only: yes\n" : "Read-only: no\n")
            .Append('\n');
        if (coverage is not null)
        {
            AppendCoverage(text, coverage);
        }

        text.Append("## Tables and row counts\n")
            .Append('\n')
            .Append("| Table | Rows |\n")
            .Append("|---|---|\n");
        foreach (var table in facts.Tables)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {Cell(table.Name)} | {table.Rows} |\n");
        }

        if (constraints is not null)
        {
            AppendKeys(text, facts, constraints);
        }

        text.Append('\n').Append("## Columns\n");
        foreach (var table in facts.Tables)
        {
            text.Append('\n')
                .Append(CultureInfo.InvariantCulture, $"### {Cell(table.Name)}\n")
                .Append('\n')
                .Append("| # | Column | Type | Null | Length | Precision | Scale |\n")
                .Append("|---|---|---|---|---|---|---|\n");
            foreach (var column in table.Columns)
            {
                text.Append(CultureInfo.InvariantCulture, $"| {column.Position} | {Cell(column.Name)} | {Cell(column.DataType)} | {(column.IsNullable ? "yes" : "no")} | {Length(column.Length)} | {Number(column.Precision)} | {Number(column.Scale)} |\n");
            }
        }

        if (shapes is not null)
        {
            AppendValueShapes(text, facts, shapes);
        }

        if (people is not null)
        {
            AppendPeople(text, people);
        }

        if (anomalies is not null)
        {
            AppendAnomalies(text, anomalies);
        }

        if (images is not null)
        {
            AppendImages(text, images);
        }

        return text.ToString();
    }

    private static void AppendAnomalies(StringBuilder text, AnomalyCounts anomalies)
    {
        text.Append('\n')
            .Append("## Anomalies\n")
            .Append('\n');
        foreach (var orphan in anomalies.OrphanRows)
        {
            text.Append(CultureInfo.InvariantCulture, $"Orphan rows ({Cell(orphan.Table)}): {orphan.Rows}\n");
        }

        var typeItems = string.Join(", ", anomalies.OrderTypeUse.Select(static use => string.Create(CultureInfo.InvariantCulture, $"{TypeId(use)} {use.Items}")));
        var typeOrders = string.Join(", ", anomalies.OrderTypeUse.Select(static use => string.Create(CultureInfo.InvariantCulture, $"{TypeId(use)} {use.Orders}")));
        text.Append(CultureInfo.InvariantCulture, $"Orders sharing an order date: {anomalies.TieGroups} groups, {anomalies.TiedOrders} orders\n")
            .Append(CultureInfo.InvariantCulture, $"Orders with a child dated after the order: {anomalies.OrdersWithChildAfter}\n")
            .Append(CultureInfo.InvariantCulture, $"Child rows dated before their order: {anomalies.ChildRowsBefore}\n")
            .Append(CultureInfo.InvariantCulture, $"Discounts with no date: {anomalies.DiscountsWithNoDate}\n");
        foreach (var deleted in anomalies.DeletedRows)
        {
            text.Append(CultureInfo.InvariantCulture, $"Deleted rows ({Cell(deleted.Table)}): {deleted.Rows}\n");
        }

        text.Append(CultureInfo.InvariantCulture, $"Items marked done: {anomalies.ItemsDone}\n")
            .Append(CultureInfo.InvariantCulture, $"Completed orders with a stored balance above zero: {anomalies.CompletedWithBalance}\n")
            .Append(CultureInfo.InvariantCulture, $"Items per order type row: {OrNone([typeItems])}\n")
            .Append(CultureInfo.InvariantCulture, $"Orders per order type row: {OrNone([typeOrders])}\n")
            .Append(CultureInfo.InvariantCulture, $"Payments with no method: {anomalies.PaymentsWithNoMethod}\n")
            .Append(CultureInfo.InvariantCulture, $"Company expenses: {anomalies.CompanyExpenses}\n")
            .Append(CultureInfo.InvariantCulture, $"Order expenses: {anomalies.OrderExpenses}\n")
            .Append(CultureInfo.InvariantCulture, $"Order expenses with no order: {anomalies.OrderExpensesWithNoOrder}\n")
            .Append(CultureInfo.InvariantCulture, $"Transfers: {anomalies.Transfers}\n")
            .Append(CultureInfo.InvariantCulture, $"Transfers with a blank side: {anomalies.TransfersWithBlankSide}\n")
            .Append(CultureInfo.InvariantCulture, $"Transfers with the same person on both sides: {anomalies.TransfersWithSamePerson}\n");
    }

    private static void AppendImages(StringBuilder text, ImageCounts images)
    {
        text.Append('\n')
            .Append("## Image storage\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Image rows: {images.Rows}\n")
            .Append(CultureInfo.InvariantCulture, $"With a public id: {images.WithPublicId}\n")
            .Append(CultureInfo.InvariantCulture, $"Cloudinary delivery URL: {images.CloudinaryDelivery} of {images.Rows}\n")
            .Append(CultureInfo.InvariantCulture, $"Other URL: {images.OtherUrl}\n")
            .Append(CultureInfo.InvariantCulture, $"Blank URL: {images.BlankUrl}\n")
            .Append(CultureInfo.InvariantCulture, $"Orders with images: {images.OrdersWithImages}\n");
    }

    private static string TypeId(OrderTypeUse use) => use.OrderTypeId?.ToString(CultureInfo.InvariantCulture) ?? "none";

    private static void AppendPeople(StringBuilder text, PeopleMentionsResult people)
    {
        text.Append('\n')
            .Append("## People in records\n")
            .Append('\n')
            .Append("Blank counts rows with a missing or empty value.\n")
            .Append('\n')
            .Append("| Table | Column | User name | Display name | Blank | Other |\n")
            .Append("|---|---|---|---|---|---|\n");
        foreach (var count in people.Columns)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {Cell(count.Table)} | {Cell(count.Column)} | {count.UserName} | {count.DisplayName} | {count.Blank} | {count.Other} |\n");
        }

        var accounts = people.Accounts;
        var perRole = string.Join(", ", accounts.PerRole.Select(static role => string.Create(CultureInfo.InvariantCulture, $"{Cell(role.Role)}: {role.Users}")));
        text.Append('\n')
            .Append("## User accounts\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Users: {accounts.Users}\n")
            .Append(CultureInfo.InvariantCulture, $"Users per role: {(perRole.Length == 0 ? "none" : perRole)}\n")
            .Append(CultureInfo.InvariantCulture, $"Users with no role: {accounts.NoRole}\n")
            .Append(CultureInfo.InvariantCulture, $"Users with more than one role: {accounts.MoreThanOneRole}\n")
            .Append(CultureInfo.InvariantCulture, $"Email confirmed: {accounts.EmailConfirmed}\n")
            .Append(CultureInfo.InvariantCulture, $"Lockout set: {accounts.LockoutSet}\n")
            .Append(CultureInfo.InvariantCulture, $"Lockout enabled: {accounts.LockoutEnabled}\n")
            .Append(CultureInfo.InvariantCulture, $"Two-factor on: {accounts.TwoFactor}\n")
            .Append(CultureInfo.InvariantCulture, $"Password hash present: {accounts.PasswordPresent}\n");
    }

    private static void AppendValueShapes(StringBuilder text, SchemaFacts facts, IReadOnlyList<ColumnShape> shapes)
    {
        text.Append('\n').Append("## Value shapes\n");
        foreach (var table in shapes.GroupBy(static shape => shape.Table).OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            text.Append('\n')
                .Append(CultureInfo.InvariantCulture, $"### {Cell(table.Key)}\n")
                .Append('\n')
                .Append("| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |\n")
                .Append("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|\n");
            var positions = facts.Tables.Where(item => string.Equals(item.Name, table.Key, StringComparison.Ordinal)).SelectMany(static item => item.Columns).ToDictionary(static column => column.Name, static column => column.Position, StringComparer.Ordinal);
            foreach (var shape in table.OrderBy(shape => positions.GetValueOrDefault(shape.Column, int.MaxValue)))
            {
                var kind = shape.Note is null ? shape.Kind : $"{shape.Kind} ({shape.Note})";
                var years = shape.EarliestYear is { } first && shape.LatestYear is { } last ? string.Create(CultureInfo.InvariantCulture, $"{first}-{last}") : string.Empty;
                string[] cells =
                [
                    Cell(shape.Column),
                    Cell(kind),
                    Number(shape.Rows),
                    Number(shape.Nulls),
                    Number(shape.Blanks),
                    Number(shape.LongestText),
                    Number(shape.EdgeSpaces),
                    Number(shape.MoreThanTwoDecimals),
                    Number(shape.Negatives),
                    Number(shape.Zeros),
                    Number(shape.WithTimePart),
                    Number(shape.ManilaDayShift),
                    years,
                    Number(shape.TrueCount),
                ];
                text.Append("| ").Append(string.Join(" | ", cells)).Append(" |\n");
            }
        }
    }

    private static void AppendKeys(StringBuilder text, SchemaFacts facts, ConstraintFacts constraints)
    {
        text.Append('\n')
            .Append("## Keys and links\n")
            .Append('\n')
            .Append("| Table | Primary key | Foreign keys | Unique indexes |\n")
            .Append("|---|---|---|---|\n");
        foreach (var table in facts.Tables)
        {
            var primary = constraints.PrimaryKeys.Where(key => string.Equals(key.Table, table.Name, StringComparison.Ordinal)).SelectMany(static key => key.Columns);
            var links = constraints.ForeignKeys
                .Where(key => string.Equals(key.ChildTable, table.Name, StringComparison.Ordinal))
                .Select(static key => $"{key.ChildColumn} -> {key.ParentTable}.{key.ParentColumn} ({key.DeleteRule})");
            var indexes = constraints.UniqueIndexes
                .Where(index => string.Equals(index.Table, table.Name, StringComparison.Ordinal))
                .Select(static index => $"{index.Name} ({string.Join(", ", index.Columns)})");
            text.Append(CultureInfo.InvariantCulture, $"| {Cell(table.Name)} | {Cell(OrNone(primary))} | {Cell(OrNone(links, "; "))} | {Cell(OrNone(indexes, "; "))} |\n");
        }

        AppendUnlinkedAndObjects(text, constraints);
    }

    private static void AppendUnlinkedAndObjects(StringBuilder text, ConstraintFacts constraints)
    {
        var unlinked = constraints.UnlinkedIdColumns.Select(static column => $"{column.Table}.{column.Column}");
        text.Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Id columns with no link: {Cell(OrNone(unlinked))}\n")
            .Append('\n')
            .Append("## Other objects\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Procedures: {CountOf(constraints, "Procedure")}\n")
            .Append(CultureInfo.InvariantCulture, $"Views: {CountOf(constraints, "View")}\n")
            .Append(CultureInfo.InvariantCulture, $"Functions: {CountOf(constraints, "Function")}\n")
            .Append(CultureInfo.InvariantCulture, $"Triggers: {CountOf(constraints, "Trigger")}\n");
        if (constraints.Objects.Count > 0)
        {
            text.Append('\n');
            foreach (var item in constraints.Objects)
            {
                text.Append(CultureInfo.InvariantCulture, $"- {item.Kind}: {Cell(item.Name)}\n");
            }
        }
    }

    private static int CountOf(ConstraintFacts constraints, string kind) =>
        constraints.Objects.Count(item => string.Equals(item.Kind, kind, StringComparison.Ordinal));

    private static string OrNone(IEnumerable<string> items, string separator = ", ")
    {
        var joined = string.Join(separator, items);
        return joined.Length == 0 ? "none" : joined;
    }

    private static void AppendCoverage(StringBuilder text, InventoryResult coverage)
    {
        text.Append("## Model coverage\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Unknown tables: {coverage.UnknownTables.Count}\n")
            .Append(CultureInfo.InvariantCulture, $"Unknown columns: {coverage.UnknownColumns.Count}\n")
            .Append(CultureInfo.InvariantCulture, $"Missing columns: {coverage.MissingColumns.Count}\n")
            .Append('\n');
        AppendNames(text, "Unknown tables", coverage.UnknownTables);
        AppendNames(text, "Unknown columns", coverage.UnknownColumns);
        AppendNames(text, "Missing columns", coverage.MissingColumns);
    }

    private static void AppendNames(StringBuilder text, string heading, IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return;
        }

        text.Append(CultureInfo.InvariantCulture, $"### {heading}\n").Append('\n');
        foreach (var name in names)
        {
            text.Append(CultureInfo.InvariantCulture, $"- {Cell(name)}\n");
        }

        text.Append('\n');
    }

    private static string Length(int? length) => length is -1 ? "max" : Number(length);

    private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Cell(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
}
