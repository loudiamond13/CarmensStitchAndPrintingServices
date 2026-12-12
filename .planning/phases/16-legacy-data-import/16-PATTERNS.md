# Phase 16: Legacy Data Import - Pattern Map

*Created: 2026-12-12T16:40:00-06:00 · Updated: 2026-12-12T16:40:00-06:00*

**Mapped:** 2026-12-12
**Files analyzed:** 30 (new or modified)
**Analogs found:** 28 / 30

Scope: one additive migration, the P1 to P5, P7 and P8 code, the P2 stamp seam, a shared legacy library, the new `tools/Csps.LegacyMigration` tool, a reconciliation checker and a rehearsal script. Every analog below is git-tracked (checked with `git ls-files`). No server name, connection string, local user path or customer value appears here.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `src/Csps.Domain/Expenses/CompanyExpense.cs` (modify: `LegacyId`, `Import`) | model / factory | transform | itself `Create` (lines 80-104) + `Order.Import` (`Order.cs` 362+) | exact |
| `src/Csps.Domain/Money/MoneyTransfer.cs` (modify: `Import`, not called) | model / factory | transform | `CompanyExpense.Create` + `Order.Import` | role-match |
| `src/Csps.Domain/Orders/OrderImportSnapshot.cs` (modify: P3 attribution lists) | model (record) | transform | itself (lines 1-30) | exact |
| `src/Csps.Domain/Orders/OrderImportChecks.cs` (modify: count mismatch check) | validator | transform | itself | exact |
| `src/Csps.Domain/Common/ImportedAttribution.cs` + `IImportStamped` (new) | value object / marker | transform | `IAttributedRecord` in `Csps.Domain.Common` | role-match |
| `src/Csps.Domain/Auditing/AuditActions.cs` (modify: D-29 code) | config (catalog) | static | itself line 67 and catalog line 555 | exact |
| `src/Csps.Application/Ports/IImportStampScope.cs` (new) | port | request-response | `src/Csps.Application/Ports/ICurrentActor.cs` | exact |
| `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs` (new) | handler | batch write | `src/Csps.Application/Orders/ImportOrderHandler.cs` | exact |
| `src/Csps.Application/Audit/AuditChangeLines.cs` (modify, P1) | utility | transform | itself lines 446 and 518 | exact |
| `src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs` (modify, P2) | interceptor | event-driven (save) | itself | exact |
| `src/Csps.Infrastructure/DependencyInjection.cs` (modify: default scope) | config (DI) | n/a | itself lines 142-147 | exact |
| `src/Csps.Infrastructure/Persistence/Configurations/CompanyExpenseConfiguration.cs` (modify) | EF config | schema | itself + `GalleryEntryConfiguration.cs` line 44 | exact |
| `src/Csps.Infrastructure/Persistence/Migrations/<ts>_AddCompanyExpenseLegacyId.cs` (new, generated) | migration | schema | `20261124001102_AddQuoteRequestOrderLink.cs` | exact |
| `src/Csps.Infrastructure/Orders/OrderReader.cs` + `Expenses/CompanyExpenseReader.cs` (modify, P5) | read model | request-response | themselves (`ActorRef` build) | exact |
| `tools/Csps.Legacy.Shared/**` (new, moved code) | library | read-only | `tools/Csps.LegacyFitCheck/{Source,Mapping}` | exact (move) |
| `tools/Csps.LegacyMigration/Program.cs` (new) | entry / CLI | request-response | `tools/Csps.LegacyFitCheck/Program.cs` + `tools/Csps.BootstrapManager/Program.cs` | exact |
| `tools/Csps.LegacyMigration/Targets/MigrationTargetGuard.cs` (new) | guard | request-response | `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs` | exact |
| `tools/Csps.LegacyMigration/Targets/RehearsalDatabase.cs` (new) | service | DB admin via EF | `tools/Csps.LegacyFitCheck/Trial/TrialDatabase.cs` | exact |
| `tools/Csps.LegacyMigration/Running/OrderImport*.cs`, `CompanyExpense*.cs` (new) | orchestrator | batch write | `tools/Csps.LegacyFitCheck/Trial/TrialImport.cs` | exact |
| `tools/Csps.LegacyMigration/Planning/ImportPlan.cs` (new) | service | transform | `FitCheckRunner` probe loop (15-PATTERNS, `TotalsComparer`/`OrderRuleProbe`) | role-match |
| `tools/Csps.LegacyMigration/Reconciliation/*` (new) | service + writer | read-only, file-I/O | `FitCheckRunner` + `SummaryRenderer` + `FindingsWriter` + `PrivacySelfCheck` | role-match |
| `tools/Csps.LegacyMigration/Fingerprint/BackupFingerprint.cs`, `Running/DryRunReceipt.cs` (new) | utility | file-I/O | none (BCL `SHA256.HashDataAsync`) | no analog |
| `tools/scripts/Invoke-LegacyRehearsal.ps1` (new) | ops script | batch / timed | `tools/scripts/Restore-BackupDrill.ps1`, `Restore-LegacyReceipt.ps1` | role-match |
| `tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs` (extend) | test | integration | itself | exact |
| `tests/Csps.Infrastructure.IntegrationTests/.../CompanyExpenseLegacyIdTests.cs` (new) | test | integration | `LegacyHolderMigrationTests.cs` | role-match |
| `tests/Csps.Application.UnitTests/Expenses/ImportCompanyExpensesHandlerTests.cs` (new) | test | unit | `tests/Csps.Application.UnitTests/Orders/ImportOrderHandlerTests.cs` | exact |
| `tests/Csps.Server.IntegrationTests/**/*AttributionTests.cs` (extend) | test | integration | `CompanyExpenseAttributionTests.cs` lines 15-40 | exact |
| `tests/Csps.LegacyMigration.Tests/ToolSourceRulesTests.cs` (new) | test | source scan | `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs` | exact |
| `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs` (new) | test | script text | `RestoreDrillScriptTests.cs` + `CutoverRunbookTests.cs` | exact |
| `tests/Csps.ArchitectureTests/SolutionLayoutTests.cs`, `LayerTests.cs` (modify) | test | architecture | themselves | exact |
| `tests/Csps.Domain.UnitTests/Auditing/AuditActionsTests.cs` (modify) | test | unit | itself line 502 | exact |

