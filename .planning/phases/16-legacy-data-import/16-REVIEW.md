---
phase: 16-legacy-data-import
created: 2026-12-15T19:30:00-06:00
updated: 2026-12-15T19:45:49-06:00
reviewed: 2026-12-15T19:45:53-06:00
depth: standard
files_reviewed: 62
files_reviewed_list:
  - src/Csps.Application/Audit/AuditChangeLines.cs
  - src/Csps.Domain/Common/IImportStamped.cs
  - src/Csps.Domain/Common/ImportedAttribution.cs
  - src/Csps.Domain/Expenses/CompanyExpense.cs
  - src/Csps.Domain/Identity/LegacyHolder.cs
  - src/Csps.Domain/Orders/OrderNumber.cs
  - src/Csps.Infrastructure/Auditing/AuditLogReader.cs
  - src/Csps.Infrastructure/Expenses/CompanyExpenseReader.cs
  - src/Csps.Infrastructure/Identity/ActorRefs.cs
  - src/Csps.Infrastructure/Orders/OrderReader.cs
  - src/Csps.Infrastructure/Persistence/Configurations/CompanyExpenseConfiguration.cs
  - src/Csps.Infrastructure/Persistence/Migrations/20261215234849_AddCompanyExpenseLegacyId.cs
  - tools/Csps.Legacy.Shared/Csps.Legacy.Shared.csproj
  - tools/Csps.Legacy.Shared/Guards/LegacySourceGuard.cs
  - tools/Csps.Legacy.Shared/Guards/TrialDatabaseName.cs
  - tools/Csps.Legacy.Shared/Source/LegacySource.cs
  - tools/Csps.Legacy.Shared/Source/ReadOnlyCommandGuard.cs
  - tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs
  - tools/Csps.LegacyFitCheck/Csps.LegacyFitCheck.csproj
  - Csps.slnx
  - docs/development.md
  - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
  - tests/Csps.ArchitectureTests/SolutionLayoutTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs
  - tests/Csps.Application.UnitTests/Audit/AuditChangeLinesTests.cs
  - tests/Csps.Domain.UnitTests/Expenses/CompanyExpenseImportTests.cs
  - tests/Csps.Domain.UnitTests/Identity/LegacyHolderTests.cs
  - tests/Csps.Domain.UnitTests/Orders/OrderNumberTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Identity/LegacyImportLabelTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Persistence/CompanyExpenseLegacyIdTests.cs
  - tests/Csps.Server.IntegrationTests/Users/LegacyHolderHiddenTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Csps.Infrastructure.IntegrationTests.csproj
  - CLAUDE.md
  - src/Csps.Application/Ports/IImportStampScope.cs
  - src/Csps.Application/Orders/ImportOrderHandler.cs
  - src/Csps.Infrastructure/Persistence/NoImportStampScope.cs
  - src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs
  - src/Csps.Infrastructure/DependencyInjection.cs
  - src/Csps.Domain/Orders/Order.cs
  - src/Csps.Domain/Orders/OrderDiscount.cs
  - src/Csps.Domain/Orders/OrderExpense.cs
  - src/Csps.Domain/Orders/OrderImportChecks.cs
  - src/Csps.Domain/Orders/OrderImportSnapshot.cs
  - src/Csps.Domain/Orders/OrderItem.cs
  - src/Csps.Domain/Orders/OrderPayment.cs
  - src/Csps.Domain/Orders/OrderRefund.cs
  - tools/Csps.Legacy.Shared/Source/ReadOnlyLegacyContext.cs
  - tools/Csps.Legacy.Shared/Source/LegacyDbContext.cs
  - tools/Csps.Legacy.Shared/Source/DiscoveryDbContext.cs
  - tools/Csps.Legacy.Shared/Source/CatalogViews.cs
  - tools/Csps.Legacy.Shared/Source/LegacyModel.cs
  - tools/Csps.Legacy.Shared/Source/LegacyFullModel.cs
  - tests/Csps.ArchitectureTests/ImportStampSeamTests.cs
  - tests/Csps.ArchitectureTests/LayerTests.cs
  - tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs
  - tests/Csps.Server.IntegrationTests/Security/ImportStampScopeTests.cs
  - tests/Csps.Server.IntegrationTests/CompanyExpenses/CompanyExpenseAttributionTests.cs
  - tests/Csps.Server.IntegrationTests/Orders/OrderAttributionTests.cs
  - tests/Csps.Server.IntegrationTests/Money/MoneyTransferAttributionTests.cs
  - tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ReadOnlyGuardTests.cs
