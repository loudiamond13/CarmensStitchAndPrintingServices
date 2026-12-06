---
phase: "14"
created: "2026-11-28T03:01:45-06:00"
updated: "2026-12-05T08:09:27-06:00"
---

# Phase 14: Wave gate results

The end-of-wave gate runs `dotnet test --solution Csps.slnx` (CSPS_TEST_SQL=localdb, after the preflight) and `npm --prefix web run verify`.

## Wave 1 (plans 14-01 to 14-09, 14-11)

**First run (HEAD 6d6799bf):** 2 failures.

- `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus`: Admin `POST /api/testing/site-content` got 500, a `DbUpdateConcurrencyException` in `TestingSiteContentSeeder.ResetAsync`. Re-run alone 3 times: 599 of 599 passed each time. **Recorded as a load flake** (full-suite parallel load only; the test-only content seeder races under load). Not caused by wave 1, which did not touch the seeder.
- `web/scripts/license-policy.test.ts`: "No packages found in this path". Cause: the worktree had no `tools/openapi-gen/node_modules`. Restored with `npm ci --prefix tools/openapi-gen --ignore-scripts` (as `ci.yml` does; no package change). Re-run alone 3 times: 64 of 64 passed each time. **Environment gap, not a flake.**

**Code review:** `14-REVIEW.md`, 0 blockers, 5 warnings, 6 info. All 11 fixed (`14-REVIEW-FIX.md`, commits 39ab60e4 to 5fafe4ec).

**Second run after the fixes (HEAD 0dbd4b3f):** green.

- .NET: 11,094 total, 11,092 passed, 0 failed, 2 skipped.
- Web verify: exit 0. 459 test files, 12,262 tests passed. Budget, license gate (0 problems) and notices check passed.
- Wave-post gates: schema drift none, codebase drift skipped (no structure doc), UI safety gate no block.

## Wave 2 (plans 14-10, 14-12 to 14-16; 14-17 waits on the owner's backup)

**First run (HEAD 6fbd6c6c):** .NET green (11,111 passed, 0 failed, 2 skipped). Web verify failed on 1 test: `ComponentShowcasePage.lazy.test.tsx` "does not load the Phase 13 demos with the page..." (lazy chunk not found in time under full-suite load). Second sighting (14-16 saw it first, 3 of 3 alone). Fixed as G-01 (wait up to 15 s, assertion unchanged, commit 2e892af9).

**Code review:** `14-REVIEW.md` (wave 2), 0 critical, 2 warnings, 6 info. All 8 plus G-01 fixed (`14-REVIEW-FIX.md`, commits d18287ff to 2e892af9).

**Second run after the fixes (HEAD 93086cf3):** green.

- .NET: 11,114 total, 11,112 passed, 0 failed, 2 skipped. The wave 1 flake did not appear.
- Web verify: exit 0. 464 test files, 12,401 tests passed. Budget ok (public JS Privacy 149.95 of 150.00 KB), license gate passed, notices up to date (33 packages).

## Wave 3 (plans 14-19 to 14-22, 14-30)

**First run (HEAD 3d316c44):** green.

- .NET: 11,159 total, 11,157 passed, 0 failed, 2 skipped.
- Web verify: exit 0. 470 test files, 12,591 tests passed. Budget ok (public JS Privacy 149.89 of 150.00 KB), license gate passed, notices up to date (33 packages).

**Code review:** `14-REVIEW.md` (wave 3), 0 critical, 3 warnings, 8 info. Owner rulings on two of them: D-107 (msdeploy checks the certificate unless an opt-in switch is set) and D-108 (the D-102 guard stays). 12 fixed, IN-03 accepted by the owner (D-108). Owner builds G-02 (D-104, the parity build skips the size check) and G-03 (D-105, leaving the portal removes the staff head tags) are also fixed. The IN-06 side point was accepted as D-109 (`14-REVIEW-FIX.md`, commits 664fdc97 to 590295d4).

**Second run after the fixes (HEAD 4a73782c):** green.

