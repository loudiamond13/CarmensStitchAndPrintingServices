---
phase: 14-hardening-release-readiness
plan: 29
subsystem: sign-off
tags: [sec-05, a11y-05, sign-off, d-22, d-83, d-86, d-172, d-173]
created: "2026-12-09T06:20:00-06:00"
updated: "2026-12-09T06:20:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-27 release evidence; 14-28 screen-reader and device results"
provides:
  - "The screen-reader record signed: 'Signed: owner, 2026-12-09'"
  - "The five AR-09 acceptance rows and the D-86 review row Done by ruling D-172"
  - "The restore drill row Done (plan 14-17, 2026-12-03)"
  - "Ruling D-173: the security checklist is signed at the end of Phase 17"
affects: [17]
key-files:
  created:
    - .planning/phases/14-hardening-release-readiness/14-29-SUMMARY.md
  modified:
    - docs/operations/security-checklist.md
    - docs/operations/a11y-manual-passes.md
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
---

# Plan 14-29 summary: the sign-off

*Created: 2026-12-09T06:20:00-06:00 · Updated: 2026-12-09T06:20:00-06:00*

The screen-reader record is signed. The security checklist is complete except for two rows that wait for Phase 17, so the owner ruled that it is signed at the end of Phase 17 (14 D-173).

## The owner's answers, word for word (2026-12-09)

- Screen-reader record: "Sign it (Recommended)".
- Security checklist: "Sign at end of Phase 17 (Recommended)".
- The six named acceptances: "Accept all six".

## Rulings

- **14 D-172:** the owner accepts AR-09-01 to AR-09-05 by name, and has read `docs/operations/security-review.md` and agrees each sentence describes its control (14 D-86). The six rows cite the ruling and read Done, 2026-12-09.
- **14 D-173:** Phase 14 closes now. The security checklist is signed at the end of Phase 17, because two rows wait until then:
  - D-76, the live setup row: release-gates step 6, the phone photo checks D.1 to D.3, moved to Phase 17 by 14 D-169.
  - D-39, the certificate pin: the owner sets `WEBDEPLOY_CERT_SHA256` and runs a dry run, or rules on it (parked 2026-12-09, `deferred-items.md`).

## Records

- `docs/operations/a11y-manual-passes.md`: "Signed: owner, 2026-12-09". It holds the Not run rows for VoiceOver flows 3 to 8 and D.1 to D.3, each with 14 D-169 as the reason; Phase 17 runs them.
- `docs/operations/security-checklist.md`: not signed. Every row is Done except D-39 and D-76.
- Found while checking: the restore drill row was still Pending although plan 14-17 passed on 2026-12-03. It now reads Done with that result. The drill is repeated after the legacy import (14 D-131).

## Checks

- `SecurityChecklistDocTests`, `A11yManualRecordTests` and `ReleaseChecklistDocTests`: 65 of 65 passed.
- gitleaks: no leaks.

## Carried to Phase 17

The Phase 17 entry in ROADMAP.md now lists: the first Gallery photo check (D-168), the phone photo checks D.1 to D.3 and VoiceOver flows 3 to 8 (D-169), the certificate pin (D-39), and signing the security checklist (D-173).
