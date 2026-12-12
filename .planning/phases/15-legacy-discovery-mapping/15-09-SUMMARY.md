---
phase: 15-legacy-discovery-mapping
plan: 09
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, tdd, read-only, order-import]
created: "2026-12-11T08:16:00-06:00"
updated: "2026-12-11T08:16:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "15-03 draft order mapping (L-form order number), 15-07 review verb, 15-16 FakeLegacyRestore, 15-17 people pairs in review"
provides:
  - "LegacyOrderSet.ReadAsync: the 7.1 order read and map, shared by the fit check and the review"
  - "UnfinishedOrders.Build: D-04 list rows and D-06 counts from in-memory Order.Import"
  - "review writes a private _local/legacy-discovery/unfinished-orders-{stamp}.md and adds order counts to the summary"
affects: [15-11, 15-18]

plan_head_before: 12f5b2cd1e546bae8404c0c4642b2c0e510646ff
plan_head_after: 399d7980ec417432d99d131f307fd9039f104d3e
actuals:
  tokens: 15000
  tasks: 2
  commits: 5

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Mapping/LegacyOrderSet.cs
    - tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs
    - tests/Csps.LegacyFitCheck.Tests/UnfinishedOrdersTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/FitCheckRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs

key-decisions:
  - "A totals difference means at least one TotalMismatch finding from TotalsComparer.Check. An order the import rules refuse (NotJudged) or that stores no total (CannotMap) is not counted as a difference."
  - "The review reads orders through its own LegacyDbContext and never-committed transaction, opened inside the evidence window, because the order read uses the fit check's model while the rest of the review uses the discovery model."
  - "Status words are passed to the privacy self-check as allowed words, since the summary now prints them."

requirements-completed: [MIG-02]

status: complete
---

# Phase 15 Plan 09: review lists unfinished orders privately and counts totals differences Summary

*Created: 2026-12-11T08:16:00-06:00 · Updated: 2026-12-11T08:16:00-06:00*

The `review` verb now writes a private list of every unfinished legacy order (D-04) with the balance CSPS itself computes, and counts totals differences (D-06), completed orders with a balance and deleted orders in the counts-only summary.

## What was built

- **LegacyOrderSet** (`Mapping/LegacyOrderSet.cs`): the order, list and people read that `FitCheckRunner.ReadWindowAsync` did inline. The fit check now calls it. The record also carries the item, discount and payment lookups, the linked expenses, users and roles, so the fit check's privacy values and word lists are built exactly as before.
- **UnfinishedOrders.Build**: for each mapped order with a snapshot it
  - counts a totals difference once per order using `TotalsComparer.Check` (same comparison as the fit check),
  - imports the order in memory with `Order.Import(snapshot, OrderImportRules.Default, now, today)`,
  - lists orders whose trimmed status word is not "Completed" (case-insensitive) with Manila order date, status and `Balance`, and marks them fully paid by `Totals.FullyPaid`,
  - counts an unfinished order the import refuses as "Could not compute", listed with legacy id and error code only,
  - counts completed orders with a CSPS balance above zero, and orders with `IsDeleted` true.
- **ReviewRenderer.RenderUnfinishedOrders**: private markdown, table `| Legacy id | Order date | Legacy status | Balance | Paid |`, balances in en-PH peso format, plus a "Could not compute" table when needed. No customer name.
- **Summary lines added:** `Unfinished orders`, `Unfinished by status`, `Unfinished fully paid`, `Unfinished owing`, `Could not compute`, `Completed with a balance`, `Deleted orders`, `Totals differences (D-06)`. No amount and no peso sign.
- **Console:** adds the private list path and `Unfinished orders: {n}`.

## TDD record

