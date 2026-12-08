---
phase: 14-hardening-release-readiness
plan: 37
subsystem: maintenance, images, runbooks
tags: [r-36, d-84, d-115, cloudinary, image-removal, public-ids, runbook, sec-05, cwe-22, cwe-73]
created: "2026-12-02T09:24:00-06:00"
updated: "2026-12-02T09:24:00-06:00"
status: complete
requires:
  - phase: 13-quote-inquiries
    provides: "13-27 own-folder check (PublicIds.OwnFolders, IsInOwnFolder) and the 13-REVIEW-W12 findings WR-01, IN-01 to IN-06"
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-36 and rulings 14 D-84 and D-115"
provides:
  - "maintenance.md: '### Count the stuck photo removals before the first live run (14 D-84)', a read-only owner step with a SELECT-only query by folder"
  - "maintenance.md: the 'Photo removals still failing' row gives outside-folder its own action (13 review WR-01)"
  - "PublicIds.IsInOwnFolder refuses a bare folder and any empty, '.' or '..' part after the folder (13 review IN-02)"
  - "Removal-job tests tie the job to OwnFolders (IN-01) and pin the named-by-photo drop before the folder check (IN-05)"
  - "CloudinarySettings.OrdersPrefix removed (IN-03); three-folder wording in StraySweepJob, PublicIds and cloudinary-setup.md (IN-04)"
  - "13-REVIEW-W12.md disposition: IN-01 to IN-05 done (14 D-115), WR-01 and IN-06 done (14 D-84)"
affects: [14-38]
actuals:
  tokens: 8297
  tasks: 3
  commits: 6
plan_head_before: dde76c2829e2247b37f7adf9cc4e4a5b209ed358
plan_head_after: 2602dbe728aed3c116fb867f745c9388bf27405d
tech-stack:
  added: []
  patterns:
    - "A runbook query for the owner is pinned by a doc test: it must sit in a ```sql block, start with SELECT and hold no write keyword"
key-files:
  created:
    - tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs
  modified:
    - docs/operations/maintenance.md
    - docs/operations/cloudinary-setup.md
    - src/Csps.Application/Images/PublicIds.cs
    - src/Csps.Application/Maintenance/StraySweepJob.cs
    - src/Csps.Infrastructure/Images/CloudinarySettings.cs
    - tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs
    - tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Images/CloudinarySettingsTests.cs
    - .planning/phases/13-quote-inquiries/13-CONTEXT.md
    - .planning/phases/13-quote-inquiries/13-REVIEW-W12.md
    - .planning/phases/999.9-owner-items-parked-during-phase-13-execution/DECISIONS.md
key-decisions:
  - "No new ruling. Built under 14 D-84 (R-36 option A) and 14 D-115 (IN-01 to IN-05 in this plan). The next free ruling number stays D-122."
  - "The count query groups by the root and folder part of PublicId (text up to the second slash), so another environment's root shows as its own group."
patterns-established:
  - "Owner-only live steps are written in the runbook as steps the owner does, with a doc test that keeps the query read-only"
# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
requirements-completed: []
coverage:
  - id: D1
    description: "maintenance.md has the read-only count step before the schedule section, and the still-failing row splits outside-folder from transient and refused"
    requirement: SEC-05
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs (4 tests)"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/MaintenanceWorkflowTests.cs (23 tests)"
        status: pass
    human_judgment: true
    rationale: "Whether the count step reads clearly to the owner, and whether the query runs in the host's database tool, can only be judged by the owner on the live site."
  - id: D2
    description: "IsInOwnFolder refuses a bare folder and empty, '.' or '..' parts; the removal job fails those rows as outside-folder with no storage call"
    requirement: SEC-05
    verification:
      - kind: unit
        ref: "tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs#ABareFolderOrAnEmptyOrDottedPartIsNotInTheOwnFolders"
        status: pass
      - kind: unit
        ref: "tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs#AFileOutsideTheThreeOwnFoldersIsNeverRemovedAndTurnsTheRunRed"
        status: pass
    human_judgment: false
  - id: D3
    description: "The job accepts exactly OwnFolders (IN-01) and drops a named outside row before the folder check (IN-05)"
    verification:
      - kind: unit
        ref: "tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs#TheJobRemovesFromExactlyTheOwnFoldersAndRefusesAnyOther"
        status: pass
      - kind: unit
        ref: "tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs#AnOutsideRowThatAPhotoRowNamesIsDroppedBeforeTheFolderCheck"
        status: pass
    human_judgment: false
  - id: D4
    description: "OrdersPrefix gone from Infrastructure, three-folder wording, 13-REVIEW-W12 disposition updated"
    verification:
      - kind: other
        ref: "git grep checks in the plan's Task 3 acceptance criteria; dotnet build Csps.slnx -warnaserror"
        status: pass
    human_judgment: false
