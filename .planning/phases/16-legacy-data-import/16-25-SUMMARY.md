---
phase: 16-legacy-data-import
plan: 25
subsystem: legacy-import
tags: [legacy, import, stamps, seam, architecture, d-45, d-48, d-49, p2-05, p2-09]
requires: ["16-24"]
provides:
  - ImportSavesOnceTests and the written rule that an import saves each record once
  - Real-interceptor proof for the imported order graph and the imported transfer
  - "Legacy import" as Recorded by for transfers and as a search hit for expenses
  - Architecture guards with fixtures that fail on a planted violation
  - CspsUnitOfWork clears the tracker on any failed save
affects: [16-15, 16-16, 16-21, 16-22]
tech-stack:
  added: []
  patterns: [rule builders over a type set so a fixture can run the real rule, source scan by shape not by name, Debug-only Testing host test classes]
key-files:
  created:
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/OrderImportStampTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/ImportSavesOnceTests.cs
    - tests/Csps.ArchitectureTests/SeamFixtures.cs
  modified:
    - src/Csps.Infrastructure/Persistence/CspsUnitOfWork.cs
    - src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs
    - src/Csps.Infrastructure/Money/StaffMoneyReader.cs
    - src/Csps.Infrastructure/Money/StaffLedgerDetails.cs
    - src/Csps.Infrastructure/Expenses/CompanyExpenseReader.cs
    - src/Csps.Application/Orders/ImportOrderHandler.cs
    - src/Csps.Application/Expenses/ImportCompanyExpensesHandler.cs
    - src/Csps.Domain/Orders/OrderImportChecks.cs
    - src/Csps.Domain/Orders/Order.cs
    - src/Csps.Domain/Orders/OrderItem.cs
    - src/Csps.Domain/Orders/OrderDiscount.cs
    - src/Csps.Domain/Orders/OrderPayment.cs
    - src/Csps.Domain/Orders/OrderRefund.cs
    - src/Csps.Domain/Orders/OrderExpense.cs
    - src/Csps.Domain/Money/MoneyTransfer.cs
    - tests/Csps.ArchitectureTests/ImportStampSeamTests.cs
    - tests/Csps.ArchitectureTests/LayerTests.cs
    - tests/Csps.ArchitectureTests/ReleaseBuildTests.cs
    - docs/api/orders.md
    - docs/api/company-expenses.md
    - docs/api/staff-money.md
key-decisions:
  - "Every Server test class that starts the Testing host (CspsApiFactory) and names an import handler is Debug only: whole-file #if DEBUG when it names no Testing-only type, the project's Release Compile Remove group when it does"
  - "The import handler names for that guard are read from the Application layer (public Import...Handler types), so a third handler is covered without an edit"
  - "The real source scan pins that the two known scope files are found and that no other file is allowed; it does not pin an exact list, so 16-15 and 16-16 can add a file inside tools/Csps.LegacyMigration"
requirements-completed: [SEC-08, MIG-04, MIG-10]
duration: 3 h 10 min
completed: 2026-12-16
status: complete
commits: 3
plan_head_before: 55d287d6ed611eee32a2420554b1810c0c23efa3
plan_head_after: 93633148d12d4d818e584cca98375f84f4735f5e
actuals:
  tokens: 17500
  tasks: 2
  commits: 3
created: 2026-12-16T11:40:00-06:00
updated: 2026-12-16T11:40:00-06:00
---

# Phase 16 Plan 25: Owner-ruled server-side fixes, part 2: the save-once rule, "Legacy import" display and the seam guards Summary

*Created: 2026-12-16T11:40:00-06:00 · Updated: 2026-12-16T11:40:00-06:00*

An import saves each record once, and that is now written down and proved. Transfers the import recorded read "Legacy import", and so does the expense search. The seam guards fail when a rule is broken on purpose.

