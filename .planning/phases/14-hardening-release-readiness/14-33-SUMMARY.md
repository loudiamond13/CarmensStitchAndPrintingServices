---
phase: 14-hardening-release-readiness
plan: 33
subsystem: web, a11y, docs
tags: [gallery, lightbox, tap-zones, screen-reader, order-photos, a11y-05, r-12, r-34, d-60, d-82]
created: "2026-12-01T19:26:17-06:00"
updated: "2026-12-01T19:26:17-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-12 and R-34 and rulings 14 D-60 and D-82"
provides:
  - "The gallery viewer's phone tap zones are named Previous image and Next image, like the 56 px buttons"
  - "Removing a draft photo is announced 'Photo removed. N photos left.'; a saved photo's delete still says 'Photo deleted. ...'"
  - "Flow 7 step 7.7 of the screen-reader script, the e2e guide and the record test use the new names"
affects: []
actuals:
  tokens: 7000
  tasks: 3
  commits: 3
plan_head_before: c61c7915a35a39456f59d8d4a6a85b3b7d842867
plan_head_after: 70b28d7396203e99aa4e0596313ea6160c83ab1e
tech-stack:
  added: []
  patterns:
    - "Two controls with one name, only one shown at a time: tests tell them apart by place (inside or outside the photo frame), never by a second name"
key-files:
  created: []
  modified:
    - web/src/modules/public/copy.ts
    - web/src/modules/public/components/GalleryLightbox.tsx
    - web/src/modules/public/components/GalleryLightbox.test.tsx
    - web/src/modules/public/pages/GalleryPage.test.tsx
    - web/e2e/gallery.spec.ts
    - docs/operations/a11y-manual-passes.md
    - docs/web/e2e.md
    - tests/Csps.ArchitectureTests/A11yManualRecordTests.cs
    - web/src/modules/admin/orderPhotosCopy.ts
    - web/src/modules/admin/components/OrderPhotoPicker.tsx
    - web/src/modules/admin/components/OrderPhotoPicker.test.tsx
key-decisions:
  - "No new ruling: the wording is fixed by 14 D-82 and D-60. The next free ruling number stays D-116"
requirements-completed: []
duration: 23min
completed: 2026-12-01
status: complete
---

# Phase 14 Plan 33: The phone tap zones read "Previous image" and "Next image", and a removed draft photo is announced as removed Summary

*Created: 2026-12-01T19:26:17-06:00 · Updated: 2026-12-01T19:26:17-06:00*

**On a phone the gallery viewer's two invisible tap zones are now named "Previous image" and "Next image", the same as the round desktop buttons, because both move between gallery items. Only one pair shows at a time, so a screen reader hears each name once. Removing a draft photo on the New Order form now says "Photo removed. N photos left."; deleting a saved photo still says "Photo deleted. ...".**

## Performance

- **Duration:** about 23 min (19:03 to 19:26, 2026-12-01 -06:00)
- **Tasks:** 3 of 3
- **Files:** 11 modified, none created

## Accomplishments

