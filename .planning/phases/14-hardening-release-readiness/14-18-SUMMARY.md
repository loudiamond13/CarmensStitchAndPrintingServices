---
phase: 14-hardening-release-readiness
plan: 18
subsystem: testing
tags: [playwright, e2e, firefox, webkit, iphone, a11y, focus, target-size, quote-form]
created: "2026-11-29T16:57:00-06:00"
updated: "2026-11-29T16:57:00-06:00"
requires:
  - phase: 14-10
    provides: "the review pack rulings D-51 (R-03), D-69 (R-21), D-70 (R-22), D-71 (R-23)"
  - phase: 14-11
    provides: "the recorded WebKit and iPhone failures, items (n) and (o)"
  - phase: 14-22
    provides: "service workers blocked in the shared Playwright setting (D-41)"
provides:
  - "The console guard ignores exactly Firefox's aborted-font line for the app's own /assets/*.woff2 (D-69), proven by three self-tests"
  - "30 s showcase waits everywhere the showcase h1 is awaited (D-70)"
  - "The D-05 showcase Tab walk in 8 parts per theme that together check every stop, and date-field parts counted as one stop"
  - "A 44 px tap area on the footer Staff Login link at 390 px (D-51)"
  - "The quote form message box scrolls fully into view on focus (D-110), so Contact tabbing passes on WebKit and iPhone"
  - "The focus helpers find the admin top bar past the update banner again"
  - "Full firefox, webkit and iphone runs with every failure re-run alone and recorded"
affects: [14-26, 14-28, ui-review-14, verify-14]
actuals:
  tokens: 11189
  tasks: 6
  commits: 11
plan_head_before: 5f43fdeba14ad8d9248cf6f43ce63f92b980efce
plan_head_after: 3dfa54491a9486f349e98bdd2f51acb70b6ba5b6
tech-stack:
  added: []
  patterns:
    - "A guard exception is one exact matcher per engine with a self-test for both sides"
    - "A long Tab walk splits at section starts into parts that each must reach the next part"
key-files:
  created:
    - .planning/phases/14-hardening-release-readiness/14-18-SUMMARY.md
  modified:
    - web/e2e/fixtures.ts
    - web/e2e/fixture-selftest.spec.ts
    - web/e2e/showcase.spec.ts
    - web/e2e/expenses-sweep.spec.ts
    - web/e2e/shell.spec.ts
    - web/e2e/auth-overflow.spec.ts
    - web/e2e/a11y-rulings.spec.ts
    - web/e2e/target-size.spec.ts
    - web/e2e/focus.ts
    - web/src/modules/public/components/SiteFooter.tsx
    - web/src/modules/public/components/QuoteForm.tsx
    - web/src/modules/public/components/QuoteForm.test.tsx
    - docs/web/e2e.md
key-decisions:
  - "D-69 built as option A: Firefox only, console error, status 2152398850, same-origin /assets/*.woff2, whole message"
  - "D-70: the D-05 showcase case split into 8 parts per theme at section starts; each part must reach the next, the last must wrap"
  - "D-51: the Staff Login link measured 16 px tall, so it got hitAreaClasses; its look is byte-identical"
  - "D-110 (owner, 2026-11-29): the quote form message box scrolls itself fully into view on focus"
patterns-established:
  - "Re-run alone rule in docs/web/e2e.md: a pass alone is a load flake recorded in the SUMMARY, a fail alone is a real failure"
