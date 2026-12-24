---
phase: 17-legacy-data-cutover
plan: 07
subsystem: docs
tags: [runbook, cutover, stop-table, watch, doc-tests, shouldly, xunit]
status: complete
created: "2026-12-24T04:10:00-06:00"
updated: "2026-12-24T04:10:00-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: the runbook up to the practice and the undo (plan 17-04), the live dry-run guide (plan 17-06), rulings D-01 to D-21
provides:
  - "docs/operations/legacy-cutover.md: steps 6 to 18, the table of what the screen says, what to do when the day cannot go on, the two week watch"
  - "19 more doc facts that hold the order of the day, the tool quotes, one action per message and the watch"
affects: [17-10, 17-12, 17-13, 17-14, 17-15, 17-18, 17-21, 17-22, phase-17-verification]

actuals:
  tokens: 12760
  tasks: 2
  commits: 5
commits: 5
plan_head_before: 6d0c737c64f1862e657665caa73978e54df3c5d4
plan_head_after: dbdea3c7e4c85c2610d7b58339973d163c56f1e8

tech-stack:
  added: []
  patterns:
    - "Stop table facts: every backticked line in the table must be a tool sentence found in the tool's source, and each message has one row with one action"

key-files:
  created: []
  modified:
    - docs/operations/legacy-cutover.md
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs

key-decisions:
  - "No new owner ruling: the page follows 17 D-01 to D-21 as recorded"
  - "The email wait and the three counts sit in step 7, before the holding page, because a paused site sends no queued email (review lesson passed on by the orchestrator)"

patterns-established:
  - "A table row under 'What the screen says, and what to do' may backtick only tool sentences and the action name online"

# Empty on purpose: the orchestrator owns requirement tracking, and CUT-02 and CUT-03 are done only when the day has run.
requirements-completed: []

coverage:
  - id: D1
    description: "Steps 6 to 15 in the safe order: signed tool, pause, proven backup, dry run, import, reconcile, sign-off, open, sample orders, point of no return"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheDayRunsInTheSafeOrder"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#EveryTryStartsWithTheSignedTool"
        status: pass
    human_judgment: true
    rationale: "Nobody has run these steps on the live site. Plans 17-12 to 17-15 and the owner do."
  - id: D2
    description: "One action for each message the tool can print, with the tool's own sentences"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheRunbookQuotesTheToolExactly"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheStopTableCoversEveryOutcome"
        status: pass
    human_judgment: false
  - id: D3
    description: "A started import is never backed up again or restarted at step 6"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#AStartedImportIsNeverBackedUpAgain"
        status: pass
    human_judgment: false
  - id: D4
    description: "Steps 16 to 18: new backup with the data, staff accounts after the sign-off, old backup kept 1 year"
    requirement: "CUT-03"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheStaffAccountsWaitForTheSignOff"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheOldBackupIsKeptOneYear"
        status: pass
    human_judgment: false
  - id: D5
    description: "The two week watch: dates, one count command, counts only, rules for a missed or repeated check"
    requirement: "CUT-03"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheWatchHasItsDates"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheWatchCountsTheServersOwnErrorLines"
        status: pass
      - kind: manual_procedural
        ref: "the page's commands run on made-up logs in the scratch folder"
        status: pass
    human_judgment: false
---

# Phase 17 Plan 07: The cutover day, the stop table and the watch Summary

**The cutover runbook now runs to the end: steps 6 to 18, one action for every tool message, and a two week watch with a one line error count.**

## Performance

- **Duration:** about 18 minutes
- **Completed:** 2026-12-24T04:10:00-06:00
- **Tasks:** 2 of 2
- **Files changed:** 2

## Task Commits

1. `03724531` test(17-07): add failing tests for the day and the stop table
2. `0b8a4422` docs(17-07): add the day and the stop table to the cutover runbook
3. `65c5a510` test(17-07): add failing tests for after the day and the watch
4. `314f9761` docs(17-07): add after the day and the two week watch to the cutover runbook
5. `dbdea3c7` test(17-07): match the order of the step 16 words

## Test results seen

