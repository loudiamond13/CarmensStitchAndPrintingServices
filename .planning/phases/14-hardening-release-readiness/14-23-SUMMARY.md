---
phase: 14-hardening-release-readiness
plan: 23
subsystem: pwa, admin-shell, e2e
tags: [pwa, service-worker, update-banner, showcase, playwright, budget]
created: "2026-11-29T11:04:34-06:00"
updated: "2026-11-29T11:04:34-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-22: the staff worker registration store (useAppUpdate), the D-41 worker block in Playwright and pwa.spec.ts"
provides:
  - "UpdateBanner (W2): an always-mounted polite region with the strip 'A new version is available.', the save hint and Reload"
  - "createAppUpdateStore: reload() and an onNeedReload that reloads only the tab where Reload was pressed (14 D-14)"
  - "AdminFrame banner slot between the Topbar and main#main; the banner on the sign-in screens after the skip link"
  - "Phase14Demos in the showcase Feedback section (shown and pending, Blush and Espresso, 320 px)"
  - "Three @pwa cases that use a real new worker version: banner and Reload, two tabs, 320 px"
affects: [14-24, 14-26, 14-28]
actuals:
  tokens: 13941
  tasks: 3
  commits: 4
plan_head_before: 2c0462e1e67460df10cb9c8303fc573f1bf07f25
plan_head_after: 4d0fef6c71ac8e616365b13f57c7ff92144144c0
tech-stack:
  added: []
  patterns:
    - "A store factory (createAppUpdateStore) with an injectable page reload and first snapshot; the app uses one module instance, the showcase uses demo instances that never register"
    - "A real service worker update in e2e by changing the served build file under a lock across workers, because Playwright cannot route the worker script fetch"
key-files:
  created:
    - web/src/modules/admin/components/UpdateBanner.tsx
    - web/src/modules/admin/components/UpdateBanner.test.tsx
    - web/src/modules/admin/components/pwa.recipe.ts
    - web/src/modules/admin/components/showcase/Phase14Demos.tsx
    - web/src/modules/admin/components/showcase/Phase14Demos.test.tsx
  modified:
    - web/src/modules/admin/hooks/useAppUpdate.ts
    - web/src/modules/admin/hooks/useAppUpdate.test.ts
    - web/src/modules/admin/copy.ts
    - web/src/layouts/AdminLayout.tsx
    - web/src/layouts/AdminLayout.test.tsx
    - web/src/layouts/AuthLayout.tsx
    - web/src/layouts/AuthLayout.test.tsx
    - web/src/test/pwaRegisterStub.ts
    - web/src/modules/admin/components/showcase/ShowcaseDemos.tsx
    - web/src/modules/admin/components/showcase/showcase.recipe.ts
    - web/e2e/pwa.spec.ts
    - docs/web/e2e.md
key-decisions:
  - "Only the tab that pressed Reload reloads: the store sets a request flag on the press, and onNeedReload reloads only when it is set; the flag and pending clear after 5 seconds"
  - "Reload reloads at once when the registration has no waiting worker (another tab already took the new version)"
  - "On the sign-in screens the banner sits right after the skip link, not before it, so the skip link stays the first stop"
  - "The banner imports Button and Icon from @/components/actions and @/components/brand, not the @/components barrel, which would add about 56 KB to the sign-in route"
requirements-completed: []
status: complete
---

# Phase 14 Plan 23: Staff see "A new version is available." after a deploy and choose when to reload

*Created: 2026-11-29T11:04:34-06:00 · Updated: 2026-11-29T11:04:34-06:00*

**The W2 update banner now shows under the Topbar and on the sign-in screens when a new version waits. Reload goes pending and reloads only the tab where it was pressed. A real Chromium run with a real new worker proves the two-tab rule: tab B keeps its banner and its typed name. Public JS did not move (Privacy 149.94 of 150 KB, before and after).**

## Performance

- **Started:** 2026-11-29T09:59:38-06:00
- **Completed:** 2026-11-29T11:04:34-06:00 (about 65 min, much of it e2e runs)
- **Tasks:** 3 of 3
- **Files changed:** 17 in the four task commits, plus this summary

## What was done

