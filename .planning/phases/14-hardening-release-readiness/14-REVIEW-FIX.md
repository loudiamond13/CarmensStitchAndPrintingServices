---
phase: 14-hardening-release-readiness
created: 2026-11-30T01:13:18-06:00
updated: 2026-11-30T01:13:18-06:00
fixed_at: 2026-11-30T01:13:18-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
findings_in_scope: 10
fixed: 8
skipped: 1
accepted_by_owner: 1
status: all_resolved
---

# Phase 14: Code Review Fix Report (wave 5)

*Created: 2026-11-30T01:13:18-06:00 · Updated: 2026-11-30T01:13:18-06:00*

**Fixed at:** 2026-11-30
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md` (wave 5, plan 14-24, diff 3e0a417c..HEAD at review time)
**Iteration:** 1 (wave 5; this file replaces the wave 4 report, which is in git history at commit 293d556e)

**Summary:**
- Findings in scope: 10 (WR-01 to WR-06, IN-01 to IN-04)
- Fixed: 8 (WR-01 to WR-05, IN-01, IN-02, IN-04)
- Accepted by the owner: 1 (WR-06, D-113)
- No change, by instruction: 1 (IN-03, counted as skipped; noted for the owner's UI review, D-33)
- Every finding has an outcome below.

Work ran inside the phase worktree (`.claude/worktrees/p14`, branch `gsd/phase-14-hardening-release-readiness`), with no extra worktree. Each fix is one commit. Before each one, `gitleaks protect --staged` ran on the staged change (no leaks each time), and the staged diff was checked for local paths, emails, machine names and long dashes (none). No package, limit value, schema or GitHub setting was changed, and no public-bundle code was added.

## Outcomes

| Finding | Outcome | Commit |
|---|---|---|
| WR-01 | fixed: requires human verification (logic change) | ec5d9dc1 |
| WR-02 | fixed: requires human verification (logic change) | aaf7f33a |
| WR-03 | fixed: requires human verification (state change) | 431922d5 |
| WR-04 | fixed | a7d0f0bb |
| WR-05 | fixed | 16b6a587 |
| WR-06 | accepted by the owner (D-113, 2026-11-30): the three email-link pages keep their own failure | none |
| IN-01 | fixed | 8cd07748 |
| IN-02 | fixed | 9fe1d8b6 |
| IN-03 | no change: UI-SPEC W3 defines any no-answer as the offline screen; noted for the owner's UI review (D-33) | none |
| IN-04 | fixed | 5302c807 |

## Fixed Issues

### WR-01: `bootAnswered` was set on failures that are not answers

**Files modified:** `web/src/modules/admin/guard.ts`, `web/src/modules/admin/guard.test.ts`
**Commit:** ec5d9dc1
**Applied fix:** the first session check marks the boot as answered only when the server answered: a success, an `HttpError` of kind `http` (any status) or `parse`. A `timeout`, an `aborted` check and a failure that is not an `HttpError` (for example a Web Locks failure) leave the flag unset, so the next check still runs the offline test. As the owner ruled (D-112), a boot timeout or cancel still shows today's admin error screen ("Reload Page"), or opens the sign-in form on `/admin/login`. It does not turn into the offline screen.
**Note:** the brief named timeout and cancel. The review also listed a non-`HttpError` failure, which is not a server answer either, so it is treated the same way. That keeps the flag's rule simple: only a server answer switches the check off.
**Tests (red first):** 4 new cases failed on the old code (`expected false to be true`):
- a timeout, a cancel or a non-`HttpError` failure at boot, then a check with no answer: still the offline screen;
- a timeout on the sign-in page opens the form, then the boot-check route still shows the offline screen on a check with no answer.

The 503 case is now a table with a `parse` row: both still count as the first answer. Green: `guard.test.ts` and `offlineBoot.test.tsx`, 77 of 77.

### WR-02: Try Again never asked the server while `navigator.onLine` read false

**Files modified:** `web/src/modules/admin/offlineBoot.ts`, `web/src/modules/admin/guard.ts`, `web/src/modules/admin/components/OfflineCard.tsx`, `web/src/modules/admin/guard.test.ts`, `web/src/modules/admin/offlineBoot.test.tsx`, `web/e2e/pwa.spec.ts`, `docs/web/e2e.md`
**Commit:** aaf7f33a
**Applied fix:**
- `offlineBoot.ts` has `markRetry()` and `retryWasPressed()`. The offline screen calls `markRetry()` on each Try Again press.
- After a press, the boot check skips the `navigator.onLine` shortcut and asks the server every time. A stale "offline" reading can no longer keep anyone on the offline screen. With no signal, the request fails at once as a network failure, so the screen still says "Still no signal".
- The first open still goes straight to the offline screen when `navigator.onLine` is false, without a request (UI-SPEC W3).
- There is still no automatic retry: nothing but a press calls the check.
- The flag stays set once pressed. It is not used up per call, because a retry on `/admin/login` runs two loaders (the boot-check route and the sign-in loader) that share one session request.

**Tests (red first):**
- guard: after `markRetry()`, with the device offline, the check calls `ensureSession` (red: `boot.markRetry is not a function`).
- real routes: with `navigator.onLine` stuck at false, Try Again asks the server. It says "Still no signal" while the server cannot be reached, and opens the sign-in form once it answers (red: `expected +0 to be 1`, no request was sent).
- The old route case "still offline ... probe.count toBe(0)" locked in the shortcut for a retry. It now counts one request per press.
- The two e2e Try Again cases now expect the failed refresh request (`guard.expectFailure`) that the retry sends with no signal. The `@pwa` row in `docs/web/e2e.md` says so.

Green: `guard.test.ts`, `offlineBoot.test.tsx` and `OfflineCard.test.tsx`, 88 of 88.

### WR-03: "Checking" could stick, because pending was read from error identity

**Files modified:** `web/src/modules/admin/components/OfflineCard.tsx`, `web/src/modules/admin/components/OfflineCard.test.tsx`
**Commit:** 431922d5
**Applied fix:**
- `OfflineScreen` no longer compares route errors. Pending is `revalidator.state !== 'idle'`.
- Failed means Try Again was pressed and the revalidation has ended while the offline screen is still up.
- An answer replaces the screen with the asked route, so failed never shows then.
- The press count is set inside `startTransition`, in the same event as `revalidate()`. React Router sets its "loading" state in a transition too, so both appear in the same render, and a press never shows as failed before the check starts.
- **Double presses:** a press is ignored while checking. A ref also ignores a second press that comes before the first one has rendered. That ref clears itself on the next render, so it cannot stick.
- **Unmounting:** nothing updates state after a press. There is no timer, promise callback or listener, so nothing runs after the screen goes away.

**Tests (red first):**
- A loader that throws the same error object each time. On the old code the second press left "Checking" stuck (the test timed out after 5 s). Now each press ends with "Try Again", focus on it and the status line read.
- A double press inside one `act` checks once. The old code checked twice (`expected "vi.fn()" to be called 2 times, but got 3 times`).

Green: `OfflineCard.test.tsx` and `offlineBoot.test.tsx`, 20 of 20. The earlier cases (pending "Checking", the line cleared during a second check, focus kept) still pass.

### WR-04: e2e race after `setOffline(false)`

**Files modified:** `web/e2e/pwa.spec.ts`
**Commit:** a7d0f0bb
**Applied fix:** `withNoSignal` waits for `navigator.onLine` to be true in the page (`page.waitForFunction('navigator.onLine')`) after `setOffline(false)`, before the next Try Again click. The string form keeps the e2e lint rules happy (no DOM types in the e2e config). The wait runs only when the work passed, so it cannot hide the real failure.

### WR-05: the "never checks again by itself" test could pass for the wrong reason

**Files modified:** `web/src/modules/admin/components/OfflineCard.test.tsx`
**Commit:** 16b6a587
**Applied fix:**
- The test first waits for the screen's effects to run (the title "You're offline · CSPS Admin" is set in one).
- Inside an async `act`, it then fires `online` and `visibilitychange` and advances fake timers by 30 minutes with `advanceTimersByTimeAsync`, which also lets the microtasks run. A second async `act` advances 1 more second.
- Only then does it check: still one loader call, the offline h1 still shown, and no "Sign in" heading.

**Proof that it can fail:**
- With a temporary `online` listener in `OfflineScreen` that called `revalidate()`, the old test still passed. The real gap was that it fired the event before the screen's effects had run.
- The new test failed: `expected "vi.fn()" to be called 1 times, but got 2 times`.
- A temporary 2-minute timer retry also failed it, with the same message.
- Both were removed. `OfflineCard.tsx` matched the committed file again (`git diff` empty), and the test passes (11 of 11).

### IN-01: same-folder imports used `@/`

**Files modified:** `web/src/modules/admin/components/OfflineCard.tsx`
**Commit:** 8cd07748
**Applied fix:** `AuthFrame` and `AuthHeader` are imported with `./`. `authCopy` and `offlineBoot` sit in the parent folder and keep `@/`.

### IN-02: test-only re-exports, and a stale routes header

**Files modified:** `web/src/modules/admin/guard.ts`, `web/src/modules/admin/guard.test.ts`, `web/src/modules/admin/routes.tsx`
**Commit:** 9fe1d8b6
**Applied fix:**
- `guard.ts` no longer re-exports `OfflineBootError` and `isOfflineBoot`.
- The guard tests import them from `offlineBoot.ts`, loaded fresh in the same module graph as the fresh guard (17 references).
- The `routes.tsx` header now says:
  - the four sign-in routes sit under a pathless route whose loader is the offline boot check (W3);
  - the three email-link pages have no session check and keep their own failure with no signal (D-113).
- The old line also said every route's loader sends a live session to /admin, which was not true for those three pages.

### IN-04: the e2e sweep selector depended on markup shape

**Files modified:** `web/e2e/pwa.spec.ts`
**Commit:** 5302c807
**Applied fix:**
- `OFFLINE_CARD_FIT` finds the h1 "You're offline" and the Try Again button in `main#main` by their text. It takes the smallest element that holds both as the card, so a wrapper added in `AuthFrame` does not break it.
- When either is missing, it returns a `missing` note that shows in the assertion diff, instead of throwing a TypeError.
- No app code changed (no new test id), as the brief asked.
- The sub-pixel width check was left as it is, so no check was loosened.

