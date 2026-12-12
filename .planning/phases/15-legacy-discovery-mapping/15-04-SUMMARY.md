---
phase: 15-legacy-discovery-mapping
plan: 04
subsystem: infra
tags: [powershell, localdb, read-only, restore-scripts, architecture-tests]
created: 2026-12-11T07:20:00-06:00
updated: 2026-12-11T07:20:00-06:00

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "D-20 and D-21 rulings (15-02), the -Status switch (15-15), the full discovery model run (15-16)"
provides:
  - "-MakeReadOnly switch on Restore-LegacyReceipt.ps1 (alone or with a restore), tested"
  - "-MakeReadOnly switch on Restore-BackupDrill.ps1 for the Dec 3 live copy (CSPS_RestoreDrill), tested, in the runbook"
  - "The real CSPS_Legacy_Restore is read-only in the engine; the fit check still exits 0 (RESEARCH A5)"
affects: [15-11, 15-12]

actuals:
  tokens: 4050
  tasks: 3
  commits: 6
plan_head_before: 9555f9e572a1b24e4c2db94db64e583ba7840196
plan_head_after: 40f1653946ebcc45bb38cf5b88c8c4299bfc9d7a

tech-stack:
  added: []
  patterns:
    - "One fixed ALTER DATABASE ... SET READ_ONLY statement per script, pinned by a text test that every such statement names only that script's database"

key-files:
  created: []
  modified:
    - tools/scripts/Restore-LegacyReceipt.ps1
    - tools/scripts/Restore-BackupDrill.ps1
    - tests/Csps.ArchitectureTests/CutoverRunbookTests.cs
    - tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs
    - docs/operations/backup-restore.md

key-decisions:
  - "D-20 (owner, 2026-12-11) applied as ruled: engine read-only switches added to both restore scripts"
  - "D-21 (owner, 2026-12-11) applied as ruled: the Dec 3 live copy uses CSPS_RestoreDrill and the existing Restore-BackupDrill.ps1, so no Restore-LegacyLiveCopy.ps1 or LiveCopyScriptTests.cs was created"
  - "Restore-LegacyReceipt.ps1 has no default parameter set, so a lone -MakeReadOnly resolves to its own set"

requirements-completed: [MIG-01]

duration: 20min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 04: Read-only switches for the restore scripts Summary

**Both fixed-name restore scripts can now mark their copy read-only in the database engine (D-20), and the real CSPS_Legacy_Restore is read-only with the fit check still exiting 0.**

*Created: 2026-12-11T07:20:00-06:00 · Updated: 2026-12-11T07:20:00-06:00*

## Which branches of the plan applied

- D-20 = engine read-only: **Task 1 applied** and **Task 3 applied**.
- D-21 = CSPS_RestoreDrill with D-20 engine read-only: **Task 2 applied as the first combination** (`-MakeReadOnly` on `Restore-BackupDrill.ps1`, fact `ScriptMarksOnlyTheDrillCopyReadOnly`, one runbook line). The new-name branch did not apply: `tools/scripts/Restore-LegacyLiveCopy.ps1` and `LiveCopyScriptTests.cs` do not exist and were not needed.

## Accomplishments

