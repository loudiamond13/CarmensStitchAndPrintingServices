---
phase: 17-legacy-data-cutover
plan: 30
subsystem: migration-tool
tags: [legacy-reconcile, money-on-hand, attribution, reports, tdd]
created: 2026-12-27T00:02:00-06:00
updated: 2026-12-27T00:14:11-06:00
requires:
  - phase: 17-legacy-data-cutover (17-28)
    provides: "the old and the stored money transfers on both sides of the check"
  - phase: 17-legacy-data-cutover (17-CONTEXT D-33, D-35, D-36)
    provides: "who the old staff are in CSPS, and that transfers count in money on hand"
provides:
  - "MoneyOnHandComparison: four figures per person, compared with the old data"
  - "ReconcileArea.MoneyOnHand and ReconciliationResult.MoneyOnHandLine"
  - "The private report's table Money on hand, with the transfers and whether each person is the same"
affects: [17-31, 17-32, 17-33]
actuals:
  tokens: 12832
  tasks: 2
  commits: 5
plan_head_before: 84c5cd95cb33ebcbe1610dcdc1df94a1de68c110
plan_head_after: da58c6488d462d32d8bf0cd6d87d2de01ae2f7a9
tech-stack:
  added: []
  patterns:
    - "Both sides are added up the same way from their own rows, then compared figure by figure"
key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/MoneyOnHandComparison.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileMoneyOnHandTests.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
    - tools/Csps.LegacyMigration/Reconciliation/LegacyPersonLookup.cs
    - tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs
    - tools/Csps.LegacyMigration/Reports/PrivateReport.cs
    - tools/Csps.LegacyMigration/Reports/CommittedSummary.cs
    - tests/Csps.LegacyMigration.Tests/ReportTests.cs
key-decisions:
  - "Money of a deleted order or a deleted company expense does not count, because the site does not count it"
  - "An account that holds imported money but has no old user is listed too, and fails the check"
requirements-completed: []
coverage:
  - id: D1
    description: "Each person's received, paid, transfers in and transfers out are compared with the old data, and one record moved to the other person fails"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileMoneyOnHandTests.cs#EachFigureAndTheChangeAreTheOnesWorkedOutByHand"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileMoneyOnHandTests.cs#ARecordGivenToTheOtherPersonFailsForBoth"
        status: pass
    human_judgment: false
  - id: D2
    description: "After a real import of the fake data the figures equal the app's own reader, also after deletes on the site"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileMoneyOnHandTests.cs#AfterARealImportTheFiguresAreTheOnesTheAppShows"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileMoneyOnHandTests.cs#AfterDeletesInTheTargetTheFiguresAreStillTheOnesTheAppShowsAndTheCheckFails"
        status: pass
    human_judgment: false
  - id: D3
    description: "The private report shows each person's figures; the public summary and the screen show only the count"
    requirement: "CUT-03"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReportTests.cs#TheMoneyTableShowsTheTransfersAndWhetherItIsTheSame"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReportTests.cs#TheSummaryHasOnlyTheCountOfTheMoneyOnHand"
        status: pass
    human_judgment: false
duration: 45min
completed: 2026-12-27
status: complete
---

# Phase 17 Plan 30: Each person's money on hand is compared and shown Summary

*Created: 2026-12-27T00:02:00-06:00 · Updated: 2026-12-27T00:14:11-06:00*

**The check now works out each matched person's money on hand from the old data and compares it with CSPS. The private report shows the figures. The public files show only a count.**

This was tested with made-up people on throwaway databases only. The tool was not run on the real backup or on the live site.

## Accomplishments

- Four figures per person are compared: received, paid, transfers in and transfers out. Two mistakes that cancel out in the total still fail.
- Every matched person is listed, also one with no money.
- After a real import of the fake data, the figures equal what the app's own reader gives.
- The check still uses no import code and no balance code of the app.
- The public summary and the screen hold no name, id or amount. A planted name still stops the summary.

## Text for the guides (17-33)

The header row of the table in the private report, under `Money on hand`:

```
| Person | Received | Paid | Transfers in | Transfers out | Change | Same as the old data |
```

