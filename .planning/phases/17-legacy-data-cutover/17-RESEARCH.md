# Phase 17: Legacy Data Cutover - Research

*Created: 2026-12-23T18:12:16-06:00 · Updated: 2026-12-23T22:22:53-06:00*

**Researched:** 2026-12-23
**Domain:** one-time live data import, reconciliation, shared-host backup and restore, go-live checks
**Confidence:** HIGH for the repo parts, LOW to MEDIUM for the host's restore page

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### Already settled (carried forward, do not re-ask)
- **Route:** the owner runs the tool from their own PC with `--live`, the hidden prompt and the app login (16 D-17, D-19 to D-21). Claude never sees the connection string. The connection is `Encrypt=True` with the certificate checked, without `TrustServerCertificate=True` (16-LIVE-DRY-RUN.md).
- **Safety:** a fresh dry run comes before a real run (16 D-06). A rejected row stops the run before anything is written (16 D-01). A re-run finishes an interrupted import (16 D-04, D-05, D-62). Changed people pairs stop the run (16 D-46, D-51).
- **Pass bar:** any unexplained difference blocks the cutover (16 D-12). The owner reads and signs off the live report with a dated number (16 D-13).
- **No data on the live site before the import** (14 D-168).
- **No legacy accounts are imported** (15 D-09), so there are no set-password emails. CUT-03 in REQUIREMENTS.md still mentions them. Align it with the approved Phase 17 SC3 wording (15 D-38).

#### Cutover day
- **D-01:** **The import runs at any time the owner is free.** There is no fixed kind of time slot. The owner names the date once the preparation is finished. (owner, 2026-12-23)
- **D-02:** **The whole site is paused with the holding page during the import.** Use the existing `offline` and `online` actions of the Deploy workflow. No Deploy runs while the page is up, because a Deploy takes it down. (owner, 2026-12-23)
- **D-03:** **The new version is deployed a few days before the import.** On the day only the data changes. The live site was last deployed on 2026-12-11 and lacks the Phase 16 code. This changes roadmap SC2, which puts "deploy and smoke test" after the import: the planner rewords SC2 and CUT-02 to match. (owner, 2026-12-23)
- **D-04:** **Other staff get their accounts only after the owner signs off the import.** The people match stays as confirmed in 15 D-30. (owner, 2026-12-23)

#### Backups
- **D-05:** **No automatic backup is built.** The owner makes a backup from the host by hand every month. This closes 09 D-51. Plans 09-31 and 09-32 are not revived. It replaces answers given a few minutes earlier in the same discussion (a weekly copy fetched by the PC). Owner's words: "we can ignore back up I will manually get a back up from the host every month". (owner, 2026-12-23) — **Reversibility:** reversible — a job can be planned later.
  - Effect: at worst, about a month of entered work could be lost.
  - The planner rewords "scheduled DB backups" in CUT-01 and roadmap SC1 to the monthly backup by hand, and updates the D-51 sentence in `docs/operations/backup-restore.md`.
- **Claude's reading, not a ruling:** D-05 covers routine backups. The one fresh backup right before the import stays, because CUT-02 requires it and it is the only way to undo. The owner was told this reading in the discussion.

#### Checks
- **D-06:** **The owner checks 10 mixed orders by eye in the live admin.** They cover a discount, a deleted payment kept as a note, expenses, an unpaid balance, the oldest and the newest. The owner also checks the dashboard and their money on hand. The list of order numbers stays in `_local/`, never in git. (owner, 2026-12-23)
- **D-07:** **The new reconciliation check is complete.** On top of 16 D-139 (who created, received and paid; created and updated times), it also compares who last changed each record and when each order's status last changed. Any difference is unexplained and fails the result. It is built and run on the rehearsal database, and the owner signs off the new report before the live import. (owner, 2026-12-23)

#### After go-live
- **D-08:** **The live site is watched closely for 2 weeks.** Daily for the first 3 days, then twice a week. (owner, 2026-12-23)
- **D-09:** **The owner does the watching with a short checklist, about 5 minutes each time.** Look for errors in the host log, sign in, open an order and a payment. The owner pastes counts only, never log lines with personal data, and Claude looks into anything odd. (owner, 2026-12-23)

#### Undo and point of no return
- **D-10:** **The point of no return is when the owner accepts the sample orders** (D-06). The holding page comes down for those checks, so any quote request sent in that gap is copied by hand before an undo. After the owner's yes, problems are fixed forward. (owner, 2026-12-23) — **Reversibility:** one-way — after this point, restoring the backup would lose newer live data.
- **D-11:** **The undo is practised once on the live site before the import,** while the database is nearly empty: holding page up, make and download a host backup, restore it in the control panel, check that the owner can sign in. The control-panel restore has never been tried on this site. The owner accepted the risk that a failed restore could keep the site down until the database is rebuilt. The rebuild steps are written down before the practice. (owner, 2026-12-23)
- **D-12:** **A failed import gets one resume, then the undo.** If the run stops partway, resume it once. After a second stop, or any difference in the report, restore the backup, reopen the site and try another day. Nothing is fixed on the spot. (owner, 2026-12-23)
- **D-13:** **The legacy backup and the old site's files are kept for 1 year after go-live, then the owner is asked.** Nothing is deleted without the owner's yes. (owner, 2026-12-23) — **Reversibility:** one-way — a deleted backup is the only full record of what was not imported.

### Claude's Discretion
- The layout of the runbook, the watch checklist and the way the 10 sample orders are picked.
- Whether the Phase 17 runbook is a new file. `docs/operations/cutover-runbook.md` is the finished Phase 3 site switch, so its record should not be overwritten.

### Deferred Ideas (OUT OF SCOPE)
- **Automatic backups:** declined for now (D-05). They can be planned later.
- **Removing the import tool:** a later cleanup (16 D-34).
</user_constraints>

<phase_requirements>
## Phase Requirements

The wording below is today's. CUT-01 and CUT-02 must be reworded (D-03, D-05), and CUT-03 too (15 D-09, D-38). See "Wording to change".

