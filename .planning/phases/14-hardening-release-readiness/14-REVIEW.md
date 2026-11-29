---
phase: 14-hardening-release-readiness
created: 2026-11-29T17:10:00-06:00
updated: 2026-11-29T17:10:00-06:00
reviewed: 2026-11-29T17:10:00-06:00
depth: standard
scope: wave 4 (plans 14-23, 14-18), diff 818ab9fe..HEAD
files_reviewed: 29
files_reviewed_list:
  - docs/web/e2e.md
  - web/e2e/a11y-rulings.spec.ts
  - web/e2e/auth-overflow.spec.ts
  - web/e2e/expenses-sweep.spec.ts
  - web/e2e/fixture-selftest.spec.ts
  - web/e2e/fixtures.ts
  - web/e2e/focus.ts
  - web/e2e/pwa.spec.ts
  - web/e2e/shell.spec.ts
  - web/e2e/showcase.spec.ts
  - web/e2e/target-size.spec.ts
  - web/src/layouts/AdminLayout.test.tsx
  - web/src/layouts/AdminLayout.tsx
  - web/src/layouts/AuthLayout.test.tsx
  - web/src/layouts/AuthLayout.tsx
  - web/src/modules/admin/components/UpdateBanner.test.tsx
  - web/src/modules/admin/components/UpdateBanner.tsx
  - web/src/modules/admin/components/pwa.recipe.ts
  - web/src/modules/admin/components/showcase/Phase14Demos.test.tsx
  - web/src/modules/admin/components/showcase/Phase14Demos.tsx
  - web/src/modules/admin/components/showcase/ShowcaseDemos.tsx
  - web/src/modules/admin/components/showcase/showcase.recipe.ts
  - web/src/modules/admin/copy.ts
  - web/src/modules/admin/hooks/useAppUpdate.test.ts
  - web/src/modules/admin/hooks/useAppUpdate.ts
  - web/src/modules/public/components/QuoteForm.test.tsx
  - web/src/modules/public/components/QuoteForm.tsx
  - web/src/modules/public/components/SiteFooter.tsx
  - web/src/test/pwaRegisterStub.ts
findings:
  critical: 0
  warning: 2
  info: 4
  total: 6
status: issues_found
---

# Phase 14: Code Review Report (wave 4)

*Created: 2026-11-29T17:10:00-06:00 · Updated: 2026-11-29T17:10:00-06:00*

**Reviewed:** 2026-11-29
**Depth:** standard
**Files Reviewed:** 29
**Status:** issues_found

## Summary

Wave 4 added the staff "new version" banner (14-23) and the Firefox, WebKit and showcase fixes for the full e2e suite (14-18). Nothing here is a blocker. The two warnings are a test that can pass without checking all of its stops, and a Reload that can be dropped on a slow device.

The focus items hold up:

- **Firefox font ignore (`fixtures.ts` 95-99, 158-167, 208-210).** The ignore is tight enough.
  - The regex is anchored on the whole message, so a prefix, a suffix or a missing `[JavaScript Error: ...]` wrapper is still a finding.
  - It needs Firefox, console type `error` and status 2152398850.
  - The source is checked as a parsed URL against the app's own origin. `https://<host>.example.invalid/...` and `https://example.invalid/...` fail the origin check.
  - A `/assets/../x.woff2` source is folded to `/x.woff2` by the URL parser, so the `/assets/` rule fails. The pathname must match `^/assets/[\w.-]+\.woff2$`.
  - The self-tests cover host, lookalike host, `/fonts/`, dot-dot, `.woff`, a `.js` file, another status, extra trailing text, a prefix and a missing wrapper, and they prove the real Firefox line is ignored. Only small gaps remain (IN-01).
- **sw.js lock and restore (`pwa.spec.ts` 215-250).** Safe on failure.
  - The built file is read inside the lock, after any leftover `// e2e new version` line is stripped.
  - The restore runs in `finally`.
  - A killed run leaves the line in place, and the next update test strips it under the lock.
  - A waiter that times out throws before it touches the file.
  - The heartbeat keeps a long holder from being taken over.
  - `web/.locks/` and `web/.e2e-dist/` are git-ignored.
- **Two-tab rule (`useAppUpdate.ts`).** I checked the plugin's own register code in `node_modules/vite-plugin-pwa/dist/client/build/register.js`. `onNeedReload` runs on `controlling` in every tab that saw `waiting`, and `updateServiceWorker` only sends skip-waiting. So the `reloadAsked` flag is what keeps tab B from reloading, and it works. A plain reload when nothing waits is right.
- **Banner a11y.** The polite region is always mounted and empty until a version waits, and it has no role. The section is a named region. The banner never takes focus. It has no close button. The Reload target is 44 px (checked in the e2e 320 px case), and motion is off under `prefers-reduced-motion`. Axe runs in both themes in jsdom, and the showcase cases run in both themes in the browser. It sits after the Topbar and before `main`, and after the skip link on the sign-in screens, so the skip link stays the first stop.
- **OR-4.** No em dash, en dash or similar character in any added line under `web/`. No `console.log`, `debugger`, `.only`, `.skip` or TODO added.
- **Test weakening.** None found.
  - The 30 s waits only grow, as D-70 allows. The shell sweep also gained an h1 check for the showcase.
  - The D-05 split walk is stricter than before for parts 1 to 7: each must reach the next part's first section.
  - The old single walk ended at the first native date field in Chromium and Firefox. The new one counts repeated Tab presses on one element as one stop.
  - Part 8 is the one soft spot (WR-01).

## Warnings

### WR-01: The last D-05 showcase part accepts "revisit" as proof that the walk went round

