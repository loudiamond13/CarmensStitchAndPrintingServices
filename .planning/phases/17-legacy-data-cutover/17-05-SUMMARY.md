---
phase: 17-legacy-data-cutover
plan: 05
subsystem: testing
tags: [dotnet, xunit, reconciliation, legacy-import, tdd, runbook]
created: "2026-12-24T02:41:47-06:00"
updated: "2026-12-24T02:41:47-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: "17-03: the people and times check and its count line. 17-04: the cutover runbook doc facts"
provides:
  - "A rehearsal reconcile writes 17-REHEARSAL-RECONCILIATION.md and a live one writes 17-RECONCILIATION-SUMMARY.md"
  - "Each committed summary says Database: rehearsal or Database: live"
  - "The rehearsal guide names both files and describes the people and times check"
affects: [17-07, phase-17-verification]

actuals:
  tokens: 3600
  tasks: 2
  commits: 5
commits: 5
plan_head_before: f902099062b3a761a24c26b5b813085cf2569307
plan_head_after: ca0a6037f27f4d052e794e6e1e98920681221752

tech-stack:
  added: []
  patterns:
    - "A test reaches the live route with no remote server: a throwaway LocalDB database that the guard is told is not on this PC"

key-files:
  created: []
  modified:
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReconcileCommand.cs
    - tools/Csps.LegacyMigration/Reports/CommittedSummary.cs
    - docs/operations/legacy-rehearsal.md
    - tests/Csps.LegacyMigration.Tests/TargetGuardTests.cs
    - tests/Csps.LegacyMigration.Tests/ReportTests.cs
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs

key-decisions:
  - "The resolved target picks the file and the word. The --live option does not"
  - "No new owner ruling was needed"

patterns-established:
  - "The committed summary names a database only with two fixed words"

# Empty on purpose: CUT-02 is carried by later plans of this phase and is not complete.
requirements-completed: []

coverage:
  - id: D1
    description: "A remote target writes the live file. Everything else writes the rehearsal file. No run writes the Phase 16 file"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/TargetGuardTests.cs#TheOwnerPcDefaultsAllowOnlyTheRehearsalDatabase, ARemoteTargetUsesTheLiveSummary, ALiveStringThatPointsAtThisPcStaysARehearsal, ALocalRunStaysARehearsal"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TargetGuardTests.cs#ALiveReconcileWritesTheLiveSummaryAndNoRehearsalOne"
        status: pass
    human_judgment: false
  - id: D2
    description: "The summary says rehearsal or live on the line after the result, and those words never block it"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReportTests.cs#TheDatabaseLineFollowsTheResultLine, ALegacyTextThatIsAWordOfTheDatabaseLineDoesNotStopTheSummary"
        status: pass
    human_judgment: false
  - id: D3
    description: "The rehearsal guide names both files, which run writes which, and the people and times check"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheRehearsalGuideNamesThePhase17Files"
        status: pass
    human_judgment: false

duration: about 30min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 05: Rehearsal and live results go to their own files Summary

*Created: 2026-12-24T02:41:47-06:00 · Updated: 2026-12-24T02:41:47-06:00*

**The rehearsal and the live reconcile now write two separate Phase 17 files, each says which database it describes, and no run can write over the signed Phase 16 record.**

## Performance

- **Duration:** about 30 min
- **Completed:** 2026-12-24T02:41:47-06:00
- **Tasks:** 2 of 2
- **Files changed:** 10, none new

## Accomplishments

- A target on another server writes `17-RECONCILIATION-SUMMARY.md`. Every other run writes `17-REHEARSAL-RECONCILIATION.md`.
- A `--live` connection that points at this PC counts as a rehearsal.
- The line after the result reads `Database: rehearsal` or `Database: live`.
- The rehearsal guide names both files, says the Phase 16 file stays as it is, and explains the count line and what `0 records compared` means.
- Neither new file exists yet. The first run of each kind makes it.

## Task Commits

1. **Task 1 (tracer): the two files**
   - `29f9c4cf` test(17-05): add failing tests for the rehearsal and live summary files
   - `44693346` test(17-05): add a failing test for a live reconcile and rename the test summaries
   - `eda50c8c` feat(17-05): write the rehearsal and live reconcile results to their own files
2. **Task 2: the database line and the guide**
   - `45d7462d` test(17-05): add failing tests for the database line and the rehearsal guide
   - `ca0a6037` feat(17-05): say in the summary whether it describes the rehearsal or the live database

The tracer gate ran after `eda50c8c`: the Task 1 verify command passed again (138 of 138), so Task 2 started.

## TDD record

