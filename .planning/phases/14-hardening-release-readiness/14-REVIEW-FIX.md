---
phase: 14-hardening-release-readiness
created: 2026-11-28T10:18:30-06:00
updated: 2026-11-28T10:18:30-06:00
fixed_at: 2026-11-28T10:18:30-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
findings_in_scope: 9
fixed: 9
skipped: 0
status: all_fixed
---

# Phase 14: Code Review Fix Report (wave 2)

*Created: 2026-11-28T10:18:30-06:00 · Updated: 2026-11-28T10:18:30-06:00*

**Fixed at:** 2026-11-28
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md`
**Iteration:** 1 (wave 2; this file replaces the wave 1 report, which is in git history)

**Summary:**
- Findings in scope: 9 (WR-01, WR-02, IN-01 to IN-06, and G-01 from the wave 2 gate)
- Fixed: 9
- Skipped: 0

Work ran inside the phase worktree on `gsd/phase-14-hardening-release-readiness`, with no extra worktree. Tests ran in the same tree. Each fix is one commit, with gitleaks run on the staged change first (no leaks). No GitHub setting, package or limit was changed.

## Fixed Issues

### WR-01: NewPasswordRoute re-ran its ticket check when the reduced-motion setting changed, and its load-time redirect faded

**Files modified:** `web/src/modules/admin/pages/NewPasswordPage.tsx`, `web/src/modules/admin/pages/NewPasswordPage.test.tsx`
**Commit:** d18287ff
**Applied fix:** The check effect in `NewPasswordRoute` now uses plain `useNavigate`, so a change of the reduced-motion setting cannot re-run it, and the load-time 401 redirect changes the page at once (14 D-101). `NewPasswordFormState` keeps `useTransitionNavigate`, because its moves follow a submit the person made.
**Tests (written first, both red):** (1) the old "asks for a page fade on the move back to sign-in" case was turned into "moves to sign-in at once, with no page fade" (red: the call carried `viewTransition: true`). (2) New case "checks the sign-in once, even when the device reduced-motion setting changes while the check is running" (red: two requests, `['1','1']`). After the fix, 17 of 17 pass in the file. ESLint, Prettier and `tsc -p tsconfig.app.json` are clean.
**Status:** fixed: requires human verification (it is a behaviour and logic fix; the tests cover it, a look at the sign-in flow in a browser would confirm it).

### WR-02: the public-chunk ban on worker code was never shown to fire against a real module id

**Files modified:** `web/scripts/budget.ts`, `web/scripts/budget.test.ts`
**Commit:** c78184fc
**Applied fix:** The forbidden-prefix check and the worker-message choice now strip one leading NUL character from the module id before matching. The reported text still shows the id as the build gave it. Two NUL-prefixed ids were added to the worker cases (red: 4 failures, green: 126 of 126 pass).
**Not done here, by design:** the real-build proof (a budget test built from a real build output with the register module imported, shown to fail) is plan 14-22's job. It is the first plan that imports the register module. This fix makes the match tolerant now; it does not prove the real id. Keep that follow-up open.

### IN-01: the fork pull request trigger runs PR-controlled code on a runner

**Files modified:** `docs/operations/ci.md`
**Commit:** 640890c2
**Applied fix:** The ZAP section now says a fork pull request runs the fork's own `zap.yml` and plan, gets no secrets and a read-only token, and that the repository setting "Require approval for all outside collaborators" must stay on and be checked after any settings change. No GitHub setting was touched. The Zap, Maintenance and CI doc tests pass.

### IN-02: the concurrency group could silently drop a queued by-hand run

**Files modified:** `.github/workflows/zap.yml`, `docs/operations/ci.md`, `tests/Csps.ArchitectureTests/ZapWorkflowTests.cs`
**Commit:** b4d0c155
**Applied fix:** The group is now `zap-${{ github.workflow }}-${{ github.event.pull_request.number || github.run_id }}`, so a by-hand or weekly run never shares a group. The `ci.md` concurrency sentence now says each such run has its own group (the run id), so it stays true. `ZapWorkflowTests` did not pin the group, so a new test `OnlyAPullRequestSharesAConcurrencyGroup` does (red first, then green). `ZapWorkflowTests` and `CiWorkflowTests` pass.

### IN-03: the Orders search check was case sensitive

**Files modified:** `web/src/layouts/AdminLayout.tsx`, `web/src/layouts/AdminLayout.test.tsx`
**Commit:** ef03cf5a
**Applied fix:** `onOrders` compares the path, with trailing slashes removed, in lower case. Two cases (`/admin/Orders`, `/admin/ORDERS/`) were added (red first, both failed; the whole file then passes, 77 of 77).

### IN-04: the motion audit had blind spots

**Files modified:** `web/src/test/motion-inventory.node.test.ts`
**Commit:** f81bdb95
**Applied fix:** The class scan now reports `animate-[...]` arbitrary values, `[animation:...]` arbitrary properties and `animate-${...}` template placeholders that lack a `motion-reduce:` partner. A new `scanCss` reads every `.css` file in `web/src` and reports an `animation:` or `animation-name:` declaration that is neither `none` nor inside a `prefers-reduced-motion: no-preference` block (comments and `--animate-*` theme tokens are ignored). Five new cases were red first; all 21 now pass.
**Real gaps found:** none. The run over the real source is clean, so no `motion-reduce:` partner had to be added. Only `animate-csp-*` theme tokens exist in `app.css`, and `base.css` has transitions only.

### IN-05: audit exception reasons used an unqualified "D-45"

**Files modified:** `docs/audit-exceptions.json`, `web/scripts/audit-policy.test.ts`
**Commit:** c70de6be
**Applied fix:** Both reasons now say "owner ruling 11 D-45". A new policy test requires a phase number before every ruling number in a reason (red first). The existing "names a ruling" test stays green (17 of 17). `npm --prefix web run audit:check` passes: the two advisories are accepted, "no unaccepted advisories".

### IN-06: budget doc and ZAP rules file

**Files modified:** `docs/web/budgets.md`, `.planning/phases/14-hardening-release-readiness/14-REVIEW-PACK.md`
**Commit:** 9a8c126a
**Applied fix:**
- (a) The budget limit is unchanged. The section "Current figures after the reduced-motion audit" is now "Current figures after the wave 2 review fixes" and states the measured numbers. `npm --prefix web run build:budget` was run twice with identical results. **Privacy row: 149.95 KB of 150 KB, 0.05 KB left** (the old doc said 149.96 and "no figure moved"). It also explains that the Privacy row moved by hundredths during the wave (149.90 in 14-13, 149.93 to 149.96 in 14-15 and 14-16) and that an admin-only edit can nudge it by 0.01 KB, because the public entry holds the lazy chunk file names. The other rows were refreshed too (Home 147.40, Contact 149.10, Admin JS 227.21, Quote form 44.46, CSS 20.55).
- (b) The review pack row for STATE L1051 now points at commit `09c7f521` and git history instead of the deleted "Cookie bar" section. Only that row and the file's `updated` value changed.
- (c) `rules.tsv` stays header-only until plan 14-27: recorded, no change.

### G-01: showcase lazy-chunk test fails under full-suite load

**Files modified:** `web/src/modules/admin/pages/ComponentShowcasePage.lazy.test.tsx`
**Commit:** 2e892af9
**Applied fix:** The three lazy-chunk cases (Phase 10, 11, 13) now wait up to 15 seconds (`{ timeout: 15_000 }`) for their demo element, as other lazy-chunk tests in the repo do (the test itself has 20 s). The assertions are the same: the same test ids and the same load counts. Nothing is skipped or loosened.
**Honest note on RED:** a load flake cannot be shown red on demand. I tried: the whole `src/modules/admin/pages` folder (30 files, 1304 tests) passed before the change, and the flake did not show. It only appeared in the full-suite runs, twice (14-16 and the wave 2 gate). The evidence after the fix is the file alone (3 of 3 pass) and the whole folder (30 files, 1304 of 1304 pass). The proof that the flake is gone needs the next full-suite run at the gate; if it shows again, the cause is something other than the wait, and it needs a look.
**Status:** fixed: requires human verification (load-dependent, see above).

## Skipped Issues

None.

## Checks and where they ran

All checks ran in the phase worktree (`C:/Work/CarmensStitchAndPrintingServices/.claude/worktrees/p14`), not the main checkout, after the preflight showed the ports free and no other project busy.

- Vitest, focused files only: `NewPasswordPage.test.tsx` (17), `budget.test.ts` (126), `AdminLayout.test.tsx` (77), `motion-inventory.node.test.ts` (21), `audit-policy.test.ts` (17), the `src/modules/admin/pages` folder (30 files, 1304).
- .NET: `ZapWorkflowTests`, `CiWorkflowTests` and `MaintenanceWorkflowTests` pass. The full architecture suite was not run.
- `tsc -p tsconfig.app.json` and `tsc -p tsconfig.node.json` clean after all fixes. ESLint and Prettier clean on every web file touched. `docs/web/budgets.md` fails `prettier --check` on its own, which is outside the web format gate (`prettier --check .` runs inside `web`) and was not changed by this pass.
- The full suite was not run, as instructed.

## For the owner

- **IN-01:** the repository setting "Require approval for all outside collaborators" (Settings, Actions, General, Fork pull request workflows) must stay on. I changed no GitHub setting. Please check it is on.
- **Public JS budget:** Privacy has 0.05 KB left (149.95 of 150). Plan the 0.3 KB room D-100 asks for before any later public change.
- **WR-02:** the real-build proof is still open for plan 14-22.
- **IN-06 (c):** `.github/zap/rules.tsv` has only its header, so the first ZAP check on the pull request shows red by design until plan 14-27. Worth a line in the PR description.
- **Related stale pointer, not changed:** row STATE L1074 of the review pack (line 603) still cites `budgets.md` "The speed reader is gone", which commit `09c7f521` also removed. I changed only the row I was asked to; the same fix (point at the commit) would apply.

---

_Fixed: 2026-11-28T10:18:30-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
