---
phase: 16-legacy-data-import
plan: 14
subsystem: legacy-tools
tags: [legacy, import-tool, tracer, d-46, wr5-06, wr5-07, wr5-08]
created: "2026-12-16T06:10:00-06:00"
updated: "2026-12-16T06:10:00-06:00"
requires: ["16-11", "16-12", "16-13"]
provides:
  - tools/Csps.LegacyMigration dry-run and import verbs (ImportCommand, OrderImporter, CompanyExpenseImporter, GarmentsProductType)
  - MigrationHost (active stamp scope, holder actor and request context, no logger providers)
  - ConfirmedPeople (the D-46 pin of the confirmed people pairs)
  - RunLog (counts-only lines)
  - tool source rules for host loggers, console use, exception text and internal types
affects: [16-15, 16-16, 16-17, 16-18, 16-19, 16-20, 16-22]
tech-stack:
  added: []
  patterns: [one DI scope per order and per batch, run log as the only writer, verb table with allowed options and an injectable overload for failure tests]
key-files:
  created:
    - tools/Csps.LegacyMigration/Hosting/MigrationHost.cs
    - tools/Csps.LegacyMigration/Hosting/ActiveImportStampScope.cs
    - tools/Csps.LegacyMigration/Hosting/LegacyImportActor.cs
    - tools/Csps.LegacyMigration/Hosting/LegacyImportRequestContext.cs
    - tools/Csps.LegacyMigration/Hosting/ToolCalendar.cs
    - tools/Csps.LegacyMigration/Reading/LegacyImportSource.cs
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Importing/OrderImporter.cs
    - tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs
    - tools/Csps.LegacyMigration/Importing/GarmentsProductType.cs
    - tools/Csps.LegacyMigration/Importing/ConfirmedPeople.cs
    - tools/Csps.LegacyMigration/RunLog.cs
    - tests/Csps.LegacyMigration.Tests/EndToEndTests.cs
    - tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs
  modified:
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
    - tests/Csps.LegacyMigration.Tests/MigrationToolSourceRulesTests.cs
    - tests/Csps.ArchitectureTests/InfrastructureInternalsTests.cs
    - src/Csps.Infrastructure/Csps.Infrastructure.csproj
key-decisions:
  - "The confirmed people pairs are pinned by shape only (pseudonym, matched or not, how, role check, ambiguity), so no real id, name or email is in a tracked file"
  - "Both dry-run and import refuse a changed people set before any read of orders or any write"
  - "The Infrastructure grant to the tool stays, for the internal unit of work; a source rule bans every other internal Infrastructure type in the tool"
  - "Exit codes: 0 done, 1 failed or cancelled, 2 refused before any write, 64 usage"
requirements-completed: [MIG-04]
duration: about 1 h 25 min
completed: 2026-12-16
status: complete
commits: 9
plan_head_before: e14ff1e4e8cb6aa355758000234777e976d18244
plan_head_after: f38ddd181d51ba022d872a7eaff8083f8df91723
actuals:
  tokens: 24000
  tasks: 3
  commits: 9
---

# Phase 16 Plan 14: The import tool moves the fake restore end to end, with the D-46 refusal and safe exits Summary

*Created: 2026-12-16T06:10:00-06:00 · Updated: 2026-12-16T06:10:00-06:00*

The tool now has its two verbs. `dry-run` (and `--dry-run`, alone or after `import`) reads the legacy restore, maps every row with the approved mapping and writes nothing. `import` writes the same set to a migrated target: Garments first, then each order in its own transaction with all its parts, then the company expenses in batches of 50. A second run changes nothing and reports every record as skipped. The D-46 refusal, the safe exits and the logging rules from the review are in.

`actuals.tokens` is chars/4 over the diff from the plan base to HEAD (lock files none). `commits` is measured from the base to HEAD before this SUMMARY commit; the SUMMARY commit is not counted.

## What was built