| Step | RED | GREEN |
|---|---|---|
| Task 1, files | 88 tests, 2 failed | 138 of 138 (Task 1 verify command) |
| Task 1, live reconcile | 1 test, 1 failed | in the 138 above |
| Task 2, report | 10 tests, 4 failed | 139 of 139 (`ReportTests`, `TargetGuardTests`) |
| Task 2, guide | 21 tests, 1 failed | 64 of 64 (the three doc classes) |

`gsd_run check tdd-red-evidence` gave `RED_EVIDENCE_OK` for one target of each row. Each failed on its own assertion:

- `ARemoteTargetUsesTheLiveSummary`: the run got the rehearsal path.
- `ALiveReconcileWritesTheLiveSummaryAndNoRehearsalOne`: first no live file, later no `Database: live` line.
- `TheRehearsalGuideNamesThePhase17Files`: the guide did not name the new files.

The first classifier run said `INVALID_RED` because I gave the test name in a different form from the report.

These passed at RED because they are guards: the two "stays a rehearsal" tests and the six word cases. Two temporary changes, both undone, show they can fail:

| Temporary change | Failed |
|---|---|
| Pick the file by `--live` instead of the resolved target | `ALiveStringThatPointsAtThisPcStaysARehearsal` |
| Take the two words off the summary's own word list | the `live` case of the word test |

The RED commits declare the new members and parameters without using them, so the tests compile and fail on assertions.

## Final checks

All on `ca0a6037`.

| Check | Result |
|---|---|
| `dotnet build Csps.slnx -warnaserror` | 0 warnings, 0 errors |
| `tests/Csps.LegacyMigration.Tests` (whole project) | 917 of 917 passed, 0 skipped (8m 26s) |
| `tests/Csps.ArchitectureTests` (whole project) | 866 of 866 passed, 0 skipped |
| Long dash in added lines | none |
| `gitleaks git --staged` before each commit | no leaks found |

Acceptance criteria:

| Criterion | Result |
|---|---|
| `LiveSummaryPath` in `MigrationSeams.cs` at least 2 | 2 |
| `16-legacy-data-import` in `MigrationSeams.cs` is 0 | 0 |
| No test opens a connection to a remote server | pass: made-up strings stop before a connection, and the live reconcile test uses LocalDB |
| `Database: ` in `CommittedSummary.cs` at least 1 | 1 |
| `17-REHEARSAL-RECONCILIATION.md` in the guide at least 1 | 1 |
| No diff under the Phase 16 folder since 062bd8c4 | empty |

Plan prohibitions:

| Prohibition | Outcome |
|---|---|
| Do not change the Phase 16 summary or the test that reads it | kept: neither is in the diff, and `LegacyRehearsalRecordTests` passes |
| No server or database name in the committed summary | kept: only two fixed words are printed, and `TheDatabaseAndServerNamesOfTheRunAreNeverInTheSummary` passes |

## Threat outcomes

| Threat | Outcome |
|---|---|
| T-17-13 the signed record overwritten | mitigated: new paths, a test on both, the old record test |
| T-17-14 a rehearsal read as live | mitigated: separate files and a fixed line chosen by the resolved target |
| T-17-15 a real database name in the summary | mitigated: two fixed words, privacy check unchanged |
| T-17-SC packages | none added |

## Deviations from Plan

**1. [Rule 2 - Missing test] The reconcile verb was not covered.** The planned probe tests show which seams a run gets. They do not show that `reconcile` passes the path and kind on to the report, so a live file could still have said "rehearsal". Added `ALiveReconcileWritesTheLiveSummaryAndNoRehearsalOne` (`44693346`). It tells the guard that a throwaway LocalDB database is on another server. Nothing leaves this PC.

**2. One older test reads the new line.** `ReconcileAfterAnImportPassesAndWritesBothReportsToTheHarnessPaths` now expects `Database: rehearsal` instead of only checking that the file exists.

**Total deviations:** 2, both in tests. No scope change.

## Issues Encountered

- `dotnet test` did not take a JUnit report option (exit 5, no tests run). The RED reports came from running the test DLL with `-result-junit`.
- Another run of the migration tests was active on the PC during the final run, which made it slower.
- No flaky test was seen.

## Notes for later plans

- The live report to sign off is `17-RECONCILIATION-SUMMARY.md`. The rehearsal report for 17 D-07 is `17-REHEARSAL-RECONCILIATION.md`.
- A later run of the same kind writes over its file and keeps the Created value.
- GitHub shows the result line and the database line as one visual line. The file itself has two lines, as the plan asks.

## Known Stubs

None.

## Threat Flags

None.

---
*Phase: 17-legacy-data-cutover*
*Completed: 2026-12-24*

## Self-Check: PASSED

The changed files exist and all 5 commits are on the branch. The tree was clean before this summary.
