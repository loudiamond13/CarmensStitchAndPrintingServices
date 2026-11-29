# Phase 14 deferred items

*Created: 2026-11-28T23:41:00-06:00 · Updated: 2026-11-28T23:41:00-06:00*

Out-of-scope findings logged by executors. Nothing here was fixed by the plan that found it.

## Found by plan 14-22

- **The parity build is over the public JS limit at the plan's starting commit.** `npx vite build --mode parity` (the build `npm run parity` runs) stops with `public JS (privacy) is 150.41 KB, over its 150.00 KB limit` (the other seven public rows are under). It fails the same way with plan 14-22's layout changes reverted, so plan 14-22 did not cause it. The parity build leaves out the initial-chunk grouping (`codeSplitting` is off when `parityEntry` is true in `vite.config.ts`), which probably explains why it measures more than the `budget` and `production` builds, which pass (not investigated). The look-equality run (`npm run parity`) cannot build until this is settled. Needs a decision on whether the parity build measures the public limit at all or gets its own figure (the limit itself is never moved, D-42, D-74).