- **Verbs and exits (Task 1, 3).** `Program` has a verb table with the options each verb accepts. `--dry-run` alone means the dry-run verb. An unknown option on a known verb, or a connection string typed after any verb, is exit 64 before any database is opened, and the text is never printed. Exit 0 done, 1 failed or cancelled, 2 refused before a write, 64 usage.
- **Host (Task 1).** `MigrationHost.Build` registers the active import stamp scope, the holder as actor and request context (correlation id = run id) and `ClearProviders()` before the persistence services. It registers orders, expenses, money (for the public staff reader), the internal unit of work, a Manila business calendar and the two import handlers.
- **Reader (Task 1).** `LegacyImportSource.ReadAsync` reads every table the import needs through the read-only context inside one read transaction that is never committed.
- **Orders (Task 1).** `OrderImporter` skips an existing number, imports one order per scope and transaction in legacy id order, retries once on Busy, counts a `NumberTaken` as skipped, and stops on the first refusal with the legacy id, error code and field paths only.
- **Company expenses and Garments (Task 2).** `CompanyExpenseImporter` sends batches of 50, one scope per batch (review WR3-02). `GarmentsProductType` finds Garments by normalized name (active or retired, left as it is) or creates it and retires it in one save, by the holder, with no audit entry.
- **Run log (Task 3).** `RunLog` holds the only output sentences: counts, legacy ids, reason keys, pseudonyms. Nothing else writes a line.

## Extra items (orchestrator notes)

| Item | Outcome |
| ---- | ------- |
| D-46 refusal | Done. `ConfirmedPeople.OwnerConfirmed` holds the five pairs of 15 D-30 (Legacy staff 1 to 4 unmatched, 5 matched by email, role rule passes) and the counts 1/0/0/4/0/0/0. Source of the pin: `.planning/LEGACY-MAPPING.md` "People" table and result line; a fact fails if that line changes. A run whose pairs or counts differ exits 2, writes nothing, and prints only pseudonyms and counts. Fixture: `ToolHarness.FakeConfirmedPeople` (three made-up users, none matched), passed through `MigrationSeams.ConfirmedPeople`. Facts cover a moved pair, a role-flagged match, a display-name match, an extra legacy user, the unchanged set (no difference), and a real staff account added to the target that now matches a legacy email. |
| WR5-06 | Done. `RunAsync` catches everything: exit 1 with a fixed message, no exception text, type name, server or database name, or stack trace. Tested with a verb that throws a message holding a fake secret and server text, an `AggregateException` wrapper, and a target database that does not exist. `Main` wires Ctrl+C to a token. Cancel prints a fixed message and exits 1. How the transaction behaves: each order and each batch is one transaction, so a cancel rolls back the one in flight; orders already saved stay and the next run skips them. A theory cancels the run at 8 different clock reads (so at different steps of Garments, an order and its save), then asserts no order is half saved and that the next run finishes with 3 orders, 4 items and 1 company expense. |
| WR5-08 | Done. The host clears all logger providers (fact over the built provider and a source rule that the host file contains `ClearProviders()`). New source rules: banned tokens `AddConsole`, `AddDebug`, `AddSimpleConsole`, `AddSerilog`, `ILogger<`, `Host.CreateDefaultBuilder`, `Host.CreateApplicationBuilder`; only `Program.cs` touches `Console`; only `Program.cs` and `RunLog.cs` write lines; no `.Message`, `.ToString()`, `.StackTrace`, `.InnerException` or `{exception}` text of an exception. Each rule has scanner facts and was mutation-checked with scratch files. |
| WR5-07 | **Kept the grant, for an internal type.** The tool registers `CspsUnitOfWork`, which is internal and has no public registration (`IUnitOfWork` is only registered inside `AddInfrastructure`). The old reason (the audit trail) was wrong for this plan, so the csproj comment and the pinned-list comment now say "unit of work". A new source rule fails if the tool names any other internal Infrastructure type, so the grant is not a way to the stores or interceptors. The staff reader needed no grant (`AddCspsMoney` is public). If the owner prefers no grant at all, the alternative is a public `AddCspsUnitOfWork()` in Infrastructure, which also lets the fit check drop its grant. |
| D-45 P2-06 runbook line | Done. The usage text ends with "Never run the import against a database staff have started using." Nothing refuses yet; that is a later item. |
| Exit 64 | Unchanged from the skeleton. |