findings:
  critical: 0
  warning: 7
  info: 11
  total: 18
  wave1: 9
  wave2: 9
status: issues_found
---

# Phase 16: Code Review Report (Wave 1, plans 16-01, 16-02, 16-03, 16-06)

*Created: 2026-12-15T19:30:00-06:00 · Updated: 2026-12-15T19:45:53-06:00*

**Reviewed:** 2026-12-15
**Depth:** standard
**Files Reviewed:** 33
**Status:** issues_found

## Summary

I read every listed file in full. I also read `RecordStampInterceptor`, `AuditDetailFormat`, `OrderNumberAllocator`, `StaffMoneyReader` and `StaffLedgerDetails` to trace the behavior the listed files rely on.

The Wave 1 work is mostly sound.

- The additive `LegacyId` migration and its filtered unique index are correct.
- `OrderNumber.TryParseLegacy` is strict and bounded. The 32-character column holds the longest legacy number.
- `LegacySourceGuard` fails closed. A `SqlConnectionStringBuilder` parse mismatch cannot widen what is allowed.
- `ReadOnlyCommandGuard` allows only `LinqQuery` commands that start with SELECT. SaveChanges, FromSql, ExecuteUpdate and ExecuteDelete are all refused.
- I found no hardcoded secrets, no SQL triggers, no inline SQL in app code, no JSON columns, no `DateTime.Now`, and no em or en dashes in the changed code.

No Critical findings. The three Warnings are consistency and validation gaps that would show up once the import runs for real. The Info items are small.

No necessity findings. I read `necessity-review.md` and found no code that guards against a state that cannot occur.

## Warnings

### WR-01: Money transfer "Recorded by" still shows "Legacy / unassigned"

**File:** `src/Csps.Infrastructure/Money/StaffMoneyReader.cs:230` and `src/Csps.Infrastructure/Money/StaffLedgerDetails.cs:192`
**Issue:** Plan 16-03 (P5) moves every "Recorded by" and "Last changed by" read to `ActorRefs.Named`, so the hidden holder reads "Legacy import". The mapping (MIG-10, the "Money transfer" row) gives imported transfers a creator of the holder when `TransferBy` is blank. Two readers still build `new ActorRef(recordedBy, $"{First} {Last}", ...)` by hand for `RecordedBy`: the transfer list and the ledger detail. An imported transfer would show "Recorded by: Legacy / unassigned" while orders and expenses show "Legacy import". That contradicts P5, which says the holder reads "Legacy import" on Recorded by and Last changed by. The same gap applies to the audit viewer: `AuditChangeLines.Resolve` resolves `recordedBy` through `PersonOf`, so it keeps the money name. That one is arguably right, because the transfer detail names a person on a money field. The two readers are not.
I found no later plan in 16-01..16-07 that touches these readers. Only `MoneyTransferAttributionTests` is mentioned in 16-07.
**Fix:** Replace the hand-built `RecordedBy` in both files with `ActorRefs.Named(row.CreatedById, row.RecorderFirst, row.RecorderLast, row.RecorderFormer)`, and add a transfer case to `LegacyImportLabelTests`. Leave `DeletedBy` and the sender and receiver on their own names. If the owner wants transfers excluded, record that as a ruling instead.

### WR-02: `ImportedAttribution.Check` accepts attributions that produce inconsistent or invalid rows

**File:** `src/Csps.Domain/Common/ImportedAttribution.cs:31`
**Issue:** `Check` guards only two things: `CreatedById == Guid.Empty`, and an updater with no time. It lets these through:
- `CreatedAtUtc == default` (0001-01-01). A mapping bug that forgets a date would silently store year 1 and break the newest-first sort. MIG-10 says CreatedAt comes from the legacy timestamp or the import time, so a default value is never right.
- `UpdatedAtUtc` set with `UpdatedById == null`. This stores "changed at T by nobody". The record's doc says an updater comes with its time, but it does not enforce the reverse.
- `UpdatedById == Guid.Empty`. This passes the "updater needs a time" rule when a time is given, and then fails later on the foreign key at save time, with a database error instead of a validation result.
`CompanyExpense.Import` and the planned `Order.Import` (16-08) both trust this check, so the gaps carry into every imported record.
**Fix:**
```csharp
if (attribution.CreatedAtUtc == default) return Reject(CreatedAtField, CreatedTimeRequired);
if (attribution.UpdatedById == Guid.Empty) return Reject(UpdatedByField, UpdaterInvalid);
if ((attribution.UpdatedById is null) != (attribution.UpdatedAtUtc is null)) return Reject(UpdatedAtField, UpdatePairRequired);
```
Add the matching cases to `CompanyExpenseImportTests`.

