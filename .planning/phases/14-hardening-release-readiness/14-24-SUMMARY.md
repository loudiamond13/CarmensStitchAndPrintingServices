---
phase: 14-hardening-release-readiness
plan: 24
subsystem: pwa, admin-shell, routing, e2e
tags: [pwa, offline, service-worker, react-router, showcase, playwright, budget]
created: "2026-11-29T23:45:55-06:00"
updated: "2026-11-29T23:57:47-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-22: the staff worker and its precached /admin/app-shell; 14-23: UpdateBanner, pwa.recipe.ts, Phase14Demos and the pwa.spec.ts worker script lock"
provides:
  - "OfflineBootError and isOfflineBoot (offlineBoot.ts, re-exported by guard.ts); the boot check in requireSessionLoader, redirectIfSignedInLoader and the new offlineBootLoader"
  - "OfflineCard (at rest, pending 'Checking', retry failed), OfflineScreen (AuthFrame in Blush, title \"You're offline · CSPS Admin\") and AdminBootErrorBoundary"
  - "AUTH_COPY.offline with the UI-SPEC W3 words"
  - "Three OfflineCard demos in the showcase Feedback section"
  - "Ten new chromium @pwa cases: offline reloads, no answer, 503, Try Again, and the 320 to 1920 px sweep for the offline screen and the update banner"
affects: [14-26, 14-28, ui-review-14]
actuals:
  tokens: 11372
  tasks: 3
  commits: 4
plan_head_before: 3e0a417c588b21138f21f21258158872f42f0f5d
plan_head_after: fa994dfc80d102f9b543af104f74cdfa20456723
tech-stack:
  added: []
  patterns:
    - "A module flag in the guard marks the document's first session answer, so only the boot check can show the offline screen (14 D-29)"
    - "A pathless route with a loader and no boundary, above an in-frame boundary, sends one kind of loader error to the root boundary"
    - "A retry screen tells a failed check by a new route error instance after the press, so a success never flashes the failed state"
key-files:
  created:
    - web/src/modules/admin/offlineBoot.ts
    - web/src/modules/admin/offlineBoot.test.tsx
    - web/src/modules/admin/components/OfflineCard.tsx
    - web/src/modules/admin/components/OfflineCard.test.tsx
  modified:
    - web/src/modules/admin/guard.ts
    - web/src/modules/admin/guard.test.ts
    - web/src/modules/admin/routes.tsx
    - web/src/modules/admin/authCopy.ts
    - web/src/modules/admin/components/pwa.recipe.ts
    - web/src/modules/admin/components/showcase/Phase14Demos.tsx
    - web/src/modules/admin/components/showcase/Phase14Demos.test.tsx
    - web/e2e/pwa.spec.ts
    - docs/web/e2e.md
key-decisions:
  - "Only a network failure (no answer at all) or navigator.onLine false counts as offline. A timeout and a cancel keep today's behavior, as the plan's rule says; this goes to the owner's UI review."
  - "The offline check runs only until the document's first session answer (any answer, a 5xx included). After that a lost signal never replaces a page (14 D-29)."
  - "The offline-aware root boundary lives in the admin code (OfflineCard.tsx), not in core/routes/ErrorBoundary.tsx, so nothing new reaches the public graph."
  - "The four sign-in routes sit under a new pathless route whose loader is the boot check, above their in-frame boundary, so the offline screen takes the whole page and the update banner never shows on it."
