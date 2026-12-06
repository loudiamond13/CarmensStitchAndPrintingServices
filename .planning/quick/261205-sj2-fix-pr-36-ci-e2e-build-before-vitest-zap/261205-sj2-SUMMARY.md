---
created: 2026-12-05T21:20:00-06:00
updated: 2026-12-05T21:20:00-06:00
phase: quick-261205-sj2
plan: 01
subsystem: ci
tags: [ci, zap, e2e-build, pr-36]
status: complete
requirements: [OPS-02, SEC-05]
key-decisions:
  - "D-160: the CI gate builds the e2e output before the web tests (owner, 2026-12-05)"
  - "D-161: the ZAP token goes only through ZAP's header variables with ZAP_AUTH_HEADER_SITE=localhost (owner, 2026-12-05)"
actuals:
  tokens: 60000
  tasks: 3
  commits: 4
plan_head_before: 6092dd0ec4d2b6e643f066c428c6bb69d95d119e
plan_head_after: dd5090d3492f280aa622286cd122d9742cc39481
---

# Quick 261205-sj2: Fix the two PR #36 CI failures Summary

*Created: 2026-12-05T21:20:00-06:00 · Updated: 2026-12-05T21:20:00-06:00*

The CI gate now builds the e2e output before the web tests, and the signed-in ZAP scan sends its token through the one ZAP path that works. The sign-in script now proves the token opens `/api/v1/profile` before the scan.

## Commits

| Task | Commit | Subject |
| ---- | ------ | ------- |
| 1 | 763a6cc9 | ci(quick-261205-sj2): build the e2e output before the web tests |
| 2 | d62fcb02 | fix(quick-261205-sj2): send the ZAP token through one working path |
| 3a | 65eacb8f | fix(quick-261205-sj2): the ZAP sign-in proves the token opens the profile |
| 3b | dd5090d3 | docs(14): rulings D-160 and D-161 for the second PR #36 CI run |

## What changed

- **ci.yml (D-160):** new step `4 web e2e build` (`npm --prefix web run build:e2e`), no mode condition, between `4 web prettier` and `4 web vitest + coverage`. `CiWorkflowTests` pins its name, command, place and the absence of an `if:` line. The CI guide has a matching row.
- **zap.yml and the plan (D-161):** the token goes only through `ZAP_AUTH_HEADER_VALUE` with `-e ZAP_AUTH_HEADER_SITE=localhost`. The `ZAP_ACCESS_TOKEN` path is gone from the whole file. The requestor job writes only the User-Agent header, and the finished plan holds no `${` and no token.
- **zap-signin.mjs (D-161):** after the code verify it opens `GET /api/v1/profile` with the new token (shared TLS helper for POST and GET). Any status other than 200 exits 1 with a message naming the path and status, never the token.
- **Rulings:** D-160 and D-161 in 14-CONTEXT.md, next free number D-162. The `npm run verify` gap is on the after-release list in deferred-items.md (14 D-154). `web/scripts/verify.mjs` is unchanged.

## Test evidence (RED then GREEN)

**Task 1.**
- Dependency shown first: `scripts/pwa-build.test.ts` failed 11 of 11 ("graph.e2e.json is missing: run build:e2e first") on a fresh worktree.
- RED: `CiWorkflowTests` failed 3 of 39 (WebStageIsInTheFastPart, GateStepsFollowOpsOrder, plus the whole-order test; "A required gate step is missing from the gate job").
- GREEN: `CiWorkflowTests` 39 of 39 passed. `npm --prefix web run build:e2e` built, `graph.e2e.json` and `web/.e2e-dist/sw.js` exist, and `scripts/pwa-build.test.ts` passed 11 of 11.

**Task 2.**
- RED: `zap-requests.test.ts` had 2 failures (no sign-in header or variable per request; finished plan has no variable). `ZapWorkflowTests` failed 1 of 25 (site value must be `-e ZAP_AUTH_HEADER_SITE=localhost -v`).
- GREEN: `zap-requests.test.ts` 22 of 22. `ZapWorkflowTests` 25 of 25. `CiWorkflowTests` 39 of 39. `node web/scripts/zap-requests.mjs --print-count` printed 54.

