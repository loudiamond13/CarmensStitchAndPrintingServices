---
phase: 17-legacy-data-cutover
plan: 19
subsystem: testing
tags: [dotnet, xunit, reconciliation, legacy-import, tdd]
created: "2026-12-24T01:28:00-06:00"
updated: "2026-12-24T01:28:00-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: "17-01: the people and times check, the person lookup and the compared count"
provides:
  - "A count line, People and times, on screen, in the private report and in the committed summary"
  - "An order's created time, last-changed person and time, and status-changed time are compared exactly"
  - "An order's status history line is compared: count, both statuses, person and time (D-14)"
affects: [17-03, 17-20]

actuals:
  tokens: 6000
  tasks: 3
  commits: 7
plan_head_before: f80041042100071bb722dcec1e70dc7289d39815
plan_head_after: 492b5449b5cea810623a0c54be06e3d8343fc816

tech-stack:
  added: []
  patterns:
    - "One line per record and part: it names every field that differs, never a value"

key-files:
  created: []
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
    - tools/Csps.LegacyMigration/Reconciliation/OrderRowComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs
    - tools/Csps.LegacyMigration/Reports/CommittedSummary.cs
    - tools/Csps.LegacyMigration/Reports/PrivateReport.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs
    - tests/Csps.LegacyMigration.Tests/ReconcilerTests.cs

key-decisions:
  - "The expected status of the history line comes from the legacy row, so a wrong order status is reported once, by Order rows"
  - "A history that does not hold exactly one row reports only the row count"

patterns-established:
  - "Expected times are computed from the raw legacy rows and compared with no tolerance"

requirements-completed: [CUT-01, CUT-02]

coverage:
  - id: D1
    description: "The screen, the private report and the committed summary say how many records were compared"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#TheCountLineSaysHowManyRecordsWereCompared"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AWrongCreatorOnAnImportedOrderMakesTheReconcileExitTwo"
        status: pass
    human_judgment: false
  - id: D2
    description: "A wrong created, last-changed or status-changed value on an order fails the reconcile"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AStampOfAnOrderThatDiffersByItselfIsNamed, ATiedGroupStaysBelowTheNextStoredTime, TheLatestDateOnAPartOfAnOrderIsItsStatusChangedTime"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AnImportedOrdersStampsAreReadFromTheTarget"
        status: pass
    human_judgment: false
  - id: D3
    description: "A wrong person, time, count or status on the status history line fails the reconcile"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AStatusHistoryThatDiffersNamesThePart"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AMovedStatusHistoryRowOfAnImportedOrderMakesTheReconcileExitTwo"
        status: pass
    human_judgment: false

duration: 27min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 19: The reconcile checks an order's times and its status history Summary

*Created: 2026-12-24T01:28:00-06:00 · Updated: 2026-12-24T01:28:00-06:00*

**A wrong time or person on an imported order, or on its status history line, now fails the reconcile, and all three outputs say how many records were compared.**

## Performance

- **Duration:** about 27 min
- **Started:** 2026-12-24T07:01:43Z
- **Completed:** 2026-12-24T07:28:00Z
- **Tasks:** 3
- **Files changed:** 9

## Accomplishments

- New line: `People and times: {n} records compared, {m} differences.` A check that compared nothing shows 0.
- Each order is compared on created by, created time, last changed by, last changed time and status-changed time. Orders that share a stored time use the tie rule.
- Each order's history must be one row, from nothing to the legacy status, by the updater or the holder, at the status-changed time.
- The expected values come from the raw legacy rows. The reconciler independence test passes.

## Task Commits

1. **Task 1 (tracer)**
   - `8e447cc0` test(17-19): add failing test for the compared record count line
   - `ae2eb276` feat(17-19): print how many records the people and times check compared
2. **Task 2**
   - `30cc75b3` test(17-19): add failing tests for the stamps of an order
   - `b36efba3` feat(17-19): check the created, last-changed and status-changed times of an order
3. **Task 3**
   - `c0013e5f` test(17-19): add failing tests for the status history of an order
   - `d3f55c66` feat(17-19): check the status history line of every imported order
   - `492b5449` test(17-19): expect the history line too for a named updater

The tracer gate ran after `ae2eb276`: the Task 1 verify command passed again (74 of 74), so Task 2 started.

## TDD record

| Task | RED | GREEN |
|---|---|---|
| 1 | 74 total, 2 failed: no count line on screen or in the summary | 74 of 74 |
| 2 | 96 total, 16 failed | 96 of 96 |
| 3 | 87 total, 16 failed | 61 of 61 (two classes) after the test fix below; whole project in Final checks |

