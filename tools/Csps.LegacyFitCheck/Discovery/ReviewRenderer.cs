using System.Globalization;
using System.Text;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>What the review verb counted. Counts only: nothing a table holds.</summary>
/// <param name="LegacyUsers">The user rows in the legacy restore.</param>
/// <param name="LiveStaff">The staff accounts on the live copy.</param>
/// <param name="ListFacts">Which list entries and which holder the live copy already has.</param>
/// <param name="People">The proposed legacy-to-CSPS people pairs. The summary shows pseudonyms and role words only.</param>
/// <param name="Orders">The unfinished orders. The summary shows counts only; amounts stay in the private list.</param>
/// <param name="Preview">The money-on-hand preview. The summary shows counts only; balances stay in the private preview.</param>
internal sealed record ReviewSummary(int LegacyUsers, int LiveStaff, LiveListFacts ListFacts, PeopleProposalResult People, UnfinishedOrdersResult Orders, BalancePreviewResult Preview);

/// <summary>Turns the review counts into counts-only markdown, and the proposed pairs into the private pairs file.</summary>
internal static class ReviewRenderer
{
    private const string NoneWord = "none";

    /// <summary>The fixed words the tables print. A person named like one of them reveals nothing, so the privacy check lets them stand.</summary>
    public static readonly IReadOnlyList<string> Vocabulary =
    [
        NoneWord, "email", "user name", "display name", "owner override", "ok", "flagged", "n/a", "yes", "no", "absent", "present", "present and retired",
        "payments", "expenses", "order", "left", "out", "will", "not", "import", "date", "unknown", "status",
    ];

    private static readonly CultureInfo PesoCulture = CultureInfo.GetCultureInfo("en-PH");