duration: 35min
completed: 2026-12-02
---

# Phase 14 Plan 37: The stuck photo removals are counted before they go, and the removal job's folder check is strict Summary

*Created: 2026-12-02T09:24:00-06:00 · Updated: 2026-12-02T09:24:00-06:00*

**The maintenance runbook now has a read-only step for the owner: count the queued photo removals stuck as `outside-folder`, by folder, before the first live run, because Cloudinary removals cannot be undone. The "still failing" row gives `outside-folder` its own action. The removal job now refuses a bare folder id and any id with an empty, `.` or `..` part, and tests tie it to exactly the three own folders. The unused second orders prefix is gone, the wording names all three folders, and the Phase 13 review table shows all seven follow-ups as done here.**

## Performance

- **Duration:** about 35 minutes of work, 2026-12-02 08:48 to 09:24 (Central time), most of it waiting on the integration test runs.
- **Tasks:** 3 of 3.
- **Files:** 1 created, 11 modified.

## Accomplishments

- **Count step (R-36 part 1, D-84).** `docs/operations/maintenance.md` has "### Count the stuck photo removals before the first live run (14 D-84)" under "What the photo jobs do", before "The daily schedule and Run now". It says why (the first run removes the whole `outside-folder` backlog, 25 at a time, with no preview, and Cloudinary removals cannot be undone), when (before the first Run now or daily run on the live site; if runs already happened since the 2026-11-26 release, read their summaries instead and record that), how (a SELECT-only query on `dbo.ImageDeletions` where `LastFailureCode = 'outside-folder'`, grouped by the root and folder part of `PublicId`), and what to do (write down the three counts; if a folder looks wrong, stop and tell Claude before any run). It is an owner step. Nothing was run against any live system.
- **Runbook row (WR-01).** "Photo removals still failing": for `transient` or `refused`, press Run now later and check the Cloudinary account if it keeps failing; for `outside-folder`, the row names a file of another site or environment, running again will not help, check the row and remove it by hand.
- **Planning notes (R-36 parts 3 and 4).** D-45 in `13-CONTEXT.md` ends with "Applied 2026-11-25 by quick 261125-w4m (14 D-84)." In the 999.9 DECISIONS.md, P13-BL-35 and P13-BL-40 are done, P13-BL-36 is done (security notes 2 and 4 listed below), and P13-BL-39 is accepted (empty folders stay), each with "(14 D-84, plan 14-37)".
- **IN-02.** `IsInOwnFolder` now needs a rest after the folder with no empty, `.` or `..` part. It only refuses more. The removal job is its only caller.
- **IN-01 and IN-05.** New job tests: the job removes from exactly the `PublicIds.OwnFolders("csps-test")` folders and fails `csps-test/legacy/...` as `outside-folder`; a `csps/quotes/...` row that a photo names is dropped, with no storage call and no failed line.
- **IN-03 and IN-04.** `CloudinarySettings.OrdersPrefix` and its test are removed; the same two cases now sit in `PublicIdsTests`. "across the three folders" in `StraySweepJob`, a wider `PublicIds` class summary, and `cloudinary-setup.md` names orders, content and quotes.
- **13-REVIEW-W12 disposition.** IN-01 to IN-05: done, "built by plan 14-37 (14 D-115)" with commits. WR-01 and IN-06: done, "built by plan 14-37 (14 D-84)" with commits. No `/gsd-code-review 13 --fix` routing is left. Only the frontmatter `updated` value changed otherwise.

