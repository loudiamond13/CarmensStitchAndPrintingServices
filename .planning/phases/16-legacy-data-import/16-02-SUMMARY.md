---
phase: 16-legacy-data-import
plan: 02
subsystem: api
tags: [order-number, audit-log, legacy-holder, attribution, tdd]
created: "2026-12-15T18:22:00-06:00"
updated: "2026-12-15T18:22:00-06:00"

requires:
  - phase: 15-legacy-data-mapping
    provides: approved proposals P1 (D-46) and P5 (D-50), rulings D-35 and 16 D-30
provides:
  - OrderNumber.TryParseLegacy and OrderNumber.IsOrderNumber (display only)
  - AuditChangeLines accepts ORD-{yyyy}-L{4+ digits}
  - LegacyHolder.ImportDisplayName ("Legacy import")
  - ActorRefs.Named, the one helper that names a recorder, changer or actor
affects: [16-import-writer, 16-import-summary-audit-entry, admin order and expense and audit views]

actuals:
  tokens: 8600
  tasks: 3
  commits: 6
plan_head_before: e1e480c4fd00a25fbac8d1ce561d276f977c8a3d
plan_head_after: cb0eabe6d1509633b93bdbda7ea201f2b18234aa

tech-stack:
  added: []
  patterns:
    - "One internal helper (ActorRefs.Named) decides the display name of a recorder, changer or actor; money fields keep their inline refs"

key-files:
  created:
    - src/Csps.Infrastructure/Identity/ActorRefs.cs
    - tests/Csps.Infrastructure.IntegrationTests/Identity/LegacyImportLabelTests.cs
  modified:
    - src/Csps.Domain/Orders/OrderNumber.cs
    - src/Csps.Domain/Identity/LegacyHolder.cs
    - src/Csps.Application/Audit/AuditChangeLines.cs
    - src/Csps.Infrastructure/Orders/OrderReader.cs
    - src/Csps.Infrastructure/Expenses/CompanyExpenseReader.cs
    - src/Csps.Infrastructure/Auditing/AuditLogReader.cs
    - tests/Csps.Domain.UnitTests/Orders/OrderNumberTests.cs
    - tests/Csps.Domain.UnitTests/Identity/LegacyHolderTests.cs
    - tests/Csps.Application.UnitTests/Audit/AuditChangeLinesTests.cs
    - tests/Csps.Server.IntegrationTests/Users/LegacyHolderHiddenTests.cs

key-decisions:
  - "The holder only reads Legacy import when its user row is joined (names not null); a missing row still gives null, as before"
  - "The holder is never marked former staff in an ActorRef from the helper"
  - "In the audit reader only the entry actor uses the helper; the person an entry is about and the people named in the detail keep Legacy / unassigned"

requirements-completed: [MIG-04, MIG-10]

coverage:
  - id: D1
    description: "An audit entry about a legacy order (ORD-yyyy-L0000) keeps its order number; delete, restore and permanent-delete entries are no longer dropped"
    requirement: MIG-04
    verification:
      - kind: unit
        ref: "tests/Csps.Application.UnitTests/Audit/AuditChangeLinesTests.cs#ADeletedRestoredOrPermanentlyDeletedLegacyOrderIsNotDropped"
        status: pass
      - kind: integration
        ref: "tests/Csps.Infrastructure.IntegrationTests/Identity/LegacyImportLabelTests.cs#AnAuditEntryByTheHolderListsItsActorAsLegacyImportAndKeepsALegacyOrderNumber"
        status: pass
    human_judgment: false
  - id: D2
    description: "The counter path still refuses every L number"
    requirement: MIG-04
    verification:
      - kind: unit
        ref: "tests/Csps.Domain.UnitTests/Orders/OrderNumberTests.cs#TheCounterParserRefusesEveryLegacyNumber"
        status: pass
    human_judgment: false
  - id: D3
    description: "The holder reads Legacy import as recorder, last changer, status changer and audit actor, and Legacy / unassigned on Received by and Paid by"
    requirement: MIG-10
    verification:
      - kind: integration
        ref: "tests/Csps.Infrastructure.IntegrationTests/Identity/LegacyImportLabelTests.cs"
        status: pass
    human_judgment: false

