using System.Text.RegularExpressions;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Planning;

/// <summary>
/// What the target database already holds, read through EF (16 D-05, D-08, D-34): the numbers of the legacy orders, the legacy ids of the company
/// expenses, the numbers of the orders staff made, which are not legacy orders, the money transfers, and the accounts on the records. Soft-deleted rows count.
/// </summary>
/// <param name="LegacyOrderNumbers">The numbers of the orders that came from the legacy import.</param>
/// <param name="CompanyExpenseLegacyIds">The legacy ids of the imported company expenses.</param>
/// <param name="StaffOrderNumbers">The numbers of every other order, in order.</param>
/// <param name="Transfers">Every money transfer, imported or made by staff.</param>
/// <param name="People">The accounts on every order, order part and imported company expense.</param>
internal sealed partial record TargetFacts(
    IReadOnlySet<string> LegacyOrderNumbers,
    IReadOnlySet<int> CompanyExpenseLegacyIds,
    IReadOnlyList<string> StaffOrderNumbers,
    IReadOnlyList<StoredTransfer> Transfers,
    IReadOnlyList<RecordPeople> People)
{
    /// <summary>The sentence the tool prints when a second real import is refused (16 D-34).</summary>
    public const string AlreadyImportedSentence = "This database already holds the full legacy import.";

    /// <summary>The sentence the tool prints when the target holds only some of the old money transfers, or changed ones (17 D-38).</summary>
    public const string TransfersPartlyThereSentence = "Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again.";

    /// <summary>The sentence the tool prints when records of an earlier import name another account than this run would give them (17 D-33).</summary>
    public const string OtherAccountSentence = "Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again.";

    /// <summary>Reads the facts.</summary>
    /// <param name="context">The context over the target.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The facts.</returns>
    public static async Task<TargetFacts> ReadAsync(CspsDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var numbers = await context.Orders.AsNoTracking().IgnoreQueryFilters().Select(static order => order.Number).ToListAsync(cancellationToken).ConfigureAwait(false);
        var expenseIds = await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters()
            .Where(static expense => expense.LegacyId != null)
            .Select(static expense => expense.LegacyId!.Value)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return new TargetFacts(
            numbers.Where(IsLegacyNumber).ToHashSet(StringComparer.Ordinal),
            expenseIds.ToHashSet(),
            [.. numbers.Where(static number => !IsLegacyNumber(number)).Order(StringComparer.Ordinal)],
            await TransferPresence.ReadAsync(context, cancellationToken).ConfigureAwait(false),
            await ImportedPeople.ReadAsync(context, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>Tells which of the plan's money transfers the target holds.</summary>
    /// <param name="plan">The plan of this run.</param>
    /// <returns>None, all or some.</returns>
    public TransferState TransferStateOf(ImportPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return TransferPresence.Of([.. plan.Transfers.Select(static transfer => transfer.Import).OfType<MoneyTransferImport>()], Transfers);
    }

    /// <summary>Tells whether the target already holds every legacy order, company expense and money transfer of the plan (16 D-34, 17 D-36).</summary>
    /// <param name="plan">The plan of this run.</param>
    /// <returns>
    /// True when the plan has at least one record and each is already there. An empty restore is never "full": it
    /// has nothing to refuse, so it runs and does nothing. An interrupted run leaves something missing and so stays resumable (16 D-05).
    /// </returns>
    public bool HoldsFullImport(ImportPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.Orders.Count + plan.CompanyExpenses.Count + plan.Transfers.Count == 0)
        {
            return false;
        }

        return plan.Orders.All(order => order.Snapshot is { } snapshot && LegacyOrderNumbers.Contains(snapshot.Number))
            && plan.CompanyExpenses.All(expense => CompanyExpenseLegacyIds.Contains(expense.LegacyId))
            && TransferStateOf(plan) == TransferState.All;
    }

    private static bool IsLegacyNumber(string number) => LegacyNumber().IsMatch(number);

    [GeneratedRegex(@"^ORD-\d{4}-L\d{4,}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex LegacyNumber();
}
