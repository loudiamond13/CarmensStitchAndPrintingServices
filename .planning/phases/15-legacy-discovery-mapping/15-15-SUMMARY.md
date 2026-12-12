---
phase: 15-legacy-discovery-mapping
plan: 15
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, powershell, tdd, read-only]
created: "2026-12-11T06:36:00-06:00"
updated: "2026-12-11T06:36:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-01: the schema verb, SchemaCatalog, SchemaFactsRenderer, DiscoveryRunner"
provides:
  - "The schema facts list every column of every dbo table (type, null, length, precision, scale, position) plus the compatibility level and the read-only flag"
  - "Restore-LegacyReceipt.ps1 -Status: one line saying whether CSPS_Legacy_Restore exists and is read-only"
  - "The first real schema facts file, in the main checkout's _local/legacy-discovery/ (private, never committed)"
affects: [15-04, 15-05, 15-11, 15-12, 15-16]

plan_head_before: 5413a24c3f2ef57b2efd82f6b248ba2ede800d42
plan_head_after: 3c89e54f23591a271b390e59f1f6aa0cb742b626
actuals:
  tokens: 5700
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Script parameter sets: restore parameters in a default Restore set, -Status in its own set, argument checks only for Restore and before the first connection"
    - "Additive catalog view columns: the fit check's reads of Columns are unchanged"

key-files:
  created:
    - tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Source/CatalogViews.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
    - tools/scripts/Restore-LegacyReceipt.ps1
    - tests/Csps.ArchitectureTests/CutoverRunbookTests.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs

key-decisions:
  - "The Precision cell shows NUMERIC_PRECISION and falls back to DATETIME_PRECISION for date types, so datetime shows 3 and the fixed seven-column table needs no extra column"
  - "The facts reader fails closed (InvalidOperationException) when the server does not list exactly one database with the restore's name"
  - "The restore already existed, so no restore was made and the .bak was not touched"

patterns-established:
  - "Any plan checks the restore with Restore-LegacyReceipt.ps1 -Status, never ad hoc SQL"

requirements-completed: [MIG-01]

coverage:
  - id: D1
    description: "Every column of every table has its type, nullability, length, precision, scale and position in the facts, in position order, and an empty table still lists its columns"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs#AColumnGivesItsTypeNullabilityAndLength"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs#ColumnsComeBackInOrdinalPositionOrder"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs#AnEmptyTableStillListsItsColumns"
        status: pass
    human_judgment: false
  - id: D2
    description: "The facts say the compatibility level and whether the restore is read-only, and render the Columns section"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs#TheFakeRestoreIsNotReadOnlyAndKeepsItsCompatibilityLevel"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs#TheFactsHoldAColumnsSectionAndTheReadOnlyLine"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs#ARestoreThatIsNotReadOnlyRendersReadOnlyNo"
        status: pass
    human_judgment: false
  - id: D3
    description: "-Status prints one state line, reads only master.sys.databases for the fixed name and changes nothing"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/CutoverRunbookTests.cs#ReceiptScriptReportsTheRestoreStateWithoutChangingIt"
        status: pass
    human_judgment: false
  - id: D4
    description: "The first real schema run exits 0 on CSPS_Legacy_Restore and its counts-only facts file is in the main checkout's _local/legacy-discovery/"
    requirement: MIG-01
    verification:
      - kind: command
        ref: "dotnet run --project tools/Csps.LegacyFitCheck -- schema (exit 0, Tables: 17)"
        status: pass
    human_judgment: false

duration: 7min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 15: Column metadata and a restore state switch, then the first real schema run Summary

**The `schema` facts now list every column with its type, nullability, length, precision, scale and position plus the compatibility level and read-only flag, `Restore-LegacyReceipt.ps1 -Status` reports the restore state without changing anything, and the first real `schema` run on CSPS_Legacy_Restore gave a counts-only inventory of 17 tables and 113 columns.**

*Created: 2026-12-11T06:36:00-06:00 · Updated: 2026-12-11T06:36:00-06:00*

