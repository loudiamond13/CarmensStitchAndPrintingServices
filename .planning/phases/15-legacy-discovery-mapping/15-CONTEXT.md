# Phase 15: Legacy Discovery & Mapping - Context

*Created: 2026-12-10T19:18:00-06:00 · Updated: 2026-12-12T09:45:00-06:00*

**Gathered:** 2026-12-10
**Status:** Ready for planning

<domain>
## Phase Boundary

Phase 15 delivers two documents and an approval, and no import code:

1. A read-only study of the verified legacy `.bak` in the local restore `CSPS_Legacy_Restore`, written up as `.planning/LEGACY-SCHEMA.md` (MIG-01).
2. `.planning/LEGACY-MAPPING.md`, which maps every legacy table and column to the CSPS model or to "not migrated: reason" (MIG-02). It builds on the provisional `07.1-DRAFT-MAPPING.md` and applies the rulings below.
3. The owner's dated approval of LEGACY-MAPPING.md. No ETL code is written before it (roadmap success criterion 4).

The import itself, the reconciliation report and the dress rehearsal belong to Phase 16. The run on the live database belongs to Phase 17.

</domain>

<decisions>
## Implementation Decisions

### Already settled (carried forward, do not re-ask)
- **C-28:** the restore is `CSPS_Legacy_Restore` on `(localdb)\MSSQLLocalDB`, never over `CSPS_Dev` (01 D-06).
- **C-1:** many discounts per order (07 D-15). **OD-3:** seven statuses. Legacy "Open" maps to Pending, "In Progress" to In Production and "Completed" to Completed (07 D-01, 07.1 draft mapping).
- **OD-4:** orders that are already overpaid import as they are, showing a customer credit (07 D-14). The real data has none.
- **OD-7:** customer details live on each order (07 D-21). **C-14:** due date required, with an import exception. All 91 legacy orders have no due date and no contact number, and both import exceptions are kept (07 D-22, 07.1 D-41).
- **Dates:** stored times are read as UTC and shown in Manila time (07.1 D-24).
- **From the 7.1 rulings:** payer text goes into the payment notes (D-32). The discount giver becomes a note (D-36). The 3 deleted payments become notes (D-35). Items with a done flag (2) are dropped with a reconciliation note (D-38). One status history row is written per order (D-37). The discount cap stays in code only (D-27). No new import relaxation (D-42).
- **Legacy names in committed docs:** table and column names may be committed (07.1 D-26). Values, people's names, emails, phones, notes and amounts may not.

### Order numbers and old orders
- **D-01:** Each legacy order gets the number **`ORD-{year}-L{legacy OrderId, 4 digits}`**, for example `ORD-2025-L0042`, where the year is the Manila year of the legacy order date. It can never clash with a CSPS-issued number, and the per-year counter for new orders is not touched. LEGACY-MAPPING.md must check that the CSPS order-number column and its validation accept this form, and propose the change if they do not. Replaces the trial scheme of 07.1 D-25 and settles C-15 for legacy data. (owner, 2026-12-10) — **Reversibility:** one-way — the numbers are written into imported records and shown to staff and customers.
- **D-02:** **No duplicate check.** The owner confirms staff have not re-entered any legacy order in CSPS by hand, so every legacy order is imported. (owner, 2026-12-10)
- **D-03:** **Unfinished legacy orders import as live orders**, like any CSPS order. Staff can add payments, change status and finish them in CSPS, and they count on the dashboard. (owner, 2026-12-10)
- **D-04:** **The owner reviews the unfinished orders first.** The real data has 60 unfinished orders: 58 "In Progress" (33 fully paid, 25 owing money) and 2 "Open" (both owing). Before approving the mapping, the owner gets a private list in `_local/` only (legacy id, order date, status, balance; no customer names) and marks any that are really done. Those import as Completed, and the rest stay live under D-03. The owner's marks become a dated ruling that the mapping cites by legacy id. (owner, 2026-12-10)
- **D-05:** **Old dates drive created and status-changed times** (D-111, P10-BL-01). Each order's created time is its legacy order date. Its status-changed time is the best legacy date (completion, else last update). Orders that share a created time get a small per-row offset in import order, so newest-first sorting is stable (settles the phase 10 IN-04 tie question). (owner, 2026-12-10)
- **D-06:** **Totals: CSPS always computes, and any difference blocks.** If a legacy order's stored TotalAmount, PaidAmount, TotalDiscount, TotalBalance or TotalExpenses differs from what CSPS computes from its parts, the real run stops and lists that order for the owner to rule on. The 7.1 fit check found no such differences. The old "open orders summary" subtracted discounts twice, so old profit figures are not a reference. (owner, 2026-12-10)
- **Facts from 2026-12-10 (counts only):** 31 Completed orders, all fully paid, so no "completed but unpaid" ruling is needed. No legacy order is marked deleted. If a re-read finds one, it imports as a soft-deleted CSPS order (zero loss).

