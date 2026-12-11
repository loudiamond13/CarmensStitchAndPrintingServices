---
phase: 15-legacy-discovery-mapping
plan: 19
subsystem: legacy-discovery-docs
tags: [markdown, mapping, doc-tests, privacy, MIG-02, MIG-09, MIG-10]
created: "2026-12-11T14:30:00-06:00"
updated: "2026-12-11T14:30:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-13 LEGACY-MAPPING.md with all 17 tables, plan 15-11 rulings D-28 to D-31, plan 15-02 rulings D-20 and D-21"
provides:
  - ".planning/LEGACY-MAPPING.md is complete: value rules, MIG-09 and MIG-10 rules, proposals P1 to P10, open questions Q1 to Q17, stressed rulings and the proposed wording, with Approval still waiting for the owner"
  - "LegacyDocsTests: seven new facts (pseudonyms only, D-01 to D-19 cited, execution rulings cited, every section in order, P1 to P10, open questions recommendation first, wording table)"
affects: [15-14]

plan_head_before: 3a80f791bbafeeda73d7bccbb507e0885969a983
plan_head_after: ef6c21307729edba20a9e917abe438bfa89b06f4
actuals:
  tokens: 14000
  tasks: 2
  commits: 4

key-files:
  created: []
  modified:
    - .planning/LEGACY-MAPPING.md
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs

key-decisions:
  - "No owner decision taken. Every unsettled item is a proposal or question with options, recommendation first. Only rulings already given are copied: D-20, D-21, D-28 to D-31"
  - "Q2 shows Ruled: D-29 (the plan 15-11 ruling on owing orders). D-28 (no order marked done) is cited under Order status and unfinished orders"

requirements-completed: [MIG-02]

duration: 55min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 19: LEGACY-MAPPING.md applies the review rulings and puts every open choice to the owner Summary

**Status: COMPLETE. The map now holds every Phase 15 ruling, the MIG-09 and MIG-10 rules, proposals P1 to P10, open questions Q1 to Q17 (recommendation first) and the proposed roadmap and requirement wording. `## Approval` still says "Waiting for the owner."**

*Created: 2026-12-11T14:30:00-06:00 · Updated: 2026-12-11T14:30:00-06:00*

## What was built