## Pattern Assignments

### P2 stamp seam: `RecordStampInterceptor.cs` (interceptor, save event)

**Analog:** itself. Constructor and the overwrite to change (lines 17, 46-55):
```csharp
internal sealed class RecordStampInterceptor(ICurrentActor actor, TimeProvider time) : SaveChangesInterceptor
...
var actorId = actor.UserId;
var now = time.GetUtcNow().ToUniversalTime();
foreach (var entry in context.ChangeTracker.Entries<IAttributedRecord>())
{
    switch (entry.State)
    {
        case EntityState.Added:
            entry.Property(nameof(IAttributedRecord.CreatedById)).CurrentValue = actorId;
            entry.Property(nameof(IAttributedRecord.CreatedAtUtc)).CurrentValue = now;
            break;
```
Add a third constructor parameter `IImportStampScope scope`. Before the `Added` overwrite: if `entry.Entity is IImportStamped { CarriesImportStamp: true }`, then scope active keeps the four values (Created and Updated pair), scope off throws `InvalidOperationException("An imported record was saved outside an import.")`. All other rows keep today's behavior. Update the class summary (lines 9-14) to name the seam and SEC-08 as amended by 16 D-40. Keep the existing comment style: one short line per non-obvious step.

**DI registration** (`DependencyInjection.cs` lines 142-147):
```csharp
// The one SEC-08 stamping point. The host registers its own ICurrentActor first; a plain collection (tests,
// tools) gets the no-actor default, so its writes read as System.
services.TryAddSingleton(TimeProvider.System);
services.TryAddSingleton<ICurrentActor, NoCurrentActor>();
services.TryAddSingleton<RecordStampInterceptor>();
```
Add `services.TryAddSingleton<IImportStampScope, NoImportStampScope>();` next to `NoCurrentActor`. Only `Csps.LegacyMigration` registers an active scope before `AddCspsPersistence`, the same way the server registers `HttpCurrentActor` first (`src/Csps.Server/Program.cs` line 53).