duration: 38min
completed: 2026-12-15
status: complete
---

# Phase 16 Plan 02: Legacy order numbers and the "Legacy import" name show correctly Summary

**The audit view now keeps legacy order numbers (`ORD-2025-L0007`), and the hidden Legacy holder reads "Legacy import" as recorder, last changer, status changer and audit actor, while money fields keep "Legacy / unassigned".**

## Performance

- **Duration:** about 38 min
- **Started:** 2026-12-15T17:44:00-06:00
- **Completed:** 2026-12-15T18:22:00-06:00
- **Tasks:** 3 (1 tracer, 2 auto, all TDD)
- **Files modified:** 12 (2 created, 10 modified)

## Accomplishments

- `OrderNumber.TryParseLegacy` reads `ORD-{4 digits}-L{4+ ASCII digits}` with the same strictness as `TryParse` (uppercase L, year and id at least 1). `IsOrderNumber` accepts either form. `TryParse` is unchanged, so the allocator, `OrderImportChecks` and `OrdersSeedStep` still never read an L number as a counter value.
- `AuditChangeLines` uses `IsOrderNumber` in both reads (order child entries and the order snapshot), so created, deleted, restored and permanently deleted entries of a legacy order keep their number and snapshot (P1, 15 D-46).
- `LegacyHolder.ImportDisplayName = "Legacy import"` and `ActorRefs.Named` (internal). `OrderReader` (header, items, discounts, payments, refunds, expenses recorder and last changer, plus the status change actor: 13 call sites), `CompanyExpenseReader` (detail recorder and changer, list recorder: 3) and `AuditLogReader` (entry actor: 1) use it (P5, 15 D-50, 15 D-35, 16 D-30).
- Left alone on purpose: Received by, Paid by, Refunded by, Deleted by, the public consent person and every picker or money reader.

## TDD Gate Compliance

Three RED, GREEN pairs, each RED commit before its GREEN commit.

- **RED 1** `535871af`: 5 Domain facts failed (3 `TryParseLegacy` cases, 2 `IsOrderNumber` L cases) and 4 Application facts failed (created plus 3 snapshot actions). Failures were on the planned assertions: the `TryParseLegacy` stub returned false and the audit parse returned no number or snapshot. Semantic assessment: the target tests ran and failed for the intended reason. The stubs were committed with the RED so the commit compiles.
- **GREEN 1** `012b74b4`: Domain 52/52, Application whole project 3555/3555.
- **RED 2** `e6c75619`: `ActorRefs` holder and staff facts and the `LegacyHolderTests` constant fact failed on the stub (null, and an empty constant). Semantic assessment: intended assertions.
- **GREEN 2** `6323980c`: 3/3 `LegacyImportLabelTests` helper facts, 3/3 `LegacyHolderTests`.
- **RED 3** `16417d48`: 3 reader facts failed (order, company expense, audit entry) with "Legacy / unassigned" where "Legacy import" was expected; the staff and money guard facts passed.
- **GREEN 3** `cb0eabe6`: 7/7 `LegacyImportLabelTests`.
- The RED evidence classifier (`tdd-red-evidence`) was not run: the project's MTP console output is not one of its supported report formats, so the RED assessment above is manual from the real runs. No REFACTOR commit was needed.

## Task Commits

1. **Task 1 (tracer): audit entry about a legacy order keeps its number** - `535871af` (test), `012b74b4` (feat)
2. **Task 2: one helper names the recorder, changer and actor; holder reads "Legacy import"** - `e6c75619` (test), `6323980c` (feat)
3. **Task 3: readers use the helper for attribution only** - `16417d48` (test), `cb0eabe6` (feat)

Tracer gate: auto-style verify re-run end to end (both Task 1 test classes green) before expanding.

## Verification (evidence)

