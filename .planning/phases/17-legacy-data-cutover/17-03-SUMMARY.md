---
phase: 17-legacy-data-cutover
plan: 03
subsystem: testing
tags: [dotnet, xunit, reconciliation, legacy-import, tdd]
created: "2026-12-24T02:05:46-06:00"
updated: "2026-12-24T02:05:46-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: "17-01: the people and times check and the person lookup. 17-19: order stamps, the count line and the test helpers"
provides:
  - "Items, kept payments, discounts and order expenses are compared on who and when, with receiver and payer"
  - "Company expenses are compared field by field on the same values"
  - "The compared count covers orders, rows inside orders and company expenses"
  - "RowMultiset and RowKey: the one shared row compare"
affects: [17-20]

actuals:
  tokens: 16345
  tasks: 2
  commits: 5
plan_head_before: d7d43564f5af17feb4b51f02af86f98da370eb57
plan_head_after: cf6c6f348221f6bc10893883bac4c953e811e659

tech-stack:
  added: []
  patterns:
    - "Rows with no legacy id are compared as a multiset: each people column alone, then whole rows, with and without the text"

key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/RowMultiset.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
    - tools/Csps.LegacyMigration/Reconciliation/OrderRowComparison.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs

key-decisions:
  - "The row check and the people check read row values through the same OrderRowComparison.Values methods"
  - "A kind of row whose count differs is skipped and not counted; the count check reports it"
  - "A company expense line reads like an order line: 'company expense: paid by differs'"

patterns-established:
  - "A test that moves a dated legacy row also sets that row's stored stamp"

requirements-completed: [CUT-01, CUT-02]

coverage:
  - id: D1
    description: "A wrong creator, created time, last-changed person or time, receiver or payer on a row inside an order fails the reconcile"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AWrongPersonOrTimeOnARowOfAnOrderIsNamed"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AMovedPersonOrTimeOnEachRowOfAnImportedOrderMakesTheReconcileExitTwo"
        status: pass
    human_judgment: false
  - id: D2
    description: "Two rows that swapped a receiver or person fail the reconcile, also when they differ only in text"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#SwappedReceiversOnTwoPaymentsAreUnexplained, ASwapIsStillReportedWhenATextAlsoChanged"
        status: pass
    human_judgment: false
  - id: D3
    description: "A wrong person or time on a company expense fails the reconcile, one line per expense"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AWrongPersonOrTimeOnACompanyExpenseIsNamed, TwoWrongFieldsOfACompanyExpenseShareOneLine"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AnImportedCompanyExpensesPeopleAndTimesAreReadFromTheTarget"
        status: pass
    human_judgment: false
  - id: D4
    description: "A moved amount, date or text, and a missing or extra row, give no second line in this area"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs#AMovedAmountDateOrTextGivesNoLineHere, AMissingOrExtraRowGivesNoLineHereAndItsKindIsNotCounted, AnotherCompanyExpenseValueOrIdGivesNoLineHere"
        status: pass
    human_judgment: false

duration: 21min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 03: The reconcile checks people and times on every other record Summary

*Created: 2026-12-24T02:05:46-06:00 · Updated: 2026-12-24T02:05:46-06:00*

**A wrong or swapped person or time on an item, payment, discount, order expense or company expense now fails the reconcile, and the compared count covers every one of them.**

## Performance

- **Duration:** about 21 min
- **Started:** 2026-12-24T07:44:46Z
- **Completed:** 2026-12-24T08:05:46Z
- **Tasks:** 2
- **Files changed:** 6 (1 new)

## Accomplishments

- Each row inside an order is compared on created by, created time, last changed by and last changed time. Payments add "received by" and order expenses add "paid by".
- Rows carry no legacy id in the target, so one line per order and kind names the fields. A swap gives "values are on other rows".
- Company expenses are paired by legacy id and compared on the same values and "paid by".
- On the clean test pair the count is 12: 2 orders, 3 items, 2 kept payments, 2 discounts, 2 order expenses and 1 company expense.
- The expected values come from the raw legacy rows. The reconciler independence test passes.

## Task Commits

1. **Task 1 (tracer): the rows inside an order**
   - `5cfab5a2` test(17-03): add failing tests for people and times on the rows inside an order
   - `52f0f225` feat(17-03): fail the reconcile for a wrong person or time on any row inside an order
2. **Task 2: company expenses**
   - `46fadb32` test(17-03): add failing tests for the people and times of a company expense
   - `8f28ebe3` feat(17-03): fail the reconcile for a wrong person or time on a company expense
   - `cf6c6f34` test(17-03): cover a swapped person when a text also changed

The tracer gate ran after `52f0f225`: the Task 1 verify command passed again (177 of 177), so Task 2 started.

## TDD record

| Task | RED | GREEN |
|---|---|---|
| 1 | 177 total, 43 failed | 177 of 177 |
| 2 | 149 total, 11 failed | 149 of 149 |