requirements-completed: []
coverage:
  - id: D1
    description: "With no signal, an /admin document shows the offline screen in place of the asked page (address unchanged), including /admin/login; a 503 keeps the admin error screen"
    requirement: PERF-06
    verification:
      - kind: unit
        ref: "web/src/modules/admin/guard.test.ts#the offline boot check (W3)"
        status: pass
      - kind: integration
        ref: "web/src/modules/admin/offlineBoot.test.tsx"
        status: pass
      - kind: e2e
        ref: "npm --prefix web run e2e -- --grep @pwa --project chromium"
        status: pass
    human_judgment: false
  - id: D2
    description: "Try Again goes pending and checks again; a failed retry keeps focus on the button and is read politely; nothing retries by itself"
    requirement: PERF-06
    verification:
      - kind: unit
        ref: "web/src/modules/admin/components/OfflineCard.test.tsx"
        status: pass
      - kind: e2e
        ref: "web/e2e/pwa.spec.ts#Try Again with no signal says so; with the signal back it opens the sign-in page"
        status: pass
    human_judgment: false
  - id: D3
    description: "The offline card in the showcase, and the layout sweep for the offline screen and the update banner"
    requirement: PERF-06
    verification:
      - kind: unit
        ref: "web/src/modules/admin/components/showcase/Phase14Demos.test.tsx"
        status: pass
      - kind: e2e
        ref: "npm --prefix web run e2e -- --grep @showcase --project chromium"
        status: pass
    human_judgment: false
  - id: D4
    description: "The look of the offline screen and the D-33 working defaults (Checking, the failed-retry line, no automatic retry)"
    verification: []
    human_judgment: true
    rationale: "D-33: the owner checks these defaults at /gsd-ui-review 14 and on a real phone in the D-10 pass."
duration: 60min
completed: 2026-11-29
status: complete
---

# Phase 14 Plan 24: Opening the staff app with no signal shows a calm offline screen with Try Again

*Created: 2026-11-29T23:45:55-06:00 · Updated: 2026-11-29T23:57:47-06:00*

**With no signal, an /admin page now opens to "You're offline" in the sign-in card look, with the address unchanged. Try Again checks again and says politely when there is still no signal. A server error still shows the admin error screen, and a signal lost later replaces nothing. Public JS did not grow (Privacy 149.93 before, 149.78 after, of 150 KB).**

## Performance

- **Started:** 2026-11-29T22:58:00-06:00
- **Completed:** 2026-11-29T23:57:47-06:00 (about 60 min, much of it e2e and full unit runs)
- **Tasks:** 3 of 3
- **Files changed:** 13 in the three task commits and one format commit, plus deferred-items.md and this summary

## What was done

**Task 1 (tracer).** The tests came first (RED below). Then:
- `offlineBoot.ts` holds `OfflineBootError` and `isOfflineBoot`. `guard.ts` re-exports both. A file of its own lets the boundary check the error without loading the session code, which the routes load lazily.
- `guard.ts` has one `checkSession()`. Until the document's first answer, it throws `OfflineBootError` when `navigator.onLine` is false (it then asks nothing) or when the check fails with an `HttpError` of kind `network`. Any other answer or failure marks the boot as answered and keeps today's behavior. `requireSessionLoader` and `redirectIfSignedInLoader` use it; the sign-in loader still swallows every other failure.
- `offlineBootLoader` is the loader of a new pathless route above the four sign-in routes and their in-frame boundary. It shares the one session request with the child loader and does nothing after the first answer. Without it, an offline boot on `/admin/login` would land in the in-frame boundary, inside AuthLayout, under the update banner.
- `OfflineCard.tsx` holds the card, `OfflineScreen` (the AuthFrame in Blush, `main#main`, the title set in an effect like every admin page) and `AdminBootErrorBoundary`, which shows the offline screen for `OfflineBootError` and `AdminRootErrorBoundary` for anything else. Both admin root boundaries in `routes.tsx` use it.
- `AUTH_COPY.offline` has the six W3 strings, word for word.

**Task 2.** `OfflineCard` takes `pending` and `failed`. Pending shows "Checking" (Button `pending`: busy, ignores presses, keeps focus) and clears the status line, so each failure is read again. Failed shows "Still no signal. Check your mobile data or Wi-Fi, then try again." in the `<p role="status">` (Small, `--ink-muted`, `offlineStatusClasses`). `OfflineScreen` keeps the route error that was on screen at the press: the same error means the check is running, a new error means it failed, and an answer replaces the screen. Try Again calls `useRevalidator().revalidate()`. Nothing listens for the `online` event or a timer.

**Task 3.** `Phase14Demos` adds `offline-card-rest`, `offline-card-pending` and `offline-card-retry-failed` in Blush, with an h2 title (AuthHeadingLevelContext) and no focus move. A press on the card at rest only shows its pending state. Two sweep cases check the offline screen (after a failed retry, the longest state) and the update banner at 320, 390, 820, 1440 and 1920 px.

## Evidence

