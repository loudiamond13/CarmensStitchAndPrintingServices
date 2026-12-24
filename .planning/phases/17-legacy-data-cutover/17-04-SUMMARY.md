---
phase: 17-legacy-data-cutover
plan: 04
subsystem: docs
tags: [runbook, cutover, restore, undo, rebuild, doc-tests, shouldly, xunit]
created: "2026-12-24T01:15:00-06:00"
updated: "2026-12-24T01:15:00-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: LegacyCutoverRunbookTests from plan 17-02; rulings D-02, D-03, D-10, D-11, D-15, D-17 and D-18 in 17-CONTEXT.md
provides:
  - "docs/operations/legacy-cutover.md: rules, steps 1 to 5, the undo with both restore routes, the rebuild"
  - 12 doc facts that hold the step form, public safety, the real command names and the order of the undo and rebuild
affects: [17-05, 17-07, 17-10, 17-11, 17-12, 17-21, phase-17-verification]

actuals:
  tokens: 9800
  tasks: 2
  commits: 4
commits: 4
plan_head_before: f80041042100071bb722dcec1e70dc7289d39815
plan_head_after: bc3f18561ef7ad663ca6c7e92f4e0989d49ebb72

tech-stack:
  added: []
  patterns:
    - "Runbook facts: every deletion of a database must carry the ruling id, the word yes and follow the backup proof; a planted sample proves the check fails"

key-files:
  created:
    - docs/operations/legacy-cutover.md
  modified:
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs

key-decisions:
  - "No new owner ruling was needed: the page follows 17 D-02, D-03, D-10, D-11, D-15, D-17 and D-18"
  - "Panel behaviour nobody has seen is written as something to look for, with 'stop and tell Claude' when the page differs"

patterns-established:
  - "PrivateDetailsIn reads a PowerShell variable named $server as a connection string part, so runbook scripts use another name"

# Empty on purpose: CUT-01 and CUT-02 are carried by later plans of this phase and are not complete.
requirements-completed: []

coverage:
  - id: D1
    description: "Steps 1 to 3 with their five lines: certificate fingerprint before the deploy, scan, dry run and deploy, production facts"
    requirement: "CUT-01"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#Step1SetsThePinBeforeTheDeploy"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#EveryStepHasItsFiveLines"
        status: pass
    human_judgment: false
  - id: D2
    description: "Steps 4 and 5 and both restore routes, with the deletion only after a proven backup and the owner's yes"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#BothRestoreRoutesAreWritten"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheLiveDatabaseIsDeletedOnlyOnTheOwnersYes"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheUndoProvesTheBackupFirst"
        status: pass
    human_judgment: false
  - id: D3
    description: "The rebuild from an empty database, and no import until a restore has worked once"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheRebuildIsWritten"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#NoImportWithoutAWorkingRestore"
        status: pass
    human_judgment: false
  - id: D4
    description: "The panel, the certificate block against the Web Deploy port and the restore itself behave as the page describes"
    verification: []
    human_judgment: true
    rationale: "Only the owner can see the host. Plans 17-10, 17-12 and 17-21 run these steps."

duration: about 45min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 04: The cutover runbook, up to the practice and the undo Summary

**`docs/operations/legacy-cutover.md` now takes the owner from the certificate fingerprint to a practised undo, with both restore routes and a rebuild written before anyone touches the live database. Nothing on the host was run.**

## Performance

- **Duration:** about 45 minutes
- **Started:** 2026-12-24T00:32:17-06:00
- **Completed:** 2026-12-24T01:15:00-06:00
- **Tasks:** 2 of 2
- **Files changed:** 2

## Task Commits

| Task | Step | Commit | Message |
|------|------|--------|---------|
| 1 | RED | 3ff3697c | test(17-04): add failing doc facts for the cutover runbook steps 1 to 3 |
| 1 | GREEN | 6877cc0d | docs(17-04): add the cutover runbook rules and steps 1 to 3 |
| 2 | RED | cc1f5418 | test(17-04): add failing doc facts for the undo, both restore routes and the rebuild |
| 2 | GREEN | bc3f1856 | docs(17-04): add the practice steps, both restore routes and the rebuild |

## Test results seen

