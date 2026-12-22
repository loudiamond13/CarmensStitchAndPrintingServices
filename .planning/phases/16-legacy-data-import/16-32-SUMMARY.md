---
phase: 16-legacy-data-import
plan: 32
subsystem: ci
tags: [ci, github-actions, legacy-tests, gate-result, ci-classify]
requires: ["16-31"]
provides: ["legacy tests CI job", "three-way gate result rule", "package proof that needs both jobs"]
affects: ["16-22", "16-23"]
key-files:
  created: []
  modified:
    - .github/workflows/ci.yml
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
    - web/scripts/ci-classify.mjs
    - web/scripts/ci-classify.test.ts
    - web/scripts/merge-gate.test.ts
    - docs/operations/ci.md
    - docs/operations/branch-rules.md
    - docs/development.md
decisions:
  - "16 D-116: the three legacy test projects run in their own CI job, not in a longer gate"
  - "16 D-117: a push to main gets package mode only when both gate (full) and legacy tests are green on the PR head"
  - "16 D-118: the gate keeps its 120-minute limit"
requirements: [MIG-04]
status: complete
commits: 3
plan_head_before: 86c194df6f76df0fbf0c877ba4f2ac31f2759e02
plan_head_after: e1158227e57e3d27524f2edb869ad9c75a73bcb8
actuals:
  tokens: 13500
  tasks: 3
  commits: 3
created: "2026-12-22T12:23:28-06:00"
updated: "2026-12-22T12:23:28-06:00"
---

# Phase 16 Plan 32: the legacy test projects get their own CI job Summary

*Created: 2026-12-22T12:23:28-06:00 · Updated: 2026-12-22T12:23:28-06:00*

