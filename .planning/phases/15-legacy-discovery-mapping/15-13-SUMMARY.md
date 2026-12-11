---
phase: 15-legacy-discovery-mapping
plan: 13
subsystem: legacy-discovery-docs
tags: [markdown, mapping, doc-tests, privacy, MIG-02]
created: "2026-12-11T12:33:00-06:00"
updated: "2026-12-11T12:33:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-03 the L-form order number evidence, plan 15-12 LEGACY-SCHEMA.md"
provides:
  - ".planning/LEGACY-MAPPING.md: all 17 legacy tables mapped, every column to a CSPS target or `Not migrated: <reason>`, plus the order number, date and total rules and an Approval section that waits for the owner"
  - "LegacyMappingDocCoverageTests: a test that fails when any modeled column is missing from the map"
  - "LegacyDocsTests: four mapping facts (timestamp, no private detail, waiting for approval, every Orders column)"
affects: [15-14, 15-19]

plan_head_before: 087406bc9bbe86ed78d53cc5df765e63caadfbf8
plan_head_after: 4d9132f82bf7a23ba6ddc606d0ed55e86a8fc058
actuals:
  tokens: 8000
  tasks: 2
  commits: 4

key-files:
  created:
    - .planning/LEGACY-MAPPING.md
    - tests/Csps.LegacyFitCheck.Tests/LegacyMappingDocCoverageTests.cs
  modified:
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs

key-decisions:
  - "No owner decision taken. Every rule cites an earlier D-number; every gap is written as a proposal or question with options, recommended first"
  - "The 152 versus 155 payments gap is explained from the tool's own code (152 is the count of payments not marked deleted) and written as a confirm-or-change question, not decided"

requirements-completed: [MIG-02]

duration: 25min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 13: LEGACY-MAPPING.md maps every legacy table and column Summary

**Status: COMPLETE. `.planning/LEGACY-MAPPING.md` maps all 17 legacy tables and every column, holds the order number, date and total rules, and ends with an Approval section that says "Waiting for the owner." Tests keep it timestamped, private and complete. Plan 15-19 adds the review-based sections.**

*Created: 2026-12-11T12:33:00-06:00 · Updated: 2026-12-11T12:33:00-06:00*

## What was built

- **Task 1 (tracer).** The map exists with `## How to read this map`, `## Scope and gate`, `## Orders` (15 columns), `## Value rules` (`### Order numbers`, `### Dates`, `### Totals`) and `## Approval`. The Order numbers rule cites D-01, the plan 15-03 test evidence (the 32-character column and import accept `ORD-{year}-L{id}`, no per-year counter moves), D-02 (no duplicate check) and writes the audit display gap as proposal P1 with three options. Dates cite D-05 and Totals cite D-06.
- **Task 2.** The other 16 tables, in the order LEGACY-SCHEMA.md lists them. 61 `Not migrated:` rows (empty Identity tables, credentials per D-09, OrderImages per D-17, `__EFMigrationsHistory`, stamps and derived columns). Targets name CSPS entities and columns from the configurations (`OrderPayments.ReceivedByUserId`, `OrderDiscounts.Value`, `MoneyTransfers.FromUserId`, and so on). MoneyTransfers map per D-11, people columns per D-07 and D-10.

## Task commits

| Task | Commit | What |
|---|---|---|
| 1 RED | `12f7f7c9` | Four `LegacyDocsTests` facts for the mapping doc |
| 1 GREEN | `24655ee6` | Map with Orders, order rules and Approval |
| 2 RED | `6e207732` | `LegacyMappingDocCoverageTests` |
| 2 GREEN | `4d9132f8` | The other 16 tables |

The SUMMARY commit follows these four and is not in the measured count.

## Evidence (after preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes)

