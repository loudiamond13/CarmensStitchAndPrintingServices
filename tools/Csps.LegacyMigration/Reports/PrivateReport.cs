using System.Globalization;
using System.Text;
using Csps.LegacyMigration.Reconciliation;

namespace Csps.LegacyMigration.Reports;

/// <summary>
/// The private reconciliation report (16 D-10): one Markdown file with the sections Summary, Per entity, Per order, Transformed, Skipped,
/// Rejected, Money on hand and Sample orders. It holds names and amounts, so it is written only inside the repository's own <c>_local</c>
/// folder, which is never committed. Every list is sorted, so two runs over the same data give the same text apart from the timestamp line.
/// </summary>
internal static class PrivateReport
{
    /// <summary>Writes <c>reconciliation-{yyyyMMddTHHmmssZ}.md</c> in the folder, or refuses a folder that is not inside the repository's <c>_local</c>.</summary>
    /// <param name="folder">The private folder.</param>
    /// <param name="result">The reconciliation result.</param>
    /// <param name="rows">The transformed, skipped, image and user lists.</param>
    /// <param name="names">The display name of each CSPS account, by id.</param>
    /// <param name="now">The local time, with the PC's offset.</param>
    /// <param name="repositoryRoot">The repository root that holds <c>_local</c>, or null to find the folder with the solution file.</param>
    /// <returns>The file written, or the refusal.</returns>
    public static ReportWriteResult Save(string folder, ReconciliationResult result, RowComparisonResult rows, IReadOnlyDictionary<Guid, string> names, DateTimeOffset now, string? repositoryRoot = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        if (LocalFolder.IsItselfALink(repositoryRoot))
        {
            return ReportWriteResult.Refused(ReportRefusal.LocalFolderIsALink);
        }

        if (!LocalFolder.IsInside(folder, repositoryRoot))
        {
            return ReportWriteResult.Refused(ReportRefusal.FolderOutsideLocal);
        }

        var path = Path.Combine(folder, string.Create(CultureInfo.InvariantCulture, $"reconciliation-{now.UtcDateTime:yyyyMMdd'T'HHmmss'Z'}.md"));
        ReportFormat.Save(path, Render(result, rows, names, ReportFormat.Stamp(now)));
        return ReportWriteResult.Done(path);
    }

    /// <summary>Renders the report text.</summary>
    /// <param name="result">The reconciliation result.</param>
    /// <param name="rows">The row lists.</param>
    /// <param name="names">The display name of each CSPS account, by id.</param>
    /// <param name="stamp">The created and updated stamp.</param>
    /// <returns>The text.</returns>
    internal static string Render(ReconciliationResult result, RowComparisonResult rows, IReadOnlyDictionary<Guid, string> names, string stamp)
    {
        var text = new StringBuilder();
        Line(text, "# Legacy reconciliation report (private)");
        Line(text, $"*Created: {stamp} · Updated: {stamp}*");
        Line(text);
        Line(text, "This report is private. It holds names and amounts, so it stays in `_local/` and is never committed (16 D-09).");

        Summary(text, result, rows);
        PerEntity(text, result);
        PerOrder(text, result);
        Transformed(text, rows);
        Skipped(text, result, rows, names);
        Rejected(text, result);
        MoneyOnHand(text, result, names);
        SampleOrderTable(text, rows);
        return text.ToString();
    }

    private static void Summary(StringBuilder text, ReconciliationResult result, RowComparisonResult rows)
    {
        Heading(text, "Summary");
        Line(text, result.Passed ? "Result: pass" : "Result: fail");
        Line(text);
        Line(text, $"- Orders compared: {Count(result.Orders.Count)}. Matching: {Count(result.Orders.Count(static row => row.Matches))}. Differing: {Count(result.Orders.Count(static row => !row.Matches))}.");
        Line(text, $"- {result.PeopleAndTimesLine}");
        Line(text, $"- Differences with no explained class: {Count(result.Unexplained.Count)}. Each one blocks cutover.");
        Line(text, $"- Rows transformed: {Count(rows.Transformed.Count)}. Rows left out on purpose: {Count(result.Explained.Sum(static line => line.Count))}, each explained by a 15 ruling.");
        Line(text, $"- Legacy users whose only staff match is a deleted account: {Count(rows.DeletedAccountUsers)}.");
        Line(text, $"- Orders in the target that match no legacy order: {Count(result.ExtraTargetOrders.Count)}.");
        Line(text, $"- Records with no receiver, payer or creator: {Count(result.AttributionGaps.Count)}.");
        Line(text, $"- Orders with no stored legacy total (16 D-44, not blocking): {Count(result.MissingStoredTotals.Count)}{LegacyIds(result.MissingStoredTotals)}.");
        Line(text);
        Line(text, "The checks run in stages, so a row that was fixed after one run may show its next problem on the next run.");
    }

