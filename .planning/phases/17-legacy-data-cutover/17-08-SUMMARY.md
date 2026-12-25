---
phase: 17-legacy-data-cutover
plan: 08
subsystem: migration
tags: [review, rehearsal, sign-off, records]
created: 2026-12-24T07:58:31-06:00
updated: 2026-12-24T07:58:31-06:00
requires:
  - phase: 17-legacy-data-cutover (17-01, 17-19, 17-03, 17-20, 17-05, 17-06, 17-07)
    provides: "the complete people and times check, the two summary files, the sample orders and the runbook"
provides:
  - "The owner's signed rehearsal of the complete check (17 D-22) and the rehearsed commit"
  - "17-CUTOVER-LOG.md with the empty table The cutover for the later plans"
  - "LegacyCutoverRecordTests: the record rules, with the rule that an undone try opens no gate"
affects: [17-09, 17-13, 17-14, 17-18, 17-22, 17-23]
key-files:
  created:
    - tests/Csps.ArchitectureTests/LegacyCutoverRecordTests.cs
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - .planning/phases/17-legacy-data-cutover/17-REHEARSAL-RECONCILIATION.md
  modified:
    - .planning/phases/17-legacy-data-cutover/17-CONTEXT.md
    - .planning/phases/17-legacy-data-cutover/17-REVIEW.md
requirements-completed: []
completed: 2026-12-24
---

# Plan 17-08: The signed rehearsal

*Created: 2026-12-24T07:58:31-06:00 · Updated: 2026-12-24T07:58:31-06:00*

**The complete check ran on the real legacy data: 952 records compared, 0 differences. The owner signed the report off (17 D-22).**

## Task 1: Review

Done after waves 2, 4 and 6 instead of once at the end, in three review rounds. 17-REVIEW.md holds 15 findings: 13 fixed, 1 deferred with a reason (IN-06), 1 parked for the owner in the STATE.md backlog (WR-01). No finding was critical.

Final run on 909edbdc22c68dd1398f2dc78abffcbe00618e2c, the commit the owner then rehearsed:

- Build: 0 warnings, 0 errors
- Csps.LegacyMigration.Tests: 962 of 962, in three parts side by side
- Csps.Legacy.Shared.Tests: 270 of 270
- Csps.ArchitectureTests: 891 of 891

## Task 2: Rehearsal and sign-off

The owner ran the script on 2026-12-24, on that commit, with a clean tree: seven steps, all exit code 0, 61.0 seconds. The paste did not hold the count lines, so Claude read them in the committed counts-only summary. The owner's reply after being asked to read the private report: "signed off". Claude did not run the script and did not open the private report.

## Task 3: Records

- c7b02f71 test(17-08): RED, 5 of 8 failed because the log did not exist. The summary file already existed, so its two facts passed.
- 7bf98801 docs(17-08): GREEN, 17 of 17 with LegacyRehearsalRecordTests.
- The tool and everything it is built from are the same at 7bf98801 as at the rehearsed commit. The Phase 16 record is unchanged.

## Deviations

- The main session did this plan itself, because it needs reviewers and the owner's answers.
- One extra fact, TheLogHasTheCutoverTable, holds the table header the later plans write under.

## For later plans

- A change to the tool, its shared code, src/, the package files or global.json means a new rehearsal and a new sign-off before the import.
- 17-REVIEW.md WR-01 (a second backup copy before Route B) needs the owner's answer before the undo practice.

## Self-Check: PASSED