requirements-completed: [A11Y-05]
coverage:
  - id: D1
    description: "The console guard ignores only Firefox's aborted self-hosted font line; every other console error still fails"
    requirement: A11Y-05
    verification:
      - kind: e2e
        ref: "web/e2e/fixture-selftest.spec.ts#@fixture (firefox, chromium, webkit: 45 passed)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Showcase waits of 30 s and the D-05 showcase walk in 8 parts"
    verification:
      - kind: e2e
        ref: "--grep @showcase --project webkit --project iphone (48 passed); a11y-rulings D-05 in all five projects"
        status: pass
    human_judgment: false
  - id: D3
    description: "The footer Staff Login link answers a tap anywhere in a 44 px square at 390 px with no change to its look"
    requirement: A11Y-05
    verification:
      - kind: e2e
        ref: "web/e2e/target-size.spec.ts#@target-size at 390 px the footer Staff Login link (10 passed, 5 projects)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Contact tabbing keeps the message box clear of the bar and inside the window on WebKit and iPhone (D-110)"
    requirement: A11Y-05
    verification:
      - kind: unit
        ref: "web/src/modules/public/components/QuoteForm.test.tsx#scrolls the whole message box into view"
        status: pass
      - kind: e2e
        ref: "public-sweep --grep 'Contact at' --project webkit --project iphone (4 passed)"
        status: pass
    human_judgment: true
    rationale: "D-110 asks for one check on a real iPhone (14-28 owner device pass): tapping the message box must not make the page jump when the keyboard opens"
  - id: D5
    description: "Full firefox, webkit and iphone runs recorded with every failure re-run alone"
    verification:
      - kind: e2e
        ref: "npm --prefix web run e2e -- --project firefox | webkit | iphone"
        status: pass
    human_judgment: false
duration: 5h 48m
completed: 2026-11-29
status: complete
---

# Phase 14 Plan 18: Firefox and WebKit full-suite fixes Summary

*Created: 2026-11-29T16:57:00-06:00 · Updated: 2026-11-29T16:57:00-06:00*

**The ruled guard exception for Firefox's cut-off font download, 30 s showcase waits, the slow D-05 showcase walk split into 8 parts, a 44 px Staff Login tap area, the quote form message box scrolling fully into view (D-110), and full Firefox, WebKit and iPhone runs in which every remaining failure passes alone.**

## Performance

- **Duration:** 5h 48m, including the wait for the owner's D-110 ruling and about 3 hours of full runs
- **Started:** 2026-11-29T11:08:31-06:00
- **Completed:** 2026-11-29T16:57:00-06:00
- **Tasks:** 6 (1, 2, 2b, 2c, 2d, 3)
- **Files modified:** 13

## Accomplishments

- **Task 1 (D-69, R-21).** A probe captured Firefox's real line: `[JavaScript Error: "downloadable font: download failed (font-family: "Archivo Variable" style:normal weight:100..900 width:100 src index:0): status=2152398850 source: https://localhost:5199/assets/archivo-latin-ext-wght-normal-<hash>.woff2"]`. `fixtures.ts` has one matcher, `ABORTED_FONT` with `isAbortedSelfHostedFontLine`. It ignores the line only when all of these hold: Firefox, a console error, the whole message matches, status 2152398850, the app's own origin and a `/assets/*.woff2` path. Three self-tests prove it:
  - the exact line is ignored in Firefox only;
  - 10 variants stay findings in every engine (another host, a lookalike host, another path, `/assets/../`, .woff, .js, another status, extra text after, text before, the short form);
  - a real font download cut off by a page change leaves no finding, and Firefox did write the line.

  The three full runs logged no font line at all.
- **Task 2 (D-70).** The showcase helper wait went from 20 s to 30 s. docs/web/e2e.md now has "What the guard ignores" (every exact exception, with its engine, reason and limits) and the re-run-alone flake rule.
- **Task 2b (D-70, R-22).** The waits listed below are 30 s, and the D-05 showcase walk runs in 8 parts per theme.
- **Task 2c (D-71, R-23, D-110).**
  - Cause: on focus, every engine scrolls only the first line of a text box into view. WebKit also moves the control before it only just inside the edge. So on Safari and iPhone, Tab left the message box under the contact bar (390 px) or below the window (1440 px).
  - The owner approved the fix (D-110): on focus, the box scrolls itself fully into view within the page's scroll padding.
