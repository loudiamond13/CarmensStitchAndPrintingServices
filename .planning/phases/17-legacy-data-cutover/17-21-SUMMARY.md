---
phase: 17-legacy-data-cutover
plan: 21
subsystem: operations
tags: [undo, restore, practice, records]
created: 2026-12-26T19:29:12-06:00
updated: 2026-12-26T19:29:12-06:00
requires:
  - phase: 17-legacy-data-cutover (17-12)
    provides: "Route A as the offered route"
provides:
  - "A proven way back: a panel restore over the live database (17 D-17, D-18)"
affects: [17-13, 17-23]
key-files:
  created: []
  modified:
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - .planning/phases/17-legacy-data-cutover/17-CONTEXT.md
    - .planning/HOSTING-RECORD.md
    - docs/operations/legacy-cutover.md
requirements-completed: []
completed: 2026-12-26
---

# Plan 17-21: The undo practice passed

*Created: 2026-12-26T19:29:12-06:00 · Updated: 2026-12-26T19:29:12-06:00*

**A backup was put back over the live database, and the site works on it. The import has a way back, by Route A.**

- Paused by run 52036871109 and opened by run 52037989213, both green. The site was paused for about 10 minutes.
- The backup file passed its check, and orders, users and the last migration matched.
- After the restore: 170 and 1, the app login has its two roles, /health is Healthy, the owner signed in, orders 0 and users 1.

## Deviations

- The drill said Mismatch for the quote requests, because the owner had given 0 and the live site holds test requests. The owner accepted it for this practice only (17 D-31). So the quote requests were not compared before and after.
- The live site held almost no data, so this proves the restore works on this host. It does not show how long a restore with the full history takes.

## Open, does not hold back the pass

- The owner has not said whether the Restore page warned that it overwrites, or whether an Undelete button shows.
- The owner has not confirmed that the drill copy CSPS_RestoreDrill was dropped from the PC.

## Self-Check: PASSED