`gsd_run check tdd-red-evidence` on the JUnit report of one real-database test per task gave `RED_EVIDENCE_OK`.

- Task 1, `AMovedPersonOrTimeOnEachRowOfAnImportedOrderMakesTheReconcileExitTwo`: `outcome.ExitCode should be 2 but was 0`. The import and the first reconcile passed, then the moved values were not seen. That is the planned reason.
- Task 2, `AnImportedCompanyExpensesPeopleAndTimesAreReadFromTheTarget`: the created time and the last-changed values were read as empty. That is the planned reason.

The first classifier run for Task 1 said `INVALID_RED (no_target_test_failure)` because I named the test by its method only. The report writes the full class name. The same report with the full name gave `RED_EVIDENCE_OK`.

The negative cases (nothing to report) passed on their first run. Temporary changes below show they can fail.

`cf6c6f34` is a test with no product change. It passed at once, and fails when its rule is switched off.

### Mutation checks

Temporary switches were added to `AttributionComparison.cs`, run, and removed with `git checkout` of that file. Nothing of this is committed.

| Temporary change | Failed |
|---|---|
| Stop comparing one field of one kind (all 18 row fields and 5 company fields, one at a time) | at least 1 test each, including its own Theory row |
| Drop the swap rule "values agree, people do not" | nothing at first. `ASwapIsStillReportedWhenATextAlsoChanged` was added and fails |
| Drop the swap rule "values and text agree, people do not" | the payer-text case of `SwappedReceiversOnTwoPaymentsAreUnexplained` |
| Report a swap whenever whole rows differ | 12 tests, among them `AMovedAmountDateOrTextGivesNoLineHere` |
| Compare rows although the counts differ | 3 cases of `AMissingOrExtraRowGivesNoLineHereAndItsKindIsNotCounted` |

The "missing discount" case stays green under the last change, because it leaves no row to compare.

## Final checks

All on `cf6c6f34`.

| Check | Result |
|---|---|
| `dotnet build Csps.slnx -warnaserror` | 0 warnings, 0 errors |
| `tests/Csps.LegacyMigration.Tests` (whole project) | 905 of 905 passed, 0 skipped (5m 16s) |
| `tests/Csps.ArchitectureTests` (extra) | 862 of 862 passed, 0 skipped |
| Long dash in added lines | none |
| `gitleaks git --staged` before each commit | no leaks found |

Acceptance criteria:

| Criterion | Result |
|---|---|
| `struct RowKey` in `OrderRowComparison.cs` is 0 | 0 |
| `values are on other rows` in `AttributionComparison.cs` at least 1 | 1 |
| `ReconcileOrderRowTests` passes with no change to its expected lines | pass, file unchanged |
| `12 records compared` in `ReconcileAttributionTests.cs` at least 1 | 2 |
| Removing any one compared field makes a Theory row fail | pass, tried for all 23 and undone |
| No file of the import or the app changed | pass: only the reconciliation folder and two test files |

## Decisions Made

None beyond the plan. No owner decision was needed.

## Deviations from Plan

**1. Test data helper changed.** `ReconcileTestSides.Stamp` now also moves the items and discounts that were created with the order. So the two tie tests now expect an item line and a discount line next to the order line.

**2. Older tests got stamps.** `TheLatestDateOnAPartOfAnOrderIsItsStatusChangedTime` now expects the row's own line, then sets that row's stamp. `ADateThatIsNoPartOfTheImportedOrderDoesNotCount` sets the stamp of the discount or company expense it moves. No check was loosened.

**3. New counts in existing tests.** The count tests now expect 12 on the clean pair, and 14 on the fake import (15 with one added company expense).

**4. Record fields in the test commits.** `5cfab5a2` and `46fadb32` add the new fields without reading them, so the tests compile and fail on assertions.

**5. [Rule 2 - Missing test] One swap rule was untested.** Added in `cf6c6f34`.

**6. More real-database tests than listed.** One moves every people and time column on the rows of an imported order. The company test also moves all five columns. This proves the target read fills them.

**Total deviations:** 6, all in tests. No scope change.

## Issues Encountered

No flaky test was seen.

## Notes for later plans

- A moved legacy payment date or spent date in an in-memory test now also changes that row's expected created time. A moved stored date does not.
- "differences" on the count line still counts report lines, not records. One order can give up to six.
- When two rows of one kind trade a person while an amount also differs, this area stays quiet. `Order rows` reports the amount, so the run still fails.
- 17-20 moves each column in a real database. The two real-database tests here already move every column once.
- `CUT-01` and `CUT-02` are copied into the frontmatter as the template asks. They are not finished. `REQUIREMENTS.md`, `STATE.md` and `ROADMAP.md` were not touched.

## Known Stubs

None.

## Threat Flags

None.

## Next Phase Readiness

Ready for 17-20.

---
*Phase: 17-legacy-data-cutover*
*Completed: 2026-12-24*

## Self-Check: PASSED

The new file, the changed files and this summary exist. All 5 commits are on the branch.
