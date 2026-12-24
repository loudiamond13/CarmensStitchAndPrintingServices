---
phase: 17-legacy-data-cutover
plan: 02
subsystem: docs
tags: [doc-tests, requirements, roadmap, cutover, backups, shouldly, xunit]
created: "2026-12-24T00:37:48-06:00"
updated: "2026-12-24T00:37:57-06:00"

requires:
  - phase: 17-legacy-data-cutover
    provides: owner rulings D-03, D-05, D-08 and D-11 in 17-CONTEXT.md
  - phase: 15-legacy-discovery-mapping
    provides: ruling 15 D-09 (no legacy account is imported)
provides:
  - CUT-01 to CUT-03 and Phase 17 success criteria that match the owner's rulings
  - guides, PRD notes and two STATE notes that follow the same rulings
  - LegacyCutoverRunbookTests, the doc facts that fail when the old wording returns
affects: [17-04, 17-05, 17-07, phase-17-verification, milestone-close]

actuals:
  tokens: 8272
  tasks: 2
  commits: 5
commits: 5
plan_head_before: b969a6e836e60995a49cff3562fc64dc15b4d6df
plan_head_after: b06511e21880690bb078f9ea29e2ec2a8a69caf2

tech-stack:
  added: []
  patterns:
    - "Doc facts over planning docs: read a requirement line or a roadmap block with MarkdownDoc and assert the ruling id and the plain words"

key-files:
  created:
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
  modified:
    - .planning/REQUIREMENTS.md
    - .planning/ROADMAP.md
    - .planning/STATE.md
    - CSPS-PRD.md
    - docs/operations/backup-restore.md
    - docs/operations/cloudinary-setup.md
    - docs/operations/security-checklist.md
    - docs/api/company-expenses.md

key-decisions:
  - "No new owner ruling was needed: every wording change follows 17 D-03, D-05, D-08, D-11 and 15 D-09"
  - "The staff mark fact bans only the old sentence, because the guide rightly names the Legacy import record creator"

patterns-established:
  - "LegacyCutoverRunbookTests is the home for Phase 17 wording and runbook facts (plans 17-04, 17-05 and 17-07 add to it)"

# Empty on purpose: CUT-01 to CUT-03 are carried by later plans of this phase and are not complete.
requirements-completed: []

coverage:
  - id: D1
    description: "CUT-01 to CUT-03 name the monthly backup by hand, the earlier deploy and the 2 week watch, and promise no scheduled backup or password email"
    requirement: "CUT-01"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheCutoverRequirementsFollowTheOwnersRulings"
        status: pass
    human_judgment: false
  - id: D2
    description: "Phase 17 success criteria put the deploy and smoke test a few days before the import, and the owner decisions and research flag read as closed"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheRoadmapPutsTheDeployBeforeTheImport"
        status: pass
    human_judgment: false
  - id: D3
    description: "The backup, Cloudinary and company expense guides follow 17 D-05 and 15 D-09"
    requirement: "CUT-01"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheBackupGuideSaysTheMonthlyBackupIsByHand"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#TheCloudinaryGuideNamesTheBackupRuling"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs#NoGuideAsksTheImportToMarkStaff"
        status: pass
    human_judgment: false
  - id: D4
    description: "Dated notes in the PRD, the two closed STATE notes and the sentence added to the Restore drill checklist row"
    verification: []
    human_judgment: true
    rationale: "No test pins the meaning of these notes; the owner or verifier reads them."

duration: about 15min
completed: 2026-12-24
status: complete
---

# Phase 17 Plan 02: The requirements and docs say what the owner decided Summary

**CUT-01 to CUT-03, the Phase 17 success criteria, three guides, the PRD and two old notes now say: backups by hand every month, deploy a few days before the import, a 2 week watch and no password emails. Five doc facts hold the wording.**

## Performance

- **Duration:** about 15 minutes
- **Started:** 2026-12-24T00:22:58-06:00 (first time recorded in the run)
- **Completed:** 2026-12-24T00:37:48-06:00
- **Tasks:** 2 of 2
- **Files changed:** 9 (1 new test file, 8 docs)

## Accomplishments

- "Scheduled DB backups" and "set-password emails" are gone from the requirements and the Phase 17 roadmap section.
- Roadmap SC2 now names the deploy and smoke test before the day. The day runs: notice, fresh backup, import with 100% reconciliation, sign-off, reopening, sample orders.
- The backup guide records 09 D-51 as closed by 17 D-05, with the risk in plain words (about a month of work).
- The two notes that asked the import to mark staff are closed (15 D-09).

## Task Commits