- **Task 2d (D-51, R-03).** Measured in the browser, the link was 76.6 x 16 px and only 16 px of its height took a tap, so it got `hitAreaClasses`.
- **Task 3.** All three full runs are recorded below. WebKit is green. Every Firefox and iPhone failure was re-run alone: 9 load flakes passed alone. The one real failure (Firefox, focus-not-obscured) was a test helper broken by plan 14-23, now fixed.

## Task Commits

1. **Task 1: Firefox font line (D-69).** `03018d2c` (test, failing first), then `5c5752a5` (feat)
2. **Task 2: showcase helper wait and guard doc.** `9f6b8721` (test)
3. **Task 2b: 30 s waits and the D-05 parts.** `ed0656cd` (test)
4. **Task 2c: message box scroll (D-110).** `fc4151e0` (test, failing first), then `1476b0ee` (fix). The owner's ruling was recorded by the orchestrator in `8f70c488` and `0cca3d58`.
5. **Task 2d: Staff Login tap area.** `8b736d6e` (test, failing first), then `b218b8dd` (fix)
6. **Task 3: full runs.** `3dfa5449` (fix: the focus helper). The run results are recorded in this file.

**Plan metadata:** the commit that adds this file.

## Waits changed (Task 2b)

| File | Wait | Old | New |
|---|---|---|---|
| web/e2e/showcase.spec.ts | `FIRST_PAINT` (the showcase helper) | 20 s | 30 s |
| web/e2e/expenses-sweep.spec.ts | Phase 6 showcase h1 | 5 s (default) | 30 s |
| web/e2e/shell.spec.ts | phase 5 sweep on `/admin/components`: `main`, plus a new showcase h1 check | 5 s | 30 s |
| web/e2e/shell.spec.ts | `openAt` h1 | 20 s | 30 s |
| web/e2e/shell.spec.ts | D-05 sideways sweep `main` | 20 s | 30 s |
| web/e2e/auth-overflow.spec.ts | showcase h1 | 20 s | 30 s |

No assertion was changed.

## D-05 showcase case: old against new

| | Old | New |
|---|---|---|
| Tests | 1 per theme | 8 parts per theme |
| Start | the top of the page | part 1 at the top; each later part on its first section (focused by script with tabindex -1, never a Tab stop) |
| Checks at each stop | opacity above 0 and not visibility hidden | the same |
| Other checks | stops > 0 | stops > 0 per part; each part must reach the next part's first section; the last part must wrap to the top |
| Date fields | Tab through a native date field's parts read as a revisit | the parts count as one stop; more than 4 presses on one element still ends the walk |
| Coverage in Chromium, Firefox, Pixel | **ended at the first native date field** (Staff and audit), so the rest of the page was never checked | every stop to the end of the page |
| Coverage in WebKit, iPhone | the whole page | the whole page |
| Time alone on iPhone | light 7.3 min, dark 8.1 min (1 worker) | longest part 3.9 min with 4 workers, most 0.5 to 3 min; the test time limit stays 10 min |

## RED evidence

- **Task 1.** `npm --prefix web run e2e -- fixture-selftest --grep "font" --project firefox --reporter=list,junit` gave exit 1 with 2 of 3 failing on the planned assertion (the guard recorded the font line). `gsd_run check tdd-red-evidence` returned `RED_EVIDENCE_OK`, reason `target_test_failed`. The record is in `web/test-results/red-14-18.json` (git ignores it). Semantic check: the target test ran and failed because the console record held the font line, not because of a setup fault.
- **Task 2c.** The QuoteForm vitest case failed with "Number of calls: 0" before the handler. After the handler, 995 public tests passed.
- **Task 2d.** Before the fix the Staff Login check failed in all 5 projects (8 of 9 points missed the link, drawn 76.6 x 16 px).

## Budgets (`npm --prefix web run build:budget`, limits never moved)