- **Task 1 RED:** 11 tests, 6 failed (the runbook was missing), 5 passed. `tdd-red-evidence` said RED_EVIDENCE_OK.
- **Task 1 GREEN:** 11 of 11. The first run failed `TheRunbookIsPublicSafe`: the variable `$server =` looked like a connection string part. The variable was renamed; the check was not changed. The tracer verify passed on the content committed in 6877cc0d before Task 2 started.
- **Task 2 RED:** 17 tests, 8 failed (steps stopped at 3, no undo, no rebuild), 9 passed. RED_EVIDENCE_OK.
- **Task 2 GREEN:** 67 of 67 for `LegacyCutoverRunbookTests`, `CutoverRunbookTests` and `LegacyDocsTests`. During the read-through one reword made `BothRestoreRoutesAreWritten` fail (66 of 67); the sentence was restored and the run passed again.
- **Final code (bc3f1856):** whole `tests/Csps.ArchitectureTests`, 862 of 862, 0 failed, 0 skipped. Build 0 warnings. `dotnet format --verify-no-changes` on the changed test file exited 0.

## TDD Gate Compliance

Each task has a failing `test(17-04)` commit before its change. The change commits are `docs(17-04)`, not `feat`, because only a document changed.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `## Step ` count at least 3 | 5 |
| `WEBDEPLOY_CERT_SHA256` count at least 1 | 2 |
| No diff of `cutover-runbook.md` since 062bd8c4 | empty |
| `### Route A/B` count at least 2 | 2 |
| `## The rebuild` count at least 1 | 1 |
| `17 D-18` count at least 1 | 5 |
| Unseen panel behaviour not stated as fact | read through by eye: written as things to look for, with a stop when the page differs |

## Threat outcomes

| Threat | Outcome |
|--------|---------|
| T-17-09 restore fails, site stays down | mitigated: support asked first, backup proven on the PC first, rebuild written |
| T-17-62 live database deleted, new one fails | mitigated: proven download and yes right before the deletion; held by a fact |
| T-17-63 app user gets owner rights | mitigated: the two roles are named and read back |
| T-17-10 quote requests lost by the undo | mitigated: copied by hand first |
| T-17-11 real names in a public page | mitigated: masked forms, `PrivateDetailsIn`, gitleaks and a read by eye |
| T-17-12 queued emails sent again | mitigated: wait a few minutes after the last email before the backup. No screen shows the queue |
| T-17-SC packages | none added |

## Deviations from Plan

**1. [Rule 2] Two extra facts.** `EveryCommandNamesARealWorkflowScriptOrProject` and `TheSnapshotStatementIsTheMigrationsOwn` check that the commands on the page exist in the repo.

**2. [Rule 2] Added to the page beyond the plan text:**

- Step 1 prints the certificate's end date.
- Step 2 keeps a copy of `csps-migrations.sql`: GitHub releases do not hold it and CI keeps the package for 14 days. The rebuild needs it.
- Step 5 stops if the downloaded backup is not a `.bak` file.
- After a restore: deactivate again any account deactivated since the backup, redo password changes and sign out other devices, because a restore brings the old state back.
- Rebuild with an empty database: Claude asks the owner whether to disable the Maintenance workflow first, because every stored photo would look like a stray.

## Not verified

- The certificate block was run in Windows PowerShell 5.1 against a public host on port 443, without `gh secret set`. It has not been run against port 8172.
- No panel step, restore, "Undelete" or `app_offline.htm` deletion by FTP has been tried. The page says so or says what to look for.

## Notes for later plans

- 17-07 must extend `TheStepsAreNumberedInOrder` (now `1,2,3,4,5`).
- The deletion fact covers the whole page: any paragraph or list item that says to delete a database needs `17 D-18`, "yes" and must come after the drill.
- `PrivateDetailsIn` flags `Server =`, `Database =` and `https://<`, so write around them.
- If a newer commit is deployed before the day, save its `csps-migrations.sql` again.
- `/health` only proves the site can connect to the database, not that it can read or write.
- 17-12: correct the route text once support has answered.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND: docs/operations/legacy-cutover.md
- FOUND: tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
- FOUND: 3ff3697c, 6877cc0d, cc1f5418, bc3f1856
