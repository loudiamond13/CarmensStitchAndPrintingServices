using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;

namespace Csps.Application.Expenses;

/// <summary>
/// Use case: migration tooling imports a batch of legacy company expenses (MIG-04, MIG-10). There is no HTTP route and the server
/// does not register it. A legacy id that is already stored, including one staff soft-deleted since, is skipped and never created
/// again (16 D-05). Every other row is built by <see cref="CompanyExpense.Import"/> first. Then the category, the payer and the
/// stamp creator and updater of those rows must exist (a retired category or a person who left still counts; the Legacy holder is
/// never looked up). Every bad row comes back together in one 400, each key carrying the row index and each message the legacy id,
/// and nothing is added. Each good row is added once and all of them save in one save and one transaction, so a failed save keeps
/// none of them (16 D-04), and no row is saved again as an edit. An import is
/// tooling, not a staff change, so it writes no audit entry (16 D-29).
/// </summary>
public sealed class ImportCompanyExpensesHandler(
    ICompanyExpenses expenses,
    IExpenseCategories categories,
    IStaffDirectory staff,
    IBusinessCalendar calendar,
    IUnitOfWork unitOfWork)
{
    private const string LegacyIdField = "legacyId";
    private const string RowPrefix = "Legacy expense ";
    private const string EmptyRow = "This row is empty.";

    /// <summary>Imports the batch.</summary>
    /// <param name="batch">The legacy expenses; each legacy id may appear once.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>
    /// How many rows were saved and skipped, or a 400 listing every bad row; an empty row and a repeated legacy id in the batch are
    /// also a 400.
    /// </returns>
    public async Task<Result<CompanyExpenseImportResult>> HandleAsync(IReadOnlyList<CompanyExpenseImport> batch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);

        if (batch.Count == 0)
        {
            return Result.Success(new CompanyExpenseImportResult(0, 0));
        }

        var refused = FindEmptyRows(batch) ?? FindRepeatedLegacyId(batch);
        if (refused is not null)
        {
            return Result.Failure<CompanyExpenseImportResult>(refused);
        }

        var clock = await calendar.GetClockAsync(cancellationToken).ConfigureAwait(false);
        return await unitOfWork.InTransactionAsync(
            async token =>
            {
                var present = await expenses.FindPresentLegacyIdsAsync([.. batch.Select(static row => row.LegacyId)], token).ConfigureAwait(false);
                var failures = new Dictionary<string, string[]>();
                var built = new List<(int Index, CompanyExpenseImport Row, CompanyExpense Expense)>(batch.Count);
                for (var index = 0; index < batch.Count; index++)
                {
                    var row = batch[index];
                    if (present.Contains(row.LegacyId))
                    {
                        continue;
                    }

                    var imported = CompanyExpense.Import(
                        row.LegacyId, row.Date, row.CategoryId, row.Description, row.Amount, row.PaidByUserId, row.Notes, row.Attribution, clock.UtcNow);
                    if (imported.IsFailure)
                    {
                        AddRuleFailures(failures, index, row.LegacyId, imported.Error);
                        continue;
                    }

                    built.Add((index, row, imported.Value));
                }

                await AddReferenceFailuresAsync(built, failures, token).ConfigureAwait(false);
                if (failures.Count > 0)
                {
                    return Result.Failure<CompanyExpenseImportResult>(Error.Validation(ExpenseErrors.ValidationCode, ExpenseErrors.ValidationMessage, failures));
                }

                foreach (var (_, _, expense) in built)
                {
                    expenses.Add(expense);
                }

                if (built.Count > 0)
                {
                    await unitOfWork.SaveChangesAsync(token).ConfigureAwait(false);
                }

                return Result.Success(new CompanyExpenseImportResult(built.Count, batch.Count - built.Count));
            },
            cancellationToken).ConfigureAwait(false);
    }

    private static string Describe(int legacyId, string message) => $"{RowPrefix}{legacyId}: {message}";

    // Every rule failure of CompanyExpense.Import names its field.
    private static void AddRuleFailures(Dictionary<string, string[]> failures, int index, int legacyId, Error error)
    {
        foreach (var (field, messages) in error.FieldErrors ?? throw new InvalidOperationException("CompanyExpense.Import returned an error with no field."))
        {
            failures[$"[{index}].{field}"] = [.. messages.Select(message => Describe(legacyId, message))];
        }
    }

    // One lookup serves every use of an id. The Legacy holder is never asked: the directory treats it as unknown on purpose (D-37).
    private async Task AddReferenceFailuresAsync(
        List<(int Index, CompanyExpenseImport Row, CompanyExpense Expense)> built,
        Dictionary<string, string[]> failures,
        CancellationToken cancellationToken)
    {
        var knownCategories = new Dictionary<Guid, bool>();
        var knownPeople = new Dictionary<Guid, bool>();
        foreach (var (index, row, _) in built)
        {
            if (!await CategoryExistsAsync(row.CategoryId, knownCategories, cancellationToken).ConfigureAwait(false))
            {
                failures[$"[{index}].{ExpenseRules.CategoryField}"] = [Describe(row.LegacyId, ExpenseRules.CategoryRequired)];
            }

            if (!await PersonExistsAsync(row.PaidByUserId, knownPeople, cancellationToken).ConfigureAwait(false))
            {
                failures[$"[{index}].{ExpenseRules.PaidByField}"] = [Describe(row.LegacyId, ExpenseRules.PaidByRequired)];
            }

            if (!await PersonExistsAsync(row.Attribution.CreatedById, knownPeople, cancellationToken).ConfigureAwait(false))
            {
                failures[$"[{index}].{ImportedAttribution.CreatedByField}"] = [Describe(row.LegacyId, ImportedAttribution.PersonNotFound)];
            }

            if (row.Attribution.UpdatedById is { } updater && !await PersonExistsAsync(updater, knownPeople, cancellationToken).ConfigureAwait(false))
            {
                failures[$"[{index}].{ImportedAttribution.UpdatedByField}"] = [Describe(row.LegacyId, ImportedAttribution.PersonNotFound)];
            }
        }
    }

    private async Task<bool> CategoryExistsAsync(Guid id, Dictionary<Guid, bool> known, CancellationToken cancellationToken)
    {
        if (!known.TryGetValue(id, out var exists))
        {
            exists = await categories.GetStateAsync(id, cancellationToken).ConfigureAwait(false) is not null;
            known[id] = exists;
        }

        return exists;
    }

    private async Task<bool> PersonExistsAsync(Guid id, Dictionary<Guid, bool> known, CancellationToken cancellationToken)
    {
        if (id == LegacyHolder.Id)
        {
            return true;
        }

        if (!known.TryGetValue(id, out var exists))
        {
            exists = await staff.GetStaffStateAsync(id, cancellationToken).ConfigureAwait(false) is not null;
            known[id] = exists;
        }

        return exists;
    }

    private static Error? FindEmptyRows(IReadOnlyList<CompanyExpenseImport> batch)
    {
        var empty = new Dictionary<string, string[]>();
        for (var index = 0; index < batch.Count; index++)
        {
            if (batch[index] is null)
            {
                empty[$"[{index}]"] = [EmptyRow];
            }
        }

        return empty.Count == 0 ? null : Error.Validation(ExpenseErrors.ValidationCode, ExpenseErrors.ValidationMessage, empty);
    }

    private static Error? FindRepeatedLegacyId(IReadOnlyList<CompanyExpenseImport> batch)
    {
        var seen = new HashSet<int>();
        for (var index = 0; index < batch.Count; index++)
        {
            if (!seen.Add(batch[index].LegacyId))
            {
                return Error.Validation(
                    ExpenseErrors.ValidationCode,
                    ExpenseErrors.ValidationMessage,
                    new Dictionary<string, string[]> { [$"[{index}].{LegacyIdField}"] = [$"Legacy id {batch[index].LegacyId} appears more than once in the batch."] });
            }
        }

        return null;
    }
}
