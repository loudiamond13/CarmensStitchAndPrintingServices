---
phase: 16-legacy-data-import
plan: 29
subsystem: legacy-tools
tags: [legacy, rehearsal, bootstrap-manager, rehearsal-script, docs, d-89, d-91, d-92, d-93, d-94, d-97]
created: "2026-12-22T06:00:00-06:00"
updated: "2026-12-22T06:00:00-06:00"
requires: ["16-21", "16-28"]
provides:
  - src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs (CSPS_Rehearsal in the local allow list)
  - src/Csps.Infrastructure/Seeding/BootstrapManagerOptions.cs (the three Manager variables and the usage sentence)
  - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs (the reset checks its own server and name)
  - tools/scripts/Invoke-LegacyRehearsal.ps1 (Enter prompt, child-only Manager variables, commit line, checked native calls)
  - tools/scripts/Restore-LegacyReceipt.ps1 (AUTO_CLOSE off before READ_ONLY)
  - docs/operations/legacy-rehearsal.md and docs/operations/bootstrap-manager.md (corrected steps and runbook)
affects: [16-22 rehearsal]
tech-stack:
  added: []
  patterns: [Manager values only on the child's start info, one pinned line per sqlcmd or git mention, doc sentences cross-checked against the tool and the script]
key-files:
  created: []
  modified:
    - src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs
    - src/Csps.Infrastructure/Seeding/BootstrapManagerOptions.cs
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs
    - tools/scripts/Invoke-LegacyRehearsal.ps1
    - tools/scripts/Restore-LegacyReceipt.ps1
    - docs/operations/legacy-rehearsal.md
    - docs/operations/bootstrap-manager.md
    - tests/Csps.Infrastructure.IntegrationTests/Seeding/BootstrapManagerTests.cs
    - tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs
    - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
key-decisions:
  - "The first-Manager guard allows exactly CSPS_Rehearsal locally (D-89); every other refusal is unchanged and pinned"
  - "The Manager values reach the child only through its start info (D-91); the old 'cannot be used as an argument' check is removed (D-94)"
  - "The script waits for Enter after the preflight and restarts its stopwatch (D-92)"
  - "sqlcmd runs through Invoke-Native with -b -I -i; Invoke-Native clears the exit code first and fails when it stays empty (D-93)"
  - "The reset repeats the guard's server and name checks before any connection and prints its own Ctrl+C sentence (D-93)"
  - "AUTO_CLOSE is turned off on CSPS_Legacy_Restore before READ_ONLY in the one shared read-only step (D-97)"
requirements-completed: [MIG-08]
status: complete
commits: 7
plan_head_before: 67665e2d8fc74505f1c7a238beaefabb09c5f3f7
plan_head_after: 1ff8ba740ce9348586cab943fe13eb17d1be6232
actuals:
  tokens: 14500
  tasks: 6
  commits: 7
metrics:
  duration: "about 2 h of work, split by a usage-limit pause, most of it test runs"
completed: 2026-12-22
---

# Phase 16 Plan 29: Wave 11 review fixes and the rehearsal's Manager step Summary

*Created: 2026-12-22T06:00:00-06:00 · Updated: 2026-12-22T06:00:00-06:00*

**The first-Manager command now accepts the rehearsal database and reads the Manager's email and names from private variables, the rehearsal script keeps those values off every command line, waits for Enter after the preflight, records the commit and runs sqlcmd under one checked rule, the reset checks its own server and name, and the steps, the runbook and the restore script match.**

## Performance

- **Tasks:** 6 of 6. Task 4 has two commits (the command, then the script) because the plan allowed a clean stop after the command change.
- **Files modified:** 12, all named in `files_modified`.
- **No package, schema change, trigger or inline SQL.** The one new `ALTER DATABASE` text is the restore script's own style (D-97).

## Task Commits

1. **Task 1: the guard allows CSPS_Rehearsal** - `b6748a8c` (feat)
2. **Task 2: the steps lose the known-stop paragraph** - `1385c209` (docs)
3. **Task 3: the reset checks its own server and name, own cancel sentence, safe denied-name facts** - `e5c55e1d` (feat)
4. **Task 4a: the command reads the Manager values from variables** - `8635271a` (feat)
5. **Task 4b: the script keeps the Manager off the command line, waits for Enter, records the commit** - `b91be9e0` (feat)
6. **Task 5: the steps and the bootstrap runbook match the script and the command** - `70b10821` (docs)
7. **Task 6: AUTO_CLOSE off before READ_ONLY on the legacy restore** - `1ff8ba74` (fix)
8. **This summary** - the docs commit that follows it (not counted in the `commits` value, which is measured up to the last code commit).

## What was changed

- **Guard (Task 1).** One more exact name in the local pattern, the refusal sentence and class summary name it. Facts: allowed on `(localdb)`, `127.0.0.1`, a LOCALDB# pipe and in lower case; refused without or with a wrong confirmation; `CSPS_Rehearsal_Old`, `CSPS_RehearsalX` and `CSPS_Rehearsal2` refused; the sentence is pinned exactly. `ZapWorkflowTests` stays green.
- **Reset (Task 3).** `RehearsalDatabase.ResetAsync` takes `allowedName` and `localDataSource` and refuses with one short `InvalidOperationException` (no value in it) before any context or connection exists: empty or denied name, denied allowed name, another server (case ignored), another name (case ignored). `Program.RehearsalResetAsync` passes the seams' values and prints the D-93 sentence when an exception arrives while a cancel was requested. The denied-name theory now aims at `(localdb)\CSPS_NoSuchInstance` with a one second timeout; a fact shows that instance cannot be opened; a new theory shows a throwaway database keeps its tables when the allowed name is a denied one.
- **Command (Task 4a).** `EmailVariable`, `FirstNameVariable`, `LastNameVariable`; a flag left out takes its variable (blank counts as not set), an argument wins, the confirm flag stays on the command line, the usage text ends with the approved D-94 sentence, and a sentinel-value fact proves no message repeats a value. An end-to-end fact creates the first Manager on a throwaway database from variables only.
- **Script (Task 4b).** Child arguments hold only the confirm flag and the public address; the three variables are set once each on the start info. The "cannot be used as an argument" check and its sentence are gone. One `Read-Host` after the preflight closing line, then `$runWatch.Restart()`. `Invoke-Native` clears `$global:LASTEXITCODE`, runs, and returns 1 when it is still empty. `Invoke-GitRead` (same rule, no redirection) feeds `Get-CommitLine`, which is built once, printed before the steps and is the first line of the time table. The sqlcmd call is `Invoke-Native 'sqlcmd' @('-S', ..., '-d', 'CSPS_Rehearsal', '-b', '-I', '-i', $schemaPath)`. Help text updated (Enter prompt, commit line, same command as CI, `-StopAfterOrders` rule).
- **Script facts.** Exactly three code lines may contain the word sqlcmd (any case); exactly five may contain "git"; the call operator appears only in three pinned lines; every `-d` and `Database=` value is `CSPS_Rehearsal` (with scanner theories); one prompt at the pinned place; the clear-then-check order in both native runners; the Manager facts. Seen red against the old script (10 failed), green after.
- **Docs (Task 5).** The steps cover the Enter wait, the commit line (three forms), the `-StopAfterOrders` rule with the exit 2 consequence, the reset-failed and sqlcmd lines under `schema`, the unexpected-error reconcile row, the reset-stopped sentence, checklist item 4 (preflight, no path), "What you see" timing, "What to paste back", and a table of the script's own stop sentences. `LegacyDocsTests` now checks the level, reset-failed, reset-stopped, reconcile-failed and people-pairs sentences and the fixed halves of the two migration sentences against the tool, and the script's own sentences against the script. `bootstrap-manager.md` names `CSPS_Rehearsal` and the three variables.
- **Restore script (Task 6).** `Set-RestoreReadOnly` sends `ALTER DATABASE [CSPS_Legacy_Restore] SET AUTO_CLOSE OFF;` on the same connection before `SET READ_ONLY`; both the `-MakeReadOnly` path and the restore path call it. A source rule pins the statement, the database name, the order and the two call sites, with a scanner theory. The script was never run, only parse-checked.

## Verification

Preflight before each database run: all four ports free, no other test process listed.

| Check | Result |
|-------|--------|
| `dotnet build Csps.slnx -tl:off -warnaserror` | 0 warnings, 0 errors |
| Same with `-c Release` | 0 warnings, 0 errors |
| `dotnet format Csps.slnx --verify-no-changes` | exit 0 |
| `BootstrapManagerTests` (alone, after Task 4a) | 99 total, 0 failed |
| Whole `Csps.Infrastructure.IntegrationTests` | 1433 total, 1432 passed, 1 skipped (the live HIBP fact, skipped by design), 0 failed |
| Whole `Csps.ArchitectureTests` | 758 total, 0 failed |
| Whole `Csps.Legacy.Shared.Tests` | 270 total, 0 failed |
| Whole `Csps.LegacyMigration.Tests` | 729 total, 729 passed, 0 failed, 0 skipped (5m 35s). No test failed from a read-only loss, and none passed only after a re-run |
| Parse-only check of both scripts | 0 parse errors (1808 and 2029 tokens); nothing executed |

Scope checks against `plan_head_before`: `git diff --name-only` lists only files in `files_modified`; `git diff --quiet` over `RunLog.cs`, `Importing`, `Guards`, `tools/Csps.Legacy.Shared` and `tools/Csps.LegacyFitCheck` exits 0; added lines holding a review id: 0; added lines holding an em or en dash: 0. gitleaks was clean on each commit. The rehearsal script and `Restore-LegacyReceipt.ps1` were never run, `_local/` was never opened, and no `CSPS_Dev`, `CSPS_E2E`, `CSPS_Legacy_Restore`, `CSPS_Rehearsal` or `BetsLLC_*` database was opened by a test.

## New wording for the owner

All rows come from the plan's table, used exactly:

| Where | Text |
|-------|------|
| `rehearsal-reset`, Ctrl+C, error stream, exit 1 | `The reset was stopped. Run rehearsal-reset again before the next step.` (D-93) |
| Script, the one sqlcmd call | the flags `-b -I -i` (D-93) |
| First-Manager command, refusal of a local name | `On this machine the command touches only CSPS_Dev, CSPS_E2E, CSPS_Rehearsal or CSPS_Test_<guid>, not '<name>'.` (D-89) |
| First-Manager command, end of the usage text | `Instead of --email, --first-name and --last-name you may set CSPS_BOOTSTRAP_EMAIL, CSPS_BOOTSTRAP_FIRST_NAME and CSPS_BOOTSTRAP_LAST_NAME for this process only; an argument wins over its variable.` (D-94) |
| Script, Enter prompt after the preflight | `Press Enter to start the rehearsal, or Ctrl+C to stop` (D-94) |
| Script, commit line | `Commit: {40 hex characters} (working tree clean)`, `Commit: {40 hex characters} (working tree has changes)` or `Commit: unknown (git could not be read)` (D-94) |

The doc prose I wrote around these (the stop-sentence table's "what to do" column, the Enter, commit-line and `-StopAfterOrders` paragraphs, the added `schema`, reconcile and Ctrl+C lines, and the `bootstrap-manager.md` variable table) is new owner-facing text that the plan asked for by task but did not give word for word. It is plain English and quotes only approved sentences; the owner may want to read it once.

## Deviations from Plan

**1. [Rule 1 - plan detail did not fit] The bootstrap runbook already holds an example email, address and URL, so the private-detail check cannot apply to it.**
- **Found during:** Task 5.
- **Issue:** the new fact first asserted no private detail in `bootstrap-manager.md`; the existing text (`carmen@example.com`, a loopback address, a URL placeholder) trips the detector.
- **Fix:** the fact checks the timestamp line, `CSPS_Rehearsal`, the three variables, the argument-wins rule and the dashes, not the detector. The text I added holds no private detail.
- **Commit:** `70b10821`.

**2. [Rule 3] Task 4 has two commits.** The plan allowed a stop after the command change. I committed the command and its facts first (`8635271a`), then the script and its facts (`b91be9e0`). Each leaves the solution building and green.

**3. [Rule 1 - tooling] The edit tool turned a `\u2014` escape in a new test line into a literal dash.** Found by the dash check before commit; the two lines were put back to escapes. No dash was committed.

**4. [Plan item with nothing to remove] The "doc-only D-86 line" of the checks list (Task 5, k).** At the base commit the D-86 sentence is already in the list that is cross-checked against the tool, and the old D-84 text is already banned. There was no separate doc-only line left, so nothing was removed. The new facts add the other sentences the plan listed.

**5. [Plan detail] The git rule pins five lines, not three.** The reader function line, the `& git` line, the two calls and the unknown-form line all contain the word. The fact pins all five and fails on any other line that names git.

**6. [TDD note] Red was seen for every behavior fact except two.** Task 1, 2, 5 and 6 facts and the script facts were run red first (the script facts against the old script: 10 failed). Task 3 and Task 4a start from a compile failure (new parameters, new constants), which the plan counts as red; I did not run them separately before the code.

**Total deviations:** 6, none needing an owner decision.

## Handoffs

- **To plan 16-22 (rehearsal):** the owner meets the Enter prompt after the preflight, the commit line at the top of the time table, and the reset-stopped sentence. The Manager step needs no change to the private file. The steps document all three, and "What to paste back" names the commit line. The restore step now turns AUTO_CLOSE off before it marks the restore read-only (D-97). The script was only text-checked and parse-checked, never run, so the first real run is the owner's.
- **To plan 16-30:** unchanged by this plan.
- **Plan 16-28:** merged with the D-86 sentence; Task 5's precondition held (grep count 1), so the cross-check stands.

## Open owner questions

1. **The `-StopAfterOrders` value is checked only in the steps and the help, not by a script refusal (D-95).** A value at or above the order count lets the first import finish everything, and `import (resume)` then stops safely with exit 2.
   - (a) Keep the rule in the steps and help only. Recommended: it is the D-95 ruling and the stop is already safe.
   - (b) A script refusal that reads the count from the dry-run output. More code, tied to the tool's wording.
2. **The Enter prompt reads stdin.** A session with redirected input cannot answer it, so the script is for the owner's own terminal. No test runs it.
   - (a) Keep as ruled (D-92). Recommended.
   - (b) Add a switch that skips the prompt for a scripted run. It would weaken the busy-machine check this prompt exists for.
3. **AUTO_CLOSE is turned off in the shared read-only step, so it runs right before READ_ONLY, not "right after the restore".** The two are in the same run of the script; the order that matters (off before read-only) is pinned. No decision needed unless the owner wants a separate step right after the restore.

## Known Stubs

None.

## Threat Flags

None beyond the plan's register. T-16-94 to T-16-102 and T-16-104 are mitigated by the facts named above; T-16-103 (the Manager values in the child's environment) is accepted as ruled.

## Self-Check

Self-Check: PASSED. The seven code and docs commits are ancestors of HEAD, and the changed scripts, docs and tests exist. No probe file was left in the repo.