**Task 1 (tracer).** The tests came first. Seven new store cases and seven banner cases failed because the factory and the component did not exist. Two cases in each layout failed because no banner was rendered. Then:
- `useAppUpdate.ts` became `createAppUpdateStore({ reloadPage, initial })`, and `appUpdateStore` is the app's one instance. The registration, the hourly check and IN-07 behave as before.
- `reload()` ignores a press while pending. It goes pending and starts a 5 second reset, which clears pending and the request flag. With no registration or no waiting worker it reloads at once. Otherwise it sets the request flag and calls the plugin's update function, which tells the waiting worker to take over. `onNeedReload` reloads only when the flag is set.
- `UpdateBanner` is a `div aria-live="polite"` (`data-ui="update-banner"`, no role) that is always mounted. While a version waits it holds a `<section aria-labelledby>` named by the message, with the `info` icon (20 px, hidden from assistive technology), the message and hint `<p>`s and a `secondary md` Reload button. The button shows "Reloading" and `pending` while pending. The banner has no close button and never takes focus.
- `pwa.recipe.ts` holds the strip classes: the `bannerClasses` geometry in the info tone, a bottom border of `--info` mixed 40% into transparent, sides 32/24/16 px through the `pg-*` container variants, and `animate-csp-fade motion-reduce:animate-none`. It also holds the text, message, hint and button classes.
- The copy is `ADMIN_COPY.update` and matches the UI-SPEC word for word.
- `AdminFrame` has a `banner` slot between the Topbar and `main#main`, and `AdminShell` passes the banner into it. The dev scenarios pass nothing, so their markup is unchanged. `AuthLayout` renders the banner after the skip link and before the AuthFrame.
- The test stub counts calls of the update function (`updateCalls`).

**Task 2.** The test came first and failed because the module was missing. `Phase14Demos` has five cases:
- the banner shown in Blush and in Espresso;
- the banner pending in Blush and in Espresso;
- the banner at 320 px (a new `phoneWidthFrameClasses`, `w-80 max-w-full`).

Each case has its own demo store with a no-op reload, and none of them registers a worker. The demos are listed at the end of the Feedback section (`showcase-update-banner`, `demo: true`, the same pattern as the other phase demos).

**Task 3.** Three new `@pwa` cases in Chromium (see "Deviations" for how a new version is made):
1. After the worker controls `/admin/orders`, the empty region has zero height and no banner shows. Then a new version arrives. The banner and the hint show, a worker is waiting, and focus stays on the body. Reload reloads the tab, and afterwards the banner is gone, nothing waits and a worker controls the page.
2. Two tabs are open on `/admin/orders/new`, and tab B has "E2E Tab B Customer" typed in. A new version arrives and both tabs show the banner. Reload in tab A reloads tab A only. Tab B is not reloaded, and it keeps its banner and the typed name, with nothing waiting. Reload in tab B then simply reloads tab B, and the banner goes.
3. At 320 px there is no sideways scroll, Reload stays on the row beside the text and inside the strip, the button is at least 44 px tall, and axe finds nothing.

`docs/web/e2e.md` describes the cases and the new lock.

## Evidence

- RED: `useAppUpdate.test.ts` failed 7 cases ("store.createAppUpdateStore is not a function"). `UpdateBanner.test.tsx` and `Phase14Demos.test.tsx` failed on the missing modules. The layout banner cases failed 4 of 4.
- GREEN:
  - Task 1 verify (`UpdateBanner.test.tsx`, `useAppUpdate.test.ts`, `src/layouts`): 5 files, 168 of 168.
  - Task 2 verify (`src/modules/admin/components/showcase`): 9 files, 159 of 159. With `ComponentShowcasePage` added: 11 files, 207 of 207.
- Full unit run: 473 files, 12,642 of 12,642 passed.
- `npm --prefix web run lint` exit 0 (max-warnings 0), `format:check` exit 0 ("All matched files use Prettier code style!"), `typecheck` exit 0.
- `@pwa` on Chromium (`npm --prefix web run e2e -- --grep @pwa --project chromium`): **8 passed** on the final committed code (50.4 s). With `--repeat-each 3`: **24 passed**. After each run `.e2e-dist/sw.js` had no added line left.
- Public JS (`build:budget`):

  | When | Home | Products | Gallery | Contact | Privacy | Terms | Accessibility | Not found | Admin | Quote form | CSS |
  |---|---|---|---|---|---|---|---|---|---|---|---|
  | Before any change | 147.38 | 144.29 | 145.44 | 149.09 | 149.94 | 148.07 | 147.63 | 140.16 | 228.40 | 44.46 | 20.55 |
  | After the last change | 147.39 | 144.29 | 145.44 | 149.08 | 149.94 | 148.07 | 147.63 | 140.16 | 229.20 | 44.46 | 20.58 |

  All values are KB. The limits are 150 (public), 250 (admin), 45 (Quote form) and 35 (CSS), and none was moved.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The banner pulled the whole shared component barrel into the sign-in route**