### Staff, attribution and money on hand (OD-15 final, MIG-09, MIG-10)
- **D-07:** **Received by and Paid by: match real staff.** A legacy user who is a CSPS staff member today is credited to their CSPS account (confirms 07.1 D-33). LEGACY-MAPPING.md lists each legacy-to-CSPS pair by pseudonym ("Legacy staff 1" and so on), and the real pairs are in a `_local/` list the owner confirms. Unknown names, blank names and unmatched users go to the hidden "Legacy / unassigned" holder (07 D-37). This applies to payments, order expenses, company expenses and the from and to sides of transfers. (owner, 2026-12-10)
- **D-08:** **Role rule for matching:** legacy **Company maps to CSPS Manager**, and legacy **Employee maps to CSPS Admin**. Legacy Admin maps to staff (07.1 D-33). Real data has 5 legacy users: 4 Admin, 1 Company, 0 Employee, 0 Manager. Matched by user name, the Company account appears in no payment, expense or transfer. LEGACY-SCHEMA.md should also check whether records name people by display name instead of user name. (owner, 2026-12-10)
- **D-09:** **No new accounts.** The import creates no CSPS user, carries over no password and sends no "set your password" email. Matched people already have CSPS accounts, and everyone else is covered by the Legacy holder. This narrows MIG-06 and Phase 16 success criterion 3 (users); the roadmap wording is amended in planning. (owner, 2026-12-10) — **Reversibility:** reversible — accounts could still be added later by an Admin.
- **D-10:** **Created by and updated by:** a legacy CreatedBy or UpdatedBy name that matches a CSPS staff member is used. Otherwise the record shows **"Legacy import"**, which **reuses the existing Legacy holder record** (07 D-37, settles MIG-10), so no new hidden record is made. **Updated at keeps the legacy updated time.** (owner, 2026-12-10)
- **D-11:** **Legacy money counts in money on hand, all of it.** Imported payments, refunds (none known), order expenses and company expenses count toward the matched staff member's money on hand. The **6 legacy money transfers import as CSPS transfers** (from and to matched by D-07). Settles the OD-15 money-on-hand question. (owner, 2026-12-10) — **Reversibility:** costly — staff balances change at import, and undoing it means removing imported money records after staff have worked from the new balances.
- **D-12:** **No opening balances.** Money on hand counts only recorded records, as today. (owner, 2026-12-10)
- **D-13:** **Private balance preview before approval.** Phase 15 produces, in `_local/` only, each staff member's money on hand now and after the import. The "now" figures come from the live CSPS backup the Dec 3 live backup in `_local/` (file name not recorded here: it carries the host database id); the owner confirms nothing has been recorded since Dec 3. It is restored read-only under a `CSPS_`-prefixed name chosen in planning (never `CSPS_Dev`, never a `BetsLLC_*` name) and dropped afterwards. No amounts or names are committed. (owner, 2026-12-10)

