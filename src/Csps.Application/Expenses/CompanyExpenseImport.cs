using Csps.Domain.Common;

namespace Csps.Application.Expenses;

/// <summary>One legacy company expense for <see cref="ImportCompanyExpensesHandler"/>.</summary>
/// <param name="LegacyId">The row's id in the old system; the key that makes a re-run safe.</param>
/// <param name="Date">The day the money was spent.</param>
/// <param name="CategoryId">The category.</param>
/// <param name="Description">What it was for.</param>
/// <param name="Amount">The amount in pesos.</param>
/// <param name="PaidByUserId">The payer.</param>
/// <param name="Notes">Optional notes.</param>
/// <param name="Attribution">The legacy creator, updater and times.</param>
public sealed record CompanyExpenseImport(
    int LegacyId,
    DateOnly Date,
    Guid CategoryId,
    string Description,
    decimal Amount,
    Guid PaidByUserId,
    string? Notes,
    ImportedAttribution Attribution);

/// <summary>What one import batch did.</summary>
/// <param name="Saved">How many rows were new and saved.</param>
/// <param name="Skipped">How many rows were left alone because their legacy id was already stored.</param>
public sealed record CompanyExpenseImportResult(int Saved, int Skipped);
