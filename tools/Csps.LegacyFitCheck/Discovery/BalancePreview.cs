using Csps.Application.Money;
using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>The legacy money rows the preview adds. Only the columns the preview needs are filled.</summary>
/// <param name="Payments">Every payment row, deleted ones included.</param>
/// <param name="Expenses">Every expense row, company and order.</param>
/// <param name="Transfers">Every money transfer row.</param>
/// <param name="DeletedOrderIds">The ids of the orders that are soft-deleted.</param>
internal sealed record LegacyMoney(
    IReadOnlyList<FullPaymentsRow> Payments,
    IReadOnlyList<FullExpensesRow> Expenses,
    IReadOnlyList<FullMoneyTransfersRow> Transfers,
    IReadOnlySet<int> DeletedOrderIds);

/// <summary>One staff member's money on hand now and after the legacy money is added.</summary>
/// <param name="StaffId">The CSPS account.</param>
/// <param name="Name">The CSPS display name.</param>
/// <param name="Now">The balance on the live copy.</param>
/// <param name="Legacy">What the legacy money adds, which may be negative.</param>
/// <param name="After">The balance after the legacy money is added.</param>
internal sealed record PreviewRow(Guid StaffId, string Name, decimal Now, decimal Legacy, decimal After);

/// <summary>The preview rows, the Legacy holder's balance and the counts that explain what was left out.</summary>
/// <param name="Rows">One row per live staff member, in the order the live sums came.</param>
/// <param name="HolderTotal">The Legacy holder's balance. Money on hand never shows it.</param>
/// <param name="TransfersCounted">Legacy transfers with at least one side on a staff member.</param>
/// <param name="TransfersSkipped">Legacy transfers with both sides on the Legacy holder, so they are not imported.</param>
/// <param name="DeletedPaymentsLeftOut">Legacy payments left out because the payment or its order is deleted.</param>
internal sealed record BalancePreviewResult(IReadOnlyList<PreviewRow> Rows, decimal HolderTotal, int TransfersCounted, int TransfersSkipped, int DeletedPaymentsLeftOut)
{
    /// <summary>Gets how many staff members' balance changes.</summary>
    public int StaffChanged => Rows.Count(static row => row.Legacy != 0m);
}

/// <summary>Finds the legacy user a person value in a money row means.</summary>
internal static class LegacyPersonResolver
{
    /// <summary>Matches the user name first, then a display name held by exactly one legacy user.</summary>
    /// <param name="value">The person text on a money row.</param>
    /// <param name="legacyUsers">The legacy users.</param>
    /// <returns>The legacy user id, or null when the value is blank, unknown or shared.</returns>
    public static string? Resolve(string? value, IReadOnlyList<FullAspNetUsersRow> legacyUsers) => throw new NotImplementedException();
}

/// <summary>Adds the legacy money to each staff member's live sums and works out both balances with the ledger's one formula.</summary>
internal static class BalancePreview
{
    /// <summary>Builds the preview. Pure: no database.</summary>
    /// <param name="liveSums">The live copy's sums for every staff account.</param>
    /// <param name="pairs">The people pairs, with the owner's overrides applied.</param>
    /// <param name="legacyUsers">The legacy users.</param>
    /// <param name="legacyMoney">The legacy money rows.</param>
    /// <returns>The preview.</returns>
    public static BalancePreviewResult Build(IReadOnlyList<StaffMoneySums> liveSums, IReadOnlyList<PeoplePair> pairs, IReadOnlyList<FullAspNetUsersRow> legacyUsers, LegacyMoney legacyMoney) =>
        throw new NotImplementedException();
}