| ID | Description | Research Support |
|----|-------------|------------------|
| CUT-01 | Production hosting is ready: production SQL login with least privilege, scheduled DB backups enabled, a restore procedure tested once, TLS certificate and HSTS active after verification, and SPF/DKIM/DMARC configured on the sender domain | "Production facts to re-check", "Backup and restore on the host", D-07 check design, deploy facts |
| CUT-02 | A legacy data cutover runbook exists and is executed with the owner present: maintenance notice, a fresh backup of the live CSPS database kept as the rollback, ETL from the verified legacy `.bak` + 100% reconciliation, deploy + smoke test, owner verifies sample orders and totals, a documented point of no return and a rollback plan | "The day, in order", "Resume and stop table", "Sample orders", undo and rebuild steps |
| CUT-03 | After go-live, logs, errors and key flows (sign-in, order create, payments) are monitored for an agreed period, and migrated users receive their set-password emails | "Watch checklist", "Carried-over checks" |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- Decisions are the owner's. Ask, record as a dated `D-NN`, never auto-approve a human gate, even in away mode.
- Test first. Zero warnings. Quote the result before saying done.
- No new packages without the check and the owner's yes. Free only. This phase needs none.
- No inline SQL in application code. No new triggers (OR-7). No drops, renames or lossy changes without asking.
- Never touch `BetsLLC_*` databases, or TheBETSLLC's ports or processes. Run the preflight before servers, end-to-end tests or full test runs.
- LocalDB is the default instance with `CSPS_*` databases. Automated cleanup may drop only `^CSPS_Test_[0-9a-f-]{36}$`. Set `CSPS_TEST_SQL` per process only.
- `_local/` holds production data: never commit, upload, deploy or quote it. The legacy backup is restored only into `CSPS_Legacy_Restore`.
- The repo is public. No server or database names, account ids, emails, customer data or user paths in tracked files. Scan before each commit and push. Stage by path.
- Merges go only through `tools/scripts/Merge-PullRequest.ps1`, on the owner's instruction.
- Every markdown file carries created and updated timestamps. Plain English. No long dash in client code or copy.
- No command that reads stdin. No background shell left running.

## Summary

Most of this phase is careful operation, not code. The import tool, the live route and the deploy are built and proven. **The roadmap's research flag is closed:** the owner's dry run on 2026-12-23 reached the live database from their own PC, encrypted, with the app login, and reported 91 orders and 189 company expenses to import [VERIFIED: .planning/phases/16-legacy-data-import/16-LIVE-DRY-RUN.md]. That run only read. The first live write, the typed-name prompt and `reconcile --live` are used for the first time on the day.

Two pieces of code are needed, both in the import tool. First, the D-07 check: today the reconciler only notices a **missing** creator, receiver or payer. It never checks for the **right** person, and it reads no times at all. Second, the tool writes its committed summary to one fixed Phase 16 path, even with `--live`. A live reconcile would overwrite the signed rehearsal record. No database migration is needed.

The largest unknown is the control-panel restore. The host's help pages describe a "Restore Database" button, but the steps show it beside a **newly created** database. They do not say whether it can overwrite an existing one, or what happens to the extra app login. D-11's practice run answers this, so its rebuild steps must be written first and must cover both cases.

**Primary recommendation:** build the D-07 check and the summary path first, sign off a new rehearsal report, deploy, practise the undo, then run the day from a new runbook, `docs/operations/legacy-cutover.md`.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| D-07 people and time check | Owner PC tool (`tools/Csps.LegacyMigration/Reconciliation`) | none | The reconciler reads both databases itself and shares no code with the import (16 D-14, D-69) |
| Live import | Owner PC tool | Live database | Direct encrypted SQL connection. The web app is not involved |
| Holding page | IIS site files, through the GitHub Deploy workflow | none | `app_offline.htm` stops the app, not the database |
| Backup and restore | Host control panel (owner) | Owner PC (`_local/`) | Only the panel can do it on this plan |
| Rebuild after a failed restore | Host panel plus the owner's SSMS and the bootstrap tool | Deploy workflow | Reuses Phase 3 steps |
| Sample checks and watching | Live admin site (owner) | none | D-06 and D-09 are checks by eye |
| Wording and records | `docs/`, `.planning/` | Doc-fact tests in `tests/Csps.ArchitectureTests` | Tests pin some of the wording |

## Standard Stack

No new library. Everything is in the repo already.

| Tool | Version | Purpose |
|------|---------|---------|
| `tools/Csps.LegacyMigration` | in repo | `dry-run`, `import`, `reconcile`, all with `--live` |
| .NET SDK | 10.0.405 on this PC [VERIFIED: `dotnet --version`] | builds and runs the tool |
| xunit.v3 and Shouldly | as pinned in `Directory.Packages.props` | tests |
| `tools/scripts/Invoke-LegacyRehearsal.ps1` | in repo | full local rehearsal, about 50 seconds |
| `tools/scripts/Restore-BackupDrill.ps1` | in repo | proves a host backup on this PC |
| Deploy workflow (`.github/workflows/deploy.yml`) | in repo | `deploy`, `offline`, `online` |

**Alternatives considered:** none. The route is locked.

## Package Legitimacy Audit

No package is installed or bumped in this phase. Nothing to audit.
**Packages removed due to [SLOP] verdict:** none. **Packages flagged [SUS]:** none.

## Findings by question

### 1. The D-07 check: what exists and what is missing

**Today** [VERIFIED: tools/Csps.LegacyMigration/Reconciliation/OrderRowComparison.cs:40-70, CompanyExpenseRows.cs:41-57]:

| Record | Compared today | Missing for D-07 |
|---|---|---|
| Order | date, status, figures, text | creator, created time, last changed by, updated time, status-changed time |
| Item | quantity, price, text | creator, created time, last changed by, updated time |
| Payment | date, amount, method, reference, text | the same four, plus **received by** |
| Discount | amount, text | the same four |
| Order expense | date, amount, category, text | the same four, plus **paid by** |
| Company expense | amount, date, category, text | the same four, plus **paid by** |

- `Reconciler.AttributionGaps` only tests `CreatedById is null` and `== Guid.Empty` [VERIFIED: tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs:232-254]. A payment credited to the wrong person passes today.
- `CspsSide` reads `CreatedById`, `ReceivedByUserId` and `PaidByUserId`. It does not read `CreatedAtUtc`, `UpdatedById`, `UpdatedAtUtc`, `StatusChangedAtUtc` or the status history [VERIFIED: tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs:12-87, 111-191].

**Locked expected values.** Sources: LEGACY-MAPPING.md, 15 D-10, D-18, D-32, D-33, D-35, 16 D-36, D-47, D-52, and the import's own rules [VERIFIED: tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs:12-92].

A stored legacy time is read as UTC, with milliseconds kept. A person text goes through the approved matcher. No match means the Legacy holder.

