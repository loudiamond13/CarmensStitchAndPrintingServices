# Legacy data mapping

*Created: 2026-12-11T12:24:00-06:00 · Updated: 2026-12-11T12:24:00-06:00*

This page maps the old production database to the CSPS model (MIG-02, success criterion 3). It names tables, columns, rules and the owner rulings behind them. It holds no value, person's name, amount, address or credential. People appear only as "Legacy staff N". The repo is public.

## How to read this map

- **One table per legacy table.** Each has three columns: the legacy column, the CSPS target and the rule. The legacy column names come from `.planning/LEGACY-SCHEMA.md`, which lists every column of all 17 legacy tables.
- **CSPS target.** The CSPS table and column the value goes to, written `Table.Column`. A column that CSPS computes itself and the import never copies says so. A column that has no place in CSPS reads `Not migrated: <reason>`.
- **Rule.** The owner ruling (a D-number from `.planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md`) or the earlier 07.1 ruling that decides the row, and a short note.
- **Order of this page.** The tables come first, then the value rules that apply across tables, then the approval. Rules that need the owner's private review of real records (unfinished orders, staff pairs, the balance preview) are added in a later step, before the owner is asked to approve. Where a row points to such a rule, it says which heading will hold it.
- **Proposals and questions.** Anything that needs the owner's choice is written as a proposal with its options, the recommended one first. Nothing here decides for the owner.
- **Counts.** Counts come from the schema record. They are counts only.

## Scope and gate

- **What is mapped.** All 17 tables of the restored legacy database (`CSPS_Legacy_Restore`), 988 rows, every column. Each column ends up in a CSPS target or in `Not migrated:` with a reason.
- **What this page is not.** It is not the import. The import, the reconciliation report and the dress rehearsal belong to Phase 16. The run on the live database belongs to Phase 17.
- **The gate (success criterion 4).** No import code, no migration and no schema change is written until the owner approves this page with a dated entry in the Approval section. Phase 16 builds the import from the approved page.
- **No decision made here.** Every owner ruling used below was made earlier and is cited by its number. Anything not yet ruled is a proposal.

## Orders

One row per legacy `Orders` column (15). Legacy orders are 91 in the restored copy: none deleted, and every one has an order date, a name, an order type and a status.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `OrderId` | `Orders.Number` | D-01: the number is built as `ORD-{Manila year of OrderDate}-L{OrderId, 4 digits or more}`. The legacy id is not kept in a column of its own, because the number holds it. See Order numbers. |
| `OrderName` | `Orders.CustomerName` | Trimmed. Two names carry a space at an edge. The CSPS limit is 100 characters and the longest legacy name is 43. |
| `OrderDate` | `Orders.CreatedAtUtc` and `Orders.OrderDate` | D-05: the created time is the legacy order date, read as UTC (07.1 D-24). `Orders.OrderDate` is the same moment as a Manila date. Orders that share a created time get a small per-row offset. See Dates. |
| `TotalAmount` | Not migrated: CSPS computes `Orders.Total` from the items and discounts | D-06: the stored figure is compared with the computed one, never copied. Any difference stops the import. See Totals. |
| `Note` | `Orders.Notes` | Trimmed. An empty note means none. Two orders have none. The CSPS limit is 2000 characters and the longest legacy note is 12. Notes for deleted payments and discount givers are added to this field by a later rule (see Payments and Discounts). |
| `CreatedBy` | `Orders.CreatedById` | D-10 and D-18: a name that matches a CSPS staff member is used, otherwise the Legacy holder, shown as "Legacy import". The rule is written under Who and when columns. |
| `UpdatedBy` | `Orders.UpdatedById` | D-10 and D-18, as `CreatedBy`. One order has none. The legacy `Orders` table has no updated date, so the updated time rule is written under Who and when columns. |
| `DeletedBy` | `Orders.DeletedById` | D-18. It is empty on all 91 orders. A deleted order would import as a soft-deleted order (zero loss). See Who and when columns and Deleted records. |
| `IsDeleted` | `Orders.DeletedAtUtc` (set only for a deleted order) | No legacy order is marked deleted. If a re-read finds one, it imports as a soft-deleted CSPS order, so nothing is lost (15-CONTEXT facts, 2026-12-10). |
| `PaidAmount` | Not migrated: CSPS computes `Orders.PaidTotal` from the payments | D-06: compared, never copied. The legacy figure leaves out deleted payments (07.1 draft mapping). See Totals. |
| `TotalDiscount` | Not migrated: CSPS computes `Orders.DiscountTotal` from the discounts | D-06: compared, never copied. See Totals. |
| `TotalBalance` | Not migrated: CSPS computes `Orders.Balance` | D-06: compared, never copied. The old "open orders summary" subtracted discounts twice, so old profit figures are not a reference. See Totals. |
| `TotalExpenses` | Not migrated: CSPS computes `Orders.ExpensesTotal` from the order expenses | D-06: compared, never copied. See Totals. |
| `OrderTypeId` | `OrderItems.ProductTypeId` of every item of the order, through `OrderTypes` | The id has no declared link, so it is matched by value to `OrderTypes.OrderTypeId`. D-14: every legacy item takes the retired product type "Garments". CSPS has no product type on the order itself. See the OrderTypes table below. |
| `StatusId` | `Orders.Status` and one `OrderStatusChanges` row | Matched by value to `Statuses.StatusId`. OD-3: Open is Pending, In Progress is In Production, Completed is Completed. D-37 (07.1): one status history row per order. The owner's marks on unfinished orders (D-04) decide which unfinished orders import as Completed. Those rules are written under Order status and unfinished orders. |

## Value rules

Rules that apply to a whole group of rows. Each cites its owner ruling.

