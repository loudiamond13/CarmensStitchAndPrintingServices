# Phase 14 deferred items

*Created: 2026-11-28T23:41:00-06:00 · Updated: 2026-12-01T22:06:23-06:00*

Out-of-scope findings logged by executors. Nothing here was fixed by the plan that found it.

## Found by plan 14-22

- **The parity build is over the public JS limit at the plan's starting commit.** `npx vite build --mode parity` (the build `npm run parity` runs) stops with `public JS (privacy) is 150.41 KB, over its 150.00 KB limit` (the other seven public rows are under). It fails the same way with plan 14-22's layout changes reverted, so plan 14-22 did not cause it. The parity build leaves out the initial-chunk grouping (`codeSplitting` is off when `parityEntry` is true in `vite.config.ts`), which probably explains why it measures more than the `budget` and `production` builds, which pass (not investigated). The look-equality run (`npm run parity`) cannot build until this is settled. Needs a decision on whether the parity build measures the public limit at all or gets its own figure (the limit itself is never moved, D-42, D-74).
  - **Resolved by 14 D-104 (owner, 2026-11-29; G-02 in the wave 3 review fix pass).** The parity build shows the public rows as `not checked (D-104)` and no longer fails on them. The budget, e2e and production builds keep the 150 KB limit exactly. `npx vite build --mode parity` now exits 0 (Privacy still measures 150.41 KB there). See `docs/web/budgets.md`, "The builds".

## Found by plan 14-24

- **Load flake: `AdminLayout.test.tsx` "adds the staff app tags to the head while it shows, and removes them when it leaves".** In the full unit run (475 files, 827 s) it failed once with `expected null not to be null` at line 1432 (no manifest link in the head right after `renderAt('/admin/orders')`). Re-run alone it passed (81 of 81). Plan 14-24 did not touch `AdminLayout` or `useAdminHeadTags`. The tags are added in an effect, so a test that reads the head right after the first render may be early on a loaded machine (not investigated). Recommendation: wait for the tag in the test (`await waitFor(...)`) in a later fix pass, with no change to the app.

## Found by plan 14-36

- **The local Lighthouse gate misses performance on /contact (and by noise on / or /products) on seeded CSPS_E2E.** Plan 14-36 made a local `npm --prefix web run lighthouse` seed and use CSPS_E2E (14 D-54). Two full runs on 2026-12-01 both exited 1. Run 1: / 0.94, /products 0.96, /gallery 0.96, /contact 0.93. Run 2: / 0.95, /products 0.94, /gallery 0.97, /contact 0.93. Accessibility, best practices and SEO were 1 on every page; CLS stayed under 0.05 (/contact 0.043, /products 0.041); TBT 0 to 30 ms. LCP (report only, D-29): /contact 2790 and 2767 ms, the other pages 2270 to 2550 ms. /gallery now passes, which was the point of D-54. The plan changed only which database the host reads, not any page, so it did not cause the /contact miss (not proven on CSPS_Dev, because this run must not touch it). The /contact CLS culprit printed is `main#main > section.relative`. Recommendation: a later fix pass finds why /contact's LCP is near 2.8 s (the Contact hero or the map card) and makes the page faster; the 0.95 limit is never moved. Reports: `artifacts/lighthouse-14-36.log` and `artifacts/lighthouse-14-36-run2.log` (git-ignored).