| Record | Created by | Created at | Last changed by / at | Money person |
|---|---|---|---|---|
| Order | `Orders.CreatedBy`, else holder | `Orders.OrderDate`, plus the tie offset | `Orders.UpdatedBy` named: that person, at the **status-changed time** (15 D-32). Blank: nothing | none |
| Item | `OrderItems.CreatedBy`, else holder | own `CreatedDate`, else the order's created time | `UpdatedBy` / `UpdatedDate` | none |
| Payment (kept only) | `Payments.CreatedBy`, else holder | `PaymentDate` | `UpdatedBy` / `UpdatedDate` | received by `PaidTo` |
| Discount | always the holder | own `DiscountDate`, else the order's created time | `UpdatedBy` / `UpdateDate` | none |
| Order and company expense | always the holder | `SpentDate` | `UpdatedBy` / `UpdatedDate` | paid by `PaidBy` |

- **Updated stamp (16 D-36):** a name with no time takes the record's own created time. A time with no name takes the holder. Neither means both stay empty.
- **Status-changed time (15 D-32, 16 D-47):** the latest of item `CreatedDate` and `UpdatedDate`, kept-payment `PaymentDate` and `UpdatedDate`, discount `UpdateDate` **only**, and order-expense `SpentDate` and `UpdatedDate`. It is never earlier than the order's created time. A deleted payment does not count.
- **Tie offset (16 D-52):** orders with the same stored time get 1 ms steps in legacy id order. The real data has 0 tie groups, but the check must still know the rule, because the fake test data has ties.
- **Status history (15 D-35):** one row, from nothing to the order's status, by the matched `Orders.UpdatedBy` or the holder, at the status-changed time.

**Can the values be overwritten?** No. The save step keeps imported stamps: `case EntityState.Added when importing && CarriesAddedImportStamp(entry): break;` [VERIFIED: src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs:62-63]. A later **change** to the same record would be stamped as a staff edit, so each record is saved once. The code is right by reading. Nothing proves it on the real rows yet, and that is what D-07 adds.

**How to build it:**

1. Add the missing fields to the `Csps*` records in `CspsSide.cs`, the `Map` method and the company-expense `Select`. Add `.Include(order => order.StatusChanges)`; the navigation exists [VERIFIED: src/Csps.Domain/Orders/Order.cs:144].
2. Add a new file, `Reconciliation/AttributionComparison.cs`, with its own expected values from the raw legacy rows. It must **not** call `LegacyAttribution`, `TieOffsets` or `LegacyPeople`. `ReconcilerIndependenceTests` guards this.
3. Person lookup: `NoteNames.FindUser` plus `UserMatcher.Match` already do this inside the reconciler, but return a **name**. Extract a small shared class that returns the staff **id**, or `LegacyHolder.Id`. Both can then use it [VERIFIED: tools/Csps.LegacyMigration/Reconciliation/NoteNames.cs:42-63].
4. Child rows carry no legacy id in the target. Compare them as a multiset per order, **with their existing fields**, so a swapped receiver between two payments shows. Comparing people alone would miss that swap.
5. `OrderRowComparison.Differs` treats the **last** value of a row as text and hides a text-only difference [VERIFIED: tools/Csps.LegacyMigration/Reconciliation/OrderRowComparison.cs:77-96]. Do not append people or times after the text. Use a separate comparison that leaves text out.
6. Company expenses pair by legacy id, so compare them field by field.
7. Reasons name fields only, never a value, name or time.
8. Every difference is unexplained. `ExplainedClasses` is a closed list and gets no new class.
9. Add one new area name to `ReconcileArea.All`. Today it is `[Counts, Sums, OrderFigures, ExtraOrders, Attribution, CompanyExpenses, Text, OrderTypes, OrderRows]` [VERIFIED: tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs:36]. A test pins the list, and the summary's privacy check needs the words. Suggested name: `People and times` [ASSUMED name].
10. Print one count line, like `OrderRowsLine`, so the report shows how many records were checked. A check that compared nothing must not look like a pass.

**Exact equality is right.** Target columns are `datetimeoffset` and keep the legacy milliseconds. Do not round or allow a tolerance.

**Tests that exist:** `ReconcilerTests`, `ReconcileOrderRowTests`, `ReconcileCompanyExpenseTests`, `ReconcileAgreementTests`, `ReconcileStaffMatchTests`, `ReconcileReadValuesTests`, `ReconcilerIndependenceTests`, `ReportTests`, `EndToEndTests`, all in `tests/Csps.LegacyMigration.Tests`. The in-memory pair is `ReconcileTestSides.cs`. Its `Clean()` side needs the new values, or every clean test fails. The fake legacy database is `tests/Csps.Legacy.Testing/FakeLegacyRestore.cs`.

**Rehearsal run.** The precedent is 16 D-133 and D-140: a reconcile alone on the last rehearsal database, with no new rehearsal. A full clean rehearsal takes about 50 seconds and also proves the build in use. Recommend the full script, from a clean checkout. Use a reconcile alone only as the fallback.

### 2. The live route: what the dry run did not prove

Proven on 2026-12-23: connection, encryption, certificate check, read rights, people pairs, schema version, counts.

Not proven until the day:

| First use on the day | Risk | Cover |
|---|---|---|
| App login **writing** order tables from the tool | low: the site writes with the same login | `db_datawriter` is recorded in HOSTING-RECORD.md |
| "Type the database name to continue:" | low: exact match, letter case included | runbook tells the owner to copy it from the line above |
| Import stamps on a live save | low | the D-07 check |
| Creating the retired "Garments" product type | low | rehearsed |
| Speed over the internet | unknown. Locally the import took 15 to 16 seconds | plan a wide window. Each order is its own transaction |
| `reconcile --live` | low: reads only | same code as the rehearsal |

**Finding: the summary path.** `SummaryPath = Path.Combine(root, ".planning", "phases", "16-legacy-data-import", "16-RECONCILIATION-SUMMARY.md")` is used for local and live runs [VERIFIED: tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs:71]. The summary text also does not say which database it describes. Change both:
- Phase 17 paths, one for the rehearsal and one for live. Suggested: `17-REHEARSAL-RECONCILIATION.md` and `17-RECONCILIATION-SUMMARY.md`.
- One fixed line: "Database: rehearsal" or "Database: live". Never a real name.
- Tests to change first: `TargetGuardTests.TheOwnerPcDefaultsAllowOnlyTheRehearsalDatabase` (pins the file name) and the two test harness paths. `LegacyRehearsalRecordTests` reads the Phase 16 file, so leave that file alone.
- `docs/operations/legacy-rehearsal.md:204` names the old path.

**Also know:** `reconcile` runs none of the guards that `import` runs (backup hash, receipt, schema). The runbook must say to run it right after the import, with the same connection.

### 3. Backup and restore on the host

**From the repo:**
- Backup by the panel and download by FTP works. The owner did it for the drill on 2026-12-03 [VERIFIED: docs/operations/security-checklist.md:52].
- The restore page was never seen: "If the panel has no restore page, ask SmarterASP.NET support to restore it." [VERIFIED: docs/operations/cutover-runbook.md:288].
- The plan allows one database, so there is no spare one to practise in.