    private static void PerEntity(StringBuilder text, ReconciliationResult result)
    {
        Heading(text, "Per entity");
        Line(text, "| Entity | Legacy | CSPS | Explained | Ruling | Unexplained |");
        Line(text, "|---|---|---|---|---|---|");
        foreach (var entity in result.Entities)
        {
            var csps = entity.Measured ? Count(entity.Csps) : "not measured";
            Line(text, $"| {entity.Entity} | {Count(entity.Legacy)} | {csps} | {Count(entity.ExplainedCount)} | {entity.ExplainedClass?.Decision} | {Count(entity.Unexplained)} |");
        }

        Line(text);
        Line(text, "### Sums");
        Line(text);
        Line(text, "| Sum | Legacy | CSPS | Result |");
        Line(text, "|---|---|---|---|");
        foreach (var sum in result.Sums)
        {
            Line(text, $"| {sum.Name} | {ReportFormat.Money(sum.Legacy)} | {ReportFormat.Money(sum.Csps)} | {(sum.Matches ? "match" : "differ")} |");
        }

        Line(text);
        Line(text, "### Rounding to two decimals");
        Line(text);
        Line(text, "A row is listed alone under Transformed only when rounding changed its value (16 D-47).");
        Line(text);
        Line(text, "| Entity | Normalized | Changed |");
        Line(text, "|---|---|---|");
        foreach (var rounding in result.Rounding)
        {
            Line(text, $"| {rounding.Entity} | {Count(rounding.Normalized)} | {Count(rounding.Changed)} |");
        }
    }

    private static void PerOrder(StringBuilder text, ReconciliationResult result)
    {
        Heading(text, "Per order");
        Line(text, "Every legacy order, in legacy id order, with the stored legacy figure and the stored CSPS figure side by side (16 D-16).");
        Line(text);
        Line(text, "| Legacy id | Order number | Legacy total | CSPS total | Legacy paid | CSPS paid | Legacy balance | CSPS balance | Match |");
        Line(text, "|---|---|---|---|---|---|---|---|---|");
        var orders = result.Orders.OrderBy(static row => row.LegacyId).ToList();
        foreach (var row in orders)
        {
            var legacyTotal = row.LegacyTotal is { } total ? ReportFormat.Money(total) : "not stored";
            Line(
                text,
                $"| {Count(row.LegacyId)} | {ReportFormat.Cell(row.Number)} | {legacyTotal} | {Money(row.CspsTotal)} | {ReportFormat.Money(row.LegacyPaid)} | {Money(row.CspsPaid)} | {ReportFormat.Money(row.LegacyBalance)} | {Money(row.CspsBalance)} | {(row.Matches ? "match" : "DIFFERS")} |");
        }

        var differing = orders.Where(static row => !row.Matches).ToList();
        if (differing.Count == 0)
        {
            return;
        }

        Line(text);
        Line(text, "### Orders that differ");
        Line(text);
        foreach (var row in differing)
        {
            Line(text, $"- Legacy order {Count(row.LegacyId)} ({ReportFormat.Cell(row.Number)}): {string.Join(", ", row.Differences)}.");
        }
    }

