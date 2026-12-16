---
phase: 16-legacy-data-import
plan: 08
subsystem: domain
tags: [legacy-import, orders, attribution, domain]
created: "2026-12-15T19:35:00-06:00"
updated: "2026-12-15T19:35:00-06:00"

requires:
  - phase: 16-legacy-data-import
    provides: ImportedAttribution and IImportStamped (plan 16-01)
provides:
  - OrderImportSnapshot stamp properties for the order and for each item, discount, payment, refund and order expense
  - Order.Import applies the stamps by position and marks every stamped record
  - OrderImportChecks refuses mismatched or invalid stamp lists before anything is built
affects: [16-07 stamp seam, 16-12 stamp review, later order import mapping plans, the import tool]

actuals:
  tokens: 6500
  tasks: 2
  commits: 4
plan_head_before: 6e809ab3b67aae8272e302d22c351abd84fd1fb3
plan_head_after: a5bf9261a9b82c3ec42886cf470d82f528785197
commits: 4

tech-stack:
  added: []
  patterns:
    - "Import marker is a private field behind an expression-bodied getter, so EF maps no column for it"
    - "One ApplyImportStamps pass in Order after the children are built, by list position"

key-files:
  created:
    - tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs
  modified:
    - src/Csps.Domain/Orders/OrderImportSnapshot.cs
    - src/Csps.Domain/Orders/OrderImportChecks.cs
    - src/Csps.Domain/Orders/Order.cs
    - src/Csps.Domain/Orders/OrderItem.cs
    - src/Csps.Domain/Orders/OrderDiscount.cs
    - src/Csps.Domain/Orders/OrderPayment.cs
    - src/Csps.Domain/Orders/OrderRefund.cs
    - src/Csps.Domain/Orders/OrderExpense.cs

key-decisions:
  - "Stamp errors name their list and position (itemAttributions[1].createdById, attribution.updatedAtUtc), the way refund errors already do"
  - "Order and child stamps are applied in one private pass after the children are built, so Import keeps its shape"
  - "Entities hold ApplyImportStamp as internal; no create, edit or child-add path calls it"

requirements-completed: [MIG-09, MIG-10]

coverage:
  - id: D1
    description: "An imported order, item and payment each hold their own creator, created time, updater and updated time, marked import-stamped, with milliseconds kept and offset zero"
    requirement: MIG-10
    verification:
      - kind: unit
        ref: "tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "Payment amount, date, method, receiver and order link come through unchanged when a stamp is added"
    requirement: MIG-09
    verification:
      - kind: unit
        ref: "tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "Discounts, refunds and order expenses carry their stamps by position; mismatched lists, part stamps without an order stamp and invalid stamps are refused"
    requirement: MIG-10
    verification:
      - kind: unit
        ref: "tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-15
status: complete
---

# Phase 16 Plan 08: Imported orders and their parts carry their legacy stamps Summary

*Created: 2026-12-15T19:35:00-06:00 · Updated: 2026-12-15T19:35:00-06:00*

**The order import snapshot now carries the legacy creator and times for the order and for every item, discount, payment, refund and order expense, and Order.Import applies them by position and marks each record as import-stamped.**

## Accomplishments

- `OrderImportSnapshot` gains six init-only properties, all empty or null by default: `Attribution` plus `ItemAttributions`, `DiscountAttributions`, `PaymentAttributions`, `RefundAttributions` and `ExpenseAttributions`. Callers that import without stamps never name the type.
- `Order`, `OrderItem`, `OrderDiscount`, `OrderPayment`, `OrderRefund` and `OrderExpense` implement `IImportStamped` and have an `internal ApplyImportStamp`. It sets the four values with `ToUniversalTime()` (milliseconds kept, offset zero) and the marker.
- `Order.Import` calls one private `ApplyImportStamps` pass after the children are built. With no `Attribution` it does nothing, so an unstamped import is as before: no marker, nothing set.
- `OrderImportChecks.Check` refuses, before any entity is built: a stamp list whose length differs from its part list (shorter, longer or empty), part stamps when the order has no stamp, and any stamp that fails `ImportedAttribution.Check` (reported as for example `itemAttributions[1].createdById`). An order with no parts of a kind needs no stamps for it.
- MIG-09: payment amount, date, method, receiver and order link are identical with and without a stamp (tested against the unstamped import and against fixed values).
- No schema change. The marker is a private field behind a read-only getter. `MigrationScriptTests` (including "no pending model changes") passes, which shows EF maps nothing new.

## Task Commits

1. **Task 1 RED:** `896c7ee4` test(16-08): add failing tests for imported order and part stamps
2. **Task 1 GREEN (tracer):** `56a44201` feat(16-08): imported orders, items and payments carry their legacy stamps
3. **Task 2 RED:** `1349ee27` test(16-08): add failing tests for all child stamps and the list checks
4. **Task 2 GREEN:** `a5bf9261` feat(16-08): every order part carries its legacy stamp and bad stamp lists are refused

