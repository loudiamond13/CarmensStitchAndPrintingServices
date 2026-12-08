---
created: 2026-12-07T06:05:00-06:00
updated: 2026-12-07T06:20:00-06:00
phase: quick-261207-7ss
plan: 01
subsystem: e2e
tags: [playwright, ci, service-worker, fonts]
status: complete
requirements: [QUAL-04, PERF-06, OPS-02]
key-files:
  created: [web/scripts/playwright-projects.test.ts]
  modified:
    - web/playwright.config.ts
    - web/e2e/pwa.spec.ts
    - web/e2e/helpers.ts
    - web/e2e/visitor-stats.spec.ts
    - web/scripts/sweep-helpers.test.ts
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
    - .github/workflows/ci.yml
    - .github/workflows/weekly.yml
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
    - docs/web/e2e.md
    - docs/operations/ci.md
actuals:
  tasks: 3
  commits: 3
plan_head_before: 6294e3f0f90448ba952e1dc81548c29323fb9eff
plan_head_after: 301bd648c8291706ec46caa70bdbf3642384ad5e
---

# Quick 261207-7ss: the 31 PR #36 Playwright failures (D-162, D-163) Summary

The worker spec now runs in its own Chromium project started with `--ignore-certificate-errors`, and the visitor stats font settle no longer fails on a refused local-only face. Both are fixed in tests and config only; `web/src` is unchanged.

## Commits

| Task | Commit | Subject |
|---|---|---|
| 1 | 7efd606b | fix(quick-261207-7ss): run the worker spec in its own Chromium project |
| 2 | 4b5294c4 | fix(quick-261207-7ss): settle fonts without failing on a missing local face |
| 3 | 301bd648 | docs(14): rulings D-162 and D-163 for the third PR #36 CI run |

## RED then GREEN (quoted)

- Guard file (loaded the config directly under vitest, no child process needed). RED: `scripts/playwright-projects.test.ts (5 tests | 4 failed)`, e.g. `expected [] to deeply equal [ 'chromium-service-worker' ]` and `chromium must leave pwa.spec.ts out`. GREEN: `Tests 5 passed (5)`.
- `CiWorkflowTests.E2eUsesChromiumAndPhone` RED: `should contain "npm --prefix web run e2e -- --project chromium --project pixel --project chromium-service-worker"` (39 total, 1 failed). GREEN: `total: 39 failed: 0 succeeded: 39`.
- `LOAD_EVERY_FONT_FACE` RED (fail-fast version): `scripts/sweep-helpers.test.ts (22 tests | 1 failed)`, `promise rejected "DOMException ... NetworkError: A network error occurred."`. GREEN with Promise.allSettled: both files `Tests 27 passed (27)`.
- Whole architecture project: `total: 603 failed: 0 succeeded: 603`.
- commit-lint over origin/main..HEAD (PR title "feat(14): hardening and release readiness"): "the PR title and 375 commit subjects follow Conventional Commits, 1 listed commit skipped", exit 0.
- Baseline greps: `--ignore-certificate-errors` in config 1; the new ci.yml command 1; `export const LOAD_EVERY_FONT_FACE` 1; `Promise.allSettled` 1; `LOAD_EVERY_FONT_FACE` in visitor-stats 2; fail-fast `Promise.all(Array.from(document.fonts` in web/e2e 0; D-162/D-163 bullets 2; `next free number is **D-164**` 1; `**D-162**` as next free 0; `chromium-service-worker` in e2e.md 4 and ci.md 3; `eight projects` in ci.md 3; weekly.yml `all eight Playwright projects` 1.
- `npx playwright test --list --project chromium-service-worker`: `Total: 17 tests in 1 file`, all `[chromium-service-worker] pwa.spec.ts`; `--list --project chromium` shows 0 pwa.spec lines.

## Local e2e: run by the orchestrator after the merge

