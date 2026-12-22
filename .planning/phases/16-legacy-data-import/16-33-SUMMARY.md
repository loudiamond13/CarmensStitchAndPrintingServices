---
phase: 16-legacy-data-import
plan: 33
subsystem: ci
tags: [ci, ci-classify, check-suite, workflow-facts, gate-result]
requires: ["16-32"]
provides: ["package proof pairs legacy tests with the green gate (full) by check suite", "facts that forbid the legacy bypass edits", "pinned gate result case block"]
affects: ["16-22"]
key-files:
  created: []
  modified:
    - web/scripts/ci-classify.mjs
    - web/scripts/ci-classify.test.ts
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
decisions:
  - "16 D-121: WR17-01 and WR17-02 fixed before the push"
requirements: [MIG-04]
status: complete
commits: 2
plan_head_before: 7fd499db2ffbc13050280cdc62a14dbef83833bd
plan_head_after: 3ee04a095a456268c738e84d10f954ea70dbf372
actuals:
  tokens: 14000
  tasks: 2
  commits: 2
created: "2026-12-22T12:55:00-06:00"
updated: "2026-12-22T12:55:00-06:00"
---

# Phase 16 Plan 33: close the 16-32 review warnings Summary

*Created: 2026-12-22T12:55:00-06:00 · Updated: 2026-12-22T12:55:00-06:00*

The package proof now counts a `legacy tests` run only when it belongs to the same check suite (the same CI run) as a green `gate (full)`. New facts forbid the edits that would let `gate result` pass while the legacy tests failed or never ran.

## Commits

| Task | Commit | What |
|---|---|---|
| 1 | c6de7563 | `fix(16): match legacy tests to the green gate by check suite` |
| 2 | 3ee04a09 | `test(16): forbid the legacy job bypass edits and pin the result case block` |

`ci.yml` is unchanged by this plan (`git diff 7fd499db..HEAD -- .github` is empty).

## Task 1: check suite match (WR17-01)

Rule in `findProvenTree`: group the `gate (full)` runs by `check_suite.id`. A suite counts when every gate run in it is completed and successful. The head is proven when one such suite also holds `legacy tests` runs that are all completed and successful. Runs from other suites are ignored. A run with no `check_suite`, no `id` or a non-number id belongs to no suite, so it can never prove anything (mode stays `full`).

Reason strings kept: `the pull request head has no gate (full) run`, `the gate (full) run on the pull request head did not succeed`, `the pull request head has no legacy tests run` (no legacy run in a green gate suite), `the legacy tests run on the pull request head did not succeed`. One new reason: `the gate (full) run on the pull request head has no check suite id` (a green gate run exists but none has a usable suite id).

**RED** (`npx vitest run scripts/ci-classify.test.ts`, new cases added, code unchanged):
`Tests  14 failed | 125 passed (139)`. Failing: 4 "is proven despite ..." cases (skipped legacy tests from another suite; cancelled legacy and cancelled gate from another suite; failed legacy from another suite listed first; draft run with skipped gate and legacy, then a later green ready run), "green gate (full) and green legacy tests in different check suites", and 9 missing or malformed `check_suite` cases (missing on gate, on legacy, on both; null; string; no id; id string; id null; id NaN).

**GREEN** (`npx vitest run scripts/ci-classify.test.ts scripts/merge-gate.test.ts`):
`Test Files 2 passed (2)`, `Tests 341 passed (341)` (ci-classify 139, merge-gate 202). Earlier cases are unchanged: the `gateRun` and `legacyRun` helpers gained a `check_suite` id that defaults to the same suite, so old data still means "one CI run".

Checks: `npm run lint` (`--max-warnings 0`) clean, `npm run typecheck` clean, `npm run format:check` "All matched files use Prettier code style!".

## Task 2: bypass facts (WR17-02)

New facts in `CiWorkflowTests.cs`:

- `NoGateJobMasksAFailure` (gate, legacy, result): no `continue-on-error` key anywhere in the job.
- `LegacyJobStepsAlwaysRunWithTheDefaultShell`: no step of the legacy job has an `if` key, and neither the legacy nor the result job has a `shell` key or a `defaults` key.
- `GateResultCaseBlockIsPinnedExactly`: the result step's run block must equal the approved case block text exactly.
- `BypassDetectorsCatchTheirSamples`: pins the four detectors against sample lines.

**RED**, each by a temporary edit of `ci.yml` (reverted with `git checkout -- .github/workflows/ci.yml` after every run), filter `*CiWorkflowTests`, 55 tests each time, 1 failed, 54 passed:

| Temporary edit | Failing fact |
|---|---|
| `continue-on-error: true` on step `3 legacy tests` | `NoGateJobMasksAFailure(jobId: "legacy")` |
| `continue-on-error: true` on the legacy job | `NoGateJobMasksAFailure(jobId: "legacy")` |
| `continue-on-error: true` on the gate job | `NoGateJobMasksAFailure(jobId: "gate")` |
| `continue-on-error: true` on the result job | `NoGateJobMasksAFailure(jobId: "result")` |
| `if: github.event_name == 'push'` on step `3 legacy tests` | `LegacyJobStepsAlwaysRunWithTheDefaultShell` |
| `shell: bash {0}` on step `3 legacy tests` | `LegacyJobStepsAlwaysRunWithTheDefaultShell` |
| `defaults: run: shell: bash {0}` on the legacy job | `LegacyJobStepsAlwaysRunWithTheDefaultShell` |
| extra pass pattern `full:success:*)` above `*)` in the result script | `GateResultCaseBlockIsPinnedExactly` (the older facts stayed green, which confirms WR17-02) |

**GREEN** with `ci.yml` as committed: `dotnet test --project tests/Csps.ArchitectureTests --no-build` gives `total: 798, failed: 0, succeeded: 798`.

## Check results

| Check | Result |
|---|---|
| architecture tests (whole project) | 798 passed, 0 failed |
| ci-classify and merge-gate tests | 341 passed |
| `npm run lint` | clean, 0 warnings |
| `npm run typecheck` | clean |
| `npm run format:check` | clean |
| `dotnet build Csps.slnx -tl:off -warnaserror` | Build succeeded, 0 warnings, 0 errors |
| `dotnet format Csps.slnx --verify-no-changes` | exit 0, no output |
| gitleaks on each staged commit | no leaks found |

No flaky tests seen.

## Deviations from Plan

**1. [Rule 2 - Missing critical functionality] The shell and defaults ban also covers the result job.** A `shell:` or `defaults:` key on the result job would change how its case block runs, so the same fact forbids it there. It is a test-only addition and `ci.yml` has neither key today.

**2. Detector sample fact added.** `BypassDetectorsCatchTheirSamples` pins the four regexes so a later edit of a detector cannot go unseen. Not in the plan.

## Follow-ups for the owner

- `docs/operations/ci.md` (line 45) and `docs/operations/branch-rules.md` (line 74) say the head needs a green `gate (full)` and a green `legacy tests`. That is still true. They do not say the two must come from the same CI run. Adding that sentence is new wording, so it was not added without approval (D-121 allows no new guide wording).

## Known Stubs

None.

## Threat Flags

None.

## Self-Check: PASSED

- c6de7563 and 3ee04a09 are on the branch (`git rev-list --count 7fd499db..HEAD` gives 2 before this summary).
- Files changed exist: `web/scripts/ci-classify.mjs`, `web/scripts/ci-classify.test.ts`, `tests/Csps.ArchitectureTests/CiWorkflowTests.cs`.
- `ci.yml` unchanged.
