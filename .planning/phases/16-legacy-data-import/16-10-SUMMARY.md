---
phase: 16-legacy-data-import
plan: 10
subsystem: legacy-data-import
tags: [import, company-expenses, money-transfer, re-runnable, stamp-seam]
requires: [16-01, 16-07]
provides:
  - ImportCompanyExpensesHandler (batched, re-runnable company expense import)
  - ICompanyExpenses.FindPresentLegacyIdsAsync
  - MoneyTransfer.Import (P4, not called)
affects: [16-20]
tech-stack:
  added: []
  patterns: [build-all-then-add batch, soft-delete-ignoring lookup, test-only active import scope]
key-files:
  created:
    - src/Csps.Application/Expenses/CompanyExpenseImport.cs
    - src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs
    - tests/Csps.Application.UnitTests/Expenses/ImportCompanyExpensesHandlerTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Expenses/ImportCompanyExpensesTests.cs
    - tests/Csps.Domain.UnitTests/Money/MoneyTransferImportTests.cs
  modified:
    - src/Csps.Application/Ports/ICompanyExpenses.cs
    - src/Csps.Infrastructure/Expenses/CompanyExpenseStore.cs
    - src/Csps.Domain/Money/MoneyTransfer.cs
    - src/Csps.Domain/Money/MoneyRules.cs
decisions:
  - "The handler checks no references (category, payer, stamp user). An unknown id fails the save and the whole batch with a DbUpdateException; a test pins this."
  - "MoneyTransfer.Import takes the two user ids, not MoneyParty values, because the balance and status that MoneyParty carries are exactly what an import skips."
metrics:
  duration: "about 25 minutes of work, with a pause for an API rate limit"
  completed: 2026-12-15
status: complete
commits: 3
plan_head_before: 90bdb149c65929669a5cb4dbb1674ff8d3379cdd
plan_head_after: e546e3c4b0c73103f033a1a4660458fad5de1390
actuals:
  tokens: 14000
  tasks: 3
  commits: 3
created: 2026-12-15T22:20:00-06:00
updated: 2026-12-15T22:20:00-06:00
---

# Phase 16 Plan 10: Company expenses import and the transfer import path Summary

*Created: 2026-12-15T22:20:00-06:00 · Updated: 2026-12-15T22:20:00-06:00*

One-liner: a batched, re-runnable company expense import keyed by legacy id that keeps each row's legacy stamps and writes no audit entry, plus a tested but uncalled `MoneyTransfer.Import` (P4).

## What was built

- **Company expense import (MIG-04, MIG-10).** `ImportCompanyExpensesHandler` takes a batch of `CompanyExpenseImport` rows. It checks for a repeated legacy id up front (400, no write). Inside one transaction it asks the store which legacy ids are already stored, builds every missing row with `CompanyExpense.Import`, then adds them all and saves once. A rule failure on any row returns that failure and adds nothing. The result is `Saved` and `Skipped` counts.
- **Re-run safety (16 D-05).** `FindPresentLegacyIdsAsync` uses EF LINQ and ignores the soft-delete filter, so a row staff deleted after the import counts as present and is never created again.
- **Stamps and audit (MIG-10, 16 D-29).** The legacy creator, updater and times go through the 16-07 stamp seam. The handler does not use the audit trail.
- **Transfer import (P4).** `MoneyTransfer.Import(fromUserId, toUserId, amount, transferDate, note, attribution, now)` keeps the "two sides differ" rule, the amount and note rules, and the attribution check. It skips the balance, active-status and future-date checks, carries the four stamp values and sets the import marker. `MoneyTransfer` now implements `IImportStamped`, the same way `CompanyExpense` does. Nothing calls it.

## Evidence

- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*ImportCompanyExpensesTests"`: total 7, failed 0.
- `dotnet test --project tests/Csps.Application.UnitTests --filter-class "*ImportCompanyExpensesHandlerTests"`: total 8, failed 0.
- `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*MoneyTransferImportTests"`: total 19, failed 0. Before the code existed this class failed to compile (`MoneyTransfer.Import` missing), which was the RED step.
- `dotnet test --project tests/Csps.Domain.UnitTests --filter-namespace "*Money*"`: total 73, failed 0 (the existing transfer tests still pass after the `CheckFields` change).
- `dotnet test --project tests/Csps.ArchitectureTests`: total 637, failed 0 (layer rules, stamp seam, release-build lists).
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-namespace "*Money*"`: total 49, failed 0.
- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors.
- Acceptance greps: `IAuditTrail` in the handler 0; handler named under `src/Csps.Server` 0; `FindPresentLegacyIdsAsync` in the port 1.
- gitleaks on each staged change: no leaks.
- Coverage was not measured with the coverage tool. Every branch of the new Application handler and the new Domain factory has a test (null, empty, repeated id, rule failure, skip, full save, failed save, each Import refusal).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical functionality] A missing sender had no refusal**
- **Found during:** Task 3
- **Issue:** `Record` always has a sender; `Import` takes a bare user id. With an empty sender and a real recipient, the sides differ, so the row would reach the database and fail on a foreign key.
- **Fix:** `Import` refuses an empty sender under `fromUserId` with a new message `MoneyRules.FromRequired` ("Choose who sent the cash."), used only by the import.
- **Files modified:** `src/Csps.Domain/Money/MoneyRules.cs` (not in the plan's file list), `MoneyTransfer.cs`
- **Commit:** e546e3c4

**2. [Rule 1 - Bug in the test setup] Analyzer CA1861 on a constant array in a unit test**
- **Found during:** Task 2, fixed in the test before commit.

### Process note

For Task 1 the integration tests were written first, but I did not run them before the code existed (the rate-limit pause came between writing and building). They passed on the first run once the code was in. Tasks 2 and 3 followed the test-first order, and Task 3's RED build failure was observed.

## For the owner

- **New wording:** "Choose who sent the cash." (`MoneyRules.FromRequired`). It is shown only if the import is ever called with an empty sender. Tell me if you want different words.
- **WR-02 / WR2-01 inheritance:** `MoneyTransfer.Import` calls `ImportedAttribution.Check`, so it inherits its known gaps (a default created time, an update time without an updater, `Guid.Empty` as updater, and an update before the creation are accepted). `ImportedAttribution` was not changed. `CompanyExpense.Import` has the same gaps.
- **WR2-02 (unknown stamp user id):** the expense import does not check references up front. It does not promise clear errors for them. An unknown stamp user, payer or category fails at save as a raw `DbUpdateException`, which rolls the whole batch back. `AStampUserThatDoesNotExistFailsTheSaveAndNothingOfTheBatchIsKept` covers the stamp-user case. The tool (the plan that wires this handler) should check references first if it wants plain-English errors.
- A concurrent second run that races on the same legacy id would also surface as a `DbUpdateException` from the unique index and roll that batch back; a re-run then skips the stored rows.

## Known Stubs

None.

## Threat Flags

None. No route, no server registration, no new trust boundary. T-16-19 holds: the server does not reference the handler, and the stamp seam refuses imported stamps outside an active scope. The integration test uses a test-only active scope class, not a server registration.

## Self-Check: PASSED

- Files exist: all nine listed in the frontmatter, plus this summary.
- Commits exist in HEAD: 712000b7 (Task 1), 0c307c83 (Task 2), e546e3c4 (Task 3).
