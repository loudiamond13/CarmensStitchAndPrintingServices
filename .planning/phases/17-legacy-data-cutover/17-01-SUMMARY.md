---
phase: 17-legacy-data-cutover
plan: 01
subsystem: testing
tags: [dotnet, xunit, reconciliation, legacy-import, tdd]
created: "2026-12-24T00:49:00-06:00"
updated: "2026-12-24T00:49:00-06:00"

requires:
  - phase: 16-legacy-data-import
    provides: the reconcile step, its reports and its independence test
provides:
  - "A people and times check in the reconcile, first for the creator of each order"
  - "LegacyPersonLookup: legacy person text to staff id, or the holder id"
  - "ReconcileArea.PeopleAndTimes and ReconciliationResult.PeopleAndTimesCompared"
affects: [17-03, 17-19, 17-20]

actuals:
  tokens: 4838
  tasks: 2
  commits: 5
plan_head_before: b969a6e836e60995a49cff3562fc64dc15b4d6df
plan_head_after: dc0c7465cae36a2f82f1d92e4eb3d3accda20595

tech-stack:
  added: []
  patterns:
    - "A reconcile check counts what it compared and hands the number to the result"

key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/LegacyPersonLookup.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/NoteNames.cs
    - tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileCompanyExpenseTests.cs

key-decisions:
  - "NoteNames now asks the lookup for the account id and then reads that account's name"
  - "For an id, an account with a blank name is still the right person; only note names fall back to \"Legacy import\""

patterns-established:
  - "Expected people come from the raw legacy rows and the reconciler's own matcher; no explained class for a people difference"

requirements-completed: [CUT-01, CUT-02]

coverage:
  - id: D1
    description: "An order with the wrong creator fails the reconcile with exit code 2, and both reports name the area"
    requirement: CUT-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AWrongCreatorOnAnImportedOrderMakesTheReconcileExitTwo"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AWrongOrderCreatorIsUnexplained"
        status: pass
    human_judgment: false
  - id: D2
    description: "Each kind of legacy person text leads to the right staff id or the holder"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#ABlankCreatorBelongsToTheHolder, AMatchedCreatorIsTheStaffAccount, AStaffAccountWithABlankNameIsStillTheCreator, ADisplayNameTwoUsersHoldBelongsToTheHolder"
        status: pass
    human_judgment: false
  - id: D3
    description: "The result knows how many orders the check compared"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#TheCheckCountsTheOrdersItCompared"
        status: pass
    human_judgment: false

duration: 27min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 01: The reconcile catches a wrong creator on an order Summary

*Created: 2026-12-24T00:49:00-06:00 · Updated: 2026-12-24T00:49:00-06:00*

**An imported order credited to the wrong person now fails the reconcile: one "People and times" line, exit code 2, and the area in both reports.**

## Performance

- **Duration:** about 27 min
- **Started:** 2026-12-24T06:21:56Z
- **Completed:** 2026-12-24T06:49:00Z
- **Tasks:** 2
- **Files:** 8 (3 new, 5 changed)

## Accomplishments

- A new check compares the creator of every order found in the target with the creator the raw legacy rows call for.
- One shared lookup turns a legacy person text into a staff id, or the holder id. `NoteNames` uses it, so the search exists once.
- The result carries how many orders were compared. It is not printed yet: plan 17-19 adds the count line.

## Task Commits

1. **Task 1 (tracer)**
   - `b4539d7f` test(17-01): add failing test for a wrong order creator
   - `225d27b3` feat(17-01): fail the reconcile when an order has the wrong creator
2. **Task 2**
   - `2cfc1f3f` test(17-01): add failing test for the compared record count
   - `33e254b0` feat(17-01): count the orders the people and times check compared
   - `dc0c7465` test(17-01): check the screen line for a wrong order creator

The tracer gate ran after `225d27b3`: the Task 1 verify command passed again (45 of 45), so Task 2 started.

## TDD record

**Task 1 RED** (Task 1 verify command, before any product code): total 45, failed 3, succeeded 42.

