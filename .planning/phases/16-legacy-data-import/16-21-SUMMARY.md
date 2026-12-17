---
phase: 16-legacy-data-import
plan: 21
subsystem: legacy-tools
tags: [legacy, rehearsal, powershell, sqlcmd, runbook, mig-08, d-24, d-25, d-26, d-27, d-37]
created: "2026-12-17T06:50:00-06:00"
updated: "2026-12-17T06:50:00-06:00"
requires: ["16-19", "16-20", "16-06", "16-27"]
provides:
  - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs (rehearsal-reset)
  - tools/scripts/Invoke-LegacyRehearsal.ps1
  - docs/operations/legacy-rehearsal.md
  - tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs
  - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs
affects: [16-22 rehearsal, 16-23 live dry run]
tech-stack:
  added: []
  patterns: [reset through EF IRelationalDatabaseCreator, one fixed sqlcmd line over a generated file, Manager values passed only to a captured child process, script text rules, doc quotes checked against the tool source]
key-files:
  created:
    - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs
    - tools/scripts/Invoke-LegacyRehearsal.ps1
    - docs/operations/legacy-rehearsal.md
    - tests/Csps.LegacyMigration.Tests/RehearsalDatabaseTests.cs
    - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs
  modified:
    - tools/Csps.LegacyMigration/Program.cs
    - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
key-decisions:
  - "rehearsal-reset runs through the normal target guard, so the deny list wins and only the one allowed database is dropped"
  - "sqlcmd needs -I (quoted identifiers on), because the idempotent script creates a filtered index"
  - "The Manager step captures the bootstrap command's output and never shows it on success, because that command prints the email"
requirements-completed: [MIG-08]
status: complete
commits: 3
plan_head_before: 0a39510e3c93b18e7e20604479afb6dcd9576308
plan_head_after: bf2748d52d4d731ed7539c09615b0dcb9082d128
actuals:
  tokens: 16500
  tasks: 3
  commits: 3
metrics:
  duration: "about 1 h 45 min, most of it test runs"
  completed: "2026-12-17"
---

# Phase 16 Plan 21: The timed rehearsal the owner runs Summary

The owner now has a `rehearsal-reset` verb that drops and recreates only the rehearsal database, `Invoke-LegacyRehearsal.ps1` that runs the whole timed rehearsal (clean or `-StopAfterOrders n`), and plain steps in `docs/operations/legacy-rehearsal.md`. The rehearsal itself was not run: it restores the real backup, which is plan 16-22.

## What was built

- **Task 1 (f1020a16), the tracer.** `RehearsalDatabase.ResetAsync` drops (`EnsureDeletedAsync`) and creates the empty database (`IRelationalDatabaseCreator.CreateAsync`) over a `CspsDbContext`, then reads the compatibility level through the shared catalog view. It refuses a denied or empty name a second time, behind the target guard. `Program.cs` got the verb registration and a small `RehearsalResetAsync` that prints `Rehearsal database ready.`, or exits 1 with the level sentence or a fixed "could not be reset" sentence. A level seam is a parameter of `RehearsalResetAsync`, so `MigrationSeams` is untouched. Sixteen facts in `RehearsalDatabaseTests` use a throwaway `CSPS_Test_<guid>` database through the seams: reset of a migrated database leaves zero tables at level 170, twice in a row, from a missing database, a denied name and a non-allowed name are refused (exit 2) and drop nothing, any option is a usage error, a wrong or unreadable level exits 1, a failure prints no detail. Mutation check: removing the drop fails 4 facts.
- **Task 2 (152d4352), the script and its rules.** Steps: preflight, LocalDB start, build (not timed), then timed `restore and fingerprint` (through `Restore-LegacyReceipt.ps1` with its own receipt and `-MakeReadOnly`), `schema script` (the CI `dotnet ef` command), `schema` (`rehearsal-reset`, then one sqlcmd line), `manager`, `dry run`, `import`, `reconciliation`. `-StopAfterOrders n` runs dry run, stopped import, dry run again, resumed import, reconcile. Times print as a table and are saved to `_local/legacy-migration/rehearsal-<yyyyMMddTHHmmssZ>.txt`; a failing step stops the run after printing and saving the table. The script parses cleanly under Windows PowerShell 5.1 (parser check, no errors). 27 text facts in `RehearsalScriptTests`. Mutation checks, each caught: a line naming `CSPS_Dev`, an ad hoc sqlcmd `-Q`, an assigned `$env:` variable, printing the Manager values, `Read-Host`, naming the Phase 3 receipt, assigning the parameter.
- **Task 3 (bf2748d5), the steps.** `docs/operations/legacy-rehearsal.md` covers the steps, the checklist (including the D-85 green suite), both commands, what each step prints, the refusal sentences with their meaning, exit codes, Ctrl+C, the audit entry, how to read the private and committed reports, the D-27 pass bar, what to paste back, how to stop, and the `--live` route. It carries the runbook line "Never run the import against a database staff have started using." Three new facts in `LegacyDocsTests`: the doc rules (timestamps, no private detail, no long dash), the required phrases, and that 19 quoted sentences appear both in the doc and in the tool source, so the doc cannot drift. A fourth checks that the doc and the script use the same step names.

