---
phase: 14-hardening-release-readiness
created: 2026-11-28T09:32:41-06:00
updated: 2026-11-28T09:32:41-06:00
reviewed: 2026-11-28T09:32:41-06:00
depth: standard
scope: wave 2 (plans 14-10, 14-12, 14-13, 14-14, 14-15, 14-16), diff base 965f9ec3
files_reviewed: 48
files_reviewed_list:
  - .github/workflows/weekly.yml
  - .github/workflows/zap.yml
  - .github/zap/ci-plan.yaml
  - .github/zap/rules.tsv
  - docs/audit-exceptions.json
  - docs/dependencies.json
  - docs/development.md
  - docs/license-exceptions.json
  - docs/operations/ci.md
  - docs/web/budgets.md
  - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
  - tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
  - tests/Csps.Server.IntegrationTests/Http/SpaHostTests.cs
  - tests/Csps.Testing/Fixtures/webroot/sw.js
  - tests/Csps.Testing/Fixtures/webroot/workbox-fixture.js
  - web/e2e/motion.spec.ts
  - web/e2e/reduced-motion.spec.ts
  - web/package.json
  - web/scripts/audit-policy.test.ts
  - web/scripts/budget.test.ts
  - web/scripts/budget.ts
  - web/scripts/pwa-build.test.ts
  - web/scripts/pwa-config.test.ts
  - web/scripts/pwa-config.ts
  - web/scripts/third-party-notices.mjs
  - web/scripts/third-party-notices.test.ts
  - web/scripts/zap-triage.mjs
  - web/scripts/zap-triage.test.ts
  - web/src/components/overlays/Modal.test.tsx
  - web/src/components/overlays/overlays.recipe.ts
  - web/src/hooks/useTransitionNavigate.test.ts
  - web/src/hooks/useTransitionNavigate.ts
  - web/src/layouts/AdminLayout.test.tsx
  - web/src/layouts/AdminLayout.tsx
  - web/src/layouts/AuthLayout.test.tsx
  - web/src/layouts/AuthLayout.tsx
  - web/src/modules/admin/pages/AcceptInvitePage.test.tsx
  - web/src/modules/admin/pages/AcceptInvitePage.tsx
  - web/src/modules/admin/pages/NewPasswordPage.test.tsx
  - web/src/modules/admin/pages/NewPasswordPage.tsx
  - web/src/modules/admin/pages/ResetPasswordPage.test.tsx
  - web/src/modules/admin/pages/ResetPasswordPage.tsx
  - web/src/modules/admin/pages/SignInPage.test.tsx
  - web/src/modules/admin/pages/SignInPage.tsx
  - web/src/modules/admin/pages/VerifyCodePage.test.tsx
  - web/src/modules/admin/pages/VerifyCodePage.tsx
  - web/src/test/motion-inventory.node.test.ts
  - web/vite.config.ts
findings:
  critical: 0
  warning: 2
  info: 6
  total: 8
status: issues_found
---

# Phase 14: Code Review Report (wave 2)

*Created: 2026-11-28T09:32:41-06:00 · Updated: 2026-11-28T09:32:41-06:00*

**Reviewed:** 2026-11-28
**Depth:** standard
**Files Reviewed:** 48
**Status:** issues_found

## Summary

Wave 2 added the CI ZAP scan, the staff service worker build, the page-fade navigate hook and its use in the sign-in pages, the reduced-motion audit, and the audit exception renewal. The files were read in full and the diff since 965f9ec3 was traced against the rulings D-42, D-45, D-47, D-48, D-91, D-100 and D-101. Nothing was run (the orchestrator is running the suite).

The security-sensitive focus items hold up:

