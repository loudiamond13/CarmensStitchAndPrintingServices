---
phase: 16-legacy-data-import
plan: 16
subsystem: legacy-tools
tags: [legacy, reconciliation, mig-07, d-14, d-12, d-47]
created: "2026-12-16T11:15:00-06:00"
updated: "2026-12-16T11:15:00-06:00"
requires: ["16-14"]
provides:
  - tools/Csps.LegacyMigration/Reconciliation (ReconcileCommand, Reconciler, ReconciliationResult, ExplainedClasses, TargetReadContext, LegacySide, CspsSide)
  - ReconcileCommand.RunAsync(ReconcileRequest, CancellationToken) returning ReconcileOutcome(ExitCode, Result), with Result.SummaryLines()
affects: [16-18 reports, 16-19 reconcile verb]
tech-stack:
  added: []
  patterns: [pure Compare over two in-memory snapshots, read-only wrapper around a sealed context, expectations from raw legacy rows]
key-files:
  created:
    - tools/Csps.LegacyMigration/Reconciliation/ReconcileCommand.cs
    - tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs
    - tools/Csps.LegacyMigration/Reconciliation/ExplainedClasses.cs
    - tools/Csps.LegacyMigration/Reconciliation/TargetReadContext.cs
    - tools/Csps.LegacyMigration/Reconciliation/LegacySide.cs
    - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
    - tests/Csps.LegacyMigration.Tests/ReconcilerTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs
  modified: []
key-decisions:
  - "The command returns ReconcileOutcome(ExitCode, Result) and writes no line: only Program and RunLog may write lines, so plan 16-19 prints Result.SummaryLines()"
  - "Four classes have no target side (transfers, users, done flags, status category) and are reported 'by design, not measured' with Measured=false"
  - "No new explained class: the seven D-12 classes are a closed list and a test fails if it grows"
requirements-completed: [MIG-07, MIG-09, MIG-10]
duration: about 1 h 10 min
completed: 2026-12-16
status: complete
commits: 5
plan_head_before: 0ac8921d641ba60ab419282abfb668a992408f7a
plan_head_after: d45c6ed993fe8006a7ba79c9ace6df52a551d57c
actuals:
  tokens: 22000
  tasks: 3
  commits: 5
---

# Phase 16 Plan 16: An independent reconciler reads both databases fresh and blocks on any unexplained difference Summary

*Created: 2026-12-16T11:15:00-06:00 · Updated: 2026-12-16T11:15:00-06:00*

The reconcile core is built. It reads the legacy restore and the target again, computes every expectation from the raw legacy rows, reads the real figures from the target, and lists each difference as explained (one of the seven 16 D-12 classes) or unexplained. Any unexplained difference gives exit 2. Nothing it uses comes from the import, and it cannot write to either database.

`actuals.tokens` is chars/4 over the diff from the plan base to HEAD (87,810 characters). `commits` is measured from the ledger base to HEAD before this SUMMARY commit.

## What was built

- **Two fresh reads (Task 1).** `LegacySide.ReadAsync` opens the restore with `DiscoveryDbContext.Open` and reads the raw `Full*Row` rows in one read-uncommitted transaction that is never committed. Users, transfers, images and status categories are only counted, so no secret column and no name is read into memory. `CspsSide.ReadAsync` reads the target through `TargetReadContext`.
- **`TargetReadContext`.** The CSPS context is sealed, so this wraps it. It is built with `CspsDbContextOptions.Configure`, `ReadOnlyCommandGuard` and NoTracking, holds a read-committed transaction that is rolled back on dispose and never committed, and uses `IgnoreQueryFilters` so soft-deleted rows count. Its `Context` is internal and used only by the write-refusal test.
- **Counts per entity.** Each line has Legacy, Csps, Measured, the explained class and its count, and `Unexplained = |Legacy - ClassCount - Csps|`.
- **Five sums (Task 2).** Items, payments kept (`IsDeleted != true`), discounts, order expenses and company expenses, from raw rows on the legacy side and from child rows on the CSPS side.
- **Per-order rows.** For every legacy order the expected number is `ORD-{Manila year}-L{id:D4}` (Domain `TimeZoneResolver`, stored time read as UTC). Expected Total (items less discounts), Paid and Balance are computed from raw rows, then compared four ways: the stored legacy figures, the stored CSPS columns, the CSPS figures recomputed from its child rows, and the child counts. Each row lists the names of the figures that differ (for example `Paid (CSPS child rows)`).
- **Everything else the notes asked for.** Extra target orders, a null stored legacy total as its own non-blocking line (16 D-44), attribution gaps (`Guid.Empty` receiver or payer, null creator, on every child record and company expense), per-person money excluding `LegacyHolder.Id` and `Guid.Empty` (16 D-15, ids only), and a per-entity rounding count with Normalized, Changed and the changed legacy ids (16 D-47 item 1).
- **Explained classes.** `ExplainedClasses` holds exactly the seven classes with their 15 D-numbers: D-36, D-34, D-17, D-09, D-40, D-18, D-41.
- **Summary lines.** `SummaryLines()` holds counts and pass or fail only. A test checks that no line has a peso sign, a decimal figure or an order number (16 D-11).
- **Independence (Task 3).** A scan of every file in the folder (comments included) finds none of the import namespaces, plan or mapping types; a second scan finds no save, bulk write or commit call; a reflection fact checks that member signatures use no import type. The scan was mutation-checked once with a scratch `using Csps.LegacyMigration.Importing;`: the fact failed, the acceptance grep gave 1, and after removal it is 0.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 RED | cf3fc477 | tracer facts |
| 1 GREEN | f44a7469 | tracer, both sides read fresh, counts per entity |
| 2 RED | 182536d1 | sums, per-order, attribution and class facts (34 of 42 failed) |
| 2 GREEN | 5de22c71 | full reconciler |
| 3 | d45c6ed9 | independence and write-refusal facts |

