---
phase: 17-legacy-data-cutover
plan: 25
subsystem: migration-tool
tags: [legacy-import, money-transfers, people-gate, tdd]
created: 2026-12-26T21:43:00-06:00
updated: 2026-12-26T21:43:00-06:00
requires:
  - phase: 17-legacy-data-cutover (17-21)
    provides: "a proven way back, so the import can run again"
  - phase: 17-legacy-data-cutover (17-CONTEXT D-35, D-36)
    provides: "old transfers are imported; each old person has a confirmed role"
provides:
  - "The import and the dry run handle old money transfers between two matched people"
  - "A transfer that does not fit stops the run before a write (transfer.not-two-people)"
  - "ConfirmedPair.StaffRole: a matched account with another role stops the run"
affects: [17-26, 17-27, 17-28, 17-29, 17-33]
actuals:
  tokens: 21450
  tasks: 3
  commits: 7
plan_head_before: 3883e802e17e2987b6226f7a47675faa6fb36157
plan_head_after: aa6e6cf66b61159c9775c0661084510ce2556045
tech-stack:
  added: []
  patterns:
    - "All transfers are one unit: one transaction, the staff money lock first, one save"
key-files:
  created:
    - tools/Csps.LegacyMigration/Importing/TransferImporter.cs
    - tests/Csps.LegacyMigration.Tests/TransferImportTests.cs
  modified:
    - tools/Csps.Legacy.Shared/Mapping/MappedRows.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs
    - tools/Csps.LegacyMigration/Planning/ImportPlan.cs
    - tools/Csps.LegacyMigration/Planning/PlanNote.cs
    - tools/Csps.LegacyMigration/Planning/ReferenceChecks.cs
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Importing/ConfirmedPeople.cs
    - tools/Csps.LegacyMigration/RunLog.cs
    - tools/Csps.LegacyMigration/RunProgress.cs
  deleted:
    - tools/Csps.LegacyMigration/Planning/TransferClasses.cs
key-decisions:
  - "A transfer the plan accepted but the domain refuses at the write is a fault of the tool: it throws, nothing is saved, and the run ends as failed"
  - "A role difference has its own line, also when the pair differs in another way"
requirements-completed: []
coverage:
  - id: D1
    description: "Old transfers between two matched people are imported and count in both people's money on hand"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TransferImportTests.cs#TheTwoOldTransfersAreImportedBetweenTheMatchedPeopleAndCountInTheirMoneyOnHand"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TransferImportTests.cs#ADryRunCountsTheTransfersAndWritesNone"
        status: pass
    human_judgment: false
  - id: D2
    description: "A transfer that does not fit stops the run before a write and is named by number only"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TransferImportTests.cs#OneTransferWithASideThatHasNoAccountStopsTheRunBeforeAnythingIsWritten"
        status: pass
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/LegacyImportMappingTests.cs#ATransferWithoutTwoDifferentMatchedPeopleIsRejected"
        status: pass
    human_judgment: false
  - id: D3
    description: "A matched account with another role than the confirmed one stops the run"
    requirement: "CUT-03"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs#AnOldAdminMatchedToAManagerAccountIsRefused"
        status: pass
    human_judgment: false
duration: 45min
completed: 2026-12-26
status: complete
---

# Phase 17 Plan 25: Import the old money transfers Summary

*Created: 2026-12-26T21:43:00-06:00 · Updated: 2026-12-26T21:43:00-06:00*

**The import tool now brings in the old money transfers between two matched people. It stops before any write when a transfer does not fit, or when a matched account has another role than the owner confirmed.**

This was tested with made-up data on throwaway databases only. The tool was not run on the real backup or on the live site.

## Accomplishments

- Each old transfer keeps its two people, amount, Manila date and recorder. It counts in both people's money on hand.
- All transfers are saved in one transaction, after the app's own staff money lock.
- The dry run says `Money transfers: 2 would be imported, 0 skipped.` and the import says `Money transfers: 2 imported, 0 skipped.`
- No transfer is left out in silence. A side with no account, or the same person on both sides, gives `Rejected: MoneyTransfers 2 (transfer.not-two-people).` and exit code 2.
- An old Admin whose account here is a Manager is refused: `Legacy staff 1 has the role Manager, not the confirmed role Admin.`

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. Transfers reach money on hand | 79732f5a | f101a806 |
| 2. A transfer that does not fit stops the run | 4d501dc5 | ab652437 |
| 3. Each pair names its role | eefcfa67 | 7afe6818 |
| Correction of one older test | none | aa6e6cf6 |

## RED and GREEN

**Task 1.** RED: `total: 2, failed: 2`. `run.ExitCode should be 0 but was 2`, with `Rejected: MoneyTransfers 1 (transfer.outside-skip-class).` The old rule refused both transfers, which is what the test was written to show. GREEN: `total: 64, failed: 0` for TransferImportTests, EndToEndTests and ImportPlanTests.

