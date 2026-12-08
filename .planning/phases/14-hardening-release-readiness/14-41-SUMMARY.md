---
phase: 14-hardening-release-readiness
plan: 41
subsystem: web, fonts, performance
tags: [layout-shift, cls, fonts, fallback-face, perf-07, r-33, d-81, d-121, lighthouse]
created: "2026-12-02T08:44:00-06:00"
updated: "2026-12-02T08:44:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-33 and ruling 14 D-81; 14-36 Lighthouse on seeded CSPS_E2E; 14-39 cut-down brand fonts (D-120); 14-34 public parity groups"
provides:
  - "web/e2e/layout-shift.spec.ts (@layout-shift): holds the font files, records where the block under the page head starts, lets the fonts load and fails if it moved (and, in Chromium, if a layout-shift entry names it)"
  - "The Barlow Condensed fallback face uses Arial only (14 D-121), so the /products and /contact headlines wrap the same way before and after Barlow Condensed loads"
affects: [14-27]
actuals:
  tokens: 1900
  tasks: 2
  commits: 3
plan_head_before: edf8c98cff604bd402b329ef2211f0f7cdb4de44
plan_head_after: 36fc56f40615a19c515e785e1f5c4991bd1016ca
tech-stack:
  added: []
  patterns:
    - "A font-swap shift test holds every woff2 response with page.route until the fallback layout is measured, which works the same in every engine (WebKit reports no layout-shift entries)"
key-files:
  created:
    - web/e2e/layout-shift.spec.ts
  modified:
    - web/src/ui/base.css
    - web/visual/reference/rulings.css
    - web/scripts/font-metrics.test.ts
    - .planning/phases/02-web-foundation-design-system/deferred-items.md
key-decisions:
  - "D-121 (owner, 2026-12-02, replaces Phase 2 D-41 R2-19): local(\"Arial Narrow\") leaves the \"Barlow Condensed Fallback\" face. Answer: \"Drop Arial Narrow (Recommended)\". Written in 14-CONTEXT.md by the orchestrator (c3f1bbd9). The next free ruling number is D-122."
  - "The fix is in the shared fallback face, not in ProductsPage.tsx or ContactPage.tsx: both pages moved for the same font reason, so one change covers Task 1 and Task 2."
patterns-established:
  - "Check a font-swap shift by holding the font files, not by timing: the result does not depend on how fast the fonts arrive"
# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
requirements-completed: []
duration: 75min
completed: 2026-12-02
---

# Phase 14 Plan 41: /products and /contact stop shifting when the fonts load (R-33, D-121) Summary

*Created: 2026-12-02T08:44:00-06:00 · Updated: 2026-12-02T08:44:00-06:00*

**The layout shift on /products (0.041) and /contact (0.043) came from the Barlow Condensed fallback face. It used Arial Narrow with a size that was measured for Arial, so on a PC with Arial Narrow the headline fitted on one line while loading and took two once Barlow Condensed arrived. Every block below it then dropped 45.75 px. With Arial Narrow removed from the face (owner ruling D-121), CLS is 0.0011 on /products and 0.0009 on /contact. The settled pages are byte-identical, and a new e2e guard fails if the block moves again.**

## Performance

- **Duration:** about 75 minutes of work on 2026-12-02. 07:45 to 08:25 was finding the cause, writing the RED test and stopping at the checkpoint. 08:30 to 08:45 was the GREEN change after the owner's answer.
- **Tasks:** 2 of 2. Task 2 (/contact) has the same cause, so the same change fixed it. Its cases are in the same spec.
- **Files:** 1 created, 4 modified.

## What Lighthouse named, and why it moved

- **The moving element.** On /products it is `main#main > div` and on /contact `main#main > section.relative`: the block right under the page head. The cause Lighthouse gives is "Web font loaded" (the Barlow Condensed 800 italic, 700 and 800 files).
- **Why it moved.**
  - The face was `"Barlow Condensed Fallback": src: local("Arial Narrow"), local("Arial"), ...` with `size-adjust: 68.92%`, and that size was measured for Arial.
  - This PC has Arial Narrow (`ARIALN.TTF`, which comes with Office), so the browser took the already narrow font and shrank it further.
  - At 390 px, "EVERY KIT, YOUR WAY." and "LET'S BUILD YOUR KIT." fitted on one line while loading. In Barlow Condensed they take two lines (2 × 45.75 px at 52 px with line height .88).
  - Phase 2 predicted this (TOOL-WR-11) but could not measure it then, and kept the spec value (D-41 R2-19). D-121 now replaces that ruling.
- **Not the cause.**
  - Nothing on these pages lacks a reserved size: no picture or card changes size after first paint.
  - At 1440 px both headlines fit on one line in both faces, so nothing moved there.

## TDD evidence