    private static void Transformed(StringBuilder text, RowComparisonResult rows)
    {
        Heading(text, "Transformed");
        if (rows.Transformed.Count == 0)
        {
            Line(text, "No row was transformed.");
            return;
        }

        Line(text, $"{Count(rows.Transformed.Count)} rows were changed on the way in. Each is listed once for each reason.");
        Line(text);
        Line(text, "| Entity | Legacy id | Reason | What it means |");
        Line(text, "|---|---|---|---|");
        foreach (var row in rows.Transformed)
        {
            Line(text, $"| {row.Entity} | {Count(row.LegacyId)} | {row.ReasonKey} | {RowComparison.Meaning(row.ReasonKey)} |");
        }

        Line(text);
        Line(text, "### By reason");
        Line(text);
        Line(text, "| Reason | Rows |");
        Line(text, "|---|---|");
        foreach (var reason in rows.Transformed.GroupBy(static row => row.ReasonKey, StringComparer.Ordinal).OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            Line(text, $"| {reason.Key} | {Count(reason.Count())} |");
        }
    }

    private static void Skipped(StringBuilder text, ReconciliationResult result, RowComparisonResult rows, IReadOnlyDictionary<Guid, string> names)
    {
        Heading(text, "Skipped");
        Line(text, "Each class below is left out of the import on purpose. The ruling that explains it is named (16 D-12).");
        foreach (var line in result.Explained)
        {
            Line(text);
            Line(text, $"### {line.Class.Meaning} ({line.Class.Decision}): {Count(line.Count)}");
            Line(text);
            if (line.Class == ExplainedClasses.Images)
            {
                Images(text, rows);
            }
            else if (line.Class == ExplainedClasses.Users)
            {
                Users(text, rows, names);
            }
            else if (line.Class == ExplainedClasses.StatusCategory)
            {
                Line(text, "The count is all there is to list: the status itself still imports.");
            }
            else
            {
                SkippedRows(text, rows.Skipped.Where(row => row.Class == line.Class).ToList());
            }
        }
    }

    private static void Images(StringBuilder text, RowComparisonResult rows)
    {
        Line(text, "| Image id | Legacy order id | CSPS order number |");
        Line(text, "|---|---|---|");
        foreach (var image in rows.Images)
        {
            Line(text, $"| {Count(image.ImageLegacyId)} | {Count(image.LegacyOrderId)} | {ReportFormat.Cell(image.CspsNumber)} |");
        }
    }

    private static void Users(StringBuilder text, RowComparisonResult rows, IReadOnlyDictionary<Guid, string> names)
    {
        Line(text, "No account was created for any legacy user (15 D-09). Each user is only used to find the person a legacy name stands for.");
        Line(text);
        Line(text, "| Legacy staff | Who | Matched to | How |");
        Line(text, "|---|---|---|---|");
        foreach (var user in rows.Users)
        {
            var who = $"{ReportFormat.Cell(user.LegacyName)} ({ReportFormat.Cell(user.LegacyUserName)})";
            var matched = user.StaffId is { } id ? $"{ReportFormat.Cell(names.GetValueOrDefault(id, "an account that was not found"))} (staff account)" : "the Legacy holder";
            Line(text, $"| {user.Pseudonym} | {who} | {matched} | {How(user)} |");
        }
    }

    private static string How(UserRow user)
    {
        if (user.StaffId is not null)
        {
            return user.MatchedBy switch
            {
                StaffMatchedBy.Email => "by email",
                StaffMatchedBy.UserName => "by user name",
                StaffMatchedBy.DisplayName => "by display name",
                _ => "matched",
            };
        }

        if (user.Ambiguous)
        {
            return "more than one account fits, so the owner must choose";
        }

        return user.DeletedAccountOnly ? "the only account that fits is deleted" : "no staff account matched";
    }

    private static void SkippedRows(StringBuilder text, List<SkippedRow> skipped)
    {
        if (skipped.Count == 0)
        {
            Line(text, "No row is left out in this class.");
            return;
        }

        Line(text, "| Entity | Legacy id | Legacy order id | CSPS order number | Amount | Date |");
        Line(text, "|---|---|---|---|---|---|");
        foreach (var row in skipped)
        {
            var order = row.LegacyOrderId is { } id ? Count(id) : string.Empty;
            var amount = row.Amount is { } value ? ReportFormat.Money(value) : string.Empty;
            var date = row.Date is { } day ? ReportFormat.Date(day) : string.Empty;
            Line(text, $"| {row.Entity} | {Count(row.LegacyId)} | {order} | {ReportFormat.Cell(row.CspsNumber)} | {amount} | {date} |");
        }
    }

