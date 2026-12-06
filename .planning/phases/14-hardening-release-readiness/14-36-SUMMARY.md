---
phase: 14-hardening-release-readiness
plan: 36
subsystem: operations
tags: [lighthouse, csps-e2e, dev-seed, maintenance, github-environment, runbooks, ui-spec, gap-closure]
status: complete
created: "2026-12-01T22:07:00-06:00"
updated: "2026-12-01T22:07:00-06:00"

requires:
  - phase: 14-25
    provides: the review-pack gap builds this plan closes (R-04, R-06, R-31, R-46)
provides:
  - "a local `npm --prefix web run lighthouse` resets and seeds CSPS_E2E first and hosts on it; CI keeps its own inherited database (14 D-54)"
  - "the Maintenance job runs in the GitHub environment `maintenance` (14 D-79), with the owner's GitHub steps in maintenance.md"
  - "lockout.md names the reviewed one-off unlock as preferred and bootstrap-manager as the last resort (14 D-94)"
  - "12-UI-SPEC.md marks the CB1 Cookie Settings point as no longer needed and says 'about 13 months' (14 D-52)"
affects: [lighthouse, maintenance, ci, lockout, 14-26, 14-38]

actuals:
  tokens: 13437
  tasks: 3
  commits: 3
plan_head_before: 08807e5619596264100d559174a7a22f7decb1be
plan_head_after: 378777dfb7716399de4b4f995313a3437bb7e764

tech-stack:
  added: []
  patterns:
    - "planSteps takes the environment as an option (default process.env), so the seed and host connection rules are unit-tested without starting anything"
    - "An inherited ConnectionStrings__Csps means CI owns the database; only its absence adds the seed step"

key-files:
  created:
    - tests/Csps.ArchitectureTests/LockoutRunbookTests.cs
  modified:
    - web/scripts/lighthouse.mjs
    - web/scripts/lighthouse.test.ts
    - web/scripts/lighthouse-assert.test.ts
    - docs/web/release-gates.md
    - .github/workflows/maintenance.yml
    - tests/Csps.ArchitectureTests/MaintenanceWorkflowTests.cs
    - docs/operations/maintenance.md
    - docs/operations/ci.md
    - docs/operations/cloudinary-setup.md
    - docs/operations/lockout.md
    - .planning/phases/12-consent-analytics-legal/12-UI-SPEC.md

key-decisions:
  - "No new ruling. The plan builds 14 D-52, D-54, D-79 and D-94 as written. The next free ruling number stays D-119."

patterns-established:
  - "A workflow environment line is pinned by an exact-line architecture test, and the runbook phrases the owner needs are pinned too"

# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
---

# Phase 14 Plan 36: Lighthouse on seeded CSPS_E2E, the main-only maintenance key, and two document fixes Summary

*Created: 2026-12-01T22:07:00-06:00 · Updated: 2026-12-01T22:07:00-06:00*

**A local Lighthouse run now resets and seeds CSPS_E2E and scores the build on it, the Maintenance job runs in a `maintenance` GitHub environment the owner limits to main, lockout.md says which Manager unlock comes first, and the Phase 12 UI spec loses its two slips. The local Lighthouse gate is still not green: /contact scored 0.93 on performance in both runs (details below).**

## Performance

- Started: 2026-12-01T21:43:45-06:00
- Finished: 2026-12-01T22:07:00-06:00 (about 23 minutes, two Lighthouse runs included)
- Tasks: 3 of 3
- Files changed: 12 (226 insertions, 70 deletions)

## Accomplishments

