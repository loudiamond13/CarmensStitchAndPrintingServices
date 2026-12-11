# Phase 15: Legacy Discovery & Mapping - Pattern Map

*Created: 2026-12-10T21:20:00-06:00 · Updated: 2026-12-10T21:20:00-06:00*

**Mapped:** 2026-12-10
**Files analyzed:** 27 (new or modified)
**Analogs found:** 26 / 27

Scope reminder: Phase 15 extends `tools/Csps.LegacyFitCheck` with two fixed verbs (`schema`, `review`), adds doc lint, optionally sets the restore READ_ONLY, and writes two planning docs. It adds **nothing under `src/`** and **no migration** (RESEARCH Pitfalls 9 and 11). Every analog below is git-tracked (checked with `git ls-files`).

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `tools/Csps.LegacyFitCheck/Program.cs` (modify) | entry / CLI | request-response | itself (lines 20-40) | exact |
| `tools/Csps.LegacyFitCheck/DiscoveryTargets.cs` (new) | config | constant targets | `tools/Csps.LegacyFitCheck/FitCheckTargets.cs` | exact |
| `tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs` (new) | service / orchestrator | batch read, file-I/O | `tools/Csps.LegacyFitCheck/FitCheckRunner.cs` | exact |
| `tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs` (new) | service | read-only query | `FitCheckRunner.ReadWindowAsync` + `Source/WriteEvidence.cs` | role-match |
| `tools/Csps.LegacyFitCheck/Discovery/ColumnProfile.cs` (new) | utility | server-side aggregate | none in repo (RESEARCH Pattern 3) | partial |
| `tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs` (new) | utility | transform (facts to markdown) | `tools/Csps.LegacyFitCheck/Findings/SummaryRenderer.cs` | exact |
| `tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs` (new) | utility | transform | `tools/Csps.LegacyFitCheck/Mapping/PeopleMatching.cs` | exact |
| `tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs` (new) | utility | transform | `Mapping/DraftMapping.cs` + `Checks/TotalsComparer.cs` | role-match |
| `tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs` (new) | utility | transform | `src/Csps.Application/Money/StaffMoneySums.cs` | role-match |
| `tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs` (new) | guard | request-response | `tools/Csps.LegacyFitCheck/Source/LegacySource.cs` | exact |
| `tools/Csps.LegacyFitCheck/Source/LegacyModel.cs` (modify) | model | read-only | itself (lines 98-125, 205-229) | exact |
| `tools/Csps.LegacyFitCheck/Source/CatalogViews.cs` (modify) | model (keyless views) | read-only | itself (lines 45-109) | exact |
| `tools/Csps.LegacyFitCheck/Source/LegacyDbContext.cs` (modify) | data context | read-only | itself | exact |
| `tools/Csps.LegacyFitCheck/Mapping/LegacyColumnMap.cs` (new) | config (column map) | static data | `tools/Csps.LegacyFitCheck/Mapping/DraftColumnMap.cs` | exact |
| `tools/Csps.LegacyFitCheck/Mapping/DraftMapping.cs` (modify, `L` number) | utility | transform | itself (line 108) | exact |
| `tools/Csps.LegacyFitCheck/Findings/FindingsWriter.cs` (modify: sub-folder parameter) | utility | file-I/O | itself (lines 52-96) | exact |
| `tools/scripts/Restore-LegacyReceipt.ps1` (modify, P10 READ_ONLY) | ops script | DB admin | itself (lines 44-52, 201-213) | exact |
| `tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs` (rewrite) | test | unit | itself | exact |
| `tests/Csps.LegacyFitCheck.Tests/LiveCopySourceTests.cs` (new) | test | unit | `tests/Csps.LegacyFitCheck.Tests/LegacySourceTests.cs` | exact |
| `tests/Csps.LegacyFitCheck.Tests/LegacyModelTests.cs` (rewrite) | test | integration + source scan | itself + `ToolSourceRulesTests.cs` | exact |
| `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyDatabase.cs` (extend to 17 tables) | test fixture | CRUD (fake) | itself | exact |
| `tests/Csps.LegacyFitCheck.Tests/{SchemaCatalog,ColumnProfile,SchemaFactsRenderer,DiscoveryRunner}Tests.cs` (new) | test | integration (fake DB) | `FitCheckRunnerTests.cs`, `WriteEvidenceTests.cs`, `FindingsTests.cs` | role-match |
| `tests/Csps.LegacyFitCheck.Tests/{PeopleProposal,UnfinishedOrders,BalancePreview}Tests.cs` (new) | test | unit | `PeopleMatchingTests.cs`, `TotalsComparerTests.cs` | role-match |
| `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs` (extend: runner transaction rule for `DiscoveryRunner.cs`) | test | source scan | itself (lines 55-60) | exact |
| `tests/Csps.ArchitectureTests/CutoverRunbookTests.cs` (new fact: READ_ONLY after RECOVERY) | test | script text | itself (lines 14-29, 67-81) | exact |
| `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` (new) | test | doc lint | `tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs` + `MarkdownDoc.cs` | exact |
| `.planning/LEGACY-SCHEMA.md`, `.planning/LEGACY-MAPPING.md` (new) | doc | hand-written | `.planning/phases/07.1-legacy-fit-check-read-only/07.1-DRAFT-MAPPING.md`, `07.1-FINDINGS.md` | exact |

