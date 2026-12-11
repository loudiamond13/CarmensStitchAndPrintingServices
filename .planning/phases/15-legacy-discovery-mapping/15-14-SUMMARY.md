---
phase: 15-legacy-discovery-mapping
plan: 14
subsystem: legacy-discovery-docs
tags: [markdown, owner-approval, rulings, mapping, MIG-02]
created: "2026-12-11T14:16:00-06:00"
updated: "2026-12-11T14:16:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-19 LEGACY-MAPPING.md with proposals P1 to P10, open questions Q1 to Q17 and the proposed wording table"
provides:
  - "Owner approval of LEGACY-MAPPING.md (2026-12-11, D-55) and rulings D-32 to D-54 for every open question and proposal"
  - "Approved wording applied to REQUIREMENTS.md (MIG-03 to MIG-06, MIG-09, MIG-10) and ROADMAP.md (Phase 16 goal, SC3, owner-decision bullets, Phase 17 SC3)"
affects: [phase-16-planning]

plan_head_before: 00291b32dfe560c8a2d3b5c198ed8c66e2a0dd67
plan_head_after: 67424200a416855758c1a07a014e3f20759cde82
actuals:
  tokens: 1300
  tasks: 3
  commits: 2

key-files:
  created: []
  modified:
    - .planning/LEGACY-MAPPING.md
    - .planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md
    - .planning/REQUIREMENTS.md
    - .planning/ROADMAP.md

key-decisions:
  - "D-32 to D-45: Q1, Q3, Q4, Q5, Q6, Q7, Q10, Q11 to Q17 each took the recommended option"
  - "D-46 to D-54: P1 took the recommended option; P2 to P9 approved as written (P2 only if its security review passes before anything is imported)"
  - "D-55: LEGACY-MAPPING.md approved, with no import code in existence"

requirements-completed: [MIG-02]
status: complete
---

# Phase 15 Plan 14: Owner approval and rulings Summary

*Created: 2026-12-11T14:16:00-06:00 · Updated: 2026-12-11T14:16:00-06:00*

**The owner approved LEGACY-MAPPING.md with every recommended option on 2026-12-11. All answers are recorded as rulings D-32 to D-55, and the approved wording is applied to ROADMAP.md and REQUIREMENTS.md, except one row that does not match the file.**

## Performance

- **Tasks:** 3 (Task 1 was the owner gate, done before this run)
- **Files modified:** 4 (docs only; no code, no package)

## Accomplishments

- **Task 1 (gate, before this run).** The owner's reply was "Yes" to "approve with every recommended option". The SC4 check passed before the gate was shown: no import code existed, and the tool-source tests totalled 90 with 0 failed.
- **Task 2.** `15-CONTEXT.md` holds one ruling per item, each ending `(owner, 2026-12-11)`:

  | Rulings | Items |
  |---|---|
  | D-32 to D-45 | Q1, Q3, Q4, Q5, Q6, Q7, Q10, Q11, Q12, Q13, Q14, Q15, Q16, Q17 |
  | D-46 to D-54 | P1 to P9 |
  | D-55 | `LEGACY-MAPPING.md approved` (no import code existed at approval) |

  Reversibility notes: P2 (D-47) is costly after import; P6 (D-51) is an additive schema change. Q6 (D-36) skips the 6 transfers. Where the map's own text says so, D-49 notes that the 6 transfers cannot import as a transfer, and D-51 notes that `MoneyTransfers.LegacyId` is not needed. Nothing more was added. In `LEGACY-MAPPING.md` each question and proposal now shows `Ruled: D-NN` with the chosen option (Q2, Q8, Q9 and P10 kept theirs), and `## Approval` reads `Approved by the owner on 2026-12-11 (D-55).`
- **Task 3.** The approved wording rows were applied by one scoped replace per row (see below).

## Wording rows

| Row | Result |
|---|---|
| MIG-03, MIG-04, MIG-05, MIG-06 | Applied (REQUIREMENTS.md) |
| MIG-09, MIG-10 | Applied (REQUIREMENTS.md). These rows are written as "change X to Y, add Z", so each phrase was replaced and the added sentences were put before the `OD-15` marker. |
| Phase 16 goal | Applied (ROADMAP.md) |
| Phase 16 SC2 | **Skipped.** The map quotes the current text as one line joined by a semicolon, but ROADMAP.md holds it as two separate bullets, so the quoted text does not match the file. Not improvised. |
| Phase 16 SC3 | Applied |
| Phase 16 owner-decision bullets | Applied as "Settled by 15 D-05" on the dates and ties bullets, and "settled by 15 D-01 and D-02" plus "rehearsal database name stays open" on the order-numbers bullet. The map's row is an instruction with quoted fragments, not replacement text. |
| Phase 17 SC3 | Applied (`set-password emails` count in ROADMAP.md is now 0) |

Both files changed only their `Updated:` value in the header; `Created:` is unchanged. `grep -c '15 D-09' REQUIREMENTS.md` returns 2.

## Task Commits

1. **Task 2: rulings and approval** - `cd07a736` (docs)
2. **Task 3: approved wording** - `67424200` (docs)

## Verification (real output)

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"`: `Test run summary: Passed!  total: 16  failed: 0  succeeded: 16  skipped: 0` (run after Task 2 and again after Task 3).
- `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*LegacyMappingDocCoverageTests"`: `Test run summary: Passed!  total: 1  failed: 0  succeeded: 1  skipped: 0`.
- `gitleaks protect --staged`: no leaks found on both commits. No host, database id, email, local path, amount or real name in the added text. No em or en dash in added text.

## Deviations from Plan

**1. [Rule 1 - stale text] Map wording intro**
- **Found during:** Task 3
- **Issue:** the wording section said "Nothing was edited... applied only after approval", which became false.
- **Fix:** the intro now says the owner approved every row (D-38), that the rows were applied, and that Phase 16 SC2 is not yet applied. The table itself is unchanged.
- **Files:** `.planning/LEGACY-MAPPING.md`
- **Commit:** `67424200`

## Open items for the owner

- **Phase 16 SC2 is not applied.** The approved text is "writes through the domain factories, giving each legacy order the number `ORD-{year}-L{id}`" and "leaves the per-year counters untouched (legacy numbers use the `L` form, 15 D-01)", replacing the two bullets at the same place in ROADMAP.md. It needs a go-ahead to apply the two bullets as written, or a roadmap edit in Phase 16 planning.
- **MIG-10 still says a record's created time otherwise comes "from the import time".** The wording table did not change that phrase, but Q3 (D-33) rules that records take their order's created time or their own date. Phase 16 planning may want that phrase narrowed. Not changed here, because the owner did not approve it.

## Known Stubs

None.

## Threat Flags

None. Docs only.

## Self-Check: PASSED

- FOUND: `.planning/LEGACY-MAPPING.md`, `15-CONTEXT.md`, `REQUIREMENTS.md`, `ROADMAP.md`
- FOUND commits: `cd07a736`, `67424200` (both ancestors of HEAD)
- STATE.md untouched.
