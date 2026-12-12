---
phase: 15-legacy-discovery-mapping
plan: 10
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, tdd, read-only, privacy]
created: "2026-12-11T08:22:00-06:00"
updated: "2026-12-11T08:22:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-08 ColumnProfile, PeopleMentions and the privacy self-check wiring; plan 15-16 the full model and FakeLegacyRestore"
provides:
  - "Anomalies: counts of orphans, date ties, date order, deleted rows, list use, payments with no method, expenses and transfer shapes"
  - "ImageFacts: counts of how order images are stored, with every address part fed to the privacy check"
  - "Schema facts sections: Anomalies, Image storage"
affects: [15-11, 15-12, 15-17, 15-18]

plan_head_before: 12f5b2cd1e546bae8404c0c4642b2c0e510646ff
plan_head_after: 412114c7a81023c300e22c8bbdbfa2df42a5ed39
actuals:
  tokens: 10900
  tasks: 3
  commits: 7

tech-stack:
  added: []
  patterns:
    - "Counts-only anomaly queries: LINQ over the context's own IQueryable sets, captured in locals so subqueries stay server-side"
    - "Address parts (URL, host, path segments, public id) are read into memory and handed to PrivacySelfCheck, never written"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Discovery/Anomalies.cs
    - tools/Csps.LegacyFitCheck/Discovery/ImageFacts.cs
    - tests/Csps.LegacyFitCheck.Tests/AnomaliesTests.cs
    - tests/Csps.LegacyFitCheck.Tests/ImageFactsTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/ConstraintCatalogTests.cs

key-decisions:
  - "Payments with no method counts payments that are not deleted: the legacy Payments table has no method column, and RESEARCH cross-checks 155 payments, 3 deleted, 152 no method"
  - "Later child dates use every child date column (created, updated, payment, discount, spent); earlier child dates use each child's own main date, per RESEARCH Pitfall 1"
  - "The word Completed is now a fixed heading word (privacy allow-list), because the mandated line 'Completed orders with a stored balance' would otherwise match a stored status named Completed"
  - "The fixed Cloudinary resource word right after the cloud name (image, video or raw) is not fed to the privacy check, because Image is also a heading word"

patterns-established:
  - "Deleted rows are listed for the tables with an IsDeleted column in the model, and a test fails when the model gains another"

requirements-completed: [MIG-01]

coverage:
  - id: D1
    description: "Orphan child rows are counted per table (items, payments, discounts, images, order-linked expenses) and reach the facts file"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/AnomaliesTests.cs (orphan facts)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Orders sharing an exact date (groups and orders), orders with a later child date, child rows dated before their order, and discounts with no date are counted"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "AnomaliesTests#TheFakesTwoOrdersOnTheSameDateAreOneTieGroupAndAThirdJoinsIt, #AChildDatedAfterItsOrderIsCountedPerOrderAndAChildDatedBeforeItIsCountedPerRow, #AnUpdatedDateAfterTheOrderCountsAsALaterChildDate"
        status: pass
    human_judgment: false
  - id: D3
    description: "Deleted rows per table with a deleted flag, items done, completed orders with a stored balance, items and orders per order type row, payments with no method, company and order expenses, transfers, blank sides and same person on both sides are counted"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "AnomaliesTests (11 more facts) and #TheFactsFileListsEveryAnomalyLineInTheDocumentedOrder"
        status: pass
    human_judgment: false
  - id: D4
    description: "Image storage is described by counts only; a sentinel cloud name, path and public id never reach the facts file, and a cloud name the file would print stops the run with no file"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/ImageFactsTests.cs (6 facts)"
        status: pass
    human_judgment: false

duration: 22min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 10: The facts file counts anomalies and the shape of image storage Summary

**The `schema` facts now hold an `## Anomalies` section (orphans, date ties, date order, deleted rows, list use, expenses, transfers) and an `## Image storage` section, both counts only, with every image address part checked by the privacy self-check.**

*Created: 2026-12-11T08:22:00-06:00 · Updated: 2026-12-11T08:22:00-06:00*

## Accomplishments

