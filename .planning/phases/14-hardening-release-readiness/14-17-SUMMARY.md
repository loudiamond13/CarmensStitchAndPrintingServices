---
phase: 14-hardening-release-readiness
plan: 17
subsystem: operations, backup
tags: [restore-drill, d-40, d-07, d-131]
created: "2026-12-03T22:00:00-06:00"
updated: "2026-12-03T22:00:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "tools/scripts/Restore-BackupDrill.ps1 and docs/operations/backup-restore.md (plan 14-08)"
provides:
  - "A real host backup proven restorable on 2026-12-03, with the app opening on the copy"
  - "Restore-BackupDrill.ps1: -Drop and -Replace fixed; the Users count adds the hidden Legacy / unassigned holder row"
affects: [14-40, 14-26]
actuals:
  tasks: 2
  commits: 2
key-files:
  modified:
    - tools/scripts/Restore-BackupDrill.ps1
    - tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs
    - docs/operations/backup-restore.md
key-decisions:
  - "D-131 (owner, 2026-12-03): the live database has no orders yet, so the drill runs now and is repeated after the legacy import, before go-live. Answer: \"Run now, repeat later (Recommended)\"."
requirements-completed: []
---

# Plan 14-17 summary: the restore drill on a real host backup

*Created: 2026-12-03T22:00:00-06:00 · Updated: 2026-12-03T22:00:00-06:00*

## Result

The owner made a control-panel backup on 2026-12-03 and downloaded it to `_local/`. The deployed release was `deploy-20261126195640-777a428`. The backup was restored into `CSPS_RestoreDrill` on LocalDB, checked and dropped. The receipt stays in `_local/`.

| Check | Result |
|---|---|
| RESTORE VERIFYONLY | Pass |
| DBCC CHECKDB | Pass |
| Orders | Match |
| Users | Match |
| Quote Requests | Match |
| Last migration (AddQuoteRequestOrderLink) | Match |
| Restore time | About 1 second |

App-open check (Development host on 5115, mail host `smtp.invalid`, dev certificate, no sign-in): `/health` answered 200 Healthy with the database check, `dotnet ef migrations list` showed every migration applied and none pending, and `/admin/login` loaded. The host and the web dev server were stopped, `CSPS_RestoreDrill` was dropped (the verify query printed 0) and the working copy of the `.bak` was deleted.

D-131: the live database held no orders yet, so this proves the backup restores and carries the deployed schema, not that real data survives. The drill is repeated after the legacy import (deferred-items.md).

## Deviations

- **Bug fixed: `-Drop` and `-Replace` threw.** A variable `$drop` was the `[switch]$Drop` parameter (PowerShell names ignore case). Renamed it, with a guard test (commit 71c1ef0d).
- **Bug fixed: the Users count could never match.** `dbo.AspNetUsers` holds the seeded "Legacy / unassigned" holder row (D-37), which the Users page never lists. The script now adds that one row to the owner's count, and the runbook says to count with All statuses. A yes/no check confirmed the holder row was the only account the page hid. Test first, then the fix.
- The script finds `_local/` from its own checkout, so the drill ran from the Phase 14 worktree with a temporary copy of the `.bak` in its git-ignored `_local/`, deleted after.
- The first two runs reported a Mismatch (the owner's first counts, then the holder row). Each was reported to the owner and recounted before the final run; nothing was run against any other database.