**Port** (`Csps.Application/Ports/IImportStampScope.cs`): copy the shape of `ICurrentActor.cs` in the same folder: one property, one-line XML summary.

**Tests to extend:** `tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs`. Fixture and style (lines 11-45):
```csharp
public sealed class RecordStampInterceptorTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 10, 17, 14, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValuesPresetByCodeOnANewUserAreOverwritten()
    {
        var actor = await NewUserAsync();
        var clock = new FakeTimeProvider(Now);
        await using var context = CreateContext(actor, clock);
        ...
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var row = await ReadAsync(user.Id);
        row.CreatedById.ShouldBe(actor);
        row.CreatedAtUtc.ShouldBe(Now);
    }
```
New facts, named in the same sentence style: `AnImportStampedRecordWithTheScopeOffIsRefused`, `AnImportStampedRecordWithTheScopeOnKeepsItsValues`, `AnUnstampedRecordWithTheScopeOnIsStillStampedByTheClock`. `CreateContext` gains a scope argument (default off). Keep `ValuesPresetByCodeOnANewUserAreOverwritten` green unchanged.

**Server forged-value tests** (`tests/Csps.Server.IntegrationTests/CompanyExpenses/CompanyExpenseAttributionTests.cs` lines 15-40; also `Orders/OrderAttributionTests.cs`, `Money/MoneyTransferAttributionTests.cs`):
```csharp
await using var factory = CspsApiFactory.ForDatabase(database.ConnectionString);
using var client = factory.CreateClient();
var caller = await TestSessions.StartAsync(factory, Roles.Admin);
...
body["createdById"] = other.UserId;
body["createdAtUtc"] = "1999-01-01T00:00:00Z";
...
var created = await ExpenseFixtures.CreateAsync(client, caller.AccessToken, body);
```
Add per aggregate: forged `legacyId`, `carriesImportStamp` and attribution members are ignored. Add one test that resolves `IImportStampScope` from `factory.Services` and asserts `IsActive` is false.

**Architecture test:** add to `tests/Csps.ArchitectureTests/LayerTests.cs` (ArchUnitNET, `Types().That().ResideInAssembly(ServerAssembly)` at line 34, `rule.Check(Architecture)` pattern lines 36-59): no Server type implements `IImportStampScope`, and no `*Request` type has a property of type `ImportedAttribution` or `int? LegacyId`.

---

### `CompanyExpense.cs` (model, `LegacyId` + `Import`) and `MoneyTransfer.cs` (`Import`)

**Analog:** `CompanyExpense.Create` (lines 80-104):
```csharp
public static Result<CompanyExpense> Create(
    DateOnly date, Guid categoryId, string description, decimal amount, Guid paidByUserId, string? notes,
    DateOnly today, DateTimeOffset now)
{
    var checkedFields = CheckFields(date, categoryId, description, amount, paidByUserId, notes, today, stored: null);
    if (checkedFields.IsFailure)
    {
        return Result.Failure<CompanyExpense>(checkedFields.Error);
    }

    return Result.Success(new CompanyExpense(
        Guid.CreateVersion7(now), date, categoryId, checkedFields.Value.Description, amount, paidByUserId, checkedFields.Value.Notes));
}
```
`Import(int legacyId, ..., ImportedAttribution stamp, DateOnly today, DateTimeOffset now)` reuses `CheckFields` (lines 183+) so length limits are refused, never cut (16 D-01, D-02), sets `LegacyId` (private setter, `int?`, like the other properties at lines 26-65) and applies the stamp through an internal method, then sets `CarriesImportStamp`. Relaxations follow `Order.Import(snapshot, rules, now, today)` (`Order.cs` line 362: checks via `OrderImportChecks.Check` first, then builds). Unit tests go next to `tests/Csps.Domain.UnitTests/Orders/OrderImportTests.cs` (Domain coverage 100%). `MoneyTransfer.Import` follows the same shape and is unit-tested only (16 CONTEXT, "Not asked, kept as locked").

### `OrderImportSnapshot.cs` (P3)

