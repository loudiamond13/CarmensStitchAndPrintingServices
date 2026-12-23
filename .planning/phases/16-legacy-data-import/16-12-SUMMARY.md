---
phase: 16-legacy-data-import
plan: 12
subsystem: security
tags: [security-review, import-stamp, SEC-08]
requires: [16-07, 16-08, 16-10]
provides: [P2 review passed (16 D-45)]
key-files:
  created: [.planning/phases/16-legacy-data-import/16-P2-SECURITY-REVIEW.md]
  modified: [.planning/phases/16-legacy-data-import/16-CONTEXT.md]
created: 2026-12-15T23:29:17-06:00
updated: 2026-12-15T23:29:17-06:00
---

# Phase 16 Plan 12: P2 stamp seam security review

*Created: 2026-12-15T23:29:17-06:00 · Updated: 2026-12-15T23:29:17-06:00*

The import stamp seam had its focused security review, and the owner passed it on 2026-12-15 (16 D-45).

## What was done

- **Task 1 (7f5eee2f):** wrote `16-P2-SECURITY-REVIEW.md`, with threat rows, evidence and nine findings (P2-01 to P2-09). No way was found for server code, a request body or a staff action to keep a forged stamp: the interceptor refuses before any value is written.
- **Evidence runs** (all passed):
  - `RecordStampInterceptorTests`: 11 of 11.
  - Layer and seam architecture tests: 20 of 20.
  - Scope and attribution server tests: 24 of 24.
  - Domain import tests: 68 of 68.
  - Migration script tests: 6 of 6.
- **Task 2 (owner gate):** the owner answered each finding in chat. The executor rightly refused to record a ruling relayed by another agent.
- **Task 3:** the orchestrator, who received the owner's answers directly, recorded them.
  - Each finding's outcome is in the review.
  - The verdict reads "Passed by the owner (D-45, 2026-12-15)".
  - D-45 is in `16-CONTEXT.md`.

## Follow-ups the ruling creates (before the first rehearsal import)

- **16-13 and 16-14:**
  - Tighten the four `ImportedAttribution` checks (P2-01).
  - Check ids up front and return a plain 400 for orders and expenses (P2-02).
  - ArchUnit seam rules, and register `ImportOrderHandler` only under `CSPS_TESTING` (P2-03, P2-04).
  - Write the rule "an import saves each record once" and pin it with a test (P2-05).
- **Runbook:** add a line against importing into a database staff have started using (P2-06).
- **One small new plan:** transfers show "Legacy import" as Recorded by, and expense search finds it (P2-09).
- **Open, not ruled:** whether a part's created time is compared with its order's.

## Deviations

- The commit trailer and the gitleaks command followed the dispatch, not the plan text.
- The owner's ruling was recorded by the orchestrator, not by the executor.

## Self-Check: PASSED
