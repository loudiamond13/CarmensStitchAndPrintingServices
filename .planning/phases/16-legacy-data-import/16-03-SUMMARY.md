---
phase: 16-legacy-data-import
plan: 03
subsystem: legacy-tools
tags: [legacy, shared-library, source-guard, read-only-guard, tool-source-rules]
requires: []
provides:
  - tools/Csps.Legacy.Shared (shared legacy library, internal types)
  - LegacySourceGuard.Check (one source check for the restore and the live copy)
affects: [16-04, 16-05, 16-14]
tech-stack:
  added: []
  patterns: [one guard with per-source wording, repo-relative path exemption in the source rules]
key-files:
  created:
    - tools/Csps.Legacy.Shared/Csps.Legacy.Shared.csproj
    - tools/Csps.Legacy.Shared/Guards/LegacySourceGuard.cs
    - tools/Csps.Legacy.Shared/packages.lock.json
  modified:
    - tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs
    - tools/Csps.LegacyFitCheck/Csps.LegacyFitCheck.csproj
    - tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs
    - tests/Csps.ArchitectureTests/SolutionLayoutTests.cs
    - Csps.slnx
  moved:
    - tools/Csps.Legacy.Shared/Source/LegacySource.cs
    - tools/Csps.Legacy.Shared/Source/ReadOnlyCommandGuard.cs
    - tools/Csps.Legacy.Shared/Guards/TrialDatabaseName.cs
key-decisions:
  - "LegacySourceGuard.Check takes a third argument, a SourceWording record, so each source keeps its own refusal and accepted sentences word for word"
requirements-completed: [MIG-04]
duration: 20 min
completed: 2026-12-15
status: complete
commits: 4
plan_head_before: e1e480c4fd00a25fbac8d1ce561d276f977c8a3d
plan_head_after: 8e8a161894f58642f640721152cfaffcb89556f2
actuals:
  tokens: 9000
  tasks: 2
  commits: 4
---

# Phase 16 Plan 03: Shared legacy library, part 1a Summary

*Created: 2026-12-15T18:03:00-06:00 · Updated: 2026-12-15T18:03:00-06:00*

The new `tools/Csps.Legacy.Shared` library now holds the legacy source check and the read-only command guard. Both source checks run through one `LegacySourceGuard`, and the tool source rules scan the shared folder.

## What was built

- **Shared library:** a new class library on the same settings as the fit-check, referencing `src/Csps.Infrastructure`. Its types stay `internal`; `InternalsVisibleTo` lists the fit-check, its tests and the four projects that arrive in later plans.
- **Moved with `git mv`:** `LegacySource.cs` and `ReadOnlyCommandGuard.cs` (to `Source/`), `TrialDatabaseName.cs` (to `Guards/`). Only the namespaces changed, plus `LegacySource.Check` now delegating.
- **One source guard (IN-04, D-35):** `LegacySourceGuard.Check(connectionString, allowedDatabaseName, wording)` holds the builder checks, the LocalDB-or-container check and the disposable test database allowance. `LegacySource.Check` and `LiveCopySource.Check` both call it.
- **Source rules (T-16-08):** `ToolSourceRulesTests` scans `tools/Csps.LegacyFitCheck` and `tools/Csps.Legacy.Shared` by repo-relative path. Only `tools/Csps.Legacy.Shared/Source/ReadOnlyCommandGuard.cs` may name `DbCommand`. The redundant `TheRunnerNeverCommitsTheReadTransaction` fact is gone; `EveryRunnerHoldsAReadTransactionItNeverCommits` still passes.
- **Layout:** `Csps.slnx` and `SolutionLayoutTests.ExpectedProjects` list the new project.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 RED | 037cfd03 | layout test expects the shared project (failed: missing from slnx) |
| 1 GREEN | c0e274bc | shared library, `LegacySourceGuard`, moved files, usings, slnx |
| 2 RED | 3d88c1a3 | guard exemption by repo-relative path (failed on the shared guard line) |
| 2 GREEN | 8e8a1618 | scanner over both folders, redundant runner fact removed |

## Verification (quoted from the runs)

- `dotnet build Csps.slnx -warnaserror`: 0 Warning(s), 0 Error(s) (run twice, after each task).
- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*SolutionLayoutTests"`: total 6, succeeded 6.
- `LegacySourceTests` + `LiveCopySourceTests`: total 51, failed 0 (every refusal message unchanged).
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests`: total 612, succeeded 610, skipped 2, failed 0. The two skips come from attributes this plan did not touch.
- Mutation check: a scratch file with `b.LogTo(Console.WriteLine)` under `tools/Csps.Legacy.Shared/` made `NoToolFileHoldsHandWrittenSqlOrLogging` fail with `tools/Csps.Legacy.Shared/Scratch.cs: LogTo(`; the file was deleted.
- Acceptance greps: `TheRunnerNeverCommitsTheReadTransaction` count 0, `tools/Csps.Legacy.Shared` count 5 in the rules test, old `LegacySource.cs` absent, `LegacySourceGuard.Check(` present in `LiveCopySource.cs`.
- Preflight ran first: ports 5180, 5115, 7028 and 5199 were free; the only dotnet processes were sibling agents of this project.

## Deviations from Plan

### Design choice inside the plan

**1. [Interface detail] `LegacySourceGuard.Check` has a third parameter**
- **Why:** the plan names `Check(string? connectionString, string allowedDatabaseName)`, but the two sources use three different sentences (server refusal, accepted reason, database refusal). Folding them into two parameters would change a message, which the plan forbids.
- **What was done:** a small `SourceWording` record carries the three sentences. Each source passes its own, copied word for word. No refusal or accepted text changed, and no test expectation changed.
- **Files:** `tools/Csps.Legacy.Shared/Guards/LegacySourceGuard.cs`, `LegacySource.cs`, `LiveCopySource.cs`.

No bugs, blockers or architectural changes. No package was added or bumped. The new project's `packages.lock.json` and the two lock files that gained the project reference were generated by restore.

## Known Stubs

None.

## Threat Flags

None. The new project reads no new network or file surface.

## Self-Check: PASSED

- Files found: shared csproj, `LegacySourceGuard.cs`, `LegacySource.cs`, `ReadOnlyCommandGuard.cs`, `TrialDatabaseName.cs`, `LiveCopySource.cs`.
- Commits found in history: 037cfd03, c0e274bc, 3d88c1a3, 8e8a1618.
