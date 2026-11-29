---
phase: 14-hardening-release-readiness
created: 2026-11-29T09:18:52-06:00
updated: 2026-11-29T09:18:52-06:00
fixed_at: 2026-11-29T09:18:52-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
findings_in_scope: 13
fixed: 12
skipped: 0
accepted_by_owner: 1
status: partial
---

# Phase 14: Code Review Fix Report (wave 3)

*Created: 2026-11-29T09:18:52-06:00 · Updated: 2026-11-29T09:18:52-06:00*

**Fixed at:** 2026-11-29
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md`
**Iteration:** 1 (wave 3; this file replaces the wave 2 report, which is in git history at commit 93086cf3)

**Summary:**
- Items in scope: 13 (WR-01 to WR-03, IN-01 to IN-08, and the owner-ruled builds G-02 and G-03)
- Fixed: 12
- Accepted by owner: 1 (IN-03, D-108)
- Skipped: 0
- Every item has an outcome. The status says `partial` only because IN-03 is an accepted item, not a fix. One side point of IN-06 is deferred to the owner (see "Deferred").

Work ran inside the phase worktree on `gsd/phase-14-hardening-release-readiness`, with no extra worktree. Each fix is one commit, with gitleaks run on the staged change first (no leaks each time). No GitHub setting, package or limit value was changed.

## Outcomes

| Item | Outcome | Commit |
|---|---|---|
| WR-01 | fixed | 664fdc97 |
| WR-02 | fixed (D-107): requires human verification | 4d13e480 |
| WR-03 | fixed: requires human verification (first CI run) | 4fc8bc8d |
| IN-01 | fixed | f9ed1297 |
| IN-02 | fixed (docs and a test, serialization kept) | b39ea4aa |
| IN-03 | accepted by owner, D-108: D-102 stays; local loopback runs of CSPS_Zap must remain possible | none |
| IN-04 | fixed | ed562284 |
| IN-05 | fixed (docs-level, the honest answer) | 3a2cf529 |
| IN-06 | fixed; the "retry sooner after a failed check" side point is deferred to the owner | d6992aa6 |
| IN-07 | fixed | b3debcd5 |
| IN-08 | fixed | 28f9a7e0 |
| G-02 | fixed (D-104) | 3ac81a19 |
| G-03 | fixed (D-105): requires human verification | 19c3ec38 |

## Fixed Issues

### WR-01: the live audit tools disagreed on what a valid address is

**Files modified:** `web/scripts/live-checks.mjs`, `web/scripts/live-checks.test.ts`, `.github/workflows/live-audit.yml`, `tests/Csps.ArchitectureTests/LiveAuditWorkflowTests.cs`, `docs/operations/ci.md`
**Commit:** 664fdc97
**Applied fix:** `parseOrigin` now accepts `SITE_ORIGIN` only when the raw value is already exactly its own https origin. A trailing slash, upper case, `:443`, spaces and `https:host` are refused, so the first step stops with the existing message. Lighthouse uses the same function. The ZAP step's loose `case "$SITE_ORIGIN" in https:*)` (which let `https:evil` through) is replaced by `node web/scripts/live-checks.mjs --check-origin --origin "$SITE_ORIGIN"` before `docker run`, so one rule covers checks, Lighthouse, ZAP and triage. A new `--check-origin` flag checks the address and sends no request.
**Tests (red first):** 6 Vitest cases failed (the five new refused forms and the `--check-origin` case), then passed (53 of 53 with `lighthouse-live.test.ts`). `LiveAuditWorkflowTests` was red on the missing check line, then 16 of 16 passed.

### WR-02: msdeploy got `-allowUntrusted` whenever the pin passed (14 D-107)

**Files modified:** `web/scripts/deploy.mjs`, `web/scripts/deploy.test.ts`, `.github/workflows/deploy.yml`, `tests/Csps.ArchitectureTests/DeployWorkflowTests.cs`, `docs/operations/deploy.md`, `docs/operations/ci.md`
**Commit:** 4d13e480
**Applied fix:** A passing pin no longer turns on `-allowUntrusted`, so msdeploy checks the host certificate itself on the connections that carry the password. The opt-in follows the script's existing option style: a new Deploy workflow input `allow_untrusted_certificate` (boolean, default false), passed as `INPUT_ALLOW_UNTRUSTED_CERTIFICATE` and read with `=== 'true'`, like `dry_run` and `probe_rewrite`. With it on, every msdeploy call of that run gets `-allowUntrusted` and the log shows `::warning::allow_untrusted_certificate is on for this run: msdeploy skips its own certificate check (-allowUntrusted). Only the pinned check protected the connection. Leave it off for the next deploy (14 D-107).` The opt-in is refused, before the host is touched, when `WEBDEPLOY_CERT_SHA256` is not set, so the skip always comes with the pin, as it did before.
**Tests (red first):** 3 deploy cases failed, then 124 of 124 passed: the default leaves `-allowUntrusted` out after a matching pin; the opt-in adds it to every msdeploy call with the warning line; the opt-in without a pin is refused. `DeployWorkflowTests` was red on the missing input and env line, then green.
**Docs:** `deploy.md` replaces "What the certificate pin still does not do" with "Web Deploy checks the certificate too (14 D-107)" and "The one-run opt-out", with the `gh workflow run` line. `ci.md` lists the input. `docs/web/release-gates.md` never described the skip (no mention of `-allowUntrusted`, the pin or port 8172), so it needed no change.
**Status:** fixed: requires human verification. If Windows does not trust the host's certificate, the next deploy now stops where it used to pass. Run a dry-run deploy before the next real one. If Web Deploy rejects the certificate, use `allow_untrusted_certificate` for that one run and ask the host to fix the certificate.

### WR-03: the signed-in scan relied only on ZAP reading `ZAP_AUTH_HEADER_VALUE`

**Files modified:** `web/scripts/zap-requests.mjs`, `web/scripts/zap-requests.test.ts`, `.github/workflows/zap.yml`, `.github/zap/ci-signed-in-plan.yaml`, `tests/Csps.ArchitectureTests/ZapWorkflowTests.cs`, `docs/operations/ci.md`
**Commit:** 4fc8bc8d
**Applied fix:** Every request in the generated plan now also has `"Authorization: Bearer ${ZAP_ACCESS_TOKEN}"`, which ZAP fills in from its own environment when it reads the plan. The ZAP header variables stay too, so either way signs the scanner in. If ZAP sets the header from its variable, it replaces the requestor's header, so there is never a second one. The scan still fails closed: `/api/v1/profile` expects a 200. The token is read from its file on the scan step only (`ZAP_ACCESS_TOKEN="$(cat "$RUNNER_TEMP/zap-secrets/token")"`), exported there, and handed to the container by name (`-e ZAP_ACCESS_TOKEN`). The plan file and the finished plan hold only the variable name.
**Token never exposed (tests):** a new Vitest case checks every request carries the header by variable name only and that no JWT-like text is in the job. New `ZapWorkflowTests` assertions check the read and the pass-by-name, that `-e ZAP_ACCESS_TOKEN=` never appears, and that no other step mentions `ZAP_ACCESS_TOKEN`. The existing tests still pass: the token is masked first, never goes to `GITHUB_ENV`, the token file sits outside every uploaded folder, and the signed-in report is gitleaks-scanned before upload. Red first (1 Vitest, 1 xUnit), then green (Vitest 46 of 46, `ZapWorkflowTests` and `CiWorkflowTests` 63 of 63).
**Status:** fixed: requires human verification. Neither way of adding the header can be proven without a real ZAP run. The first CI run of `zap.yml` shows it: a 200 on `/api/v1/profile`.

### IN-01: the ZAP pull request filter missed the files the signed-in scan runs

**Files modified:** `.github/workflows/zap.yml`, `tests/Csps.ArchitectureTests/ZapWorkflowTests.cs`, `docs/operations/ci.md`
**Commit:** f9ed1297
**Applied fix:** `paths` now also lists `web/scripts/zap-signin.mjs`, `web/scripts/zap-requests.mjs`, `tools/Csps.CiMailbox/**`, `tools/Csps.BootstrapManager/**` and `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs`. The OpenAPI snapshot is left out on purpose: it changes with every API change, and the deploy gate still needs a green run on the exact commit. Both "when it runs" sentences in `ci.md` list the new paths. Test red, then green (25 of 25).

### IN-02: a third live audit press silently replaces the waiting one

**Files modified:** `.github/workflows/live-audit.yml` (comment), `tests/Csps.ArchitectureTests/LiveAuditWorkflowTests.cs`, `docs/operations/ci.md`
**Commit:** b39ea4aa
**Applied fix:** The fixed group `live-audit` stays, so two scans never hit the shared host together (T-14-36). That matters more than queueing a third press. `ci.md` now says "a third press while one run is waiting replaces the waiting run, with no message", and the workflow comment says the same. A test pins the sentence (red first, then green).

### IN-04: the live CSP check missed scheme sources and kept the last copy of a directive

**Files modified:** `web/scripts/live-checks.mjs`, `web/scripts/live-checks.test.ts`
**Commit:** ed562284
**Applied fix:** `default-src` and `script-src` now fail on `http:`, `https:`, `data:` and `blob:` (any case), and the first copy of a repeated directive is kept, as a browser does. The app's real policy (`SecurityHeadersMiddleware.cs`: `data:` only in `img-src`) still passes. Five new cases were red, then 41 of 41 passed.

### IN-05: the documented redeploy route fails for releases older than `zap.yml`

**Files modified:** `docs/operations/deploy.md`, `tests/Csps.ArchitectureTests/DeployWorkflowTests.cs`
**Commit:** 3a2cf529
**Checked:** ten deploy releases exist (2026-10-17 to 2026-11-26), and `zap.yml` was first added on 2026-11-28, so every existing release predates the gate. The `gh workflow run zap.yml --ref <release tag>` route fails for all of them.
**Applied fix:** docs-level, which is the honest answer. A code change would weaken D-38. "Redeploying an older release" now says releases made before the ZAP gate cannot be redeployed and names the way out: put the code back on `main` as a new commit, let CI and ZAP pass, and deploy that. It also says the automatic rollback is not affected. A runbook test pins both sentences (red, then green).

### IN-06: two layout tests could not fail on their own render, and one hook test checked less than its title

**Files modified:** `web/src/layouts/AdminLayout.test.tsx`, `web/src/layouts/AuthLayout.test.tsx`, `web/src/modules/admin/hooks/useAppUpdate.test.ts`
**Commit:** d6992aa6
**Applied fix:** Both layout worker tests now spy on `appUpdateStore.start` (spies are restored after each test, `restoreMocks: true`) and expect one call from this render, then the registration. Mutation check: with `useAppUpdate()` removed from both layouts, both tests failed. With it back, they pass. The hook test "tries again only after the hour" now moves the clock and shows no second check one millisecond before the hour and a second check at the hour. That passes on today's code, which is correct: the code already does this, and the test now proves it.
**Deferred:** the review's side point, that an offline first check blocks any retry for an hour because `lastCheck` is set before the check runs. Changing it means checking more often than once an hour after a failure, which changes 14 D-33. That is the owner's call. Recommendation: keep it as built. A missed check costs at most an hour's delay for an update.

### IN-07: a failed load of the register chunk was never retried in that page session

**Files modified:** `web/src/modules/admin/hooks/useAppUpdate.ts`, `web/src/modules/admin/hooks/useAppUpdate.test.ts`
**Commit:** b3debcd5
**Applied fix:** If the dynamic import fails or the plugin throws, the store sets `started = false`, so the next layout mount tries again. The visibility listener has its own flag, so a retry never adds a second one. Nothing shows on screen either way. New test red (no retry), then 14 of 14 passed.

### IN-08: the kill switch had no test of the file it builds

**Files modified:** `web/scripts/pwa-kill-switch.test.ts` (new file)
**Commit:** 28f9a7e0
**Applied fix:** A node test builds a one-page app with the real `pwaOptions('e2e', ...)` through Vite's own `build()` into a temp folder (removed afterwards) and reads `sw.js`. With `CSPS_PWA_SELF_DESTROY=true` the worker has no `precacheAndRoute`, does `unregister`, and calls `caches.keys()` and `caches.delete(`. Without the flag the normal precaching worker is written, so the test can tell the two apart. The flag is passed to `pwaOptions` as its env argument, so no process variable is set at all. That `pwaOptions` reads the process environment is already pinned in `pwa-config.test.ts`. It takes about 2 seconds, so it sits in the unit suite. It does not touch `.e2e-dist` or `artifacts/budget`. Mutation check: with `selfDestroying` forced off, the kill switch case failed.

### G-02: the parity build skips the public JS size check (14 D-104)

**Files modified:** `web/scripts/budget.ts`, `web/scripts/budget.test.ts`, `web/vite.config.ts` (comment), `docs/web/budgets.md`, `.planning/phases/14-hardening-release-readiness/deferred-items.md`
**Commit:** 3ac81a19
**Applied fix:** In the `parity` build only, the public JS rows are still measured and printed, now with the result `not checked (D-104)` and a note under the table. They no longer fail the build. Admin JS, the quote form, CSS and every build-shape rule are still checked there. The `budget`, `e2e` and `production` builds keep the 150 KB public limit exactly. `BUDGETS` is unchanged, and the test asserts `BUDGETS.publicJs === 150_000`.
**Tests (red first):** the new parity case failed, then 129 of 129 passed. One test shows 150.1 KB passing in parity. Two show it failing in production and in the budget/e2e (`dev-routes`) builds, with no "not checked" and no D-104 note. The existing wiring test (`vite-budget-plugin.test.ts`) still shows `budget` maps to `dev-routes`, `e2e` to `dev-routes` and `parity` to `parity`.
**Real build:** before the fix, `npx vite build --mode parity` exited 1 with `public JS (privacy) is 150.41 KB, over its 150.00 KB limit`. After the fix it exits 0, with Privacy at 150.41 KB shown as `not checked (D-104)` and no warning line.
**Docs:** `budgets.md` (the limits table, the builds table and a new D-104 paragraph). The `deferred-items.md` entry is marked "Resolved by 14 D-104". `npm run parity` itself (the look-equality run) was not run.

### G-03: leaving the staff portal removes the server-written head tags too (14 D-105)

**Files modified:** `web/src/modules/admin/hooks/useAdminHeadTags.ts`, `web/src/modules/admin/hooks/useAdminHeadTags.test.ts`, `web/e2e/pwa.spec.ts`, `docs/web/e2e.md`
**Commit:** 19c3ec38
**Applied fix:** When the last staff layout unmounts, the hook removes all four staff tags, including the server's, and the next staff layout adds them back. Only the exact four tags (matched by every attribute) are removed. A count of mounted staff layouts keeps the tags during a layout swap in either order (AuthLayout to AdminLayout). The now-unused `data-csps-admin-tag` mark was dropped. The code is admin-only.
**Tests (red first):** unit, 3 of 6 red, then 6 of 6 green, plus the two layout files (93 tests in the three files). E2E: a new `@pwa` case. A direct load of `/admin/login` shows each server tag once. "Back to the CSPS website" (client-side, proved by a window flag) removes all four. "Staff Login" adds them back once. On the old hook it failed at the move back (`Expected: 0, Received: 1` for the manifest link). With the fix, all five `@pwa` cases pass (Chromium, 23.6 s).
**Status:** fixed: requires human verification (logic change; a look in a real browser at a direct load and the move back would confirm it).

## Accepted by owner

### IN-03: `BootstrapTargetGuard` is looser than `CiMailboxTargetGuard` for CSPS_Zap

**File:** `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs:82-91, 160-167`
**Outcome:** accepted by owner, D-108: D-102 stays; local loopback runs of CSPS_Zap must remain possible. No code or doc change.

## Deferred

- **IN-06 side point (retry sooner after a failed offline check):** this would change 14 D-33 (one check an hour), so it needs an owner ruling. Recommendation: keep as built. The next free ruling number is D-109.

## Public JS budget (`npm --prefix web run build:budget`)

Measured before the first change to bundled code (IN-07) and after the last (G-03). The limit was not moved.

| Measure | Before | After | Limit |
|---|---|---|---|
| public JS (home) | 147.37 KB | 147.38 KB | 150.00 KB |
| public JS (products) | 144.27 KB | 144.29 KB | 150.00 KB |
| public JS (gallery) | 145.42 KB | 145.44 KB | 150.00 KB |
| public JS (contact) | 149.06 KB | 149.09 KB | 150.00 KB |
| public JS (privacy) | 149.92 KB | 149.94 KB | 150.00 KB |
| public JS (terms) | 148.05 KB | 148.07 KB | 150.00 KB |
| public JS (accessibility) | 147.61 KB | 147.63 KB | 150.00 KB |
| public JS (notFound) | 140.14 KB | 140.16 KB | 150.00 KB |
| admin JS | 228.27 KB | 228.40 KB | 250.00 KB |
| Quote form | 44.46 KB | 44.46 KB | 45.00 KB |
| CSS | 20.55 KB | 20.55 KB | 35.00 KB |

Privacy rose 0.02 KB (0.06 KB left). Only admin code changed (`useAppUpdate.ts`, `useAdminHeadTags.ts`). Every public row moved by 0.01 to 0.03 KB together, which fits the known effect: the public entry holds the lazy chunk file names, and admin edits change their hashes. The brief gave Privacy as 149.89; the build measured 149.92 before any change, the same as 14-30 and the review.

## Checks and where they ran

All checks ran in the phase worktree (`C:/Work/CarmensStitchAndPrintingServices/.claude/worktrees/p14`), not the main checkout. The preflight showed the ports free and no other project's test processes, before Playwright and again at the end (nothing left running).

- Vitest, the 16 touched files together: 557 of 557 pass (`live-checks`, `lighthouse-live`, `deploy`, `zap-requests`, `zap-signin`, `budget`, `vite-budget-plugin`, `pwa-config`, `pwa-kill-switch`, `useAppUpdate`, `useAdminHeadTags`, `AdminLayout`, `AuthLayout`, `no-long-dash`, `source-layout`, `build-config`).
- .NET: the whole `Csps.ArchitectureTests` project, 443 of 443 pass.
- Playwright: `npm run e2e -- --grep @pwa --project chromium`, 5 of 5 pass (the new case was red first on the old hook).
- `npm --prefix web run lint` (0 warnings), `typecheck` and `format:check`: all pass.
- Builds: `npm --prefix web run build:budget` before and after (both exit 0). `npx vite build --mode parity` before (exit 1) and after (exit 0).
- The full suites were not run, as instructed.

## For the owner

- **WR-02:** run a dry-run deploy before the next real one. Web Deploy now checks the certificate itself. If it refuses, use `allow_untrusted_certificate` for that one run (it needs the pin) and ask the host to fix the certificate.
- **WR-03:** the first `zap.yml` run on GitHub proves the signed-in header (a 200 on `/api/v1/profile`). If it fails, neither way signed the scanner in, and plan 14-27 should look at the ZAP log.
- **IN-05:** no existing release can be redeployed by its sha. Going back means a new commit on `main`.
- **IN-06:** one deferred side point (see "Deferred").
- **Budget:** Privacy has 0.06 KB left (149.94 of 150).

---

_Fixed: 2026-11-29T09:18:52-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