### List values
- **D-14:** **Product type "Garments":** all 202 legacy items use it. Add **"Garments" as a retired product type** so old items keep their word and can be filtered, but it never appears in the picker. Settles 07.1 D-30. LEGACY-SCHEMA.md also records the second OrderTypes row and whether any order uses it. (owner, 2026-12-10)
- **D-15:** **Payment method:** the 152 legacy payments with no method import as **Cash**. Settles 07.1 D-31. (owner, 2026-12-10) — **Reversibility:** costly — it is a guess written into the records and the payment-method reports.
- **D-16:** **Expense categories:** all 455 legacy expenses (189 company, 266 order) import as **"Others"**, with no further sorting. Staff may recategorize later with the normal edit screens. Settles 07.1 D-34. (owner, 2026-12-10)

### Leftovers
- **D-17:** **The 3 legacy order images are left out** and listed in the reconciliation report. They sit in the old system's Cloudinary account (ImageUrl plus PublicId). This narrows MIG-05 and Phase 16 success criterion 3 (images); the roadmap wording is amended in planning. (owner, 2026-12-10)
- **D-18:** **The 16 who-and-when columns left by 7.1 (D-39)** follow D-10: CreatedBy, UpdatedBy and DeletedBy are matched or become "Legacy import". CreatedDate, UpdatedDate, DiscountDate, UpdateDate and TransferDate keep their legacy values (read as UTC, D-24). DeletedBy on a deleted payment goes into that payment's note. The 3 "cannot map" columns (IsDone, DiscountedBy, StatusCategory) stay as ruled in 7.1 (dropped with a note, or kept as a note). (owner, 2026-12-10)

### Source backups
- **D-19:** The legacy source is `_local/legacy-20261006.bak` (SHA-256 starts `c9100fb0a39086fc`, matching the Phase 3 receipt). The control-panel download of 2026-10-06 in `_local/` is the same file (same checksum). Neither ever leaves `_local/`. (verified 2026-12-10)

