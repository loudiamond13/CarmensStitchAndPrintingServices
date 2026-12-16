---
phase: 16-legacy-data-import
plan: 11
subsystem: legacy-data-import
tags: [legacy-import, mapping, attribution, people, p9-notes]
created: "2026-12-16T00:30:00-06:00"
updated: "2026-12-16T00:30:00-06:00"

requires:
  - phase: 16-legacy-data-import
    provides: OrderImportSnapshot stamps (16-08), LegacyPeople and LegacyDates in the shared library (16-09), CompanyExpenseImport (16-10)
provides:
  - LegacyImportMapping.MapOrder, MapCompanyExpense and FindUnplacedRows (the approved LEGACY-MAPPING.md as pure functions)
  - LegacyValues, NoteLines, LegacyAttribution, TieOffsets, RowNote and the LegacyReasons key list
  - LegacyPeople.Pairs and Counts (15 D-46) and the person.deleted-account reason key
affects: [16-13, 16-14 refusal of changed people pairs, 16-15 plan step, 16-16 reconciler, 16-18 report]

actuals:
  tokens: 26000
  tasks: 3
  commits: 8
plan_head_before: 40a428a54ee5ffba131a7ccc15c6be7f18fde436
plan_head_after: fe3628edb20cc3ecb362490a5be81b27aad3afd1
commits: 8

tech-stack:
  added: []
  patterns:
    - "Mapping functions are pure: rows and a context in, a snapshot plus Transformed, Rejected and Explained notes out"
    - "RowNote holds a table name, a legacy id and a reason key only"
    - "Every mapped snapshot is fed to Order.Import in the tests"

key-files:
  created:
    - tools/Csps.Legacy.Shared/Mapping/LegacyImportMapping.cs
    - tools/Csps.Legacy.Shared/Mapping/MappedRows.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyValues.cs
    - tools/Csps.Legacy.Shared/Mapping/NoteLines.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs
    - tools/Csps.Legacy.Shared/Mapping/TieOffsets.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyImportMappingTests.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyAttributionTests.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyValuesTests.cs
    - tests/Csps.Legacy.Shared.Tests/NoteLinesTests.cs
    - tests/Csps.Legacy.Shared.Tests/MappingTestData.cs
  modified:
    - tools/Csps.Legacy.Shared/People/LegacyPeople.cs
    - tools/Csps.Legacy.Shared/Source/CatalogViews.cs
    - tools/Csps.LegacyFitCheck/Discovery/ConstraintCatalog.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs
    - tests/Csps.LegacyFitCheck.Tests/ConstraintCatalogTests.cs
    - tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs

key-decisions:
  - "The mapping keeps the planned type names (MappedOrder, MappedCompanyExpense, LegacyOrderParts). The fit-check draft mapping has types with the same names, so DraftMappingTests names LegacyDates by alias"
  - "MappedOrder carries a third list, Explained, for facts the map names (done flag dropped, deleted payment kept as a note), so they are neither transformed nor rejected"
  - "Note-line names for matched staff come from a StaffNames dictionary the caller supplies; the holder and anyone missing read Legacy import"
  - "Deleted payments are not parts of the imported order, so their dates do not move the 15 D-32 status time"

requirements-completed: [MIG-04, MIG-06, MIG-09, MIG-10]

coverage:
  - id: D1
    description: "Order 42 dated in Manila 2025 gets ORD-2025-L0042, 12345 keeps five digits, the year follows the Manila date at the new-year boundary, and orders 41 and 42 with the same name and date both map to different numbers"
    requirement: MIG-04
    verification:
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/LegacyImportMappingTests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "Payer text of 500 characters is kept in the payment note and 501 is a rejected row; a kept and a deleted payment give a Cash payment and one note line; blank PaidTo gives the holder and blank PaidBy gives no note; non-ASCII payer text is kept exactly; money zeros are listed as transformed and a nonzero extra decimal is rejected"
    requirement: MIG-09
    verification:
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/LegacyImportMappingTests.cs"
        status: pass
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/LegacyValuesTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every record kind gets the approved creator and times; 16 D-36 (name without time, time without name, neither); ties get one millisecond each in legacy id order; one status row at the latest part time"
    requirement: MIG-10
    verification:
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/LegacyAttributionTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "The P9 note lines read exactly as approved, and notes over 2000 characters after the lines are a rejected row"
    requirement: MIG-09
    verification:
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/NoteLinesTests.cs"
        status: pass
    human_judgment: false
  - id: D5
    description: "LegacyPeople exposes the pairs (with the match rule) and the counts, gives a deleted account its own reason key, and the parity test asserts every input"
    requirement: MIG-06
    verification:
      - kind: unit
        ref: "tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs"
        status: pass
    human_judgment: false