- **zap.yml.** The workflow token is `permissions: {}` and the one job has `contents: read` only. No `secrets.` use anywhere, no `pull_request_target`, no `environment:`. Every `${{ }}` in a `run:` block is absent: expressions appear only in `env:`, `with:` and `if:`, and `job.status` reaches the script through an env var. The image is the D-45 digest, matching `docs/dependencies.json`. The plan has no active scan job, spider forms off, and only `https://localhost:7028` URLs. Every generated key and password is masked on the line after it is made and before it reaches `$GITHUB_ENV`. gitleaks 8.30.1 (hash checked before unpacking) scans the whole report folder, and the upload runs only when that step succeeded. The host is stopped by the PID this job wrote. A fork PR gets no secrets and a read-only token, and the cache scope is the PR's own.
- **Service worker.** The generated worker has one route (NetworkOnly navigations under `/admin`, shell as network-error fallback), `navigateFallback: null`, scope `/admin`, no `/api` text, and `/admin/app-shell` is served by the existing shell fallback with a 200 and no auth. Registration code is not in any chunk yet (plan 14-22), so no public chunk carries worker code today.
- **useTransitionNavigate.** Back/Forward (numeric delta), reduced motion and non-Chromium all pass through unchanged (D-48). The SiteHeader button is untouched (D-100). The AdminLayout session navigator and AuthLayout stay on plain `useNavigate` (D-101). `safeReturnUrl` is unchanged and still wraps every `returnUrl` use.
- **audit-exceptions.json.** Dates and `reviewBy` are 30 days apart, the reasons name 14 D-47, and the second glob copy (workbox-build, glob 11.1.0) is stated.

Two warnings and six info items follow. No critical issues.

## Warnings

### WR-01: NewPasswordRoute re-runs its ticket check when the reduced-motion setting changes, and its load-time redirect fades