- `AWrongOrderCreatorIsUnexplained`: expected one `People and times` line, was `[]`.
- `AWrongCreatorOnAnImportedOrderMakesTheReconcileExitTwo`: `outcome.ExitCode should be 2 but was 0`.
- `TheAreaNamesAreTheOnesTheReportsAlreadyPrint`: the tenth name was missing.
- `gsd_run check tdd-red-evidence` on the JUnit report: `RED_EVIDENCE_OK` (`target_test_failed`). The named test imported, reconciled cleanly and then failed on the exit code, which is the planned reason.

**Task 1 GREEN:** total 45, failed 0, succeeded 45.

**Task 2 RED:** total 13, failed 1. `TheCheckCountsTheOrdersItCompared`: `PeopleAndTimesCompared should be 2 but was 0`. Evidence check: `RED_EVIDENCE_OK`. The test commit also adds the empty property, so the test compiles and fails on its value.

**The person-text tests passed on their first run**, because the plan builds the lookup in Task 1. To show they can fail, the lookup was broken on purpose three times and then restored (nothing of this is committed):

| Temporary change | Tests that failed because of it |
|---|---|
| Skip accounts with a blank name, and take the first of two same display names | `AStaffAccountWithABlankNameIsStillTheCreator`, `ADisplayNameTwoUsersHoldBelongsToTheHolder` |
| Always answer the holder | all 4 `AMatchedCreatorIsTheStaffAccount` cases, blank-name and shared-name tests |
| Answer the first staff id instead of the holder | all 4 `ABlankCreatorBelongsToTheHolder` cases |

**Task 2 GREEN:** the whole test project, total 824, failed 0, succeeded 824, skipped 0 (5m 46s).

## Final checks

| Check | Result |
|---|---|
| `dotnet build Csps.slnx -warnaserror` | 0 warnings, 0 errors |
| `tests/Csps.LegacyMigration.Tests` (whole project) | 824 of 824 passed |
| `ReconcileAttributionTests` and `ReconcilerIndependenceTests` after the last test commit | 31 of 31 passed |
| `tests/Csps.ArchitectureTests` (extra, on this branch only) | 845 of 845 passed |
| Long dash in added lines | none |
| `gitleaks git --staged` before each commit | no leaks found |

Acceptance criteria:

| Criterion | Result |
|---|---|
| `PeopleAndTimes = "People and times"` in `ReconciliationResult.cs` | 1 |
| `AttributionComparison.Compare` in `Reconciler.cs` | 1 |
| `GeneratedRegex` in `NoteNames.cs` | 0 |
| `PeopleAndTimesCompared` in `Reconciler.cs` | 1 |
| `git diff --name-only 062bd8c4` over the Phase 16 folder and `LegacyRehearsalRecordTests.cs` | prints nothing |

## Decisions Made

None beyond the plan. No owner decision was needed.

## Deviations from Plan

**1. Attribution line.** The dispatch asked for `Co-Authored-By: Claude Opus 5.6`. The plan says to use the line the session gives, and this session runs Claude Sonnet 5.6, so all commits name Sonnet 5.6. The first commit was reworded once (my own, not pushed) before anything was built on it.

**2. Empty property in a test commit.** `2cfc1f3f` adds `PeopleAndTimesCompared` without a value, so the RED step fails on an assertion and not on a compile error.

**3. [Rule 1 - Bug] Wrong test setup.** The first version of `ADisplayNameTwoUsersHoldBelongsToTheHolder` let the second user match the staff account by name, so nobody was paired. The account got another surname, so only the email pairs it. Fixed before the test was committed.

**4. One added assertion.** `dc0c7465` checks the screen line, so "fails on screen" is tested and not only stated.

## Issues Encountered

None. No flaky test was seen.

## Notes for later plans

- An order with no creator at all now gives two lines: the older `Attribution` gap and the new `People and times` difference. The existing tests accept this. Plan 17-03 or 17-19 should keep it in mind for child rows, where 17-PATTERNS.md asks for no double lines.
- `CUT-01` and `CUT-02` are copied into the frontmatter as the template asks. They are shared with later plans and are not finished. `REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` were not touched.

## Known Stubs

None.

## Next Phase Readiness

Ready for 17-19 (times, status history and the count line) and 17-03 (rows inside each order and company expenses).

---
*Phase: 17-legacy-data-cutover*
*Completed: 2026-12-24*

## Self-Check: PASSED

The 3 new files and this summary exist. All 5 commits are on the branch.
