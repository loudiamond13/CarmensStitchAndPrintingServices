using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Planning;

/// <summary>The class of a legacy money transfer.</summary>
/// <param name="Skipped">True when the transfer is skipped and listed; false when it is a rejected row.</param>
/// <param name="ReasonKey">The reason key.</param>
internal sealed record TransferClass(bool Skipped, string ReasonKey);

/// <summary>
/// The transfer classes of 15 D-36: a transfer whose two sides both go to the Legacy holder is skipped and listed, because CSPS refuses a
/// transfer from an account to itself (reason key <c>transfer.both-holder</c>). Any other transfer is outside the skip class and stops the run (16 D-01).
/// </summary>
internal static class TransferClasses
{
    /// <summary>Classifies one transfer by where its two sides resolve.</summary>
    /// <param name="transfer">The legacy transfer.</param>
    /// <param name="people">The people of this run.</param>
    /// <returns>Skipped when both sides are the Legacy holder, else rejected.</returns>
    public static TransferClass Classify(FullMoneyTransfersRow transfer, LegacyPeople people)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(people);

        var bothHolder = people.Resolve(transfer.TransferFrom).UserId == LegacyHolder.Id && people.Resolve(transfer.TransferTo).UserId == LegacyHolder.Id;
        return bothHolder ? new TransferClass(true, PlanReasons.TransferBothHolder) : new TransferClass(false, PlanReasons.TransferOutsideSkipClass);
    }
}