**Analog:** itself (lines 8-30): positional record plus `init` lists with `= []` defaults and one-line XML summaries:
```csharp
public sealed record OrderImportSnapshot(string Number, OrderDetails Details, OrderStatus Status, IReadOnlyList<NewOrderItem> Items)
{
    /// <summary>Gets the discounts; empty by default.</summary>
    public IReadOnlyList<NewOrderDiscount> Discounts { get; init; } = [];
```
Add `Attribution` and one parallel `*Attributions` list per child in the same style (RESEARCH Code Examples). `ImportedStatusChange` (line 8) already carries person and time. `OrderImportChecks` refuses a count mismatch as a structural error.

---

### Migration: `CompanyExpenses.LegacyId` (MIG-03)

**Config analog:** `CompanyExpenseConfiguration.cs` index block (lines 46-56) plus the filtered unique index in `GalleryEntryConfiguration.cs` line 44:
```csharp
builder.HasIndex(entry => entry.OrderId).IsUnique().HasFilter("[OrderId] IS NOT NULL").HasDatabaseName("UX_GalleryEntries_OrderId");
```
Add `builder.HasIndex(expense => expense.LegacyId).IsUnique().HasFilter("[LegacyId] IS NOT NULL").HasDatabaseName("UX_CompanyExpenses_LegacyId");` with a one-line comment naming MIG-03 / P6. Also `builder.Ignore(expense => expense.CarriesImportStamp)` (and the same Ignore on every import-stamped entity config).

**Migration analog:** `src/Csps.Infrastructure/Persistence/Migrations/20261124001102_AddQuoteRequestOrderLink.cs` (lines 9-33), a nullable column plus a filtered unique index:
```csharp
migrationBuilder.AddColumn<Guid>(name: "OrderId", table: "QuoteRequests", type: "uniqueidentifier", nullable: true);
migrationBuilder.CreateIndex(name: "IX_QuoteRequests_OrderId", table: "QuoteRequests", column: "OrderId", unique: true, filter: "[OrderId] IS NOT NULL");
```
Generate, never hand-write: `dotnet ef migrations add AddCompanyExpenseLegacyId --project src/Csps.Infrastructure --startup-project src/Csps.Server`. Expect `AddColumn<int>(... type: "int", nullable: true)`, no foreign key. Additive only: no drop or rename in `Up`.

**Tests:** `MigrationScriptTests.cs` covers it with no new code: `EachMigrationAppliesOnTopOfItsPredecessor` (line 20), `IdempotentScriptAppliesTwice` (line 50), `IdempotentScriptWrapsEachMigrationInItsOwnTransaction` (line 85), `ModelHasNoPendingChanges` (line 101), `ModelHasNoJsonMappings` (line 125). New `CompanyExpenseLegacyIdTests` (duplicate refused, many nulls allowed) follows `tests/Csps.Infrastructure.IntegrationTests/Persistence/LegacyHolderMigrationTests.cs` (same `CspsDatabase` class fixture as the interceptor tests).

---

### `ImportCompanyExpensesHandler.cs` (Application, batch write)

**Analog:** `src/Csps.Application/Orders/ImportOrderHandler.cs`.

Constructor injection and summary (lines 12-28): primary constructor with ports only (`IOrders`, `IOrderNumbers`, `IOrderLists`, `IStaffDirectory`, `IBusinessCalendar`, `IUnitOfWork`). Use `ICompanyExpenses`-style port, `IExpenseCategories`, `IStaffDirectory`, `IBusinessCalendar`, `IUnitOfWork`.

Core flow (lines 43-72): build in the domain, check references, then one transaction:
```csharp
var clock = await calendar.GetClockAsync(cancellationToken).ConfigureAwait(false);
var built = Order.Import(snapshot, rules, clock.UtcNow, clock.Today);
if (built.IsFailure) { return Result.Failure<Guid>(built.Error); }
var references = await CheckReferencesAsync(snapshot, rules, cancellationToken).ConfigureAwait(false);
if (!references.IsValid)
{
    return Result.Failure<Guid>(ValidationResults.ToError(references, OrderErrors.ValidationCode, OrderErrors.ValidationMessage));
}
return await unitOfWork.InTransactionAsync(async token =>
{
    if (await orders.NumberTakenAsync(order.Number, token).ConfigureAwait(false)) { return Result.Failure<Guid>(OrderErrors.NumberTaken); }
    ...
    await unitOfWork.SaveChangesAsync(token).ConfigureAwait(false);
    return Result.Success(order.Id);
}, cancellationToken).ConfigureAwait(false);
```
For a batch: skip ids already present (`LegacyId`, D-05), add the rest, one `SaveChangesAsync` per batch inside `InTransactionAsync`. Map `ConcurrencyConflictException` to Busy as at lines 88-92.

