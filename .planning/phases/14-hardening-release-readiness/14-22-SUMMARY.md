---
phase: 14-hardening-release-readiness
plan: 22
subsystem: pwa, e2e
tags: [pwa, service-worker, registration, head-tags, playwright, budget]
created: "2026-11-28T23:42:00-06:00"
updated: "2026-11-28T23:42:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-13: the built worker (scope /admin, NetworkOnly navigations, no /api route) and the public-chunk ban"
  - phase: 14-hardening-release-readiness
    provides: "14-15: the plain session-ended redirect and the page-fade rules the layouts keep"
provides:
  - "useAppUpdate: one module store that registers the staff worker once per page load from AdminLayout and AuthLayout, with a once-an-hour update check"
  - "useAdminHeadTags: the manifest link, theme colour, Apple icon and app title added on a client-side move into the portal and removed on the move out"
  - "pwa.spec.ts (@pwa, desktop Chromium): the worker controls /admin, the caches hold no /api answer and no page but /admin/app-shell, /api fails offline, a public page registers nothing, the head tags follow the person"
  - "graph.<mode>.json from the budget plugin, and a post-build test that shows the public-chunk ban fires on the real module ids (review WR-02)"
  - "The D-41 outcome: service workers are blocked in the shared Playwright setting and allowed only in pwa.spec.ts"
affects: [14-18, 14-23, 14-24, 14-26]
actuals:
  tokens: 14873
  tasks: 3
  commits: 4
plan_head_before: 465204f8d3f20914c8170a5fe4e7b1f9f6f60fc9
plan_head_after: b31e52f13dd534ade3a61fd5fbc7c6c83b5409d2
tech-stack:
  added: []
  patterns:
    - "A module-level external store (subscribe, getSnapshot, start) with a thin hook, the same split as the admin theme"
    - "A post-build test reads the real bundler module ids from a graph file the build writes, and tampers with that graph to prove a rule fires"
    - "Exact-match console allowances in the e2e guard, each with its reason, for browser or harness text the app cannot change"
key-files:
  created:
    - web/src/modules/admin/hooks/useAppUpdate.ts
    - web/src/modules/admin/hooks/useAppUpdate.test.ts
    - web/src/modules/admin/hooks/useAdminHeadTags.ts
    - web/src/modules/admin/hooks/useAdminHeadTags.test.ts
    - web/src/test/pwaRegisterStub.ts
    - web/e2e/pwa.spec.ts
    - .planning/phases/14-hardening-release-readiness/deferred-items.md
  modified:
    - web/src/layouts/AdminLayout.tsx
    - web/src/layouts/AuthLayout.tsx
    - web/src/layouts/AdminLayout.test.tsx
    - web/src/layouts/AuthLayout.test.tsx
    - web/vitest.config.ts
    - web/vite.config.ts
    - web/src/types/vite-env.d.ts
    - web/playwright.config.ts
    - web/e2e/fixtures.ts
    - web/scripts/vite-budget-plugin.ts
    - web/scripts/vite-budget-plugin.test.ts
    - web/scripts/pwa-build.test.ts
    - web/src/test/orders-boundaries.node.test.ts
    - docs/web/budgets.md
    - docs/web/e2e.md
key-decisions:
  - "14 D-41 applied by measurement: workers blocked in the shared Playwright setting, allowed only in pwa.spec.ts"
  - "Dev and parity builds alias virtual:pwa-register to the no-op stub; the plugin is not part of those builds"
requirements-completed: []
status: complete
---

# Phase 14 Plan 22: The staff portal registers its worker, and the device never keeps API or signed-in answers

**The two admin layouts now register the worker once per page load through one store, a real Chromium run shows it controls `/admin` and caches no API answer or signed-in page, the public JS did not move (Privacy 149.95 of 150 KB), and the e2e suite blocks the worker everywhere else because allowing it failed 3 specs and made the run 21 percent slower.**

## Performance

- **Started:** 2026-11-28T21:20:56-06:00
- **Completed:** 2026-11-28T23:42:00-06:00 (about 2 h 20 min, most of it waiting for three full Chromium runs)
- **Tasks:** 3 of 3
- **Files changed:** 23 (21 in the four task commits, plus this summary and the deferred-items file)