## Task Commits

1. **Task 1: count step, runbook row, planning notes**
   - `8b3c44a4` test: RED, 4 of 4 fail
   - `6ea56a3a` docs: GREEN
2. **Task 2: the stricter own-folder check (IN-02, IN-01, IN-05)**
   - `c08c97f5` test: RED, 11 of 68 fail
   - `a6ee2d27` feat: GREEN
3. **Task 3: one prefix source, three-folder wording, review disposition (IN-03, IN-04)**
   - `17ae8f76` refactor
   - `2602dbe7` docs: the disposition table

## TDD evidence

**Task 1 RED** (`dotnet test --project tests/Csps.ArchitectureTests --filter-class "*PhotoRemovalRunbookTests"`, before the doc change): `total: 4, failed: 4`. Three tests failed on `matches.Count should be` 1 (no heading yet). `TheStillFailingRowSplitsTheActionByCode` failed on `action should contain` (the old one-action cell).
**Task 1 GREEN:** `total: 4, failed: 0, succeeded: 4`. MaintenanceWorkflowTests: `total: 23, failed: 0`.

**Task 2 RED** (PublicIdsTests and ImageRemovalJobTests, before the change): `total: 68, failed: 11, succeeded: 57`.
- The 11 red tests were the 7 `ABareFolderOrAnEmptyOrDottedPartIsNotInTheOwnFolders` cases: `csps/quotes/`, `csps/quotes//x`, `csps/quotes/./x`, `csps/quotes/../orders/x`, `csps/quotes/x/`, `csps/orders/x/..` and `csps/content/.`.
- The other 4 were the new `AFileOutsideTheThreeOwnFoldersIsNeverRemovedAndTurnsTheRunRed` cases: `csps-test/quotes/`, `csps-test/quotes//photo001`, `csps-test/quotes/./photo001` and `csps-test/quotes/../orders/photo001`.
- `TheJobRemovesFromExactlyTheOwnFoldersAndRefusesAnyOther` (IN-01) and `AnOutsideRowThatAPhotoRowNamesIsDroppedBeforeTheFolderCheck` (IN-05) passed at once. They pin today's behavior, as the plan expected.
- `csps/quotes/abc/def` stays accepted, and so do the existing lookalike refusals.

**Task 2 GREEN:** PublicIdsTests `total: 24, failed: 0`. Application unit tests `total: 3533, failed: 0, succeeded: 3533, skipped: 0`.

**Task 3** removes dead code and changes wording only. There is no new behavior, so it has no RED commit. The moved cases and the existing tests stayed green.

## Checks (final state)

- `dotnet build Csps.slnx -warnaserror -tl:off`: exit 0, `0 Warning(s)`, `0 Error(s)`.
- Application unit tests: `total: 3535, failed: 0, succeeded: 3535, skipped: 0`.
- Architecture tests (full): `total: 548, failed: 0, succeeded: 548, skipped: 0`.
- Infrastructure integration tests (full, `CSPS_TEST_SQL=localdb` on that process only): `total: 1362, failed: 0, succeeded: 1361, skipped: 1`. The skip is the existing opt-in `HibpLiveTests.TheLiveServiceKnowsPasswordAndDoesNotKnowARandomPassword`. CloudinarySettingsTests alone: `total: 32, failed: 0`.
- Server integration tests (full, `CSPS_TEST_SQL=localdb`): `total: 3261, failed: 0, succeeded: 3261, skipped: 0`.
- `dotnet format --verify-no-changes` on every touched .cs file: exit 0.
- The preflight ran before every test run: ports 5180, 5115, 7028 and 5199 were free, with no other dev or test processes.
- gitleaks before every commit: no leaks found. Added lines hold no em or en dash.
- Acceptance greps:

  | Check | Count |
  |---|---|
  | count heading in maintenance.md | 1 |
  | "Running again will not help" | 1 |
  | D-45 note | 1 |
  | "14 D-84, plan 14-37" in DECISIONS.md | 4 |
  | `".."` in PublicIds.cs | 1 |
  | OrdersPrefix in CloudinarySettings.cs | 0 |
  | "both folders" in StraySweepJob.cs and cloudinary-setup.md | 0 and 0 |
  | "built by plan 14-37 (14 D-115)" in 13-REVIEW-W12.md | 5 |
  | "built by plan 14-37 (14 D-84)" in 13-REVIEW-W12.md | 2 |
  | "/gsd-code-review 13 --fix" in 13-REVIEW-W12.md | 0 |

