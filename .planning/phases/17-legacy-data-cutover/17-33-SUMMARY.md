---
phase: 17-legacy-data-cutover
plan: 33
subsystem: migration-docs
tags: [legacy-import, runbook, cutover, money-transfers, people, tdd]
created: 2026-12-27T00:57:46-06:00
updated: 2026-12-27T00:57:46-06:00
requires:
  - phase: 17-legacy-data-cutover (17-26)
    provides: "the transfers are saved last with the audit entry; the progress counts saved transfers"
  - phase: 17-legacy-data-cutover (17-27, 17-28, 17-30)
    provides: "the confirmed people of 17 D-35; the reconcile compares the transfers and the money on hand of 4 people"
  - phase: 17-legacy-data-cutover (17-31)
    provides: "the wording of the rehearsal guide for the transfers"
provides:
  - "The runbook of the day makes the three Admin accounts first, then counts, pauses the site and backs up"
  - "Every expected line, stop row and sign-off check includes the 6 transfers and the 4 people"
  - "A stopped run says how many money transfers it saved"
  - "The live dry run guide and the approved map say the same as the tool"
affects: [17-34, 17-35, 17-13]
actuals:
  tokens: 24440
  tasks: 3
  commits: 6
plan_head_before: 6f456fc8b1bc06224ce157860a425a81a4aa70ff
plan_head_after: dd573d57b5071746a791099fdd252401ca4af8ce
tech-stack:
  added: []
  patterns:
    - "Each button and label the runbook names is checked against the site's own copy file"
    - "A line in the map with an old ruling must also name the ruling that replaces it"
key-files:
  created: []
  modified:
    - docs/operations/legacy-cutover.md
    - docs/operations/legacy-live-dry-run.md
    - .planning/LEGACY-MAPPING.md
    - tools/Csps.LegacyMigration/RunLog.cs
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
    - tests/Csps.LegacyMigration.Tests/ImporterTests.cs
    - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
key-decisions: []
requirements-completed: []
coverage:
  - id: D1
    description: "The accounts come before the wait, the counts, the holding page and the backup, and are inactive after an undo"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheAdminAccountsComeBeforeTheCount"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#AfterAnUndoTheThreeAccountsAreInactive"
        status: pass
    human_judgment: true
    rationale: "The tests read the text. Only the owner can say if the steps are clear, and the day itself is still to come."
  - id: D2
    description: "The certificate, the backup file and the read-only restore are checked at the right moment"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheSiteCertificateIsLookedAtBeforeTheDayIsNamed"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheBackupIsComparedWithOlderOnes"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheOldDataIsMadeReadOnlyRightBeforeTheDryRun"
        status: pass
    human_judgment: true
    rationale: "The two new PowerShell blocks were tried with made-up names and files, not on the live site."
  - id: D3
    description: "Every tool line the owner can see on the day has its row and its next step"
    requirement: "CUT-03"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheRunbookQuotesTheToolExactly"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#WrongPeopleOrHalfTheTransfersAddNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "A stopped run names the saved money transfers"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ImporterTests.cs#AnInterruptedRunPrintsTheStepTheLastLegacyIdAndTheSavedCountsOnly"
        status: pass
    human_judgment: false
  - id: D5
    description: "The guide and the map say that the transfers are imported and that four people match"
    requirement: "CUT-03"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyDocsTests.cs#LiveDryRunStepsExpectTheTransfersAndTheFourPeople"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyDocsTests.cs#LegacyMappingNamesTheNewRulingWhereverAnOldOneIsReplaced"
        status: pass
    human_judgment: false
duration: 48min
completed: 2026-12-27
status: complete
---

# Phase 17 Plan 33: The day makes the accounts first and expects the transfers Summary

*Created: 2026-12-27T00:57:46-06:00 · Updated: 2026-12-27T00:57:46-06:00*

**The runbook now makes the three Admin accounts before the count, the holding page and the backup, and every line the owner checks on the day includes the 6 money transfers and the 4 people. The three lessons of 2026-12-26 are steps.**

The live site was not touched. Nobody opened `_local/` or used `--live`. The steps are text until the owner follows them.

## What the runbook does now

| Step | New |
|---|---|
| 1 | The fingerprint block asks for the server name, takes off `https://`, the path and the port, and stops on a name that does not fit, the masked one included. |
| 6 | The site's certificate is looked at first. If it was not renewed, Claude asks before the day is named (17 D-30). The Admins file is at hand, and the owner looks which accounts exist. |
| 7 | The owner makes the three accounts by email invitation, or activates them after an earlier try. Then the 10 minutes wait, the counts (4 users), the page. |
| 8 | A block compares the new backup file with every older one by SHA-256. Then the drill, with 4 users. |
| 9 | The old data is made read-only right before every dry run. The connection string has no `TrustServerCertificate=True`. Three count lines. |
| 10, 11 | Three count lines, 6 transfers, and `Money on hand: 4 people compared, 0 differences.` The reconcile runs before anyone records a transfer. |
| 12 | The owner compares the money of the four people with the signed rehearsal report. |
| 14 | The six old transfers are looked at on My Money. A line says why an audit entry can hold no orders after a resume. |
| 17 | No account is made here. The three open their link, set a password and sign in. |
| Stop table | New rows for a wrong account and for transfers that are only partly there. The row about an account made too early is gone. |
| After an undo | The three accounts are made inactive until the next try (17 D-39). |

