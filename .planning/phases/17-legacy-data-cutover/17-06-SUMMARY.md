---
phase: 17-legacy-data-cutover
plan: 06
subsystem: testing
tags: [dotnet, xunit, reconciliation, legacy-import, tdd, runbook]
created: "2026-12-24T03:43:30-06:00"
updated: "2026-12-24T03:43:30-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: "17-05: the rehearsal and live summary files"
provides:
  - "The private reconciliation report ends with a Sample orders section: the 10 orders of 17 D-06 with the figures to expect"
  - "SampleOrders.Pick, a pure picker that gives the same list for the same data"
affects: [17-07, 17-08, 17-14]

actuals:
  tokens: 4500
  tasks: 2
  commits: 4
commits: 4
plan_head_before: 8d4109542125ba8d404f52b14370984782471005
plan_head_after: e4460aa61029cdce2fe371ba2237ae28621f7ecd

tech-stack:
  added: []
  patterns:
    - "A leak test runs a real reconcile, reads the picked values from the private report and looks for them in the screen lines and the committed summary"

key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/SampleOrders.cs
    - tests/Csps.LegacyMigration.Tests/SampleOrdersTests.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs
    - tools/Csps.LegacyMigration/Reports/PrivateReport.cs
    - tests/Csps.LegacyMigration.Tests/ReportTests.cs
    - docs/operations/legacy-rehearsal.md

key-decisions:
  - "An order picked for more than one case lists the reasons with a comma between them"
  - "The section has one line telling the owner to compare and change nothing"
  - "No new owner ruling was needed"

patterns-established:
  - "What the owner checks by eye is chosen by the tool and printed only in the private report"

# Empty on purpose: CUT-02 is carried by later plans of this phase and is not complete.
requirements-completed: []