- **Found during:** Task 3, the first e2e build
- **Issue:** `UpdateBanner` imported `Button` and `Icon` from `@/components`. On the signed-out route (AuthLayout) that added the choice, data, lists, marketing, media, navigation and overlay modules, and admin JS went to 271.54 of 250 KB. The budget error was hidden: the PWA plugin's `closeBundle` then failed with "ENOENT ... .e2e-dist/index.html", so the build output never showed it. The cause came from `artifacts/budget/budget.budget.json`.
- **Fix:** imports from `@/components/actions` and `@/components/brand`. Admin JS is now 229.20 KB.
- **Commit:** a6433e98 (Task 1's commit 55e3ff98 alone does not build).

**2. [Rule 3 - Blocking] Playwright cannot route the worker script fetch, so the e2e cases make a real new version on disk**
- **Found during:** Task 3
- **Issue:** Two probes (a spec that was not committed) showed that `registration.update()` makes a request nothing can see. `context.route('**/sw.js')` was never called, no request event fired, and a browser-level CDP `Fetch.enable` paused nothing. No new worker installed.
- **Fix:** the plan's fallback was a store-level trigger. A stronger way worked instead. The e2e host serves `.e2e-dist/sw.js` from disk with `no-cache`, so each update test adds one comment line to that file and the browser installs a real changed worker. The built file is put back at the end. Each update test runs whole, from its first page load, under a lock across workers (`web/.locks/worker-script.lock`, `createPhotoHostLock` with its own directory, timeout raised to 5 minutes). Without the lock, `--repeat-each` copies in parallel workers changed the file under each other, and 2 runs failed. With the lock, 24 of 24 passed. Other specs block the worker, so they never fetch `sw.js`.
- **Files modified:** `web/e2e/pwa.spec.ts`, `docs/web/e2e.md`
- **Commit:** 4d0fef6c

### Other notes

- **Banner placement on the sign-in screens.** The plan says "first child of the page root". The banner comes right after the skip link (the skip link is visually hidden until focused), so the skip link stays the first keyboard stop (A11Y-02). It is still the first visible part of the page root, above the AuthFrame.
- **Files outside the plan's list:** `web/src/test/pwaRegisterStub.ts` (counts update calls), `showcase.recipe.ts` (the 320 px frame), `docs/web/e2e.md`.
- **AdminFrame slot.** The banner goes through a `banner` prop, so the dev scenarios and look-equality pages that draw `AdminFrame` are unchanged.
- **Stdin.** I once ran a bare `cat > /dev/null` heredoc by mistake, and the two commit messages of Tasks 1 and 2 used `git commit -F -` with a heredoc. The shell ended at once each time and no shell was left running. Later commits used `-m`.

## Items for the owner and for later plans

- **Real deploy check (plan 14-28, owner device pass).** The e2e cases prove a real worker update in Chromium, but on a locally changed file, not a deploy. Recommendation: in the D-10 pass, deploy once while a staff tab is open (or wait for the next hourly check), see the banner, press Reload, and check that a second open tab keeps its typing.
- **UI review (`/gsd-ui-review 14`, D-33).** Look at the banner in Blush and Espresso at 320 and 1440 px in the showcase (`showcase-update-banner` under Feedback), on the dashboard and on the order form. The 16 px gap before Reload is the row's 12 px gap plus 4 px on the button.
- **Two-tab detail.** After Reload in tab A, tab B keeps "A new version is available." even though it already runs the new worker. Its next Reload simply reloads it. This is the UI-SPEC behavior; it is noted here so nobody mistakes it for a stale banner.
- **Step 1.15 to 1.17 wording (review pack item i).** The built banner reads exactly "A new version is available." / "Save your work first, then reload." / "Reload" (pending "Reloading"), as in the UI-SPEC.

## Known Stubs

None. `onNeedReload` and `pending` from 14-22 are now complete.

## Threat Flags

None new. T-14-45: the banner shows on every admin page and sign-in screen until Reload. T-14-46: only the pressing tab reloads, the two-tab e2e case proves it, and the save hint is shown. T-14-SC: no package was added.

## Self-Check: PASSED

All five created files exist, and the four task commits (55e3ff98, d0cb5a79, a6433e98, 4d0fef6c) are on the branch.