### Order numbers

D-01: each legacy order gets the number `ORD-{year}-L{legacy OrderId, 4 digits}`. The year is the Manila year of the legacy order date. For example, legacy order 42 dated in Manila in 2025 becomes `ORD-2025-L0042`. An id of five digits keeps all its digits (`ORD-2025-L12345`).

**What the CSPS code does with this form** (checked in plan 15-03, with tests; no change to `src/` was needed):

- **It fits and stays unique.** The number column holds up to 32 ASCII characters (`OrderNumber.MaxLength`) and has a unique index. The longest form, with a five-digit id, is 15 characters.
- **Import accepts it.** `OrderImportRules.Default` keeps `KeepLegacyNumber` on, so the import stores a number in any format up to 32 characters. The test `TrialImportTests.ALegacyNumberImportsAndLiftsNoYearCounter` imports two such orders into a real trial database with no "invalid number" and no "counter lifted" finding.
- **No counter moves.** The number allocator reads a number only if it parses as `ORD-{YYYY}-{NNNN}`. The letter L makes the legacy form fail to parse, so every per-year counter stays as it is and new orders keep their own sequence. This is exactly what D-01 asks for.
- **The year follows Manila time.** A stored time of 15:59:59 UTC on 31 December gives the old year and 16:00:00 gives the new one (`DraftMappingTests.TheYearFollowsTheManilaDateAtTheNewYearBoundary`). In the restored copy, 31 of the 91 order dates fall in that late-day shift.
- **No duplicate check (D-02).** The owner confirmed that staff have not re-entered any legacy order in CSPS by hand, so all 91 import. Two legacy orders with the same name and date both import, with different numbers (`DraftMappingTests.TwoOrdersWithTheSameNameAndDateBothMap`).

**Proposal P1: the audit display does not know the L form.** The code that shows audit entries (`AuditChangeLines`) reads an order number only when it parses as `ORD-{YYYY}-{NNNN}`. For a legacy order, audit entries lose their order number, and the delete, restore and permanent-delete entries of a legacy order are dropped from the audit view. Orders, payments and money are not affected. This change is not made now, because the gate forbids code before approval. It is written in full under Proposals when the map is completed. Options, recommended first:

1. **Teach the audit display the L form (recommended).** Phase 16 adds a display-only check that also accepts `ORD-{YYYY}-L{4 or more digits}`. The counter path stays unchanged. Why: it keeps D-01 as ruled and the audit view complete, and it can be undone.
2. **Leave the audit display as it is.** Legacy orders show no number in audit entries. Cheapest, but a Manager cannot trace a change to a legacy order by number.
3. **Reopen D-01 and use a digits-only number form.** Not recommended: D-01 is a one-way door, because the numbers are written into records and shown to staff and customers.

### Dates

- **Created time (D-05).** The created time of an order is its legacy order date. Stored times are read as UTC and shown in Manila time (07.1 D-24). All 91 order dates carry a time of day. `Orders.OrderDate`, the CSPS order date, is the Manila date of that same moment.
- **Ties (D-05).** Orders that share an exact created time get a small per-row offset in import order, so newest-first sorting stays stable (this settles the phase 10 IN-04 tie question). In the restored copy no two orders share an order date (0 groups), so the rule has nothing to separate today. It stays in case the live copy has ties. The size of the offset is a Phase 16 detail.
- **Status-changed time (D-05) needs a derived rule.** D-05 says "the best legacy date (completion, else last update)". The legacy `Orders` table has neither a completion date nor an updated date, so there is no column to read. Proposal: take the latest date found on the order's own parts (item created and updated dates, payment dates and updated dates, discount updated dates, expense dates and updated dates), never earlier than the order date, and use the order date if there is none. In the restored copy, 89 of 91 orders have a part dated after the order. Options, recommended first:
  1. **Latest part date (recommended).** It is the closest to "completion, else last update" that the data allows, and no part is ever dated before its order (0 cases).
  2. **The order's created time.** Simple, but every imported order then shows "status changed" at the moment it was made, even a completed one.
  3. **The import time.** Not recommended: it contradicts D-05, which asks for old dates.
- **Other dates.** Payment, expense and transfer dates keep their legacy values (D-18), read as UTC and shown as Manila dates. Discounts have no date at all (52 of 52 are empty), so they need a rule of their own, which is written with the other date rules for child rows.

### Totals

- **CSPS always computes (D-06).** For every legacy order, CSPS computes the subtotal, discount total, total, paid total, balance and expenses total from the order's imported parts. It never copies the legacy `TotalAmount`, `PaidAmount`, `TotalDiscount`, `TotalBalance` or `TotalExpenses`.
- **Any difference blocks.** If a stored legacy figure differs from the computed one, the real run stops and lists that order, by legacy id only, for the owner to rule on. It does not import around the difference. The report never prints an amount into a committed file.
- **Evidence so far.** The 07.1 fit check found no such difference. In the restored copy, no money value in any table has more than two decimal places, no money value is negative, and no completed order still shows a stored balance (0). The legacy columns hold four decimals (`money`), which CSPS stores at two (`decimal(18,2)`).
- **Old profit is not a reference.** The old "open orders summary" subtracted discounts twice (D-06). CSPS profit is computed afresh.
- **Zero loss.** The stored legacy figures stay in the restored copy and the reconciliation report, so a comparison can always be repeated.

## Approval

Waiting for the owner.

This map is not approved. It holds the table maps and the order rules only. The remaining rules, proposals and open questions are added before the owner is asked to approve. Until the owner writes a dated approval here, no import code, migration or schema change is written (success criterion 4), and the roadmap and requirement wording stays as it is.
