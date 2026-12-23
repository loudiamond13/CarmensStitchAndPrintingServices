---
phase: 16-legacy-data-import
plan: 17
subsystem: legacy-tools
tags: [legacy, guards, d-06, d-07, d-51, d-53, d-58, p10, mig-04]
created: "2026-12-16T16:56:00-06:00"
updated: "2026-12-16T16:56:00-06:00"
requires: ["16-15"]
provides:
  - RunGuard, DryRunReceipt, RestoreReceipt, RestoreFacts, RunFingerprints, RunFiles in tools/Csps.LegacyMigration/Guards
  - backup hash check, restore-count check, read-only check, 60-minute dry-run receipt with plan hash and staff fingerprint
  - dry-run host with a write-refusing connection and the inactive stamp scope
affects: [16-18, 16-19, 16-20, 16-22]
tech-stack:
  added: []
  patterns: [one guard class with a hook per stage, receipt as five fixed lines, harness keeps the fake restore read-only during a run]
key-files:
  created:
    - tools/Csps.LegacyMigration/Guards/RunGuard.cs
    - tools/Csps.LegacyMigration/Guards/DryRunReceipt.cs
    - tools/Csps.LegacyMigration/Guards/RestoreReceipt.cs
    - tools/Csps.LegacyMigration/Guards/RestoreFacts.cs
    - tools/Csps.LegacyMigration/Guards/RunFingerprints.cs
    - tools/Csps.LegacyMigration/Guards/RunFiles.cs
    - tests/Csps.LegacyMigration.Tests/BackupGuardTests.cs
    - tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs
    - tests/Csps.LegacyMigration.Tests/DryRunHostTests.cs
  modified:
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationHost.cs
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/RunLog.cs
    - tools/Csps.LegacyMigration/RunProgress.cs
    - tools/Csps.Legacy.Shared/Mapping/MappedRows.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs
    - src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs
    - tests/Csps.Legacy.Testing/FakeLegacyRestore.cs
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
key-decisions:
  - "The guards read the backup as a stream and the restore through the shared read-only context over the catalog views (LINQ only); no new SQL in tool code (D-59)"
  - "The dry-run receipt carries a fifth line, the staff fingerprint, so D-51 needs no second file"
  - "The part-belongs check is removed (IN8-07) and a test pins the grouping that made it unreachable"
requirements-completed: [MIG-04]
duration: about 4 h across two sessions (a usage pause in the middle)
completed: 2026-12-16
status: complete
commits: 2
plan_head_before: bd47dbd001ef27ae5b9f959bf93a12ce296332db
plan_head_after: d0d8289bdd9356afe1ff077951f7c3b1074d5dd6
actuals:
  tokens: 52000
  tasks: 3
  commits: 2
---

# Phase 16 Plan 17: The tool proves its source: the verified backup, a read-only restore and a fresh dry run Summary

*Created: 2026-12-16T16:56:00-06:00 · Updated: 2026-12-16T16:56:00-06:00*

Before it reads anything, the tool now hashes the backup and refuses any file that is not the verified one. It checks the restore's table counts against the Phase 3 receipt, and a real run also needs a read-only restore. A passing dry run saves a receipt. A real run is refused unless that receipt is under 60 minutes old and matches the backup, the target, the rows still to import and the matched staff accounts.

`actuals.tokens` is a rough chars/4 figure over the diff. `commits` is measured from the base to HEAD before this SUMMARY commit. `.planning/` files that are not this SUMMARY were not changed; STATE.md and ROADMAP.md were not touched.

## What was built