Person check (lines 180-215): the holder is never asked of the directory; `LegacyHolder.Id` is allowed only by the rules:
```csharp
if (personId == LegacyHolder.Id)
{
    if (!rules.AllowLegacyHolder) { result.Errors.Add(new ValidationFailure(path, cannotBeChosenMessage)); }
    return;
}
```
Tests: copy `tests/Csps.Application.UnitTests/Orders/ImportOrderHandlerTests.cs` (NSubstitute doubles, Application coverage at least 95%).

---

### P1: `AuditChangeLines.cs` (L number display)

**Analog:** itself, the two spots that drop an L number:
```csharp
// line 446
number = part.From is null && OrderNumber.TryParse(part.To, out _, out _) ? part.To : number;
// line 518
if (!OrderNumber.TryParse(number, out _, out _))
{
    return ParsedAuditChanges.None;
}
```
Teach both the `ORD-{yyyy}-L{digits}` form (prefer a dedicated `OrderNumber.TryParseLegacy` or an "accepts L" helper in Domain, so `OrderNumber.TryParse` for new numbers is unchanged). Tests extend `tests/Csps.Application.UnitTests/Audit/AuditChangeLinesTests.cs`.

### P5: "Legacy import" label (RESEARCH A8, resolved)

**Located:** the name resolution lives in the Infrastructure readers, not in Application. Both join `Users` on `CreatedById`/`UpdatedById` and build an `ActorRef`:

`src/Csps.Infrastructure/Orders/OrderReader.cs` joins at lines 315-317 (header), 346-348 (items), 372-374 (discounts), 398-400 (payments), 435-437 (refunds), 470-472 (order expenses). Build sites at lines 576, 592, 611, 628, 646 and 677-683:
```csharp
order.CreatedById is { } creator && header.RecorderFirst is not null
    ? new ActorRef(creator, $"{header.RecorderFirst} {header.RecorderLast}", header.RecorderFormer)
    : null,
order.CreatedAtUtc,
header.ChangerId is { } changed && header.ChangerFirst is not null
    ? new ActorRef(changed, $"{header.ChangerFirst} {header.ChangerLast}", header.ChangerFormer)
    : null,
```
`src/Csps.Infrastructure/Expenses/CompanyExpenseReader.cs` joins at lines 28-30 and 165; build sites at lines 124-130 and 199-202.

Today the holder resolves to `LegacyHolder.DisplayName` = "Legacy / unassigned" (`src/Csps.Domain/Identity/LegacyHolder.cs` line 20). P5 needs "Legacy import" on Recorded by and Last changed by only. Add one shared helper (for example `ActorRefs.Recorder(id, first, last, former)`) that returns the "Legacy import" name when `id == LegacyHolder.Id`, and call it from every build site above, so the rule lives in one place. Add the label as a `LegacyHolder` constant. Payers and receivers (`PaidByUserId`, `ReceivedByUserId`) keep "Legacy / unassigned". Server tests: next to `tests/Csps.Server.IntegrationTests/Users/LegacyHolderHiddenTests.cs`.

### D-29: `AuditActions.cs`