## Decisions Made

None beyond the plan. Built under 14 D-84 and 14 D-115. The next free ruling number stays **D-122**.

## Deviations from Plan

1. **More refused shapes than the plan named (still refuse-only).**
   - PublicIdsTests also refuses `csps/quotes/x/` (trailing slash), `csps/orders/x/..` and `csps/content/.`. They follow from the review's suggested fix.
   - The job theory gained the four IN-02 shapes under `csps-test`, so threat T-14-69 ("the job fails them as outside-folder with no storage call") is pinned at the job too.
2. **IN-01 is a single test, not a theory.** It queues one id under each `OwnFolders` entry plus one under `csps-test/legacy/`, as the plan describes.
3. **The moved OrdersPrefix cases.** `PublicIdsTests` already checked `csps-dev/orders/`, but not the `csps` root or the "`csps` never matches `csps-dev`" case. So the two removed test lines moved as a new theory, `TheOrdersPrefixEndsWithASlashSoCspsNeverMatchesCspsDev`.
4. **Two commits for Task 1.** RED and GREEN were committed separately, so the TDD gate sees `test(...)` before the change. Task 3 also has a second commit, for the disposition table, so the table could cite the real commit hashes.
5. **13-REVIEW-W12.md.** Only the frontmatter `updated` changed, as the plan says. The body's `*Created ... Updated*` line was left as it was (it already differed from the frontmatter).

## Issues Encountered

- I once started a pointless shell command that read stdin (`cat > /dev/null`). The permission check blocked it before it ran. No shell hung and nothing changed. All later steps used the Write and Edit tools and file-based commit messages.

## For the owner (not built here)

1. **P13-BL-36 security note 2.** `CloudinaryImageStorage.RemoveAsync` has no folder check of its own; the removal job is its only caller. A second check would be extra safety only.
   - Recommendation: leave as is. The job's check is now strict and pinned by tests.
2. **P13-BL-36 security note 4 (optional).** Add "(removal end to end: 13-27)" to threat rows T-13-23, T-13-24 and T-13-61 in 13-SECURITY.md.
   - Recommendation: skip. It is a note only.
3. **The count step is yours to run, once.** Run it right after the first live deploy, before the first maintenance run at 03:17 Manila time. Plan 14-38 links it from the release checklist.
4. **The "2026-11-26 release" date** in the count step comes from the plan. Please confirm it is the right date when you read the step.

## Threat Flags

None. No new endpoint, auth path or schema change. The only query is in a runbook for the owner to run by hand.

## User Setup Required

None now. The count step is an owner step at the first live deploy (above).

## Self-Check: PASSED

- Created file `tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs`: FOUND.
- Commits 8b3c44a4, 6ea56a3a, c08c97f5, a6ee2d27, 17ae8f76 and 2602dbe7 are all ancestors of HEAD: FOUND.
- `git rev-list --count dde76c28..2602dbe7` is 6, which matches `actuals.commits`.

---
*Phase: 14-hardening-release-readiness*
*Completed: 2026-12-02*
