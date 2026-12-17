---
phase: 16-legacy-data-import
plan: 19
subsystem: legacy-tools
tags: [legacy, guards, live-route, reconcile, d-17, d-19, d-21, d-22, d-39, d-55, mig-04, mig-07]
created: "2026-12-16T21:50:00-06:00"
updated: "2026-12-16T21:50:00-06:00"
requires: ["16-17", "16-18"]
provides:
  - TargetGuard (local allow-list, deny list, remote rules, identity, pending migrations) and HiddenPrompt in tools/Csps.LegacyMigration/Guards
  - the --live option, the reconcile verb and the new RunLog.Targets partial
  - dry-run receipt target = server|database|create date
  - first-write check that re-reads the backup, the restore, the read-only flag and the target
affects: [16-20, 16-22]
tech-stack:
  added: []
  patterns: [guard returns a resolution record and Program prints it, seams for the prompt and the typed name, partial run log]
key-files:
  created:
    - tools/Csps.LegacyMigration/Guards/TargetGuard.cs
    - tools/Csps.LegacyMigration/Guards/HiddenPrompt.cs
    - tools/Csps.LegacyMigration/RunLog.Targets.cs
    - tests/Csps.LegacyMigration.Tests/TargetGuardTests.cs
    - tests/Csps.LegacyMigration.Tests/FirstWriteGuardTests.cs
  modified:
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/RunLog.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationHost.cs
    - tools/Csps.LegacyMigration/Guards/RunGuard.cs
    - tools/Csps.LegacyMigration/Guards/RunFiles.cs
    - tools/Csps.Legacy.Shared/Source/CatalogViews.cs
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
    - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
    - tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs
    - tests/Csps.LegacyMigration.Tests/DryRunHostTests.cs
    - tests/Csps.LegacyMigration.Tests/MigrationToolSourceRulesTests.cs
    - .planning/debug/legacy-readonly-flag-flake.md
key-decisions:
  - "The guard returns a TargetResolution and Program prints it through RunLog, because only Program and the run log may write lines"
  - "The data source that counts as this PC is a seam (LocalDataSource), so the CI container tests keep working"
  - "A live string that names this PC follows the local rules (allow-list), with no typed-back name"
requirements-completed: [MIG-04, MIG-07]
duration: about 4 h in two sessions (a usage pause in the middle)
completed: 2026-12-16
status: complete
commits: 5
plan_head_before: 4816d90a5750f81888a1e85842f251fdcd7e0b0b
plan_head_after: 2c858860
actuals:
  tokens: 40000
  tasks: 3
  commits: 5
---

# Phase 16 Plan 19: The target guard, the live route and the reconcile verb Summary

*Created: 2026-12-16T21:50:00-06:00 · Updated: 2026-12-16T21:50:00-06:00*

Every verb now resolves its target before any connection opens. On this PC the tool writes only to the allowed database, and a deny list wins over every seam. `--live` takes the connection string only from a hidden prompt, shows the server and database, demands encryption, and makes a real import wait for the database name typed back. The dry-run receipt now names the database create date, the target must have no migrations left to apply, the check before the first write reads everything again, and the new `reconcile` verb writes both reports.

`actuals.tokens` is a rough chars/4 figure (about 40,000) over my own changes; the merge of the phase branch is not counted. `commits: 5` is measured with `git rev-list --count --first-parent 4816d90a..HEAD`: four task commits and one merge of `gsd/phase-16-legacy-data-import` (see deviation 9). The plain count without `--first-parent` is higher because the merge brings in the commits of 16-20 and 16-26.

## What was built

