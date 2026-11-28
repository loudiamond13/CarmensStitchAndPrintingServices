---
phase: 14-hardening-release-readiness
plan: 16
subsystem: ui
tags: [reduced-motion, a11y, perf-07, playwright, vitest, budget]
created: "2026-11-28T09:25:00-06:00"
updated: "2026-11-28T09:25:00-06:00"

requires:
  - phase: 14-hardening-release-readiness
    provides: "14-06 page fades and the reduced-motion guard (D-48); 14-15 useTransitionNavigate"
provides:
  - "a source scan that fails when any animation, smooth scroll or pseudo-element transition would run under reduced motion"
  - "a browser spec that proves nothing runs under reduced motion except the pending button spinner (D-30)"
  - "docs/web/budgets.md brought up to date"
affects: [14-18, 14-26, 14-28]

actuals:
  tokens: 9000
  tasks: 2
  commits: 3
plan_head_before: b3d1a880a7a9aec3148704a003265c0261b05144
plan_head_after: 09c7f5218ad46fb095fd9f4ec1981cdf7d5b31bc

tech-stack:
  added: []
  patterns:
    - "each animate-* class string names its own motion-reduce partner, checked by a scanner with planted bad samples"
    - "e2e page code is a real function over a small typed globalThis, with data passed as the evaluate argument"

key-files:
  created:
    - web/src/test/motion-inventory.node.test.ts
    - web/e2e/reduced-motion.spec.ts
  modified:
    - web/src/components/overlays/overlays.recipe.ts
    - web/src/components/overlays/Modal.test.tsx
    - docs/web/budgets.md

key-decisions:
  - "A class string that starts an animation must hold its own motion-reduce partner; a partner supplied by another string (the slide-over relied on modalBase) fails the audit"
  - "The D-30 spinner exception is pinned by file and class: only components/actions/button.recipe.ts may keep a motion-reduce partner other than animate-none, and only the 2.4 s turn"

patterns-established:
  - "Reduced-motion audit: web/src/test/motion-inventory.node.test.ts (scanner is an exported function; the first cases plant bad samples)"

requirements-completed: []

coverage:
  - id: D1
    description: "Source scan of every animate-* class string, smooth scroll and transition in web/src"
    requirement: PERF-07
    verification:
      - kind: unit
        ref: "web/src/test/motion-inventory.node.test.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "Browser proof that dialog, slide-over, toast, admin drawer and site menu leave no running animation under reduced motion, and that page changes start no View Transition"
    requirement: PERF-07
    verification:
      - kind: e2e
        ref: "npm --prefix web run e2e -- --grep @reduced-motion --project chromium --project iphone (16 passed)"
        status: pass
    human_judgment: false
  - id: D3
    description: "docs/web/budgets.md current"
    verification: []
    human_judgment: false

duration: 36min
completed: 2026-11-28
status: complete
---

# Phase 14 Plan 16: All motion stops under reduced motion, and a test keeps it that way Summary

**A source scan plus a 16-case browser spec now prove that, with the device asking for less motion, nothing moves except the slow pending button spinner (14 D-30); the one gap found was a slide-over class string with no partner of its own.**

## Performance

- **Duration:** 36 min (08:49 to 09:25)
- **Tasks:** 2 of 2
- **Files:** 2 created, 3 modified

## Accomplishments

- `web/src/test/motion-inventory.node.test.ts` walks `web/src` (tests excluded) and reports `file:line` for any animation class with no `motion-reduce:` partner, any smooth scroll that is not a ternary on the reduced-motion query, any `scroll-smooth` class, any transition on a pseudo-element (which the `base.css` rule cannot reach), and a missing `base.css` rule. Nine cases plant bad samples first, so the scanner is shown to have teeth.
- RED: the scan reported `components/overlays/overlays.recipe.ts:86 animate-csp-slide has no motion-reduce partner`. GREEN: added `motion-reduce:animate-none` to that string.
- `web/e2e/reduced-motion.spec.ts` (`@reduced-motion`, `test.use({ reducedMotion: 'reduce' })`) samples `document.getAnimations()` 40 ms after each click, so a wrongly kept animation is still running when read.
- `docs/web/budgets.md`: the stale "Cookie bar" section and the speed reader sentence removed, the PWA public-chunk ban section added, current figures added.

## Motion found by the scan, and what each does under reduced motion

Animations (`animate-csp-*`, 17 class strings):

| File:line | Motion | Under reduced motion |
|---|---|---|
| `components/actions/button.recipe.ts:77` | pending button spinner | keeps a slow turn, one turn per 2.4 s (D-30, the only exception) |
| `components/media/media.recipe.ts:123` | media spinner | stops (D-88, as built) |
| `modules/admin/components/orderPhotos.recipe.ts:12` | order photos spinner | stops (D-88, as built) |
| `components/feedback/feedback.recipe.ts:36` | skeleton shimmer | stops |
| `components/feedback/feedback.recipe.ts:44` | toast rise | stops |
| `components/media/photoViewer.recipe.ts:20` | photo viewer fade | stops |
| `components/navigation/navigation.recipe.ts:126` | site drawer in and out | stops |
| `components/navigation/navigation.recipe.ts:145` | site drawer links in | stops |
| `components/navigation/navigation.recipe.ts:149` | burger icon turn | stops |
| `components/navigation/navigation.recipe.ts:232` | admin drawer scrim fade in and out | stops |
| `components/navigation/navigation.recipe.ts:237` | admin drawer in and out | stops |
| `components/navigation/navigation.recipe.ts:250` | user menu pop in and out | stops |
| `modules/admin/components/orderPage.recipe.ts:223` | order page menu pop in and out | stops |
| `components/overlays/overlays.recipe.ts:47` | dialog scrim fade in and out | stops |
| `components/overlays/overlays.recipe.ts:76` | dialog rise | stops |
| `components/overlays/overlays.recipe.ts:86` | slide-over slide in | stops (partner added in this plan; it was already stopped at run time by `modalBase`) |
| `components/overlays/overlays.recipe.ts:92,93` | dialog and slide-over exit | stops |

