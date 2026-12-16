---
phase: 16-legacy-data-import
plan: 24
subsystem: legacy-import
tags: [legacy, import, stamps, validation, d-45, d-48, d-49, p2-01, p2-02]
requires: ["16-10", "16-13"]
provides:
  - ImportedAttribution with four tighter stamp rules and the unknown-person message
  - ImportOrderHandler stamp person lookups before the number lock
  - ImportCompanyExpensesHandler up-front category, payer and stamp person checks, every bad row in one 400
  - CspsUnitOfWork clears the tracker after every failed save
affects: [16-25, 16-15, 16-16, 16-21, 16-22]
tech-stack:
  added: []
  patterns: [one lookup per distinct id, one 400 with every bad row on its own path, failed save leaves the context empty]
key-files:
  created: []
  modified:
    - src/Csps.Domain/Common/ImportedAttribution.cs
    - src/Csps.Application/Orders/ImportOrderHandler.cs
    - src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs
    - src/Csps.Infrastructure/Persistence/CspsUnitOfWork.cs
    - tests/Csps.Domain.UnitTests/Orders/OrderImportAttributionTests.cs
    - tests/Csps.Domain.UnitTests/Expenses/CompanyExpenseImportTests.cs
    - tests/Csps.Domain.UnitTests/Money/MoneyTransferImportTests.cs
    - tests/Csps.Application.UnitTests/Orders/ImportOrderHandlerTests.cs
    - tests/Csps.Application.UnitTests/Expenses/ImportCompanyExpensesHandlerTests.cs
    - tests/Csps.Server.IntegrationTests/Orders/ImportOrderEndToEndTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Expenses/ImportCompanyExpensesTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/CspsUnitOfWorkTests.cs
key-decisions:
  - "A stamp creator or updater only has to have a user row; a person who left passes even under OrderImportRules.Strict, and the Legacy holder is never looked up (plan discretion, per D-45 P2-02)"
  - "Expense ids are looked up only for rows that passed the domain rules, so a row with a rule failure reports the rule first and its ids on the next run"
  - "ImportOrderEndToEndTests is Debug only (#if DEBUG around the whole file) because the Testing host cannot start in a Release build"
requirements-completed: [SEC-08, MIG-04, MIG-10]
duration: 47 min
completed: 2026-12-16
status: complete
commits: 2
plan_head_before: 54b86783dd5c4bbc6c75e8b08dea8abe4e77102d
plan_head_after: fdf75a92bcf753eef8daeed8976a248fed6c1b46
actuals:
  tokens: 11000
  tasks: 2
  commits: 2
---

# Phase 16 Plan 24: Owner-ruled server-side fixes, part 1: tighter import stamps and up-front id checks Summary

*Created: 2026-12-16T07:58:02-06:00 · Updated: 2026-12-16T07:58:02-06:00*

A bad import stamp or an unknown id now stops an order or expense import with one plain 400 that names the row. Nothing is saved first, and nothing surfaces as a raw database error.

`actuals.tokens` is chars/4 over the changed lines of the two commits. `commits` counts the two task commits; the SUMMARY commit that follows is not included.

## What was built

- **Task 1 (tracer): stamps and orders.** `ImportedAttribution.Check` now also refuses a default created time (`createdAtUtc`), an update time with no updater or an all-zero updater (`updatedById`), and an update earlier than the creation (`updatedAtUtc`). An update at the same instant as the creation is accepted. The check order is creator, created time, updater and time pairing, all-zero updater, time order. The facts cover the order, all five part kinds, `CompanyExpense.Import` and `MoneyTransfer.Import`. `ImportOrderHandler` gathers the order stamp and every part stamp, and adds `PersonNotFound` on the stamp path (`attribution.createdById`, `itemAttributions[1].updatedById`, and so on) in the same single 400 as the other reference failures. It shares the `known` dictionary, so each distinct id is looked up once across people and stamps.
- **Task 2: expenses.** `ImportCompanyExpensesHandler` takes `IExpenseCategories` and `IStaffDirectory`. It builds every row to save, collects each rule failure under `[{index}].{field}` with the "Legacy expense {id}: " prefix, then looks up each distinct category, payer and stamp person once and adds the failures. One `ExpenseErrors.ValidationCode` 400 comes back before any row is added. A null row is a 400 on `[{index}]`. `CspsUnitOfWork` now empties the change tracker on every failed save, including an untranslated `DbUpdateException`.

## The six new messages (owner-approved as written, 16 D-49)

| Const | Text |
|-------|------|
| `ImportedAttribution.CreatedAtRequired` | An imported record needs the time it was created. |
| `ImportedAttribution.UpdaterRequired` | An imported update needs the person who made it. |
| `ImportedAttribution.UpdateBeforeCreation` | An imported update can't be earlier than the record's creation. |
| `ImportedAttribution.PersonNotFound` | This person has no CSPS account. |
| expense row prefix (private const in `ImportCompanyExpensesHandler`) | Legacy expense {legacyId}:  (before each message of that row) |
| expense empty row (private const) | This row is empty. |

"Choose a category." and "Choose who paid." are reused as they are. A fact pins the four `ImportedAttribution` texts and the field names. No other new staff-visible wording was added.

## Review item outcomes

