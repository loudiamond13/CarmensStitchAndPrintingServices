---
phase: 15-legacy-discovery-mapping
plan: 05
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, tdd, read-only]
created: "2026-12-11T06:48:00-06:00"
updated: "2026-12-11T06:48:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-01 schema verb and plan 15-15 column metadata and the real 17-table inventory"
provides:
  - "DiscoveryDbContext: a second read-only context over a full model (Orders here), with the same guard as the fit-check context"
  - "InventoryCheck and a Model coverage section in the schema facts: unknown tables, unknown columns and missing columns, by name"
  - "FakeLegacyRestore: a throwaway restore built from the full model, for plan 15-16 to widen"
affects: [15-16]

plan_head_before: 5cae3c1fd47e464b567c299a58c6acf362ee3ea5
plan_head_after: 1cf03f976b327cc9581822696dae38f8c5ee5aac
actuals:
  tokens: 8900
  tasks: 2
  commits: 3

tech-stack:
  added: []
  patterns:
    - "The catalog readers (WriteEvidence, SchemaCatalog) take any DbContext and read through Set<T>(), so both read contexts share them"
    - "Full-model row types are named Full{Table}Row and kept apart from the 7.1 Legacy{Table}Row types"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Source/LegacyFullModel.cs
    - tools/Csps.LegacyFitCheck/Source/DiscoveryDbContext.cs
    - tools/Csps.LegacyFitCheck/Discovery/InventoryCheck.cs
    - tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyRestore.cs
    - tests/Csps.LegacyFitCheck.Tests/InventoryCheckTests.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Source/WriteEvidence.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs
    - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs

key-decisions:
  - "A mismatch in the model coverage is reported in the facts file and does not fail the run (the plan asks for a report)"
  - "A model table the restore lacks lists every one of its columns as missing, so there is no fourth count"
  - "The Model coverage section sits right after the Database block, so it is the first thing a reader sees"

requirements-completed: [MIG-01]

coverage:
  - id: D1
    description: "schema reads the restore through DiscoveryDbContext over the full model; the 7.1 model, context and LegacyModelTests are unchanged"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#ARestoreThatMatchesTheModelReportsZeroUnknownAndZeroMissing"
        status: pass
      - kind: command
        ref: "git diff --stat -- Source/LegacyModel.cs Source/LegacyDbContext.cs LegacyModelTests.cs (prints nothing)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The facts file has a Model coverage section, and a column added to or dropped from a restore shows up by name"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/InventoryCheckTests.cs#ALegacyColumnAddedToARestoreIsListedByName"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/InventoryCheckTests.cs#AModelColumnDroppedFromARestoreIsListedByName"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#AColumnAddedToTheRestoreShowsUpInTheModelCoverageByName"
        status: pass
    human_judgment: false
  - id: D3
    description: "The discovery context refuses SaveChanges, bulk update, bulk delete and raw SQL and changes nothing"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#SaveChangesIsRefused"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#BulkDeleteAndBulkUpdateAreRefusedAndChangeNothing"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#RawSqlCommandsAreRefusedAndChangeNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "The plan 15-01 facts keep running on FakeLegacyDatabase and still pass"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#TheFakeRestoreGivesOneCountsOnlyFactsFileWithEveryTableAndItsRows"
        status: pass
    human_judgment: false

duration: 8min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 05: A separate read-only discovery model and a model coverage check, proven on Orders Summary

**The `schema` verb now reads the restore through `DiscoveryDbContext`, a guarded read-only context over a full model (Orders, all 15 columns), and its facts file reports which tables and columns the model does not cover, by name.**

*Created: 2026-12-11T06:48:00-06:00 · Updated: 2026-12-11T06:48:00-06:00*

## Performance

- **Duration:** about 8 min
- **Tasks:** 2 of 2
- **Files:** 6 created, 5 modified
- **Commits:** 3 task commits (Task 1 RED and GREEN, Task 2 tests only), plus this SUMMARY commit

## Accomplishments

- `FullOrdersRow` holds every Orders column from the real inventory (15 columns, types and lengths as the facts file lists them: `money` for the four amounts and TotalAmount, `datetime` for OrderDate, `nvarchar(100)` for OrderName and Note, `nvarchar(50)` for CreatedBy, UpdatedBy and DeletedBy, nullable `bit` and `int` where the inventory says yes). `LegacyFullModel.Configure` maps it to `Orders`. Plan 15-16 adds the other 16 tables.
- `DiscoveryDbContext` copies the fit-check context wiring: `ReadOnlyCommandGuard`, NoTracking and throwing SaveChanges (all four overloads). It maps `LegacyFullModel` and `CatalogViews`.
- `WriteEvidence.CaptureAsync` and `DatabaseIdAsync` take `DbContext`, as does `SchemaCatalog.ReadAsync`. Both read through `Set<T>()`, so the fit-check call sites compile unchanged.
- `InventoryCheck.CompareAsync` reads table and column names from the EF model (`GetTableName`, `GetColumnName`) and compares them, ordinally, with `sys.tables` and `INFORMATION_SCHEMA.COLUMNS` (dbo). A restore table with no entity is an unknown table (its columns are not also counted as unknown). A restore column in a mapped table without a property is an unknown column. A model column the restore lacks is a missing column. Entries are `Table.Column`, sorted.
- `SchemaFactsRenderer` writes `## Model coverage` after the Database block: three count lines (`Unknown tables: n`, `Unknown columns: n`, `Missing columns: n`) and, only when a count is above zero, a `### ...` list of the names. The renderer takes the result as an optional third parameter, so the plan 15-15 renderer tests are unchanged.
- `DiscoveryRunner.SchemaAsync` opens `DiscoveryDbContext` and runs the coverage check inside the same never-committed read transaction, between the two write-evidence captures.
- `FakeLegacyRestore` builds a throwaway database from the full model with a private nested write context, and offers `AddRowAsync<T>`, `CountAsync<T>`, `OrderNameAsync` and the test-only `ExecuteTestSqlAsync`.