After the merge, the orchestrator ran both specs in its own checkout (which has the full `web/node_modules`), after a clean preflight: `npm --prefix web run e2e -- --project chromium-service-worker` gave `17 passed (1.2m)`, and `npm --prefix web run e2e -- --grep @visitor-stats --project chromium --project pixel` gave `18 passed (46.9s)`. This machine trusts the dev certificate and has Arial, so this shows no regression only; the next PR #36 CI run proves both fixes.

## Local e2e in the executor worktree: NOT run (reason)

`npm run e2e` seeded CSPS_E2E and then failed at the e2e build: `Could not resolve 'vite-plugin-pwa' in vite.config.ts` (`e2e: build failed with exit code 1`). The git worktree has no `web/node_modules`, and the main checkout's `web/node_modules` (the only copy on this machine) lacks `vite-plugin-pwa` (package.json pins 2.0.0). Per the plan no package was installed. So neither `--project chromium-service-worker` (17 tests) nor `--grep @visitor-stats --project chromium --project pixel` (18 tests) ran. Both fixes are proven only by the next PR #36 CI run, as the plan said for the certificate and font parts anyway.

How the unit tests ran without the missing package: I linked the main checkout's `web/node_modules` into the worktree with a directory junction (no install, no change to it), and used a temporary minimal vitest config (`web/vitest.tmp.config.ts`, node environment, `scripts/**/*.test.ts` only) because the real `vitest.config.ts` imports `vite-plugin-pwa`. The temporary config was deleted and the junction removed (target intact, 384 entries still there). Neither was committed.

## Other checks

- typecheck: `npm run typecheck` fails only on `vite-plugin-pwa` and `virtual:pwa-register` errors (missing package, in files this plan does not touch: `useAppUpdate.ts`, `pwa-config*.ts`, `vite.config.ts`). Filtering those out, `tsc -p tsconfig.app.json` and `tsconfig.node.json` report nothing, and `tsconfig.reference.json` is clean.
- lint: `eslint` on every touched web file exits 0, zero warnings (one `restrict-template-expressions` error in my new test was fixed first).
- format: `prettier --check e2e scripts playwright.config.ts` passes. The three markdown/yaml files were not prettier-checked (docs are not in prettier's remit here beyond what the architecture tests read).
- actionlint: not installed (`command -v actionlint` empty). hygiene.yml's pinned actionlint checks ci.yml and weekly.yml on the pull request.
- gitleaks on each staged change: no leaks. Long-dash check on each staged diff: 0.

## Deviations from Plan

1. **[Rule 3 - environment]** No `web/node_modules` in the worktree and the shared one lacks `vite-plugin-pwa`; handled as described above, local e2e not run.
2. **Trailer:** commits end with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>` (the model that wrote them, per the session's attribution rule), not the `Claude Opus 5.5` line the plan and owner_rules named. If the owner wants the Opus line, reword the three commits before pushing.
3. The local ledger file `gsd-plan-head-before-*` was not written (a git command was refused by the sandbox); `plan_head_before` is the worktree base 6294e3f0 and `git rev-list --count` over it printed 3.

No other deviations. No package changed. Nothing pushed.

## Owner awareness

Anyone who ran the worker tests with `--grep @pwa --project chromium` must now use `--project chromium-service-worker`; the plain `chromium` project finds no @pwa test.

## Owed after the push (orchestrator)

On PR #36, watch the `5 playwright` step: expect the 17 @pwa tests to pass under [chromium-service-worker], none under [chromium], and @visitor-stats to pass in chromium and pixel. Also `hygiene` (actionlint) on ci.yml and weekly.yml. If `vite-plugin-pwa` is truly absent from the main checkout's install, run the project's own `npm ci` there (the owner's call) before any local e2e.

## Known Stubs

None.

## Self-Check: PASSED

Commits 7efd606b, 4b5294c4 and 301bd648 are in the branch history; `web/scripts/playwright-projects.test.ts` exists.