coverage:
  - id: D1
    description: "The picker gives 10 mixed orders with the expected total, paid and balance, and the same data always gives the same list"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/SampleOrdersTests.cs (11 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The private report ends with the Sample orders section, one row per order with an empty OK column, or No orders to check"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReportTests.cs#ThePrivateReportHasTheEightSectionsInOrder, TheSampleOrdersSectionHasOneRowPerPickedOrderWithAnEmptyOkColumn, WithNoPickedOrderTheSectionSaysSo"
        status: pass
    human_judgment: false
  - id: D3
    description: "No picked order number, reason or amount reaches the screen or the committed summary"
    requirement: CUT-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReportTests.cs#TheSampleOrdersStayPrivate"
        status: pass
    human_judgment: false
  - id: D4
    description: "The rehearsal guide names the Sample orders section as item 6 of the reading list"
    requirement: CUT-02
    verification: []
    human_judgment: true
    rationale: "No test reads that line"

duration: about 20min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 06: The private report lists the 10 orders to check Summary

*Created: 2026-12-24T03:43:30-06:00 · Updated: 2026-12-24T03:43:30-06:00*

**The reconcile now picks the 10 mixed orders the owner checks by eye and prints them, with the total, paid and balance to expect, only in the private report.**

## Performance

- **Duration:** about 20 min of work after the reading, which was done before a pause
- **Completed:** 2026-12-24T03:43:30-06:00
- **Tasks:** 2 of 2
- **Files changed:** 6, 2 of them new

## Accomplishments

- The list holds the oldest, the newest, a discount, a deleted payment kept as a note, expenses and an unpaid balance, then more spread evenly by legacy id, up to 10.
- The private report ends with `Sample orders`: order number, why, total, paid, balance and an empty `OK` column.
- A real reconcile of the fake data puts no picked number or reason on the screen or in the committed summary.
- The rehearsal guide lists the section as item 6.

## Task Commits

1. **Task 1 (tracer): the picker**
   - `80e9a845` test(17-06): add failing tests for the orders the owner checks by eye
   - `770cb9b4` feat(17-06): pick the 10 orders the owner checks by eye
2. **Task 2: the report section**
   - `b53cb811` test(17-06): add failing tests for the sample orders section of the private report
   - `e4460aa6` feat(17-06): list the orders to check in the private reconciliation report

The tracer gate ran after `770cb9b4`: the Task 1 verify command passed again (53 of 53), so Task 2 started.

## TDD record

| Step | RED | GREEN |
|---|---|---|
| Task 1, picker | 11 tests, 10 failed | 53 of 53 (Task 1 verify command) |
| Task 2, report | 53 tests, 4 failed | 89 of 89 (`ReportTests`, `SampleOrdersTests`, `ReconcilerIndependenceTests`) |

`gsd_run check tdd-red-evidence` gave `RED_EVIDENCE_OK` for one target of each row:

- `TwentyOrdersGiveTenDifferentOrdersInTheFixedOrderOfReasons`: the stub picker returned an empty list.
- `TheSampleOrdersSectionHasOneRowPerPickedOrderWithAnEmptyOkColumn`: the report had no `Sample orders` section.

The first classifier run said `INVALID_RED` because I gave the test name in a shorter form than the report uses. The same record passed with the full name.

The Task 1 RED commit holds a picker that returns nothing and the new empty property, so the tests compile and fail on assertions. The one test that passed at RED (no orders give an empty list) is a guard.

The leak test was also shown to fail. Each temporary change below was undone before the next commit:

| Temporary change | `TheSampleOrdersStayPrivate` |
|---|---|
| The reconcile verb prints one picked order number | failed |
| The committed summary prints one reason word | failed |

## Final checks

All on `e4460aa6`.

| Check | Result |
|---|---|
| `dotnet build Csps.slnx -warnaserror` | 0 warnings, 0 errors |
| `tests/Csps.LegacyMigration.Tests` (whole project) | 962 of 962 passed, 0 skipped (5m 27s) |
| `tests/Csps.ArchitectureTests` (whole project) | 866 of 866 passed, 0 skipped |
| Long dash in added lines | none |
| `gitleaks git --staged` before each commit | no leaks found |

Acceptance criteria:

| Criterion | Result |
|---|---|
| `SampleOrders` in `RowComparison.cs` at least 1 | 2 |
| `Random`, `TimeProvider` or `DateTime.Now` in `SampleOrders.cs` is 0 | 0 |
| `Sample orders` in `PrivateReport.cs` at least 1 | 2 |
| `SampleOrders` in `CommittedSummary.cs` is 0 | 0 |

Plan prohibition: no sample order's number, reason or amount is written to the committed summary, the screen or a tracked file with real data. The leak test covers the summary and the screen. The tests use made-up orders only.

## Threat outcomes

| Threat | Outcome |
|---|---|
| T-17-16 numbers and amounts leak | mitigated: private report only, and the leak test |
| T-17-17 the list changes between runs | mitigated: ordered picker, the shuffle test and the tie test |
| T-17-SC packages | none added |

## Decisions Made

- An order that is the only one for a second case lists both reasons, for example `oldest, has a discount`.
- The section starts with one line: "Open each order in the staff pages after the import and compare the figures. Look only, change nothing (17 D-06)." The plan did not give this wording.

## Deviations from Plan

None in behavior. Beyond the listed cases, there are tests for one order being both oldest and newest, and for the row comparison carrying the list.

## Issues Encountered

- The RED reports came from running the test DLL with `-result-junit`, as in 17-05.
- The preflight showed many old `CSPS_Test_` databases from earlier days on LocalDB. They are not from this run and were not touched.
- No flaky test was seen.

## Notes for later plans

- The list is in the section `Sample orders`, the last one of `reconciliation-<stamp>.md`. Rehearsal and live runs both write it.
- If the data has no order for a case, no row names that case. The owner can see this from the `Why` column.
- Soft-deleted orders need no rule here: the import refuses them (16 D-38).

## User Setup Required

None.

## Known Stubs

None.

## Threat Flags

None.

---
*Phase: 17-legacy-data-cutover*
*Completed: 2026-12-24*

## Self-Check: PASSED

The new files exist and all 4 commits are on the branch.