**From outside:**

| Fact | Source |
|---|---|
| Backup: Databases, "Backup Database" beside the database, Submit. The file lands in the account's `db` folder | [CITED: smarterasp.net/support/kb/a2047] (2020) |
| Restore: upload the file to the `db` folder by FTP, create a **new** database, click "Restore Database" **beside the new database**, pick the file | [CITED: smarterasp.net/support/kb/a2048] (2021) |
| A deleted database can be brought back with the "Undelete" button for 7 days | [CITED: smarterasp.net/support/kb/a2050] |
| The panel makes extra database users under Databases, Database Users | [CITED: smarterasp.net/support/kb/a2461], read only through a search summary |
| "Any data in the specified database is replaced by the restored data." If the database is in use, users are forced off | [CITED: learn.microsoft.com RESTORE (Transact-SQL)] |
| `db_owner` members do **not** have restore permission, so SSMS with the main login may be refused | [CITED: same page] |
| Most database options go back to their values at backup time. That covers compatibility level and read committed snapshot | [CITED: same page] for the rule, [ASSUMED] for those two by name |
| Database users and roles are inside the backup. Logins are on the server and match by a hidden id. If a login was dropped and made again, its user no longer works, even with the same name | [CITED: learn.microsoft.com Troubleshoot orphaned users] |

**What this means for the app login:**
- **Restore over the same database, same server:** both logins should keep working, because their ids did not change [ASSUMED].
- **Delete, create, then restore:** the panel may give the new database a new name and new logins. The app user inside the backup would then be cut off. Fix: remove and re-make the extra user in the panel with the two roles, then update `ConnectionStrings__Csps`. The panel may refuse a user name that already exists inside the restored database [ASSUMED].

**The owner must confirm on the panel, before or during the practice:**
1. Is there a "Restore Database" button beside the existing database?
2. Does it warn that it overwrites, or ask for an empty database?
3. After the restore, does `/health` answer Healthy, and can the owner sign in?
4. Do the database name and both user names still read the same?
5. Do compatibility level (170) and read committed snapshot (1) still hold?
6. Is an "Undelete" button shown?

Asking host support questions 1 and 2 in a ticket first is free and lowers the risk.

**Rebuild steps to write before the practice (D-11).** All reuse finished Phase 3 steps:

1. Keep the holding page up.
2. Try "Undelete", if the database was deleted.
3. Create an empty SQL Server 2025 database and the extra app user with `db_datareader` and `db_datawriter` (cutover-runbook Step 3).
4. Try the panel restore into that empty database. If it works, go to step 7.
5. If not, apply `csps-migrations.sql` from the deployed package with the main login (Step 6). Check read committed snapshot reads 1.
6. Only on this empty route: take the page down, then create the first Manager with `tools/Csps.BootstrapManager` (Step 8). The running site sends the invite, so it cannot be sent while the page is up. Use the **same email** as today, or the people pairs change.
7. Update `ConnectionStrings__Csps` if the name, user or password changed (Step 4), and restart the pool.
8. Take the page down, check `/health`, sign in.
9. On the empty route, enter again what lived only in the database: Business Info, opening hours, closures, product line prices, testimonials, the quote alerts address, and any quote requests. Before the practice, the owner writes these down or takes screenshots into `_local/`.

Also prove the downloaded backup on this PC with `Restore-BackupDrill.ps1` **before** pressing restore on the host. It takes minutes, and it shows the file is good while the live copy still exists.

### 4. The Deploy workflow

- **`offline`** uploads `app_offline.htm` and leaves it. **`online`** only deletes it. Neither needs a sha, a ZAP scan or a smoke test. After `online`, check the site by hand [VERIFIED: docs/operations/deploy.md:123-153].
- **The pin check runs for `offline` and `online` too, once a pin is set** [VERIFIED: web/scripts/deploy.mjs:950-966]. If the host renews its certificate while the page is up, `online` is refused until the secret is updated. Fallback: delete `app_offline.htm` by FTP or the panel's file manager.
- **No migration is pending.** The newest is `20261215234849_AddCompanyExpenseLegacyId`. The live dry run passed its schema check. It adds one nullable column and one index, so the older live version runs fine beside it.
- **Live version today:** release `deploy-20261211012755-345afea` [VERIFIED: `gh release list`]. It has the .NET 10.0.16 fix but not the Phase 16 code. After an import, the old version would lack the audit wording for `Legacy data imported` and the "Legacy import" name handling, so D-03 must come before the day.
- **The Phase 17 tool change is not in the web package.** So the deploy can use any `main` commit that holds Phase 16. It does not have to wait for the Phase 17 merge. The owner should still run the live import from merged, reviewed code.
- **Before the D-03 deploy:** green CI on `main` for that commit, then a **ZAP run started by hand on `main`** for it. The last ZAP run on `main` was for the 2026-12-11 release [VERIFIED: `gh run list --workflow zap.yml --branch main`]. Start ZAP before anything else merges, because it scans the newest commit. The CI package is kept for 14 days.
- **The holding page does not touch the database.** It is a site file that stops the web app. The tool connects straight to SQL Server [inference from the design, not tested live].
- **Scheduled jobs.** Only `maintenance.yml` calls the live site on a schedule (`17 19 * * *` UTC). GitHub starts it late: the last four started between 22:24 and 01:26 UTC, which is 06:24 to 09:26 in Manila [VERIFIED: `gh run list --workflow maintenance.yml`]. During the pause it goes red with "The site answered with an error (HTTP 503)" and changes nothing. The runbook says: if it goes red that day, press Run now after the site is back.
- **Audit exceptions run out on 2027-01-27** [VERIFIED: docs/audit-exceptions.json]. After that date CI fails until they are renewed. If the import slips to late January, renew first.

### 5. Resume (D-12): what the owner sees

Exit codes: 0 done, 1 failed or cancelled, 2 refused before writing, 64 wrong arguments.

| What the screen says | Exit | What to do |
|---|---|---|
| "Orders: 91 imported, 0 skipped." and "Company expenses: 189 imported, 0 skipped." | 0 | go to `reconcile --live` |
| A refusal (one fixed sentence), or rejected rows with "Nothing was written." | 2 | nothing changed. Reopen the site, ask Claude, try another day |
| "The run failed with an unexpected error. ..." plus the step, the last record and "Saved so far: n orders, n company expenses." | 1 | from the import: the one resume, dry run, then import. From a dry run: nothing was written, so it is not a stop; put right what the step names and run it again |
| "The run was cancelled. Nothing partial was written..." | 1 | from the import: the same resume. From a dry run: run it again |
| "The run stopped on {table} {id} ({code}). ..." | 1 | a data cause would stop it again, so this likely ends in the undo |
| "The import stopped before its summary entry was saved. ... Ask for help before running it again." | 1 | D-16: paste the counts, Claude checks, then the one resume |
| "This database already holds the full legacy import." | 2 | everything is in. Go to `reconcile --live` |