duration: about 40 minutes
completed: 2026-12-16
status: complete
---

# Phase 16 Plan 11: The approved legacy mapping as tested pure functions Summary

*Created: 2026-12-16T00:30:00-06:00 · Updated: 2026-12-16T00:30:00-06:00*

**The approved LEGACY-MAPPING.md is now code in the shared library: legacy rows go in, an `OrderImportSnapshot` with P3 attribution or a `CompanyExpenseImport` comes out, with "transformed", "rejected" and "explained" notes. LegacyPeople now exposes its pairs and counts for the D-46 refusal.**

## What was built

- **Order mapping (MIG-04, MIG-09).** `LegacyImportMapping.MapOrder` builds the number `ORD-{Manila year}-L{id, 4 digits or more}`, maps Open to Pending, In Progress to In Production and Completed to Completed, makes Garments items by legacy item id, Cash payments by legacy payment id (receiver from `LegacyPeople`, payer text in the note), Fixed discounts and Others order expenses. It reads no stored legacy total.
- **Values (16 D-02).** `LegacyValues.Money` and `LegacyValues.Text` are the only automatic fixes: trim the edges, and keep money at two decimals when the rest are zeros. A nonzero third or fourth decimal, text over its limit, or empty required text is a rejected row.
- **P9 note lines (15 D-34, D-54).** `NoteLines` writes `Legacy payment removed: Oct 6, 2026, ₱1,250.00, received by {name}, removed by {name}.` and `Legacy discount "{reason}" given by {name}.` The date and peso forms are written out in code, not read from the machine culture, so the rehearsal and the live run cannot differ. Notes are the trimmed original, then removed-payment lines by payment id, then discount lines by discount id, joined by line breaks; over 2000 characters is `notes.too-long`.
- **Who and when (MIG-10).** `LegacyAttribution` follows the approved tables and 16 D-36. `TieOffsets.Assign` gives tied orders one millisecond each in legacy id order. One status history row is made at the latest part time (15 D-32), by the matched updater or the holder.
- **Company expenses.** `MapCompanyExpense` makes the `CompanyExpenseImport` with company Others, the Manila date, the matched payer and the holder as creator.
- **Rows with no order.** `FindUnplacedRows` rejects an order expense with no order or an order outside the set (`expense.no-order`), and items, payments and discounts whose order is outside the set.
- **Extra items from the code review and the owner's rulings:**

| Item | Outcome |
|---|---|
| D-46 / WR4-02 | `LegacyPeople.Pairs` (legacy user to staff id with the match rule and role check) and `Counts` are exposed, with facts that a display-name match and a role-flagged pair show in the counts. The refusal itself is for 16-14 |
| WR4-03 | The parity test asserts every input against the resolver and the same routing `BalancePreview.Route` uses (the resolver finds the legacy user, the proposal pairs it to staff, anything else is the holder). `Route` is a local function inside the fit-check, so the test repeats its three lines instead of calling it |
| IN4-01 | `person.deleted-account` is its own reason key, set when a legacy user's only fit is a deleted staff account. `person.unmatched` stays for a user nobody fits |
| IN4-02 | The foreign key catalog query joins `sys.schemas` and keeps only `dbo` tables and `dbo` constraints, by schema id. New fact with a second schema that reuses a `dbo` constraint name. This touched `ConstraintCatalog.cs` (fit-check) and `CatalogViews.cs` (shared), not `StaffReader`, `LiveCopyReader` or the Infrastructure csproj |
| IN4-05 | New facts: deleted plus active account on one email, user name equal to a staff email, display-name match (two inputs), deactivated beside deleted, staff with no email and blank names, a legacy user with a blank email |
| D-45 P2-01 | The attribution mapping yields values that pass the four tighter rules for ordinary data (a test checks default created time, `Guid.Empty`, update time without updater, and update before creation). One case the mapping alone cannot fix is listed below |

