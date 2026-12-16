---
phase: 16-legacy-data-import
plan: 13
subsystem: legacy-tools
tags: [legacy, import-tool, architecture-tests, d-45, wr4-01]
requires: ["16-05", "16-12"]
provides:
  - tools/Csps.LegacyMigration (Program, MigrationSeams)
  - tests/Csps.LegacyMigration.Tests (ToolHarness, ProgramTests, MigrationToolSourceRulesTests)
  - ArchUnit rules for the import stamp seam and the Server import types
  - InfrastructureInternalsTests (the pinned InternalsVisibleTo list)
affects: [16-14, 16-17, 16-19]
tech-stack:
  added: []
  patterns: [testable RunAsync seam with a verb table, seams record for connection strings, one harness every tool test drives through]
key-files:
  created:
    - tools/Csps.LegacyMigration/Csps.LegacyMigration.csproj
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tests/Csps.LegacyMigration.Tests/Csps.LegacyMigration.Tests.csproj
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
    - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
    - tests/Csps.LegacyMigration.Tests/MigrationToolSourceRulesTests.cs
    - tests/Csps.ArchitectureTests/InfrastructureInternalsTests.cs
  modified:
    - Csps.slnx
    - src/Csps.Infrastructure/Csps.Infrastructure.csproj
    - src/Csps.Server/Testing/TestingHostRegistration.cs
    - src/Csps.Server/Composition/OrdersApplicationRegistration.cs
    - tools/Csps.Legacy.Shared/Csps.Legacy.Shared.csproj
    - tools/Csps.Legacy.Shared/People/StaffReader.cs
    - tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs
    - tests/Csps.ArchitectureTests/SolutionLayoutTests.cs
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
    - tests/Csps.ArchitectureTests/ImportStampSeamTests.cs
    - tests/Csps.ArchitectureTests/LayerTests.cs
    - .github/workflows/ci.yml
    - docs/operations/ci.md
    - docs/api/orders.md
key-decisions:
  - "ImportOrderHandler is registered by the Debug-only TestingHostRegistration, not inside OrdersApplicationRegistration under #if, so the only named Debug exceptions to the Server rule are two Testing types"
  - "Infrastructure InternalsVisibleTo ends as exactly: Infrastructure.IntegrationTests, EmailPreview, LegacyFitCheck, LegacyMigration"
requirements-completed: [MIG-04]
duration: 1 h 30 min
completed: 2026-12-16
status: complete
commits: 4
plan_head_before: 40a428a54ee5ffba131a7ccc15c6be7f18fde436
plan_head_after: 9b3646c12be80824a01371ca32531d987a70c552
actuals:
  tokens: 9600
  tasks: 2
  commits: 4
---

# Phase 16 Plan 13: Import tool skeleton, plus the D-45 seam fixes Summary

*Created: 2026-12-16T00:30:00-06:00 · Updated: 2026-12-16T00:30:00-06:00*

The legacy import tool now exists as a tested walking skeleton. It runs through a `RunAsync` seam, answers bad usage with exit 64, takes no connection string on the command line, and is driven by a harness over a fake restore and a migrated test target. Its source rules are in force before any import code exists. The plan's D-45 items from the P2 security review and the wave 4 code review are done as well.

`actuals.tokens` is chars/4 over the changed lines of the four commits (lock files left out).

`commits` counts the four commits made by this plan; the SUMMARY commit that follows is not included. The gate held: `16-CONTEXT.md` records the owner's pass of the P2 review (D-45, 2026-12-15) before any tool code was written. No import, mapping or stamp code was added (D-31).

## What was built