| Step | Commit | Result |
|------|--------|--------|
| Refactor (no new behavior) | 2c293b29 | `FitCheckRunnerTests` total 16, succeeded 16 |
| Task 1 RED | 679b7eda | total 34, failed 7, succeeded 26, skipped 1 (assertion failures against an empty shell) |
| Task 1 GREEN | 36189236 | `UnfinishedOrdersTests`, `ReviewRunnerTests`, `FitCheckRunnerTests`, `ToolSourceRulesTests`: total 89, failed 0, succeeded 88, skipped 1 |
| Task 2 RED | 3570de93 | total 42, failed 8, succeeded 33, skipped 1 |
| Task 2 GREEN | 399d7980 | total 42, failed 0, succeeded 41, skipped 1 |

Tracer gate (Task 1, interactive, `human_verify_mode` end-of-phase, automated-only verify): the verify command was re-run end to end after the commit and passed, so the plan expanded to Task 2.

Final checks:
- Full `tests/Csps.LegacyFitCheck.Tests` after preflight: total 475, failed 0, succeeded 473, skipped 2.
- `dotnet build Csps.slnx -warnaserror`: 0 Warning(s), 0 Error(s).
- `git diff --stat 12f5b2cd -- src`: empty.
- The 2 skips are the existing link tests (`AFindingsFileThatIsALinkIsRefusedAndItsTargetIsLeftAlone`, `AnOverridesFileThatIsALinkIsRefusedAndNothingIsWritten`): this account may not create file symbolic links. Not caused by this plan.
- The `check tdd-red-evidence` classifier was not run, because xunit v3 Microsoft Testing Platform output is not one of its formats (same as earlier plans in this phase).

## Facts on the fake restore (made-up data)

- Unfinished: orders 2 (In Progress, balance 450.00) and 3 (Open, balance 250.00), both owing.
- Totals differences: 2. The fake stores a total that ignores its discounts (orders 1 and 2), so CSPS's total (after discount) differs. This is a property of the fake, not of the real data.
- Completed with a balance: 1. Deleted orders: 0.

## Deviations from Plan

None that change behavior or scope.

Minor choices worth the reader's eye:
- **LegacyOrderSet has more fields than the plan's four** (`Orders, Mapped, StatusNames, People`): it also holds type names, lists, the item, discount and payment lookups, linked expenses, users and roles, because the fit check still needs them for its privacy values and word lists. Fit-check behavior is unchanged (all 16 `FitCheckRunnerTests` pass).
- **"Totals difference" counts TotalMismatch findings only.** The plan says "orders with at least one finding". Counting NotJudged (import refused) or CannotMap (no stored total) as a difference would not match "stored totals differ from what CSPS computes". If the owner wants "no stored total" orders counted as a blocker too, that is a one-line change and the owner's call.
- **Task 2 tests also touch `ReviewRunnerTests.cs`** (one fact for the three new summary lines), which the plan's Task 2 file list omits.

## Things for the owner and plan 15-11 to know

- An unfinished order that cannot be mapped at all (no order date, or a status word other than Open, In Progress or Completed) has no snapshot, so it is not in the private list or the unfinished counts. The fit check already reports such orders as "cannot map". The real data has only the three status words, so this should not matter, but a re-read finding another word would hide an unfinished order from this list.
- An unfinished order with no items has a zero subtotal, so CSPS does not count it as fully paid and the list shows it as owing with a zero balance.
- A legacy order marked deleted gets no snapshot, so it is counted under "Deleted orders" but not mapped. CONTEXT says a deleted order should import as a soft-deleted CSPS order; that mapping work belongs to a later plan, not this one.
- No real run was made (plan 15-11 runs it). No file under `_local/` was read or written by this plan; the tests write only to temporary folders that they remove.

## Known Stubs

None.

## Threat Flags

None. No new network, auth or file-access surface. The new private file goes through the existing `FindingsWriter` (link refusal, create-new). No `SaveChanges` is called on any context, and `Order.Import` runs in memory only.

## Self-Check: PASSED

- Files found: `LegacyOrderSet.cs`, `UnfinishedOrders.cs`, `UnfinishedOrdersTests.cs`.
- Commits found in this branch: 2c293b29, 679b7eda, 36189236, 3570de93, 399d7980.