- **RED, Task 1:** `guard.test.ts` and `offlineBoot.test.tsx`: 16 failed, 55 passed ("guard.isOfflineBoot is not a function", "guard.OfflineBootError is not a constructor", "Unable to find role=heading and name You're offline"). The regression cases (503, a lost signal after the first answer) passed, as they describe today's behavior. e2e RED (the four new cases, chromium): 3 failed ("element(s) not found", and the offline reload sent `POST /api/v1/auth/refresh` which failed with `net::ERR_INTERNET_DISCONNECTED`); the 503 case passed, as today.
- **RED, Task 2:** `OfflineCard.test.tsx`: 5 failed, 4 passed (no "Checking" button, empty status line, `onTryAgain` never called, the two router cases timed out).
- **RED, Task 3:** `src/modules/admin/components/showcase`: 5 failed, 159 passed (the three offline cases were missing).
- **GREEN:**
  - Task 1 verify (`guard.test.ts`, `offlineBoot.test.tsx`, `ErrorBoundary.test.tsx`): 3 files, 87 of 87. `routes.test.tsx`, `source-layout`, `no-long-dash` and `src/layouts`: 6 files, 234 of 234.
  - Task 2 verify (`OfflineCard.test.tsx`, with `offlineBoot.test.tsx` and `guard.test.ts`): 3 files, 81 of 81.
  - Task 3 verify (`src/modules/admin/components/showcase`): 9 files, 164 of 164.
  - Full unit run: 475 files, 12,682 of 12,683 passed (827 s). The one failure, `AdminLayout.test.tsx` "adds the staff app tags to the head while it shows, and removes them when it leaves" (`expected null not to be null`), passed when re-run alone (81 of 81). Plan 14-24 did not touch that layout or its hook; it is recorded as a load flake in `deferred-items.md`.
  - `typecheck` exit 0; `lint` (max-warnings 0) exit 0 on every changed file and on the whole tree after Task 1; `format:check` first found Prettier layout in 3 changed files, fixed in fa994dfc, then "All matched files use Prettier code style!".
- **e2e (one invocation at a time, preflight before each):**
  - Task 1: `--grep @pwa --project chromium`: **13 passed** (46.8 s).
  - Task 2: `--grep @pwa --project chromium`: **15 passed** (1.1 min).
  - Task 3: `--grep @pwa --project chromium --project iphone`: **17 passed** (1.2 min). All 17 ran on chromium: `pwa.spec.ts` is in `chromiumOnly`, which the iphone project ignores.
  - `--grep @showcase --project chromium`: **24 passed** (4.3 min).
  - No flake was seen.
- **Budget (`npm --prefix web run build:budget`), KB, limits unchanged:**

  | When | Home | Products | Gallery | Contact | Privacy | Terms | Accessibility | Not found | Admin | Quote form | CSS |
  |---|---|---|---|---|---|---|---|---|---|---|---|
  | Before any change | 147.37 | 144.27 | 145.42 | 149.07 | 149.93 | 148.06 | 147.61 | 140.14 | 229.25 | 44.51 | 20.58 |
  | After Task 1 | 147.20 | 144.10 | 145.24 | 148.94 | 149.77 | 147.90 | 147.46 | 140.01 | 231.42 | 44.47 | 20.58 |
  | After Task 2 | 147.22 | 144.13 | 145.27 | 148.96 | 149.79 | 147.93 | 147.49 | 140.04 | 231.74 | 44.46 | 20.58 |
  | After Task 3 | 147.22 | 144.13 | 145.27 | 148.95 | 149.78 | 147.91 | 147.47 | 140.03 | 231.47 | 44.46 | 20.58 |

  The limits are 150 (public), 250 (admin), 45 (Quote form) and 35 (CSS). The offline strings are only in admin chunks; the public entry names those chunks only in the preload list of the lazy admin route table. Public JS went down about 0.15 KB, most likely because `routes.tsx` no longer imports `AdminRootErrorBoundary` from the shared entry. No build warning.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The offline-aware boundary is in the admin code, not in `ErrorBoundary.tsx`**
- **Found during:** Task 1
- **Issue:** `core/routes/ErrorBoundary.tsx` is in the public entry (the public root boundary lives there). Importing the offline screen there would pull AuthFrame, the auth copy and the card into the public graph, with about 0.07 KB of public JS left.
- **Fix:** `AdminBootErrorBoundary` in `OfflineCard.tsx` picks the offline screen or the existing `AdminRootErrorBoundary`. `ErrorBoundary.tsx` and its test are unchanged; the boundary tests are in `OfflineCard.test.tsx` and `offlineBoot.test.tsx`.
- **Commit:** 11d75f7c