- **R-06 (14 D-54).** `planSteps` takes an `env` option (default `process.env`). With no `ConnectionStrings__Csps` (blank counts as unset), the plan starts with a `seed` step: `dotnet run --project tools/Csps.DevSeed -- --reset --database CSPS_E2E`, or `--connection <CSPS_E2E_CONNECTION>` when that override is set. The target comes from `e2eConnection` and `LOCALDB_E2E_CONNECTION`, imported from `e2e.mjs`, so it is the same rule as `npm run e2e`. Then `build`, then the host with `ASPNETCORE_ENVIRONMENT: 'Development'` and `ConnectionStrings__Csps` for CSPS_E2E on that one child. With an inherited `ConnectionStrings__Csps` (CI step "5 lighthouse"), there is no seed and the host env adds nothing, so CI's freshly seeded container database stays. ci.yml is unchanged. A failed seed stops the run before the build with its exit code. No log line holds the connection (tested with a marker). The header list in `lighthouse.mjs` and section 2 of `docs/web/release-gates.md` describe the seed step, CI's own database and the live audit for the real photos.
- **R-31 (14 D-79).** `maintenance.yml`: the job has `environment: maintenance` and a one-line comment saying why (main-only, no reviewer, 14 D-79). The branch guard, `permissions: {}` at both levels, the SHA pins and the step-env key are unchanged. `MaintenanceWorkflowTests` now asserts exactly the one line `    environment: maintenance`, no `production` anywhere in the file, and the runbook phrases "maintenance environment" and "Deployment branches". `maintenance.md` "What the workflow needs in GitHub" is now six numbered owner steps, plus a warning that GitHub creates a missing environment with no protection. The paragraph about write access, the "Where it lives" table and the rotation step now name the environment secret. `ci.md` (Branch guard, Environment, Secrets bullets) and `cloudinary-setup.md` step 4 no longer call the key a repository secret.
- **R-46 (14 D-94).** `lockout.md` now says: "Use the reviewed one-off unlock first, because it keeps the existing account and its history. The bootstrap-manager command is the last resort (14 D-94)." The sentence that left the choice open is gone. The new `LockoutRunbookTests` pins this. Every phrase `OperationsRunbookTests` checks is kept.
- **R-04 (14 D-52).** `12-UI-SPEC.md`: a note under the CB1 "Cookie Settings" bullet says the point is no longer needed (cookie bar and Cookie Settings removed in Phase 12.1, D-54, D-59; 14 D-52). The Visitor stats hint now says "Records are kept for about 13 months." Frontmatter `updated` and the title line's Updated value changed. Nothing else changed.

## Lighthouse runs (local, seeded CSPS_E2E, mobile profile)

The preflight showed ports 5180, 5115, 7028 and 5199 free and no other dev processes before each run. The log shows "Dropped CSPS_E2E. Created CSPS_E2E. Migrated CSPS_E2E", then the production build (public JS Privacy 149.72 of 150.00 KB), then the host. No connection string appears in either log. Both runs exited 1.

| Page | Run 1 perf / a11y / best practices / SEO | Run 1 CLS | Run 1 LCP (report only) | Run 2 perf / a11y / bp / SEO | Run 2 CLS | Run 2 LCP |
|---|---|---|---|---|---|---|
| / | **0.94** / 1 / 1 / 1 | 0.0043 | 2338 ms | 0.95 / 1 / 1 / 1 | 0.0043 | 2347 ms |
| /products | 0.96 / 1 / 1 / 1 | 0.0409 | 2271 ms | **0.94** / 1 / 1 / 1 | 0.0409 | 2553 ms |
| /gallery | 0.96 / 1 / 1 / 1 | 0.0125 | 2303 ms | 0.97 / 1 / 1 / 1 | 0.0125 | 2273 ms |
| /contact | **0.93** / 1 / 1 / 1 | 0.0432 | 2790 ms | **0.93** / 1 / 1 / 1 | 0.0432 | 2767 ms |

TBT was 0 to 30 ms on every page. /gallery now passes on seeded data, which is what D-54 was for. /contact missed performance in both runs, and / and /products each missed by 0.01 once (the known run-to-run noise on this shared machine). No limit was loosened. Logs: `artifacts/lighthouse-14-36.log` and `artifacts/lighthouse-14-36-run2.log` (git-ignored).

## TDD evidence

