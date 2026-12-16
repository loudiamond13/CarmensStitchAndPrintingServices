using Csps.Domain.Time;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>One row whose stored value is not the legacy value as it was read. Entity and legacy id name the row; the key says what changed.</summary>
/// <param name="Entity">The entity name, from <see cref="ReconcileEntity"/>.</param>
/// <param name="LegacyId">The legacy id of the row.</param>
/// <param name="ReasonKey">One of the keys on <see cref="RowComparison"/>.</param>
internal sealed record TransformedRow(string Entity, int LegacyId, string ReasonKey);

/// <summary>One legacy row an explained class leaves out of the import, named by its legacy id and the order it belonged to.</summary>
/// <param name="Class">The explained class (16 D-12).</param>
/// <param name="Entity">The entity name.</param>
/// <param name="LegacyId">The legacy id of the row.</param>
/// <param name="LegacyOrderId">The legacy order the row belonged to, or null.</param>
/// <param name="CspsNumber">The CSPS number of that order, or null.</param>
/// <param name="Amount">The amount, for a payment, or null.</param>
/// <param name="Date">The Manila date, for a payment, or null.</param>
internal sealed record SkippedRow(ExplainedClass Class, string Entity, int LegacyId, int? LegacyOrderId, string? CspsNumber, decimal? Amount, DateOnly? Date = null);

/// <summary>One legacy order image (MIG-05): its id, its legacy order and the CSPS number of that order.</summary>
/// <param name="ImageLegacyId">The legacy image id.</param>
/// <param name="LegacyOrderId">The legacy order id.</param>
/// <param name="CspsNumber">The CSPS order number, or null when the order has none.</param>
internal sealed record ImageRow(int ImageLegacyId, int LegacyOrderId, string? CspsNumber);

/// <summary>One legacy user (MIG-06): who they are, and the staff account they were matched to, or none for the Legacy holder.</summary>
/// <param name="Pseudonym">"Legacy staff N".</param>
/// <param name="LegacyName">The legacy first and last name.</param>
/// <param name="LegacyUserName">The legacy user name.</param>
/// <param name="StaffId">The matched staff account, or null.</param>
/// <param name="MatchedBy">Which rule found the account.</param>
/// <param name="Ambiguous">True when the owner would have to choose.</param>
/// <param name="ReasonKey">The people reason key of this user's name, such as <see cref="LegacyPeople.Matched"/>.</param>
internal sealed record UserRow(string Pseudonym, string LegacyName, string LegacyUserName, Guid? StaffId, PeopleMatchedBy MatchedBy, bool Ambiguous, string ReasonKey);

/// <summary>The row-level lists the reports print.</summary>
/// <param name="Transformed">Rows whose stored value is not the raw legacy value, by entity then legacy id.</param>
/// <param name="Skipped">Rows an explained class leaves out, by class then legacy id.</param>
/// <param name="Images">The legacy images, by id.</param>
/// <param name="Users">The legacy users, in pseudonym order.</param>
internal sealed record RowComparisonResult(
    IReadOnlyList<TransformedRow> Transformed,
    IReadOnlyList<SkippedRow> Skipped,
    IReadOnlyList<ImageRow> Images,
    IReadOnlyList<UserRow> Users)
{
    /// <summary>Gets a result with nothing in it.</summary>
    public static RowComparisonResult Empty { get; } = new([], [], [], []);

    /// <summary>Gets how many legacy users have no staff match only because the account they would match is deleted (15 D-58).</summary>
    public int DeletedAccountUsers => Users.Count(static user => user.ReasonKey == LegacyPeople.DeletedAccount);
}

/// <summary>
/// Compares raw legacy text and money with the stored CSPS values, row by row, for the transformed list (MIG-07), and lists the images and
/// users (MIG-05, MIG-06). It reads only the two snapshots and the reconciliation result, and shares nothing with the import. A later
/// check adds its rows by adding a reason key and a private method that appends <see cref="TransformedRow"/> values in <see cref="Compare"/>.
/// </summary>
internal static class RowComparison
{
    /// <summary>The text had spaces at the start or end, and the stored text is the trimmed form.</summary>
    public const string TextTrimmed = "text.trimmed";