- **A resume always needs a fresh dry run,** because the plan covers only the rows still to import (16 D-62). It then shows the rest as "would be imported" and the saved ones as "skipped".
- **A dry run is good for 60 minutes.** It is also tied to the database's create date, so any restore or rebuild needs a new one.
- One order is one transaction. A stop never leaves half an order.

### 6. The 10 sample orders (D-06)

Claude must not open `_local/`. Recommended: the reconcile writes a "Sample orders" section into the **private** report. It is a small pure function with tests.

- It picks from the legacy side in a fixed order: oldest, newest, then with a discount, with a deleted payment, with expenses, with an unpaid balance. It then fills up to 10 with orders spread across the list. The same data always gives the same list.
- Each line shows the order number, why it was picked, and the total, paid and balance to expect.
- The committed summary must never hold the list.
- The real data has only 3 deleted payments, so at least one of those orders is always in.

Fallback with no code: the owner picks from the report's "Per order" and "Skipped" sections.

### 7. Carried-over checks

| Check | State now | Where | What closes it |
|---|---|---|---|
| First public Gallery photo, seen on a phone, no CSP error | not done | `docs/web/release-gates.md` section 5, step 5 (c) and (d). The row already reads "Done 2026-12-09" for (a) and (b) | owner does it, and a dated note goes in that row |
| Phone photo checks D.1 to D.3 | "Not run" | `docs/operations/a11y-manual-passes.md:317-319` and release-gates step 6 | all three read Pass, then step 6 reads Done with the date. Needs an iPhone and an Android phone |
| VoiceOver flows 3 to 8 | "Not run" | `docs/operations/a11y-manual-passes.md:248-309` | owner runs them on an iPhone. TEST orders are deleted after. Flow 7 needs Gallery photos first |
| Certificate pin | Pending. `WEBDEPLOY_CERT_SHA256` is not among the repo secrets [VERIFIED: `gh secret list`, names only] | security-checklist row "The deploy keeps certificate checks on" | secret set and a green dry run, or an owner ruling (14 D-39, D-173). Command: cutover-runbook Step 5, item 3 |
| Live setup and device checks | Pending | security-checklist row "The live setup and device checks" | closes with step 6 above |
| Checklist signature | not signed | `docs/operations/security-checklist.md`, Sign-off | exactly `Signed: owner, YYYY-MM-DD`, after no row is Pending. `SecurityChecklistDocTests` enforces the form |
| Restore drill repeat (14 D-131) | first drill Done, no orders then | security-checklist row "Restore drill" | run the drill on a backup made after the import. Expect 91 orders, plus any new ones |
| First sign-in mark for imported staff | open, no longer applies | `.planning/STATE.md:777`, `:1064`, `docs/api/company-expenses.md:131-132` | no staff are imported (15 D-09). Close both notes and remove the sentence in the API doc |

**Order matters.** TEST orders for D.1 to D.3 and VoiceOver come after sign-off, so they never mix with the reconcile. Deleting an order in the app keeps the row, so the drill's Orders count includes the Deleted Orders list. TEST orders also use up normal order numbers.

### 8. Wording to change

| File and line | Now | Change | Why |
|---|---|---|---|
| `.planning/REQUIREMENTS.md:274` (CUT-01) | "scheduled DB backups enabled" | monthly host backup by hand | D-05 |
| `.planning/REQUIREMENTS.md:275` (CUT-02) | "deploy + smoke test" after the import | deployed a few days before | D-03 |
| `.planning/REQUIREMENTS.md:276` (CUT-03) | "and migrated users receive their set-password emails" | remove | 15 D-09, D-38 |
| `.planning/ROADMAP.md` Phase 17 SC1 | "scheduled DB backups, with one restore tested" | as CUT-01 | D-05 |
| `.planning/ROADMAP.md` Phase 17 SC2 | step 4 "deploy and smoke test" | move before the maintenance notice | D-03 |
| `.planning/ROADMAP.md` Phase 17 owner prerequisites | "scheduled backups, enabled in the ... control panel" | monthly backup by hand | D-05 |
| `.planning/ROADMAP.md` Phase 17 research flag and "Owner decisions to close" | open | closed by 16-LIVE-DRY-RUN.md and 17 D-01 to D-13 | this research |
| `docs/operations/backup-restore.md:26` | "Whether that becomes a scheduled job is the open decision D-51, which is settled before the Phase 17 cutover." | settled by 17 D-05 | D-05 |
| `docs/operations/cloudinary-setup.md:138`, `:141` | "Database backups are deferred (D-51)" | same | D-05 |
| `docs/operations/security-checklist.md:59` (AR-09-05) | "while backups are manual (D-51)" | still true. Optionally add 17 D-05 | keep the accepted sentence |
| `docs/api/company-expenses.md:131-132` | "A later legacy import must mark the staff it brings over" | remove | 15 D-09 |
| `docs/operations/legacy-rehearsal.md:204` | Phase 16 summary path | new path | finding in section 2 |
| `CSPS-PRD.md:674`, §19.4 step 4, §16.2 step 3 ("set your password" email) | the original plan | the PRD has been updated for owner rulings before, so add a short dated note | D-03, D-05, 15 D-09 |

**Tests that pin wording:**
- `RestoreDrillScriptTests.RunbookKeepsTheMailSafetyAndVersionFacts` requires the text `D-51` in backup-restore.md. Keep the id in the new sentence, for example "09 D-51 is closed by 17 D-05", or change the test first.
- The restore drill row cites backup-restore.md. The checklist rule sends a row back to Pending when a cited file changes, until its tests run again. Plan that re-run.
- `ReleaseChecklistDocTests` pins the result forms `Not run`, `Done yyyy-MM-dd`, `Fail: <reason>`.

## Architecture Patterns

### System Architecture Diagram