- **Tool skeleton (Task 1, tracer):** `Program` with `Main`, `RunAsync`, exit codes 0, 1, 2, 64 and an empty verb table. The usage line is built from the table. `MigrationSeams(SourceConnection, LocalTargetConnection, Time)` with `ForOwnerPc()` (the restore and `CSPS_Rehearsal` on the default LocalDB instance; never run in this plan). `ToolHarness` builds a fake restore and a migrated `CSPS_Test_<guid>` target, runs the tool, and drops both. `DryRunAsync` and `ImportAsync` are thin wrappers for plan 16-14.
- **Listing:** both projects are in `Csps.slnx` and `SolutionLayoutTests`. CI now runs the new test project in the "3 integration tests" step, pinned by a new `CiWorkflowTests` fact; `docs/operations/ci.md` names it.
- **Source rules (Task 2):** banned SQL and logging tokens, no `*Runner.cs`, and `ActiveImportStampScope` declared only under `tools/Csps.LegacyMigration` and named nowhere in `src/`. Scanner facts cover offending and allowed lines. The three rules were mutation-checked (below).

## Extra items (owner ruling D-45 and the wave 4 review)

| Item | Outcome |
| ---- | ------- |
| P2-03 | Done. The regex scan in `ImportStampSeamTests` is gone. Two ArchUnit rules over the built types of all four layers: only `NoImportStampScope` implements `IImportStampScope`, and exactly one type does. `LayerTests` gains `ServerNeverNamesTheImportSnapshotOrTheImportHandlers` (Server never depends on `OrderImportSnapshot`, `ImportOrderHandler` or `ImportCompanyExpensesHandler`). The named Debug-only exceptions are `TestingOrdersController` (and its nested types) and `TestingHostRegistration`. A Debug-only fact proves the exceptions really name the types, so the rule can see constructor injection and a generic registration. The tool's own scope rule is kept (Task 2). |
| P2-04 | Done. `ImportOrderHandler` is no longer in `OrdersApplicationRegistration`. `TestingHostRegistration.AddTestingFeatures` (Debug only) registers it. A fact pins that `AddCspsApplication()` holds neither import handler. `ImportOrderEndToEndTests` still resolves it from the Server host in Debug and passes. Deviation from the note: it is not "in `OrdersApplicationRegistration` under `#if`"; see Deviations. |
| P2-07 | Kept. The tool lives under `tools/`; the rule needed no change. |
| WR4-01 | Done. `InternalsVisibleTo Csps.Legacy.Shared` is removed from Infrastructure. `StaffReader.ReadStaffAsync` takes the public `IStaffMoneyReader`. `LiveCopyReader` (the fit check keeps its own grant) builds `StaffMoneyReader`. New `InfrastructureInternalsTests` pins the exact grant list in the project file and in the built assembly. |
| IN4-04 | Done. The `LiveCopyReader.ReadStaffAsync` wrapper stays, because after WR4-01 it has a job (it builds the reader and the tests call it). The shared library's csproj header now lists what it holds. |

## The one grant this plan adds

`Csps.Infrastructure` now grants `InternalsVisibleTo` to `Csps.LegacyMigration` only (not to its test project, not to the shared library). The plan asks for it because plan 16-14's host needs the internal `AuditTrail`. Nothing in this plan uses it yet. It is the minimum: one assembly, a local console app that the server never references, and the pinned list test makes any later change a visible edit. If the owner prefers, the grant can move to 16-14, where it is first used; that is a one-line change plus the expected list in `InfrastructureInternalsTests`.

## Verification (real results)

