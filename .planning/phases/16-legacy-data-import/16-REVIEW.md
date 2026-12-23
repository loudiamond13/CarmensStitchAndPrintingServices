---
phase: 16-legacy-data-import
created: 2026-12-15T19:30:00-06:00
updated: 2026-12-23T09:43:16-06:00
reviewed: 2026-12-15T19:45:53-06:00
depth: standard
files_reviewed: 98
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
  - src/Csps.Infrastructure/Persistence/UnitOfWorkRegistration.cs
  - tests/Csps.ArchitectureTests/InfrastructureInternalsTests.cs
  - tests/Csps.ArchitectureTests/ReleaseBuildTests.cs
  - tests/Csps.ArchitectureTests/SeamFixtures.cs
  - tests/Csps.Infrastructure.IntegrationTests/Persistence/OrderImportStampTests.cs
  - tests/Csps.Legacy.Shared.Tests/LegacyTimeRulesTests.cs
  - tests/Csps.LegacyMigration.Tests/BackupGuardTests.cs
  - tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs
  - tests/Csps.LegacyMigration.Tests/EndToEndTests.cs
  - tests/Csps.LegacyMigration.Tests/FirstWriteGuardTests.cs
  - tests/Csps.LegacyMigration.Tests/FreshReadTests.cs
  - tests/Csps.LegacyMigration.Tests/ImporterTests.cs
  - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
  - tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs
  - tests/Csps.LegacyMigration.Tests/RunAuditEntryTests.cs
  - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
  - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
  - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
  - tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs
  - tools/Csps.LegacyMigration/RunLog.cs
  - src/Csps.Infrastructure/Seeding/BootstrapManagerOptions.cs
  - src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs
  - tools/Csps.LegacyMigration/Program.cs
  - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs
  - tools/scripts/Invoke-LegacyRehearsal.ps1
  - tools/scripts/Restore-LegacyReceipt.ps1
  - docs/operations/bootstrap-manager.md
  - docs/operations/legacy-rehearsal.md
  - tests/Csps.Infrastructure.IntegrationTests/Seeding/BootstrapManagerTests.cs
  - tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs
  - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs
  - tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs
  - tools/Csps.LegacyMigration/Importing/OrderImporter.cs
  - src/Csps.Server/Testing/TestingHostRegistration.cs
  - tests/Csps.Infrastructure.IntegrationTests/Persistence/ImportSavesOnceTests.cs
  - tests/Csps.ArchitectureTests/PortableTestAddressTests.cs
findings:
  critical: 1
  warning: 60
  info: 109
  total: 170
  wave1: 9
  wave2: 9
  wave3: 11
  wave4: 8
  wave5: 14
  wave6: 21
  wave7: 16
  wave8: 14
  wave9: 14
  wave10: 8
  wave11: 12
  wave11_16_28: 9
  wave12_16_29: 11
  wave13_16_30: 8
  wave14_16_31: 6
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

## Wave 3 review

*Created: 2026-12-15T22:41:00-06:00 · Updated: 2026-12-15T22:41:00-06:00*

**Reviewed:** 2026-12-15
**Depth:** standard
**Plans:** 16-05 (legacy test kit and shared tests project), 16-10 (company expense import, `MoneyTransfer.Import`)
**Files Reviewed:** 40 (the listed set; the moved fit-check files only for usings and lost content)
**Findings:** 0 Critical, 4 Warning, 7 Info (wave 3 only)

### Summary

I read every listed `src/` file and every new test in full, plus `CspsUnitOfWork`, `RecordStampInterceptor`, `CompanyExpense.Import`, `ImportedAttribution` and the unchanged seam tests, to trace what the new code relies on.

**The SEC-08 seam is not weakened.** `RecordStampInterceptor`, `NoImportStampScope`, `IImportStampScope`, `DependencyInjection` and `ImportStampSeamTests` have no change in `git diff 90bdb149 HEAD`. The only test code that implements `IImportStampScope` is the private `ActiveScope` in `ImportCompanyExpensesTests`, and it lives under `tests/`, which the source scan of `src/` does not cover and which no host loads. `MoneyTransfer` now carries the marker, and the interceptor reads it through `Entries<IImportStamped>()`, so an imported transfer saved with the scope off is refused like any other marked record. No SQL triggers, no inline SQL in app code (the store uses LINQ with `IgnoreQueryFilters(["SoftDelete"])`), no JSON columns, no `DateTime.Now`, and no em or en dashes in the changed code. The handler does not take `IAuditTrail`, so D-29 holds. Money rules in `MoneyTransfer.Import` match the plan: sides differ, amount above zero with two decimals, note of 200 characters, no balance, active or future-date check.

**Re-run safety, as built:** the present-id lookup runs inside the transaction, ignores the soft-delete filter, and the filtered unique index `UX_CompanyExpenses_LegacyId` backs it. A repeated id inside one batch is refused before any write. A rule failure adds nothing (build all, then add). A failed save rolls the whole batch back. These all work. The Warnings below are about error reporting, leftover tracker state and unpinned guards, not about data loss.

**Plan 16-05 (test kit):** the move is clean.
- Test count is unchanged: `Csps.LegacyFitCheck.Tests` 614 before, 549 after, plus `Csps.Legacy.Shared.Tests` 65, which makes 614 (16-05 SUMMARY). I re-counted by file. The two raw-SQL facts became one theory with two cases, so no case was lost. `LegacySourceTests` and the other 9 theory and fact counts match.
- A `diff --strip-trailing-cr` of the three moved test files against `90bdb149` shows only the namespace, the `using` swap and that theory merge.
- The 22 untouched fit-check files differ only in `using` lines. The one other change, `ToolSourceRulesTests`, only retargets and shrinks the raw-SQL allow list; the "list can only shrink" rule still holds because both remaining entries still hold raw SQL.
- CI runs the new project (`ci.yml:142`, inside the `3 integration tests` step, full mode), and `CiWorkflowTests.IntegrationTestsRunTheSharedLegacyTests` pins the line. `docs/operations/ci.md` matches. `Csps.slnx` and `SolutionLayoutTests` list both new projects.

No necessity findings. I read `necessity-review.md`; each new guard sits on a trust or process boundary.

No Critical findings.

### Warnings

#### WR3-01: A rule failure in the expense batch does not say which row failed

**File:** `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:48` (and the pinning assertion in `tests/Csps.Application.UnitTests/Expenses/ImportCompanyExpensesHandlerTests.cs:73`)
**Issue:** `CompanyExpense.Import` returns field errors keyed `description`, `amount`, `notes` and so on. The handler returns `imported.Error` unchanged, with no row index and no legacy id. For a batch of up to 189 rows, "Keep the description to 200 characters or fewer." with key `description` does not tell the operator which legacy row to fix. The duplicate-id refusal in the same handler does use `[index].legacyId` paths, and `ImportOrderHandler` reports every failure together on named paths, so this is the odd one out. It also stops at the first bad row, so a run with several bad rows needs one pass per row, each pass after a full rollback. The unit test asserts the bare key `ExpenseRules.DescriptionField`, so the gap is pinned.
**Fix:** Build every row first, collect failures, and prefix each key with the row path, then return one `Error.Validation` with all of them:
```csharp
var failures = new Dictionary<string, string[]>();
for (var index = 0; index < batch.Count; index++)
{
    var row = batch[index];
    if (present.Contains(row.LegacyId)) { continue; }
    var imported = CompanyExpense.Import(...);
    if (imported.IsFailure)
    {
        foreach (var (field, messages) in imported.Error.FieldErrors ?? new Dictionary<string, string[]>())
        {
            failures[$"[{index}].{field}"] = messages;
        }
        continue;
    }
    built.Add(imported.Value);
}
if (failures.Count > 0) { return Result.Failure<CompanyExpenseImportResult>(Error.Validation(ExpenseErrors.ValidationCode, ExpenseErrors.ValidationMessage, failures)); }
```
Update the unit test to expect `[1].description` and add a case with two bad rows.

#### WR3-02: A failed save leaves the failed rows tracked, so the next batch on the same scope saves them again

**File:** `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:56` with `src/Csps.Infrastructure/Persistence/CspsUnitOfWork.cs:30`
**Issue:** `CspsUnitOfWork.SaveChangesAsync` clears the change tracker only for the translated failures (category, order list, order number, deadlock). Any other `DbUpdateException` (a missing payer, category or stamp user, or the legacy id unique index) is rethrown with `throw;` and the Added expenses stay in the context. The transaction rolls back, but the entities are still `Added`. If the caller catches the error and imports the next batch on the same scope or context, `SaveChangesAsync` inserts the failed rows again together with the new ones, so the second batch fails with the same error, or worse, partly succeeds for a wrong reason. The handler's own doc promises that a failed save keeps none of the rows. The integration test `AStampUserThatDoesNotExistFailsTheSaveAndNothingOfTheBatchIsKept` builds a fresh service scope per call, so it never sees this. This is the exact flow the 16-20 tool will have if it catches and continues, or if it holds one scope for the whole run.
**Fix:** Pick one and test it:
1. In `CspsUnitOfWork`, clear the tracker before rethrowing the untranslated `DbUpdateException` (`context.ChangeTracker.Clear(); throw;`). The translated branch already does it, so this makes the behavior uniform.
2. Or state in the handler doc and in the 16-20 plan that the tool opens one scope per batch, and add an integration test that runs a failing batch and then a good batch on the same scope.
Option 1 is the safer default. Add the same-scope test either way.

#### WR3-03: `MoneyTransfer` now carries the import marker, but nothing proves the seam for it and nothing pins who may carry it

**File:** `src/Csps.Domain/Money/MoneyTransfer.cs:10` and `tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs`
**Issue:** This is the WR2-03 pattern again, now for a third record type. `MoneyTransferImportTests` proves only the in-memory marker and values. No test saves an imported transfer through `RecordStampInterceptor`, so these claims have no proof for transfers: the scope off refuses the save and writes no row; the scope on keeps the creator, created time, updater and update time; the marker is not stored (no `CarriesImportStamp` column, which depends on EF skipping a get-only property whose name matches the `_carriesImportStamp` field, the same convention that `CompanyExpense` relies on). In addition, no architecture test lists the types that implement `IImportStamped` (the only test reference is the generic constraint in `OrderImportAttributionTests`). The set is now eight types and grows by one with each plan; a new implementer gets no seam test and nothing fails. Wave 2's reasoning for the seam ("the entities that implement the marker are exactly those the factories stamp") is true today only by inspection.
**Fix:** Add a transfer case next to the expense cases in `RecordStampInterceptorTests` (scope off throws and writes nothing; scope on keeps all four stamps; reload shows the values and no extra column). Add an ArchUnitNET rule in `LayerTests` or `ImportStampSeamTests` that the implementers of `IImportStamped` are exactly `Order`, `OrderItem`, `OrderDiscount`, `OrderPayment`, `OrderRefund`, `OrderExpense`, `CompanyExpense` and `MoneyTransfer`, so adding a ninth needs a deliberate edit and a seam test.

#### WR3-04: The "never registered in the server" gate for the import handler is a one-time grep, not a test

**File:** `.planning/phases/16-legacy-data-import/16-10-PLAN.md` (acceptance greps), `tests/Csps.ArchitectureTests/LayerTests.cs:65`
**Issue:** T-16-19 (a high-severity threat) is mitigated by "not registered in the server", checked once by `grep` in the plan. No test in the repo names `ImportCompanyExpensesHandler`. `LayerTests` forbids Server types from depending on `ImportedAttribution`, but a line such as `services.AddScoped<ImportCompanyExpensesHandler>()` or a constructor that takes the handler names the handler, not the attribution, so that rule does not trip. There is a live precedent: `OrdersApplicationRegistration.cs:75` already registers `ImportOrderHandler` in the server (for `TestingOrdersController`). A later plan that copies that pattern for expenses would pass every test. The seam would still refuse the save (the real defense), so this is a thin gate, not an open hole.
**Fix:** Add to `LayerTests`: `Types().That().Are(ServerLayer).Should().NotDependOnAny(typeof(ImportCompanyExpensesHandler)).Check(Architecture)`. For the registration line (which `NotDependOnAny` may not see inside a method body), also add a text scan of `src/Csps.Server/**/*.cs` for `ImportCompanyExpensesHandler`, or move the check into `ImportStampScopeTests` by resolving the handler from the running API and asserting it is not registered.

### Info

#### IN3-01: 16-10 inherits WR-02, WR2-01 and WR2-02, and widens the last one to the payer and the category

**File:** `src/Csps.Domain/Money/MoneyTransfer.cs:219`, `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:11`, `tests/Csps.Infrastructure.IntegrationTests/Expenses/ImportCompanyExpensesTests.cs:117`
**Issue:** `MoneyTransfer.Import` calls `ImportedAttribution.Check`, so it accepts a default created time, an update time with no updater, `Guid.Empty` as updater, and an update before the creation (WR-02, WR2-01). The 16-10 SUMMARY says so. The expense handler checks no reference (WR2-02): not only the stamp users but also `PaidByUserId` and `CategoryId` go straight to the database and fail as a raw `DbUpdateException` that rolls the whole batch back. For orders, `ImportOrderHandler` checks categories and payers up front; the expense path does not, so a single mapping slip on one of 189 rows costs the whole batch and gives the operator a foreign key message. The integration test pins the raw exception type, so a later fix has to change that test on purpose.
**Fix:** No new decision. When the owner settles WR-02 and WR2-02, apply them here too: check the distinct payer, category, creator and updater ids in the handler (treat `LegacyHolder.Id` as known) and return them on indexed paths with the WR3-01 fix.

#### IN3-02: A lost race on the legacy id comes back as a raw database exception

**File:** `src/Csps.Infrastructure/Expenses/CompanyExpenseStore.cs:33`
**Issue:** The lookup and the insert run at READ COMMITTED, so two runs that start together can both see an id as missing. The filtered unique index stops the second insert, so data stays correct, but the loser gets a `DbUpdateException` naming an index, not a plain result, and `CompanyExpenseStore` has no `TranslateSaveFailure` as `OrderStore` has. The 16-10 SUMMARY notes it. The import tool is a single process by design, so the risk is low.
**Fix:** Either accept it and say so in the 16-20 runbook ("do not start two imports"), or add a `TranslateSaveFailure` for index `UX_CompanyExpenses_LegacyId` and have the handler treat that as "someone else imported it, skip".

#### IN3-03: "Delete forever" in the bin makes the row vanish from the re-run check

**File:** `src/Csps.Infrastructure/Expenses/CompanyExpenseStore.cs:38`
**Issue:** D-05 covers a soft-deleted import. `PermanentlyDeleteCompanyExpenseHandler` removes the row for good, and then the legacy id is gone from the table, so a later re-run creates the expense again. D-05 says the live database holds no data during the import, so this should not happen before cutover, but the rehearsal and any second run after staff start cleaning up can resurrect rows silently.
**Fix:** Decide and write it down. Either the runbook says "never run the import against a database staff have started using", or keep a tombstone of legacy ids on permanent delete. No code change needed if the owner accepts the first.

#### IN3-04: Integration tests miss two real cases

**File:** `tests/Csps.Infrastructure.IntegrationTests/Expenses/ImportCompanyExpensesTests.cs:25`
**Issue:** No test puts a staff-made expense (`LegacyId` null) in the table before the import. `FindPresentLegacyIdsAsync` projects `expense.LegacyId!.Value` from a nullable column through a `List<int?>.Contains`, so a null row meeting the filter would throw; the passing tests never test the case that is normal in a real database. There is also no test for the unique-index race (IN3-02) or for a failed batch followed by a good one on the same scope (WR3-02).
**Fix:** Add a fact that creates one expense through `CompanyExpense.Create`, then imports ids 11 and 12 and re-runs; assert the counts and the staff row untouched.

#### IN3-05: A null element in the batch fails with a bare `NullReferenceException`

**File:** `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:68`
**Issue:** `ArgumentNullException.ThrowIfNull(batch)` guards the list but not its items. A null row reaches `batch[index].LegacyId`. Low impact: the caller is the tool.
**Fix:** In `FindRepeatedLegacyId`, return a validation error for a null element on `[index]`, or add one `ArgumentException` check; add a unit fact.

#### IN3-06: The `MoneyTransfer` class summary is now stale

**File:** `src/Csps.Domain/Money/MoneyTransfer.cs:8`
**Issue:** The class summary still says the attribution members "are set only by the database layer from the token and the clock (SEC-08)". `Import` now sets them too. Same pattern as IN2-04.
**Fix:** Reword to "set by the database layer, or by `Import` (kept only while an import scope is active, SEC-08, 16 D-40)". Also note on `Import` that a transfer has no legacy id column, so unlike the expense import it has no re-run key; that is fine while it is uncalled (15 D-36) and matters if it is ever wired in.

#### IN3-07: CI lists each test project by hand, and one existing project is already missing

