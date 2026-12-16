---
phase: 16-legacy-data-import
created: 2026-12-15T19:30:00-06:00
updated: 2026-12-15T19:14:42-06:00
reviewed: 2026-12-15T19:30:00-06:00
depth: standard
files_reviewed: 33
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
findings:
  critical: 0
  warning: 3
  info: 6
  total: 9
status: issues_found
---

# Phase 16: Code Review Report (Wave 1, plans 16-01, 16-02, 16-03, 16-06)

*Created: 2026-12-15T19:30:00-06:00 · Updated: 2026-12-15T19:30:00-06:00*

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
