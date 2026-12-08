---
phase: 14-hardening-release-readiness
plan: 31
subsystem: api, logging, build, testing
tags: [serilog, request-logging, 499, release-build, race, sec-05, r-17, r-18, r-24, d-65, d-66, d-72]
created: "2026-12-01T19:01:00-06:00"
updated: "2026-12-01T19:01:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-17, R-18, R-24 and rulings 14 D-65, D-66, D-72 (D-68 watch rule)"
provides:
  - "ClientClosedRequestMiddleware: a client-cancelled request completes as a 499 at Information, with no Error event"
  - "A Release-only Compile Remove group in both integration test projects, so a whole-solution Release build has 0 errors and 0 warnings"
  - "ReleaseBuildTests: keeps the Release exclusion list in step with the test files that name a Debug-only (CSPS_TESTING) type"
  - "The same-email race test at 100 rounds, with the server's logged exception in its failure message"
affects: []
actuals:
  tokens: 5864
  tasks: 3
  commits: 3
plan_head_before: da9f9aaf7ee198cf0020728254322bc4fb769a71
plan_head_after: 9355baa60bbe49a70771e07a83bbdbf99c7bbc74
tech-stack:
  added: []
  patterns:
    - "Catch OperationCanceledException only with a `when (context.RequestAborted.IsCancellationRequested)` filter, inside the request logger, so the logger sees a normal 499 completion"
    - "Tests that name a Debug-only type are left out of Release through a Release-only `Compile Remove` group, guarded by an architecture test that derives the type list from src files wholly inside #if CSPS_TESTING"
key-files:
  created:
    - src/Csps.Server/Http/ClientClosedRequestMiddleware.cs
    - tests/Csps.Server.IntegrationTests/Logging/CancelledRequestLoggingTests.cs
    - tests/Csps.ArchitectureTests/ReleaseBuildTests.cs
  modified:
    - src/Csps.Server/Program.cs
    - tests/Csps.Server.IntegrationTests/Csps.Server.IntegrationTests.csproj
    - tests/Csps.Infrastructure.IntegrationTests/Csps.Infrastructure.IntegrationTests.csproj
    - tests/Csps.Server.IntegrationTests/Users/CreateUserEndpointTests.cs
key-decisions:
  - "R-24: the Release exclusion also covers ResendCodeEndpointTests.cs, which names InMemoryEmailSink (a Debug-only email type). Its error only showed once the 7 image-type files were out, because the compiler hides method-body errors behind declaration errors. This follows the plan's 'each file the Release errors name' and D-72's goal (a clean Release build); recorded as a deviation, no new ruling"
  - "R-18: not reproduced on LocalDB in 300 rounds, so no production code changed (the plan's D-68 branch); the 100-round test is the watch"
requirements-completed: []
duration: 36min
completed: 2026-12-01
status: complete
---

# Phase 14 Plan 31: Cancelled requests log as 499, the Release build is clean, and the same-email race names its cause Summary

*Created: 2026-12-01T19:01:00-06:00 · Updated: 2026-12-01T19:01:00-06:00*

**A closed browser tab now logs one Information line with status 499 instead of a 500 Error. A real server-side cancel still answers the generic 500 and logs an Error. A whole-solution Release build has 0 errors and 0 warnings, and Debug keeps every test. The same-email race now runs 100 rounds and names the server exception if it ever fails. It did not fail in 300 rounds.**

## Performance

- **Duration:** about 36 min (18:25 to 19:01, 2026-12-01 -06:00)
- **Tasks:** 3 of 3
- **Files:** 3 created, 5 modified

## Accomplishments

### Task 1: R-17 (14 D-65), commit 48be5a82

- `ClientClosedRequestMiddleware` catches `OperationCanceledException` only while `RequestAborted` is cancelled. When the response has not started, it sets 499 with no body. Every other exception passes through. That includes a cancellation the client did not cause.
- It is registered on the line right after `UseSerilogRequestLogging` (`git grep -c` = 1). No test lists the middleware order, so no order test needed a change.
- **RED:** `CancelledRequestLoggingTests` had 3 tests: 1 failed, 2 passed. Test 1 (client cancel) failed with `StatusCode should be 499 but was 500`. Tests 2 and 3 are guards and passed before and after.
- **GREEN:** `CancelledRequestLoggingTests` total 3, failed 0, succeeded 3. The `*RequestLoggingTests` filter covers both classes: total 7, failed 0.
- No other logger wrote an Error for the client cancel. Test 1 checks for zero events at Error or above from any source, so the catch was not widened.
- Tracer gate: the `<verify>` steps ran again end to end and passed before Task 2 started.

### Task 2: R-24 (14 D-72), commit 9445f6fd