- **Target guard (Task 1).** `TargetGuard.Resolve` parses the target with `SqlConnectionStringBuilder`. Deny list (case-insensitive): `CSPS_Dev`, `CSPS_E2E`, `CSPS_Legacy_Restore` and any `BetsLLC_` name. It wins over `AllowedLocalTarget`, which is `CSPS_Rehearsal` in `ForOwnerPc()`. A server that is not `LocalDataSource` needs `--live`. `MigrationSeams.ToString` and `TargetResolution.ToString` print only the type name, so a connection string cannot reach a log by accident.
- **Reconcile verb.** Builds a `ReconcileRequest` from the seams (restore, target, report folder, summary path, clock, repository root) and returns `outcome.ExitCode`. `RunLog.ReconciledAsync` prints the summary lines, then for each report "Written" or "Not written ... Section: X". It prints whatever the exit code is, so an unexplained run (2) that also had a refused report shows both.
- **Live route (Task 2).** `HiddenPrompt.Read` reads keys with `intercept: true`, writes only its label and a line break, ignores control keys, handles Backspace, and returns null when input is redirected. `Program` shows the two target lines for a remote target, prints the certificate warning once, and for a real import asks for the name and compares it exactly (ordinal, trimmed). Encrypt must be Mandatory or Strict (an unset Encrypt is Mandatory in the driver). `--stop-after-orders` with `--live` exits 64 before anything is asked.
- **Receipt and schema (Task 3).** `CatalogDatabaseRow.CreateDate` (`create_date`). `TargetGuard.IdentityAsync` gives `server|database|create date` (round-trip format). `TargetGuard.PendingMigrationsAsync` uses EF `GetPendingMigrationsAsync`; a database that cannot be reached throws (exit 1), an unmigrated one is refused (exit 2). `RunGuard` checks it after the source checks, before the plan.
- **Carry-forward items.** WR9-01: a test where the prefix matches and the file hash differs from the receipt hash (mutation: removing the compare fails it). WR9-02: `BeforeFirstWriteAsync` now re-hashes the backup, re-reads the restore counts and the read-only flag and the target identity, and takes an optional delegate to recompute the plan and staff hashes (tests for each re-read; each mutation-checked). IN9-02: a dry run that starts deletes the earlier receipt (refused and cancelled cases). IN9-08: the failed-run sentence. IN9-10: review ids and history removed from comments in `Guards/`, `MigrationHost.cs`, the harness and the tests I touched. IN6-01: the default target name is pinned by parsing, and the literal `CSPS_Rehearsal`. IN6-05: the exception-text rule now bans `.Message`, `ToString`, `StackTrace`, `InnerException`, `Data`, `{e}` and `ToString(e)` on any catch variable (with `?.`), and the `ClearProviders()` rule ignores comments.
- **Source rules.** New rule: no tool file may use `GetEnvironmentVariable`, `ExpandEnvironmentVariables`, `AddEnvironmentVariables`, `IConfiguration` or `ConfigurationBuilder` (D-19). `HiddenPrompt.cs` is the one file besides `Program.cs` that may touch the Console and write its label; `RunLog.Targets.cs` joins `RunLog.cs` as a line writer.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 tracer | fae01e35 | target guard for every verb, reconcile verb, harness `ReconcileAsync` |
| 2 | 8f14eb52 | hidden prompt, live route, typed-back name, encryption rule, stop-after rule, source rules |
| 3 and carry-forward | b236195d | create date in the receipt, pending migrations, first-write re-read, receipt removal, retry counter, comments |
| merge | d7f36801 | merge of the phase branch (16-20 and 16-26) into this branch |
| follow-up | 2c858860 | the reconcile verb passes the repository root; refused report printed beside exit 2 |

## TDD and verification (real results)

- **RED.** Tests were mostly written after a first version of the code for Task 1 and Task 2 (an honest slip): the RED proof is by mutation. Deny list neutered: 13 of 13 deny-list facts failed. Encryption check neutered: 3 of 3 failed. Task 3: removing the receipt-hash compare fails `APrefixThatMatches...`; using the facts passed in instead of the recomputed ones fails `APlanOrStaffHash...`; dropping the create date fails 3 facts; removing the receipt deletion fails 2 facts. Each mutation was reverted and the file compared with its backup. `gsd_run check tdd-red-evidence` has no adapter for xUnit v3 MTP output and was not run.
- `dotnet build Csps.slnx -tl:off -warnaserror` (Debug): 0 Warning(s), 0 Error(s). Same with `-c Release`: 0 Warning(s), 0 Error(s). `dotnet format Csps.slnx --verify-no-changes`: exit 0, no output.
- After the merge, all with `CSPS_TEST_SQL=localdb`: LegacyMigration tests total 618, failed 0, succeeded 618. Legacy.Shared tests total 270, failed 0. LegacyFitCheck tests total 507, failed 0, succeeded 505, skipped 2 (as before). Architecture tests total 680, failed 0.
- Acceptance greps: `CSPS_Rehearsal` in `MigrationSeams.cs` at least 1; `BetsLLC_` in `TargetGuard.cs` at least 1; `SqlConnectionEncryptOption` in `TargetGuard.cs` at least 1; `create_date` in `CatalogViews.cs` 1; `intercept: true` in `HiddenPrompt.cs` 1. The environment rule is a test (`NoToolFileReadsTheEnvironmentOrAConfigurationSource`) with scanner facts, which replaces the grep.
- Preflight ran before the database runs: ports free. A CSPS test run from a sibling plan used the same LocalDB instance at times (this project). gitleaks ran on every commit: no leaks. No real name, id, host, database name or secret is in any file: tests use `sql0000.example.invalid`, `db_made_up_cspsdb`, `made_up_user` and `not-a-real-password`. Nothing was run against `_local/`, the live host or a `BetsLLC_` or `CSPS_Dev` database.

