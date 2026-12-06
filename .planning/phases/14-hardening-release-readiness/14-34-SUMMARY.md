---
phase: 14-hardening-release-readiness
plan: 34
subsystem: testing
tags: [parity, look-equality, vitest, verify, owner-review, visitor-stats]
status: complete
created: "2026-12-01T21:22:32-06:00"
updated: "2026-12-01T21:22:32-06:00"

requires:
  - phase: 14-25
    provides: the review-pack gap builds this plan closes (R-02, R-07, R-08, R-09, R-25, R-30)
provides:
  - "an 'inserted-element' exception kind in the look-equality registry, with the footer Legal row listed (D-50)"
  - "the reference footer paired with the app footer's wrapper (D-116) and the Staff Login tap area in the rulings layer (D-117)"
  - "verify clears web/node_modules/.vitest-cache before its first step (D-73)"
  - "the owner screenshot tool without the stale Phase 2 wording section (D-78), and the removed-line item marked settled (D-118)"
  - "tests that pin the trend chart axis top for counts 1 to 9 (D-55)"
affects: [parity, verify, owner-review, 14-26, 14-28]

actuals:
  tokens: 24200
  tasks: 3
  commits: 6
plan_head_before: 1459353e88cfb8bf02e01f14fbc527c92cffc5dd
plan_head_after: f855f62cd0892bb0b9e76b6d457e9f5a8ff6806f

tech-stack:
  added: []
  patterns:
    - "An element only the app has is listed by scenario, path and tag; the suite checks it, hides it on the app side and renumbers its later siblings"
    - "On a rest row, every listed element stays set aside until all the group's cases are compared, so both pages have the same layout"

key-files:
  created: []
  modified:
    - web/visual/intentional-differences.ts
    - web/visual/compare.ts
    - web/visual/compare.test.ts
    - web/visual/parity.spec.ts
    - web/visual/reference/fragments/PublicShell.tsx
    - web/visual/reference/rulings.css
    - web/visual/reference/rulings.test.ts
    - docs/web/parity.md
    - web/scripts/verify.mjs
    - web/scripts/verify.test.ts
    - web/scripts/owner-review.mjs
    - web/scripts/owner-review.test.ts
    - docs/web/owner-review.md
    - web/src/components/data/VisitorTrendChart.test.tsx

key-decisions:
  - "D-116 (owner, 2026-12-01): the test-only reference footer gets the app's plain wrapper around its bottom row; the app footer does not change"
  - "D-117 (owner, 2026-12-01): the 14 D-51 Staff Login tap area goes into the reference rulings layer, not the registry"
  - "D-118 (owner, 2026-12-01): the owner-review item removed-line is marked settled by D-60 and built by plan 14-33"

patterns-established:
  - "Inserted elements: kind 'inserted-element' with scenario, path, tag, decision and reason; a missing element or another tag fails the case"

# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
requirements-completed: []

duration: about 2 h 30 min
completed: 2026-12-01
---

# Phase 14 Plan 34: The look check keeps the real footer tested, verify sees new test files, the screenshot tool drops a stale section, and two Visitor Stats choices are proven Summary

*Created: 2026-12-01T21:22:32-06:00 · Updated: 2026-12-01T21:22:32-06:00*

**The six `@layouts-public` parity rows pass in all three engines (14 failed before, 14 passed after). The Legal row is listed as an inserted element. The reference footer is paired with the app's wrapper, and the Staff Login tap area is in the rulings layer. `verify` clears the stale Vitest cache first, and a new scenario file was seen on the first run. The screenshot tool lost its stale wording section.**

## Performance

- Started: 2026-12-01T19:28:52-06:00
- Finished: 2026-12-01T21:22:32-06:00
- Tasks: 3 of 3, plus the D-116 to D-118 owner rulings from the checkpoint
- Files changed: 14 outside `.planning`

## Task Commits

