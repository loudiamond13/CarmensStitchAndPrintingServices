---
phase: 17-legacy-data-cutover
plan: 11
subsystem: operations
tags: [production, hosting, live-audit, records]
created: 2026-12-26T19:12:26-06:00
updated: 2026-12-26T19:12:26-06:00
requires:
  - phase: 17-legacy-data-cutover (17-10)
    provides: "the live release deploy-20261227005316-26d850c"
provides:
  - "Each CUT-01 fact with a value, a date and a status"
affects: [17-12, 17-13]
key-files:
  created: []
  modified:
    - .planning/HOSTING-RECORD.md
    - .planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md
    - docs/operations/security-checklist.md
requirements-completed: []
completed: 2026-12-26
---

# Plan 17-11: The production facts

*Created: 2026-12-26T19:12:26-06:00 · Updated: 2026-12-26T19:12:26-06:00*

**Production is as expected. One thing is watched: the site's own certificate ends 2027-01-06.**

## What was seen on 2026-12-26

- Live audit, run 52035065735, after the deploy: green. 3 of 3 live checks, ZAP 0 failing, accessibility 1.00 on all 7 pages. The products page scored 0.87 for speed (0.82 and 0.85 in the two audits before). Speed is report only (14 D-133).
- Database: compatibility level 170, read committed snapshot 1, 19.9 of 1000 MB.
- App login: only db_datareader and db_datawriter.
- Test email: SPF, DKIM and DMARC pass.
- Site certificate: Let's Encrypt, ends 2027-01-06. Auto-renew is on and the panel shows no error (17 D-30).

The owner read the values and pasted them. Claude read the audit run.

## Open

- The renewal itself has not been seen. It is in the STATE.md backlog for 2027-01-02. No import day is set before the new certificate is in place.

## Self-Check: PASSED
