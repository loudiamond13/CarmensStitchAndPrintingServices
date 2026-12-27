---
phase: 17-legacy-data-cutover
plan: 26
subsystem: migration-tool
tags: [legacy-import, money-transfers, resume, audit, tdd]
created: 2026-12-26T23:27:00-06:00
updated: 2026-12-26T23:27:00-06:00
requires:
  - phase: 17-legacy-data-cutover (17-25)
    provides: "the import writes the old money transfers in one transaction"
  - phase: 17-legacy-data-cutover (17-CONTEXT D-36, D-38)
    provides: "transfers are imported; only some of them there means stop and add nothing"
provides:
  - "TransferPresence: none, all or some of the old transfers are in the target"
  - "The transfers and the closing audit entry are saved together or not at all"
  - "The refusal of a full target, the dry run, the receipt and the audit counts all know the transfers"
affects: [17-28, 17-31, 17-33]
actuals:
  tokens: 22611
  tasks: 3
  commits: 6
plan_head_before: 7f215598be8e069a7d666304986bc30034ccca18
plan_head_after: 61d71abc8b3cbacbf5cdcda37631d0526809ab1e
tech-stack:
  added: []
  patterns:
    - "Read again after the lock, inside the write transaction, before adding rows that have no key of their own"
key-files:
  created:
    - tools/Csps.LegacyMigration/Planning/TransferPresence.cs
    - tests/Csps.LegacyMigration.Tests/TransferPresenceTests.cs
    - tests/Csps.LegacyMigration.Tests/TransferResumeTests.cs
  modified:
    - tools/Csps.LegacyMigration/Planning/TargetFacts.cs
    - tools/Csps.LegacyMigration/Importing/TransferImporter.cs
    - tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Importing/OrderImporter.cs
    - tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs
    - tools/Csps.LegacyMigration/Guards/RunFingerprints.cs
key-decisions:
  - "The created time alone marks a row as an old transfer, not the creator and the created time: an old person who got another account must stop the run, not double the money"
  - "The importer writes transfers only when they are the closing unit, so they can never be saved without the audit entry"
requirements-completed: []
coverage:
  - id: D1
    description: "Wherever a run stops, the next runs leave each old transfer in the target once"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TransferResumeTests.cs#WhereverARunStopsTheNextRunsLeaveEachTransferOnce"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TransferResumeTests.cs#TwoRunsThatSaveTheTransfersAtTheSameTimeSaveEachOnce"
        status: pass
    human_judgment: false
  - id: D2
    description: "Only some of the old transfers there, or changed ones, stops the run and adds nothing"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/TransferPresenceTests.cs"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/TransferResumeTests.cs#SomeTransfersFoundOnlyInsideTheWriteFailTheRunAndNoneIsAdded"
        status: pass
    human_judgment: false
  - id: D3
    description: "The dry run and its receipt take the transfers into account"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs#AnImportAfterTheOldTransfersWereAddedSinceTheDryRunIsRefusedUntilANewDryRun"
        status: pass
    human_judgment: false
duration: 60min
completed: 2026-12-26
status: complete
---

# Phase 17 Plan 26: A second run never doubles a transfer Summary

*Created: 2026-12-26T23:27:00-06:00 · Updated: 2026-12-26T23:27:00-06:00*

**The import can now be run again after any stop, and each old money transfer ends up in the target once. All transfers are saved with the closing audit entry in one transaction, after a second look at the target behind the app's own money lock.**

This was tested with made-up data on throwaway databases only. The tool was not run on the real backup or on the live site.

## What the tool does now

| What the target holds | Dry run | Import |
|---|---|---|
| None of the old transfers | says they would be imported | adds all of them |
| All of them | says they are skipped | adds none; refused when the orders and expenses are there too |
| Only some, or changed ones | stops, exit code 2 | stops, exit code 2, nothing written |
| Some of them, seen only while saving | not possible | exit code 1, no transfer added; the orders and expenses of that run stay |

The sentence for "some" is: "Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again."

**How the tool knows an old transfer.** The created time of an imported transfer is the old transfer date. No transfer made in CSPS has such a time. Each row with an old time must then match one old transfer on every value: from, to, amount, date, note, hand-over flag, creator, created time, updater and updated time. Two equal old rows need two rows in the target.

**A transfer deleted in the app still counts as there.** It is not brought back. For such a row the updater and the updated time are left out, because the delete wrote them.

**A transfer removed for good leaves no row behind.** If one of them was removed for good, the tool sees "some" and stops. If all of them were removed for good, the tool cannot tell and would bring each one back once. The dry run says so first: "would be imported". Nothing is doubled.

## Every stop point

Each case ran against a real LocalDB database and read the number of transfers from it.

