# Phase 15: Legacy Discovery & Mapping - Research

*Created: 2026-12-10T21:30:00-06:00 · Updated: 2026-12-10T21:30:00-06:00*

**Researched:** 2026-12-10
**Domain:** Read-only analysis of a restored SQL Server legacy database (EF Core LINQ over catalog views and legacy tables), mapped onto the CSPS EF model; private owner-review outputs; doc-lint tests
**Confidence:** HIGH for the CSPS side and the existing tool (read this session). MEDIUM for legacy schema facts (cited from 07.1 research; LocalDB was Stopped, so nothing was re-queried).

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### Already settled (carried forward, do not re-ask)
- **C-28:** the restore is `CSPS_Legacy_Restore` on `(localdb)\MSSQLLocalDB`, never over `CSPS_Dev` (01 D-06).
- **C-1:** many discounts per order (07 D-15). **OD-3:** seven statuses. Legacy "Open" maps to Pending, "In Progress" to In Production and "Completed" to Completed (07 D-01, 07.1 draft mapping).
- **OD-4:** orders that are already overpaid import as they are, showing a customer credit (07 D-14). The real data has none.
- **OD-7:** customer details live on each order (07 D-21). **C-14:** due date required, with an import exception. All 91 legacy orders have no due date and no contact number, and both import exceptions are kept (07 D-22, 07.1 D-41).
- **Dates:** stored times are read as UTC and shown in Manila time (07.1 D-24).
- **From the 7.1 rulings:** payer text goes into the payment notes (D-32). The discount giver becomes a note (D-36). The 3 deleted payments become notes (D-35). Items with a done flag (2) are dropped with a reconciliation note (D-38). One status history row is written per order (D-37). The discount cap stays in code only (D-27). No new import relaxation (D-42).
- **Legacy names in committed docs:** table and column names may be committed (07.1 D-26). Values, people's names, emails, phones, notes and amounts may not.

#### Order numbers and old orders
- **D-01:** Each legacy order gets the number **`ORD-{year}-L{legacy OrderId, 4 digits}`**, for example `ORD-2025-L0042`, where the year is the Manila year of the legacy order date. It can never clash with a CSPS-issued number, and the per-year counter for new orders is not touched. LEGACY-MAPPING.md must check that the CSPS order-number column and its validation accept this form, and propose the change if they do not. Replaces the trial scheme of 07.1 D-25 and settles C-15 for legacy data. (owner, 2026-12-10) — **Reversibility:** one-way — the numbers are written into imported records and shown to staff and customers.
- **D-02:** **No duplicate check.** The owner confirms staff have not re-entered any legacy order in CSPS by hand, so every legacy order is imported. (owner, 2026-12-10)
- **D-03:** **Unfinished legacy orders import as live orders**, like any CSPS order. Staff can add payments, change status and finish them in CSPS, and they count on the dashboard. (owner, 2026-12-10)
- **D-04:** **The owner reviews the unfinished orders first.** The real data has 60 unfinished orders: 58 "In Progress" (33 fully paid, 25 owing money) and 2 "Open" (both owing). Before approving the mapping, the owner gets a private list in `_local/` only (legacy id, order date, status, balance; no customer names) and marks any that are really done. Those import as Completed, and the rest stay live under D-03. The owner's marks become a dated ruling that the mapping cites by legacy id. (owner, 2026-12-10)
- **D-05:** **Old dates drive created and status-changed times** (D-111, P10-BL-01). Each order's created time is its legacy order date. Its status-changed time is the best legacy date (completion, else last update). Orders that share a created time get a small per-row offset in import order, so newest-first sorting is stable (settles the phase 10 IN-04 tie question). (owner, 2026-12-10)
- **D-06:** **Totals: CSPS always computes, and any difference blocks.** If a legacy order's stored TotalAmount, PaidAmount, TotalDiscount, TotalBalance or TotalExpenses differs from what CSPS computes from its parts, the real run stops and lists that order for the owner to rule on. The 7.1 fit check found no such differences. The old "open orders summary" subtracted discounts twice, so old profit figures are not a reference. (owner, 2026-12-10)
- **Facts from 2026-12-10 (counts only):** 31 Completed orders, all fully paid, so no "completed but unpaid" ruling is needed. No legacy order is marked deleted. If a re-read finds one, it imports as a soft-deleted CSPS order (zero loss).

#### Staff, attribution and money on hand (OD-15 final, MIG-09, MIG-10)
- **D-07:** **Received by and Paid by: match real staff.** A legacy user who is a CSPS staff member today is credited to their CSPS account (confirms 07.1 D-33). LEGACY-MAPPING.md lists each legacy-to-CSPS pair by pseudonym ("Legacy staff 1" and so on), and the real pairs are in a `_local/` list the owner confirms. Unknown names, blank names and unmatched users go to the hidden "Legacy / unassigned" holder (07 D-37). This applies to payments, order expenses, company expenses and the from and to sides of transfers. (owner, 2026-12-10)
- **D-08:** **Role rule for matching:** legacy **Company maps to CSPS Manager**, and legacy **Employee maps to CSPS Admin**. Legacy Admin maps to staff (07.1 D-33). Real data has 5 legacy users: 4 Admin, 1 Company, 0 Employee, 0 Manager. Matched by user name, the Company account appears in no payment, expense or transfer. LEGACY-SCHEMA.md should also check whether records name people by display name instead of user name. (owner, 2026-12-10)
- **D-09:** **No new accounts.** The import creates no CSPS user, carries over no password and sends no "set your password" email. Matched people already have CSPS accounts, and everyone else is covered by the Legacy holder. This narrows MIG-06 and Phase 16 success criterion 3 (users); the roadmap wording is amended in planning. (owner, 2026-12-10) — **Reversibility:** reversible — accounts could still be added later by an Admin.
- **D-10:** **Created by and updated by:** a legacy CreatedBy or UpdatedBy name that matches a CSPS staff member is used. Otherwise the record shows **"Legacy import"**, which **reuses the existing Legacy holder record** (07 D-37, settles MIG-10), so no new hidden record is made. **Updated at keeps the legacy updated time.** (owner, 2026-12-10)
- **D-11:** **Legacy money counts in money on hand, all of it.** Imported payments, refunds (none known), order expenses and company expenses count toward the matched staff member's money on hand. The **6 legacy money transfers import as CSPS transfers** (from and to matched by D-07). Settles the OD-15 money-on-hand question. (owner, 2026-12-10) — **Reversibility:** costly — staff balances change at import, and undoing it means removing imported money records after staff have worked from the new balances.
- **D-12:** **No opening balances.** Money on hand counts only recorded records, as today. (owner, 2026-12-10)
- **D-13:** **Private balance preview before approval.** Phase 15 produces, in `_local/` only, each staff member's money on hand now and after the import. The "now" figures come from the live CSPS backup the Dec 3 live backup in `_local/` (file name not recorded here: it carries the host database id); the owner confirms nothing has been recorded since Dec 3. It is restored read-only under a `CSPS_`-prefixed name chosen in planning (never `CSPS_Dev`, never a `BetsLLC_*` name) and dropped afterwards. No amounts or names are committed. (owner, 2026-12-10)

#### List values
- **D-14:** **Product type "Garments":** all 202 legacy items use it. Add **"Garments" as a retired product type** so old items keep their word and can be filtered, but it never appears in the picker. Settles 07.1 D-30. LEGACY-SCHEMA.md also records the second OrderTypes row and whether any order uses it. (owner, 2026-12-10)
- **D-15:** **Payment method:** the 152 legacy payments with no method import as **Cash**. Settles 07.1 D-31. (owner, 2026-12-10) — **Reversibility:** costly — it is a guess written into the records and the payment-method reports.
- **D-16:** **Expense categories:** all 455 legacy expenses (189 company, 266 order) import as **"Others"**, with no further sorting. Staff may recategorize later with the normal edit screens. Settles 07.1 D-34. (owner, 2026-12-10)

#### Leftovers
- **D-17:** **The 3 legacy order images are left out** and listed in the reconciliation report. They sit in the old system's Cloudinary account (ImageUrl plus PublicId). This narrows MIG-05 and Phase 16 success criterion 3 (images); the roadmap wording is amended in planning. (owner, 2026-12-10)
- **D-18:** **The 16 who-and-when columns left by 7.1 (D-39)** follow D-10: CreatedBy, UpdatedBy and DeletedBy are matched or become "Legacy import". CreatedDate, UpdatedDate, DiscountDate, UpdateDate and TransferDate keep their legacy values (read as UTC, D-24). DeletedBy on a deleted payment goes into that payment's note. The 3 "cannot map" columns (IsDone, DiscountedBy, StatusCategory) stay as ruled in 7.1 (dropped with a note, or kept as a note). (owner, 2026-12-10)

#### Source backups
- **D-19:** The legacy source is `_local/legacy-20261006.bak` (SHA-256 starts `c9100fb0a39086fc`, matching the Phase 3 receipt). The control-panel download of 2026-10-06 in `_local/` is the same file (same checksum). Neither ever leaves `_local/`. (verified 2026-12-10)

### Claude's Discretion
- The layout of LEGACY-SCHEMA.md and LEGACY-MAPPING.md, as long as every table and column is covered with counts and value shapes and no real customer data.
- How the restore is opened read-only (for example `ApplicationIntent=ReadOnly`, a fixed database name), reusing the 7.1 approach.
- Whether Phase 15 reuses or extends `tools/Csps.LegacyFitCheck` to produce counts. It is read-only analysis, not ETL.
- How the "Garments" retired value and the `L` order-number form are proposed (data seed or import step), as proposals inside LEGACY-MAPPING.md for the owner's approval.
- The format of the private `_local/` lists (unfinished orders, people pairs, balance preview).

