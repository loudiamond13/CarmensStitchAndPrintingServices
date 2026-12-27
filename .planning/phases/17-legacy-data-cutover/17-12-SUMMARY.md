---
phase: 17-legacy-data-cutover
plan: 12
subsystem: operations
tags: [undo, restore, host-panel, records]
created: 2026-12-26T19:13:45-06:00
updated: 2026-12-26T19:13:45-06:00
requires:
  - phase: 17-legacy-data-cutover (17-11)
    provides: "the production facts"
provides:
  - "The route for the undo practice: Route A, over the live database"
affects: [17-21, 17-13]
key-files:
  created: []
  modified:
    - docs/operations/legacy-cutover.md
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - .planning/phases/17-legacy-data-cutover/17-CONTEXT.md
requirements-completed: []
completed: 2026-12-26
---

# Plan 17-12: Ready for the undo practice

*Created: 2026-12-26T19:13:45-06:00 · Updated: 2026-12-26T19:13:45-06:00*

**The panel shows a Restore icon beside the live database, so the practice uses Route A. Nothing is deleted.**

- The owner saw Backup and Restore beside the live database and pressed neither. Host support said such a restore replaces what is there.
- The runbook now names the real icons.
- The owner keeps no written copy of the site content (17 D-29).
- Claude asked the owner to read "The undo" and "The rebuild" first. The owner answered "lets do the practice" and did not say that they had read them, so Claude gives each step in full.
- Not known yet: what the Restore page asks for, whether it warns, and what happens to the app's database user. The practice shows it.

## Self-Check: PASSED
