---
phase: 16-legacy-data-import
plan: 15
subsystem: legacy-tools
tags: [legacy, import-plan, d-01, d-34, d-47, d-52, d-53, mig-04]
created: "2026-12-16T11:30:00-06:00"
updated: "2026-12-16T11:30:00-06:00"
requires: ["16-11", "16-14", "16-24"]
provides:
  - ImportPlan (every row checked before any write), TotalsCheck, TransferClasses, TargetFacts, ReferenceChecks in tools/Csps.LegacyMigration/Planning
  - plan-first dry-run and import, resume (--stop-after-orders), staff-order list, second-import refusal
  - map rules for implausible times, update-before-creation, other order types and foreign parts
affects: [16-16, 16-17, 16-18, 16-19, 16-20]
tech-stack:
  added: []
  patterns: [pure plan over in-memory rows, domain Import calls as the dry-run check, injectable writer seams for importer tests]
key-files:
  created:
    - tools/Csps.LegacyMigration/Planning/ImportPlan.cs
    - tools/Csps.LegacyMigration/Planning/TotalsCheck.cs
    - tools/Csps.LegacyMigration/Planning/TransferClasses.cs
    - tools/Csps.LegacyMigration/Planning/TargetFacts.cs
    - tools/Csps.LegacyMigration/Planning/ReferenceChecks.cs
    - tools/Csps.LegacyMigration/Planning/PlanNote.cs
    - tools/Csps.LegacyMigration/FieldPaths.cs
    - tools/Csps.LegacyMigration/RunProgress.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyTimeWindow.cs
    - tools/Csps.Legacy.Shared/Mapping/StaffDisplayNames.cs
    - tests/Csps.LegacyMigration.Tests/ImportPlanTests.cs
    - tests/Csps.LegacyMigration.Tests/RunGuardsTests.cs
    - tests/Csps.LegacyMigration.Tests/ImporterTests.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyTimeRulesTests.cs
  modified:
    - tools/Csps.LegacyMigration/Program.cs
    - tools/Csps.LegacyMigration/RunLog.cs
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Importing/OrderImporter.cs
    - tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs
    - tools/Csps.LegacyMigration/Importing/ConfirmedPeople.cs
    - tools/Csps.LegacyMigration/Importing/GarmentsProductType.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tools/Csps.LegacyMigration/Reading/LegacyImportSource.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs
    - tools/Csps.Legacy.Shared/Mapping/MappedRows.cs
    - tools/Csps.Legacy.Shared/Mapping/TieOffsets.cs
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
key-decisions:
  - "The plan is pure: it maps every row, runs Order.Import and CompanyExpense.Import on the result, compares stored totals, and collects rejected, transformed, listed and skipped rows; the target database is read only by ReferenceChecks and TargetFacts"
  - "The dry run and the real run share the same plan and the same read-only lookups (D-53); the dry run never writes"
  - "The earliest year is the reviewed constant 2025, checked by a test against the Years columns of LEGACY-SCHEMA.md"
requirements-completed: [MIG-04, MIG-06, MIG-09, MIG-10]
duration: about 3 h
completed: 2026-12-16
status: complete
commits: 4
plan_head_before: 0ac8921d641ba60ab419282abfb668a992408f7a
plan_head_after: 99c4abe28685785698bff535f680fc112cbcf819
actuals:
  tokens: 36000
  tasks: 3
  commits: 4
---

# Phase 16 Plan 15: Every row is checked before anything is written; re-runs resume safely Summary

*Created: 2026-12-16T11:30:00-06:00 · Updated: 2026-12-16T11:30:00-06:00*

The import now builds an `ImportPlan` over every legacy row before it writes anything. One rejected row stops the run (exit 2) and is listed by table, legacy id and reason. The dry run uses the same plan, so it no longer says "would be imported" for a row the import would refuse. A real run lists the staff orders already in the target, resumes after an interruption, and refuses a second full import.

`actuals.tokens` is a rough chars/4 figure over the diff. `commits` is measured from the base to HEAD before this SUMMARY commit.

## What was built

