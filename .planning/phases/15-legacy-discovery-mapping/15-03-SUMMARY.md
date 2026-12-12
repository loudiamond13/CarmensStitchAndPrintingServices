---
phase: 15-legacy-discovery-mapping
plan: 03
subsystem: legacy-fit-check
tags: [legacy, order-number, mapping, trial-import, D-01, D-02]
requires: []
provides:
  - "DraftMapping.MapOrder numbers legacy orders ORD-{Manila year}-L{id, 4+ digits}"
  - "Test evidence that CSPS accepts the L form and lifts no per-year counter (for LEGACY-MAPPING.md)"
affects: [15-13]
tech-stack:
  added: []
  patterns: ["L-form legacy order number never parses as a CSPS number, so counters stay untouched"]
key-files:
  created: []
  modified:
    - tools/Csps.LegacyFitCheck/Mapping/DraftMapping.cs
    - tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs
    - tests/Csps.LegacyFitCheck.Tests/TrialImportTests.cs
    - tests/Csps.LegacyFitCheck.Tests/FitCheckRunnerTests.cs
key-decisions:
  - "D-01 applied as settled by the owner (15-CONTEXT, 2026-12-10); no new decision taken"
requirements-completed: [MIG-02]
status: complete
created: "2026-12-11T06:21:00-06:00"
updated: "2026-12-11T06:21:00-06:00"
duration: "9 min"
completed: "2026-12-11"
commits: 3
plan_head_before: 27be3f5fcc2651c8ab5dd1347eb71d9f255432c8
plan_head_after: 1041a1948090f6f64bd42ebba610c6a1d28d7232
actuals:
  tokens: 3500
  tasks: 2
  commits: 3
coverage:
  - deliverable: "Draft mapping builds ORD-{year}-L{id} (D-01)"
    verification:
      - kind: test
        ref: "tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs#TheNumberIsBuiltFromTheManilaYearAndTheLegacyIdAndReportedAsCannotMap"
        status: pass
    human_judgment: false
  - deliverable: "A trial import of L-form numbers succeeds and lifts no counter"
    verification:
      - kind: test
        ref: "tests/Csps.LegacyFitCheck.Tests/TrialImportTests.cs#ALegacyNumberImportsAndLiftsNoYearCounter"
        status: pass
    human_judgment: false
  - deliverable: "Year boundary, large ids and no duplicate check (D-02) are pinned"
    verification:
      - kind: test
        ref: "tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs#TheYearFollowsTheManilaDateAtTheNewYearBoundary"
        status: pass
      - kind: test
        ref: "tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs#TheLegacyNumberKeepsEveryDigitOfALargeId"
        status: pass
      - kind: test
        ref: "tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs#TwoOrdersWithTheSameNameAndDateBothMap"
        status: pass
    human_judgment: false
---

# Phase 15 Plan 03: The fit check numbers legacy orders in the owner's L form Summary

*Created: 2026-12-11T06:21:00-06:00 · Updated: 2026-12-11T06:21:00-06:00*

The fit check now numbers every legacy order `ORD-{Manila year}-L{legacy id}` (D-01), and tests prove the real CSPS schema accepts that number without lifting any per-year counter.

## Accomplishments

- `DraftMapping.MapOrder` builds `ORD-{yyyy}-L{OrderId:D4}` with the Manila year of the order date. Legacy id 42 dated 2025-12-31 20:00 UTC becomes `ORD-2026-L0042`. The `order.no-number` finding message now says the number is built from the year and the legacy id with an L before the id.
- `TrialImportTests.ALegacyNumberImportsAndLiftsNoYearCounter`: two L-form orders import into a real trial database, with no `trial.invalid` and no `trial.counter-lifted` finding. This is the evidence for LEGACY-MAPPING.md that the order-number column and import validation accept the L form and that new orders keep their own sequence.
- Edge cases pinned in `DraftMappingTests`: 15:59:59 UTC on 2025-12-31 gives year 2025 and 16:00:00 gives 2026; id 12345 keeps all digits (`ORD-2025-L12345`) and fits `OrderNumber.MaxLength` (32); two orders with the same name and date both map with different numbers and no duplicate finding (D-02).
- The two `FitCheckRunnerTests` trial queries now look the fake order up by `ORD-2025-L0002`.

## Task Commits

| Task | Commit | What |
|------|--------|------|
| 1 RED | eb6ca710 | Failing tests: mapping expectation, two trial queries, the L-form trial import test |
| 1 GREEN | d6fd34a4 | `DraftMapping.MapOrder` L form and finding message |
| 2 | 1041a194 | Boundary, large id and same-name tests |

## TDD Notes

- RED (command: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*DraftMappingTests" --filter-class "*TrialImportTests" --filter-class "*FitCheckRunnerTests"`): total 48, failed 3, succeeded 45. The three failures were `DraftMappingTests.TheNumberIsBuiltFromTheManilaYearAndTheLegacyIdAndReportedAsCannotMap` (number mismatch), `FitCheckRunnerTests.AnOrderWithEveryPartImportsThroughTrialOnlyEntries` and `FitCheckRunnerTests.KnownStaffBecomePseudonymousTrialStaffAndUnknownNamesUseTheHolder` (the trial order was not found under the L-form number). Each failed on the planned behavior, not on a build or fixture fault.
- `ALegacyNumberImportsAndLiftsNoYearCounter` passed already at RED. That is expected: it exercises `src/` (the allocator and import validation), which this plan must not change, and it takes its numbers from the test, not from the mapping. It is evidence about CSPS, not a test of new code.
- GREEN: same command, total 48, failed 0, succeeded 48.
- Task 2 tests passed at once against Task 1's code, as the plan expected. They pin behavior, so there is no separate RED for them.

## Verification

- Full suite after preflight: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests`: total 281, failed 0, succeeded 280, skipped 1. The skipped test is `FindingsTests.AFindingsFileThatIsALinkIsRefusedAndItsTargetIsLeftAlone`, which is not touched by this plan.
- No build or test warnings appeared in the output.
- `git diff --stat 27be3f5f -- src` prints nothing: nothing under `src/` changed.
- Acceptance criteria: `-L{` in DraftMapping.cs count 1; `ORD-2025-0002` in FitCheckRunnerTests.cs count 0; `"ORD-2026-0042"` in DraftMappingTests.cs count 0; `L0042` in TrialImportTests.cs count 1; each of the three Task 2 test names present once.
- Tracer gate: the Task 1 verify command passed end to end before Task 2 started.

## Deviations from Plan

None - plan executed exactly as written. The `TheYearFollowsTheManilaDateAtTheNewYearBoundary` test is a `[Theory]` with two rows instead of a single fact, which matches the plan's two boundary cases.

## Proposals for LEGACY-MAPPING.md (not changed here)

- The audit display (`AuditChangeLines.cs`) may not recognize the L form. The plan forbids changing `src/`, so this was not checked or changed; it stays a proposal for the mapping document, to be decided at approval (RESEARCH P1).

## Known Stubs

None.

## Threat Flags

None. The tests use fake ids (42, 7, 2, 12345) and neutral names only. gitleaks reported no leaks on each staged change.

## Issues Encountered

None.

## Self-Check: PASSED

- Modified files exist: DraftMapping.cs, DraftMappingTests.cs, TrialImportTests.cs, FitCheckRunnerTests.cs.
- Commits eb6ca710, d6fd34a4 and 1041a194 are ancestors of HEAD.
