---
phase: 16-legacy-data-import
plan: 26
subsystem: legacy-tools
tags: [legacy, reconciliation, reports, privacy, independence, mig-06, mig-07, mig-10, d-57, d-65, d-66, d-69, d-70]
created: "2026-12-16T21:19:00-06:00"
updated: "2026-12-16T21:19:00-06:00"
requires: ["16-18"]
provides:
  - tools/Csps.LegacyMigration/Reconciliation/CompanyExpenseRows.cs, TextComparison.cs, StaffMatching.cs, BusinessDates.cs
  - tools/Csps.LegacyMigration/Reports/LocalFolder.cs
  - ReconcileRequest.RepositoryRoot, ReconcileOutcome.ReportsRefused, ReconcileCommand.Finish and ReadValues
  - LegacyImportSet.StatusIdsWithCategory and the most-carried used order type in ImportPlan
affects: [16-19 reconcile verb, 16-20 import command, 16-22 owner rehearsal]
tech-stack:
  added: []
  patterns: [row-by-row comparison joined by legacy id, anchored per-order note pattern with a one second timeout, symlink-resolving folder test, own matcher written from the approved rules]
key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/BusinessDates.cs
    - tools/Csps.LegacyMigration/Reconciliation/CompanyExpenseRows.cs
    - tools/Csps.LegacyMigration/Reconciliation/TextComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/StaffMatching.cs
    - tools/Csps.LegacyMigration/Reports/LocalFolder.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileCompanyExpenseTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTextTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileReadValuesTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileStaffMatchTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileAgreementTests.cs
    - tests/Csps.LegacyMigration.Tests/ReportFolderTests.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs, CspsSide.cs, RowComparison.cs, ReconciliationResult.cs, ReconcileCommand.cs, TargetReadContext.cs, ReportWriteResult.cs
    - tools/Csps.LegacyMigration/Reports/CommittedSummary.cs, PrivateReport.cs
    - tools/Csps.LegacyMigration/Planning/ImportPlan.cs
    - tools/Csps.LegacyMigration/Reading/LegacyImportSource.cs
    - tests/Csps.LegacyMigration.Tests/ReconcilerTests.cs, RowComparisonTests.cs, ReportTests.cs, ReconcilerIndependenceTests.cs, ImportPlanTests.cs
key-decisions:
  - "Company expense amounts are compared exactly as decimals against the raw legacy amount (no rounding), the same as the sum and order figure checks"
  - "Child text (items, discounts, order expenses) is compared as a multiset per order, because the target rows carry no legacy id"
  - "Orders missing in the target add no text line, because they are already unexplained"
  - "ReportsRefused is a computed property of ReconcileOutcome, so its constructor is unchanged"
  - "With several order types in use, the used type is the one most orders carry, a tie going to the lowest id (planner choice, see Open owner questions)"
requirements-completed: [MIG-06, MIG-07, MIG-10]
status: complete
commits: 4
plan_head_before: 3fae373596c1206c4b795f595d262c8309f0514b
plan_head_after: 257aa0df58a0346f1ee0903d5d51b1e1a1998de7
actuals:
  tokens: 29500
  tasks: 4
  commits: 4
metrics:
  duration: "about 2 h 30 min of work, with a usage-limit pause"
  completed: "2026-12-16"
---

# Phase 16 Plan 26: Reconciler and report fixes Summary

The reconcile can no longer pass while a company expense, a name, a note, a description or a removed-payment note line is wrong; the reconciler uses no shared mapping, date, value or people code; the private report can only land under the repository's own `_local`; and the import and the reconciler name the same used order type and the same dropped-category statuses.

## What was built

| Task | Commit | What |
|------|--------|------|
| 1 | adafca7b | Company expenses compared row by row on amount, date and category (D-57). A target number with the legacy marker that fails the strict parse is an extra order. One date helper (`BusinessDates`) and area name constants (`ReconcileArea`). |
| 2 | 6d5dd316 | `TextComparison`: names, notes and descriptions compared; only trimmed edge spaces and the approved note lines are explained (D-65). Removed payments must appear as their note lines (D-57). The committed summary skips digit-only read values (D-66, D-70). One `ReadValues` function plus `Finish`, with a fact per source. |
| 3 | 6798f102 | Own people matcher (`UserMatcher`) with a cross-check against the shared one. Independence guard widened. `LocalFolder` resolves links and anchors to `<repo>/_local`. Exit 2 wins over exit 1. Comments tidied. |
| 4 | 257aa0df | `ImportPlan` uses the order type most orders carry and lists category-dropped only for statuses that had a category (D-69). The reconciler works out both on its own; `ReconcileAgreementTests` pins the agreement. |