- **Task 1.** Under `## Value rules`: `### Order status and unfinished orders` (D-03, D-28, D-29), `### Lists` (D-14, D-15, D-16, P7, P8), `### People` (the pseudonym table, D-07 to D-10, D-30), `### Money on hand and transfers` (D-11 costly, D-12, D-13 and D-31), `### Who and when columns` (the 16 columns of D-18, 16 rows), `### Deleted records` and `### Images` (D-17). Then `## Received by rule (MIG-09)` and `## Paid by and creator attribution (MIG-10)`, citing D-05, D-07, D-10, D-11, D-15, D-16, D-18 and D-19.
- **Task 2.** `## Proposals` P1 to P10 (what changes, why, kind, door; P2 security-sensitive, P6 additive schema needing the owner's approval, P10 `Ruled: D-20`). `## Open questions for the owner` Q1 to Q17. `## Rulings real data stresses` (11 rows). `## Proposed roadmap and requirement wording` (11 rows, current text quoted from REQUIREMENTS.md and ROADMAP.md, not applied).
- Old text that said "added later" was updated (How to read, the holder-only transfer note under MoneyTransfers, the Approval paragraph). Only the updated timestamp changed.

## Task commits

| Task | Commit | What |
|------|--------|------|
| 1 RED | `019f9926` | Two facts: pseudonyms only, D-01 to D-19 cited |
| 1 GREEN | `dd5f4ed2` | Value rules, MIG-09 and MIG-10 |
| 2 RED | `f959a537` | Five facts: sections in order, P1 to P10, questions, execution rulings, wording table |
| 2 GREEN | `ef6c2130` | Proposals, questions, stressed rulings, wording |

The SUMMARY commit follows these four and is not in the measured count.

## Evidence

- RED, Task 1 (`*LegacyDocsTests`): total 11, failed 2, succeeded 9.
- GREEN, Task 1: total 11, failed 0, succeeded 11. `CSPS_TEST_SQL=localdb ... *LegacyMappingDocCoverageTests`: total 1, failed 0, succeeded 1.
- RED, Task 2: total 16, failed 5, succeeded 11.
- GREEN, Task 2: total 16, failed 0, succeeded 16.
- `dotnet build Csps.slnx -warnaserror`: Build succeeded, 0 Warning(s), 0 Error(s).
- After a clear preflight (ports 5180, 5115, 7028 and 5199 free, no dev or test processes): `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests`: total 622, failed 0, succeeded 622, skipped 0. `*LegacyMappingDocCoverageTests`: total 1, failed 0, succeeded 1.
- Acceptance greps: MIG-09 heading 1, MIG-10 heading 1, `### People` 1, `@` 0, `Ruled: D-` 4 (P10, Q2, Q8, Q9). No em dash, en dash or peso sign. `git diff --stat` for `src`, `tools`, ROADMAP.md, REQUIREMENTS.md and STATE.md over the plan's commits prints nothing.
- gitleaks on each staged change: no leaks. I also read the map for connection text, emails, local user paths, machine names, amounts and real names: none. People appear only as `Legacy staff N`. No `_local/` file was read: the facts came from the dispatch notes and the 15-11 SUMMARY.

## Review items carried into the map

15-13 items 1 to 9 and the 15-OWNER-REVIEW-ITEMS items that affect the map:

| Source | Where it is in the map |
|--------|------------------------|
| 15-13 item 1 and review item 21 (152 vs 155) | Q11, Payments section, Lists, MIG-09 |
| 15-13 items 2 and 3 | Q4 (P9), Q1 |
| 15-13 item 4 (discount created time) | Q3, widened to every record with no legacy time |
| 15-13 item 5 (tie offset size) | Q14 |
| 15-13 item 6 (done flag) | Q12 |
| 15-13 item 7 (second OrderTypes row) | Q13 |
| 15-13 items 8 and 9 (P6, holder-only transfers) | P6, Q7, P4, Q6 |
| Review items 4 and 17 (inactive CSPS accounts) | Q15 |
| Review items 7 and 8 (edge cases the figures leave out) | Q16 |
| Review items 15, 16, 18, 19 (money row matching) | Q17, People |
| Review item 13 (audit display) | P1 |
| Review item 22 (`Payments.PaidBy`) | People, Payments section |
| Review item 25 and D-24, D-26, D-27 (read-only flag) | Settled tool rulings and open follow-ups, no new ruling |
| Garments absent on the live copy | Lists, P7, stressed rulings, listed as consistent with D-14 |

Items that concern tooling only stay in `15-OWNER-REVIEW-ITEMS.md`: 1 to 3, 5, 6, 9 to 12, 14, 20, 23, 24.

## Deviations from Plan

None to the result. Points for the owner and for plan 15-14:

1. **The plan says Q2 shows `Ruled: D-{n}`.** The number is D-29 (owner chose Delivered). D-28 (no unfinished order marked) is cited, not shown as `Ruled:`.
2. **Q6 is sharper than the research.** With 4 of 5 legacy users going to the Legacy holder, all 6 transfers have the holder on both sides, so D-11's "the 6 transfers import" cannot hold as written. No staff balance changes either way. Recommended: skip with a reconciliation note. Not decided.
3. **Q3 was widened** from "discount created time" to "created time and updated stamp of any record with no legacy time" (52 discounts, 197 items, and payments, expenses and transfers have no created column). Recommendation first: order created time for items and discounts, the record's own date for the rest.
4. **Q11 to Q17 are extra to the research Q1 to Q10.** They carry the executor review items, labelled with their source.
5. **Plan trailer.** Commits end with `Claude Sonnet 5.5`, as the dispatch gave, not the plan's `Claude Opus 5.5`.
6. **TDD.** RED test commits came before each GREEN doc commit. The doc tests check structure, not wording quality: the content still needs the owner's reading at the approval gate.

## Known Stubs

None.

## Threat Flags

None. T-15-48 is held by `LegacyMappingNamesPeopleOnlyByPseudonym` and the existing privacy fact. T-15-39: P2 is a proposal marked security-sensitive and nothing was built. T-15-SC: no package added or bumped. Nothing under `src/` or `tools/`, and no ROADMAP.md, REQUIREMENTS.md, STATE.md or `_local/` file, was changed.

## Self-Check: PASSED

- `.planning/LEGACY-MAPPING.md` and `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` exist.
- Commits `019f9926`, `dd5f4ed2`, `f959a537` and `ef6c2130` are in HEAD's history.
- `git status --porcelain` was clean before this file; STATE.md and ROADMAP.md were not touched.
