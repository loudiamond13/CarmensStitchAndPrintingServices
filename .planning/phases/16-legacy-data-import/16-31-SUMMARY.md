---
phase: 16-legacy-data-import
plan: 31
subsystem: legacy-tools
tags: [legacy, rehearsal, restore-script, portable-tests, doc-facts, d-102, d-103, d-104, d-105, d-106]
created: "2026-12-22T07:40:00-06:00"
updated: "2026-12-22T07:40:00-06:00"
requires: ["16-29", "16-30"]
provides:
  - tests/Csps.ArchitectureTests/PortableTestAddressTests.cs (a source rule: no test that expects a connection error names LocalDB)
  - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs (the reset refuses an attached file or a failover partner before any connection)
  - tools/scripts/Restore-LegacyReceipt.ps1 (reads auto close first, never sends a statement to a read-only restore with auto close on, own sentence for an auto close failure)
  - tools/scripts/Invoke-LegacyRehearsal.ps1 (git status with --no-optional-locks)
  - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs (facts for the restore's flags, both callers, the lock-free status call and the Enter prompt guard)
  - docs/operations/bootstrap-manager.md and docs/operations/legacy-rehearsal.md (corrected claims)
affects: [16-22 rehearsal]
tech-stack:
  added: []
  patterns: [a reserved tcp address for tests that expect a connection error, refusal facts tell a refusal by its fixed message, doc facts read the script's code only]
key-files:
  created:
    - tests/Csps.ArchitectureTests/PortableTestAddressTests.cs
  modified:
    - tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs
    - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs
    - tools/scripts/Restore-LegacyReceipt.ps1
    - tools/scripts/Invoke-LegacyRehearsal.ps1
    - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
    - docs/operations/bootstrap-manager.md
    - docs/operations/legacy-rehearsal.md
    - src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs
key-decisions:
  - "D-105: wording N1 to N8 used exactly as written in the plan"
  - "D-106: behavior unchanged for the work folder step and the Total row; tests and docs only"
  - "A refusal fact checks the fixed refusal message, because EF wraps a failed network connection in an InvalidOperationException"
requirements-completed: [MIG-08]
status: complete
commits: 3
plan_head_before: 26831926f38f6755f136705ba77076ca2d9fd7c1
plan_head_after: e550f2a54479fea7e4497095e1951db2e0d4fe4e
actuals:
  tokens: 45000
  tasks: 3
  commits: 3
metrics:
  duration: "about 1 h, most of it test runs"
completed: 2026-12-22
---

# Phase 16 Plan 31: Wave 12 review fixes Summary

*Created: 2026-12-22T07:40:00-06:00 · Updated: 2026-12-22T07:40:00-06:00*

**The reset facts aim at a reserved address that fails the same way on Windows and Linux, the restore script reads auto close first and never touches a read-only restore, the rehearsal's git check takes no lock, and the runbooks and doc facts now say what the code does.**

## Performance

- Three task commits, one per task. No file of 16-30, no protected folder and no `_local/` file was touched. Neither script was run.

## Task Commits

| Task | Name | Commit |
|------|------|--------|
| 1 | Reset facts on a reserved address, attached file and failover partner refused, source rule | cd2556bb |
| 2 | Restore reads auto close first, lock-free git status, Enter prompt guard, stray comment | 1a734ea0 |
| 3 | Runbook claims, code-only doc fact, guard summary | e550f2a5 |

## What changed

- **CR14-01 (blocker):** `UnreachableServer` is `tcp:db.invalid.example,1433`. `RehearsalDatabaseTests.cs` names no LocalDB text any more, comments included. `PortableTestAddressTests` scans every `.cs` file under `tests/` (outside `bin` and `obj`) and fails any file that expects a connection error and names LocalDB, in any letter case. The rule builds its token from two string parts, so it never matches itself.
- **IN14-03:** `RehearsalDatabase.ResetAsync` refuses a connection with an attached file or a failover partner, before any connection. Same exception message, so no new wording. The summary and the `<exception>` doc name what is checked.
- **WR14-01 (D-103):** the status call is `Invoke-GitRead @('--no-optional-locks', 'status', '--porcelain')`. Help text is N4. The three commit line forms are unchanged.
- **WR14-03 (D-104):** `Set-RestoreReadOnly` reads `is_read_only` and `is_auto_close_on` first. Auto close on and already read-only: no statement, returns N1. Auto close on: sends the AUTO_CLOSE OFF statement in a try, and a failure returns N2. Then the READ_ONLY statement as before. Both callers keep the returned sentence in `$autoCloseProblem` and stop with it (the `-MakeReadOnly` path before its success line, the restore path after the receipt is written and before the read-only problem check). No READ_WRITE or unlock anywhere. Help gets N3.
- **IN14-01 (D-106):** a scanner fact fails if any state-changing call other than the work folder line and the preflight line sits before the Enter prompt (function bodies cut out). The work folder step stays where it is, with a one-line comment saying a missing folder means a missing Manager file, so the run stops before the prompt.
- **IN14-05:** the stray comment now sits above `LinesContaining`.
- **WR14-02, IN14-02:** the bootstrap runbook uses N5, N6 and N7 and drops the old clean-up line. A fact pins them and ties the success claim to `Invite queued for ` in the command's Program.cs.
- **IN14-04:** `CodeOnly` is internal in `RehearsalScriptTests`. The quote fact reads the script through it and checks placeholder sentences with one shared `PartsInOrderOnALine` helper (in order, one line). A theory covers code, split lines, order and comment lines.
- **IN14-06 (D-106):** N8 in the rehearsal steps, pinned by a fact. The stopwatch is not moved.
- **IN14-07:** the review id is out of the `BootstrapTargetGuard` summary.

## TDD evidence

- Task 1 RED (before the fix): `TheUnreachableServerIsAReservedTcpAddressWithAShortTimeout` failed, both rows of `AnAttachedFileOrAFailoverPartnerIsRefusedBeforeAnyConnection` failed, and `PortableTestAddressTests.NoTestThatExpectsAConnectionErrorNamesLocalDb` failed with `["tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs"]`.
- Task 2 RED: `BothRestorePathsStopOnAnAutoCloseProblemBeforeTheirSuccessLine`, `TheRestoreHasAutoCloseOffBeforeItIsMarkedReadOnlyOnBothPaths` (caller form), `GitRunsReadOnlyInTwoPinnedCallsThroughOneReader` and `TheRestoreReadsAutoCloseFirstAndNeverSendsAnythingToAReadOnlyRestoreWithAutoCloseOn` failed (4 of 98). The scanner theory and its fact were already green on first run, because the scanner and the script already agreed (the script had no call above the prompt); they are guards, not a RED.
- Task 3 RED: `BootstrapRunbookNamesTheRehearsalDatabaseAndTheThreeVariables` and `RehearsalStepsTellTheOwnerAboutTheEnterWaitTheCommitLineAndTheInterruptedRunRule` failed (2 of 114). The parts theory is green on first run for the same reason as above.

## Verification (quoted)

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 Warning(s), 0 Error(s). Same with `-c Release`: 0 Warning(s), 0 Error(s).
- `dotnet format Csps.slnx --verify-no-changes`: exit 0.
- `Csps.ArchitectureTests` (whole project): total 784, failed 0, succeeded 784, skipped 0.
- `Csps.LegacyMigration.Tests` (whole project, `CSPS_TEST_SQL=localdb`, `--output Detailed`): total 753, failed 0, succeeded 753, skipped 0, duration 6m 08s. Detailed lines: 4 "Read-only flag lost" lines, all 4 "armed by the test"; 0 losses no test armed. 33 "Read-only switch showed after" lines (32 with at least one repeated switch), 2 harness "could not mark within 0.6 s" lines, both from the test that arms that failure. First start of this run failed to build because it overlapped another build in the same worktree; it was started again alone and passed on the first full run. No test passed only after a re-run.
- `Csps.Infrastructure.IntegrationTests` (whole project): total 1433, failed 0, succeeded 1432, skipped 1 (a skip that was already there). `Csps.Legacy.Shared.Tests`: total 270, failed 0, succeeded 270, skipped 0.
- Parse-only checks of both scripts: no errors, exit 0.
- Scope: `git diff --name-only` lists only files named in `files_modified`; the protected-folder and 16-30 file diff exits 0; review ids added: 0; em or en dash added: 0; `gitleaks git --staged` found no leaks before each commit.

## Deviations from Plan

**1. [Rule 1 - Bug] Refusal facts could pass for the wrong reason on the reserved address**
- **Found during:** Task 1, first GREEN run.
- **Issue:** EF wraps a failed network connection in an `InvalidOperationException` ("likely due to a transient failure"). The refusal facts expect that same type, so with the new address they would pass even if the guard were broken, and `TheDataSourceIsComparedIgnoringLetterCase` (expected a `SqlException` from `ResetAsync`) failed with the wrapped exception.
- **Fix:** the refusal facts now go through `ShouldBeRefusedAsync`, which expects the refusal's fixed message ("The database is not one the rehearsal may drop."). The letter case fact expects any exception that is not the refusal and holds a `SqlException` in its chain, so it passes whether EF wraps the error or not (Windows or Linux). `TheUnreachableServerCannotBeOpened` still expects a bare `SqlException` from `SqlConnection.OpenAsync`.
- **Files modified:** `tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs`
- **Commit:** cd2556bb

**2. [Plan detail] The failover partner key is `Failover Partner` in the connection string builder**
- The plan's theory wording `FailoverPartner` is the property name; the builder's indexer key has a space. The theory uses `Failover Partner`.

**3. [Plan detail] N6 and the clean-up line sit after the new paragraphs**
- The three new paragraphs (N5, N7, N6) follow the variables paragraph in that order, as the plan lists N6 "moved after the variables paragraph".

## Linux proof of CR14-01 (D-107)

Pending. There is no Linux or Docker here. The local proof is the source rule, the shape fact and the message-checking refusal facts. The Linux proof is the ubuntu CI run of `tests/Csps.LegacyMigration.Tests` and `tests/Csps.ArchitectureTests` on the phase branch, pushed after this plan runs and only with the owner's yes. If that run shows an unexpected exception type for `tcp:db.invalid.example,1433` on Linux, the follow-up is in the same files (option: integrated security off on the unreachable connection only).

## Handoffs

- **To plan 16-22 (rehearsal):** the rehearsal's restore step uses `-Replace -MakeReadOnly`, so N1 is not expected. If the owner runs `Restore-LegacyReceipt.ps1 -MakeReadOnly` alone first and sees N1, the rehearsal's own restore step puts it right. The commit check takes no git lock and prints the same lines.
- **To the phase PR (owner's word only):** push after this plan, read the CI run, then 16-22.

## New wording for the owner

Used exactly as ruled in D-105:

| Row | Where | Text |
|-----|-------|------|
| N1 | `Restore-LegacyReceipt.ps1`, auto close on and already read-only | CSPS_Legacy_Restore is read-only and its auto close setting is still on. A read-only database cannot turn that setting off, so it was left as it is. Restore it again from the backup with -Replace and -MakeReadOnly. |
| N2 | `Restore-LegacyReceipt.ps1`, the AUTO_CLOSE statement fails | The auto close setting of CSPS_Legacy_Restore could not be turned off, so it was not marked read-only: {error} Run the script with -MakeReadOnly on its own to try again. |
| N3 | `Restore-LegacyReceipt.ps1` help | It turns the auto close setting off first, so an idle restore is never closed and reopened. If the restore is already read-only with auto close still on, it changes nothing and says to restore again. |
| N4 | `Invoke-LegacyRehearsal.ps1` help | git is read only: rev-parse HEAD and status --porcelain, for the commit line. The status call uses --no-optional-locks, so git writes nothing. |
| N5 | `bootstrap-manager.md` | No error message repeats a value taken from a variable. On success the command still prints the email it queued. |
| N6 | `bootstrap-manager.md` | When you are done, close the terminal or run `Remove-Item Env:CSPS_BOOTSTRAP_CONNECTION, Env:CSPS_BOOTSTRAP_EMAIL, Env:CSPS_BOOTSTRAP_FIRST_NAME, Env:CSPS_BOOTSTRAP_LAST_NAME -ErrorAction SilentlyContinue`, so a later run in this terminal cannot reuse them. |
| N7 | `bootstrap-manager.md` | The variables keep the values off the command line, so other programs cannot read them from the process list. A `$env:` line you type by hand still goes into the PowerShell history, like any other command. |
| N8 | `legacy-rehearsal.md` | The Total row starts after you press Enter, so your waiting time is not in it, and it includes the LocalDB start and the builds, which have no row of their own. |

## Outcome of each finding

| Finding | Outcome |
|---------|---------|
| CR14-01 | Fixed locally (address, shape fact, source rule); Linux proof pending the CI run (D-107) |
| WR14-01 | Fixed (D-103) |
| WR14-02 | Fixed (N5, N7, fact) |
| WR14-03 | Fixed (D-104, N1 to N3) |
| IN14-01 | Behavior kept (D-106); scanner fact and comment added |
| IN14-02 | Fixed (N6, N7) |
| IN14-03 | Fixed (refusal plus summary) |
| IN14-04 | Fixed (code-only quote fact, in-order parts) |
| IN14-05 | Fixed |
| IN14-06 | Doc clause only (D-106, N8) |
| IN14-07 | Fixed |

## Known Stubs

None.

## Threat Flags

None. The only new surface is a tighter refusal in the rehearsal reset and a read before a write in the restore script.

## Open owner questions

None. Notes for the owner, no decision needed:

1. The two scanner theories (Enter prompt guard, parts in order) were green on their first run, so they are guards and not a RED. Option: none needed. Recommended: keep them.
2. The refusal facts now check a fixed message text that lives in `RehearsalDatabase.cs`. If the owner ever rewords that message, the facts need the same edit. Recommended: leave it.

## Self-Check: PASSED

The created file and the three task commits exist. No process of mine is left running.
