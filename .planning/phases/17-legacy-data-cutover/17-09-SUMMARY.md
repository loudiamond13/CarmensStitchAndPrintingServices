---
phase: 17-legacy-data-cutover
plan: 09
subsystem: release
tags: [pull-request, merge, records]
created: 2026-12-24T23:51:14-06:00
updated: 2026-12-24T23:51:14-06:00
requires:
  - phase: 17-legacy-data-cutover (17-08)
    provides: "the owner's signed rehearsal"
provides:
  - "The import check, the runbook and the signed rehearsal on main"
  - "The commit to scan and deploy: 26d850cad5062b73d28f857bdffe4ba3394f8212"
  - "The local records branch docs/17-cutover-records"
affects: [17-10, 17-11, 17-13]
key-files:
  created: []
  modified:
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - docs/operations/legacy-cutover.md
    - docs/operations/cutover-runbook.md
    - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
requirements-completed: []
completed: 2026-12-24
---

# Plan 17-09: The preparation reaches main

*Created: 2026-12-24T23:51:14-06:00 · Updated: 2026-12-24T23:51:14-06:00*

**PR 52 is merged as 26d850cad5062b73d28f857bdffe4ba3394f8212, on the owner's word and through the merge script.**

## What happened

- Push and pull request: the owner's word is 17 D-23. Merge when all green: 17 D-27.
- All 12 checks passed on the head commit 381119756887331db0d4e4e3c30c3148eb1a9139. The merge script allowed it and merged that exact commit.
- CI on main, run 51731919649, is green: `gate (package)` and `gate result` passed, `legacy tests` was skipped. Hygiene and CodeQL on main are green too.
- The package `csps-package-26d850cad5062b73d28f857bdffe4ba3394f8212` is stored until 2027-01-08T05:46:23Z, which is the evening of January 7 on the owner's PC.
- The tool and everything it is built from are the same on main as at the rehearsed commit 909edbdc22c68dd1398f2dc78abffcbe00618e2c. The phase branch is kept, so that commit stays reachable.

## Deviations

- After the merge Claude found that runbook step 1 did not work here. This folder has two remotes, and `gh secret` then refuses a command that does not name the repository. The block would have failed and still printed the end date. Both runbooks now name the repository, and the block stops when nothing was saved. Three failing cases came first, then 906 of 906 in Csps.ArchitectureTests.
- That fix is on the records branch only. Main still holds the old text until the records branch is merged, after the deploy.

## For plan 17-10

- Merge nothing before the scan, dry run and deploy are done.
- The records branch is not pushed. That needs the owner's word.

## Self-Check: PASSED
