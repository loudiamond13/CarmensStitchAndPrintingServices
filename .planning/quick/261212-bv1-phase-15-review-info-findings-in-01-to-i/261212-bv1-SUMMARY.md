---
created: 2026-12-12T09:15:00-06:00
updated: 2026-12-12T09:15:00-06:00
phase: quick-261212-bv1
plan: 01
subsystem: legacy-fit-check
tags: [review-findings, raw-sql-rule, read-only-warning, receipt-script, people-overrides, labels]
requirements: [MIG-01, MIG-02]
status: complete
commits: 6
plan_head_before: cf1f0fb7668e48cbd29534faf020d960de471753
plan_head_after: 21b98181236e9c823110770dc0eccacc6a3a4d8b
actuals:
  tasks: 3
  commits: 6
---

# Quick 261212-bv1: Phase 15 review info findings IN-01 to IN-06 Summary

*Created: 2026-12-12T09:15:00-06:00 · Updated: 2026-12-12T09:15:00-06:00*

All six Phase 15 info findings are closed as the owner ruled (D-64 to D-70). IN-04 and IN-05 are deferred to Phase 16 (D-66), with no code change.

## What changed

- **IN-01 (D-64, D-68):** `ToolSourceRulesTests` now scans every .cs file under `tests/` for `ExecuteSql`, `FromSql` and `SqlQuery` in code (comments and literals are skipped). Allowed files: `FakeLegacyRestore.cs`, `ReadOnlyGuardTests.cs`, `DiscoveryModelTests.cs`, `CreateUserDeadlockTests.cs`. Three files wait in a `ToBeRewritten` list (`CspsUnitOfWorkTests`, `PasswordResetTests`, `OrderPublicSettingsEndpointTests`). A second test fails if a listed file no longer holds raw SQL. `FakeLegacyRestore.ExecuteTestSqlAsync` names D-64.
- **IN-03 (D-65):** `Restore-LegacyReceipt.ps1` refuses a linked .bak and a link on every folder up to `_local`, and no longer assigns to `-ReceiptPath`. `CutoverRunbookTests` has the three mirrored script tests.
- **IN-02 (D-65):** `review` reads `is_read_only` for the live copy through `CatalogDatabaseRow` (LINQ) and prints one warning line when it is off. Exit code stays 0. The runbook says `-MakeReadOnly` is expected.
- **IN-06 item 1 (D-67, D-70):** `OverrideProblemKind.SharedStaff` fails the run, one fixed sentence per override line, when an override leaves two legacy users on one account (by another override or by an automatic match).
- **IN-06 item 2 (D-67, D-69):** labels are "Completed orders with a stored balance above zero" and "Completed orders that still owe (computed balance)". No allow-list word added.
- **15-REVIEW-FIX.md** has the disposition section "Info findings disposition (D-64 to D-70)".

## Commits

| Commit | Message |
|---|---|
| 175522ff | fix(15): IN-01 raw SQL rule for tests (D-64, D-68) |
| 3cad4d67 | fix(15): IN-03 receipt script refuses a link on every folder (D-65) |
| 984ea6ce | fix(15): IN-02 and IN-06 review warns on a writable live copy and fails on shared accounts |
| f381bfac | fix(15): IN-06 stored and computed balance labels read differently (D-67, D-69) |
| 355964cf | docs(15): record the info findings disposition (D-64 to D-70) |
| 21b98181 | docs(15): correct the updated stamps on the runbook and the schema record |

## RED evidence (quoted before each fix)

- IN-01 scan, with only the D-64 and D-86 files named: failed, `offenders` was exactly `CspsUnitOfWorkTests.cs`, `DiscoveryModelTests.cs`, `PasswordResetTests.cs`, `OrderPublicSettingsEndpointTests.cs`, `CreateUserDeadlockTests.cs`.
- IN-03: `ScriptNeverAssignsToAParameter` failed with `["ReceiptPath"]`. `ScriptRefusesALinkOnEveryFolderBetweenTheBakAndLocal` failed with "The script must walk every folder from the .bak up to _local". Case test: with a throwaway `$bakpath = 1` line it failed with `["bakpath"]`, then the line was removed.
- IN-02 and IN-06 item 1: 7 failures (3 in `PeopleProposalTests` shape, 4 in `ReviewRunnerTests`), for example "lines.Count(line == ReadOnlyWarning) should be 1 but was 0" and "outcome.Exit should be 1 but was 0".
- IN-06 item 2: `TheFactsFileListsEveryAnomalyLineInTheDocumentedOrder` and the review summary test failed on the old labels.

## GREEN evidence

- `tests/Csps.LegacyFitCheck.Tests`: 613 total, 611 succeeded, 0 failed, 2 skipped (two file-link cases that need a symbolic-link right this account lacks; skipped before this task too).
- `tests/Csps.ArchitectureTests`: 625 total, 625 succeeded, 0 failed, 0 skipped.
- `dotnet build --no-incremental -warnaserror` on both test projects: 0 warnings, 0 errors.
- Restore-LegacyReceipt.ps1 parse check: "parse ok".
- gitleaks on every staged change: no leaks.
- Grep gates: `while ($dir.Length -ge $localRoot.Length)` 1, `$ReceiptPath =` assignment 0, D-64 in FakeLegacyRestore 1, `"still"` 0, `"above"` 0, old label 0.

## Deviations from Plan

1. **[Owner rulings override the plan]** D-68 (option A) names two more allowed files and keeps the other three in a "to be rewritten" list instead of a pending-ruling list; D-69 and D-70 confirm the plan's labels and override clash. The disposition heading reads "(D-64 to D-70)" instead of the plan's "(D-64 to D-67)", so the plan's grep gate for the old heading text would return 0.
2. **Single commit for IN-02 and IN-06 item 1:** both touch `ReviewRunner.cs` and `ReviewRunnerTests.cs`, so one combined commit (the plan allowed it).
3. **Extra docs commit (21b98181):** two Updated stamps I wrote first were later than the real clock; corrected.
4. The IN-02 read-only true branch is covered by the pure `LiveCopyWarning(true)` test only, as the plan expected.

## Known Stubs

None.

## Threat Flags

None.

## Open for the owner

- **Follow-up (D-68):** rewrite the three files in `ToBeRewritten` with `ExecuteUpdateAsync` or LINQ in a separate quick task: `CspsUnitOfWorkTests.cs`, `PasswordResetTests.cs`, `OrderPublicSettingsEndpointTests.cs`. Not done here, as ruled.
- Q-1, Q-2, Q-3 are answered by D-68, D-69 and D-70 and need no further decision.

## Self-Check: PASSED

All six commits exist on the branch and the touched files are present. Nothing pushed.