| Task | RED | GREEN |
|------|-----|-------|
| 1 | `npm --prefix web run test -- --run scripts/lighthouse.test.ts`: Tests 5 failed, 22 passed (27) | Tests 27 passed (27). With the other script tests (lighthouse-assert, lighthouse-live, owner-review, e2e): Test Files 5 passed, Tests 252 passed |
| 2 | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests --filter-class "*MaintenanceWorkflowTests"`: total 23, failed 2 (OneJobOnAPinnedRunnerWithATimeoutInTheMaintenanceEnvironment, TheRunbooksDescribeTheWorkflow) | total 23, failed 0, succeeded 23. CiWorkflowTests: total 39, failed 0 |
| 3 | `--filter-class "*LockoutRunbookTests"`: total 2, failed 2 | total 2, failed 0, succeeded 2. OperationsRunbookTests: total 9, failed 0 |

New lighthouse.test.ts cases ("the CSPS_E2E seed of a local run (lighthouse.mjs, 14 D-54)"): seeds CSPS_E2E on LocalDB first, then builds, then starts the host on that database; seeds and hosts the CSPS_E2E_CONNECTION override when it is set; treats a blank ConnectionStrings__Csps as unset; keeps the inherited database when ConnectionStrings__Csps is already set (CI); still only refuses when the port is busy; stops before the build with the seed exit code when the seed fails and never prints the connection; seeds, builds and hosts in that order on a full local run.

## Checks

- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests` (whole project, after the preflight): total 516, failed 0, succeeded 516, skipped 0. No warning lines in the build output.
- `npm --prefix web run typecheck`: exit 0. `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0. `npm --prefix web run format:check`: "All matched files use Prettier code style!" (all three after the last script change).
- Acceptance greps: `e2eConnection` in lighthouse.mjs 2; `CSPS_E2E` in release-gates.md 2 lines; `    environment: maintenance` in maintenance.yml 1; "repository secret `MAINTENANCE_KEY`" in ci.md and cloudinary-setup.md 0; "Deployment branches" in maintenance.md 1; "last resort" in lockout.md 1; "is the owner's decision" in lockout.md 0; "Records are kept for about 13 months." in 12-UI-SPEC.md 2 (see deviation 2); "14 D-52" in 12-UI-SPEC.md 1.
- `gitleaks git --staged --no-banner --redact` and `gitleaks protect --staged --no-banner --redact` before each commit: no leaks found. Staged diffs checked by eye and by a scan for local paths, emails and connection passwords: none. The test connection strings are loopback-only with marker names and no password.
- No public page code changed. The production build inside the Lighthouse run measured public JS Privacy 149.72 of 150.00 KB.

## Task Commits

1. **Task 1: Lighthouse seeds and hosts on CSPS_E2E** - `d207ba57` (feat)
2. **Task 2: Maintenance in the main-only environment, owner steps** - `a1378ffb` (feat)
3. **Task 3: lockout preference and the two UI spec fixes** - `378777df` (docs)

## Owner steps written (not run by the executor)

In `docs/operations/maintenance.md`, "What the workflow needs in GitHub", in this order:

1. Settings, Environments, New environment `maintenance`.
2. Deployment branches and tags: Selected branches and tags, rule `main`. No required reviewer, no wait timer.
3. Environment secret `MAINTENANCE_KEY`, the same value as the host's `Maintenance__Key` (32 or more characters, from the password manager).
4. After the change is on `main`, press Run now once and check it is green.
5. Then delete the repository secret `MAINTENANCE_KEY`.
6. `SITE_ORIGIN` stays a repository variable.

Steps 1 to 3 should be done before this branch is merged (or step 2 checked right after), because GitHub creates a missing environment with no protection. No GitHub setting, secret or variable was changed and no workflow was run. T-14-66 stays open until the owner has done these steps (plan 14-38's checklist row).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] lighthouse-assert.test.ts also plans the run**
- **Found during:** Task 1
- **Issue:** The older step-order tests in `lighthouse-assert.test.ts` call `planSteps({ portBusy: false })`, which now reads the real environment and gets a seed step first (10 failures).
- **Fix:** Those tests pass the CI shape (`env: CI_ENV`, an inherited connection), so they keep testing what they tested. The L-22 "no .cmd shim" test now checks both the CI plan and the local plan.
- **Files modified:** web/scripts/lighthouse-assert.test.ts
- **Commit:** d207ba57

**2. [Rule 1 - Doc accuracy] The Visitor stats hint is written twice in 12-UI-SPEC.md**
- **Found during:** Task 3
- **Issue:** The plan named line 275 and expected one "about 13 months" after the fix. The same hint is also in the copy table (line 429). Fixing one would leave the spec disagreeing with itself and with the code, which is the slip D-52 asked to remove.
- **Fix:** Both copies of that one hint now say "about 13 months". The separate "13-month Note" for unique visitors (lines 342 and 481, D-27) is different copy and was not touched. The grep count is 2, not 1.
- **Files modified:** .planning/phases/12-consent-analytics-legal/12-UI-SPEC.md
- **Commit:** 378777df

**3. [Process] Task 2 RED was taken before Task 1 was committed.** The Task 2 test edit and its RED run happened while the Lighthouse run was being prepared. Each task was still staged by path and committed on its own.

**4. [Minor] Timestamps a few minutes ahead.** The `updated` values in lockout.md and 12-UI-SPEC.md say 22:10, about four minutes after the real edit time. No other effect.

### Tracer gate

Task 1 is a tracer. Its second `<verify>` (`npm --prefix web run lighthouse`) failed both times on the performance category, so by the tracer rule I did not build anything more on top of it. Tasks 2 and 3 are separate items (R-31, R-46, R-04) and do not build on the Lighthouse change, so they went ahead. The plan itself says a page under 0.95 on seeded CSPS_E2E is reported with its numbers, which is done above.

## Issues Encountered

- **The local Lighthouse gate is not green on seeded CSPS_E2E.** /contact performance 0.93 in two runs (LCP about 2.8 s); / and /products 0.94 once each. This plan changed only which database the host reads, so it did not cause the miss. It could not be compared on CSPS_Dev, because this run must not touch it. Logged in `deferred-items.md` (plan 14-36) and as WINDOWS.md entry 10 (unmet-truth). WINDOWS.md entry 9 (12-24, /gallery on CSPS_Dev) is left open for the verifier: its /gallery part is now solved, but the gate as a whole is still not green.

## Owner items and follow-ups

- **/contact speed (rec: a fix pass that makes /contact faster; never move the 0.95 limit).** The printed layout-shift culprit is `main#main > section.relative`. CI's own Lighthouse step uses the same limits, so it may also fail on /contact.
- **The maintenance environment steps above** (owner, GitHub settings). Recommended timing: steps 1 to 3 before this branch merges.