## What was done

**Task 1 (tracer).** Tests first: `useAppUpdate.test.ts` (13 cases, red because the module did not exist), then two layout cases (red: no registration). The store (`useAppUpdate.ts`) loads `virtual:pwa-register` with a dynamic import inside `start()`, so the module sits in an admin-only lazy chunk. It calls `registerSW` once with `immediate: true`, `onNeedRefresh` (sets `waiting`), `onRegisteredSW` (keeps the registration and runs the first check), `onNeedReload` (a no-op for now, never undefined; plan 14-23 completes it) and `onRegisterError`. A check calls `registration.update()` at most once an hour (elapsed `Date.now()`), when the registration arrives and when the page becomes visible again. A throw or rejection anywhere changes nothing on screen and logs nothing. `AdminLayout` and `AuthLayout` call `useAppUpdate()`.

Test wiring: `src/test/pwaRegisterStub.ts` is a controllable fake; `vitest.config.ts` aliases `virtual:pwa-register` to it; `vite-env.d.ts` references the plugin's `vanillajs` types. `vite.config.ts` aliases the same stub in the development and parity builds, where the plugin is not part of the build and the import would otherwise not resolve (a Rule 3 addition, not in the plan's file list).

The `@pwa` spec has four cases (Chromium only, `serviceWorkers: 'allow'`): (1) after sign-in the worker's scope is `<origin>/admin`, and full loads of `/admin` and `/admin/orders` are controlled by `/sw.js`; (2) after signed-in use (dashboard, Orders, one order, a reload) the caches hold no URL with `/api/`, the only `text/html` entry is `/admin/app-shell`, and a fetch of `/api/v1/site-settings` rejects with the context offline; (3) a fresh context that opens `/` and `/privacy` has no registration, no controller and no request for `sw.js` or `workbox-*.js`; (4) the head tags (Task 2).

**WR-02 real-build proof.** The budget plugin now also writes `artifacts/budget/graph.<mode>.json` (the chunk graph with its real module ids). `scripts/pwa-build.test.ts` reads `graph.e2e.json` and shows: the real ids are `/@vite-plugin-pwa/virtual:pwa-register` (facade of its own lazy chunk) and `node_modules/workbox-window/build/workbox-window.prod.es5.mjs` (its own lazy chunk), neither is an entry, `useAppUpdate.ts` sits in a shared admin chunk, the graph passes the budget check as built, and the same graph fails the check, naming the id and "14 D-12", once either real id is added to the public entry chunk. This closes the open follow-up of the wave 2 review fix WR-02.

**Task 2.** `useAdminHeadTags` (tests first, red through two layout cases) adds the four tags of `PublicHeadWriter.AppendAdminAppTags` with `createElement` when the head lacks them and marks them with `data-csps-admin-tag`; on unmount it removes only the ones it added. Both layouts call it. E2E: from `/`, the Staff Login link (a client-side move, proved with a window flag that survives) puts all four tags in the head; the sign-in screen's "Back to the CSPS website" link removes all four.

**Task 3 (D-41 measurement).** The same full Chromium project (564 tests, 4 workers, `npm --prefix web run e2e -- --project chromium`) three times:

| Run | Worker | Playwright time | Passed | Failed | Skipped |
|---|---|---|---|---|---|
| A | allowed (shared default) | 27.2 min | 552 | 3 | 9 |
| B | blocked, guard without the Playwright note | 31.8 min | 136 | 419 | 9 |
| C | blocked, final setting | 22.5 min | 555 | 0 | 9 |