- **Anomalies** reads every count with server-side LINQ, inside the read transaction, and renders the 22 lines in the order the plan lists. Orphans are counted for items, payments, discounts, images and order-linked expenses. Ties are groups of orders with the exact same stored order date, with the group and order counts. Later child dates are counted per order, earlier child dates per row.
- **Deleted rows** are listed for Orders and Payments, the two tables with an `IsDeleted` column in the model. A test compares the list with the model, so a third flagged table fails the build until it is added.
- **List use** lists every order type row (ids only, never names), including unused rows and orders with no type, so the second OrderTypes row's use is on record (D-14).
- **ImageFacts** counts rows, rows with a public id, Cloudinary delivery URLs (absolute https on `res.cloudinary.com`), other URLs, blank URLs and distinct orders with images. The full URL, the host (non-Cloudinary only), each path segment and each public id (whole and per segment) go to the privacy check.
- **Privacy proof:** a test stores a cloud name equal to a word the file prints; the run exits 1 with the usual message and no file.

## Task Commits

1. **Task 1 RED:** `a1870adb` test(15-10): add failing tests for orphan child row counts
2. **Task 1 GREEN (tracer):** `5d3d16c3` feat(15-10): count orphan child rows per table in the schema facts
3. **Task 2 RED:** `97a8f016` test(15-10): add failing tests for date ties, date order, deleted rows, list use and transfers
4. **Task 2 GREEN:** `d23a8c3f` feat(15-10): count date ties, date order, deleted rows, list use and transfers
5. **Task 3 RED:** `48374fde` test(15-10): add failing tests for image storage shape counts
6. **Task 3 GREEN:** `b934e3d4` feat(15-10): describe image storage by counts only in the schema facts
7. **Fix:** `412114c7` test(15-10): rename a made-up index so it cannot match the image path words

## TDD Gate Compliance

- **RED (Task 1):** `total: 4, failed: 4` (stand-in `Anomalies` returned no counts and no `## Anomalies` section).
- **RED (Task 2):** `total: 15, failed: 11, succeeded: 4` (final record shape with stand-in zeros).
- **RED (Task 3):** `total: 6, failed: 5, succeeded: 1` (stand-in `ImageFacts`; the zero-image test passes on zeros by design).
- **GREEN:** `AnomaliesTests` and `DiscoveryRunnerTests` `total: 28, failed: 0` after Task 2; with `ImageFactsTests` `total: 34, failed: 0` after Task 3.
- The `check tdd-red-evidence` classifier was not run: xunit v3 Microsoft Testing Platform output is not one of its formats (same as plans 15-01 to 15-16).
- **Tracer gate:** after Task 1 the verify command was re-run (`total: 17, failed: 0`) before the expansion tasks. Auto mode was off and the verify is automated-only, so no human checkpoint was raised.
- No REFACTOR change.

## Verification Evidence

- After preflight (ports 5180, 5115, 7028, 5199 free, no dev or test processes): `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` gave `Passed! total: 481, failed: 0, succeeded: 479, skipped: 2`. The 2 skips are the symbolic-link and backslash-path tests that skip when the machine cannot make a link (`FindingsTests`), not touched by this plan.
- `dotnet build Csps.slnx -warnaserror`: `0 Warning(s) 0 Error(s)`.
- Acceptance greps: `Anomalies.ReadAsync` in DiscoveryRunner.cs = 1, `Orphan rows` = 1, `Orders sharing an order date` = 1, `Transfers with the same person on both sides` = 1, `Cloudinary delivery URL` = 1 (SchemaFactsRenderer.cs).
- `ToolSourceRulesTests` (no raw SQL or logging in the tool) passes in the full suite.
- gitleaks found no leaks on every staged change. Tests use `sentinel-` values, `example.invalid` and a made-up cloud name only. No real run was made (plan 15-12 runs it), and `_local` does not exist in this worktree, so nothing was read, created or copied there.
- No em dash or en dash in any new or edited file.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] A made-up index name in a plan 15-06 test matched the fake image path**
- **Found during:** full suite run after Task 3
- **Issue:** `ConstraintCatalogTests.AUniqueIndexIsListedWithItsColumnsAndAPrimaryKeyIsNot` created an index named `UX_Sentinel`. The fake image URL has a path segment `sentinel`, which now goes to the privacy check, and `UX_Sentinel` in the facts matched it as a whole word, so the run exited 1. This is a test data clash, not a real-data problem.
- **Fix:** renamed the made-up index to `UX_OrderTypeName` in that test (test-only, nothing weakened).
- **Files modified:** `tests/Csps.LegacyFitCheck.Tests/ConstraintCatalogTests.cs`
- **Commit:** `412114c7`