### WR-03: Release build of the Infrastructure integration tests depends on an uncommitted change

**File:** `tests/Csps.Infrastructure.IntegrationTests/Csps.Infrastructure.IntegrationTests.csproj:14`
**Issue:** `git status` shows this file as modified and not committed. The change adds `<Compile Remove="Identity\LegacyImportLabelTests.cs" />` to the Release-only group. `LegacyImportLabelTests` uses `TestingImageDelivery` (Debug-only, `CSPS_TESTING`), as the neighboring entries note (14 D-72). The test file is committed (plan 16-03), so a Release build from the committed tree would fail to compile. Release builds run in CI and in the merge gate.
**Fix:** Commit this line with the 16-03 test commit (or the next one), then build `dotnet build tests/Csps.Infrastructure.IntegrationTests -c Release` to confirm.

## Info

### IN-01: Import stamp marker has no reader yet, and the stamp test builds its context without the real interceptor

**File:** `src/Csps.Domain/Common/IImportStamped.cs:7`, `src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs:52`, `tests/Csps.Infrastructure.IntegrationTests/Persistence/CompanyExpenseLegacyIdTests.cs:20`
**Issue:** `RecordStampInterceptor` still overwrites `CreatedById` and `CreatedAtUtc` on every Added `IAttributedRecord` and never reads `CarriesImportStamp`. Until plan 16-07, any imported expense saved through the app's context loses its legacy creator and time. `AnImportedExpenseSavesWithItsLegacyId` asserts the stamps persist, and it passes only because the test context has no interceptor. The 16-01 summary states this on purpose, and 16-07 owns the seam. Until 16-07 lands, that test says nothing about whether MIG-10 holds end to end. Also, `_carriesImportStamp` stays true for the life of the instance after save, so the seam must check `EntityState.Added` only. The plan text for 16-07 does say that.
**Fix:** No change now. Make sure 16-07 adds a test that saves an imported expense through the real interceptor, with an import scope active and with none. Do not count the 16-01 test as stamp coverage.

### IN-02: Entries made by "Legacy import" cannot be found by the audit actor filter

**File:** `src/Csps.Infrastructure/Auditing/AuditLogReader.cs:176`
**Issue:** `ListPeopleAsync` leaves the holder out of the filter list (D-37). The "System" actor filter at line 251 keeps only `ActorUserId == null`. D-30 makes the import's summary entry actor the holder, so that entry shows as "Legacy import" in the list but matches neither a person filter nor the System filter. A Manager can still find it by action. This is a gap in the viewer, not a bug in the new code.
**Fix:** Ask the owner whether the filter should offer "Legacy import" (id = `LegacyHolder.Id`, name `ImportDisplayName`). If so, add it in `ListPeopleAsync` as a synthetic row. The rest of the filter already supports a user id.

### IN-03: Searching "Legacy import" on the expense list finds nothing

**File:** `src/Csps.Infrastructure/Expenses/CompanyExpenseReader.cs:297`
**Issue:** The search matches the recorder's real name ("Legacy" + "/ unassigned"). The list now shows "Legacy import" for imported rows. A user who types what they see gets no hit, while "Legacy" or "unassigned" does match. Low impact.
**Fix:** Either accept it and note it, or add `|| (person.Id == LegacyHolder.Id && EF.Functions.Like(LegacyHolder.ImportDisplayName, pattern, LikePattern.EscapeCharacter))` to the search.

### IN-04: Shared library keeps the FitCheck tool's connection application name

**File:** `tools/Csps.Legacy.Shared/Source/LegacySource.cs:19`
**Issue:** `ApplicationName = "Csps.LegacyFitCheck"` is now shared code, and `LegacySource.Prepare` forces it on every connection. When `Csps.LegacyMigration` uses `Prepare` (plan 16-04 onward), its connections will show as the fit-check tool in SQL Server's session list and in the owner's diagnostics.
**Fix:** Give `Prepare` an application-name parameter (default the current value), or rename the constant to a neutral name. The tests that pin the name need to follow.

