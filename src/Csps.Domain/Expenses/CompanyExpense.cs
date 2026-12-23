using Csps.Domain.Common;

namespace Csps.Domain.Expenses;

/// <summary>
/// One company expense (CEXP-02): something the shop paid for, who paid it and which category it belongs to. The amount is
/// money in whole centavos (<c>decimal(18,2)</c>), never a float. The row is soft-deleted rather than removed (D-01), and
/// the attribution members are set only by the database layer from the token and the clock (SEC-08), except on a row made by
/// <see cref="Import"/>, which carries the legacy stamps and the legacy id (MIG-03, MIG-10).
/// </summary>
public sealed class CompanyExpense : IAttributedRecord, IImportStamped
{
    private const string LegacyIdField = "legacyId";
    private const string LegacyIdInvalid = "The legacy id must be 1 or more.";

    // Set only by Import; never stored.
    private bool _carriesImportStamp;

    // Used by EF Core (constructor binding) and by Create.
    private CompanyExpense(Guid id, DateOnly expenseDate, Guid categoryId, string description, decimal amount, Guid paidByUserId, string? notes)
    {
        Id = id;
        ExpenseDate = expenseDate;
        CategoryId = categoryId;
        Description = description;
        Amount = amount;
        PaidByUserId = paidByUserId;
        Notes = notes;
        RowVersion = [];
    }

    /// <summary>Primary key, a version 7 id made by the domain.</summary>
    public Guid Id { get; private set; }

    /// <summary>The day the money was spent, in the business calendar.</summary>
    public DateOnly ExpenseDate { get; private set; }

    /// <summary>The category (D-08).</summary>
    public Guid CategoryId { get; private set; }

    /// <summary>What the expense was for, trimmed.</summary>
    public string Description { get; private set; }

    /// <summary>The amount in pesos, more than zero and at most <see cref="ExpenseRules.AmountMax"/>.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The staff member whose money paid for it (D-17).</summary>
    public Guid PaidByUserId { get; private set; }

    /// <summary>Optional notes, trimmed; null when empty (D-19).</summary>
    public string? Notes { get; private set; }

