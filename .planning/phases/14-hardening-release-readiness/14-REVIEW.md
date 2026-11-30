---
phase: 14-hardening-release-readiness
created: 2026-11-30T00:08:00-06:00
updated: 2026-11-30T00:08:00-06:00
reviewed: 2026-11-30T00:08:00-06:00
depth: standard
scope: wave 5 (plan 14-24), diff 3e0a417c..HEAD
files_reviewed: 13
files_reviewed_list:
  - docs/web/e2e.md
  - web/e2e/pwa.spec.ts
  - web/src/modules/admin/authCopy.ts
  - web/src/modules/admin/components/OfflineCard.test.tsx
  - web/src/modules/admin/components/OfflineCard.tsx
  - web/src/modules/admin/components/pwa.recipe.ts
  - web/src/modules/admin/components/showcase/Phase14Demos.test.tsx
  - web/src/modules/admin/components/showcase/Phase14Demos.tsx
  - web/src/modules/admin/guard.test.ts
  - web/src/modules/admin/guard.ts
  - web/src/modules/admin/offlineBoot.test.tsx
  - web/src/modules/admin/offlineBoot.ts
  - web/src/modules/admin/routes.tsx
findings:
  critical: 0
  warning: 6
  info: 4
  total: 10
status: issues_found
---

# Phase 14: Code Review Report (wave 5)

*Created: 2026-11-30T00:08:00-06:00 · Updated: 2026-11-30T00:08:00-06:00*

**Reviewed:** 2026-11-30
**Depth:** standard
**Scope:** plan 14-24, the offline screen (diff `3e0a417c..HEAD`)
**Files Reviewed:** 13
**Status:** issues_found

## Summary

I read all 13 files and the code they call: `session.ts`, `httpClient.ts`, `Button.tsx`, `AuthFrame.tsx`, `AuthLayout.tsx`, `ErrorBoundary.tsx` and `router.tsx`. I did not run any test, build or browser, as asked.

The core design holds up:

- A server answer (a 503 included) is not read as offline. Only `HttpError.kind === 'network'` or `navigator.onLine === false` is.
- The check stops once `bootAnswered` is set.
- No storage, timer or `online` listener exists.
- Parallel loaders cannot show the wrong boundary. When both the boot route and the sign-in route throw, the outermost error renders, which is the root boundary.
- The public entry does not import `OfflineCard`, `offlineBoot` or `guard`. Only `routes.tsx` does, and that file loads lazily.
- There is no em dash or en dash in the diff.
- `fetch` is only touched in `core/api/http`.

There are no blockers. The warnings are:

- the first-answer flag is set on non-answers;
- Try Again trusts `navigator.onLine`;
- a "Checking" state that can stick;
- two e2e/unit tests that can flake or false-pass;
- the email-link pages not covered by the boot check.

## Critical Issues

None.

## Warnings

### WR-01: `bootAnswered` is set on failures that are not answers (timeout, cancel, any other throw)

**File:** `web/src/modules/admin/guard.ts:13-14, 35-41`
**Issue:** The flag's comment says it is "set once the document's first session check gets any answer". The `catch` sets it for every error that is not `kind === 'network'`. A `timeout`, an `aborted` check and a non-`HttpError` throw (for example a Web Locks failure in `refreshSession`) are not server answers. After one of them, `checkSession` never asks the offline question again for the rest of the document.

The common real-world "no signal" case, bars showing but no data, is a hung request. That case ends in a `timeout` after 30 s (`defaultTimeoutMs`), not a `network` error. It then gets the generic error screen. On `/admin/login`, `redirectIfSignedInLoader` swallows it and opens the sign-in form. The flag is then true, so a later offline load of the same document is never shown the offline screen.

The SUMMARY records "timeout is not offline" as an owner item, but the flag mismatch is a separate defect. No unit test covers the timeout case and the flag together. Only the 503 case is checked ("a server answer at boot also counts").