### Owner rulings during execution
- **D-20:** **The restores are also marked read-only by the database engine** (Q8, P10). Restore-LegacyReceipt.ps1 and the live-copy restore script get a tested switch that marks the copy read-only right after restore. This adds a layer that refuses writes from any program, not only the discovery tool. Setting it briefly empties the query plan cache of the shared LocalDB instance, so TheBETSLLC recompiles its next queries; no data changes. A later re-restore must use the switch again. Plan 15-04 adds the switch. (owner, 2026-12-11) **Reversibility:** reversible: the switch can be dropped later, and it writes no data.
- **D-21:** **The Dec 3 live copy uses CSPS_RestoreDrill** (Q9, D-13). The private balance preview restores the live backup under the existing drill name with the existing Restore-BackupDrill.ps1 script, which already restores, checks and drops that one name. The discovery tool allows only this database for the live copy (plan 15-07). A restore drill and the preview cannot run at the same time. (owner, 2026-12-11) **Reversibility:** reversible: the name can change later, and the copy is dropped after the preview.
- **D-22:** **The privacy refusal names the section, never the value** (plan 15-12 blocker). The real `schema` run was refused because a stored value matched a word the facts print. A small fix makes the refusal say which facts section clashed, with no value, count of letters or position. The owner then approves any harmless word for the allow-list by name. The check stays strict otherwise. 15-12 resumes after the fix. (owner, 2026-12-11) **Reversibility:** reversible: the message text can change later; no data is written.
- **D-23:** **The schema facts' Database section words join the allow-list** (D-22 follow-up). The rerun named section `Database`. That section prints only fixed words the tool writes itself (Database, Tables, Total, rows, Write, evidence, unchanged, Compatibility, level, Read-only), the restore name and three numbers. These 10 words are added to the schema renderer's fixed vocabulary, since they print whatever the data holds. Every other check stays strict. (owner, 2026-12-11) **Reversibility:** reversible: words can be removed; no data is written.
- **D-24:** **Re-mark the restore read-only and re-check before each real run** (anomaly). CSPS_Legacy_Restore showed `read-only: no` after 11:15 on 2026-12-11, although it showed `yes` earlier and nothing in this repo turns the flag off. The cause is unknown (another program on the shared instance). The D-20 switch was run again (`CSPS_Legacy_Restore: present (read-only: yes)`), and every real run checks `-Status` first and stops if it says `no`. (owner, 2026-12-11) **Reversibility:** reversible, as D-20.
- **D-25:** **The rest of the Database section's fixed words join the allow-list** (D-23 follow-up). The third real run was still refused in section `Database`. The only fixed text left there is the restore name words and the read-only line: CSPS, Legacy, Restore, Read, only, yes. All six are added to the schema renderer's fixed vocabulary. The three numbers stay checked (number-only values under 7 digits are already skipped). (owner, 2026-12-11) **Reversibility:** reversible: words can be removed; no data is written.
- **D-26:** **Accept the 2026-12-11 schema facts file although the engine read-only flag was off during that run** (D-24 stop). The run exited 0 with write evidence unchanged, so the tool's own read-only layers held; only the D-20 engine layer was missing. LEGACY-SCHEMA.md is written from `schema-facts-20261211-180740.md` with no new run, and says so in plain words. The flag was re-applied afterwards. The LocalDB error log shows the flag is lost when the instance restarts (11:19 and about 12:03), with no READ_WRITE command; the likely cause is that programs inside and outside the Claude app keep separate LocalDB settings. Confirming that cause is a follow-up before plan 15-11's real runs. (owner, 2026-12-11) **Reversibility:** reversible: the doc can be regenerated from a new run.
- **D-27:** **Plan 15-11's real runs: check, re-mark, accept** (extends D-24 and D-26). Before and after each real run, `Restore-LegacyReceipt.ps1 -Status` is checked. If the read-only flag was dropped (a LocalDB restart), it is re-applied with the D-20 switch and the run is accepted when its write evidence says unchanged, because the tool's own read-only layers held. Each case is noted in the record. (owner, 2026-12-11) **Reversibility:** reversible: a run can be repeated.
- **D-28:** **Unfinished-order marks (D-04)**: the owner marked no unfinished order as done, so none of the 60 unfinished orders (58 In Progress, 2 Open) is marked and all 60 stay live. The mapping has no legacy ids to cite for this. (owner, 2026-12-11) **Reversibility:** reversible: a mark can be added later and the review repeated.
- **D-29:** **Owing orders marked done (Q2)**: asked, and the owner chose Delivered as the status rule should an owing order ever be marked done. No order is affected now. (owner, 2026-12-11) **Reversibility:** reversible: the rule can be changed before any order is marked.
- **D-30:** **People pairs confirmed (D-07)**: the owner confirmed the pairs, with 0 overrides and no overrides file written. Legacy staff 1, 2, 3 and 4 go to the Legacy holder; Legacy staff 5 is matched by email. Ambiguous was 0. (owner, 2026-12-11) **Reversibility:** reversible: an overrides file can be added and the review repeated.
- **D-31:** **Balance preview reviewed (D-13)**: the owner reviewed the preview and confirmed nothing was recorded in the live system since the Dec 3 backup. The live copy was then dropped, and the second `-Drop` printed "Nothing to drop." (owner, 2026-12-11) **Reversibility:** reversible: the live copy can be restored from the Dec 3 backup again.
- **D-32:** **Status-changed time of an order (Q1, D-05, D-10)**: the latest date found on the order's own parts (items, payments, discounts, expenses), never earlier than the order date, else the order date. (owner, 2026-12-11)
- **D-33:** **Created time and updated stamp of a record with no legacy time (Q3, D-05, D-18, MIG-10)**: an item or a discount takes its order's created time. A payment, an expense or a transfer takes its own date (payment date, spent date, transfer date). A record gets an updated stamp only when the legacy row has an updated name or an updated time. (owner, 2026-12-11)
- **D-34:** **Where the note for a deleted payment or a discount giver goes (Q4, D-18)**: a line in the order's notes (proposal P9). (owner, 2026-12-11)
- **D-35:** **Who made the status-history change (Q5, 07.1 D-37)**: the matched `Orders.UpdatedBy`, else "Legacy import" (the Legacy holder). (owner, 2026-12-11)
- **D-36:** **Transfers whose two sides are both the Legacy holder (Q6, D-11)**: skip the 6, with a reconciliation note listing each by legacy id. The rows stay in the restored copy and the report, and D-12 (no opening balances) stays true. (owner, 2026-12-11)
- **D-37:** **P6 and P2 (Q7)**: approve P6 as written, and approve P2 for Phase 16 on the condition that its security review passes before anything is imported. (owner, 2026-12-11)
- **D-38:** **The roadmap and requirement wording (Q10)**: every row of the wording table is approved as written (MIG-03, MIG-04, MIG-05, MIG-06, MIG-09, MIG-10, Phase 16 goal, Phase 16 SC2, Phase 16 SC3, Phase 16 owner-decision bullets, Phase 17 SC3). (owner, 2026-12-11)
- **D-39:** **Payments that get the method Cash (Q11, D-15)**: Cash applies to the 152 payments that import. The 3 deleted payments are not imported as payments, so they need no method. (owner, 2026-12-11)
- **D-40:** **The done flag on items (Q12, 07.1 D-38)**: follow the draft mapping. The 2 items import, and only the flag is lost and listed in the report. (owner, 2026-12-11)
- **D-41:** **The second OrderTypes row (Q13)**: leave it out, so CSPS gets no unused product type. (owner, 2026-12-11)
- **D-42:** **The size of the per-row offset for ties (Q14, D-05)**: left to Phase 16, which tests it with a made-up tie. (owner, 2026-12-11)
- **D-43:** **People matching and deactivated or deleted CSPS accounts (Q15)**: flag it. The match stays, the private pairs list marks the account as inactive, and the owner confirms it with the pairs, as D-30 did. (owner, 2026-12-11)
- **D-44:** **Edge cases the review figures leave out (Q16)**: the Phase 16 reconciliation reports each of them as its own line, so nothing is silent. (owner, 2026-12-11)
- **D-45:** **How money rows are matched to people in the preview (Q17)**: confirmed as the matching rules for the import too. (owner, 2026-12-11)
- **D-46:** **P1, the audit display accepts the L form of the order number**: option 1, teach the audit display the L form. Phase 16 adds a display-only check that also accepts `ORD-{YYYY}-L{4 or more digits}`; the counter path stays unchanged. (owner, 2026-12-11) **Reversibility:** reversible.
- **D-47:** **P2, the save path keeps stamps that an import sets**: approved as written, on the condition from D-37 that its security review passes before anything is imported. It needs a SEC-08 requirement amendment, a security review and new tests. (owner, 2026-12-11) **Reversibility:** costly after import, because imported data then carries the stamps.
- **D-48:** **P3, import attribution on the order snapshot and its children**: approved as written. (owner, 2026-12-11) **Reversibility:** reversible before import.
- **D-49:** **P4, import paths for money transfers and company expenses**: approved as written. The map notes that the 6 transfers cannot import as a transfer (Q6, D-36) and that the company expense path is needed for the 189 company expenses. (owner, 2026-12-11) **Reversibility:** reversible before import.
- **D-50:** **P5, the holder reads "Legacy import" on Recorded by and Last changed by**: approved as written. (owner, 2026-12-11) **Reversibility:** reversible.
- **D-51:** **P6, a nullable LegacyId on company expenses and money transfers**: approved as written. The map states that if the 6 transfers are skipped (Q6, D-36), `MoneyTransfers.LegacyId` is not needed. (owner, 2026-12-11) **Reversibility:** an additive schema change: nullable, not a drop, a rename or a lossy change. No migration is written in Phase 15.
- **D-52:** **P7, "Garments" is created and retired by the import step**: approved as written. (owner, 2026-12-11) **Reversibility:** reversible.
- **D-53:** **P8, the seeded Cash and Others entries are reused**: approved as written. (owner, 2026-12-11) **Reversibility:** reversible.
- **D-54:** **P9, deleted payments and discount givers become order-note lines**: approved as written. (owner, 2026-12-11) **Reversibility:** reversible before import.
- **D-55:** **LEGACY-MAPPING.md approved**: the owner approved the whole map with every recommended option, and each proposal as written (D-32 to D-54). No import code existed at approval: the SC4 check passed before the gate was shown (no `tools/Csps.LegacyMigration` folder, no change under `src/`, no unexpected `tools/` change, no new project file; tool-source tests total 90, failed 0). Phase 16 builds the import from the approved map. (owner, 2026-12-11)
- **D-56:** **Phase 16 SC2 wording applied**: the approved SC2 text replaces the two roadmap bullets on legacy keys and the per-year counters, since the map quoted them as one line. Legacy orders get `ORD-{year}-L{id}` and the counters stay untouched. (owner, 2026-12-11)
- **D-57:** **MIG-10 created time aligned with D-33**: MIG-10 no longer says "the import time" for a record with no legacy time. An item or a discount takes its order's created time; a payment, an expense or a transfer takes its own date. (owner, 2026-12-11)
- **D-58:** **Deleted CSPS accounts are never matched; inactive ones are flagged (review WR-03, narrows D-43)**: the people match leaves deleted Admin and Manager accounts out of its indexes. An inactive account can still be matched, and the private pairs file marks it "account inactive" for the owner to confirm. (owner, 2026-12-11) **Reversibility:** reversible: no data is written.
- **D-59:** **One people matcher for the preview and the trial import (review WR-02, follows D-45)**: the trial mapping uses the same matcher as the balance preview (user name, then a unique display name), so the preview always agrees with the import. (owner, 2026-12-11) **Reversibility:** reversible: no data is written.
- **D-60:** **The fit-check tool may read legacy first and last names for people matching (D-59 follow-up)**: option 1. The 7.1 read model adds FirstName and LastName, the shared resolver moves to `Mapping` so the preview and the trial mapping both call it, the names join the fit-check privacy values, and the pinned column test and `docs/operations/legacy-fit-check.md` are updated. A display name shared by two legacy users goes to the Legacy holder in both paths. Names stay in memory and are never printed or written to a committed file. (owner, 2026-12-11) **Reversibility:** reversible: no data is written.
- **D-61:** **Review fix follow-ups (WR-01 and WR-02)**: all four as suggested. (1) The summary label for skipped transfers becomes "Legacy transfers skipped (same account on both sides)". (2) The summary prints the payments left out and the order expenses with no date left out. (3) The preview also leaves out order expenses on orders that will not import. (4) The private unfinished list keeps the sentence "The draft mapping cannot place these orders, so they are not in the table above." (owner, 2026-12-12) **Reversibility:** reversible: no data is written.
- **D-62:** **Accepted risk AR-15-02 (security audit, T-15-23)**: the owner accepts that the discovery tool reads real staff names into memory only, to classify rows and feed the privacy check. Nothing is written or logged, and the tool has no logging (`ToolSourceRulesTests`). Recorded in 15-SECURITY.md. (owner, 2026-12-12) **Reversibility:** reversible: no data is written.
- **D-63:** **Phase 15 goal reworded as a user story (UAT, MVP mode)**: the ROADMAP goal now reads "As a shop owner, I want to approve a complete, written map of how every legacy table and field fits the new schema, so that no import code is written before the mapping is agreed." Same meaning as before. "As a shop owner" (not "As the owner") because the user-story check requires "As a". The wording lets `/gsd-verify-work 15` run with MVP framing. (owner, 2026-12-12) **Reversibility:** reversible: wording only.
- **D-64:** **Named raw-SQL exceptions (review IN-01, extends 07.1 D-86)**: two more spots may hold raw SQL. (1) `FakeLegacyRestore.ExecuteTestSqlAsync` in `tests/Csps.LegacyFitCheck.Tests/Fakes`, used only on throwaway `CSPS_Test_{guid}` databases to set up drift. (2) The T-SQL in `tools/scripts/Restore-BackupDrill.ps1` and `tools/scripts/Restore-LegacyReceipt.ps1` (restore, drop, set read-only, integrity check, read-only selects), which no ORM can do. A new rule test fails when raw SQL calls appear anywhere else under `tests/` (outside these spots and the D-86 `ReadOnlyGuardTests`). (owner, 2026-12-12) **Reversibility:** reversible: an exception can be withdrawn.
- **D-65:** **Fix IN-02 and IN-03 before ship**: `review` reads the live copy's read-only flag and prints a one-line warning when it is off, and the runbook says `-MakeReadOnly` is expected for `review`. `Restore-LegacyReceipt.ps1` refuses a link on every folder between the `.bak` and `_local`, as the drill script does, with the same three script tests. (owner, 2026-12-12) **Reversibility:** reversible.
- **D-66:** **Defer IN-04 and IN-05 to Phase 16**: the duplicated guard checks and tests (IN-04) and foreign key pairing by position (IN-05) give no wrong result on the legacy database today, and Phase 16 works in this tool anyway. (owner, 2026-12-12) **Reversibility:** reversible.
- **D-67:** **IN-06: fix items 1 and 2, accept item 3**: (1) two owner overrides that point two legacy users at the same CSPS account fail the run with a fixed sentence naming the line. (2) The anomaly label (stored balance) and the unfinished-list label (computed balance) are renamed so they read differently. (3) The privacy check skipping values under 3 characters stays, as ruled in D-21. (owner, 2026-12-12) **Reversibility:** reversible.
- **D-68:** **Raw SQL already in other test files (D-64 follow-up, quick 261212-bv1 Q-1)**: option A. Two more named exceptions, because EF cannot do them: the read-only guard proof in `tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs` (same purpose as D-86) and `SET DEADLOCK_PRIORITY LOW` in `tests/Csps.Server.IntegrationTests/Users/CreateUserDeadlockTests.cs`. The other three (`CspsUnitOfWorkTests` UPDATE, `PasswordResetTests` UPDATE, `OrderPublicSettingsEndpointTests` `SqlQuery`) are rewritten with `ExecuteUpdateAsync` or LINQ in a follow-up quick task; until then the rule test lists them as "to be rewritten (D-68)" and the list may only shrink. (owner, 2026-12-12) **Reversibility:** reversible.
- **D-69:** **New label words stay off the privacy allow-list (quick 261212-bv1 Q-2)**: the labels are "Completed orders with a stored balance above zero" and "Completed orders that still owe (computed balance)". Following D-22, "that", "still", "owe", "computed" and "above" are not allowed words, so a matching name or value refuses the run (fails safe). (owner, 2026-12-12) **Reversibility:** reversible: words can be approved by name later.
- **D-70:** **An override clashing with an automatic match also fails (quick 261212-bv1 Q-3, extends D-67)**: the run fails when an override points a legacy user at a CSPS account that another legacy user holds, whether by another override or by automatic match. One fixed sentence names the override line. (owner, 2026-12-12) **Reversibility:** reversible.
- **D-71:** **Keep a check that every allowed raw-SQL test file still holds raw SQL (quick 261212-d34 Q-1)**: option A. When the D-68 list is emptied, its second rule test stays, renamed `EveryAllowedTestFileStillHoldsRawSql`, and checks only the four allowed files, so an unused allowance fails and the list can only shrink. (owner, 2026-12-12) **Reversibility:** reversible.
- **D-72:** **The rewritten reset race test proves a row changed (quick 261212-d34 Q-2)**: option A. `PasswordResetTests` counts the rows its race update touches and asserts the count is above zero. Test code only. (owner, 2026-12-12) **Reversibility:** reversible.