## Not changed

### WR-06: the email-link pages are outside the boot check

**File:** `web/src/modules/admin/routes.tsx:251-260`
**Outcome:** accepted by the owner (D-113, 2026-11-30): the three email-link pages keep their own failure. No code change. People open these links from an email while they have signal. The routes header now records this (IN-02).

### IN-03: a down server, a bad certificate or a blocked request also reads as "no signal"

**File:** `web/src/modules/admin/guard.ts`
**Outcome:** no change. UI-SPEC W3 defines any no-answer as the offline screen. This is noted for the owner's UI review (D-33): the failed-retry line "Still no signal. Check your mobile data or Wi-Fi, then try again." could send staff to the wrong fix when the server, not the phone, is the problem.

## Public JS budget (`npm --prefix web run build:budget`)

Run once, after the last commit. No limit was moved. "Before" is the 14-24 SUMMARY's last row (after Task 3).

| Measure | Before (14-24) | After these fixes | Limit |
|---|---|---|---|
| public JS (home) | 147.22 KB | 147.25 KB | 150.00 KB |
| public JS (products) | 144.13 KB | 144.15 KB | 150.00 KB |
| public JS (gallery) | 145.27 KB | 145.29 KB | 150.00 KB |
| public JS (contact) | 148.95 KB | 148.98 KB | 150.00 KB |
| public JS (privacy) | 149.78 KB | 149.81 KB | 150.00 KB |
| public JS (terms) | 147.91 KB | 147.95 KB | 150.00 KB |
| public JS (accessibility) | 147.47 KB | 147.50 KB | 150.00 KB |
| public JS (notFound) | 140.03 KB | 140.05 KB | 150.00 KB |
| admin JS | 231.47 KB | 231.60 KB | 250.00 KB |
| Quote form | 44.46 KB | 44.47 KB | 45.00 KB |
| CSS | 20.58 KB | 20.58 KB | 35.00 KB |