## Performance

- **Duration:** about 7 min
- **Tasks:** 3 of 3
- **Files:** 1 created, 6 modified (plus one private facts file under `_local`, not committed)
- **Commits:** 4 task commits (RED and GREEN for tasks 1 and 2). Task 3 produces only the private facts file.

## Accomplishments

- `LegacyColumn` maps IS_NULLABLE, CHARACTER_MAXIMUM_LENGTH, NUMERIC_PRECISION, NUMERIC_SCALE, DATETIME_PRECISION and ORDINAL_POSITION. `CatalogDatabaseRow` maps `is_read_only`. All additive: the fit check's `Columns` reads are unchanged.
- `SchemaCatalog.ReadAsync` returns, per table, its dbo columns in ordinal order, plus the compatibility level and read-only flag of the named database (LINQ only, no raw SQL).
- `SchemaFactsRenderer` adds `Compatibility level:` and `Read-only: yes|no` under `## Database`, and a `## Columns` section with one `### {Table}` table each (`| # | Column | Type | Null | Length | Precision | Scale |`). Length -1 renders as "max", not-applicable cells are empty.
- `Restore-LegacyReceipt.ps1` has a `-Status` switch in its own parameter set. It prints exactly one of `CSPS_Legacy_Restore: present (read-only: yes)`, `CSPS_Legacy_Restore: present (read-only: no)` or `CSPS_Legacy_Restore: absent`. The restore parameters moved to a default `Restore` set, and their argument checks run only for that set, still before the first connection.
- `ReceiptScriptReportsTheRestoreStateWithoutChangingIt` pins the switch, the three fixed texts, no RESTORE, DROP, ALTER, CREATE or DBCC in the Status branch, a single source (`master.sys.databases`), and that the branch sits after the argument checks.

## Real run on CSPS_Legacy_Restore (Task 3)

- `-Status` before: `CSPS_Legacy_Restore: present (read-only: no)`. The restore already existed, so no restore was made, no .bak was read or copied, and the D-19 hash check was not needed.
- `dotnet run --project tools/Csps.LegacyFitCheck -- schema`: exit code 0, console line `Tables: 17`.
- Facts file (counts only, read and checked): `Database: CSPS_Legacy_Restore`, `Tables: 17` (matches RESEARCH A1), `Total rows: 988`, `Write evidence: unchanged`, `Compatibility level: 150`, `Read-only: no`.
- Columns per table (113 in all): AspNetRoleClaims 4, AspNetRoles 4, AspNetUserClaims 4, AspNetUserLogins 4, AspNetUserRoles 2, AspNetUserTokens 4, AspNetUsers 19, Discounts 8, Expenses 9, MoneyTransfers 8, OrderImages 4, OrderItems 10, OrderTypes 2, Orders 15, Payments 11, Statuses 3, __EFMigrationsHistory 2.
- The run happened in this worktree, so the tool wrote the file under this worktree's `_local`. It was copied into the main checkout's `_local/legacy-discovery/` (byte-identical, checked with `cmp`) and the worktree's `_local` folder was removed. No .bak copy was ever in the worktree (`find` for `*.bak` returned 0).
- `-Status` after: `CSPS_Legacy_Restore: present (read-only: no)`. The restore was not marked read-only (waits for D-20, plan 15-04).
- `git status --porcelain -- _local` printed nothing.

## Task Commits

1. **Task 1 RED:** `c2e2558d` test(15-15): add failing tests for column detail and the read-only flag
2. **Task 1 GREEN:** `56370c4f` feat(15-15): schema facts list every column and the read-only flag
3. **Task 2 RED:** `b5f7b450` test(15-15): add failing test for the restore state switch
4. **Task 2 GREEN:** `3c89e54f` feat(15-15): add a Status switch to the restore script
5. **Task 3:** no commit (private output only)

## TDD Gate Compliance

Both TDD tasks followed RED, then GREEN. There was no REFACTOR change.