**File:** `web/e2e/a11y-rulings.spec.ts:144-153, 238-243`
**Issue:** Parts 1 to 7 must end with `after`, which proves they reached the next part's first section. Part 8 accepts `before` or `revisit`.
- `revisit` is also what the walk reports when the same element holds focus for more than 4 presses (line 148).
- Firefox does this at the real end of the page, so the case is needed. But a keyboard trap or a stuck control anywhere in part 8's range gives the same result.
- That would end the walk early, report 'revisit', and pass with the rest of the part unchecked. `hidden` is only filled for stops that were reached.

**Fix:** For the last part, record the last stop's key and compare it with the last tabbable element of the page (the same filter as `COUNT_TABBABLE`, in document order). Accept 'revisit' only when the walk stopped on that element. Chromium and WebKit would still be expected to end on `before`.

```ts
// in tabThrough, when the walk ends by repeats > 4
const lastTabbable = await page.evaluate<string | null>(LAST_TABBABLE_KEY); // sets data-e2e-focus the same way READ_FOCUS does
expect(last).toBe(lastTabbable);
```

### WR-02: A Reload can be dropped when the new worker takes over after 5 seconds

**File:** `web/src/modules/admin/hooks/useAppUpdate.ts:131-143`
**Issue:** The press sets `reloadAsked = true` and starts a 5 second timer. That timer clears `reloadAsked` as well as the pending look of the button. The reload itself only happens later, when the plugin reports `controlling` (the `onNeedReload` callback).
- On a slow phone or a busy worker, activation can take longer than 5 seconds.
- Then the new worker takes over the tab, `onNeedReload` runs with `reloadAsked === false`, and the tab never reloads.
- The button has already gone back to "Reload". The person sees nothing happen. The tab now runs old scripts under the new worker (the case D-14 wants to avoid).
- The next press recovers, because nothing waits any more and it does a plain reload. But the first press looks broken.

**Fix:** Keep the 5 second timer for the button only. Leave `reloadAsked` set until the next press resets it, or until `onNeedReload` consumes it. This is safe because `controlling` fires once per takeover, and a cancelled leave prompt cannot trigger a second one.

```ts
window.setTimeout(() => {
  publish({ ...snapshot, pending: false });
}, PENDING_RESET_MS);
```

Update the "5 seconds" unit test to also check that an `onNeedReload` after the timer still reloads the tab that asked.

## Info

### IN-01: The Firefox font ignore is a little wider than its doc says, and two negative cases are not tested

**File:** `web/e2e/fixtures.ts:99, 158-167`; `docs/web/e2e.md` (the "What the guard ignores" table)
**Issue:** The doc says each line is matched "word for word". Three details are looser:
- Any font family name is accepted (`"[^"]+"`), not only Archivo Variable.
- A source with a query or fragment passes (`.../a.woff2?x=1`), because only the pathname is checked.
- No self-test proves that the same words with console type `warning` stay a finding in Firefox, or that a query string does.

No lookalike host or path gets through. This is wording and coverage only.

**Fix:** In `isAbortedSelfHostedFontLine`, also require `url.search === '' && url.hash === ''`, or say in the doc that the family name and query are not pinned. Add the two negative lines to the "still a finding" self-test.

### IN-02: The sign-in page scrolls by the banner's height when the banner shows

**File:** `web/src/layouts/AuthLayout.tsx:34-36`; `web/src/components/layout/layout.recipe.ts:44-49`
**Issue:** The banner sits above `AuthFrame`, and the frame is `min-h-dvh`. With the banner shown, the page is one banner taller than the window. S1 and the other sign-in screens get a small vertical scroll that is not there otherwise. D-33 asks for the banner on the sign-in screens, and no test measures this.

**Fix:** Either accept it and note it for the `/gsd-ui-review 14` pass, or take the banner's height off the frame, for example `AuthFrame` as `min-h-[calc(100dvh-var(--update-banner-h,0px))]`. This is for the owner to decide.

### IN-03: The Staff Login tap area covers 6 px of the Legal links next to it

**File:** `web/src/modules/public/components/SiteFooter.tsx:124`, `web/src/components/actions/button.recipe.ts:105-107`
**Issue:** `hitAreaClasses` adds a 44 px `::before` to a 16 px link. That reaches 14 px past each edge. It is positioned, so it paints above the non-positioned Legal links.
- Full footer: the Legal row is 8 px above the Staff row. The overlap is 6 px of each Legal link's bottom edge wherever the two overlap sideways. This happens on a phone, where the Staff link wraps to the left under the Legal links.
- Base footer: the Legal row is 8 px below the Staff row. The same 6 px overlap applies.

This comes from the code and was not measured. The new e2e case only checks that the 44 px square around the link hits the link, not that it steals from its neighbours. The Legal links keep about 38 px of their own area, so this is minor.

**Fix:** Either raise the gap between the two rows to 14 px or more (`mb-4` or `mt-4`), or add a second assertion to the target-size case that the points 1 px inside each Legal link still hit that link.

### IN-04: The showcase now holds five regions with the same name

**File:** `web/src/modules/admin/components/showcase/Phase14Demos.tsx:35-52`
**Issue:** The five demo banners are each a `region` named "A new version is available.". On `/admin/components` the real banner can add a sixth. Axe's `landmark-unique` rule would flag this, but it is a best-practice rule and not in the WCAG A/AA tag set the project runs, so no test fails. It is only a showcase page.

**Fix:** None needed for WCAG. If the showcase is ever run with best-practice rules, give the demo store an optional label and name each region by its case.

---

_Reviewed: 2026-11-29T17:10:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
