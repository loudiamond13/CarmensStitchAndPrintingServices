---
phase: 14-hardening-release-readiness
plan: 42
subsystem: web, performance
tags: [icons, bundle-budget, perf-01, d-127, d-130, react-router]
created: "2026-12-03T19:30:00-06:00"
updated: "2026-12-03T19:30:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14 D-127 (react-router 8.5.2 bump and Privacy trim), 14 D-130 (owner: split staff icons out)"
provides:
  - "web/src/components/brand/icons.ts: the 31 public drawings (PUBLIC_ICONS), the registry and findIcon"
  - "web/src/components/brand/allIcons.ts: the full set in App. D.5 order and registerAllIcons, called by the admin route table and the dev parity page"
  - "A test guard: public page and public layout tests get the public set only, so a staff icon on a public page fails its test"
affects: [14-26, 14-27]
actuals:
  tasks: 2
  commits: 1
key-files:
  created:
    - web/src/components/brand/allIcons.ts
    - web/src/components/brand/iconRegistry.test.tsx
  modified:
    - web/src/components/brand/icons.ts
    - web/src/components/brand/Icon.tsx
    - web/src/modules/admin/routes.tsx
    - web/src/dev/parity-main.tsx
    - web/src/test/setup.ts
    - web/src/components/brand/Icon.test.tsx
    - web/src/components/brand/brand.test.tsx
    - web/src/modules/admin/pages/ComponentShowcasePage.test.tsx
    - web/src/modules/admin/components/showcase/ShowcaseDemos.tsx
    - docs/web/budgets.md
key-decisions:
  - "D-130 (owner, 2026-12-03): staff-only icon drawings leave the public entry chunk. Answer: \"Split staff icons out (Recommended)\"."
  - "The public set was found by scanning every module the public pages can load (the production build graph, lazy pieces included) for icon names, then confirmed by running all 57 public test files with the public set only (1,026 tests passed). No public icon name comes from server data."
  - "Icon renders the drawing with createElement: react-hooks/static-components rejects JSX for a component returned by a call during render, and findIcon only returns fixed module-level drawings."
  - "The first D-127 Contact trim (the public banner in place of ErrorState on the Contact page and the quote-form fallback) is undone: it only moved 0.72 KB from Contact into the Quote form piece. The calendarDate and ProductsError file splits stay."
requirements-completed: []
---

# Plan 14-42 summary: staff-only icons leave the public download

*Created: 2026-12-03T19:30:00-06:00 · Updated: 2026-12-03T19:30:00-06:00*

## What changed

All 73 icon drawings used to ship in the entry chunk every page loads. Now only the 31 that public pages draw ship there. The other drawings load with the admin route table, which registers them before any staff screen renders. Nothing on screen changes.

If a public page ever asks for a staff-only icon, its unit test fails (the lookup throws outside production). The shipped build draws an empty box of the same size instead of crashing.

## Numbers (gzip, KB)

| Page or piece | react-router 8.5.2, before | After plan 14-42 | Limit |
|---|---|---|---|
| Privacy | 150.90 | 146.54 | 150 |
| Contact | 150.05 | 146.91 | 150 |
| Home | 148.32 | 145.37 | 150 |
| Terms | 149.03 | 144.67 | 150 |
| Admin | 231.59 | 232.98 | 250 |
| Quote form (production / budget build) | 44.4 / 45.10 (after the first trim) | 43.92 / 44.48 | 45 |

The "before" column is the production build with react-router 8.5.2 and no trim, except the Quote form row, which is the budget build after the first Contact trim (the failure that led to D-130).

## Checks

- `npm run verify` (web): exit 0. 478 test files, 12,786 tests passed. Production and budget builds within every limit. License gate passed, notices up to date (34 packages).
- `dotnet test --project tests/Csps.ArchitectureTests`: 560 of 560 passed.
- All 57 public test files with the public icon set only: 1,026 tests passed.
- A throwaway test under `src/modules/public` confirmed the setup gives public test files the public set only (deleted after).

## Deviations

- The full set lives in `allIcons.ts`, not the plan's `staffIcons.ts`: the existing icon tests check the whole map in App. D.5 order, so one ordered map is kept and registered as a whole.
- `test/publicIcons.ts` was not needed: the setup picks the public set by test file path, so new public tests are covered without a call.
