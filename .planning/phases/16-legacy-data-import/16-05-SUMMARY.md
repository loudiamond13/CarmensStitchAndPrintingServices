---
phase: 16-legacy-data-import
plan: 05
subsystem: legacy-tools
tags: [legacy, test-kit, shared-tests, raw-sql-guard]
requires: ["16-04"]
provides:
  - tests/Csps.Legacy.Testing (FakeLegacyRestore, FakeLegacyDatabase, FakeLegacyWriteContext)
  - tests/Csps.Legacy.Shared.Tests (ReadOnlyGuardTests, LegacySourceTests, DiscoveryModelTests)
  - one raw SQL refusal Theory over both contexts (IN-04)
affects: [16-09, 16-11, 16-13]
tech-stack:
  added: []
  patterns: [one shared test kit for the legacy fakes, one test project per shared library]
key-files:
  created:
    - tests/Csps.Legacy.Testing/Csps.Legacy.Testing.csproj
    - tests/Csps.Legacy.Shared.Tests/Csps.Legacy.Shared.Tests.csproj
  moved:
    - tests/Csps.Legacy.Testing/FakeLegacyDatabase.cs
    - tests/Csps.Legacy.Testing/FakeLegacyWriteContext.cs
    - tests/Csps.Legacy.Testing/FakeLegacyRestore.cs
    - tests/Csps.Legacy.Shared.Tests/ReadOnlyGuardTests.cs
    - tests/Csps.Legacy.Shared.Tests/LegacySourceTests.cs
    - tests/Csps.Legacy.Shared.Tests/DiscoveryModelTests.cs
  modified:
    - tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs
    - tests/Csps.ArchitectureTests/SolutionLayoutTests.cs
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
    - .github/workflows/ci.yml
    - docs/operations/ci.md
    - Csps.slnx
key-decisions:
  - "Namespace of the shared tests is Csps.Legacy.SharedTests, because analyzer CA1716 refuses a namespace part named Shared"
  - "CI runs the shared tests in the same step as the fit-check tests, so the moved tests keep running in the gate"
requirements-completed: [MIG-04]
duration: 2 h (includes an API rate limit pause)
completed: 2026-12-15
status: complete
commits: 2
plan_head_before: 90bdb149c65929669a5cb4dbb1674ff8d3379cdd
plan_head_after: 81af9d9a4ac7b796e914a609fa0bcb7d02627357
actuals:
  tokens: 9000
  tasks: 2
  commits: 2
---

# Phase 16 Plan 05: Shared legacy library, part 1c Summary

*Created: 2026-12-15T22:35:00-06:00 · Updated: 2026-12-15T22:35:00-06:00*

The legacy fakes now live in one test kit (`tests/Csps.Legacy.Testing`), the guard, source and discovery-model tests have their own project (`tests/Csps.Legacy.Shared.Tests`), and the raw SQL refusal proof exists once as a Theory with a row per context. The list of test files allowed to hold raw SQL went from 4 to 3.

`commits` counts the two task commits; the SUMMARY commit that follows is not included.

## What was built

- **Test kit:** `FakeLegacyRestore`, `FakeLegacyDatabase` and `FakeLegacyWriteContext` moved with `git mv` into `tests/Csps.Legacy.Testing`, namespace `Csps.Legacy.Testing`. The kit is a non-packable library over `Csps.Legacy.Shared` and `Csps.Testing`, and grants InternalsVisibleTo to the fit-check tests, the shared tests and the coming `Csps.LegacyMigration.Tests`. `FakeLiveCopy` stays in the fit-check tests.
- **Shared tests:** `ReadOnlyGuardTests`, `LegacySourceTests` and `DiscoveryModelTests` moved with `git mv`. `LegacyModelTests` stays in the fit-check tests. The project references the shared library, the kit and `Csps.Testing`, not the fit-check tool. The widened credential-column scan from 16-04 (both tool folders, model file exempt by repo-relative path) moved unchanged.
- **Fit-check tests:** reference the kit; 13 files got `using Csps.Legacy.Testing;` and lost the now-unused fakes using. No expectation changed.
- **IN-04:** `RawSqlCommandsAreRefusedAndChangeNothing` is one Theory (`LegacyDbContext`, `DiscoveryDbContext`) in `ReadOnlyGuardTests`, with the same three refusals and the same unchanged-row-count checks as the two old facts, through one private helper. The copy in `DiscoveryModelTests` is deleted. `AllowedRawSqlTestFiles` now names `Csps.Legacy.Testing/FakeLegacyRestore.cs`, `Csps.Legacy.Shared.Tests/ReadOnlyGuardTests.cs` and `CreateUserDeadlockTests.cs`, each with its ruling comment.
- **Solution:** both projects are in `Csps.slnx` and `SolutionLayoutTests.ExpectedProjects`. Two new `packages.lock.json` files were generated (no package added or bumped).

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 (tracer) | d927805f | kit, shared test project, moves, solution and CI wiring |
| 2 | 81af9d9a | one raw SQL Theory, allowed list 4 to 3 |

