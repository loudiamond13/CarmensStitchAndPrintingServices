---
created: 2026-12-05T16:50:00-06:00
updated: 2026-12-05T16:50:00-06:00
phase: quick-261205-liu
plan: 01
subsystem: ci
tags: [ci, npm-audit, commit-lint, zap]
status: complete
requirements: [OPS-03, OPS-01, SEC-05]
key-files:
  modified:
    - web/package-lock.json
    - web/.npmrc
    - docs/audit-exceptions.json
    - docs/operations/security-checklist.md
    - docs/dependencies.md
    - web/scripts/commit-lint.mjs
    - web/scripts/commit-lint.test.ts
    - docs/operations/ci.md
    - tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
    - .github/workflows/zap.yml
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
actuals:
  tokens: 40000
  tasks: 3
  commits: 4
plan_head_before: 74b3313e1ce56d4e6d6a379b010a274e31aad578
plan_head_after: d3c66bc244bd6b2274adaf32aa0c16015868b941
---

# Quick 261205-liu: Fix the four PR #36 CI failures Summary

*Created: 2026-12-05T16:50:00-06:00 · Updated: 2026-12-05T16:50:00-06:00*

Four PR #36 CI failures fixed as the owner ruled (D-156 to D-159): a locked restore before the ZAP migration, cross-spawn 7.1.2 in the lock file only, the glob GHSA-c6wh-w8c3-cv3g acceptance, and commit-lint skipping one commit by its full id.

## Commits

| Task | Commit | Message |
| ---- | ------ | ------- |
| 1 | 892e2c1e | fix(quick-261205-liu): move cross-spawn to 7.1.2 and accept glob GHSA-c6wh-w8c3-cv3g |
| 2 | 540a1004 | fix(quick-261205-liu): let commit-lint skip the one owner-listed commit |
| 3 | 751aae70 | ci(quick-261205-liu): restore the solution before the ZAP migration |
| 3 | d3c66bc2 | docs(14): rulings D-156 to D-159 for the PR #36 CI fixes |

## Evidence (RED then GREEN)

**Task 1 (D-157, D-158)**
- RED 1: `npm --prefix web run audit:check` printed `cross-spawn: GHSA-w3gc-668g-rf8f (high) ... Not accepted` and `glob: GHSA-c6wh-w8c3-cv3g (moderate) ... Not accepted`.
- Lock bump: `npm --prefix web update cross-spawn --ignore-scripts` changed only the version, resolved and integrity lines of `node_modules/cross-spawn` (3 lines). `package.json` untouched. `npm ls cross-spawn` showed 7.1.2 under eslint, deduped under foreground-child, and no 7.1.0. I did not run the gate between the bump and the exception, so the "only glob left" intermediate state was not quoted.
- Glob copies: 11.1.0 (vite-plugin-pwa, workbox-build) and 13.0.6 (license-checker-rseidelsohn through arborist and package-json); none in `tools/openapi-gen`. These match the plan, so the exception text is unchanged.
- RED 2: `SecurityChecklistDocTests.TheDependencyRowNamesEachAuditExceptionAndItsReviewDate` failed: `should contain "GHSA-c6wh-w8c3-cv3g"`.
- GREEN: `npm --prefix web run audit:check` printed `npm audit gate: no unaccepted advisories.`; `audit-policy.test.ts` 17 passed; `SecurityChecklistDocTests` 30 of 30 passed; `notices:check` printed `THIRD-PARTY-NOTICES.txt is up to date (34 packages).`
- `license:check` could not run in this worktree: `tools/openapi-gen` has no installed `node_modules` here (only `npm ci --prefix web` was allowed), so the gate threw "No packages found in this path". As a substitute, `license-checker-rseidelsohn` run on `web/` reported cross-spawn@7.1.2 as MIT, and the production tree summary is MIT, OFL-1.1, Apache-2.0, BSD-3-Clause and ISC only. The full `license:check` should be confirmed by the CI run.

**Task 2 (D-159)**
- RED: `commit-lint.test.ts` 7 failed, 33 passed (the changed git args, the changed fixtures, and the new LISTED_COMMITS tests).
- GREEN: 40 of 40 passed. With `audit-policy.test.ts` together, 57 of 57 passed.
- Real range check, `origin/main` (d40ec3f2) to HEAD with the PR title, exit 0: `commit-lint: skipped listed commit d1bbe4ae "wip(14-26): ..." ... commit-lint: the PR title and 361 commit subjects follow Conventional Commits, 1 listed commit skipped.`
- `npm --prefix web run lint` exit 0 (`eslint . --max-warnings 0`), `typecheck` clean, `format:check` "All matched files use Prettier code style!" (after one Prettier rewrite of commit-lint.mjs).

**Task 3 (D-156)**
- RED: `ZapWorkflowTests.TheDatabaseIsCspsZapOnTheLoopbackContainerAndNeverMigratedAtStartup` failed: `migrate should contain "dotnet restore Csps.slnx --locked-mode"`.
- GREEN: `ZapWorkflowTests` 25 of 25, `CiWorkflowTests` 39 of 39, whole `Csps.ArchitectureTests` 603 of 603 passed (no database needed).
- `dotnet restore Csps.slnx --locked-mode` ran locally and restored all projects.
- actionlint: not installed locally; hygiene.yml's pinned actionlint checks zap.yml on the pull request.
- 14-CONTEXT.md: 4 bullets `D-156` to `D-159`, `the next free number is **D-160**` once, and one "the next free number is" in the file.
- Final: `git status --short` clean, `audit:check` still green, and the commit-lint range check over all four new commits exits 0.

## Deviations from Plan

None in behavior. Two notes:
- The commit trailer is `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`, as the task instructions required, although the session runtime is Sonnet 5.5.
- `license:check` could not run locally (see above).

## Known Stubs

None.

## Post-push check the orchestrator still owes

- The ZAP job on PR #36 must run green: it proves the real `dotnet ef database update` against SQL after the new restore. If a later ZAP step fails, it is a new finding, not part of this plan.
- Confirm `license:check` passes in CI.
- hygiene.yml runs the pinned actionlint on `zap.yml` and commit-lint on the full range.

## Self-Check: PASSED

All four commits exist (`git log 74b3313e..HEAD`), the edited files are present, and no files remain modified or staged.