- `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderNumberTests"`: 52 total, 0 failed.
- `dotnet test --project tests/Csps.Application.UnitTests --filter-class "*AuditChangeLinesTests"`: 77 total, 0 failed. Whole Application project: 3555 total, 0 failed.
- `dotnet test --project tests/Csps.Domain.UnitTests` (whole): 2270 total, 0 failed.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*LegacyImportLabelTests"`: 7 total, 0 failed. Whole Infrastructure integration project: 1374 total, 1373 passed, 0 failed.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*LegacyHolderHiddenTests" --filter-class "*OrderAttributionTests" --filter-class "*CompanyExpenseAttributionTests"`: 25 total; the one failure was the old audit actor assertion (see Deviation 1), now fixed. Namespaces `Audit`, `Orders`, `CompanyExpenses`, `Users` of the Server project: 771 total, 770 passed, 1 timing failure (see Issues).
- `dotnet build Csps.slnx -warnaserror`: 0 Warning(s), 0 Error(s).
- Acceptance criteria (all PASS): `OrderNumber.TryParse(` in AuditChangeLines = 0; `OrderNumber.IsOrderNumber(` = 2; `OrderNumber.TryParse(` in OrderNumberAllocator = 1; `ImportDisplayName = "Legacy import"` = 1; ActorRefs.cs present; `ActorRefs.` in OrderReader = 13, CompanyExpenseReader = 3, AuditLogReader = 1; the Paid by guard grep in CompanyExpenseReader = 3.
- Coverage was not measured in this run. Every new branch of `TryParseLegacy` and `IsOrderNumber` has a test case (null, wrong prefix, wrong year width, short id, lowercase L, non-digit, non-ASCII digit, zero year, zero id, overflow, new form).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] An existing test pinned the old audit actor name**
- **Found during:** Task 3 verify (`LegacyHolderHiddenTests`)
- **Issue:** `AnAuditEntryThatNamesTheHolderStillShowsLegacySlashUnassignedAndNotFormerStaff` expected the holder as the audit actor (`doneBy`) to read "Legacy / unassigned". 16 D-30 and this plan say the actor must read "Legacy import".
- **Fix:** Renamed the test and changed only the `doneBy` name assertion to `LegacyHolder.ImportDisplayName`. The `doneTo` assertion (the entry is about the holder) still expects "Legacy / unassigned". This file is outside the plan's `files_modified`, but the change follows directly from the planned behavior.
- **Files modified:** `tests/Csps.Server.IntegrationTests/Users/LegacyHolderHiddenTests.cs`
- **Commit:** `cb0eabe6`

**Total deviations:** 1 auto-fixed (test expectation updated to the ruled behavior). **Impact:** none beyond the one file.

Other notes (not deviations): the RED commits include small compile stubs (`TryParseLegacy` returning false, `ActorRefs.Named` returning null, an empty constant) so the test projects build and fail on assertions. The commit trailer is `Co-Authored-By: Claude Sonnet 5.5` (the model that ran), not the Opus line quoted in the plan.

## Issues Encountered

- `OrderListTimingTests.TheListAnswersUnder300MsAtP95OnFiveYearsOfOrders` failed once in the large Server run (customer-name search p95 578 ms against 300 ms). It does not touch any file in this plan (it reads `OrderListStore`). Re-run alone it passed (1 total, 0 failed). Recorded as a load flake: other agents were running tests on the same machine during the long run.

## Deferred Items

- Other readers still show "Legacy / unassigned" for a holder recorder or changer, because they sit outside this plan's files: `OrderListStore` (order list recorded by and last changed by, lines 83 and 85), `ExpenseCategoryStore` (lines 95 and 97) and `QuoteRequestReader`. Orders imported later will read "Legacy / unassigned" in the order list view but "Legacy import" in the order detail. The owner or a later plan should decide whether the list view should use `ActorRefs.Named` too (one-line change per site, same helper). Not decided here.

## Known Stubs

None.

## Threat Flags

None. T-16-04 (spoofing of the name) is mitigated and tested both ways: only `LegacyHolder.Id` gets "Legacy import", a staff id always gets its own name. T-16-05 is mitigated by the strict parse, and `TryParse` is tested to refuse L forms. T-16-SC: no package added or bumped.

## Self-Check: PASSED

- Created files exist: `src/Csps.Infrastructure/Identity/ActorRefs.cs`, `tests/Csps.Infrastructure.IntegrationTests/Identity/LegacyImportLabelTests.cs`.
- Commits found in history: `535871af`, `012b74b4`, `e6c75619`, `6323980c`, `16417d48`, `cb0eabe6`.
- `git status` clean apart from this SUMMARY; STATE.md and ROADMAP.md untouched (the orchestrator owns them).