- **The plan (Task 1).** `ImportPlan.Build` maps each order and company expense with the shared map, then runs the pure domain calls the import itself uses (`Order.Import`, `CompanyExpense.Import`). A domain refusal is a rejected row `order.rules-refused` or `expense.rules-refused`, printed as the error code and field paths only. `ImportCommand` builds the plan first for both verbs and writes only when nothing is rejected.
- **Totals (Task 2).** `TotalsCheck.Compare` compares the five stored figures with the ones of the built order, by value. A difference is `totals.differ` and names the figures (total, discount, paid, balance, expenses), never an amount. A null stored total is listed as `totals.not-stored` and does not block.
- **Deleted orders and transfers (Task 2).** A soft-deleted order is rejected (D-38). `TransferClasses.Classify` skips a transfer whose two sides both go to the Legacy holder (`transfer.both-holder`, 15 D-36) and rejects any other (`transfer.outside-skip-class`).
- **Lists (Task 2).** Transformed rows are listed with their reason; money kept at two decimals is one count per table (D-47 item 1), because no value changed. Skipped rows carry their 15 D-number: images (D-17), legacy users by pseudonym (D-30), item done flags (D-40), status category (D-18), the unused order type (D-41), and the transfers (D-36).
- **Resume, staff orders, second import (Task 3).** `TargetFacts` reads the target through EF. `--stop-after-orders n` stops cleanly after n saved orders and skips the expenses, so the next run finishes the rest. A real run prints the non-legacy order numbers under a heading and continues (D-08). A real run is refused with "This database already holds the full legacy import." only when the plan has at least one row and every legacy order and company expense is already present; an interrupted run, an empty restore and a dry run are not refused.
- **Map rules (D-47, D-52, 15 D-41, IN5-01, IN5-05).** In `tools/Csps.Legacy.Shared/Mapping`: the time window (`LegacyTimeWindow`, earliest year 2025, run start as the last instant), update before creation, the one used order type, part rows that must name their order, and `MapOrder` split into small methods. A tie group now stays below the next stored time.
- **Names (D-47 item 2).** `StaffDisplayNames.Build` makes "First Last" from the live staff, and `ImportCommand` passes it to the map, so a matched person reads by name in the note lines.

## Orchestrator items

| Item | Outcome |
| ---- | ------- |
| D-47 (2) names | Done. `StaffDisplayNames.Build`, made-up names ("Zed Zero") in facts, and a plan-level fact for the note line. |
| D-47 (5) | Done and tested at plan level: a company expense that names an order, and an item, payment or discount whose order is outside the set, are rejected and listed. The mapping from 16-11 already did it; 16-14 had wired it; the plan now owns it. |
| D-47 (6), WR5-02 | Done. `row.updated-before-created` for items, payments, discounts, order expenses and company expenses; an item with no created date is held to its order's created time. An equal instant passes. |
| D-52 | Done. `time.before-earliest` and `time.after-run-start` on every created and updated time. The constant is 2025 and a test reads the Years cells of `.planning/LEGACY-SCHEMA.md` and fails if the first year changes. |
| WR5-03 | Done. `order.type-not-garments`. The used type is the lowest id in the restore's order types; with no order type at all every order is refused. The fake restore's order 2 is moved to the first type in `ToolHarness.CreateAsync`. |
| IN5-01 | Done. When one millisecond per tied order would reach the next stored time, the step shrinks so the group stays below it. |
| IN5-05 | Done. `part.not-in-order` by the part's own id; `MapOrder` is split into `CheckOrderRow`, `CheckPartsBelong`, `BuildStamps`, `CheckStamps` and helpers. |
| IN6-03 / D-53 | Done. The dry run runs `Order.Import`, `CompanyExpense.Import` and read-only lookups; it never writes. A fact proves a dry run exits 2 for an order the domain refuses and writes nothing. |
| IN6-04 | Done. `OrderImporter` collects every snapshot before the first write; a fact shows no write happens when the second order has none. |
| WR6-03 | Done in `ImporterTests`: the refused-order stop, the refused-batch stop, the Busy retry (once), the number-taken skip, and a stop line with only ids, codes and plain paths. A made-up name sentinel is checked in both stop lines. Importers take an injectable writer for this. |
| WR6-04 | Done. Any exception after a cancel request prints the cancel message (and no exception text). The dead filter is gone. |
| WR6-05 | Done. `RunProgress` holds a fixed step name, the last legacy record and the saved counts. A failed or cancelled run prints one line with them. |
| IN6-06 | Done. `Program.KeepRunning`: the first Ctrl+C asks for a stop, the second lets the process end. |
| IN6-07 | Done. `FieldPaths` prints a path or code only if it is 1 to 60 plain characters; otherwise "(field hidden)". |
| IN6-08 | Done. The cancel theory asserts the cancel happened in every case, and a fact checks a run reads the clock at least 8 times. `Describe` includes the overrides count (a fact). `ImportCommand.RunAsync` is split into `PrepareAsync` and `WriteAsync`. |
| WR7-01 | Done. The stop line names the first bad expense row by its own legacy id; the field names have no batch index; each approved "Legacy expense {id}: ..." sentence is printed; a sentence without that prefix is not. Order messages are not printed, only codes and paths. |