| Step | RED | GREEN |
|---|---|---|
| e2e `npm --prefix web run e2e -- --grep @layout-shift --project chromium --project iphone` | 2 failed, 6 passed. Chromium /products at 390 px: "block top: 402.84375 px before the font, 448.59375 px after". Chromium /contact at 390 px: "block top: 370.84375 px before the font, 416.59375 px after". Commit 94b67123. | **8 passed (1.1m)**: chromium and iphone, /products and /contact, 390 and 1440 px |
| vitest `scripts/font-metrics.test.ts visual/reference/rulings.test.ts` | 1 failed ("carries the exact UI-SPEC values", the new src pinned first), 78 passed | with `scripts/fonts-subset.test.ts` too: Test Files 3 passed, **Tests 116 passed** |

WebKit (the iphone project) passed before the fix as well. WebKit on this PC does not draw the fallback with Arial Narrow, so the Chromium cases are the ones that proved the problem. WebKit reports no layout-shift entries, so on WebKit the spec relies on the box check alone. The ubuntu CI runner and phones have no Arial Narrow, so the guard there checks that the headline wraps the same way in Arial.

## Lighthouse (local, seeded CSPS_E2E, mobile profile)

- Every run had the preflight first, with all four ports free. Each run reset, seeded and migrated CSPS_E2E, then built production.
- LCP is report-only (11 D-29); its target stays 2000 ms.
- "Trial" was one run made before the owner's answer, with the same one-line change applied and then reverted.

| Page | Before: perf / CLS / LCP | Trial: perf / CLS / LCP | After: perf / CLS / LCP |
|---|---|---|---|
| / | 0.95 / 0.0043 / 2358 ms | **0.94** / 0.0017 / 2359 ms | **0.94** / 0.0000 / 2426 ms |
| /products | 0.96 / **0.0409** / 2413 ms | 0.96 / 0.0011 / 2408 ms | 0.97 / **0.0011** / 2290 ms |
| /gallery | 0.97 / 0.0186 / 2278 ms | 0.97 / 0.0011 / 2213 ms | 0.96 / 0.0011 / 2280 ms |
| /contact | **0.93** / **0.0432** / 2756 ms | **0.93** / 0.0009 / 2790 ms | **0.93** / **0.0009** / 2791 ms |

- **Other categories:** accessibility, best practices and SEO were 1 on every page in every run. TBT was 0 to 71 ms.
- **What is left of CLS:** about 0.001 on /products, /gallery and /contact, from the h1's own accent word as the font swaps. That is far under 0.05.
- **LCP, for the owner:** every page is still over 2.0 s (2.29 to 2.79 s). It is report-only (D-29) and is not a failure here.
- **Performance, for the owner:** `/contact` (0.93) and `/` (0.94 in two runs, 0.95 in one) are under 0.95, as they were before this plan (14-36, 14-39, ledger item 10). So `npm run lighthouse` exits 1 on those two pages, both before and after this change. This plan does not touch what holds back their first paint.

## Budgets (gzip, KB), both builds, before and after

| Row | Production before | Production after | Budget build before | Budget build after | Limit |
|---|---|---|---|---|---|
| public JS home | 147.19 | 147.18 | 147.23 | 147.17 | 150.00 |
| public JS products | 144.10 | 144.09 | 144.15 | 144.08 | 150.00 |
| public JS gallery | 145.23 | 145.23 | 145.28 | 145.22 | 150.00 |
| public JS contact | 148.91 | 148.92 | 148.98 | 148.91 | 150.00 |
| public JS privacy | 149.75 | 149.74 | 149.81 | 149.74 | 150.00 |
| public JS terms | 147.89 | 147.88 | 147.94 | 147.88 | 150.00 |
| public JS accessibility | 147.45 | 147.43 | 147.50 | 147.44 | 150.00 |
| public JS notFound | 139.99 | 140.00 | 140.04 | 140.00 | 150.00 |
| admin JS | 230.46 | 230.49 | 231.50 | 231.38 | 250.00 |
| Quote form | 43.92 | 43.91 | 44.47 | 44.46 | 45.00 |
| CSS | 20.68 | 20.67 | 20.68 | 20.67 | 35.00 |

- "Before" is `npm --prefix web run build` and `build:budget` at 94b67123; "after" is the same at 36fc56f4.
- Every row is within its limit in both builds, and no limit was moved.
- No script changed. The changes of 0.01 to 0.07 KB come from the hashed asset names and chunk shaping between builds.

## Look check

- **Settled pages:** Chromium pictures at 390 and 1440 px, before and after, are **byte-identical** (same md5) for /products and /contact. The settled pictures, plus loading-state pictures that show the one-line versus two-line headline, are in `artifacts/14-41/` (git-ignored).
- **Public parity groups:** `npm --prefix web run parity -- --grep "@layouts-public|@marketing|@quote"` (preflight first, all three engines) gave **36 passed (1.2m)**, with nothing failed or flaky.
- **Axe:** each `@layout-shift` case runs `expectNoAxeViolations` on the settled page, and all 8 passed.