**Fix:** Set the flag only when a real answer came back. That means success, or an `HttpError` with `kind` `http` or `parse`:
```ts
const gotAnswer = isHttpError(error) && (error.kind === 'http' || error.kind === 'parse');
if (isHttpError(error) && error.kind === 'network') throw new OfflineBootError();
if (gotAnswer) bootAnswered = true;
throw error;
```
Add a guard test: after a `timeout` at boot, a later `network` failure still shows the offline screen. Ask the owner whether a `timeout` should itself count as offline (UI-SPEC W3 says "no answer at all"), and record the ruling.

### WR-02: Try Again never asks the server while `navigator.onLine` reads false

**File:** `web/src/modules/admin/guard.ts:28-30`
**Issue:** `checkSession` throws `OfflineBootError` before any request when `navigator.onLine` is false. The retry button runs the same code. On some phones and browsers `onLine` stays false for a short while after the network returns, or stays stale after a Wi-Fi to mobile data switch. During that time Try Again does nothing, and reloading the page does nothing either. The person sees "Still no signal" while the signal is back. The boot shortcut is in the spec. A press by the person is a clear request to ask for real, and it should not use the shortcut. The unit test "still offline ... probe.count toBe(0)" locks in the shortcut for a retry as well.

**Fix:** Let a retry skip the `onLine` check. Add an options flag, or a module flag that the boundary sets:
```ts
export function markUserRetry(): void { skipOnlineHint = true; }
// in checkSession: if (!skipOnlineHint && !deviceIsOnline()) throw new OfflineBootError();
// reset skipOnlineHint after one check
```
Keep the boot shortcut. Update the unit and e2e cases to match.

### WR-03: "Checking" can stick, because `pending` is read from error identity

**File:** `web/src/modules/admin/components/OfflineCard.tsx:66-75`
**Issue:** `pending = pressedOn !== undefined && error === pressedOn`. The screen is pending whenever the route error is still the one that was on screen at the press. The screen does not read `revalidator.state`. If a revalidation ends without a new `OfflineBootError` instance, `pending` stays true. Then `Button` ignores every press (`aria-disabled`), and the only exit is a manual reload. Cases where this can happen:

- the revalidation is interrupted by another navigation (browser back or forward);
- a loader throws a cached error object;
- a future loader change reuses one error instance.

Today each failed check builds a new `OfflineBootError`, so it works. It depends on that detail with no guard, and no test covers the stuck case.

**Fix:** Make pending depend on the real revalidation state too:
```ts
const checking = revalidator.state !== 'idle';
const pending = pressedOn !== undefined && (checking || error === pressedOn && checking);
const failed = pressedOn !== undefined && !checking && error !== pressedOn;
```
Or reset `pressedOn` to `undefined` when `revalidator.state` returns to `idle` with the same error. Add a test where the loader rejects with the same error object.

### WR-04: e2e race after `setOffline(false)` can make "Try Again with the signal back" flaky

**File:** `web/e2e/pwa.spec.ts:477-486, 530-538` (`withNoSignal` and the two "signal back" tests)
**Issue:** `withNoSignal` ends with `context.setOffline(false)`. The next line clicks Try Again right away. The guard reads `navigator.onLine`, which the renderer updates asynchronously after the context change. If the click lands before `onLine` flips, the check throws the offline error again without a request. The test then waits for "Sign In" or the Admin navigation, which never comes. A click is not retried. This is the same root cause as WR-02, and it will show up under load or `--repeat-each`.

**Fix:** Wait for the signal before the click:
```ts
await page.waitForFunction(() => navigator.onLine);
await page.getByRole('button', { name: 'Try Again' }).click();
```
Put this in `withNoSignal` after `setOffline(false)`. If WR-02 is fixed, the race goes away for the app too, but the wait is still cheap protection.

### WR-05: The "never checks again by itself" unit test can pass for the wrong reason

**File:** `web/src/modules/admin/components/OfflineCard.test.tsx:172-188`
**Issue:** The test fires `online` and `visibilitychange`, advances fake timers by 5 minutes inside a synchronous `act`, then immediately asserts `loader` was called once. A retry through `revalidate()` calls the loader asynchronously (the router starts its navigation in a microtask, after the lazy chain). The assertion runs before that can happen, so the test would pass even if a listener did start a retry. The test proves very little about D-33.

