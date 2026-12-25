---
phase: 17-legacy-data-cutover
plan: 20
subsystem: testing
tags: [dotnet, xunit, reconciliation, legacy-import, tdd]
created: "2026-12-24T02:35:00-06:00"
updated: "2026-12-24T02:41:00-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: "17-01, 17-19 and 17-03: the people and times check, the person lookup and their test helpers"
provides:
  - "A real fake import where moving any one of 32 checked columns fails the reconcile"
  - "Tests that require the import and the check to give the same people and times from the same rows"
  - "Proof that the independence scan covers the files of the new check"
affects: [17-07]

actuals:
  tokens: 8085
  tasks: 2
  commits: 4
plan_head_before: f902099062b3a761a24c26b5b813085cf2569307
plan_head_after: c788f88388676e93bd51e52b7c00415040fad7e2

tech-stack:
  added: []
  patterns:
    - "The columns a check reads are a test data list; each is moved in the database and put back"

key-files:
  created: []
  modified:
    - tests/Csps.LegacyMigration.Tests/EndToEndTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileAgreementTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileStaffMatchTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs
    - .planning/phases/17-legacy-data-cutover/17-VALIDATION.md

key-decisions:
  - "The end-to-end case matches only the third fake user to a staff account, because the other two make the money transfers"
  - "It adds one company expense paid by that user, so who paid a company expense is also a real account"
  - "No hole was found, so no product code changed"

patterns-established:
  - "An outside test may run both the import and the check; the check itself may not use the import"

requirements-completed: [CUT-01, CUT-02]

coverage:
  - id: D1
    description: "A clean fake import passes the reconcile, and moving any one checked column in the database fails it"
    requirement: CUT-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/EndToEndTests.cs#MovingAnyOneCheckedColumnFailsARealReconcileAndPuttingItBackPasses"
        status: pass
    human_judgment: false
  - id: D2
    description: "The import and the check give the same times for tied orders, the last-changed pair and the status-changed time"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAgreementTests.cs#TheImportAndTheReconcilerAgreeOnTheCreatedTimesOfTiedOrders, TheImportAndTheReconcilerAgreeOnTheLastChangedPair, TheImportAndTheReconcilerAgreeOnTheStatusChangedTime"
        status: pass
    human_judgment: false
  - id: D3
    description: "The import and the check give the same staff account for every kind of person text"
    requirement: CUT-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileStaffMatchTests.cs#TheImportAndTheCheckGiveTheSameAccountForEveryKindOfPersonText"
        status: pass
    human_judgment: false
  - id: D4
    description: "The check shares no code with the import"
    requirement: CUT-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs#TheScanCatchesAnImportNamePlantedInAFileOfThePeopleAndTimesCheck"
        status: pass
    human_judgment: false

duration: about 25min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 20: The people and times check is proven from outside Summary

*Created: 2026-12-24T02:35:00-06:00 · Updated: 2026-12-24T02:41:00-06:00*

**On a real fake import, moving any one of 32 people and times columns makes the reconcile exit 2, and the import and the check give the same answers from the same made-up rows.**

No difference between the import and the approved rules was found. Neither side was changed. No product code changed at all.

## Performance

- **Duration:** about 25min
- **Completed:** 2026-12-24
- **Tasks:** 2
- **Test files changed:** 5

## Task Commits

1. **Task 1: move each checked column of a fake import** - `3bfadf1f` (test)
2. **Task 2: the import and the check agree, and share no code** - `be595552` (test)
3. **Review finding 17 IN-01** - `4052b10a` (test)
4. **Measured run time** - `c788f883` (docs)

## Review finding IN-01

Fixed in `4052b10a`. The order-only case is now `AnOrderStatusThatDiffersByItselfIsReportedByTheRowCheckOnly`. The new case `AStatusThatIsWrongOnTheOrderAndItsHistoryRowGivesOneLineInEachArea` gets two lines: one in `Order rows`, one in `People and times`. How differences are counted did not change. `17-REVIEW.md` was not edited.

## Columns moved in the end-to-end case

One real import of the fake data, then one reconcile per step. The clean reconcile exits 0 with `People and times: 15 records compared, 0 differences.` 15 is the sum of the kept orders, items, payments, discounts, order expenses and company expenses.

Each move gave `Reconciliation: 1 unexplained differences`, one difference in the count line, and `People and times` as the only area in the summary.