| Item | Outcome |
|------|---------|
| P2-01 | Fixed (Task 1). |
| P2-02 | Fixed for orders (Task 1) and expenses (Task 2). |
| WR3-01 | Fixed: every bad row reported together, key `[{index}].{field}`, message prefixed with the legacy id. |
| WR3-02 | Fixed (option 1 of the review): the tracker is cleared on every failed save. A fact in `CspsUnitOfWorkTests` was red before the change and is green now. |
| IN3-04 | Fixed (test): a staff-made expense with no legacy id changes neither count and stays unchanged; a refused batch followed by a good batch in one scope saves only the good batch. |
| IN3-05 | Fixed: a null row is a 400 on `[{index}]`. |
| WR5-04 | Fixed differently from the plan text, see Deviations 1. |

## Deviations from Plan

**1. [Rule 3 - Blocking] The Release run of `ImportOrderEndToEndTests` cannot pass by registering the handler alone**
- **Found during:** Task 1, the first Release run (7 of 7 failed).
- **Issue:** the cause is not the missing handler registration. `CspsApiFactory` runs every Server host in the Testing environment, and a Release host throws at start ("The Testing environment needs a Debug build: the email sink is not in Release builds (QUAL-05)"). `OrderLockTests`, an unrelated class, fails the same way in Release (7 of 7), so no host-based Server integration class can run in Release. The plan's check "the Release run reports the same passed count as the Debug run" cannot be met.
- **Fix:** the rig now does `TryAddScoped<ImportOrderHandler>()` in its own `ConfigureTestServices` (as planned, so the class no longer depends on the Debug-only registration), and the whole file sits inside `#if DEBUG`, like the other Testing-host test code. The `ReleaseBuildTests` guard stays green because it lists only files that name Testing-only types, and the Release code of this file is now empty. I did not add a `Compile Remove` entry: that would fail the same guard, whose list must match exactly.
- **Result:** the Release build compiles with 0 warnings. A Release run with `--filter-class "*ImportOrderEndToEndTests"` now finds no tests (exit code 8, "Zero tests ran"). The Debug run passes 7 of 7.
- **Files:** `tests/Csps.Server.IntegrationTests/Orders/ImportOrderEndToEndTests.cs`. **Commit:** dde98325.

**2. [Plan check not met literally] `ChangeTracker.Clear()` count in `CspsUnitOfWork`**
- The plan's grep expected 4 uncommented occurrences. I moved the single `Clear()` in the `DbUpdateException` branch ahead of the rethrow decision, so the count stays 3 while all four failure paths (concurrency, translated, deadlock, untranslated) now clear. The new fact proves the untranslated path. **Commit:** fdf75a92.

**3. [Process] The Task 1 end-to-end fact was written after the handler change**
- The handler facts (`ImportOrderHandlerTests`) were red first. `AnUnknownStampPersonIsA400BeforeTheSaveAndNothingIsWritten` was added after the handler was done, so it was not seen red; the unit facts carry that proof. Task 2 facts failed to compile first, which was the red step for the constructor change.

No other deviations. `tools/` and `tests/Csps.LegacyMigration.Tests/` are untouched (`git diff --quiet 54b86783 HEAD -- tools tests/Csps.LegacyMigration.Tests` exits 0). The part-versus-order created-time comparison was left alone (not ruled). The old "Legacy / unassigned" text and the tests that pin it are untouched (16-25).

## Verification

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. Same with `-c Release`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes`: exit 0, no output.
- Domain 2353 passed; Application 3576 passed; Architecture 637 passed.
- Infrastructure integration (`CSPS_TEST_SQL=localdb`): 1392 total, 1391 passed, 0 failed, 1 skipped (the live Pwned Passwords test, needs `CSPS_LIVE_HIBP=1`).
- Server integration (`CSPS_TEST_SQL=localdb`): 3266 passed, 0 failed.
- Regression, no edits: `Csps.Legacy.Shared.Tests` 253 passed; `Csps.LegacyFitCheck.Tests` 505 passed, 2 skipped; `Csps.LegacyMigration.Tests` 142 passed. The merged 16-14 tool host resolves both handlers unchanged.
- Single classes: `ImportOrderEndToEndTests` 7 of 7 in Debug; `ImportCompanyExpensesTests` 10 of 10; `CspsUnitOfWorkTests` 4 of 4.

## Handoffs

- **P2-06 runbook line (16 D-45):** "Never run the import against a database staff have started using." goes into `docs/operations/legacy-rehearsal.md`, which plan 16-21 creates. This plan created no doc.
- **16-25:** the save-once proofs, the "Legacy import" display fixes and the architecture guards follow. WR5-04 was meant to be added to the Release guard there; with the file now empty in Release the guard needs no entry, but 16-25 may want a fact that every Testing-host test class is Debug only, since the whole Server host cannot run in Release.
- **16-15 and 16-16:** the new keys (`attribution.createdById`, `[{index}].categoryId`, `[{index}].createdById`) reach the tool as paths in its failure line, as planned. No tool change was needed.

## Open owner questions

None. One point the owner may want to know: the Server integration tests cannot run in a Release build at all (Deviation 1). CI builds no Release tests (14 D-119), so nothing breaks, but a Release test run of that project is not possible today.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. Messages carry only legacy ids, row indexes and field paths (T-16-69).

## Self-Check: PASSED

- FOUND: `src/Csps.Domain/Common/ImportedAttribution.cs`, `src/Csps.Application/Orders/ImportOrderHandler.cs`, `src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs`, `src/Csps.Infrastructure/Persistence/CspsUnitOfWork.cs`
- FOUND commits: dde98325, fdf75a92 (both ancestors of HEAD)