- **Re-check before the change:** `dotnet build Csps.slnx -c Release -warnaserror` failed with **27 errors** and 0 warnings. The errors were in 5 Infrastructure test files (DashboardReaderTests, ImagesRegistrationTests, OrderReaderDeletedListTests, OrderReaderDetailSnapshotTests, OrderReaderQueryCountTests) and 2 Server test files (ImageCleanupRunTests, OrderImageMetadataTests).
- Once those were left out, the compiler reported errors it had been hiding: 14 more Server files that use `TestingImageStorage` in method bodies, and `ResendCodeEndpointTests.cs`, which uses `InMemoryEmailSink`. The final list has 17 Server files and 5 Infrastructure files.
- **RED:** the first `ReleaseBuildTests` run had 4 tests and all 4 failed: "should have single item but had" (no Release group yet).
- **GREEN:** `ReleaseBuildTests` total 5, failed 0. The guard reads its type list from the src files that sit wholly inside `#if CSPS_TESTING`, and it ignores code inside `#if DEBUG` branches. So `TestingSiteContentSeederTests.cs`, which is already wholly `#if DEBUG`, is not listed.
- **Release build after:** `0 Warning(s)`, `0 Error(s)`, exit 0.
- **Debug build:** `0 Warning(s)`, `0 Error(s)`.
- **Debug test counts** (`--list-tests`): Server.IntegrationTests 3257 before and 3257 after; Infrastructure.IntegrationTests 1324 before and 1324 after. The test lists match line for line.
- No test was deleted, changed or wrapped in `#if`.

### Task 3: R-18 (14 D-66), commit 9355baa6

- The loop is now `run < 100` (`git grep -c` = 1). A round that is not [Created, BadRequest] fails with every Error event the host logged in that round: the exception chain with each type, its message and the SQL error number for a `SqlException`. The expected statuses, the email field error and the one-account check are unchanged.
- **Three runs of 100 rounds each, alone on LocalDB:**
  - Run 1: passed, 29.8 s.
  - Run 2: passed, 25.7 s.
  - Run 3: passed, 25.3 s.
- **Result: not reproduced on LocalDB in 300 rounds.** No production code changed, and `UserAccounts.cs` is untouched. The test and its logging stay as the watch, and CI runs it on the SQL container in every full run.
- `CreateUserEndpointTests` class: total 18, failed 0.

## Overall verification

- Full `Csps.Server.IntegrationTests` run on LocalDB after all three tasks: **total 3257, failed 0, succeeded 3257, skipped 0** (15 m 13 s). This is the regression check for the new middleware.
- Final whole-solution builds: Debug `-warnaserror` had 0 warnings and 0 errors, and Release `-warnaserror` had 0 warnings and 0 errors.
- `dotnet format --verify-no-changes` passed on every changed C# file.
- gitleaks found no leaks on any of the 3 commits. A check by eye found no private data.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The Release exclusion includes one email-double test file and a wider guard**
- **Found during:** Task 2
- **Issue:** The plan named the three image types. After the 27 visible errors were removed, the Release build failed again on `ResendCodeEndpointTests.cs`, which uses `InMemoryEmailSink` (Debug-only). The compiler had hidden this error behind the declaration errors.
- **Fix:** I left that file out of Release in the same project-file group, as the plan says for "each file the Release errors name". `ReleaseBuildTests` derives its type list from every src file wholly inside `#if CSPS_TESTING`, not just the three image names. It still requires `TestingImageDelivery`, `TestingImageStorage`, `StoredTestImage` and `InMemoryEmailSink` to be in that list. It ignores `#if DEBUG` branches, so files already guarded that way are not listed.
- **Files modified:** tests/Csps.Server.IntegrationTests/Csps.Server.IntegrationTests.csproj, tests/Csps.ArchitectureTests/ReleaseBuildTests.cs
- **Commit:** 9445f6fd

Apart from this, the plan ran as written.

## Owner items

1. **R-18 same-email race (D-66):** It was not reproduced on LocalDB in 300 rounds (3 runs of 100: 29.8 s, 25.7 s and 25.3 s). My recommendation is to keep watching under the D-68 rule. If the race repeats in any gate, the failure message now names its exception and SQL number, and it gets fixed then. Nothing to decide unless you want more done now.
2. **R-24 scope note:** The Release build also leaves out `ResendCodeEndpointTests.cs`, which uses the Debug-only email sink. Release builds are only compiled, never run as tests, and Debug and CI keep every test (3257 and 1324 unchanged). My recommendation is to accept this as part of D-72.
3. `.planning/phases/12-consent-analytics-legal/deferred-items.md` still describes the 27 Release errors as open. That file is outside this plan's file list, so I left it as it is. The phase close-out can mark it resolved by 14-31.

## Known Stubs

None.

## Threat Flags

None. The middleware runs on every request but only changes the outcome of a client cancel. T-14-56 and T-14-57 are covered by Tests 1 and 2.

## Self-Check: PASSED

- FOUND: src/Csps.Server/Http/ClientClosedRequestMiddleware.cs
- FOUND: tests/Csps.Server.IntegrationTests/Logging/CancelledRequestLoggingTests.cs
- FOUND: tests/Csps.ArchitectureTests/ReleaseBuildTests.cs
- FOUND commits: 48be5a82, 9445f6fd, 9355baa6 (ancestors of HEAD)