`gsd_run check tdd-red-evidence` on the JUnit report of one target test per task gave `RED_EVIDENCE_OK`. Each target failed on its own assertion (Task 3: `outcome.ExitCode should be 2 but was 0`).

Five negative cases passed on their first run. Four were shown to be able to fail (see below). `AnOrderWithNoDateOrNoTargetOrderGivesNoLineHere` was not: the skip it covers came with 17-01.

### Mutation checks

Each comparison was removed or changed once, the named test failed, and the file was restored byte for byte. Nothing of this is committed.

| Temporary change | Failed |
|---|---|
| Stop comparing created time, last changed by, last changed time, status-changed time (one at a time) | the matching row of `AStampOfAnOrderThatDiffersByItselfIsNamed` |
| Count deleted payments, `DiscountDate`, company expenses | the matching row of `ADateThatIsNoPartOfTheImportedOrderDoesNotCount` |
| Always step tied orders by 1 ms | `ATiedGroupStaysBelowTheNextStoredTime` |
| Stop comparing history from status, to status, person, time (one at a time) | the matching row of `AStatusHistoryThatDiffersNamesThePart` |
| Report nothing for a wrong row count | its `no row`, `two rows` and `not read` rows |
| Take the expected history status from the target order | `AWrongOrderStatusIsReportedOnceByTheRowCheck` |

## Final checks

| Check | Result |
|---|---|
| `dotnet build Csps.slnx -warnaserror` | 0 warnings, 0 errors |
| `tests/Csps.LegacyMigration.Tests` (whole project, on `492b5449`) | 854 of 854 passed, 0 skipped (5m 37s) |
| `tests/Csps.ArchitectureTests` (extra, on this branch only) | 850 of 850 passed |
| Long dash in added lines | none |
| `gitleaks git --staged` before each commit | no leaks found |

Acceptance criteria:

| Criterion | Result |
|---|---|
| `PeopleAndTimesLine` in `CommittedSummary.cs` and in `PrivateReport.cs` | 1 and 1 |
| `StatusChangedAtUtc` in `CspsSide.cs` at least 2 | pass (3 after Task 2) |
| Removing any one of the four fields fails a Theory row | pass, tried once per field and undone |
| The kit holds the stamps as written values and calls no import rule | pass |
| `order.StatusChanges` in `CspsSide.cs` | 1 |
| `git diff --name-only 062bd8c4` over the Phase 16 folder and `LegacyRehearsalRecordTests.cs` | prints nothing |
| Clean fake import prints a count above 0 and exits 0 | pass: 3 records compared, 0 differences |

## Decisions Made

None beyond the plan. No owner decision was needed.

## Deviations from Plan

**1. [Rule 1 - Bug] Wrong expectation in my own test.** `ANamedUpdaterIsExpectedAtTheStatusChangedTime` expected only the order line before the target was set. A named updater also made the history line, so two lines are right. Found by the whole-project run (854 total, 1 failed), fixed in `492b5449`. The check itself was not changed.

**2. Record fields in the test commits.** `30cc75b3` and `c0013e5f` add the new fields without reading or comparing them, so the tests compile and fail on assertions.

**3. More test cases than listed.** One case per dated part, a company expense case, two wrong fields on one line, and a wrong order status reported once.

**Total deviations:** 1 auto-fixed bug (test only). No scope change.

## Issues Encountered

No flaky test was seen.

## Notes for later plans

- `PeopleAndTimesCompared` counts orders only. 17-03 adds the rows inside each order and company expenses, and should add them to the count, because the line says "records".
- The line's "differences" counts report lines. One order can give two: `order: ...` and `status history: ...`. A wrong updater or status-changed time shows on both when it is wrong in both places.
- `AttributionComparison` has `CreatedTimes`, `AsUtc` and `Report(lines, subject, record, checks)` ready for child rows.
- A later date on an item, payment or expense in a test now moves the expected status-changed time. `ReconcileTestSides.Stamp` sets the order's two times and its history time.
- A legacy status word with no CSPS status gives the older `Order rows` line and also `status history: to status differs`.
- `CUT-01` and `CUT-02` are copied into the frontmatter as the template asks. They are not finished. `REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` were not touched.

## Known Stubs

None.

## Next Phase Readiness

Ready for 17-03 and 17-20.

---
*Phase: 17-legacy-data-cutover*
*Completed: 2026-12-24*

## Self-Check: PASSED

The 9 changed files and this summary exist. All 7 commits are on the branch.