## Known Stubs

None.

## Threat Flags

None. T-14-66 (environment line, owner steps), T-14-67 (the seed goes through the guarded dev-seed tool, CSPS_E2E only, under the e2e lock) and T-14-68 (no connection in any log line, tested) are covered as planned. No package was added (T-14-SC).

## Next Phase Readiness

R-04, R-06, R-31 and R-46 are built. Plan 14-26 can copy D-52, D-54, D-79 and D-94 as done, with the /contact Lighthouse miss carried as an open item. Plan 14-38's checklist keeps T-14-66 open until the owner finishes the GitHub steps.

## Self-Check: PASSED

- FOUND: web/scripts/lighthouse.mjs, web/scripts/lighthouse.test.ts, web/scripts/lighthouse-assert.test.ts, docs/web/release-gates.md, .github/workflows/maintenance.yml, tests/Csps.ArchitectureTests/MaintenanceWorkflowTests.cs, docs/operations/maintenance.md, docs/operations/ci.md, docs/operations/cloudinary-setup.md, docs/operations/lockout.md, tests/Csps.ArchitectureTests/LockoutRunbookTests.cs, .planning/phases/12-consent-analytics-legal/12-UI-SPEC.md
- FOUND commits: d207ba57, a1378ffb, 378777df (each an ancestor of HEAD)
- The plan's work is complete. The local Lighthouse gate itself is not green (see Issues Encountered); that is reported, not hidden.