| Measure | Plan start | After 2d | Final (after D-110) |
|---|---|---|---|
| public JS (privacy) | 149.94 KB | 149.90 KB | 149.88 KB |
| public JS (contact) | 149.08 KB | 149.05 KB | 149.03 KB |
| public JS (home) | 147.39 KB | 147.36 KB | 147.33 KB |
| admin JS | 229.20 KB | 229.21 KB | 229.15 KB |
| Quote form | 44.46 KB | 44.46 KB | 44.50 KB (limit 45) |
| CSS | 20.58 KB | 20.58 KB | 20.58 KB |

## Staff Login tap area (D-51)

| | Drawn | Tap area | 44 px square points that miss |
|---|---|---|---|
| Before | 76.6 x 16 px | 78 x 16 px | 8 of 9, all 5 projects |
| After | 76.6 x 16 px | 78 x 44 px (Firefox reads 77 x 43 from part-pixel steps) | 0 |

Footer screenshots before and after are byte-identical in all 5 projects, so the visible link did not move.

## Full project runs (Task 3)

| Run | Passed | Failed | Flaky | Skipped | Time |
|---|---|---|---|---|---|
| `--project firefox` (577) | 560 | 5 | 0 | 12 | 40.9 min |
| `--project webkit` (577) | 565 | 0 | 0 | 12 | 58.4 min |
| `--project iphone` (559) | 538 | 5 | 0 | 16 | 62.5 min |

`retries` is 0. Every failure was re-run alone (1 worker):

| Spec and case | Project | Full run | Alone | Outcome |
|---|---|---|---|---|
| focus-not-obscured "a control 30px under the admin top bar is scrolled clear when Shift+Tab reaches it" | firefox | failed ("placed -376px behind the bar") | **failed** (also in Chromium) | **Real failure, fixed** (`3dfa5449`). Plan 14-23 put the update banner's live region between the top bar and `main`, so the helper `bars()` took that empty region for the top bar. It now steps over `[data-ui="update-banner"]`. After the fix, focus-not-obscured and focus-scrollbars pass in all 7 projects (26 passed, 13 skipped by design). The app's top bar was never wrong. |
| home "/ shows Recent work newest first ..." | firefox | failed (URL not changed in 5 s) | passed | Load flake |
| money "the ledger keeps its page ... through an order page and Back" | firefox | failed (URL not changed in 5 s) | passed | Load flake |
| expenses-sweep "/admin/expenses with three chips ..." | firefox | failed (300 s test time limit in `goto /admin/login`) | passed | Load flake |
| order-create "leaving a half filled form asks Discard changes? ..." | firefox | failed (120 s test time limit in `goto`) | passed | Load flake |
| long-text "an Audit Log card wraps a long-named person at 320 px" | iphone | failed (30 s test time limit) | passed (14.1 s) | Load flake |
| expenses-sweep "Phase 6 showcase cases fit at 1440 px in Blush" | iphone | failed (240 s test time limit) | passed (156.9 s) | Load flake, seen twice (also in the Task 2b check: failed with 4 workers, passed alone in 3.0 min) |
| expenses-sweep "Phase 6 showcase cases fit at 1440 px in Espresso" | iphone | failed (240 s test time limit) | passed (140.3 s) | Load flake |
| orders-sweep "UIC-70 the create form with 100 items ..." | iphone | failed (240 s test time limit on Add Item) | passed (176.8 s) | Load flake (known from 14-11) |
| showcase "@dashboard-showcase ... in Blush, fit 1440 px ..." | iphone | failed (180 s test time limit) | passed (100.1 s) | Load flake |

The Contact tabbing cases (14-11 item n) passed in the full WebKit and iPhone runs.

The Firefox run was taken before the focus helper fix. The fixed test then passed alone in Firefox and in the other six projects.

## Decisions Made