## Task Commits

1. `195eecdd` fix(16-11): LegacyPeople shows its pairs and counts and names deleted accounts
2. `72441813` fix(16-11): the foreign key catalog reads only the dbo schema, by schema id
3. `813e20aa` test(16-11): tracer tests (RED)
4. `17e81ad5` feat(16-11): tracer, a legacy order with items and payments maps to a snapshot the domain accepts
5. `367a2ce6` test(16-11): who-and-when tests (RED)
6. `ca47626f` feat(16-11): creators, times, ties and the status row
7. `25e45f3a` test(16-11): values, notes and rejection tests (RED)
8. `fe3628ed` feat(16-11): values, P9 note lines, discounts, expenses and every rejection class

## TDD Gate Compliance

- **RED, tracer and Task 3:** the new tests did not compile (`CS0117`/`CS0103`: `LegacyImportMapping.MapOrder`, `TieOffsets`, `LegacyValues`, `NoteLines.DiscountGiver` and others did not exist yet). As in 16-08, `gsd_run check tdd-red-evidence` was not run: it has no adapter for xUnit v3 MTP output, and these are planned missing-API failures.
- **RED, Task 2:** the tests compiled and 22 of 25 failed on assertions (for example the snapshot had no `Attribution`). The 3 that passed were the two tie tests (pure `TieOffsets`, written in the tracer) and one test that was passing only because its lists were empty; I fixed that test to assert the list has 4 stamps before the RED commit.
- **RED, extras:** IN4-02's new fact failed on an assertion before the fix: `should have single item but had 2 items`, the second being the other schema's foreign key. The `LegacyPeople` facts failed to compile (`DeletedAccount`, `Pairs`).
- **GREEN:** tracer 12 of 12, Task 2 plus tracer 37 of 37, Task 3 four classes 112 of 112.
- **Tracer gate:** the tracer's verify command was re-run end to end (12 of 12) before Task 2 started. Auto mode was not needed; the verify was automated only.
- No REFACTOR commit.

## Evidence

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 Warning(s), 0 Error(s).
- `dotnet format Csps.slnx --verify-no-changes`: exit 0.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests`: total 253, failed 0, succeeded 253 (131 at the start of wave 4 review, 141 after the people and catalog work).
- `dotnet test --project tests/Csps.ArchitectureTests`: total 638, failed 0, succeeded 638.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests`: total 507, failed 0, succeeded 505, skipped 2 (the 2 skips were already skipped tests, not mine). Its `ConstraintCatalogTests` class is 15 of 15.
- Acceptance greps: `Order.Import(` in the mapping tests is 1 (at least 1); the five legacy total names in non-comment lines of `LegacyImportMapping.cs` is 0; `Legacy payment removed: ` in `NoteLines.cs` is 2; `order.deleted` appears in `MappedRows.cs`.
- Preflight ran before the database tests: no port in use, no other project's test processes.
- gitleaks: no leaks on any of the 8 commits. Test data is made up (`@example.invalid`, Ada, Bea, Cy, fixed GUIDs).

## Deviations from Plan

**1. [Rule 3 - Blocking] Name clash with the fit-check draft mapping.** `Csps.LegacyFitCheck.Mapping` already has `MappedOrder`, `MappedCompanyExpense` and `LegacyOrderParts`. Plan 16-15 names the new ones, so I kept them and changed `DraftMappingTests.cs` to name `LegacyDates` by alias instead of importing the whole shared Mapping namespace. Commit `fe3628ed`.

