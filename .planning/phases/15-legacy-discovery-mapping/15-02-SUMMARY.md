---
phase: 15-legacy-discovery-mapping
plan: 02
subsystem: planning
tags: [owner-decision, legacy, restore, read-only]
requires: []
provides:
  - "D-20: restores are marked read-only by the engine through a tested switch"
  - "D-21: the Dec 3 live copy uses CSPS_RestoreDrill and Restore-BackupDrill.ps1"
affects: [15-04, 15-07, 15-11, 15-12, 15-19]
key-files:
  created: []
  modified:
    - .planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md
key-decisions:
  - "D-20 (owner, 2026-12-11): option-a, add a switch that marks each restore read-only"
  - "D-21 (owner, 2026-12-11): option-a, reuse CSPS_RestoreDrill and the existing drill script"
requirements-completed: []
duration: 5min
completed: 2026-12-11
created: 2026-12-11T06:22:00-06:00
updated: 2026-12-11T06:22:00-06:00
---

# Plan 15-02: Owner rulings on engine read-only (Q8) and the live-copy name (Q9)

*Created: 2026-12-11T06:22:00-06:00 · Updated: 2026-12-11T06:22:00-06:00*

The owner answered both blocking questions. Both answers are recorded in 15-CONTEXT.md under a new "Owner rulings during execution" subsection.

## Rulings

- **D-20 (Q8):** yes. Restore-LegacyReceipt.ps1 and the live-copy restore get a tested switch that marks the copy read-only after restore. Plan 15-04 builds it.
- **D-21 (Q9):** the Dec 3 live copy uses CSPS_RestoreDrill and the existing Restore-BackupDrill.ps1. Plan 15-07 limits the live-copy reader to this one name.

## Tasks

| Task | Result |
|------|--------|
| 1. Owner decides Q8 | Answered by the owner: option-a |
| 2. Owner decides Q9 | Answered by the owner: option-a |
| 3. Record rulings | D-20 and D-21 added to 15-CONTEXT.md |

## Deviations

- The orchestrator asked both questions and recorded the answers inline instead of dispatching an executor. This was a doc-only plan with no code.
- Because D-21 reuses the existing drill script, Restore-BackupDrill.ps1 is the live-copy script that D-20's switch also applies to (plan 15-04).

## Verification

- `grep -c '^- \*\*D-2[01]:\*\*' 15-CONTEXT.md` printed 2.
- `grep -c '^### Owner rulings during execution' 15-CONTEXT.md` printed 1.
- The Created value on line 3 is unchanged; Updated moved to 2026-12-11T06:20:00-06:00.
- No database was restored, altered or dropped.

## Self-Check: PASSED