`actuals.tokens` is chars/4 over the changed lines of the three code commits. `commits` is measured from the ledger: 3 (the orchestrator added WR7-02 as its own commit, so this is one more than the plan's two tasks). The SUMMARY commit that follows is not counted.

## What was built

- **WR7-02 (orchestrator item 1, own commit).** `CspsUnitOfWork` has a last `catch (Exception)` that clears the change tracker and rethrows. Two facts in `CspsUnitOfWorkTests`: a cancelled save, and a `RecordStampInterceptor` refusal. Each leaves the tracker empty, and the next save stores only its own rows. Both were red before the catch.
- **Task 1: seam proofs and the save-once rule.**
  - `OrderImportStampTests` (5 facts): scope off refuses the whole graph and the six order tables stay empty; scope on keeps every stamp of the order and the five part kinds; one extra item from `Order.AddItem` is refused with the scope off and, with it on, gets the actor and the clock while every import stamp stays; no marked type maps an import marker column.
  - `RecordStampInterceptorTests` (3 new facts): an imported transfer is refused with the scope off and writes no row; with the scope on its four stamps read back; a marked expense saved once and then edited reads the actor and the clock as updater (this is why an import must save once).
  - `ImportSavesOnceTests` (3 facts): with a recording interceptor and an active scope, two `ImportOrderHandler` runs and an `ImportCompanyExpensesHandler` batch plus its re-run saw every marked record as Added, once, never Modified. The positive control counts the order, each part kind and each expense. The stored rows keep their legacy updater.
  - The rule is written in the `RecordStampInterceptor` summary (comment lines only: `git diff -I '^\s*//'` exits 0), both handler summaries and `docs/api/orders.md`, which also says every stamp person needs an account.
  - IN2-04, IN3-06: the summaries of `Order.Import`, the five parts and `MoneyTransfer` now say "set by the database layer, or by the import factory (SEC-08, 16 D-40)", and `MoneyTransfer.Import` notes it has no re-run key. The per-kind count message is `OrderImportChecks.StampPerPartFormat`, the same words.
  - IN2-05: the forged-body tests lost the `ContainsKey` lines and the `CarriesImportStamp` check on a reloaded row. The creator, time, null updater and null legacy id checks stay. The rich-order fact in `LegacyAttributionTests` is `EveryStampOfARichOrderHasACreatorACreatedTimeAndATimeForEachUpdater`.
- **Task 2: "Legacy import" and the guards.**
  - P2-09 (D-45 option A): `StaffMoneyReader` and `StaffLedgerDetails` build Recorded by with `ActorRefs.Named`; Deleted by, sender and receiver stay hand-built. `CompanyExpenseReader.Narrow` works out in C# whether the import name contains the trimmed search text (any case) and then also matches `CreatedById == LegacyHolder.Id`, with a captured bool and no SQL text. Facts in `LegacyImportLabelTests`: list and ledger, the live and deleted expense lists, five search spellings, and the negative cases.
  - WR3-03: `TheImportMarkerIsCarriedByExactlyTheEightApprovedTypes`.
  - WR5-05: a source scan over `src/` and `tools/`, by shape (class, record, struct, defaulted primary constructor, generic, multi-line base list, qualified name), reusing `ReleaseBuildTests.CodeOnly` for comments and strings. Allowed: `NoImportStampScope.cs` and files under `tools/Csps.LegacyMigration/`. It finds `NoImportStampScope.cs` and `tools/Csps.LegacyMigration/Hosting/ActiveImportStampScope.cs`.
  - IN5-02: the Server rule is split into the snapshot rule (exempts only the Testing orders controller), the order handler rule (that controller and the Testing registration) and `ServerNeverNamesTheExpenseImportHandler` (no exemption). Each is an `internal static` builder in `LayerTests`.
  - IN5-03: `SeamFixtures.cs` holds an always-on scope, a type taking the order handler and the snapshot, a type taking the expense handler, a registration adding the order handler and a harmless type. `EachSeamRuleFailsOnTheFixtureThatBreaksItAndOnNoOther` runs all five rules over each fixture in a second architecture and expects `FailedArchRuleException` exactly where the fixture breaks that rule.
  - WR7-03 guard: see below.

## Convention recorded (WR7-03, IN7-04)

A Server integration test class that starts the Testing host (`CspsApiFactory`) and names an import handler cannot run in a Release build, because that host does not start in Release and only its Debug-only registration adds the handlers. Such a class must be Debug only in one of two ways:

1. Wrap the whole file in `#if DEBUG` when it names no Testing-only type (`ImportOrderEndToEndTests` does this).
2. List it in the project's Release `Compile Remove` group when it names a Testing-only type.

`ReleaseBuildTests` enforces it. The existing exact-match fact now counts a file as "naming Testing-only code in Release" when it either names a Debug-only type or starts the host and names an import handler in Release-compiled code. Scanner facts cover: flagged, `#if DEBUG` not flagged, host alone, handler alone, comment and string text. A positive control reads the real `ImportOrderEndToEndTests.cs`: it has both names, and its Release code is empty. I removed the `#if DEBUG` as a mutation and two facts failed. The dead `TryAddScoped<ImportOrderHandler>()` line, its comment and its `using` are gone from the rig (WR7-03).

## Review item outcomes

| Item | Outcome |
|------|---------|
| P2-05 | Fixed: rule written in the interceptor, both handlers and the orders API doc; pinned by `ImportSavesOnceTests`; no interceptor behavior change. |
| P2-09 | Fixed: transfer Recorded by (list and ledger) and expense search. Money fields, the audit person filter and the three hand-built screens are untouched. No web file changed. |
| WR2-03 | Fixed: `OrderImportStampTests`. Passed on the first run, so the seam was already correct; this is the proof it was missing. |
| WR3-03 | Fixed: transfer facts in `RecordStampInterceptorTests` and the eight-type pin. The transfer facts also passed first time. |
| WR5-04 | Closed with WR7-03: guard redesigned, see above. |
| WR5-05, IN5-02, IN5-03 | Fixed in Task 2. |
| WR5-01 | Fixed: the rename. |
| IN2-04, IN2-05, IN3-06 | Fixed in Task 1. |
| WR7-02 | Fixed: own commit, two facts. |
| WR7-03 | Fixed: dead line removed; guard pins the convention. |
| WR7-04 | Fixed: discount and expense stamp paths, the order stamp's own updater, the four check-order facts, a row with a rule failure and an unknown id, and `ARefusedBatchLeavesNothingBehindForTheNextBatchInTheSameScope`. That last fact makes another writer take legacy id 11 just before the save, so the unique index refuses the batch. With the tracker clear removed, it fails. The old fact is kept as `ABatchRefusedUpFrontIsFollowedByAGoodBatchInTheSameScopeThatSavesOnlyItself`. |
| IN7-03 | Fixed by deletion: the no-field-errors branch in `AddRuleFailures` is gone (every `CompanyExpense.Import` failure names a field). |
| IN7-04 | Accepted: convention recorded above and pinned. |

## Deviations from Plan

**1. [Rule 3 - Blocking] The Release guard has a different design from the plan text**
- **Why:** orchestrator item 2. The plan's guard ("resolving without registering is flagged, `TryAddScoped` counts") rested on the dead line. Instead of a separate registered-services collector, the guard is folded into the existing exact-match fact, with the host name and the import handler names as the two signals. A Compile Remove entry for a host-and-handler file is accepted, as the orchestrator asked.
- **Commit:** 93633148.

**2. [Rule 3 - Blocking] The per-kind message is a const plus a `CompositeFormat` field**
- The plan said an `internal const` composite format string used through `string.Format`. CA1863 rejects that under warnings as errors. `StampPerPartFormat` is the const with the same words, and a private static `CompositeFormat` built from it is what `string.Format` uses. **Commit:** d73b1ad8.

**3. [Rule 3 - Blocking] `WithoutRequiringPositiveResults` on the scope rule**
- Over a type set with no implementer the scope rule would fail for having no match, which would break the fixture fact for types that do not implement the port. `ThePortIsImplementedByExactlyOneType` still proves the real layers have one. **Commit:** 93633148.

**4. [Process] Most new seam facts passed on first run**
- The plan allowed this. Red first: the two WR7-02 facts, the P2-09 label facts, and the refused-batch fact (proved by removing the clear). `OrderImportStampTests`, the transfer facts and `ImportSavesOnceTests` passed at once, which proves the seam and the rule. The recorder interceptor saw the saves, so the decorator fallback was not needed.

**5. [Process] A silent format failure was caught late**
- My first `dotnet format --verify-no-changes` ran behind a pipe, which hid its exit code. A second run showed one using-order error in `LegacyImportLabelTests`; fixed, and a clean run exits 0.

**6. [Plan check differs] The real scan does not pin an exact list**
- It asserts the two known files are found and that every hit is allowed. An exact list would make 16-15 and 16-16 fail if either adds a file inside the tool folder.

**7. [Plan text] Commit trailer** is "Claude Sonnet 5.5", as the orchestrator and the session set, not the plan's "Opus 5.5".

## Verification

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. Same with `-c Release`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes`: exit 0, no output.
- Domain 2353 passed. Application 3582 passed.
- Infrastructure integration (`CSPS_TEST_SQL=localdb`): 1413 total, 1412 passed, 0 failed, 1 skipped (the live Pwned Passwords test).
- Server integration (`CSPS_TEST_SQL=localdb`): 3266 passed, 0 failed.
- Architecture: Debug 680 passed; Release 679 passed.
- Regression, no source edits except the renamed fact: `Csps.Legacy.Shared.Tests` 253 passed; `Csps.LegacyFitCheck.Tests` 505 passed, 2 skipped.
- `git diff --stat 55d287d6 HEAD -- tools tests/Csps.LegacyMigration.Tests web` is empty: nothing under `tools/`, the tool tests or `web/` changed. `Csps.LegacyMigration.Tests` was not run.

## Handoffs

- **16-15 and 16-16:** the source scan reads `tools/`. A new scope implementer anywhere outside `tools/Csps.LegacyMigration/` fails `OnlyTheInactiveScopeAndTheImportToolsOwnScopeImplementThePortInSource`. The scan also expects `tools/Csps.LegacyMigration/Hosting/ActiveImportStampScope.cs` to exist; if it is moved, update `ToolScopeFile` in `ImportStampSeamTests`.
- **16-21:** the P2-06 runbook line from the 16-24 handoff is still to be written there.
- **Owner:** the expense search for "import" or "Legacy import" now also finds holder-recorded expenses. This reuses the existing "Legacy import" label, with no new text.

## Open owner questions

None.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. T-16-67, T-16-68 and T-16-70 are mitigated as planned.

## Self-Check: PASSED

- FOUND: `OrderImportStampTests.cs`, `ImportSavesOnceTests.cs`, `SeamFixtures.cs`, `16-25-SUMMARY.md`
- FOUND commits: da59573d, d73b1ad8, 93633148 (all ancestors of HEAD)