**2. [Rule 3 - Blocking] A boot-check route above the sign-in routes**
- **Found during:** Task 1
- **Issue:** An error thrown by the sign-in loaders lands in the auth branch's in-frame boundary, which renders inside AuthLayout, under the update banner. The plan says the auth root boundary shows the offline screen and the banner never shows on it.
- **Fix:** a pathless route with `offlineBootLoader` and no boundary wraps the four sign-in routes. Reset password, accept invite and confirm email sit beside it, unchanged. The sign-in page still sends one refresh request at boot (a test proves it).
- **Commit:** 11d75f7c

**3. [Rule 2 - Missing] The check runs only at boot**
- **Found during:** Task 1
- **Issue:** The loaders run on every navigation, and the plan's truth (D-29) says a signal lost while a page is open replaces nothing.
- **Fix:** a module flag in `guard.ts` marks the first answer; after it the loaders behave as before. Tests load a fresh module graph for each case.
- **Commit:** 11d75f7c

### Other notes

- **e2e test order.** The Task 1 e2e cases were written and failed before the code. The Task 2 e2e cases were written after the unit RED and GREEN and passed on their first run. The Task 3 sweep cases check the layout of finished screens and passed on their first run.
- **Files outside the plan's list:** `offlineBoot.ts` and `offlineBoot.test.tsx` (above) and `docs/web/e2e.md` (the `@pwa` row lists the new cases). `pwa.recipe.ts` changed in Task 1, not Task 2, because the card's status line uses its class.
- **Format fix commit.** `format:check` found Prettier layout in three changed files after the three task commits; fa994dfc fixes it with no change in behavior (the three test files re-ran green).
- **Stdin.** I once ran a pointless `python -I -` with `< /dev/null` by mistake (it reads stdin). It hung and moved to the background (task bm2qq02ty). My attempt to stop that process, which I started, was refused by the permission system, and at 23:57 it was still running. It touches no file, port or database. The task commit messages used `git commit -F -` with a heredoc, which returned at once.

## Items for the owner and for later plans

- **Timeout and cancel are not "offline" (plan rule, for `/gsd-ui-review 14`).** A session check that times out, or is cancelled, shows the admin error screen (or the sign-in form on `/admin/login`), not the offline screen. Recommendation: keep it. A timeout means the server may be slow, and the error screen's Reload Page fits that case.
- **Email links opened with no signal.** Reset password, accept invite and confirm email have no session check, so they do not show the offline screen; they show their own failure when their request fails. Recommendation: leave as is, because these links come from an email and are opened with a signal. The owner may decide otherwise at the UI review.
- **UI review (`/gsd-ui-review 14`, D-33).** Look at the offline card in the showcase (`offline-card-rest`, `offline-card-pending`, `offline-card-retry-failed` under Feedback) and on the real screen at 320 and 1440 px. The words "Checking" and "Still no signal..." and "no automatic retry" are D-33 working defaults.
- **Device pass (plan 14-28).** Open the installed app on an iPhone in flight mode: the offline screen should show; then turn the signal on and press Try Again.
- **Review pack item (i).** The built offline screen reads exactly "CSPS Admin" / "You're offline" / "Orders and payments need a connection. Try again when you have signal." / "Try Again" (pending "Checking") / "Still no signal. Check your mobile data or Wi-Fi, then try again." and the title "You're offline · CSPS Admin", as in the UI-SPEC.

## Known Stubs

None.

## Threat Flags

None new. T-14-47: the offline screen shows no data, stores nothing, and the worker keeps no `/api` answer (the 14-22 cache case still passes). T-14-48: only a network failure or `navigator.onLine` false counts; a 503 keeps the error screen (unit, route and e2e cases). T-14-SC: no package was added.

## Self-Check: PASSED

All four created files exist (`offlineBoot.ts`, `offlineBoot.test.tsx`, `OfflineCard.tsx`, `OfflineCard.test.tsx`), and the four commits (11d75f7c, 5c4a2db7, d890c481, fa994dfc) are on the branch. `git rev-list --count 3e0a417c..HEAD` is 4.