**File:** `web/src/modules/admin/pages/NewPasswordPage.tsx:101-132`
**Issue:** `navigate` now comes from `useTransitionNavigate`, whose identity changes whenever `usePrefersReducedMotion()` flips (the hook's `useCallback` lists `reduce`). The check effect at line 110 lists `navigate` in its dependencies (line 132). So a change of the device or devtools reduced-motion setting while this page is open aborts the in-flight request and sends `checkSetNewPassword` again. Failure scenario: the person has typed a new password, the OS setting flips (or a media-query emulation toggles), the effect re-runs, the ticket check now returns 401 (it was used or expired meanwhile), and the page redirects to sign-in and drops what was typed. It also breaks the "one request per attempt" assumption of the "Try Again" counter.

Separately, the redirect at line 123 happens on page load with no action from the person (the pending sign-in is missing, "this page was opened directly"). D-101 says redirects that happen on their own change the page instantly, and fades are only for moves the person starts. This one fades in Chromium.

**Fix:** Use plain `useNavigate` for the load-time check effect only. That removes the media-query dependency from the effect and matches D-101:

```tsx
import { useNavigate, useSearchParams } from 'react-router';
// in NewPasswordRoute:
const navigate = useNavigate(); // check-effect redirect: no fade (14 D-101)
```

`NewPasswordFormState` keeps `useTransitionNavigate` (its navigations follow a submit the person made). Add a test that the check runs once when `matchMedia` fires a `change` event.

### WR-02: the public-chunk ban on worker code has never been shown to fire against a real module id

**File:** `web/scripts/budget.ts:204-212, 233`
**Issue:** The rule matches ids that start with `/@vite-plugin-pwa/virtual:pwa-register` or `virtual:pwa-register`, and `node_modules/workbox-window/`. The plugin's resolve prefix is not guaranteed to be what Rolldown reports (many Rollup-family builds report virtual ids with a leading NUL character, which `startsWith` would miss). No source file imports the register module yet, so neither the unit tests (which feed hand-written ids) nor the build prove the rule works. A guard that cannot be shown to fail is a false assurance for D-12 ("no public chunk gets worker code"), and plan 14-22 is the first time a real id appears. The 14-13 summary records this as a follow-up for 14-22, but nothing enforces it.

**Fix:** Make the match tolerant now and keep the follow-up:

```ts
const isWorkerPageModule = (id: string): boolean =>
  WORKER_PAGE_MODULE_PREFIXES.some((prefix) => id.replace(/^\0/, '').startsWith(prefix));
```

Use it in both the forbidden-list check and the message choice. In plan 14-22, add a budget test that builds a public chunk graph from a real build output (or a fixture taken from one) with the register module imported, and confirm it fails.

## Info

### IN-01: the fork pull request trigger runs PR-controlled code (including the ZAP plan) on a runner

**File:** `.github/workflows/zap.yml:8-16`
**Issue:** `pull_request` with a path filter is safe for secrets and writes (confirmed above). It still runs the PR's own `zap.yml` and `.github/zap/ci-plan.yaml`. A fork PR that edits the plan could aim the scanner (host network) at a third-party address from GitHub's runner. GitHub's default holds the first run of a first-time contributor for approval, but the repository setting is what protects this, and nothing in the repo records it.
**Fix:** In `docs/operations/ci.md`, state that "Require approval for all outside collaborators" must stay on for fork PRs (and check it in the repository settings). No code change.

### IN-02: the concurrency group can silently drop a queued by-hand run

**File:** `.github/workflows/zap.yml:22-24`
**Issue:** For runs that are not pull requests the group is `zap-<workflow>-<sha>` with `cancel-in-progress: false`. GitHub keeps only one pending run per group, so with one run active, a second queued run is cancelled when a third arrives. Scenario: the scheduled run is active, the owner starts one by hand, then starts another. The middle run disappears with no message, and the doc says by-hand runs are never cancelled (`docs/operations/ci.md` ZAP section).
**Fix:** Use `${{ github.event.pull_request.number || github.run_id }}` for non-PR runs so they never share a group, or change the doc sentence to say a third queued run replaces the second.

### IN-03: the Orders search check is case sensitive

**File:** `web/src/layouts/AdminLayout.tsx:194, 251`
**Issue:** `onOrders` compares `pathname` to `/admin/orders` exactly, but React Router matches paths case-insensitively. On `/admin/Orders` the header search is a same-page URL change that gets `viewTransition: true`, which the comment says it must not. Low impact: it only needs a hand-typed URL.
**Fix:** Compare `pathname.replace(/\/+$/, '').toLowerCase()`.

### IN-04: the motion audit has blind spots that its test names do not admit

**File:** `web/src/test/motion-inventory.node.test.ts:41, 56, 60-69`
**Issue:** `animationTokens` needs `animate-` followed by `[\w-]+`, so an arbitrary value such as `animate-[spin_1s_linear_infinite]` is never reported. Class strings built from a template placeholder (`` `animate-${name}` ``) and animations written in plain CSS (`animation:` in a `.css` file) are not scanned either (only `app.css` keyframes exist today, and the base.css rule covers transitions only). The describe title says "every motion in web/src stops under reduced motion".
**Fix:** Also match `animate-\[` tokens, add a case that fails on a `${` inside an `animate-` string, and add a `.css` scan that reports `animation:` outside a `motion-reduce` block. Or narrow the test title to what it checks.

### IN-05: audit exception reasons use an unqualified "D-45" that collides with 14 D-45

**File:** `docs/audit-exceptions.json:7, 15`
**Issue:** The reasons say "Extended 30 days by owner ruling D-45 (2026-11-11)" (a Phase 11 ruling) and "Renewed by owner ruling 14 D-47". In Phase 14, `14 D-45` is the ZAP image approval. A reader (or the policy test, which only needs `\bD-\d+\b`) cannot tell which D-45 is meant. The 14 D-47 renewal text itself is accurate.
**Fix:** Write "11 D-45" for the first extension.

### IN-06: budget doc and ZAP rules file leave things the owner should know

**File:** `docs/web/budgets.md:251-276`, `.github/zap/rules.tsv:4`
**Issue:** (a) Privacy has 0.04 KB of room left, down from 0.10 KB (149.90 KB in 14-13, 149.94 in D-100, 149.96 now) although the doc says no figure moved. Any later public change, even a few bytes, fails the budget build. (b) Commit 09c7f521 removed the "Cookie bar (removed in Phase 12.1)" section that `14-REVIEW-PACK.md` line 602 cites by name, so that pointer now leads nowhere. (c) `rules.tsv` has only the header row, and `zap-triage.mjs` fails any alert without a row. The pull request that adds `zap.yml` will therefore show a red ZAP check by design until plan 14-27 fills the file; the doc says so, but the owner should expect it.
**Fix:** (a) Find where the extra 0.06 KB came from before the next public change, or plan the 0.3 KB room D-100 asks for. (b) Update the review-pack row to say the section was removed. (c) None needed; mention it in the PR description.

---

_Reviewed: 2026-11-28T09:32:41-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