```
 BEFORE THE DAY
 D-07 check + summary path (tests first) -> rehearsal on this PC -> owner signs the report
 Phase 16 commit on main -> CI -> ZAP by hand -> dry run (proves pin) -> deploy -> live audit
 Rebuild steps written -> undo practised on live -> facts re-checked -> owner names the date

 THE DAY
 verified .bak -> CSPS_Legacy_Restore (read-only) --+
                                                    v
 [holding page up] -> [host backup, download, check] -> dry-run --live
                                                    |
                                       pass? -- no --> page down, another day
                                        | yes
                                        v
                                  import --live --stop--> one resume (dry run + import)
                                        |                        | second stop
                                        v                        v
                                reconcile --live --differs--> UNDO: restore backup,
                                        | 100%                 page down, another day
                                        v                        ^
                          owner signs the report                 | (copy gap quote
                                        v                        |  requests by hand)
                       page down -> 10 orders, dashboard, money --no
                                        | yes = POINT OF NO RETURN
                                        v
 AFTER: fresh backup + restore drill -> staff accounts -> 2-week watch -> carried-over checks -> signature
```

### The day, in order

1. Preflight on this PC. Restore status reads present and read-only. The tool is built from merged `main`, clean tree.
2. `offline`. Check that the public page and the staff page both show the holding page.
3. Host backup. Download it into `_local/`. Prove it with the drill script.
4. `dry-run --live`. Expect 91 and 189, 0 skipped.
5. `import --live`, within 60 minutes. Type the database name.
6. `reconcile --live`, **while the page is still up**. After a staff edit it would report false differences.
7. Owner reads the private report and signs off with a dated number.
8. `online`. Check `/health`, the home page and sign-in.
9. 10 sample orders, dashboard, money on hand. **Look only, change nothing.**
10. Owner says yes: point of no return. Record the time.

Before step 9, expect the owner's dashboard and money on hand to change, because imported payments and expenses count (15 D-11). The private report lists the expected change (16 D-15).

### Recommended files

```
tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs   # D-07
tools/Csps.LegacyMigration/Reconciliation/LegacyPersonLookup.cs      # person text to staff id, shared with NoteNames
tools/Csps.LegacyMigration/Reconciliation/SampleOrders.cs            # D-06 list for the private report
docs/operations/legacy-cutover.md                                    # new runbook: practice, rebuild, day, undo, watch
.planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md            # dates, exit codes, counts only
```

### Pattern: runbook steps

Five lines each: **Who**, **What to do**, **Paste back**, **Claude checks**, **Stop if**. This is the format of `cutover-runbook.md`. Add a doc-fact test that every step has all five, and that the tool sentences quoted in the runbook match the tool, as `LegacyDocsTests` already does.

### Watch checklist (D-08, D-09)

Days 1, 2 and 3, then twice a week until day 14: about 6 or 7 checks in all.
1. Download the new `logs/csps-<date>.json` files into `_local/`. Count the error lines. Paste the count only.
2. Sign in, with the emailed code.
3. Open one order and one payment. Check that the totals look right.
4. Check that the Maintenance workflow is green.

The key flow "order create" in CUT-03 is covered by real staff orders. Ask the owner to say when the first real order is saved.

### Suggested plan shape

| # | Plan | Kind |
|---|---|---|
| 1 | D-07 check, tests first | code |
| 2 | Summary paths and the database line, sample orders | code |
| 3 | Wording changes with doc tests | docs |
| 4 | New runbook with rebuild, undo and watch steps | docs |
| 5 | Rehearsal and owner sign-off | owner gate |
| 6 | Pin, ZAP, dry run, deploy, live audit, production facts | owner gate |
| 7 | Undo practice on live | owner gate |
| 8 | The day | owner gate |
| 9 | Backup and restore drill repeat, staff accounts | owner gate |
| 10 | Carried-over checks and signature | owner gate |
| 11 | Two-week watch and close | owner gate |

Plans 1 and 2 touch the same files, so run them one after the other. The phase needs at least two merges: one before the day, one for the records after. Each needs the owner's word.

### Anti-patterns to avoid

- **Calling the import's rules from the reconciler.** Both would share one mistake.
- **Fixing data by hand on the live database.** D-12 says undo.
- **Running a Deploy while the page is up.** It opens the site.
- **Reconciling after the site reopens.**
- **Adding a staff account before sign-off.** It can change the people pairs and stop the run.

## Don't Hand-Roll

| Problem | Don't build | Use instead | Why |
|---------|-------------|-------------|-----|
| Pausing the site | a maintenance flag in the app | `offline` and `online` | built and tested |
| Undo of an import | a delete script | the host backup | a script could miss rows |
| Resume | hand-picked records | run dry run and import again | saved records are skipped |
| Checking a backup | hand queries | `Restore-BackupDrill.ps1` | safe target, checks included |
| First Manager in a rebuild | database edits | `tools/Csps.BootstrapManager` | accounts, audit and invite stay right |
| Person matching in the check | a third matcher | `UserMatcher` and the `NoteNames` lookup | already independent of the import |

## Production facts to re-check (CUT-01)

| Fact | Last recorded | Re-check |
|---|---|---|
| App login has only `db_datareader` and `db_datawriter` | 2026-10-16 | panel page |
| Compatibility level 170 | 2026-10-16 | owner query |
| Read committed snapshot | **0 on 2026-11-13** in HOSTING-RECORD.md. Never updated since the script that turns it on | owner query, expect 1 |
| HTTPS redirect and HSTS | 2026-10-17 | live audit after the deploy |
| Certificate end date | owner said 2027. An older note differs | read it in the browser, and set the pin from the same certificate |
| SPF, DKIM, DMARC pass | 2026-10-14 | one test email, read the headers |
| Database size against 1000 MB | not recorded recently | panel page |

## Runtime State Inventory

| Category | Items found | Action required |
|----------|-------------|-----------------|
| Stored data | Live database gains 91 orders and their rows, 189 company expenses, one retired "Garments" product type and one audit entry. Outbox emails, sign-in sessions and the site's encryption keys also live there, and a restore takes them back to backup time | data import by the tool. After an undo, staff sign in again |
| Live service config | Host settings hold `ConnectionStrings__Csps`. The control panel holds the two database logins. Cloudinary holds photos that a restore does not touch | change only if a rebuild gives new names. After restoring an older backup, newer photos look like strays: check `docs/operations/maintenance.md` before the next daily run |
| OS-registered state | None on the owner's PC (no scheduled task is used). GitHub's daily Maintenance schedule calls the site | none, or Run now after the pause |
| Secrets and env vars | `WEBDEPLOY_CERT_SHA256` not set. Others unchanged | owner sets it, or rules |
| Build artifacts | The tool must be rebuilt from merged code before the day. `_local/legacy-migration/dry-run.txt` is a receipt that expires | build on the day. The receipt renews itself |

`CSPS_Legacy_Restore` must still be on this PC and read-only. In-app shells and the owner's own terminal can see different LocalDB copies, so the owner checks it in the terminal they will use.

## Common Pitfalls