## Deviations from Plan

**1. [Rule 1 - Bug] sqlcmd line has `-I`.** The plan and D-37 give `sqlcmd -b -i`. I generated the idempotent script and ran it into a throwaway `CSPS_Test_<guid>` database: without `-I` it fails at the filtered unique index on `CompanyExpenses.LegacyId` ("CREATE INDEX failed because the following SET options have incorrect settings: 'QUOTED_IDENTIFIER'", Msg 1934). With `-I` it ran to exit 0, and a second run was a no-op (it is idempotent). Still one fixed line, only the generated file, only the rehearsal database. The text fact pins the line with `-I`. The throwaway database was dropped.

**2. [Rule 2 - Missing critical functionality] The bootstrap command prints the Manager email.** On success it prints "Invite queued for {email}...". The script starts it as a child process with its output captured, shows only `Manager seeded` on success, and on failure shows the text with the three values replaced by `[hidden]`. It also sets `DOTNET_ENVIRONMENT=Development` and `--public-base-url` for the child, as the bootstrap runbook says, so the dev certificate comes from user-secrets.

**3. [Rule 3 - Blocking, found, not fixed] The bootstrap command refuses `CSPS_Rehearsal`.** `BootstrapTargetGuard` allows only `CSPS_Dev`, `CSPS_E2E` and `CSPS_Test_<guid>` on this PC (and the research note says not to widen it). So the `manager` step will exit 2 at the first rehearsal. I did not widen a security guard on my own. See open question 1. The script prints the refusal and stops, and the doc says to wait for the owner's decision.

**4. Schema step split.** The plan has one `schema` step. I time the script generation (`schema script`) apart from `schema` (reset plus sqlcmd), because at cutover CI makes the script ahead of the window and the window only pays for the second part. The five D-26 steps are all present.

**5. Tests for the script were written after the script**, not before. The mutation checks above show each key rule fails when broken. Task 1 and Task 3 followed RED (compile failure for Task 1, doc missing for Task 3).

**6. Existing tests edited.** `ProgramTests` changed in two places for the new verb: the usage line now reads `<dry-run|import|reconcile|rehearsal-reset>` and the verb-table fact lists four verbs.

**7. D-84 replaced by D-86 mid-plan.** The coordinator sent the new wording; the doc and its fact use the D-86 sentence only. That sentence is built by 16-28, so the tool-source check does not cover it (it would fail until 16-28 merges). After the merge, check that the tool prints it exactly.

**8. Commit trailer** is "Claude Sonnet 5.5" as dispatched; the plan text says Opus 5.5.

## Open owner questions