### Claude's Discretion
- The layout of LEGACY-SCHEMA.md and LEGACY-MAPPING.md, as long as every table and column is covered with counts and value shapes and no real customer data.
- How the restore is opened read-only (for example `ApplicationIntent=ReadOnly`, a fixed database name), reusing the 7.1 approach.
- Whether Phase 15 reuses or extends `tools/Csps.LegacyFitCheck` to produce counts. It is read-only analysis, not ETL.
- How the "Garments" retired value and the `L` order-number form are proposed (data seed or import step), as proposals inside LEGACY-MAPPING.md for the owner's approval.
- The format of the private `_local/` lists (unfinished orders, people pairs, balance preview).

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Phase scope and requirements
- `.planning/ROADMAP.md`: Phase 15, 16 and 17 entries (what this phase must not take over)
- `.planning/REQUIREMENTS.md`: MIG-01, MIG-02 (this phase); MIG-03 to MIG-10 (Phase 16, to stay consistent with)
- `.planning/PROJECT.md`: owner decision table (OD-3, OD-4, OD-7, OD-15) and conflict table (C-1, C-2, C-14, C-15)
- `.planning/research/SUMMARY.md`: C-28

### Prior legacy work
- `.planning/phases/07.1-legacy-fit-check-read-only/07.1-DRAFT-MAPPING.md`: the provisional column-by-column mapping this phase finalizes
- `.planning/phases/07.1-legacy-fit-check-read-only/07.1-CONTEXT.md`: D-22 to D-46 (fit-check rulings sent to Phase 15)
- `.planning/phases/07.1-legacy-fit-check-read-only/07.1-FINDINGS.md`: the counts-only fit-check summary
- `.planning/phases/03-ci-cd-staging-deploy/03-CONTEXT.md`: D-03 and D-04 (legacy retired, `.bak` kept, receipt)
- `.planning/phases/03-ci-cd-staging-deploy/03-18-SUMMARY.md`: the restore (17 tables, 988 rows)
- `.planning/phases/01-hosting-verification-backend-foundation/01-CONTEXT.md`: D-06 (restore name)