### 1. The live reconcile overwrites the Phase 16 record
**Why:** one fixed path. **Avoid:** change it before any live reconcile. **Warning sign:** `git status` shows the Phase 16 summary changed.

### 2. The new check passes because it compared nothing
**Why:** new fields with default values on both sides. **Avoid:** print the number of records compared, and add a test per field where only that field is wrong. **Warning sign:** no test fails when a field is removed from the comparison.

### 3. The undo practice needs a delete first
**Why:** the host's steps restore into a new database. **Avoid:** check the panel or ask support first. Have the proven download and the rebuild steps ready. **Warning sign:** no restore button beside the existing database.

### 4. The app cannot sign in to the database after a restore
**Why:** the extra login was made again with a new hidden id. **Avoid:** re-make the user and roles, and update the host setting. **Warning sign:** `/health` shows the database as unhealthy.

### 5. The dry run is too old
**Why:** 60 minutes, and tied to the database's create date. **Avoid:** back up first, then dry run, then import straight away.

### 6. A cut connection during the import
**Avoid:** wired network if possible, sleep turned off for the window, laptop on power. **After:** the one resume.

### 7. A sample check changes data
**Why:** opening an edit form and saving stamps the order. **Avoid:** look only.

### 8. The pin blocks taking the page down
**Why:** the pin check also runs for `online`. **Avoid:** know the FTP fallback, and check the certificate's end date before the day.

## Code Examples

Sketch for the new check. Names are suggestions [ASSUMED]. The rules come from the table in section 1.

```csharp
// Expected updated stamp, written again from the rules (16 D-36), not shared with the import.
private (Guid? By, DateTimeOffset? At) Updated(string? name, DateTime? time, DateTimeOffset createdAt) =>
    (string.IsNullOrWhiteSpace(name), time) switch
    {
        (true, null) => (null, null),
        (true, { } at) => (LegacyHolder.Id, Utc(at)),
        (false, null) => (people.IdFor(name), createdAt),
        (false, { } at) => (people.IdFor(name), Utc(at)),
    };

private static DateTimeOffset Utc(DateTime stored) => new(DateTime.SpecifyKind(stored, DateTimeKind.Utc));
```

Commands the owner runs on the day, in the project folder:

```powershell
dotnet run --project tools/Csps.LegacyMigration -- dry-run --live
dotnet run --project tools/Csps.LegacyMigration -- import --live
dotnet run --project tools/Csps.LegacyMigration -- reconcile --live
$LASTEXITCODE
```

Count errors in downloaded logs, printing a number only. The `@l` field name is the compact log format's level field [ASSUMED: check one real file]:

```powershell
(Select-String -Path _local\live-logs\csps-*.json -Pattern '"@l":"(Error|Fatal)"').Count
```

## State of the Art

| Old plan | Current plan | Changed by |
|---|---|---|
| Restore a `.bak` into the live database | Tool writes over a direct encrypted connection | 16 D-17, proven 2026-12-23 |
| Deploy after the import | Deploy a few days before | 17 D-03 |
| Scheduled backups | Monthly by hand | 17 D-05 |
| Set-password emails to imported staff | No imported accounts | 15 D-09 |

**Outdated text:** cutover-runbook Step 5 calls the pin a stop-gap with `-allowUntrusted`. deploy.md is right: the pin is an extra check on top of the normal one.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|-------|---------|---------------|
| A1 | The panel can restore over the existing database | 3 | the undo needs delete and create first |
| A2 | Both database logins work after a restore in place | 3 | site down until the user is re-made |
| A3 | Compatibility level and read committed snapshot come back with the restore | 3 | two owner queries fix it |
| A4 | The panel may refuse a user name already inside the restored database | 3 | use a new user name |
| A5 | The holding page has no effect on the tool's direct connection | 4 | the import could not run while paused. The dry run shows it before any write |
| A6 | `app_offline.htm` can be deleted by FTP or the file manager | 4 | the site stays paused until the workflow works |
| A7 | The log level field is `@l` | Code Examples | the count would be wrong. Check one file first |
| A8 | New file, class and area names | 1, 6 | none, the planner may rename |

## Open Questions (RESOLVED)

The owner answered all four on 2026-12-23. Each time the recommended option (a). 17-CONTEXT.md holds the rulings: question 1 is D-15, question 2 is D-16, question 3 is D-17, question 4 is D-14.

1. **The certificate fingerprint: set it before the pre-import deploy?** This is the extra check that GitHub is talking to the right host (14 D-39, D-173).
   - (a) **Recommended:** set it before the deploy, so one dry run proves it and the checklist row closes early. If the host renews its certificate later, the next deploy, pause or reopen stops until you update it.
   - (b) Set it after the import. There is no extra stop on the day, but one more dry run later.
   - (c) Do not set it, and accept the normal certificate check as enough.
2. **If the import says "Ask for help before running it again": is that a resume or an undo?** The orders are saved, but the last batch and the log entry are not. D-12 allows one resume, but the tool says to ask first.
   - (a) **Recommended:** Claude reads the counts you paste. If they make sense, use the one resume. It is the same safe re-run.
   - (b) Go straight to the undo. Simplest rule, but it costs another day.
3. **If the restore practice fails: may the import still go ahead later?** D-11 covers rebuilding the site. It does not say what happens next.
   - (a) **Recommended:** no import until a restore has worked once, with host support's help if needed. Otherwise there is no proven way back.
   - (b) Go ahead with "rebuild from empty" as the way back. Faster, but site settings and quote requests would be typed in again.
4. **Should the new check also cover the status history line?** Each order has one line saying who set its status and when. D-07 names the time, not the person on that line.
   - (a) **Recommended:** yes. It is a few more lines of code, and staff can see that name on the order.
   - (b) No. Check only what D-07 lists.

**Not questions, but the owner must do them:** name the date (D-01), approve each merge and deploy, answer the six panel checks in section 3, and have an iPhone and an Android phone ready.

## Environment Availability

| Dependency | Required by | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | tool, tests | yes | 10.0.405 | none |
| Node | doc and web scripts | yes | 24.21.0 | none |
| `sqlcmd` | rehearsal | yes | not checked | none |
| `gh` | workflows | yes | signed in | GitHub website |
| LocalDB with `CSPS_Legacy_Restore` | dry run, import, reconcile | not checked (no database connection was allowed) | n/a | run the rehearsal script |
| Verified backup and receipt in `_local/` | tool | folder present, contents not opened | n/a | none |
| Host restore page | undo | **unknown** | n/a | host support, or the rebuild steps |
| iPhone and Android phone | carried-over checks | owner confirms | n/a | the rows stay "Not run" |