### Deferred Ideas (OUT OF SCOPE)
- **Roadmap wording:** narrow MIG-05 (images left out, D-17) and MIG-06 (no new accounts or emails, D-09), and Phase 16 success criterion 3, during Phase 15 planning or with `/gsd-phase` edit.
- **Recategorizing old expenses** beyond "Others" (D-16): left to staff through the normal edit screens; no import work.
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| MIG-01 | The legacy `.bak` is restored read-only into a local, `CSPS_`-prefixed disposable database, and `.planning/LEGACY-SCHEMA.md` documents every table, column, type, key, relationship, row count, value shape (no real customer data), data-quality issues, image storage and user accounts | The restore already exists under a fixed name (C-28). Gap list in "What exists and the gap". Make it engine read-only (Pattern 6). Extend the tool with a `schema` verb (Patterns 1 to 4) whose counts-only output becomes LEGACY-SCHEMA.md, guarded by a doc-lint test (Validation Architecture). |
| MIG-02 | `.planning/LEGACY-MAPPING.md` maps every legacy field to the new model (or "not migrated: reason"), proposing any new columns/tables. The owner approves it before any ETL code is written | "CSPS targets" gives verified targets and the proposal list P1 to P10. The `review` verb makes the three private owner lists (D-04, D-07, D-13). A doc-lint test checks every legacy column appears. A blocking human checkpoint records the approval. |
</phase_requirements>

## Summary

Most of the hard machinery already exists. `tools/Csps.LegacyFitCheck` (Phase 7.1) is a tested, read-only reader of `CSPS_Legacy_Restore`. It has a fixed-target guard (`LegacySource`), a LINQ-only command guard (`ReadOnlyCommandGuard`), before-and-after write evidence (`WriteEvidence`), a `_local/`-only writer that refuses links (`FindingsWriter`), a whole-word privacy self-check (`PrivacySelfCheck`), and a source scan that bans raw SQL in the tool (`ToolSourceRulesTests`). Its gap for Phase 15 is coverage. It models only 7 of the 17 legacy tables and only the column names and data types. It deliberately refuses to read the who-and-when columns and the people-name columns. It has no keys, nullability, lengths, value-shape profiles, image facts or user-account facts. Extend this tool with two fixed verbs, `schema` and `review`, rather than build a new project. A new project would also have to be added to the solution-layout test list.

On the CSPS side, the `L` order number already fits storage and import. The column is `varchar(32)`, `KeepLegacyNumber` skips the format check, and the number allocator leaves every counter alone for a number it cannot parse. The one gap is display: `AuditChangeLines` drops any number that `OrderNumber.TryParse` rejects, so audit entries for legacy orders would lose their order number. The bigger gap is attribution. `RecordStampInterceptor` overwrites `CreatedById` and `CreatedAtUtc` on every added record with the current actor and the clock. `OrderImportSnapshot` has no created or updated fields. So D-05 and D-10 cannot be honoured without an import stamping seam. `CompanyExpense` and `MoneyTransfer` also have no import factories, and `MoneyTransfer.Record` refuses transfers above the sender's balance. All of these are Phase 16 code. Phase 15 only proposes them in LEGACY-MAPPING.md for approval. No ETL code may be written before that approval (success criterion 4).

There are three surprises in the real legacy schema. First, the legacy `Orders` table has no completion date and no updated date, so D-05's "completion, else last update" needs a derived rule. Second, all 52 `Discounts.DiscountDate` values are null. Third, a legacy owing order marked "done" under D-04 would become a locked Completed order with a balance that can never be collected. Each needs an owner answer before approval.

**Primary recommendation:** Extend `tools/Csps.LegacyFitCheck` with fixed `schema` and `review` verbs. Both are read-only, LINQ-only and privacy-checked, with all outputs in `_local/legacy-discovery/`. Write LEGACY-SCHEMA.md and LEGACY-MAPPING.md from their counts-only outputs. Guard both docs with ArchitectureTests doc-lint. For the D-13 live copy, reuse `Restore-BackupDrill.ps1` (`CSPS_RestoreDrill`, with `-Drop` afterwards). Write no import code until the owner signs.

## Project Constraints (from CLAUDE.md)

The planner must verify compliance with each of these.