1. **Task 1, part 1: inserted-element kind and parity wiring (R-02, D-50)**: `b80eb9fc` (feat)
2. **Task 2: verify cache clear and retired wording section (R-25, R-30)**: `86969c08` (fix)
3. **Task 3: trend chart axis top pinned; R-09 and R-08 checked (R-07, R-09, R-08)**: `966279d8` (test)
4. **Owner rulings D-116 to D-118 written by the orchestrator**: `bf4a9887` (docs, not this executor's)
5. **D-118: removed-line marked settled**: `91402918` (fix)
6. **Task 1, part 2: D-116 wrapper, D-117 tap area, rest-row set-aside fix**: `f855f62c` (fix)

`commits: 6` is measured with `git rev-list --count 1459353e..HEAD`. It includes the orchestrator's ruling commit `bf4a9887`.

## RED and GREEN

| Item | RED | GREEN |
|---|---|---|
| R-02 registry and helpers | `visual/compare.test.ts`: 10 failed, 41 passed (`insertedElementsFor is not a function`, `setAsideInserted is not a function`, `checkInserted ... is not a function`) | 51 passed |
| R-02 footer rows | `npm --prefix web run parity -- --grep @layouts-public`: 14 failed (6 chromium, 4 firefox, 4 webkit) | 14 passed |
| D-117 | `visual/reference/rulings.test.ts`: 2 failed, 62 passed (no `14 D-117` group) | 64 passed |
| D-116 | the parity rows above, which failed at `0/2/0/1 display: reference flex, implementation block` after the Legal row was set aside | 14 passed |
| R-25 | `scripts/verify.test.ts`: 1 failed, 6 passed (`expected undefined to be ...` for `VITEST_CACHE`) | 7 passed |
| R-30 | `scripts/owner-review.test.ts`: 3 failed, 104 passed (capture step still had `beforeAfter`; `BEFORE_AFTER_CASES` still exported) | 114 passed (with verify.test.ts) |
| D-118 | `scripts/owner-review.test.ts`: 2 failed, 107 passed (`expected undefined to be 'Settled by 14 D-60 and built by plan 14-33.'`; the open table still held "Removing a draft photo") | 109 passed |
| R-07 | passed at once (see below) | 9 new cases passed |

## Outcome per item

- **R-02 (D-50, D-116, D-117): built.**
  - **Before:** 14 failed rows: chromium 390 and 1440 rest and hover, 320 and 820 rest, plus firefox and webkit 390 and 1440 rest and hover. Log: `artifacts/14-34-parity-before.log`.
  - **After the inserted-element kind alone:** still 14 failed, now only because of two differences outside D-50: the full footer's bottom wrapper and the D-51 Staff Login tap area. These went to the owner as a checkpoint.
  - **After D-116 and D-117:** 13 passed and 1 failed. The failure was 15 pixels on the small footer logo in the chromium 1440 rest `public-shell-base` row; it came back on a lone re-run.
  - **The 15 logo pixels:**
    - Cause: in a rest row both footer cases share one page. Showing the full footer's Legal row again right after its comparison moved the next case 52 px lower on the app page only.
    - Fix: every listed element now stays set aside until all the group's cases are compared, then all are shown again before axe.
    - The lone row then passed (`artifacts/14-34-parity-logo-check.log`), and the full group passed: **14 passed (39.5s)** (`artifacts/14-34-parity-final.log`).
    - No tolerance was added: the `maxDiffPixels:` count is 1, the same as before.
  - **Self-test:** `--grep @selftest`: 3 passed.
  - Axe ran on both sides in every row, with the Legal row shown again.
- **R-25 (D-73): built.**
  - **What writes the cache:** Vitest 5's file-system module cache (`experimental.fsModuleCache`, on by default) writes `node_modules/.vitest-cache`.
  - **Probe:**
    1. The probe test `cache-probe.test.ts` ran alone before the group file existed, and failed.
    2. The group file `zz-cache-probe.ts` was added, and the probe ran again without a clear. It still failed, so the stale cache was reproduced (`artifacts/14-34-probe-step2-stale.log`).
    3. `npm --prefix web run verify` then passed with exit 0. From `artifacts/verify-cache-probe.log`, line 5: `Cleared the Vitest cache (node_modules/.vitest-cache).`; line 28: ` ✓ src/dev/scenarios/cache-probe.test.ts (1 test) 34ms`. Totals: 476 test files and 12702 tests passed.
    4. Both probe files were deleted. `git ls-files -- web/src/dev/scenarios/groups/zz-cache-probe.ts web/src/dev/scenarios/cache-probe.test.ts` prints nothing.
- **R-30 (D-78): built.**
  - Gone from the tool: the cases, plan, page script, capture step, `before-after` folder and page section.
  - `git grep -c -e BEFORE_AFTER_CASES -e beforeAfterSection -- web/scripts/owner-review.mjs` prints nothing.
  - `docs/web/owner-review.md` has 0 "Wording changes for you to confirm" and says the section was retired by 14 D-78.
- **D-118: built (scope addition).** The `removed-line` item now says "Photo removed. N photos left." and "Settled by 14 D-60 and built by plan 14-33.". Settled items show under "Phase 9: already settled", never in the open table.
- **R-07 (D-55): nothing to change.** Built in 12.1 (commit 189dad49), now pinned by a test. The new `it.each` passed at once:
  - 1 and 2 give 0, 1, 2;
  - 3 and 4 give 0, 2, 4;
  - 5 and 6 give 0, 3, 6;
  - 7 and 8 give 0, 4, 8;
  - 9 gives 0, 5, 10.
  - The `it.each` count went from 0 to 1.
- **R-09 (D-57): nothing to do.** The existing test passes: `VisitorStatsPage.test.tsx > V1 the date range toolbar (D-24, WEB-10) > a shared custom range shows the ErrorState with Try Again when the business today cannot be read, and Try Again loads it`. `VisitorStatsPage.tsx` is unchanged.
- **R-08 (D-56): nothing to do.** `git grep -n -i -e consent -e "cookie settings" -e gpc -- web/src/modules/admin/components/showcase web/src/dev` finds only two kinds of hit:
  - `renderScenario.test.tsx` lines 191 to 204, the tests that assert the consent parts are gone;
  - `Phase11Demos.tsx` lines 164 to 190, the order photo `customerConsent` / `consentRecorded*` fields. These are the customer's consent to show order photos, not cookie-bar parts.
  - Full output: `artifacts/14-34-r08-search.txt`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The verify unit tests deleted the real Vitest cache**
- **Found during:** Task 2
- **Issue:** the older verify tests called `run()` with the default remover, so a test run removed the live `node_modules/.vitest-cache`. A test file running at the same time then hit ENOENT.
- **Fix:** every test passes a remover that keeps the cache, and stdout is mocked.
- **Files modified:** web/scripts/verify.test.ts
- **Commit:** 86969c08

**2. [Rule 1 - Bug] Putting a set-aside element back early moved the next case on the app page only**
- **Found during:** Task 1, the parity run after D-116 and D-117
- **Issue:** 15 logo pixels differed in the chromium 1440 rest `public-shell-base` row.
- **Fix:** on a rest row, all listed elements stay set aside until every case is compared, then are shown again before axe.
- **Files modified:** web/visual/parity.spec.ts
- **Commit:** f855f62c

### Owner checkpoint and scope additions

- **Checkpoint:** Task 1 stopped at a checkpoint (the plan says stop rather than widen the exception). The owner ruled D-116 (test copy wrapper) and D-117 (rulings layer), and the orchestrator recorded both in 14-CONTEXT.md at `bf4a9887`.
- **Files outside the plan's list:**
  - web/visual/compare.ts (helpers);
  - web/visual/reference/fragments/PublicShell.tsx (D-116);
  - web/visual/reference/rulings.css and rulings.test.ts (D-117).
- **D-118 scope addition:** web/scripts/owner-review.mjs and web/scripts/owner-review.test.ts for the `removed-line` item.
- **Probe method:** the plan's probe test reads its own glob, so as a new file it is never cached. To make the probe prove the bug, I ran the probe test once before adding the group file, which cached it with the old file list. That reproduced the stale cache before verify cleared it.

## Checks

- **typecheck:** exit 0 after each change.
- **Lint and format:** `npm --prefix web run lint` passed with zero warnings, and `npm --prefix web run format:check` reported "All matched files use Prettier code style!". Both ran after the last change.
- **Unit tests:**
  - compare, rulings and merge-kit: 123 passed.
  - VisitorTrendChart, VisitorStatsPage and renderScenario: 124 passed.
  - owner-review: 109 passed.
  - verify: 7 passed.
- **Full verify:** passed on the probe run, which covered Tasks 1 and 2 before D-116 to D-118.
- **Parity `@layouts-public`:** 14 passed. **`@selftest`:** 3 passed.
- **Preflight:** run before every parity and verify run; ports were free and no other project's processes were listed. Only one Playwright run at a time.
- No package was added, and no public page code changed, so no budget was measured. No em or en dash was added in `web/src`.
- gitleaks found no leaks in any commit.

## Known Stubs

None.

## Threat Flags

None. T-14-61 is mitigated: each inserted element is pinned by scenario, path and tag with a decision, a missing or changed element fails, and an unlisted extra element still fails. T-14-62 is mitigated: the cache path is fixed in `verify.mjs`, and a unit test pins it.

## Self-Check: PASSED

- FOUND: web/visual/intentional-differences.ts (`inserted-element`: 4)
- FOUND: web/scripts/verify.mjs (`vitest-cache`: 2)
- FOUND: artifacts/verify-cache-probe.log; artifacts/14-34-parity-final.log
- FOUND commits: b80eb9fc, 86969c08, 966279d8, 91402918, f855f62c
