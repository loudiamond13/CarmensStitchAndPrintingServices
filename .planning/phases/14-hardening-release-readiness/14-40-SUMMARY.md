---
phase: 14-hardening-release-readiness
plan: 40
subsystem: operations, backup
tags: [restore-drill, r-49, d-97, d-132]
created: "2026-12-03T22:15:00-06:00"
updated: "2026-12-03T22:15:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "the first live restore drill (plan 14-17)"
provides:
  - "docs/operations/backup-restore.md step 2: the admin screens and filters that give each full count"
affects: [14-26]
actuals:
  tasks: 2
  commits: 1
key-files:
  modified:
    - docs/operations/backup-restore.md
    - tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs
key-decisions:
  - "D-132 (owner, 2026-12-03): Orders = Orders page plus Deleted Orders; Users = Users page with All statuses (the script adds the holder row); Quote Requests = Open, Converted, Closed and Spam added together. Answer: \"Use Claude's table (Recommended)\"."
requirements-completed: []
---

# Plan 14-40 summary: the drill compares like with like

*Created: 2026-12-03T22:15:00-06:00 · Updated: 2026-12-03T22:15:00-06:00*

## What changed

The first live drill (plan 14-17) showed which admin screens hide rows the script counts: soft-deleted orders, the seeded Legacy / unassigned holder account, and every quote request outside the default Open filter. The owner confirmed the table (D-132), and step 2 of "Make the backup" now names each screen and filter, says what to add together, and says the script counts every row (14 D-97).

## Checks

- `RestoreDrillScriptTests.RunbookNamesTheScreensThatGiveEachFullCount` failed first ("Step 2 must say 'Deleted Orders'"), then passed. It also refuses any number in the step other than ruling numbers.
- `dotnet test --project tests/Csps.ArchitectureTests`: 579 of 579 passed.
- No count or value from the backup or the live site was written to any file, commit or summary. The owner's checkpoint asked for screen names only.

## Deviations

- None. The Users holder-row correction itself landed in plan 14-17 (commit f2ed3ac8).
