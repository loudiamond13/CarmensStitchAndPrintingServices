# Phase 14 deferred items

*Created: 2026-11-28T23:41:00-06:00 · Updated: 2026-12-04T07:30:00-06:00*

Out-of-scope findings logged by executors. Nothing here was fixed by the plan that found it.

## Found by plan 14-22

- **The parity build is over the public JS limit at the plan's starting commit.** `npx vite build --mode parity` (the build `npm run parity` runs) stops with `public JS (privacy) is 150.41 KB, over its 150.00 KB limit` (the other seven public rows are under). It fails the same way with plan 14-22's layout changes reverted, so plan 14-22 did not cause it. The parity build leaves out the initial-chunk grouping (`codeSplitting` is off when `parityEntry` is true in `vite.config.ts`), which probably explains why it measures more than the `budget` and `production` builds, which pass (not investigated). The look-equality run (`npm run parity`) cannot build until this is settled. Needs a decision on whether the parity build measures the public limit at all or gets its own figure (the limit itself is never moved, D-42, D-74).
  - **Resolved by 14 D-104 (owner, 2026-11-29; G-02 in the wave 3 review fix pass).** The parity build shows the public rows as `not checked (D-104)` and no longer fails on them. The budget, e2e and production builds keep the 150 KB limit exactly. `npx vite build --mode parity` now exits 0 (Privacy still measures 150.41 KB there). See `docs/web/budgets.md`, "The builds".

## Found by plan 14-24

- **Load flake: `AdminLayout.test.tsx` "adds the staff app tags to the head while it shows, and removes them when it leaves".** In the full unit run (475 files, 827 s) it failed once with `expected null not to be null` at line 1432 (no manifest link in the head right after `renderAt('/admin/orders')`). Re-run alone it passed (81 of 81). Plan 14-24 did not touch `AdminLayout` or `useAdminHeadTags`. The tags are added in an effect, so a test that reads the head right after the first render may be early on a loaded machine (not investigated). Recommendation: wait for the tag in the test (`await waitFor(...)`) in a later fix pass, with no change to the app.

## Found by plan 14-36

- **The local Lighthouse gate misses performance on /contact (and by noise on / or /products) on seeded CSPS_E2E.** Plan 14-36 made a local `npm --prefix web run lighthouse` seed and use CSPS_E2E (14 D-54). Two full runs on 2026-12-01 both exited 1. Run 1: / 0.94, /products 0.96, /gallery 0.96, /contact 0.93. Run 2: / 0.95, /products 0.94, /gallery 0.97, /contact 0.93. Accessibility, best practices and SEO were 1 on every page; CLS stayed under 0.05 (/contact 0.043, /products 0.041); TBT 0 to 30 ms. LCP (report only, D-29): /contact 2790 and 2767 ms, the other pages 2270 to 2550 ms. /gallery now passes, which was the point of D-54. The plan changed only which database the host reads, not any page, so it did not cause the /contact miss (not proven on CSPS_Dev, because this run must not touch it). The /contact CLS culprit printed is `main#main > section.relative`. Recommendation: a later fix pass finds why /contact's LCP is near 2.8 s (the Contact hero or the map card) and makes the page faster; the 0.95 limit is never moved. Reports: `artifacts/lighthouse-14-36.log` and `artifacts/lighthouse-14-36-run2.log` (git-ignored).

## Found by plan 14-39

- **The Chromium `@money` parity rows fail on the `kpi-loading` case, before and after the font change.** `npm --prefix web run parity -- --grep @money --project chromium` fails 6 rows (light and dark, 390 and 1440 px, rest and the @motion pass) on `kpi-loading: pixels`: 488, 2116, 349 and 1453 differing pixels, all inside the skeleton shimmer's gradient band, none in any text. The same command with the three app files put back to the @fontsource imports (2026-12-02) fails the same 6 rows with exactly the same pixel counts, so the cut-down fonts did not cause it. Firefox and WebKit pass the same rows, and every other row in the six public groups passes. Recommendation: a later fix pass checks why Chromium rasterises the paused shimmer gradient differently on the two sides (the FREEZE and repaint steps in `visual/parity.spec.ts`); no exception is added without the owner.
- **Known load flake seen again:** in the full public-groups run (4 workers) the Firefox `@layouts-auth @brand` 390 px test failed on Firefox's "preloaded with link preload was not used within a few seconds" warning for the Archivo latin file (the Phase 5 note in `05-profile-user-management/deferred-items.md`). It passed alone (8 of 8). The visual guard has no allowance for that warning, unlike `web/e2e/fixtures.ts`.

