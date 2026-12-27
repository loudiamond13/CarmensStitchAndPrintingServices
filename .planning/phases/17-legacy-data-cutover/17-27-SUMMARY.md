---
phase: 17-legacy-data-cutover
plan: 27
subsystem: migration-tool
tags: [legacy-import, people-gate, owner-ruling, tdd]
created: 2026-12-26T23:18:00-06:00
updated: 2026-12-26T23:18:00-06:00
requires:
  - phase: 17-legacy-data-cutover (17-25)
    provides: "ConfirmedPair.StaffRole and the refusal of a matched account with another role"
  - phase: 17-legacy-data-cutover (17-CONTEXT D-35, D-39)
    provides: "who the old staff are in CSPS; an inactive account stays the same person"
provides:
  - "ConfirmedPeople.OwnerConfirmed holds the pairs of 17 D-35, counts 4, 0, 0, 1, 0, 0, 0"
  - "The refusal, the skipped-user rows and both guides name 17 D-35"
  - "The people part of LEGACY-MAPPING.md with four matches"
affects: [17-31, 17-33, 17-35]
actuals:
  tokens: 7578
  tasks: 2
  commits: 4
plan_head_before: 7f215598be8e069a7d666304986bc30034ccca18
plan_head_after: edae1591e194f7f6a0ef7ee02e39c94e8d72392b
tech-stack:
  added: []
  patterns:
    - "People tests run the owner's real pairs, which hold no names, over five made-up old users"
key-files:
  created: []
  modified:
    - tools/Csps.LegacyMigration/Importing/ConfirmedPeople.cs
    - tools/Csps.LegacyMigration/Planning/ImportPlan.cs
    - tools/Csps.LegacyMigration/Planning/PlanNote.cs
    - tools/Csps.LegacyMigration/RunLog.cs
    - tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs
    - tests/Csps.LegacyMigration.Tests/ImportPlanTests.cs
    - tests/Csps.LegacyMigration.Tests/RunGuardsTests.cs
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
    - docs/operations/legacy-rehearsal.md
    - docs/operations/legacy-live-dry-run.md
    - .planning/LEGACY-MAPPING.md
key-decisions: []
requirements-completed: []
coverage:
  - id: D1
    description: "The import goes on with the four accounts of 17 D-35, also when the three Admin accounts are inactive, and changes no account"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs#AnImportGoesAheadWithTheFourAccountsTheOwnerNamedAndChangesNoAccount"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs#AnAccountThatIsNotActiveIsStillTheConfirmedPersonAndStaysInactive"
        status: pass
    human_judgment: false
  - id: D2
    description: "One account that is missing, has another email, has the wrong role or belongs to Legacy staff 3 stops the run before a write"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs#StaffOneTwoAndFourMustBeAdmins"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs#OneAccountThatDiffersStopsTheRunBeforeAnythingIsWritten"
        status: pass
    human_judgment: false
  - id: D3
    description: "The tool, both guides and the map name the same ruling and counts"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyDocsTests.cs#LiveDryRunStepsQuoteTheMessagesTheToolPrints"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/PeopleGateTests.cs#TheConfirmedCountsAgreeWithTheApprovedMappingDocument"
        status: pass
    human_judgment: false
duration: about 40min of work, over 1h 21m with a pause
completed: 2026-12-26
status: complete
---

# Phase 17 Plan 27: The tool expects the people the owner named Summary

*Created: 2026-12-26T23:18:00-06:00 · Updated: 2026-12-26T23:18:00-06:00*

**The import tool now goes on only when Legacy staff 1, 2 and 4 each match an Admin account by email, Legacy staff 5 matches the Manager by email, and Legacy staff 3 matches nobody.**

This was tested with made-up people on throwaway databases only. The tool was not run on the real backup or on the live site.

## Accomplishments

- With the four accounts in place the import runs. It leaves every account as it was.
- An Admin account that is inactive still counts as the same person, and it stays inactive (17 D-39).
- Each of these stops both the dry run and the import with exit code 2, with nothing written: an Admin account is missing, has another email or is a Manager; the Manager is an Admin; Legacy staff 3 has an account.
- The refusal names only the person that differs, by number. For example: `Legacy staff 2 has the role Manager, not the confirmed role Admin.`
- The screen, both guides and the list of left-out users name 17 D-35. The map has the four matches and says that the owner makes the three Admin accounts by hand.

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. Go on only with the four accounts | d1b7108d | 212efcbe |
| 2. Name the ruling that is in force | 0dd067cf | edae1591 |

## RED and GREEN

**Task 1.** RED: `total: 24, failed: 12` in PeopleGateTests. For the four right accounts, `run.ExitCode should be 0 but was 2`, because the old pairs said that 1, 2 and 4 have no account. The refusal tests failed because the tool named the wrong people. GREEN: `total: 24, failed: 0`, and LegacyDocsTests `total: 34, failed: 0`.

**Task 2.** RED: `total: 82, failed: 9` in the three tool classes and `total: 34, failed: 2` in LegacyDocsTests. Each failure expected `17 D-35` and found `15 D-30`. GREEN: `total: 82, failed: 0` and `total: 34, failed: 0`.

The RED evidence check gave `RED_EVIDENCE_OK` for one named target test in each task's tool run. The LegacyDocsTests RED was read by eye only.

**Tracer gate.** The Task 1 tests ran again after commit 212efcbe, inside the Task 2 RED run and before any Task 2 change to the tool. The two that let the import go on passed. The seven refusal cases failed only on the new ruling number. LegacyDocsTests ran again there too, with only the two expected failures.

## Final run, on edae1591

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.LegacyMigration.Tests | 983 | 0 | 0 |
| Csps.ArchitectureTests | 906 | 0 | 0 |

No flaky test was seen.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `4 matched by email` in LEGACY-MAPPING.md at least 1 | 1 |
| No email, `@` or real name in the People table, and the doc test passes | met |
| `StaffOneTwoAndFourMustBeAdmins` in PeopleGateTests.cs is not 0 | 1 |
| `17 D-35` in RunLog.cs is 1 | 1 |
| Nothing changed in `src` since 6013899c | met, the list is empty |
| The old sentence is left nowhere in the tool, tests or guides | met |

## Deviations from Plan

1. **The sentence changed over two commits, not one.** The plan asks for the tool, the guides and the tests in one commit. The owner's rule asks for the failing test first. The tests are in 0dd067cf, and the tool and both guides are together in edae1591.
2. **One file outside the plan's list:** `tools/Csps.LegacyMigration/Planning/PlanNote.cs`. One comment named 15 D-30 for the left-out users and now names 17 D-35.
3. **Test runs went one after the other**, not side by side as the plan's command does, because other builders share the PC.

The work was paused once by a usage limit. Nothing was lost.

## For the next plans

- **17-31:** `docs/operations/legacy-rehearsal.md` line 41 still calls Legacy staff 5 "the one old account you confirmed by email (15 D-30)". The rehearsal now also needs the three Admin accounts, or the dry run refuses.
- **17-33:** `docs/operations/legacy-live-dry-run.md` line 55 still says one match and four unmatched users (15 D-30). In `.planning/LEGACY-MAPPING.md`, lines 427, 484, 584, 587 and 698 still describe the old pairs or the skipped transfers.
- **17-28:** no change is needed here for the reconcile class of user accounts. It is still 15 D-09.

## Known Stubs

None.

## Self-Check: PASSED

All eleven changed files exist, and all four commits are on this branch.