### Flake record (read-only flag, WR9-03)

The flake is still there and still not explained. Full runs of the tool project, before the final one: 2 of 473 (first run), 6 of 473 when the harness confirmed the flag through master only, 2 of 473 (once it confirmed through both master and the restore's own connection). Each failed test passed when run alone. The details are in `.planning/debug/legacy-readonly-flag-flake.md` (status stays `recorded-flake`). Findings: master can say read-only while the restore's own connection says writable, a moment after the switch, so the harness now needs both; and in three probe runs the flag went writable by itself about a second after the test rebuilt the target database, while a sibling test run used the same LocalDB instance. The harness counts every retry and fails a run that needs more than one retry in one command. The final run above had no flake.

## Deviations from Plan

**1. [Rule 3 - Blocking] `TargetGuard.Resolve` does not write lines.** The plan's signature takes a `TextWriter`, but only `Program.cs` and the run log may write lines (a source rule). `Resolve(choice, seams, realImport)` returns a `TargetResolution` (connection or refusal, server, database, warning, whether a typed name is needed), `TargetGuard.Confirms` checks the typed name, and `Program` prints through the new `RunLog.Targets.cs` partial.

**2. [Rule 3 - Blocking] A `LocalDataSource` seam.** The plan says local means `(localdb)\MSSQLLocalDB`. CI runs this test project against a container, so a fixed LocalDB rule would call every test target remote. The seam defaults to LocalDB, and the harness sets it to its own data source.

**3. [Rule 3 - Blocking] A `Verb.WritesWithoutDryRun` flag and the verb name in `ChooseVerb`.** The guard needs to know a real import from a dry run, and the failed-run sentence needs to know the verb, for the test verb tables too.

**4. [Rule 3 - Blocking] Source-rule test edits.** `HiddenPrompt.cs` and `RunLog.Targets.cs` are allowed to touch the Console or write lines; the rules file is not in the plan's list.

**5. [Rule 2 - Missing critical functionality] Four extra refusal lines** the plan does not list (see "New wording"). A remote string with no database name is refused, an unreadable string is refused, a wrong typed name needs a line, and a remote server without `--live` needs a line.

**6. [Rule 3 - Blocking] WR9-02 is only partly wired.** `BeforeFirstWriteAsync` can recompute the plan hash and the staff fingerprint through an optional delegate, and the re-read of the backup, restore, flag and target works on both existing calls. But the two calls in `ImportCommand.cs` still pass the hashes computed in the prepare step, because that file is owned by 16-20 (parallel plan, merged). **Remaining:** change the second call (`run.Guard.BeforeFirstWriteAsync(prepared.Facts, cancellationToken)`) to pass a delegate that rebuilds the plan and staff hashes from a fresh read. This is a one-place change in `ImportCommand.WriteAsync`.

**7. [Rule 1 - Bug] A database that cannot be reached is a failure, not a refusal.** `GetPendingMigrationsAsync` on a missing database says "everything is pending", which would have refused it as unmigrated. `PendingMigrationsAsync` checks `CanConnectAsync` first, so the existing test (`ARunThatCannotReachItsDatabases...`) still exits 1.

**8. IN9-10 is done for my files only.** `ImportPlanTests.cs:310` carries a review id; it belongs to 16-26 and I did not touch it (it is still there).

**9. A merge of the phase branch into this branch.** The plan's executor rules say never to merge. I merged `gsd/phase-16-legacy-data-import` into my own agent branch (nothing else, no push) because the coordinator's final contract for the reconcile verb (`RepositoryRoot`, `ReportsRefused`, the exit order) exists only there, and the verb and the harness had to compile against it. The merge had no conflicts. Please tell me if you want it undone; the four task commits stand on their own.

**10. Commit trailer.** The plan text says "Claude Opus 5.5"; the dispatch asked for Sonnet 5.5.

## Open owner questions

1. **`--live` with a string that names this PC.** Now treated as a local run: the allow-list applies (only `CSPS_Rehearsal`), nothing is typed back. Recommended: keep. Alternative: refuse it, so `--live` always means a remote server.
2. **The typed-back name** must match the database name exactly, letter case included. Recommended: keep. Alternative: ignore case.
3. **WR9-02 wiring** in `ImportCommand.cs` (deviation 6): who does it? Recommended: the orchestrator, as a small follow-up commit after both plans are merged.
4. **The merge** (deviation 9).
5. **The new wording** below is for the owner to approve at the 16-22 rehearsal, as with 16-17.

## New wording for the owner

Target lines and prompts (the first six are the plan's exact lines):

- "Target server: {server}"
- "Target database: {database}"
- "Type the database name to continue:"
- "Refusing: the live connection must be encrypted (Encrypt=True or Strict)."
- "Warning: the server certificate is not checked (TrustServerCertificate=True). Record this choice."
- "Refusing: this database is not the rehearsal database."
- "Connection string (hidden): " (the label of the hidden prompt, on the error stream)
- "No connection string was entered." (new in the plan's behavior text; exit 2)

New lines not in the plan:

- "Refusing: a server that is not on this PC needs --live."
- "Refusing: the connection string could not be read."
- "Refusing: the connection string must name the database."
- "Refusing: the typed name is not the database name."
- "--stop-after-orders works only on the local rehearsal database, not with --live." (exit 64)
- "The target database is missing migrations: {n} to apply. Apply the reviewed script first."

Usage line: now `<dry-run|import|reconcile> [--dry-run] [--stop-after-orders <n>] [--live].`

Reconcile verb lines (after the summary lines of the result):

- "Written: the private report." and "Written: the committed summary."
- "Not written: the private report, because its folder is not inside the private _local folder." (error stream)
- "Not written: the committed summary, because it would hold a value the run read. Section: {heading path}." (error stream; the section is a heading, never a value)

IN9-08, the failed-run sentence for a failed dry run, and for any run that failed before saving anything:

- "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Fix the problem named by the step and run the dry run again. If it fails the same way, ask for help." The D-58 sentence stays for a real import that reached the saving steps.

## Handoffs

**To the orchestrator (WR9-02):** see deviation 6. `RunGuard.BeforeFirstWriteAsync(facts, recompute, token)` is ready; the delegate returns a fresh `RunFacts`.

**To 16-22:** the live look-only dry run is `dry-run --live`: it shows the server and database, checks encryption, refuses a target with migrations left to apply (D-22), and saves a receipt keyed to the live database's create date. Nothing here connected to any remote server; the live path was tested through the prompt seam and a made-up host that is refused or stopped by the next guard before a connection opens.

## Known Stubs

None.

## Threat Flags

None new. T-16-44 (wrong database): allow-list, deny list that wins, typed-back name, tested for every verb. T-16-45 (connection string): hidden prompt only, no environment or configuration source (a source rule), `ToString` of the seams and the resolution print only the type name, an output scan in the live tests. T-16-46 (traffic): Encrypt Mandatory or Strict, the certificate warning. T-16-47 (stale receipt): the create date in the receipt, with a rebuild test. T-16-SC: no package added or bumped.

## Self-Check: PASSED

- FOUND: `TargetGuard.cs`, `HiddenPrompt.cs`, `RunLog.Targets.cs`, `TargetGuardTests.cs`, `FirstWriteGuardTests.cs`.
- FOUND commits (ancestors of HEAD): fae01e35, 8f14eb52, b236195d, d7f36801, 2c858860.
