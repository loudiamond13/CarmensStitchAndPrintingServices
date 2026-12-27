using System.Globalization;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>What the transfer check compared and found.</summary>
/// <param name="Compared">How many transfers it compared.</param>
/// <param name="Lines">The lines for the transfers that differ, are missing or have no legacy twin.</param>
/// <param name="Gaps">The transfers with no creator.</param>
internal sealed record TransferCheck(int Compared, IReadOnlyList<UnexplainedLine> Lines, IReadOnlyList<AttributionGap> Gaps);

/// <summary>
/// Compares every legacy money transfer with the target (17 D-36). A target transfer carries no legacy id, so equal rows are matched first, as a
/// counted set. The rest are paired by the most equal fields, so that a wrong field is named. The expected values come from the raw legacy rows
/// and the reconciler's own people and date rules.
/// </summary>
internal static class TransferComparison
{
    private const string MissingInTarget = "missing in CSPS";
    private const string NoLegacyTwin = "not in the old system";
    private const string TargetSubject = "CSPS transfer";
    private const string CreatedBy = "created by";

    // The compared fields, in the order of the values of a row.
    private static readonly (string Area, string Name)[] Fields =
    [
        (ReconcileArea.Transfers, "amount"),
        (ReconcileArea.Transfers, "date"),
        (ReconcileArea.Transfers, "note"),
        (ReconcileArea.Transfers, "hand-over flag"),
        (ReconcileArea.Transfers, "removed"),
        (ReconcileArea.PeopleAndTimes, "from"),
        (ReconcileArea.PeopleAndTimes, "to"),
        (ReconcileArea.PeopleAndTimes, CreatedBy),
        (ReconcileArea.PeopleAndTimes, "created time"),
        (ReconcileArea.PeopleAndTimes, "last changed by"),
        (ReconcileArea.PeopleAndTimes, "last changed time"),
    ];

    private static readonly int CreatorIndex = Array.FindIndex(Fields, static field => field.Name == CreatedBy);

    /// <summary>Compares the legacy money transfers with the target rows.</summary>
    /// <param name="legacy">The legacy rows.</param>
    /// <param name="csps">The target.</param>
    /// <returns>The number compared, the lines in legacy id order and the transfers with no creator. A reason names the fields, never a value.</returns>
    public static TransferCheck Compare(LegacySide legacy, CspsSide csps)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        ArgumentNullException.ThrowIfNull(csps);

        var people = new LegacyPersonLookup(legacy.Users, csps.Staff);
        var stored = csps.Transfers.Select(Stored).ToList();
        var expected = legacy.Transfers.OrderBy(static row => row.MoneyTransfersId)
            .Select(row => new Transfer(row.MoneyTransfersId, Expected(people, row)))
            .Where(row => !TakeEqual(stored, row.Values))
            .ToList();
        var pairs = TakePairs(expected, stored);
        var lines = new List<UnexplainedLine>();
        var gaps = new List<AttributionGap>();

        foreach (var (row, found) in pairs.Concat(expected.Select(static row => (Row: row, Found: (object?[]?)null))).OrderBy(static pair => pair.Row.LegacyId))
        {
            var subject = string.Create(CultureInfo.InvariantCulture, $"Legacy transfer {row.LegacyId}");
            if (found is null)
            {
                lines.Add(new UnexplainedLine(ReconcileArea.Transfers, subject, MissingInTarget));
                continue;
            }

            foreach (var area in Fields.Index().GroupBy(static field => field.Item.Area))
            {
                AttributionComparison.Report(lines, area.Key, subject, "transfer", [.. area.Select(field => (Equals(row.Values[field.Index], found[field.Index]), field.Item.Name))]);
            }

            AddGap(gaps, found, subject);
        }

        foreach (var extra in stored)
        {
            lines.Add(new UnexplainedLine(ReconcileArea.Transfers, TargetSubject, NoLegacyTwin));
            AddGap(gaps, extra, TargetSubject);
        }

        return new TransferCheck(legacy.Transfers.Count - expected.Count, lines, gaps);
    }

    // Takes one stored row with the same values out of the list, so that each stored row answers for one legacy row only.
    private static bool TakeEqual(List<object?[]> stored, object?[] values)
    {
        var index = stored.FindIndex(row => row.SequenceEqual(values));
        if (index >= 0)
        {
            stored.RemoveAt(index);
        }

        return index >= 0;
    }

    // Takes the two rows with the most equal fields out of both lists until one is empty. A tie goes to the lower legacy id.
    private static List<(Transfer Row, object?[]? Found)> TakePairs(List<Transfer> expected, List<object?[]> stored)
    {
        var pairs = new List<(Transfer Row, object?[]? Found)>();
        while (expected.Count > 0 && stored.Count > 0)
        {
            var (row, found) = expected.SelectMany(_ => stored, static (row, found) => (Row: row, Found: found))
                .MaxBy(static pair => pair.Row.Values.Zip(pair.Found, Equals).Count(static equal => equal));
            pairs.Add((row, found));
            expected.Remove(row);
            stored.Remove(found);
        }

        return pairs;
    }

    private static void AddGap(List<AttributionGap> gaps, object?[] stored, string record)
    {
        if (stored[CreatorIndex] is null)
        {
            gaps.Add(new AttributionGap("Transfer created by", record));
        }
    }

    // The old system has no note, hand-over or removed transfer. The transfer date is also the created time (15 D-33).
    private static object?[] Expected(LegacyPersonLookup people, FullMoneyTransfersRow row) =>
    [
        row.TransferAmount,
        BusinessDates.ManilaDate(row.TransferDate),
        null,
        false,
        false,
        Side(people, row.TransferFrom),
        Side(people, row.TransferTo),
        .. AttributionComparison.Stamps(people, people.IdFor(row.TransferBy), AttributionComparison.AsUtc(row.TransferDate), row.UpdatedBy, row.UpdatedDate),
    ];

    private static object?[] Stored(CspsTransfer row) =>
        [row.Amount, row.TransferDate, row.Note, row.IsHandover, row.Deleted, row.FromUserId, row.ToUserId, row.CreatedById, row.CreatedAtUtc, row.UpdatedById, row.UpdatedAtUtc];

    // Money moves only between two matched people. For anyone else no stored account can be right.
    private static Guid? Side(LegacyPersonLookup people, string personText) =>
        people.IdFor(personText) is var id && id != LegacyHolder.Id ? id : null;

    // One legacy transfer with the values the target should hold, in the order of the fields.
    private sealed record Transfer(int LegacyId, object?[] Values);
}
