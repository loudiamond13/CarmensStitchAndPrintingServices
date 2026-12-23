using Csps.Legacy.Shared.Mapping;

namespace Csps.LegacyMigration.Planning;

/// <summary>A note about one legacy row in the import plan. It holds the table, the legacy id, a reason key and a fixed word, never a value.</summary>
/// <param name="Entity">The legacy table.</param>
/// <param name="LegacyId">The row's id in the old system.</param>
/// <param name="ReasonKey">The reason key.</param>
/// <param name="Detail">A figure name or field path that says more; null when there is none.</param>
internal sealed record PlanNote(string Entity, int LegacyId, string ReasonKey, string? Detail = null)
{
    /// <summary>Reads a note of the shared map as a plan note.</summary>
    /// <param name="note">The shared note.</param>
    /// <returns>The plan note.</returns>
    public static PlanNote From(RowNote note)
    {
        ArgumentNullException.ThrowIfNull(note);

        return new PlanNote(note.Entity, note.LegacyId, note.ReasonKey);
    }
}

/// <summary>A legacy row the import leaves out on purpose, with the owner ruling that says so.</summary>
/// <param name="Entity">The legacy table.</param>
/// <param name="Key">The legacy id, or a pseudonym for a legacy user.</param>
/// <param name="ReasonKey">The reason key.</param>
/// <param name="Decision">The owner ruling, such as "15 D-17".</param>
internal sealed record SkippedRow(string Entity, string Key, string ReasonKey, string Decision);

/// <summary>The reason keys and table names the plan adds to the ones of the shared map.</summary>
internal static class PlanReasons
{
    /// <summary>The legacy MoneyTransfers table.</summary>
    public const string Transfers = "MoneyTransfers";

    /// <summary>The legacy OrderImages table.</summary>
    public const string Images = "OrderImages";

    /// <summary>The legacy users.</summary>
    public const string Users = "AspNetUsers";

    /// <summary>The legacy Statuses list.</summary>
    public const string Statuses = "Statuses";

    /// <summary>The legacy OrderTypes list.</summary>
    public const string OrderTypes = "OrderTypes";

    /// <summary>A stored legacy figure that differs from the one CSPS works out (15 D-06); the detail names the figures.</summary>
    public const string TotalsDiffer = "totals.differ";

    /// <summary>A legacy order that stores no total, so the total cannot be compared (15 D-44).</summary>
    public const string TotalsNotStored = "totals.not-stored";

    /// <summary>A transfer whose two sides both go to the Legacy holder; skipped (15 D-36).</summary>
    public const string TransferBothHolder = "transfer.both-holder";

    /// <summary>A transfer outside the skip class; a rejected row.</summary>
    public const string TransferOutsideSkipClass = "transfer.outside-skip-class";

    /// <summary>An order the domain rules refuse; the detail names the code and fields.</summary>
    public const string OrderRulesRefused = "order.rules-refused";

    /// <summary>A company expense the domain rules refuse; the detail names the code and fields.</summary>
    public const string ExpenseRulesRefused = "expense.rules-refused";

    /// <summary>A product-list entry the import needs that the target does not hold.</summary>
    public const string ListEntryMissing = "reference.list-entry-missing";

    /// <summary>A person the import names that the target does not hold.</summary>
    public const string PersonMissing = "reference.person-missing";

    /// <summary>An order image, left out (15 D-17).</summary>
    public const string ImageNotImported = "image.not-imported";

    /// <summary>A legacy user, listed and not imported (15 D-30).</summary>
    public const string UserNotImported = "user.not-imported";

    /// <summary>A status category, dropped (15 D-18).</summary>
    public const string StatusCategoryDropped = "status.category-dropped";

    /// <summary>An order type no order uses, left out (15 D-41).</summary>
    public const string OrderTypeUnused = "order-type.unused";
}