## Checks

- `npm --prefix web run typecheck`: exit 0.
- `npm --prefix web run lint` (`--max-warnings 0`): exit 0.
- `npm --prefix web run format:check`: "All matched files use Prettier code style!"
- No em or en dash in the touched files (OR-4).
- gitleaks: "no leaks found" on both code commits.

## Commits

| Hash | Message |
|---|---|
| 94b67123 | test(14-41): RED the block under the page head moves when the fonts load (R-33) |
| c3f1bbd9 | docs(14): owner ruling D-121, Arial Narrow leaves the Barlow fallback face (orchestrator) |
| 36fc56f4 | fix(14-41): the Barlow fallback face no longer uses Arial Narrow (R-33, D-121) |

The measured count from the plan base (edf8c98c) to 36fc56f4 is 3, which includes the orchestrator's ruling commit. The final docs commit (this SUMMARY, STATE, ROADMAP and the Phase 2 deferred item) comes after it.

## Deviations from Plan

### Changes from the plan, with the owner's ruling

**1. The fix is in the font fallback face, not in ProductsPage.tsx or ContactPage.tsx**
- **Found during:** Task 1, while measuring.
- **Issue:**
  - Lighthouse named the font swap. The plan said that in that case "change nothing, and leave it to plan 14-39", but 14-39 was already complete and had not touched the fallback face.
  - The fallback face is also pinned by an owner ruling (Phase 2 D-41 R2-19).
- **What was done:**
  - I stopped with a `checkpoint:decision`, with pictures and a trial Lighthouse run.
  - The owner chose "Drop Arial Narrow (Recommended)" (D-121), and the one-line change went into the three places that pin the face.
  - The page files are unchanged.
- **Files:** web/src/ui/base.css, web/visual/reference/rulings.css, web/scripts/font-metrics.test.ts
- **Commit:** 36fc56f4

**2. The guard holds the font files instead of watching until the network is idle**
- **Why:** watching the natural load was not reliable. In some runs the fonts arrived before first paint, so no shift showed even with the faulty face. Holding the fonts makes the check give the same answer on every run.
- **Chromium still checks layout-shift entries as well:** no entry may name the block.

**3. Phase 2 deferred item TOOL-WR-11 marked resolved**
- `.planning/phases/02-web-foundation-design-system/deferred-items.md` now points at D-121 and 36fc56f4.

### Process slips (no effect on the repo)

**4. A `python -I -` hung (my mistake)**
- **What happened:** at about 08:01 I ran a command that read stdin, which breaks the stdin rule. It hung as background task bnrv710vs (python PID 5896).
- **Why it is still there:** the permission check refused both my attempts to stop it. The orchestrator has passed it to the owner.
- **Effect:** it holds no port, lock or database.

**5. A picture run hung, and I stopped it**
- **What happened:** `page.screenshot` waits for fonts, so with the fonts held it never returned.
- **What I did:** I stopped that run's process tree (npm PID 13808 and its children, all started by me) and its wait loop. The pictures were then taken with CDP screenshots.
- **After:** port 5199 was free, and the e2e and site-content locks clear themselves once stale.

**6. Temporary specs deleted**
- The two temporary specs (`zz-explore-ls.spec.ts`, `zz-pictures-14-41.spec.ts`) were never committed and are deleted.

## Not met

- **Every category at 0.95 or more on all four pages.** Performance on `/contact` (0.93) and `/` (0.94) was already under 0.95 before this plan and is unchanged by it. It stays as open ledger item 10 (14-36); no duplicate ledger item was added.

## Owner items

1. **Lighthouse performance and LCP:**
   - `/contact` at 0.93 and `/` at 0.94 to 0.95 still miss 0.95.
   - LCP is 2.29 to 2.79 s on all four pages (report-only, D-29).
   - Recommendation: before the D-05 live audit (14-27), look at what holds back the first paint on `/contact`. Never move the limit.
2. **Stuck python process (task bnrv710vs, PID 5896):** it was started by this plan's executor by mistake and could not be stopped from here. The orchestrator has passed it to you.

## Threat model

- **T-14-76:** mitigated. Both builds were measured before and after, and every public row is within 150.00 KB.
- **T-14-SC:** mitigated. No package was added.
- **No new threat surface:** the change is one CSS font source.

## Self-Check: PASSED

- FOUND: web/e2e/layout-shift.spec.ts (`git grep -c "@layout-shift"` is 1, the one test title line that all 8 cases share; `git grep -c "/contact"` is 2)
- FOUND: commits 94b67123, c3f1bbd9 and 36fc56f4 are ancestors of HEAD
- FOUND: base.css, rulings.css and font-metrics.test.ts no longer list `local("Arial Narrow")` in the fallback face, and `--font-display` still ends with `"Arial Narrow", sans-serif`