- `Restore-LegacyReceipt.ps1 -MakeReadOnly`: with a restore it marks the copy read-only after RECOVERY and the catalog count read. On its own (parameter set `MarkReadOnly`) it prints `CSPS_Legacy_Restore is now read-only.` or `CSPS_Legacy_Restore is not on (localdb)\MSSQLLocalDB. Nothing was changed.` The statement is one fixed string naming only `[CSPS_Legacy_Restore]`. If the flag fails after a restore, the receipt is still written, then the script stops with a message.
- `Restore-BackupDrill.ps1 -MakeReadOnly` (Restore set): one fixed statement naming only `[CSPS_RestoreDrill]`, run after DBCC CHECKDB and every receipt read. A failure is recorded as a read problem (receipt, exit code 3). `-Drop` and `-Replace` are unchanged.
- Help text for both says in plain words that the switch briefly empties the shared instance's query plan cache and cuts off open connections. `docs/operations/backup-restore.md` has one new line (updated stamp only changed).
- Tests: `CutoverRunbookTests.ReceiptScriptMarksOnlyTheRestoreReadOnly`, `RestoreDrillScriptTests.ScriptMarksOnlyTheDrillCopyReadOnly`, and `ScriptTakesTheDocumentedParameters` now lists the switch and the runbook naming it.
- Real restore (Task 3), quoted lines:
  - `-Status` before: `CSPS_Legacy_Restore: present (read-only: no)`
  - `-MakeReadOnly`: `CSPS_Legacy_Restore is now read-only.` (exit 0)
  - `-Status` after: `CSPS_Legacy_Restore: present (read-only: yes)`
  - No-argument fit check (`dotnet run --project tools/Csps.LegacyFitCheck`) exit code: **0** (RESEARCH A5 holds: engine read-only does not disturb the fit check).
- Before the flag was set, the preflight showed 0 sessions on the restore and only other plans' fake-database test processes running.

## Task Commits

1. Task 1 RED: `c7596f2e` test: only the restore can be marked read-only
2. Task 1 GREEN: `aa8ba39d` feat: receipt script `-MakeReadOnly`
3. Task 2 RED: `a5307a13` test: drill copy read-only switch
4. Task 2 GREEN: `aa24d03a` feat: drill script `-MakeReadOnly` and runbook line
5. Fix RED: `6f797f37` test: a lone `-MakeReadOnly` resolves to its own set
6. Fix GREEN: `40f16539` fix: remove the default parameter set

Task 3 changes database state only; it has no commit.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A lone `-MakeReadOnly` asked for `-BakPath`**
- **Found during:** Task 3 (first real run; nothing was changed by that attempt)
- **Issue:** With `DefaultParameterSetName = 'Restore'`, PowerShell picks the default set for a lone `-MakeReadOnly` because both sets contain the switch, then reports the missing `BakPath` mandatory parameter.
- **Fix:** Failing test first (`6f797f37`), then removed the default set name (`40f16539`). All argument combinations were checked with `-NonInteractive`: no arguments and `-Status -MakeReadOnly` are refused as ambiguous, `-Replace` and `-MakeReadOnly -Replace` ask for `BakPath`, `-BakPath` with a path outside `_local` is refused before any connection. The no-argument run now errors instead of prompting, which also avoids a stdin read.
- **Files modified:** `tools/scripts/Restore-LegacyReceipt.ps1`, `tests/Csps.ArchitectureTests/CutoverRunbookTests.cs`
- **Commit:** `6f797f37`, `40f16539`

The plan said to widen `ReceiptScriptReadsMetadataOnly` only if it rejected the new statement. It did not (it checks only `FROM`/`JOIN` sources), so it was left unchanged.

## Verification

- `dotnet test --project tests/Csps.ArchitectureTests`: total 606, failed 0, succeeded 606 (before the final fix commit); `*CutoverRunbookTests` after it: total 13, failed 0, succeeded 13.
- Not run live: `Restore-BackupDrill.ps1 -MakeReadOnly`, `-Drop` and `-Replace` on a read-only copy. No `.bak` was used, per the plan; this is covered by text tests and parse checks only. Plan 15-11 will exercise it on the real Dec 3 copy.

## Private output handling

The fit check wrote two files into this worktree's `_local/legacy-fit-check/`. They were copied to the main checkout's `_local/legacy-fit-check/`, checked identical with `cmp`, and the worktree's `_local` folder was removed. `git status --porcelain -- _local` prints nothing. Nothing under `_local` was read, staged or committed.

## Known Stubs

None.

## Threat Flags

None. T-15-08 is mitigated by the two pinned tests, T-15-45 by the 0-session check before the flag was set, and no package was added.

## Self-Check: PASSED

- All six commits are in HEAD's history.
- `Restore-LegacyLiveCopy.ps1` and `LiveCopyScriptTests.cs` are intentionally absent (D-21).
- STATE.md and ROADMAP.md were not touched.
