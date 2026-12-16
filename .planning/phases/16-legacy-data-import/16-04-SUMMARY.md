---
phase: 16-legacy-data-import
plan: 04
subsystem: legacy-tools
tags: [legacy, shared-library, read-only-context, ef-core]
requires: ["16-03"]
provides:
  - ReadOnlyLegacyContext (one base that refuses all four save paths)
  - LegacyDbContext, LegacyModel, CatalogViews in tools/Csps.Legacy.Shared
  - DiscoveryDbContext, LegacyFullModel in tools/Csps.Legacy.Shared
affects: [16-05, 16-09, 16-14]
tech-stack:
  added: []
  patterns: [one abstract read-only base context for both legacy contexts]
key-files:
  created:
    - tools/Csps.Legacy.Shared/Source/ReadOnlyLegacyContext.cs
  moved:
    - tools/Csps.Legacy.Shared/Source/LegacyDbContext.cs
    - tools/Csps.Legacy.Shared/Source/LegacyModel.cs
    - tools/Csps.Legacy.Shared/Source/CatalogViews.cs
    - tools/Csps.Legacy.Shared/Source/DiscoveryDbContext.cs
    - tools/Csps.Legacy.Shared/Source/LegacyFullModel.cs
  modified:
    - tests/Csps.LegacyFitCheck.Tests/ReadOnlyGuardTests.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs
key-decisions:
  - "The credential-column scan in DiscoveryModelTests now covers both tool folders and exempts the model by repo-relative path"
requirements-completed: [MIG-04]
duration: 30 min
completed: 2026-12-15
status: complete
commits: 4
plan_head_before: 6e809ab3b67aae8272e302d22c351abd84fd1fb3
plan_head_after: b791adf97091e21c5f1b5713f0545f9ae2185b25
actuals:
  tokens: 6000
  tasks: 2
  commits: 4
---

# Phase 16 Plan 04: Shared legacy library, part 1b Summary

*Created: 2026-12-15T19:35:00-06:00 · Updated: 2026-12-15T19:35:00-06:00*

Both legacy read contexts, their two models and the catalog views now live in `tools/Csps.Legacy.Shared`, and both derive from one `ReadOnlyLegacyContext` that holds the four save refusals once (IN-04, D-35).

## What was built

- **One read-only base:** `internal abstract class ReadOnlyLegacyContext` holds `SaveChanges` and `SaveChangesAsync` (both overloads each), all throwing "The legacy restore is read-only."
- **Moved with `git mv`:** `LegacyDbContext`, `LegacyModel`, `CatalogViews`, `DiscoveryDbContext`, `LegacyFullModel`. Only the namespace line changed, plus both contexts now derive from the base and no longer carry their own overrides. NoTracking, the `ReadOnlyCommandGuard` interceptor and both models are untouched.
- **Usings:** a small one-off script added `using Csps.Legacy.Shared.Source;` to the fit-check and test files that name a moved type, and removed `using Csps.LegacyFitCheck.Source;` where nothing from that namespace was left. No other edits in those files.
- **Proof of the shared base:** `ReadOnlyGuardTests.TheContextsShareTheReadOnlyBase` is a Theory with one row per context.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 RED | cc9f50c3 | base-type fact for `LegacyDbContext` (failed: `ReadOnlyLegacyContext` missing, no compile) |
| 1 GREEN | b84c66a0 | base class, narrow context, model and catalog views moved |
| 2 RED | 63ff8461 | base-type row for `DiscoveryDbContext` (failed on the assertion: base was `DbContext`) |
| 2 GREEN | b791adf9 | discovery context and full model moved, credential scan widened |

## Verification (quoted from the runs)

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 Warning(s), 0 Error(s) after each task.
- Task 1: `ReadOnlyGuardTests` + `LegacyModelTests`: total 28, failed 0, succeeded 28.
- Task 2 RED: `TheContextsShareTheReadOnlyBase`: total 2, failed 1 (the `DiscoveryDbContext` row), succeeded 1.
- Task 2 GREEN: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests`: total 614, succeeded 612, skipped 2, failed 0. That is the 612 from plan 16-03 plus the two new Theory rows. The two skips are the same link-refusal facts as before.
- Acceptance: `override.*SaveChanges` count 0 in both moved contexts; "The legacy restore is read-only." count 1 in `ReadOnlyLegacyContext.cs`; `tools/Csps.LegacyFitCheck/Source/DiscoveryDbContext.cs` is absent.
- Mutation check: a scratch `tools/Csps.Legacy.Shared/Source/Scratch.cs` containing the word `PasswordHash` made `CredentialColumnsAreMarkedAndNamedNowhereElse` fail (total 1, failed 1); the file was deleted.
- Preflight ran first; the only dotnet process was a sibling agent of this project. No other project's database, port or process was touched. No background shell is left running.
- The full solution test suite was not run (the orchestrator does that after merge). Only the fit-check test project was run.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The credential-column scan lost its coverage when the model moved**
- **Found during:** Task 2.
- **Issue:** `DiscoveryModelTests.CredentialColumnsAreMarkedAndNamedNowhereElse` scanned only `tools/Csps.LegacyFitCheck` and exempted `Source/LegacyFullModel.cs`. After the move it would still pass, but it would no longer scan the shared folder, so a credential column named in a new shared file would go unseen.
- **Fix:** the scan now walks `tools/Csps.LegacyFitCheck` and `tools/Csps.Legacy.Shared` by repo-relative path and exempts only `tools/Csps.Legacy.Shared/Source/LegacyFullModel.cs`. The expectation (only the model names a credential column) is unchanged, and the mutation check above proves the shared folder is scanned. This is the same kind of fix plan 16-03 made for the tool source rules.
- **Files modified:** `tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs`.
- **Commit:** b791adf9.

### Notes

- `DiscoveryModelTests.cs` is not in the plan's file list, apart from the "usings only" sweep. The change goes beyond usings, so the owner may want to look at it in review.
- Task 1 is a tracer with no `gate` attribute; its end-to-end verify command passed before Task 2 started.
- Review note IN-04: `LegacySource.ApplicationName` is still "Csps.LegacyFitCheck". This plan did not touch `LegacySource.cs` and left it alone.
- No package was added or bumped. No file needed adding to a Release `Compile Remove` list.

## Known Stubs

None.

## Threat Flags

None. No new network, file or schema surface. T-16-07 is mitigated: one base refuses all four save paths for both contexts, and the command guard registration and the raw-SQL refusal facts are unchanged and passing.

## Self-Check: PASSED

- Files found: `ReadOnlyLegacyContext.cs`, `LegacyDbContext.cs`, `LegacyModel.cs`, `CatalogViews.cs`, `DiscoveryDbContext.cs`, `LegacyFullModel.cs` under `tools/Csps.Legacy.Shared/Source/`.
- Commits found in history: cc9f50c3, b84c66a0, 63ff8461, b791adf9.