- Every row is "ok" and the build exits 0. Privacy is 149.81 of 150.00 KB (0.19 KB left).
- All the changed app code is in admin chunks. The 0.02 to 0.04 KB rise in the public rows comes from the lazy admin chunk names that the public entry lists: admin edits change their hashes. The admin row rose 0.13 KB (the retry flag, the transition and the press guard).

## Checks and where they ran

All checks ran in the phase worktree (`.claude/worktrees/p14`), not the main checkout.

- **Unit tests, the touched files and the layout gates:** `guard.test.ts`, `offlineBoot.test.tsx`, `OfflineCard.test.tsx`, `routes.test.tsx`, `Phase14Demos.test.tsx`, `no-long-dash.node.test.ts` and `source-layout.node.test.ts`: 7 files, **200 of 200** pass. Each red run is quoted under its finding.
- **Type check:** `npm --prefix web run typecheck` exits 0 (app, node and reference configs).
- **Lint:** `npm --prefix web run lint` exits 0 (`eslint . --max-warnings 0`). The first form of the WR-04 wait (`() => navigator.onLine`) hit `no-unsafe-return` in the e2e config. It was changed to the string form before its commit.
- **Prettier:** `npm --prefix web run format:check`: "All matched files use Prettier code style!" (exit 0).
- **Playwright:** the preflight showed ports 5180, 5115, 7028 and 5199 free, with no other project's test processes. Then one run: `npm --prefix web run e2e -- --grep @pwa --project chromium`, which seeds CSPS_E2E, rebuilds `.e2e-dist` and runs `playwright test --grep @pwa --project chromium`. Result: **17 passed (1.4 min)**, exit 0.
  - The brief named `npx playwright test` directly. That would have tested the old `.e2e-dist` bundle without these fixes, so the project's `e2e` wrapper ran it with the same filter.
  - No test failed, so no flake was recorded.
- **After the run:** the preflight lists no dev or test process, and the four ports are free. No background shell of this fixer is left running.
- The full unit suite and the full e2e suite were not run, as instructed.

## For the owner

- **WR-01, WR-02, WR-03:** logic and state changes, covered by unit and route tests and the `@pwa` e2e cases. One look on a real phone during the D-10 device pass would confirm them: open the installed app in flight mode, turn the signal back on, and press Try Again at once. It should open the sign-in page, even if the phone still says it is offline for a moment.
- **WR-01 note:** a failure that is not an `HttpError` (for example a Web Locks failure) is also not counted as an answer. It is not a server answer, the same as a timeout.
- **IN-03:** for `/gsd-ui-review 14` (D-33). Should the failed-retry line stay "Still no signal...", or become a neutral "Still no connection to the server..."?

---

_Fixed: 2026-11-30T01:13:18-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
