namespace Csps.Domain.Common;

/// <summary>
/// Who created and last changed a legacy record, and when (MIG-10). Every imported record has a creator, so the creator is never
/// null: the mapping uses the legacy holder when the old system names nobody. An updater and an update time always come together,
/// and the update is never earlier than the creation.
/// </summary>
/// <param name="CreatedById">The user who created the record.</param>
/// <param name="CreatedAtUtc">When the record was created.</param>
/// <param name="UpdatedById">The user who last changed it; null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed; set exactly when <paramref name="UpdatedById"/> is set, and not before <paramref name="CreatedAtUtc"/>.</param>
public sealed record ImportedAttribution(Guid CreatedById, DateTimeOffset CreatedAtUtc, Guid? UpdatedById, DateTimeOffset? UpdatedAtUtc)
{
    /// <summary>The machine code of an attribution that breaks a rule.</summary>
    public const string InvalidCode = "import.invalid-attribution";

    /// <summary>The field name of the creator.</summary>
    public const string CreatedByField = "createdById";

    /// <summary>The field name of the created time.</summary>
    public const string CreatedAtField = "createdAtUtc";

    /// <summary>The field name of the updater.</summary>
    public const string UpdatedByField = "updatedById";

    /// <summary>The field name of the update time.</summary>
    public const string UpdatedAtField = "updatedAtUtc";

    /// <summary>The message for a missing creator.</summary>
    public const string CreatorRequired = "Every imported record needs a creator.";

    /// <summary>The message for an updater with no update time.</summary>
    public const string UpdateTimeRequired = "An imported update needs the time it was made.";

    /// <summary>The message for a default created time.</summary>
    public const string CreatedAtRequired = "An imported record needs the time it was created.";

    /// <summary>The message for an update time with no updater, or an all-zero updater.</summary>
    public const string UpdaterRequired = "An imported update needs the person who made it.";

    /// <summary>The message for an update earlier than the creation.</summary>
    public const string UpdateBeforeCreation = "An imported update can't be earlier than the record's creation.";

    /// <summary>The message for a creator or updater that matches no user row.</summary>
    public const string PersonNotFound = "This person has no CSPS account.";

    /// <summary>Checks the creator, the created time, that an updater and its time come together, and that the update is not before the creation.</summary>
    /// <param name="attribution">The attribution to check.</param>
    /// <returns>Success, or a validation error naming the first broken field.</returns>
    internal static Result Check(ImportedAttribution attribution)
    {
        ArgumentNullException.ThrowIfNull(attribution);

        if (attribution.CreatedById == Guid.Empty)
        {
            return Reject(CreatedByField, CreatorRequired);
        }

        if (attribution.CreatedAtUtc == default)
        {
            return Reject(CreatedAtField, CreatedAtRequired);
        }

        if (attribution.UpdatedById is not null && attribution.UpdatedAtUtc is null)
        {
            return Reject(UpdatedAtField, UpdateTimeRequired);
        }

        // A missing updater reads as Guid.Empty, so one comparison refuses both null and all-zero.
        if (attribution.UpdatedAtUtc is not null && attribution.UpdatedById.GetValueOrDefault() == Guid.Empty)
        {
            return Reject(UpdatedByField, UpdaterRequired);
        }

        if (attribution.UpdatedAtUtc < attribution.CreatedAtUtc)
        {
            return Reject(UpdatedAtField, UpdateBeforeCreation);
        }

        return Result.Success();
    }

    private static Result Reject(string field, string message) =>
        Result.Failure(Error.Validation(
            InvalidCode,
            "Check the import stamps.",
            new Dictionary<string, string[]> { [field] = [message] }));
}
