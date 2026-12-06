---
phase: 14-hardening-release-readiness
plan: 35
subsystem: operations
tags: [deploy, offline-action, breach-response, ci, pwa, kill-switch, gap-closure]
status: complete
created: "2026-12-01T21:41:04-06:00"
updated: "2026-12-01T21:41:04-06:00"

requires:
  - phase: 14-25
    provides: the review-pack gap builds this plan closes (R-45, K-01)
  - phase: 14-21
    provides: the CSPS_PWA_SELF_DESTROY kill switch in pwa-config.ts
provides:
  - "a Deploy `offline` action that puts the branded holding page up and leaves it up (14 D-93)"
  - "breach-response.md owner step 2 runs the offline action and takes the page down with the online action"
  - "deploy.md section 'Put the holding page up with the offline action'"
  - "the CI package web build reads the repository variable CSPS_PWA_SELF_DESTROY through env, unset by default (14 D-103)"
  - "deploy.md owner steps to switch the kill switch on and off through CI, ZAP and Deploy"
affects: [deploy, breach-response, ci, 14-26, 14-28]

actuals:
  tokens: 6100
  tasks: 3
  commits: 3
plan_head_before: 7d3f247e628eebdb4f66172253f53f58f7a0dff7
plan_head_after: 1b4a44d6bbca6f51c284579c7c0285568a6ebccb

tech-stack:
  added: []
  patterns:
    - "A plan that ends with app_offline.htm on purpose carries `leavesOffline: true`; the executor's clean-up guard skips only those plans"
    - "A whatif upload of the offline page does not count as the page being up"

key-files:
  created: []
  modified:
    - web/scripts/deploy.mjs
    - web/scripts/deploy.test.ts
    - .github/workflows/deploy.yml
    - tests/Csps.ArchitectureTests/DeployWorkflowTests.cs
    - docs/operations/deploy.md
    - docs/operations/breach-response.md
    - .github/workflows/ci.yml
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs

key-decisions:
  - "No new ruling. The plan builds 14 D-93 (R-45) and 14 D-103 (K-01) as written. The next free ruling number stays D-119."

patterns-established:
  - "Workflow variables reach scripts through a step env line only, pinned by an exact-line architecture test"

# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
---

# Phase 14 Plan 35: Offline action and CI kill switch Summary

*Created: 2026-12-01T21:41:04-06:00 · Updated: 2026-12-01T21:41:04-06:00*

**The Deploy workflow gets an `offline` action that puts the branded holding page up and leaves it up, the breach runbook uses it, and CI's package build passes the repository variable `CSPS_PWA_SELF_DESTROY` (off by default) to the web build.**

## Performance

- Started: 2026-12-01T21:25:39-06:00
- Finished: 2026-12-01T21:41:04-06:00 (about 16 minutes)
- Tasks: 3 of 3
- Files changed: 8 (181 insertions, 20 deletions)

## Accomplishments

- **R-45 (14 D-93), script.** `deploy.mjs` accepts `INPUT_ACTION=offline`. The plan is one `offline` step (the `-verb:sync` upload of `tools/deploy/app_offline.htm`), `rollback: null`, `onFailure: 'none'` and `leavesOffline: true`. It needs no sha, no `SITE_ORIGIN`, no ZAP run and no package. It still needs the Web Deploy secrets and still checks the certificate pin. A clean run ends with exit 0 and the summary line "The holding page is up. Visitors see it until the online action takes it down (gh workflow run deploy.yml --ref main -f action=online)." The "app_offline.htm may still be on the site" guard and its clean-up skip only plans marked `leavesOffline`. A dry run is a `-whatif` upload and does not count as the page being up. The refusal now reads "INPUT_ACTION must be deploy, offline, online or hostprobe."
- **R-45, workflow and runbooks.** `deploy.yml` lists `offline` after `deploy`, with the description "deploy puts a CI-passed build live; offline puts the holding page up and leaves it; online takes it down; hostprobe is the one-time host check". Nothing else in the workflow changed: main-only, the `deploy-production` concurrency group, `contents: write` and `actions: read`, inputs through env. `deploy.md` has the new section "Put the holding page up with the offline action". `breach-response.md` owner step 2 now gives the offline command and the online command, links the new section, and no longer says the gap is open.
- **K-01 (14 D-103).** CI step "7 package web build" has `env: CSPS_PWA_SELF_DESTROY: ${{ vars.CSPS_PWA_SELF_DESTROY }}` and still runs `npm --prefix web run build`. An unset variable is an empty string, which `pwaOptions` treats as off. Only the exact value `true` builds the self-destroying worker. No other workflow line sets the variable. `deploy.md` gives the owner steps to switch it on and off.

## TDD evidence

| Task | RED | GREEN |
|------|-----|-------|
| 1 | `npm --prefix web run test -- --run scripts/deploy.test.ts`: Tests 8 failed, 123 passed (131) | Tests 131 passed (131); re-run after Prettier: 131 passed |
| 2 | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*DeployWorkflowTests"`: total 10, failed 2 (missing "- offline" option; "The runbook needs a heading about: offline action.") | total 10, failed 0, succeeded 10. OperationsRunbookTests: total 9, failed 0 |
| 3 | `--filter-class "*CiWorkflowTests"`: total 39, failed 1 (KillSwitchReachesOnlyThePackageWebBuild) | total 39, failed 0, succeeded 39 |