**2. [Rule 2 - Missing critical functionality] "Completed" added to the fixed heading words**
- **Found during:** Task 2
- **Issue:** The plan fixes the line text `Completed orders with a stored balance`. The fake and the real restore have a status named `Completed`, whose stored value the privacy check reads. Without an allowance every run would be refused.
- **Fix:** added `Completed` to `SchemaFactsRenderer.Vocabulary`, the same mechanism plan 15-08 used for heading words. It is one word, it is a list value that names no person, and it is the only collision the fake produced. **Owner review point:** this is a small widening of the allow-list. Reverting it means changing the plan's mandated line text.
- **Files modified:** `tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs`
- **Commit:** `d23a8c3f`

**3. [Rule 2 - Missing critical functionality] The Cloudinary resource word is not fed to the privacy check**
- **Found during:** Task 3 design
- **Issue:** The plan says to feed "every path segment". The segment right after the cloud name in a delivery address is the fixed resource type (`image`), and `Image` is also a heading word (`Image rows`, `Image storage`), so feeding it would refuse every real run.
- **Fix:** for Cloudinary delivery URLs only, the segment at position 2 is skipped when it is `image`, `video` or `raw`. The cloud name (position 1), every other segment, the whole URL and every public id part are still fed. Tested by `EveryUrlSegmentAndPublicIdIsHandedToThePrivacyCheck`.
- **Files modified:** `tools/Csps.LegacyFitCheck/Discovery/ImageFacts.cs`
- **Commit:** `b934e3d4`

### Plan wording interpreted

- **Payments with no method:** the legacy `Payments` table has no method column at all, so every payment has none. The line counts payments that are not deleted (152 of 155 in RESEARCH), because the deleted ones are counted on their own line and D-15 is about the payments that import.
- **Child date order:** "after" uses every child date column (created, updated, payment, discount, spent) because RESEARCH Pitfall 1 builds the status-changed rule from the latest of them. "Before" uses each child's own main date. Dates are compared as stored, so a child on the same day but a later time counts as after.
- **Order type use** lists every OrderTypes row (even unused), then `none` for orders with no type. Ids only.
- The commit trailer names Claude Sonnet 5.5 (the harness attribution rule), not the "Claude Opus 5.5" the plan text asked for.

## Known Limits

- The privacy check still refuses on any whole-word match between a read value and the file. A real image path segment equal to a printed heading word (other than the skipped resource word) would stop the run. That fails safe and is the existing behavior.
- A cloud account literally named `image`, `video` or `raw` is not at position 1 in the skip rule, so it is still fed and would be protected.
- `Orders sharing an order date` compares the stored datetime exactly. Plan 15-12's real run decides whether the owner wants a day-level count as well.
- Real-run cross-checks from RESEARCH (91 orders, 202 items, 155 payments with 3 deleted and 152 no method, 52 discounts all undated, 455 expenses with 189 company and 266 order, 6 transfers, 3 images) are for plan 15-12.

## Known Stubs

None.

## Threat Flags

None. T-15-28 is mitigated: counts only, every URL, host, path segment and public id feeds `PrivacySelfCheck`, and the sentinel cloud-name test passes. T-15-29 is mitigated: anomaly lines are counts and ids of list rows only (order type ids), with no value. T-15-SC: no package was added or bumped.

## Issues Encountered

- The first full-suite run failed one existing test because of the index name clash described under Deviation 1. Re-run alone it failed the same way (so not a flake), and it passed after the rename.

## Self-Check: PASSED

- Created files exist: `Anomalies.cs`, `ImageFacts.cs`, `AnomaliesTests.cs`, `ImageFactsTests.cs`.
- Commits `a1870adb`, `5d3d16c3`, `97a8f016`, `d23a8c3f`, `48374fde`, `b934e3d4`, `412114c7` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them). Nothing under `_local/` was read, created or staged.