| The first run stops | Transfers after it | After the next run |
|---|---|---|
| before the first order | 0 | 2 |
| at the stop limit | 0 | 2 |
| cancelled between the company expenses and the transfers | 0 | 2 |
| cancelled while saving the transfers | 0 | 2 |
| error while saving the audit entry | 0 | 2 |
| after the end | 2 | 2 (refused as full) |

Also tested: two runs that save at the same time (2 transfers, 1 entry), and transfers that arrive from elsewhere before or during the write.

The lock was proven once by hand: with the lock line taken out, the second of two runs also saved its 2 transfers (`Imported = 2`, expected 0). The line was put back before the commit.

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. A broken run and its repeat | d1673a0a | 4ca21eec |
| 2. None, all or some | 6971bcb4 | c963ab9c |
| 3. Dry run, receipt and stop option | 5ae6d19e | 61d71abc |

## RED and GREEN

**Task 1.** RED: `total: 1, failed: 1`. Expected `Target { Orders = 3, CompanyExpenses = 1, Transfers = 0 }`, but was `CompanyExpenses = 0`: the audit entry still closed the expense batch, before the transfers. GREEN: `total: 1, failed: 0` and `total: 77, failed: 0` (RunAuditEntryTests, ImporterTests, TransferImportTests).

**Task 2.** RED: `total: 28, failed: 20` in the pure cases and `total: 10, failed: 5` in the database. Four of the five failed because "some" was taken for "all". The fifth, `ATimeWithAFractionAndAnUpdaterAreFoundAgain`, failed on a mistake in its own setup (too many digits for the old date column). That is not a valid RED. The setup was corrected before the commit and the test then passed, so it guards the behavior but had no RED of its own. GREEN: `total: 28, failed: 0` and `total: 10, failed: 0`.

**Task 3.** RED: `total: 20, failed: 1` (the dry run said 2 would be imported, 0 skipped) and `total: 1, failed: 1` (an old receipt still opened the import: `should be 2 but was 0`). The other new cases, for the stop limit, the mirror runs and the stop points, passed at once, because Tasks 1 and 2 already built that part. GREEN: `total: 132, failed: 0` for the six named classes.

The RED evidence check gave `RED_EVIDENCE_OK` for the named test of each task. It first refused Task 1 only because the test name was not written with its namespace.

**Tracer gate.** The Task 1 test passed end to end after the change, before any Task 2 change in the tool.

## Final run, on 61d71abc

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.LegacyMigration.Tests | 1027 | 0 | 0 |
| Csps.ArchitectureTests | 906 | 0 | 0 |

No flake was seen.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `transfers=` in RunAuditEntry.cs at least 1 | 1 |
| The number of transfers is read from the database after each of the three runs | met |
| The delete runs through `DeleteMoneyTransferHandler` | met, 1 line |
| The "some" sentence is in TargetFacts.cs | 1 |
| Each state has a case for every field the match reads | met; the ten fields are named above |
| `ARunWithOnlyAnExpenseLeftClosesWithNoTransfer` exists | 1 |
| `transfer\|` in RunFingerprints.cs at least 1 | 1 |
| Nothing changed in `src` since 6013899c | met, the list is empty |

For "none", one case covers all fields at once: a transfer staff made with the same values in every field, but its own created time.

## Deviations from Plan

1. **[Rule 2] The created time alone marks an old transfer.** The plan named the creator and the created time together. With that pair, an old person who later gets another account would make every old transfer look absent, and the next import would double the money. Now such a target is "some, or changed ones", and the run stops with the D-38 sentence. A database test holds it: `AnOldPersonWhoGotAnotherAccountAfterTheImportDoesNotDoubleTheTransfers`. The change only makes the tool stop more often.
2. **The states are an enum of their own**, `TransferState`, in the same file. `TransferPresence.Of` gives it back.
3. **The older tests changed as the plan named them.** The audit text and the closing unit got the new count or argument, and `TheClosingUnitIsTheLastRecordTheRunWillSave` got 4 more cases. Nothing was weakened.

No file outside the plan's list was changed.

## For the next plans

- **All plans of this wave:** the `RunCounts` and `ClosingEntry` constructors, `EntryWasLost` and `TargetFacts` have a new argument each. A test in another worktree that builds one of them needs it after the merge.
- **17-31, 17-33:** a run that finds all the transfers only while saving prints the lost-entry sentence and ends with exit code 1. The transfers are there once, and the next import is refused as full.
- **17-33:** `RunProgress.TransfersSaved` still waits for its place in the "Saved so far" line.
- The comment on `MoneyTransfer.Import` in `src` still says that the tool does not call it and that a transfer has no re-run key. `src` was off limits here.

## Known Stubs

None.

## Self-Check: PASSED

The three new files exist and all six commits are on this branch.
