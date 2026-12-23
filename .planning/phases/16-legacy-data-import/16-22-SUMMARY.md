---
phase: 16-legacy-data-import
plan: 22
subsystem: legacy-tools
tags: [legacy, rehearsal, owner-gate, mig-04, mig-10, d-26, d-27, d-28]
created: "2026-12-22T18:05:00-06:00"
updated: "2026-12-22T18:05:00-06:00"
requires: ["16-21", "16-32", "16-33"]
provides:
  - .planning/phases/16-legacy-data-import/16-REHEARSAL-LOG.md
  - .planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md
  - tests/Csps.ArchitectureTests/LegacyRehearsalRecordTests.cs
affects: [16-23 live dry run, Phase 17 cutover window]
key-files:
  created:
    - .planning/phases/16-legacy-data-import/16-REHEARSAL-LOG.md
    - .planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md
    - tests/Csps.ArchitectureTests/LegacyRehearsalRecordTests.cs
  modified:
    - .planning/phases/16-legacy-data-import/16-CONTEXT.md
    - .planning/phases/16-legacy-data-import/deferred-items.md
key-decisions:
  - "D-126: the owner signed off the final clean run's report, 100% with zero unexplained differences (owner, 2026-12-22)"
---

# 16-22 summary: the owner's rehearsal runs and sign-off

The owner ran the rehearsal on the real backup on 2026-12-22, on commit cd536f47. The pass bar (16 D-27) holds: runs 1 and 2 clean, run 3 stopped after 40 orders and resumed, and run 4 clean and watched. Every run reconciled at 100% with zero unexplained differences, and each took about 50 to 60 seconds. The owner read the final report and signed it off (D-126).

## Tasks

1. Owner runs: four passing runs pasted as counts-only tables. Two earlier attempts did not count: one pasted the script's text instead of running it, and one stopped at the dry run (exit code 2) because the Manager file's email had a trailing comma, so people matching did not equal 15 D-30.
2. Owner sign-off: "Rehearsal report signed off 2026-12-22", recorded as D-126.
3. Record: the test came first (RED, 6 of 9 failing on the missing log), then the log and the ruling (GREEN, 9 of 9).

## Checks

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyRehearsalRecordTests"`: 9 passed.
- `dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.
- `dotnet test --project tests/Csps.ArchitectureTests`: 807 passed, 0 failed.

## Deviations

- To find why the dry run refused, Claude listed file names in the local folder and read the matching code. The owner ran a read-only check that showed the mismatch on their own screen. Claude did not open the private report or the Manager file.

## Follow-ups (deferred-items.md)

- Refuse a Manager file email or name with stray punctuation, before anything is dropped.
- The guide says the Manager email must be Legacy staff 5's address (15 D-30, 16 D-25).