## Verification (quoted)

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. Same with `-c Release`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes`: exit 0 (checked without a pipe).
- `Csps.LegacyMigration.Tests`, whole project: 503 total, 502 passed, 1 failed (the known read-only flag flake, below). `DryRunReceiptTests` re-run alone: 16 of 16 passed.
- `Csps.Legacy.Shared.Tests`: 270 total, 270 passed.
- `Csps.LegacyFitCheck.Tests` (whole project): 507 total, 505 passed, 2 skipped (skipped before this plan too), 0 failed. Results unchanged; no file under `tools/Csps.Legacy.Shared/`, `tools/Csps.LegacyFitCheck/` or the fit-check tests was edited.
- `Csps.ArchitectureTests`: 680 total, 680 passed.
- Scope: `git diff --quiet HEAD~4 HEAD` over the 16-19 and 16-20 paths exits 0, and over the shared and fit-check paths exits 0.
- No review id (WR, IN or CR number) is left in a comment of the Reconciliation and Reports files or the two import-side files (grep count 0). `A later` is gone from `RowComparison.cs`.
- `gitleaks git --staged` was clean before every commit.

## Mutation check (guard)

A scratch comment `// Csps.Legacy.Shared.Mapping scratch mutation` was appended to `BusinessDates.cs`. `NoReconcilerFileNamesTheImportOrItsMapping` went red naming `BusinessDates.cs: Csps.Legacy.Shared.Mapping`. The line was removed and the file restored from git.

## Test flake

`DryRunReceiptTests.AnImportOnAnotherTargetThanTheDryRunWasOnIsRefused` failed once in the whole-project run with "The legacy restore is not read-only." Re-run alone, the class passed 16 of 16. This is the known read-only flag flake in the shared harness that 16-19 is fixing (`.planning/debug/legacy-readonly-flag-flake.md`). Not hidden: noted here.

## Link facts

`ALinkInsideLocalThatPointsOutsideIsOutsideAndALinkThatStaysInsideIsInside` ran on this machine (a directory link could be made; it was not skipped). It uses a symbolic link and falls back to a junction through `cmd.exe /c mklink /J` with no stdin or redirected output. The first run failed in cleanup only (deleting a junction recursively); the test folder now removes links on their own before deleting.

## Deviations from Plan

### Auto-fixed issues

**1. [Rule 3 - Blocking] Folder cleanup of the test temp folder with a link**
- **Found during:** Task 3 test run
- **Issue:** `Directory.Delete(recursive)` raised access denied on a junction inside the temp folder.
- **Fix:** `ReportTempFolder.Dispose` removes directory links on their own first.
- **Files:** `tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs`
- **Commit:** 6798f102

**2. [Rule 1 - Bug, in my own new test] Planted name made the sides differ**
- **Found during:** Task 3 test run
- **Issue:** two new facts planted a legacy name on the legacy side only, so the text check (correctly) failed the result and exit 2 won.
- **Fix:** the planted name is set on both sides.
- **Commit:** 6798f102

### Plan wording and small additions

- **`ReportTempFolder` lives in `ReconcileTestSides.cs`** (the planned helper file) and replaced the private `TempFolder` in `ReportTests`. `RequestFor` passes its own root as `RepositoryRoot`.
- **`ReportWriteResult.cs` is not in the plan's file list.** Only a comment changed (the folder refusal now says "inside the repository's own `_local`"). It lives in `Reconciliation/`, which the plan assigns to this work.
- **`ReportsRefused` is a computed property** on `ReconcileOutcome`, not a constructor member, so the constructor is unchanged for 16-19.
- **RED for Tasks 1 and 3 was a compile failure** (the tests used members that did not exist yet), not a runtime failure.
- **`LegacySide` still reads `Roles` and `UserRoles`.** The reconciler's own matcher no longer needs them. `LegacySide.cs` is not in this plan's file list, so the extra reads stay; a later cleanup can drop them.
- **Whitespace-only status category.** The plan text said a space-only category lists only the real one. SQL Server treats a space-only value as empty in `!= ''`, so both the import reader and the reconciler's count (same predicate) leave it out. `TheImportReaderAndTheReconcilerReaderAgreeOnTheStatusesAndTheTypeIdsOfTheFakeRestore` proves it on the fake restore, with test-only raw SQL on the fake (D-59).

## Open owner questions