| Task | Step | Commit | Message |
|------|------|--------|---------|
| 1 | RED | `62ba43e6` | test(17-02): add failing doc facts for the Phase 17 cutover wording |
| 1 | GREEN | `7d2fbe59` | docs(17-02): the cutover requirements and roadmap follow the owner's rulings |
| 2 | RED | `9985838f` | test(17-02): add failing doc facts for the backup, Cloudinary and company expense guides |
| 2 | test repair | `b90f15e4` | test(17-02): narrow the staff mark fact to the old request |
| 2 | GREEN | `b06511e2` | docs(17-02): the guides, the PRD and old notes follow the owner's rulings |

The summary itself is committed after these.

## Test Evidence

- **Task 1 RED:** 2 of 2 failed. CUT-01 had no `17 D-05`; the success criteria had no deploy line. The evidence classifier answered `RED_EVIDENCE_OK` (`target_test_failed`) on the JUnit report. Its first answer was `INVALID_RED` only because I gave the short test name; the report uses the full name. Assessment: both failed on the planned assertions.
- **Task 1 GREEN:** 2 of 2 passed, then passed again on the tracer re-run.
- **Task 2 RED:** 3 new facts failed, 2 older ones passed (5 total). `RED_EVIDENCE_OK`. Each new fact failed on the old doc text.
- **Task 2 GREEN:** 5 of 5 passed. `RestoreDrillScriptTests` 26 of 26 passed after the backup guide edit.
- **Whole ArchitectureTests project:** 850 of 850 passed, 0 skipped.
- **Build:** 0 warnings, 0 errors. `dotnet format --verify-no-changes` on the new file exit 0.
- **Secret scan:** gitleaks found no leaks on each staged change (betterleaks is not installed).

## Acceptance Criteria

| Check | Result |
|-------|--------|
| `scheduled DB backups` in REQUIREMENTS.md | 0 |
| `set-password emails` in REQUIREMENTS.md | 0 |
| `scheduled DB backups` in ROADMAP.md | 0 |
| `17 D-03` lines in REQUIREMENTS.md | 2 |
| ROADMAP.md changes by this plan | only inside the Phase 17 section |
| `legacy import must mark` in company-expenses.md | 0 |
| `17 D-05` lines in backup-restore.md | 1 |
| `D-51` lines in backup-restore.md | 1 |
| `17 D-05` lines in CSPS-PRD.md | 1 |
| Edited markdown files keep `created` and get a new `updated` | yes, except ROADMAP.md and STATE.md (see below) |

`git diff 062bd8c4` on ROADMAP.md also shows the top timestamp, the plan list and the progress row. Those came from the planner's commits, not from this plan.

## Decisions Made

None beyond the plan. No new owner ruling was recorded.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The staff mark fact was too broad**
- **Found during:** Task 2, whole project run (849 of 850)
- **Issue:** the fact banned the words "legacy import", which the guide rightly uses for the record creator's name.
- **Fix:** it now bans "import must mark". Run against the old guide text it failed (1 of 5); on the new text it passed (5 of 5).
- **Files modified:** tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
- **Committed in:** `b90f15e4`

### Instructions that overrode the plan or the usual steps

- The top `Updated` line of ROADMAP.md and the STATE.md frontmatter were left alone, as instructed. The orchestrator should restamp them.
- `requirements-completed` is empty and no requirement was marked, because later plans still carry CUT-01 to CUT-03.
- No tracking commands were run (plan position, progress, plan checkboxes).

---

**Total deviations:** 1 auto-fixed (a test that was too broad).
**Impact on plan:** none on scope.

## TDD Gate Compliance

Each task has a failing `test(17-02)` commit before its change. The changes are docs only, so the GREEN commits are `docs(17-02)`, not `feat` or `fix`, as the dispatch allowed. A gate check that looks only for `feat` or `fix` will report a missing GREEN.

## Issues Encountered

None open.

## Known Stubs

None.

## Next Phase Readiness

- Plans 17-04, 17-05 and 17-07 can add their runbook facts to `LegacyCutoverRunbookTests`.
- **Follow-up for milestone close (deferred, not fixed here):** `TheCutoverRequirementsFollowTheOwnersRulings` reads `.planning/REQUIREMENTS.md`, and `TheRoadmapPutsTheDeployBeforeTheImport` reads the Phase 17 section of `.planning/ROADMAP.md`. Closing the milestone archives both and removes REQUIREMENTS.md, so these two facts would then fail. Retire or repoint them at that time. The plan asked for them in this form.
- The notes in the PRD keep the original lines, so PRD 19.2 still shows the old "scheduled database backups" bullet with the dated note under it, as the plan asked.

## User Setup Required

None.

## Self-Check: PASSED

The new test file exists and all five commits are on this branch.