- **Task 1 RED:** the records `SchemaColumn`, `SchemaTable.Columns`, `SchemaFacts.CompatibilityLevel` and `IsReadOnly` were added as empty placeholders so the tests compile. All 6 `SchemaCatalogTests` then failed on their assertions (for example "Sequence contains no matching element" for the missing `TotalAmount` column, and `lines should contain "Compatibility level: 150"`): `total: 6, failed: 6`. Semantic assessment: each target test ran and failed on the planned assertion, not on a build or fixture fault. The `gsd_run check tdd-red-evidence` classifier was not run, because the xunit v3 Microsoft Testing Platform console output is not one of its supported formats (the plan is `type: execute`, same as plan 15-01).
- **Task 1 GREEN:** `SchemaCatalogTests` and `DiscoveryRunnerTests` passed (`total: 13`, one existing test was adjusted, see Deviations). Full suite: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` gave `Passed! total: 308 failed: 0 succeeded: 307 skipped: 1`.
- **Task 2 RED:** `ReceiptScriptReportsTheRestoreStateWithoutChangingIt` failed on `-Status must be a switch in its own parameter set.` (`total: 12, failed: 1, succeeded: 11`). The other 11 facts passed.
- **Task 2 GREEN:** `CutoverRunbookTests`: `Passed! total: 12 failed: 0 succeeded: 12`.

## Verification Evidence

- `dotnet build Csps.slnx -warnaserror`: `0 Warning(s) 0 Error(s)` (run after each task).
- Acceptance greps: `IS_NULLABLE` in CatalogViews.cs = 2, `is_read_only` = 1, `CSPS_Legacy_Restore: absent` in the script = 2, `ReceiptScriptReportsTheRestoreStateWithoutChangingIt` in CutoverRunbookTests.cs = 1.
- The Task 3 verify command: `-Status | grep -c '^CSPS_Legacy_Restore: present'` printed 1, and `git status --porcelain -- _local` printed nothing.
- Preflight ran before the test runs and before the real run: ports 5180, 5115, 7028 and 5199 free, no dev or test processes.
- The one skipped test is the pre-existing `AFindingsFileThatIsALinkIsRefusedAndItsTargetIsLeftAlone` (this account may not create file symbolic links).
- The write evidence check of the real run said unchanged. Only catalog views and the `INFORMATION_SCHEMA` view were read.

## Deviations from Plan

**1. [Rule 1 - Bug] The table order test read past the row count table**
- **Found during:** Task 1 GREEN
- **Issue:** `DiscoveryRunnerTests.TablesAreListedInOrdinalNameOrder` took every line after `| Table | Rows |`. The new `## Columns` section made it read heading and blank lines and throw `IndexOutOfRange`.
- **Fix:** it now stops at the first line that does not start with `|`.
- **Files modified:** `tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs`
- **Commit:** `56370c4f`

**Total deviations:** 1 auto-fixed (1 test made to follow the new facts layout). **Impact:** none on behavior.

Notes, not deviations:

- The Precision column shows `NUMERIC_PRECISION` and falls back to `DATETIME_PRECISION` for date types (datetime shows 3). The plan fixes the seven-column table and says nothing about where the datetime precision goes, so this is the smallest choice that keeps the value. The owner can change it later.
- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, from the harness attribution rule. The plan text asked for "Claude Opus 5.5". It does not affect the code.
- The RED placeholders (`Array.Empty<SchemaColumn>()`, level 0, read-only false) existed only in the RED commit and are gone in GREEN.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. The Status branch reads one catalog row for a fixed name (T-15-43 mitigated by the pinned test), the facts file holds names, types and counts and passed `PrivacySelfCheck` (T-15-44), and the private file stayed under `_local` (T-15-10).

## Issues Encountered

None.

## Self-Check: PASSED

- Created file exists: `tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs` (found on disk).
- Commits `c2e2558d`, `56370c4f`, `b5f7b450` and `3c89e54f` are ancestors of HEAD.
- The facts file exists in the main checkout's `_local/legacy-discovery/` (1 file), and the worktree has no `_local` folder and no .bak.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them).