## TDD and verification (real results)

- **RED, Task 1:** the facts did not compile (`ReconcileCommand`, `TargetReadContext` did not exist), as in plans 16-08 to 16-14. `gsd_run check tdd-red-evidence` has no adapter for xUnit v3 MTP output and was not run.
- **RED, Task 2:** `total: 42, failed: 34, succeeded: 8` on assertions (the reconciler returned counts only). The 8 that passed were the 3 tracer facts and 5 facts the counts-only reconciler already satisfied.
- **GREEN, Task 2:** one fact failed on its own test code (a tuple holding a list compares by reference); I fixed the test, and the class then passed 42 of 42.
- **Task 3 facts passed on arrival** (they check Tasks 1 and 2 code). One failed at first because my "Commit" token matched `IsolationLevel.ReadCommitted`; I narrowed the token to `CommitAsync` and `.Commit(`. Mutation-checked as above.
- **Tracer gate:** the tracer verify was re-run end to end (3 of 3) before Task 2 started.
- `dotnet build Csps.slnx -tl:off -warnaserror` (Debug): 0 Warning(s), 0 Error(s). Same with `-c Release`: 0 Warning(s), 0 Error(s). `dotnet format Csps.slnx --verify-no-changes`: no output, clean.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests`, Debug: total 195, failed 0, succeeded 195, skipped 0. Release: total 195, failed 0, succeeded 195. (It was 142 after 16-14. The tool source rules still pass over the new folder.)
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests`: total 637, failed 0, succeeded 637.
- Acceptance greps: `ReadOnlyCommandGuard` in `TargetReadContext.cs` is 2 (needs at least 1); the D-number lines in `ExplainedClasses.cs` are 7 (needs at least 7); files naming the import in the Reconciliation folder are 0.
- Preflight ran before the database tests: ports 5180, 5115, 7028 and 5199 free, no TheBETSLLC test processes (another CSPS test run from a sibling plan was listed, which is this project).
- gitleaks ran on every commit: no leaks. Test data is made up (fixed GUIDs, `A`, `B`).
- No flake seen.

## Deviations from Plan

**1. [Rule 3 - Blocking] The command returns a result instead of writing lines.** The plan's `RunAsync(request, TextWriter, token)` would write lines in a file that is not `Program.cs` or `RunLog.cs`, which `MigrationToolSourceRulesTests` forbids. As the orchestrator ruled, `RunAsync(ReconcileRequest, CancellationToken)` returns `ReconcileOutcome(ExitCode, Result)`. Exit 1 is not returned: a failed read throws and the host's catch gives exit 1. **Handoff to 16-19 below.**

**2. [Rule 3 - Blocking] Two extra files.** `LegacySide.cs` and `CspsSide.cs` hold the two snapshots, so `Reconciler.Compare` can be pure and unit-tested on in-memory data (allowed by the dispatch).

**3. Write-refusal test uses `ExecuteDelete`, not raw SQL.** The owner rule forbids inline SQL, so the "non-select command" is an EF `ExecuteDeleteAsync`, which reaches the guard's non-query refusal. A saved added entity fails with a `DbUpdateException` that wraps the guard's `InvalidOperationException`; the test checks both. It lives in `ReconcilerIndependenceTests` (Task 3), not `ReconcilerTests`.