### IN-05: Duplicate path constant in the tool source rules test

**File:** `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs:131`
**Issue:** `OnlyTheReadOnlyGuardMayNameDbCommand` declares a local `SharedGuard` with the same text as the class constant `GuardFile` (line 13). A future move of the guard would need two edits, and a missed one would make the test check the wrong path.
**Fix:** Use `GuardFile` in the test and delete the local constant.

### IN-06: Audit test depends on the first 100 rows of a shared database

**File:** `tests/Csps.Server.IntegrationTests/Users/LegacyHolderHiddenTests.cs:189`
**Issue:** `AnAuditEntryByTheHolderShows...` adds an entry stamped one minute ago to the class's shared database, then reads `/api/v1/audit-log?pageSize=100` and calls `Single` on the reference. The page is newest first. The other tests in the class sign in sessions and write audit rows, so the target entry could fall past row 100 on a slow or busy run, and the test would then fail with a confusing "sequence contains no match".
**Fix:** Narrow the query with the action filter or the holder as actor (`...&action=user.deactivated` plus the person filter) so the page holds only the entries under test.

---

_Reviewed: 2026-12-15T19:30:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Outcomes (orchestrator, 2026-12-15)

| Finding | Outcome |
|---|---|
| WR-01 | Deferred to the owner: joins the open "Legacy import" display question (list views, money transfers). Raised at the next checkpoint. |
| WR-02 | Deferred to the owner: tightening `ImportedAttribution.Check` changes import behavior. The 16-08 executor reports in its SUMMARY whether `Order.Import` inherits the gaps. |
| WR-03 | Fixed in abba697c. |
| IN-01 | Deferred to 16-07: its executor is told to prove the stamp seam through the real `RecordStampInterceptor`. |
| IN-02 | Deferred to the owner, with WR-01. |
| IN-03 | Deferred to the owner, with WR-01. |
| IN-04 | Deferred to the plan that builds the migration tool's connection: it should set its own application name. |
| IN-05 | Accepted as is: a test-only duplicate constant, no behavior change. Can be tidied in a later touch of that file. |
| IN-06 | Recorded as a flake risk; not seen failing. Revisit if it fails. |

Also fixed during the wave 1 gate (abba697c): `CompanyExpensesMigrationTests` did not expect the new `UX_CompanyExpenses_LegacyId` index.

Flakes seen in the wave 1 full run (all passed when re-run alone, recorded, not hidden): LegacyFitCheck.Tests 8 failures, Server.IntegrationTests 39 failures (3261 of 3261 passed alone), under full-suite load.

## Wave 2 review

*Created: 2026-12-15T19:45:53-06:00 · Updated: 2026-12-15T19:45:53-06:00*

**Reviewed:** 2026-12-15
**Depth:** standard
**Plans:** 16-04 (shared legacy contexts), 16-07 (import stamp seam), 16-08 (imported order stamps)
**Files Reviewed:** 29 (the 28 listed plus `src/Csps.Application/Orders/ImportOrderHandler.cs`, the one caller of `Order.Import` that touches the stamps)
**Findings:** 0 Critical, 4 Warning, 5 Info (wave 2 only)

### Summary

I read every listed file in full. I also read `ImportOrderHandler`, `OrdersSeedStep`, `OrderStore.TranslateSaveFailure`, the order and child EF configurations, and `.planning/REQUIREMENTS.md` SEC-08, to trace who can set the marker and who can save it.

**The security-critical seam (16-07) holds. I found no way for a server path to keep a forged stamp.** What I checked:

