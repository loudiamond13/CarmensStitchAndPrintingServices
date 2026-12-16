using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Expenses;

namespace Csps.Application.Expenses;

/// <summary>
/// Use case: migration tooling imports a batch of legacy company expenses (MIG-04, MIG-10). There is no HTTP route and the server
/// does not register it. A legacy id that is already stored, including one staff soft-deleted since, is skipped and never created
/// again (16 D-05). Every other row is built by <see cref="CompanyExpense.Import"/> first, so a rule failure saves nothing; the rows
/// then save in one transaction, so a failed save keeps none of them (16 D-04). Category, payer and stamp user ids are not checked
/// here: an unknown one fails the save and the whole batch with it. An import is tooling, not a staff change, so it writes no audit
/// entry (16 D-29).
/// </summary>
public sealed class ImportCompanyExpensesHandler(ICompanyExpenses expenses, IBusinessCalendar calendar, IUnitOfWork unitOfWork)
{
    private const string LegacyIdField = "legacyId";

    /// <summary>Imports the batch.</summary>
    /// <param name="batch">The legacy expenses; each legacy id may appear once.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>How many rows were saved and skipped, or the first validation failure; a repeated legacy id in the batch is a 400.</returns>
    public async Task<Result<CompanyExpenseImportResult>> HandleAsync(IReadOnlyList<CompanyExpenseImport> batch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);

        if (batch.Count == 0)
        {
            return Result.Success(new CompanyExpenseImportResult(0, 0));
        }

        var repeated = FindRepeatedLegacyId(batch);
        if (repeated is not null)
        {
            return Result.Failure<CompanyExpenseImportResult>(repeated);
        }

        var clock = await calendar.GetClockAsync(cancellationToken).ConfigureAwait(false);
        return await unitOfWork.InTransactionAsync(
            async token =>
            {
                var present = await expenses.FindPresentLegacyIdsAsync([.. batch.Select(static row => row.LegacyId)], token).ConfigureAwait(false);
                var built = new List<CompanyExpense>(batch.Count);
                foreach (var row in batch.Where(row => !present.Contains(row.LegacyId)))
                {
                    var imported = CompanyExpense.Import(
                        row.LegacyId, row.Date, row.CategoryId, row.Description, row.Amount, row.PaidByUserId, row.Notes, row.Attribution, clock.UtcNow);
                    if (imported.IsFailure)
                    {
                        return Result.Failure<CompanyExpenseImportResult>(imported.Error);
                    }

                    built.Add(imported.Value);
                }

                foreach (var expense in built)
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