- **Task 1 RED:** `LegacyCutoverRunbookTests`, 34 tests, 13 failed, 21 passed. All were assertion failures on missing headings and steps.
- **Task 1 GREEN:** 34 of 34. The first run failed 2: a table quote that was not yet in the quote list, and the order of two words in the step 15 test. Both tests were corrected.
- **Tracer:** the filtered run passed again on the committed content. Tracer verified end-to-end, then task 2 started.
- **Task 2 RED:** 41 tests, 8 failed, 33 passed.
- **Task 2 GREEN:** 41 of 41.
- **Final code (dbdea3c7):** whole `tests/Csps.ArchitectureTests`, 886 of 886, 0 failed, 0 skipped. Build 0 warnings, 0 errors. `dotnet format --verify-no-changes` on the changed test file exited 0.

## TDD Gate Compliance

Each task has its `test(17-07)` commit before its `docs(17-07)` commit. The `tdd-red-evidence` command was not run, as this plan is `type: execute`.

## Acceptance criteria

| Criterion | Result |
|---|---|
| `reconcile --live` in the page at least once | pass, 2 lines |
| `952` at least once | pass, 3 lines |
| `17 D-19` at least once | pass, 6 lines |
| `Refusing: the typed name is not the database name.` | pass, 1 line |
| `Fix the problem named by the step and run the dry run again.` | pass, 1 line |
| `Do not make a new backup` | pass, 1 line |
| A planted wrong quote makes `TheRunbookQuotesTheToolExactly` fail | pass: tried (the typed name sentence was changed), 1 of 1 failed with "The runbook must quote ...", then undone |
| `## Step ` at least 18 | pass, 18 |
| `## The watch` at least 1 | pass, 1 |
| Error count command run on a made-up log | pass, see below |

**The error count command.** The two command blocks of "The watch" were taken from the page and run in Windows PowerShell 5.1 in the scratch folder:

- on the page's own made-up line: `1`
- on a file written with the server's formatter (`CompactJsonFormatter`), with one Information, one Warning, one Error, one Fatal and one message that only mentions the Error level in its text: `2`
- on an empty folder: `no log`

## Deviations from Plan

**1. [Orchestrator lesson] Counts and email wait moved to step 7.** The plan put the three counts in step 6 and the email wait in step 8, after the pause. A paused site sends no queued email, so the page says: wait, count, then pause at once. **Plan 17-13 Task 2 still words steps 6 and 8 the old way and should follow the runbook.**

**2. [Rule 2] Rows and checks added so no message is left without one action:**
- the import window closed with no last line: one resume, then the undo
- the reconcile cancelled or its window closed: run it again (17 D-19)
- a rejected money transfer from a staff account made too early (15 D-36, 17 D-04), one sentence in the refusal row
- step 6 also checks that the last CI run on `main` is green and that the certificate does not end within three weeks (as plan 17-13 does by hand)
- step 9 gives the full command that makes the legacy restore read-only, and says which other lines are normal

**Total deviations:** 2. No new ruling, package, migration or schema change.

## Threat outcomes

- T-17-18, T-17-64: mitigated, the order of the steps and the signed tool check are held by tests.
- T-17-19: mitigated, each step says exactly what to paste.
- T-17-20, T-17-65, T-17-81: mitigated, the stop table and "If the day cannot go on" are held by tests.
- T-17-21: mitigated, the page stays up until the sign-off.
- T-17-SC: no package added.

## Not verified

- No step has been run on the host, on GitHub or with `--live`.
- The watch's FTP or file manager download of the site's `logs` folder has not been tried.

## Notes for later plans

- `TheStepsAreNumberedInOrder` now expects 1 to 18.
- In the stop table, every backticked text must be a tool sentence in the test's quote list, or `online`. Cells must hold no `|`.
- Between step 10 and "After an undo on the day", any paragraph or row that says "another day", "new backup", "step 6" or "nothing was imported" must also say whether the import has started.
- Plan 17-13 and 17-22 read these log words from the page: `Rehearsal signed off`, `Rehearsal commit`, `Deployed`, `Live import`, "started", "refused, nothing written".
- `17-CUTOVER-LOG.md` and `17-WATCH-LOG.md` do not exist yet. The page names them without links.
- The open owner question about a second backup copy before Route B deletes a database (17-REVIEW.md WR-01) is unchanged, and Route B was not touched.

## Known Stubs

None. The empty rows of the watch table are the form that gets filled in.

## Self-Check: PASSED

- FOUND: docs/operations/legacy-cutover.md
- FOUND: tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
- FOUND: 03724531, 0b8a4422, 65c5a510, 314f9761, dbdea3c7