**Missing with no fallback:** none known. The host restore page is the one to settle early.

## Validation Architecture

### Test Framework

| Property | Value |
|----------|-------|
| Framework | xunit.v3 on Microsoft Testing Platform, Shouldly |
| Config file | `global.json`, `Directory.Packages.props` |
| Quick run command | `dotnet test --project tests/Csps.LegacyMigration.Tests` (needs LocalDB and `CSPS_TEST_SQL=localdb` in that process) |
| Doc tests | `dotnet test --project tests/Csps.ArchitectureTests` |
| Full suite command | the CI gate on the pull request. Run the preflight before a full local run |

### Phase Requirements to Test Map

| Req ID | Behavior | Test type | Automated command | File exists? |
|--------|----------|-----------|-------------------|--------------|
| CUT-01, CUT-02 | Each wrong person or time, one at a time, fails the result | unit | LegacyMigration.Tests | no, Wave 0: `ReconcileAttributionTests.cs` |
| CUT-02 | Clean import of the fake legacy database passes the new check | integration | LegacyMigration.Tests | extend `EndToEndTests.cs`, `ReconcileAgreementTests.cs` |
| CUT-02 | The new check shares no code with the import | unit | LegacyMigration.Tests | extend `ReconcilerIndependenceTests.cs` |
| CUT-02 | Live and rehearsal summaries use different files and name their kind | unit | LegacyMigration.Tests | extend `TargetGuardTests.cs`, `ReportTests.cs` |
| CUT-02 | Sample orders: every category covered, fixed order, never in the summary | unit | LegacyMigration.Tests | no, Wave 0: `SampleOrdersTests.cs` |
| CUT-02 | The runbook has all steps, five lines each, and true tool sentences | doc test | ArchitectureTests | no, Wave 0: `LegacyCutoverRunbookTests.cs` |
| CUT-01, CUT-03 | Old wording is gone from requirements and docs | doc test | ArchitectureTests | part of the file above |
| CUT-01 | Undo practice, production facts | manual, owner only | none | runbook |
| CUT-02 | Live import, reconcile, sample checks | manual, owner only | tool exit codes 0, 0, 0 | cutover log |
| CUT-03 | Two-week watch, carried-over checks | manual, owner only | `SecurityChecklistDocTests`, `ReleaseChecklistDocTests` check the records | yes |

Cases the D-07 tests must cover: two payments with swapped receivers, a blank updater, a name with no time, a time with no name, an item with its own date, a deleted payment later than every other date, tied order times, an unmatched person, a 1 ms difference.

### Sampling Rate
- **Per task commit:** the test project the task touched.
- **Per wave merge:** LegacyMigration, Legacy.Shared and Architecture tests.
- **Phase gate:** full CI green before the rehearsal sign-off, and again before `/gsd-verify-work`.

### Wave 0 Gaps
- [ ] `tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs`
- [ ] `tests/Csps.LegacyMigration.Tests/SampleOrdersTests.cs`
- [ ] `tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs`
- [ ] New stamp values in `ReconcileTestSides.cs`

## Security Domain

### Applicable ASVS Categories

| ASVS category | Applies | Standard control |
|---------------|---------|------------------|
| V2 Authentication | yes | No bypass in a rebuild: `bootstrap-manager` and the emailed code only |
| V3 Session Management | yes | A restore brings back old session rows. After an undo, sign in again and sign out other sessions |
| V4 Access Control | yes | App login keeps two roles only. Re-check after any rebuild |
| V5 Input Validation | yes | The import uses the domain rules. A rejected row stops the run |
| V6 Cryptography | yes | `Encrypt=True` with the certificate checked. Never `TrustServerCertificate=True` |
| V7 Logging | yes | Owner pastes counts only. One audit entry with counts |

### Known Threat Patterns

| Pattern | STRIDE | Standard mitigation |
|---------|--------|---------------------|
| Wrong target database | Tampering | `--live`, typed name, target tied to the dry run |
| Connection string leaks | Information disclosure | hidden prompt, never in chat, file or command line |
| Backup or report reaches git | Information disclosure | `_local/` ignored, privacy self-check, secret scan before each push |
| Backup left in the host's `db` folder | Information disclosure | delete it from the host after the point of no return, with the owner's yes. Keep the PC copy |
| Money credited to the wrong person | Repudiation | the D-07 check |
| Old emails sent again after a restore | Spoofing, confusion | a restore can bring back unsent outbox rows. Wait a few minutes after the last site email before pausing, so nothing is still queued in the backup |
| Fake host during a deploy | Spoofing | certificate check, plus the pin if set |
| TEST orders left in live data | Tampering | delete after the phone checks, note each in the log |

## Sources

### Primary (HIGH confidence)
- Repo files read for this research: `tools/Csps.LegacyMigration/**`, `tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs`, `RecordStampInterceptor.cs`, `web/scripts/deploy.mjs`, `web/scripts/maintenance.mjs`, workflows, the operations docs, the Phase 14 to 17 planning files, `HOSTING-RECORD.md`, `LEGACY-MAPPING.md`.
- `gh release list`, `gh run list`, `gh secret list` (names only), 2026-12-23.

### Secondary (MEDIUM confidence)
- [RESTORE (Transact-SQL)](https://learn.microsoft.com/en-us/sql/t-sql/statements/restore-statements-transact-sql?view=sql-server-ver17)
- [Troubleshoot orphaned users](https://learn.microsoft.com/en-us/sql/sql-server/failover-clusters/troubleshoot-orphaned-users-sql-server?view=sql-server-ver17)

### Tertiary (LOW confidence, old host help pages, confirm on the panel)
- [Download a database backup](https://www.smarterasp.net/support/kb/a2047/how-can-i-download-mysql-mssql-database-backup-from-server.aspx) (2020)
- [Restore an MSSQL database](https://www.smarterasp.net/support/kb/a2048/how-can-i-restore-mssql-database-to-your-server.aspx) (2021)
- [Undelete a database](https://www.smarterasp.net/support/kb/a2050/how-can-i-undelete-a-mssql-database-which-was-deleted-accidentally.aspx)
- [Additional database user](https://www.smarterasp.net/support/kb/a2461/how-to-create-an-additional-mssql-database-user.aspx) (search summary only)

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH, nothing new.
- D-07 design: HIGH, rules and code read directly.
- Deploy and resume: HIGH, read from code and guides. No live run was made for this research.
- Host restore: LOW until the practice.

**Not done in this research:** no tool, test, server or database was run, and nothing in `_local/` was opened.

**Research date:** 2026-12-23
**Valid until:** 2027-01-22 for the repo facts. Re-check the live version, the secrets and the audit exceptions before the day.
