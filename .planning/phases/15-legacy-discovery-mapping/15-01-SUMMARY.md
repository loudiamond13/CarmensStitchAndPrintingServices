---
phase: 15-legacy-discovery-mapping
plan: 01
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, tdd, read-only]
created: "2026-12-11T06:23:00-06:00"
updated: "2026-12-11T06:23:00-06:00"

requires:
  - phase: 07.1-legacy-fit-check-read-only
    provides: the LegacyFitCheck tool, LegacySource guard, LegacyDbContext read layers, WriteEvidence, PrivacySelfCheck, FindingsWriter
provides:
  - "`dotnet run --project tools/Csps.LegacyFitCheck -- schema` writes a counts-only schema facts file under _local/legacy-discovery"
  - "DiscoveryRunner.SchemaAsync, SchemaCatalog.ReadAsync, SchemaFactsRenderer.Render, DiscoveryTargets.Real"
  - "FindingsWriter.WriteDiscoveryFileAsync and DiscoverySubFolder"
  - "A source scan that every *Runner.cs holds a read transaction it never commits"
affects: [15-04, 15-07, 15-12, 15-15, 15-16]

plan_head_before: 27be3f5fcc2651c8ab5dd1347eb71d9f255432c8
plan_head_after: f12e2ead6a682b8f5993e05fffa48a59152861da
actuals:
  tokens: 8500
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Fixed verbs on the tool: list-pattern switch in Program, constant targets, usage error before any connection"
    - "Discovery runner shape: LegacySource.Check, one never-committed read transaction, write evidence before and after, privacy check, then write"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/DiscoveryTargets.cs
    - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Program.cs
    - tools/Csps.LegacyFitCheck/Findings/FindingsWriter.cs
    - tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs
    - tests/Csps.LegacyFitCheck.Tests/FindingsTests.cs
    - tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs

key-decisions:
  - "Facts lines are plain lines (Tables: n, Total rows: n, Write evidence: unchanged), not bullets, so later plans can grep them anchored or not"
  - "The facts file also names the database under ## Database (Database: ...); it is a catalog name, never a value read from a table"
  - "No new package, no raw SQL, nothing under src/ and no migration"

patterns-established:
  - "Every runner file is covered by one source scan, so later runners need no edit to the scan"

requirements-completed: [MIG-01]

coverage:
  - id: D1
    description: "schema verb reads the catalog of the restore only and writes one counts-only facts file under _local/legacy-discovery"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#TheFakeRestoreGivesOneCountsOnlyFactsFileWithEveryTableAndItsRows"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#ADatabaseThatIsNotTheRestoreIsRefusedAndNothingIsWritten"
        status: pass
    human_judgment: false
  - id: D2
    description: "Ordering, empty tables, changed-restore failure and no read values in the facts file"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs (TablesAreListedInOrdinalNameOrder, TwoRunsOnTheSameRestoreDifferOnlyInTheTimestampLine, AnEmptyTableIsListedWithZeroRowsAndNeverSkipped, ARestoreThatChangedDuringTheRunFailsAndWritesNoFile, TheFactsFileNeverHoldsAValueTheRestoreHolds)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Only no arguments or exactly schema is accepted; every other list exits 64 before any connection"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs#AnyArgumentListOtherThanNoneOrSchemaIsAUsageErrorBeforeAnythingConnects"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every runner holds a read transaction and never commits it, covering later runners without edits"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs#EveryRunnerHoldsAReadTransactionItNeverCommits"
        status: pass
    human_judgment: false

duration: 11min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 01: The schema verb reads the restore's catalog and writes a counts-only facts file Summary

**A fixed `schema` verb on the legacy tool lists every user table with its row count into a privacy-checked, counts-only file under `_local/legacy-discovery/`, and one source scan now proves every runner reads inside a transaction it never commits.**

*Created: 2026-12-11T06:23:00-06:00 · Updated: 2026-12-11T06:23:00-06:00*

## Performance

- **Duration:** about 11 min
- **Tasks:** 2 of 2
- **Files:** 5 created, 5 modified
- **Commits:** 4 task commits (RED and GREEN for each task)

## Accomplishments

- `schema` is the only new verb. Program uses a list pattern: no arguments runs the fit check exactly as before, `["schema"]` runs the new runner, anything else prints a usage line and exits 64 before the repository folder is looked up and before any connection.
- `DiscoveryRunner.SchemaAsync` checks the target with `LegacySource.Check` first (exit 2 with the fixed sentence), holds one read transaction that is disposed and never committed, takes write evidence before and after, and fails with exit 1 and no file when they differ.
- `SchemaCatalog.ReadAsync` reads `sys.tables` and `sys.partitions` through the existing keyless views with LINQ. Row counts sum partitions with index 0 or 1. Tables are sorted with `StringComparer.Ordinal`, and an empty table is listed with 0.
- `SchemaFactsRenderer` writes the agreed contract: title, timestamp line, `## Database` (`Database:`, `Tables:`, `Total rows:`, `Write evidence: unchanged`) and `## Tables and row counts` (`| Table | Rows |`).
- The facts pass `PrivacySelfCheck` before `FindingsWriter.WriteDiscoveryFileAsync` writes them into the new `legacy-discovery` folder. The writer reuses the link refusal, `FileMode.CreateNew` and the `_local` path guard.
- `EveryRunnerHoldsAReadTransactionItNeverCommits` scans every `*Runner.cs` (skipping bin and obj). It needs at least `FitCheckRunner.cs` and `Discovery/DiscoveryRunner.cs`, and it covers later runners such as `Discovery/ReviewRunner.cs` without edits.