## Task Commits

1. **Task 1 RED:** `174b05b2` test(15-05): add failing tests for the model coverage check
2. **Task 1 GREEN:** `badc6aa5` feat(15-05): schema reads through the full model and reports model coverage
3. **Task 2:** `1cf03f97` test(15-05): prove the discovery context refuses every write (no code change was needed)

## TDD Gate Compliance

- **Task 1 RED:** the model, the context and the fake were added as declarative scaffolding, and `InventoryCheck.CompareAsync` was a stub that threw `NotImplementedException`. Result: `total: 15, failed: 8, succeeded: 7` (6 `InventoryCheckTests` and the 2 new `DiscoveryRunnerTests` facts failed; for the runner facts the message was `lines should contain "## Model coverage"`). The 7 passing were the existing runner facts. Semantic assessment: each failure was on the planned assertion, not a build or fixture fault. The `check tdd-red-evidence` classifier was not run, because xunit v3 Microsoft Testing Platform output is not one of its formats (same as plans 15-01 and 15-15).
- **Task 1 GREEN:** `InventoryCheckTests`, `DiscoveryRunnerTests` and `FitCheckRunnerTests`: `Passed! total: 31 failed: 0 succeeded: 31`.
- **Task 2:** the four facts passed on first run against Task 1's wiring, as the plan expected, so the cause note is: no fix was needed. To show the facts do test the guard, `.AddInterceptors(new ReadOnlyCommandGuard())` was commented out for one run: `total: 4, failed: 2` (`BulkDeleteAndBulkUpdateAreRefusedAndChangeNothing`, `RawSqlCommandsAreRefusedAndChangeNothing`), then restored (`git status` showed only the new test file). `SaveChangesIsRefused` does not depend on the guard because the override throws first.
- No REFACTOR change.

## Verification Evidence

- Preflight ran before the test runs: ports 5180, 5115, 7028 and 5199 free, no dev or test processes.
- Full suite after Task 2: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` gave `Passed! total: 320 failed: 0 succeeded: 319 skipped: 1`. The one skip is the pre-existing symbolic-link test noted in plan 15-15.
- `dotnet build Csps.slnx -warnaserror`: `0 Warning(s) 0 Error(s)`, run after Task 1 and again after Task 2.
- Acceptance greps: `DiscoveryDbContext.Open` in DiscoveryRunner.cs = 1, `Unknown columns` in SchemaFactsRenderer.cs = 2, `ReadOnlyCommandGuard` in DiscoveryDbContext.cs = 1, `DiscoveryDbContext` in DiscoveryModelTests.cs = 4. `git diff --stat` on `LegacyModel.cs`, `LegacyDbContext.cs` and `LegacyModelTests.cs` printed nothing.
- `ToolSourceRulesTests` (no raw SQL, no logging hooks in the tool) passes inside the full suite. The only raw SQL added is in the tests (`ExecuteTestSqlAsync` and the guard facts).
- gitleaks found no leaks on each staged change. No real value, host name, e-mail or local path is in the new files: the fake data uses `SENTINEL-` values only. No `_local` file was created in this worktree, and the only `_local` file read was the counts-only `schema-facts-20261211-123435.md` (for the Orders column list).

## Deviations from Plan

**1. [Rule 3 - Blocking] `SchemaCatalog.ReadAsync` also takes `DbContext`**
- **Found during:** Task 1 GREEN
- **Issue:** the plan changes `SchemaAsync` to open `DiscoveryDbContext`, but `SchemaCatalog.ReadAsync` took `LegacyDbContext`, and `SchemaCatalog.cs` is not in the plan's file list.
- **Fix:** it reads through `Set<CatalogTableRow>()`, `Set<CatalogPartitionRow>()`, `Set<LegacyColumn>()` and `Set<CatalogDatabaseRow>()`, as `WriteEvidence` now does. The existing `SchemaCatalogTests` still pass `LegacyDbContext` unchanged.
- **Files modified:** `tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs`
- **Commit:** `badc6aa5`

**Total deviations:** 1 auto-fixed (1 blocking, an unlisted file). **Impact:** none on behavior.

Notes, not deviations:

- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, from the harness attribution rule. The plan text asked for "Claude Opus 5.5".
- On `FakeLegacyDatabase` runs (the plan 15-01 facts) the coverage section shows 9 unknown tables and 2 missing Orders columns, because only Orders is modeled so far. No fact asserts it and the run still succeeds. Plan 15-16 widens the model and moves those facts to `FakeLegacyRestore`.
- `__EFMigrationsHistory` is a user table in the restore, so plan 15-16 must model it (or accept it as the one unknown table), or the real run will report it.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. T-15-12 is mitigated: `DiscoveryDbContext` has the same guard wiring and `DiscoveryModelTests` proves writes and raw SQL are refused. T-15-SC: no package was added or bumped.

## Issues Encountered

None.

## Self-Check: PASSED

- Created files exist on disk: `LegacyFullModel.cs`, `DiscoveryDbContext.cs`, `InventoryCheck.cs`, `FakeLegacyRestore.cs`, `InventoryCheckTests.cs`, `DiscoveryModelTests.cs`.
- Commits `174b05b2`, `badc6aa5` and `1cf03f97` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them).