## Review items that name 16-14 and were not in the orchestrator's list

| Item | Outcome |
| ---- | ------- |
| IN5-04 | Done: usage facts for each verb with `--source` and `--target` text, exit 64, text never printed. |
| WR3-02 | Done in the tool: one fresh scope per batch. |
| WR3-01 | Not done. The handler returns the first failure without the row's legacy id; fixing it changes `ImportCompanyExpensesHandler` (src). The tool reports the first legacy id of the batch and the error code. Recommend 16-24 (src side), or 16-15, whose plan step checks every row before any write. |
| WR2-02, WR2-03, WR3-03, IN2-04, IN2-05, IN3-04, IN3-05, IN3-06 | Not done. All are src-side handler, domain or Infrastructure test changes; D-48 gives the src side and the code-review test gaps to plan 16-24. Listed here so nobody assumes 16-14 did them. |

## TDD and verification (real results)

- **RED:** `4cf93eee` (both tracer facts failed with exit 64), `569dd3f4` (2 of 13 failed: the company expense facts), `fb565207` (the people gate facts did not compile: `ConfirmedPeople` did not exist). `gsd_run check tdd-red-evidence` was not run, as in plans 16-08, 16-11 and 16-13: it has no adapter for xUnit v3 MTP output.
- **Order of work, honestly:** Garments was needed by the tracer (items name its id), so `GarmentsProductType` landed with Task 1 and its facts were written in Task 2 against existing code. Most Task 3 facts (second run, `--dry-run`, usage errors, cancel, failure exit) passed on arrival because `Program`, `RunLog` and the skip logic were written in tasks 1 and 2. To prove those facts can fail, two mutations were made and reverted: `import --dry-run` ignoring the flag failed `TheDryRunOptionMatchesTheDryRunVerb`; skipping the retire of Garments failed `GarmentsIsCreatedRetiredByTheHolderAndWritesNoAuditRow`. The three new scanner rules were mutation-checked with scratch files (`Console.WriteLine`, `exception.Message`, `AddConsole` and a host without `ClearProviders()` made four rule facts fail).
- **Tracer gate:** the tracer verify (`EndToEndTests`) was re-run end to end after the host fix, 3 of 3, before Task 2.
- `dotnet build Csps.slnx -tl:off -warnaserror` (Debug): 0 Warning(s), 0 Error(s). Same with `-c Release`: 0 Warning(s), 0 Error(s). `dotnet format Csps.slnx --verify-no-changes`: no output, clean.
- `tests/Csps.LegacyMigration.Tests`, Debug: total 142, failed 0, succeeded 142. Release: total 142, failed 0, succeeded 142. (It was 51 at the start of the plan.)
- `tests/Csps.ArchitectureTests`, Debug: total 637, failed 0. Release, `InfrastructureInternalsTests`: 2 of 2.
- Acceptance greps: `class ActiveImportStampScope` in src and tools is 1; the name in `MigrationHost.cs` is 1; `ImportCompanyExpensesHandler` in `CompanyExpenseImporter.cs` is 1; audit tokens in `GarmentsProductType.cs` outside comments is 0; `ASecondRunChangesNothing` is in `EndToEndTests.cs`; the name in `src/` is 0.
- Preflight ran before the database tests: no port in use, no other project's test processes. `gitleaks` ran on every commit: no leaks. Test data is made up (`SENTINEL`, `@example.invalid`, fixed GUIDs).
- No flake seen; no failing test needed a re-run.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 RED | 4cf93eee | tracer facts |
| 1 GREEN | 4bfdae44 | verbs, host, reader, order importer, Garments, run log, safe exits |
| 2 RED | 569dd3f4 | company expense and Garments facts |
| 2 GREEN | dc32056d | company expense importer, batches of 50 |
| 3 | e773a608 | second run, dry-run option, log, usage, cancel and failure exit facts |
| D-46 RED | fb565207 | people gate facts |
| D-46 GREEN | 52c6c7e7 | `ConfirmedPeople`, the refusal |
| WR5-08 | de6f27ce | tool source rules |
| WR5-07 | f38ddd18 | grant comments and the internal-type rule |