**Task 3.**
- RED: `zap-signin.test.ts` 7 failed, 24 passed (order test, profile call test, four non-200 statuses, CLI exit test).
- GREEN: `zap-signin.test.ts` 31 of 31.

**Whole checks.**
- `dotnet test --project tests/Csps.ArchitectureTests`: 603 passed, 0 failed (SecurityChecklistDocTests included).
- `npm --prefix web run lint` (max-warnings 0), `typecheck` and `format:check`: no output of warnings, all passed. Prettier flagged `zap-requests.test.ts` once; fixed with `prettier --write`.
- `zap-requests`, `zap-signin` and `pwa-build` tests together: 3 files, 64 tests passed.
- `commit-lint.mjs` over origin/main..HEAD with PR_TITLE "feat(14): hardening and release readiness": exit 0 (370 subjects, 1 listed commit skipped).
- gitleaks on every staged change: no leaks. Long dash check on added lines: 0 each time.
- Done-criteria greps: build:e2e in ci.yml 1, in ci.md 1; `-e ZAP_AUTH_HEADER_SITE=localhost -v` in zap.yml 1; `AUTH_CHECK_PATH` in zap-signin.mjs 3; D-160/D-161 bullets 2; `next free number is **D-162**` 1 (the phrase occurs once); `261205-sj2` in deferred-items.md 1.

## actionlint

Not installed locally (`command -v actionlint` found nothing), so it was not run. The pinned actionlint in hygiene.yml checks ci.yml and zap.yml on the pull request.

## Deviations from Plan

**1. [Rule 3 - Blocking] web/node_modules was missing in this worktree.** The plan said it was installed. The orchestrator's rules allow `npm ci --prefix web --ignore-scripts` with no version change, so I ran it. No package was added or bumped.

**2. Co-author line.** The plan text asked for "Claude Opus 5.5". The session's attribution instruction names "Claude Sonnet 5.5", which is the model that did the work, so the four commits end with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.

**3. Plan commit ledger.** The write of the ledger file under the shared git directory was refused by the worktree guard, so `commits: 4` is measured from the known base `6092dd0e` with `git rev-list --count`.

**4. Order of doc edits.** The ci.md ZAP rows were edited with the Task 3 docs, before the Task 2 commit, but staged by path so they landed in the Task 3 docs commit as planned.

## Owner awareness (for the review list)

1. **`npm run verify` gap (logged under 14 D-154).** It never makes the e2e build that `pwa-build.test.ts` reads, so on a fresh clone it fails the same 11 tests, and with an old `web/.e2e-dist` it checks a stale build. Options: (a) recommended: add `build:e2e` to `verify.mjs` and make it wait for the e2e lock, so the local gate matches CI; (b) leave it, since developers run `npm run e2e` first.
2. **ZAP site value is now `localhost` without a port.** ZAP can name a host but not a port. The reach is the same in practice (no spider, no active scan, requests built only for https://localhost:7028, throwaway Manager on a throwaway database, 15 minute token). If the port limit is wanted back, the option is a ZAP replacer rule with a URL pattern, as a separate change.

## Post-push checks the orchestrator still owes

- The CI gate on PR #36: `4 web e2e build` passes, then `4 web vitest + coverage` passes with `pwa-build.test.ts` green.
- The ZAP job on PR #36: `sign in` passes its new profile check, and `signed-in zap scan` gets 200 on `/api/v1/profile`. If `sign in` fails with "does not open /api/v1/profile", the API refuses the token (a new finding with its status in the log).
- With the token working, the passive scan reads real staff API answers for the first time, so `signed-in triage` may report alerts that have no outcome in `rules.tsv`. Treat those as new findings for the owner (14 D-154), not part of this task.
- Not verified locally by design: no Docker on this machine, so the real ZAP run is proven only by CI.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or file access beyond the planned token path and profile check.

## Self-Check: PASSED

- Commits 763a6cc9, d62fcb02, 65eacb8f and dd5090d3 are on the branch.
- Changed files exist: ci.yml, ci.md, CiWorkflowTests.cs, ZapWorkflowTests.cs, zap.yml, ci-signed-in-plan.yaml, zap-requests.mjs and test, zap-signin.mjs and test, 14-CONTEXT.md, deferred-items.md.