- **Shared machine:** use only `(localdb)\MSSQLLocalDB` with `CSPS_*` names. Never create, reset, restore over or drop a `BetsLLC_*` database. Automated cleanup may drop only `^CSPS_Test_[0-9a-f-]{36}$`. Run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Work\dev-tools\preflight.ps1 -Ports 5180,5115,7028,5199` before LocalDB-backed test runs or tool runs, and wait if TheBETSLLC is busy. Never kill another project's processes.
- **`_local/`:** holds production backups. Never commit, upload or deploy them. Restore the legacy `.bak` only as `CSPS_Legacy_Restore`, never over `CSPS_Dev`.
- **No Docker locally.** Tests use `CSPS_TEST_SQL=localdb` (or unset), set per process only.
- **No env vars at User or Machine level.** No system setting changes.
- **No inline SQL** in application code (`NoInlineSqlTests` scans `src/`). The tool has its own stricter scan (`ToolSourceRulesTests`). Scripts under `tools/scripts` are PowerShell and are allowed SQL text, as the existing restore scripts show.
- **Schema:** no JSON columns, no new triggers (OR-7), and no drops, renames or lossy changes without the owner. Production gets reviewed idempotent scripts. Never `Database.Migrate()` at startup. Phase 15 adds **no migration** (see Pitfall 9).
- **TDD:** red, then green, then refactor. Zero warnings in build, analyzers and tests.
- **Public repo:** run gitleaks and look for what scanners miss before each commit: emails, real names, host or database ids, local user paths, Cloudinary cloud names, amounts. Stage files by path. Never `git add -A` or `git add .`.
- **Docs:** every markdown file carries `*Created: ... · Updated: ...*` with an ISO 8601 offset. Use plain English and short sentences.
- **Packages:** none needed. Any new package needs the owner's yes after checks of version, license, advisories and the 14-day cool-down.
- **No stdin reads.** Leave no background shell. Never run a bare `cat > file`.
- **Merges** go only through `tools/scripts/Merge-PullRequest.ps1`, on the owner's word.
- **Owner decides:** wording changes to ROADMAP and REQUIREMENTS, schema proposals and the mapping approval are owner calls. Record each answer as a dated ruling (next number after D-19 in 15-CONTEXT).

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Restore the legacy `.bak`, make it read-only | Ops script (`tools/scripts/Restore-LegacyReceipt.ps1`) | Database engine (READ_ONLY state) | Restores need raw T-SQL, which only the PowerShell scripts may hold. Fixed name, tested by `CutoverRunbookTests`. |
| Restore and drop the Dec 3 live copy (D-13) | Ops script (`Restore-BackupDrill.ps1`, `CSPS_RestoreDrill`) | — | Already proven on this exact file in plan 14-17. It has `-Drop`, and `RestoreDrillScriptTests` covers it. |
| Schema catalog, value shapes, anomalies, images, users | Tool (`Csps.LegacyFitCheck`, `schema` verb) | Database (server-side aggregates) | LINQ-only reads. Aggregates run in SQL so raw values never enter the process. |
| People pairs, unfinished list, balance preview | Tool (`review` verb) | Infrastructure (`StaffMoneyReader`), Domain (`MoneyOnHand`, `Order.Import` in memory) | Reuse the exact CSPS money formula and order math. Nothing is saved. |
| Committed docs (LEGACY-SCHEMA, LEGACY-MAPPING) | Planning docs | ArchitectureTests doc-lint | Hand-written from counts-only tool output. A test blocks private data and missing columns. |
| Import code (snapshot stamps, factories, LegacyId columns, interceptor seam) | **Phase 16 only** | — | Proposed in LEGACY-MAPPING. Building it in Phase 15 breaks success criterion 4. |

## Standard Stack

No new library. Everything below is already pinned in `Directory.Packages.props` and used by the tool and its tests.

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.x (central pin) | LINQ reads of legacy tables and `sys`/`INFORMATION_SCHEMA` views as keyless entities | The tool's only allowed database API (`ToolSourceRulesTests` bans raw SQL). |
| Csps.Domain / Csps.Application / Csps.Infrastructure | in repo | `Order.Import`, `OrderMath`, `MoneyOnHand`, `StaffMoneySums`, `StaffMoneyReader`, `CspsDbContextOptions` | Reusing them guarantees the previews use the same math as the app. The tool already has `InternalsVisibleTo` into Infrastructure. |

### Supporting (tests)
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| xunit.v3 + MTP, Shouldly | central pins | Tool tests in `tests/Csps.LegacyFitCheck.Tests` and doc tests in `tests/Csps.ArchitectureTests` | Every new behaviour is failing-first. |
| `Csps.Testing` (`CspsDatabase`, `SqlBackend`) | in repo | Throwaway `CSPS_Test_<guid>` fakes on LocalDB (container on CI) | Fake legacy DB and fake live copy. |

**Installation:** none.

## Package Legitimacy Audit

No external package is installed or bumped in this phase.

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| (none) | — | — | — | — | — | — |

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none

## What exists and the gap (focus area 1)

### What the tool does today [VERIFIED: files read this session]

| Part | File | What it does |
|------|------|--------------|
| Entry | `tools/Csps.LegacyFitCheck/Program.cs:26` | `if (args.Length > 0)` gives usage error 64. It takes no arguments, so targets can never be redirected. |
| Fixed source and guard | `Source/LegacySource.cs:19-20` | `public const string DatabaseName = "CSPS_Legacy_Restore";` and `public const string LocalDbInstance = @"(localdb)\MSSQLLocalDB";`. It refuses AttachDBFilename, Failover Partner, any other server or database, and allows only `CSPS_Test_{guid}` as a test fake. |
| Read-only command guard | `Source/ReadOnlyCommandGuard.cs` | Lets a reader command through only when `CommandSource.LinqQuery` and the text starts with SELECT. Refuses every non-query and scalar command. |
| Read context | `Source/LegacyDbContext.cs` | No tracking, every SaveChanges throws, interceptor attached. Maps 7 legacy tables plus 3 people tables, and catalog views. |
| Model | `Source/LegacyModel.cs` | Typed rows for Orders, OrderItems, Payments, Discounts, Expenses, OrderTypes, Statuses, and AspNetUsers (Id, UserName, Email only), AspNetRoles, AspNetUserRoles. **Not modeled:** OrderImages, MoneyTransfers, AspNetUserClaims, AspNetRoleClaims, AspNetUserLogins, AspNetUserTokens, `__EFMigrationsHistory`. |
| Catalog views | `Source/CatalogViews.cs` | `sys.databases` (name, id, compat level), `sys.tables`, `sys.partitions`, `sys.dm_db_index_usage_stats`, and `INFORMATION_SCHEMA.COLUMNS` (schema, table, column, **data type only**). No nullability, lengths, precision, keys, FKs, indexes or modules. |
| Write evidence | `Source/WriteEvidence.cs` | Table count, row total and index user updates before and after. The run fails if they differ. |
| Column inventory | `Mapping/ColumnInventory.cs`, `Mapping/DraftColumnMap.cs` | Every column of the **7** in-scope tables is mapped or not mapped with a reason. Unknown columns and missing mapped columns are reported. |
| Mapping helpers | `Mapping/DraftMapping.cs`, `LegacyDates.cs`, `ListMatching.cs`, `PeopleMatching.cs` | Snapshot building. The number is built at `DraftMapping.cs:108` as `ORD-{year}-{OrderId D4}` with no `L`. Manila date reading. Product type match with trial-only entries. People matched by **user name**; only legacy Admins become "Legacy staff N". |
| Checks | `Checks/OrderRuleProbe.cs`, `TotalsComparer.cs`, `CompanyExpenseCheck.cs` | Rule probe, stored-totals compare (D-06 logic), Phase 6 expense rules. |
| Outputs | `Findings/FindingsWriter.cs`, `PrivacySelfCheck.cs`, `SummaryRenderer.cs` | Writes only inside `_local/legacy-fit-check/` with CreateNew and link refusal. The summary is refused if any read value of 3 or more characters appears as a whole word, or if a peso sign appears. |
| Trial import | `Trial/*` | Creates, imports into and drops a `CSPS_Test_<guid>`. |
| Tests | `tests/Csps.LegacyFitCheck.Tests` (22 files, about 170 facts and theories) | Includes `LegacyModelTests.TheModelReadsNoCreatorStampOrPersonNameColumn`, whose `BannedColumns` (lines 10-14) are `"CreatedBy", "UpdatedBy", "DeletedBy", "CreatedDate", "UpdatedDate", "UpdateDate", "DiscountDate", "FirstName", "LastName", "PhoneNumber", "PasswordHash", "LoginVerificationCode", "CodeSentAt"`. CI runs `dotnet test --project tests/Csps.LegacyFitCheck.Tests --no-build` (`CiWorkflowTests.cs:363`). |

`tools/scripts/Restore-LegacyReceipt.ps1` restores into the fixed `CSPS_Legacy_Restore` after `RESTORE FILELISTONLY` and `RESTORE VERIFYONLY`. It writes a metadata-only receipt to `_local/legacy-receipt.md` and refuses a `.bak` outside `_local/` or behind a link. It restores `WITH ... RECOVERY;` (line 210) and **never sets READ_ONLY**. The 07.1 research confirmed the restore is `READ_WRITE` and that LocalDB gives the session sysadmin [CITED: 07.1-RESEARCH.md "Database state"]. Read-only today is enforced by the tool, not the engine.

### What 07.1 already produced [VERIFIED: files read]

- `07.1-DRAFT-MAPPING.md`: every column of the 7 tables, the value rules, people rules, company expense and unplaced-expense rules.
- `07.1-FINDINGS.md`: 91 orders, 189 company expenses, 58 columns read, 0 unknown, 0 missing, 0 rule breaks, 0 totals differences, 16 "not checked" and 3 "cannot map" columns, 106 + 26 + 31 + 41 date readings that differ.
- `07.1-RESEARCH.md` (catalog and aggregate reads on 2026-10-29): column types and nullability for the 7 tables. It records: 17 tables and 988 rows; FKs from Discounts, Expenses, OrderImages, OrderItems and Payments to `Orders.OrderId` (no cascade); **no FK** from `Orders.StatusId` or `Orders.OrderTypeId`; 2 stored procedures (`OpenOrdersSummary`, `OverAllPrintExpenses`); no triggers or views; compat level 150; collation `SQL_Latin1_General_CP1_CI_AS`; EF Core 8 legacy app with 5 migrations; `OrderTypes` values `Garments` and `Printing` (Printing used by 0 orders); legacy user names equal their emails; and `Discounts.DiscountDate` null on all 52 rows [CITED: 07.1-RESEARCH.md lines 120-152].

### Gap to success criteria 1 to 3

| Criterion part | Status | Gap to close |
|----------------|--------|--------------|
| SC1 read-only restore | Restore exists (verified checksum, D-19), fixed name, `_local/` only | Not engine read-only. Add a tested `ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY` step (Pattern 6), or record that read-only is enforced by the tool and write evidence. |
| SC1 prefix guard | Fixed-name guards in script and tool (stronger than a prefix guard) | None. Cite `CutoverRunbookTests.ReceiptScriptHasFixedTargets` and `LegacySourceTests`. |
| SC2 every table | 7 of 17 modeled | Model all 17 tables. |
| SC2 every column with type | Names and `DATA_TYPE` only, 7 tables | Add `IS_NULLABLE`, `CHARACTER_MAXIMUM_LENGTH`, `NUMERIC_PRECISION`, `NUMERIC_SCALE`, `DATETIME_PRECISION`, `ORDINAL_POSITION`, `COLUMN_DEFAULT` (presence only). |
| SC2 keys and relationships | None in code | Add keyless views over `INFORMATION_SCHEMA.TABLE_CONSTRAINTS`, `KEY_COLUMN_USAGE`, `REFERENTIAL_CONSTRAINTS`, plus `sys.indexes`/`sys.index_columns` for unique indexes, plus `sys.objects` for procedures, views and triggers. |
| SC2 row counts | Total only (write evidence) | Per-table counts from `sys.partitions` (same join as the receipt). |
| SC2 value shapes | None | A per-column server-side profile (Pattern 3). |
| SC2 anomalies with counts | Partly (fit-check findings) | Orphan counts (Orders.StatusId and OrderTypeId have no FK), null or blank counts, >2-decimal money, time-of-day shapes, date-reading differences, who-column match outcomes. |
| SC2 image storage | Not read | Model OrderImages. Count rows, PublicId present, URL shape ("Cloudinary delivery URL: n of 3"), orders with images. **Never** write the cloud name or URL. |
| SC2 user accounts | Id, UserName and Email only, for matching | Model all AspNetUsers columns. Count roles, EmailConfirmed, lockout, 2FA, PasswordHash present. Profile secrets as null counts only, computed in SQL. |
| SC3 every field mapped | 58 columns of 7 tables, provisional | Final column map for all 17 tables in code (`LegacyColumnMap`), mirrored in LEGACY-MAPPING.md and kept in step by a test. |
| SC3 MIG-09/MIG-10 rules, D-07 pairs | Matching by user name, Admin only | Match every legacy user (D-08 roles). Propose CSPS pairs from the live copy. Count display-name mentions (D-08). Cover who-columns (D-10, D-18) and transfer sides. |
| SC3 proposals | None | P1 to P10 below. |

**Recommendation: extend, do not rebuild.** Add `Discovery/` code inside `tools/Csps.LegacyFitCheck`, reached by two fixed verbs. Keep the no-argument fit check exactly as it is. A new tools project would need a `SolutionLayoutTests` list entry, its own guards and its own source scan, all duplicating what exists.

## Architecture Patterns

### System Architecture Diagram

```
 _local/legacy .bak ──► Restore-LegacyReceipt.ps1 ──► CSPS_Legacy_Restore (fixed name, then SET READ_ONLY)
                                                              │ LINQ SELECT only (ReadOnlyCommandGuard)
                                                              ▼
 dotnet run --project tools/Csps.LegacyFitCheck -- schema
      │  LegacySource.Check (fixed name)  ──refuse──► exit 2
      │  WriteEvidence before
      │  Catalog read (tables, columns, keys, FKs, indexes, modules, row counts)
      │  Column profile (server-side COUNT/LEN aggregates per column)
      │  Anomaly, image and user counts
      │  WriteEvidence after ──changed──► exit 1
      ▼
 SchemaFacts (counts only) ─► PrivacySelfCheck ──held value──► refuse, exit 1
      ▼
 _local/legacy-discovery/schema-facts-{stamp}.md ──(owner review)──► executor writes .planning/LEGACY-SCHEMA.md
                                                                       │
                                                         ArchitectureTests doc-lint (no private data, every table and column)

 _local/live .bak (Dec 3) ──► Restore-BackupDrill.ps1 ──► CSPS_RestoreDrill (fixed name)
                                                              │ CspsDbContext + ReadOnlyCommandGuard
 dotnet run ... -- review                                     ▼
      │  reads CSPS_Legacy_Restore (legacy users, who-columns, orders, money rows)
      │  reads CSPS_RestoreDrill (CSPS staff list, StaffMoneyReader sums, list entries)
      │  PeopleProposal: legacy user ─email/name─► CSPS account candidates
      │  UnfinishedOrders: Order.Import in memory ─► CSPS balance per unfinished order
      │  BalancePreview: now sums + legacy deltas ─► StaffMoneySums.Balance()
      ▼
 _local/legacy-discovery/people-pairs-*.md, unfinished-orders-*.md, balance-preview-*.md  (PRIVATE)
 _local/legacy-discovery/review-summary-*.md (counts only, privacy-checked)
      ▼
 Owner marks and confirms ─► dated rulings ─► LEGACY-MAPPING.md (pseudonyms only) ─► BLOCKING approval checkpoint
      ▼
 Restore-BackupDrill.ps1 -Drop  (CSPS_RestoreDrill removed)
```

### Recommended Project Structure

```
tools/Csps.LegacyFitCheck/
├── Program.cs                 # no args = fit check (unchanged); fixed verbs "schema" and "review"; anything else = 64
├── Source/
│   ├── LegacyModel.cs         # extend to all 17 tables (typed rows)
│   ├── CatalogViews.cs        # add constraint, FK, index and module views; more INFORMATION_SCHEMA columns
│   └── LiveCopySource.cs      # NEW: fixed CSPS_RestoreDrill guard, same rules as LegacySource
├── Mapping/
│   └── LegacyColumnMap.cs     # NEW final map, all 17 tables (DraftColumnMap stays for the fit check, or is replaced test-first)
└── Discovery/                 # NEW
    ├── SchemaCatalog.cs       # tables, columns, keys, FKs, indexes, modules, row counts
    ├── ColumnProfile.cs       # server-side aggregates per column
    ├── SchemaFactsRenderer.cs # counts-only markdown
    ├── PeopleProposal.cs      # legacy users to CSPS candidates (D-07, D-08)
    ├── UnfinishedOrders.cs    # D-04 list via Order.Import in memory
    ├── BalancePreview.cs      # D-13 now and after
    └── DiscoveryRunner.cs     # orchestration, evidence, writer, privacy check
tests/Csps.LegacyFitCheck.Tests/   # new failing-first tests per file above
tests/Csps.ArchitectureTests/
    └── LegacyDocsTests.cs     # NEW doc-lint for LEGACY-SCHEMA.md and LEGACY-MAPPING.md
```

### Pattern 1: Fixed verbs, fixed targets

**What:** `Program.RunAsync` accepts exactly `[]`, `["schema"]` or `["review"]`. A verb never takes a value. Targets stay constants.
**When to use:** every new run mode.
**Test first:** replace `ProgramTests.AnyArgumentIsAUsageErrorBeforeAnythingConnects` with a theory: unknown verbs, extra arguments and a verb plus a value all give 64 before any connection. Keep "no args runs the fit check".

### Pattern 2: Typed model for all 17 tables, secrets never materialized

**What:** Add typed rows for OrderImages, MoneyTransfers, the four empty Identity tables and `__EFMigrationsHistory`, plus all AspNetUsers columns. Profile credential columns (`PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `LoginVerificationCode`, token `Value`) only through server-side `Count(x => x.Col == null)` and length aggregates. Never project them into memory.
**Test first:** rewrite `LegacyModelTests.TheModelReadsNoCreatorStampOrPersonNameColumn` as two facts. (1) Who-and-when and name columns may be read only by `Discovery/` and `Mapping/` code, and every read value is fed to the privacy self-check. (2) Credential columns appear in no `Select` projection (a source scan like `ToolSourceRulesTests`).

### Pattern 3: Server-side column profile (values never leave SQL)

```csharp
// Source: EF Core LINQ translation (COUNT, LEN, LIKE). Profiles one text column without reading values.
internal static async Task<TextProfile> ProfileAsync<T>(IQueryable<T> rows, Expression<Func<T, string?>> column, CancellationToken ct)
    where T : class
{
    var values = rows.Select(column);
    return new TextProfile(
        Rows: await values.CountAsync(ct),
        Nulls: await values.CountAsync(v => v == null, ct),
        Blank: await values.CountAsync(v => v != null && v.Trim() == "", ct),
        MaxLength: await values.MaxAsync(v => (int?)v!.Length, ct) ?? 0,   // LEN() ignores trailing spaces, see Pitfall 6
        TrailingSpace: await values.CountAsync(v => v != null && v.EndsWith(" "), ct),
        Distinct: await values.Where(v => v != null).Distinct().CountAsync(ct));
}
```
Money: count `<= 0`, count `!= Math.Round(x, 2)`, count `> 1_000_000m`. Never a sum, min or max. Dates: null count, count with a zero time of day, year and month histogram, count after today, and the count where the Manila date differs (computed in memory from `LegacyDates`, as the fit check does). Bits: true, false and null counts.

### Pattern 4: Private lists vs committed counts

**What:** reuse `FindingsWriter.ResolveTarget`/`WriteFileAsync` with a new sub-folder `legacy-discovery`. Private lists are written as is. Every counts-only file passes `PrivacySelfCheck.Check(rendered, readValues, allowedWords)`. `readValues` includes every legacy name, user name, email, who-text, note, description, PaidBy text and URL. `allowedWords` holds table names, column names, list words (`Garments`, `Printing`, `Open`, `In Progress`, `Completed`, role names) and pseudonyms.

### Pattern 5: Live copy read with the same guards

**What:** `LiveCopySource` mirrors `LegacySource` with `DatabaseName = "CSPS_RestoreDrill"`. It allows LocalDB only, plus `CSPS_Test_{guid}` for tests, and refuses `CSPS_Dev`, `CSPS_E2E`, `BetsLLC_*` and `master`. Build a `CspsDbContext` with `CspsDbContextOptions.Configure(builder, cs).AddInterceptors(new ReadOnlyCommandGuard())`, then call `new StaffMoneyReader(context).GetSumsAsync(...)` and `ListStaffPeopleAsync(...)`. Take write evidence on the live copy too. That needs `WriteEvidence` and `LegacyDbContext` catalog reads to accept a guard-approved live connection.

### Pattern 6: Engine read-only restore (closes SC1 literally)

Add to `Restore-LegacyReceipt.ps1`, after the receipt counts, a fixed `ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;`. Optionally add a `-ReadOnlyOnly` switch that only sets the flag on an existing restore, so the verified restore need not be redone. Test it first in `CutoverRunbookTests`: the only ALTER targets `[CSPS_Legacy_Restore]`, and READ_ONLY comes after RECOVERY. Changing the state needs exclusive access [CITED: learn.microsoft.com ALTER DATABASE SET options]. The same page says setting READ_ONLY **clears the plan cache for the instance**. The instance is shared with TheBETSLLC, so run the preflight first; the effect is a brief performance blip, not data. The `schema` verb records `is_read_only` from `sys.databases` as evidence.

### Anti-Patterns to Avoid
- **Raw SQL in the tool.** `ToolSourceRulesTests` bans `ExecuteSql`, `FromSql`, `SqlQuery`, `SqlCommand`, `CreateCommand(` and more. Use keyless views and LINQ.
- **A `--database` or path argument.** Targets must stay constants.
- **Writing `.planning/LEGACY-SCHEMA.md` from the tool.** The committed doc is written by hand from the counts file after the owner sees it, as in 07.1 D-22. The tool never writes outside `_local/`.
- **Pulling values into memory to profile them.** It widens the leak surface. Aggregate in SQL.
- **Building Phase 16 pieces "while we're here"**: snapshot stamps, import factories, interceptor seam, LegacyId migration, `tools/Csps.LegacyMigration`. All wait for approval.

## CSPS targets the mapping names (focus area 2)

All facts below are [VERIFIED] by reading the file this session. Values are quoted verbatim.

### Order number (D-01): stored and imported fine, audit display gap
- `src/Csps.Domain/Orders/OrderNumber.cs:8` `private const string Prefix = "ORD-";` and `:13` `public const int MaxLength = 32;`. `TryParse` (lines 27-52) requires `parts[1].Length < MinimumDigits` to be false and `!parts.All(static part => part.All(char.IsAsciiDigit))` to be false. So **`ORD-2025-L0042` does not parse** (the `L` is not a digit).
- `src/Csps.Infrastructure/Persistence/Configurations/OrderConfiguration.cs:31` `builder.Property(order => order.Number).IsRequired().IsUnicode(false).HasMaxLength(OrderNumber.MaxLength);` and `:86` `builder.HasIndex(order => order.Number).IsUnique().HasDatabaseName("IX_Orders_Number");`. A 14-character ASCII number fits, and uniqueness is enforced.
- `src/Csps.Domain/Orders/OrderImportChecks.cs:155` `if (number.Length > OrderNumber.MaxLength)` and `:165` `return !rules.KeepLegacyNumber && !OrderNumber.TryParse(number, out _, out _)`. With `OrderImportRules.Default` (`OrderImportRules.cs:14` `KeepLegacyNumber = true,`) the `L` form is accepted.
- `src/Csps.Infrastructure/Orders/OrderNumberAllocator.cs:52-53` `// A number that is not ORD-{YYYY}-{NNNN} cannot collide with a given-out number, so every counter stays as it is.` then `if (!OrderNumber.TryParse(number, out var year, out var sequence))` returns early. **The per-year counter is untouched, exactly as D-01 wants.** The 07.1 run's "counter lifted: 2 notes" goes to 0 with `L` numbers.
- **Gap (propose P1):** `src/Csps.Application/Audit/AuditChangeLines.cs:446` `number = part.From is null && OrderNumber.TryParse(part.To, out _, out _) ? part.To : number;` and `:518` `if (!OrderNumber.TryParse(number, out _, out _))` returns `ParsedAuditChanges.None`. So **audit entries for a legacy order lose their order number, and delete, restore and permanent-delete snapshots of a legacy order are dropped from the audit view.** Fix in Phase 16 with a display-only recognizer, for example `OrderNumber.IsKnownFormat(text)` that also accepts `ORD-{YYYY}-L{4+ digits}`. The counter path stays unchanged. No other `src` or `web/src` code parses the number (grep this session).

### Retired list values (D-14 Garments, D-15 Cash, D-16 Others)
- `src/Csps.Domain/OrderLists/OrderListEntry.cs:14` `public const int NameMaxLength = 40;` and `:61` `public DateTimeOffset? RetiredAtUtc { get; private set; }`. Retired means `RetiredAtUtc` is set, and `Retire(now)` exists. Unique `NormalizedName` per list (`OrderListEntryConfiguration.cs:33`).
- `ImportOrderHandler` accepts a retired entry when `AllowRetiredListEntries` is on (`OrderImportRules.cs:22` `AllowRetiredListEntries = true,`).
- `src/Csps.Domain/OrderLists/OrderListSeed.cs:37` `new(new Guid("01a17fce-7806-77e1-91b7-d3b852f2fd1d"), "Cash", CategoryTones.Neutral),`; `:18` `public static readonly Guid OrderExpenseOthersId = new("01a17fce-7810-7507-bf1d-5a04ac95175a");`; `:52` `new(OrderExpenseOthersId, "Others", CategoryTones.Neutral),`.
- `src/Csps.Domain/Expenses/ExpenseCategorySeed.cs:16` `public static readonly Guid OthersId = new("f85e6b1c-b46f-4a00-8c4e-5148eb3b9704");` and `:33` `new(OthersId, "Others", CategoryTones.Neutral),`. This is the company expense Others.
- **Propose P7 (recommended): an import step, not a seed migration.** The Phase 16 import finds a product type whose normalized name is `GARMENTS` (active or retired). If there is none, it creates "Garments" and retires it in the same transaction. Why: a `HasData` seed adds a row to every database (dev, E2E and tests), changes the model snapshot, and would collide with the unique `NormalizedName` if staff already added "Garments" on live. The `review` verb reports from the live copy whether a Garments, Cash or Others entry exists, and its state (yes or no only).

### Legacy / unassigned holder and "Legacy import" (D-07, D-10)
- `src/Csps.Domain/Identity/LegacyHolder.cs:11` `public static readonly Guid Id = new("18ed889a-b94d-42f5-a5b0-ee2f47b437cd");` and `:20` `public const string DisplayName = "Legacy / unassigned";`. Seeded through `ApplicationUser.ForLegacyHolder()` with `IsActive = false`, no email and no password.
- It is excluded from money reads: `StaffMoneyReader.cs:36` `.Where(user => ids.Contains(user.Id) && user.Id != LegacyHolder.Id)`. So **money credited to the holder never shows in any balance**, and the D-13 preview must drop holder amounts the same way.
- **Gap (propose P5):** D-10 says unknown creators show "Legacy import". Reusing the holder id, the name lookups would show "Legacy / unassigned". Phase 16 needs a display rule: on Recorded by and Last changed by (not Received by or Paid by), the holder id reads "Legacy import". This is UI copy, settled in principle by D-10 and SEC-08 (which already names "Legacy import").

### Created and updated stamps (D-05, D-10, D-18): the biggest Phase 16 change
- `src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs:52-54` for `EntityState.Added`: `entry.Property(nameof(IAttributedRecord.CreatedById)).CurrentValue = actorId;` and `entry.Property(nameof(IAttributedRecord.CreatedAtUtc)).CurrentValue = now;`. **Every new record is stamped with the current actor (null = System for tools, via `NoCurrentActor`) and the clock.** Legacy created times and creators cannot survive the normal save path.
- `src/Csps.Domain/Orders/OrderImportSnapshot.cs:19` `public sealed record OrderImportSnapshot(string Number, OrderDetails Details, OrderStatus Status, IReadOnlyList<NewOrderItem> Items)`. It has no created or updated fields, and the child records (`NewOrderPayment`, `NewOrderExpense`, `NewOrderDiscount`, `NewOrderItem`) have none either.
- The status-changed time **can** already be set: `Order.Import` uses `history.Max(static row => row.ChangedAtUtc)`, and `ImportedStatusChange(OrderStatus? FromStatus, OrderStatus ToStatus, Guid? ChangedById, DateTimeOffset ChangedAtUtc)` (`OrderImportSnapshot.cs:8`) is supplied by the caller.
- **Propose P2 and P3:** (P3) add import attribution to the snapshot and its children: created by and at, updated by and at, per order and per child. (P2) a narrow interceptor seam: the interceptor keeps stamps on an Added entity that an import factory marked as pre-stamped, for example a domain `ImportAttribution` set only by `Order.Import` and the new import factories. SEC-08 stays true, because request bodies never reach entities. It needs a SEC-08 requirement amendment, a security review and new tests next to the existing forged-value tests. **Costly to undo** once imported data carries the stamps.

### Money on hand and transfers (D-11, D-12, D-13)
- `src/Csps.Domain/Money/MoneyOnHand.cs:14` `received + transfersIn - transfersOut - expensesPaid - refundsHandedBack;`. `StaffMoneySums.Balance()` passes `OrderExpensesPaid + CompanyExpensesPaid` as `expensesPaid`.
- The ledger union (`src/Csps.Infrastructure/Money/StaffLedgerQuery.cs`) has payments received, refunds, company expenses, order expenses, and transfers in and out. Deleted transfers and soft-deleted orders and expenses are excluded.
- `src/Csps.Domain/Money/MoneyTransfer.cs` has only `Record` and `RecordHandover`. `Record` refuses `recipient.Id == sender.Id`, a sender balance `<= 0m`, an amount above the sender's balance, and an inactive recipient. DB checks are at `MoneyTransferConfiguration.cs:20-21`: `"[Amount] > 0"` and `"[FromUserId] <> [ToUserId]"`.
- **Propose P4:** `MoneyTransfer.Import(from, to, amount, date, note, attribution)` with no balance or active check. It keeps the From and To differ rule: if both sides resolve to the holder, the transfer cannot be imported as is, so the mapping needs an owner rule (skip with a reconciliation note). Also `CompanyExpense.Import(...)`: `CompanyExpense` has only `Create`, which enforces the 30-day future rule, an active payer and an active category.
- `ImportOrderHandler` writes **no audit entry** ("An import is tooling, not a staff change, so it writes no audit entry"). The new import factories should match. P10-BL-08 transfer audit entries apply to staff actions only.

### Payments, discounts, order notes (D-32, D-35, D-36, D-18)
- `OrderRules.cs`: `NotesMaxLength = 2000` (line 30), `DiscountReasonMaxLength = 100` (line 54), `PaymentNotesMaxLength = 500` (line 63). `OrderPayment` and `OrderDiscount` have **no soft delete** and **no notes on discounts** (fields read: `Kind`, `Value`, `Reason`, `Position`, stamps).
- So D-35 (3 deleted payments) and D-36 (52 discount givers) must land in the **order's Notes** (2000 characters), or the giver in the discount `Reason` (100 characters; legacy Description is at most 24 characters plus giver text). Propose the order Notes, appended lines such as `Legacy payment removed: {date}, {amount}, received by {name}, removed by {name}.` and `Legacy discount "{reason}" given by {name}.` Names come from the D-07 match or "Legacy import". The 07.1 research measured the longest legacy `Note` at 12 characters, so length is safe; LEGACY-SCHEMA should still record the worst-case appended length.
- Legacy `PaidBy` (payer text, at most 30 characters) goes to payment Notes (500). It fits.

### Status mapping (OD-3, D-04) [VERIFIED: src/Csps.Domain/Orders/OrderStatus.cs:10-28]
`Pending = 1`, `Mockup = 2`, `InProduction = 3`, `Ready = 4`, `Delivered = 5`, `Completed = 6` (`/// <summary>Done and fully settled. An end state: the order is locked.</summary>`), `Cancelled = 7`.

### Proposals for LEGACY-MAPPING.md (owner approval; all built in Phase 16)

| # | Proposal | Kind | Door |
|---|----------|------|------|
| P1 | Audit display recognizes `ORD-{YYYY}-L{NNNN}` | Code | Reversible |
| P2 | Interceptor keeps import-set stamps (SEC-08 amendment) | Code, security | Costly after import |
| P3 | Import attribution on the snapshot and children | Domain code | Reversible before import |
| P4 | `MoneyTransfer.Import`, `CompanyExpense.Import` with named relaxations | Domain code | Reversible before import |
| P5 | Holder id reads "Legacy import" on Recorded by and Last changed by | UI copy | Reversible |
| P6 | Nullable `LegacyId int` with filtered unique index (`WHERE [LegacyId] IS NOT NULL`) on `CompanyExpenses` and `MoneyTransfers` (MIG-03, idempotent re-runs). Orders use the unique `L` number. Children save inside their order's transaction. | **Schema, additive** | Additive and nullable (not a drop or rename), but a schema change: owner approval |
| P7 | "Garments" created and retired by the import step (not `HasData`) | Import step | Reversible |
| P8 | Reuse seeded Cash and both Others ids | None | — |
| P9 | Deleted payments and discount givers as order-note lines | Mapping | Reversible before import |
| P10 | `CSPS_Legacy_Restore` set READ_ONLY (Phase 15 itself) | Script | Reversible (`SET READ_WRITE`) |

No JSON columns, no triggers, no drops or renames are proposed. MIG-03's "legacy order number" column is **not needed**: the legacy data has no order number, and D-01 builds one into `Orders.Number`.

## Private `_local/` outputs (focus area 3)

### Second restore for D-13: reuse `CSPS_RestoreDrill`
- **Name:** `CSPS_RestoreDrill`, through `tools/scripts/Restore-BackupDrill.ps1`. It is fixed in the script, never a parameter, drops only `[CSPS_RestoreDrill]`, takes a `.bak` only from `_local/`, verifies it before restoring, runs DBCC CHECKDB, and has `-Drop` [VERIFIED: script lines 1-60, 193-307; `RestoreDrillScriptTests`]. Plan 14-17 restored and dropped **this same Dec 3 file** into this name on 2026-12-03 [VERIFIED: 14-17-SUMMARY.md]. It is never `CSPS_Dev`, never `BetsLLC_*`.
- **Commands** (after preflight): `powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -BakPath _local\<dec-3 file>.bak` (the `Expected*` parameters are optional), then the `review` verb, then `powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -Drop`. The plan must not paste the console output or the `.bak` file name into any committed file. The script prints the file name.
- **Schema match:** the newest migration is `20261124001102_AddQuoteRequestOrderLink` and the Dec 3 backup carries release `deploy-20261126...`. So the current `CspsDbContext` model matches the copy, as long as **Phase 15 adds no migration** (Pitfall 9).
- **Alternative (not recommended):** a new fixed name such as `CSPS_LivePreview`. It would need a third restore script and its own test file.

### The three lists and one summary (all in `_local/legacy-discovery/`)

| File | Rows | Columns | Notes |
|------|------|---------|-------|
| `unfinished-orders-{stamp}.md` | 60 (58 In Progress, 2 Open) | legacy OrderId, order date (Manila), legacy status, CSPS-computed balance, fully paid yes/no, **Owner mark: done? (yes/no)** | Balance from `Order.Import(snapshot, OrderImportRules.Default, now, today)` in memory, then `.Balance`. Nothing saved. No customer name or notes. |
| `people-pairs-{stamp}.md` | 5 legacy users | pseudonym "Legacy staff N" (all 5 users, numbered by legacy Id order), legacy user name, legacy first and last name, legacy role, proposed CSPS account (name, email, role, active), match basis (email, name or none), record counts per kind (payments received, order expenses paid, company expenses paid, transfers from and to, CreatedBy, UpdatedBy, DeletedBy, discount giver), **Owner: confirm or correct** | CSPS accounts come from `StaffMoneyReader.ListStaffPeopleAsync` plus emails from the live copy. Match by normalized email first (legacy user names are emails), then exact first and last name. |
| `balance-preview-{stamp}.md` | one per CSPS staff member | name, now (live copy), legacy received, legacy order expenses, legacy company expenses, legacy transfers in and out, after | After = `new StaffMoneySums(id, name, now.Received + Δreceived, ...).Balance()`, the one domain formula. Holder amounts are listed separately as "not in any balance". Deleted legacy payments are excluded (D-35). |
| `review-summary-{stamp}.md` | counts only | pairs found, unmatched mentions per column, display-name mentions (D-08), holder uses per record kind | Passes `PrivacySelfCheck`. Its counts may be quoted in LEGACY-MAPPING. |

**How "after" is computed without ETL:** the deltas are pure in-memory sums over legacy rows. They use the D-07 pair map, the same sign rules as `StaffLedgerQuery`, and the existing `MoneyOnHand` formula. No row is written anywhere. This is analysis, not import.

**Owner corrections:** if the owner corrects a pair, record the correction as a dated ruling keyed by pseudonym. Feed it to a rerun through a small private override file, `_local/legacy-discovery/people-overrides.md` (pseudonym number to CSPS email), read only by the `review` verb. Never put real names or ids in code.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Target safety | A new connection-string check | `LegacySource` pattern (+ `LiveCopySource` clone) | Already refuses AttachDBFilename, failover partner, named pipes, other servers. 4 tested theories. |
| Write protection | Trusting "we only SELECT" | `ReadOnlyCommandGuard` + `WriteEvidence` (+ engine READ_ONLY) | Proven in 07.1 security review. |
| `_local/` file writing | `File.WriteAllText` | `FindingsWriter.ResolveTarget`/`WriteFileAsync` | Path-escape, link and overwrite refusal, with tests (CR-01 fixed for ubuntu separators). |
| Leak check | Ad hoc string search | `PrivacySelfCheck` (whole word, peso sign) | Owner-ruled behaviour (07.1 D-18, D-21). |
| Money on hand | A new formula | `MoneyOnHand.Of` via `StaffMoneySums.Balance()`; `StaffMoneyReader` for "now" | One formula. A second one drifts. |
| Order balance | Legacy `TotalBalance` | `Order.Import(...).Value.Balance` | D-06: CSPS always computes. |
| Restore of live copy | A new restore script | `Restore-BackupDrill.ps1` | Proven on the same file. |
| Doc privacy lint | New regexes | `MarkdownDoc.PrivateDetailsIn` (email, user path, work path, connection string, `(localdb)`, IPv4, URL host, host name) | Already self-tested in `MarkdownDocTests`. |

**Key insight:** this phase is about not leaking and not writing. Every guard it needs already exists and is tested. The work is coverage (17 tables, all columns) and the owner-review lists.

## Runtime state touched by this phase

Not a rename phase. The phase does touch database state, so it is listed here.

| Category | Items | Action |
|----------|-------|--------|
| Stored data | `CSPS_Legacy_Restore` (existing, verified D-19) | Optional P10: set READ_ONLY (reversible). No data change. |
| Stored data | `CSPS_RestoreDrill` (created for D-13, then dropped) | Restore, read, `-Drop`. Verify it is gone: the drill script says "not on ... Nothing to drop." on a second `-Drop`. |
| Live service config | None. The live site is untouched (D-168: no live data is created). | None |
| OS-registered state | None | None |
| Secrets and env vars | `CSPS_TEST_SQL` per process only | None |
| Build artifacts | Tool `bin/obj` | None |

## Common Pitfalls

### Pitfall 1: D-05 "completion, else last update" has no source column on Orders
**What goes wrong:** the legacy `Orders` table has `OrderDate` and no completion or updated date. The 58 columns read in 07.1 list only `CreatedBy`, `UpdatedBy` and `DeletedBy` as who-columns on Orders [VERIFIED: DraftColumnMap.cs]. **How to avoid:** propose a derived rule. Status-changed time is the latest of the order's child dates (`OrderItems.UpdatedDate`/`CreatedDate`, `Payments.PaymentDate`/`UpdatedDate`, `Discounts.UpdateDate`, `Expenses.SpentDate`/`UpdatedDate`), never before `OrderDate`, else `OrderDate`. Have the `schema` verb count how many orders have any later child date. The owner rules on it. The same gap applies to D-10's "Updated at" for orders.

### Pitfall 2: An owing order marked "done" becomes an uncollectable locked order
**What goes wrong:** D-04 imports marked orders as Completed. `OrderStatus.Completed` is "Done and fully settled. An end state: the order is locked." `AllowCompletedWithBalance` lets it import with a balance, but staff can then never record the remaining payment. Of the 60 unfinished orders, 27 owe money. **How to avoid:** raise it with the owner before the marks. Options: (a) an owing order marked done imports as **Delivered** ("a balance may still be owed"); (b) Completed anyway, writing the balance off in effect. Recommend (a).

### Pitfall 3: Every `Discounts.DiscountDate` is null
D-18 says to keep legacy DiscountDate. All 52 are null [CITED: 07.1-RESEARCH.md]. CSPS discounts have only CreatedAtUtc. Propose falling back to the order's created time, not the import time. MIG-10 says "otherwise from the import time", so this needs an owner answer.

### Pitfall 4: The audit view hides legacy order numbers
See P1. Without it, Manager audit screens show entries for legacy orders with no order number.

### Pitfall 5: Holder-only transfers
`CK_MoneyTransfers_FromTo_Different`. If both sides of a legacy transfer resolve to the holder, the row cannot be imported. Have the `schema` verb count transfer side match outcomes. Holder-side amounts never show in any balance.

### Pitfall 6: SQL `LEN` ignores trailing spaces, and the collation is case-insensitive
Count trailing spaces with `EndsWith(" ")` (LIKE) rather than length differences. Do people matching in memory with C# `Trim` and `OrdinalIgnoreCase`, as `PeopleMatching` does, not in SQL. The collation `SQL_Latin1_General_CP1_CI_AS` would also fold accents differently.

### Pitfall 7: Image URLs carry the old Cloudinary account id
`OrderImages.ImageUrl` holds the old cloud name, which is an account id. Count shapes only ("delivery URL: n of 3"). Never commit the host path. `MarkdownDoc.PrivateDetailsIn` flags URL hosts.

### Pitfall 8: `(localdb)` in the committed docs fails the doc lint
`MarkdownDoc.LocalDbName()` matches `\(localdb\)`. If LEGACY-SCHEMA or LEGACY-MAPPING run through `PrivateDetailsIn`, write "the default LocalDB instance" instead of the literal. Also avoid `Server=` or `Database=` text (connection-string detector).

### Pitfall 9: A migration in Phase 15 breaks the live-copy read
The `review` verb reads `CSPS_RestoreDrill` with today's `CspsDbContext` model. A new migration before the D-13 run (for example P6) would make the model ask for columns the Dec 3 copy lacks. Keep all migrations in Phase 16.

### Pitfall 10: Console and receipt text leak host ids
`Restore-BackupDrill.ps1` prints the `.bak` file name, which carries the host database id per D-13. Executor SUMMARYs must quote counts and exit codes only.

### Pitfall 11: Writing ETL before approval
Watch for drift: `OrderImportSnapshot` attribution fields, `MoneyTransfer.Import`, `CompanyExpense.Import`, interceptor changes, a migration, or `tools/Csps.LegacyMigration` showing up in a Phase 15 diff. Verification greps the phase diff for them (Validation Architecture).

### Pitfall 12: Pseudonym numbering drifts
`PeopleMatching` numbers only Admins. D-07 and D-08 need all 5 users (including the Company user) numbered once, by legacy Id order. The same numbering must be used in the private pairs list and the committed mapping.

## Code Examples

### Fixed verb dispatch (Program)
```csharp
// Source: pattern from tools/Csps.LegacyFitCheck/Program.cs (fixed targets, no arguments). Verbs carry no value.
return args switch
{
    [] => await FitCheckRunner.RunAsync(FitCheckTargets.Real, localRoot, TimeProvider.System, output, error, ct),
    ["schema"] => await DiscoveryRunner.SchemaAsync(DiscoveryTargets.Real, localRoot, TimeProvider.System, output, error, ct),
    ["review"] => await DiscoveryRunner.ReviewAsync(DiscoveryTargets.Real, localRoot, TimeProvider.System, output, error, ct),
    _ => await UsageAsync(error),
};
```

### Keyless constraint view (no raw SQL)
```csharp
// Source: same shape as CatalogViews.Configure (keyless ToView over INFORMATION_SCHEMA).
builder.Entity<LegacyKeyColumn>(entity =>
{
    entity.HasNoKey();
    entity.ToView("KEY_COLUMN_USAGE", "INFORMATION_SCHEMA");
    entity.Property(row => row.ConstraintName).HasColumnName("CONSTRAINT_NAME");
    entity.Property(row => row.TableName).HasColumnName("TABLE_NAME");
    entity.Property(row => row.ColumnName).HasColumnName("COLUMN_NAME");
    entity.Property(row => row.Ordinal).HasColumnName("ORDINAL_POSITION");
});
```

### Balance preview through the one formula
```csharp
// Source: src/Csps.Application/Money/StaffMoneySums.cs (Balance uses MoneyOnHand.Of).
var after = now with
{
    Received = now.Received + delta.Received,
    TransfersIn = now.TransfersIn + delta.TransfersIn,
    TransfersOut = now.TransfersOut + delta.TransfersOut,
    OrderExpensesPaid = now.OrderExpensesPaid + delta.OrderExpensesPaid,
    CompanyExpensesPaid = now.CompanyExpensesPaid + delta.CompanyExpensesPaid,
};
var (before, afterBalance) = (now.Balance(), after.Balance());
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `ORD-{year}-{OrderId}` trial numbers (07.1 D-25) | `ORD-{year}-L{OrderId D4}` (D-01) | 2026-12-10 | Counter no longer lifted. Audit display needs P1. |
| Only legacy Admin becomes staff | Admin, Company to Manager, Employee to Admin, matched to real CSPS accounts (D-07, D-08) | 2026-12-10 | `PeopleMatching` must cover all users and take a CSPS candidate list. |
| "Unknown (legacy)" trial payment method | Cash (D-15) | 2026-12-10 | Seeded Cash id. |
| Trial-only product type for Garments | Retired "Garments" (D-14) | 2026-12-10 | P7 import step. |

**Deprecated/outdated:** `DraftColumnMap`'s "Phase 15" reasons are replaced by the final `LegacyColumnMap`. Keep `DraftColumnMap` only if the fit check still needs it.

## Roadmap and requirement wording amendments (focus area 6)

These are wording changes, so they are owner calls. Show them at the approval checkpoint and record a dated ruling. No test parses ROADMAP.md or REQUIREMENTS.md (grep this session), so edits will not break CI.

| Where | Current text (abridged) | Proposed change | Ruling |
|-------|-------------------------|-----------------|--------|
| REQUIREMENTS MIG-05 | "Legacy images (if any) are uploaded to Cloudinary with a resumable mapping record" | "The 3 legacy order images are not migrated (15 D-17). They are listed in the reconciliation report with their legacy order." | D-17 |
| REQUIREMENTS MIG-06 | "Legacy user accounts (if any) become profiles... 'set your password' email at go-live" | "No legacy account is migrated (15 D-09): no CSPS user, no password, no email. Legacy people are matched to existing CSPS staff (15 D-07, D-08) or the Legacy / unassigned holder." | D-09 |
| REQUIREMENTS MIG-04 | "...preserving legacy keys and order numbers, and seeds the per-year order counters from them..." | "...gives each legacy order the number `ORD-{year}-L{id}` (15 D-01) and leaves the per-year counters untouched..." | D-01 |
| REQUIREMENTS MIG-03 | "(`LegacyId`, legacy order number)" | Per P6: `LegacyId` on the tables the approved mapping names. No legacy order number column. | P6 approval |
| REQUIREMENTS MIG-09 / MIG-10 | "amount, date, method, reference... stay exact" / "category... stay exact" | Add: "except the payment method, which is Cash (15 D-15), and the category, which is Others (15 D-16), as approved." | D-15, D-16 |
| ROADMAP Phase 16 goal | "...expense, image and user..." | Drop "image and user". Name images and users as listed and not migrated. | D-09, D-17 |
| ROADMAP Phase 16 SC2 | "seeds the per-year counters so the next new order continues the sequence" | "leaves the per-year counters untouched (legacy numbers use the `L` form, 15 D-01)" | D-01 |
| ROADMAP Phase 16 SC3 | "Images and users..." | "Images and users: the 3 legacy images and the 5 legacy accounts are not migrated. The reconciliation report lists them (15 D-09, D-17)." | D-09, D-17 |
| ROADMAP Phase 16 owner-decision bullets | legacy dates, ties, numbers | Mark them settled by 15 D-01, D-02 and D-05. | — |
| ROADMAP Phase 17 SC3 | "...and migrated users have received their set-password emails." | Remove that clause (15 D-09). | D-09 |

## Guards that must stay true (focus area 5)

- `tests/Csps.ArchitectureTests/NoInlineSqlTests.cs` scans `src/` only, and `AllowedFiles` is empty. Phase 15 adds nothing under `src/`. If P1 lands early by mistake, it is still LINQ-free text code.
- `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs` scans every `.cs` file in the tool for `ExecuteSql`, `FromSql`, `SqlQuery`, `SqlCommand`, `CreateCommand(`, `ExecuteReader`, `ExecuteNonQuery`, `ExecuteScalar`, `EnableSensitiveDataLogging`, `LogTo(`, `LoggerFactory`, CommandText assignment, `SqlConnection` (except `ClearAllPools`), and `DbCommand` outside the guard file. **This is how the tool is "exempted"**: it is not under `src/`, and it has its own stricter scan. New `Discovery/` files fall under it automatically.
- `TheRunnerNeverCommitsTheReadTransaction` checks for "BeginTransactionAsync" and no commit. The discovery runner should follow the same pattern (one read transaction, never committed) and get the same test.
- `SolutionLayoutTests`: no new project means no list change.
- `CutoverRunbookTests` (receipt script) and `RestoreDrillScriptTests` (drill script, including the exact parameter list) must be updated test-first if either script changes.
- `StartupSafetyTests`: untouched, because nothing in `src/Csps.Server` changes.
- `.gitignore` has `_local/` (line 2), and `CutoverRunbookTests` asserts it.
- gitleaks is available locally (WinGet install). Use the repo's scan before each commit and add the manual check for emails, names, URLs and amounts in the two new docs.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | Legacy schema facts (17 tables, 988 rows, column types, FKs, 2 procedures, null DiscountDate, user name = email) are still true of the restore | What exists | Low. Same verified `.bak` (D-19). The `schema` verb re-reads all of it. |
| A2 | `MoneyTransfers` has `TransferFrom`, `TransferTo`, `TransferAmount`, `TransferDate` plus unknown other columns; `OrderImages` has `ImageUrl` and `PublicId` plus unknown others | CSPS targets, Pitfall 5 | Low. The `schema` verb inventories them, and the final column map must then list them. |
| A3 | `CspsDbContext` built with `CspsDbContextOptions.Configure` plus `ReadOnlyCommandGuard` runs `StaffMoneyReader` queries without tripping the guard (single LINQ SELECTs) | Pattern 5 | Medium. If EF issues a non-LINQ command (for example on connection open), the guard throws. A failing-first test against a fake live copy will show it. |
| A4 | The Dec 3 live copy matches today's model (newest migration 2026-11-24, deploy 2026-11-26) | Private outputs | Low. Release id from 14-17-SUMMARY. A query failure would show it immediately. |
| A5 | Engine READ_ONLY does not disturb `WriteEvidence` (index usage stats) or the fit check's read transaction | Pattern 6 | Low. Reads and BEGIN TRAN work on read-only databases. Prove it with one fit-check re-run. |
| A6 | Legacy who-columns (CreatedBy and so on) hold user names (emails) like PaidTo | Pitfall 1, people pairs | Medium. D-08 asks to check display names. The `schema` verb counts both. |

## Open Questions (for the owner, before or at the approval checkpoint)

1. **Status-changed and updated time for orders (D-05, D-10).** Orders has no completion or update date. Recommend the latest child date, never before the order date.
2. **Owing orders marked "done" (D-04).** Recommend Delivered rather than a locked Completed with a balance.
3. **Discount created time (D-18).** All DiscountDate values are null. Recommend the order's created time, not the import time.
4. **Deleted payments and discount givers (D-35, D-36, D-18): where the note goes.** Recommend order Notes lines (P9).
5. **Status-history person (D-37).** Recommend the matched Orders.UpdatedBy, else "Legacy import" (holder).
6. **Transfers whose sides both resolve to the holder.** Skip with a reconciliation note, if any exist.
7. **P6 LegacyId columns** (additive schema) and **P2 stamp seam** (security-sensitive): approve, change or reject.
8. **Engine READ_ONLY on the restore (P10)**, given the shared-instance plan-cache clear.
9. **Live-copy name:** reuse `CSPS_RestoreDrill` (recommended) or a new name.
10. **Roadmap and requirement wording** (table above).

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, tool, tests | ✓ | 10.0.405 (`global.json` pins 10.0.405, latestPatch) | — |
| Windows PowerShell | restore scripts, preflight | ✓ | 5.1 | — |
| LocalDB `MSSQLLocalDB` | restore, tool, tests | ✓ installed, **state Stopped** at research time | 17.0.x | Start from inside the app session when the executor needs it (see memory note on LocalDB in-app visibility). Research did not start it. |
| `CSPS_Legacy_Restore` | `schema`, `review` | Not checked (LocalDB stopped) | — | Restore-LegacyReceipt.ps1 if missing |
| sqlcmd | not required | ✓ | 15.0 | — |
| gitleaks | commit scan | ✓ | WinGet install | — |
| preflight.ps1 | before tool and LocalDB test runs | ✓ | — | — |
| `_local/` legacy and Dec 3 `.bak` files | restores | ✓ folder present (10 entries; contents not read) | — | — |

**Missing dependencies with no fallback:** none.
**Note:** LocalDB was Stopped. Per the owner's rule, research did not start it or query any database. Legacy facts are cited from 07.1.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit.v3 on Microsoft.Testing.Platform, Shouldly |
| Config file | `global.json` (`"runner": "Microsoft.Testing.Platform"`), `tests/Directory.Build.props` |
| Quick run command | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*<ClassName>*"` (LocalDB by default; run preflight first) |
| Doc lint quick run | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests*"` |
| Full suite command | `dotnet test --project tests/Csps.LegacyFitCheck.Tests` and `dotnet test --project tests/Csps.ArchitectureTests` (process-level `CSPS_TEST_SQL=localdb` is optional; unset means LocalDB) |

### Phase Requirements to Test Map
| Req / SC | Behavior | Test Type | Automated Command | File Exists? |
|----------|----------|-----------|-------------------|-------------|
| MIG-01 / SC1 | Restore script sets READ_ONLY only on `[CSPS_Legacy_Restore]`, after RECOVERY | script text | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CutoverRunbookTests*"` | ✅ file, ❌ new fact |
| MIG-01 / SC1 | Tool refuses every target but the restore (and the live copy for `review`) | unit | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*LegacySourceTests*"` and `"*LiveCopySourceTests*"` | ✅ / ❌ Wave 0 |
| MIG-01 / SC1 | `schema` run leaves write evidence unchanged and reports `is_read_only` | integration (fake DB) | `--filter-class "*DiscoveryRunnerTests*"` | ❌ Wave 0 |
| MIG-01 / SC1 | Only fixed verbs are accepted; anything else is 64 | unit | `--filter-class "*ProgramTests*"` | ✅ (rewrite) |
| MIG-01 / SC2 | Catalog reads every table, column, type, nullability, length, PK, FK, unique index, procedure | integration (fake DB with FK and procedure) | `--filter-class "*SchemaCatalogTests*"` | ❌ Wave 0 |
| MIG-01 / SC2 | Column profile counts nulls, blanks, lengths, trailing spaces, >2 decimals, time shapes, without materializing values | integration | `--filter-class "*ColumnProfileTests*"` | ❌ Wave 0 |
| MIG-01 / SC2 | Credential columns never appear in a projection | source scan | `--filter-class "*LegacyModelTests*"` (rewritten) | ✅ (rewrite) |
| MIG-01 / SC2 | Schema facts file holds no read value (sentinel names, emails, URL host) and no peso sign | integration | `--filter-class "*SchemaFactsRendererTests*"` | ❌ Wave 0 |
| MIG-01 / SC2 | LEGACY-SCHEMA.md: timestamp line, all 17 tables, every column in `LegacyColumnMap`, required sections (tables and row counts, keys and relationships, value shapes, anomalies, images, user accounts, other objects), `MarkdownDoc.PrivateDetailsIn` empty, no `₱` | doc lint | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests*"` | ❌ Wave 0 |
| MIG-02 / SC3 | Every legacy column in `LegacyColumnMap` has a target or "Not migrated:" reason in LEGACY-MAPPING.md; MIG-09 and MIG-10 rule sections present; only "Legacy staff N" pseudonyms; proposals table present | doc lint | same `LegacyDocsTests` | ❌ Wave 0 |
| MIG-02 / SC3 | `LegacyColumnMap` covers every column the fake 17-table restore has (unknown or missing = finding) | unit | `--filter-class "*ColumnInventoryTests*"` | ✅ (extend) |
| D-07, D-08 | People proposal: all users numbered by Id; email, then name match; role rule; display-name mention count | unit | `--filter-class "*PeopleProposalTests*"` | ❌ Wave 0 |
| D-04 | Unfinished list: Open and In Progress only, CSPS-computed balance, no customer name | unit | `--filter-class "*UnfinishedOrdersTests*"` | ❌ Wave 0 |
| D-13 | Balance preview: now plus deltas through `StaffMoneySums.Balance()`; holder excluded; deleted payments excluded | unit | `--filter-class "*BalancePreviewTests*"` | ❌ Wave 0 |
| D-01 | Final mapping builds `ORD-{Manila year}-L{OrderId D4}` | unit | `--filter-class "*DraftMappingTests*"` (or the new mapping test) | ✅ (extend) |
| SC4 | No ETL before approval | manual checkpoint + diff grep | `git diff --name-only main...HEAD` must show no `tools/Csps.LegacyMigration`, no `Migrations/`, no change to `RecordStampInterceptor.cs`, `OrderImportSnapshot.cs`, `MoneyTransfer.cs` or `CompanyExpense.cs` before the approval ruling | manual |
| SC4 | Owner approval recorded | manual (blocking `checkpoint:human-verify`) | LEGACY-MAPPING.md "Approval" section with date, and a ruling in 15-CONTEXT | manual |
| Runtime | `CSPS_RestoreDrill` dropped after the review | manual + script | `Restore-BackupDrill.ps1 -Drop` reports nothing to drop | manual |

### Sampling Rate
- **Per task commit:** the class-filtered command for the file touched.
- **Per wave merge:** full `tests/Csps.LegacyFitCheck.Tests` and `tests/Csps.ArchitectureTests`, after preflight.
- **Phase gate:** both suites green with zero warnings, the doc lint green on both docs, the fit check re-run (optional) green, and the owner approval recorded, before `/gsd-verify-work 15`.

### Wave 0 Gaps
- [ ] `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyDatabase.cs`: extend to all 17 tables, with one FK, one procedure and sentinel values in who-columns, names and URLs.
- [ ] A fake live copy: a migrated `CSPS_Test_<guid>` via `CspsDatabase` with two staff, one payment and one company expense.
- [ ] New test files: `SchemaCatalogTests`, `ColumnProfileTests`, `SchemaFactsRendererTests`, `DiscoveryRunnerTests`, `LiveCopySourceTests`, `PeopleProposalTests`, `UnfinishedOrdersTests`, `BalancePreviewTests`.
- [ ] `tests/Csps.ArchitectureTests/LegacyDocsTests.cs`, which reads `LegacyColumnMap` through a shared constant list, or parses the doc tables against a list duplicated in the test.
- [ ] No framework install needed.

## Security Domain

`security_enforcement: true`, ASVS level 1.

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | No sign-in surface. Legacy password hashes are only null-counted, never read (D-09). |
| V3 Session Management | no | — |
| V4 Access Control | yes (data stores) | Fixed-target guards (`LegacySource`, `LiveCopySource`), engine READ_ONLY, `ReadOnlyCommandGuard` |
| V5 Input Validation | yes (CLI) | Allow-listed verbs only. No values. Usage error 64. |
| V6 Cryptography | no | — |
| V7 Error handling and logging | yes | Console prints counts and relative paths only; failures name the exception type only (existing runner rule); no EF logging (scan-banned). |
| V8 Data protection | yes | Personal data only in `_local/`; `PrivacySelfCheck`; doc lint; gitleaks plus manual scan. |

### Known Threat Patterns

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Tool pointed at `CSPS_Dev` or `BetsLLC_*` | Tampering | Constant targets, guard refusals, tests with `BetsLLC_Main`, `CSPS_Dev`, `CSPS_E2E`, `master` |
| Accidental write to the restore or live copy | Tampering | LINQ-SELECT-only interceptor, SaveChanges throws, write evidence, engine READ_ONLY |
| Personal data in a committed doc or summary | Information disclosure | Counts-only renderer, `PrivacySelfCheck`, `LegacyDocsTests` with `MarkdownDoc.PrivateDetailsIn`, gitleaks, manual scan |
| Old Cloudinary account id leaked through image URLs | Information disclosure | Shape counts only; URL host detector |
| Host database id leaked through the `.bak` file name | Information disclosure | Never quote script console output or file names; drill receipt stays in `_local/` |
| Live copy opened by the app sends queued outbox mail | Elevation / side effect | Never start the app on `CSPS_RestoreDrill` in this phase; the tool only reads; drop it after (backup-restore.md mail safety) |
| Path escape or link in `_local/` writes | Tampering | `FindingsWriter.ResolveTarget` and link refusal |

## Sources

### Primary (HIGH confidence, read this session)
- `tools/Csps.LegacyFitCheck/**` (Program, Source, Mapping, Findings, FitCheckRunner, Trial/TrialImport)
- `tests/Csps.LegacyFitCheck.Tests/{ToolSourceRulesTests,LegacyModelTests,ProgramTests,LegacySourceTests}.cs`, `Fakes/FakeLegacyDatabase.cs`
- `tools/scripts/Restore-LegacyReceipt.ps1`, `tools/scripts/Restore-BackupDrill.ps1`, `docs/operations/legacy-fit-check.md`, `docs/operations/backup-restore.md`
- `src/Csps.Domain/Orders/{OrderNumber,OrderNumberCounter,OrderImportRules,OrderImportSnapshot,OrderImportChecks,Order,OrderInputs,OrderStatus,OrderRules,OrderPayment,OrderDiscount}.cs`
- `src/Csps.Domain/OrderLists/{OrderListSeed,OrderListEntry}.cs`, `src/Csps.Domain/Expenses/{CompanyExpense,ExpenseCategory,ExpenseCategorySeed}.cs`, `src/Csps.Domain/Identity/LegacyHolder.cs`, `src/Csps.Domain/Money/{MoneyTransfer,MoneyOnHand}.cs`, `src/Csps.Domain/Common/IAttributedRecord.cs`
- `src/Csps.Application/Orders/ImportOrderHandler.cs`, `src/Csps.Application/Audit/AuditChangeLines.cs`, `src/Csps.Application/Money/StaffMoneySums.cs`
- `src/Csps.Infrastructure/Persistence/{RecordStampInterceptor,CspsDbContextOptions,NoCurrentActor}.cs`, `Configurations/{OrderConfiguration,MoneyTransferConfiguration,OrderListEntryConfiguration,OrderDiscountConfiguration,OrderPaymentConfiguration}.cs`, `src/Csps.Infrastructure/Money/{StaffMoneyReader,StaffLedgerQuery}.cs`, `src/Csps.Infrastructure/Orders/OrderNumberAllocator.cs`, `src/Csps.Infrastructure/DependencyInjection.cs`, migrations folder listing
- `tests/Csps.ArchitectureTests/{NoInlineSqlTests,SolutionLayoutTests,CiWorkflowTests,CutoverRunbookTests,RestoreDrillScriptTests,HostingRecordTests,MarkdownDoc}.cs`
- `.planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md`, `07.1-{CONTEXT,DRAFT-MAPPING,FINDINGS}.md`, `REQUIREMENTS.md` (MIG-01 to MIG-10, SEC-08, ORD-22, ORD-23), `ROADMAP.md` (Phases 15 to 17), `14-17-SUMMARY.md`, `14-CONTEXT.md` (D-168), `10-CONTEXT.md` (D-111), `config.json`

### Secondary (MEDIUM confidence)
- `.planning/phases/07.1-legacy-fit-check-read-only/07.1-RESEARCH.md`: legacy catalog and aggregate facts from 2026-10-29 (not re-queried; LocalDB Stopped)
- learn.microsoft.com, "ALTER DATABASE SET options": READ_ONLY semantics, exclusive access, instance plan-cache clear

### Tertiary (LOW confidence)
- None

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH. No new packages; everything is in the repo.
- Existing tool and gap: HIGH. Every file read.
- CSPS targets and proposals: HIGH for the facts (quoted); MEDIUM for the proposal shapes (owner and Phase 16 decide).
- Legacy schema facts: MEDIUM. Cited from 07.1, same verified `.bak`.
- Pitfalls: HIGH for the code-derived ones (1, 2, 4, 5, 8, 9); MEDIUM for the data-derived ones (3, 7).

**Research date:** 2026-12-10
**Valid until:** 2027-01-09 (stable: in-repo code, unless Phase 16 work starts or a migration lands)