- .NET: 11,159 total, 11,157 passed, 0 failed, 2 skipped. The wave 1 flake did not appear.
- Web verify: exit 0. 471 test files, 12,613 tests passed. Budget ok (public JS Privacy 149.94 of 150.00 KB in the budget build, 149.88 KB in the production build), license gate passed, notices up to date (33 packages).
- Wave-post gates: schema drift none (no migration, DbContext or configuration file changed), codebase drift skipped (no structure doc).
- Not run in the gate: Playwright. The fixer ran `@pwa` on Chromium, 5 of 5. Plan 14-22 measured the full Chromium project with workers blocked: 555 passed, 0 failed.

## Wave 4 (plans 14-23, 14-18)

**First run (HEAD c9622fc2):** green.

- .NET: 11,159 total, 11,157 passed, 0 failed, 2 skipped.
- Web verify: exit 0. 473 test files, 12,643 tests passed. Budget ok (public JS Privacy 149.88 of 150.00 KB), license gate passed, notices up to date (33 packages).

**Code review:** `14-REVIEW.md` (wave 4), 0 critical, 2 warnings, 4 info. 5 fixed. IN-03 (the footer tap-area overlap) was accepted by the owner as D-111, because the fix that changes nothing on screen does not fit the public JS budget. Plan 14-18 also brought D-110 (the quote form's message box scrolls fully into view on focus). See `14-REVIEW-FIX.md`, commits 5ca3f78d to b3660fc1.

**Second run after the fixes (HEAD a56e4157):** green.

- .NET: 11,159 total, 11,157 passed, 0 failed, 2 skipped. The wave 1 flake did not appear.
- Web verify: exit 0. 473 test files, 12,644 tests passed. Budget ok (public JS Privacy 149.93 of 150.00 KB in the budget build, 149.86 KB in the production build; admin JS 229.25 of 250.00 KB; Quote form 44.51 of 45.00 KB), license gate passed, notices up to date (33 packages).
- Wave-post gates: schema drift none (no migration, DbContext or configuration file changed), codebase drift skipped (no structure doc).
- Playwright, not part of the gate: plan 14-18 ran the full Firefox, WebKit and iPhone projects (`retries` 0). Firefox had 560 passed and 5 failed, WebKit 565 passed and 0 failed, iPhone 538 passed and 5 failed. All 10 failures were re-run alone: 9 were load flakes that passed alone, and 1 was a real test-helper fault, fixed in 3dfa5449. The fixer ran its touched Playwright cases on Chromium, Firefox and WebKit, all passing.

## Wave 5 (plan 14-24)

**First run (HEAD e3635d5f):** .NET green (11,159 total, 11,157 passed, 0 failed, 2 skipped). Web verify failed on 1 test: `OrderFormPage.test.tsx` "has no axe violations with the card in each state" (New Order card) timed out at 5 s. Re-run alone 3 times: 113 of 113 passed each time. Not touched by wave 5.

**Code review:** `14-REVIEW.md` (wave 5), 0 critical, 6 warnings, 4 info. Owner rulings: D-112 (a boot timeout or cancel keeps the error screen, and must not switch the offline check off) and D-113 (the three email-link pages keep their own failure). 8 fixed, WR-06 accepted by the owner (D-113), IN-03 left as UI-SPEC W3 defines it and noted for the owner's UI review (`14-REVIEW-FIX.md`, commits ec5d9dc1 to 5302c807).

**Second run after the fixes (HEAD 36cf8feb):** .NET green (11,157 passed, 0 failed, 2 skipped; the wave 1 flake did not appear). Web verify failed on the same New Order axe test (second sighting; 2.6 s of 5 s alone). Fixed as **G-04**: a 20 s time limit for that one test, assertions unchanged (7f62beb2).

**Third run (HEAD 7f62beb2, web only):** all 12,692 tests passed, then `build` failed. The real cause was the production budget: public JS Privacy **150.02 KB, over 150.00** (the error shown was vite-plugin-pwa's missing `index.html`, which only follows the budget error). The budget-mode build said 149.81, so plan 14-24 and the fixer did not see it. Cause, found by building 3e0a417c for comparison: plan 14-24 made the admin route file load five more small chunks at start, and the public entry lists each of their file names for preloading (+140 B gzip). Fixed as **G-05**: one Rolldown code-splitting group for the admin boot check (a454c97a), and the D-42 config test updated to pin it (8d665467). Playwright `@pwa` on Chromium after G-05: 17 of 17.

**Final run (HEAD 8d665467, web only; no .NET file changed after 36cf8feb):** green.

- Web verify: exit 0. 475 test files, 12,695 tests passed. Production build: public JS Privacy 149.77 of 150.00 KB, admin JS 230.46 of 250.00, Quote form 43.91 of 45.00, CSS 20.58 of 35.00. Budget build: Privacy 149.76, admin 231.40, Quote form 44.46. License gate passed, notices up to date (33 packages).
- Wave-post gates: schema drift none (no migration, DbContext or configuration file changed), codebase drift skipped (no structure doc).
- Playwright, not part of the gate: plan 14-24 ran `@pwa` (Chromium and iPhone projects) and `@showcase` on Chromium, all passing. The fixer and G-05 each re-ran `@pwa` on Chromium: 17 of 17.
- Process note: the executor left a hung `python -I -` (reads stdin) that the permission system would not let it stop; it touches no file, port or database and was reported to the owner.

## Wave 6 (plan 14-25)

**First run (HEAD aa172bf9):** web verify green (475 test files, 12,695 tests; production Privacy 149.77 of 150.00 KB, admin 230.46). .NET: 11,178 total, 11,175 passed, 1 failed, 2 skipped. The failure was `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus` again (Anonymous `POST /api/testing/site-content` got 500, `DbUpdateConcurrencyException` in `TestingSiteContentSeeder.ResetAsync`). Second sighting after wave 1. Re-run alone 3 times: 1 of 3 failed (599 tests, 1 failure), so it is a real race, not only load. Per D-68 it was fixed, never loosened (G-06 below).

**Code review:** `14-REVIEW.md` (wave 6), 0 critical, 9 warnings, 7 info. All 16 fixed (`14-REVIEW-FIX.md`, commits d41d87ed to 6703eaae). Owner ruling D-114 (IN-04: the Signed date need not follow the newest Done date). WR-07 was settled by re-running `@pwa` on Chromium (17 of 17) after the last spec change, so the service worker row is Done.

**G-06** (acb23cf2): the test-only content reset and a Manager's real share-picture removal both change the versioned SiteSettings row. The real writer takes the site-content lock in a transaction; the reset did not. The reset now takes the same lock (`DatabaseLocks.TakeAsync`, EF's own API) inside one transaction. A new seeder test failed first with the gate's exact error. The matrix test is unchanged. Alone after the fix: 6 of 6 runs, 599 of 599 each.

**Second run after the fixes (HEAD 6b797c45):** green.

- .NET: 11,226 total, 11,224 passed, 0 failed, 2 skipped.
- Web verify: exit 0. 475 test files, 12,695 tests passed. Production build: Privacy 149.77 of 150.00 KB, admin 230.46 of 250.00, Quote form 43.91 of 45.00. Budget build: Privacy 149.76, admin 231.40, Quote form 44.46. License gate passed, notices up to date (33 packages).
- Wave-post gates: schema drift none (no migration, DbContext or configuration file changed; G-06 changes a test-only seeder's transaction only), codebase drift skipped (no structure doc).
- Playwright, not part of the gate: `@pwa` on Chromium, 17 of 17, for the checklist's service worker row.

## Wave 7 (gap plans 14-31 to 14-36; 14-40 waits for plan 14-17)

Plans run one at a time in this worktree: 14-32 (Newtonsoft.Json 13.0.4, the owner's yes under D-75), 14-31, 14-33, 14-34 (owner rulings D-116 to D-118), 14-35 and 14-36. Plan 14-40 depends on the 14-17 restore drill, which waits on the owner's backup.

**First run (HEAD c4f4915d):** green.

- .NET: 11,237 total, 11,235 passed, 0 failed, 2 skipped.
- Web verify: exit 0. 475 test files, 12,728 tests passed. Production build: Privacy 149.72 of 150.00 KB, admin 230.45, Quote form 43.91. License gate passed, notices up to date (33 packages).

**Code review:** `14-REVIEW.md` (wave 7), 0 critical, 8 warnings, 5 info. Owner ruling D-119 (WR-06: no Release build step in CI; the local guard test is made sturdier). 12 fixed; IN-05 (the local /contact Lighthouse performance 0.93) is deferred to wave 8, where plans 14-39 and 14-41 work on /contact (`14-REVIEW-FIX.md`, commits 5febf374 to bd784c4f).

**Second run after the fixes (HEAD bd354ff8):** .NET green (11,263 total, 11,261 passed, 0 failed, 2 skipped). Web verify failed on 1 test: `OrderFormPage.test.tsx` "cannot be left through the dialog while a save is pending, and lands on the order when the save ends" (the save had ended before the test checked the page had not moved). Re-run alone 3 times: 113 of 113 each. Its second sighting (Phase 12 had one). Fixed as **G-07** (89d67b64): the save answers only when the test releases it, right after that check; the assertions are unchanged.

**Final run (HEAD 89d67b64, web only; no .NET file changed after bd354ff8):** green.

- Web verify: exit 0. 475 test files, 12,738 tests passed. Production build: Privacy 149.72 of 150.00 KB, admin 230.45 of 250.00, Quote form 43.91 of 45.00. Budget build: Privacy 149.75, admin 231.38, Quote form 44.46. License gate passed, notices up to date (33 packages).
- Wave-post gates: schema drift none (no migration, DbContext or configuration file changed), codebase drift skipped (no structure doc).
- Playwright and parity, not part of the gate: 14-33 ran `@gallery-lightbox` on Chromium and iPhone (13 passed, 1 phone-only skip); 14-34 ran parity `@layouts-public` on all three engines (14 of 14).
- Local Lighthouse on seeded CSPS_E2E (14-36): /contact performance 0.93 in both runs (target 0.95), /, /products and /gallery 0.94 to 0.97; CLS under 0.05 everywhere. Deferred to wave 8 (IN-05).
- Left for later: the fixer's first, cut-off Server run left 8 `CSPS_Test_<guid>` databases on LocalDB; the project clean-up script removes them after 120 minutes.

## Wave 8 (gap plans 14-37, 14-39, 14-41)

Plans run one at a time in this worktree: 14-39 (cut-down brand fonts, owner ruling D-120), 14-41 (Arial Narrow leaves the Barlow fallback face, D-121) and 14-37 (stuck photo removals, D-84 and D-115).

**First run (code at 98baaabe; be5b3b87 adds only the review report):** .NET green, web 1 load flake.

- .NET: 11,289 total, 11,287 passed, 0 failed, 2 skipped.
- Web verify: exit 1. 476 test files, 12,776 tests: 12,775 passed, 1 failed. The failure was `GalleryPage.test.tsx` "shows more tiles first when the last item shown was beyond the first 24, then focuses its tile" (the tile was not focused yet). Re-run alone 3 times: 28 of 28 each. First sighting, so recorded in the flake log, not changed (D-68).

**Code review:** `14-REVIEW.md` (wave 8), 0 critical, 4 warnings, 9 info. 12 fixed (`14-REVIEW-FIX.md`, commits 66f61929 to 023494b5). IN-09 became owner ruling D-122 (measure a Roboto stand-in face for Android), to be built in a new gap plan. The fixer's two follow-up questions became D-123 (refused stored files are left alone) and D-124 (the font tool tests stay manual).

**Second run after the fixes (HEAD 101981a3):** green.

- .NET: 11,315 total, 11,313 passed, 0 failed, 2 skipped.
- Web verify: exit 0. 476 test files, 12,777 tests passed (the wave 8 Gallery flake did not appear). Production build: Privacy 149.74 of 150.00 KB, Contact 148.92, admin 230.49 of 250.00, Quote form 43.91 of 45.00, CSS 20.67 of 35.00. Budget build: Privacy 149.74, admin 231.38, Quote form 44.46. License gate passed, notices up to date (33 packages).
- Wave-post gates: schema drift none (no migration, DbContext or configuration file changed since b00f244a), codebase drift skipped (no structure doc).
- Playwright, not part of the gate: the fixer ran `@layout-shift` on Chromium, 4 of 4, after WR-04.
- Local Lighthouse on seeded CSPS_E2E (wave 7 IN-05, re-measured after 14-39 and 14-41), two runs on an idle machine: **still red.** Performance run 1 / run 2: `/` 0.94 / 0.94, `/products` 0.96 / 0.94, `/gallery` 0.96 / 0.97, `/contact` 0.94 / 0.93 (target 0.95). Accessibility, best practices and SEO 1 on every page; CLS 0.0009 to 0.0017 (was up to 0.043); TBT 0 to 58 ms. LCP (report only, D-29) 2.27 to 2.78 s. FCP alone is 2.07 s on `/` and 2.30 s on `/contact`, and Lighthouse names the one stylesheet as render-blocking (about 300 ms). The fonts fixed the layout shift but did not lift the score. Needs a gap plan that makes the first paint faster; the 0.95 limit stays.

## Flake log

| Test | Seen | Alone | Outcome |
|------|------|-------|---------|
| `OrderItemModal.test.tsx` "sends one request for a double click" (2 writes, expected 1) | react-router 8.5.2 bump verify (14 D-127), full suite, 2026-12-03 | 3 of 3 pass (33 of 33) | Load flake, first sighting, recorded. Fix only if it repeats (D-68) |
| `GalleryPage.test.tsx` "shows more tiles first when the last item shown was beyond the first 24, then focuses its tile" | wave 8 gate first run, full suite | 3 of 3 pass (28 of 28) | Load flake, first sighting, recorded. Fix only if it repeats (D-68) |
| `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus` | wave 1 gate, full suite | 3 of 3 pass | Load flake, recorded; watch in later gates. If it repeats, give it to plan 14-18 or a gap plan (owner ruling 14 D-68, R-20). Not seen in the wave 2 to wave 5 gates. Seen again in the wave 6 gate (1 of 3 alone): fixed as G-06 (acb23cf2); 6 of 6 alone after, and passed in the wave 6 re-run |
| Playwright showcase and sweep cases near their time limit (expenses-sweep Phase 6 showcase at 1440 px, dashboard showcase at 1440 px Blush, orders-sweep UIC-70, and others; see `14-18-SUMMARY.md`) | 14-18 full Firefox and iPhone runs, under load | each passed alone | Load flakes, recorded. The expenses-sweep case takes 2.3 to 3.0 of its 4 minutes alone. Follow-up: a longer time limit or a split, in a later plan |
| `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus`, a second cause: Admin `GET /api/v1/dashboard/summary` got 500, a SQL deadlock victim in `OrderReader.ListNewestAsync` | wave 6 fixer, one full Server run | passed alone right after | Load flake, recorded; not the seeder. Watch under D-68: fix only if it repeats, never loosen. Not seen in the wave 6 re-run. Same cause as the 2026-12-05 row below, so fixed by the same commit (a08b5cf5) |
| `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus`, third sighting: Admin `GET /api/v1/orders` got 500, a SQL deadlock victim in `OrderReader.ListAsync` | 2026-12-05 full .NET gate; the class alone failed 2 of 3 runs | the method alone passed 6 of 6 (a cleaner connection pool at the start) | **Repeat, so fixed under D-68 (ruling 14 D-151, a08b5cf5).** Root cause: the staff ledger read left its pooled connection at serializable, so a later request on that connection read at serializable and deadlocked with a writer (debug session `orders-list-deadlock-matrix`, resolved). The wave 6 `ListNewestAsync` deadlock has the same cause. The wave 1 `DbUpdateConcurrencyException` in the seeder does not, and stays a recorded load flake. After the fix: the class passed 3 of 3 runs (599 of 599 each) and 30 bursts with the ledger rows in had 0 deadlock 500s |
| `OrderFormPage.test.tsx` "cannot be left through the dialog while a save is pending" | Phase 12 wave 12 gate; wave 7 re-run gate, full suite | 3 of 3 pass | Fixed as G-07 (the save waits for the test, same assertions, 89d67b64); passed in the final wave 7 run |
| `OrderFormPage.test.tsx` "has no axe violations with the card in each state" (New Order card) | wave 5 gate first and second runs, full suite | 3 of 3 pass (2.6 s of 5 s) | Fixed as G-04 (20 s time limit, same assertions, 7f62beb2); passed in the final wave 5 run |
| `AdminLayout.test.tsx` "adds the staff app tags to the head while it shows..." | plan 14-24 full unit run | 81 of 81 pass | Load flake, recorded in `deferred-items.md` by plan 14-24; not seen in the wave 5 gate runs |
| `ComponentShowcasePage.lazy.test.tsx` Phase 13 demos case | 14-16 full unit run; wave 2 gate first run | 3 of 3 pass | Fixed as G-01 (longer wait for the lazy chunk, same assertion); passed in the wave 2 re-run |