- The marker is a private field behind a get-only property. Only `Order.Import` (through the `internal` `ApplyImportStamp` on each part) and `CompanyExpense.Import` set it. EF does not map it (get-only, no column, no config), so a loaded entity is always unmarked.
- `IImportStampScope` has one registration in the production graph, `TryAddSingleton<..., NoImportStampScope>` in `AddCspsPersistence`. `NoImportStampScope` returns `false` and is `internal`. `ImportStampScopeTests` proves the running API resolves only that one.
- The interceptor reads `IsActive` once per save. With the scope off, any `Added` `IImportStamped` entry with the marker aborts the whole save with `InvalidOperationException` before a command is sent. The scan uses `Entries<IImportStamped>()`, which runs change detection first, so children added through a navigation (`Order.AddItem` and the like) are seen as `Added`. Refusal covers every entity that carries the marker, whatever its aggregate.
- Only `Added` entries can keep a stamp. A `Modified` or `Unchanged` entry cannot insert a row, and `Update()` on a keyed Guid entity gives `Modified`, which cannot create a record. So `Modified` versus `Added` is not a bypass in either direction. A marked entry that is not `Added` is simply stamped as a staff edit (see IN2-01).
- The entities that implement `IImportStamped` are exactly those that `Order.Import` and `CompanyExpense.Import` stamp: `Order`, `OrderItem`, `OrderDiscount`, `OrderPayment`, `OrderRefund`, `OrderExpense`, `CompanyExpense`. The other `IAttributedRecord` types (`OrderImage`, `MoneyTransfer`, content, users, quote requests) do not implement the marker, so they are always stamped from the actor and the clock. `OrderImage` is the one order child `Order.Import` never builds (images are not migrated, 16 D-17).
- `CheckAttributions` makes the marker all-or-nothing per order: no order stamp means no part stamp, and with an order stamp every kind needs exactly one stamp per part. A half-marked graph cannot be built.
- No SQL triggers, no inline SQL, no JSON columns, no `DateTime.Now`, no em or en dashes, and no local paths, names or secrets in the changed code.

**Plan 16-04 (shared contexts):** `ReadOnlyLegacyContext` overrides all four `SaveChanges` and `SaveChangesAsync` overloads, and both contexts derive from it. A diff of the five moved files against `4aa8a509` (rename-aware) shows only the namespace change, the base-class change, the removal of the duplicated save overrides, and one redundant `using` (IN2-02). No model content changed.

**Spot-check of `tools/Csps.LegacyFitCheck` and `tests/Csps.LegacyFitCheck.Tests` (`git diff 4aa8a509 HEAD`, 51 files):** every file other than the five moved context files differs only in `using` lines, with these exceptions, all intended or harmless:

- `tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs`: the known scan-path change. The credential scan now walks `tools/Csps.LegacyFitCheck` and `tools/Csps.Legacy.Shared`, and `ModelFile` is now the repo-relative shared path. `IsScanned` matches path segments (`bin`, `obj`, `Trial`), so it still works with repo-relative paths. The scan now includes the shared project, which is what it should do.
- `tests/Csps.LegacyFitCheck.Tests/ReadOnlyGuardTests.cs`: one new theory, `TheContextsShareTheReadOnlyBase`, from plan 16-04. Matches the plan.
- Several files lost a `using Csps.LegacyFitCheck.Source;` or gained `using Csps.Legacy.Shared.Source;`. Nothing else.

I found nothing beyond usings elsewhere in those 51 files.