1. **More than one order type in use (planner choice, not an owner ruling).** D-69 says the used type is "the type legacy orders actually use". It does not say what happens when orders carry two or more types. The plan, and so the code, rejects orders outside the most carried type, and a tie goes to the lowest id. The reconciler lists each such order as unexplained under "Order types". With the real data (one type in use) nothing changes. Recommendation: keep it. Other options: refuse the whole import when more than one type is in use, or let the owner pick the type.
2. **A legacy user id that is only digits.** The D-66 skip also covers a legacy user id made only of digits, beyond the ruling's examples (an order named "2026"). Such an id is not searched in the committed summary. The summary template has no position that prints it, and names, emails, ids with letters and order numbers are still blocked. Recommendation: accept.

## New wording for the owner

Used exactly as the plan wrote it. These are the report words the owner reviews at the 16-22 rehearsal.

| Where | Text |
|-------|------|
| Rejected table, Area column (and "Rejected by area" in the committed summary) | `Company expenses`, `Text`, `Order types` |
| Reason, company expense row | `amount differs`, `date differs`, `category differs` (several joined with a comma and a space), `missing in the target`, `no legacy company expense has this id` |
| Reason, text | `customer name differs`, `order notes differ`, `removed payment note lines differ`, `item text differs`, `discount text differs`, `order expense text differs`, `company expense text differs` |
| Reason, order type | `uses an order type the import leaves out` |
| Subject | `Company expense {legacy id}`, the order number, `legacy order {legacy id}` |

A malformed legacy-style target number reuses the existing reason "no legacy order has this number" under the existing area "Extra orders". The private report's user lines drop the "by the owner's choice" word, because the reconciler's matcher has no owner override (the reconcile never read an override file). Every other existing word is unchanged.

## Contract notes for 16-19 (the reconcile verb)

- `ReconcileRequest(SourceConnection, TargetConnection, PrivateReportFolder, SummaryPath, Clock = null, RepositoryRoot = null)`: five positional arguments still compile. Leave `RepositoryRoot` null in production; the tool then finds the folder that holds `Csps.slnx`, looking up from the current folder and then the app folder. If none is found, the private report is refused.
- `ReconcileOutcome` gains `ReportsRefused` (true when either report was refused, even when the exit code is 2). The verb prints the refusal sentence when it is true.
- Exit order: unexplained (2) first, then a refused report (1), then pass (0). `ReconcileCommand.Passed`, `ReportRefused` and `Unexplained` keep their values. No `ReportRefusal` value was added.
- `RunAsync` keeps its signature. `ReconcileCommand.Finish` and `ReadValues` are internal and are for tests.
- A test or host that writes a private report to a temp folder must pass that folder's root as `RepositoryRoot`; a text-only `_local` segment no longer counts.

## Contract notes for 16-20 (`ImportCommand.cs`)

`ImportPlan.Build` and `LegacyImportSource.ReadAsync` keep their signatures. `LegacyImportSet` gained one optional trailing member, `StatusIdsWithCategory`, so existing constructor calls compile. The import's run-log lines keep their wording; only which statuses and which order type they name changed.

## Review items

| Item | Outcome |
|------|---------|
| WR8-03 | Fixed. Guard bans the shared mapping, date, value and people code in the text scan and the reflection check; mutation check recorded. |
| WR8-04 | Fixed. Row by row company expense check. |
| WR8-05 | Fixed. Removed-payment note lines compared by Manila date and amount. |
| WR8-06 | Fixed. A malformed legacy-style number is an extra order. |
| WR9-04 | Fixed. Text and notes compared; only trimmed spaces and approved lines explained. |
| IN8-01, IN8-02 | Fixed. See D-69 and the open question above. |
| IN9-03 | Fixed. Resolved through links, anchored to the repository's `_local`. |
| IN9-04 | Fixed. Exit 2 wins; `ReportsRefused` carries the second fact. |
| IN9-05 | Fixed. One `ReadValues` function; a fact per source. |
| IN9-06 | Fixed in the committed summary only (D-70); the shared check is shown unchanged by a direct-call fact and the fit-check tests. |
| IN9-07 | Fixed. Own matcher; cross-check fact against the shared one. |
| IN9-10 | Fixed. No review id or history wording in the comments. |

## Known stubs

None.

## Threat flags

None. No new endpoint, auth path or schema change.

## Self-Check: PASSED

- Created files exist: `BusinessDates.cs`, `CompanyExpenseRows.cs`, `TextComparison.cs`, `StaffMatching.cs`, `LocalFolder.cs` and the seven new test files.
- Commits found in history: adafca7b, 6d5dd316, 6798f102, 257aa0df.