Run A against run C: 27.2 min against 22.5 min is 20.9 percent slower (the plan's line is 10 percent), and 3 specs fail only with the worker on: `@money-sweep` at 320 px and at 1440 px, and `@site-content-sweep`, all on Chromium console warnings (below). So the D-41 outcome is the fallback: `serviceWorkers: 'block'` in the shared `use` of `playwright.config.ts` (comment names 14 D-41), `test.use({ serviceWorkers: 'allow' })` kept in `pwa.spec.ts`. Run B is the first attempt at the fallback: a blocked registration makes Playwright write one console note on every admin page, and the guard counts it, so 419 specs failed. The guard now accepts that exact text (`WORKER_BLOCKED_NOTE`), which gave run C. Run C is also the "last run without the worker". The D-25 motion suite is untouched (motion specs run in C and pass). The four phone and engine projects were not run in full; 17 admin specs (`@orders-page` and `@auth`) passed on Firefox, WebKit, Pixel and iPhone with the worker blocked (3 skipped by design).

Each browser context that allows the worker installs it and precaches about 2.4 MB once (precache 262 entries, 2430 KiB in this build). Only `pwa.spec.ts` pays that now. Plan 14-23's update spec and plan 14-18's work should keep using `test.use({ serviceWorkers: 'allow' })` only where they need the worker.

## Evidence

- RED seen first: `useAppUpdate.test.ts` failed on the missing module; the two layout registration cases timed out (no registration); the two layout head-tag cases failed (no tags); `vite-budget-plugin.test.ts` graph case failed (no file).
- GREEN: `useAppUpdate.test.ts` 13 of 13; `useAdminHeadTags.test.ts` 4 of 4; layouts 139 of 139 together with the hook tests; `pwa-build.test.ts` 11 of 11; `vite-budget-plugin.test.ts` 23 of 23.
- Full unit run: 470 files, 12 554 tests; the first run had 1 failure (`orders-boundaries.node.test.ts`: `useAppUpdate.ts` reads `Date.now()`, which D-59 forbids in admin hooks without an allow-list entry). Added the entry with its reason (spacing update checks, no business date); the file passes 10 of 10. The other 469 files passed.
- `npm --prefix web run lint` exit 0 (max-warnings 0), `format:check` exit 0, `typecheck` exit 0.
- `@pwa` on Chromium: 4 of 4, then two runs with `--repeat-each 2`: 8 of 8 and 8 of 8, no flake.
- Public JS (`build:budget`), before any change and after the last: Home 147.40, Products 144.30, Gallery 145.44 to 145.45, Contact 149.10, Privacy 149.95 (149.96 in one mid-work build), Terms 148.08 to 148.09, Accessibility 147.64, Not found 140.17 to 140.18, all of 150 KB; admin JS 227.21 to 228.31 of 250 KB; Quote form 44.46 to 44.47 of 45 KB; CSS 20.55 of 35 KB. No public chunk holds the register module or `workbox-window` (the ban passed in every build). The limit was not touched.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] virtual:pwa-register must resolve in the development and parity builds**
- **Found during:** Task 1
- **Issue:** The plugin is not in those builds (14 D-42), so the dynamic import had nothing to resolve.
- **Fix:** `vite.config.ts` aliases the module to `src/test/pwaRegisterStub.ts` for the `development` and `parity` modes. Vitest gets the same file through `vitest.config.ts` (the plan's file).
- **Commit:** f00f6a05

**2. [Rule 2 - Missing critical] A real Chromium warning appears whenever the worker answers the page's one modulepreload**
- **Found during:** Task 1 (first `@pwa` run), and again in run A of Task 3
- **Issue:** With the worker controlling a page, Chromium logs "A preload for '.../assets/hePW80VL.js' is found, but is not used because it is a cross-world service worker resource mismatch." (and, on a page that stays open, "The resource ... was preloaded using link preload but not used within a few seconds ..."). `hePW80VL.js` is the 716-byte Rolldown runtime chunk, the head's only `<link rel="modulepreload">`. The worker serves it from the precache and the page's own import races the preload, so the file is fetched twice (both answers 200, from the worker). It is intermittent (3 of 3 loads in one run, 2 of 4 in another), shows only in devtools, and the page works.
- **Fix:** none in the app (see "Items for the owner"). The e2e guard accepts the two exact Chromium wordings, matched on our own `/assets/*.js` only (`WORKER_PRELOAD_MISMATCH`, `WORKER_PRELOAD_UNUSED` in `fixtures.ts`), so `pwa.spec.ts` is stable. Shared Playwright setting blocks the worker (D-41), so no other spec can meet them.
- **Commits:** f00f6a05, b31e52f1

**3. [Rule 3 - Blocking] The budget plugin writes the chunk graph**
- **Found during:** WR-02 proof
- **Issue:** The budget files hold sizes only, so no test could read the real module ids.
- **Fix:** `graph.<mode>.json` next to `budget.<mode>.json` (git-ignored `artifacts/budget/`), with its own plugin test.
- **Commit:** f00f6a05

**4. [Rule 3 - Blocking] A blocked registration writes a Playwright console note**
- **Found during:** Task 3, run B (419 failures)
- **Issue:** "Service Worker registration blocked by Playwright" is a console warning on every admin page, and the guard fails on any warning.
- **Fix:** exact-match allowance `WORKER_BLOCKED_NOTE` (Playwright's text, not the app's).
- **Commit:** b31e52f1

**5. [Rule 3 - Blocking] D-59 clock guard**
- **Found during:** the full unit run
- **Fix:** an entry in `CLOCK_ALLOWED` for `useAppUpdate.ts` with its reason, the mechanism the test describes for legitimate clock users.
- **Commit:** 607e9fb8

### Other notes

- The plan lists `useAppUpdate.test.ts`; the test file is `.ts` as planned. The e2e spec has four cases (the plan's four behaviors plus the head-tag case of Task 2).
- RED for the e2e cases was not shown on its own: the e2e build only exists with the registration wired, so the e2e cases were written and run after the unit-level red/green. They pass 16 of 16 across repeated runs.
- The plan text says commits end with "Claude Opus 5.5"; the harness gave "Claude Sonnet 5.5", so that line is used.
- I once ran a bare `cat > file` shell command by mistake (no heredoc). The permission layer refused it and it read nothing. No shell was left running.

## Items for the owner and for later plans

- **Chromium preload warning with the worker on (owner may want to rule).** Recommendation: accept it (devtools only, no user effect, one tiny file fetched twice from the cache; the guard allowance is exact-match and confined to `pwa.spec.ts` by the D-41 block). If the owner wants it gone, options: (A) merge the runtime chunk into the entry chunk (one attempt with a second rolldown `codeSplitting` group did not move it; needs a bigger look and touches public JS, so it needs the budget numbers first), (B) drop the head `modulepreload` for it (affects public page load order). Neither was tried further because the public JS has 0.05 KB of room.
- **Direct loads keep the server's tags.** `useAdminHeadTags` removes only tags it added (the plan's rule). A person who opens `/admin/login` by address and then uses "Back to the CSPS website" (a client-side move) keeps the four server-written tags on that public page until the next full load. Cosmetic (a manifest link on one public view). Recommendation: let the hook also remove the server-written tags on unmount, since the next admin layout re-adds them. Not done because the plan's behavior list says the opposite.
- **For plan 14-23.** `onNeedReload` is a no-op placeholder in `useAppUpdate.ts`; `pending` is always false. Add `reload()` as the plan says. Its two-tab spec needs `test.use({ serviceWorkers: 'allow' })`.
- **For plan 14-18.** The suite change: worker blocked in the shared setting, allowed in `pwa.spec.ts`; full Chromium 22.5 min (no worker), 27.2 min with it. The Contact "tabbing" failures on webkit and iphone from 14-11 were not re-run here.
- **Parity build is over the public limit at the starting commit** (Privacy 150.41 KB), see `deferred-items.md`. Not caused by this plan; not fixed.
- **The `pwa.spec` order uses a seeded order number `ORD-2214-...`; no real data.** Staff users come from the Testing API on CSPS_E2E.

## Known Stubs

None. `onNeedReload` is an intentional no-op until plan 14-23 (named in the store's comment and above), and nothing renders from `pending` yet.

## Threat Flags

None new. T-14-42 (signed-in data cached on a lost phone) is shown by the cache inspection and the offline `/api` failure; T-14-43 (worker or manifest on public pages) by the dynamic import, the ban proven on real ids, the public-context spec and the tag removal; T-14-44 (worker breaking the suite) by the D-41 measurement and block. No package was added (T-14-SC).

## Self-Check: PASSED

All created files exist (useAppUpdate.ts and test, useAdminHeadTags.ts and test, pwaRegisterStub.ts, pwa.spec.ts, deferred-items.md) and the four task commits (f00f6a05, cd11ba78, 607e9fb8, b31e52f1) are on the branch.