## Pattern Assignments

### `tools/Csps.LegacyFitCheck/Program.cs` (entry, request-response)

**Analog:** itself. Today any argument returns 64 (lines 26-30); the runner call is line 39.

```csharp
if (args.Length > 0)
{
    await error.WriteLineAsync("Usage: dotnet run --project tools/Csps.LegacyFitCheck (it takes no arguments).").ConfigureAwait(false);
    return UsageError;
}
...
return await FitCheckRunner.RunAsync(FitCheckTargets.Real, Path.Combine(root, "_local"), TimeProvider.System, output, error, cancellationToken).ConfigureAwait(false);
```

Replace the `args.Length` check with the RESEARCH list pattern (`[]`, `["schema"]`, `["review"]`, `_ => usage`). The usage check must still run **before** `FindRepoRoot` and before any connection. Keep the exit-code constants (lines 10-13) and update the class summary (lines 3-7) to name the verbs.

---

### `tools/Csps.LegacyFitCheck/DiscoveryTargets.cs` (config, constants)

**Analog:** `tools/Csps.LegacyFitCheck/FitCheckTargets.cs` (whole file, 20 lines)

```csharp
internal sealed record FitCheckTargets(string SourceConnectionString, string TrialServerConnectionString)
{
    /// <summary>The real targets. They are constants: no argument or environment value can change them.</summary>
    public static FitCheckTargets Real { get; } = new(
        LegacySource.ConnectionString,
        new SqlConnectionStringBuilder { DataSource = LegacySource.LocalDbInstance, IntegratedSecurity = true, ApplicationName = LegacySource.ApplicationName }.ConnectionString);
}
```

Copy as `DiscoveryTargets(string LegacyConnectionString, string LiveCopyConnectionString)` with `Real = new(LegacySource.ConnectionString, LiveCopySource.ConnectionString)`. Tests pass `CSPS_Test_<guid>` strings instead.

---

### `tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs` (orchestrator, batch read + file-I/O)

**Analog:** `tools/Csps.LegacyFitCheck/FitCheckRunner.cs`

**Guard first, refuse with exit 2** (lines 35-40):
```csharp
var sourceCheck = LegacySource.Check(targets.SourceConnectionString);
if (!sourceCheck.Allowed)
{
    await error.WriteLineAsync($"Refused: {sourceCheck.Reason}").ConfigureAwait(false);
    return Program.Refused;
}
```