- D-69 was built exactly as ruled: the WebKit D-111 limits applied to the Firefox line.
- D-70: I split the D-05 case rather than speed it up, because each Tab press is a real browser round trip.
- D-110 (owner, 2026-11-29): the message box scroll fix, approved from before and after screenshots.
- D-51: the measurement was under 44 px, so the source changed as ruled.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The old D-05 walk ended early at native date fields**
- **Found during:** Task 2b
- **Issue:** In Chromium and Firefox, Tab moves through a date field's month, day and year on one element. The walk read that as a revisit and stopped, so the old test never checked the rest of the showcase in those engines.
- **Fix:** Presses that stay on one element count as one stop, and more than 4 end the walk (Firefox stays on the page's last element). The press limit is the tabbable count x 4 + 20.
- **Files modified:** web/e2e/a11y-rulings.spec.ts
- **Verification:** all 8 parts pass in all 5 projects.
- **Committed in:** `ed0656cd`

**2. [Rule 1 - Bug] The focus helpers took the update banner's region for the admin top bar**
- **Found during:** Task 3, the full Firefox run
- **Issue:** Since plan 14-23, `main.previousElementSibling` is the banner's always-mounted live region, not the top bar. One test failed, and the other focus checks were measuring against an empty region.
- **Fix:** `bars()` steps over `[data-ui="update-banner"]`.
- **Files modified:** web/e2e/focus.ts
- **Verification:** focus-not-obscured and focus-scrollbars, 7 projects: 26 passed.
- **Committed in:** `3dfa5449`

**3. [Rule 3 - Blocking] The Staff Login check counts tap area only through the 9-point square**
- **Found during:** Task 2d
- **Issue:** A whole-pixel extent count reads 43 px for an exact 44 px area on a part-pixel position (Firefox).
- **Fix:** The assertion is the 9-point 44 px square used by `expectTapAreas`. The measured size stays in the annotation and in the failure message.
- **Committed in:** `8b736d6e`

**Total deviations:** 3 auto-fixed (2 bugs, 1 blocking). **Impact:** the checks are stricter than before or equal. Nothing was skipped or loosened.

## Issues Encountered

- `docs/web/e2e.md` was committed with Task 2 and edited again with Task 2b (the D-05 row).
- The two D-110 docs commits by the orchestrator sit in this plan's commit range (11 commits measured, 9 of them this plan's).

## Follow-ups for the owner (recommendations)

1. **expenses-sweep "Phase 6 showcase cases fit at 1440 px" on iPhone.** It takes 2.3 to 3.0 min alone against its 4 min test time limit, and failed under load 3 times today (Blush twice, Espresso once). Rec: give it a longer test time limit (for example 8 min) or split it by dialog. It is outside D-70, so it needs a ruling.
2. **Other load-sensitive cases** (`@dashboard-showcase` 1440 px on iPhone at 100 of 180 s alone; UIC-70 at 177 of 240 s alone). Rec: the same treatment in the same small plan.
3. **D-110 device check.** On the 14-28 owner device pass, tap the Contact message box on a real iPhone and check that the page does not jump when the keyboard opens.

## Watch items

- `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus` (R-20, D-68) did not come up: this plan ran no .NET suite.
- No REQUIREMENTS.md item was marked complete (the orchestrator marks phase-wide items at verification).

## Threat Flags

None. T-14-32: one narrow matcher, with self-tests proving that other errors still fail. T-14-SC: no package was added. The preflight ran before every e2e run, only CSPS_E2E was used, no other process was stopped, and no server was left running.

## User Setup Required

None.

## Next Phase Readiness

The full Firefox, WebKit and iPhone runs have no unexplained failure. Every remaining failure passes alone and is recorded above.

---
*Phase: 14-hardening-release-readiness*
*Completed: 2026-11-29*

## Self-Check: PASSED

- Files: every modified file exists.
- Commits: 03018d2c, 5c5752a5, 8b736d6e, b218b8dd, 9f6b8721, ed0656cd, fc4151e0, 1476b0ee and 3dfa5449 are ancestors of HEAD.
- Acceptance: `grep -c 2152398850 web/e2e/fixtures.ts` gives 2; `grep -c "What the guard ignores" docs/web/e2e.md` gives 1.
