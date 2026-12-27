---
phase: 17-legacy-data-cutover
plan: 13
subsystem: migration
tags: [cutover, backup, readiness, records]
created: 2026-12-26T19:44:53-06:00
updated: 2026-12-26T19:44:53-06:00
requires:
  - phase: 17-legacy-data-cutover (17-21)
    provides: "a restore that worked on the live site"
provides:
  - "A paused site and a proven backup from just before the import"
affects: [17-22, 17-23]
key-files:
  created: []
  modified:
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - .planning/phases/17-legacy-data-cutover/17-CONTEXT.md
requirements-completed: []
completed: 2026-12-26
---

# Plan 17-13: The day starts

*Created: 2026-12-26T19:44:53-06:00 · Updated: 2026-12-26T19:44:53-06:00*

**The owner chose 2026-12-26 (17 D-32). The site is paused and the way back is proven.**

- The four readiness commands passed: the signed tool is unchanged since 909edbdc22c68dd1398f2dc78abffcbe00618e2c, the live release is deploy-20261227005316-26d850c, the undo practice passed by Route A with code equal to main, and the log held no lines of an earlier try.
- CI on main is green. The host's Web Deploy certificate ends 2027-05-15.
- Pause: run 52039290427, green. Both pages paused.
- Backup: csps-live-before-import-new.bak, all checks passed, with 0 orders, 1 user and 1 quote request.

## Deviations

- The owner had the page put up about 1 to 2 minutes before the 10 minutes of 17 D-26 were over. The last email had arrived, so none was waiting.
- The first backup file was the practice backup under a new name. Its counts matched, so the drill passed. Claude saw that the SHA-256 was the same as in the practice. The runbook does not ask for this comparison yet: a follow-up for after the import.
- The day is the same day as the deploy, and the site's own certificate is not renewed yet. Both are in 17 D-32.

## Self-Check: PASSED