**One read transaction, never committed** (lines 192-205). `ToolSourceRulesTests.TheRunnerNeverCommitsTheReadTransaction` (lines 55-60) checks this text; add the same fact for `Discovery/DiscoveryRunner.cs`.
```csharp
var source = LegacyDbContext.Open(sourceConnectionString);
await using (source.ConfigureAwait(false))
{
    // One transaction around the whole read window, never committed: disposal rolls it back...
    var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
        return await ReadWindowAsync(source, hooks, cancellationToken).ConfigureAwait(false);
    }
}
```

**Write evidence bracket** (lines 209 and 252, compared at 64-68):
```csharp
var before = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
...
var after = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
...
if (WriteEvidence.Compare(read.Before, read.After) == WriteEvidenceVerdict.Changed)
{
    await error.WriteLineAsync("Failed: the restore changed during the run.").ConfigureAwait(false);
    return Program.Failed;
}
```

**Read values and allowed words for the privacy check** (lines 253-277): build `readValues` from every name, user name, email, who-text, note, description, PaidBy and URL read; build `allowedWords` from list words and role names. For `schema`, add table and column names and the pseudonyms.

**Privacy-checked counts-only output, then console paths only** (lines 130-139):
```csharp
var summary = SummaryRenderer.Render(findings, facts, read.AllowedWords, time.GetLocalNow());
if (PrivacySelfCheck.Check(summary, readValues, read.AllowedWords) != PrivacyVerdict.Clean)
{
    await error.WriteLineAsync("Failed: the summary held a personal value, so it was not written.").ConfigureAwait(false);
    return Program.Failed;
}
var summaryPath = await FindingsWriter.WriteSummaryAsync(localRoot, summary, time, cancellationToken).ConfigureAwait(false);
await output.WriteLineAsync($"Summary (counts only): {summaryPath}").ConfigureAwait(false);
```

**Catch-all names the exception type only** (lines 142-146):
```csharp
catch (Exception exception)
{
    await error.WriteLineAsync($"Failed: {exception.GetType().Name}").ConfigureAwait(false);
    return Program.Failed;
}
```

Hooks seam for tests: copy `FitCheckHooks` (`tools/Csps.LegacyFitCheck/FitCheckHooks.cs`, `BetweenEvidence` used at lines 247-250) so `DiscoveryRunnerTests` can write between the evidence reads and prove exit 1.

---

### `tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs` (service, read-only query)

**Analog:** `FitCheckRunner.ReadWindowAsync` line 212 (LINQ over keyless catalog views):
```csharp
var columns = await source.Columns.Where(static column => column.TableSchema == "dbo").ToListAsync(cancellationToken).ConfigureAwait(false);
```
Per-table row counts: the same `sys.tables` join `sys.partitions` (`index_id IN (0,1)`) that `Restore-LegacyReceipt.ps1` lines 219-224 run in T-SQL, written as LINQ over `CatalogTables` and `CatalogPartitions` (already mapped, see `WriteEvidence.cs`). Read `is_read_only` from `sys.databases` by adding a property to `CatalogDatabaseRow`.

---

### `tools/Csps.LegacyFitCheck/Source/CatalogViews.cs` (keyless views, modify)

**Analog:** itself, lines 45-55 and 100-108:
```csharp
builder.Entity<LegacyColumn>(entity =>
{
    entity.HasNoKey();
    entity.ToView("COLUMNS", "INFORMATION_SCHEMA");
    entity.Property(row => row.TableSchema).HasColumnName("TABLE_SCHEMA");
    entity.Property(row => row.TableName).HasColumnName("TABLE_NAME");
    entity.Property(row => row.ColumnName).HasColumnName("COLUMN_NAME");
    entity.Property(row => row.DataType).HasColumnName("DATA_TYPE");
});
```
Add `IS_NULLABLE`, `CHARACTER_MAXIMUM_LENGTH`, `NUMERIC_PRECISION`, `NUMERIC_SCALE`, `DATETIME_PRECISION`, `ORDINAL_POSITION` to `LegacyColumn`, and new keyless rows in the same shape for `TABLE_CONSTRAINTS`, `KEY_COLUMN_USAGE`, `REFERENTIAL_CONSTRAINTS`, `sys.indexes`, `sys.index_columns`, `sys.objects` (RESEARCH "Keyless constraint view" example). Each new row class gets a one-line `/// <summary>A row of ...</summary>` like lines 5, 15, 25.