**Task 2.** RED: `total: 43, failed: 8` in the tool tests and `total: 85, failed: 12` in the shared tests. Transfers without two matched people, or with a bad time, were mapped as good, and a missing person was not found. GREEN: `total: 231, failed: 0` and `total: 288, failed: 0` (all shared tests).

Some new Task 2 cases passed at once, because Task 1 already built that part: the zero and negative amount, the third decimal, and the who and when of a transfer. They guard the behavior but had no RED of their own.

**Task 3.** RED: `total: 15, failed: 2`. `run.ExitCode should be 2 but was 0`: the run went on with the wrong role. GREEN: `total: 136, failed: 0` for the six named classes.

The RED evidence check gave `RED_EVIDENCE_OK` for all three.

**Tracer gate.** Task 1's classes were green before Task 2 was committed. They were not run again on their own in between. They ran again, and passed, in the Task 2 check.

## Final run, on aa6e6cf6

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.LegacyMigration.Tests | 974 | 0 | 0 |
| Csps.Legacy.Shared.Tests | 288 | 0 | 0 |
| Csps.ArchitectureTests | 906 | 0 | 0 |

The first whole run, on 7afe6818, had 1 failure of 974: `ReconcilerTests.AfterAnImportEverySumAndEveryOrderFigureMatchesAndTheClassesAreCounted`. It was not flaky. See deviation 2.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| Nothing changed in `src`, `tests/Csps.Legacy.Testing` or `tools/Csps.Legacy.Shared/People` since 6013899c | met, the list is empty |
| `SavingTransfers` in RunProgress.cs at least 2 | 2 |
| The import count line is in TransferImportTests.cs | 1 |
| `transfer.not-two-people` in MappedRows.cs is 1 | 1 |
| TransferClasses.cs is gone | met |
| `AnOldAdminMatchedToAManagerAccountIsRefused` is in PeopleGateTests.cs | 1 |
| `StaffRole` in ConfirmedPeople.cs at least 2 | 6 |
| SUMMARY quotes RED and GREEN | met |

## Deviations from Plan

1. **[Rule 3] Old transfer tests went in Task 1, not Task 2.** The two in `ImportPlanTests` used the deleted types, and the one in `RunGuardsTests` needed the two transfers that the harness now removes.
2. **[Rule 1] Older tests that counted the two made-up transfers now expect 0.** `ReportTests` in Task 1, with one test renamed to `TheSkippedSectionListsImagesUsersAndDeletedPayments`. `ReconcilerTests` line 80 only after the whole run failed: I had missed it, and no check named in the plan covers that class.
3. **[Rule 3] Files outside the plan's list.** `ImporterTests.cs` (three calls to `FindMissingAsync` got the new argument), `ReconcilerTests.cs`, `MappingTestData.cs` (a `LegacyTransfer` helper), and one stale comment in `LegacyImportSource.cs`.
4. **Task 2's RED commit holds a small tool change.** `ReferenceChecks.FindMissingAsync` got its transfers argument there, unused, so that the test could compile.
5. **Extra test helper `TransferPeople`** in `TransferImportTests.cs`: `Confirmed`, `CreateHarnessAsync()` and `AddStaffAsync(harness, email, roleName)`. It sets the old role of the second made-up person to Admin in the test restore.
6. **The importer throws** when the domain refuses a transfer at the write, instead of returning an `ImportFailure`. The plan makes the same call before any write.

## For the next plans

- **17-26:** until it lands, a second run is not protected against doubled transfers, and the closing audit entry is saved before the transfers. `HoldsFullImport` and the plan hash do not look at transfers yet. Do not run the import for real before 17-26.
- **17-26:** `ToolHarness.CreateAsync(confirmed, keepTransfers: true)` keeps the two made-up transfers. The default removes them.
- **17-27:** `ConfirmedPair` has a sixth, required value `StaffRole`: `Roles.Admin`, `Roles.Manager`, or null for no account. The confirmed pairs are still those of 15 D-30, with Manager for Legacy staff 5.
- **17-28:** the reconcile still calls every old transfer "skipped" (`transfers-skipped`), also when it was imported. In `ReconcilerTests` line 80 the count is now 0, and in `ReportTests` the transfer lines are 0.
- **17-33:** the "Saved so far" line does not name transfers yet. `RunProgress.TransfersSaved` is there for it.
- The comment on `MoneyTransfer.Import` in `src` still says that the tool does not call it. `src` was off limits here.

## Known Stubs

None.

## Self-Check: PASSED

The two new files exist, `TransferClasses.cs` is gone, and all seven commits are on this branch.