### Order, money and list rules
- `.planning/phases/07-order-domain-api/07-CONTEXT.md`: D-01 to D-45, especially D-14, D-16 to D-19, D-21 to D-23, D-32, D-37
- `.planning/phases/07-order-domain-api/07-18-SUMMARY.md`: `Order.Import`, its named relaxations and preserved numbers
- `.planning/phases/06-company-expenses/06-CONTEXT.md`: payer rules (D-17, D-32, D-49)
- `.planning/phases/10-admin-dashboard/`: D-111 and IN-04 (dashboard dates and sort ties)

### Rules for every step
- `CLAUDE.md` and `.claude/CLAUDE.md`: shared machine, `CSPS_` names, `_local/` never committed, preflight, public-repo guard

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `tools/Csps.LegacyFitCheck`: read-only reader of `CSPS_Legacy_Restore`, with `DraftColumnMap`, `DraftMapping`, `LegacyDates`, `PeopleMatching` and `ListMatching`, all under tests.
- `tools/scripts/Restore-LegacyReceipt.ps1`: the fixed-name read-only restore and receipt pattern.
- `Order.Import` (Domain) and its named relaxations: missing contact number and missing due date.
- The Legacy / unassigned holder: one seeded hidden user with a fixed id (07 D-37).

### Established Patterns
- Counts-only output for anything committed; full findings stay in `_local/` (07.1 D-02, D-22).
- Manager-editable lists support retired values (07 D-19), which is how "Garments" lands.
- Money on hand is a ledger union of payments received, refunds, transfers in and out, and company and order expenses (`src/Csps.Infrastructure/Money/`).

### Integration Points
- The order-number format and counter (07 D-23) must accept the `L` form from D-01.
- Product types, payment methods and order expense categories are seeded lists with foreign keys from items, payments and expenses.
- CSPS money transfers (`src/Csps.Application/Money/`) receive the 6 legacy transfers.

</code_context>

<specifics>
## Specific Ideas

- Real data counts (2026-12-10, read-only, counts only): 91 orders (31 Completed, 58 In Progress, 2 Open; none deleted); 202 items; 155 payments (3 deleted, 152 with no method); 52 discounts; 455 expenses (189 company, 266 order); 6 transfers; 3 images; 5 users (4 Admin, 1 Company).
- The owner wants to see both the unfinished-order list and the balance preview privately before signing the mapping.

</specifics>

<deferred>
## Deferred Ideas

- **Roadmap wording:** narrow MIG-05 (images left out, D-17) and MIG-06 (no new accounts or emails, D-09), and Phase 16 success criterion 3, during Phase 15 planning or with `/gsd-phase` edit.
- **Recategorizing old expenses** beyond "Others" (D-16): left to staff through the normal edit screens; no import work.

</deferred>

---

*Phase: 15-legacy-discovery-mapping*
*Context gathered: 2026-12-10*
