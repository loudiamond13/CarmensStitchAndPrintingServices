using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Csps.Legacy.Shared.People;
using Csps.LegacyMigration.Planning;

namespace Csps.LegacyMigration.Guards;

/// <summary>
/// The two hashes a dry run saves for the real run. They are one-way, so the receipt holds no order number, legacy id or account id.
/// </summary>
internal static class RunFingerprints
{
    /// <summary>
    /// Hashes the legacy order numbers and ids, the company expense ids and the money transfer ids that are still to import (16 D-06):
    /// what the plan holds and the target does not have yet. A row saved or added to the target since the dry run changes the hash.
    /// </summary>
    /// <param name="plan">The plan of this run.</param>
    /// <param name="facts">What the target already holds.</param>
    /// <returns>64 lowercase hex characters.</returns>
    public static string PlanHash(ImportPlan plan, TargetFacts facts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(facts);

        var transfersLeft = facts.TransferStateOf(plan) == TransferState.None;
        var lines = plan.Orders
            .Where(order => order.Snapshot is { } snapshot && !facts.LegacyOrderNumbers.Contains(snapshot.Number))
            .OrderBy(static order => order.LegacyId)
            .Select(static order => string.Create(CultureInfo.InvariantCulture, $"order|{order.LegacyId}|{order.Snapshot!.Number}"))
            .Concat(plan.CompanyExpenses
                .Where(expense => !facts.CompanyExpenseLegacyIds.Contains(expense.LegacyId))
                .OrderBy(static expense => expense.LegacyId)
                .Select(static expense => string.Create(CultureInfo.InvariantCulture, $"expense|{expense.LegacyId}")))
            .Concat(plan.Transfers
                .Where(_ => transfersLeft)
                .OrderBy(static transfer => transfer.LegacyId)
                .Select(static transfer => string.Create(CultureInfo.InvariantCulture, $"transfer|{transfer.LegacyId}")));
        return Hash(lines);
    }

    /// <summary>Hashes which staff account each matched legacy user is paired with (16 D-51), so a swapped account reads differently.</summary>
    /// <param name="people">The people of this run.</param>
    /// <returns>64 lowercase hex characters.</returns>
    public static string StaffFingerprint(LegacyPeople people)
    {
        ArgumentNullException.ThrowIfNull(people);

        return Hash(people.Pairs
            .Where(static pair => pair.MatchedStaffId is not null)
            .OrderBy(static pair => pair.Pseudonym, StringComparer.Ordinal)
            .Select(static pair => pair.Pseudonym + "|" + pair.MatchedStaffId!.Value.ToString("N", CultureInfo.InvariantCulture)));
    }

    private static string Hash(IEnumerable<string> lines) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
}