**2. [Rule 2 - Missing] A third result list, `Explained`.** The plan said the done flag is "an explained note, not transformed or rejected", and 16 D-12 also names the deleted payments. `MappedOrder` carries `Transformed`, `Rejected` and `Explained`.

**3. [Rule 2 - Missing] Reject classes the plan did not list, all stop-the-run under 16 D-01:** `text.required` (empty customer name, item description or discount reason, which the domain refuses anyway), `expense.company-has-order`, `item.no-order`, `payment.no-order`, `discount.no-order`, and `order.no-date` as its own key.

**4. Commit trailer.** The plan text says "Claude Opus 5.5"; the running model is Sonnet 5.5, so the trailer says that, as the dispatch asked.

## For the owner

These are gaps or choices in the approved map. I did not invent a rule; each is the smallest reading, easy to change in one place. Recommended answer first.

1. **Every money row will be listed as "transformed" on real data.** The legacy columns are SQL `money`, which reads at four decimals (for example `450.0000`), so the "zeros past two decimals" fix fires on every item price, payment, discount and expense. The plan and the map ask for exactly this ("listed as transformed"). Recommended: keep it in the code, and have the report (16-16, 16-18) show it as one count per entity, not one line per row. Alternative: ask for a ruling that this lossless fix is not listed.
2. **Names in the note lines for matched staff.** The map says the name "comes from the D-07 match or reads Legacy import", but not which name form. The mapping takes a dictionary of staff display names from its caller. Recommended: "First Last" from the staff list, built by plan 16-15. Today only one person (Legacy staff 5) could appear.
3. **Do deleted payments count toward the order's status-changed time (15 D-32)?** The map says "payment dates" of the order's own parts. I left deleted payments out, because they are not parts of the imported order. Recommended: leave them out. It affects at most the 3 orders with a deleted payment. If you want them counted, it is one line in `LegacyAttribution.StatusChangedAt`.
4. **A discount that has its own date.** The plan says a discount is created at its order's created time. The map says 15 D-18 keeps the legacy date and D-33 applies when it is empty. I used the discount's own date when it has one. All 52 real discounts are empty, so today's data is the same either way.
5. **A company expense that also names an order, and the other no-order classes.** The map says all 189 company expenses have no order, and does not say what happens otherwise. I reject it (`expense.company-has-order`). Same for an item, payment or discount whose order is not in the set. Recommended: keep rejecting. None exists in the restored copy.
6. **16-14's tighter stamp rules and one case the mapping cannot fix.** The mapping gives a creator, a created time, an updater only with an updated time, and an update at or after creation for ordinary rows. It cannot fix a legacy row whose own `UpdatedDate` is earlier than the time the row gets as its creation (an item's created date or its order's created time; a payment's date; an expense's spent date). Changing a legacy date would break 16 D-02, so the mapping passes the values through and the tighter check in 16-14 would stop the run for that row. The restored copy has 1 expense with an update time and none on items, payments or discounts, so at most one row is at risk. I did not read the real data. Recommended: let the 16-14 check report it by legacy id, and rule on it if it ever fires. The open question in D-45 (a part's created time against its order's) is untouched.
7. **Tied orders.** Each gets one millisecond per earlier tied order. Legacy `datetime` stores about 3 ms steps, so a tie group of four or more could in theory reach the next distinct stored time. The restored copy has no ties at all.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path, file access or schema change. T-16-22: only trimming and two-decimal storage are automatic, both listed, and every snapshot in the tests goes through `Order.Import`. T-16-23: `RowNote` holds a table, an id and a reason key only (a test checks the type shape and that a note never contains the row's text or amount). T-16-24: attribution follows the approved tables, with D-36 and the holder fallback tested. T-16-SC: no package added or bumped.

## Self-Check: PASSED

- FOUND: all 11 new files and 6 modified files listed in the frontmatter.
- FOUND commits (ancestors of HEAD): 195eecdd, 72441813, 813e20aa, 17e81ad5, 367a2ce6, ca47626f, 25e45f3a, fe3628ed.