1. **The Manager step cannot run yet.** The first-Manager command refuses `CSPS_Rehearsal` (deviation 3). Options: (a) **Recommended:** add exactly `CSPS_Rehearsal` to the local names `BootstrapTargetGuard` accepts, still needing `--confirm-database`, with tests. It is a one-line change to a security guard, and the queued invite goes nowhere because no site runs on that database. (b) Add a tool verb that creates the Manager directly in `CSPS_Rehearsal` with no invite (the research note's idea). More code and a new way to create a Manager. (c) Skip the Manager in the rehearsal. Not recommended: people matching would not behave like live. This must be settled before 16-22.
2. **`C:\Work\dev-tools\preflight.ps1` is a fixed path in the script.** It is the shared-machine check named in the project rules. Option: keep (recommended), or make the script work without it. If the file is missing the script stops before changing anything.
3. **The Manager step uses the dev settings** (user-secrets certificate and mail settings), as for `CSPS_Dev`. If those are missing it prints the setting problem and stops. Recommended: keep, and check at the 16-22 start.
4. **D-84 versus D-86:** nothing to decide; noted so the 16-28 merge is checked against the doc.

## New wording for the owner

| Where | Text |
|-------|------|
| `rehearsal-reset` done | `Rehearsal database ready.` (plan wording) |
| `rehearsal-reset`, wrong level, exit 1 | `The rehearsal database's compatibility level is not 170.` (plan wording) |
| `rehearsal-reset`, any failure, exit 1 | `The rehearsal database could not be reset. No details are printed. Check that LocalDB is running and that nothing else is using the rehearsal database, then run it again.` (new) |
| Usage line | `<dry-run\|import\|reconcile\|rehearsal-reset>` (new verb name) |
| Script, Manager success | `Manager seeded` (plan wording) |
| Script, Manager file | `The Manager file was not found: ...`, `The Manager file has no value for the key: {key}.`, `The Manager file value for the key {key} cannot be used as an argument. Fix it and run again.` (new) |
| Script, Manager failure | `The bootstrap command did not seed the Manager (exit codes: 2 refused, 64 a problem with the arguments or settings, 1 failed).` (new) |
| Script, step failure | `The rehearsal stopped at the step '{name}' (exit code {n}). Nothing after it was run.` (new) |
| Script, finish | `The rehearsal finished and the reconciliation passed. The step times are saved in _local\legacy-migration.` (new) |

## Verification (quoted from runs in this worktree)

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. Same with `-c Release`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes --no-restore`: exit 0, no output.
- `RehearsalDatabaseTests`: 16 passed. `ProgramTests` + `MigrationToolSourceRulesTests` + `TargetGuardTests`: 224 passed.
- LegacyMigration, whole project (`CSPS_TEST_SQL=localdb`): total 699, 696 passed, 3 failed. All three are the known read-only flag flake ("The read-only flag of the fake restore needed more than one retry in one command"): `ReconcilerTests.MovingOnePaymentToTheNeighbouringOrderKeepsTheSumsButFailsBothOrders`, `EndToEndTests.ACancelledRunLeavesNoPartialOrderAndTheNextRunFinishesTheJob(cancelAtClockRead: 10)` and `BackupGuardTests.AChangedByteInTheBackupRefusesTheDryRunAndTheImportAndNothingIsWritten`. Re-run alone by class: `ReconcilerTests` 44 passed, `EndToEndTests` 8 passed, `BackupGuardTests` 25 passed. Note D-85 asks for a fully green suite with no flake; the flake is still there and belongs to 16-28.
- Architecture tests, whole project: total 712, 712 passed, 0 failed.
- Legacy.Shared.Tests, whole project: total 270, 270 passed, 0 failed.
- The rehearsal script was not run. No `_local` file was opened. The only database written outside tests was one throwaway `CSPS_Test_<guid>` used for the sqlcmd check, then dropped.

## Known Stubs

None.

## Threat Flags

None new. T-16-51 (wrong database): the verb runs behind the target guard and checks the name again, the script names only the rehearsal database (text fact, mutation checked). T-16-52: one sqlcmd line, fact. T-16-53: values captured and never printed, connection set only on the child's start info, facts. T-16-54: own receipt path, fact. T-16-SC: no package added or bumped.

## Self-Check: PASSED

- FOUND: `RehearsalDatabase.cs`, `Invoke-LegacyRehearsal.ps1`, `legacy-rehearsal.md`, `RehearsalDatabaseTests.cs`, `RehearsalScriptTests.cs`.
- FOUND commits (ancestors of HEAD): f1020a16, 152d4352, bf2748d5.
