---
phase: "14"
created: "2026-11-28T03:01:45-06:00"
updated: "2026-11-30T13:59:00-06:00"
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

## Flake log

| Test | Seen | Alone | Outcome |
|------|------|-------|---------|
| `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus` | wave 1 gate, full suite | 3 of 3 pass | Load flake, recorded; watch in later gates. If it repeats, give it to plan 14-18 or a gap plan (owner ruling 14 D-68, R-20). Not seen in the wave 2 to wave 5 gates. Seen again in the wave 6 gate (1 of 3 alone): fixed as G-06 (acb23cf2); 6 of 6 alone after, and passed in the wave 6 re-run |
| Playwright showcase and sweep cases near their time limit (expenses-sweep Phase 6 showcase at 1440 px, dashboard showcase at 1440 px Blush, orders-sweep UIC-70, and others; see `14-18-SUMMARY.md`) | 14-18 full Firefox and iPhone runs, under load | each passed alone | Load flakes, recorded. The expenses-sweep case takes 2.3 to 3.0 of its 4 minutes alone. Follow-up: a longer time limit or a split, in a later plan |
| `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus`, a second cause: Admin `GET /api/v1/dashboard/summary` got 500, a SQL deadlock victim in `OrderReader.ListNewestAsync` | wave 6 fixer, one full Server run | passed alone right after | Load flake, recorded; not the seeder. Watch under D-68: fix only if it repeats, never loosen. Not seen in the wave 6 re-run |
| `OrderFormPage.test.tsx` "has no axe violations with the card in each state" (New Order card) | wave 5 gate first and second runs, full suite | 3 of 3 pass (2.6 s of 5 s) | Fixed as G-04 (20 s time limit, same assertions, 7f62beb2); passed in the final wave 5 run |
| `AdminLayout.test.tsx` "adds the staff app tags to the head while it shows..." | plan 14-24 full unit run | 81 of 81 pass | Load flake, recorded in `deferred-items.md` by plan 14-24; not seen in the wave 5 gate runs |
| `ComponentShowcasePage.lazy.test.tsx` Phase 13 demos case | 14-16 full unit run; wave 2 gate first run | 3 of 3 pass | Fixed as G-01 (longer wait for the lazy chunk, same assertion); passed in the wave 2 re-run |