**Analog:** itself:
```csharp
// line 67
public const string BootstrapManagerCreated = "user.bootstrap-manager-created";
// catalog array, line 555
BootstrapManagerCreated,
```
Add one dotted code (name is the planner's choice, for example `legacy.import-completed`) and list it in the catalog. Update `tests/Csps.Domain.UnitTests/Auditing/AuditActionsTests.cs` (expected list; line 502 shows the `SelfService.ShouldNotContain` style to copy for "not self-service"). Actor is `LegacyHolder.Id` (D-30). Counts only, no amount or name.

---

### `tools/Csps.LegacyMigration/Program.cs` (entry, verbs + hidden prompt)

**Analog 1:** `tools/Csps.LegacyFitCheck/Program.cs` (lines 10-50): exit-code constants, usage check before anything else, fixed-verb `switch`, repo root lookup:
```csharp
public const int Succeeded = 0;
public const int Failed = 1;
public const int Refused = 2;
public const int UsageError = 64;
...
if (!Accepts(args))
{
    await error.WriteLineAsync("Usage: ...").ConfigureAwait(false);
    return UsageError;
}
...
return args switch
{
    ["schema"] => await DiscoveryRunner.SchemaAsync(...).ConfigureAwait(false),
    ...
};
internal static bool Accepts(string[] args) => args is [] or ["schema"] or ["review"];
```
**Analog 2:** `tools/Csps.BootstrapManager/Program.cs`: test seam `RunAsync(args, ..., Func<string?>? promptForConnection, TextWriter output, TextWriter error, CancellationToken)` (lines 51-58), guard then refuse (lines 79-84), catch-all that masks the string (lines 91-95), pending-migration refusal (lines 177-183), hidden prompt (lines 223-250):
```csharp
var check = BootstrapTargetGuard.Check(connection, options.ConfirmDatabase);
if (!check.Allowed)
{
    await error.WriteLineAsync($"Refused: {check.Reason}").ConfigureAwait(false);
    return Refused;
}
...
catch (Exception problem) when (problem is not OperationCanceledException)
{
    await error.WriteLineAsync($"Failed: {problem.Message.Replace(connection, "[connection string]", StringComparison.Ordinal)}").ConfigureAwait(false);
    return Failed;
}
...
var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Count();
if (pending > 0) { ... return Refused; }
...
private static string? PromptForConnection()
{
    if (Console.IsInputRedirected) { return null; }
    Console.Error.Write("Connection string (hidden): ");
    ... Console.ReadKey(intercept: true) ...
```
Differences: no environment variable for the live string (D-19, RESEARCH Runtime State); the local rehearsal string is built in code. Prefer the fit-check catch-all (`Failed: {exception.GetType().Name}`) for import runs, since a legacy value could appear in a message. The remote confirm-by-typing step reads through the same injected prompt seam, never `Console.ReadLine` directly in logic.

### `Targets/MigrationTargetGuard.cs` (guard)

**Analog:** `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs`. Result record (line 11) and refusal order (lines 42-110): blank, unreadable, `AttachDBFilename`, `Failover Partner`, no catalog, protected names (`BetsLLC_*`, `CSPS_Legacy_Restore`, system DBs), then the local allow list:
```csharp
public sealed record BootstrapTargetCheck(bool Allowed, string? DatabaseName, string Reason);
...
if (!string.IsNullOrEmpty(builder.AttachDBFilename))
{
    return Refused(database, "AttachDBFilename is not allowed. Name the database with Initial Catalog instead.");
}
...
private static BootstrapTargetCheck Refused(string? database, string reason) => new(false, database, reason);
```
Copy into the tool (do not widen `BootstrapTargetGuard`, RESEARCH Pattern 7 step 5). Local: only `CSPS_Rehearsal` (and `CSPS_Test_<guid>` in tests, via `TrialDatabaseName.IsDisposable` style). Remote: refuse `SqlConnectionEncryptOption.Optional` (D-39); allow `TrustServerCertificate=True` with a printed warning line. Fixed reason sentences, never echo the string. Tests copy `tests/Csps.LegacyFitCheck.Tests/LegacySourceTests.cs` refused theory with fake values (`secret-host-7q`, `test-only-value`).

### `Targets/RehearsalDatabase.cs` (EF create and drop)

**Analog:** `tools/Csps.LegacyFitCheck/Trial/TrialDatabase.cs`: `CreateAsync` uses `context.GetService<IRelationalDatabaseCreator>().CreateAsync(...)` (line 26), `CheckCompatibilityAsync` (line 37, LINQ catalog view against `SqlCompatibility.Level`), `EnsureDeletedAsync` (line 62), `ExistsAsync` (line 72). Guard every call to the exact name `CSPS_Rehearsal` on the default LocalDB instance. No raw SQL.

### `Running/*` (per-order and batch runners)

**Analog:** `tools/Csps.LegacyFitCheck/Trial/TrialImport.cs`: `services.AddCspsPersistence(...)` (line 37), `services.AddScoped<ImportOrderHandler>()` (line 42), one `provider.CreateAsyncScope()` per order (lines 75, 125-128), retry once on Busy:
```csharp
private static bool IsBusy(Result<Guid> result) => result.IsFailure && result.Error.Code == OrderErrors.BusyCode;
```
Register the active `IImportStampScope` before `AddCspsPersistence`. Check the number exists before calling the handler (D-05), and treat NumberTaken as "already landed", never an overwrite. Avoid the `*Runner.cs` file name or give the new tool its own rule test (see below).

### `Reconciliation/*` and committed summary

**Analog:** 15-PATTERNS "Private vs committed output" and the `FitCheckRunner` read pattern: one read transaction never committed, privacy check before writing, console prints paths and counts only:
```csharp
var summary = SummaryRenderer.Render(findings, facts, read.AllowedWords, time.GetLocalNow());
if (PrivacySelfCheck.Check(summary, readValues, read.AllowedWords) != PrivacyVerdict.Clean)
{
    await error.WriteLineAsync("Failed: the summary held a personal value, so it was not written.").ConfigureAwait(false);
    return Program.Failed;
}
```
Header line from `FindingsWriter.cs` lines 22-30 (`*Created: {created} · Updated: {created}*`). Target reads use `CspsDbContextOptions.Configure(builder, cs).AddInterceptors(new ReadOnlyCommandGuard())` with `NoTracking`. Expected sums come from raw legacy rows, not the mapping code (D-14).

---

### `tools/scripts/Invoke-LegacyRehearsal.ps1` + `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs`

**Script analog:** `tools/scripts/Restore-BackupDrill.ps1` (fixed targets, no server or database parameters, `_local` only). The script only times steps, starts LocalDB, runs the tool verbs, and runs `sqlcmd -S "(localdb)\MSSQLLocalDB" -d CSPS_Rehearsal -b -i <generated script>` (D-37 exception, the only SQL it runs). Keep it PowerShell 5.1 compatible.

**Test analog:** `tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs` (lines 12-60 and regexes 456-505):
```csharp
private const string ScriptPath = "tools/scripts/Restore-BackupDrill.ps1";
private const string DrillDatabase = "CSPS_RestoreDrill";

[Fact]
public void ScriptHasFixedTargets()
{
    var script = ReadScript();
    script.ShouldContain(@"(localdb)\MSSQLLocalDB");
    script.ShouldContain(DrillDatabase);
    var parameters = ParamBlock(script);
    ForbiddenParameter().Matches(parameters).Select(match => match.Value).ShouldBeEmpty(
        "The server and database are fixed in the script; they must never be parameters.");
```
```csharp
[GeneratedRegex(@"\$(Server|Database|ConnectionString|Instance|DataSource)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
private static partial Regex ForbiddenParameter();
[GeneratedRegex(@"[A-Za-z]:[\\/]Users[\\/]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
private static partial Regex UserProfilePath();
```
New facts: every `sqlcmd` call has `-b`, `-d CSPS_Rehearsal` and `-i`; no `-Q` inline query; no `DROP DATABASE` or `CREATE DATABASE` text (the tool does that through EF); no user profile path, password or `User ID=` (reuse `PasswordAssignment`, `UserIdAssignment`, `EmailAddress`); `ScriptTakesTheDocumentedParameters` style exact parameter list. Ordering checks use `IndexOf` as in `CutoverRunbookTests.cs` (15-PATTERNS lines 322-330): fingerprint check before restore, restore before import.

### `tests/Csps.LegacyMigration.Tests/ToolSourceRulesTests.cs`

**Analog:** `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs` (lines 11-70). Constants and banned list:
```csharp
private const string ToolFolder = "tools/Csps.LegacyFitCheck";
...
private static readonly string[] BannedTokens =
[
    "ExecuteSql", "FromSql", "SqlQuery", "SqlCommand", "CreateCommand(", "ExecuteReader",
    "ExecuteNonQuery", "ExecuteScalar", "EnableSensitiveDataLogging", "LogTo(", "LoggerFactory",
];
```
Scan both `tools/Csps.LegacyMigration` and `tools/Csps.Legacy.Shared` (only the shared `ReadOnlyCommandGuard` may name `DbCommand`). Add `Process.Start`/`sqlcmd` to the banned list for the tool, since sqlcmd belongs only in the ps1 (D-37). Do not add entries to `AllowedRawSqlTestFiles` without a named owner ruling. Fold IN-04 here: one shared guard test instead of the duplicated ones.

### `SolutionLayoutTests.cs`

**Analog:** itself, `ExpectedProjects` (lines 14-36):
```csharp
"tests/Csps.LegacyFitCheck.Tests/Csps.LegacyFitCheck.Tests.csproj",
...
"tools/Csps.LegacyFitCheck/Csps.LegacyFitCheck.csproj",
```
Add the four new paths (`tools/Csps.Legacy.Shared`, `tools/Csps.LegacyMigration`, `tests/Csps.Legacy.Shared.Tests`, `tests/Csps.LegacyMigration.Tests`) and the same entries in `Csps.slnx`. `SlnxListsExactlyTheExpectedProjects` fails on any unlisted project.

## Shared Patterns

### Result and errors
**Source:** `ImportOrderHandler.cs` lines 43-92. `Result<T>`, `ValidationResults.ToError(...)`, domain exceptions mapped to named errors. Apply to the new handler and the tool runners.

### Fixed targets and refusal (exit 2)
**Source:** `BootstrapTargetGuard.cs` lines 42-110; `LegacyFitCheck/Program.cs` lines 10-50. No argument or environment value chooses the local database. Fixed reason sentences, never echo input. Exit codes 0/1/2/64.

### Secret-safe output
**Source:** `BootstrapManager/Program.cs` lines 91-95 (mask the string) and the fit-check catch-all (type name only). Logs carry legacy ids, L numbers, counts and times only.

### Read-only access
**Source:** `LegacyDbContext` (`ReadOnlyCommandGuard`, `NoTracking`, `SaveChanges*` throw) and one uncommitted read transaction (15-PATTERNS). Apply to all legacy reads and to the reconciliation target reads.

### No raw SQL
**Source:** `ToolSourceRulesTests.cs` and `tests/Csps.ArchitectureTests/NoInlineSqlTests.cs`. LINQ, EF creator APIs and generated migrations only. The one new exception is sqlcmd in the rehearsal ps1 (16 D-37).

### Test fakes
**Source:** `Csps.Testing.CspsDatabase` (`CSPS_Test_<guid>`), `FakeLegacyDatabase` (moves to `Csps.Legacy.Shared.Tests` or is shared), `FakeTimeProvider`, fake values such as `staff-1@example.invalid` and `SENTINEL-NAME-7Q`.

### Markdown outputs
Every written Markdown file (private report, committed summary) carries the `*Created: ... · Updated: ...*` line and passes `MarkdownDoc` lint and `PrivateDetailsIn`.

## No Analog Found

| File | Role | Data Flow | Reason |
|---|---|---|---|
| `tools/Csps.LegacyMigration/Fingerprint/BackupFingerprint.cs` | utility | file-I/O | No in-repo SHA-256 of a file in C#. Use BCL `SHA256.HashDataAsync(stream)` and compare with the receipt (D-07). |
| `tools/Csps.LegacyMigration/Running/DryRunReceipt.cs` | utility | file-I/O | No receipt freshness check exists. Use RESEARCH "Dry-run receipt" (60-minute window, `FakeTimeProvider` in tests); write under `_local/legacy-migration/` with the `FindingsWriter.WriteFileAsync` safety rules (link refusal, no BOM). |

## Metadata

**Analog search scope:** `src/Csps.Domain/{Expenses,Money,Orders,Auditing,Identity}`, `src/Csps.Application/{Orders,Audit,Ports}`, `src/Csps.Infrastructure/{Persistence,Orders,Expenses,Seeding}`, `tools/Csps.BootstrapManager`, `tools/Csps.LegacyFitCheck`, `tools/scripts`, `tests/Csps.{ArchitectureTests,Infrastructure.IntegrationTests,Server.IntegrationTests,LegacyFitCheck.Tests,Application.UnitTests,Domain.UnitTests}`
**Files scanned:** about 35
**Pattern extraction date:** 2026-12-12
