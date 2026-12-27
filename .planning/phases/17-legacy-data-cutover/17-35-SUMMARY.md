---
phase: 17-legacy-data-cutover
plan: 35
subsystem: migration
tags: [rehearsal, sign-off, records]
created: 2026-12-27T10:37:13-06:00
updated: 2026-12-27T10:37:13-06:00
requires:
  - phase: 17-legacy-data-cutover (17-34)
    provides: "a reviewed and green commit to rehearse"
provides:
  - "A signed rehearsal of the changed tool (17 D-41)"
affects: [17-36, 17-13, 17-22]
key-files:
  created: []
  modified:
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - .planning/phases/17-legacy-data-cutover/17-CONTEXT.md
    - .planning/phases/17-legacy-data-cutover/17-REHEARSAL-RECONCILIATION.md
    - .planning/phases/17-legacy-data-cutover/17-REVIEW.md
    - docs/operations/legacy-cutover.md
    - tests/Csps.ArchitectureTests/LegacyCutoverRecordTests.cs
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
requirements-completed: []
completed: 2026-12-27
---

# Plan 17-35: The new rehearsal and its sign-off

*Created: 2026-12-27T10:37:13-06:00 · Updated: 2026-12-27T10:37:13-06:00*

The owner rehearsed the changed tool twice on this PC and signed it off (17 D-41).

## Both runs

Commit 20cb6cc4118ab8a58e8976a3e550d6cc671718ae, working tree clean, every exit code 0. The code set is the same as in the commit named in 17-34 (c0972dae): only documents and one test changed in between.

| | Old system | New system |
|---|---|---|
| Orders | 91 | 91 |
| Company expenses | 189 | 189 |
| Money transfers | 6 | 6 |

91 orders compared, 0 differ. 958 people and times records compared, 0 differences. Money on hand of 4 people compared, 0 differences. The first run stopped after 40 orders and continued to the same counts.

## Tests

- Red first: 3 of 139 failed (the sign-off test and two runbook facts with the new number).
- Green: Csps.ArchitectureTests 965 of 965.

## Decisions

- D-40: a day that stops before the import also makes the three accounts inactive. Recorded before the runs, so the sign-off is D-41.
- D-41: the sign-off.

## Deviations

- The count lines were not in the owner's pastes. Claude read them in the counts-only summary after each run.
- The owner's first reply after run 1 was "looks good". The second run had not been done, so it was not taken as a sign-off.

## Review findings closed here

CR-01 (the number 958) and WR-16 (the sign-off test).

## Self-Check: PASSED
