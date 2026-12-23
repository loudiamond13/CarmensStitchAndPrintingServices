using Csps.Application.Users;
using Csps.Domain.Identity;

namespace Csps.Infrastructure.Identity;

/// <summary>Names the recorder, last changer or actor of a record for the API.</summary>
internal static class ActorRefs
{
    /// <summary>
    /// A reference to the person who recorded, changed or acted. The hidden Legacy holder reads "Legacy import" here, because it
    /// stands for an unknown creator. Money fields (Received by, Paid by, Refunded by, Deleted by) never use this and keep the holder's own name.
    /// </summary>
    /// <param name="id">The person's id, or null when none is stored.</param>
    /// <param name="firstName">The first name from the joined user row, or null when there is no row.</param>
    /// <param name="lastName">The last name from the joined user row.</param>
    /// <param name="former">Whether the person has been removed.</param>
    /// <returns>The reference, or null when there is no id or no user row.</returns>
    public static ActorRef? Named(Guid? id, string? firstName, string? lastName, bool former) =>
        id is { } known && firstName is not null
            ? new ActorRef(known, known == LegacyHolder.Id ? LegacyHolder.ImportDisplayName : $"{firstName} {lastName}", known != LegacyHolder.Id && former)
            : null;
}