## Deviations from Plan

**1. [Rule 3 - Blocking] Garments landed in Task 1.** The tracer's items name the Garments id, so an import cannot succeed without it. Facts for it came in Task 2 (see TDD above).

**2. [Rule 3 - Blocking] `IAuditTrail` is not registered.** The plan asked the host to register the internal `AuditTrail` and the host fact to resolve it, but the plan itself says only 16-20 uses it. Registering it needs the grant for `AuditTrail`, which the review (WR5-07) rejected. The host fact resolves everything 16-14 uses. 16-20 should prefer a public registration method, or add the grant with a rule.

**3. [Rule 3 - Blocking] `ValidateOnBuild` is not used.** It fails on services the tool never resolves (for example `OrderReader` needs `IImageDelivery`). `ValidateScopes` is on, and the host fact resolves what the tool uses.

**4. [Rule 2 - Missing critical functionality] A rejected row stops the run (exit 2) before any write.** Without it a rejected order would reach the importer with no snapshot. This is the smallest form of 16 D-01: it lists `Rejected: {table} {id} ({reason key}).` lines and a count. Plan 16-15 builds the full plan step and report on it.

**5. [Rule 3 - Blocking] Files beyond the plan's list:** `Importing/ImportCommand.cs` (plan 16-15 names this file for the same job, so it will find it), `Importing/ConfirmedPeople.cs`, `Hosting/LegacyImportRequestContext.cs`, `Hosting/ToolCalendar.cs`, `PeopleGateTests.cs`; edits to `ToolHarness.cs` (target and restore properties, a confirmed-people argument) and `MigrationSeams.cs` (one init property). One src edit: a comment line in `Csps.Infrastructure.csproj`.

**6. Commit trailer.** The plan text says "Claude Opus 5.5"; the dispatch asked for Sonnet 5.5.

## Open owner questions

1. **The pin does not hold the real staff id of Legacy staff 5.** Real ids and emails must stay out of tracked files, so the pin is the shape of each pair. If a different staff account later matched that legacy user by email, the pair would still read "matched by email" and pass. Recommended: keep it. It catches the realistic change (a pair appears, disappears, changes rule or breaks the role rule). Alternative: the owner puts a private fingerprint file under `_local/` and the tool compares it too.
2. **The refusal also stops a dry run.** Recommended: keep, because a dry run is the preview of the import. Alternative: let the dry run print the differences and still count.
3. **Names in the note lines.** The tool passes an empty staff-name list, so a matched staff member reads "Legacy import" in the P9 lines until plan 16-15 builds the "First Last" names (D-47 item 2). Only Legacy staff 5 can be matched, and only on a deleted payment or a discount giver.
4. **Whether the grant should go.** See WR5-07 above; recommended: keep it for now and decide with 16-20.

## Known Stubs

- `ImportCommand.Map` passes an empty `StaffNames` dictionary (see owner question 3). Plan 16-15 resolves it.

## Threat Flags

None. No new endpoint, auth path or schema. The existing surface is as planned: T-16-27 (the active scope is declared only in the tool; the 16-13 source rule still passes), T-16-28 (the source is read through the read-only context, never committed), T-16-29 (the run log and the new output rules, tested), T-16-30 (a second run is a no-op, tested), T-16-SC (no package added or bumped).

## Self-Check: PASSED

All created files exist and the commits 4cf93eee, 4bfdae44, 569dd3f4, dc32056d, e773a608, fb565207, 52c6c7e7, de6f27ce and f38ddd18 are in the branch history.