RED evidence: Task 1, `SlnxListsExactlyTheExpectedProjects` failed with the two new projects missing. Task 2, `NoTestFileHoldsRawSqlOutsideTheNamedExceptions` failed with offender `Csps.Legacy.Shared.Tests/DiscoveryModelTests.cs` after its entry was removed. The extra CI fact `IntegrationTestsRunTheSharedLegacyTests` failed before `ci.yml` was edited.

## Test counts (no test lost)

| Project | Before | After |
| ------- | ------ | ----- |
| Csps.LegacyFitCheck.Tests | 614 total (612 passed, 2 skipped) | 549 total (547 passed, 2 skipped) |
| Csps.Legacy.Shared.Tests | not present | 65 total, 65 passed |
| Combined | 614 | 614 |

The 2 skips are the existing file-link tests (this account cannot create symbolic links).

## Verification

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes --no-restore`: clean.
- `Csps.ArchitectureTests` (whole project): 638 total, 638 passed (includes `SolutionLayoutTests` 6/6 and `CiWorkflowTests` 40/40).
- `ToolSourceRulesTests`: 58/58 passed.
- Raw SQL Theory alone: 2/2 passed.
- gitleaks on both commits: no leaks.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Namespace of the shared tests**
- **Found during:** Task 1 build
- **Issue:** `namespace Csps.Legacy.Shared.Tests` failed CA1716 (reserved word `Shared`) under warnings-as-errors.
- **Fix:** namespace is `Csps.Legacy.SharedTests`. The assembly and project names stay `Csps.Legacy.Shared.Tests`, so the InternalsVisibleTo grants from 16-03 still match.
- **Commit:** d927805f

**2. [Rule 2 - Missing critical] CI would have stopped running the moved tests**
- **Found during:** Task 1, searching for lists that name the fit-check test project
- **Issue:** the CI integration step runs only `tests/Csps.LegacyFitCheck.Tests`, so the guard, source and discovery-model tests would have left the gate.
- **Fix:** added `dotnet test --project tests/Csps.Legacy.Shared.Tests --no-build` to the `3 integration tests` step, a new `CiWorkflowTests` fact written first (RED then GREEN), and a line in `docs/operations/ci.md` (updated timestamp changed). Files outside the plan's list: `.github/workflows/ci.yml`, `CiWorkflowTests.cs`, `docs/operations/ci.md`. No cost or behavior change beyond keeping existing coverage.
- **Commit:** d927805f

**3. [Rule 3 - Blocking] Import order**
- **Found during:** Task 1, format check
- **Issue:** the new `using Csps.Legacy.Testing;` lines in 13 fit-check test files were out of order and `dotnet format --verify-no-changes` (a CI gate) failed.
- **Fix:** ran `dotnet format` once; only using order changed.
- **Commit:** d927805f

## Known Stubs

None.

## Threat Flags

None. The kit only creates and drops `CSPS_Test_<guid>` databases through `Csps.Testing`, as before (T-16-61). The allowed raw SQL list only shrank (T-16-60).

## Issues Encountered

An API rate limit stopped the run once, before the first RED run; the worktree was clean apart from the RED edit and work resumed from there.

## Self-Check: PASSED

- Kit and shared test files exist at the new paths; `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyRestore.cs` is gone.
- Commits d927805f and 81af9d9a are in the branch history.
- `grep -c RawSqlCommandsAreRefusedAndChangeNothing tests/Csps.Legacy.Shared.Tests/DiscoveryModelTests.cs` is 0; `grep -c DiscoveryModelTests.cs tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs` is 0.
