using System.Globalization;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// Compares every legacy money transfer with the target (17 D-36). A target transfer carries no legacy id, so the rows are matched by their
/// values as a counted set. The expected values come from the raw legacy rows and the reconciler's own people and date rules.
/// </summary>
internal static class TransferComparison
{
    private const string MissingInTarget = "missing in CSPS";
    private const string NoLegacyTwin = "not in the old system";
    private const string TargetSubject = "CSPS transfer";

    /// <summary>Compares the legacy money transfers with the target rows.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>One line per transfer that is missing or has no legacy twin. A reason names no value.</returns>
    public static List<UnexplainedLine> Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var people = new LegacyPersonLookup(legacy.Users, csps.Staff);
        var stored = csps.Transfers.Select(Stored).ToList();
        var lines = new List<UnexplainedLine>();
        foreach (var row in legacy.Transfers.OrderBy(static row => row.MoneyTransfersId))
        {
            if (!stored.Remove(Expected(people, row)))
            {
                lines.Add(new UnexplainedLine(ReconcileArea.Transfers, string.Create(CultureInfo.InvariantCulture, $"Legacy transfer {row.MoneyTransfersId}"), MissingInTarget));
            }
        }

        lines.AddRange(stored.Select(static _ => new UnexplainedLine(ReconcileArea.Transfers, TargetSubject, NoLegacyTwin)));
        return lines;
    }

    // The old system has no note, hand-over or removed transfer. The transfer date is also the created time (15 D-33).
    private static RowKey Expected(LegacyPersonLookup people, FullMoneyTransfersRow row) =>
        new(
        [
            row.TransferAmount,
            BusinessDates.ManilaDate(row.TransferDate),
            null,
            false,
            false,
            Side(people, row.TransferFrom),
            Side(people, row.TransferTo),
            .. AttributionComparison.Stamps(people, people.IdFor(row.TransferBy), AttributionComparison.AsUtc(row.TransferDate), row.UpdatedBy, row.UpdatedDate),
        ]);

    private static RowKey Stored(CspsTransfer row) =>
        new([row.Amount, row.TransferDate, row.Note, row.IsHandover, row.Deleted, row.FromUserId, row.ToUserId, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc]);

    // Money moves only between two matched people. For anyone else no stored account can be right.
    private static Guid? Side(LegacyPersonLookup people, string personText) =>
        people.IdFor(personText) is var id && id != LegacyHolder.Id ? id : null;
}