## Task Commits

1. **Task 1 RED:** `56c1ebff` test(15-01): failing tests for the schema verb and the discovery writer
2. **Task 1 GREEN:** `6bad640e` feat(15-01): the schema verb with a counts-only tables and row counts file
3. **Task 2 RED:** `5ca94abb` test(15-01): failing tests for the every-runner read transaction scan
4. **Task 2 GREEN:** `f12e2ead` feat(15-01): scan every runner for a read transaction that is never committed

## TDD Gate Compliance

Both tasks followed RED, then GREEN. There was no REFACTOR change.

- **Task 1 RED:** the tests compiled against skeleton types (`SchemaAsync` returned exit 1, `WriteDiscoveryFileAsync` returned an empty string) and failed on their assertions: 17 failures in `ProgramTests` (usage text lacks "schema", 6 cases), `DiscoveryRunnerTests` (7 cases, for example exit 2 expected but was 1, exit 0 expected but was 1) and `FindingsTests` (4 cases). Semantic assessment: each target test ran and failed on the planned assertion, not on a build, load or fixture fault. The `gsd_run check tdd-red-evidence` classifier was not run because the xunit v3 Microsoft Testing Platform console output is not one of its supported report formats. The plan is `type: execute`, not `type: tdd`.
- **Task 1 GREEN:** `ProgramTests`, `DiscoveryRunnerTests` and `FindingsTests` all pass: `total: 56, failed: 0, succeeded: 55, skipped: 1`.
- **Task 2 RED:** the scanner helper was a skeleton returning no offences. The three offence cases of `TheRunnerScannerFlagsAMissingTransactionOrACommit` failed on `ShouldContain`: `total: 39, failed: 3`.
- **Task 2 GREEN:** `ToolSourceRulesTests`: `total: 39, failed: 0, succeeded: 39`.

The tracer gate for Task 1 was met by re-running its `<verify>` command (passing) before the expansion task started.

## Verification Evidence

- Task 1 verify: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*ProgramTests" --filter-class "*DiscoveryRunnerTests" --filter-class "*FindingsTests"` gave `Passed! total: 56 failed: 0 succeeded: 55 skipped: 1`.
- Fit check unchanged: `--filter-class "*FitCheckRunnerTests"` gave `total: 16 failed: 0 succeeded: 16`.
- Task 2 verify: `--filter-class "*ToolSourceRulesTests"` gave `total: 39 failed: 0`. `dotnet build Csps.slnx -warnaserror` gave `0 Warning(s) 0 Error(s)`.
- Full suite after preflight: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` gave `Passed! total: 297 failed: 0 succeeded: 296 skipped: 1`.
- Acceptance greps: `["schema"]` in Program.cs = 2, `SchemaAsync` in DiscoveryRunner.cs = 1, `legacy-discovery` in FindingsWriter.cs = 2, `EveryRunnerHoldsAReadTransactionItNeverCommits` = 1, `RunnerOffences` = 4 in ToolSourceRulesTests.cs.
- `git status --porcelain -- _local` printed nothing.
- The one skipped test is the pre-existing `AFindingsFileThatIsALinkIsRefusedAndItsTargetIsLeftAlone` (this account may not create file symbolic links). It is not related to this plan.
- The real restore was not read in this plan. Every test ran on a throwaway `CSPS_Test_<guid>` fake with made-up rows.

## Deviations from Plan

None - plan executed exactly as written.

Notes, not deviations:

- The plan lists `FindingsTests` cases "copy the existing fit-check cases": the new cases cover the written folder, a root not named `_local`, a folder link and no overwrite. The existing path-traversal cases already go through `ResolveTarget`, which the new method reuses, so they were not copied a second time.
- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, from the harness attribution rule. The plan and the executor rules asked for the text "Claude Opus 5.5". The owner may want the trailer changed. It does not affect the code.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. The one new output is a counts-only file in the git-ignored `_local` folder, which the threat model already covers (T-15-03).

## Issues Encountered

None.

## Self-Check: PASSED

- Created files exist: DiscoveryTargets.cs, Discovery/DiscoveryRunner.cs, Discovery/SchemaCatalog.cs, Discovery/SchemaFactsRenderer.cs, DiscoveryRunnerTests.cs (all found on disk).
- Commits `56c1ebff`, `6bad640e`, `5ca94abb` and `f12e2ead` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them).