New and changed deploy.test.ts cases:
- offlineArgs: "upload the offline page with -whatif only when asked, so a dry run changes nothing"
- planDeploy: "is exactly one offline page upload for the offline action, and it is meant to stay up (14 D-93)", and "makes the offline action a whatif upload on a dry run, not meant to stay up"
- main: "runs the offline action as one upload of the holding page, leaves it up and ends green", "makes the offline action a whatif upload on a dry run, so nothing on the site changes", "exits with the failure of the offline action and runs no clean-up", and "still needs the Web Deploy secrets and the certificate pin for the offline action"
- changed: "refuses an unknown action and a missing credential by name" now expects the new action list

## Checks

- `npm --prefix web run test -- --run scripts/pwa-config.test.ts scripts/pwa-kill-switch.test.ts`: Test Files 2 passed, Tests 27 passed.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests` (whole project, after the preflight showed all ports free and no other dev processes): total 514, failed 0, succeeded 514, skipped 0.
- `dotnet build tests/Csps.ArchitectureTests`: 0 Warning(s), 0 Error(s).
- `npm --prefix web run typecheck`: exit 0. `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0; ESLint on the two changed scripts after Prettier: exit 0. `npm --prefix web run format:check`: "All matched files use Prettier code style!"
- Acceptance greps: `'offline'` in deploy.mjs 7 to 11; the new refusal text 1; `          - offline` in deploy.yml 1; `action=offline` in deploy.md 1 and breach-response.md 1; "It has no action that puts the page up on its own" 0; the vars env line in ci.yml 1; `git grep -l CSPS_PWA_SELF_DESTROY -- .github/workflows` lists only ci.yml; "CI does not set this variable today" 0.
- `gitleaks git --staged --no-banner --redact` before each commit: no leaks found. Staged diffs checked by eye: no hosts, site ids, emails or local paths.
- No web app code changed, so the bundle budgets were not affected and not measured.

## Task Commits

1. **Task 1: deploy.mjs offline action** - `a6c8a4d3` (feat)
2. **Task 2: Deploy workflow option and runbooks** - `8bba2b81` (feat)
3. **Task 3: CI kill switch from a repository variable** - `1b4a44d6` (feat)

## Owner steps written (not run by the executor)

- Breach: `gh workflow run deploy.yml --ref main -f action=offline`, then `gh workflow run deploy.yml --ref main -f action=online` when it is safe (breach-response.md step 2, deploy.md).
- Kill switch: add the repository variable `CSPS_PWA_SELF_DESTROY` = `true` (Settings, Secrets and variables, Actions, Variables) before the push to main whose CI builds the package; ZAP and Deploy as usual; delete the variable once the fixed build is ready and deploy a package built after that (deploy.md).
- No workflow was run, no variable was set and no GitHub setting was changed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A dry run of the offline action would have failed the clean-up guard**
- **Found during:** Task 1
- **Issue:** The executor marks the page as up after any `offline` step. A `-whatif` upload would have tripped "app_offline.htm may still be on the site" and exit 1.
- **Fix:** A step whose args hold `-whatif` does not mark the page as up.
- **Files modified:** web/scripts/deploy.mjs
- **Commit:** a6c8a4d3

**2. [Rule 1 - Doc accuracy] Which pushes build a package**
- **Found during:** Task 3
- **Issue:** The plan said "a docs-only change does not" build a package. In `ci-classify.mjs` the `docs` mode exists only for pull requests; every push to main runs in `package` or `full` mode, and both build and upload the package.
- **Fix:** deploy.md says every push to main builds and uploads the package, even a docs-only one, and that a full pull request run builds but does not upload it.
- **Files modified:** docs/operations/deploy.md
- **Commit:** 1b4a44d6

**3. [Process] Task 2 RED was taken after the GREEN edits were written**
- I edited deploy.yml and the two runbooks before running the RED test. To get a real RED, I copied the edits aside, restored those three files to HEAD (`git checkout -- <file>`), ran the test (2 failed), then copied the edits back and ran GREEN. No code change came from this.

**4. [Format] Prettier reformatted deploy.test.ts** before the Task 1 commit (format:check had flagged it). Tests re-run: 131 passed.

## Issues Encountered

None blocking.

## Owner items and follow-ups

- **First live use (rec: one dry run first).** The offline action has never run against the host. The next time the owner uses the Deploy workflow, run `-f action=offline -f dry_run=true` once and read the summary, so the first real use in a breach is not the first run.
- **Older wording kept on purpose.** The local-build list in deploy.md "Turning the staff app's offline helper off" still says "Deploy that build" (the plan said to keep the local-build steps). The Deploy workflow only deploys CI packages, so the CI steps added below it are the real path (rec: reword that list to "check that build on your own PC" in a later docs pass; owner's call).

## Known Stubs

None.

## Threat Flags

None. The offline action is covered by T-14-63 (manual dispatch, main only, the deploy concurrency group, the same credentials and certificate pin); the variable by T-14-64 and T-14-65.

## Next Phase Readiness

R-45 and K-01 are built. Plan 14-26 can copy D-93 and D-103 as done.

## Self-Check: PASSED

- FOUND: web/scripts/deploy.mjs, web/scripts/deploy.test.ts, .github/workflows/deploy.yml, .github/workflows/ci.yml, tests/Csps.ArchitectureTests/DeployWorkflowTests.cs, tests/Csps.ArchitectureTests/CiWorkflowTests.cs, docs/operations/deploy.md, docs/operations/breach-response.md
- FOUND commits: a6c8a4d3, 8bba2b81, 1b4a44d6 (each an ancestor of HEAD)