    private static void Rejected(StringBuilder text, ReconciliationResult result)
    {
        Heading(text, "Rejected");
        if (result.Unexplained.Count == 0)
        {
            Line(text, "Nothing was rejected or left unexplained.");
            return;
        }

        Line(text, "Each difference below has no explained class, so it blocks cutover.");
        Line(text);
        Line(text, "| Area | Subject | Reason |");
        Line(text, "|---|---|---|");
        foreach (var line in result.Unexplained.OrderBy(static line => line.Area, StringComparer.Ordinal).ThenBy(static line => line.Subject, StringComparer.Ordinal).ThenBy(static line => line.Reason, StringComparer.Ordinal))
        {
            Line(text, $"| {ReportFormat.Cell(line.Area)} | {ReportFormat.Cell(line.Subject)} | {ReportFormat.Cell(line.Reason)} |");
        }
    }

    private static void MoneyOnHand(StringBuilder text, ReconciliationResult result, IReadOnlyDictionary<Guid, string> names)
    {
        Heading(text, "Money on hand");
        Line(text, result.MoneyOnHandLine);
        Line(text);
        if (result.PersonMoney.Count == 0)
        {
            Line(text, "No matched staff member was found, so nobody is listed. Records credited to the Legacy holder are not listed.");
            return;
        }

        Line(text, "Imported records only. The change is what the person received, less what they paid, plus the transfers to them, less the transfers from them. Deleted records do not count (17 D-36).");
        Line(text);
        Line(text, "| Person | Received | Paid | Transfers in | Transfers out | Change | Same as the old data |");
        Line(text, "|---|---|---|---|---|---|---|");
        foreach (var person in result.PersonMoney.OrderBy(person => names.GetValueOrDefault(person.UserId, string.Empty), StringComparer.Ordinal).ThenBy(static person => person.UserId))
        {
            var name = ReportFormat.Cell(names.GetValueOrDefault(person.UserId, "an account that was not found"));
            var same = person.Differences is { Count: > 0 } figures ? $"no: {string.Join(", ", figures)}" : "yes";
            Line(text, $"| {name} | {ReportFormat.Money(person.Received)} | {ReportFormat.Money(person.Paid)} | {ReportFormat.Money(person.TransfersIn)} | {ReportFormat.Money(person.TransfersOut)} | {ReportFormat.Money(person.Change)} | {same} |");
        }
    }

    // 17 D-06: the owner compares these in the staff pages and ticks each one. The committed summary never reads the list.
    private static void SampleOrderTable(StringBuilder text, RowComparisonResult rows)
    {
        Heading(text, "Sample orders");
        if (rows.SampleOrders.Count == 0)
        {
            Line(text, "No orders to check.");
            return;
        }

        Line(text, "Open each order in the staff pages after the import and compare the figures. Look only, change nothing (17 D-06).");
        Line(text);
        Line(text, "| Order number | Why | Total | Paid | Balance | OK |");
        Line(text, "|---|---|---|---|---|---|");
        foreach (var order in rows.SampleOrders)
        {
            Line(text, $"| {ReportFormat.Cell(order.Number)} | {order.Reason} | {ReportFormat.Money(order.Total)} | {ReportFormat.Money(order.Paid)} | {ReportFormat.Money(order.Balance)} |  |");
        }
    }

    private static string LegacyIds(IReadOnlyList<int> ids) =>
        ids.Count == 0 ? string.Empty : ", legacy ids " + string.Join(", ", ids.Order().Select(static id => id.ToString(CultureInfo.InvariantCulture)));

    private static string Money(decimal? value) => value is { } amount ? ReportFormat.Money(amount) : "missing";

    private static string Count(int value) => ReportFormat.Count(value);

    private static void Heading(StringBuilder text, string name)
    {
        Line(text);
        Line(text, $"## {name}");
        Line(text);
    }

    private static void Line(StringBuilder text, string line = "") => text.Append(line).Append('\n');
}
