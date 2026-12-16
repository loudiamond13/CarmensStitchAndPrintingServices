namespace Csps.Domain.Common;

/// <summary>
/// Who created and last changed a legacy record, and when (MIG-10). Every imported record has a creator, so the creator is never
/// null: the mapping uses the legacy holder when the old system names nobody. An updater comes with the time it updated.
/// </summary>
/// <param name="CreatedById">The user who created the record.</param>
/// <param name="CreatedAtUtc">When the record was created.</param>
/// <param name="UpdatedById">The user who last changed it; null when nobody did.</param>
/// <param name="UpdatedAtUtc">When it was last changed; required when <paramref name="UpdatedById"/> is set.</param>
public sealed record ImportedAttribution(Guid CreatedById, DateTimeOffset CreatedAtUtc, Guid? UpdatedById, DateTimeOffset? UpdatedAtUtc)
{
    /// <summary>The machine code of an attribution that breaks a rule.</summary>
    public const string InvalidCode = "import.invalid-attribution";

    /// <summary>The field name of the creator.</summary>
    public const string CreatedByField = "createdById";

    /// <summary>The field name of the update time.</summary>
    public const string UpdatedAtField = "updatedAtUtc";

    /// <summary>The message for a missing creator.</summary>
    public const string CreatorRequired = "Every imported record needs a creator.";

    /// <summary>The message for an updater with no update time.</summary>
    public const string UpdateTimeRequired = "An imported update needs the time it was made.";

    /// <summary>Checks that the attribution has a creator and that an updater comes with its time.</summary>
    /// <param name="attribution">The attribution to check.</param>
    /// <returns>Success, or a validation error naming the first broken field.</returns>
    internal static Result Check(ImportedAttribution attribution)
    {
        ArgumentNullException.ThrowIfNull(attribution);

        if (attribution.CreatedById == Guid.Empty)
        {
            return Reject(CreatedByField, CreatorRequired);
        }

        if (attribution.UpdatedById is not null && attribution.UpdatedAtUtc is null)
        {
            return Reject(UpdatedAtField, UpdateTimeRequired);
        }

        return Result.Success();
    }

    private static Result Reject(string field, string message) =>
        Result.Failure(Error.Validation(
            InvalidCode,
            "Check the import stamps.",
            new Dictionary<string, string[]> { [field] = [message] }));
}