- RED, Task 1 (`*LegacyDocsTests`): total 9, failed 4, succeeded 5. The four failures were `.planning/LEGACY-MAPPING.md is missing.`
- GREEN, Task 1: total 9, failed 0, succeeded 9.
- RED, Task 2 (`CSPS_TEST_SQL=localdb`, `*LegacyMappingDocCoverageTests`): total 1, failed 1, `LEGACY-MAPPING.md has no '## AspNetRoleClaims' section with a table.`
- GREEN, Task 2: total 1, failed 0, succeeded 1. `*LegacyDocsTests`: total 9, failed 0, succeeded 9.
- Hand check: with the `PublicId` row removed from OrderImages, the coverage test failed with `LEGACY-MAPPING.md does not map the column OrderImages.PublicId.` The row was restored (byte-compared) before the commit.
- `dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests`: total 615, failed 0, succeeded 615, skipped 0.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests`: total 542, failed 0, succeeded 540, skipped 2 (the same 2 skipped before).
- Acceptance: `grep -c '^## '` prints 21 (needs 21 or more); `grep -c 'Not migrated:'` prints 61 (needs 5 or more); `git diff --stat -- .planning/ROADMAP.md .planning/REQUIREMENTS.md src tools` prints nothing.
- gitleaks on each staged change: no leaks. I also read the map for connection text, emails, local user paths, machine names, amounts and real names: none. No em dash, en dash or peso sign.

## Owner review items

1. **The 152 versus 155 payments gap (the open item from 15-12), explained, not decided.** The Payments table has no method column, so all 155 payments lack a method. The schema record's 152 is `payments.CountAsync(row => row.IsDeleted != true)` in `tools/Csps.LegacyFitCheck/Discovery/Anomalies.cs`: 155 minus the 3 deleted. So 152 is the number of payments that will import. The map reads D-15 that way and asks the owner to confirm. Options, recommended first: (1) confirm, Cash applies to the 152 that import and the 3 deleted are not imported as payments; (2) import the 3 deleted as Cash too, which makes the paid total differ from the legacy one and stops the import under D-06 (not recommended). It sits in the Payments section of the map; plan 15-19 should carry it into `## Open questions for the owner`.
2. **Deleted payment notes: D-18 versus the research proposal.** D-18 says the deleted payment's DeletedBy "goes into that payment's note". CSPS payments have no soft delete and the legacy paid total leaves deleted payments out, so a deleted payment cannot import as a payment without breaking the D-06 comparison. The map puts the note on the order (proposal P9). Plan 15-19 should list this as a question.
3. **Status-changed time needs a derived rule.** D-05 says "completion, else last update", but the legacy Orders table has neither column (research Pitfall 1). The map proposes the latest date on the order's own parts, never earlier than the order date (89 of 91 orders have a later part), with two other options. Not decided. Plan 15-19 should carry it into the open questions.
4. **Discount created time.** All 52 discounts have no date. The map asks: use the order's created time (recommended) or the import time (the MIG-10 wording).
5. **Tie offset size.** D-05 says "a small per-row offset". The map leaves the size to Phase 16. There are 0 tie groups in this copy.
6. **Done flag on items.** The CONTEXT summary of D-38 reads "items ... dropped", while the 07.1 draft mapping drops only the flag. The map follows the draft mapping, so the 2 items import and the flag is lost. Written as a "to confirm" note under OrderItems.
7. **Unused second OrderTypes row.** The map proposes leaving it out (no order or item uses it), with an import-it option. Written as a short question under OrderTypes.
8. **P6 targets.** `CompanyExpenses.LegacyId` and `MoneyTransfers.LegacyId` appear as targets marked "proposal P6, not yet approved". They are a schema change, so they need the owner's approval; nothing was built.
9. **Money transfer holder rule is held for the private review.** If two different legacy people resolve to the Legacy holder, CSPS refuses the transfer (`CK_MoneyTransfers_FromTo_Different`). The map says the rule is written after the private review (plan 15-19).
10. **Plan text says `Claude Opus 5.5` in its commit trailer rule.** I used the trailer the dispatch gave (`Claude Sonnet 5.5`).
11. **Plan 15-19 headings the map points to.** The map says "See Who and when columns", "People", "Order status and unfinished orders" and "Deleted records" by name. Plan 15-19 must create those subsections under `## Value rules` with those names, and `## Proposals` with P1 and P4 to P9 as referred to here.

## Deviations from Plan

None. The plan ran as written. Two small points, neither a deviation from the plan's result:

- The coverage test also fails when the map has a row for a column the model does not have, and when a column is mapped twice. That is stricter than the plan asked and keeps typos out.
- The plan lists `## Orders` first among the tables in Task 1 and the other 16 "in the order LEGACY-SCHEMA.md lists them". I placed `## Orders` in its schema position (14th) in the final file.

## Known Stubs

None. The map is complete for its scope. Sections planned for plan 15-19 are not stubs and are not in the file yet.

## Threat Flags

None. T-15-37 is held by `LegacyMappingHoldsNoPrivateDetail`: the doc names tables, columns and counts only, reads no `_local/` file, and uses "Legacy staff N" for people. T-15-38 is held by `EveryModeledColumnHasATargetOrAReasonInTheMap`. T-15-SC: no package was added or bumped. Nothing under `src/` or `tools/`, and no ROADMAP.md, REQUIREMENTS.md, STATE.md or `_local/` file, was changed.

## What the next run needs

Plan 15-19 adds the sections marked + in the plan (order status, lists, people, money on hand and transfers, who and when columns, deleted records, images, MIG-09, MIG-10, proposals P1 to P10, open questions, rulings real data stresses and proposed wording) after the owner's private review (plan 15-11). Items 1 to 9 above are inputs for its open questions and proposals.

## Self-Check: PASSED

- `.planning/LEGACY-MAPPING.md`, `tests/Csps.LegacyFitCheck.Tests/LegacyMappingDocCoverageTests.cs` and `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` exist.
- Commits `12f7f7c9`, `24655ee6`, `6e207732` and `4d9132f8` are in HEAD's history.
- `git status --porcelain -- _local` prints nothing. STATE.md and ROADMAP.md were not touched.
