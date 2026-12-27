---
phase: 17-legacy-data-cutover
plan: 10
subsystem: release
tags: [deploy, certificate, zap, records]
created: 2026-12-26T19:01:38-06:00
updated: 2026-12-26T19:01:38-06:00
requires:
  - phase: 17-legacy-data-cutover (17-09)
    provides: "the merged commit and its CI package"
provides:
  - "The live release deploy-20261227005316-26d850c"
  - "The saved certificate fingerprint, compared by a real dry run (17 D-15, 14 D-39)"
affects: [17-11, 17-13, 17-22]
key-files:
  created: []
  modified:
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - .planning/phases/17-legacy-data-cutover/17-CONTEXT.md
    - docs/operations/security-checklist.md
requirements-completed: []
completed: 2026-12-26
---

# Plan 17-10: The fingerprint is set and the new version is live

*Created: 2026-12-26T19:01:38-06:00 · Updated: 2026-12-26T19:01:38-06:00*

**Commit 26d850cad5062b73d28f857bdffe4ba3394f8212 is live. The owner signed in on it.**

## What happened

- The owner saved the fingerprint. The certificate ends 2027-05-15.
- ZAP scan, run 51749723491: green, as a visitor and signed in.
- Dry run 52033699533: green. The certificate passed the normal checks and matched the fingerprint. 570 files added, 570 deleted (all in wwwroot/assets), 596 updated.
- Deploy 52034260703: green in about 2 minutes, 12 of 12 smoke checks, release deploy-20261227005316-26d850c. The owner's word for each run is 17 D-28.
- No database change was needed. The new version holds AddCompanyExpenseLegacyId, which the older live version did not have in its code. The live import dry run of Phase 16 passed its check that this migration is on the live database, and no migration was added since.
- The owner saved the database script of the package on 2026-12-26.

## Checks

- Csps.ArchitectureTests: 906 of 906
- web/scripts/deploy.test.ts: 131 of 131

## Deviations

- The first fingerprint block failed with "No such host is known", most likely because the server name was not filled in. The owner then used a block that asks for the name and cleans it up. The runbook still holds the block with the name in its third line.
- The certificate comparison writes no line of its own in the run's log. The proof is the code: the run stops when the fingerprint is set and does not match, and this run had it set and went on.

## Self-Check: PASSED