The last column says `yes`, or `no:` and the figures that differ, for example `no: received, transfers in`. The rows are sorted by name.

The two new lines above the table:

> Money on hand: {n} people compared, {m} differences.

> Imported records only. The change is what the person received, less what they paid, plus the transfers to them, less the transfers from them. Deleted records do not count (17 D-36).

The first line is also on the screen and in the public summary. On the screen it replaces `People whose money on hand changes: {n}.`

A difference is listed under `Rejected` in the area `Money on hand`, as `one matched person` or `one account with no old user`. It never holds a name.

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. A wrong person fails the check | dd7a115f | 55a5a29f |
| 2. The report shows the figures, the summary only the count | d609ca86 | f7d7df4f |

One more commit, da58c648, brings the end-to-end test in line with the new area.

## RED and GREEN

**Task 1.** RED: `total: 57, failed: 13`. The change by hand should be -194.5 and 774.5, but was 680 and -100, without the transfers. A moved record gave no line at all. GREEN: `total: 220, failed: 0`, with the independence scan and the older reconcile tests.

**Task 2.** RED: `total: 59, failed: 6`. The table had four columns, and the summary had no count line. GREEN: `total: 87, failed: 0`.

The RED evidence check gave `RED_EVIDENCE_OK` for both. In each, the named test failed on the planned figure or row.

Two cases passed at once and had no RED of their own: records of someone without an account are not listed, and a planted name stops the summary. They guard behavior that was already there.

In Task 1 the RED cases checked received, paid and the change. The transfers in and out were added to the same cases with the GREEN commit, because the old record had no such fields and the tests would not have compiled.

**Tracer gate.** The Task 1 classes were green before the Task 2 tests were committed.

**First full run, on f7d7df4f.** `total: 1160, failed: 1`. The end-to-end test moves one column at a time and expected one difference. A moved receiver or payer now rightly gives two: one under `People and times` and one under `Money on hand`. The test now expects exactly that (da58c648). It was not a flake.

## Final run, on da58c648

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.LegacyMigration.Tests | 1160 | 0 | 0 |
| Csps.ArchitectureTests | 906 | 0 | 0 |

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `MoneyOnHand` in ReconciliationResult.cs is at least 2 | 5 |
| One test compares the figures with `IStaffMoneyReader.GetSumsAsync` after a real import | met, two tests |
| `Transfers in` in PrivateReport.cs is at least 1 | 1 |
| `TheMoneyTableShowsTheTransfersAndWhetherItIsTheSame` is in ReportTests.cs | 1 |
| The summary quotes the header row and the two new sentences | met |
| Nothing changed in `src` | met |

## Deviations from Plan

1. **[Rule 1] Deleted orders and deleted company expenses no longer count.** The old code counted them, but the site does not, so the report could show another figure than the app. This needed one field, `Deleted`, on the company expense in `CspsSide.cs`, which is not in the plan's list.
2. **[Rule 2] An account with no old user is compared too.** If imported money lands on such an account, it is listed and the check fails. Without this, that person's money page would hold wrong money with nothing in the report. Its line reads `one account with no old user`, because it is not a matched person.
3. **[Rule 3] Four test files outside the plan's list.** `ReconcileTransferTests.cs` and `ReconcileAttributionTests.cs` list every difference, and a moved record now also gives lines under `Money on hand`. Eight assertions leave that area out; the new tests cover it. `ReconcileCompanyExpenseTests.cs` has the new area name in its list of names. `EndToEndTests.cs` expects the extra line for the three columns that name a receiver or a payer.

## For the next plans

- **17-32 and the rehearsal:** with the people of D-35, the line should say `4 people compared, 0 differences`. A lower number means an account is missing or did not match.
- **17-33:** `docs/operations/legacy-rehearsal.md` says of `Money on hand` "The change each matched staff member gets (16 D-15). Check it by eye." The tool now checks it as well. `legacy-cutover.md` still speaks of "the matched person", for one person.
- **Imported records only.** A payment or expense that staff record on the site is not in the table, but it is on the person's money page. The two are equal only when no such records exist. A transfer recorded by staff is in the table and fails the check (17-28).

## Known Stubs

None.

## Self-Check: PASSED

The two new files exist and all five commits are on this branch.