Smooth scrolls (4): `Tabs.tsx:68`, `OrderBalanceStrip.tsx:40` and `quoteFormTarget.ts:14` pick `auto`; `ProductsPage.tsx:42` picks `instant`. Each reads `matchMedia('(prefers-reduced-motion: reduce)')`. No stylesheet sets `scroll-behavior`.

Transitions: every `transition` utility in `web/src` (about 40 uses) is stopped by the unchanged `base.css` rule (`* { transition-duration: 0s !important }` under reduced motion). None sits on a pseudo-element. Six also carry `motion-reduce:transition-none`.

## Task Commits

1. **Task 1 RED:** `09314c44` test(14-16): add the reduced-motion source audit, failing on the slide-over
2. **Task 1 GREEN:** `18048f3d` fix(14-16): the slide-over names its own reduced-motion partner
3. **Task 2:** `09c7f521` test(14-16): prove in the browser that all motion stops under reduced motion, refresh the budget doc

## Verification (quoted)

- `npm --prefix web run test -- --run src/test/motion-inventory.node.test.ts src/ui/stylesheet-contract.node.test.ts`: 2 files passed (15 + 19 tests). RED run before the fix: 1 failed (the slide-over hit), 33 passed.
- `npm --prefix web run e2e -- --grep @reduced-motion --project chromium --project iphone`: `16 passed (1.1m)`.
- E2E teeth: with `motion-reduce:animate-none` removed from the toast class string, the toast case failed with `csp-rise on div.relative flex w-full max-w-[400px] animate-csp-rise ...`; the file was restored.
- `npm --prefix web run build:budget`, before and after (identical bytes, exit 0, errors `[]`): Home 147.41, Products 144.31, Gallery 145.46, Contact 149.11, **Privacy 149.96 of 150 KB (0.04 left)**, Terms 148.09, Accessibility 147.65, Not found 140.17, Admin JS 227.25 of 250, CSS 20.55 of 35, Quote form 44.47 of 45. No limit moved. (The 149.93 figure quoted for the production build is the same Privacy row; this is the admin-included build.)
- `docs/web/budgets.md`: `grep -ci "cookie bar"` went from 3 to 0.
- Full web unit run: 463 files passed, 12386 tests passed, 1 failed: `ComponentShowcasePage.lazy.test.tsx` "does not load the Phase 13 demos" could not find `phase13-demos` under full-suite load. Re-run alone: 3 of 3 passed (11 s). Recorded as a load flake, not new; it touches nothing this plan changed.
- `npm --prefix web run lint` (`--max-warnings 0`) exit 0 and `npm --prefix web run typecheck` exit 0 over the whole web project; Prettier clean on the files changed.

## Decisions Made

None new for the owner. 14 D-30 and 14 D-88 (R-40) were followed as written. Next free ruling number stays D-102.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Modal class-list test compared duplicate tokens**
- **Found during:** Task 1 GREEN
- **Issue:** The slide-over now names `motion-reduce:animate-none` in its own string as well as in `modalBase`, so `modalClasses()` lists the token twice. `Modal.test.tsx` compared that list with the browser's class list, which holds each token once.
- **Fix:** the test's `tokens` helper keeps unique tokens.
- **Files modified:** `web/src/components/overlays/Modal.test.tsx` (outside the plan's file list)
- **Commit:** `18048f3d`

**2. [Plan wording] The slide-over was not a runtime gap**
- The plan said to fix the slide-over "if its partner is truly missing". It was already stopped at run time (the browser case `@motion reduced: Add User` in `motion.spec.ts` and the new spec both read no animation). The partner sat in `modalBase`, another string. The fix is a per-string guarantee so a later edit to `modalBase` cannot silently bring the slide-over animation back.

**3. [Plan wording] The media spinners are not on a page the spec can open**
- Neither media spinner shows in the Component Showcase (they appear only while a photo loads). The spec probes the shared class string (`animate-csp-spin motion-reduce:animate-none`) on a scratch element and reads `animationName` as `none`; the scan test pins that exact string in both recipes. The pending button spinner is read live in the showcase: `csp-spin`, 2.4 s.

**Total deviations:** 1 auto-fixed, 2 plan-wording notes. No impact on scope.

## Issues Encountered

- First e2e run: the page scripts were strings holding an arrow function with an argument. Playwright evaluates a string as an expression and does not call it, so every sample came back `undefined`. Rewritten as a real function over a typed `globalThis` (the 14-11 pattern), data passed as the `evaluate` argument.
- Second run: the admin drawer case closed it by clicking the toggle in the page task and the drawer stayed. Replaced with the Esc key on the window, as `motion.spec.ts` does.

## Known Stubs

None.

## Threat Flags

None. Presentation only (T-14-29 mitigated by the scan and the browser proof; T-14-SC: no package added).

## Notes for later plans

- CLS under 0.05 after these changes is covered by the existing `@motion cls` cases and the CI Lighthouse gate in 14-26; this plan changed one class string and no CSS, and the budget bytes did not move. The `@motion` cases were not re-run here.
- The new spec runs on every Playwright project in a full run (only chromium and iphone were run here, as the plan's verify says).

## Self-Check: PASSED

- FOUND: web/src/test/motion-inventory.node.test.ts
- FOUND: web/e2e/reduced-motion.spec.ts
- FOUND: commits 09314c44, 18048f3d, 09c7f521 (ancestors of HEAD)