---

### `tools/Csps.LegacyFitCheck/Source/LegacyModel.cs` + `LegacyDbContext.cs` (model, modify)

**Analog:** `LegacyModel.cs` lines 205-229 and `LegacyDbContext.cs` lines 8-26:
```csharp
builder.Entity<LegacyUserRow>(entity =>
{
    entity.ToTable("AspNetUsers");
    entity.HasKey(row => row.Id);
    entity.Property(row => row.Id).HasMaxLength(450);
    entity.Property(row => row.UserName).HasMaxLength(256);
    entity.Property(row => row.Email).HasMaxLength(256);
});
```
```csharp
public IQueryable<LegacyUserRow> Users => Set<LegacyUserRow>();
```
Add typed rows for OrderImages, MoneyTransfers, the four Identity claim, login and token tables and `__EFMigrationsHistory`, and the who-and-when columns. Expose each as an `IQueryable<>` property (never `DbSet`), so the context stays read-only (`SaveChanges*` throw, lines 44-50). Credential columns (`PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `LoginVerificationCode`, token `Value`) are only ever used inside server-side `CountAsync`/length aggregates, never projected.

---

### `tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs` (guard)

**Analog:** `tools/Csps.LegacyFitCheck/Source/LegacySource.cs` (whole file)

Constants and fixed connection string (lines 19-37):
```csharp
public const string DatabaseName = "CSPS_Legacy_Restore";
public const string LocalDbInstance = @"(localdb)\MSSQLLocalDB";
public const string ApplicationName = "Csps.LegacyFitCheck";
public static string ConnectionString { get; } = new SqlConnectionStringBuilder
{
    DataSource = LocalDbInstance, InitialCatalog = DatabaseName, IntegratedSecurity = true, Pooling = false, ApplicationName = ApplicationName,
}.ConnectionString;
```
Refusal order (lines 39-88): blank, unreadable, AttachDBFilename, Failover Partner, server not LocalDB or loopback container, no catalog, then allow only the fixed name on LocalDB or `TrialDatabaseName.IsDisposable(database)`. Reasons are fixed sentences that never echo the input. Copy with `DatabaseName = "CSPS_RestoreDrill"` and reuse `LegacySource.LocalDbInstance`, `IsContainerAddress` logic and `Prepare` (lines 92-100).

---

### `tools/Csps.LegacyFitCheck/Mapping/LegacyColumnMap.cs` (static map)

**Analog:** `tools/Csps.LegacyFitCheck/Mapping/DraftColumnMap.cs`

Entry record and factories (lines 13-22):
```csharp
internal sealed record ColumnEntry(string Table, string Column, string? Target, string? Reason, FindingType? Type)
{
    public bool IsMapped => Target is not null;
    public string Path => $"{Table}.{Column}";
    public static ColumnEntry Mapped(string table, string column, string target) => new(table, column, target, null, null);
    public static ColumnEntry NotMapped(string table, string column, string reason, FindingType type) => new(table, column, null, reason, type);
}
```
Table list and entries (lines 36-107), for example:
```csharp
ColumnEntry.Mapped("Orders", "OrderId", "legacy key and the derived order number"),
ColumnEntry.NotMapped("OrderItems", "IsDone", "CSPS items have no done flag", FindingType.CannotMap),
```
The final map covers all 17 tables, replaces the "Phase 15" reason strings (lines 33-34) with the 15-CONTEXT rulings (D-01 to D-18), and exposes a list the doc lint can compare against LEGACY-MAPPING.md. Names only, never a value.

---

### `tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs` (transform)

**Analog:** `tools/Csps.LegacyFitCheck/Mapping/PeopleMatching.cs`

Build in legacy id order with role lookup (lines 55-79):
```csharp
var roleNames = roles.ToDictionary(static role => role.Id, static role => role.Name?.Trim() ?? string.Empty, StringComparer.Ordinal);
var rolesByUser = userRoles.Where(link => roleNames.ContainsKey(link.RoleId))
    .ToLookup(static link => link.UserId, link => roleNames[link.RoleId], StringComparer.Ordinal);
foreach (var user in users.OrderBy(static user => user.Id, StringComparer.Ordinal))
{
    ...
    var number = (staff.Count + 1).ToString(CultureInfo.InvariantCulture);
    trial = new TrialStaff(Guid.NewGuid(), $"Legacy staff {number}", $"legacy-staff-{number}@example.invalid");
```
Resolve with trimmed, case-insensitive matching and a reason key for the holder (lines 85-101). Differences for Phase 15 (RESEARCH Pitfall 12): number **every** user (not only Admins), apply D-08 role rule (Company to Manager, Employee to Admin, Admin to staff), match against CSPS candidates from the live copy (email first, then first and last name), and count display-name mentions. Matching stays in memory with `OrdinalIgnoreCase` (Pitfall 6).

---

### `tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs` (transform)

**Analog:** `Mapping/DraftMapping.cs` (order snapshot build, number at line 108) and `Checks/TotalsComparer.cs` (imports the snapshot in memory to compare totals, called from `FitCheckRunner.cs` lines 82-89):
```csharp
var clock = await new ToolCalendar(time).GetClockAsync(cancellationToken).ConfigureAwait(false);
foreach (var order in mapped.Where(static order => order.Snapshot is not null))
{
    findings.AddRange(OrderRuleProbe.Probe(order.LegacyKey, order.Snapshot!, clock.UtcNow, clock.Today));
    if (order.StoredTotals is { } stored)
    {
        findings.AddRange(TotalsComparer.Check(order.LegacyKey, order.Snapshot!, stored, clock.UtcNow, clock.Today));
    }
}
```
Use the same snapshot plus `Order.Import(snapshot, OrderImportRules.Default, now, today)` in memory to get `.Balance`. Filter to legacy statuses Open and In Progress. Columns: legacy id, Manila order date (`LegacyDates.ToManilaDate`), status, balance, fully paid, owner mark. No customer name or note.

---

### `tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs` (transform)

**Analog:** `src/Csps.Application/Money/StaffMoneySums.cs` lines 14-27:
```csharp
public sealed record StaffMoneySums(Guid UserId, string Name, decimal Received, decimal TransfersIn, decimal TransfersOut,
    decimal OrderExpensesPaid, decimal CompanyExpensesPaid, decimal RefundsHandedBack)
{
    public decimal Balance() =>
        MoneyOnHand.Of(Received, TransfersIn, TransfersOut, OrderExpensesPaid + CompanyExpensesPaid, RefundsHandedBack);
```
"Now" comes from `StaffMoneyReader.GetSumsAsync(userIds, ct)` and `ListStaffPeopleAsync(ct)` (`src/Csps.Infrastructure/Money/StaffMoneyReader.cs` lines 25 and 66), which already drop `LegacyHolder.Id` (line 36). "After" uses `now with { Received = now.Received + delta.Received, ... }` then `.Balance()` (RESEARCH code example). Exclude holder amounts and deleted legacy payments. No new formula.

---

### `tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs` (transform)

**Analog:** `tools/Csps.LegacyFitCheck/Findings/SummaryRenderer.cs` (counts-only render, called at `FitCheckRunner.cs` line 130) and the header in `FindingsWriter.cs` lines 22-30:
```csharp
var created = time.GetLocalNow().ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
var text = new StringBuilder()
    .Append("# Legacy fit check: full findings\n")
    .Append(CultureInfo.InvariantCulture, $"*Created: {created} · Updated: {created}*\n")
```
Every output carries the timestamp line. Escape cells with `Cell()` (lines 109-112). Money is counts only, never a sum, min, max or peso sign (`PrivacySelfCheck` refuses `₱`).

---

### `tools/Csps.LegacyFitCheck/Findings/FindingsWriter.cs` (file-I/O, modify)

**Analog:** itself. `SubFolder` is a const `"legacy-fit-check"` (line 10). `ResolveTarget(localRoot, subFolder, fileName)` (lines 52-68) already takes the sub-folder; `WriteFileAsync` (lines 70-96) does link refusal, `FileMode.CreateNew`, no BOM, and returns a repo-relative display path. Add a `legacy-discovery` sub-folder constant and pass the sub-folder through `WriteFileAsync` rather than writing a second writer. Keep `FindingsTests` green and add tests for the new folder.

---

### `tools/scripts/Restore-LegacyReceipt.ps1` (ops script, P10 READ_ONLY)

**Analog:** itself. Param block (lines 44-52) has `$BakPath`, `[switch]$Replace`, `$ReceiptPath`; the fixed ALTER and RESTORE are lines 203 and 210:
```powershell
$drop.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [CSPS_Legacy_Restore];'
...
$restore.CommandText = 'RESTORE DATABASE [CSPS_Legacy_Restore] FROM DISK = @path WITH ' + ($moves -join ', ') + ', RECOVERY;'
```
Add a fixed `ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;` after the receipt count read (after line 239), and optionally a `[switch]$ReadOnlyOnly` that sets only the flag on an existing restore. Run preflight first (shared-instance plan-cache clear). Only if the owner approves P10 (RESEARCH Open Question 8).

---

### `tests/Csps.ArchitectureTests/CutoverRunbookTests.cs` (script text test)

**Analog:** itself, lines 14-29 (fixed targets) and 67-81 (ordering by `IndexOf`):
```csharp
var drops = DropStatement().Matches(CodeOnly(script)).Select(match => match.Groups["name"].Value).ToList();
drops.ShouldAllBe(name => string.Equals(name, "[CSPS_Legacy_Restore]", StringComparison.Ordinal));
...
var fileList = code.IndexOf("RESTORE FILELISTONLY", StringComparison.Ordinal);
var drop = code.IndexOf("DROP DATABASE", StringComparison.Ordinal);
fileList.ShouldBeLessThan(drop, "The backup's file list must be read before the existing restore is dropped.");
```
New fact: every `ALTER DATABASE` names `[CSPS_Legacy_Restore]`, and `SET READ_ONLY` sits after `RECOVERY`. Check `ForbiddenParameter()` still passes if a switch is added.

---

### `tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs` (rewrite)

**Analog:** itself (lines 5-16):
```csharp
var exit = await Program.RunAsync(["--source", "x"], output, error, TestContext.Current.CancellationToken);
exit.ShouldBe(Program.UsageError);
error.ToString().ShouldStartWith("Usage:");
output.ToString().ShouldBeEmpty();
```
Turn into a `[Theory]` with `["--source","x"]`, `["schema","x"]`, `["review","--database","CSPS_Dev"]`, `["Schema"]` (case), `["unknown"]`: all 64, nothing written to output.

---

### `tests/Csps.LegacyFitCheck.Tests/LiveCopySourceTests.cs` (unit)

**Analog:** `tests/Csps.LegacyFitCheck.Tests/LegacySourceTests.cs` (whole file). Copy the three tests: fixed string allowed (lines 10-21), allowed theory (23-34), refused theory with fixed reason and no echo of `secret-host-7q`, `test-only-value`, `CSPS_Dev`, `BetsLLC` (36-67), and `Prepare` (69-81). Add refusals for `CSPS_Legacy_Restore` (the other fixed target) and `CSPS_Dev`, `CSPS_E2E`, `BetsLLC_Main`, `master`. Use only fake test values.

---

### `tests/Csps.LegacyFitCheck.Tests/LegacyModelTests.cs` (rewrite)

**Analog:** itself. The banned list (lines 10-14) and the model-introspection helper (lines 135-140):
```csharp
private static List<(string Table, string Column)> LegacyColumns(LegacyDbContext context) =>
[
    .. context.Model.GetEntityTypes()
        .Where(static type => type.GetSchema() is null && type.FindPrimaryKey() is not null)
        .SelectMany(static type => type.GetProperties().Select(property => (Table: type.GetTableName()!, Column: property.GetColumnName()))),
];
```
Split `TheModelReadsNoCreatorStampOrPersonNameColumn` per RESEARCH Pattern 2: who and name columns only from `Discovery/` and `Mapping/` and always fed to the privacy check; credential columns in no `Select` projection (a text scan shaped like `ToolSourceRulesTests.NoToolFileHoldsHandWrittenSqlOrLogging`, lines 30-51). Update `EveryColumnTheModelReadsIsInTheDraftMapAndEveryMappedColumnIsRead` (lines 115-133) to use `LegacyColumnMap`.

---

### `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyDatabase.cs` (fixture)

**Analog:** itself. `CspsDatabase.CreateEmptyAsync(150)` then `EnsureCreatedAsync` through a write context (lines 40-60), sentinel `SENTINEL-NAME-7Q` (line 10), and shadow columns (lines 13-17). Extend to all 17 tables, one FK, one procedure, and sentinel values in who-columns, names and image URLs (the URL host must be a reserved `example.invalid` name). The write context is `Fakes/FakeLegacyWriteContext.cs`.

---

### `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` (doc lint)

**Analog:** `tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs` using `MarkdownDoc`.

Header and constants (lines 1-24):
```csharp
using System.Globalization;
using System.Text.RegularExpressions;
using static Csps.ArchitectureTests.MarkdownDoc;

namespace Csps.ArchitectureTests;

public sealed partial class SecurityReviewDocTests
{
    private const string ReviewPath = "docs/operations/security-review.md";
    private const string CweHeading = "## CWE Top 25 (2025)";
    private static readonly string[] ExpectedCweColumns = ["Rank", "CWE", "Name", "Status", "Mitigation", "Tests"];
```
Table header and row checks (lines 70-80):
```csharp
string.Join(" | ", TableAfter(ReadReview(), CweHeading).Header)
    .ShouldBe(string.Join(" | ", ExpectedCweColumns), "...");
var rows = TableAfter(ReadReview(), CweHeading).Rows;
rows.Select(row => row[1]).ShouldBe(CweTop25Of2025, "...");
```
Timestamp and privacy (lines 292, 306):
```csharp
HasTimestampLine(ReadReview()).ShouldBeTrue("Under the title: *Created: <ISO 8601 with offset> · Updated: <ISO 8601 with offset>*.");
PrivateDetailsIn(ReadReview()).ShouldBeEmpty("...");
```
`MarkdownDoc` helpers to reuse: `Read`, `SectionAfter`, `TableAfter`, `StrayTableLines`, `HasTimestampLine`, `PrivateDetailsIn` (`tests/Csps.ArchitectureTests/MarkdownDoc.cs` lines 35-194). Add: no `₱`, all 17 tables present, every legacy column (from a list duplicated in the test, since ArchitectureTests does not reference the tool) has a target or "Not migrated:" reason, only `Legacy staff N` pseudonyms. `(localdb)`, `Server=` and `Database=` text fail `PrivateDetailsIn` (Pitfall 8): the docs must say "the default LocalDB instance".

---

### `.planning/LEGACY-SCHEMA.md` and `.planning/LEGACY-MAPPING.md` (docs)

**Analog:** `.planning/phases/07.1-legacy-fit-check-read-only/07.1-DRAFT-MAPPING.md` (lines 1-30): title, `*Created: ... · Updated: ...*` line, a privacy statement ("names legacy tables, columns and list words only... no names, phones, emails, notes, order numbers, row ids or amounts"), a "How to read the tables" list, a Scope list, then one `## <Table>` section per table with `| Column | Placed | Target or reason | Finding type |`. LEGACY-MAPPING adds a proposals table (P1 to P10), MIG-09 and MIG-10 rule sections, a people table by pseudonym, and an `## Approval` section for the dated owner ruling. Counts may be quoted from `07.1-FINDINGS.md` and the privacy-checked `_local/legacy-discovery/` summaries only.

## Shared Patterns

### Fixed targets and refusal
**Source:** `tools/Csps.LegacyFitCheck/Source/LegacySource.cs` lines 39-88; `FitCheckRunner.cs` lines 35-40.
**Apply to:** `LiveCopySource`, `DiscoveryRunner`, `Program`. No argument, environment value or path ever chooses a database. Refused gives exit 2 with a fixed sentence.

### Read-only database access
**Source:** `LegacyDbContext.cs` lines 38-50 (`AddInterceptors(new ReadOnlyCommandGuard())`, `NoTracking`, `SaveChanges*` throw); `FitCheckRunner.cs` lines 192-205 (one uncommitted transaction); `WriteEvidence` before and after.
**Apply to:** every new read of `CSPS_Legacy_Restore` and `CSPS_RestoreDrill`. For the live copy, build `CspsDbContext` via `CspsDbContextOptions.Configure(builder, cs).AddInterceptors(new ReadOnlyCommandGuard())` (RESEARCH Pattern 5; assumption A3 needs a failing-first test).

### No raw SQL in the tool
**Source:** `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs` lines 15-28 (banned tokens) and 30-51 (scan of every `.cs` under the tool).
**Apply to:** all new `Discovery/` and `Source/` files: LINQ and keyless `ToView` only. Raw T-SQL belongs only in `tools/scripts/*.ps1`.

### Private vs committed output
**Source:** `FindingsWriter.ResolveTarget`/`WriteFileAsync` (lines 52-96) and `PrivacySelfCheck.Check` (lines 28-49).
**Apply to:** the schema facts file, the three private lists and the review summary. Private lists go only to `_local/legacy-discovery/`. Every counts-only file passes `PrivacySelfCheck` before it is written. Console prints counts and relative paths only; failures print the exception type only.

### Test fakes
**Source:** `FakeLegacyDatabase` over `Csps.Testing.CspsDatabase` (`CSPS_Test_<guid>`, LocalDB or CI container); fake values such as `staff-1@example.invalid`, `test-only-value`, `SENTINEL-NAME-7Q`.
**Apply to:** all new tool tests. Never a real name, email, host or amount.

### Doc lint
**Source:** `MarkdownDoc.cs` and `SecurityReviewDocTests.cs`.
**Apply to:** `LegacyDocsTests` for both new docs.

## No Analog Found

| File | Role | Data Flow | Reason |
|---|---|---|---|
| `tools/Csps.LegacyFitCheck/Discovery/ColumnProfile.cs` | utility | server-side aggregate | No existing code profiles columns with SQL-side `COUNT`/`LEN`/`LIKE` aggregates. Use RESEARCH Pattern 3 (`ProfileAsync` sketch) and Pitfall 6 (`LEN` ignores trailing spaces; use `EndsWith(" ")`). |

## Out of scope for Phase 15 (do not pattern-map, flag in plans)

`RecordStampInterceptor.cs`, `OrderImportSnapshot.cs`, `MoneyTransfer.cs`, `CompanyExpense.cs`, `AuditChangeLines.cs`, any `Migrations/` file and any `tools/Csps.LegacyMigration` project are Phase 16 work (proposals P1 to P6). A Phase 15 diff that touches them breaks success criterion 4.

## Metadata

**Analog search scope:** `tools/Csps.LegacyFitCheck/**`, `tests/Csps.LegacyFitCheck.Tests/**`, `tests/Csps.ArchitectureTests/**`, `tools/scripts/Restore-LegacyReceipt.ps1`, `src/Csps.Application/Money/`, `src/Csps.Infrastructure/Money/`, `.planning/phases/07.1-legacy-fit-check-read-only/`
**Files scanned:** about 30
**Pattern extraction date:** 2026-12-10