## TDD and verification (real results)

- **RED, honestly.** The map facts (`LegacyTimeRulesTests`) were written first and failed to compile and then failed on the first run (one fact needed its expectation corrected: an item with no created date inherits its order's time, so a bad order date also lists the item). The plan facts (`ImportPlanTests`) failed twice on the first run: a Quantity 0 item is accepted by `Order.Import`, so the domain-refusal fact uses a negative price; and a transformed-money fact had wrong stored totals. The run-guard facts first failed against the old command (exit 0 instead of 2, no staff-order heading, no refusal). I did not run `gsd_run check tdd-red-evidence` (no adapter for xUnit v3 MTP output, as in earlier plans). RED and GREEN were committed together per commit, not as separate RED commits.
- **Tracer gate.** The tracer facts (`RunGuardsTests`, `EndToEndTests`) were re-run end to end after the plan step went in: 48 of 48 passed. After Task 3 the whole tool project passed.
- `dotnet build Csps.slnx -tl:off -warnaserror` (Debug): 0 Warning(s), 0 Error(s). Same with `-c Release`: 0 Warning(s), 0 Error(s).
- `dotnet format Csps.slnx --verify-no-changes`: no output, exit 0.
- `tests/Csps.LegacyMigration.Tests`, Debug: total 217, failed 0, succeeded 217 (142 at the start of the plan's tool tests, plus the new ones).
- `tests/Csps.Legacy.Shared.Tests`: total 271, failed 0, succeeded 271.
- `tests/Csps.LegacyFitCheck.Tests`: total 507, failed 0, succeeded 505 (2 skipped, as before).
- `tests/Csps.ArchitectureTests`: total 637, failed 0, succeeded 637.
- Preflight ran before the database tests: no port in use, no other project's test processes. `gitleaks` ran on every commit (the repository hook): no leaks. Test data is made up (`SENTINEL`, `@example.invalid`, "Zed Zero").
- No flake seen; no failing test needed a re-run to pass.
- Acceptance greps: `ImportPlan.Build(` in `ImportCommand.cs` is 2; `totals.differ` and `transfer.both-holder` are in the `PlanReasons` constants (`PlanNote.cs`) and named in the docs of `TotalsCheck.cs` and `TransferClasses.cs`; the D-34 sentence is in `TargetFacts.cs`.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| Map rules | 732fe908 | time window, update before creation, order type, parts of another order, tie group, staff names |
| Task 1 and 2 | 696c2b40 | ImportPlan, TotalsCheck, TransferClasses, TargetFacts, ReferenceChecks, FieldPaths |
| Task 3 and the review items | da7b784a | plan-first import, resume, staff orders, second-import refusal, progress, Ctrl+C, stop lines |
| Docs | 99c4abe2 | the reason keys named in the totals and transfer docs |

## Deviations from Plan

**1. [Rule 3 - Blocking] `tests/Csps.Legacy.Testing/FakeLegacyRestore.cs` not edited.** The plan lists it, but the dispatch forbids editing the shared kit. Test rows come from `AddRowAsync` and the kit's own `ExecuteTestSqlAsync` helper (the existing test-only SQL helper, used on `CSPS_Test_` databases only). The fake's wrong totals and second order type are corrected in `ToolHarness.CreateAsync`.

**2. [Rule 2 - Missing critical functionality] A pending Garments id.** Before a real run, Garments does not exist, so the plan's `Order.Import` check would refuse every order for a missing product type. The plan uses the fixed stand-in `GarmentsProductType.PendingId` for its pure checks, the reference lookups skip it, and a real run creates Garments and rebuilds the plan with the real id before the first save.

**3. [Rule 1 - Design] `RowNote` was not widened.** An existing fact pins `RowNote` to table, id and reason key (T-16-23). The tool has its own `PlanNote` with an optional fixed detail (figure names, code and paths).

**4. [Rule 3 - Blocking] The legacy note column holds 100 characters,** so the tracer's "note over 2000 characters" fact uses 25 removed-payment lines on one order instead of one long note.

**5. Smaller changes to shared and tool types.** `LegacyMappingContext` gained two optional parts (`Window`, `UsedOrderTypeId`); when a caller leaves them out the checks are off. Only `ImportPlan` builds a context in the tool, and it always sets both. `LegacyImportSet` gained an optional `OrderTypeIds`. `Program.VerbHandler` gained a `RunProgress` parameter. `MigrationSeams` gained `StopAfterOrders`. `ConfirmedPeople.Describe` is now `internal`.

**6. Commit trailer.** The plan text says "Claude Opus 5.5"; the dispatch asked for Sonnet 5.5.

## Open owner questions

1. **Removed payments are held to the D-52 window.** A deleted payment is not a record, but its date is printed in the order note, so a date before 2025 or after the run start on it is refused. Recommended: keep. Alternative: leave deleted payments out of the check.
2. **`--stop-after-orders` is a real option on `import`.** Plan 16-19 is to limit it to local targets. Until then it can stop a run on any target the seams name (only `CSPS_Rehearsal` today). Recommended: keep as built.
3. **A refused run prints every rejected row, but one row can show only its first rule.** An order refused by the domain shows one code and its field paths. This is the same staged behavior the owner accepted for the expense handler (IN7-01).

## New wording for the owner

Reason keys: `totals.differ` (detail names: total, discount, paid, balance, expenses), `totals.not-stored`, `transfer.both-holder`, `transfer.outside-skip-class`, `order.type-not-garments`, `row.updated-before-created`, `time.before-earliest`, `time.after-run-start`, `part.not-in-order`, `order.rules-refused`, `expense.rules-refused`, `reference.list-entry-missing` (detail: payment-method, order-expense-category, product-type, company-expense-category), `reference.person-missing`, `image.not-imported`, `user.not-imported`, `status.category-dropped`, `order-type.unused`.

Run-log lines:

- `Rejected: {table} {id} ({reason key}[: detail]).` and `Rejected rows: {n}. Nothing was written.`
- `Transformed: {table} {id} ({reason key}).` and `Transformed: {table}, {n} rows (money.two-decimals).`
- `Listed: {table} {id} (totals.not-stored).`
- `Skipped: {table} {id or pseudonym} ({reason key}, {ruling}).`
- `Staff orders already in the target (not legacy orders), {n}:` followed by one order number per line.
- `This database already holds the full legacy import.`
- `The run stopped after {n} orders, as asked. Run import again to finish the rest.`
- `The run was in the step "{step}". Last legacy record reached: {table} {id}. Saved so far: {n} orders, {m} company expenses.` with the steps: starting, reading the legacy restore, reading the people of the target, checking every row, preparing the Garments product type, saving orders, saving company expenses, finished.
- `(field hidden)` in place of a path or code that is not plain.
- The usage line now ends with `[--stop-after-orders <n>]`.

## Known Stubs

None. The `StaffNames` stub of 16-14 is replaced by `StaffDisplayNames.Build`.

## Threat Flags

None. No new endpoint, auth path or schema. T-16-31 (partial writes on a bad row) is closed by the plan step; T-16-32 (money changed) by the exact totals compare; T-16-33 (double import) by the D-34 refusal plus the L-number and legacy-id skips; T-16-SC: no package added or bumped.

## Self-Check: PASSED

All created files exist and the commits 732fe908, 696c2b40, da7b784a and 99c4abe2 are in the branch history.
