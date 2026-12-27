---
phase: 17-legacy-data-cutover
plan: 34
subsystem: migration
tags: [review, tests, rehearsal]
created: 2026-12-27T04:29:16-06:00
updated: 2026-12-27T04:29:16-06:00
requires:
  - phase: 17-legacy-data-cutover (17-25 to 17-33)
    provides: "the import with the old staff, the old transfers and the money on hand check"
provides:
  - "A reviewed and green commit to rehearse"
affects: [17-35, 17-36]
key-files:
  created: []
  modified:
    - .planning/phases/17-legacy-data-cutover/17-REVIEW.md
    - .planning/phases/17-legacy-data-cutover/17-VALIDATION.md
requirements-completed: []
completed: 2026-12-27
---

# Plan 17-34: Review and the commit to rehearse

*Created: 2026-12-27T04:29:16-06:00 · Updated: 2026-12-27T04:29:16-06:00*

Commit to rehearse: c0972daee55ec9c5053f1c63fdab1441aaf7adbc

## Review

Two reviewers read 6013899c..dc4f7155: the tool with its tests, and the guides with the rehearsal script. The check command prints `findings 18, outcomes 18`: 14 fixed, 1 no change, 3 deferred (two to 17-35, one to the next change in src). No finding is a way to double or lose a record.

## Final run on the commit above

Build: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped | Time |
|---|---|---|---|---|
| Csps.LegacyMigration.Tests, in three parts | 1219 | 0 | 0 | 7m 01s |
| Csps.ArchitectureTests | 964 | 0 | 0 | 1m 33s |
| Csps.Legacy.Shared.Tests | 288 | 0 | 0 | 58s |
| Csps.LegacyFitCheck.Tests | 507 | 0 | 2 | 2m 41s |

The 2 skipped tests are older ones about files that are links. `git diff --name-only 6013899c -- src` prints nothing.

## Deviations

- The run before the fixes, on dc4f7155, had 12 failed tests of about 2,940. 11 were LocalDB timeouts (Execution Timeout Expired), because five test groups used LocalDB at the same time. One, `ColumnInventoryTests.AFakeRunListsNoUnknownColumns`, ended with exit code 1 and gave no reason. It passed in the final run. The check now runs the fit check after the others.
- A usage limit paused the fixes for the tool. Nothing was lost.
- New wording that the owner has not seen in a ruling: the refusal for records of another account, the refund line in the private report, and the refusal of the Manager's email in the Admins file.

## Self-Check: PASSED
