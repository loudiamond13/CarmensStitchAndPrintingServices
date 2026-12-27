namespace Csps.LegacyMigration;

/// <summary>The fixed steps of a run, in the order they happen.</summary>
internal enum RunStep
{
    /// <summary>Before anything is read.</summary>
    Starting,

    /// <summary>Checking the backup file and the restore against the receipt.</summary>
    CheckingBackup,

    /// <summary>Reading the legacy restore.</summary>
    ReadingLegacy,

    /// <summary>Reading the people of the target.</summary>
    ReadingPeople,

    /// <summary>Checking every row before any write.</summary>
    CheckingRows,

    /// <summary>Making sure the Garments product type is there.</summary>
    PreparingGarments,

    /// <summary>Saving the orders.</summary>
    SavingOrders,

    /// <summary>Saving the company expenses.</summary>
    SavingCompanyExpenses,

    /// <summary>Saving the money transfers.</summary>
    SavingTransfers,

    /// <summary>The run is done.</summary>
    Finished,

    /// <summary>Reading both databases and comparing them in a reconcile.</summary>
    Reconciling,
}

/// <summary>
/// Where a run is, so a failed or cancelled run can say so: a fixed step name, the last legacy record it reached and how many it saved.
/// It holds names of steps, ids and counts only.
/// </summary>
internal sealed class RunProgress
{
    /// <summary>Gets the step the run is in.</summary>
    public RunStep Step { get; private set; } = RunStep.Starting;

    /// <summary>Gets the table of the last legacy record the run reached, or null before any.</summary>
    public string? LastEntity { get; private set; }

    /// <summary>Gets the legacy id of the last record the run reached.</summary>
    public int? LastLegacyId { get; private set; }

    /// <summary>Gets how many orders the run saved so far.</summary>
    public int OrdersSaved { get; private set; }

    /// <summary>Gets how many company expenses the run saved so far.</summary>
    public int CompanyExpensesSaved { get; private set; }

    /// <summary>Gets how many money transfers the run saved so far.</summary>
    public int TransfersSaved { get; private set; }

    /// <summary>Gets the fixed plain-English name of a step.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The name used in the run log.</returns>
    public static string NameOf(RunStep step) => step switch
    {
        RunStep.Starting => "starting",
        RunStep.CheckingBackup => "checking the backup and the restore",
        RunStep.ReadingLegacy => "reading the legacy restore",
        RunStep.ReadingPeople => "reading the people of the target",
        RunStep.CheckingRows => "checking every row",
        RunStep.PreparingGarments => "preparing the Garments product type",
        RunStep.SavingOrders => "saving orders",
        RunStep.SavingCompanyExpenses => "saving company expenses",
        RunStep.SavingTransfers => "saving money transfers",
        RunStep.Reconciling => "reconciling the two databases",
        _ => "finished",
    };

    /// <summary>Moves the run to a step.</summary>
    /// <param name="step">The step the run enters.</param>
    public void Enter(RunStep step) => Step = step;

    /// <summary>Notes the legacy record the run is about to work on.</summary>
    /// <param name="entity">The legacy table.</param>
    /// <param name="legacyId">The legacy id.</param>
    public void Reach(string entity, int legacyId)
    {
        LastEntity = entity;
        LastLegacyId = legacyId;
    }

    /// <summary>Adds orders that were saved.</summary>
    /// <param name="count">How many.</param>
    public void OrdersWereSaved(int count) => OrdersSaved += count;

    /// <summary>Adds company expenses that were saved.</summary>
    /// <param name="count">How many.</param>
    public void CompanyExpensesWereSaved(int count) => CompanyExpensesSaved += count;

    /// <summary>Adds money transfers that were saved.</summary>
    /// <param name="count">How many.</param>
    public void TransfersWereSaved(int count) => TransfersSaved += count;
}