| Record | Column moved | Exit when moved | Exit when put back |
|---|---|---|---|
| order | CreatedById | 2 | 0 |
| order | CreatedAtUtc | 2 | 0 |
| order | UpdatedById | 2 | 0 |
| order | UpdatedAtUtc | 2 | 0 |
| order | StatusChangedAtUtc | 2 | 0 |
| status history | ChangedById | 2 | 0 |
| status history | ChangedAtUtc | 2 | 0 |
| status history | FromStatus | 2 | 0 |
| status history | ToStatus | 2 | 0 |
| item | CreatedById | 2 | 0 |
| item | CreatedAtUtc | 2 | 0 |
| item | UpdatedById | 2 | 0 |
| item | UpdatedAtUtc | 2 | 0 |
| payment | CreatedById | 2 | 0 |
| payment | CreatedAtUtc | 2 | 0 |
| payment | UpdatedById | 2 | 0 |
| payment | UpdatedAtUtc | 2 | 0 |
| payment | ReceivedByUserId | 2 | 0 |
| discount | CreatedById | 2 | 0 |
| discount | CreatedAtUtc | 2 | 0 |
| discount | UpdatedById | 2 | 0 |
| discount | UpdatedAtUtc | 2 | 0 |
| order expense | CreatedById | 2 | 0 |
| order expense | CreatedAtUtc | 2 | 0 |
| order expense | UpdatedById | 2 | 0 |
| order expense | UpdatedAtUtc | 2 | 0 |
| order expense | PaidByUserId | 2 | 0 |
| company expense | CreatedById | 2 | 0 |
| company expense | CreatedAtUtc | 2 | 0 |
| company expense | UpdatedById | 2 | 0 |
| company expense | UpdatedAtUtc | 2 | 0 |
| company expense | PaidByUserId | 2 | 0 |

## TDD Gate Compliance

The check was already built by 17-01, 17-19 and 17-03, so these tests passed on their first run. There is no RED commit and no `feat` commit, because no product code had to change.

To show the tests can fail, the check was broken one way at a time, the tests were run, and the file was restored with `git checkout`:

| Break made in the check | Result |
|---|---|
| Status history person not compared | end-to-end case failed (exit 0 where 2 was expected) |
| Who paid a company expense not compared | end-to-end case failed (exit 0 where 2 was expected) |
| Tie step never shrinks | 2 of 44 failed |
| A name with no time gets no time | 2 of 44 failed |
| A deleted payment counts for the status time | 1 of 44 failed |
| A shared display name takes the first user | 1 of 44 failed |

## Verification

Run on the final code commit `4052b10a`. The later commit changes one planning file only.

| Check | Result |
|---|---|
| `dotnet build Csps.slnx -warnaserror` | 0 warnings, 0 errors |
| `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests` | total 936, failed 0, skipped 0, 8 min 21 s |
| `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests` | total 270, failed 0, skipped 0, 17 s |

The two test projects ran at the same time, and another test run was active on this PC, so the time is on the slow side. No test failed or was run again.

The Task 1 verify command (`EndToEndTests` and `ReconcileAttributionTests`) ran before the Task 1 commit on the committed test file: total 125, failed 0, 3 min 19 s. The full run below repeats it on the final code commit.

## Acceptance criteria

| Criterion | Result |
|---|---|
| `grep -c 'People and times'` in `EndToEndTests.cs` is at least 1 (was 0) | 3 |
| Every moved column and its exit code is listed | table above |
| No diff since `062bd8c4` in `Importing`, `Planning`, `Csps.Legacy.Shared` or `src` | the command printed nothing |
| Full LegacyMigration run time quoted and written into `17-VALIDATION.md` | 8 min 21 s, written into `17-VALIDATION.md` |

## Deviations from Plan

None in what was built. Two details of the test data were chosen during Task 1:

- The first try matched two fake users to staff accounts. The import then rejected both money transfers (`transfer.outside-skip-class`) and wrote nothing. That is the approved rule (15 D-36, 16 D-01). So only the third fake user is matched.
- The fake data has no company expense paid by that user, so the test adds one. The fake data file itself is unchanged.

`AttributionComparison.cs` was listed as a file to change only if a hole was found. None was.

## For later plans

- 17-07 (the day of the move): the import stops if a person on either side of an old money transfer has a matched staff account. This is the approved rule, not a fault.

## Known Stubs

None.

## Next Phase Readiness

The D-07 and D-14 check is proven on the fake data. It has not been run on the real rows by this plan.

## Self-Check: PASSED

The six changed files exist and the four commits are on this branch.