    /// <summary>The stored text is neither the legacy text nor its trimmed form.</summary>
    public const string TextChanged = "text.changed";

    /// <summary>The stored order notes hold the legacy note and then more lines (15 D-34, P9).</summary>
    public const string NotesLinesAdded = "notes.lines-added";

    /// <summary>A money value changed when it was rounded to two decimals (16 D-47).</summary>
    public const string MoneyTwoDecimals = "money.two-decimals";

    private const char LineBreak = '\n';

    private static readonly TimeZoneInfo BusinessZone = TimeZoneResolver.Resolve(null).Zone;

    /// <summary>Gets the plain-English meaning of a reason key. An unknown key is returned as it is.</summary>
    /// <param name="key">The reason key.</param>
    /// <returns>The sentence.</returns>
    public static string Meaning(string key) =>
        key switch
        {
            TextTrimmed => "Spaces at the start or end were removed.",
            TextChanged => "The stored text is not the legacy text, even after trimming.",
            NotesLinesAdded => "Note lines were added after the legacy note, for removed payments and discount givers.",
            MoneyTwoDecimals => "The amount changed when it was rounded to two decimals.",
            _ => key,
        };

    /// <summary>Builds every row list.</summary>
    /// <param name="legacy">The legacy rows, read fresh.</param>
    /// <param name="csps">The target, read fresh.</param>
    /// <param name="result">The reconciliation result, for the CSPS order numbers and the rounded values.</param>
    /// <returns>The transformed, skipped, image and user lists, each in a fixed order.</returns>
    public static RowComparisonResult Compare(LegacySide legacy, CspsSide csps, ReconciliationResult result)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);
        ArgumentNullException.ThrowIfNull(result);

        var numbers = result.Orders.Where(static row => row.Number is not null).ToDictionary(static row => row.LegacyId, static row => row.Number!);
        var transformed = new List<TransformedRow>();
        OrderText(transformed, legacy, csps, numbers);
        ChildText(transformed, legacy);
        Money(transformed, result);

        return new RowComparisonResult(
            [.. transformed.Distinct().OrderBy(static row => row.Entity, StringComparer.Ordinal).ThenBy(static row => row.LegacyId).ThenBy(static row => row.ReasonKey, StringComparer.Ordinal)],
            Skipped(legacy, numbers),
            [.. legacy.Images.OrderBy(static image => image.ImageId).Select(image => new ImageRow(image.ImageId, image.OrderId, numbers.GetValueOrDefault(image.OrderId)))],
            Users(legacy, csps));
    }

    private static void OrderText(List<TransformedRow> rows, LegacySide legacy, CspsSide csps, Dictionary<int, string> numbers)
    {
        var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);
        foreach (var order in legacy.Orders)
        {
            if (!numbers.TryGetValue(order.OrderId, out var number) || !byNumber.TryGetValue(number, out var target))
            {
                continue;
            }

            var name = order.OrderName?.Trim() ?? string.Empty;
            if (target.CustomerName != name)
            {
                rows.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, TextChanged));
            }
            else if (HasEdgeSpace(order.OrderName))
            {
                rows.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, TextTrimmed));
            }

            Notes(rows, order, target);
        }
    }

    // The stored notes are the trimmed legacy note, then one line per removed payment and discount giver.
    private static void Notes(List<TransformedRow> rows, FullOrdersRow order, CspsOrder target)
    {
        var note = string.IsNullOrWhiteSpace(order.Note) ? null : order.Note.Trim();
        var stored = string.IsNullOrWhiteSpace(target.Notes) ? null : target.Notes;

        if (stored == note)
        {
            if (note is not null && HasEdgeSpace(order.Note))
            {
                rows.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, TextTrimmed));
            }

            return;
        }

        if (stored is not null && (note is null || stored.StartsWith(note + LineBreak, StringComparison.Ordinal)))
        {
            rows.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, NotesLinesAdded));
            if (note is not null && HasEdgeSpace(order.Note))
            {
                rows.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, TextTrimmed));
            }

            return;
        }

        rows.Add(new TransformedRow(ReconcileEntity.Orders, order.OrderId, TextChanged));
    }

    // The import trims item, discount and expense text; the legacy rows that carry edge spaces are the ones it changed.
    private static void ChildText(List<TransformedRow> rows, LegacySide legacy)
    {
        rows.AddRange(legacy.Items.Where(static item => HasEdgeSpace(item.Description)).Select(static item => new TransformedRow(ReconcileEntity.OrderItems, item.OrderItemId, TextTrimmed)));
        rows.AddRange(legacy.Discounts.Where(static discount => HasEdgeSpace(discount.Description)).Select(static discount => new TransformedRow(ReconcileEntity.Discounts, discount.OrderDiscountId, TextTrimmed)));
        rows.AddRange(legacy.Expenses.Where(static expense => HasEdgeSpace(expense.Description))
            .Select(static expense => new TransformedRow(expense.IsCompanyExpenses ? ReconcileEntity.CompanyExpenses : ReconcileEntity.OrderExpenses, expense.ExpenseId, TextTrimmed)));
    }

    // 16 D-47 item 1: a value is listed alone only when rounding to two decimals changed it. The rest are counted in the result.
    private static void Money(List<TransformedRow> rows, ReconciliationResult result) =>
        rows.AddRange(result.Rounding.SelectMany(static line => line.ChangedLegacyIds.Select(id => new TransformedRow(line.Entity, id, MoneyTwoDecimals))));

    private static List<SkippedRow> Skipped(LegacySide legacy, Dictionary<int, string> numbers)
    {
        var rows = new List<SkippedRow>();
        rows.AddRange(legacy.TransferIds.Select(static id => new SkippedRow(ExplainedClasses.Transfers, ReconcileEntity.Transfers, id, null, null, null)));
        rows.AddRange(legacy.Payments.Where(static payment => payment.IsDeleted == true)
            .Select(payment => new SkippedRow(ExplainedClasses.DeletedPayments, ReconcileEntity.Payments, payment.PaymentId, payment.OrderId, numbers.GetValueOrDefault(payment.OrderId), payment.Amount, ManilaDate(payment.PaymentDate))));
        rows.AddRange(legacy.Items.Where(static item => item.IsDone == true)
            .Select(item => new SkippedRow(ExplainedClasses.DoneFlags, ReconcileEntity.OrderItems, item.OrderItemId, item.OrderId, numbers.GetValueOrDefault(item.OrderId), null)));

        var used = legacy.Orders.Select(static order => order.OrderTypeId).ToHashSet();
        rows.AddRange(legacy.OrderTypeIds.Where(id => !used.Contains(id)).Select(static id => new SkippedRow(ExplainedClasses.UnusedOrderType, ReconcileEntity.OrderTypes, id, null, null, null)));

        var order = ExplainedClasses.All.Select(static (explained, index) => (explained.Key, index)).ToDictionary(static pair => pair.Key, static pair => pair.index, StringComparer.Ordinal);
        return [.. rows.OrderBy(row => order[row.Class.Key]).ThenBy(static row => row.LegacyId)];
    }

    // The same people matcher the import uses, over the legacy users and the staff of the target. It only reads and creates no account (15 D-09).
    private static List<UserRow> Users(LegacySide legacy, CspsSide csps)
    {
        var people = LegacyPeople.Build(legacy.Users, legacy.Roles, legacy.UserRoles, csps.Staff);
        var byId = legacy.Users.ToDictionary(static user => user.Id, StringComparer.Ordinal);
        var rows = new List<UserRow>();
        foreach (var pair in people.Pairs)
        {
            var user = byId[pair.LegacyUserId];
            var name = $"{user.FirstName} {user.LastName}".Trim();
            var asked = new[] { user.UserName, name, user.Email }.FirstOrDefault(static text => !string.IsNullOrWhiteSpace(text));
            rows.Add(new UserRow(pair.Pseudonym, name, user.UserName ?? string.Empty, pair.MatchedStaffId, pair.MatchedBy, pair.Ambiguous, people.Resolve(asked).ReasonKey));
        }

        return rows;
    }

    // The stored time is read as UTC and the date is the Manila date (07.1 D-24).
    private static DateOnly ManilaDate(DateTime stored) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(stored, DateTimeKind.Utc), BusinessZone));

    private static bool HasEdgeSpace(string? text) => !string.IsNullOrWhiteSpace(text) && text != text.Trim();
}