**Fix:** Use an async act and let pending work flush before asserting:
```ts
await act(async () => {
  window.dispatchEvent(new Event('online'));
  document.dispatchEvent(new Event('visibilitychange'));
  await vi.advanceTimersByTimeAsync(5 * 60_000);
});
expect(loader).toHaveBeenCalledTimes(1);
```
To prove the test can fail, run it once against a temporary `online` listener and watch it go red.

### WR-06: The email-link pages (reset password, accept invite, confirm email) are outside the boot check

**File:** `web/src/modules/admin/routes.tsx:251-260`
**Issue:** The UI-SPEC W3 rule and its Layout Contract say any `/admin/*` document opened with no connection shows the offline screen, "before any guard decision". The three pages kept in the second pathless branch have no boot check. With no signal, the app shell opens to their forms, and the person finds out only when the submit fails. The SUMMARY lists this as a deliberate choice for the owner, so it is a recorded spec deviation, not a hidden one. It is still a place where the shipped behavior differs from the signed-off UI-SPEC. A related edge: `/admin/reset-password` opened offline and then a client-side move to `/admin/login` shows the offline screen, because `bootAnswered` is still false. That is acceptable, but nothing documents it.

**Fix:** Either put the three routes under the `offlineBoot` pathless route (one added loader, no new check code), or get the owner's written ruling at `/gsd-ui-review 14` and record it as a D-number so the UI-SPEC and the code agree.

## Info

### IN-01: Same-folder imports use `@/` instead of `./`

**File:** `web/src/modules/admin/components/OfflineCard.tsx:12-15`
**Issue:** The project rule is `@/` across folders and `./` within one. `AuthFrame` and `AuthHeader` sit in the same folder as `OfflineCard.tsx` and are imported with `@/modules/admin/components/...`, while `./pwa.recipe` on line 16 uses the relative form. `Phase14Demos.tsx` imports from a sibling folder and is correct.
**Fix:** `import { AuthFrame } from './AuthFrame'; import { AuthHeader } from './AuthHeader';`

### IN-02: `guard.ts` re-exports names that only tests use, and the routes header comment is stale

**File:** `web/src/modules/admin/guard.ts:5-8`, `web/src/modules/admin/routes.tsx:11-13`
**Issue:** `export { isOfflineBoot, OfflineBootError }` is used only by `guard.test.ts`. The app code imports from `./offlineBoot` directly. The header of `routes.tsx` still describes the sign-in screens as a plain pathless `AuthLayout` branch and does not mention the new boot-check route, although a later bullet says what the loader does.
**Fix:** Drop the re-export and import from `./offlineBoot` in the tests. Add one line to the header: "the four sign-in routes sit under a pathless route whose loader is the offline boot check (W3)".

### IN-03: A down server, a bad TLS certificate or a blocked request also reads as "no signal"

**File:** `web/src/modules/admin/guard.ts:36-38`
**Issue:** `HttpError.kind === 'network'` means "no response (offline, DNS, CORS)" (`HttpError.ts:7`). A stopped API host, a refused connection or an expired certificate gives the same kind. Staff on a good connection would then read "Orders and payments need a connection... Try again when you have signal." and the status line "Check your mobile data or Wi-Fi", which sends them to the wrong fix. The UI-SPEC asks for exactly this rule, so it is not a code defect. It is worth a line in the owner's UI review.
**Fix:** No code change needed now. Add this to the D-33 list for `/gsd-ui-review 14`, or make the failed-retry line neutral ("Still no connection to the server...").

### IN-04: The 14-24 e2e sweep selector depends on markup shape

**File:** `web/e2e/pwa.spec.ts:~596-606` (`OFFLINE_CARD_FIT`)
**Issue:** `document.querySelector('main#main > div')` assumes the card is the first direct `div` child of `main`. If `AuthFrame` ever adds a wrapper, `card.querySelector('button')` is null and the evaluate throws a TypeError, not a clear assertion. The width check `scrollWidth <= clientWidth` on every `h1, p` can also fail by a sub-pixel under browser zoom or font fallback.
**Fix:** Give the card a stable hook, for example `data-ui="offline-card"` on the root `div` in `OfflineCard.tsx`, and query that. Guard against null with a clear message.

---

_Reviewed: 2026-11-30T00:08:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