## TDD Gate Compliance

- **RED (both tasks):** the new tests failed to build, for example `CS0117 'OrderImportSnapshot' does not contain a definition for 'Attribution'` and `CS0311 ... no implicit reference conversion from 'Order' to 'IImportStamped'`. The plan's own RED is the missing API, as in plan 16-01. Strictly, a generic classifier would label a build failure `INVALID_RED`; `gsd_run check tdd-red-evidence` was not run because it has no adapter for xUnit v3 MTP output. The failures are the planned missing API, not a fixture or syntax fault.
- **GREEN, Task 1:** 27 of 27 (`OrderImportAttributionTests` plus `OrderImportTests`). One failure on the way was my own test building a snapshot with a payment and no payment stamp. I fixed the test, not the code.
- **GREEN, Task 2:** 37 of 37, then 38 of 38 after one more fact (see Coverage).
- No REFACTOR commit.
- Tracer gate: the tracer's verify command was re-run end to end (27 of 27 passing) before Task 2 started.

## Evidence

- `dotnet build Csps.slnx -tl:off -warnaserror`: Build succeeded, 0 Warning(s), 0 Error(s).
- `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderImportAttributionTests" --filter-class "*OrderImportTests"`: total 38, failed 0, succeeded 38.
- `powershell tools/scripts/Invoke-CoverageGate.ps1`: Domain line 100% (4883/4883), branch 100% (2076/2076), PASS. Domain unit tests in that run: 2318 passed. Application: line 97.6%, PASS (3555 passed).
- `dotnet test --project tests/Csps.ArchitectureTests --no-build`: 626 passed, 0 failed.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*MigrationScriptTests"`: 6 passed, 0 failed (3m 52s).
- Acceptance greps: `ImportedAttribution` in `OrderImportSnapshot.cs` is at least 1; `ApplyImportStamp` in `Order.cs` is at least 1; the three attribution names in `OrderImportChecks.cs` are at least 3; `IImportStamped` in `OrderExpense.cs` is at least 1.
- gitleaks (pre-commit hook): no leaks found on all four commits. Test values are made up (example.com address, random GUIDs, no local paths or names).

## Deviations from Plan

- **Coverage gap closed:** the first coverage run showed one uncovered branch (`Order.ApplyImportStamp`, an order stamp with no updater). I added `AnOrderNeverUpdatedKeepsNoUpdaterAndNoUpdateTime`, then Domain returned to 100% line and branch. Part of the planned 100% target, not a scope change.
- **Commit trailer:** the plan text says "Claude Opus 5.5". The running model is Sonnet 5.5, so commits carry `Co-Authored-By: Claude Sonnet 5.5`, as the dispatch asked.
- **Test file uses LF:** git warns it will convert to CRLF on touch, like the other test files. No effect.
- **Release-build exclude lists:** not needed. The new test file names no Debug-only Testing type.

None of these changed scope, behavior or security posture.

## For the owner: does Order.Import inherit the ImportedAttribution gaps (review item WR-02)?

Yes, all three. Every stamp (the order's and each part's) goes through `ImportedAttribution.Check`, and that check only refuses an empty creator and an updater with no update time. So Order.Import lets these through, for the order and for every item, discount, payment, refund and order expense:

1. **A default created time (year 0001).** If the import tool forgets to set `CreatedAtUtc`, the record is saved as created in year 1 and nobody is told. The saved date would be wrong, and a record could sort before everything else.
2. **An update time with no updater.** `UpdatedById` null and `UpdatedAtUtc` set is accepted. The record then shows "edited at that time by System". That may be legitimate for legacy rows with no named editor, so it is a choice for you, not an obvious bug.
3. **An updater id of Guid.Empty.** Accepted and stored as the updater. No user has that id, so the screen would show an unknown or missing person.

Two related things the plan did not ask for and that I did not add: a part's created time is not checked against the order's created time, and an update time earlier than the created time is not refused. I did not change `ImportedAttribution` (outside this plan's files; tightening it is your decision). Where the rule goes (inside `ImportedAttribution.Check`, so every import factory gets it, or only in the order checks) is also yours to decide.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or file access.

- T-16-14: the stamp properties are init-only on the snapshot; `ApplyImportStamp` is `internal` and only `Order.Import` calls it (via `ApplyImportStamps`); no create, edit or child-add path touches it. The save-side refusal is plan 16-07's work.
- T-16-15: count mismatches and part stamps without an order stamp are refused before any entity is built (tested for all five part kinds).
- T-16-SC: no package added or bumped.

## Self-Check: PASSED

- FOUND: tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs and the eight modified Domain files.
- FOUND commits: 896c7ee4, 56a44201, 1349ee27, a5bf9261 (all ancestors of HEAD).