**File:** `.github/workflows/ci.yml:139` and `tests/Csps.ArchitectureTests/CiWorkflowTests.cs:366`
**Issue:** `CiWorkflowTests` pins one line per project (a new fact per project). Nothing checks that every `tests/*Tests` project in `Csps.slnx` is run. That is how `tests/Csps.CiMailbox.Tests` (in `Csps.slnx` line 15) is not run by any `dotnet test` line in the workflows (pre-existing, outside this wave), and how the next project, `Csps.LegacyMigration.Tests` (already named in `Csps.Legacy.Testing.csproj`'s `InternalsVisibleTo`), can be forgotten. Wave 3 itself did add its line correctly.
**Fix:** Add one architecture fact that reads `Csps.slnx` and fails when a `tests/<name>Tests` project has no matching `dotnet test --project tests/<name>` line in `ci.yml`, with `Csps.CiMailbox.Tests` either added to CI or listed as an explicit, dated exception. Then the per-project facts can go.

---

_Wave 3 reviewed: 2026-12-15T22:41:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 3 outcomes (orchestrator, 2026-12-15)

| Finding | Outcome |
|---|---|
| WR3-01 | Deferred to 16-14 (the plan that calls the expense import): report the row's legacy id with each rule failure so the operator can find it. Error wording for the operator goes to the owner if it changes staff-visible copy. |
| WR3-02 | Deferred to 16-14: use a fresh scope per batch (or clear tracked rows after a failed save), test first. |
| WR3-03 | Deferred to 16-13/16-14 with WR2-03: one test that saves imported records through the real interceptor, plus an architecture test pinning the `IImportStamped` implementers. |
| WR3-04 | Deferred to the owner at the 16-12 security review, with WR2-04: turn the "import handlers stay out of the server" rule into a test, and confirm whether the existing `ImportOrderHandler` server registration is intended. |
| IN3-01 | Deferred to the owner with WR-02/WR2-01/WR2-02. |
| IN3-02 | Accepted: a lost race leaves data correct and a re-run fixes it. |
| IN3-03 | Deferred to the owner at 16-12: whether a permanently deleted imported row may come back on a re-run. |
| IN3-04 | Deferred to 16-14: add a test with a staff-made expense in the table. |
| IN3-05 | Deferred to 16-14: refuse a null element in the batch. |
| IN3-06 | Deferred to 16-14: refresh the `MoneyTransfer` class doc. |
| IN3-07 | Recorded as a follow-up: `Csps.CiMailbox.Tests` is not run by CI (older than this phase). The forward `InternalsVisibleTo` is expected; 16-13 creates that project. |

## Wave 4 review

*Created: 2026-12-15T23:34:32-06:00 · Updated: 2026-12-15T23:34:32-06:00*

**Reviewed:** 2026-12-15
**Depth:** standard
**Plans:** 16-09 (people matcher move, `LegacyPeople`, IN-05). Plan 16-12 was docs only and is skipped.
**Files Reviewed:** 23 changed files under `src/`, `tools/` and `tests/` in `git diff 91ded287 HEAD -- . ':!.planning'`, plus `StaffMoneyReader`, `IStaffMoneyReader`, `BalancePreview.Route`, `ReviewRunner` and `ReadOnlyCommandGuard` to trace what the new code relies on.
**Findings:** 0 Critical, 3 Warning, 5 Info (wave 4 only)

### Summary

**The move did not change matching behavior.** I diffed the moved files against `git show 91ded287:<path>` with line endings stripped. `PeopleProposal.cs` and `LegacyDates.cs` differ only in the `namespace` line. `LegacyPersonResolver.Resolve` now calls the new `Find` and returns `.UserId`. I walked both branches (user name held by one, by many, by none; display name held by one, by many, by none) and every answer matches the old method. The `PeopleProposalTests` rename is 97% similar; the only change is the new `using` lines, the namespace and one added fact. The fit-check files that use the moved types differ only in `using` lines. `LiveCopyReader.ReadStaffAsync` keeps its old signature. `StaffReader.ReadStaffAsync` is the old body, line for line.

**`LegacyPeople` against the cases you named** (traced in code, and checked against the 20 new facts):
- Blank, null, tab or newline only: `person.blank`, holder. Correct.
- Unknown name: `person.unknown-name`, holder. Correct.
- Ambiguous: a user name or display name held by two legacy users gives `person.ambiguous` through `Find(...).Shared`. One legacy user that fits two staff accounts, or two legacy users that claim one account, give `person.ambiguous` through `PeoplePair.Ambiguous`. Both go to the holder. Correct.
- Email-only: text equal to a legacy email and to no user name or display name gives `person.email-only`, holder. This matches `BalancePreview.Route`, which also sends it to the holder, so the preview and the import agree.
- Deleted account: `PeopleProposal` drops `IsDeleted` staff from both indexes (15 D-58), so the pair has no staff id and `Resolve` returns holder with `person.unmatched`. Correct. A deleted account never reaches `LiveStaff` matching, so `InactiveAccount` is never true for one.
- Deactivated account: kept, `InactiveAccount == true` (15 D-43). Correct.
- The plan's behavior list says "deactivated or deleted ... kept and flagged". The SUMMARY records why the code follows D-58 instead and the plan line and T-16-16 are stale on that point. D-58 is later and narrower, so the code is right.

**Test count did not drop.** `Csps.LegacyFitCheck.Tests` 549 to 506 (45 `PeopleProposalTests` cases moved out, 2 new `ConstraintCatalogTests` in). `Csps.Legacy.Shared.Tests` 65 to 131 (45 moved in, 1 new proof fact, 20 `LegacyPeopleTests`). 506 + 131 = 637, and 549 + 65 = 614, so the net is +23. I recounted from the attribute lines at `91ded287` and at HEAD: 357 facts and 192 inline rows give 549 before; 330 facts and 176 rows give 506 after. The shared project's remaining 9 are member-data theories, the same 9 on both sides. I did not run the suite.

**Read-only guard and raw SQL.** `ReadOnlyCommandGuard` is untouched and still refuses anything that is not a LINQ `SELECT`. The only new database reads are LINQ over a new keyless view of `sys.foreign_key_columns` and the `ObjectId` column on `sys.objects`, both through `DiscoveryDbContext`, which carries the guard. No `ExecuteSql`, `FromSql` or `SqlQuery` was added in `src/` or `tools/`. The new test DDL goes through `fake.ExecuteTestSqlAsync`, the same helper the other 14 cases in that file use. No SQL trigger, no JSON column, no `DateTime.Now`.

**Test data is clean.** Added lines hold only `@example.invalid` emails, made-up names (Ada Example, Bea, Zed Zero), fixed GUIDs, and `Sentinel*` table names. No real names, no server names, no local paths, no em or en dashes.

No necessity findings. I read `necessity-review.md`; the `LegacyPeople` branches each guard a case the data can produce.

No Critical findings. The Warnings are about the visibility change, a missing run-time check that the import credits the people the owner confirmed, and a test that cannot fail for half of its inputs.

### Warnings

#### WR4-01: `InternalsVisibleTo Csps.Legacy.Shared` opens every Infrastructure internal, and it is not needed

**File:** `src/Csps.Infrastructure/Csps.Infrastructure.csproj:23-24`, `tools/Csps.Legacy.Shared/People/StaffReader.cs:19`
**Issue:** The widening exists for one line: `new StaffMoneyReader(context)` in `StaffReader`. But `IStaffMoneyReader` is a public interface in `Csps.Application.Ports`, `CspsDbContext` is public, and the fit-check (which already has its own grant) builds `new StaffMoneyReader(context)` itself at `LiveCopyReader.cs:56`. So the shared library can take the reader as a parameter and needs no grant.
With the grant, `Csps.Legacy.Shared` (and any code added to it, including the 16-13 and 16-14 import code that will sit next to it) can name every internal type in Infrastructure: `CspsUnitOfWork`, the stores (`OrderStore`, `CompanyExpenseStore`), `RecordStampInterceptor`, `NoImportStampScope` and the other readers. The SEC-08 seam is still enforced at save time, so this is not an open hole. It does remove one layer: nothing now stops a future change to the shared library from reaching a write path that a read-only helper never needed. No test or architecture rule pins the list of assemblies Infrastructure trusts, so the next plan can add another grant with no review trigger. The plan also asked the owner to look at this src change; it is easy to avoid instead.
**Fix:**
1. Change `StaffReader.ReadStaffAsync` to take the reader: `ReadStaffAsync(IStaffMoneyReader reader, CspsDbContext context, CancellationToken cancellationToken)`, and call `reader.ListStaffPeopleAsync`.
2. In `LiveCopyReader.ReadStaffAsync` pass `new StaffMoneyReader(context)`. That file already has the grant through `Csps.LegacyFitCheck`.
3. Delete the two added lines in `Csps.Infrastructure.csproj`. The `StaffReader` test in `PeopleProposalTests` only checks the assembly name, so it needs no change.
4. Add one ArchUnitNET or text fact that lists the `InternalsVisibleTo` entries of `Csps.Infrastructure.csproj` (today: `Csps.Infrastructure.IntegrationTests`, `Csps.EmailPreview`, `Csps.LegacyFitCheck`), so a new grant needs a deliberate edit to that test.

#### WR4-02: Nothing checks at run time that `LegacyPeople` credits the people the owner confirmed, and the result drops the role flag and the match rule

**File:** `tools/Csps.Legacy.Shared/People/LegacyPeople.cs:63` and `:100-103`
**Issue:** `Build` calls `PeopleProposal.Build` with `PeopleOverrides.Empty` and keeps only `proposal.Pairs` in a private dictionary. `Resolve` returns the staff id, one reason key and `InactiveAccount`. It discards `RoleCheck` (the 15 D-08 flag), `MatchedBy` (email, user name or display name) and the proposal counts. The approved matcher pairs by email, then user name, then display name, so a display-name coincidence credits real money to a staff account. 15 D-30 confirmed the pairs for the data as it was on 2026-12-11 (one match by email, four to the holder, none ambiguous, no overrides). The import will run against the live staff list as it is at cutover. If staff changed in between (a new Admin with the same first and last name as a legacy user, an account reactivated, a deleted account restored), the matcher can produce a different pair, and `Resolve` will credit it with `person.matched` and no signal. The threat T-16-16 (high, "crediting the wrong staff member") says "only the approved email pairing credits a staff account", which is not what the code does: user name and display name credit as well. The SUMMARY admits this under "Wider matcher than email". The only mitigation is the owner's one-time pair confirmation, and no code ties the import to it.
**Fix:** Expose what is needed to compare, and make the import tool compare:
```csharp
/// <summary>Gets the proposed pairs, in pseudonym order, for the confirmation check.</summary>
public IReadOnlyList<PeoplePair> Pairs { get; }
public PeopleCounts Counts => _proposal.Counts;
```
In plan 16-14 (or 16-18), have the tool refuse a real run when `Counts` differ from the confirmed counts in `docs/` or the private pairs file (matched by email N, by user name 0, by display name 0, ambiguous 0, role flags 0), and print only the counts. Add a fact: one display-name-only match and one role-flagged match are both visible in `Counts`. Also fix the T-16-16 wording in the plan, or record it as accepted by the owner.

#### WR4-03: `ThePeopleWhoMatchAreTheSameOnesTheLegacyPersonResolverFinds` asserts nothing for most of its inputs

**File:** `tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs:197-224`
**Issue:** The loop checks `LegacyPeople.Resolve(text)` only when `LegacyPersonResolver.Resolve` returned null. For `"ada"`, `"Ada Example"` and `"Cy Example"` the resolver finds a user, so nothing is asserted for them. The one real assertion afterwards is `Cy Example` gives `Unmatched`. A change that made `LegacyPeople` ignore the resolver and match by some other rule for found users would pass. The plan's behavior line was "same results as `LegacyPersonResolver`" and this fact is the only test of it. It also does not compare with `BalancePreview.Route`, which is the second half of "the preview and the import never disagree" (15 D-59).
**Fix:** Assert both directions for each text. For found users, check the result is the staff id of the pair or `Unmatched`, never `Blank`, `UnknownName` or `EmailOnly`. Better, build the expected answer from `PeopleProposal.Build` pairs through the same lookup `BalancePreview.Route` uses and assert equality for every text, including the staff-less and shared cases:
```csharp
var expected = found is { } id && staffByLegacyUser.TryGetValue(id, out var staff) ? staff : LegacyHolder.Id;
people.Resolve(text).UserId.ShouldBe(expected, text);
```

### Info

#### IN4-01: A deleted staff account and "no staff account" share the key `person.unmatched`

**File:** `tools/Csps.Legacy.Shared/People/LegacyPeople.cs:97-103`, `tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs:183-195`
**Issue:** The code is right under 15 D-58 (a deleted account goes to the holder). But the report in plan 16-18 will count reason keys, and a legacy user whose only staff match is a deleted account looks the same as a legacy user nobody matches. The owner then cannot see that a person who used to be staff is being sent to the holder. `PeopleProposal` drops the deleted account before matching, so it is not visible in the proposal either.
**Fix:** Optional, no ruling needed because no data changes: add a count (not a new reason key) of legacy users whose email, user name or display name equals a deleted staff account, or add `person.deleted-account` to `ReasonKeys` and set it when a deleted `LiveStaff` has the same email. If the owner does not want this, say so in the 16-18 report notes. Also update the stale plan line and T-16-16 about "deleted ... kept and flagged".

#### IN4-02: The foreign key pair query reads every schema, and the old `dbo` filter is now applied by constraint name only

**File:** `tools/Csps.LegacyFitCheck/Discovery/ConstraintCatalog.cs:143-153` and `:160`
**Issue:** The old code read `KEY_COLUMN_USAGE` and `REFERENTIAL_CONSTRAINTS` filtered to schema `dbo`. The new `ForeignKeyColumnsAsync` reads `sys.foreign_key_columns` joined to `sys.objects` for all schemas, and `ForeignKeys` then keeps a pair when `deleteRules` (built from the `dbo`-only references) has the same constraint name. Constraint names are unique per schema, not per database, so a foreign key in another schema with the same name as a `dbo` one would add its column pairs to the `dbo` fact. Table names are also joined without a schema, as before. The legacy restore has one schema today, so this does not bite, but the tool's output is the evidence the owner signs off on.
**Fix:** Join `sys.tables` with its `schema_id` (or add `SchemaId` to `CatalogTableRow` and a `sys.schemas` view) and keep only rows where the child table schema is `dbo`, or key `deleteRules` by `(schema, name)`. Add a fact with a second schema that reuses a `dbo` foreign key name.

#### IN4-03: The "cannot write" proof for `LegacyPeople` checks only parameter and field types of one class

**File:** `tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs:236-252`
**Issue:** The reflection test lists the parameter types of `LegacyPeople`'s own methods and constructors and its field types, and fails on `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore.Identity` or `Csps.Infrastructure.Persistence` types. It cannot see a local variable, a call to a static helper, or a return type. It also does not cover the rest of `tools/Csps.Legacy.Shared/People/`, where `StaffReader` legitimately takes a `CspsDbContext`. The plan's other proof is a one-time grep. A later edit that adds `UserManager` use inside `Resolve` would pass the test.
**Fix:** Add a text scan like the one `ToolSourceRulesTests` runs: read `tools/Csps.Legacy.Shared/People/*.cs` and fail on `UserManager`, `CreateAsync`, `AddPasswordAsync`, `SaveChanges`, `ExecuteUpdate` and `ExecuteDelete`. Keep the reflection test as a second layer, or drop it.

#### IN4-04: A one-line wrapper and a stale project header remain after the move

**File:** `tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs:44-46`, `tools/Csps.Legacy.Shared/Csps.Legacy.Shared.csproj:4`
**Issue:** `LiveCopyReader.ReadStaffAsync` now only calls `StaffReader.ReadStaffAsync`. It was kept so callers and tests did not change. It is harmless, but it is an extra layer with no logic. (If WR4-01 is applied it gains the one job of building the reader, which gives it a reason to stay.) The csproj header still says the library holds "the read-only command guard and the source check", but it now also holds the people matcher, the legacy readers, the date rules and the catalog views.
**Fix:** After WR4-01, keep the wrapper for the reader construction. Reword the csproj header to list what the library now holds.

#### IN4-05: `LegacyPeopleTests` misses cases that the matcher can produce

**File:** `tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs`
**Issue:** The 20 facts cover the plan's list. Cases that the code handles but no test pins:
- A deleted staff account and an active one share an email: the active one must match (D-58 filters before indexing).
- A legacy user matched by user name equal to a staff email, and one matched by display name: `person.matched` with the right staff id (only the email path is tested through `LegacyPeople`).
- A deactivated and deleted account together.
- A legacy user whose `Email` is blank but whose text equals another user's email.
- A staff account that has no `Email` (null) and one that has blank names.
**Fix:** Add one fact for each of the first three, and a theory for the display-name and user-name paths. The blank-email case is already close to `TextThatEqualsOnlyALegacyEmailGoesToTheHolder`. Each is a short `Build` plus `Resolve` pair like the existing ones.

---

_Wave 4 reviewed: 2026-12-15T23:34:32-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 4 outcomes (orchestrator, 2026-12-15)

| Finding | Outcome |
|---|---|
| WR4-01 | Deferred to 16-11 (next plan in `tools/Csps.Legacy.Shared`): drop the new `InternalsVisibleTo Csps.Legacy.Shared`, have `StaffReader` take the public reader, and pin the Infrastructure `InternalsVisibleTo` list with a test. This restores the reviewed exposure. |
| WR4-02 | Owner ruled D-46 (2026-12-15): "Refuse if pairs change". The import tool refuses a run whose people pairs or counts differ from the confirmed 15 D-30 pairs. `LegacyPeople` exposes pairs and counts in 16-11; the refusal is wired in 16-14. |
| WR4-03 | Deferred to 16-11: make the parity test assert in every case and compare against `BalancePreview.Route`. |
| IN4-01 | Deferred to 16-11: give a deleted account its own reason key. |
| IN4-02 | Deferred to 16-11: filter the foreign key query to `dbo` by schema id. |
| IN4-03 | Accepted: the read-only guard is the real protection; the reflection test is extra. |
| IN4-04 | Deferred to 16-11: drop the empty wrapper if no caller needs it, refresh the csproj comment. |
| IN4-05 | Deferred to 16-11: pin the missing matcher cases with tests. |

## Wave 5 review

*Created: 2026-12-16T00:45:00-06:00 · Updated: 2026-12-16T00:45:00-06:00*

**Reviewed:** 2026-12-16
**Depth:** standard
**Plans:** 16-11 (the approved mapping as pure functions, `LegacyPeople` pairs and counts, wave 4 fixes) and 16-13 (import tool skeleton, D-45 guard fixes).
**Files Reviewed:** the 41 files (non-planning) in `git diff 40a428a5 HEAD -- . ':!.planning'` (lock files only checked for package names), plus the code they call: `Order.Import` checks, `ImportedAttribution`, `LegacyDates`, `ImportOrderHandler`, `TrialImport`, `Csps.Server.csproj`, `Program.cs`, the Server integration tests that use the import handler.
**Findings:** 0 Critical, 8 Warning, 6 Info (wave 5 only)

### Summary

**Mapping against LEGACY-MAPPING.md and D-47.** I traced every row of the approved tables through `LegacyImportMapping`, `LegacyAttribution`, `LegacyValues`, `NoteLines` and `TieOffsets`.
- Order number, year at the Manila boundary, status words, Cash, Garments, Fixed discounts, Others, P9 line wording, note order and the 2000 limit, item and payment positions by legacy id, the per-kind stamp lists lining up with the part lists, D-33 created times, D-36 updated times, D-47 (3), (4) and (5): all match the map. No stored legacy total is read.
- Money: `LegacyValues.Money` never rounds a value. It keeps a value only when rounding to two decimals gives the same number, so no cent can change silently. Zeros past two decimals are listed as transformed. A nonzero third or fourth decimal is a rejected row. That is the safe reading of D-02 and D-47 (1).
- Dates: stored times are read as UTC with `SpecifyKind`, the Manila date comes from `ConvertTimeFromUtc`, and ties get 1 ms in legacy id order.
- Gaps: D-47 (6) is not enforced anywhere (WR5-02), `OrderTypeId` is never read (WR5-03), and several D-45 to D-47 follow-ups have no plan that owns them (WR5-01).

**Guards.** The ArchUnit seam rules are real: the matching side has positive controls (`ThePortIsImplementedByExactlyOneType`, `TheApplicationRegistrationHoldsNeitherImportHandler` asserts it still sees `CreateOrderHandler`, the Debug-only fact proves the two excepted types do name the import types). The two Debug exceptions are whole Testing-only types that do not exist in a Release assembly, so they cannot hide a production dependency. I confirmed `TestingHostRegistration` is wrapped in `#if CSPS_TESTING`, `Csps.Server.csproj` defines the constant for Debug only, and `Program.cs` calls it only inside `#if CSPS_TESTING`. `ImportOrderHandler` is now named only by `TestingOrdersController`, `TestingHostRegistration`, the fit-check's own registration (it registers its own at `TrialImport.cs:42`) and tests. What is missing is an in-repo failing case for each rule (IN5-03), a scope rule that is not name-based (WR5-05), and a Release-config test that now fails (WR5-04).

**Tool skeleton.** Bad usage exits 64 (no verb, unknown verb, option with no verb), nothing is written to the output writer, and no option can carry a connection string. The source rules ban hand-written SQL, `EnableSensitiveDataLogging`, `LogTo(`, `LoggerFactory`, `*Runner.cs` names, and `ActiveImportStampScope` outside the tool, and I checked the scanners' comment handling. The rules for sensitive logging stop short of the default host loggers and exception text (WR5-06, WR5-08), and the scope rule is by name (WR5-05).

**Data.** Added lines hold only made-up names, `@example.invalid` emails, fixed GUIDs and `Sentinel`-style strings. No em or en dash, no local path, no secret. The two new lock files add no package that the other legacy test projects do not already resolve at the same version. I did not run the suite or the tool.

No necessity findings. I read `necessity-review.md`; the new guards each cover a state this stack can reach.

### Warnings

#### WR5-01: Several D-45, D-46 and D-47 follow-ups have no plan that owns them

**File:** `.planning/phases/16-legacy-data-import/16-14-PLAN.md`, `16-15-PLAN.md`, `16-16-PLAN.md`, `16-18-PLAN.md` (last edited 2026-12-15 17:37, before D-45, D-46 and D-47)
**Issue:** I searched plans 16-14 to 16-23 for `ImportedAttribution`, `P2-0`, "each record once", "up front", "Recorded by", "pairs" and `D-46`. There are no hits, and plans 16-14 to 16-18 do not mention `D-47`, a staff names step or an update-before-creation check. The summaries point elsewhere: the 16-13 summary says "P2-01, P2-02, P2-05, P2-09 and the D-46 refusal belong to other plans"; the 16-11 summary says "the refusal itself is for 16-14" and the 16-12 summary says "16-13 and 16-14" own P2-01, P2-02 and P2-05. Plan 16-14 holds none of them. D-45 says all of these land before the first rehearsal import, and D-47 names 16-14, 16-15, 16-16 and 16-18. Today nothing builds or tests:
- the four tighter `ImportedAttribution` checks (`ImportedAttribution.Check` still only refuses an empty creator and an updater with no time);
- the up-front id check with a plain 400 (P2-02);
- "an import saves each record once" (P2-05);
- the transfer "Recorded by" and expense search follow-up (P2-09);
- the D-46 refusal when the people pairs or counts differ;
- the "First Last" staff names for note lines (D-47 (2)): `LegacyMappingContext.StaffNames` has no producer;
- the rejection of an update time before creation (D-47 (6), see WR5-02);
- one count per entity for rounding in the report (D-47 (1)).
The test `EveryStampOfARichOrderKeepsTheTighterRulesOfPlan1614` also names plan 16-14 for rules that plan does not contain.
**Fix:** Before 16-14 runs, amend the plans (the owner's gate on a plan edit applies): add a task per item above to the plan the ruling names, with its test, and add `D-45`, `D-46`, `D-47` to those plans' `must_haves`. If P2-01, P2-02 and P2-05 belong to a new plan, create it ahead of 16-14 so "before the first rehearsal import" holds. Rename the test to say what it checks.

#### WR5-02: A row whose update time is before its creation time is accepted, against D-47 (6)

**File:** `tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs:82-92`
**Issue:** `Stamp` returns `new ImportedAttribution(createdBy, createdAt, updater, updatedDate is { } time ? AsUtc(time) : createdAt)` with no comparison. For an item with no created date (created time is its order's), a payment (created at its payment date), an expense (created at its spent date) or a discount, a legacy `UpdatedDate` earlier than that created time passes through. `Order.Import` does not catch it either, because `ImportedAttribution.Check` has no ordering rule (WR5-01). So the row would import with `UpdatedAtUtc < CreatedAtUtc`. D-47 (6) says such a row is rejected and listed with the reason, never re-dated. The 16-11 summary admits the mapping "passes the values through". The restored copy has 1 expense with an update time, so at least one row is exposed. A spent date is chosen by staff and an edit time is a system time, so the order of the two is not guaranteed.
**Fix:** The mapping is the right place, because it already owns `RowNotes`. Add `LegacyReasons.UpdatedBeforeCreated = "row.updated-before-created"` (and to `All`). Make `Stamp` take the entity, id and `RowNotes` (or return a note), and reject when `updatedDate is { } time && AsUtc(time) < createdAt`. Do the same for the order's own pair if it can occur. Add one fact per record kind, using the existing `LegacyExpense(...)`, `LegacyPayment(...)` helpers, that sets `UpdatedDate` one second before the created time and expects a null snapshot and a `RowNote` with that key, and one that sets it equal and expects success.

#### WR5-03: `OrderTypeId` is never read, so an order with any order type imports as Garments

**File:** `tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs:24-87`, `tools/Csps.Legacy.Shared/Mapping/MappedRows.cs:60-65`
**Issue:** The map's `Orders.OrderTypeId` row says the id is matched by value to `OrderTypes`, and every legacy item takes the retired "Garments" type (D-14) only because all 202 items use the first row. D-41 leaves the second `OrderTypes` row out because "no order and no item uses it (0 and 0)". The mapping reads neither `order.OrderTypeId` nor any order type list, and `MappingTestData.LegacyOrder` sets `OrderTypeId = 1` that nothing reads. An order that uses type 2 (or null) would silently import as Garments, which is a silent data change that D-01 is meant to stop. The premise of D-41 is checked nowhere: plan 16-15 only lists "the unused order type" as skipped.
**Fix:** Give `LegacyMappingContext` the id of the first `OrderTypes` row (`GarmentsOrderTypeId`). In `MapOrder`, `notes.Reject(Orders, id, LegacyReasons.OrderTypeNotGarments)` (`order.type-not-garments`) when `order.OrderTypeId != context.GarmentsOrderTypeId`. A rejected row stops the run for the owner to rule on, so it needs no new "explained" class (D-12). Add facts for type 1 (kept), type 2 and null (rejected).

#### WR5-04: `ImportOrderEndToEndTests` fails in a Release test build, and the Release guard cannot see it

**File:** `tests/Csps.Server.IntegrationTests/Orders/ImportOrderEndToEndTests.cs:233`, `tests/Csps.Server.IntegrationTests/Csps.Server.IntegrationTests.csproj:12-30`
**Issue:** `Rig.ImportAsync` resolves `ImportOrderHandler` from the real Server host with `GetRequiredService`. P2-04 moved that registration into the Debug-only `TestingHostRegistration`. In a Release build of the Server host the service no longer exists, so all of this class's facts would throw "No service for type ImportOrderHandler". The csproj's Release block lists the test files that name Testing-only types, and `ReleaseBuildTests` builds that list from types declared inside `#if CSPS_TESTING`. `ImportOrderHandler` is declared in Application, so neither sees this file. The 16-13 summary ran only the Architecture tests in Release. I did not run this project in Release; this comes from reading the code. CI builds no Release tests (14 D-119), so it would show up on a developer machine only.
**Fix:** In `Rig.StartAsync`, register the handler in the test's own host (`builder.ConfigureTestServices(services => services.AddScoped<ImportOrderHandler>())`). The test then passes in both configurations and no longer depends on a Debug-only registration. If it stays on the host's registration, add `<Compile Remove="Orders\ImportOrderEndToEndTests.cs" />` to the Release block. Run `dotnet test --project tests/Csps.Server.IntegrationTests -c Release --filter-class "*ImportOrderEndToEndTests"` once to confirm.

#### WR5-05: The import stamp scope rules are by name, so another implementer outside `src/` passes them

**File:** `tests/Csps.LegacyMigration.Tests/MigrationToolSourceRulesTests.cs:48-62` and `:144-145`, `tests/Csps.ArchitectureTests/ImportStampSeamTests.cs:19-28`
**Issue:** The ArchUnit rules load only the four `src/` assemblies. The text rule matches `class|record|struct ActiveImportStampScope`. A class named anything else that implements `IImportStampScope` and returns `true`, placed in `tools/Csps.Legacy.Shared`, `tools/Csps.LegacyFitCheck` or any other tool, fails neither rule. `grep` shows no such class today (only test fixtures and `NoImportStampScope`), so nothing is broken now. But D-40 says "only the import tool can let the stamp keep them", and the fit-check is meant to be look-only. The fit-check and the shared library both have Infrastructure access.
**Fix:** Add a fact next to the existing one: scan every `.cs` file under `tools/` and `src/` (skipping `bin` and `obj`) for a type that lists `IImportStampScope` as a base (`:\s*[^{;]*\bIImportStampScope\b` on a type declaration line, with the existing comment skipping) and require that each hit is either `src/Csps.Infrastructure/Persistence/NoImportStampScope.cs` or under `tools/Csps.LegacyMigration/`. Add scanner facts for a differently named implementer in `tools/Csps.LegacyFitCheck` (flagged) and one in the tool folder (allowed).

#### WR5-06: `Main` has no top-level catch, so the "1 = failed" contract does not exist and exception text can reach the console

**File:** `tools/Csps.LegacyMigration/Program.cs:14-17` and `:28-45`
**Issue:** The class says exit 1 means failed, but `RunAsync` has no `try`/`catch`, and `Failed`, `Refused` and `Succeeded` are never returned. When plan 16-14 adds verbs, any exception (a `SqlException`, a `DbUpdateException`, an `InvalidOperationException` from a bad row) ends the process through the runtime's unhandled-exception path: a stack trace and the exception message on stderr, and an exit code that is not 1. `SqlException` messages carry the server and database names and, for a truncation error, the offending value. `DbUpdateException` and `FormatException` can carry row text. The privacy promise (counts and legacy ids only) is tested only for the usage error. `CancellationToken.None` is also passed in `Main`, so Ctrl+C is not handled at all.
**Fix:** Wrap the verb call in `RunAsync`:
```csharp
try { return await handler(args[1..], seams, output, error, cancellationToken).ConfigureAwait(false); }
catch (OperationCanceledException) { await error.WriteLineAsync("Cancelled.").ConfigureAwait(false); return Failed; }
catch (Exception ex) { await error.WriteLineAsync($"The run failed ({ex.GetType().Name}). See the run log.").ConfigureAwait(false); return Failed; }
```
Wire a `CancellationTokenSource` to `Console.CancelKeyPress` in `Main`. Make the verb table injectable (an internal overload taking it) so a test can register a verb that throws with a message holding a made-up secret, and assert exit 1, no secret on either writer, and `Failed` used.

#### WR5-07: `InternalsVisibleTo Csps.LegacyMigration` is granted before anything uses it, to the assembly that holds the active stamp scope

**File:** `src/Csps.Infrastructure/Csps.Infrastructure.csproj:23-24`, `tests/Csps.ArchitectureTests/InfrastructureInternalsTests.cs:25-26`
**Issue:** Wave 4's WR4-01 asked for the internals list to be small and pinned. The pin test is good, but the new entry was added with the reason "plan 16-14's host needs the internal `AuditTrail`". Plan 16-14 does not use `AuditTrail`: it only needs `IAuditTrail` to resolve (a public port), and the audit entry is plan 16-20. The 16-13 summary says "Nothing in this plan uses it yet". Until then the grant gives the one tool that will switch the stamp seam on a way to name every internal store, `RecordStampInterceptor`, `CspsUnitOfWork` and the readers, which the source rules do not cover (they ban SQL tokens, not internal types). The pinned test records the rationale as if it were settled.
**Fix:** Remove the grant and its line in `AllowedGrants` now. When 16-20 needs `AuditTrail`, prefer a public composition method in Infrastructure (for example `AddCspsAuditTrail(this IServiceCollection)`) so the tool needs no internals; only if that is not possible, add the grant in 16-20 with a source rule that the tool names no Infrastructure internal type except `AuditTrail`.

#### WR5-08: The sensitive-logging source rule bans EF hooks only, not the default host loggers or exception text

**File:** `tests/Csps.LegacyMigration.Tests/MigrationToolSourceRulesTests.cs:16-29`
**Issue:** The banned tokens are `EnableSensitiveDataLogging`, `LogTo(` and `LoggerFactory`. The tool's host (plan 16-14, `MigrationHost`) will almost certainly use `Host.CreateApplicationBuilder` or `Host.CreateDefaultBuilder`, which register console and debug logging at Information. EF Core then logs commands and, on failure, the exception, which for a SQL truncation error holds the offending value. None of `Host.Create`, `AddConsole`, `AddDebug`, `AddSimpleConsole`, `AddSerilog`, `AddLogging`, `ILogger<`, `Console.Write(` followed by an exception, or `ConnectionString` in a write call is covered. The plan says the rule guards "sensitive logging" and T-16-63 (CWE-532) rests on it. The fit-check has the same list, but it never builds a host.
**Fix:** Add the tokens `AddConsole`, `AddDebug`, `AddSimpleConsole`, `AddSerilog`, `AddLogging`, `ILogger<`, `Host.CreateDefaultBuilder` and `Host.CreateApplicationBuilder`. Also add a rule that only `Program.cs` touches `Console.Out` or `Console.Error`, and let `RunLog.cs` (plan 16-14) be the one logger. Add scanner facts for each new token. If the host needs `Host.CreateApplicationBuilder`, clear the providers (`builder.Logging.ClearProviders()`) in the same file and test it.

### Info

#### IN5-01: Tie offsets can collide with another order's stored time and nothing checks that created times stay distinct

**File:** `tools/Csps.Legacy.Shared/Mapping/TieOffsets.cs:20-28`, `tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs:67-70`
**Issue:** D-05's aim is stable newest-first sorting. Each tied order gets 1 ms per earlier tied order. SQL `datetime` stores about 3 ms steps, so a group of four or more ties can reach the next stored time, and two different orders then share one created instant. The 16-11 summary notes this and nothing enforces it. Also `OrderDate` (the Manila date) and the order number's year come from the stored value, not from the offset instant. An offset across 16:00:00 UTC on 31 December would give a created instant in the new Manila year with the old year in the number. Neither can happen in the restored copy (0 ties).
**Fix:** After `Assign`, check that all created instants are distinct and fail with a plain message if not (or return a note the report lists). Optionally derive the Manila date and year from the stored value on purpose and add one fact that documents it.

#### IN5-02: The Debug exceptions in the Server rule are wider than the positive control

**File:** `tests/Csps.ArchitectureTests/LayerTests.cs:83-91` and `:93-106`
**Issue:** `ServerNeverNamesTheImportSnapshotOrTheImportHandlers` exempts the whole of `TestingOrdersController` and `TestingHostRegistration` for all three types. The Debug fact proves only that they depend on `OrderImportSnapshot` and `ImportOrderHandler`. Either type could also start naming `ImportCompanyExpensesHandler` and no rule would fail. Both types are absent from Release, so no production code is hidden, but the exemption is bigger than the need. Also, CI never loads a Release assembly into ArchUnit (14 D-119), so "no Release registration" rests on `#if CSPS_TESTING` plus the csproj's Debug-only define.
**Fix:** Add a second Server rule with the same exemptions that bans `ImportCompanyExpensesHandler` for every Server type without exemptions. Optionally add a text fact that `src/Csps.Server/Testing/TestingHostRegistration.cs` starts with `#if CSPS_TESTING` and that `Csps.Server.csproj` defines the constant only under `'$(Configuration)' == 'Debug'`.

#### IN5-03: The new ArchUnit rules have no in-repo failing case

**File:** `tests/Csps.ArchitectureTests/ImportStampSeamTests.cs:21-39`, `tests/Csps.ArchitectureTests/LayerTests.cs:83-91`
**Issue:** The 16-13 summary lists mutation checks (a Server class `AlwaysOn : IImportStampScope`, a Server type registering the handler, the handler put back in `OrdersApplicationRegistration`) that were done by hand and deleted. The positive controls prove the rules can see the allowed types. Nothing in the repository proves a rule fails on a violation, so a future ArchUnitNET upgrade or a refactor that changes how generic method calls or primary-constructor parameters count as dependencies could turn a rule into a pass with no test failing. P2-03 exists because the old regex missed exactly such a case.
**Fix:** Add a small fixture assembly or a few fixture types in the test project (for example `FixtureAlwaysOnScope : IImportStampScope` and `FixtureRegistration` calling `AddScoped<ImportOrderHandler>()`), load them into a second `Architecture`, and assert each rule throws `FailedArchRuleException` for them. That is one fact per rule.

#### IN5-04: Skeleton test and constants that prove less than they say

**File:** `tests/Csps.LegacyMigration.Tests/ProgramTests.cs:26-37`, `tools/Csps.LegacyMigration/Program.cs:14-16`
**Issue:** `AConnectionStringOnTheCommandLineIsRefusedAndNeverPrinted` passes only because the verb table is empty, so every first argument is a usage error. When 16-14 adds `dry-run` and `import`, `dry-run --source <text>` is not covered. `ToolHarness.DryRunAsync` and `ImportAsync` have no caller yet, and `Succeeded`, `Failed` and `Refused` are unused (see WR5-06). This is expected for a skeleton, but nothing records that the test must be extended.
**Fix:** In plan 16-14, add the same fact for each known verb (`dry-run --source <fake connection text>`, `import --target <text>`) and assert exit 64 and that the text appears on neither writer.

#### IN5-05: Small gaps in the mapping function

**File:** `tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs:24-87`, `tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs:68-79`
**Issue:** (1) `MapOrder` never checks that each part row's `OrderId` equals `order.OrderId`. A wrong grouping by the caller would import a payment onto the wrong order with no note. `FindUnplacedRows` checks only set membership. (2) `StatusChangedAt` follows the map text (discount updated dates only), but a discount that has its own date (D-47 (4)) can then be created after its order's status-changed time. It is harmless for the data today (all 52 are empty) and the domain does not compare them, so this is only a note. (3) `MapOrder` is 63 lines, over the usual 50.
**Fix:** (1) Throw `ArgumentException` when any part's `OrderId` differs, or reject it with `*.no-order`. (2) Add the discount's own date to `StatusChangedAt`, or write down in the method comment that it is left out on purpose. (3) Extract the attribution block into a helper.

#### IN5-06: Small text slips in the docs

**File:** `docs/operations/ci.md:213`, `docs/api/orders.md:699`
**Issue:** The new sentence in the CI table lists three test projects with a missing comma after the first ("(`tests/Csps.LegacyFitCheck.Tests`) the shared legacy tests (...) and the legacy import tool tests"). The orders API sentence is now one very long line that mixes three facts.
**Fix:** Add the comma and split the orders sentence at "The production server does not register the handler at all".

---

_Wave 5 reviewed: 2026-12-16T00:45:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 5 outcomes (orchestrator, 2026-12-16)

| Finding | Outcome |
|---|---|
| WR5-01 | Fixed by ownership (owner D-48): new plan 16-24 owns the server-side D-45 fixes (P2-01, P2-02, P2-05, P2-09) and the review test gaps; 16-14 owns the D-46 refusal; 16-15 owns the D-47 "First Last" names and rejections; 16-18 owns the D-47 money counts. |
| WR5-02 | Deferred to 16-15 (plan step): reject and list a row whose update time is before its creation (D-47 item 6), test first. |
| WR5-03 | Deferred to 16-15: reject and list an order whose type is not the one used type (D-41, D-01), test first. |
| WR5-04 | Deferred to 16-24: make the Release test build of `ImportOrderEndToEndTests` safe (exclude or resolve differently) and add it to the Release guard. |
| WR5-05 | Deferred to 16-24: stamp scope rules by interface across src, tools and the shared library, not by name. |
| WR5-06 | Deferred to 16-14: a top-level catch that returns exit 1 with a plain message (no exception text, no server or database names) and Ctrl+C handling. |
| WR5-07 | Deferred to 16-14: keep `InternalsVisibleTo Csps.LegacyMigration` only if 16-14 needs an internal type; otherwise remove it and update the pinned list. |
| WR5-08 | Deferred to 16-14: the tool host clears default console and debug loggers and the source rule bans exception text in output. |
| IN5-01 | Deferred to 16-15: keep a tie group clear of the next stored time. |
| IN5-02 | Deferred to 16-24: narrow the Debug exceptions to what the positive control proves. |
| IN5-03 | Deferred to 16-24: add an in-repo failing fixture for the ArchUnit rules. |
| IN5-04 | Accepted: 16-14 adds the first verbs and real tests. |
| IN5-05 | Deferred to 16-15: check part rows belong to the order; split `MapOrder` on the next touch. |
| IN5-06 | Accepted: wording nits, fixed on the next touch of those docs. |

## Wave 6 review (16-14)

*Created: 2026-12-16T06:59:19-06:00 · Updated: 2026-12-16T06:59:19-06:00*

**Reviewed:** 2026-12-16
**Depth:** standard
**Plan:** 16-14 (the first end-to-end import tool tracer: `dry-run` and `import`, the host, the reader, the importers, the run log, the D-46 people gate, the top-level catch, Ctrl+C, the logging rules).
**Files Reviewed:** the 21 non-planning files in `git diff e14ff1e4 93f24a69 -- . ':!.planning'` (14 tool and test files in full), plus the code they call: `RecordStampInterceptor`, `CspsUnitOfWork`, `ImportOrderHandler`, `ImportCompanyExpensesHandler`, `LegacyPeople`, `PeopleProposal`, `StaffReader`, `TieOffsets`, `OrderListEntry`, `FakeLegacyRestore` and `ToolHarness` disposal. I did not run the suite or the tool.
**Findings:** 0 Critical, 5 Warning, 8 Info (wave 6 only)

### Summary

**No partial order, and a re-run is safe.** I traced the write path. One order is one `InTransactionAsync` (number check, counter lift, order with all parts, one `SaveChanges`, commit) in its own DI scope, so a cancel or a failure rolls back the one in flight. Garments is one save. A company expense batch is one transaction. A re-run skips an order by its number and an expense by its legacy id, and reuses Garments. The cancel theory proves it at eight different clock reads. The two things the facts do not cover are the stop-on-refusal path and a cancel that lands inside SQL Server (WR6-03, WR6-04).

**D-46 gate.** It runs before any order is mapped and before any write, for both verbs. The tested bypass attempts (a moved pair, a role flag, a display-name match, an extra legacy user, a staff account added to the target) all refuse. Two holes remain: the pin is by shape only (WR6-01), and the one thing that makes the gate real on the owner's PC, the default `OwnerConfirmed` set, is pinned by no test (WR6-02).

**No exception text, server or database name in output.** `RunAsync` has one catch that prints a fixed sentence. The run log prints counts, legacy ids, reason keys, error codes and field paths. I read every `WriteLineAsync` in the tool: nothing else writes. `ClearProviders()` is in the host and a fact proves the built provider has none. The cost is that a real failure now says almost nothing (WR6-05).

**Target database.** The tool has no target check of its own. The target is whatever `MigrationSeams.LocalTargetConnection` holds, and `ForOwnerPc()` fixes it to `CSPS_Rehearsal` on the default LocalDB instance. Nothing on the command line can change it, so no `BetsLLC_*` database can be reached today. The deny list and allow-list are plan 16-19 (`TargetGuard`). Tests create only `CSPS_Test_<guid>` databases through `CspsDatabase` and `FakeLegacyRestore`; the one hard-coded `CSPS_Test_0000...` name in `ProgramTests` is only an address that is never created (IN6-01).

**Money and dates.** 16-14 adds no new rule. It calls the 16-11 mapping unchanged: `TieOffsets.Assign` over orders with a date, the Manila boundary and the money rounding rule all come from reviewed code. The only new mapping input is `StaffNames`, which is empty (known stub, owner question 3). No money or date literal appears in the new tool files.

**Stamp scope.** `ActiveImportStampScope` is declared only in the tool, is not named under `src/`, and keeps factory stamps only for records that carry the import marker. It is a process-wide singleton, so it is on for the dry run too (IN6-02).

**Tracked data.** The added lines hold made-up names, `@example.invalid` emails, fixed `3333...` and `4444...` GUIDs, `SENTINEL` strings and `not-a-real-password`. No real id, local path, em dash or en dash. The pin holds shapes only.

No necessity findings. I read `necessity-review.md`. The late `InvalidOperationException` in `OrderImporter` (IN6-04) and the redundant catch filter (IN6-06) are the only guards that look impossible-state, and I rate them as quality items.

### Warnings

#### WR6-01: The D-46 pin is by shape only, so a different staff account with the same shape passes

**File:** `tools/Csps.LegacyMigration/Importing/ConfirmedPeople.cs:20-25` and `:53-77`
**Issue:** `ConfirmedPair.Of` keeps the pseudonym, whether matched, the rule, the role check and ambiguity. It drops the matched staff id and `AccountInactive`. D-46 exists so "records go to a different person" is caught. If the staff account matched to Legacy staff 5 is removed and another account takes that email (or the email moves to another account), the pair still reads "Legacy staff 5, matched, by email, role passes" and the gate passes while the money goes to someone else. A removal alone is caught (the pair becomes unmatched), so the hole is the swap. The 16-14 summary lists this as owner question 1 and recommends keeping it, so I raise it because the review brief asks that the gate cannot be bypassed, and it can in exactly the case it was written for. The owner decides.
**Fix:** Pin who the match is, without putting a real value in git. Options for the owner: (a) add to each matched pair a salted SHA-256 of the lower-cased staff email, with the salt in the file and the legacy email never stored (the staff email is one the owner already knows), and print only "Legacy staff 5 is paired to a different account"; (b) a private `_local/` fingerprint file compared at run time (already named in the summary); (c) accept the gap and record it as an owner ruling in 16-CONTEXT so the gate text says "by shape". Either way, add `AccountInactive` to the shape, or record that an inactive match is accepted on purpose (15 D-43).

#### WR6-02: Nothing pins the production default of the gate

**File:** `tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs:17`, `tests/Csps.LegacyMigration.Tests/ProgramTests.cs:146-155`
**Issue:** The gate is real on the owner's PC only because `ConfirmedPeople` defaults to `ConfirmedPeople.OwnerConfirmed` in `ForOwnerPc()`. Every end-to-end fact builds its seams with `ToolHarness.FakeConfirmedPeople`. `TheOwnerPcDefaultsPointAt...` checks the two connection strings and the clock but not `ConfirmedPeople`. If the default were changed to an empty set, or a permissive one, every test would still pass and the real run would have no gate. `TheOwnerConfirmedPairsAreTheFiveOfD30` pins the values of `OwnerConfirmed`, not that `ForOwnerPc` uses them.
**Fix:** Add to `TheOwnerPcDefaultsPointAt...`: `seams.ConfirmedPeople.ShouldBeSameAs(ConfirmedPeople.OwnerConfirmed);`. Also add a fact that `OwnerConfirmed` is not one of the harness sets (it has 5 pairs), so a copy-paste of the fake set cannot pass.

#### WR6-03: The stop-on-refusal path, the Busy retry and the skip-on-number-taken path have no test

**File:** `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:55-70`, `:76-82`; `tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs:51-55`; `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:57-62`, `:66-71`
**Issue:** I searched the test project for `run stopped`, `StoppedAsync`, `ImportFailure`, `NumberTaken` and `Busy`: no hit. So these paths never run in any test: an order the handler refuses (exit 1, "The run stopped on Orders N (code)"), the order that is skipped because another run took its number between the check and the save, the single Busy retry, and an expense batch the handler refuses. The summary claims "stops on the first refusal with the legacy id, error code and field paths only", and the no-partial guarantee depends on the orders before the refused one staying and the next run finishing the rest. Both the privacy claim (what is printed on a refusal) and the resume claim are untested. A mutation such as printing the error message in `StoppedAsync` would pass every fact.
**Fix:** Add facts in `EndToEndTests` (or a new `StopPathTests`): (1) make order 2 of 3 fail for a data reason the mapping accepts but the handler refuses (for example a retired payment method id inserted into the fake restore's target seed, or a staff id the directory rejects), assert exit 1, the line "The run stopped on Orders {id} ({code})." with only ids and field paths (run `NoSecretsIn`), order 1 saved, orders 2 and 3 absent, no company expense written, and that after the cause is fixed a second run finishes with "1 skipped"; (2) the same for an expense batch (an unknown category id fails the save: this also pins the current WR3-01 behaviour); (3) a verb-level fact for the Busy retry using a fake `IOrders`/handler is not possible from the tool, so seed a second connection holding the number lock and assert one retry then exit 1 `orders.busy`.

#### WR6-04: A cancel that lands inside SQL Server can be reported as "unexpected error"

**File:** `tools/Csps.LegacyMigration/Program.cs:105-114`
**Issue:** The cancel catch matches only `OperationCanceledException`. When the token is cancelled while a command is running, SqlClient and EF can surface a `SqlException` ("Operation cancelled by user"), a `DbUpdateException`, or an `AggregateException` instead of an `OperationCanceledException`. Those fall to the second catch, so the owner who pressed Ctrl+C is told "The run failed with an unexpected error ... ask for help" and not the cancel message. Exit code is still 1 and nothing partial is written, so this is not data loss, but the wrong message after Ctrl+C will send the owner looking for a fault that is not there. The cancel theory cannot show it: it cancels from a clock read, which happens before the SQL starts.
**Fix:** Decide by the token, not by the exception type:
```csharp
catch (Exception) when (cancellationToken.IsCancellationRequested)
{
    await error.WriteLineAsync(CancelledMessage).ConfigureAwait(false);
    return Failed;
}
catch (Exception)
{
    await error.WriteLineAsync(FailedMessage).ConfigureAwait(false);
    return Failed;
}
```
This also removes the redundant filter on the second catch (IN6-06). Add a fact with a verb that cancels the token and then throws a `SqlException`-like made-up exception (`InvalidOperationException("SENTINEL")`), asserting the cancel message and no "SENTINEL".

#### WR6-05: A failed or cancelled run does not say where it stopped or what it saved

**File:** `tools/Csps.LegacyMigration/Program.cs:25-27`, `:105-114`; `tools/Csps.LegacyMigration/RunLog.cs:20-26`; `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:51-63`
**Issue:** The run log prints the orders line only after the whole order loop ends, and the expense line only after all batches. There is no per-order progress. So on a cancel, or on any exception (an unchecked category or payer id fails the whole expense batch with a raw `DbUpdateException`, which `CspsUnitOfWork` rethrows untranslated), the owner sees one fixed sentence: no count of orders saved, no legacy id, no step. The first rehearsal (16-22) will hit failures like this, and the tool has deliberately removed every clue. Only the refused-by-handler path (`StoppedAsync`) names a legacy id. The fixed message also tells the owner to "Run the dry run again", which does not help for a failure in the write step.
**Fix:** Keep the text safe but add structure: a small `RunProgress` object (step name from a fixed list, last legacy id, orders saved, expenses saved) that the importers update and `Program` reads in both catch blocks, printing for example "Stopped during: orders, at legacy id 412. Saved in this run: 411 orders, 0 company expenses. A second run skips what is saved." Legacy ids and counts are already allowed in the log, and the source rule keeps exception text out. Optionally print "Orders: N saved so far" every 100 orders. Change the failed message to say "Run it again; saved records are skipped".

### Info

#### IN6-01: The tool has no target check of its own in this plan (16-19 owns it)

**File:** `tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs:21-33`, `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:34`
**Issue:** `MigrationHost.Build` and the importers write to whatever connection the seam holds and never read its database name. Today that is safe because `ForOwnerPc()` is the only production source and it names `CSPS_Rehearsal`, and no option takes a connection. `TestDatabaseName.IsDisposable` is the only name check, and it is in tests. Plan 16-19 adds `TargetGuard` (allow `CSPS_Rehearsal`, deny `CSPS_Dev`, `CSPS_E2E`, `CSPS_Legacy_Restore`, `BetsLLC_*`). Until it lands, any new caller of `Program.RunAsync` with other seams writes anywhere. Test cleanup is unchanged by 16-14 and drops only what `CspsDatabase` and `FakeLegacyRestore` created (`CSPS_Test_<guid>`).
**Fix:** No change needed in 16-14. Keep the 16-19 requirement "checked for every verb before any connection opens". As a cheap interim, assert in `TheOwnerPcDefaultsPointAt...` that the target database name is exactly `MigrationSeams.RehearsalDatabaseName` (parsed with `SqlConnectionStringBuilder`, not `Contains`), so the string cannot drift to `CSPS_Dev` unnoticed.

#### IN6-02: The active stamp scope is on for the whole process, including the dry run

**File:** `tools/Csps.LegacyMigration/Hosting/MigrationHost.cs:30`, `tools/Csps.LegacyMigration/Hosting/ActiveImportStampScope.cs:12`
**Issue:** The brief asks that the scope be active only inside import writes. It is a singleton returning `true` for the lifetime of the provider, so it is also on while reading people, finding Garments, and in a dry run. The dry run has no write path, so no stamp can be forged today, and Garments (a `ProductType`) does not carry the import marker, so it is stamped by the holder as normal. The risk is later: a new dry-run code path that saves a stamped record would keep its stamps instead of being refused.
**Fix:** Pass `dryRun` to `MigrationHost.Build` and register a tool-local inactive scope for it (`sealed class InactiveImportStampScope : IImportStampScope { public bool IsActive => false; }` in the tool folder, which the planned interface-based rule from WR5-05 allows). Add one fact: a dry-run host resolves `IsActive == false`, an import host `true`.

#### IN6-03: The dry run does not run the order rules, so it can say "would be imported" for an order the import then refuses

**File:** `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:50-54`
**Issue:** A dry run only maps and checks the number. It never calls `Order.Import` or the handler's reference checks (unknown payer, retired list entry, note length, total rules). It prints "Orders: N would be imported" and exits 0, and the real run can then stop at order K with exit 1 after K-1 orders were saved. Nothing is lost (the saves are atomic and a re-run finishes), but the preview misleads. Plan 16-15's task 1 (`ImportPlan`, `TotalsCheck` with `Order.Import` over every order before any write) is the planned fix.
**Fix:** None needed now. When 16-15 lands, make the dry run use the same plan and delete the "would be imported" shortcut. Until then, say so in the usage text or the dry-run line ("not yet checked against the order rules").

#### IN6-04: `OrderImporter` finds a missing snapshot only after it has saved earlier orders

**File:** `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:43-45`
**Issue:** `snapshot ?? throw` runs inside the loop, so a rejected order that reached the importer would be found after the orders before it were saved. `CompanyExpenseImporter` does it the right way (it materialises every row first). `ImportCommand` returns `Refused` on any rejected note before the importer runs, so today this cannot happen, but the guard is in the wrong place to protect anything.
**Fix:** `var snapshots = orders.OrderBy(static o => o.LegacyId).Select(static o => (o.LegacyId, Snapshot: o.Snapshot ?? throw new InvalidOperationException("A rejected order reached the import."))).ToList();` before the loop, as the expense importer does.

#### IN6-05: Two of the new source rules can be passed by ordinary code

**File:** `tests/Csps.LegacyMigration.Tests/MigrationToolSourceRulesTests.cs:104-111`, `:278-281`
**Issue:** (1) `ExceptionTextUse` only matches variables named `ex`, `exception`, `error`, `failure`, `caught` or `inner`, in lower case, with a plain dot. `e.Message`, `err.Message`, `sql.Message`, `exception?.Message`, `Convert.ToString(e)` and `$"{e}"` all pass. (2) `TheHostClearsEveryLoggerProvider` checks that the file contains the text `ClearProviders()`, which a comment satisfies. The runtime fact (`GetServices<ILoggerProvider>()` empty) covers the second, and `RunAsync` is the only catch today, so nothing is exposed now.
**Fix:** (1) Match any identifier that is the variable of a `catch` clause: collect the names from `catch\s*\(\s*\w[\w.]*\s+(\w+)\s*\)` in each file and ban `<name>.Message|ToString|StackTrace|InnerException|Data` and `{<name>}`, with `?.` allowed in the dot. Add scanner facts for `e`, `?.` and `{e}`. (2) Run the text check through the existing comment-skipping `ScanCode`.

#### IN6-06: Ctrl+C is swallowed every time, and one catch filter is dead

**File:** `tools/Csps.LegacyMigration/Program.cs:53-57`, `:110`
**Issue:** The handler sets `Cancel = true` on every press, so a second Ctrl+C cannot end a run that is slow to stop (for example a SQL call waiting on a lock until its command timeout). The filter `exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested` is always true after the first catch has taken the cancelled case, so it only adds noise.
**Fix:** Cancel the run on the first press and let the second one end the process: `eventArgs.Cancel = !cancel.IsCancellationRequested; cancel.Cancel();`. Drop the filter (see WR6-04).

#### IN6-07: Field paths from the application are printed raw

**File:** `tools/Csps.LegacyMigration/RunLog.cs:33`, `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:70`, `tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs:51`
**Issue:** `Paths` is `Error.FieldErrors.Keys`, joined and printed. Today every key is a fixed path (`items[0].productTypeId`, `[3].legacyId`), so nothing leaks. The rule "no value in the log" rests on every present and future handler keeping values out of dictionary keys, which no test pins.
**Fix:** Print a path only if it matches `^[A-Za-z0-9_.\[\]]{1,60}$`, otherwise print "(field hidden)". Add a fact with a failure whose key holds a made-up name and assert it is not printed.

#### IN6-08: Small gaps in the new tests and one long method

**File:** `tests/Csps.LegacyMigration.Tests/EndToEndTests.cs:356-360`, `tools/Csps.LegacyMigration/Importing/ConfirmedPeople.cs:83-87`, `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:27-82`
**Issue:** (1) The cancel theory asserts the cancel message only `if (source.IsCancellationRequested)`, so a case number beyond the real count of clock reads passes as a plain import followed by a plain import; nothing proves each of the eight cases cancelled. (2) `Describe` leaves out `OverridesApplied`, so if only that count differed the two "Counts found/confirmed" lines would read the same (it cannot differ today: the tool passes `PeopleOverrides.Empty`). (3) `ImportCommand.RunAsync` is about 55 lines with six returns, over the usual 50.
**Fix:** (1) `source.IsCancellationRequested.ShouldBeTrue();` before the conditional block, and add a case that cancels on the 12th read, or compute the read count from a first full run and assert it is at least 8. (2) Add `, overrides {counts.OverridesApplied}` to `Describe`. (3) Move the "gate, Garments, map, reject" part into a `Prepare` method that returns the mapped set or an exit code.

---

_Wave 6 reviewed: 2026-12-16T06:59:19-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 6 outcomes, 16-14 (orchestrator, 2026-12-16)

| Finding | Outcome |
|---|---|
| WR6-01 | Owner D-51: 16-17 adds a private fingerprint of the matched staff account ids in `_local/` (git-ignored) at dry-run time; a real run refuses if it differs. No real id in tracked files. |
| WR6-02 | Deferred to 16-17 (owns MigrationSeams.cs): a test pins that `ForOwnerPc()` uses `ConfirmedPeople.OwnerConfirmed`. |
| WR6-03 | Deferred to 16-15 (owns ImportCommand.cs, OrderImporter.cs): tests for the refused-order and refused-batch stop, the Busy retry and the number-taken skip, asserting the stop line holds only ids and codes. |
| WR6-04 | Deferred to 16-15 (owns Program.cs): treat any exception as a cancel when cancellation was requested. |
| WR6-05 | Deferred to 16-15: a progress object so a failed or cancelled run prints a fixed step name, the last legacy id and the saved counts. |
| IN6-01 | Deferred to 16-19 (TargetGuard): pin the default target database name exactly. |
| IN6-02 | Deferred to 16-17: an inactive stamp scope for a dry run. |
| IN6-03 | Deferred to 16-15 (plan step): the dry run runs `Order.Import` and the reference checks. |
| IN6-04 | Deferred to 16-15: check for a missing snapshot up front. |
| IN6-05 | Deferred to 16-19 (owns ProgramTests.cs): widen the exception-text rule and make the `ClearProviders()` rule ignore comments. |
| IN6-06 | Deferred to 16-15: handle a second Ctrl+C and remove the dead filter. |
| IN6-07 | Deferred to 16-15: an allow-list pattern for printed field paths. |
| IN6-08 | Deferred to 16-15: make the cancel theory assert, add the overrides count to `Describe`, and split `ImportCommand.RunAsync` on that touch. |

## Wave 6 review (16-24)

*Created: 2026-12-16T08:06:22-06:00 · Updated: 2026-12-16T08:06:22-06:00*

**Reviewed:** 2026-12-16
**Depth:** standard
**Plan:** 16-24 (tighter `ImportedAttribution.Check`, stamp person checks in `ImportOrderHandler`, up-front category, payer and person checks in `ImportCompanyExpensesHandler` with one 400 and the legacy id on each row, the null row, `CspsUnitOfWork` clearing after a failed save, `ImportOrderEndToEndTests` under `#if DEBUG`).
**Files Reviewed:** the 12 non-planning files in `git diff 54b86783 08c3b27c -- . ':!.planning'` (4 source files in full, 8 test files by diff), plus the code they call: `OrderImportChecks`, `CompanyExpense.Import` and `CheckFields`, `MoneyTransfer.Import`, `StaffDirectory`, `ExpenseCategoryStore.GetStateAsync`, `ValidationResults.ToError`, `TestingHostRegistration`, `CompanyExpenseImporter`, `RunLog`, `ConflictRetry`, `RunMaintenanceHandler`, `IdempotencyGate`. I did not run the suite. I did not re-raise anything already listed above.
**Findings:** 0 Critical, 4 Warning, 4 Info (this plan only)

### Summary

**No blocker.** The four tighter stamp rules are correct and in the order the plan gives (creator, created time, updater pairing, all-zero updater, time order). The comparison `UpdatedAtUtc < CreatedAtUtc` is on instants, so offsets cannot fool it, and an equal instant passes. `default` for a `DateTimeOffset` is the same instant as year 0001 in any offset, so that case is covered. The four new messages, the row prefix and the empty-row text match D-49 character for character (the apostrophe in "can't" and "record's" is a plain `'`, as written). A fact pins the four constants and both field names. No SQL text was added, no dash was added, and nothing under `tools/` or `tests/Csps.LegacyMigration.Tests/` changed.

**Id lookups: order and leakage.** Order handler: domain rules first (no lookup if they fail), then the three lists, then payment, refund, expense and history people, then the stamps, all sharing one `known` dictionary, so each distinct person is asked once. Expense handler: present-id lookup, domain rules per row, then categories and people per row in row order, each distinct id once. No lookup short-circuits on the first miss, so the work done does not depend on which id is bad. The messages hold a path or a row index and the legacy id, never the id that was looked up, so the answer reveals only "this id you sent has no row". The caller already holds the ids, and neither handler is reachable over HTTP (`ImportOrderHandler` is registered only inside `AddTestingFeatures`, Debug builds; `ImportCompanyExpensesHandler` is registered nowhere in `src/Csps.Server`). I found no leak. One thing to know: for a payer, a person who left gives the "inactive" message under `Strict` and an unknown id gives "unknown", so those two states can be told apart. That was already true before this plan.

**Query count.** One lookup per distinct id, none per row. For a batch of 50 expenses with 6 people and 8 categories it is at most 1 + 6 + 8 queries. No N+1. Orders ask once per distinct person per order, in a fresh scope each, so the tool repeats the same 6 to 10 people for every order; that is a cost, not a defect, and performance is out of scope.

**Unit of work.** Clearing before the rethrow is correct for the paths it covers, and `TranslateSaveFailure` still runs first, so it sees the exception before the tracker is emptied. I searched `src` for a caller that catches an error from `IUnitOfWork.SaveChangesAsync` and then keeps using the same scope. The only catches that continue are `ConflictRetry` (the conflict path, which already cleared), `RunMaintenanceHandler` (its jobs do not use `IUnitOfWork`), the upload handlers (the file undo runs on its own context) and `IdempotencyGate` (its claim and cleanup use a separate context). So no legitimate pending change is dropped today. The clear is blunt, though: it detaches everything the scope tracks, not only the rows of the failed save. That is acceptable for the "throw on" paths and is the reason WR7-02 matters.

**Refusal paths and tests.** Covered: each of the four stamp rules for the order, five part kinds, `CompanyExpense` and `MoneyTransfer`; the unknown person on the order stamp, item, payment and refund stamps; holder and left person pass under `Strict`; one lookup per id; domain failure means no lookup; null row; unknown category, payer, creator, updater; retired category and left person pass; holder never asked; present rows not looked up; two bad rule rows together; refused then good batch; the untranslated save failure. Not covered: see WR7-04.

### Warnings

#### WR7-01: The legacy id on each bad expense row never reaches the run log, and the stop line names the wrong row

**File:** `tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs:53`, `tools/Csps.LegacyMigration/RunLog.cs:29-35`
**Issue:** The plan says "These messages reach the import run log" and D-49 approves the "Legacy expense {legacyId}: " prefix so the owner can find the row. The tool does not print messages. `CompanyExpenseImporter` copies only `Error.Code` and `FieldErrors.Keys` into `ImportFailure`, and `RunLog.StoppedAsync` prints `The run stopped on Company expenses {id} (code). Fields: [37].categoryId.` Two problems follow. (1) The prefix is never shown, so the owner sees an index and no legacy id of the bad row. (2) `{id}` is `batch[0].LegacyId`, the first row of the failed batch, not the bad row, and `[37]` is an index inside that batch of 50, not a position in the whole run. The owner is told "expenses 101" and "[37].categoryId" and has to work out that the bad row is the 38th of the batch that starts at 101. This is the case the whole of D-49 was written for, and the 16-24 handler change is wasted until the tool prints it. The tool is read-only in this plan, so this is a handoff, but it must be recorded, because the plan and the SUMMARY both say it works ("reach the tool as paths", "need no tool change"). The 16-14 review (IN6-07) covers printing paths raw, not printing the messages.
**Fix:** Plan 16-15 (owner of the importers and `RunLog`): add the messages to `ImportFailure` (for example `IReadOnlyList<string> Messages`) and print each one on its own line after the stop line. The expense messages hold only a fixed sentence and a legacy id, and the order messages hold fixed sentences and paths, so they fit the "no names, no amounts" rule; add a source-rule fact and a made-up-name sentinel fact as WR6-03 asks. Print the row's legacy id in the stop line instead of `batch[0].LegacyId`, or print "batch starting at legacy id N". Add one end-to-end fact: a batch with an unknown category on its 3rd row prints "Legacy expense {id}: Choose a category." and not the first row's id. Correct the SUMMARY line "need no tool change" in the 16-15 handoff.

#### WR7-02: The unit of work does not empty the tracker after every failed save, only after database errors

**File:** `src/Csps.Infrastructure/Persistence/CspsUnitOfWork.cs:18-51` (comment at `:32-33`), `tests/Csps.Infrastructure.IntegrationTests/Persistence/CspsUnitOfWorkTests.cs:145`
**Issue:** The comment now says "Every failed save empties the tracker", the SUMMARY says "empties the change tracker on every failed save" and the test is named for "the next save stores only its own rows". Only three catches clear: `DbUpdateConcurrencyException`, `DbUpdateException` and a deadlock `InvalidOperationException`. A save that ends any other way leaves the rows `Added`: (a) `OperationCanceledException` from a cancelled request or a Ctrl+C in the tool, which EF does not wrap, (b) the `InvalidOperationException` the `RecordStampInterceptor` throws before any SQL when an imported record is saved with the scope off, (c) any other exception from `SavingChanges` interceptors or from the provider (a timeout that is not wrapped). In each case the transaction is rolled back but the context still holds the rows, so a caller that keeps the scope would insert them with its next save. That is the WR3-02 failure the plan set out to close. No caller does this today (the tool opens one scope per order and per batch, and `ConflictRetry` only re-runs after a conflict, which already clears), so this is robustness, not a live bug; the comment and the SUMMARY overclaim.
**Fix:** Make the claim true with one outer catch that runs last, after the three specific ones, and keep the specific ones as they are:
```csharp
catch (Exception)
{
    // Whatever stopped the save, the rows of this attempt must not ride into the next one.
    context.ChangeTracker.Clear();
    throw;
}
```
Add a fact that a cancelled token, and one that an `IImportStampScope` refusal (`RecordStampInterceptor` with the scope off), each leave `ChangeTracker.Entries()` empty. If the owner would rather not widen the clear, reword the comment and SUMMARY to "after a database save failure" and say so in the handler docs.

#### WR7-03: Necessity: `TryAddScoped<ImportOrderHandler>()` in the rig registers something that is always registered already

**File:** `tests/Csps.Server.IntegrationTests/Orders/ImportOrderEndToEndTests.cs:244`
**Issue:** The line was added to make the rig independent of the Debug-only registration. The same plan then put the whole file under `#if DEBUG` (line 1 to 291). The only build that compiles the rig is a Debug build, and a Debug build always runs `TestingHostRegistration.AddTestingFeatures` (`Program.cs:79-83`, inside `#if CSPS_TESTING`), which does `AddScoped<ImportOrderHandler>()` (`TestingHostRegistration.cs:30`). So `TryAddScoped` can never add anything. It guards a Release host that this file cannot be compiled for. The `using Microsoft.Extensions.DependencyInjection.Extensions;` and the comment "never depends on a Debug-only host registration" exist only for it. The 16-25 plan (line 221) then treats this line as the proof that the rig "registers the handler itself", so a guard design rests on a line that does nothing.
**Category:** necessity
**Fix:** Delete the `TryAddScoped` line, its comment and the extra `using`; keep the `#if DEBUG`. Tell 16-25 that `ImportOrderEndToEndTests` is covered by "resolving inside `#if DEBUG` is not flagged", so its guard fact and positive control need not rely on this file registering the handler. If the owner would rather the rig be self-contained, the alternative is to drop `#if DEBUG` and add a `Compile Remove` entry, but that fails the exact-match `ReleaseBuildTests` guard, so the first option is simpler.

#### WR7-04: Refusal paths with no test

**File:** `tests/Csps.Application.UnitTests/Orders/ImportOrderHandlerTests.cs:216-280`, `tests/Csps.Application.UnitTests/Expenses/ImportCompanyExpensesHandlerTests.cs` (new facts), `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:44`
**Issue:** The task asked that every refusal path be covered. These are not:
1. `discountAttributions[i]` and `expenseAttributions[i]` in `SnapshotStamps`. `Valid()` has no discount, so `DiscountAttributions = []` in every fact, and the expense stamp is always `Stamp(ActiveId, null)` (found). A misspelt list name or a dropped list in `SnapshotStamps` passes every test. These two literals duplicate the table in `OrderImportChecks.CheckAttributions` (`OrderImportChecks.cs:164-176`), so they can drift.
2. The order stamp's own updater (`attribution.updatedById` with an unknown id). The item case proves the loop, but the order branch is separate code (`snapshot.Attribution is { } order`).
3. A batch with both a null row and a repeated legacy id (the null check wins and hides the repeat), and a null row beside a rule-failing row. The precedence is not pinned either way.
4. A row that fails a rule and also has an unknown category or payer. The handler reports only the rule (see IN7-01); no fact says so, so a later change cannot tell if it was meant.
5. A cancelled save or an interceptor refusal leaving the tracker empty (WR7-02).
6. `ARefusedBatchFollowedByAGoodBatchInTheSameScopeSavesOnlyTheGoodBatch` (`ImportCompanyExpensesTests.cs:171`) now refuses the first batch before anything is added (an unknown payer is caught up front), so it passes with or without the tracker clear. The tracker proof lives only in `CspsUnitOfWorkTests`. That is fine, but the name suggests it pins WR3-02 and it does not.
**Fix:** (1) Add a discount to a `Valid()` variant and give the expense stamp an unknown creator in one fact, asserting `discountAttributions[0].createdById` and `expenseAttributions[0].createdById`. Better, expose the stamp table once (an internal `OrderImportChecks.Stamps(snapshot)` that yields `(path, stamp)`, with `InternalsVisibleTo` or a public read-only method on the snapshot) and let the handler enumerate it, so the paths cannot drift. (2) Add `Attribution = Stamp(ActiveId, UnknownId)`. (3) and (4) Add two facts that pin the chosen order of refusals. (5) See WR7-02. (6) Rename the fact to `ARefusedBatchLeavesNothingBehindForTheNextBatchInTheSameScope`.

### Info

#### IN7-01: "Every bad row" is staged, so a first fix can need a second run

**File:** `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:44`, `:57-76`, `:121`, `:186-199`
**Issue:** The 400 lists every bad row only within one stage. Stage 1 refuses null rows; only if there are none does stage 2 run (repeated legacy id, which reports only the first repeat, and with the message "Legacy id 5 appears more than once in the batch." that has no "Legacy expense 5: " prefix); only then do the rules run; only rows that passed the rules get the category, payer and person lookups (`foreach ... in built`). Each row also reports only its first broken rule, because `CheckFields` returns one. So a row with a too-long description and an unknown category shows the description, and the owner fixes it and finds the category on the next run. The SUMMARY records the rule-then-reference order as a decision, but the class doc and the SUMMARY both say "every bad row comes back together". With 189 rows and a mapping slip the owner may do several passes. Nothing is lost, each pass is a full rollback, but this is the pass-per-error loop WR3-01 was meant to end.
**Fix:** (a) Run the reference lookups over every row that is not already present, not only over `built`, and skip a key that the rule stage already set (`failures.ContainsKey`). The row data is there even when the rule failed. (b) Fold the null-row and repeated-id checks into the same dictionary instead of returning early, and give the repeated-id message the approved prefix. (c) Say in the class doc "each row shows its first broken rule". If the owner prefers the current staging, change the doc to say so.

#### IN7-02: The stamp time checks do not bound the value, only reject the exact default

**File:** `src/Csps.Domain/Common/ImportedAttribution.cs:59`, `:74`
**Issue:** The plan's purpose line is "never store year 0001". Only `default` (exactly 0001-01-01T00:00:00Z) is refused. A legacy SQL "zero date" (1900-01-01) or a time in the future still passes, and so does an update time far after the import clock. Whether such values occur in the legacy data is not known from this repo, and rejecting them changes behavior, which is the owner's call (D-45 listed four rules and no more). I raise it so the owner knows what the four rules do and do not cover.
**Fix:** Ask the owner whether to add a plausibility window (for example a created time no earlier than a set floor and no later than the import clock `now`, which `CompanyExpense.Import` and `Order.Import` already receive). Record the answer as a dated ruling. No code change until then. The 16-16 report could list stamps outside the window without refusing them.

#### IN7-03: One branch in the new row-failure code has no test and cannot be reached today

**File:** `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:99-105`
**Issue:** `AddRuleFailures` has a branch for an error with no field errors (key `[{index}]`). Every failure `CompanyExpense.Import` can return goes through `Reject`, which always sets a field (`CompanyExpense.cs:316-320`, `ImportedAttribution.Reject`), and no fact reaches the branch. It is a guard for a domain change that has not happened. The type allows a null `FieldErrors`, so I rate it Info, not Warning.
**Category:** necessity
**Fix:** Either delete the branch and let `Import` always carry a field, or keep it with a one-line comment and a fact that feeds it (a substitute for the domain result is not possible here, so a test seam would be needed). The Application coverage target is 95%, so closing one uncovered branch by deletion is the cheaper way.

#### IN7-04: Cost of the `#if DEBUG` choice: no Release coverage is lost, but three things change

**File:** `tests/Csps.Server.IntegrationTests/Orders/ImportOrderEndToEndTests.cs:1`, `:291`
**Issue:** I checked what a Release test run lost. Nothing ran before: the Testing host throws at start in a Release build, so all seven facts failed there (the SUMMARY shows 7 of 7, and `OrderLockTests` fails the same way), and CI builds no Release tests (14 D-119). The production Release host does not register `ImportOrderHandler` at all, so no Release-only code path of the handler is exercised by this class either. So the answer to the question is: no Release-only coverage is lost. Three side effects: (1) the plan's WR5-04 criterion ("the Release run reports the same passed count as the Debug run") cannot be met, as the SUMMARY says. (2) `dotnet test -c Release --filter-class "*ImportOrderEndToEndTests"` now exits with code 8 ("zero tests ran"), which a script that expects 0 reads as a failure; any plan command that still carries this filter must be dropped (the 16-24 PLAN verify line still carries it; the 16-25 one does not). (3) The file is the only Server integration class that uses a whole-file `#if DEBUG` instead of the project's `Compile Remove` list (14 D-72), so the next person finds two conventions. The reason (the exact-match `ReleaseBuildTests` guard) is sound but is written nowhere except the class summary.
**Fix:** Accepted as built. Add one sentence to `docs/development.md` or the `Csps.Server.IntegrationTests.csproj` comment: "A class that only needs the Testing host and names no Testing-only type is wrapped in `#if DEBUG`; a class that names one is in the Release `Compile Remove` list." Keep the 16-25 idea of a fact that every Testing-host test class is Debug only, since the whole host cannot start in Release.

---

_Wave 6 (16-24) reviewed: 2026-12-16T08:06:22-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 6 outcomes, 16-24 (orchestrator, 2026-12-16)

| Finding | Outcome |
|---|---|
| WR7-01 | Deferred to 16-15: the run log prints each refused row's own legacy id and the approved message, not the batch's first id and an index. |
| WR7-02 | Deferred to 16-25: a final catch that clears the tracker on any failed save, with a test for a cancelled save and an interceptor refusal. |
| WR7-03 | Deferred to 16-25: remove the dead `TryAddScoped` line and base its guard on the Debug-only file instead. |
| WR7-04 | Deferred to 16-25: tests for the discount and expense unknown-person paths, the order stamp's own updater, the check order, and a row with both a rule failure and an unknown id; make the refused-then-good batch test fail without the clear. |
| IN7-01 | Accepted: staged checks are fine for an iterative rehearsal; 16-18's report states that a fixed row may show its next problem on the next run. |
| IN7-02 | Owner D-52: refuse and list dates before the earliest legacy year and later than the run start. 16-15 adds it at the plan step. |
| IN7-03 | Deferred to 16-25: remove the unreachable branch or test it. |
| IN7-04 | Accepted: no Release coverage lost; the Debug-only convention is pinned by 16-25's guard. |

## Wave 7 review (16-15, 16-16, 16-25)

*Created: 2026-12-16T12:05:01-06:00 · Updated: 2026-12-16T12:05:01-06:00*

**Reviewed:** 2026-12-16
**Depth:** standard
**Plans:** 16-15 (import plan step, totals and time checks, resume, hardening), 16-16 (the reconciler), 16-25 (server-side fixes, part 2: tracker clear, "Legacy import" labels, seam and Release guards).
**Files Reviewed:** the 75 non-planning files of `git diff 55d287d6 629fcc0d`. I read in full: `ImportPlan`, `ImportCommand`, `OrderImporter`, `CompanyExpenseImporter`, `Program`, `RunLog`, `RunProgress`, `FieldPaths`, `TotalsCheck`, `TransferClasses`, `TargetFacts`, `ReferenceChecks`, `GarmentsProductType`, `PlanNote`, all seven `Reconciliation/` files, `LegacyImportMapping`, `LegacyAttribution`, `LegacyTimeWindow`, `TieOffsets`, `StaffDisplayNames`, `CspsUnitOfWork` and the `src/` diff. I read the new tests `ImporterTests`, `ImportPlanTests`, `ReconcilerIndependenceTests`, `ImportSavesOnceTests`, and the `ImportStampSeamTests`, `LayerTests`, `ReleaseBuildTests` and `SeamFixtures` diffs. The other new tests I read by diff or skimmed (`ReconcilerTests`, `RunGuardsTests`, `EndToEndTests`, `LegacyTimeRulesTests`, `CspsUnitOfWorkTests`). I did not build or run anything, and I did not read `_local/`.
**Findings:** 0 Critical, 6 Warning, 10 Info (wave 7 only). One Info item is a necessity finding.

### Summary

**No blocker.** The plan step does what D-01, D-52, D-53 and D-54 ask. Every order and company expense is mapped and passed through `Order.Import` and `CompanyExpense.Import` before any write. A rejected row stops both verbs with exit 2 and a list. The real run stops before Garments is created. The totals check compares five stored figures by decimal value, so 12.5000 equals 12.50 and one centavo is a difference. The time window uses `>` and `<`, so an instant exactly on an edge passes, and a test pins that. D-54 is covered: `CheckDeletedPaymentTimes` holds both dates of a deleted payment to the window. The tie step shrinks so a group stays below the next stored time, and `datetimeoffset(7)` can hold the smaller step.

**Does the dry run write?** Not today. I traced every call on the dry-run path: people read, `GarmentsProductType.FindAsync`, `ReferenceChecks`, `TargetFacts`, `NumberTakenAsync` and `FindPresentLegacyIdsAsync` are all reads, and `EnsureAsync` and the handlers sit behind `!run.DryRun` or `if (dryRun) continue`. But nothing enforces it (WR8-01).

**Parity of the dry run with the import.** `OrderImportRules.Default` sets `AllowInactivePeople`, so the dry run's "person exists" lookup matches what the handler checks. The category, list entry and creator and updater lookups match too. I found no check the handler makes that the plan skips, except the pending Garments id, which is documented.

**Reconciler.** It is pure and recomputes every expectation from the raw legacy rows. Its figures use `decimal` throughout, with no float and no rounding on the way in. The read-only guard does refuse a save and `ExecuteDelete`: `CspsDbContextOptions.Configure` adds only the audit-log interceptor, so the `InvalidOperationException` in the write-refusal fact can only come from `ReadOnlyCommandGuard`. Its blind spots are in WR8-03 to WR8-06.

**Log lines.** I read every `WriteLineAsync` in the tool and every string that reaches one. The lines hold counts, legacy ids, reason keys, order numbers of staff orders, fixed figure names and plain-character paths. I found no name, amount, note text or exception text. The only free text that can reach the output is the tail of an approved expense sentence (IN8-05).

**`CspsUnitOfWork`.** The last `catch (Exception)` sits after the three specific catches, rethrows with `throw;`, and clears only after `TranslateSaveFailure` has seen the exception. The comment "every failed save empties the tracker" is now true. The two new facts do fail without the catch.

**Guards.** The architecture rules are built over a type set, and each has a fixture that must fail it. I checked that the fixture facts cannot pass for the wrong reason: `TheFixtureTypesAreFoundSoTheFixtureFactsSeeThem` pins that the fixtures resolve, so an empty set would fail that test. The Release guard has a positive control. The weak spots are small (IN8-10).

**Project rules.** I searched the diff for em dash, en dash and U+2212: none. No SQL text was added under `src/` or `tools/`. Tests use `ExecuteTestSqlAsync` (IN8-08). Comments are longer than "minimal" in places, but they match the style of the rest of the tool and are not history notes.

Necessity: I read `necessity-review.md`. One item qualifies (IN8-07).

### Warnings

#### WR8-01: The dry run has no read-only guard, and the test that says it writes nothing cannot see updates

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:42`, `tools/Csps.LegacyMigration/Hosting/MigrationHost.cs:30-40`, `tests/Csps.LegacyMigration.Tests/EndToEndTests.cs:27-40` and `:443-461`
**Issue:** D-53 says the dry run "never writes, not even inside a rolled-back transaction", and D-22 runs it against the live database. The only thing that keeps it read-only is that no dry-run code path calls a save. `MigrationHost.Build` is the same for both verbs: a normal read-write `CspsDbContext`, the always-on import stamp scope, and the writing handlers in the container. The reconciler already shows the stronger design (`ReadOnlyCommandGuard`), so the tool has the means. The proof test (`ADryRunWritesNothing`) compares row counts of ten tables before and after, on an empty target. An update to an existing row (a counter lift, a product type edit) does not change a count, and the target is empty in that test, so there is no row to update. Tables outside the ten (site settings, users) are not looked at.
**Failure scenario:** Someone adds a "heal the Garments entry" step, or a read helper that touches `IUnitOfWork`, to the shared preparation code. Both verbs run it. The dry run on the live database during D-22 writes a row and every test passes, because the target in the test is empty and the count of the touched table is not compared, or the write is an update.
**Fix:** Build the dry-run provider with a guard: pass `dryRun` to `MigrationHost.Build` and add `services.ConfigureDbContext<CspsDbContext>(options => options.AddInterceptors(new ReadOnlyCommandGuard()))` for it (`ImportSavesOnceTests` already uses `ConfigureDbContext`). First confirm every read on the dry-run path is a LINQ read, because the guard refuses anything else. Then make the proof test count every table of `context.Model.GetEntityTypes()` and, for the tables with rows, a hash or the max `UpdatedAtUtc`, and run it on a target that already holds a staff order and a Garments entry.

#### WR8-02: The cancel theory passes even when the run ignores the cancel

**File:** `tests/Csps.LegacyMigration.Tests/EndToEndTests.cs:345-372`
**Issue:** The 16-15 summary says "the cancel theory asserts the cancel happened in every case". It asserts that the clock source was asked for its Nth read (`source.IsCancellationRequested.ShouldBeTrue`). That proves the test cancelled, not that the tool stopped. The message check sits inside `if (exit == Program.Failed)`, and nothing requires `Failed`. If the tool ignored the token completely, the first run would finish with exit 0, no partial order would exist, the rerun would skip everything, and the order count of 3, item count of 4 and expense count of 1 would all hold. Every case would pass.
**Failure scenario:** A later change swallows `OperationCanceledException` in `OrderImporter` or removes `ThrowIfCancellationRequested`. Ctrl+C then no longer stops a long import until it ends, and the theory stays green.
**Fix:** Count the clock reads of a full run, R (the next fact already measures it). For each case where the cancel lands before the last cancel check, require `exit.ShouldBe(Program.Failed)` and the cancel message. At least assert that, for the early cases (1 to 3), the first run saved fewer than 3 orders, and that `exit` is `Failed` for them. Drop the `if` around the message check.

#### WR8-03: The reconciler independence guard does not cover the shared mapping code

**File:** `tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs:20-33`, `:68-83`
**Issue:** D-14 says the reconciler uses nothing the import produced, and the 16-16 summary says the scan finds none of "the import namespaces, plan or mapping types". The name list holds `Csps.LegacyMigration.Importing`, `Planning`, `Reading`, `Hosting` and a few type names. It does not hold the namespaces `Csps.Legacy.Shared.Mapping` and `Csps.Legacy.Shared.People`, nor the types `LegacyAttribution`, `LegacyDates`, `LegacyValues`, `LegacyReasons`, `NoteLines`, `TieOffsets`, `LegacyTimeWindow` and `LegacyPeople`. The reflection fact only flags namespaces that start with `Csps.LegacyMigration`, so it cannot see `Csps.Legacy.Shared.*` either. A reconciler that called `LegacyDates.ToManilaDate` or `LegacyValues.Money` would pass both facts. Those are the very functions whose bugs the reconciler exists to catch (the Manila year in the order number, the rounding).
**Failure scenario:** A maintainer finds the reconciler's own `ExpectedNumber` duplicated and swaps it for `LegacyDates.ToManilaDate`. The import and the check now share one date rule. A wrong year in `LegacyDates` produces a wrong number on both sides, so the reconcile passes on a wrong import.
**Fix:** Add `Csps.Legacy.Shared.Mapping`, `Csps.Legacy.Shared.People`, `LegacyAttribution`, `LegacyDates`, `LegacyValues`, `LegacyReasons`, `NoteLines`, `TieOffsets`, `LegacyTimeWindow` and `LegacyPeople` to `ImportNames`. In the reflection fact, flag any namespace that starts with `Csps.Legacy.Shared` except `Csps.Legacy.Shared.Source` (the row types). Add scanner cases for `using Csps.Legacy.Shared.Mapping;` and `LegacyDates.ToManilaDate(x)`, and mutation-check once as the plan did for `Importing`.

#### WR8-04: Company expenses are reconciled by count and total only

**File:** `tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs:57`, `:73`, `tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs:62-67`
**Issue:** Orders get a per-order, per-figure comparison. Company expenses get one count line and one sum line. `CspsCompanyExpense` carries `LegacyId`, `Amount` and `PaidByUserId`, and the legacy rows carry the same id and amount, but nothing compares them row by row. The expense date, category and payer are not compared at all (the payer only feeds the per-person report, which "never makes a run fail"). The migration's core promise is "zero loss" and money on hand per person (D-15).
**Failure scenario:** An import slip gives expense 12 the amount of expense 13 and the reverse (or maps two legacy rows to wrong dates). Count and total are unchanged, so the reconcile prints "passed" and the owner signs it off under D-13. Staff money on hand is wrong.
**Fix:** Join `legacy.Expenses.Where(IsCompanyExpenses)` to `csps.CompanyExpenses` by `ExpenseId == LegacyId` and list a row as unexplained when the amount differs, when a legacy id is missing or extra, or when the date differs (compute the Manila date in the reconciler itself, as `ExpectedNumber` does). Add `ExpenseDate` to `CspsCompanyExpense`. Add a fact that swaps two amounts and expects exit 2.

#### WR8-05: The explained classes are counted from the legacy side only, so a lost deleted payment still reads "explained"

**File:** `tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs:45`, `:54`, `tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs:46-60`
**Issue:** The Payments line subtracts `deletedPayments` (counted in the legacy rows) and expects the target to hold the rest. D-34 says a deleted payment is kept as a dated line in its order's note. The reconciler never reads the target note (`CspsOrder` has no notes field), so it cannot see whether those lines exist. The same is true of discount giver lines. The summary lists "transfers, users, done flags and status categories" as not measured, but not the deleted payments and discounts, which look measured and are not.
**Failure scenario:** A mapping change drops `removedPayments` from `NoteLines.Compose`. Three deleted payments, with their amounts and dates, vanish from the target. The counts still balance (the three are "explained"), the sums of kept payments match, and the reconcile passes. Information is lost without a trace.
**Fix:** Read `Notes` into `CspsOrder` and count, per order, the lines that start with `Legacy payment removed:`. Compare that count with the legacy deleted payments of the order, and list a difference as unexplained. The prefix is the one fixed word of the format, so this does not share the import's note builder. Do the same for `Legacy discount "` lines against the legacy discounts. Add facts that blank an order note after the import and expect exit 2. Until it lands, add "deleted payment notes are not measured" to the stated limits in the report.

#### WR8-06: A target order whose number contains "-L" but does not parse is dropped without a word

**File:** `tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs:86-105`
**Issue:** `ReadAsync` selects orders with `Number.Contains("-L")` and then keeps only those where `OrderNumber.TryParseLegacy` succeeds. A number that has "-L" but fails the strict parse (a wrong digit count or year) is neither in `Orders`, nor in `ExtraTargetOrders`, nor in any count. `Extra orders` is computed from `csps.Orders`, which no longer holds it.
**Failure scenario:** A mapping bug writes `ORD-2025-L91` or `ORD-25-L0091`. The legacy order shows "Missing in the target" (blocking), which is good, but the stray row itself is invisible, so the report cannot tell the owner that a malformed legacy-style order exists, and a later fix of the mapping would leave the stray order in place with no signal.
**Fix:** Keep the unparsed numbers: add `IReadOnlyList<string> MalformedLegacyNumbers` to `CspsSide`, fill it in the `else` of the loop, and add each to the `extras` list in `OrderRows` (or its own unexplained line "Malformed legacy-style order number"). Add a fact with a target order numbered `ORD-2025-L91`.

### Info

#### IN8-01: "The used order type" is the lowest id, while the reconciler decides by use

**File:** `tools/Csps.LegacyMigration/Planning/ImportPlan.cs:78-79`, `:220-223`, `tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs:47-48`
**Issue:** The plan treats the lowest `OrderTypes` id as the used type, rejects every order of another type, and lists every other type as "unused". LEGACY-MAPPING says "the first row is the one every order uses", which is where the rule comes from, but the data does not enforce it. The reconciler counts a type as unused when no order has it. If the used type were not the lowest id, the plan would reject all 91 orders as `order.type-not-garments` and list the real type as unused. It fails closed, so no data is at risk, but the message would point at the wrong thing.
**Fix:** Derive the used type from the orders: the distinct `OrderTypeId` values of the orders. If there is exactly one, that is the used type and the others are unused. If there is more than one, reject the orders outside the most common one, or stop with a plain line. Use the same definition in the reconciler.

#### IN8-02: Every status is listed as "category dropped", but the reconciler counts only statuses that have a category

**File:** `tools/Csps.LegacyMigration/Planning/ImportPlan.cs:215-218`, `tools/Csps.LegacyMigration/Reconciliation/LegacySide.cs:58`
**Issue:** `LeftOut` prints `Skipped: Statuses {id} (status.category-dropped, 15 D-18)` for every key of `StatusNames`. The reconciler counts only rows with a non-empty `StatusCategory`. The run log can say three categories were dropped when the data holds fewer, and the two reports disagree.
**Fix:** Read the category into the import set (a set of status ids that have one) and list only those, or word the line "Statuses: N (category not imported)".

#### IN8-03: The failed-run message still tells the owner to run the dry run again

**File:** `tools/Csps.LegacyMigration/Program.cs:30`
**Issue:** WR6-05 asked for "Run it again; saved records are skipped" for a failure in the write step. The summary closes WR6-05 with the progress line, but `FailedMessage` is unchanged. The dry run does not help after a write failure, and the progress line that follows says what was saved.
**Fix:** Change the ending to "A second run skips what is already saved. If it fails the same way, ask for help." and update the one fact that pins "unexpected error".

#### IN8-04: Deleting the empty-error branch leaves a null-forgiving read

**File:** `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs:103`
**Issue:** IN7-03 was closed by deleting the "no field errors" branch, which is right today (`CompanyExpense.Import` always names a field). The loop now reads `error.FieldErrors!`. The plan step's `Describe` in `ImportPlan.cs:171-175` handles a null `FieldErrors`, so the two callers of the same domain call differ. If the domain ever returns a field-less error, the handler throws a `NullReferenceException` inside the transaction, the tool prints "unexpected error", and the owner gets no legacy id.
**Fix:** Keep the deletion but fail loudly with a message that names the row: `error.FieldErrors ?? throw new InvalidOperationException("CompanyExpense.Import returned an error with no field.")`, or add one fact that pins the domain contract (every `Import` failure has a field).

#### IN8-05: The approved-sentence filter checks a prefix, not the whole sentence

**File:** `tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs:136-137`
**Issue:** IN6-07 added an allow-list for paths. The row messages use `^Legacy expense \d{1,9}: [^\r\n]{1,200}$`. Anything after the prefix, up to 200 characters, is printed. The messages are fixed sentences today, but nothing pins that. A future message like `$"Description '{value}' is too long"` would pass the filter and print a customer's text.
**Fix:** Build the allowed set from the handler's own constants (`ExpenseRules.*` messages, `ImportedAttribution.PersonNotFound`, the repeated-id text), and print a message only if the part after the prefix equals one of them. Add the `SENTINEL` fact with a prefixed but unapproved tail.

#### IN8-06: Optional parameters switch two safety checks off by default

**File:** `tools/Csps.Legacy.Shared/Mapping/MappedRows.cs:62-70`, `tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs:57-58`, `:112`, `:182`
**Issue:** `LegacyMappingContext.Window` and `UsedOrderTypeId` default to null, and null means "open window" and "no type check". The D-52 time rule and the order type rule are D-01 gates, but they fail open if a caller leaves the argument out. `ImportPlan` is the only production caller and sets both, so nothing is wrong now. Plans 16-18 and 16-19 will build more contexts.
**Fix:** Make both required constructor arguments, and give tests an explicit `LegacyTimeWindow.Open` and a `null` type through a test helper (`Windowed` already exists).

#### IN8-07: `CheckPartsBelong` guards a state the only caller cannot produce

**File:** `tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs:197-219`
**Category:** necessity
**Issue:** The check rejects an item, payment, discount or expense whose `OrderId` differs from the order it was handed to. Its only caller is `ImportPlan.Build`, which passes `set.PartsByOrder()`, and that groups each part by its own `OrderId`. So `item.OrderId != id` cannot be true there, and the `part.not-in-order` reason cannot be produced by the tool. The rows with no order at all are caught by `FindUnplacedRows`. The check was added for IN5-05 to protect a public `MapOrder` that has no other caller.
**Evidence it cannot occur:** `LegacyImportSet.PartsByOrder` (`LegacyImportSource.cs:40-49`) builds each order's parts from `ToLookup(row => row.OrderId)[order.OrderId]`.
**Fix:** Keep it only if `MapOrder` is meant to be called with hand-built parts elsewhere. Otherwise delete `CheckPartsBelong`, the reason key and the fact `PartsThatNameAnotherOrderAreRefusedByTheirOwnIds`, and note in the `MapOrder` summary that the caller groups the parts.

#### IN8-08: About a dozen raw SQL statements in the 16-15 tests

**File:** `tests/Csps.LegacyMigration.Tests/RunGuardsTests.cs:43`, `:58`, `:75`, `:92`, `:102-112`, `:128`, `:183`; `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:81-82`
**Issue:** The 16-15 tests change legacy data with `ExecuteTestSqlAsync("UPDATE [Orders] SET ...")` and `$"DELETE FROM [{table}]"`. The helper is allowed by D-64 on throwaway `CSPS_Test_` databases, and its summary names schema drift as the use. The owner rule is "no inline SQL, use the ORM". 16-16 avoided it for the same job and used a test-only EF write context (deviation 6), so the two plans handled the same need in two ways. This is test code, so I do not rate it higher.
**Fix:** Ask the owner whether D-64 covers data edits. If not, move the edits to one test-only EF write context in `ToolHarness` (the 16-16 way). If yes, record that in D-64.

#### IN8-09: A test reads a planning document

**File:** `tests/Csps.LegacyMigration.Tests/ImportPlanTests.cs:296-304`
**Issue:** `TheEarliestYearConstantIs...` reads `.planning/LEGACY-SCHEMA.md` and takes the smallest year in any `| YYYY-YYYY |` cell. It is not vacuous (`firstYears.ShouldNotBeEmpty()`), and it is a good way to tie D-52 to the data. But if the document moves when the milestone is archived, a test of unrelated code fails.
**Fix:** Keep it, and add the file to the list of documents that archive steps must not move, or copy the reviewed years into `docs/` and read that.

#### IN8-10: The Release guard finds the Testing host and the handler only by their own names

**File:** `tests/Csps.ArchitectureTests/ReleaseBuildTests.cs:181-188`, `:190-198`
**Issue:** A Server test is flagged only when one file names both `CspsApiFactory` and an `Import...Handler` type in Release code. A test that starts the host through a base class or helper (which names `CspsApiFactory`) and a second file that names the handler would each look harmless. The handler names also come from the "Import...Handler" naming of public Application types, so a third handler with another name is not covered. The guard has a real positive control and the scan facts, so it is not vacuous; it is a naming heuristic.
**Fix:** Accept as built. If it ever misses, flag a file that names the handler and derives from or uses a type that is itself in the Debug-only set. Say in the class summary that the guard is by name.

---

_Wave 7 reviewed: 2026-12-16T12:05:01-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 7 outcomes (orchestrator, 2026-12-16)

| Finding | Outcome | Note |
|---|---|---|
| WR8-01 | Deferred to 16-17 | Put `ReadOnlyCommandGuard` on the dry run's target connection, and make the writes-nothing test catch an update (row versions before and after), not only row counts. |
| WR8-02 | Deferred to 16-17 | The cancel theory asserts the tool's exit code and the empty target every time, with no conditional branch. |
| WR8-03 | Deferred to 16-19 | The independence guard also forbids the shared mapping (`Csps.Legacy.Shared.Mapping`, `LegacyDates`, `LegacyValues`), in both the text scan and the reflection check. |
| WR8-04 | Deferred to 16-19 (owner D-57) | Company expenses compared row by row on amount, date and category. |
| WR8-05 | Deferred to 16-19 (owner D-57) | Each removed legacy payment must appear as its note line on the target order. |
| WR8-06 | Deferred to 16-19 | A target order number with "-L" that fails the strict parse counts as an extra target order (fails closed). |
| IN8-01 | Deferred to 16-19 | Plan and reconciler agree on which order type is the used one. |
| IN8-02 | Deferred to 16-19 | Plan and reconciler agree on which statuses count as category dropped. |
| IN8-03 | Deferred to 16-17 (owner D-58) | Failed-run message tells the operator to run the import again. |
| IN8-04 | Deferred to 16-17 | Remove the leftover null-forgiving `FieldErrors!` in the expense handler. (16-17 may touch src only for this line.) |
| IN8-05 | Deferred to 16-17 | The approved-sentence filter matches whole approved sentences, not a prefix. |
| IN8-06 | Deferred to 16-17 | `LegacyMappingContext.Window` and `UsedOrderTypeId` become required, so no caller can turn the checks off by leaving them out. |
| IN8-07 | Deferred to 16-17 | `CheckPartsBelong`: make it reachable through a test seam, or remove it with the reason in the SUMMARY. |
| IN8-08 | Accepted (owner D-59) | Raw SQL stays in test-only edits of the fake legacy restore. |
| IN8-09 | Accepted | The test that reads `.planning/LEGACY-SCHEMA.md` is the intended D-52 pin on the earliest legacy year. |
| IN8-10 | Accepted | Finding the Testing host and the handlers by name is the stated design. The architecture tests guard the layers separately. |

## Wave 8 review (16-17, 16-18)

*Created: 2026-12-16T17:12:00-06:00 · Updated: 2026-12-16T17:12:00-06:00*

**Reviewed:** 2026-12-16
**Depth:** standard
**Plans:** 16-17 (backup hash, restore receipt, read-only restore, dry-run receipt, staff fingerprint, dry-run host guard, carry-forwards) and 16-18 (reconciliation reports, privacy self-check moved to the shared library).
**Files Reviewed:** the 43 non-planning files of `git diff bd47dbd0 972f73e4`. I read in full: `RunGuard`, `DryRunReceipt`, `RestoreReceipt`, `RestoreFacts`, `RunFingerprints`, `RunFiles`, `MigrationHost`, `MigrationSeams`, `ImportCommand`, `Program`, `CommittedSummary`, `PrivateReport`, `ReportFormat`, `PrivacySelfCheck`, `ReconcileCommand`, `ReportWriteResult`, `RowComparison`, `TargetReadContext` and the diffs of `LegacySide`, `CspsSide`, `RunLog`, `RunProgress`, `CompanyExpenseImporter`, `LegacyImportMapping`, `MappedRows` and `FakeLegacyRestore`. I also read `ReadOnlyCommandGuard`, `DiscoveryDbContext.Open`, `ConfirmedPeople`, the receipt writer in `Restore-LegacyReceipt.ps1`, and the tests `BackupGuardTests`, `DryRunReceiptTests`, `DryRunHostTests`, `ToolHarness`, most of `ReportTests` and `RowComparisonTests`, plus the diffs of `EndToEndTests`, `ProgramTests`, `RunGuardsTests`, `ImporterTests` and `ImportPlanTests`. I did not build or run anything, and I did not read `_local/`.
**Findings:** 0 Critical, 4 Warning, 10 Info (wave 8 only). No necessity finding: the guards are deliberate second layers or run on trust boundaries (files, the restore), so the rubric does not apply.

### Summary

**No blocker.** I could not find a way to bypass the source guards or to make the committed summary print a read value. The four warnings are a security guard clause that no test pins, a second "before the first write" check that can only fail on the clock, a test-harness retry that can hide a real nondeterministic refusal, and a reconcile gap that lets changed text pass.

**Answers to the focus questions.**

- **Hash compare and prefix.** `RunGuard.CheckSourceAsync` requires a hex prefix of at least 16 characters, so an empty or short prefix cannot match everything. It then compares the streamed hash with the receipt and with the prefix, both on lowercase hex. The receipt parser is strict (one hash row, a table list with no repeated name, a total equal to the sum), and a table name with an escaped bar fails closed. The hash clause against the receipt has no test that isolates it (WR9-01).
- **Receipt age and clock.** `IsFreshAt` is `now >= passed && now - passed <= 60 min`, so a receipt from the future is refused and the edge of 60 minutes is accepted (the plan text says "under 60 minutes"; the code and tests say "up to and including 60"). The time comes from `seams.Time` at both ends, so a fake clock proves it. The receipt time is when the dry run ended, not when it started, which is the safe side.
- **Double check before the first write.** It only repeats the time test (WR9-02).
- **Staff fingerprint with no match.** For zero matched accounts `StaffFingerprint` is the SHA-256 of the empty string, a valid constant. In production that state cannot be reached: `ConfirmedPeople.OwnerConfirmed` pins "Legacy staff 5" as matched, and the people gate refuses first. The harness runs the test pairs, which match nobody, so a swap test needs `Matched(3)` (it has it).
- **Dry-run write guard.** `ReadOnlyCommandGuard` lets a reader through only when EF marks it a LINQ query and the text starts with SELECT, and it throws on every non-query and scalar command. `SaveChanges` readers carry the `SaveChanges` source, `FromSql` and `ExecuteSql` carry other sources, and `ExecuteUpdate` and `ExecuteDelete` are non-queries, so all are refused. `CspsDbContext` is registered once (`AddDbContextFactory`), and I found no other `SqlConnection` or second context in `src/`. `ConfigureDbContext` is applied to the factory, and `DryRunHostTests` proves a save is refused and that the snapshot sees an update. I found no write that gets through.
- **Privacy self-check (D-60).** The committed summary has no data-dependent text: every printed word is a constant, a count, or `match` or `differ`. The areas in `Rejected by area` are the fixed strings `Counts`, `Sums`, `Order figures`, `Extra orders`, `Attribution`. So the allow list (all letter runs of the empty render, plus entity, sum and reason words) cannot let a real value through, because a value equal to a template word is already printed by the template and nothing prints data beside it. The check is a second layer; its input wiring is not tested (IN9-05). The risk is later: plan 16-19 adds unexplained lines, and any new printed `Subject` or `Area` that comes from data must not be added to the summary.
- **Private folder check.** `IsInsideLocal` normalises with `GetFullPath` first, so `..` and `_locals` fail as tested. It is lexical only (IN9-03).
- **Leaks in output lines.** Every refusal and warning is a constant of `RunGuard`. The new lines hold no row content, hash, path or connection text. I found no leak. The dry-run receipt holds the `server|database` of the target, in the git-ignored `_local/` file only.
- **Project rules.** I searched the diff for em dash and en dash: none. No SQL text was added under `src/` or `tools/`. The only raw SQL is in the test kit (D-59, IN9-09). Some comments carry review ids or history (IN9-10).

### Warnings

#### WR9-01: The clause "file hash equals the receipt hash" is not pinned by any test

**File:** `tools/Csps.LegacyMigration/Guards/RunGuard.cs:146`, `tests/Csps.LegacyMigration.Tests/BackupGuardTests.cs:17-37`, `:75-95`
**Issue:** D-07 says the tool compares the backup's SHA-256 with the Phase 3 receipt. The condition is `hash != receipt.Sha256 || !hash.StartsWith(prefix)`. Every test that makes the guard refuse also changes the file's hash away from the committed prefix (`CorruptBackupAsync`), so the prefix clause alone refuses. The one test that separates the clauses (`AHashThatMatchesTheReceiptButNotTheCommittedPrefixIsRefused`) tests only the prefix clause. No test has a file whose hash starts with the prefix but differs from the receipt. If `hash != receipt.Sha256` were deleted, every test would still pass.
**Failure scenario:** A refactor of `CheckSourceAsync` drops or inverts the receipt comparison. The tool then trusts a 64-bit prefix alone, and a backup that matches the prefix but is not the receipted file (a damaged copy, a second file with a forged prefix) is read. All 320 tests stay green. This is the main D-07 control (CWE-345).
**Fix:** Add a harness helper that writes a receipt whose hash differs from the file but shares its first 16 characters (change only the tail), and a fact that `dry-run` and `import` both refuse with `RunGuard.NotVerified`. Mutation-check once by deleting the clause.

#### WR9-02: The second "before the first write" check passes the same facts, so it can fail only on the clock

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:98-103`, `:120-131`; `tools/Csps.LegacyMigration/Guards/RunGuard.cs:76-92`
**Issue:** The plan says the guard runs "before the plan and again before the first write" and T-16-39 says the real run "re-plans before writing". The summary says "the real run checks it twice". `PrepareAsync` calls `BeforeFirstWriteAsync(runFacts)`, and `WriteAsync` calls it again with the same `prepared.Facts`, the same cached `_backupHash`, and the same `run.Seams.LocalTargetConnection`. Between the two calls only log lines are written. The second call re-reads the receipt file and the clock, nothing else. It does not hash the file again, does not read the restore's read-only flag or counts again, and does not recompute the plan hash or the staff fingerprint. The plan that is written (rebuilt at line 130 after Garments) is not compared with the receipt and its rejected list is not looked at. In a real run the span from the source check to the first write covers reading all legacy rows, the people read, the plan and the reference lookups. No test fails if the second call is deleted.
**Failure scenario:** The restore is made writable, a row is edited and the flag is set again during that span (an owner mistake, or a script run in a second window). Both receipt checks pass because they only compare values computed earlier, and the real run imports from the edited restore. The same hole exists for a row added to the target between the facts read and the first write, which only the per-order skip protects.
**Fix:** Either make the second call do real work or drop it and say so. Real work: have `BeforeFirstWriteAsync` take the restore facts again (`RestoreFacts.ReadAsync`, which is cheap) and compare the flag and counts, recompute `RunFingerprints.PlanHash` over a fresh `TargetFacts`, and compare the rebuilt plan's numbers with the receipt. Add one fact that clears the read-only flag through `FakeLegacyRestore` between the two checks (a seam on the guard is enough) and expects exit 2.

#### WR9-03: The harness retry on "not read-only" can hide a real, intermittent tool refusal

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:158-184`
**Issue:** `RunOnReadOnlyRestoreAsync` runs the command, and if the exit is 2 with the sentence `NotReadOnly` it sets the flag again and runs the command a second time, returning only the second result. The loop in `MakeRestoreReadOnlyAsync` confirms the flag through `RestoreFacts.ReadAsync`, which is the code under test. The flake note says about 2 runs in 320 saw the flag unset "a moment after the harness had read it as set", cause not found. The retry removes the evidence: nothing records that a retry happened, so a rate that climbs from 2 in 320 to 20 in 320 stays invisible. If the cause is in `RestoreFacts` (a read that returns no row, a name or collation match, a race with `ALTER DATABASE ... WITH ROLLBACK IMMEDIATE`), the same intermittent refusal will reach the owner at the 16-22 rehearsal, and the harness already trained everyone to ignore it. Direct `Program.RunAsync` callers (the cancel theory, the fake-clock facts) have no retry, so the flake can still turn them red with no explanation.
**Failure scenario:** A later change to `RestoreFacts` (for example `Take(2)` replaced by a join that can return zero rows while the database is changing state) makes the tool refuse intermittently on a correctly marked restore. Tests stay green because of the retry. The owner meets "The legacy restore is not read-only" on a restore that is read-only and loses trust in the guard, or turns it off.
**Fix:** Keep the retry only as a counted exception. Count each retry in a static, and add one test (or a dispose check on the last test of the run) that fails when the count is above a small number, with the run's exit and the flag read from a separate master connection in the message. Verify the flag through a master-database query in the harness, not through `RestoreFacts`. Better: find the cause (log `state_desc`, `is_read_only` and the connection's database for the failing read) and remove the retry. Record the open cause in the backlog.

#### WR9-04: Changed text never blocks the reconcile, and a stored note is accepted as "lines added" whatever it says

**File:** `tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs:117-169`, `tests/Csps.LegacyMigration.Tests/RowComparisonTests.cs:54-70`
**Issue:** `text.changed` is informational (16-18 summary, "Stated limits"). The reconciler's exit code does not read the transformed list, so a stored customer name or note that differs from the legacy text still ends in `Result: pass`. Item, discount and expense text is not compared at all (deviation 6). The note comparison also has a hole: when the legacy note is empty and the stored note is not, the code adds `notes.lines-added` without checking that the stored lines are the known payment or discount lines (`stored is not null && (note is null || ...)`). The theory has no row for "legacy note empty, stored note is other text". The summary calls the limit "the owner's call", but no ruling is recorded in 16-CONTEXT.
**Failure scenario:** An import bug (or a mapping change) writes another order's note, or a swapped customer name, on two orders. The legacy note of the first is empty. The reconcile reports `notes.lines-added` or `text.changed` as an informational row, `Result: pass`, and the owner signs it off under D-13. Customer-facing text is wrong in production, which is exactly the "zero loss" promise.
**Fix:** Ask the owner for a ruling and record it as a D-number. Recommended: make a customer-name mismatch and a stored note that is neither the legacy note nor "legacy note, newline, known lines" an unexplained line (exit 2). For the empty-note case, require every stored line to start with the fixed words of the two note formats (`Legacy payment removed:` and `Legacy discount "`, as D-57 plans for the payment lines). Add the missing theory rows. Until then, list "text differences are not blocking" under the stated limits in the report.

### Info

#### IN9-01: The guards bind the file, the receipt and the table counts, not the restore's content

**File:** `tools/Csps.LegacyMigration/Guards/RunGuard.cs:146-155`
**Issue:** Plan truth 2 says "so the restore read is the verified backup". The tool hashes `_local/legacy-20261006.bak` and compares the restore's per-table row counts with the receipt. It cannot tell that the restore holds that file's data: any in-place edit that keeps the counts (a corrected amount) passes, as long as the read-only flag is set again. The script's receipt carries no content checksum by design (D-04, "no user table is ever read").
**Fix:** Accept and say so in the 16-17 summary and the runbook, or ask the owner whether the receipt script may add one aggregate checksum per table (a named exception to the no-raw-SQL rule, like 15 D-64). Do not claim more than the counts prove.

#### IN9-02: A failed or interrupted dry run leaves the earlier receipt valid

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:157-161`, `tools/Csps.LegacyMigration/Guards/RunGuard.cs:98-121`
**Issue:** The receipt is written only by a passing dry run and never deleted. After a pass, a second dry run that is refused or cancelled does not touch the file, so an import in the next hour can still use the first receipt. Today this is harmless because the real run repeats every check itself.
**Failure scenario:** A later change adds a check to the dry run that the real run does not repeat. The owner sees the dry run fail, runs the import anyway, and the stale receipt lets it through.
**Fix:** Delete the receipt at the start of every dry run, before the guard runs. Add a fact: pass, corrupt the backup, dry run fails, `File.Exists` is false.

#### IN9-03: `IsInsideLocal` is a text test on the path, not a test of the repository's ignored folder

**File:** `tools/Csps.LegacyMigration/Reports/PrivateReport.cs:20-25`, `tools/Csps.LegacyMigration/Reports/ReportFormat.cs:41-50`
**Issue:** It accepts a path when any segment equals `_local` in any letter case, including an ancestor outside the repository (`D:\_local\sync\repo\docs`), and it does not resolve links or junctions. `ReportFormat.Save`, the one shared writer, does not check anything, so the guard lives only in `PrivateReport.Save`. `.gitignore` has an unanchored `_local/`, so any real folder named `_local` is ignored inside the repository, which makes the common case safe. The caller of plan 16-19 builds the folder from `RunFiles` and the tool never reads it from the command line, so there is no path from input to a bad folder today.
**Fix:** Anchor the check to the repository root that `RunFiles.RepositoryRoot` finds: the full path must start with `<root>/_local/`. Pass the root to `PrivateReport.Save` (or the request). Keep the segment test as a second check. Add a fact for an ancestor `_local` outside the root.

#### IN9-04: A refused summary hides an unexplained result behind exit 1

**File:** `tools/Csps.LegacyMigration/Reconciliation/ReconcileCommand.cs:70-71`
**Issue:** `exit = refused ? ReportRefused : result.Passed ? Passed : Unexplained`. If the summary is refused and the reconciliation also has unexplained differences, the exit is 1, the same as a failed read. The 16-19 verb and any script that reads "2 means cutover is blocked" will see "tool problem" instead.
**Fix:** Return `Unexplained` first when the result did not pass, and `ReportRefused` only for a passing result, or add a distinct code. The refusal sentence is printed either way.

#### IN9-05: Nothing proves that the values the run read reach the self-check

**File:** `tools/Csps.LegacyMigration/Reconciliation/ReconcileCommand.cs:56`, `:75-79`, `tests/Csps.LegacyMigration.Tests/ReportTests.cs:428-446`
**Issue:** `TheDatabaseAndServerNamesOfTheRunAreNeverInTheSummary` cannot fail on a broken guard: the template prints no name, so the file would hold none whether `ConnectionFacts` is wired or not. I found no test that mentions `ConnectionFacts` or `ReadValues`. One run test plants the value `2026` in an order name, which proves only the legacy order text path. Deleting `.Concat(ConnectionFacts(request))`, the users part of `LegacySide.ReadValues`, or `CspsSide.ReadValues` leaves every test green. The planted-value facts call `CommittedSummary.Save` directly with their own list.
**Fix:** Make `ConnectionFacts` internal and assert it returns the four names. Add reconcile-level facts that plant a value through each source (a legacy item description, a legacy user name, a target customer name, a target note line, a staff email) in a way that reaches the template, for example by printing it as a reason key through a test-only `RowComparisonResult`, or unit-test `ReadValues()` against the rows you seed.

#### IN9-06: A legacy text that is only a year or a count blocks the committed summary for good

**File:** `tools/Csps.Legacy.Shared/Findings/PrivacySelfCheck.cs:53-65`, `tools/Csps.LegacyMigration/Reports/CommittedSummary.cs:56`, `tests/Csps.LegacyMigration.Tests/ReportTests.cs:391-409`
**Issue:** The 16-18 summary states this limit and a test pins it. The summary always prints the current year (the `Created` and `Updated` stamp) and its counts (91 orders, 202 items, 189 company expenses and so on). Any legacy text value of three or more characters equal to one of those tokens, such as an order named `2026`, a note `189`, or an item `202`, refuses the summary with no way to produce it, because the restore is read-only and D-03 forbids an overrides file. The probability is small. The effect is that the D-09 summary cannot be written until the owner changes the legacy data.
**Fix:** Search purely numeric values only as part of a longer token, or skip numeric values when the summary has no data position (it has none). Or ask the owner whether such a value should be allowed (a recorded ruling), as D-60 did for template words.

#### IN9-07: The user list shares the import's people matcher, which the independence rule for plan 16-19 will forbid

**File:** `tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs:201-215`, `tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs:3`, `tools/Csps.LegacyMigration/Reconciliation/TargetReadContext.cs:8`
**Issue:** `RowComparison.Users` calls `LegacyPeople.Build`, the matcher the import uses. 16-18 deviation 5 states this. The orchestrator outcome for WR8-03 sends a guard to 16-19 that forbids `Csps.Legacy.Shared.Mapping`, `LegacyDates` and `LegacyValues`, and the original WR8-03 fix also lists `Csps.Legacy.Shared.People` and `LegacyPeople`. Plan 16-19 will either trip over its own guard or leave `People` out without a record.
**Fix:** Decide now and write it in 16-19: either allow `Csps.Legacy.Shared.People` for the user list with a recorded reason (it only lists, and D-46 and D-51 already pin the pairs), or compute the MIG-06 list from the legacy user rows and the staff list with a small matcher of its own.

#### IN9-08: The failed-run sentence is wrong for a failed dry run and for a failure in the first step

**File:** `tools/Csps.LegacyMigration/Program.cs:30`, `:129-134`
**Issue:** D-58 and D-64 approved "Run the import again to finish: what is already saved is skipped. If it asks for a dry run first, do that and then run the import." The handler prints it for any exception, also when the verb was `dry-run` or when the step was "checking the backup and the restore" (for example the restore database is missing, or the file is locked). Then nothing was saved and the operator is told to run the import, which will refuse for the missing receipt.
**Fix:** Print the D-58 sentence only when `progress.Step` is at or after `SavingOrders`. Otherwise print "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Fix the problem named by the step and run the dry run again." Show the owner the second sentence, because D-64 approved wording was for the first case.

#### IN9-09: The read-only switch is DDL through a second raw-SQL helper, which D-59 does not name

**File:** `tests/Csps.Legacy.Testing/FakeLegacyRestore.cs:168-201`
**Issue:** D-59 allows "test-only edits of rows in the fake legacy restore through the kit's existing `ExecuteTestSqlAsync` helper". `MakeReadOnlyAsync` and `MakeWritableAsync` run `ALTER DATABASE` through a new private helper, `ExecuteOnMasterAsync`, with `ExecuteSqlRawAsync` and an `EF1002` suppression. The plan (16-17) itself names one `ALTER DATABASE` statement, and the name is guarded by `TestDatabaseName.IsDisposable`, so the risk is low. But the helper is a second raw-SQL entry the owner did not name.
**Fix:** Add one sentence to D-59 ("and `ALTER DATABASE ... READ_ONLY` or `READ_WRITE` on the fake's own throwaway name, from the master database") so the next review does not ask again.

#### IN9-10: Some new comments carry review ids or history

**File:** `tests/Csps.LegacyMigration.Tests/ImportPlanTests.cs:310`, `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:158-159`, `tools/Csps.LegacyMigration/Hosting/MigrationHost.cs:19`, `tests/Csps.LegacyMigration.Tests/DryRunHostTests.cs:17`, `tools/Csps.LegacyMigration/Guards/RunGuard.cs:123`
**Issue:** The rule is "minimal comments, no history narration". Examples: "IN8-07: the map no longer re-checks ...", the harness note "about 2 runs in 300, cause not found, recorded in the 16-17 summary", "(IN6-02)" and "(WR8-01)" in summaries, and "A later plan adds the database's create date (16-19)".
**Fix:** State what the code does now and drop the review ids and "no longer" or "later plan" wording. Keep the decision ids (D-nn) that explain a rule.

---

_Wave 8 reviewed: 2026-12-16T17:12:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 8 outcomes (orchestrator, 2026-12-16)

| Finding | Outcome | Note |
|---|---|---|
| WR9-01 | Deferred to 16-19 (owns RunGuard) | A test where the prefix matches but the file hash differs from the receipt, so removing the receipt compare fails a test. |
| WR9-02 | Deferred to 16-19 | The check before the first write re-reads what can change: re-hash the backup, re-read the read-only flag and table counts, and recompute the plan and staff hashes. A test fails if that check is deleted. |
| WR9-03 | Deferred to 16-19 (owns ToolHarness) | Count harness retries and fail on more than one per run. Confirm the read-only flag through a separate master query, not through the code under test. |
| WR9-04 | Deferred to 16-26 (owner D-65) | Changed text blocks the reconcile, apart from the approved clean-ups. |
| IN9-01 | Accepted | D-07 anchors trust on the verified backup file. The restore is made from that file, and the counts check catches a different restore. |
| IN9-02 | Deferred to 16-19 | A dry run that starts deletes any earlier receipt, so a failed or interrupted dry run leaves none. |
| IN9-03 | Deferred to 16-26 | Resolve the full path (links included) and require it under the repository's own `_local` folder. |
| IN9-04 | Deferred to 16-26 | Exit 2 (unexplained differences) wins over exit 1 (report refused), and both are reported. |
| IN9-05 | Deferred to 16-26 | A test proves the read values, including the connection facts, reach the self-check: a planted server name in the read values is refused. |
| IN9-06 | Deferred to 16-26 (owner D-66) | Digit-only values are skipped by the privacy check. |
| IN9-07 | Deferred to 16-26 | Settle the user list against the WR8-03 independence guard: the reconciler gets its own people match, or a named exception is recorded. |
| IN9-08 | Deferred to 16-19 | The failed-run sentence matches the verb (a failed dry run says to run the dry run again). The new line goes on the rehearsal wording list. |
| IN9-09 | Accepted (owner D-67) | The test-only read-only switch is covered by D-59. |
| IN9-10 | Deferred to 16-19 and 16-26 | Each plan removes review ids and history from comments in its own files. |
| WR8-03 to WR8-06, IN8-01, IN8-02 | Moved from 16-19 to 16-26 (owner D-68) | Same fixes as in the Wave 7 outcomes. |

## Wave 9 review (16-19, 16-20, 16-26)

*Created: 2026-12-16T22:10:00-06:00 · Updated: 2026-12-16T22:10:00-06:00*

**Reviewed:** 2026-12-16
**Depth:** standard, with extra depth on security (target guard, hidden prompt, receipt, reconciler privacy and report path)
**Plans:** 16-19 (target guard, live route, reconcile verb, first-write re-read, receipt create date, harness flake handling), 16-20 (one summary audit entry, `AddCspsAuditTrail`, audit label) and 16-26 (reconciler and report fixes, own people matcher, private folder anchor).
**Files Reviewed:** the 56 non-planning files of `git diff --name-only 0288a552 HEAD`. I read in full: `TargetGuard`, `HiddenPrompt`, `Program`, `MigrationSeams`, `RunGuard`, `RunFingerprints`, `DryRunReceipt`, `ImportCommand`, `RunLog.Targets`, `RunAuditEntry`, `AuditRegistration`, `Reconciler`, `CompanyExpenseRows`, `TextComparison`, `StaffMatching`, `BusinessDates`, `CspsSide`, `LegacySide`, `TargetReadContext`, `RowComparison`, `ReconcileCommand`, `ReportWriteResult`, `LocalFolder`, `CommittedSummary`, `PrivateReport`, and the diffs of `ImportPlan`, `LegacyImportSource`, `RunLog`, `RunProgress`, `RunFiles`, `MigrationHost`, `CatalogViews`, `DependencyInjection`, `AuditActions`, `auditCopy.ts`, `ToolHarness` and `MigrationToolSourceRulesTests`. I also read `OrderImporter`, `NoteLines` and the note mapping in `LegacyImportMapping`, `LegacySourceGuard`, `DiscoveryDbContext`, `AuditTrail`, the test files `FirstWriteGuardTests`, `ReconcilerIndependenceTests`, the names of the tests in `TargetGuardTests` and `RunAuditEntryTests`, and the debug note on the read-only flake. I did not build or run anything, and I did not read `_local/`.
**Findings:** 0 Critical, 5 Warning, 9 Info (wave 9 only). No necessity finding: the guards sit on trust boundaries (a typed connection string, a restore file, a report folder), so the rubric does not apply.

### Summary

**No blocker.** I found no path that prints or logs a connection string, a password or exception text, and no path that lets a run reach a denied database. The deny list is checked before the local or remote rules, for every verb, before any connection opens. The audit entry is counts only and is written only after a real run that saved records. The reconciler uses none of the import's mapping, date, value or people code.

The five warnings are:

1. The WR9-02 wiring in `ImportCommand.WriteAsync` is still missing (confirmed below, with the exact fix).
2. The target guard checks the `Initial Catalog` text but does not refuse `AttachDBFilename` or `Failover Partner`, which its sibling guard refuses.
3. The reconciler's note check lets the person names inside the note lines be anything, so D-65 ("all imported text") is not fully met.
4. The harness retry for the read-only flag still hides an intermittent failure, and the counter resets itself.
5. A failed audit save, or a run cut short after saving records, leaves the audit trail without an entry and the failure message points the operator to a step that will refuse.

**Answers to the focus questions.**

- **Hidden prompt and secrets.** `HiddenPrompt.Read` reads with `intercept: true`, writes only its label (to the error stream) and one line break, ignores control keys and returns null for redirected input. The typed text goes into a `StringBuilder`, then into `TargetResolution.Connection` and the `with` copy of the seams. Both `MigrationSeams` and `TargetResolution` override `ToString` to print only the type name, so the record printer cannot leak. `Program` has two catch blocks, both with no variable, both printing fixed sentences. Every refusal line is a constant of `TargetGuard` or `RunGuard`. The only data the tool prints about the live target is the server and database name (D-21 asks for exactly that). The run log has no providers (`ClearProviders`), so SQL text and exception text cannot reach a console. I found no leak. The one wording gap is that `FailedBeforeWritesMessage` is also shown for a failed reconcile (IN10-07).
- **Encryption rule and typed-back name.** A remote string must have `Encrypt` of Mandatory or Strict. An unset value reads as Mandatory in the pinned driver, `Encrypt=False` and `Optional` are refused, and `TrustServerCertificate=True` prints the warning. The typed name must equal `InitialCatalog` exactly (ordinal, trimmed), and a null, empty or redirected read refuses. It is asked only for a real import on a remote target: `realImport` is `WritesWithoutDryRun && !isDryRun`, and both `dry-run` and `import --dry-run` end in `dryRun: true`, so I found no way to a write without the question. The default of that flag fails open for a new verb (IN10-04).
- **Target guard and the deny list.** `Check` parses first, then tests the deny list on the catalog name (trimmed, case-insensitive, `BetsLLC_` prefix), then applies the local rules (data source equals `LocalDataSource`, name equals `AllowedLocalTarget`, and that allowed name must itself not be denied) or the remote rules. A name that is empty on a local data source is refused, and on a remote one is refused as nameless. `Program` calls `Resolve` before the verb handler and replaces `LocalTargetConnection` with the resolved string, so every handler, including reconcile, uses the resolved target. `--stop-after-orders` with `--live` exits 64 before the prompt. The one way around it that I can name is a string that changes what is reached without changing the checked name: `AttachDBFilename` or `Failover Partner` (WR10-02).
- **WR9-01.** Closed. `APrefixThatMatchesIsNotEnoughWhenTheFileHashDiffersFromTheReceiptHash` sets the committed prefix to the real file hash and the receipt to an unrelated hash, so only the receipt clause can refuse, and it checks `dry-run` and `import`.
- **WR9-02.** Only half done (WR10-01). The guard now re-hashes the backup, re-reads the restore counts and read-only flag and the target identity on both calls, which is real work. It does not recompute the plan hash or the staff fingerprint, because `ImportCommand.WriteAsync` still calls the two-argument overload. That call cannot fail on those two values, and no test fails if the call is deleted.
- **Audit entry.** `RunAuditEntry.Detail` is a fixed template of `started=` and eight counts, at most about 170 characters against the 400 limit. It has no target type, id, name or amount. It is written once, by `RecordRunAsync`, only when `!run.DryRun` and `Orders + CompanyExpenses > 0`, on the two success paths (finished, and stopped early). A dry run, a refused run, a run that saved nothing and a run that stopped on an error write none. `AddCspsAuditTrail` registers the same scoped `AuditTrail` as the line it replaced in `AddInfrastructure`, so the Server's container is unchanged. The Server integration tests were not run by 16-20, but I read nothing that can differ. The gap is the failed and cut-short cases (WR10-05).
- **Reconciler checks.** D-65 (changed text): customer name, order notes, item, discount and order expense text (as a multiset per order) and company expense text are compared, and only trimmed edge spaces and the approved note lines are explained, with the exception that the names in the note lines are not checked (WR10-03). D-57: company expenses are compared row by row on amount, date and category, joined by legacy id, with a missing row and a row with no legacy twin reported. Removed payments are compared as note lines by Manila date and amount, and a missing, extra or altered line is unexplained. D-69: `Reconciler.UsedOrderType` and `ImportPlan.UsedOrderType` are two separate copies of the same rule (most carried listed type, lowest id on a tie), and `ReconcileAgreementTests` pins them on the fake restore. D-70: the digit-only skip is in `CommittedSummary.Save` only, before `PrivacySelfCheck.Examine`. The shared check is untouched.
- **Independence (D-14).** `Reconciliation/` names no import, mapping, people, date or value type (the scan covers comments and the member signatures by reflection), has its own `UserMatcher` and `BusinessDates`, and rebuilds the expected note text from the raw rows. It does share two small facts with the import by design: the `Csps.Domain` constants (`ExpenseCategory.OthersId`, `LegacyHolder.Id`, `TimeZoneResolver`) and the raw row types.
- **Private report path.** `LocalFolder.IsInside` resolves each existing segment through links (up to 32 deep), keeps missing trailing segments as written, and requires the result to equal or lie under the resolved `<root>/_local` and to hold a `_local` segment. A `..` segment, a sibling such as `_locals`, an ancestor named `_local` outside the root and a link pointing outside all fail. It fails closed when no root is found. The one over-strict case is a `_local` that is itself a link to another drive (IN10-08).
- **Exit order.** `Finish` gives 2 when the result did not pass, else 1 when a report was refused, else 0. `ReportsRefused` is a computed property, so the verb still prints the refusal beside exit 2. Correct.
- **Harness flake handling.** The master query and the restore's own read are both required before a run, which is a real improvement. The retry counter does not do what its note says (WR10-04).
- **Owner rules.** I found no SQL text in `tools/` or `src/`: the only raw SQL is `ExecuteTestSqlAsync` and `ALTER DATABASE` in the test kit (D-59, D-67). No em or en dash in any changed file (I searched the bytes), including `web/src`. No real name, host, id or secret: the tests use `example.invalid`, `made_up_user` and `not-a-real-password`. Two comments still carry review ids (IN10-01), and the known `ImportPlanTests.cs:310` is now at line 363.

### Warnings

#### WR10-01: The second "before the first write" check still passes the same hashes, so it cannot see a changed plan or a swapped staff account (WR9-02 carried)

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:123`, `:100`; `tools/Csps.LegacyMigration/Guards/RunGuard.cs:93-94`, `:120`
**Issue:** I confirm the known gap. `WriteAsync` calls `run.Guard.BeforeFirstWriteAsync(prepared.Facts, cancellationToken)`. That is the two-argument overload, which passes `recompute: null`, so line 120 of `RunGuard` sets `current = facts`. `prepared.Facts` is the very object `PrepareAsync` built at line 99 and already compared at line 100. So at line 123 the plan hash and staff fingerprint comparisons are always true, and only the clock, the backup hash, the restore counts and flag and the target identity can fail. Deleting the call at line 123 would leave every test green: `FirstWriteGuardTests` tests `RunGuard` directly, and no test drives `ImportCommand` through a change between the two calls. The plan that is written is also built at line 131 from `run.Set`, which was read at line 58, before both checks. So the rows that are saved are not the rows that were last verified.
**Failure scenario:** Between the read of the restore (line 58) and the first write, someone edits the legacy restore while keeping the table counts (delete one order and add another, or the restore is switched writable and read-only again), or a staff account is swapped. The guard passes, the tool writes from the earlier read, and the dry-run receipt that was meant to bind exactly these rows does not.
**Fix:** Make the check read again, build the written plan from that same read, and make stale facts impossible to pass. In `ImportCommand.cs`:

```csharp
// WriteAsync, replacing the block at lines 121-132
if (!run.DryRun)
{
    var fresh = await ReadFreshAsync(run, cancellationToken).ConfigureAwait(false);
    if (run.Seams.ConfirmedPeople.Differences(fresh.People).Count > 0)
    {
        await run.Log.PeopleChangedAsync(run.Seams.ConfirmedPeople.Differences(fresh.People)).ConfigureAwait(false);
        return Program.Refused;
    }

    if (await run.Guard.BeforeFirstWriteAsync(fresh.Facts, cancellationToken).ConfigureAwait(false) is { } notReady)
    {
        await run.Log.RefusedAsync(notReady).ConfigureAwait(false);
        return Program.Refused;
    }

    run.Progress.Enter(RunStep.PreparingGarments);
    var garments = await GarmentsProductType.EnsureAsync(run.Provider, run.Seams.Time, cancellationToken).ConfigureAwait(false);
    plan = ImportPlan.Build(fresh.Set, fresh.People, fresh.StaffNames, garments, run.Clock.UtcNow, run.Clock.Today);
}

// A new read of the source and the target, with the two hashes worked out the way PrepareAsync does.
private static async Task<Fresh> ReadFreshAsync(RunContext run, CancellationToken cancellationToken)
{
    var set = await ReadSourceAsync(run.Seams.SourceConnection, cancellationToken).ConfigureAwait(false);
    var (people, staff) = await ReadPeopleAsync(run.Provider, set, cancellationToken).ConfigureAwait(false);
    var names = StaffDisplayNames.Build(staff);
    var garments = await GarmentsProductType.FindAsync(run.Provider, cancellationToken).ConfigureAwait(false) ?? GarmentsProductType.PendingId;
    var plan = ImportPlan.Build(set, people, names, garments, run.Clock.UtcNow, run.Clock.Today);
    var facts = await ReadFactsAsync(run.Provider, cancellationToken).ConfigureAwait(false);
    return new Fresh(set, people, names, new RunFacts(RunFingerprints.PlanHash(plan, facts), RunFingerprints.StaffFingerprint(people)));
}

private sealed record Fresh(LegacyImportSet Set, LegacyPeople People, IReadOnlyDictionary<Guid, string> StaffNames, RunFacts Facts);
```

In `RunGuard.cs`, delete the two-argument overload at lines 89-94 and have the call at line 100 say `BeforeFirstWriteAsync(runFacts, null, cancellationToken)`, so the one caller that may pass facts it already holds says so and the write-side caller cannot do it by habit. Add two facts at the `Program.RunAsync` level that change the restore between the dry run and the import in a way that keeps the table counts, so `RestoreDiffers` cannot be the reason: one that deletes an order and inserts another (expect exit 2 with `RunGuard.NoFreshDryRun` and zero orders saved), and one that swaps the matched staff account (expect `StaffChanged`). They need a test-only seam such as `MigrationSeams.AfterPrepare` (a `Func<Task>`), which only the harness sets, called between `PrepareAsync` and the check. Mutation-check by reverting line 123.

#### WR10-02: The target guard checks only the `Initial Catalog` text; `AttachDBFilename` and `Failover Partner` are not refused

**File:** `tools/Csps.LegacyMigration/Guards/TargetGuard.cs:176-219` (`Check`), `:226-240` (`Parse`); compare `tools/Csps.Legacy.Shared/Guards/LegacySourceGuard.cs:43-51`
**Issue:** The deny list and the allow-list test the catalog name the string carries. A string can also carry `AttachDBFilename=<path>` or `Failover Partner=<server>`. The sibling guard that protects the legacy restore (`LegacySourceGuard`) refuses both for exactly this reason: the name that was checked is then not the only thing that decides where the connection lands. `TargetGuard` refuses neither, and no test in `TargetGuardTests` or `ProgramTests` mentions either key. With `AttachDBFilename` the driver attaches a file under the catalog name, and with `Failover Partner` it can connect to a second server that the guard never displays or compares. I did not prove what SQL Server does if the file is already attached under another name (for example the file of `CSPS_Dev` given as the file for `CSPS_Rehearsal`), so I cannot show a denied database being reached. But the property "the deny list wins over every seam" depends on the guard owning the full target description, and it does not. `Parse` also catches fewer exception types than the sibling (`ArgumentException`, `FormatException`, and not `KeyNotFoundException` or `InvalidOperationException`), so an odd string ends as exit 1 with the generic failure sentence instead of the exit 2 refusal. Nothing leaks either way.
**Failure scenario:** The owner pastes a string copied from an old note that carries `AttachDBFilename=...` for a local file. The guard sees `Initial Catalog=CSPS_Rehearsal`, allows it, and the real import is pointed at a file the guard never named. Or a host's string carries a `Failover Partner` and a failover sends the write to a server that was never shown or typed back.
**Fix:** Copy the two checks from `LegacySourceGuard` into `Check`, right after `Parse` and before the deny list, as new constants (`Refusing: AttachDBFilename is not allowed.` and `Refusing: Failover Partner is not allowed.`), and widen `Parse` to catch the same four exception types. Add facts on the local route and the live route, and put both sentences on the 16-22 wording list. Do it before the first live dry run.

#### WR10-03: The reconciler does not compare the person names inside the removed-payment and discount note lines

**File:** `tools/Csps.LegacyMigration/Reconciliation/TextComparison.cs:20`, `:115-116`, `:241`
**Issue:** D-65 says all imported text is compared and only the approved clean-ups are explained. The expected note is built from the raw rows, but the two name parts of each line are the wildcard `[^\r\n]+` (`NamePattern`): "received by {name}, removed by {name}" for a removed payment and "given by {name}" for a discount. `StoredKey` and `RemovedLine` also accept any names and compare only the date and amount. D-57 asks only for date and amount for the removed-payment lines, so that part is within the ruling. But the names are imported, customer-facing text, and they come straight from the people matching (the matched staff name, or "Legacy import"). The reconciler has its own matcher (`UserMatcher`) and the raw `PaidTo`, `DeletedBy` and `DiscountedBy` ids, so it can compute the expected name and does not.
**Failure scenario:** A people-matching bug, or a swapped staff account that slipped past the pinned pairs, writes the wrong person into 3 removed-payment lines and a few discount lines. Every line has the right date, amount and reason, so the reconcile passes. The shop's staff then read "removed by" the wrong person on the order notes.
**Fix:** Build the expected name from the raw row and the reconciler's own matcher: the display name of the matched staff account (`FirstName LastName`, trimmed, as `ReadUserNamesAsync` builds it) for a matched user, and the fixed text "Legacy import" for an unmatched user, the Legacy holder or a missing id. Put those names into the pattern with `Regex.Escape` in place of `NamePattern`, and carry the names in `PaymentKey`. Add facts for a wrong receiver, a wrong remover and a wrong discount giver (each unexplained). If the owner decides that names in note lines are out of scope for D-65, record that as a ruling and list it under the stated limits of the report.

#### WR10-04: The harness retry for the read-only flag still hides an intermittent failure, and its counter resets itself

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:22-42`, `:176-206`, `:213-226`; `tests/Csps.LegacyMigration.Tests/FirstWriteGuardTests.cs:158-184`
**Issue:** The fix for WR9-03 was to make every retry visible. It is not yet.
1. `RetryCounter.StartRun()` is called by `OnReadOnlyRestoreAsync` (line 179) and again by `RunOnReadOnlyRestoreAsync` (line 197) inside it. The second call sets the count back to zero, so a retry made while setting the flag and a retry made by the run are never added up. `ImportAsync` runs two commands (the dry run and the import), each of which starts a new count.
2. The failure threshold is therefore "more than one retry in one command", and it can only throw inside `MakeRestoreReadOnlyAsync` (third attempt). One retry per command passes silently, and the second result replaces the first.
3. `Total` is read in one place, `TheReadOnlyFlagIsConfirmedThroughASeparateMasterQuery`, on that test's own harness, which has no reason to retry. No suite-level check, no log line and no test warning shows when any other test retried. The debug note says the harness "now makes any occurrence visible", and nothing does.
4. The master query uses the same `CatalogDatabaseRow` mapping as `RestoreFacts`, so it is a second query but not independent code.
**Failure scenario:** The flake rate climbs from 2 in 473 to 40 in 473, or `RestoreFacts` gains a read that really returns the wrong flag now and then. Every affected test retries once, passes, and nothing says so. The same refusal reaches the owner at the 16-22 rehearsal. This is the original WR9-03 scenario.
**Fix:** Count in one static (`Interlocked`) instead of per harness, never reset it inside a run, and make it visible: either let the first retry fail the test and record the flake, as the owner's rule says ("re-run it alone, record the flake, do not hide it"), or at least write a line through `TestContext.Current.SendDiagnosticMessage` and add an assembly-level check (a fixture that fails the run when the total is above a small number). Drop the second `StartRun()`. Name the cause in the failure text (the `state_desc` and `is_read_only` of both views). Keep the master query, and compare it with `sys.databases` read through a plain `SqlConnection` helper in the test kit so it shares no mapping with the tool.

#### WR10-05: An audit save that fails, or a run cut short after saving records, leaves no entry, and the failure message sends the operator to a step that refuses

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:137-141`, `:153-157`, `:165-186`; `tools/Csps.LegacyMigration/Program.cs:183`
**Issue:** D-29 says one summary entry per real run. The code writes it only after a clean finish or a clean stop. Two cases leave records in the target and no entry:
1. The audit save itself fails after every record is saved (for example a lock timeout, or the holder row missing). `progress.Step` is `WritingAuditEntry`, which is after `SavingOrders`, so `Program` prints `FailedMessage`: "Run the import again to finish: what is already saved is skipped." The next real run finds the target holding every legacy order and company expense and refuses with the D-34 "already full" line before it gets near the audit write (`PrepareAsync` line 93). The entry can never be written, and the sentence told the operator to do the one thing that cannot work.
2. An order or expense error after some records were saved returns `Program.Failed` at lines 140 and 156 with no entry. The resumed run writes an entry with only its own counts (`RunCounts.Of` counts what this run saved), so the audit log never states how many records the import wrote in total.

16-20 raised both as owner question Q2 and recommends leaving them. I agree that case 2 is a ruling. Case 1 is a wrong message and a dead end that needs no ruling. No test covers either case: `RunAuditEntryTests` has no test for a failure after the save of the records.
**Failure scenario:** On the live run the audit insert fails once. All 91 orders are saved, the operator is told to run the import again, the run is refused as "already full", the operator tries the dry run, and the entry that D-29 promises (and that the admin screen would show as "Legacy data imported") never appears.
**Fix:** For `RunStep.WritingAuditEntry`, print a fixed sentence of its own, for example "The records are saved, but the summary audit entry was not. Do not run the import again. Ask for help.", and add a fact that forces the save to fail (a seam on `RunAuditEntry` or a throwing `IAuditTrail`) and checks the sentence and exit 1. Better: let a real run that finds the target already full write a missing `legacy.import-completed` entry (check by action code and the legacy marker) before it refuses. Ask the owner about case 2 and record the answer as a D-number.

### Info

#### IN10-01: Two comments still carry review ids

**File:** `tests/Csps.LegacyMigration.Tests/ImportPlanTests.cs:363`, `tools/Csps.LegacyMigration/RunProgress.cs:38`
**Issue:** `ImportPlanTests.cs:363` says "IN8-07: the map no longer re-checks ..." (the known item; it is at line 363, not 310, so the 16-19 and 16-26 notes point at the wrong line). `RunProgress.cs:38` says "(WR6-05)". Both break the rule of no review ids and no history wording. `RunProgress.cs` was edited by 16-20, which added a step beside it.
**Fix:** Say what the code does now and drop the id: "The map does not re-check that a part belongs to its order, because the one caller groups each part by its order id." and "Where a run is, so a failed or cancelled run can say so."

#### IN10-02: Two doc comments are wrong after this wave

**File:** `tools/Csps.LegacyMigration/Guards/DryRunReceipt.cs:13` (not in the diff), `src/Csps.Infrastructure/Auditing/AuditRegistration.cs:9-11`
**Issue:** The `Target` parameter of `DryRunReceipt` still says "The target as `server|database`", but 16-19 changed the value to `server|database|create date`. The `AddCspsAuditTrail` summary says the host registers the request context, persistence services and the clock "first". Registration order does not matter in the container, so the sentence suggests a rule that does not exist.
**Fix:** Change the first to "`server|database|create date`" and the second to "Needs `IRequestContext`, the persistence services and a `TimeProvider` to be registered by the host."

#### IN10-03: A receipt that cannot be deleted is left in place, so a failed dry run can leave an earlier receipt valid

**File:** `tools/Csps.LegacyMigration/Guards/RunGuard.cs:165-177`
**Issue:** `RemoveEarlierReceipt` swallows `IOException` and `UnauthorizedAccessException` and goes on. On Windows a file held open by an indexer or a virus scanner gives exactly those. The comment says the save after a passing dry run replaces the file, but a dry run that then fails leaves the old receipt, which is the IN9-02 case. It is harmless today because the real run repeats every check, and the receipt is bound to the same backup, target, plan and people.
**Fix:** Fail closed: if the file exists and cannot be deleted, return a refusal for the dry run (a new fixed sentence), or overwrite it with an empty file that `TryParse` rejects. Add a fact with a locked receipt file.

#### IN10-04: The verb table fails open for a new verb

**File:** `tools/Csps.LegacyMigration/Program.cs:46`, `:64`
**Issue:** `WritesWithoutDryRun` defaults to `false`, so a verb added later that writes to the target gets no typed-back name on a live target unless its author remembers the flag. The comment on the table says later plans add verbs there.
**Fix:** Make the flag a required parameter (no default), or invert it to `ReadOnly: true` that each read-only verb must set. A table-driven fact over `Verbs` that lists the three verbs and their flags is enough to make a new one show up in review.

#### IN10-05: Ctrl+C at the hidden prompt is swallowed once

**File:** `tools/Csps.LegacyMigration/Guards/HiddenPrompt.cs:43-62`, `tools/Csps.LegacyMigration/Program.cs:69`, `:87-94`
**Issue:** The first Ctrl+C sets `eventArgs.Cancel = true` (`KeepRunning`) and cancels the token. The prompt loop never looks at the token, so it keeps waiting for keys, and nothing says that the key was seen. The typed-back read is the same. The run then goes on with a cancelled token, which ends as "The run was cancelled" after Enter.
**Fix:** Let `Read` take the token and stop with null when it is cancelled, and print a short fixed line ("Cancelled.") so the owner can see the key worked. Add a fact with a fake key reader that cancels.

#### IN10-06: The schema check is one-directional and its connection has no read-only guard

**File:** `tools/Csps.LegacyMigration/Guards/TargetGuard.cs:157-173`
**Issue:** `PendingMigrationsAsync` counts migrations the tool knows and the target has not applied. A live database with extra migrations the tool does not know (it was moved to a newer build) passes, and the tool then writes through an older model. D-22 says the look-only dry run proves "the live schema matches". Also `PendingMigrationsAsync` and `IdentityAsync` open the live target without `ReadOnlyCommandGuard`, so the one claim "the dry run writes nothing" rests on the EF calls being read-only. I believe they are (`GetPendingMigrationsAsync` and `CanConnectAsync` do not create anything).
**Fix:** Also compare `GetAppliedMigrationsAsync` with `Database.GetMigrations()` and refuse a target that has migrations the tool does not carry. Open both contexts with `ReadOnlyCommandGuard` for a dry run.

#### IN10-07: A failed reconcile prints the dry-run advice and the step "starting"

**File:** `tools/Csps.LegacyMigration/Program.cs:181-185`, `tools/Csps.LegacyMigration/RunProgress.cs`
**Issue:** `reconcile` never sets a step, so a read failure prints `FailedBeforeWritesMessage` ("... run the dry run again") and "The run was in the step 'starting'". The advice does not fit a reconcile, and exit 1 also means a refused report, so a script cannot tell the two apart (the refused report is listed on the error stream, the failure is not).
**Fix:** Give the verb its own step (`RunStep.Reconciling`, "reconciling the two databases") and a sentence: "The reconcile failed with an unexpected error. No details are printed. Check that both databases can be reached and run it again." Add the line to the 16-22 wording list.

#### IN10-08: A `_local` folder that is itself a link is refused

**File:** `tools/Csps.LegacyMigration/Reports/LocalFolder.cs:33`
**Issue:** After resolving, the folder must lie under the resolved `<root>/_local` and still hold a segment named `_local`. If the owner points `_local` (a large backup folder) at another drive with a junction, the resolved path has no `_local` segment, so the private report is always refused and the reconcile always exits 1 beside the report. Fail-closed, so not a security problem. The `StartsWith` test already proves the folder is under the real `_local`.
**Fix:** Drop the segment test, or apply it to the unresolved path. Add a fact with `_local` as a link to a second folder.

#### IN10-09: A test starts `cmd.exe` with no time limit and with inherited input

**File:** `tests/Csps.LegacyMigration.Tests/ReportFolderTests.cs:113-121`
**Issue:** The junction helper starts `cmd.exe /c mklink /J` with `UseShellExecute = false` and no redirects, then calls `WaitForExit()` with no limit. `mklink` does not read input, but the owner's rule after the ten-hour hang is to forbid anything that can wait on stdin and to leave no shell behind.
**Fix:** Set `RedirectStandardInput = true` and close it at once, redirect and drain the output, and call `WaitForExit(10_000)`, killing the process on a timeout and failing the fact.

---

_Wave 9 reviewed: 2026-12-16T22:10:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard (extra depth on security)_

## Wave 9 outcomes (orchestrator, 2026-12-16)

| Finding | Outcome |
|---|---|
| WR10-01 | Deferred to 16-27: wire the plan and staff hash recompute into `ImportCommand` from one fresh read, delete the two-argument overload, and add the two count-preserving tests (D-71). |
| WR10-02 | Deferred to 16-27: `TargetGuard` refuses `AttachDBFilename` and `Failover Partner` and catches the same parse errors as `LegacySourceGuard` (D-71). |
| WR10-03 | Deferred to 16-27: compare the names in note lines (D-77). |
| WR10-04 | Deferred to 16-27: stop the retry count resetting, make any retry visible, and assert it on a harness that does retry (D-71). |
| WR10-05 | Deferred to 16-27: save the audit entry together with the last batch (D-72). |
| IN10-01 | Deferred to 16-27: remove the review ids at `ImportPlanTests.cs:363` and `RunProgress.cs:38`. |
| IN10-02 | Deferred to 16-27: fix the stale doc comments. |
| IN10-03 | Deferred to 16-27: report a failure to delete the earlier receipt instead of swallowing it. |
| IN10-04 | Deferred to 16-27: make the `WritesWithoutDryRun` flag fail closed for a new verb. |
| IN10-05 | Deferred to 16-27: Ctrl+C at the hidden prompt cancels on the first press. |
| IN10-06 | Deferred to 16-27: check pending migrations in both directions, under the read-only guard. |
| IN10-07 | Deferred to 16-27: a failed reconcile gives reconcile advice, not dry-run advice. |
| IN10-08 | Deferred to 16-27: keep refusing a `_local` that is a link (fail closed), with a clear message and a test. |
| IN10-09 | Deferred to 16-27: give the junction test a time limit and no inherited input. |

Owner rulings from this review: D-71 to D-78. Note: the 16-19 executor merged the phase branch into its own agent branch to build against the final 16-26 contract. No conflicts and nothing pushed; kept.

## Wave 10 review (16-27)

*Created: 2026-12-17T04:30:50-06:00 · Updated: 2026-12-17T04:30:50-06:00*

**Reviewed:** 2026-12-17
**Depth:** standard, with extra depth on security and transactions (audit entry, unit of work nesting, first-write re-read, target guard, prompts, harness retries)
**Plans:** 16-27 (the Wave 9 review fixes: D-71, D-72, D-74, D-77, D-79 to D-82).
**Files Reviewed:** the 37 non-planning files of `git diff --name-only 9769159f HEAD`. I read in full: `RunAuditEntry`, `ImportCommand`, `OrderImporter`, `CompanyExpenseImporter`, `RunGuard`, `TargetGuard`, `MigrationHistory`, `HiddenPrompt`, `Program`, `NoteNames`, `TextComparison`, `ToolHarness`, `FreshReadTests`, `UnitOfWorkRegistration`, and the diffs of `MigrationHost`, `MigrationSeams`, `RunProgress`, `RunLog.Targets`, `LocalFolder`, `PrivateReport`, `ReportWriteResult`, `DryRunReceipt`, `AuditRegistration`, `DependencyInjection`, `Csps.Infrastructure.csproj`, `InfrastructureInternalsTests`, `MigrationToolSourceRulesTests`, `ProgramTests`, `ReportFolderTests` and the new facts of `RunAuditEntryTests`, `FirstWriteGuardTests`, `ImporterTests`, `ReconcileStaffMatchTests`. I also read `CspsUnitOfWork`, `ImportOrderHandler`, `ImportCompanyExpensesHandler`, `AuditTrail`, `TargetFacts`, `LegacySourceGuard`, `ReadOnlyCommandGuard`, `FakeLegacyRestore`, `CspsDatabase.DisposeAsync`, `NoteLines`, the people resolver, plus the plan, the summary, D-65 and D-71 to D-82 and the flake note. I did not build or run anything, and I did not read `_local/`.
**Findings:** 0 Critical, 3 Warning, 5 Info (wave 10 only). No necessity finding: the guards sit on trust boundaries (a typed connection string, a restore, a report folder, an audit trail), so the rubric does not apply.

### Summary

**No blocker.** I found no path that prints or logs a connection string, a password, exception text, a name, an amount or a hash. The audit entry is now atomic with the last unit and the tool holds no Infrastructure grant. The three warnings are: the fresh read happens before the guard's own slow checks and its "recompute" is a pass-through (a real time-of-check gap); the fail-closed net that backs the audit entry has no test and gives advice that cannot work; and the harness retry fix (WR10-04) is only partly done.

**Each Wave 9 item, closed or not.**

| Item | Verdict |
|---|---|
| WR10-01 | Closed in substance (plan and staff hash from one fresh read, the plan written is that read, two-argument overload gone, three facts, mutation checks). One weakness: WR11-01. |
| WR10-02 | Closed. No remaining keyword gap that I can name (see below). |
| WR10-03 | Closed. Whole-note exact compare, own matcher, cross-check against the shared people code. |
| WR10-04 | **Only partly done.** Counter, limit and armed facts are in. Three gaps: direct `Program.RunAsync` paths still have no cover, the lines are visible only on opt-in, and the limit trips innocent tests. WR11-03, IN11-02, IN11-03. |
| WR10-05 | Closed for the real cases (atomic with the last unit, nothing kept on failure, the finishing run writes its own). The fail-closed net behind it is untested and its advice is wrong. WR11-02. |
| IN10-01 | Closed inside the tool and its tests (grep finds 0). Other test files outside the plan's search still carry ids: IN11-05. |
| IN10-02 | Closed for `AuditRegistration` and `DryRunReceipt`. The new `UnitOfWorkRegistration` summary repeats the same ordering claim: IN11-01. |
| IN10-03 | Closed. The fact is Windows-only and skipped elsewhere, as planned. |
| IN10-04 | Closed. The flag is required and a table fact lists the three verbs. |
| IN10-05 | Closed (first Ctrl+C, both prompts, existing sentence per D-82). |
| IN10-06 | Closed (both directions, under the read-only guard, a missing history table means none applied). |
| IN10-07 | Closed. |
| IN10-08 | Closed. |
| IN10-09 | Closed. |

**D-72 and D-79, the audit entry.**

- **Atomic with the last batch: yes.** `SaveWithEntryAsync` opens the one top-level `InTransactionAsync` on the scoped unit of work. The handler's own `InTransactionAsync` then sees `CurrentTransaction`, so it runs in a savepoint (`CspsUnitOfWork.cs:66-68`, `80-105`) and never commits. The audit entry is added through the `IAuditTrail` of the same scope (same `CspsDbContext`) and saved before the outer commit. Handler failures that come back as a `Result` are turned into `RefusedUnitException`, so the outer transaction is disposed without a commit (rollback). Handler exceptions, the test seam, the audit save and a cancel all propagate out of the outer lambda and roll back the same way. A deadlock victim inside the savepoint comes back as `Busy`, which the order importer retries once with a new scope. The `BeforeAuditSave` seam throws before the entry is added, which is equivalent to a failed audit save because `CspsUnitOfWork.SaveChangesAsync` clears the tracker on any failure.
- **Tracker cleanup when it fails:** each attempt has its own scope (`AttemptAsync`, `WriteAsync` in the expense importer), so a failed unit leaves no tracked rows for the next one.
- **Exactly once, and never for a dry run, a refused run or a run that saved nothing:** `ClosingEntry.For` gives null for a dry run (`closing` is null in `WriteAsync`) and when no order or expense is left. A refused unit never reaches `RecordAsync`. A run that fails partway never reaches its closing unit, so it writes none. Nothing in the code can write a second entry in one run: only one unit matches `ClosesOrder` or `ClosesBatch`, and `Recorded` is not checked before a retry, but a retry only follows a refusal that rolled the first attempt back.
- **What the operator sees:** a failed audit save is exit 1 with the existing failed-run sentence, the step name `saving orders` or `saving company expenses` and the last record reached. That advice is now right: the last unit was rolled back, so the rerun (after a new dry run) finishes it.
- **Resume (D-62):** the run that finishes writes its own entry with only its own counts (orders 0, the expenses of the finished batch), by design (D-72). The records saved by a run that failed partway have no entry at all. This is the owner's ruling, not a defect.
- **The one hole** is the fail-closed throw in `EnsureEntryWasSaved`: WR11-02.

**D-74.** `AddCspsUnitOfWork` registers `AddScoped<IUnitOfWork, CspsUnitOfWork>()`, which is the line it replaced, at the same place in `AddInfrastructure` (after `AddCspsAuditTrail` and the audit reader). The lifetime, the service type and the implementation are the same, so the Server's container does not change. The host calls the same step. The csproj diff removes only the tool's grant and its comment, the three other grants stay, and the architecture fact lists the three left. The new fact checks the lifetime and that the implementation is not public. The tool names no Infrastructure internal type (the scanner rule now flags `CspsUnitOfWork` too). `Csps.LegacyFitCheck` still registers the type by hand through its own grant, as the plan wanted.

**WR10-01, the fresh read.** The plan that is written is the plan of the fresh read: `ReadAllAsync` runs again over a new `ReadSourceAsync`, `RefuseAsync` checks people, rejected rows and a full target, the guard compares the fresh hashes with the receipt, and `ImportPlan.Build(fresh.Set, ...)` with the real Garments id is what `OrderImporter` gets. The closing entry also takes its facts from the fresh read. There is still a window between the read and the first write, and it is longer than it looks: WR11-01.

**WR10-02, the target guard.** Attach file and failover partner are refused before the deny list on both routes, and `Parse` catches the same four types as the source guard. I looked for other keywords that can change where a connection lands: the synonyms of `AttachDBFilename`, `Failover Partner` and `Initial Catalog` are normalised by `SqlConnectionStringBuilder` (the same parser the driver uses), a duplicate key gives the last value in both, and `Failover Partner SPN`, `User Instance`, `Application Intent`, `MultiSubnetFailover` and the retry keys do not redirect. I found none. Not tested and not filed: whether SQL Server treats a full-width spelling of a denied name as the same database under the default collation (width-insensitive). The local route is not affected (it needs an exact allowed name); only a `--live` string could try it.

**Hidden prompt and typed-back name.** The hidden read never echoes (`intercept: true`, `echo: null`), writes only its label to the error stream plus one line break, and returns null for redirected input. The typed-back name is echoed by the tool itself, as `Console.ReadLine` did with the terminal echo: the exposure is the same as before and it is the database name the owner is asked to type. Nothing is logged or written. Ctrl+C: the first press sets `Cancel` and cancels the token, the loop waits on the token's wait handle and returns null, `Program` throws the cancellation after `Resolve` on the live route and after the typed read, and the existing cancelled sentence prints. A second press ends the process, which rolls back any open transaction on the server. One thing worth knowing: `ForOwnerPc()` readers use `CancellationToken.None`, and only `Main` swaps in the real token (`WithPromptsStoppedBy`); a future caller that forgets it gets the old no-cancel behavior.

**Harness retry handling.**

- **Still hiding real failures?** Little. A tool that wrongly says "not read-only" once per command is retried and passes, which is the cost D-80 accepted. The new masking risk is `DisposeAsync` throwing the limit failure: inside `await using`, it replaces the exception of a test that already failed (IN11-03).
- **Is 25 reasonable?** It is a number picked from the first full run (17 seen), not a principled one. Full runs saw 10 to 18, so it has about 40 percent headroom, and the rate rose with the number of database tests. When it is crossed, the failing test is whichever one retries next, and the two armed facts fail every time after that (IN11-03).
- **Direct `Program.RunAsync` paths with no retry cover** (they call the tool on a restore left read-only by `PrepareRealRunAsync`): `EndToEndTests.cs:361` (10 cases of `ACancelledRunLeavesNoPartialOrder...`), `EndToEndTests.cs:390` (`AFullRunReadsTheClockAtLeastAsOftenAsTheCancelCasesAssume`) and `ProgramTests.cs:147` (`ARunThatCannotReachItsDatabasesFailsWithoutNamingThem`, which expects exit 1 and gets 2 when the flag is lost). The other direct calls use dummy seams, a pre-cancelled token or a writable restore on purpose.
- **Root-cause hypothesis for the read-only flake.** The tool's read is not the faulty part: the harness reads both views right after the switch (`MakeRestoreReadOnlyAsync`, both must say read-only) and the tool, milliseconds later, reads writable, so the flag is really lost or the catalog view really lags. The only code in the repo that sets READ_WRITE is `FakeLegacyRestore.MakeWritableAsync`, called one command at a time by each harness on its own `CSPS_Test_<guid>` database, so the harness itself is not the likely actor. The 16-19 probe saw both views go writable with no call from the run, only while a sibling run shared the instance, and never when alone. Every `CspsDatabase.DisposeAsync` runs `SqlConnection.ClearAllPools()` (process wide) and `SINGLE_USER` plus `DROP` on the shared instance, and about 700 tests each create two databases, so the instance is under constant DDL. My pick: `ALTER DATABASE ... SET READ_ONLY WITH ROLLBACK IMMEDIATE` reopens the database, and under that DDL load the option is lost or reported late, or something else on the shared instance (a sibling session, or an instance restart) resets it. The two views disagreeing in two thirds of the retries fits a flag that flips back between two reads. **The decisive probe needs no raw SQL read (so D-80 holds):** read the LocalDB error log file for the lines "Setting database option READ_WRITE to ON for database" and "READ_ONLY" naming the test database of a retry, with their times and the session id. A READ_WRITE line the harness did not issue means an outside actor. No such line means no flip happened and the catalog view lags, and then the harness should poll until both views agree for a short settle time. To make that comparison possible, each retry line needs a time and the test name (IN11-02).

**Owner rules.** No SQL text in `tools/` or `src/` (`MigrationHistory` uses a keyless entity and EF's `DefaultTableName`). No trigger, schema change, migration or package. The only raw SQL is test-only: the test kit's `ExecuteTestSqlAsync` calls in `FreshReadTests` and `RunAuditEntryTests` stay within D-59 and D-67 (edits and the read-only switch on the fake restore), and no extra raw read was added (D-80 kept). No em or en dash in any changed file (I searched the bytes). No real name, id, server, path or secret: the new facts use `example.invalid` and made-up values. The wording table matches the plan exactly and no existing line changed (the old "outside" reason text is kept for the old kind). Comments carry no review id inside the tool or its tests; see IN11-05 for the rest.

### Warnings

#### WR11-01: The fresh read is made before the guard's slow checks, and its "recompute" is a pass-through, so the check-to-write window includes hashing the whole backup (WR10-01 carried)

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:105-122`; `tools/Csps.LegacyMigration/Guards/RunGuard.cs:110-138`, `:211`
**Issue:** `WriteAsync` reads fresh (line 106) and only then calls `BeforeFirstWriteAsync(reading.Hashes, _ => Task.FromResult(fresh.Hashes), ...)` (line 112). Inside the guard, `CheckSourceAsync` hashes the whole backup file again (`HashFileAsync`, line 211), re-reads the restore counts and the read-only flag, and only then calls `recompute` (line 125), which here returns hashes computed before all of that. The `facts` argument is never used on this call, and the `recompute` delegate does no recomputing. Three consequences: (1) the window between the read and the first write now includes a full pass over the backup (the .bak is hashed three times in a real run: `BeforeImportAsync`, the first check in `PrepareAsync`, and this one), so staff or the target can change during it unseen; (2) the read-only flag is confirmed after the rows were read, not before, so a restore that was writable during the read and read-only again at the check passes; (3) the delegate name and the `<param>` text promise a second read from the source and target that does not happen there. The three facts pass because they change the restore before the read, which is the narrow case the fix was written for.
**Failure scenario:** A real run on the live-sized backup spends a minute or more hashing between the fresh read and the Garments write. A staff account is renamed or swapped in that time (or the restore flag was lifted and restored by hand). The run compares the old fresh read with the receipt, passes, and writes with a staff list that is already out of date.
**Fix:** Do the read inside the guard, after its source checks, and keep the result for the write. In `WriteAsync`:

```csharp
Reading? fresh = null;
var notReady = await run.Guard.BeforeFirstWriteAsync(
    reading.Hashes,
    async token =>
    {
        fresh = await ReadAllAsync(run, await ReadSourceAsync(run.Seams.SourceConnection, token).ConfigureAwait(false), token).ConfigureAwait(false);
        return fresh.Hashes ?? reading.Hashes with { StaffFingerprint = string.Empty };
    },
    cancellationToken).ConfigureAwait(false);
```

Then run `RefuseAsync(run, fresh)` first (people changed, rejected row, full target) and only then print `notReady`. Give `Reading.PeopleChanged` a hash value or handle the null so the guard gets a mismatching staff fingerprint. Keep the people check (not only the hash) just before `GarmentsProductType.EnsureAsync`. The three facts stay valid and one more should delete the delegate (mutation check).

#### WR11-02: The fail-closed audit net has no test, and its advice sends the operator to a refusal

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:137`, `:156`, `:161-169`; `tools/Csps.LegacyMigration/Program.cs:40`, `:190-194`
**Issue:** `EnsureEntryWasSaved` throws `InvalidOperationException` when a run saved records and its closing entry was never recorded (the chosen closing unit was skipped because its row appeared in the meantime, or an earlier skip shifted the n-th order under `--stop-after-orders`). No test reaches it: I searched `tests/` and the sentence and the method name appear only in the tool. Delete the method and every test stays green. When it does fire, the target holds the records, the run exits 1 with `FailedMessage` ("Run the import again to finish: what is already saved is skipped"), and the next real run is refused as "already holds the full legacy import" before it can write anything. That is the exact dead end D-72 was written to remove, left in the one path that is meant to be the safety net. The trigger needs a second writer, which the runbook forbids but nothing prevents.
**Failure scenario:** Someone runs the import while a second import (or a manual insert of the same legacy number) is writing. The closing order is skipped as "number taken", the run saves the other records, throws, and prints advice that cannot work. The audit log never gets its entry and the operator cannot tell why.
**Fix:** Add a fact over `ImportCommand` that makes the closing unit skip (a test seam or a writer that takes the number first) and asserts exit 1. Give that case its own fixed sentence, for example "The records are saved, but the summary audit entry was not. Do not run the import again. Ask for help.", by throwing a dedicated exception type that `Program` maps (the wording needs the owner, per the plan's own rule, so ask in plain words with two options and a recommendation first). The better fix is to let a real run that finds the target full write the missing `legacy.import-completed` entry (checked by action code) before it refuses.

#### WR11-03: WR10-04 is only partly done: uncovered direct paths, retry lines visible only on opt-in, and no end-of-run total

**File:** `tests/Csps.LegacyMigration.Tests/EndToEndTests.cs:361`, `:390`; `tests/Csps.LegacyMigration.Tests/ProgramTests.cs:147`; `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:61-75`
**Issue:** (1) Three tests call `Program.RunAsync` straight after `PrepareRealRunAsync` leaves the restore read-only, with no retry: the 10-case cancel theory, the clock-read fact and `ARunThatCannotReachItsDatabasesFailsWithoutNamingThem`. These were the failures in the last full runs (the summary's open question 3). (2) Every retry line goes through `TestContext.Current.SendDiagnosticMessage` and `TestOutputHelper.WriteLine`. The repo has no `xunit.runner.json` or other setting that turns diagnostic messages on, so by default the lines are not shown, and the summary says they need `--output Detailed`. The totals in the summary ("run 1: 17, run 2: 10 ...") were counted by hand from the lines. There is no line at the end of a run that says how many retries happened, which is the number the owner asked to record at the 16-22 rehearsal. (3) The first two are what "shown in the test output" and "every retry is shown" were meant to settle.
**Failure scenario:** The rate rises, nobody runs with the detailed switch, and the gate stays green or red for reasons nobody can see. Or the three uncovered tests keep failing one or two runs in three and get re-run until they pass, which is what the owner's rule says not to normalise.
**Fix:** Give the harness one method for a direct call with the same retry rule, for example `RunDirectAsync(Func<MigrationSeams> seams, string[] args, CancellationToken token)` (a factory, because the cancel theory builds a fresh `CancelOnNthRead` clock per attempt), and use it at the three places. Add an assembly fixture that prints one line at the end (`Read-only retries: N not armed, M armed`) to the console, and move the limit check there too (see IN11-03). Keep the per-retry lines.

### Info

#### IN11-01: The new `AddCspsUnitOfWork` summary repeats the ordering claim IN10-02 removed

**File:** `src/Csps.Infrastructure/Persistence/UnitOfWorkRegistration.cs:9-11`
**Issue:** "The host registers the persistence services first." Registration order does not matter in the container; the same sentence was just corrected in `AuditRegistration`.
**Fix:** "Needs the persistence services (`CspsDbContext`) to be registered by the host."

#### IN11-02: A retry line cannot be matched with anything outside the test run, and "not read-only" hides "no row"

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:67`, `:276-277`; `tools/Csps.LegacyMigration/Guards/RestoreFacts.cs:42`
**Issue:** The line has the two flag values and the counts, but no time and no test name, so it cannot be compared with the LocalDB error log or a sibling session (the probe that would settle the cause). `ReadFlagsAsync` takes the own view from `RestoreFacts.IsReadOnly`, which is `flags.Count == 1 && flags[0]`: zero rows, two rows and "writable" all read as `false`.
**Fix:** Add `DateTimeOffset.UtcNow` (round-trip) and `TestContext.Current.Test?.TestDisplayName` to the line. For the own view, read the row count through the same LINQ catalog read in the harness (no raw SQL) and print it beside the flag.

#### IN11-03: The suite limit is arbitrary, trips unrelated tests, and its failure can hide a test's own failure

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:30`, `:62-66`, `:490-499`
**Issue:** (a) 25 came from one full run (17 seen), with 10 to 18 seen since. When the total is crossed, `CrossedTheLimit` is set on whichever harness retries next, so an innocent test fails. (b) For an armed retry the code sets `CrossedTheLimit |= environment > SuiteLimit` too, so once the environment total passes 25 the two armed facts fail every time, though they added nothing. (c) The limit failure is thrown from `DisposeAsync`; in `await using (harness)`, an exception from `DisposeAsync` replaces the exception of a body that already failed, so a real failure can be reported only as "retries passed the limit".
**Fix:** Make the check one assembly-level fixture that fails once at the end of the run with the totals (see WR11-03). If it stays per harness, skip armed retries in the comparison and set the flag only from non-armed ones.

#### IN11-04: The closing entry marks itself recorded before the commit, and the audit insert has no retry for a deadlock victim

**File:** `tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs:219-226`, `:198-211`
**Issue:** `Recorded = true` is set inside the outer transaction, before it commits. If the commit throws, the flag says recorded for a unit that was not. The run ends by exception anyway, so nothing misreads it today, but `EnsureEntryWasSaved` is built on that flag. Also, a deadlock victim on the handler's save is retried once as `Busy`; the same on the audit insert (`CspsUnitOfWork` turns it into `ConcurrencyConflictException`) is not caught, so the whole last unit is rolled back and the run fails at its last step. The result is consistent, only costlier than a retry.
**Fix:** Set `Recorded` after `InTransactionAsync` returns, in `SaveWithEntryAsync`. Treat a `ConcurrencyConflictException` from the audit save like `Busy` and let the importer's one retry run the unit again.

#### IN11-05: Review ids still sit in comments of files this plan edited or its search did not cover

**File:** `tests/Csps.ArchitectureTests/InfrastructureInternalsTests.cs:11`; also `ImportStampSeamTests.cs:23`, `:71`, `:97`, `:144`, `SeamFixtures.cs:9`, `ReleaseBuildTests.cs:13`
**Issue:** The plan's search covers only `tools/Csps.LegacyMigration` and its tests (it prints 0). `InfrastructureInternalsTests.cs` was edited by the plan and its class summary still says "(16 review WR4-01, T-16-62)". The others are older and outside this plan's file list. Decision ids such as "16 D-48" are allowed; WR, IN and CR numbers are not.
**Fix:** Drop the WR4-01, WR3-03, WR5-05, IN5-03 and WR7-03 ids and say what the rule does now. Do it in the next plan that touches these files.

---

_Wave 10 reviewed: 2026-12-17T04:30:50-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard (extra depth on security and transactions)_

## Wave 10 outcomes (orchestrator, 2026-12-17)

| Finding | Outcome |
|---|---|
| WR11-01 | Deferred to 16-28: do the fresh read inside the guard, after its source checks (D-83). |
| WR11-02 | Deferred to 16-28: test `EnsureEntryWasSaved` and use the D-84 sentence. |
| WR11-03 | Deferred to 16-28: give the direct `Program.RunAsync` test paths retry cover, and make retry lines and an end-of-run total visible without opt-in (D-83). |
| IN11-01 | Deferred to 16-28: remove the registration-order claim from the `UnitOfWorkRegistration` summary. |
| IN11-02 | Deferred to 16-28: give retry lines a time and the test name, and stop the own-view flag reading a missing row as writable. |
| IN11-03 | Deferred to 16-28: make the limit failure not mask a test's own exception, and stop it tripping unrelated tests. D-85 requires a fully green suite. |
| IN11-04 | Deferred to 16-28: set `Recorded` only after commit, and decide the deadlock handling. |
| IN11-05 | Deferred to 16-28: remove the remaining review ids in comments. |

Wave 10 gate: build 0 warnings. Every project passed except LegacyMigration, where 1 of 683 failed: `RunAuditEntryTests.ARunRefusedAsAlreadyFullLeavesNoSecondEntry`, with the read-only flag needing a second retry (master read-only=True, restore read-only=False). Re-run alone, the class passed 23 of 23 twice. Owner rulings: D-83 to D-85.

## Wave 11 review (16-21)

*Created: 2026-12-17T07:08:00-06:00 · Updated: 2026-12-17T07:08:00-06:00*

**Reviewed:** 2026-12-17
**Depth:** standard, with extra depth on the focus points (which databases the script can reach, Manager privacy, child-only variables, the one sqlcmd line, stdin, D-27 against D-62, the EF drop, doc quotes against the code)
**Plans:** 16-21 (the timed rehearsal: `rehearsal-reset`, `Invoke-LegacyRehearsal.ps1`, the owner's steps; MIG-08, D-24 to D-27, D-37).
**Files Reviewed:** the 8 files of `git diff 0a39510e ab9c6a41` outside `.planning`: `RehearsalDatabase.cs`, `Program.cs` (the `rehearsal-reset` verb), `RehearsalDatabaseTests.cs`, `ProgramTests.cs`, `Invoke-LegacyRehearsal.ps1`, `RehearsalScriptTests.cs`, `legacy-rehearsal.md` and `LegacyDocsTests.cs`. To trace behavior I also read `TargetGuard`, `MigrationSeams`, `RunFiles`, `ImportCommand` (the stop and refuse paths), `OrderImporter` (the stop check), `RunAuditEntry.Choose`, `RunLog` and `RunLog.Targets`, `ReconcileCommand` (exit codes), `DryRunReceipt.Window`, `Restore-LegacyReceipt.ps1` (parameters and receipt rules), `tools/Csps.BootstrapManager/Program.cs` and the shared-machine `preflight.ps1`, plus the plan, the summary and D-17 to D-27, D-37, D-62, D-75, D-84 to D-90. I did not build or run anything, and I did not read `_local/`.
**Findings:** 0 Critical, 3 Warning, 9 Info (wave 11 only). No necessity finding: every guard here sits on a trust boundary (a drop, a private file, a shared instance), so the rubric does not apply. The known-stop paragraph about the first-Manager command (doc line 85) is not filed: D-89 and plan 16-29 cover it.

### Summary

**No blocker.** The script names only `CSPS_Rehearsal` and `CSPS_Legacy_Restore`, never goes near the live host, sets its two variables only on the child's start info, runs sqlcmd once over the generated file, and reads no input. The EF drop is behind the normal target guard. The three warnings are: the Manager email is put on a child command line, which the shared preflight prints for any session that runs it; the preflight result is printed but never waited on; and one test aims the real drop at real database names on the shared instance, protected only by the code under test.

**Each focus point.**

| Focus point | Verdict |
|---|---|
| Never touches `BetsLLC_*`, `CSPS_Dev`, `CSPS_E2E`; `CSPS_Legacy_Restore` only in the restore step | Holds. The only database names in the code are `CSPS_Rehearsal` (lines 63, 64, 261) and, through `Restore-LegacyReceipt.ps1` (fixed name, line 249), the legacy restore. The tool verbs reach the restore only to read it. The help text names neither of the denied names (the fact checks the whole file). |
| Never touches the live host | Holds. No `--live`, no remote name, no prompt. The bootstrap child gets a LocalDB connection and `http://localhost:5180`; it queues an invite and sends nothing. |
| No secret or Manager value printed | **Partly.** Console output is safe: success prints only `Manager seeded`, failure replaces all three values (escaped, ignoring case) before printing, and a PowerShell error in a step prints a fixed sentence. But the values travel on the child's command line: WR12-01. |
| Variables only on the child | Holds. `CSPS_BOOTSTRAP_CONNECTION` and `DOTNET_ENVIRONMENT` are set on `ProcessStartInfo.EnvironmentVariables` (lines 173-174). No `$env:` assignment and no `SetEnvironmentVariable` (facts with mutation checks). |
| sqlcmd only with the generated script and `-I` | Holds in code: one line, `-S "(localdb)\MSSQLLocalDB" -d CSPS_Rehearsal -b -I -i $schemaPath`, the file written two steps before by `dotnet ef ... --idempotent`. D-37's own text still says `-b -i` (IN12-01). The fact's scanner has gaps (IN12-08). |
| No stdin reads beyond the documented prompts | Holds. No `Read-Host` or console read. The bootstrap child's stdin is redirected and closed at once, so its hidden prompt cannot wait. The tool verbs run local only, where neither prompt is reached. |
| D-27 against D-62 | Aligned. `-StopAfterOrders n` runs `dry run`, `import (stopped)` (exit 0, "The run stopped after n orders, as asked."), `dry run (resume)`, `import (resume)`, `reconciliation`. The fresh dry run before the resume is exactly what D-62 needs, because the plan hash covers only the rows still to import. One edge case: a value at or above the number of legacy orders never interrupts and ends with a refusal (IN12-03). |
| EF drop and create safe against the wrong database | Holds for every path today. `RunAsync` resolves the target with `TargetGuard.Resolve(Local, ...)`: the deny list first, then the data source must be `(localdb)\MSSQLLocalDB` and the name must be the allowed one. The verb takes no option, so `--live` is a usage error (pinned by two facts). `ResetAsync` checks again, but only against the deny list (IN12-04). |
| Doc quotes match the code | Every sentence the doc quotes that I traced is printed by the code exactly: the 19 in the fact, plus the level sentence, the count lines, `Rejected rows: n. Nothing was written.`, the people-pairs sentence, the migration sentences, `Written: the private report.`, `Not written:`, the report headings, `DIFFERS`, `Result: pass`. The D-86 sentence is not in the tool yet (16-28) and nothing will cross-check it once it is (IN12-06). Some descriptions around the quotes are wrong or missing (IN12-05). |
| No real name, server name or local path | Holds. The only path is `C:\Work\dev-tools\preflight.ps1`, kept by D-90 and already in the project rules. The doc's `91` is the order count already in `LEGACY-MAPPING.md`. No user name, email, host or connection secret in any of the 8 files. |
| No em or en dash, plain English | Holds. I searched the bytes of all 8 files: 0 of either. The script is pure ASCII. |

### Warnings

#### WR12-01: The Manager email goes on the bootstrap child's command line, and the shared preflight prints that line for any session that runs it

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:166`, `:176`; `C:\Work\dev-tools\preflight.ps1:16-26` (outside the repo, read only)
**Issue:** `Invoke-BootstrapManager` builds `$start.Arguments` as `run --no-build --project tools/Csps.BootstrapManager -- --email "<email>" --first-name "<first>" --last-name "<last>" ...`. On Windows the full command line of a process can be read by any other process of the same user (`Get-CimInstance Win32_Process`, Task Manager, Process Explorer). The shared preflight does exactly that: it lists every `dotnet.exe` (other than MSBuild) and prints the first 120 characters of its command line. `"C:\Program Files\dotnet\dotnet.exe" run --no-build --project tools/Csps.BootstrapManager -- --email "` is about 103 characters, so the start of the email (all of a short one) falls inside what is printed. The project rules tell both this project and TheBETSLLC to run the preflight before tests and dev servers, and a separate Claude session often does. D-25 and T-16-53 say the email is never printed. The plan's "values are never printed" was read as console output only; the console side is done well, the command line is not covered. The text facts cannot see this, because the values never appear in a printing line of the script.
**Failure scenario:** The owner starts the rehearsal. During the few seconds of the `manager` step, the TheBETSLLC session runs its preflight before a test run. Its transcript now holds the owner's sign-in email next to this repo's tool path, in a session and log the owner never meant to share.
**Fix:** Keep the values off the command line. Recommended: let the first-Manager command read them from variables set on the child only (for example `CSPS_BOOTSTRAP_EMAIL`, `CSPS_BOOTSTRAP_FIRST_NAME`, `CSPS_BOOTSTRAP_LAST_NAME`, used when `--email` and the names are left out), and set them on `$start.EnvironmentVariables` beside the connection. Plan 16-29 already edits that command for D-89, so this fits there. Second option: a `--from-file <path>` option limited to `_local`. Both change the command's surface, so this needs the owner's ruling in plain words. Add a script fact that `$start.Arguments` holds no `$managerValues`.

#### WR12-02: The preflight result is printed but never waited on: the script carries on into the restore after a few seconds of builds

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:224-246`, `:248-250`; `docs/operations/legacy-rehearsal.md:15`
**Issue:** The script runs the preflight, throws away its exit code (`[void]`), prints "If another project is busy, press Ctrl+C now and wait. Nothing has been changed yet." and goes straight on: LocalDB start, two quiet builds, `dotnet tool restore`, then `restore and fingerprint`. The restore drops and restores `CSPS_Legacy_Restore` and, through `-MakeReadOnly`, empties the plan cache of the shared instance (the restore script's own help says so). The preflight always exits 0 and has no busy signal, so the owner's reading time is only as long as the builds, which is a few seconds when nothing changed. The project rule is "If a port is IN USE by another project, or TheBETSLLC's test processes are listed, wait." The doc presents the preflight as a gate ("Read it. If another project is busy, press Ctrl+C and wait.") that the script does not give time for. D-90 only covers a missing preflight.
**Failure scenario:** TheBETSLLC has a full LocalDB test run going. The owner starts the rehearsal, the preflight lists the BetsLLC processes, the builds are up to date, and within seconds the restore is taking a large exclusive restore on the shared instance and clearing its plan cache in the middle of the other project's tests.
**Fix:** Give the owner a real chance to stop before the first change, without reading input. Recommended: after the preflight, print the line and wait with a visible countdown (`Start-Sleep` in one-second steps for about 20 seconds, "Starting in n seconds. Press Ctrl+C to stop."), and add a fact that the countdown comes before `Invoke-Step 'restore and fingerprint'`. Second option: drop the preflight from the script and make it step 0 of the doc's checklist, with "do not start the rehearsal if another project is busy". Also add the preflight command before the full test run in the doc's checklist item 4 (the project rule asks for it before any full test run).

#### WR12-03: The denied-name test aims the real drop at `CSPS_Dev`, `CSPS_E2E` and `CSPS_Legacy_Restore` on the shared instance, and does not check that nothing was dropped

**File:** `tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs:71-86`, `:199-215`
**Issue:** `ADeniedNameIsRefusedAndNothingIsDropped` builds seams whose target is `(localdb)\MSSQLLocalDB` with the real names `CSPS_Dev`, `CSPS_E2E`, `CSPS_Legacy_Restore` (and `csps_dev`), with `LocalDataSource` set to that same instance, and runs the real `rehearsal-reset` handler. The only things between the test and `EnsureDeletedAsync` on the owner's development database, the end-to-end database or the legacy restore are `TargetGuard.IsDenied` and the same call again in `ResetAsync`, which is the code under test. A future edit that breaks the deny list (a refactor, a mutation run, a wrong merge) turns a red test into a dropped real database on the shared machine. The project rule says automated cleanup may drop only `CSPS_Test_<guid>`, and these tests should never be able to reach anything else. The name of the test promises "nothing is dropped", but it only checks the exit code and the sentence: no database exists or is checked before or after.
**Failure scenario:** A later change makes `IsDenied` trim differently or compare with the wrong comparer. The suite runs on the owner's PC, the guard lets `CSPS_Dev` through, and the test drops the development database before it fails.
**Fix:** Point these seams at a server that cannot exist, so a broken guard fails to connect instead of dropping: for example `DataSource = @"(localdb)\CSPS_NoSuchInstance"` with `LocalDataSource` set to the same value (the guard only compares the two strings), and `Connect Timeout=1`. Keep the deny-list check by name. For "nothing is dropped", add one fact that keeps a disposable `CSPS_Test_<guid>` database with tables and runs the verb with seams whose allowed name is denied but whose target is that disposable database (the deny list then refuses the allowed name), and assert the tables are still there.

### Info

#### IN12-01: D-37 still says `sqlcmd -b -i`; the script uses `-b -I -i` and no ruling records the change

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:261`; `.planning/phases/16-legacy-data-import/16-CONTEXT.md:87`
**Issue:** The executor added `-I` (quoted identifiers on) because the generated script fails at the filtered index on `CompanyExpenses.LegacyId` without it (summary deviation 1). The reason is sound and the flag only turns on a session setting. But D-37 is a named exception to the no-raw-SQL rule and pins the flags, and the owner's rules make security-posture changes the owner's call. The fact now pins `-I`, so the ruling and the code disagree.
**Fix:** Ask the owner to amend D-37 to `sqlcmd -b -I -i` with the one-line reason, and record it as a dated ruling.

#### IN12-02: The schema script is generated from the working tree, but the doc and the help call it "the reviewed" script

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:13`, `:252-254`; `docs/operations/legacy-rehearsal.md:18`, `:25`
**Issue:** `schema script` runs `dotnet ef migrations script --idempotent` over whatever is in the checkout, including uncommitted migration edits. D-37 says "the CI-generated idempotent script", and the doc says "the reviewed idempotent migration script". Nothing records which commit the rehearsal was built from, so a passing rehearsal cannot be tied to the migrations that will reach production. The tools are built from the same tree, so the run is self-consistent; the gap is traceability.
**Fix:** Say "generated with the same command CI uses" in the doc and help. Write the commit id and whether the tree had changes into the timed file (the fact bans `git ` in the script, so either allow one read-only `git rev-parse HEAD` and `git status --porcelain` there, or have the doc ask the owner to run from a clean checkout and paste the commit id back).

#### IN12-03: A `-StopAfterOrders` value above the number of legacy orders never interrupts, and the run ends refused at `import (resume)`

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:46-47`, `:269-274`; `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:90-93`; `ImportCommand.cs:207-211`
**Issue:** `ValidateRange(1, 100000)` accepts any value. With 91 legacy orders, a value of 92 or more never reaches the stop check, so the first import saves everything, including the company expenses. The second dry run passes, and `import (resume)` is refused with exit 2 ("This database already holds the full legacy import.") before `reconciliation`. It fails safe, but the owner gets a confusing stop and no interrupted-run proof. The doc does not say the value must be below the order count.
**Fix:** Say in the doc that `n` must be smaller than the number of orders the dry run reports (40 is fine). Optionally, after `import (stopped)`, check the tool printed the "stopped after" line, or cap the range in the doc only (the script cannot know the count before the dry run).

#### IN12-04: `ResetAsync` checks again only against the deny list, not the server or the allowed name

**File:** `tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs:50-54`
**Issue:** The second check refuses an empty or denied name, but any other name on any server passes it. The live database (`db_..._cspsdb` on `sql####.site4now.net`) is not on the deny list. Today two other layers stop that: the target guard's local rule and the verb's empty option list (pinned by `TheVerbIsRegisteredAndWritesWithoutADryRun` and `AnyOptionIsAUsageErrorAndNothingIsDropped`). A drop is the most dangerous thing the tool does, and its own last check is the weakest one.
**Fix:** Pass the allowed name and local data source in (from the seams) and refuse unless the data source equals `LegacySource.LocalDbInstance` (or the seams' local source) and the name equals the allowed name exactly. Add a fact that calls `ResetAsync` directly with a remote-looking connection and expects the refusal without a connection.

#### IN12-05: Some doc descriptions around the quotes are wrong or missing

**File:** `docs/operations/legacy-rehearsal.md:40-44`, `:66`, `:77-79`, `:137-141`
**Issue:** (1) Line 66: "When a step ends, the script prints a table". It prints the table once, at the end of the run or when a step fails (`Invoke-Step` lines 127-133, script lines 282-285). (2) Lines 137-141: exit 1 from `reconciliation` is described only as "the checks passed, but a report could not be written". An unexpected error also exits 1, with "The reconcile failed with an unexpected error..." (`Program.cs:43`, `:198-202`). (3) Lines 77-79: the `schema` step can also stop with "The rehearsal database could not be reset. ..." or with a sqlcmd error (exit 1 from `-b`); neither is listed. (4) The script's own stop sentences (Manager file missing, value that cannot be an argument, `_local` is a link, sqlcmd missing, preflight missing, build failed, "The rehearsal stopped at the step ...") are not listed, so the owner meets them with no meaning given. (5) Item 4 runs the full test suite without the preflight the project rules ask for (see WR12-02).
**Fix:** Reword line 66 to "At the end, or when a step fails, ...". Add the unexpected-error row to the reconcile table. Add the reset sentence and "sqlcmd stopped with an error: the generated script failed; ask for help" under `schema`. Add a short table of the script's own stop sentences, quoted exactly.

#### IN12-06: The doc-to-code check does not cover the D-86 sentence, the level and reset sentences or the script's own messages, and 16-28 may not add them

**File:** `tests/Csps.ArchitectureTests/LegacyDocsTests.cs:376-416`
**Issue:** The fact checks 19 sentences in both the doc and the tool. The D-86 sentence (line 411) is checked in the doc only, because 16-28 builds it, and 16-28's plan forbids it to touch this test or the doc. So once 16-28 merges, nothing ties the doc's D-86 sentence to the tool. The list also leaves out sentences the doc quotes and the tool prints today ("The rehearsal database's compatibility level is not 170.", the migration and people-pairs sentences), and the script's sentences are never checked against the script (`Manager seeded` is only checked as a phrase in the doc).
**Fix:** In 16-29 (which edits the doc for D-89), move the D-86 sentence into the cross-checked list and add the level sentence, the reset-failed sentence and the people-pairs sentence. Add a second list checked against `Invoke-LegacyRehearsal.ps1` for the script's own sentences.

#### IN12-07: A Ctrl+C during `rehearsal-reset` prints the import's cancel sentence, which talks about orders and batches

**File:** `tools/Csps.LegacyMigration/Program.cs:229`, `:191-196`, `:37`
**Issue:** `RehearsalResetAsync` lets a cancel through, so `RunAsync` prints "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved." plus the interrupted line with the import step names. For a reset none of that is true: the database may be dropped and not yet created. The next rehearsal fixes it, so there is no harm, only a wrong sentence.
**Fix:** Catch the cancel in `RehearsalResetAsync` and print a reset sentence, for example "The reset was cancelled. Run the rehearsal again: it drops and builds the rehearsal database from the start." (new wording, owner to approve).

#### IN12-08: The script facts' scanners miss common ways to call sqlcmd or name another database

**File:** `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs:44-57`, `:306-312`
**Issue:** `SqlcmdCall` only matches a line that starts with `sqlcmd`, `& sqlcmd` or `Invoke-Native 'sqlcmd'`. These pass unseen: `$x = sqlcmd ...`, `(sqlcmd ...)`, `Start-Process sqlcmd`, `Invoke-Native "sqlcmd"`, `Invoke-Native 'sqlcmd.exe'`. `DatabaseName` only sees `CSPS_` names, so `-d master` or `Database=tempdb` would pass the "names only these databases" fact.
**Fix:** Count every code line that contains the word `sqlcmd` (outside strings that are messages, which can be listed) and require exactly the one pinned line. Also flag `-d` and `Database=` followed by any name other than `CSPS_Rehearsal`.

#### IN12-09: `Invoke-Native` can return an old exit code when a program cannot start, and the sqlcmd line runs outside it

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:79-89`, `:230-233`, `:261-262`
**Issue:** With `$ErrorActionPreference = 'Continue'` inside `Invoke-Native`, a program that is not on the PATH writes an error and the function goes on to `return $LASTEXITCODE`, which still holds the exit code of the last program that did run (the preflight's 0). `sqllocaldb` is the case that matters: the script checks for `sqlcmd` up front but not for `sqllocaldb`, so a missing `sqllocaldb` can look like "LocalDB started". The restore then fails later with a less clear message. Separately, the sqlcmd line runs directly under `'Stop'`, unlike every other native call; if sqlcmd writes to the error stream in a host that turns that into an error record, the step stops through the `catch` with "No details are printed", hiding sqlcmd's own message.
**Fix:** In `Invoke-Native`, set `$global:LASTEXITCODE = $null` before the call and treat a null result as failure (or check `Get-Command` for `sqllocaldb` and `dotnet` next to the `sqlcmd` check). Run the pinned sqlcmd line inside the same `'Continue'` block as `Invoke-Native` and update the pinned fact.

---

_Wave 11 reviewed: 2026-12-17T07:08:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard (extra depth on the focus points)_

## Wave 11 outcomes (orchestrator, 2026-12-17)

| Finding | Outcome |
|---|---|
| WR12-01 | Deferred to 16-29: the values go through child-only environment variables (D-91). |
| WR12-02 | Deferred to 16-29: the script waits for Enter after the preflight (D-92). |
| WR12-03 | Deferred to 16-29: the denied-name fact points at a server that does not exist, and a real nothing-dropped check runs on a throwaway database. |
| IN12-01 | Accepted by the owner: D-37 is widened to `-b -I -i` (D-93). |
| IN12-02 | Deferred to 16-29: the doc and help say what the script is generated from, and the run records the commit. |
| IN12-03 | Deferred to 16-29: refuse a `-StopAfterOrders` value that cannot interrupt, or warn about it in the doc. |
| IN12-04 | Deferred to 16-29: `ResetAsync` checks the server and the allowed name again, not only the deny list. |
| IN12-05 | Deferred to 16-29: correct the doc text the review lists. |
| IN12-06 | Deferred to 16-29: the doc fact checks the D-86, level, reset and people-pairs sentences and the script's own sentences. |
| IN12-07 | Deferred to 16-29: the reset prints its own cancel sentence (D-93). |
| IN12-08 | Deferred to 16-29: widen the script scanners. |
| IN12-09 | Deferred to 16-29: `Invoke-Native` resets the exit code and fails when a program cannot start, and the sqlcmd line uses the same error setting as the other native calls. |

The 16-21 executor's whole-project run had 3 read-only flag failures. Each group passed when re-run alone. 16-28 owns the fix (D-85). Owner rulings: D-89 to D-93.

## Wave 11 review (16-28)

*Created: 2026-12-17T11:52:00-06:00 · Updated: 2026-12-17T11:52:00-06:00*

**Reviewed:** 2026-12-17
**Depth:** standard, with extra depth on the focus points (the fresh read inside the first-write check, the D-86 path and `Recorded`, the read-only harness fix, `RunDirectAsync`, the receipt amount check, the source rules)
**Plans:** 16-28 (the Wave 10 review fixes and the read-only flag flake: WR11-01 to WR11-03, IN11-01 to IN11-05, D-83 to D-88).
**Files Reviewed:** the 22 files of `git diff --name-only b70843b5 ee44b57b -- src tools tests docs`: `UnitOfWorkRegistration`, `ImportStampSeamTests`, `InfrastructureInternalsTests`, `LegacyDocsTests`, `ReleaseBuildTests`, `SeamFixtures`, `OrderImportStampTests`, `LegacyTimeRulesTests`, `BackupGuardTests`, `DryRunReceiptTests`, `EndToEndTests`, `FirstWriteGuardTests`, `FreshReadTests`, `ImporterTests`, `ProgramTests`, `ReadOnlyFlagTests` (new), `RunAuditEntryTests`, `ToolHarness`, `MigrationSeams`, `ImportCommand`, `RunAuditEntry` and `RunLog`. To trace behavior I also read `RunGuard`, `OrderImporter`, `CspsUnitOfWork.InTransactionAsync`, `FakeLegacyRestore`, the plan, the summary, the flake debug note and D-59, D-67, D-80, D-83 to D-97. I did not build or run anything, and I did not read `_local/`.
**Findings:** 0 Critical, 2 Warning, 7 Info (16-28 only). No necessity finding: the new checks guard a restore, a target and a shared LocalDB instance, which are trust boundaries, and the harness's extra views are a deliberate second check (D-96), so the rubric does not apply.

### Summary

**No blocker.** The fresh read is in the right place and hashes what is written. `Recorded` is now set only after the commit, and a run that saved records without its entry ends with exit 1 and the exact D-86 sentence. The harness can no longer pass a lost flag without a sign: every refusal for a writable restore after a confirmed switch throws with its line. The two warnings are test gaps on paths the plan added: the D-86 check on the stop-limit path has no fact (and it prints two sentences that contradict each other), and the repeated switch that D-96 accepts ("all shown and none failing") is never run by a fact.

**Each focus point.**

| Focus point | Verdict |
|---|---|
| Fresh read: order | Holds. `BeforeFirstWriteAsync` runs `CheckSourceAsync` (backup hash, restore counts against the receipt, read-only flag) first, then the `recompute` callback (the `AfterPrepare` seam, then `ReadAllAsync` on a new source reader), then the receipt compare on the hashes that read returns (`ImportCommand.cs:107-127`). |
| Fresh read: what it hashes | Holds. The plan hash and staff fingerprint come from the same `Reading` that is then planned and written (`fresh.Existing`, `ImportPlan.Build(fresh...)`). A read with people differences returns empty hashes, so the receipt compare refuses. `FreshReadTests` adds a row after the source checks and gets exactly `NoFreshDryRun`, not `RestoreDiffers`. |
| Fresh read: a change between the read and the write | Holds. The flag is checked before the read, so the restore cannot change after it. A change to the target is caught by the target identity in the receipt compare, which runs after the read. The flag is not read again after the rows; that is documented and accepted. |
| D-86 path and exit code | Holds on the end path: `Program.Failed` (1), the sentence from `RunLog.EntryNotSaved` on the error stream only, pinned word for word by `ImporterTests` and by `LegacyDocsTests`. The stop-limit path has no fact: WR13-01. |
| `Recorded` only after the commit | Holds. `Recorded = true` sits after `InTransactionAsync` returns in `SaveWithEntryAsync`; a `RefusedUnitException` rolls back and never sets it; `AnEntryIsMarkedRecordedOnlyAfterTheCommit` throws in the commit and checks the flag stays false. A deadlock in the audit save throws with no retry (D-87). |
| Harness: can a lost flag pass unseen? | Holds. `FailOnLostFlagAsync` throws on every `NotReadOnly` refusal after a confirmed switch, armed or not, with the views in the line. The armed and unarmed counts can be mislabeled, which changes only the counts. |
| Harness: is the repeated switch always shown and counted? | **Not shown by a fact.** The code calls `NoteRepeat` and the closing line names the repeats, but no fact reaches the branch, the failure line leaves the repeats out, and the run summary is hidden in a passing default run: WR13-02. |
| Harness: can the held-open connection leak or block a drop? | Holds. The pin is unpooled, closed before every switch, closed in `DisposeAsync` before the restore is dropped, and `ROLLBACK IMMEDIATE` in the kit ends it anyway. If the switch fails on the limit, the pin stays open only until dispose. |
| Harness: is the 10 s limit safe? | Holds. A switch that never settles fails with its line; nothing is hidden. Under heavy load it can fail a good switch, and it does not bound one hanging read (the token does). |
| Harness: does the source rule catch other switch callers? | **Partly.** It finds direct `.MakeReadOnlyAsync(` and `.MakeWritableAsync(` calls in the top folder. It cannot see the two files it skips, subfolders, method groups, or a raw `ALTER DATABASE` sent through the kit: IN13-01. Today the only callers are in `ToolHarness`, which I checked by hand. |
| `RunDirectAsync` coverage | Holds for the three direct paths that moved to it (`EndToEndTests`, `ProgramTests`), with their assertions kept. Its own loss check has no fact, and its confirm is a single read: IN13-06. |
| The "1700" receipt fix does not weaken the test | Holds. Words are still checked on the whole text. Amounts are checked only after runs of 32 or more hex characters are removed, with `(?<![0-9.])` and `(?![0-9])` around the number, so a hash or a timestamp fraction no longer matches by chance while `amount=1700`, `amount=1700.50` and `amount=55.25` still fail (`DryRunReceiptTests.cs:255-262`). The amounts listed are kit values the harness overwrites, so the check never looked for the real amounts of a harness run: IN13-04. |
| No raw SQL reads added in tests, no inline SQL in tools or src | Holds. The diff adds no `ExecuteTestSqlAsync`, `SELECT`, `FromSql`, `SqlQuery`, `ExecuteSql`, `SqlCommand`, `CommandText` or `ALTER`. The fresh view is LINQ over `DiscoveryDbContext.CatalogDatabases`. |
| No review ids in comments | Holds for `WR`, `IN` and `CR` ids (0 left). Security-review ids `P2-03` and `P2-04` remain, two of them in a file this plan edited: IN13-05. |
| No em or en dash, no private data | Holds. 0 of either dash in the added lines; no user path, machine name, email or server name. |

### Warnings

#### WR13-01: The D-86 check on the stop-limit path has no fact, and that path prints "as asked. Run import again" before "Ask for help before running it again"

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:149-152`; `tests/Csps.LegacyMigration.Tests/RunAuditEntryTests.cs:271`
**Issue:** The plan added the D-86 check in two places: the end of the run (line 170) and the `StoppedEarly` branch (line 152). The only command-level fact, `AClosingUnitThatIsSkippedEndsTheRunWithTheEntryNotSavedSentence`, runs `--stop-after-orders 3` on a restore with three orders. With the closing order taken, the run saves only two orders, never reaches the limit, and ends through the end path. So the stop-limit branch is never run with a lost entry; the predicate fact tests `EntryWasLost`, not the branch. The branch is reachable: with a stop limit, `RunAuditEntry.Choose` picks the limit-th order left as the closing one (`RunAuditEntry.cs:121-123`); if that number is taken when the importer reaches it, `OrderImporter` skips it (`OrderImporter.cs:72-76`) and goes on to save the next order, which reaches the limit and returns `StoppedEarly`. The branch then prints `StoppedAfterAsync` ("The run stopped after N orders, as asked. Run import again to finish the rest.") on the output stream and then the D-86 sentence ("... Ask for help before running it again.") on the error stream. The owner sees two opposite instructions, and the first one is the normal success line of a stopped run.
**Failure scenario:** During the timed rehearsal (`-StopAfterOrders 3`, D-27), order 3's number is taken in the target. The script's log shows "The run stopped after 3 orders, as asked. Run import again to finish the rest." and the exit code is 1. The owner follows the first line and runs the import again, which D-86 says not to do. A later edit that drops the check from line 152 would also pass the whole suite.
**Fix:** In the `StoppedEarly` branch, check the entry first and print only the D-86 sentence when it was lost:
```csharp
if (orders.StoppedEarly)
{
    if (await EntryWasLostAsync(run, closing, orders, new ImportCounts(0, 0)).ConfigureAwait(false))
    {
        return Program.Failed;
    }

    await run.Log.StoppedAfterAsync(orders.Imported).ConfigureAwait(false);
    return Program.Succeeded;
}
```
Add a fact with a fourth order on the restore (the kit's `AddRowAsync`, through the harness switches) and `--stop-after-orders 3`, planting order 3 in `BeforeFirstSave`: exit 1, the error is exactly the D-86 sentence, the output does not hold "as asked", and three orders are saved with no audit row.

#### WR13-02: The repeated switch that D-96 accepts is never run by a fact, its failure line leaves the repeats out, and the run summary is hidden in a passing run

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:203-206`, `:331-346`, `:352`; `tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs:126`, `:143-144`
**Issue:** D-96 accepts the 28 to 38 repeated switches per run on the condition that they are "all shown and none failing". The repeat branch (`clock.Elapsed > RepeatAfter * (repeats + 1)`, which calls `ReadOnlyFlagLog.NoteRepeat` and `MakeReadOnlyAndPinAsync`) has no fact: `ASwitchWaitsForTwoAgreeingReadsAndShowsTheWait` arms 3 lagging reads (about 300 ms), and `ALagThatNeverSettlesFailsTheSwitchWithItsLine` sets the limit to 300 ms. Both stay below `RepeatAfter` (1.5 s), so a repeat that is not counted, not shown, or that breaks the pin would pass the suite. When the limit is reached, the failure line (line 334) gives `waits=` but not how many repeats were made, so a failed switch does not say whether the repeat ran at all. The summary's deviation 4 also says the end-of-run line is not shown in a passing default run, which D-83 required; open question 3 about this has no ruling in 16-CONTEXT. So in the normal `dotnet test` the owner runs, the repeats are counted but not shown.
**Failure scenario:** A later change moves the repeat after the wait or drops `NoteRepeat`. Every fact still passes, the suite stays green, and the count that D-96 relies on reads 0 while the slow switches go on.
**Fix:** Add a fact that sets `RepeatAfter` to about 200 ms and arms a lag longer than that but shorter than the limit. Assert that `ReadOnlyFlagLog.Repeats` went up by at least one, that the shown line names the repeat, and that the pin is open after the switch. Add `repeats=` to the failure line. Ask the owner, in plain words, about open question 3: accept that the summary shows only with detailed output, or print it in a default run (for example as a skipped fact or a test output that is always shown). Record the answer as a ruling.

### Info

#### IN13-01: The source rule against direct switches has blind spots

**File:** `tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs:34`, `:206-207`
**Issue:** `NoTestOutsideTheHarnessSwitchesTheRestore` reads only the top folder (`SearchOption.TopDirectoryOnly`), skips the whole of `ToolHarness.cs` and `ReadOnlyFlagTests.cs`, and matches only `.MakeReadOnlyAsync(` or `.MakeWritableAsync(`. A method group (`Func<Task> f = restore.MakeWritableAsync;`), a file in a new subfolder, a new switch in a fact of `ReadOnlyFlagTests.cs`, or `ALTER DATABASE ... SET READ_WRITE` sent through the kit's test SQL would all go unseen. The self-check proves the pattern, not that the scan reads the real files (there is no positive control). All callers today are inside `ToolHarness`, which I checked by hand.
**Fix:** Scan with `SearchOption.AllDirectories`, skip only the switch methods of `ToolHarness` (or the file, but not `ReadOnlyFlagTests.cs`), match the method names with or without `(`, and also look for `READ_WRITE` and `READ_ONLY` in test text. Add a positive control: the scan finds the known calls inside `ToolHarness.cs` when that file is not skipped.

#### IN13-02: The two agreeing reads run back to back, so the second adds little

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:320-327`
**Issue:** When a read shows all views read-only, the loop does `agreeing++; continue;` with no delay, so the second read comes a few milliseconds after the first. Class F (an idle database that starts up again writable) shows over hundreds of milliseconds, so two reads that close together mostly see the same state. The rule still helps against a single odd read, but it does not show the flag held over time.
**Fix:** Wait a short time (for example 100 ms, the same as the wait between failed reads) before the second read, or say in the doc comment that the second read is only a recheck of the same moment.

#### IN13-03: Two harness errors can lose the diagnostic line

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:281-293`, `ReadViewsAsync` and `MakeReadOnlyAndPinAsync`
**Issue:** `OnReadOnlyRestoreAsync` switches the restore back in a `finally`. If a test's run throws (a loss, or the test's own error) and the switch back then throws too, the second error replaces the first, and the loss line is gone (the rest of IN11-03). Also, a `SqlException` from a view read or from opening the pin leaves the loop with the raw SQL error, without the views, waits and repeats line the plan made the harness show.
**Fix:** In the `finally`, catch an error from the switch back when the run already threw, show it with `_log.Show`, and rethrow the first error. Wrap the reads and the pin open so a SQL error is shown with the last views before it is rethrown.

#### IN13-04: The receipt amount check looks only for kit amounts the harness has replaced

**File:** `tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs:23`; `tests/Csps.LegacyMigration.Tests/EndToEndTests.cs:395-407`
**Issue:** The amount list is `1700` and `55.25`. `MakeTheFakeRestoreImportableAsync` sets order 1's total to 1600 and order 2's to 550, so 1700 no longer appears in a harness run's data. The fix of the "1700" false match is sound and does not weaken the test, but the check never looked for the amounts a harness run really holds, so a receipt that leaked an order total would still pass. `NoSecretsIn` in `EndToEndTests` has the same list.
**Fix:** Add the amounts the harness writes (`1600`, `550`, `250`, `55.25`) to both lists, or read them from the harness so they follow any later change.

#### IN13-05: Security-review ids remain in comments

**File:** `tests/Csps.ArchitectureTests/ImportStampSeamTests.cs:20`, `:84`; also `LayerTests.cs:41`, `ImportSavesOnceTests.cs:21`, `TestingHostRegistration.cs:14`, `tools/Csps.LegacyMigration/Program.cs:34`
**Issue:** The plan removed every `WR`, `IN` and `CR` id from code comments, but `P2-03` and `P2-04` (security-review ids) remain. Two are in `ImportStampSeamTests.cs`, which this plan edited, and one is in the same doc comment it changed. The search used `(WR|IN|CR)`, so it could not find them.
**Fix:** Keep the ruling ids (`D-45`) and the threat ids, and remove `P2-xx`. Widen the source rule or the plan's search to `\b(WR|IN|CR|P\d)\d*-\d+\b`.

#### IN13-06: `RunDirectAsync` has no fact for its own loss check, and its confirm is a single read

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:524-544`
**Issue:** The summary's deviation 5 says no fact shows that a direct run which ends refused as not read-only fails the test. The paths through `RunDirectAsync` all end in success or in another refusal, so `FailOnLostFlagAsync` is never reached from there. `ConfirmStillReadOnlyAsync` makes one read and fails at once if any view lags, which goes against the two-read rule of the switch. After `PrepareRealRunAsync` the restore is pinned, so a lag is unlikely, but if one happens it shows as a "lost" flag that was not lost.
**Fix:** Add a fact that arms a loss before a direct run and expects the loss line. Let the confirm use the same wait loop as the switch (with no repeat), or say in its comment why one read is enough there.

#### IN13-07: A stop-limit run can record its entry and then save one more order that the entry does not count

**File:** `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:72-93`; `tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs:121-123`
**Issue:** This was there before 16-28, but the D-86 check is the plan's answer to a lost entry, and it does not see this case. With `--stop-after-orders 3`, the closing order is the third order left. If the first order's number is taken when the importer reaches it, the importer skips it, saves the second, saves the third with the run's entry (2 saved), then saves the fourth and stops at 3. `Recorded` is true, so D-86 stays silent, but the audit entry counts one order fewer than the run saved, and that order is saved after the entry.
**Fix:** Count only the orders saved up to and including the closing one against the stop limit, or stop right after the closing unit when a limit is set. Add a fact that plants order 1 and checks the entry's count against the saved orders.

---

_Wave 11 (16-28) reviewed: 2026-12-17T11:52:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 11 outcomes (16-28, orchestrator, 2026-12-17)

| Finding | Outcome |
|---|---|
| WR13-01 | Deferred to 16-30 (D-98): check the entry before the stop line, and add a fact that plants the closing order's number on a stop-limit run. |
| WR13-02 | Partly accepted by the owner (D-99): the summary stays hidden in a passing run. Deferred to 16-30: a fact runs the repeated switch, and the failure line carries the repeat count. |
| IN13-01 | Deferred to 16-30: close the blind spots in the direct-switch source rule and add a positive control. |
| IN13-02 | Deferred to 16-30: a short gap between the two agreeing reads. |
| IN13-03 | Deferred to 16-30: the diagnostic line survives a switch-back error and a SqlException in a view read. |
| IN13-04 | Deferred to 16-30: the amount lists check the harness's real amounts. |
| IN13-05 | Deferred to 16-30: remove the P2-xx security-review ids from comments, outside the protected folders. |
| IN13-06 | Deferred to 16-30: a fact for the `RunDirectAsync` loss check, and a two-read confirm. |
| IN13-07 | Deferred to 16-30 (D-98): a stop-limit run's entry must count every order saved. Bug that was already there before 16-28. |

Owner rulings: D-98 and D-99.

## Wave 12 review (16-29)

*Created: 2026-12-22T06:11:00-06:00 · Updated: 2026-12-22T06:11:00-06:00*

**Reviewed:** 2026-12-22
**Depth:** standard, with extra depth on the focus points (the first-Manager guard, the child-only Manager values, the Enter prompt, `Invoke-Native` and the git reader, the reset's own checks and cancel sentence, the denied-name facts, AUTO_CLOSE, the quoted doc sentences)
**Plans:** 16-29 (the Wave 11 review fixes for 16-21 and the rehearsal's Manager step: WR12-01 to WR12-03, IN12-02 to IN12-09, D-89 to D-97).
**Files Reviewed:** the 12 files of `git diff --name-only 67665e2d 63a090e5 -- src tools tests docs`: `BootstrapManagerOptions`, `BootstrapTargetGuard`, `tools/Csps.LegacyMigration/Program.cs`, `RehearsalDatabase`, `Invoke-LegacyRehearsal.ps1`, `Restore-LegacyReceipt.ps1`, `bootstrap-manager.md`, `legacy-rehearsal.md`, `BootstrapManagerTests`, `RehearsalDatabaseTests`, `RehearsalScriptTests` and `LegacyDocsTests`. To trace behavior I also read `TargetGuard`, `MigrationSeams`, `ImportCommand.RefuseAsync`, `TargetFacts`, `tools/Csps.BootstrapManager/Program.cs`, `.github/workflows/ci.yml`, the Unix build of `Microsoft.Data.SqlClient` in the test output folder, the plan, the summary, the Wave 11 outcomes for 16-21 and D-25, D-37, D-62, D-86, D-89 to D-97. I did not build or run anything, I did not open a database, and I did not read `_local/`.
**Findings:** 1 Critical, 3 Warning, 7 Info (16-29 only). The task asked for WR14 and IN14 ids; the one blocker uses CR14-01 so the severity stays visible. No necessity finding: the reset's repeated checks are defense in depth on a shared LocalDB instance, and the Manager values cross a process boundary, so the rubric does not apply.

### Summary

**One blocker, in the tests only.** Two new facts in `RehearsalDatabaseTests` open a connection to `(localdb)\CSPS_NoSuchInstance` and expect a `SqlException`. CI runs this project on ubuntu against the SQL container, and there the SQL client cannot handle `(localdb)` at all: it throws `PlatformNotSupportedException`. Both facts will fail on CI, so the branch cannot pass the merge gate (CR14-01). The local run of 729 green does not show this, because it ran on Windows.

The product code holds on every focus point. The guard allows exactly `CSPS_Rehearsal`. The Manager values travel only on the child's start info. The one prompt sits after the preflight. sqlcmd runs through `Invoke-Native` with `-b -I -i`. The reset checks the server and the name before it builds a context, and it prints the exact D-93 sentence. The three warnings are: `git status` is not strictly read-only, the bootstrap runbook makes a claim the command breaks on success, and AUTO_CLOSE OFF may fail on a restore that is already read-only.

**Each focus point.**

| Focus point | Verdict |
|---|---|
| First-Manager guard (D-89) allows exactly `CSPS_Rehearsal` | Holds. One more alternative inside the anchored, case-insensitive pattern `^(CSPS_Dev\|CSPS_E2E\|CSPS_Rehearsal\|CSPS_Test_<guid>)$` (`BootstrapTargetGuard.cs:174`). The protected names, AttachDBFilename, Failover Partner and the CSPS_Zap rule are unchanged. Facts pin `CSPS_Rehearsal_Old`, `CSPS_RehearsalX` and `CSPS_Rehearsal2` as refused, a missing or wrong `--confirm-database` as refused, and the exact D-89 sentence. |
| D-91: values from variables, command line wins, never echoed | Holds in `Parse`: `email ?? FromVariable(...) ?? throw Missing(...)`; a blank variable counts as unset; `--confirm-database` has no variable; the sentinel fact covers the four usage-error paths. The runbook overstates it: the success line prints the email (WR14-02). |
| D-91: script assignments are child-only | Holds. The three values are set once each on `$start.EnvironmentVariables` (`Invoke-LegacyRehearsal.ps1:219-221`), next to the connection. There is no `$env:` assignment and no `SetEnvironmentVariable`. The arguments line holds only `--confirm-database` and `--public-base-url`. The runbook's manual flow leaves the variables in the terminal (IN14-02). |
| D-92: one Enter prompt, after the preflight, nothing changed before it | Holds for the database and the builds: one `Read-Host` (line 275), after the preflight and its closing line, before `sqllocaldb start`; `$runWatch.Restart()` follows. One small change comes first: the work folder can be created at line 257 (IN14-01). |
| sqlcmd through `Invoke-Native` with `-b -I -i`, exit-code handling | Holds. Line 314 is pinned exactly. `Invoke-Native` sets `$global:LASTEXITCODE = $null`, runs, and returns 1 when it is still null. Inside `Invoke-Step` a program that cannot start throws to the step's own catch first (exit 1, the no-details sentence). Outside a step (preflight, LocalDB, builds) it reaches `return 1`. Either way it fails, never an old code. |
| Read-only git calls | **Partly.** There are two pinned calls through one reader, the reader fails soft to the unknown form, and no file name reaches a printed line. But `git status` refreshes and rewrites `.git/index` under `index.lock` by default, so the help's "git is read only" is not strictly true (WR14-01). |
| The reset checks server and name before any connection; D-93 sentence | Holds. The refusal runs before `new CspsDbContext` (`RehearsalDatabase.cs:57-65`). The cancel catch comes before the general catch and prints exactly "The reset was stopped. Run rehearsal-reset again before the next step." (`Program.cs:51`, `:231-235`). The import's cancel sentence is unchanged. The doc comment claims more than the code repeats (IN14-03). |
| Denied-name facts cannot reach a real database | Holds for safety: every denied name is aimed at a missing instance, at a reserved host, or at a throwaway whose allowed name is the denied one. Even a broken deny list cannot drop `CSPS_Dev`, `CSPS_E2E`, `CSPS_Legacy_Restore` or `BetsLLC_*`. But the two facts that really connect to the missing instance break on ubuntu CI (CR14-01). |
| D-97: AUTO_CLOSE OFF before READ_ONLY on both paths, names only `CSPS_Legacy_Restore` | Holds in the text. Both statements sit in `Set-RestoreReadOnly` (`Restore-LegacyReceipt.ps1:142-152`), which both paths call (lines 210 and 346), and the fact pins the order and the exact `ALTER DATABASE` list. The behavior on a restore that is already read-only is untested (WR14-03). |
| Docs: quoted sentences match the code | Holds for every quoted sentence: the 12 script sentences, the 4 placeholder sentences, the commit forms, the reset, level, reconcile and people-pairs sentences, and "This database already holds the full legacy import." (a real run only, `ImportCommand.cs:243`). One prose claim is false (WR14-02). The doc fact can still pass on a sentence that survives only in a comment (IN14-04). |
| No secrets, private data, long dashes or review ids | Holds for the added lines: 0 em or en dashes; the emails are on `.test` domains; the passwords are the existing fake `NotARealSecret1`. One old review id, `IN-07`, stays in the guard summary this plan edited (IN14-07). |

### Critical

#### CR14-01: Two new facts connect to `(localdb)` and expect `SqlException`, which fails on the ubuntu CI job

**File:** `tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs:26`, `:94-101`, `:210-215`; `.github/workflows/ci.yml:137-143`
**Issue:** `TheUnreachableInstanceCannotBeOpened` opens `(localdb)\CSPS_NoSuchInstance` and expects `SqlException`. `TheDataSourceIsComparedIgnoringLetterCase` passes the reset's checks on purpose, lets EF open the same instance, and also expects `SqlException`. CI runs `dotnet test --project tests/Csps.LegacyMigration.Tests` on ubuntu with `CSPS_TEST_SQL: container`. On Linux the SQL client's managed network layer does not support LocalDB: the Unix build of `Microsoft.Data.SqlClient.dll` in the test output carries `get_LocalDBNotSupported` and a `PlatformNotSupportedException` reference, and resolving any `(localdb)\...` data source throws `PlatformNotSupportedException` ("LocalDB is not supported on this platform."). `Should.ThrowAsync<SqlException>` then fails on both facts. No other test in the repo opens a `(localdb)` connection and expects a SQL error. The summary's 729 green came from the Windows LocalDB run, so it could not see this. The denied-name theory itself is fine on Linux, because it is refused before any connection.
**Failure scenario:** The phase PR's CI run goes red on the two facts, and `Merge-PullRequest.ps1` refuses to merge (D-08). Or someone marks them flaky or skipped to get green, and the net under the denied-name theory is gone.
**Fix:** Point the "does not exist" target at something that fails with a `SqlException` on both platforms, such as a reserved host with a short timeout, as `BootstrapManagerTests` already does:
```csharp
// A server that cannot resolve: opening it always fails, on Windows and on Linux, so a test aimed at it can never reach a real database.
private const string NoSuchInstance = "tcp:db.invalid.example,1433";
```
`UnreachableConnection` already sets `ConnectTimeout = 1`. Keep both facts expecting `SqlException`, and re-check that `TheDataSourceIsComparedIgnoringLetterCase` still tells "passed the checks" (a `SqlException`) apart from "refused" (an `InvalidOperationException`). If `(localdb)` must stay, guard both facts with `Assert.SkipUnless(OperatingSystem.IsWindows(), ...)`, but then CI no longer runs the net. In both cases, let CI show both facts green before calling it fixed, because the local run cannot show the Linux behavior.

### Warnings

#### WR14-01: `git status --porcelain` is not read-only: it refreshes and rewrites `.git/index`

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:34`, `:129`; `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs` (`GitStatusLine`)
**Issue:** D-94 allows "read-only `git rev-parse HEAD` and `git status --porcelain`", and the help says "git is read only". By default `git status` refreshes the index: it takes `.git/index.lock`, updates the cached file times and writes the index back (git docs, "Background refresh"; `--no-optional-locks` or `GIT_OPTIONAL_LOCKS=0` turns this off). So the script writes inside `.git` during a run that claims to write only under `_local\legacy-migration`. The harm is small, but it is real: a git command started at the same moment in this checkout (an editor's git panel, or a terminal) can fail with "index.lock exists", and the safety rule in the help is not true as written.
**Fix:** Run the status as `Invoke-GitRead @('--no-optional-locks', 'status', '--porcelain')`, and update `GitStatusLine` in the fact to match. It is still `git status --porcelain`, with the flag that keeps it read-only, but it changes the exact command D-94 names. So ask the owner in plain words first: "(a) add the flag that stops git status writing its own index file (recommended: it makes 'read only' true); (b) keep it and reword the help to say git may refresh its index file."

#### WR14-02: The bootstrap runbook says no message repeats a value from a variable, but the success line prints the email

**File:** `docs/operations/bootstrap-manager.md:56`, `:62`; `tools/Csps.BootstrapManager/Program.cs:194`
**Issue:** The new paragraph says "No message repeats a value taken from a variable." The command prints `Invite queued for {email}. The running CSPS site sends it within a minute.` on success, whatever the email's source, and the runbook's own exit-code table (line 62) quotes that line. The rehearsal script captures stdout for exactly this reason (`Invoke-LegacyRehearsal.ps1:206`). What the code guarantees, in `BootstrapManagerOptions`, is narrower: error messages never repeat a value. An owner who sets the variable to keep the email out of a screen share or a pasted log will still see it in the success line.
**Fix:** Change the sentence to match the code: "No error message repeats a value taken from a variable. On success the command still prints the email it queued." Or drop the sentence. Add the corrected wording to `BootstrapRunbookNamesTheRehearsalDatabaseAndTheThreeVariables`, so the claim cannot drift back. This is new owner-facing prose, so it goes on the owner's wording list.

#### WR14-03: AUTO_CLOSE OFF on a restore that is already read-only is untested and likely fails, and its failure is reported as a read-only failure

**File:** `tools/scripts/Restore-LegacyReceipt.ps1:142-152`, `:199-217`, `:344-351`, `:404-407`
**Issue:** `Set-RestoreReadOnly` now sends `SET AUTO_CLOSE OFF` before `SET READ_ONLY`. On a fresh restore (the rehearsal's `-Replace` path) the database is writable, so this is fine. The standalone `-MakeReadOnly` path also runs it on the existing restore, which can already be read-only, and that is the very case D-97 cares about: a restore marked read-only earlier, with AUTO_CLOSE still on. SQL Server stores AUTO_CLOSE in the database's boot page, and changing such an option on a database that cannot take a checkpoint is refused with Msg 5004 ("To use ALTER DATABASE, the database must be in a writable state..."). I could not run it to confirm, and no fact runs the statement against a read-only database: the new fact only checks the text order. If it fails, the `-MakeReadOnly` path, which has no catch, ends with a raw SQL error where it used to be a harmless repeat. On the restore path, an AUTO_CLOSE failure is caught into `$readOnlyProblem` and reported as "it could not be marked read-only", which names the wrong statement.
**Failure scenario:** Before 16-22, the owner runs `Restore-LegacyReceipt.ps1 -MakeReadOnly` on the existing read-only restore to apply D-97 to it. It stops with a SQL error, and the restore keeps AUTO_CLOSE on.
**Fix:** First confirm the behavior once on a throwaway `CSPS_Test_<guid>` database (read-only, then AUTO_CLOSE OFF). If it fails, have `Set-RestoreReadOnly` read `is_read_only` and `is_auto_close_on` from `master.sys.databases` for the fixed name. Skip the AUTO_CLOSE statement when it is already off. When the restore is read-only with AUTO_CLOSE on, stop with a plain sentence telling the owner to restore again with `-Replace`. Briefly switching to READ_WRITE instead would change the restore, so that needs an owner ruling. Give the AUTO_CLOSE failure its own message on the restore path. Any new sentence needs the owner's approval.

### Info

#### IN14-01: The work folder can be created before the prompt that says "Nothing has been changed yet"

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:256-258`, `:274-275`; `docs/operations/legacy-rehearsal.md:15`, `:158`; `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs` (`TheScriptWaitsForEnterOnceAfterThePreflightAndTheWaitIsNotInTheTotal`)
**Issue:** When `_local\legacy-migration` does not exist, `New-Item` creates it before the preflight and before the prompt. The script then says "Nothing has been changed yet", and the doc says Ctrl+C at the prompt "stops with nothing changed". The change is an empty git-ignored folder, and the Manager file check stops the run right after it anyway (the file lives in that folder). The fact's "Nothing is changed before the owner answers" checks only that `sqllocaldb` comes after the prompt, so it would not catch a real change moved above the prompt.
**Fix:** Let the order fact also require that no `New-Item`, `Copy-Item`, `Move-Item`, `Invoke-Native` (other than the preflight) or `Invoke-Tool` appears before `PromptLine`, with the one existing `New-Item` allowed by name. Or move the folder creation after the prompt; the Manager file check still fails first, because the file cannot exist without the folder.

#### IN14-02: The runbook's clean-up line forgets the three new variables, which a later run would reuse silently

**File:** `docs/operations/bootstrap-manager.md:46`, `:48-56`
**Issue:** The runbook tells the owner to set the Manager variables "for this terminal only", but the clean-up advice still names only `Remove-Item Env:CSPS_BOOTSTRAP_CONNECTION`. In the same terminal, a later run that leaves out `--email` (for another database, or the live one) quietly takes the earlier Manager's email and names, because that is now the documented fallback. A `$env:CSPS_BOOTSTRAP_EMAIL = '...'` line typed by hand also lands in the PowerShell history file, just as the argument would. The variables avoid the process list, not the history.
**Fix:** Extend the clean-up line to `Remove-Item Env:CSPS_BOOTSTRAP_CONNECTION, Env:CSPS_BOOTSTRAP_EMAIL, Env:CSPS_BOOTSTRAP_FIRST_NAME, Env:CSPS_BOOTSTRAP_LAST_NAME`. Say plainly that the variables keep the values out of the process list, not out of the shell history.

#### IN14-03: The reset's doc comment says the guard's checks are repeated, but `AttachDBFilename` and `Failover Partner` are not

**File:** `tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs:13-14`, `:57-65`; `tools/Csps.LegacyMigration/Guards/TargetGuard.cs:178-186`
**Issue:** The summary says "the guard's checks are repeated here, before any connection". The reset repeats the name, deny-list, server and allowed-name checks, but not the guard's `AttachDBFilename` and `FailoverPartner` refusals. `EnsureDeletedAsync` on a connection with `AttachDBFilename` drops that database and deletes its files. Today the connection always comes from the guard, so this cannot be reached, but the comment claims a full second layer.
**Fix:** Either add `!string.IsNullOrEmpty(target.AttachDBFilename) || !string.IsNullOrEmpty(target.FailoverPartner)` to the refusal, with a fact, or reword the comment to name exactly what is repeated: "the name, the deny list, the server and the allowed name".

#### IN14-04: The script-sentence doc fact reads the whole script, comments and help included

**File:** `tests/Csps.ArchitectureTests/LegacyDocsTests.cs:473-500`
**Issue:** `RehearsalStepsQuoteTheScriptsOwnSentencesAndTheScriptStillPrintsThem` checks `script.ShouldContain(sentence)` on the raw file. A sentence removed from the code but left in a comment or in the help block still passes, so the doc keeps quoting a line the script no longer prints. The placeholder part `"$key."` would match almost any use of `$key`.
**Fix:** Run the same `CodeOnly` the script facts use (help block and comment lines stripped) before the `ShouldContain` checks, and check each placeholder sentence's parts in order on one line, not each part anywhere.

#### IN14-05: A stray comment line sits above the wrong helper

**File:** `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs:499-501`
**Issue:** "// Every line that holds the word, in any letter case, trimmed." sits directly above the comment and body of `ReadOnlyStepProblems`. It belongs to `LinesContaining`, further down, which has no comment.
**Fix:** Move the line above `LinesContaining`.

#### IN14-06: The Total row includes the LocalDB start and the builds, which the steps call "not timed"

**File:** `tools/scripts/Invoke-LegacyRehearsal.ps1:276`, `:281-299`, `:152`; `docs/operations/legacy-rehearsal.md:16`, `:70`
**Issue:** The stopwatch restarts right after the prompt, so Total covers `sqllocaldb start`, both `dotnet build` runs and `dotnet tool restore`, as the plan intends. But the step table says those "are not timed", and the new line says only "The Total row starts after you press Enter". The owner uses Total to choose the cutover window (D-28), so a reader can take Total as the sum of the timed steps, and it is larger by the build time.
**Fix:** Add one clause to line 70: "...and it includes the LocalDB start and the builds, which have no row of their own." Or restart the stopwatch after the tool restore, if the owner wants Total to cover only the steps. That is a behavior change, so it needs the owner.

#### IN14-07: The review id `IN-07` stays in the guard summary this plan edited

**File:** `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs:20`
**Issue:** The plan edited the class summary (line 17) and its rules forbid review ids in comments. Line 20 of the same summary still ends "(IN-07)". The plan's check scanned only added lines, so it could not see it. (`Program.cs:34` holds `P2-06`, already deferred to 16-30 as IN13-05.)
**Fix:** Remove "(IN-07)", or replace it with the ruling or threat id it stands for. Add this file to the 16-30 id sweep.

---

_Wave 12 (16-29) reviewed: 2026-12-22T06:11:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 12 outcomes (16-29, orchestrator, 2026-12-22)

| Finding | Outcome |
|---|---|
| CR14-01 | Deferred to 16-31 (D-102): point the two unreachable-instance facts at an address that cannot resolve, so they pass on the ubuntu CI job. Blocks the merge gate until fixed. |
| WR14-01 | Deferred to 16-31; owner ruling D-103: add `--no-optional-locks` to `git status`. |
| WR14-02 | Deferred to 16-31: correct the runbook line, since the success line repeats the email. |
| WR14-03 | Deferred to 16-31; owner ruling D-104: read AUTO_CLOSE first, skip if off, stop with a clear message if on and already read-only. |
| IN14-01 | Deferred to 16-31 (D-102). |
| IN14-02 | Deferred to 16-31 (D-102). |
| IN14-03 | Deferred to 16-31 (D-102). |
| IN14-04 | Deferred to 16-31 (D-102). |
| IN14-05 | Deferred to 16-31 (D-102). |
| IN14-06 | Deferred to 16-31 (D-102). |
| IN14-07 | Deferred to 16-31 (D-102). |

Owner rulings: D-102, D-103 and D-104.

## Wave 13 review (16-30)

*Created: 2026-12-22T07:09:30-06:00 · Updated: 2026-12-22T07:09:30-06:00*

**Reviewed:** 2026-12-22
**Depth:** standard, with extra depth on the focus points (the stop limit under Rule S, the lost-entry check on the stop path, when `Recorded` is set, the new harness facts, the source rule, `FakeAmounts`)
**Plans:** 16-30 (the Wave 12 review fixes for the import tool and the harness: D-100 and D-101).
**Files Reviewed:** the 15 files of `git diff --name-only 59dfe734 f897bf77 -- src tools tests docs`: `TestingHostRegistration`, `ImportStampSeamTests`, `LayerTests`, `ImportSavesOnceTests`, `DryRunReceiptTests`, `EndToEndTests`, `ImporterTests`, `ReadOnlyFlagTests`, `RunAuditEntryTests`, `ToolHarness`, `CompanyExpenseImporter`, `ImportCommand`, `OrderImporter`, `RunAuditEntry` and `tools/Csps.LegacyMigration/Program.cs`. To trace behavior I also read `TargetFacts`, `OrderStore.NumberTakenAsync`, `RunLog`, `ReportFormat`, `MigrationSeams`, the protected fake restore kit (read only), the plan and its summary. I did not build or run anything, I did not open a database, and I did not read `_local/`.
**Findings:** 0 Critical, 2 Warning, 6 Info (16-30 only). No necessity finding: the new guards (the lost-entry check on the stop path, the switch-back catch) defend real states that the facts reach.

### Summary

**No blocker.** The product change is correct. Rule S holds on a clean target and on a target that already holds some orders. The entry counts only the orders that were saved. The stop path checks for a lost entry before it prints the stop line. `Recorded` is set only after the commit.

The two warnings are both test gaps that would let a real regression through. One branch of Rule S has no fact: a closing order that the save itself reports as taken (WR15-01). And the shared amount check misses the money format the tool really prints, so `₱1,600.00` would pass it (WR15-02).

**Each focus point.**

| Focus point | Verdict |
|---|---|
| Rule S (D-100): a stop-limit run ends at the limit-th order left, saved or skipped | Holds in the code. `ClosingEntry.For` builds the orders left by legacy id without the numbers the target already holds, and `StopLimitApplies` sets the flag only when the limit is at least 1 and not above the orders left (`RunAuditEntry.cs:123`, `:164-188`). `OrderImporter.RunAsync` ends on `EndsRunAfterOrder` on all three paths: the pre-check skip (`OrderImporter.cs:72-81`), a save (`:91-100`) and a save answered with "number taken" (`:101-108`). The third path has no fact (WR15-01). |
| Nothing is saved after the entry | Holds. The entry is saved in the closing order's own transaction (D-72, D-79), and every path that reaches the closing order returns `StoppedEarly` at once. On a clean target `imported >= limit` cannot fire before the closing order, because the closing order is the limit-th one. |
| The entry counts exactly the orders saved | Holds. `OrderWasSaved` collects the saved ids, `RecordAsync` adds its own id, and `RunCounts.Of` sums the parts over those ids only (`RunAuditEntry.cs:31-50`, `:250-262`). The tracer `AnOrderSkippedBeforeTheClosingOrderLeavesAnEntryThatCountsEveryOrderTheRunSaved` tells "saved" apart from "first N" through the item count. |
| A clean target behaves as before (D-27, D-55, D-62) | Holds. With no planted order the orders left are every order, so the closing order is the limit-th order, as before. The stop line is unchanged (D-101). |
| Lost entry: the check comes before the stop line; the D-86 sentence and exit 1 on both paths | Holds. The stop branch calls `EntryWasLostAsync` first and returns `Program.Failed` before `StoppedAfterAsync` (`ImportCommand.cs:149-156`). The end path checks after the expense step (`:175`). Both print `RunLog.EntryNotSaved` exactly. The facts cover a skipped closing order on a stop-limit run and on a full run. A run that saved nothing exits 0 with no entry (IN15-04). |
| `Recorded` is set only after the commit | Holds. `Recorded = true` follows `InTransactionAsync` (`RunAuditEntry.cs:241`). A refused unit rolls back and leaves it false. |
| New harness facts exercise the repeat, gap, confirm and error paths | Mostly holds. The repeat fact needs a real repeat (armed lag of 8 against a 200 ms repeat time). The confirm facts need two agreeing reads and a real loss after the confirm. Two are weaker than their names: the gap fact measures read start to read start (IN15-03), and the view-read error fact only reaches "views=none" (IN15-05). The armed switch-back failure never runs the real switch back (IN15-06). |
| Source rule: no blind spots | Holds for what it states. It scans every `*.cs` file under the test project, skips only `bin` and `obj`, allows only the top-level `ToolHarness.cs`, matches case-insensitively, and has a positive control. It cannot see words built from parts, which its own file does (IN15-02). |
| `FakeAmounts` is correct | **Partly.** The constants match the totals the harness writes, the hash strip is sound, and the regex is right for plain numbers. But it misses the tool's own money format with a thousands comma (WR15-02), and the list leaves out other amounts the fake restore carries (IN15-01). |
| No new raw SQL reads in tests (D-80); protected folders untouched; no review ids, long dashes or secrets | Holds. The only raw SQL in the added lines is the 2 existing `UPDATE` total edits, now using the constants. No `SELECT`, `FromSql` or `SqlCommand` was added. The protected kit, `RunLog`, the guards and the rehearsal files show no diff. 0 em or en dashes in added lines. The 16-style review id search finds nothing. No paths, emails or connection strings were added. |

### Warnings

#### WR15-01: The "number taken at save" branch of Rule S has no fact, so deleting it keeps the suite green

**File:** `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:101-108`; `tests/Csps.LegacyMigration.Tests/RunAuditEntryTests.cs` (`PlantingOrder`); `tests/Csps.LegacyMigration.Tests/ImporterTests.cs:68`
**Issue:** Rule S must end the run at the closing order on every path. The code does that in three places. Two have facts: the pre-check skip (every `PlantingOrder` plant runs at `BeforeFirstSave`, so the planted order is always found by the pre-check) and a save (the tracer). The third place is the handler answering "number taken" for the closing order. That happens when another writer takes the number between the pre-check and the save. No fact reaches it. `ANumberTakenAtSaveIsSkippedAndTheRunGoesOn` uses a writer that returns "number taken", but with no closing entry, so `EndsRunAfterOrder` is never true there.
**Failure scenario:** A later edit drops the `EndsRunAfterOrder` check after the "number taken" answer, or moves it. Every test stays green. On a real run where the closing order's number is taken at save, the order step goes on and saves the next orders. They are saved after the point where the entry should have closed the run, with no entry for them, which is the exact state D-100 rules out.
**Fix:** Add a pure fact in `ImporterTests` with a writer that returns `OrderErrors.NumberTaken` for the closing id only, and a `ClosingEntry` built by `For` with a stop limit so that `EndsRunAfterOrder(closingId)` is true. Expect `StoppedEarly`, `skipped` of 1, and no write call for any later id:
```csharp
var written = new List<int>();
var counts = await OrderImporter.RunAsync(provider, plan.Orders, dryRun: false, progress, token, stopAfter: 2, closing: closing,
    writer: id => { written.Add(id); return id == closingId ? NumberTaken : Saved; });
counts.StoppedEarly.ShouldBeTrue();
written.ShouldNotContain(id => id > closingId);
```
Check it goes red when lines 104-107 are removed.

#### WR15-02: `FakeAmounts.HoldsWholeNumber` misses the tool's own money format, so `₱1,600.00` passes the check

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:44-51`; `tools/Csps.LegacyMigration/Reports/ReportFormat.cs:25`; `tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs:33-36`, `:261`; `tests/Csps.LegacyMigration.Tests/EndToEndTests.cs:415-418`
**Issue:** The check looks for `(?<![0-9.])1600(?![0-9])`. The tool formats money with `ReportFormat.Money`, which uses `N2` with a thousands comma: `₱1,600.00` and `₱1,700.00`. Neither text holds the digits `1600` or `1700` in a row, so a leak of either total in the tool's own format is not caught. The two amounts under 1,000 (550 and 250) and 55.25 are still caught, because `550.00` holds `550`. The plan's T-16-110 mitigation says the amounts are "checked as whole numbers in both places". That claim fails for the one format the tool would really use to print them. The new fact `EveryAmountTheHarnessWritesIsCaughtAsAWholeNumberAndIgnoredInsideAHashOrATime` tests only `amount=N` forms, so it cannot show the gap.
**Failure scenario:** A later change adds a total to the receipt or to a printed line through `ReportFormat.Money`. The receipt then holds `₱1,600.00`, a real order total in the production run. Both leak checks stay green.
**Fix:** Compare against the text with group commas removed, or look for the formatted form too:
```csharp
public static bool HoldsWholeNumber(string text, string number)
{
    var plain = GroupComma().Replace(text, string.Empty); // "1,600.00" -> "1600.00"
    return Regex.IsMatch(plain, "(?<![0-9.])" + Regex.Escape(number) + "(?![0-9])", RegexOptions.None, TimeSpan.FromSeconds(2));
}

[GeneratedRegex("(?<=[0-9]),(?=[0-9]{3})", RegexOptions.None, 2000)]
private static partial Regex GroupComma();
```
Add a case per amount to the fact using `ReportFormat.Money(amount)`, and check each is caught.

### Info

#### IN15-01: The amount list leaves out amounts the fake restore carries

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs:31-38`
**Issue:** `All` holds 1700, 1600, 550, 250 and 55.25. The fake restore also carries the payment 800 (also a balance), the company expense 120, the order expense 200, the discounts 100 and 50, the item prices 150 and 40, the balance 450 and the transfers 500 and 125.5. A leak of any of these, such as the company expense amount, passes both checks. Some are small numbers that also appear as counts or times, which is probably why they were left out, but 800, 120, 450 and 125.5 are distinctive.
**Fix:** Add the distinctive ones (800, 450, 120, 125.5, 200) with a short note on why the very small ones stay out, and extend the per-amount fact.

#### IN15-02: The source rule cannot see switch words built from parts

**File:** `tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs:363-411`
**Issue:** The rule matches the switch words line by line in source text. Its own file builds those words with `string.Concat` so that it does not trip itself. Any other test can do the same, or send `ALTER DATABASE ... SET READ_WRITE` through `ExecuteTestSqlAsync`, or call the kit by reflection, and the rule stays green. It also covers only this one test project. This is a guard against honest mistakes, not a wall, and the summary should say so.
**Fix:** State the limit in the rule's comment. Optionally also flag the text `ALTER DATABASE` and `READ_WRITE` in any test file except the harness.

#### IN15-03: The gap fact measures read start to read start, so it can pass with no gap

**File:** `tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs:258-271`; `tests/Csps.LegacyMigration.Tests/ToolHarness.cs` (`WaitForAgreementAsync`, `_readTimes.Add` before `ReadOnceAsync`)
**Issue:** `ReadTimes` are taken at the start of each read. The last two starts are apart by one full read (three views, each on a new unpooled connection) plus the gap. The fact asks for 300 ms against a 400 ms gap. On a slow CI container one read can take 300 ms on its own, so removing the gap could still pass.
**Fix:** Keep the end time of each read as well, and check the time from the end of the first agreeing read to the start of the second against the gap.

#### IN15-04: A stop-limit run whose closing order is skipped with nothing saved prints "after 0 orders, as asked" and exits 0

**File:** `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:149-156`; `tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs` (`EntryWasLost`)
**Issue:** `EntryWasLost` is true only when something was saved. If every order up to the closing one is already in the target and the closing one is skipped too, the run saves nothing, writes no entry and prints "The run stopped after 0 orders, as asked. Run import again to finish the rest." with exit 0. That is consistent (nothing saved, so no entry is owed), and the owner kept the stop wording (D-101). No fact pins it, so a later change to `EntryWasLost` could flip it either way unnoticed.
**Fix:** Add a fact that plants orders 1 and 2 and runs `--stop-after-orders 2`, expecting exit 0, the stop line with 0, no audit row and no new order.

#### IN15-05: The view-read error fact never shows real last views, and the line's label is wrong for other errors

**File:** `tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs:342-360`; `tests/Csps.LegacyMigration.Tests/ToolHarness.cs` (`WaitForAgreementAsync` catch, `ReadErrorLine`)
**Issue:** The fact is named "with the last views", but it arms the failure on the first read, so the line can only say `views=none`. The branch that prints `master=... own=... fresh=...` has no fact. The same catch also wraps `MakeReadOnlyAndPinAsync`, so a failed switch or pin open is shown as "Read-only flag read failed". And `NoteWaits` is skipped on this path, so the class summary's wait count leaves out a run that failed after some waits.
**Fix:** Arm the failure on the second read (after one lagging read) and check the line holds real views and `waits=1`. Label the line by what failed ("switch failed" or "read failed"), and call `NoteWaits` in the catch.

#### IN15-06: The armed switch-back failure skips the real switch back, and two doc claims overstate the stop limit

**File:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs` (`SwitchBackAsync`); `tools/Csps.LegacyMigration/Importing/OrderImporter.cs:44`, `:83-87`, `:96`
**Issue:** `SwitchBackAsync` throws the armed failure before it calls `SwitchRestoreWritableAsync`, so the restore stays read-only and pinned, and a real failure inside the switch back is never exercised. The fact then opens a second harness to show the next test still works, which covers the state but not the real path. Separately, the `stopAfter` doc says the run "stops cleanly after this many orders were saved". The dry run never checks the limit (`imported++; continue` at `:83-87`), and on a real run with a closing entry `imported >= limit` is only a fallback, because `EndsRunAfterOrder` fires first.
**Fix:** Arm the failure inside `SwitchRestoreWritableAsync` after the real switch is sent, or record the limit in the harness comment. Reword the doc: "Stops at the closing order of a stop-limit run. Without a closing entry, stops after this many orders were saved. The dry run ignores it."

---

_Wave 13 (16-30) reviewed: 2026-12-22T07:09:30-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 13 outcomes (16-30, orchestrator, 2026-12-22)

| Finding | Outcome |
|---|---|
| WR15-01 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| WR15-02 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| IN15-01 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| IN15-02 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| IN15-03 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| IN15-04 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| IN15-05 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |
| IN15-06 | Deferred to the post-rehearsal follow-up (D-108): a test-only gap, the import's behavior is correct. Listed in deferred-items.md. |

Owner rulings: D-108 and D-109.

## Wave 14 review (16-31)

*Created: 2026-12-22T08:00:36-06:00 · Updated: 2026-12-22T08:00:36-06:00*

**Reviewed:** 2026-12-22
**Depth:** standard, with extra depth on the focus points (CR14-01 portability and the new source rule, the reset's refusals and their facts, D-104 in the restore script, D-103, the Enter prompt scanner, the N1 to N8 wording against the code and docs)
**Plans:** 16-31 (the Wave 12 review fixes for 16-29: CR14-01, WR14-01 to WR14-03, IN14-01 to IN14-07, under D-102 to D-107).
**Files Reviewed:** the 10 files of `git diff --name-only 26831926 fe997e64 -- src tools tests docs`: `BootstrapTargetGuard`, `RehearsalDatabase`, `Invoke-LegacyRehearsal.ps1`, `Restore-LegacyReceipt.ps1`, `bootstrap-manager.md`, `legacy-rehearsal.md`, `RehearsalDatabaseTests`, `PortableTestAddressTests`, `RehearsalScriptTests` and `LegacyDocsTests`. To trace behavior I also read `CspsDbContextOptions` (no retry strategy), `tools/Csps.BootstrapManager/Program.cs`, `BootstrapManagerHandler`, `BootstrapManagerCommandValidator`, `UserAccounts.CreateAsync` and `Require` (for the N5 claim), `.github/workflows/ci.yml`, every test file that names LocalDB, the plan, the summary and D-89 to D-109. I did not build or run anything, I did not open a database, and I did not read `_local/`.
**Findings:** 0 Critical, 1 Warning, 5 Info (16-31 only). No necessity finding: the reset's attached-file and failover-partner refusals are a deliberate second layer behind `TargetGuard` (defense in depth), and every new guard in the restore script defends a state the engine can really be in.

### Summary

**No blocker.** Every finding of the 16-29 review is fixed as ruled. The reset facts no longer name LocalDB. The reset refuses an attached file or a failover partner before it opens anything. The refusal facts now check the fixed refusal message, so a broken guard makes them fail. The restore reads both flags first and never unlocks the copy. git status runs with `--no-optional-locks`. N1 to N8 match the plan word for word. The Linux proof of CR14-01 still waits for the CI run (D-107); nothing in the code argues against it.

The one warning is about the new source rule. It looks only for the literal text `<SqlException>`. The file it was written for already expects a connection error in a form the rule cannot see (WR16-01). The five notes are gaps in the guard facts and in the error text. None of them changes what the practice import does.

**Each focus point.**

| Focus point | Verdict |
|---|---|
| CR14-01: no LocalDB address left in a test that expects a connection error | Holds for the code. `UnreachableServer` is `tcp:db.invalid.example,1433` (`RehearsalDatabaseTests.cs:27`). The file holds no `localdb` text in any letter case. The dummy source in `SeamsAt` uses the same constant. The shape fact pins the `tcp:` prefix, the `.example` host, the 1-second timeout and the seams. `CspsDbContextOptions` sets no retry strategy, so a failed connect surfaces at once, raw or wrapped once by EF. |
| CR14-01: the source rule has no blind spots | **Partly.** The rule reads every `.cs` file under `tests/` outside `bin` and `obj`, ignores letter case for `localdb`, has a positive control, and never matches itself. But it sees only the literal `<SqlException>`, and the file it guards already uses a form it cannot see (WR16-01). |
| The refusal facts fail if the guard breaks | Holds. `ShouldBeRefusedAsync` (`RehearsalDatabaseTests.cs:362-367`) requires the exact message "The database is not one the rehearsal may drop.". If any one check is removed, the reset goes on to connect to the reserved address and fails with a different message, so the fact goes red. The letter-case fact requires "not the refusal" and "a `SqlException` in the chain", so it still tells "passed the checks" apart from "refused", whether EF wraps the error or not. |
| Attached file and failover partner refused before any connection | Holds. Both checks sit in the one refusal (`RehearsalDatabase.cs:63-64`), before `CspsDbContextOptions.Configure`, `ClearAllPools` and `EnsureDeletedAsync`. `SqlConnectionStringBuilder` returns an empty string, never null, for an unset key, and maps the synonyms (`Initial File Name`, `Extended Properties`) to `AttachDBFilename`. The theory uses `Failover Partner`, the builder's real key, on a reserved name. The summary and the `<exception>` doc name exactly what is checked. |
| D-104 in `Restore-LegacyReceipt.ps1` | Holds. `Set-RestoreReadOnly` (`:145-181`) sets both flags to `$false` (strict mode), reads `is_read_only` and `is_auto_close_on` for the fixed name through a reader disposed in `finally`, returns N1 with no statement when both are on, sends AUTO_CLOSE OFF only when it is on, returns N2 from that statement's catch, then sends READ_ONLY with no catch, so a READ_ONLY failure still reaches the restore path's catch and its existing sentence. No READ_WRITE anywhere. Every other call is assigned or voided, so the only output is the returned sentence. All three statements name only `CSPS_Legacy_Restore`. |
| D-104 exit codes | Holds. `Stop-Script` writes to the error stream and exits 1 (`:94-97`). On the `-MakeReadOnly` path it runs inside `try`/`finally`, so the connection is still disposed, and it comes before "CSPS_Legacy_Restore is now read-only.". On the restore path `$autoCloseProblem` is preset to `$null`, assigned inside the existing try, and stopped on after the receipt is written and before the read-only problem check. The success paths still exit 0. The `{error}` text is PowerShell's wrapper, not the bare SQL message (IN16-03). |
| D-103: `--no-optional-locks` | Holds. `Invoke-GitRead @('--no-optional-locks', 'status', '--porcelain')` puts the flag before the subcommand, where git expects it (`Invoke-LegacyRehearsal.ps1:130`). An old git without the flag fails soft to "Commit: unknown". The git fact still pins exactly five lines, and the help fact pins N4 with the wrapping collapsed. |
| Enter prompt scanner | Holds for the script as it is: nothing but the work folder line and the preflight line changes state before the prompt, and the folder line comes before `Read-ManagerFile`, whose file lives in that folder. The scanner has holes: exact letter case, no aliases or .NET calls, and one shape of function that hides top-level lines (IN16-01). |
| N1 to N8 verbatim; docs match the code | Holds. N1 and N2 match the script, N3 the help (wrapped), N4 the help (wrapped), N5 to N7 `bootstrap-manager.md`, N8 `legacy-rehearsal.md`. N5 is true: the validator, the handler and `UserAccounts.Require` print only fixed text or Identity error codes, and the success line prints the email. N3 sits one line before the end of its paragraph and no fact pins it (IN16-05). |
| No review ids, no long dashes, no secrets, protected folders untouched | Holds. The added lines in `src`, `tools`, `tests` and `docs` hold 0 review ids and 0 em or en dashes. No password, connection string, email or local path was added. The diff of `Program.cs`, `Importing`, `Guards`, `RunLog.cs`, `ToolHarness.cs` and the five protected shared folders is empty. The `IN-07` id is gone from `BootstrapTargetGuard`. |

### Warnings

#### WR16-01: The portable-address rule sees only the literal `<SqlException>`, so a test that expects a connection error in any other form can still name LocalDB

**File:** `tests/Csps.ArchitectureTests/PortableTestAddressTests.cs:13`, `:40-41`; `tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs:111`, `:240-243`
**Issue:** The plan's truth is that "no test file under tests/ that expects a SqlException holds a LocalDB address, and a source rule fails if one does". The rule checks only for the text `<SqlException>`. It does not see `is SqlException`, `catch (SqlException ...)`, `as SqlException`, `typeof(SqlException)` or a fully named `Microsoft.Data.SqlClient.SqlException`. The file the rule was written for already uses one of these: `TheDataSourceIsComparedIgnoringLetterCase` now expects the connection error through `Should.ThrowAsync<Exception>` and `error is SqlException` (lines 240-243). The file is caught today only because `TheUnreachableServerCannotBeOpened` (line 111) still holds the literal token. The summary itself found that EF wraps a failed connect in an `InvalidOperationException`, so `ThrowAsync<InvalidOperationException>` is a natural way to expect it through EF, and the rule cannot see that either. The class summary says more than the rule checks: "a test that expects a connection to fail must aim at an address that fails the same way on the Linux CI".
**Failure scenario:** A later fact copies the letter-case pattern into a file without a literal `<SqlException>` and aims it at `(localdb)\...`. The rule stays green on Windows. On ubuntu the SQL client throws `PlatformNotSupportedException`, the chain holds no `SqlException`, and the CI run goes red, which is exactly what CR14-01 was.
**Fix:** Match the type name as a word, built from parts so the rule file never matches itself. I checked that this stays green today: no test file outside `bin` and `obj` names both `SqlException` (as a word) and LocalDB.
```csharp
private static readonly Regex ExpectToken = new(@"\bSql" + @"Exception\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

private static bool IsOffender(string text) =>
    ExpectToken.IsMatch(text) && text.Contains("localdb", StringComparison.OrdinalIgnoreCase);
```
Add theory rows for `error is {expect}` and `catch ({expect} e)` with a LocalDB address (both offenders). Say plainly in the class summary that the rule cannot see an expectation that never names the type, such as an EF-wrapped `InvalidOperationException`, so it guards against honest mistakes and does not replace the CI run.

### Info

#### IN16-01: The Enter prompt scanner matches exact letter case only and misses aliases, .NET calls and one shape of function

**File:** `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs:37-51`, `:637-666` (`StateChangesBeforeThePrompt`), `:430`
**Issue:** The scanner holds the line for T-16-116, and it is correct for the script as it is. It has these holes:
- It compares tokens with `StringComparison.Ordinal`, but PowerShell names ignore letter case. `new-item`, `copy-item` or `SqlLocalDB start` before the prompt passes. The existing bans at line 430 (`Remove-Item`, `Set-Content`, `Out-File`, `Add-Content`) are also case-sensitive.
- It has no token for aliases (`mkdir`, `md`, `ni`, `cp`, `copy`, `mv`) or for .NET calls (`[System.IO.Directory]::CreateDirectory`, `[System.IO.File]::Copy`, `::Move`, `::Delete`, `::AppendAllText`, `[System.Diagnostics.Process]::Start`). The `New-Item` pin at line 434 does not see these either.
- It treats a column-0 `function ` line as the start of a body and stays in it until a line that is exactly `}` (line 648). A one-line function (`function Get-X { 1 }`), or a body that closes with `} # ...` or with trailing spaces, makes it skip top-level lines until the next column-0 `}`. Any call in those lines is not seen.
**Fix:** Compare with `StringComparison.OrdinalIgnoreCase`, in this scanner and in the line 430 bans. Add the aliases as whole words, and add `]::CreateDirectory`, `]::Copy(`, `]::Move(`, `]::Delete(`, `]::AppendAllText` and `Process]::Start`. End a body on a line where `TrimEnd()` is `}`, and do not enter a body when the `function` line also closes it. Add theory rows for `mkdir x`, `new-item x` and a one-line function followed by `Invoke-Tool`.

#### IN16-02: The D-104 fact does not check that the auto close failure returns, or that the two stops are guarded

**File:** `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs:492-515`, `:518-533`; `tools/scripts/Restore-LegacyReceipt.ps1:171-173`, `:240-242`, `:438-440`
**Issue:** The fact counts the N2 parts on any code line (line 514). If the catch were changed to `Write-Warning "The auto close setting ..."` with no `return`, the fact stays green. The function would then go on to send READ_ONLY with auto close still on, the very state D-97 avoids, and the caller would print "CSPS_Legacy_Restore is now read-only." with exit 0. The fact also pins neither `return $null` at the end nor the `if ($null -ne $autoCloseProblem) {` line above each `Stop-Script $autoCloseProblem`. An unguarded stop would end every `-MakeReadOnly` run with exit 1.
**Fix:** Pin the catch body. The line after the guarded block's `catch {` must start with `return "` and hold the N2 parts in order. Also require `if ($null -ne $autoCloseProblem) {` directly above each of the two `Stop-Script $autoCloseProblem` lines.

#### IN16-03: N2's `{error}` and the existing read-only failure line print PowerShell's wrapper, not the SQL Server message

**File:** `tools/scripts/Restore-LegacyReceipt.ps1:172`, `:382`, `:88`
**Issue:** The N2 row says `{error}` is "the SQL Server message, as the existing read-only failure line does". With `$ErrorActionPreference = 'Stop'` (line 88), a .NET method that throws reaches `catch` as a `MethodInvocationException`. So `$_.Exception.Message` reads `Exception calling "ExecuteNonQuery" with "0" argument(s): "<SQL Server message>"`. N2 then prints `... so it was not marked read-only: Exception calling "ExecuteNonQuery" with "0" argument(s): "..." Run the script ...`. The existing line at 382 does the same, so the two are consistent, but neither prints what the row describes.
**Fix:** Use `$_.Exception.GetBaseException().Message` in both places. The approved wording stays the same; only the filled-in error text gets shorter. This changes what the owner sees, so ask first: "(a) show only the SQL Server message in both error lines (recommended: shorter and matches the approved row); (b) keep the PowerShell wrapper text."

#### IN16-04: N1 on the restore path gives advice that cannot work there

**File:** `tools/scripts/Restore-LegacyReceipt.ps1:161-163`, `:379`, `:438-440`
**Issue:** On the restore path, the copy was just restored with `-Replace -MakeReadOnly`. If N1 appears there, the backup itself carries read-only with auto close on, because RESTORE keeps both flags from the backup. "Restore it again from the backup with -Replace and -MakeReadOnly." then gives the same result every time. The plan says the legacy backup comes from a writable database, so this path should never be met, and the owner approved N1 on both paths (D-105).
**Fix:** No code change recommended. Add a line to the 16-22 handoff: N1 right after a fresh restore means the backup itself is read-only, so stop and ask, and do not restore again.

#### IN16-05: N3 is not pinned by any fact and sits one line before the end of its paragraph

**File:** `tools/scripts/Restore-LegacyReceipt.ps1:51-53`; `tests/Csps.ArchitectureTests/RehearsalScriptTests.cs` (no N3 check)
**Issue:** N4 has a help fact (`GitHelpSentence`), but N3 has none, so the approved help text can drift unnoticed. The plan placed N3 at "the end of the `-MakeReadOnly` paragraph". It sits before "A later restore with -Replace needs the switch again.". The words are verbatim, and the placement does not change their meaning.
**Fix:** Add a check like the git help check: collapse the help block's whitespace and require the N3 text, case-sensitive. Moving the line is optional.

---

_Wave 14 (16-31) reviewed: 2026-12-22T08:00:36-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 14 outcomes (16-31, orchestrator, 2026-12-22)

| Finding | Outcome |
|---|---|
| WR16-01 | Deferred to the follow-up (D-110): the source rule matches `\bSqlException\b`, built from parts. |
| IN16-01 | Deferred to the follow-up (D-110): the Enter-prompt scanner ignores letter case and covers aliases and .NET calls. |
| IN16-02 | Deferred to the follow-up (D-110): pin that the auto close catch returns N2 and the guard above each stop. |
| IN16-03 | Deferred to the follow-up; owner ruling D-111: show only the database message. |
| IN16-04 | Accepted with a note in the 16-22 handoff (D-110). |
| IN16-05 | Deferred to the follow-up (D-110): a fact pins N3 and it moves to the end of its paragraph. |

Owner rulings: D-110 and D-111.

## Wave 15 review (16-32)

*Created: 2026-12-22T12:34:41-06:00 · Updated: 2026-12-22T12:34:41-06:00*

**Reviewed:** 2026-12-22
**Depth:** standard, with extra depth on the six focus points (bypass paths of `gate result`, what the legacy job lacks, ci-classify with many or repeated check runs, Actions security, docs against the yml, whether the tests pin the behavior)
**Plans:** 16-32 (the legacy test projects in their own CI job, under 16 D-116 to D-120).
**Files Reviewed:** the 8 files of `git diff 86c194df..4803fe02`: `.github/workflows/ci.yml`, `tests/Csps.ArchitectureTests/CiWorkflowTests.cs`, `web/scripts/ci-classify.mjs`, `web/scripts/ci-classify.test.ts`, `web/scripts/merge-gate.test.ts`, `docs/operations/ci.md`, `docs/operations/branch-rules.md` and `docs/development.md`. To trace behavior I also read `web/scripts/merge-gate.mjs` (the check and ship-note rules), `weekly.yml`, `Directory.Build.props`, `tests/Csps.Testing/SqlServerInstance.cs`, the csproj files of the three legacy test projects, `Csps.Legacy.Testing` and `Csps.Server`, and every repository file read in the legacy tests. I read the check runs on six recent PR head commits through `gh api` (read only) to see how GitHub lists repeated runs. I did not build or run anything, and I changed nothing on GitHub.
**Findings:** 0 Critical, 2 Warning, 3 Info. No necessity finding: every new guard covers a state CI can really reach.

### Summary

**No blocker.** As written, `gate result` cannot pass while the legacy tests failed or never ran. A full run needs `success` from both jobs. Docs and package runs need the legacy job to be `skipped`, and the job can only be skipped in those modes. A classify failure leaves `MODE` empty and fails. A cancelled run still reaches the `always()` result job and fails. The legacy job lacks nothing the gate gave these tests.

The first warning is a regression in the package proof. `legacy tests` has one fixed name in every mode, so a cancelled or skipped `legacy tests` from another CI run on the same head commit blocks the proof. Main then runs the full suite again. The live check runs on PR #49's head show this pattern already: two CI check suites, one cancelled. The gate never had this problem, because its name carries the mode (WR17-01). The second warning is about the facts. They pin what must be present but not what must be absent. A single added line (`continue-on-error`, a step `if:`, or one extra pass case) would let `gate result` pass with the legacy tests failed or skipped, and every fact would stay green (WR17-02).

**Each focus point.**

| Focus point | Verdict |
|---|---|
| 1. A path where `gate result` passes while the legacy tests failed or never ran | **Holds for the yml as it is.** Classify fails: gate and legacy are skipped, `MODE` is empty, and `:skipped:skipped` hits `*)` and exits 1. Workflow cancelled: the `always()` job runs and sees `cancelled`, so it fails. Legacy timeout or failure in full mode: `full:success:failure` or `full:success:cancelled` fails. `docs:success:success` cannot happen, because the job's `if:` allows full mode only. The weekly `workflow_call` gets `full` (event `schedule`), so the job runs there too. The open holes need an edit, and no fact catches that edit (WR17-02). |
| 2. Does the legacy job lack anything the tests need? | **Holds.** The tests read only tracked files from the repository root: `tools/**/*.cs`, `tests/**/*.cs` (bin and obj skipped), `.planning/LEGACY-SCHEMA.md`, `.planning/LEGACY-MAPPING.md` (both tracked), `.gitignore` and the docs. A shallow checkout has all of them. No test starts a process, calls git or uses a dotnet tool. `Csps.Server.csproj` has no npm or web build target, and `Csps.Testing` copies a stub web root. In the gate, these tests ran before `5 test secrets`, so they never had the dev secrets or the HTTPS certificate. `SqlServerInstance` reads `CSPS_TEST_SQL`, which is set at job level, and Testcontainers uses the runner's Docker. `TreatWarningsAsErrors` and `RestoreLockedMode` (when `CI=true`) come from `Directory.Build.props`, so they apply to the per-project builds. |
| 3. ci-classify with many check runs, reruns, or a run still in progress | **Partly.** A run still in progress or queued, and a success next to a failure, are all unproven and tested. One page of 100 runs is read, and anything past it falls back to `full`, which is safe. But GitHub's default listing returns one run per name **per check suite**, so every CI run on the head commit adds its own `legacy tests` run. A cancelled or skipped one blocks the proof (WR17-01). |
| 4. Actions security | **Holds.** The job grants `contents: read` only, the top level stays `permissions: {}`, and checkout sets `persist-credentials: false`. The three `uses:` lines are the gate's SHA pins, and a fact compares them. No `${{ }}` appears in a legacy run block. The result step gets job results through env only. No secret is used. Cache: a PR run writes only to its own PR scope, and only push runs on main write to the main scope, as before. The shared cache key has a side effect, but it is not a security problem (IN17-01). |
| 5. Docs and yml agree | **Holds.** ci.md (the `legacy tests` intro and its six step rows, the time limit line, the permissions line, the `report` row, "Pushes to main", the workflows table), branch-rules.md and development.md all match the yml: needs `classify` only, full mode only, 60 and 120 minutes, the env values, the shallow checkout row, stops at the first failure (default `bash -e`), and the three-way rule. |
| 6. Do the tests pin the behavior? | **Partly.** The exact `needs`, env, case subject, run bodies, step names, pins and cache inputs are pinned. Nothing forbids `continue-on-error`, a step-level `if:` or `shell:` in the legacy job, or an extra pass case in the result script (WR17-02). The merge-gate ship-note parent rule has no `legacy tests` case (IN17-02). |

### Warnings

#### WR17-01: A cancelled or skipped `legacy tests` run from another CI run on the same head commit blocks the package proof, so main reruns the whole heavy suite

**File:** `web/scripts/ci-classify.mjs:196-205`; `.github/workflows/ci.yml:337-340`, `:387`
**Issue:** `findProvenTree` requires every check run named `legacy tests` on the PR head to be completed with success. GitHub's check-run listing (default `filter=latest`) keeps one run per name per check suite, and each CI workflow run is its own check suite. I confirmed this on PR #49's head `6b551a54`: it lists `classify` twice (success in suite `...271300`, cancelled in suite `...247853`) and `gate result` twice. The gate was safe from this by design. In the cancelled suite, its check run is named `gate (${{ needs.classify.outputs.mode }})`, not `gate (full)`, and a draft run reports `gate (fast)`. The comment at ci.yml:387 says ci-classify relies on that. `legacy tests` is a fixed name in every mode. So any second CI run on the same head leaves a `legacy tests` run that is `cancelled` or `skipped`. That happens with a superseded run (the concurrency cancel), with a draft run before `ready_for_review` on the same commit, and with a close and reopen. Each case makes the head unprovable for good. The new test row "a skipped legacy tests run" (ci-classify.test.ts) pins the per-run rule, but no row covers two suites.
**Failure scenario:** The owner opens PR #50 as a draft, then marks it ready with no new push. The head now has `legacy tests: skipped` (draft run) and `legacy tests: success` (full run). After the merge, the push to main logs "the legacy tests run on the pull request head did not succeed, so the full gate runs". It then runs the whole suite again: about 110 gate minutes plus the legacy job, and the deploy package waits for it. This fails toward `full`, so it is safe, but it undoes the package-mode saving for a common flow. D-117 meant to keep that saving for a tree that passed everything.
**Fix:** Pair the legacy run with the gate run of the same check suite (the check-run object carries `check_suite.id`). Ignore legacy runs from suites that have no `gate (full)` run. This still meets D-117: the head needs a green `gate (full)` and a green `legacy tests`, from the same CI run.
```js
const suiteOf = (run) => (isRecord(run) && isRecord(run.check_suite) ? run.check_suite.id : undefined);
const passed = (run) => isRecord(run) && run.status === 'completed' && run.conclusion === 'success';

const gateRuns = runs.filter((run) => isRecord(run) && run.name === GATE_CHECK);
if (gateRuns.length === 0) return unproven(`the pull request head has no ${GATE_CHECK} run`);
if (!gateRuns.every(passed)) return unproven(`the ${GATE_CHECK} run on the pull request head did not succeed`);
const suites = new Set(gateRuns.map(suiteOf));
if (suites.has(undefined)) return unproven('a check run has no check suite id');
const legacyRuns = runs.filter((run) => isRecord(run) && run.name === LEGACY_CHECK && suites.has(suiteOf(run)));
if (legacyRuns.length === 0) return unproven(`the pull request head has no ${LEGACY_CHECK} run`);
if (!legacyRuns.every(passed)) return unproven(`the ${LEGACY_CHECK} run on the pull request head did not succeed`);
```
Add test rows: a green gate and a green legacy run in suite A, plus a cancelled legacy run in suite B, is proven; a green legacy run only in a suite with no `gate (full)` is unproven; a run with no suite id is unproven. The reason wording does not change. The pairing rule is a behavior change in the proof, so confirm it with the owner as a reading of D-117.

#### WR17-02: The facts pin what must be present but not what must be absent, so a one-line edit lets `gate result` pass while the legacy tests failed or did not run

**File:** `tests/Csps.ArchitectureTests/CiWorkflowTests.cs` (`LegacyJobRunsOnlyInFullModeBesideTheGate`, `LegacyJobRunsTheThreeLegacyProjectsInOrder`, `GateResultJobIsTheRequiredCheck`); `.github/workflows/ci.yml:337-381`, `:401-410`
**Issue:** T-16-120 is the plan's high-severity threat, and it names these facts as its mitigation. They use `ShouldContain` on lines and exact run bodies, so they pass when a line is added. Any of these additions keeps every fact green and lets the required check pass:
- `continue-on-error: true` on the `3 legacy tests` step. The step's failure becomes a success, so the job reports `success`. Set on the job, it also lets the run pass when the job fails. No fact in the repository mentions `continue-on-error` (I searched `.github/workflows` and `tests/Csps.ArchitectureTests`).
- A step-level `if:` on `3 legacy tests`, for example `if: github.event_name == 'push'`. The step is skipped, the job reports `success`, and no test ran.
- `shell: bash {0}` on that step. That shell has no `-e`, so only the last `dotnet test` decides the exit code, and a LegacyFitCheck or Legacy.Shared failure is lost.
- An extra pass case in the result script, such as a new `full:success:*)` line above `*)`. The fact checks that the pass line is present and that `fast:` is absent, but not that it is the only pass case.
**Fix:** Pin what must be absent as well:
```csharp
[Fact]
public void LegacyResultCannotBeMaskedOrSkipped()
{
    WorkflowText.Lines(CiPath).ShouldNotContain(
        line => line.TrimStart().StartsWith("continue-on-error", StringComparison.Ordinal),
        "A masked failure would let gate result pass while a job failed (16 D-116).");

    var testStep = JobStep(JobById("legacy"), "3 legacy tests").Select(line => line.Trim()).ToList();
    testStep.ShouldNotContain(line => line.StartsWith("if:", StringComparison.Ordinal) || line.StartsWith("shell:", StringComparison.Ordinal),
        "The legacy tests step always runs, with the default bash -e shell.");

    var script = WorkflowText.RunBlocks(WorkflowText.Steps(JobById("result").Lines).Single()).Single();
    script.Split('\n').Count(line => line.TrimEnd().EndsWith(')', StringComparison.Ordinal) && !line.Contains("\"", StringComparison.Ordinal))
        .ShouldBe(2, "Exactly one pass case and the catch-all.");
}
```
Or pin the whole case block with `ShouldBe`, as `IntegrationTestsRunTheInfrastructureAndServerProjects` already does for its run body.

### Info

#### IN17-01: The shared NuGet cache key lets the legacy job save first, so the cache no longer holds the gate's runtime packs and local tools

**File:** `.github/workflows/ci.yml:360-366`, `:104-107`, `:297-300`; plan T-16-127
**Issue:** T-16-127 accepts the shared key because "the cache content is the same". It is not the same. The gate also runs `dotnet tool restore`, and `7 package publish` restores the win-x64 runtime packs (the ci.yml:299 comment says the solution restore has none). Both go into `~/.nuget/packages`. The legacy job ends in about 30 minutes and the gate in about 110. When the key misses, the legacy job saves first, without those packages. The gate's later save is then refused because the key exists. So for that whole lock-file era, every gate run downloads the runtime packs and tools again. This hits PRs that change lock files, and the main scope whenever a push to main runs in full mode (more often because of WR17-01). The cost is some seconds per run and one more dependency on nuget.org, on a job near its limit. It is not a correctness or security issue: locked mode checks every package hash.
**Fix:** Give the legacy job its own key, and let it fall back to the gate's fuller cache: `key: nuget-legacy-${{ runner.os }}-${{ hashFiles('**/packages.lock.json') }}` with `restore-keys` `nuget-legacy-${{ runner.os }}-` then `nuget-${{ runner.os }}-`. The gate's restore key `nuget-${{ runner.os }}-` does not match the legacy prefix. Change `LegacyJobUsesTheGatePinsAndCache` to compare the pin and path only. Or restore-only in the legacy job, but `actions/cache/restore` is a new action path and needs the owner.

#### IN17-02: The merge-gate characterization tests do not cover the ship-note parent rule

**File:** `web/scripts/merge-gate.test.ts:368-380` (ship-note block); `web/scripts/merge-gate.mjs:328-351`
**Issue:** The new tests pin the head-commit rule for `legacy tests`. The ship-note path reads the parent commit's checks instead (`parentReasons`), and no test feeds it a parent with `gate (full)` success and `legacy tests` failed, cancelled or in progress. The code refuses all three today (any status other than completed is refused, and so is any conclusion outside `success`, `skipped` and `neutral`), so this is a gap in the tests only.
**Fix:** Add three rows to the ship-note block: `parentChecks: [run('gate (full)'), run('legacy tests', 'failure')]`, the same with `'cancelled'`, and one with `status: 'in_progress'`. Each is refused with the existing ship-note reason form.

#### IN17-03: `OnlyTheGateJobHasAGateCheckName` throws on any non-gate job with a second `name:` line

**File:** `tests/Csps.ArchitectureTests/CiWorkflowTests.cs` (`OnlyTheGateJobHasAGateCheckName`, the `.Single(line => line.StartsWith("name: "))` over every trimmed job line)
**Issue:** The fact takes the one trimmed line that starts with `name: ` anywhere in the job. Step names are safe, because they start with `- name:`. But a `with:` block such as `upload-artifact`'s `name: some-report` (the gate already has two) would make `.Single` throw "Sequence contains more than one matching element" in a later non-gate job. The message would not say what rule broke.
**Fix:** Read the job's own `name:` only: the first line at the job's key indent (for example, the first line of `job.Lines` that starts with `name: ` before `steps:`), or a helper in `WorkflowText` that returns a top-level job key.

---

_Wave 15 (16-32) reviewed: 2026-12-22T12:34:41-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Wave 15 outcomes (owner, 2026-12-22)

| ID | Outcome |
|---|---|
| WR17-01 | Fix now in plan 16-33 (D-121): match the legacy tests run to the green gate (full) run by check suite. |
| WR17-02 | Fix now in plan 16-33 (D-121): facts forbid the bypass edits and pin the result case block. |
| IN17-01 | Deferred to the post-rehearsal follow-up (D-121): give the legacy job its own NuGet cache key. |
| IN17-02 | Deferred to the post-rehearsal follow-up (D-121): merge-gate tests for the ship-note parent rule with a failed, cancelled or running legacy tests check. |
| IN17-03 | Deferred to the post-rehearsal follow-up (D-121): make OnlyTheGateJobHasAGateCheckName robust to a second name line. |
| W7 wording | Accepted by the owner (D-122). |

## Wave 16 review (16-33, coordinator, 2026-12-22)

Scope: `web/scripts/ci-classify.mjs`, `ci-classify.test.ts`, `CiWorkflowTests.cs` (diff 7fd499db..merge). The check suite grouping fails toward full mode for a missing or bad suite id, ignores other CI runs on the same head, and requires every gate (full) and legacy tests run inside the matching suite to be completed and successful. The four new facts were each seen red against a temporary ci.yml edit. No findings. Post-merge: build 0 warnings, architecture tests 798/798, script tests 381/381, lint clean.

| ID | Outcome |
|---|---|
| (none) | No findings. The guide sentence that the two checks must come from one CI run is new wording; asked of the owner with the push. |

## Wave 19 review (16-34 to 16-36 and the 16-23 record)

*Created: 2026-12-23T01:36:31-06:00 · Updated: 2026-12-23T01:36:31-06:00*

**Depth:** standard. **Diff:** `0d2c0691..HEAD` over src, tools, tests, docs, web and .github. **Findings:** 0 Critical, 4 Warning, 9 Info. The reviewer ran no build, test, database or script.

### Warnings

- **WR18-01** (`ToolHarness.cs`, `FakeAmounts`): taking out thousands commas also joins comma lists, so `250,800` or `(2,550.00)` hides 250, 800 and 550, which the old check caught. Fix: search the original text and the text without commas.
- **WR18-02** (`DryRunReceiptTests.cs`, `FakeAmounts`): the receipt holds a test database name with a hyphenated guid. A guid part such as `-a200-` can match a short amount, in about 0.85% of runs (0.2% before). Fix: take guids out before the search.
- **WR18-03** (`Invoke-LegacyRehearsal.ps1`, `Read-ManagerFile`): the comment says the rules are the command's, but the length limits (name 100, email 256) are missing. A too long value would stop the run only after the database was dropped. Fix: check the lengths too.
- **WR18-04** (`docs/audit-exceptions.json`): the renewed reasons contradict themselves and keep older wrong facts (the installed jsx-a11y plugin, the ESLint range, where glob comes from). Fix: rewrite each from the lock file.

### Info

- **IN18-01:** the auto close fact cannot fail in CI, where new databases have the setting off. Turn it on first in the test.
- **IN18-02:** the first `ShouldBeWritableAsync` call cannot fail, because the armed loss already made the restore writable. The second one is real.
- **IN18-03:** no fact covers the "switch failed" label on a repeated switch, and the class remarks still say the databases close themselves.
- **IN18-04:** the script's punctuation pattern is not pinned, one order check passes when its text is missing, and `-notmatch` ignores letter case.
- **IN18-05:** the name rule accepts `'Carmen'` and a curly quote at the end, refuses `Carmen "Baby"`, and `bootstrap-manager.md` does not mention the new refusals.
- **IN18-06:** on a timeout or a dropped link, `GetBaseException()` can show the Windows text under the database's message, which is not what D-111 asks. Fix: take the first SQL exception in the chain.
- **IN18-07:** the Enter prompt scanner misses a one-line function with a comment after it, a quoted `'sqllocaldb'`, and a few more short names.
- **IN18-08:** the live dry run record shows masked forms that were not pasted, does not say that the use of the app login was not confirmed, and lacks the `Encrypt` value.
- **IN18-09:** the "every test project runs" fact passes with a filter, `--list-tests` or a step-level `if:` on the unit tests.

**Holds:** the armed failures and read times, the wait counts, the shared counters, the importer facts, every call order of the auto close step, ordinary addresses and names, the CI step and cache key, the audit dates and the checklist. The dry run record holds no live detail.

## Wave 19 outcomes (orchestrator, 2026-12-23)

| Finding | Outcome |
|---|---|
| WR18-01 to WR18-04 | Fixed in 16-37. |
| IN18-01 to IN18-04, IN18-06, IN18-07, IN18-09 | Fixed in 16-37. |
| IN18-05 | Fixed (16 D-134): single and curly quotation marks at the end are refused. A quoted nickname at the end stays refused. |
| IN18-08 | Record corrected. The login and the `Encrypt` value are owner question P16-BL-03. |

## Wave 19 fixes (16-37, orchestrator, 2026-12-23)

These checks ran after the fixes:

- `Csps.LegacyMigration.Tests`: 779 passed, 0 failed, 0 skipped. `Csps.ArchitectureTests`: 841 passed.
- Build with `-warnaserror`: 0 warnings. Format check clean. Coverage gate passed (Domain 100%, Application 97.6%).
- Both script functions were tried alone in Windows PowerShell with made-up values.

These fixes have had no second review.

## Wave 20 review (16-37, 16-38 and the wave 19 fixes)

*Created: 2026-12-23T09:43:16-06:00 · Updated: 2026-12-23T09:43:16-06:00*

**Diff:** `d164c165..HEAD` over src, tools, tests and docs. **Findings:** 0 Critical, 2 Warning, 6 Info. The reviewer ran no build, test or database. No changed value in a field named by D-132 can give a pass. The wave 19 findings are fixed, two of them only partly (IN18-07, IN18-09), which IN19 and WR19 below finish.

| Finding | Outcome |
|---|---|
| WR19-01: discount amounts were not compared row by row, so two amounts could be swapped in one order | Fixed (16 D-137) |
| WR19-02: the script scanner missed `sqllocaldb.exe` and a command after `return` | Fixed |
| IN19-01: a text change could hide the reason "values are on other rows" | Fixed |
| IN19-02: the payment reference was not among the values the committed summary must not hold | Fixed |
| IN19-03: a passing run did not say that the row check ran | Fixed (16 D-137) |
| IN19-04: who received or paid is not compared per row | Phase 17 (16 D-139) |
| IN19-05: the CI fact missed a step written as `- if:` | Fixed |
| IN19-06: the security checklist does not name the renewal | Not a finding: the row names 16 D-131 and 2027-01-27 |

Checks after the fixes: `Csps.LegacyMigration.Tests` 810 passed and `Csps.ArchitectureTests` 845 passed. After the added output line, the reconcile, report and end-to-end tests passed again (222 and 72). Build 0 warnings. These last fixes had no third review.
