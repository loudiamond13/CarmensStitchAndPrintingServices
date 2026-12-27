---
phase: 17-legacy-data-cutover
plan: 28
subsystem: migration-tool
tags: [legacy-reconcile, money-transfers, attribution, tdd]
created: 2026-12-26T23:16:00-06:00
updated: 2026-12-26T23:16:00-06:00
requires:
  - phase: 17-legacy-data-cutover (17-25)
    provides: "the import writes the old money transfers"
  - phase: 17-legacy-data-cutover (17-CONTEXT D-36)
    provides: "old transfers are imported and count in money on hand"
provides:
  - "The reconcile compares every old money transfer with CSPS, field by field"
  - "LegacySide.Transfers (full rows), CspsTransfer, CspsSide.Transfers"
  - "TransferComparison, ReconcileArea.Transfers, ReconcileSum.Transfers"
  - "Six explained classes, none about transfers"
affects: [17-30, 17-31, 17-32, 17-33]
actuals:
  tokens: 15745
  tasks: 2
  commits: 6
plan_head_before: 7f215598be8e069a7d666304986bc30034ccca18
plan_head_after: 6dea0473d5feb18bcc255408b85db6ff76715f82
tech-stack:
  added: []
  patterns:
    - "Rows with no legacy id: match equal rows as a counted set, then pair the rest by the most equal fields"
key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/TransferComparison.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTransferTests.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/LegacySide.cs
    - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
    - tools/Csps.LegacyMigration/Reconciliation/TargetReadContext.cs
    - tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs
    - tools/Csps.LegacyMigration/Reconciliation/ExplainedClasses.cs
    - tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs
key-decisions:
  - "A transfer side whose old name has no matched account can never be right, so the Legacy holder as a side always fails"
  - "ReconcileTestSides.Clean() has no transfers; WithTransfers() adds two matched people and three transfers"
requirements-completed: []
coverage:
  - id: D1
    description: "After a real import the transfers are counted, summed and compared, and a missing one fails"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileTransferTests.cs#AfterARealImportTheTransfersAreCountedSummedAndCompared"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileTransferTests.cs#ATransferDeletedFromTheTargetFailsTheCountAndTheSum"
        status: pass
    human_judgment: false
  - id: D2
    description: "Each of the eleven fields, changed alone, gives exit code 2 and is named"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileTransferTests.cs#EachChangedFieldOfATransferIsNamed"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileTransferTests.cs#AStoredNoteHandOverFlagAndRemovalAreReadFromTheTarget"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every text read from a transfer is kept out of the public summary"
    requirement: "CUT-03"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileReadValuesTests.cs#AValueReadFromEachSourceIsRefusedInTheSummary"
        status: pass
    human_judgment: false
duration: 40min
completed: 2026-12-26
status: complete
---

# Phase 17 Plan 28: The check compares every transfer Summary

*Created: 2026-12-26T23:16:00-06:00 · Updated: 2026-12-26T23:16:00-06:00*

**The reconcile now compares every old money transfer with CSPS, field by field, by its own rules. A missing, extra, doubled, removed or moved transfer fails the result.**

This was tested with made-up data on throwaway databases only. The tool was not run on the real backup or on the live site.

## Accomplishments

- The count and the sum of the transfers are measured. The class that explained every old transfer as left out is gone.
- Equal rows are matched first, one for one. The rest are paired by the most equal fields, so a wrong field is named.
- Transfers are in the `People and times: {n} records compared` count.
- A difference names the old transfer by number and the field by name. It holds no person and no amount.
- All text read from a transfer is in the leak check of the public summary.
- The check still uses no import code. Its scan covers the new file and passes.

## The eleven fields

| Field | Area in the report |
|-------|--------------------|
| amount | Money transfers |
| date | Money transfers |
| note | Money transfers |
| hand-over flag | Money transfers |
| removed | Money transfers |
| from | People and times |
| to | People and times |
| created by | People and times |
| created time | People and times |
| last changed by | People and times |
| last changed time | People and times |

A wrong amount also fails the sum. An empty creator is also listed under Attribution. A missing or extra transfer is listed under Money transfers.

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. Transfers are counted, summed and compared | 6e558f93 | 40755a42 |
| 1. Transfer text is kept out of the public summary | 50d5ca57 | 7d136911 |
| 2. Each wrong field is named | 1654b756 | 6dea0473 |

## RED and GREEN

**Task 1, compare.** RED: `total: 116, failed: 8`. After one transfer was deleted from the target, `outcome.ExitCode should be 2 but was 0`: the check passed. GREEN: `total: 69, failed: 0` and `total: 250, failed: 0`.

**Task 1, leak check.** RED: `total: 31, failed: 5`, exactly the five new sources. The summary was written with the planted text in it. GREEN: `total: 33, failed: 0`.

**Task 2.** RED: `total: 29, failed: 25`. A wrong field already failed the check, but as `missing in CSPS` plus `not in the old system`. The line that names the field was not there. GREEN: `total: 29, failed: 0`.

Three Task 2 cases passed at once, because Task 1 already built that part: a transfer stored twice, two equal old transfers, and an updater with no time or a time with no updater. They guard the behavior but had no RED of their own.

The RED evidence check gave `RED_EVIDENCE_OK` for all three.

**Tracer gate.** All classes of Task 1's check were green before Task 2 was committed.

## Final run, on 6dea0473

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.LegacyMigration.Tests | 1008 | 0 | 0 |
| Csps.ArchitectureTests | 906 | 0 | 0 |

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `transfers-skipped` in ExplainedClasses.cs is 0 | 0 |
| `TransferCount` in LegacySide.cs is 0 | 0 |
| The five new sources are in ReconcileReadValuesTests.cs | 5 |
| `EachChangedFieldOfATransferIsNamed` is in ReconcileTransferTests.cs | 1 |
| The summary lists the eleven fields and their areas | met |
| Nothing changed in `src` since 6013899c | met, the list is empty |

## Deviations from Plan

1. **[Rule 3] Three test files outside the plan's list.** `ReconcileAgreementTests.cs` (two lines) and `SampleOrdersTests.cs` (one line) pass an empty list where they passed the count 0. `ReconcileCompanyExpenseTests.cs` has the new area name in its list of names.
2. **Task 1 has two RED and GREEN pairs.** The leak check cases need the new rows to exist before they can compile, so they came second.
3. **A stricter rule for from and to.** When an old name has no matched account, no stored account counts as right. So the check cannot agree with a wrong import that used the Legacy holder. The import refuses such a transfer too.

## For the next plans

- **The check expects no transfer in CSPS but the imported ones.** Transfers have no legacy mark, so one that staff record on the site is reported as `not in the old system`. Run the reconcile before anyone records a transfer. This matters for the runbook (17-33).
- **17-30:** use `ReconcileTestSides.WithTransfers()`: people `Ada` and `Bea`, both matched, three transfers. `CspsTransfer.Deleted` marks a removed one. The count and the sum include removed ones, money on hand must not.
- **17-31:** `docs/operations/legacy-rehearsal.md` still says that the people and times count holds orders, their rows and company expenses. Transfers are in it now.
- **The printed lines** are now `Money transfers: legacy {n}, CSPS {n}, explained 0, unexplained 0.` and `Sum of money transfers: match.`
- **Rounding:** the "Rounding to two decimals" list has no line for transfers. An amount that rounding would change still fails, as `amount`.
- The rehearsal sign-off D-22 was for an older tool, so the new check needs a new rehearsal and sign-off (D-34).

## Known Stubs

None.

## Self-Check: PASSED

The two new files exist and all six commits are on this branch.
