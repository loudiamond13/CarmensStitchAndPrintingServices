namespace Csps.LegacyMigration.Reconciliation;

/// <summary>One class of difference the approved map names as explained (16 D-12).</summary>
/// <param name="Key">The fixed key of the class.</param>
/// <param name="Decision">The 15 D-number that rules it.</param>
/// <param name="Meaning">What the class is, in plain words.</param>
internal sealed record ExplainedClass(string Key, string Decision, string Meaning);

/// <summary>
/// The only classes that count as explained (16 D-12). Any other difference is unexplained and blocks cutover. A new class needs an owner
/// ruling first, so this list is closed: a test fails if it grows.
/// </summary>
internal static class ExplainedClasses
{
    /// <summary>The skipped money transfers.</summary>
    public static ExplainedClass Transfers { get; } = new("transfers-skipped", "15 D-36", "Money transfers skipped, both sides being the Legacy holder");

    /// <summary>The deleted payments kept as order notes.</summary>
    public static ExplainedClass DeletedPayments { get; } = new("payments-deleted-as-notes", "15 D-34", "Deleted payments kept as order notes");

    /// <summary>The order images left out.</summary>
    public static ExplainedClass Images { get; } = new("images-left-out", "15 D-17", "Order images left out of the import");

    /// <summary>The user accounts that are not imported.</summary>
    public static ExplainedClass Users { get; } = new("users-not-imported", "15 D-09", "Legacy user accounts, none imported");

    /// <summary>The item done flags that are dropped.</summary>
    public static ExplainedClass DoneFlags { get; } = new("item-done-flag-dropped", "15 D-40", "Item done flags dropped");

    /// <summary>The status category that is dropped.</summary>
    public static ExplainedClass StatusCategory { get; } = new("status-category-dropped", "15 D-18", "Status category dropped");

    /// <summary>The order type no order uses, left out.</summary>
    public static ExplainedClass UnusedOrderType { get; } = new("order-type-unused", "15 D-41", "Unused order type left out");

    /// <summary>Gets all seven classes.</summary>
    public static IReadOnlyList<ExplainedClass> All { get; } = [Transfers, DeletedPayments, Images, Users, DoneFlags, StatusCategory, UnusedOrderType];
}
