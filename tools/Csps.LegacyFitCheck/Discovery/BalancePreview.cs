using Csps.Application.Money;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Mapping;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>The legacy money rows the preview adds. Only the columns the preview needs are filled.</summary>
/// <param name="Payments">Every payment row, deleted ones included.</param>
/// <param name="Expenses">Every expense row, company and order.</param>
/// <param name="Transfers">Every money transfer row.</param>
/// <param name="DeletedOrderIds">The ids of the orders that are soft-deleted.</param>
/// <param name="ImportableOrderIds">The ids of the orders the draft mapping can place. A payment on any other order is not imported.</param>
internal sealed record LegacyMoney(
    IReadOnlyList<FullPaymentsRow> Payments,
    IReadOnlyList<FullExpensesRow> Expenses,
    IReadOnlyList<FullMoneyTransfersRow> Transfers,
    IReadOnlySet<int> DeletedOrderIds,
    IReadOnlySet<int> ImportableOrderIds);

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
/// <param name="TransfersCounted">Legacy transfers that move money between two different accounts, at least one of them a staff member.</param>
/// <param name="TransfersSkipped">Legacy transfers with the same account on both sides (the Legacy holder or one staff member), so they are not imported.</param>
/// <param name="DeletedPaymentsLeftOut">Legacy payments left out because the payment or its order is deleted.</param>
/// <param name="UnplacedPaymentsLeftOut">Legacy payments left out because their order is not imported (no date, unknown status or no such order).</param>
/// <param name="UndatedOrderExpensesLeftOut">Legacy order expenses left out because they have no date.</param>
/// <param name="UnplacedOrderExpensesLeftOut">Legacy order expenses left out because their order is not imported (no date, unknown status or no such order). An expense with no date is counted in the undated count only.</param>
internal sealed record BalancePreviewResult(
    IReadOnlyList<PreviewRow> Rows,
    decimal HolderTotal,
    int TransfersCounted,
    int TransfersSkipped,
    int DeletedPaymentsLeftOut,
    int UnplacedPaymentsLeftOut,
    int UndatedOrderExpensesLeftOut,
    int UnplacedOrderExpensesLeftOut)
{
    /// <summary>Gets how many staff members' balance changes.</summary>
    public int StaffChanged => Rows.Count(static row => row.Legacy != 0m);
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
    public static BalancePreviewResult Build(IReadOnlyList<StaffMoneySums> liveSums, IReadOnlyList<PeoplePair> pairs, IReadOnlyList<FullAspNetUsersRow> legacyUsers, LegacyMoney legacyMoney)
    {
        ArgumentNullException.ThrowIfNull(liveSums);
        ArgumentNullException.ThrowIfNull(pairs);
        ArgumentNullException.ThrowIfNull(legacyUsers);
        ArgumentNullException.ThrowIfNull(legacyMoney);

        var added = liveSums.ToDictionary(static sums => sums.UserId, static _ => new Parts());
        var holder = new Parts();
        var staffByLegacyUser = pairs
            .Where(static pair => !pair.Ambiguous && pair.MatchedStaffId is not null)
            .ToDictionary(static pair => pair.LegacyUserId, static pair => pair.MatchedStaffId!.Value, StringComparer.Ordinal);

        // Anything that does not reach a confirmed pair on the live copy stays with the Legacy holder.
        Parts Route(string? person) =>
            LegacyPersonResolver.Resolve(person, legacyUsers) is { } legacyId
            && staffByLegacyUser.TryGetValue(legacyId, out var staffId)
            && added.TryGetValue(staffId, out var parts)
                ? parts
                : holder;

        var deletedPayments = 0;
        var unplacedPayments = 0;
        foreach (var payment in legacyMoney.Payments)
        {
            if (payment.IsDeleted == true || legacyMoney.DeletedOrderIds.Contains(payment.OrderId))
            {
                deletedPayments++;
                continue;
            }

            if (!legacyMoney.ImportableOrderIds.Contains(payment.OrderId))
            {
                unplacedPayments++;
                continue;
            }

            Route(payment.PaidTo).Received += payment.Amount;
        }

        var undatedExpenses = 0;
        var unplacedExpenses = 0;
        foreach (var expense in legacyMoney.Expenses)
        {
            var parts = Route(expense.PaidBy);
            if (expense.IsCompanyExpenses)
            {
                parts.CompanyExpensesPaid += expense.Amount;
            }
            else if (expense.SpentDate is null)
            {
                undatedExpenses++;
            }
            else if (expense.OrderId is not { } orderId)
            {
                parts.OrderExpensesPaid += expense.Amount;
            }
            else if (legacyMoney.DeletedOrderIds.Contains(orderId))
            {
                continue;
            }
            else if (!legacyMoney.ImportableOrderIds.Contains(orderId))
            {
                unplacedExpenses++;
            }
            else
            {
                parts.OrderExpensesPaid += expense.Amount;
            }
        }

        var counted = 0;
        var skipped = 0;
        foreach (var transfer in legacyMoney.Transfers)
        {
            var from = Route(transfer.TransferFrom);
            var to = Route(transfer.TransferTo);
            if (ReferenceEquals(from, to))
            {
                skipped++;
                continue;
            }

            counted++;
            from.TransfersOut += transfer.TransferAmount;
            to.TransfersIn += transfer.TransferAmount;
        }

        var rows = liveSums
            .Select(sums =>
            {
                var part = added[sums.UserId];
                var now = sums.Balance();
                var after = (sums with
                {
                    Received = sums.Received + part.Received,
                    TransfersIn = sums.TransfersIn + part.TransfersIn,
                    TransfersOut = sums.TransfersOut + part.TransfersOut,
                    OrderExpensesPaid = sums.OrderExpensesPaid + part.OrderExpensesPaid,
                    CompanyExpensesPaid = sums.CompanyExpensesPaid + part.CompanyExpensesPaid,
                }).Balance();
                return new PreviewRow(sums.UserId, sums.Name, now, after - now, after);
            })
            .ToList();
        var holderBalance = new StaffMoneySums(LegacyHolder.Id, LegacyHolder.DisplayName, holder.Received, holder.TransfersIn, holder.TransfersOut, holder.OrderExpensesPaid, holder.CompanyExpensesPaid, 0m).Balance();
        return new BalancePreviewResult(rows, holderBalance, counted, skipped, deletedPayments, unplacedPayments, undatedExpenses, unplacedExpenses);
    }

    private sealed class Parts
    {
        public decimal Received { get; set; }

        public decimal TransfersIn { get; set; }

        public decimal TransfersOut { get; set; }

        public decimal OrderExpensesPaid { get; set; }

        public decimal CompanyExpensesPaid { get; set; }
    }
}