- RED: `SolutionLayoutTests` failed with both new project paths missing; `CiWorkflowTests.IntegrationTestsRunTheLegacyMigrationTests` failed before `ci.yml` changed; `InfrastructureInternalsTests` failed twice (the old `Csps.Legacy.Shared` grant) before WR4-01; `ServerNeverNamesTheImportSnapshotOrTheImportHandlers` and the Debug positive control failed while `OrdersApplicationRegistration` still held the handler.
- `dotnet build Csps.slnx -tl:off -warnaserror` (Debug): 0 Warning(s), 0 Error(s). Same command with `-c Release`: 0 Warning(s), 0 Error(s).
- `tests/Csps.LegacyMigration.Tests`: 51 passed, 0 failed (8 `ProgramTests`, 43 source-rule facts).
- `tests/Csps.ArchitectureTests` (Debug, full): 637 passed, 0 failed. In Release (`ImportStampSeamTests`, `LayerTests`, `InfrastructureInternalsTests`, `ReleaseBuildTests`): 41 passed, 0 failed.
- `tests/Csps.Server.IntegrationTests` filtered to `ImportOrderEndToEndTests`, `TestingOrdersTests`, `AuthorizationMatrixTests`: 622 passed, 0 failed.
- `tests/Csps.Legacy.Shared.Tests`: 131 passed. `tests/Csps.LegacyFitCheck.Tests`: 506 total, 504 succeeded, 0 failed (the 2 others were not counted as run; this plan did not change that project).
- `dotnet format --verify-no-changes` over every file this plan touched: clean. `gitleaks` ran on each commit: no leaks.
- Mutation checks (each made the matching test fail, then the scratch file was deleted): a `ScratchBanned.cs` calling `ExecuteScalar` in the tool, a `ScratchRunner.cs` in the tool, a class named `ActiveImportStampScope` in `src/` and in `tools/Csps.Legacy.Shared`; a Server class `AlwaysOn(bool unused = false) : IImportStampScope` (the exact bypass the old regex missed) and an Infrastructure record with a defaulted parameter; a Server type registering `ImportCompanyExpensesHandler`; and `ImportOrderHandler` put back in `OrdersApplicationRegistration`. No flake seen; no failing test needed a re-run.
- Note: `dotnet test ... -tl:off` makes the test host report zero tests, so `-tl:off` is used on `build` only.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 (tracer) | dca94c16 | the tool skeleton, harness, solution, layout and CI entries, the one Infrastructure grant |
| 2 | 84b0d671 | the tool's source rules |
| WR4-01, IN4-04 | 913628f8 | drop the shared-library grant, `StaffReader` takes the public reader, pin the grant list |
| P2-03, P2-04 | 9b3646c1 | ArchUnit rules, Testing-only registration, orders API note |

The Task 1 tracer gate was met by re-running its verify end to end (usage 64, harness drives both databases and drops them) before Task 2.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] CI and CI docs had to list the new test project**
- **Found during:** Task 1 (the orchestrator note said CI must run it)
- **Fix:** one line in the "3 integration tests" step of `.github/workflows/ci.yml`, a pinned `CiWorkflowTests` fact, and the sentence in `docs/operations/ci.md` (updated stamp bumped).
- **Commit:** dca94c16

**2. [Rule 2 - Missing critical functionality] The P2-04 registration lives in `TestingHostRegistration`, not `OrdersApplicationRegistration`**
- **Found during:** P2-03/P2-04. Under `#if CSPS_TESTING` inside `OrdersApplicationRegistration`, that production class would still name the handler in a Debug build, so the rule would need it as a third named exception, and a production class in the exception list could hide a later production registration.
- **Fix:** register it in the Debug-only `TestingHostRegistration`, so both exceptions are Testing-only types. Behavior is the same as the note: Debug registers it, Release does not.
- **Commit:** 9b3646c1

**3. [Rule 3 - Blocking] `LayerTests.Architecture` is now `internal static`**
- The seam test reuses the one loaded architecture instead of loading the four assemblies a second time.

## Auth gates

None.

## Known Stubs

None. The verb table is empty by design (plan 16-14 adds `dry-run` and `import`); every verb is unknown here and exits 64.

## Not done here (other plans)

- WR2-03, WR3-03, IN2-05, IN3-04, IN3-05 and the other "16-13/16-14" review deferrals that are not in the orchestrator's list were left for 16-14.
- P2-01, P2-02, P2-05, P2-09 and the D-46 refusal belong to other plans.

## Threat Flags

None. The only new surface is a local console project and one Infrastructure internals grant to it (T-16-62, pinned by `InfrastructureInternalsTests`).

## Self-Check: PASSED

All created files exist; commits dca94c16, 84b0d671, 913628f8 and 9b3646c1 are in the branch history.