    /// <inheritdoc />
    public Guid? CreatedById { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <inheritdoc />
    public Guid? UpdatedById { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    /// <summary>The id of the row in the old system; null for a staff-made expense. Set only by <see cref="Import"/>.</summary>
    public int? LegacyId { get; private set; }

    /// <inheritdoc />
    public bool CarriesImportStamp => _carriesImportStamp;

    /// <summary>When the expense was soft-deleted; null while it counts (D-01).</summary>
    public DateTimeOffset? DeletedAtUtc { get; private set; }

    /// <summary>Who soft-deleted it; null while it counts.</summary>
    public Guid? DeletedById { get; private set; }

    /// <summary>The row version a save must match (409 on a conflict).</summary>
    public byte[] RowVersion { get; private set; }

    /// <summary>True once the expense is soft-deleted.</summary>
    public bool IsDeleted => DeletedAtUtc is not null;

    /// <summary>Records a new expense, checking every field rule again so no caller can skip one.</summary>
    /// <param name="date">The day the money was spent; any past day, up to thirty days after <paramref name="today"/>.</param>
    /// <param name="categoryId">The category.</param>
    /// <param name="description">What it was for; required after trimming, at most 200 characters.</param>
    /// <param name="amount">The amount; more than 0.00, at most 1,000,000.00, at most two decimal places.</param>
    /// <param name="paidByUserId">The payer.</param>
    /// <param name="notes">Optional notes; empty means none, at most 1,000 characters.</param>
    /// <param name="today">The business today.</param>
    /// <param name="now">The current instant, which makes the key.</param>
    /// <returns>The new, unsaved expense, or a validation error naming the first broken field.</returns>
    public static Result<CompanyExpense> Create(
        DateOnly date,
        Guid categoryId,
        string description,
        decimal amount,
        Guid paidByUserId,
        string? notes,
        DateOnly today,
        DateTimeOffset now)
    {
        var checkedFields = CheckFields(date, categoryId, description, amount, paidByUserId, notes, today, stored: null, limitDate: true);
        if (checkedFields.IsFailure)
        {
            return Result.Failure<CompanyExpense>(checkedFields.Error);
        }

        return Result.Success(new CompanyExpense(
            Guid.CreateVersion7(now),
            date,
            categoryId,
            checkedFields.Value.Description,
            amount,
            paidByUserId,
            checkedFields.Value.Notes));
    }

    /// <summary>
    /// Records an expense from the old system (MIG-03). Every rule of <see cref="Create"/> applies except the future-date limit,
    /// because an old row may be dated far ahead. Text over a limit is refused, never cut (D-02). The legacy id and the four
    /// legacy stamp values are carried, and the row is marked so the stamp seam keeps them.
    /// </summary>
    /// <param name="legacyId">The row's id in the old system; 1 or more.</param>
    /// <param name="date">The day the money was spent.</param>
    /// <param name="categoryId">The category.</param>
    /// <param name="description">What it was for; required after trimming, at most 200 characters.</param>
    /// <param name="amount">The amount; more than 0.00, at most 1,000,000.00, at most two decimal places.</param>
    /// <param name="paidByUserId">The payer.</param>
    /// <param name="notes">Optional notes; empty means none, at most 1,000 characters.</param>
    /// <param name="attribution">The legacy creator, updater and times.</param>
    /// <param name="now">The current instant, which makes the key.</param>
    /// <returns>The new, unsaved expense, or a validation error naming the first broken field.</returns>
    public static Result<CompanyExpense> Import(
        int legacyId,
        DateOnly date,
        Guid categoryId,
        string description,
        decimal amount,
        Guid paidByUserId,
        string? notes,
        ImportedAttribution attribution,
        DateTimeOffset now)
    {
        if (legacyId <= 0)
        {
            return Reject<CompanyExpense>(LegacyIdField, LegacyIdInvalid);
        }

        var stamps = ImportedAttribution.Check(attribution);
        if (stamps.IsFailure)
        {
            return Result.Failure<CompanyExpense>(stamps.Error);
        }

        var checkedFields = CheckFields(date, categoryId, description, amount, paidByUserId, notes, today: default, stored: null, limitDate: false);
        if (checkedFields.IsFailure)
        {
            return Result.Failure<CompanyExpense>(checkedFields.Error);
        }

        var expense = new CompanyExpense(
            Guid.CreateVersion7(now),
            date,
            categoryId,
            checkedFields.Value.Description,
            amount,
            paidByUserId,
            checkedFields.Value.Notes)
        {
            LegacyId = legacyId,
            CreatedById = attribution.CreatedById,
            CreatedAtUtc = attribution.CreatedAtUtc.ToUniversalTime(),
            UpdatedById = attribution.UpdatedById,
            UpdatedAtUtc = attribution.UpdatedAtUtc?.ToUniversalTime(),
            _carriesImportStamp = true,
        };
        return Result.Success(expense);
    }

    /// <summary>
    /// Applies an edit, checking every field rule again as <see cref="Create"/> does, except that the amount cap and the description
    /// and notes lengths apply only to a value the edit changes, so an imported row over a limit stays editable (D-33). Only values
    /// that differ are assigned, so an identical form leaves the expense untouched. Nothing is assigned when a rule fails.
    /// </summary>
    /// <param name="date">The day the money was spent.</param>
    /// <param name="categoryId">The category.</param>
    /// <param name="description">What it was for.</param>
    /// <param name="amount">The amount.</param>
    /// <param name="paidByUserId">The payer.</param>
    /// <param name="notes">Optional notes; empty means none.</param>
    /// <param name="today">The business today.</param>
    /// <returns>What changed, with old and new values, or a validation error naming the first broken field.</returns>
    public Result<ExpenseChanges> Update(
        DateOnly date,
        Guid categoryId,
        string description,
        decimal amount,
        Guid paidByUserId,
        string? notes,
        DateOnly today)
    {
        var checkedFields = CheckFields(date, categoryId, description, amount, paidByUserId, notes, today, stored: this, limitDate: true);
        if (checkedFields.IsFailure)
        {
            return Result.Failure<ExpenseChanges>(checkedFields.Error);
        }

        var (newDescription, newNotes) = checkedFields.Value;
        var changes = new ExpenseChanges(
            amount == Amount ? null : new ValueChange<decimal>(Amount, amount),
            date == ExpenseDate ? null : new ValueChange<DateOnly>(ExpenseDate, date),
            categoryId == CategoryId ? null : new ValueChange<Guid>(CategoryId, categoryId),
            paidByUserId == PaidByUserId ? null : new ValueChange<Guid>(PaidByUserId, paidByUserId),
            !string.Equals(newDescription, Description, StringComparison.Ordinal),
            !string.Equals(newNotes, Notes, StringComparison.Ordinal));

        Amount = amount;
        ExpenseDate = date;
        CategoryId = categoryId;
        PaidByUserId = paidByUserId;
        Description = newDescription;
        Notes = newNotes;
        return Result.Success(changes);
    }

    /// <summary>Soft-deletes the expense so it stops counting anywhere (D-01). A second call changes nothing.</summary>
    /// <param name="by">The Manager who deleted it.</param>
    /// <param name="now">The current instant.</param>
    /// <returns>True when it was deleted now; false when it was already deleted.</returns>
    public bool SoftDelete(Guid by, DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return false;
        }

        DeletedAtUtc = now;
        DeletedById = by;
        return true;
    }

    /// <summary>Clears the delete marker so the expense counts again (D-03).</summary>
    /// <returns>True when it was restored now; false when it was not deleted.</returns>
    public bool Restore()
    {
        if (!IsDeleted)
        {
            return false;
        }

        DeletedAtUtc = null;
        DeletedById = null;
        return true;
    }

    // The stored expense is null on Create. On an edit, a limit is skipped for a value equal to the stored one (D-33).
    private static Result<CheckedFields> CheckFields(
        DateOnly date,
        Guid categoryId,
        string description,
        decimal amount,
        Guid paidByUserId,
        string? notes,
        DateOnly today,
        CompanyExpense? stored,
        bool limitDate)
    {
        ArgumentNullException.ThrowIfNull(description);

        if (limitDate && date > ExpenseRules.Latest(today))
        {
            return Reject(ExpenseRules.DateField, ExpenseRules.DateTooFar(ExpenseRules.Latest(today)));
        }

        if (categoryId == Guid.Empty)
        {
            return Reject(ExpenseRules.CategoryField, ExpenseRules.CategoryRequired);
        }

        var trimmedDescription = description.Trim();
        if (trimmedDescription.Length == 0)
        {
            return Reject(ExpenseRules.DescriptionField, ExpenseRules.DescriptionRequired);
        }

        if (trimmedDescription.Length > ExpenseRules.DescriptionMaxLength
            && !string.Equals(trimmedDescription, stored?.Description, StringComparison.Ordinal))
        {
            return Reject(ExpenseRules.DescriptionField, ExpenseRules.DescriptionTooLong);
        }

        if (amount <= 0m)
        {
            return Reject(ExpenseRules.AmountField, ExpenseRules.AmountTooSmall);
        }

        if (amount > ExpenseRules.AmountMax && amount != stored?.Amount)
        {
            return Reject(ExpenseRules.AmountField, ExpenseRules.AmountTooLarge);
        }

        if (!ExpenseRules.HasValidScale(amount))
        {
            return Reject(ExpenseRules.AmountField, ExpenseRules.AmountDecimals);
        }

        if (paidByUserId == Guid.Empty)
        {
            return Reject(ExpenseRules.PaidByField, ExpenseRules.PaidByRequired);
        }

        var trimmedNotes = notes?.Trim();
        if (trimmedNotes is { Length: > ExpenseRules.NotesMaxLength } && !string.Equals(trimmedNotes, stored?.Notes, StringComparison.Ordinal))
        {
            return Reject(ExpenseRules.NotesField, ExpenseRules.NotesTooLong);
        }

        return Result.Success(new CheckedFields(trimmedDescription, string.IsNullOrEmpty(trimmedNotes) ? null : trimmedNotes));
    }

    private static Result<CheckedFields> Reject(string field, string message) => Reject<CheckedFields>(field, message);

    private static Result<T> Reject<T>(string field, string message) =>
        Result.Failure<T>(Error.Validation(
            ExpenseRules.InvalidCode,
            ExpenseRules.InvalidMessage,
            new Dictionary<string, string[]> { [field] = [message] }));

    private readonly record struct CheckedFields(string Description, string? Notes);
}