CI now runs LegacyFitCheck, Legacy.Shared and LegacyMigration in a full-mode job named `legacy tests` (60-minute limit, the gate's pinned actions, read-only token). The gate keeps 120 minutes and runs no legacy project. `gate result` passes a full run only when both jobs succeeded, and a push to main gets package mode only when both `gate (full)` and `legacy tests` were green on the PR head.

`plan_head_after` is the last task commit (docs). This SUMMARY is committed after it, so the measured plan commit count is 3 plus the SUMMARY commit.

## Commits

| Task | Commit | What |
|------|--------|------|
| 1 | b8c329eb | `legacy` job in ci.yml, gate without legacy lines, three-way `gate result`, new and updated facts |
| 2 | 58de0e4c | ci-classify needs both checks, classifier and merge-gate tests, classifier-to-job fact |
| 3 | e1158227 | ci.md, branch-rules.md and development.md, four doc facts |

## RED and GREEN evidence

**Task 1 RED** (facts first, ci.yml untouched): `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CiWorkflowTests"` gave `total: 44, failed: 7, succeeded: 37`. The seven failures: `IntegrationTestsRunTheInfrastructureAndServerProjects` (five lines instead of two), `GateRunsNoLegacyTestProject` (3 offenders), `LegacyJobRunsOnlyInFullModeBesideTheGate`, `LegacyJobRunsTheThreeLegacyProjectsInOrder`, `LegacyJobUsesTheGatePinsAndCache`, `OnlyTheGateJobHasAGateCheckName` (each: "ci.yml needs a job with the id legacy"), and `GateResultJobIsTheRequiredCheck` (should contain `needs: [classify, gate, legacy]`).
**Task 1 GREEN:** same run, `total: 44, failed: 0, succeeded: 44`.

**Task 2 RED** (tests first, script untouched): `scripts/ci-classify.test.ts` showed `10 failed` of 122: the proven-reason test, seven unproven rows that hold a green gate (no legacy run, failed, cancelled, skipped, running, queued, and a success next to a failure), the new "names the check that is missing" test and the new main test for a failed legacy run. `Tests  10 failed | 314 passed (324)`. The CiWorkflowTests run gave `total: 45, failed: 1` (`ClassifierProofNamesTheGateAndLegacyJobs`).
**Task 2 GREEN:** `Test Files 2 passed (2), Tests 324 passed (324)`; CiWorkflowTests `total: 45, failed: 0`.
**merge-gate characterization tests** (`legacy tests` failed, pending or cancelled refused; passing allowed; skipped next to `gate (docs)` allowed) passed at once, as planned. They pin existing behavior. `merge-gate.mjs`, `Merge-PullRequest.ps1`, `main-ruleset.json` and `weekly.yml` are unchanged.

**Task 3 RED** (doc facts first): `total: 49, failed: 4`: `CiGuideGivesEachCiJobItsRealLimit` ("must give the job 'gate' its real limit of 120 minutes"), `CiGuideDescribesEveryLegacyJobStep`, `CiGuideKeepsTheLegacyProjectsOutOfTheGateRow`, `GuidesNameTheLegacyJobInTheResultRule`.
**Task 3 GREEN:** `CiWorkflowTests` + `RepoRulesTests` + `LegacyDocsTests`: `total: 95, failed: 0`.

## Checks run (all quoted from this machine)

| Check | Result |
|-------|--------|
| Preflight before each database or full run | ports free, no other project busy |
| Job build lines, exactly as the job writes them (after `dotnet restore Csps.slnx --locked-mode`) | LegacyFitCheck, Legacy.Shared, LegacyMigration: each `0 Warning(s) 0 Error(s)` |
| `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests --no-build` | `total: 270, failed: 0, succeeded: 270` |
| `dotnet build Csps.slnx -tl:off -warnaserror` | 0 warnings, 0 errors |
| `dotnet build Csps.slnx -tl:off -warnaserror -c Release` | 0 warnings, 0 errors |
| `dotnet format Csps.slnx --verify-no-changes --no-restore` | exit 0, no output |
| `dotnet test --project tests/Csps.ArchitectureTests` (whole project) | `total: 792, failed: 0, succeeded: 792, skipped: 0` |
| `npm --prefix web run test -- --run scripts/ci-classify.test.ts scripts/merge-gate.test.ts` | 2 files, 324 tests passed |
| `npm --prefix web run lint` (`--max-warnings 0`) | exit 0 |
| `npm --prefix web run typecheck` | exit 0 |
| `npm --prefix web run format:check` | "All matched files use Prettier code style!" |

Plan acceptance greps all match their EXPECT values (gate has 0 legacy paths; legacy job has 3 test lines; 3 in the whole file; `timeout-minutes: 120` once and `60` once; `persist-credentials: false` 3 times; the three result-job strings once each; no `fast:` pattern in the result job; no secret, write, setup-node or npm in the legacy job; no old gate-step facts left; 90 minutes gone from the guide; `#### \`legacy tests\`` once; gate row has no `Csps.Legacy`; 3 new stamp lines each with an unchanged Created value). Scope: `git diff --name-only` lists only the plan's `files_modified`. No review id and no em or en dash in anything added. gitleaks (`--staged`) found no leaks before each of the three commits.

The pwa-build tests were not run here (they need the e2e build); the architecture tests and the web script tests above are the ones this plan touches.

## New wording for the owner

Rows W1 to W10 were used exactly as approved (16 D-120), with one wording adjustment in W7, listed under Deviations. The gate result failing line (W1), the proven reason (W2), the ci.md paragraphs and rows (W3 to W8), the branch-rules.md text (W9) and the development.md bullet and clause (W10) are all in the files. Reasons and log lines that use `{braces}` in the plan are filled at run time.

## Deviations from Plan

**1. [Rule 1 - Accuracy] `checkout` row of the new `legacy tests` guide table**
- **Found during:** Task 3
- **Issue:** W7 says the `checkout` row reuses the gate row's words, which are "Fetches the whole history". The legacy job's checkout is shallow (no `fetch-depth: 0`, as the plan's own action text requires), so those words would be false.
- **Fix:** the row says "Fetches the commit being tested, without history, because these tests use none". The "If it fails" text is the gate's. The owner may reword.
- **Files:** `docs/operations/ci.md`. **Commit:** e1158227.

**2. Test helper detail (no behavior change).** The plan says to read run bodies with `WorkflowText.Section(step, "run")`. `Section` returns nothing for a one-line `run:` (the restore step), so the facts use `WorkflowText.RunBlocks`, which reads both forms. Same exactness.

**3. Web checks need `web/node_modules`, which this worktree does not have.** Installing is forbidden, so I made a Windows junction from the worktree's `web/node_modules` to the main checkout's existing folder (same `package-lock.json`, byte for byte), ran vitest, eslint, tsc and prettier through it, then removed the junction with `rmdir` (the main checkout's folder was left intact, 554 entries before and after). Nothing was installed or copied. Vitest may have refreshed its cache folder inside the main checkout's git-ignored `node_modules/.vite`.

**4. Prettier reformatting.** `prettier --write web/scripts/ci-classify.mjs` (a script already in the repo, not an install) fixed one line break in the new check loop. The header line was split over two comment lines to stay short.

## Flakes

None. Every failure seen was a planned RED, or my own test-code compile error (a Shouldly overload needs `Case.Sensitive` before the message), fixed before the RED run counted.

## Open points and handoffs

- **End-to-end proof waits for the next full run after the owner pushes:** `gate (full)`, `legacy tests` and `gate result` all green, and the Hygiene run's `actionlint` and `zizmor` green on the new ci.yml. Neither tool is installed here and I installed nothing, so neither was run locally. Please read the gate's and the legacy job's durations from that run (16 D-118: open a follow-up only if the gate passes about 110 minutes).
- **Rulings:** Q1 = option A (16 D-117, done). Q2 = keep 120 and read the next run (16 D-118, nothing to do now). Q3 = CiMailbox tests go to a later quick task (16 D-119, not part of this plan, untouched).
- **To plan 16-22:** it moves to wave 16 and depends on this plan. No shared files. The planner owns that frontmatter and the ROADMAP edit.
- **Not done by me:** STATE.md, ROADMAP.md and REQUIREMENTS.md updates (the orchestrator runs them for this wave), and nothing was pushed, merged or touched on GitHub.
- Shared NuGet cache: both jobs use the same key. When both miss, the second save logs an info line only (T-16-127, accepted).

## Known Stubs

None.

## Threat Flags

None. T-16-120 to T-16-126 and T-16-128 are mitigated by the facts named in the plan; T-16-127 is accepted as planned.

## Self-Check: PASSED

- Files present: `.github/workflows/ci.yml`, `tests/Csps.ArchitectureTests/CiWorkflowTests.cs`, `web/scripts/ci-classify.mjs`, `web/scripts/ci-classify.test.ts`, `web/scripts/merge-gate.test.ts`, `docs/operations/ci.md`, `docs/operations/branch-rules.md`, `docs/development.md`.
- Commits b8c329eb, 58de0e4c and e1158227 are on the branch.