No necessity findings. I re-read `necessity-review.md` against the new code. `IImportStampScope` has two real instantiations (the inactive default and the import tool's own), the `ReadOnlyLegacyContext` base has two derived contexts, and each guard is on data that crosses a trust boundary or a process boundary.

No Critical findings. The Warnings below are validation and test-strength gaps, not holes in the seam.

### Warnings

#### WR2-01: The `ImportedAttribution` gaps from WR-02 now reach every order and every order part

**File:** `src/Csps.Domain/Common/ImportedAttribution.cs:31` and `src/Csps.Domain/Orders/OrderImportChecks.cs:209`
**Issue:** This confirms the 16-08 SUMMARY answer: `Order.Import` inherits all three gaps from WR-02, and it now applies them to six record kinds (order, items, discounts, payments, refunds, order expenses). `CheckStamp` only wraps `ImportedAttribution.Check`, so each of these is accepted and saved:
- `CreatedAtUtc == default` (year 0001).
- `UpdatedAtUtc` set with `UpdatedById` null.
- `UpdatedById == Guid.Empty`. This is the worst of the three for an order, because the foreign key then fails at save time with a raw `DbUpdateException` (see WR2-02) instead of a validation error on a named path.
- A new case I did not list before: `UpdatedAtUtc` earlier than `CreatedAtUtc`. Nothing in `Check` or `CheckAttributions` compares them, and a part's created time is not compared with its order's. With `Order.Import`, a mapping slip puts "last changed before it was created" on screen for the order and its parts.
The state is the same as WR-02 (deferred to the owner), so this is a carry-over and not a new decision. It is listed again because the exposure is now six kinds, not one.
**Fix:** When the owner decides, put the rules in `ImportedAttribution.Check` so every factory gets them:
```csharp
if (attribution.CreatedAtUtc == default) return Reject(CreatedAtField, CreatedTimeRequired);
if (attribution.UpdatedById == Guid.Empty) return Reject(UpdatedByField, UpdaterInvalid);
if (attribution.UpdatedAtUtc is { } updated && updated < attribution.CreatedAtUtc) return Reject(UpdatedAtField, UpdateBeforeCreate);
```
Whether an update time with no updater is legitimate for legacy rows is the owner's call (the 16-08 SUMMARY says so too). Add the cases to `OrderImportAttributionTests` and `CompanyExpenseImportTests`.

#### WR2-02: `ImportOrderHandler` never checks that the people named by a stamp exist

**File:** `src/Csps.Application/Orders/ImportOrderHandler.cs:95`
**Issue:** `CheckReferencesAsync` checks the product types, payment methods, expense categories and the people on the payments, refunds, expenses and status history. It does not look at the stamp people (`Attribution.CreatedById`, `Attribution.UpdatedById`, and the same on every `*Attributions` list). All of them are foreign keys to the user table with no cascade (`OrderConfiguration` line 78, `OrderItem`, `OrderDiscount`, `OrderPayment`, `OrderRefund`, `OrderExpense` configs). An unknown id passes `Order.Import`, passes the handler's reference check, and fails inside `unitOfWork.SaveChangesAsync` as a `DbUpdateException` with a foreign key error. `OrderStore.TranslateSaveFailure` returns null for anything but the two unique indexes, so it is rethrown raw, after the transaction and the order number lock have started. Every other bad reference in this handler comes back as a 400 on its own path, with all failures together (the class doc says so). A bad stamp person is the one that breaks that promise, and it will do so in the 16-0x run, where a person-matching slip is the likeliest error.
**Fix:** In `CheckReferencesAsync`, add the distinct ids from `snapshot.Attribution` and the five stamp lists, with paths such as `attribution.createdById` and `paymentAttributions[1].updatedById`. Treat `LegacyHolder.Id` as known without asking (as `AddPersonFailureAsync` does), and look the rest up with `staff.GetStaffStateAsync`. Fail only when the state is null (unknown); do not apply the `CanPay` or `AllowInactivePeople` rule, because a creator who has since left is normal in legacy data. Add a handler test for an unknown creator on the order and on a part.

#### WR2-03: No test pushes an imported order graph, or a marked `Modified` record, through the real interceptor

**File:** `tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs:150`
**Issue:** The seam tests cover only `CompanyExpense` (one flat entity) and `ApplicationUser`. The 16-08 work is what puts the marker on a six-kind graph, and that graph is the thing the seam must handle: an `Order` with children added through navigation properties, all saved in one `SaveChangesAsync`. Nothing proves, through `RecordStampInterceptor` with a real database:
- an imported order with the scope off is refused as a whole, and no order row, no child row and no counter change is written;
- the same graph with the scope on keeps the creator and time on the order and on each of the five child kinds (the keep case uses `switch` on each entry, so this is where a child that is missing the marker would show up as an overwritten stamp);
- a graph where one child is unmarked (for example a child added with `Order.AddItem` to an imported order in the same save) still refuses with the scope off, and with the scope on stamps only that child from the actor and clock;
- a marked record in state `Modified` is not refused, and what happens to its stamps (see IN2-01).
`OrderImportAttributionTests` proves the domain side only (the marker and the values). The 16-07 SUMMARY and wave 1 IN-01 asked for the proof through the real interceptor; for orders it is missing. `OrdersSeedStep` and the 16-09 import will be the first real saves of this graph, and the first failure would be in the rehearsal.
**Fix:** Add to `RecordStampInterceptorTests` (or a new `OrderImportStampTests` next to it): build an order with `Order.Import(Full snapshot with stamps)`, add it to a context with `NoImportStampScope` and assert `InvalidOperationException` plus zero rows in `Orders`, `OrderItems`, `OrderPayments`, `OrderDiscounts`, `OrderRefunds` and `OrderExpenses`; repeat with `ActiveScope` and assert all six kinds read back with their legacy creator, created time, updater and updated time; add the mixed (one unmarked child) and the `Modified` cases.

#### WR2-04: The seam's guard-rail tests can be bypassed by ordinary syntax and cover only part of the surface

**File:** `tests/Csps.ArchitectureTests/ImportStampSeamTests.cs:56` and `tests/Csps.ArchitectureTests/LayerTests.cs:65`
**Issue:** The first test is the T-16-12 control ("no host code can switch the seam on") and it is a regex over source text. The pattern `\b(class|record|struct|interface)\s+\w+[^{;=]*?:[^{;=]*\bIImportStampScope\b` excludes `=` from everything between the type name and the colon. A primary constructor with a default value defeats it:
```csharp
internal sealed class AlwaysOn(bool unused = false) : IImportStampScope { public bool IsActive => true; }
```
Here the `=` sits before the `:`, so `[^{;=]*?` cannot reach the colon and the file is not flagged. The same holds for a record with a defaulted parameter. The scanner theory has five positive cases and none with a default value, so the test suite cannot see this. In the same area:
- The scan reads only `src/**/*.cs`. A type that arrives by another route (source generator output, a linked file, a NuGet package) is not seen.
- `ServerNeverNamesTheImportAttribution` checks only that Server types do not name `ImportedAttribution`. A controller could still take `OrderImportSnapshot` as a request body, or inject `ImportOrderHandler`, and System.Text.Json would bind an `Attribution` from the request without any Server type naming the record. The interceptor would still refuse the save (the real defense), so this is a gap in the test net, not an exploit.
- `ServerNeverImplementsTheImportStampScope` covers the Server assembly only; Infrastructure and Application are covered by the regex alone.
**Fix:** Replace the regex test with an assembly rule over the architecture that `LayerTests` already loads, which sees real types whatever the syntax:
```csharp
Classes().That().ImplementInterface(typeof(IImportStampScope))
    .Should().HaveFullName("Csps.Infrastructure.Persistence.NoImportStampScope").Check(Architecture);
```
Keep the regex test only if you want the source-text check as a second net, and add a defaulted-parameter case to its theory. Add `Types().That().Are(ServerLayer).Should().NotDependOnAny(typeof(OrderImportSnapshot)).AndShould().NotDependOnAny(typeof(ImportOrderHandler))` (and the `Order.Import` / `CompanyExpense.Import` callers if ArchUnitNET can express them), so a request cannot reach the import entry points at all.

### Info

#### IN2-01: A marked record that is `Modified` while the scope is on is stamped as a staff edit and loses its legacy updater

**File:** `src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs:67`
**Issue:** The keep path covers `Added` only. `_carriesImportStamp` stays true after the save, so if the import tool changes an imported order in a context that still tracks it (for example `Order.AddImage`, `ChangeStatus` or any call that ends in `Touch`), the entry becomes `Modified` with a changed `EditVersion`, and `StampUpdated` writes `UpdatedById = actor` (null in the tool, because `NoCurrentActor`) and `UpdatedAtUtc = now`. The legacy updater and update time are then replaced by "System at the import time". Today nothing in plans 16-01..16-08 does this (images are not migrated, D-17), and the 16-09 plan saves each order once, so it is not a live defect. It is unspecified behavior on the one record type that MIG-10 is about, and the seam's own doc says only that a "new record" keeps its stamps. The test suite does not pin either answer (WR2-03).
**Fix:** Decide the rule and write it down. Either make the doc state "an import must save each record once; changing an imported record afterwards is stamped as an edit", or skip `Modified` entries that carry the marker while the scope is on. Then pin it with the `Modified` case from WR2-03.

#### IN2-02: Redundant `using` of the file's own namespace

**File:** `tools/Csps.Legacy.Shared/Source/LegacyFullModel.cs:1`
**Issue:** After the move the file declares `namespace Csps.Legacy.Shared.Source;` and also starts with `using Csps.Legacy.Shared.Source;`. The `using` does nothing (the original had no such line; the move script added it). `Directory.Build.props` sets `EnforceCodeStyleInBuild` and `TreatWarningsAsErrors`, so this is one `IDE0005` setting away from a build break.
**Fix:** Delete line 1.

#### IN2-03: `ApplyImportStamp` and its field are copied into seven classes

**File:** `src/Csps.Domain/Orders/Order.cs:162`, `OrderItem.cs:74`, `OrderDiscount.cs:62`, `OrderPayment.cs:83`, `OrderRefund.cs:74`, `OrderExpense.cs:79` (and `CompanyExpense.cs`)
**Issue:** The same `_carriesImportStamp` field, `CarriesImportStamp` property and six-line `ApplyImportStamp` body appear in every record type. A change to the stamp rule (for example the normalization to UTC, or a future `UpdatedAtUtc` rule from WR2-01) has to be made seven times, and one missed copy would be a silent, per-kind stamp difference that the position-based tests catch only if they use that kind. Low risk today because the tests assert all five child kinds.
**Fix:** Leave it if the owner prefers explicit types. If not, add one `ImportedAttribution.ApplyTo(Action<Guid?, DateTimeOffset, Guid?, DateTimeOffset?> set)` helper, or a small internal static `ImportStamps.Apply(IAttributedRecord)` that sets through an interface with setters, so the UTC and null handling lives once.

#### IN2-04: Docs and messages around the new stamps are stale or inline

**File:** `src/Csps.Domain/Orders/Order.cs:368`, `src/Csps.Domain/Orders/OrderItem.cs:7` (and the same sentence in the other part classes), `src/Csps.Domain/Orders/OrderImportChecks.cs:193`
**Issue:** (a) The `Order.Import` summary still says "Nothing is saved and nothing is audited" and never mentions that a snapshot with an attribution marks and stamps the order and its parts. (b) Each part's summary says who added it and when "are set only by the database layer (SEC-08)". That is now true only when the scope is off; the import factory also sets them (kept only while the scope is active). SEC-08 itself was amended for this (D-40), so the code comments should agree with it. (c) `CheckAttributions` builds `$"Give one stamp for each {noun}."` inline, while its sibling message is the const `AttributionNeedsOrder`; the other messages in this class are consts.
**Fix:** One sentence on `Order.Import` ("With an attribution, the order and each part carry the legacy creator and times and are marked; only an import scope lets a save keep them"). Reword the part summaries to "set by the database layer, or by the import factory (SEC-08, 16 D-40)". Move the per-kind message to a const format string.

#### IN2-05: Two assertions in the forged-body tests cannot fail

**File:** `tests/Csps.Server.IntegrationTests/CompanyExpenses/CompanyExpenseAttributionTests.cs:72` and `:86`, and the same pattern in `OrderAttributionTests.cs` and `MoneyTransferAttributionTests.cs`
**Issue:** `body.ContainsKey("legacyId").ShouldBeTrue()` (and the two siblings) asserts the test's own dictionary, one line after the test built it. And `row.CarriesImportStamp.ShouldBeFalse()` is read off an entity loaded from the database, which is always unmarked because the marker is never stored, so it passes whatever the server did. The assertions that do the work are the real ones: stored creator, created time (in range of the clock), null updater and updater time, and `LegacyId` null. The extra lines add noise and a false sense of coverage.
**Fix:** Delete the `ContainsKey` lines and the `CarriesImportStamp` assertion on a reloaded row. Keep the creator, time and `LegacyId` checks.

---

_Wave 2 reviewed: 2026-12-15T19:45:53-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 2 outcomes (orchestrator, 2026-12-15)

| Finding | Outcome |
|---|---|
| WR2-01 | Deferred to the owner, together with WR-02 (import stamp checks). Raised at the 16-12 checkpoint. |
| WR2-02 | Deferred to 16-14 (the plan that wires stamps into the order import path): check stamp user ids in `ImportOrderHandler.CheckReferencesAsync` so a bad id returns the combined 400, test first. |
| WR2-03 | Deferred to 16-13/16-14: push an imported Order graph through the real interceptor (scope off refuses, scope on keeps, mixed children). |
| WR2-04 | Deferred to the owner at the 16-12 security review: harden the seam source scan (ArchUnit over real types) and stop Server from taking the import types. |
| IN2-01 | Deferred to the owner at 16-12: behavior for a marked record that is Modified while the scope is on. |
| IN2-02 | Accepted as is: a harmless redundant using. Tidy on the next touch of that file. |
| IN2-03 | Accepted as is: the copied helper is small and internal. |
| IN2-04 | Deferred to 16-14 (next touch of `Order.Import`): refresh the doc comments and move the message to a const. |
| IN2-05 | Deferred to 16-13/16-14: replace the two assertions that cannot fail with ones that can. |