The tool changed in one line: `Saved so far: 0 orders, 0 company expenses, 0 money transfers.`

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. The accounts first, and the three lessons | 073c75dc | 9075c1c2 |
| 2. The transfers and the four people in every line | 5dc2af7f | 34054cd1 |
| 3. The live dry run guide and the map | fc96bade | dd573d57 |

## RED and GREEN

**Task 1.** RED, LegacyCutoverRunbookTests: `Total: 59, Failed: 7`. GREEN: `total: 59, failed: 0`.

**Task 2.** RED, LegacyCutoverRunbookTests and LegacyCutoverRecordTests: `Total: 75, Failed: 10`, for example `The runbook must quote 'Money transfers: 6 would be imported, 0 skipped.'`. ImporterTests and ProgramTests: `Total: 58, Failed: 2`, because the line ended with `3 company expenses.`. GREEN: `total: 75, failed: 0` and `total: 58, failed: 0`.

**Task 3.** RED, LegacyDocsTests: `Total: 43, Failed: 4`, for example `'## MoneyTransfers' must say '17 D-36'`. GREEN: all pass in the final run.

The RED evidence check gave `RED_EVIDENCE_OK` for one target in each run.

Two new tests passed at once, because they guard something that was already right: `TheRunbookHoldsTheSignedPeopleAndTimesLine` and `RehearsalStepsQuoteTheMoneyOnHandLineOfTheTool`.

**Tracer gate.** After the Task 1 commit its tests and greps ran again and passed, before Task 2 began.

**The two PowerShell blocks** ran in Windows PowerShell 5.1 with made-up names and files. The server block took `https://win0000.site4now.net:8172/...` and refused the masked name, a `sql` name and an empty answer. The backup block said `Same as an older file: 0.` for a new file and `1.` for a copy, and stopped on a name that does not exist. The parts that call the host and GitHub were not run.

## Final run, on dd573d57

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.ArchitectureTests | 953 | 0 | 0 |
| Csps.LegacyMigration.Tests | 1160 | 0 | 0 |
| Csps.LegacyFitCheck.Tests (it also reads the map) | 507 | 0 | 2 |

The fit check ran just before the last commit, on the same files. This plan did not change its tests. No flaky test was seen. The migration tests took 13 minutes, because another worktree used the same LocalDB at the same time.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `Get-FileHash` in the runbook at least 1 | 2 |
| `17 D-39` and `17 D-35` in the runbook at least 1 | 2 and 3 |
| The runbook says in one place only when the accounts are made | met: **Add User** is there once, in step 7 |
| `Money transfers: 6` in the runbook at least 3 | 3 |
| `0 orders, 0 company expenses, 0 money transfers` at least 1 | 1 |
| Every line with 91 and 189 names the 6 transfers | met, a test holds it |
| `Money transfers: 6 would be imported, 0 skipped.` in the live dry run guide at least 1 | 1 |
| `17 D-36` in the map at least 1 | 13 |
| Nothing changed in `src` since 6013899c | met, the list is empty |

**The runbook lines with 91 and 189 together,** each with the 6 transfers: the resume line in step 9 (line 446), the pass line in step 11 (line 512) and the import row of the stop table (line 611). In steps 9 and 10 the three count lines stand below each other.

## Deviations from Plan

1. **Step 1 changed too.** The plan did not list it. The agent that started this plan asked for it: on the live day the block was pasted with the placeholder name still in it. The test `TheFingerprintBlockAsksForTheServerName` holds it.
2. **The audit log note is worded differently.** The plan's sentence could read as if the owner sees the counts. The audit log page shows only "Legacy data imported". Step 14 says so.
3. **One more case in the row of the lost summary entry.** If the resume then says that the database already holds the full import, the owner goes on to step 11.
4. **The live dry run guide now says never to import with `TrustServerCertificate=True`.** This matches the third lesson and step 9.

No file outside the plan's list was changed.

## For the next plans

- **17-35:** the runbook still says 952 compared records, the number of the signed rehearsal. The new rehearsal gives a new number. Change it in the runbook, in `ToolQuotes` and in `LegacyCutoverRecordTests`. `TheRunbookHoldsTheSignedPeopleAndTimesLine` fails until the runbook and the new signed summary agree.
- **17-35 and 17-13:** step 6 needs a sign-off with a ruling newer than 17 D-39.
- **17-13:** the first 8 characters of the new backup's SHA-256 go into the log, so the next try can be compared.
- **Question for the owner, not urgent:** if a try ends before the import started, nothing is restored and the three accounts stay active. No ruling covers that case, so the runbook has Claude ask.
- `docs/operations/cutover-runbook.md`, the finished Phase 3 record, still holds the old fingerprint block with the name to edit. It was left as it is.

## Known Stubs

None.

## Self-Check: PASSED

The eight changed files exist, and all six commits are on this branch.