## Found by the restore drill (plan 14-17, 14 D-131)

- **Repeat the restore drill after the legacy data import, before go-live (D-131, backlog).** The 2026-12-03 drill ran on a live database with no orders or quote requests, so it proved the backup restores, passes its checks, carries the deployed schema and opens the app, but not that real data survives. Run `tools/scripts/Restore-BackupDrill.ps1` again on a fresh control-panel backup once the legacy data is in, with the owner's live counts.
- **Fixed in plan 14-17: `-Drop` and `-Replace` failed in the drill script.** A variable named `$drop` was the `[switch]$Drop` parameter (PowerShell names ignore case), so dropping the copy threw. Renamed to `$dropCommand`; `RestoreDrillScriptTests.ScriptNeverReusesAParameterNameInAnotherCase` guards it.

## Found by the react-router bump (14 D-127, D-129)

- **Move the page fade to React's `<ViewTransition>` before react-router 9.** react-router 8.5 deprecates the `viewTransition` option the PERF-07 fade uses (`UiLink.tsx`). It still works in v8, so the owner kept it with a lint exception (D-129). The move needs its own plan: the reduced-motion and same-page guards (14-06, D-48), the `useTransitionNavigate` hook and its lint ban (14-30), the e2e `@view-transitions` cases, and the public JS limit (Privacy has about 0.16 KB headroom after D-127).
- **The budget failure is hidden in the production build output.** When a page is over its limit, the budget plugin fails in `generateBundle`, but the build then prints only the service worker step's error (`ENOENT ... wwwroot/index.html`, from vite-plugin-pwa `closeBundle`). The build still fails, so nothing ships, but the real cause is only in `artifacts/budget/budget.production.json`. Seen 2026-12-03 during D-127.

## Found by plan 14-26 (keyboard pass; owner away, so parked for the owner)

- **Owner question A (RULED: option 1, 14 D-142, owner 2026-12-04; follow-up work after plan 14-26, not done yet): the a11y record record's script differs from the built screens in nine steps.** The keyboard walk (`web/e2e/keyboard-flows.spec.ts`, tag `@keyboard-flows`) passes every step by keyboard alone. It records each difference as a note instead of failing, because none of them stops a keyboard user. The NVDA and VoiceOver passes in plan 14-28 use the same script, so in these steps the tester will hear something other than what the record says:
  - 1.14 and 2.1: the record says the first Tab stop on the new page is "Skip to main content". The walk notes where the first Tab really lands.
  - 2.7: the Confirm new password box has its own Show password button after it. The record lists one.
  - 3.3: Address (optional) is a one-line field. The record says "multi line".
  - 3.6: the New Order form opens with an empty Item 1, so Add Item makes Item 2. No "Preview" mark shows beside Items subtotal.
  - 4.10: the permanent delete dialog asks you to type the order number before the delete button works. The record does not mention that box.
  - 3.8: a new order has four tabs (Items, Payments, Discounts, Expenses), so Items is read as "1 of 4". Refunds is a fifth tab only when the order has refunds or is overpaid. The record says "1 of 5".
  - 6.5 and 6.7: Take Photo and Choose Photos show only on touch screens. After the first pick, a PC window (even a narrow one) shows the drop zone with a "browse" button instead, and more photos are added through it.
  - Options: (1) **recommended:** correct the record's script to match the built screens before plan 14-28, so the screen reader passes are judged against what was built; no app change. (2) Change the screens to match the script (for example a multi-line Address box or a Preview mark). That changes the UI, so it needs its own plan. (3) Leave both, and the plan 14-28 tester notes each difference.
- **Owner question B (RULED: option 1, 14 D-143, owner 2026-12-04; follow-up work after plan 14-26, not done yet): two hints are on screen but not linked to their control, so a screen reader may not read them with it.** 6.4: the photo rules line under Choose Photos is not the button's description. 8.7: the hint "Only staff see these. A note can't be changed or removed after it's added." is the Internal notes card subtitle, not the note box's description. The record expects each to be read with its control. Keyboard use is not affected, so both keyboard cells pass.
  - Options: (1) **recommended:** link each hint to its control with `aria-describedby` in a small fix plan, failing test first; nothing changes on screen. (2) Keep the screens and change the record's expected words. (3) Decide after the plan 14-28 NVDA and VoiceOver passes.