- R-34 part 1 (14 D-82): the tap zones use `COPY.previousImage` and `COPY.nextImage`. The `previousPhoto` and `nextPhoto` keys are gone from the lightbox copy. `showPhoto` and `altPhoto` stay (they name photos inside one item).
- R-12 (14 D-60): `announce.removed(left)` in `orderPhotosCopy.ts`, built like `deleted` (both share one `leftLine` helper). `OrderPhotoPicker.remove` uses it. `OrderPhotosCard` (a saved photo's delete) keeps `deleted`; it was the only other caller.
- Step 7.7 of the screen-reader script now expects "Previous image, button" and "Next image, button". The note about the "photo" names and its "If that confuses you" ask are gone. Step number and Results row unchanged.
- Parts 2 (Show password) and 3 (code screen focus) of R-34 were not touched. They wait for the NVDA pass (D-82).

## Task Commits

1. **Task 1: phone tap zones named Previous image and Next image** - `005095df` (fix)
2. **Task 2: screen-reader script, e2e guide and record test** - `61aa0158` (docs)
3. **Task 3: "Photo removed. N photos left."** - `70b28d73` (fix)

## TDD evidence

| Task | RED | GREEN |
| ---- | --- | ----- |
| 1 | `GalleryLightbox.test.tsx`: 5 failed, 28 passed (33). "Unable to find an accessible element with the role "button" and name "Previous image"" inside the photo frame | 33 passed (33). With `GalleryPage.test.tsx`: 61 passed (61) |
| 2 | `A11yManualRecordTests`: total 17, failed 1 (`Flow7CoversThePhoneTapZonesAndEscape`) | total 17, failed 0. With `OperationsRunbookTests`: total 26, failed 0 |
| 3 | `OrderPhotoPicker.test.tsx`: 3 failed, 15 passed (18). "Unable to find an element with the text: Photo removed. 2 photos left." (and the 1 and 0 forms) | With `OrderPhotosCard.test.tsx`: 80 passed (80). The OrderPhotosCard "Photo deleted. ..." assertions are unchanged |

## Bundle budgets (gzip, 1 KB = 1000 B)

| Row | Production before | Production after T1 | Production after T3 | Budget build before | Budget build after T1 | Budget build after T3 | Limit |
| --- | --- | --- | --- | --- | --- | --- | --- |
| public JS (home) | 147.20 | 147.18 | 147.15 | 147.20 | 147.20 | 147.19 | 150.00 |
| public JS (products) | 144.11 | 144.08 | 144.07 | 144.11 | 144.11 | 144.10 | 150.00 |
| public JS (gallery) | 145.25 | 145.22 | 145.21 | 145.25 | 145.24 | 145.24 | 150.00 |
| public JS (contact) | 148.92 | 148.91 | 148.88 | 148.94 | 148.94 | 148.93 | 150.00 |
| public JS (privacy) | 149.77 | 149.74 | 149.72 | 149.76 | 149.76 | 149.75 | 150.00 |
| public JS (terms) | 147.90 | 147.87 | 147.86 | 147.90 | 147.90 | 147.89 | 150.00 |
| public JS (accessibility) | 147.46 | 147.43 | 147.41 | 147.46 | 147.46 | 147.45 | 150.00 |
| public JS (notFound) | 140.01 | 139.98 | 139.97 | 140.01 | 140.01 | 140.01 | 150.00 |
| admin JS | 230.46 | 230.49 | 230.45 | 231.40 | 231.45 | 231.38 | 250.00 |
| Quote form | 43.91 | 43.91 | 43.91 | 44.46 | 44.47 | 44.46 | 45.00 |
| CSS | 20.58 | 20.58 | 20.58 | 20.58 | 20.58 | 20.58 | 35.00 |

Every build exited 0. No limit moved.

## Other checks

- `npm --prefix web run e2e -- --grep @gallery-lightbox --project chromium --project iphone`: 13 passed, 1 skipped (the swipe case is phone-only and skips on chromium by design). No failures and no flakes. The tap-zone case now also runs axe with the viewer open; the 320 px and 1440 px cases already did.
- `npm --prefix web run typecheck`: exit 0. `npm --prefix web run lint` (`--max-warnings 0`): exit 0. `npm --prefix web run format:check`: "All matched files use Prettier code style!".
- `no-long-dash.node.test.ts` and `source-layout.node.test.ts`: 8 passed (8). The build config was not touched.
- gitleaks on each staged commit: "no leaks found".

## Acceptance greps

- `git grep -c -e previousPhoto -e nextPhoto -- web/src`: prints nothing.
- `git grep -n -e "Previous photo" -e "Next photo" -- web/src web/e2e`: only lines that assert the old names are absent:
  - `web/e2e/gallery.spec.ts:197:    for (const name of ['Previous photo', 'Next photo']) {` (expects count 0, hidden included)
  - `web/src/modules/public/components/GalleryLightbox.test.tsx:201:  it('has no button named Previous photo or Next photo, before or after a step', async () => {`
  - `web/src/modules/public/components/GalleryLightbox.test.tsx:205:      for (const name of ['Previous photo', 'Next photo']) {` (expects null)
  - `web/src/modules/public/components/GalleryLightbox.test.tsx:280:    for (const name of ['Previous image', 'Next image', 'Previous photo', 'Next photo']) {` (one-item filter, expects null)
- `git grep -c "Previous photo" -- docs/operations/a11y-manual-passes.md docs/web/e2e.md`: prints nothing.
- `git grep -c "Photo removed." -- web/src/modules/admin/orderPhotosCopy.ts`: 1. `git grep -c "announce.removed" -- .../OrderPhotoPicker.tsx`: 1.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] GalleryPage.test.tsx found two "Next image" buttons**
- **Found during:** Task 1
- **Issue:** "wraps from the last item to the first with Next" used `getByRole('button', { name: 'Next image' })`. With the tap zones sharing the name, jsdom (no CSS) sees two buttons: "Found multiple elements with the role "button" and name "Next image"". 1 failed, 27 passed.
- **Fix:** the test picks the 56 px button by place (the one outside `[data-lightbox-frame]`), the same rule as the lightbox tests. 28 passed.
- **Files modified:** web/src/modules/public/pages/GalleryPage.test.tsx (not in the plan's file list)
- **Commit:** 005095df

**2. The e2e change was not run red first.** The plan's RED step names the unit tests; the e2e case was changed in the same step and run only after the change (13 passed).

## Observations for the owner (not changed)

- `web/scripts/owner-review.mjs` (the Phase 9 owner review page, item `removed-line`) still says a removed draft "is announced as 'Photo deleted. N photos left.'" and asks whether to switch to "Photo removed.". D-60 has now answered and built it. The file is outside this plan. Recommendation: leave it as the Phase 9 record, or mark the item done in a later tidy-up.

## Known Stubs

None.

## Threat Flags

None. Static wording and accessible names only.

## Next

Ready for the next wave 7 plan. The next free ruling number stays D-116.

## Self-Check: PASSED

- FOUND: all 11 modified files.
- FOUND: commits 005095df, 61aa0158, 70b28d73 are ancestors of HEAD.
- Measured commits: `git rev-list --count c61c7915..HEAD` = 3.