- **Backup (D-07).** `RunGuard` streams a SHA-256 of the backup. It must equal the hash in the Phase 3 receipt and start with the committed prefix (`MigrationSeams.VerifiedHashPrefix`, pinned by a test against `.planning/LEGACY-SCHEMA.md`). A prefix that is empty, short or not hex is refused, so it cannot match everything.
- **Restore (receipt).** `RestoreFacts` reads each table's row count and the database's read-only flag through `DiscoveryDbContext` and the catalog views (the tool's existing read path). The counts must equal the receipt's table list exactly (`RestoreReceipt` reads the script's table shape strictly).
- **Read-only (P10).** A real run is refused on a restore that is not read-only. A dry run prints the same sentence as a warning and goes on.
- **Dry-run receipt (D-06, D-51).** `DryRunReceipt` has five fixed lines: `passed-at-utc=`, `backup-sha256=`, `target=` (`server|database`), `plan-hash=` (orders and expenses still to import) and `staff-fingerprint=` (hash of the matched staff account ids). It is saved to `_local/legacy-migration/dry-run.txt` (git-ignored). The real run checks it twice: in the prepare step, before the lists are printed, and again just before the first write. It must be 0 to 60 minutes old and every value must equal a fresh check.
- **Seams.** `MigrationSeams` takes a required fourth argument `RunFiles` (backup, receipt, prefix, dry-run receipt). There is no default, so no caller can switch a guard off by leaving it out. `ForOwnerPc()` finds the repository root from `Csps.slnx` and points at `_local/`.
- **Dry-run host (WR8-01, IN6-02).** `MigrationHost.Build(..., dryRun)`: a dry run leaves out the active stamp scope (the inactive default applies) and adds `ReadOnlyCommandGuard` to the target connection. Any command that is not a LINQ read throws.
- **Run step.** New `RunStep.CheckingBackup` ("checking the backup and the restore").

## Orchestrator items

| Item | Outcome |
| ---- | ------- |
| D-51 (WR6-01) | Done. Fingerprint is line five of the dry-run receipt. A real run with a different or missing value is refused. Tests use made-up Guids and a swapped made-up account. Mutation check: a fingerprint that ignores the accounts makes the swap test fail. |
| WR6-02 | Done. `ForOwnerPc()` is pinned to `ConfirmedPeople.OwnerConfirmed` (same instance), and a fact shows it is not one of the harness sets (5 pairs against 3). The target database name is also pinned to `CSPS_Rehearsal` (WR6-03 interim). |
| IN6-02 | Done. A dry-run host resolves `IsActive == false`, a real-run host `true`. |
| WR8-01 | Done. Dry-run host refuses a save (`DbUpdateException` over the guard's error). The writes-nothing proof now hashes every column of every row of every entity type (soft-deleted rows included) before and after, on a target that holds a staff order and a Garments entry. A second fact shows the snapshot sees an update that leaves all counts unchanged. |
| WR8-02 | Done. The cancel theory asserts exit 1, the cancel message, no partial order, and fewer than 3 orders saved after the first run, with no `if`. Cases 1 to 11 (a full run reads the clock 13 times; cases 12 and 13 land after the last order and were left out). Mutation check: with the cancel token replaced by `CancellationToken.None` in `Program`, all 11 cases fail. |
| IN8-03 (D-58) | Done. See "New wording for the owner". |
| IN8-04 | Done. `error.FieldErrors ?? throw new InvalidOperationException(...)`. This is the only `src/` change. |
| IN8-05 | Done. The importer builds the approved set from the public constant sentences of `ExpenseRules` and `ImportedAttribution` (reflection) and prints a message only if it is `Legacy expense {id}: ` plus exactly one of them. Facts: an unapproved tail, an approved sentence followed by extra text, and a sentence with no prefix are not printed. The 16-15 tests used made-up sentences ("Describe it."); they now use the real constants. |
| IN8-06 | Done. `LegacyMappingContext.Window` and `UsedOrderTypeId` are required constructor arguments. Callers: `ImportPlan` (unchanged values) and `MappingTestData.Context` (explicit `LegacyTimeWindow.Open` and null). No LegacyFitCheck caller exists; its results are unchanged (507 tests, same 2 skips). |
| IN8-07 | Removed `CheckPartsBelong`, the reason key `part.not-in-order` and the fact for it. Reason: its only caller (`ImportPlan`, through `LegacyImportSet.PartsByOrder`) groups each part by its own order id, so it could not fire. A new fact (`EveryPartIsGroupedUnderItsOwnOrderId`) pins that grouping instead, and the `MapOrder` doc says the caller groups the parts. |
| D-59 | Followed. No inline SQL in tool code. File facts come from a streamed hash, restore facts from the catalog views through the existing read context. The test-only raw SQL is in the kit (`FakeLegacyRestore`): `MakeReadOnlyAsync` and `MakeWritableAsync` run one `ALTER DATABASE` for the fake's own validated `CSPS_Test_` name, from the master database on an unpooled connection. |
| D-55 | Untouched. `--stop-after-orders` stays as built. |

## TDD and verification (real results)

- **RED, honestly.** The guard code was written before its tests for the tracer, so the RED proof is by mutation: with `CheckSourceAsync` neutralised, 10 of 25 `BackupGuardTests` failed; with the guard in, 25 of 25 pass. Further mutations: an extra receipt key fails the five-key fact and the parse facts; a fingerprint over no accounts fails the swap fact; ignoring the cancel token fails all 11 cancel cases. Each mutation was reverted and the touched file re-touched so no stale binary stayed (one stale build caused a false failure earlier and was found and fixed). I did not run `gsd_run check tdd-red-evidence` (no adapter for xUnit v3 MTP output, as in earlier plans).
- `dotnet build Csps.slnx -tl:off -warnaserror` (Debug): 0 Warning(s), 0 Error(s). Same with `-c Release`: 0 Warning(s), 0 Error(s).
- `dotnet format Csps.slnx --verify-no-changes`: exit 0 (one import-order fix was needed first).
- `tests/Csps.LegacyMigration.Tests`: total 320, failed 0, succeeded 320.
- `tests/Csps.Legacy.Shared.Tests`: total 270, failed 0, succeeded 270.
- `tests/Csps.LegacyFitCheck.Tests`: total 507, failed 0, succeeded 505, skipped 2 (as before).
- `tests/Csps.ArchitectureTests`: total 680, failed 0, succeeded 680.
- `tests/Csps.Application.UnitTests`: total 3582, failed 0, succeeded 3582.
- Preflight ran first: all four ports free, no other project's test processes. `gitleaks git --staged` ran before each commit: no leaks. The real backup, receipt and `CSPS_Legacy_Restore` were never opened. Test data is made up (random bytes for the `.bak`, `SENTINEL`, `@example.invalid`).
- Acceptance greps: refusal sentence in `RunGuard.cs` 1; prefix in `MigrationSeams.cs` 1; `plan-hash=` in `DryRunReceipt.cs` 1; `MakeReadOnlyAsync` in the kit 1; `password` or `user id` in `DryRunReceipt.cs` 0.

### Flake record (not hidden)

The fake restore's read-only flag was, in about 2 runs out of 320 under full parallel load, seen as not set by the tool a moment after the harness had read it as set. It happened in the tool's own run, so the refusal was correct. An isolated 60-toggle stress run, and a test that created another database in between, never showed it. I did not find the cause (it did not depend on one test). Mitigation, in the test harness only: the harness sets the flag from the master database, retries up to 3 times until it reads true, and when a run that expects a read-only restore is refused for that one sentence it sets the flag again and runs that command once more. Direct `Program.RunAsync` callers (the cancel theory and the fake-clock receipt facts) have no retry; the last two full runs of the tool project had no failure. The tool's behavior is not changed by this.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 to 3, items 1 to 5, 8 | 8f6225cb | guards, receipts, seams, dry-run host, harness, IN8-05, tests |
| items 6, 7, 9, 10 | d0d8289b | required window and order type, part check removed, handler null read, failed-run message |

## Deviations from Plan

**1. [Rule 3 - Blocking] Hook names and shape.** The plan names `BeforeDryRunAsync`, `AfterDryRunAsync(planHash)` and `BeforeImportAsync(planHash)`. The receipt check needs the plan, which exists only after the source is read, so the hooks are: `BeforeDryRunAsync` and `BeforeImportAsync` (source checks, before anything is read), `BeforeFirstWriteAsync(RunFacts)` (receipt check) and `AfterDryRunAsync(RunFacts)` (saves the receipt). `RunFacts` is the plan hash and the staff fingerprint. Each still returns a refusal line or null.

**2. [Rule 2 - Missing critical functionality] The receipt has five lines, not four.** The fifth is the staff fingerprint (D-51). The privacy fact checks exactly five keys.

**3. [Rule 3 - Blocking] The seams took a required `RunFiles` argument** instead of four separate properties, so no caller can leave a guard off. Two dummy-seam constructions in `ProgramTests` and `RunGuardsTests` were updated, plus two `MigrationHost.Build` callers (`dryRun: false`).

**4. [Rule 3 - Blocking] A new `RunStep.CheckingBackup`**, so a failed run says which step it was in.

**5. Harness semantics changed.** `harness.RunAsync`, `DryRunAsync` and `ImportAsync` now run on a read-only restore (it is writable again afterwards, so tests can still edit the restore between runs, and `ReconcilerTests` needed no edit). `ImportAsync` runs a dry run first. `RunOnWritableRestoreAsync` is the way to test the not-read-only refusal. The receipt follows the restore's counts at every run until a test overrides one.

**6. Dry-run warning goes to the normal output** as `Warning: ...`, so the error output stays empty on a passing dry run.

**7. Commit trailer.** The plan text says "Claude Opus 5.5"; the dispatch asked for Sonnet 5.5.

**8. Commit 1 holds the IN8-03 test lines** (in `ProgramTests`) that need commit 2's message change, so commit 1 alone would fail that one fact; the branch tip is green.

## Open owner questions

1. **Resuming needs a new dry run.** The plan hash covers only what is still to import. After an interrupted real run (or `--stop-after-orders`), the next `import` is refused with "Run a dry run first" until the dry run is repeated, because the rows still to import have changed. The failed-run message says so. Recommended: keep (it catches rows added between the dry run and the import, and the dry run is quick). Alternative: hash the full plan, so a resume needs no new dry run, but a row added to the target between the two runs would no longer be caught.
2. **The staff fingerprint protects the 60-minute window only.** It catches a swapped account between the dry run and the real run, which is what D-51 asks. A swap made before the dry run is still for the owner to see in the rehearsal report. Recommended: keep. Alternative: a separate fingerprint file the owner re-saves on purpose, valid until they change it.
3. **An inactive matched account is still accepted** (the fingerprint holds ids only; WR6-01's second suggestion was not done, D-50/D-51 pin the shape and the ids). Recommended: keep (15 D-43).
4. **A missing or unreadable backup or restore receipt** shows a new sentence (below), not "not the verified file". Recommended: keep. Alternative: reuse the verified-file sentence.
5. **The real Phase 3 receipt is expected in the script's table shape.** If it differs, the owner sees the "could not be read" sentence at the 16-22 rehearsal and the parser changes then, as the plan says.

## New wording for the owner

Refusal and warning lines (all fixed sentences, no name, amount, hash, path or connection text):

- "This backup is not the verified file."
- "The restore does not match the receipt."
- "The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first." (a refusal for a real run; for a dry run it is printed as `Warning: ...`)
- "Run a dry run first: no recent passing dry run matches this backup and target."
- "The backup file or its receipt could not be read." (new)
- "The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people." (new)
- "The dry run passed, but its receipt could not be saved, so a real run will be refused." (new)

Failed-run message (D-58, IN8-03), replacing "Run the dry run again, and if it fails the same way, ask for help.":

"The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Run the import again to finish: what is already saved is skipped. If it asks for a dry run first, do that and then run the import. If it fails the same way, ask for help."

Run step name: "checking the backup and the restore".

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema. T-16-37 to T-16-40 are mitigated as planned; T-16-SC: no package added or bumped. The dry-run receipt is a git-ignored local file with times, hashes and the target identity only.

## Self-Check: PASSED

All created files exist and commits 8f6225cb and d0d8289b are in the branch history.
