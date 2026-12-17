using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>The text findings: rows the approved clean-ups changed, and differences nothing explains.</summary>
/// <param name="Transformed">Rows whose stored text is the legacy text after an approved clean-up.</param>
/// <param name="Unexplained">Every text difference no approved clean-up accounts for.</param>
internal sealed record TextResult(IReadOnlyList<TransformedRow> Transformed, IReadOnlyList<UnexplainedLine> Unexplained);

/// <summary>
/// Compares all imported text with the legacy text (16 D-65): order names and notes, and item, discount, order expense and company expense
/// descriptions. Only two clean-ups are explained: trimmed edge spaces, and the note lines of removed payments and discount givers (15 D-34).
/// Any other difference is unexplained. The expected note is built here from the raw legacy rows and the approved wording.
/// </summary>
internal static partial class TextComparison
{
    private const string RemovedPaymentWords = "Legacy payment removed: ";
    private const string NamePattern = @"[^\r\n]+";
    private const string Peso = "₱";

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Compares the text of every legacy order that is in the target, and of every company expense.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>The transformed rows and the unexplained lines. A reason names the field, never a value.</returns>
    public static TextResult Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var transformed = new List<TransformedRow>();
        var unexplained = new List<UnexplainedLine>();
        var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);
        var items = legacy.Items.ToLookup(static row => row.OrderId);
        var payments = legacy.Payments.ToLookup(static row => row.OrderId);
        var discounts = legacy.Discounts.ToLookup(static row => row.OrderId);
        var expenses = legacy.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).ToLookup(static row => row.OrderId.GetValueOrDefault());

        foreach (var order in legacy.Orders.OrderBy(static order => order.OrderId))
        {
            var number = BusinessDates.ExpectedNumber(order);
            if (number is null || !byNumber.TryGetValue(number, out var target))
            {
                continue;
            }

            var found = new Findings(transformed, unexplained, number);
            Name(found, order, target);
            var removed = payments[order.OrderId].Where(static payment => payment.IsDeleted == true).OrderBy(static payment => payment.PaymentId).ToList();
            var given = discounts[order.OrderId].OrderBy(static discount => discount.OrderDiscountId).ToList();
            Notes(found, order, target, removed, given);
            RemovedPaymentLines(found, order, target, removed);
            Children(found, ReconcileEntity.OrderItems, "item text differs", items[order.OrderId].Select(static row => (row.OrderItemId, (string?)row.Description)), target.Items.Select(static row => row.Description));
            Children(found, ReconcileEntity.Discounts, "discount text differs", given.Select(static row => (row.OrderDiscountId, (string?)row.Description)), target.Discounts.Select(static row => row.Reason));
            Children(found, ReconcileEntity.OrderExpenses, "order expense text differs", expenses[order.OrderId].Select(static row => (row.ExpenseId, (string?)row.Description)), target.Expenses.Select(static row => row.Description));
        }

        CompanyExpenses(transformed, unexplained, legacy, csps);
        return new TextResult(transformed, unexplained);
    }

    /// <summary>Tells whether a pattern matches a text. A match that cannot finish in time is not a match.</summary>
    /// <param name="pattern">The pattern, with its time limit.</param>
    /// <param name="text">The text.</param>
    /// <returns>True only when the pattern matched.</returns>
    internal static bool Matches(Regex pattern, string text)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(text);

        try
        {
            return pattern.IsMatch(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    private static void Name(Findings found, FullOrdersRow order, CspsOrder target)
    {
        var name = order.OrderName?.Trim() ?? string.Empty;
        if (target.CustomerName != name)
        {
            found.Changed(ReconcileEntity.Orders, order.OrderId, "customer name differs");
        }
        else if (HasEdgeSpace(order.OrderName))
        {
            found.Trimmed(ReconcileEntity.Orders, order.OrderId);
        }
    }

    // The stored notes are the trimmed legacy note, then one line per removed payment, then one per discount; only the names may vary.
    private static void Notes(Findings found, FullOrdersRow order, CspsOrder target, List<FullPaymentsRow> removed, List<FullDiscountsRow> given)
    {
        var note = string.IsNullOrWhiteSpace(order.Note) ? null : order.Note.Trim();
        var added = removed.Count + given.Count;
        bool matches;
        if (note is null && added == 0)
        {
            matches = string.IsNullOrEmpty(target.Notes);
        }
        else
        {
            var parts = new List<string>();
            if (note is not null)
            {
                parts.Add(Regex.Escape(note));
            }

            parts.AddRange(removed.Select(static payment => Regex.Escape(RemovedPaymentWords + PaymentKey(payment) + ", received by ") + NamePattern + Regex.Escape(", removed by ") + NamePattern + Regex.Escape(".")));
            parts.AddRange(given.Select(static discount => Regex.Escape($"Legacy discount \"{discount.Description?.Trim()}\" given by ") + NamePattern + Regex.Escape(".")));
            var pattern = new Regex(@"\A" + string.Join(@"\n", parts) + @"\z", RegexOptions.CultureInvariant, MatchTimeout);
            matches = Matches(pattern, target.Notes ?? string.Empty);
        }

        if (!matches)
        {
            found.Changed(ReconcileEntity.Orders, order.OrderId, "order notes differ");
            return;
        }

        if (added > 0)
        {
            found.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, RowComparison.NotesLinesAdded));
        }

        if (note is not null && HasEdgeSpace(order.Note))
        {
            found.Trimmed(ReconcileEntity.Orders, order.OrderId);
        }
    }

    // Each removed legacy payment is one stored line, matched by Manila date and amount; a missing, extra or altered line differs.
    private static void RemovedPaymentLines(Findings found, FullOrdersRow order, CspsOrder target, List<FullPaymentsRow> removed)
    {
        var expected = removed.Select(PaymentKey).Order(StringComparer.Ordinal).ToList();
        var stored = target.Notes ?? string.Empty;
        var note = string.IsNullOrWhiteSpace(order.Note) ? null : order.Note.Trim();
        if (note is not null && stored.StartsWith(note + "\n", StringComparison.Ordinal))
        {
            stored = stored[(note.Length + 1)..];
        }

        var actual = stored.Split('\n')
            .Where(static line => line.StartsWith(RemovedPaymentWords, StringComparison.Ordinal))
            .Select(static line => StoredKey(line) ?? "?" + line)
            .Order(StringComparer.Ordinal)
            .ToList();

        if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
        {
            found.Unexplain("removed payment note lines differ");
        }
    }

    private static string? StoredKey(string line)
    {
        try
        {
            var match = RemovedLine().Match(line);
            return match.Success ? match.Groups["key"].Value : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    private static string PaymentKey(FullPaymentsRow payment) =>
        BusinessDates.ManilaDate(payment.PaymentDate).ToString("MMM d, yyyy", CultureInfo.InvariantCulture)
        + ", " + Peso + decimal.Round(payment.Amount, 2, MidpointRounding.AwayFromZero).ToString("N2", CultureInfo.InvariantCulture);

    // Child rows carry no legacy id in the target, so their text is compared as a multiset per order.
    private static void Children(Findings found, string entity, string reason, IEnumerable<(int Id, string? Raw)> legacyRows, IEnumerable<string?> stored)
    {
        var pool = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var text in stored.Select(static text => text ?? string.Empty))
        {
            pool[text] = pool.GetValueOrDefault(text) + 1;
        }

        var unmatched = new List<int>();
        foreach (var (id, raw) in legacyRows.OrderBy(static row => row.Id))
        {
            var key = raw?.Trim() ?? string.Empty;
            if (pool.GetValueOrDefault(key) > 0)
            {
                pool[key]--;
                if (HasEdgeSpace(raw))
                {
                    found.Trimmed(entity, id);
                }
            }
            else
            {
                unmatched.Add(id);
            }
        }

        if (unmatched.Count > 0 || pool.Values.Sum() > 0)
        {
            found.Unexplain(reason);
            foreach (var id in unmatched)
            {
                found.Add(new TransformedRow(entity, id, RowComparison.TextChanged));
            }
        }
    }

    private static void CompanyExpenses(List<TransformedRow> transformed, List<UnexplainedLine> unexplained, LegacySide legacy, CspsSide csps)
    {
        var stored = csps.CompanyExpenses.ToLookup(static expense => expense.LegacyId);
        foreach (var row in legacy.Expenses.Where(static expense => expense.IsCompanyExpenses).OrderBy(static expense => expense.ExpenseId))
        {
            var targets = stored[row.ExpenseId].ToList();
            if (targets.Count == 0)
            {
                continue;
            }

            var subject = string.Create(CultureInfo.InvariantCulture, $"Company expense {row.ExpenseId}");
            var found = new Findings(transformed, unexplained, subject);
            if (targets.Any(target => target.Description != (row.Description?.Trim() ?? string.Empty)))
            {
                found.Changed(ReconcileEntity.CompanyExpenses, row.ExpenseId, "company expense text differs");
            }
            else if (HasEdgeSpace(row.Description))
            {
                found.Trimmed(ReconcileEntity.CompanyExpenses, row.ExpenseId);
            }
        }
    }

    private static bool HasEdgeSpace(string? text) => !string.IsNullOrWhiteSpace(text) && text != text.Trim();

    [GeneratedRegex(@"\ALegacy payment removed: (?<key>[A-Z][a-z]{2} \d{1,2}, \d{4}, ₱[\d,]+\.\d{2}), received by [^\r\n]+, removed by [^\r\n]+\.\z", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex RemovedLine();

    private sealed class Findings(List<TransformedRow> transformed, List<UnexplainedLine> unexplained, string subject)
    {
        public void Add(TransformedRow row) => transformed.Add(row);

        public void Trimmed(string entity, int id) => transformed.Add(new TransformedRow(entity, id, RowComparison.TextTrimmed));

        public void Unexplain(string reason) => unexplained.Add(new UnexplainedLine(ReconcileArea.Text, subject, reason));

        public void Changed(string entity, int id, string reason)
        {
            transformed.Add(new TransformedRow(entity, id, RowComparison.TextChanged));
            Unexplain(reason);
        }
    }
}