**4. Rounding definition.** Normalized counts a money value stored at more than two decimals whose extra decimals are all zero (every SQL `money` value reads at four decimals, so this will be most rows on real data, as 16-11 predicted). Changed counts a value that rounding to two decimals would change; those legacy ids are listed. The entities are items, payments (deleted ones too, because their amount goes into a note), discounts, order expenses and company expenses.

**5. More figures than the plan named.** The per-order comparison also covers the legacy-stored and CSPS Discount and Expenses totals and the four child counts, and flags a soft-deleted state mismatch and a non-fixed discount. Counts catch a payment moved to the neighbouring order even when the amounts cancel.

**6. The fake restore is made consistent in my own tests.** As ruled, orders 1 and 2 get totals 1600 and 550 and order 2 gets type 1, through a test-only EF write context over `harness.Restore.ConnectionString`, before the import. The shared kit and `ToolHarness` are untouched. Facts keep a real difference: after the import I change the stored total of order 3 and the reconcile exits 2.

**7. Commit trailer.** The plan text says "Claude Opus 5.5"; the dispatch asked for Sonnet 5.5.

## Stated limits (by design, not measured)

- **Transfers, users, item done flags and status categories have no CSPS side.** They are listed with their 15 D-number and count and `Measured=false`, with Unexplained 0. The counts come from the legacy side only.
- **Transfers.** The explained count is every legacy transfer. The reconciler does not re-check that both sides of each transfer resolve to the holder (that needs the people match, which is the import's side). A transfer outside the 15 D-36 skip class is a D-01 rejected row for plan 16-15, and the tool imports no transfer.
- **Order types are measured through "Garments".** Legacy types less unused types must equal the "Garments" entries in the target. A run of the import over an empty legacy restore still creates Garments, so that one case reads 1 unexplained (it fails closed). Production data has two types, one unused.
- **Rows plan 16-15 rejects.** They stop the run under D-01, so nothing is imported. The reconciler reports that state as unexplained and blocking, which is correct.
- **Person money is a report, not a check.** It is computed on the CSPS side only (no legacy expectation), so it never makes a run fail by itself.
- **Refunds.** A refund added in the target after the import raises the stored balance and would show as a difference. Reconcile right after the import.

## Handoffs

**To plan 16-19 (the `reconcile` verb):**
- Add a verb in `Program`'s verb table that builds `new ReconcileRequest(seams.SourceConnection, seams.LocalTargetConnection, null, null)` and calls `ReconcileCommand.RunAsync(request, token)`.
- Print `outcome.Result.SummaryLines()` through `RunLog` (add a method there; `Program.cs` and `RunLog.cs` are the only files allowed to write lines, and no file under `Reconciliation/` calls `.Write(` or `.WriteLine(`). Return `outcome.ExitCode` (0 pass, 2 unexplained). A read failure throws, and the existing catch returns 1 with the fixed message.
- The summary lines hold counts and pass or fail only, so they are safe on the output. No exception text is produced here.

**To plan 16-18 (the reports):**
- The full `ReconciliationResult` holds what the private report needs: `Orders` (`OrderFigureRow`, every figure on every side, with `Differences`), `Sums` (`SumLine` with both decimals), `PersonMoney` (ids only; the report adds names if wanted), `Rounding` (counts and changed legacy ids), `MissingStoredTotals`, `ExtraTargetOrders`, `AttributionGaps` and `Unexplained` lines with no money figure.
- `ReconcileRequest` already carries `PrivateReportFolder` and `SummaryPath`; this plan ignores them and writes no file.
- The committed summary should use `SummaryLines()` (D-11: no peso figures).

**To plan 16-15 (parallel):** when its totals check (D-06) lands, an import of the unfixed standard fake may exit 2. 16-15 fixes `ToolHarness` itself. My facts that call `MakeTheFakeRestoreConsistentAsync` change the same two values, so they stay correct either way. One fact (`AReconcileRunChangesNeitherDatabase`) imports the unfixed fake and relies on that fix after the merge.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path, schema change or package. T-16-34 (shared code hiding an import bug): both databases are read again and expectations come from raw rows; the independence scan, signature fact and one mutation check cover it. T-16-35 (writing to either side): read-only guard, NoTracking, uncommitted read transactions, write-refusal fact and a fact that a run changes neither database. T-16-36 (a difference marked explained without a ruling): the seven classes are a closed, tested list. T-16-SC: no package added or bumped.

## Self-Check: PASSED

- FOUND: all 9 files listed under key-files.created.
- FOUND commits (ancestors of HEAD): cf3fc477, f44a7469, 182536d1, 5de22c71, d45c6ed9.