    public static string RenderSummary(ReviewSummary summary, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var facts = summary.ListFacts;
        var counts = summary.People.Counts;
        var text = new StringBuilder()
            .Append("# Legacy review summary (counts only)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {Stamp(now)} · Updated: {Stamp(now)}*\n")
            .Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Legacy users: {summary.LegacyUsers}\n")
            .Append(CultureInfo.InvariantCulture, $"CSPS staff on the live copy: {summary.LiveStaff}\n")
            .Append(CultureInfo.InvariantCulture, $"Legacy holder present: {YesNo(facts.HolderPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Garments product type: {Garments(facts)}\n")
            .Append(CultureInfo.InvariantCulture, $"Cash payment method: {YesNo(facts.CashPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Others (order expenses): {YesNo(facts.OrderExpenseOthersPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Others (company expenses): {YesNo(facts.CompanyExpenseOthersPresent)}\n")
            .Append(CultureInfo.InvariantCulture, $"Matched by email: {counts.ByEmail}\n")
            .Append(CultureInfo.InvariantCulture, $"Matched by user name: {counts.ByUserName}\n")
            .Append(CultureInfo.InvariantCulture, $"Matched by display name: {counts.ByDisplayName}\n")
            .Append(CultureInfo.InvariantCulture, $"Unmatched (Legacy holder): {counts.Unmatched}\n")
            .Append(CultureInfo.InvariantCulture, $"Ambiguous: {counts.Ambiguous}\n")
            .Append(CultureInfo.InvariantCulture, $"Role rule flags: {counts.RoleFlags}\n")
            .Append(CultureInfo.InvariantCulture, $"Owner overrides applied: {counts.OverridesApplied}\n")
            .Append(CultureInfo.InvariantCulture, $"Unfinished orders: {summary.Orders.Unfinished}\n")
            .Append(CultureInfo.InvariantCulture, $"Unfinished by status: {ByStatus(summary.Orders.CountsByStatus)}\n")
            .Append(CultureInfo.InvariantCulture, $"Unfinished fully paid: {summary.Orders.FullyPaid}\n")
            .Append(CultureInfo.InvariantCulture, $"Unfinished owing: {summary.Orders.Owing}\n")
            .Append(CultureInfo.InvariantCulture, $"Could not compute: {summary.Orders.CouldNotCompute.Count}\n")
            .Append(CultureInfo.InvariantCulture, $"Orders not listed (no date or unknown status): {summary.Orders.NotListed.Count}\n")
            .Append(CultureInfo.InvariantCulture, $"Completed orders that still owe (computed balance): {summary.Orders.CompletedWithBalance}\n")
            .Append(CultureInfo.InvariantCulture, $"Deleted orders: {summary.Orders.DeletedOrders}\n")
            .Append(CultureInfo.InvariantCulture, $"Totals differences (D-06): {summary.Orders.TotalsDifferences}\n")
            .Append(CultureInfo.InvariantCulture, $"Staff in the balance preview: {summary.Preview.Rows.Count}\n")
            .Append(CultureInfo.InvariantCulture, $"Staff whose balance changes: {summary.Preview.StaffChanged}\n")
            .Append(CultureInfo.InvariantCulture, $"Legacy transfers counted: {summary.Preview.TransfersCounted}\n")
            .Append(CultureInfo.InvariantCulture, $"Legacy transfers skipped (same account on both sides): {summary.Preview.TransfersSkipped}\n")
            .Append(CultureInfo.InvariantCulture, $"Deleted legacy payments left out: {summary.Preview.DeletedPaymentsLeftOut}\n")
            .Append(CultureInfo.InvariantCulture, $"Payments left out (order will not import): {summary.Preview.UnplacedPaymentsLeftOut}\n")
            .Append(CultureInfo.InvariantCulture, $"Order expenses left out (no date): {summary.Preview.UndatedOrderExpensesLeftOut}\n")
            .Append(CultureInfo.InvariantCulture, $"Order expenses left out (order will not import): {summary.Preview.UnplacedOrderExpensesLeftOut}\n")
            .Append('\n')
            .Append("## People by pseudonym\n")
            .Append('\n')
            .Append("| Pseudonym | Legacy role | Matched | CSPS role | Matched by | Role check | Ambiguous |\n")
            .Append("|---|---|---|---|---|---|---|\n");
        foreach (var pair in summary.People.Pairs)
        {
            var legacyRole = pair.LegacyRoles.Count == 0 ? NoneWord : string.Join(", ", pair.LegacyRoles);
            text.Append(CultureInfo.InvariantCulture, $"| {pair.Pseudonym} | {Cell(legacyRole)} | {YesNo(pair.MatchedStaffId is not null)} | {Cell(pair.StaffRole ?? NoneWord)} | {MatchedBy(pair.MatchedBy)} | {RoleCheck(pair.RoleCheck)} | {YesNo(pair.Ambiguous)} |\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// Renders the private pairs file: real names and accounts, so it is written under _local only and never checked by the privacy self-check.
    /// An ambiguous pair names no account; it lists the candidates and waits for the owner.
    /// </summary>
    public static string RenderPeoplePairs(IReadOnlyList<PeoplePair> pairs, IEnumerable<FullAspNetUsersRow> legacyUsers, IReadOnlyList<LiveStaff> staff, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        ArgumentNullException.ThrowIfNull(legacyUsers);
        ArgumentNullException.ThrowIfNull(staff);

        var usersById = legacyUsers.ToDictionary(static user => user.Id, StringComparer.Ordinal);
        var staffById = staff.ToDictionary(static person => person.Id);
        var text = new StringBuilder()
            .Append("# Legacy people pairs (private)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {Stamp(now)} · Updated: {Stamp(now)}*\n")
            .Append('\n')
            .Append("This file is private. It holds real names and accounts, and it is never committed, uploaded or deployed.\n")
            .Append("To correct a pair, add one line per legacy user to `_local/legacy-discovery/people-overrides.md`: `Legacy staff N: <CSPS email or none>`. The next run applies it.\n")
            .Append('\n')
            .Append("| Pseudonym | Legacy user name | Legacy display name | Legacy role | CSPS email | CSPS role | Matched by | Role check | Ambiguous |\n")
            .Append("|---|---|---|---|---|---|---|---|---|\n");
        foreach (var pair in pairs)
        {
            var user = usersById[pair.LegacyUserId];
            var displayName = $"{user.FirstName} {user.LastName}".Trim();
            var legacyRole = pair.LegacyRoles.Count == 0 ? NoneWord : string.Join(", ", pair.LegacyRoles);
            var email = pair.Ambiguous
                ? "ambiguous: owner to choose (" + string.Join(", ", pair.CandidateStaffIds.Select(id => staffById[id].Email ?? NoneWord)) + ")"
                : pair.MatchedStaffId is { } id ? (staffById[id].Email ?? NoneWord) + (pair.AccountInactive ? " (account inactive)" : string.Empty) : "Legacy holder";
            text.Append(CultureInfo.InvariantCulture, $"| {pair.Pseudonym} | {Cell(user.UserName)} | {Cell(displayName)} | {Cell(legacyRole)} | {Cell(email)} | {Cell(pair.StaffRole ?? NoneWord)} | {MatchedBy(pair.MatchedBy)} | {RoleCheck(pair.RoleCheck)} | {YesNo(pair.Ambiguous)} |\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// Renders the private unfinished-order list (D-04): the legacy id, the Manila order date, the legacy status and the balance CSPS
    /// computes. It holds real amounts, so it is written under _local only; it has no customer name.
    /// </summary>
    public static string RenderUnfinishedOrders(UnfinishedOrdersResult result, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(result);

        var text = new StringBuilder()
            .Append("# Unfinished legacy orders (private)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {Stamp(now)} · Updated: {Stamp(now)}*\n")
            .Append('\n')
            .Append("This file is private. It holds real amounts, and it is never committed, uploaded or deployed. It has no customer names.\n")
            .Append("Mark the orders that are really done by their legacy id. Those import as Completed, and the rest stay live.\n")
            .Append('\n')
            .Append("| Legacy id | Order date | Legacy status | Balance | Paid |\n")
            .Append("|---|---|---|---|---|\n");
        foreach (var row in result.Rows)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {row.LegacyId} | {row.OrderDate:yyyy-MM-dd} | {Cell(row.LegacyStatus)} | {Peso(row.Balance)} | {YesNo(row.FullyPaid)} |\n");
        }

        if (result.CouldNotCompute.Count > 0)
        {
            text.Append('\n')
                .Append("## Could not compute\n")
                .Append('\n')
                .Append("CSPS refused these orders, so no balance could be worked out.\n")
                .Append('\n')
                .Append("| Legacy id | Error code |\n")
                .Append("|---|---|\n");
            foreach (var refused in result.CouldNotCompute)
            {
                text.Append(CultureInfo.InvariantCulture, $"| {refused.LegacyId} | {Cell(refused.Code)} |\n");
            }
        }

        if (result.NotListed.Count > 0)
        {
            text.Append('\n')
                .Append("## Orders not listed (no date or unknown status)\n")
                .Append('\n')
                .Append("The draft mapping cannot place these orders, so they are not in the table above.\n")
                .Append('\n')
                .Append("| Legacy id |\n")
                .Append("|---|\n");
            foreach (var id in result.NotListed)
            {
                text.Append(CultureInfo.InvariantCulture, $"| {id} |\n");
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// Renders the private balance preview (D-13): each staff member's money on hand now and after the legacy money is added. It holds
    /// real names and amounts, so it is written under _local only.
    /// </summary>
    public static string RenderBalancePreview(BalancePreviewResult result, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(result);

        var text = new StringBuilder()
            .Append("# Legacy balance preview (private)\n")
            .Append(CultureInfo.InvariantCulture, $"*Created: {Stamp(now)} · Updated: {Stamp(now)}*\n")
            .Append('\n')
            .Append("This file is private. It holds real names and amounts, and it is never committed, uploaded or deployed.\n")
            .Append("Before you approve, confirm nothing was recorded on the live copy since the backup this copy was restored from. Money recorded after it is not in the legacy copy.\n")
            .Append("Now is the live copy's money on hand. After adds the legacy payments received, the order and company expenses paid and the transfers, and nothing else.\n")
            .Append('\n')
            .Append("| Staff | Now | Legacy | After |\n")
            .Append("|---|---|---|---|\n");
        foreach (var row in result.Rows.OrderBy(static row => row.Name, StringComparer.OrdinalIgnoreCase).ThenBy(static row => row.StaffId))
        {
            text.Append(CultureInfo.InvariantCulture, $"| {Cell(row.Name)} | {Peso(row.Now)} | {Peso(row.Legacy)} | {Peso(row.After)} |\n");
        }

        text.Append('\n')
            .Append(CultureInfo.InvariantCulture, $"Legacy holder (not in money on hand): {Peso(result.HolderTotal)}\n");
        return text.ToString();
    }

    private static string ByStatus(IReadOnlyList<StatusCount> counts) =>
        counts.Count == 0 ? NoneWord : string.Join(", ", counts.Select(static count => string.Create(CultureInfo.InvariantCulture, $"{count.Status} {count.Count}")));

    private static string Peso(decimal amount) => amount.ToString("C2", PesoCulture);

    private static string Stamp(DateTimeOffset now) => now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    private static string YesNo(bool value) => value ? "yes" : "no";

    private static string Garments(LiveListFacts facts) =>
        !facts.GarmentsPresent ? "absent" : facts.GarmentsRetired ? "present and retired" : "present";

    private static string MatchedBy(PeopleMatchedBy by) => by switch
    {
        PeopleMatchedBy.Email => "email",
        PeopleMatchedBy.UserName => "user name",
        PeopleMatchedBy.DisplayName => "display name",
        PeopleMatchedBy.OwnerOverride => "owner override",
        _ => NoneWord,
    };

    private static string RoleCheck(PeopleRoleCheck check) => check switch
    {
        PeopleRoleCheck.Passes => "ok",
        PeopleRoleCheck.Flagged => "flagged",
        _ => "n/a",
    };

    private static string Cell(string? value) =>
        value is null
            ? string.Empty
            : value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
}
