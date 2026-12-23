# Phase 16: Legacy Data Import - Context

*Created: 2026-12-12T13:00:00-06:00 · Updated: 2026-12-23T09:52:21-06:00*

**Gathered:** 2026-12-12
**Status:** Ready for planning

<domain>
## Phase Boundary

Phase 16 builds and proves the legacy import. It does not run it on the live site.

1. **Schema (MIG-03).** The approved additive columns: a nullable `CompanyExpenses.LegacyId` with a unique index that only checks rows that have a value (P6, 15 D-51). `MoneyTransfers.LegacyId` is not needed, because the 6 transfers are skipped (15 D-36). Added through a normal migration. The app still builds, tests and runs on an empty database.
2. **Code the approved map needs:** P1 (audit display accepts the `L` number), P2 (the stamp seam, security-reviewed first), P3 (import attribution on the snapshot and children), P4 (`MoneyTransfer.Import` and `CompanyExpense.Import`), P5 (holder reads "Legacy import" on Recorded by and Last changed by), P7 (Garments created and retired by the import step) and P8 (reuse the seeded Cash and Others).
3. **The ETL `tools/Csps.LegacyMigration` (MIG-04).** It writes through the domain factories, with `--dry-run`, one transaction per order and clear logs. A second run changes nothing.
4. **The reconciliation report (MIG-07).** A private full report plus a committed counts-only summary. Cutover is blocked unless it is 100% with zero unexplained differences.
5. **The timed local dress rehearsal (MIG-08)** into `CSPS_Rehearsal`, plus one look-only dry run against the live database to prove the route.
6. **Receivers, payers and attribution (MIG-09, MIG-10)** exactly as the approved map rules.

Images and users are listed and not migrated (MIG-05, MIG-06; 15 D-09, D-17).

The data rules are fixed by the approved `.planning/LEGACY-MAPPING.md` (15 D-55). This phase builds from that page and does not reopen it. The run on the live database, the cutover window and the rollback belong to Phase 17.

</domain>

<decisions>
## Implementation Decisions

### Already settled (carried forward, do not re-ask)
- **The whole data mapping** is the approved `.planning/LEGACY-MAPPING.md` (15 D-55). Every table, column, value rule, proposal (P1 to P10) and question (Q1 to Q17) there carries its ruling (15 D-01 to D-72). It covers the `L` order numbers (D-01), every order imported with no duplicate check (D-02), dates and ties (D-05, D-32, D-33, D-42), totals computed and any difference blocking (D-06), people matching (D-07, D-08, D-30, D-43, D-45, D-58, D-59), no accounts (D-09), "Legacy import" attribution (D-10, D-35), money on hand (D-11, D-12), Cash (D-15, D-39), Others (D-16), images left out (D-17), deleted payments and discount givers as order notes (D-34, P9), the 6 transfers skipped (D-36), done flags (D-40), the unused order type left out (D-41) and the edge cases reported line by line (D-44).
- **P2 condition (15 D-37, D-47):** the stamp seam is built only with a SEC-08 requirement amendment, new tests next to the forged-value tests and a passing security review before anything is imported.
- **Read-only legacy restore (15 D-20, D-24):** re-mark and re-check the engine read-only flag on `CSPS_Legacy_Restore` before each real run.
- **Live database empty (14 D-168):** no orders or photos are made on the live site before the legacy import.
- **Owner facts given in this discussion (owner, 2026-12-12):** the live CSPS database holds no data yet, and has exactly one user, the Manager, who is the owner.

### Rejected rows and run safety
- **D-01:** **A rejected row stops the run and changes nothing.** The real run checks every row before it writes. If any row would be rejected (a value the domain refuses, a note that would go over 2000 characters after the P9 lines, text over a CSPS limit, a row with no order to go to), nothing is written, and the run lists each problem row by legacy id and class for the owner to rule on. A totals difference already works this way (15 D-06). (owner, 2026-12-12)
- **D-02:** **Only the fixes the map names happen automatically.** Trimming spaces at the edges of text and keeping money to two decimals. Each is listed in the report as "transformed" with its reason. Nothing else is changed on the tool's own judgment: no text is shortened. (owner, 2026-12-12)
- **D-03:** **A later ruling on a problem row becomes code.** Each owner ruling on a rejected row is a named rule in the tool, with a test and a D-number. There is no private overrides file for data fixes. (owner, 2026-12-12)
- **D-04:** **One transaction per order, and a re-run is safe.** Each order saves with its items, payments, discounts, expenses, status history row and note lines in one transaction, so no order is ever half saved. Company expenses save in batches, each keyed by `LegacyId`. Re-running skips what already landed (the `L` number for orders, `LegacyId` for company expenses) and finishes the rest. (owner, 2026-12-12)
- **D-05:** **A re-run only finishes an interrupted import.** The live CSPS database holds no data, so an already imported order or company expense is skipped. It is never compared or overwritten. (owner, 2026-12-12)
- **D-06:** **A real run needs a fresh dry run.** The real run refuses unless a dry run passed a short time before, on the same backup fingerprint and the same target database. The time window is Claude's choice. (owner, 2026-12-12)
- **D-07:** **The backup must be the verified file.** The tool compares the `.bak`'s SHA-256 with the Phase 3 receipt and refuses any other file. (owner, 2026-12-12)
- **D-08:** **Staff orders in the target: warn, list, continue.** Before a real run, the tool lists any order in the target that is not a legacy (`L`) order, so the owner can see it, then carries on. `L` numbers cannot clash with new numbers. (owner, 2026-12-12)

### Reconciliation report
- **D-09:** **A private full report and a committed counts-only summary.** The full report goes to `_local/`, which is never committed. The repo gets a counts-only summary: row counts per entity, matched, transformed, skipped and rejected counts, and pass or fail. This is the Phase 15 pattern (07.1 D-02, D-22). (owner, 2026-12-12)
- **D-10:** **The private report is one Markdown file.** Sections: summary, per entity, per order, transformed, skipped, rejected, money on hand. (owner, 2026-12-12)
- **D-11:** **The committed summary shows no peso figures.** Each sum (items, payments, discounts, order expenses, company expenses) reads only "match" or "differ". The figures stay in the private report. (owner, 2026-12-12)
- **D-12:** **Only the classes the approved map names count as explained.** They are the 6 skipped transfers (D-36), the 3 deleted payments kept as notes (D-34, P9), the 3 images (D-17), the 5 users (D-09), the 2 done flags (D-40), the status category (D-18) and the unused order type (D-41), each shown with its 15 D-number. Any other difference is unexplained and blocks cutover. A new class needs an owner ruling first. (owner, 2026-12-12)
- **D-13:** **The owner signs off a passing report with a dated D-number,** after reading the private report, as 15 D-55 approved the map. (owner, 2026-12-12)
- **D-14:** **A separate checker reads both databases fresh.** After the import, the reconciliation reads the legacy restore and the target database again and compares them. It does not reuse the import's in-memory results, so an import bug cannot hide itself. (owner, 2026-12-12)
- **D-15:** **The private report shows each matched person's money-on-hand change.** Today that is one person (Legacy staff 5). 15 D-11 is rated costly, so the owner sees the change before it happens live. (owner, 2026-12-12)
- **D-16:** **The private per-order section lists every order,** with legacy and CSPS Total, Paid and Balance side by side and a match mark. This also serves the Phase 17 sample check. (owner, 2026-12-12)

### Route to the live database (built here, run in Phase 17)
- **D-17:** **The tool runs on the owner's PC and connects to the host's SQL server.** The live run uses the same tool the rehearsals prove. Nothing new is added to the public website. Research must confirm that SmarterASP.NET Basic allows remote SQL connections and how. (owner, 2026-12-12) — **Reversibility:** reversible: no live write happens in Phase 16.
- **D-18:** **If remote SQL is blocked: stop and ask.** Research records the finding and parks it as an owner question. Phase 16 still builds and rehearses the local tool, and the live route is decided again before Phase 17. No fallback route is pre-approved. (owner, 2026-12-12)
- **D-19:** **The live connection string comes from a hidden prompt at run time.** Typing is hidden, the value stays in memory only, is never logged or written, and is forgotten on exit. The owner types it in their own terminal. Claude never runs that prompt or handles the value. (owner, 2026-12-12)
- **D-20:** **The import uses the least-privilege app login.** It only inserts rows. The `LegacyId` schema change reaches production first through the normal reviewed idempotent migration script. The import needs no owner rights. (owner, 2026-12-12)
- **D-21:** **Target guard.** Locally the tool writes only to `CSPS_Rehearsal` (never `CSPS_Dev`, `CSPS_E2E` or any `BetsLLC_*` database). On a remote server it shows the server and database name, and a real run waits until the owner types that database name back. It refuses an unencrypted connection. (owner, 2026-12-12)
- **D-22:** **One look-only dry run against the live database at the end of Phase 16.** The owner runs it from their PC. It proves the connection, the login rights, the encryption and that the live schema matches. It writes nothing. (owner, 2026-12-12)
- **D-23:** **Host IP access is an owner checklist.** If the host only lets listed IP addresses connect, Claude writes the control-panel steps, the owner does them and pastes back the result (no passwords or connection strings), and the entry is removed after Phase 17. (owner, 2026-12-12)

### Dress rehearsal
- **D-24:** **The rehearsal database is `CSPS_Rehearsal`.** One fixed name, dropped and rebuilt from the production migration script for each rehearsal. It settles the open roadmap item on the rehearsal database name. Add it to the shared-machine `CSPS_` name list. Automated test cleanup must still drop only `CSPS_Test_<guid>`. (owner, 2026-12-12)
- **D-25:** **The rehearsal starting state copies the live database.** Built from the production migration script, the seeded lists (Cash, both Others), the Legacy holder, and one Manager account, the owner, added from a private file in `_local/`. The email never enters git. People matching then behaves as it will live. (owner, 2026-12-12)
- **D-26:** **Time is recorded, with no limit.** The rehearsal records each step's time (restore and fingerprint, schema, dry run, import, reconciliation) so the Phase 17 window is chosen from real numbers. (owner, 2026-12-12)
- **D-27:** **Pass bar: two clean runs in a row, plus one interrupted run.** Two full runs from scratch with 100% reconciliation, plus one run stopped partway that resumes and still reconciles 100% (proves D-04 and D-05). (owner, 2026-12-12)
- **D-28:** **The owner watches the final clean run,** reads the private report and signs it off (D-13). It is practice for the Phase 17 window. (owner, 2026-12-12)

### Audit trail
- **D-29:** **One summary audit entry per real run.** It holds the run time and the counts (orders, items, payments, discounts, order and company expenses, skipped and transformed), with no amount or name. No per-record audit entries are written. (owner, 2026-12-12)
- **D-30:** **The summary entry's actor is "Legacy import"** (the hidden holder record, 15 D-10). No one signs in for the tool to run. (owner, 2026-12-12)

### P2 security review
- **D-31:** **P2 passes its security review before the first local rehearsal.** P2 is built first with its tests and the SEC-08 amendment, then reviewed, then rehearsed. Nothing is imported, even locally, through unreviewed stamp code. This is the strict reading of 15 D-37. (owner, 2026-12-12)
- **D-32:** **P2 gets a focused security review inside Phase 16,** with its own threat rows (forged stamps, a request body reaching the seam, the seam used outside an import) and a recorded outcome for each finding. `/gsd-secure-phase 16` still covers the whole phase at the end. (owner, 2026-12-12)

### Tool home and its future
- **D-33:** **A new `tools/Csps.LegacyMigration`, sharing code with the fit-check.** The legacy readers, the people matcher and the mapping rules move to a small shared library that both tools use, so the preview and the import never disagree (follows 15 D-59). The fit-check stays look-only, with its read-only guarantees and tests unchanged. (owner, 2026-12-12)
- **D-34:** **Keep the tool after Phase 17, and let it refuse a second import.** It stays in the repo as the record of how the data moved. After a complete import it refuses another real run on a database that already holds every legacy order. Removing it can be a later cleanup. (owner, 2026-12-12)
- **D-35:** **Fold in Phase 15 IN-04 and IN-05** (duplicated guard checks and tests; foreign keys paired by position, deferred by 15 D-66) while moving the shared code. (owner, 2026-12-12)

### Rulings from the research questions (16-RESEARCH.md Open Questions)
- **D-36:** **An updated name with no updated time gets the record's own created time.** For the 5 payments and about 32 expenses that name a legacy editor but no edit time, `UpdatedAtUtc` = the record's `CreatedAtUtc`, so the editor's name is kept. A named mapping rule with a test (D-03 style). (owner, 2026-12-12)
- **D-37:** **sqlcmd may run the generated idempotent migration script into `CSPS_Rehearsal`.** A named exception to the no-raw-SQL rule: only the CI-generated idempotent script, only into `CSPS_Rehearsal`, run with `sqlcmd -b -i`. The tool still drops and creates the database through EF. (owner, 2026-12-12)
- **D-38:** **A soft-deleted legacy order is a rejected row.** It stops the run under D-01 with a test. `Order.Import` is not widened to build a deleted order. (0 such rows today.) (owner, 2026-12-12)
- **D-39:** **The live route requires encryption.** The tool accepts `Encrypt=True` (Mandatory) or `Strict` and refuses `Encrypt=False`. If the host certificate does not validate, the owner may add `TrustServerCertificate=True` for this tool only; the tool then prints a warning line and the choice is recorded. The D-22 look-only dry run shows which case applies. (owner, 2026-12-12)
- **D-40:** **SEC-08 amendment approved as worded:** "Records written by the legacy import tool keep the creator and times from the approved legacy mapping. Only the import factories can carry them, and only the import tool can let the stamp keep them. The server never can. Anything else saved with an import stamp is refused." The planner records it in REQUIREMENTS.md under SEC-08. (owner, 2026-12-12)
- **D-41:** **The backup wording covers phases 15 to 17.** `CLAUDE.md` and `docs/development.md` change "only in the legacy-discovery phase" to "the legacy discovery and import phases (15 to 17)", and `CSPS_Rehearsal` joins the allowed `CSPS_` database names (with D-24). Restores still go only into `CSPS_Legacy_Restore`, never `CSPS_Dev`. (owner, 2026-12-12)
- **D-42:** **No UI design contract for this phase.** The planner's UI check fired on the word "form" in "the `L` form". No web screen changes here: display labels (P1, P5) are computed on the server. Plan as `--skip-ui`. (owner, 2026-12-12)
- **D-43:** **Roadmap success criterion 1 is reworded.** The only approved legacy-only column is `CompanyExpenses.LegacyId`. Legacy order numbers are not a separate column: they live in `Orders.Number` as `ORD-{year}-L{id}` (15 D-01). SC1 now says so. (owner, 2026-12-15)
- **D-44:** **The audit log screen gets a label for the import entry.** Add "Legacy data imported" for `legacy.import-completed` in the Orders group of `web/src/modules/admin/auditCopy.ts`, with its test. This small web change is the one exception to D-42. Plan 16-20 applies it without stopping again. (owner, 2026-12-15)
- **D-45:** **The P2 stamp seam passed its focused security review** (16-P2-SECURITY-REVIEW.md), with the finding outcomes recorded there. The owner chose "pass now, fix before import": tighten all four `ImportedAttribution` checks (P2-01); check stamp user, payer and category ids up front with a plain 400 for orders and expenses (P2-02); replace the seam text scan with ArchUnit rules, keep Server off the import types and handlers, and register `ImportOrderHandler` only under `CSPS_TESTING` (P2-03, P2-04, P2-07); write and test "an import saves each record once" (P2-05); add a runbook line against importing into a database staff have started using (P2-06); keep "Choose who sent the cash." (P2-08); show "Legacy import" as transfer Recorded by and in expense search, in one small follow-up plan (P2-09). All fixes land before the first rehearsal import. Open, not ruled: whether a part's created time is compared with its order's. (owner, 2026-12-15)
- **D-46:** **The import refuses a run whose people pairs changed.** The import tool compares the people pairs and counts from the approved matcher with the pairs confirmed in 15 D-30, and stops with a plain message if they differ, so the owner re-confirms before money or records go to a different person (code review WR4-02). `LegacyPeople` exposes the pairs and counts (16-11); the tool refuses (16-14). (owner, 2026-12-15)
- **D-47:** **Mapping gaps found in 16-11 are settled.** (1) The report shows rounding to two decimals as one count per entity; a row is listed alone only if rounding changed its value (16-16, 16-18). (2) A matched staff member reads as "First Last" in note lines; 16-15 builds the names. (3) Deleted payments do not move the 15 D-32 status time. (4) A discount uses its own date when present (D-18), else the order created time. (5) A company expense that names an order, and an item, payment or discount whose order is outside the set, are rejected and listed (D-01). (6) A row whose own update time is earlier than its creation time is rejected and listed with the reason, never re-dated (D-02); 16-14 or 16-15 adds the rejection. (owner, 2026-12-16)
- **D-48:** **A new plan 16-24 owns the server-side fixes.** It holds the D-45 fixes (tighter `ImportedAttribution` checks P2-01, up-front id checks with a plain 400 for orders and expenses P2-02, the "an import saves each record once" rule and test P2-05, the two "Legacy import" display fixes P2-09) and the code-review test gaps on the src side. It runs alongside 16-14 and lands before the first rehearsal import (16-22). 16-14 keeps only the import tool items (the D-46 refusal, a safe error exit, no secrets in logs). (owner, 2026-12-16)
- **D-49:** **Plan 16-24 runs in two parts, and its wording is approved.** Tasks 1 and 2 (the tighter stamp checks and the up-front id checks, P2-01, P2-02, WR3-01, WR3-02, IN3-04, IN3-05, WR5-04) stay in 16-24. Tasks 3 and 4 (the save-once proofs, the "Legacy import" display, the architecture guards) move to 16-25, which depends on 16-24. The owner approves the new messages as written: "An imported record needs the time it was created.", "An imported update needs the person who made it.", "An imported update can't be earlier than the record's creation.", "This person has no CSPS account.", the row prefix "Legacy expense {legacyId}: " and "This row is empty." (owner, 2026-12-16)
- **D-50:** **16-14 open points settled.** (1) The D-46 pin holds the shape (five pairs and the counts) only. No real staff id goes in any file, and the rehearsal report shows the matches for the owner to check by eye. (2) A changed people pairing also stops a dry run. (3) The tool keeps its one Infrastructure grant for the unit of work. The choice between that grant and a public registration is made together with the audit entry in 16-20. (owner, 2026-12-16)
- **D-51:** **The staff-match check also catches a swapped account.** On top of the D-50 shape pin, a dry run saves a fingerprint of the matched staff account ids in the git-ignored `_local/` folder, and a real run refuses when it differs. No real id goes in any tracked file. Plan 16-17 builds it with the dry-run receipt. (owner, 2026-12-16)
- **D-52:** **Implausible dates are refused and listed.** The plan step refuses any record whose created or updated time is before the earliest year in the legacy data (a reviewed constant measured from the fit-check results, so the 1900-01-01 placeholder is caught) or later than the run start. Each one is listed in the report with the reason, and nothing is re-dated (D-02). 16-15 builds it. (owner, 2026-12-16)
- **D-53:** **The dry run checks without writing.** To say "would be imported" only for rows the import would accept (IN6-03), the dry run runs the same pure domain checks (`Order.Import`, `CompanyExpense.Import`) and the same read-only reference lookups as the import. It never writes, not even inside a rolled-back transaction, so D-22 holds. (owner, 2026-12-16)
- **D-54:** **Removed payment dates are checked too.** A deleted legacy payment kept as a dated line in its order's note is held to the D-52 window (not before the earliest legacy year, not after the run start). An implausible one is refused and listed. (owner, 2026-12-16)
- **D-55:** **The stop-after-orders option stays as built.** `--stop-after-orders n` (used to test a resumable, interrupted import) stays a real `import` option; 16-19 limits it to local targets. (owner, 2026-12-16)
- **D-56:** **16-15 import wording approved.** The new reason keys and run-log lines listed under "New wording for the owner" in 16-15-SUMMARY.md are approved as written. They are seen only by the owner and the operator, and the owner reviews them in context at the 16-22 rehearsal. (owner, 2026-12-16)
- **D-57:** **The reconciler checks company expenses and removed-payment notes row by row.** Each company expense is compared on amount, date and category, not only by count and total (WR8-04). Each removed legacy payment must appear as its note line on the target order (WR8-05). 16-19 builds both. (owner, 2026-12-16)
- **D-58:** **A failed import says to run the import again.** The failed-run message no longer says to run the dry run again. It tells the operator to run the import again to finish (D-05). 16-17 changes it, and the owner sees the final wording at the 16-22 rehearsal (IN8-03). (owner, 2026-12-16)
- **D-59:** **Raw SQL is allowed in test-only edits of the fake legacy database.** The no-inline-SQL rule covers application code. Tests may change rows in the fake legacy restore through the kit's existing `ExecuteTestSqlAsync` helper, because the legacy database has no EF write model (IN8-08). Application and tool code stay SQL-free. (owner, 2026-12-16)
- **D-60:** **The summary privacy check allows only its own template words.** Before the counts-only committed summary is written, a value read from the old data is skipped only when it exactly equals one of the summary's own fixed words (for example an item described as "Names"). Names, emails, ids, order numbers and backup, server or database names are never allowed. Planted-value tests prove the refusals. (owner, 2026-12-16)
- **D-61:** **16-18 report wording approved.** The headings and sentences listed under "New wording for the owner" in 16-18-SUMMARY.md are approved as written, including the staged-checks sentence (IN7-01). The owner reviews them in context at the 16-22 rehearsal. (owner, 2026-12-16)
- **D-62:** **Finishing an interrupted import needs a fresh dry run.** The dry-run receipt's plan hash covers only the rows still to import, so it also catches rows that changed between runs. The failed-run message tells the operator to run the dry run first when asked. (owner, 2026-12-16)
- **D-63:** **An inactive matched staff account is still accepted.** The D-51 fingerprint holds account ids only. Legacy records are attributed to the matched person even if their account is now turned off, as before. (owner, 2026-12-16)
- **D-64:** **16-17 operator wording approved.** The refusal, warning and failed-run lines listed under "New wording for the owner" in 16-17-SUMMARY.md are approved as written. The owner reviews them in context at the 16-22 rehearsal. (owner, 2026-12-16)
- **D-65:** **Changed text blocks the reconcile.** All imported text is compared: order name and notes, and item, discount and expense descriptions. Only the approved clean-ups are explained (trimmed edge spaces, the added note lines). Any other difference is unexplained and the result fails (WR9-04). 16-26 builds it. (owner, 2026-12-16)
- **D-66:** **The summary privacy check skips digit-only values.** A value read from the old data made only of digits (for example an order named "2026") cannot identify a person, so it does not block the committed summary. Names, emails, ids and order numbers stay blocked (IN9-06). 16-26 builds it. (owner, 2026-12-16)
- **D-67:** **D-59 covers the test-only read-only switch.** Tests may switch the fake legacy restore to read-only and back with `ALTER DATABASE` through a test-only helper. This applies only to the made-up test database. Application and tool code stay SQL-free (IN9-09). (owner, 2026-12-16)
- **D-68:** **New plan 16-26 owns the reconciler and report fixes.** It owns D-57, D-65 and D-66, plus the review items WR8-03 to WR8-06, IN8-01, IN8-02, IN9-03 to IN9-07 and the IN9-10 tidy-up in its files. It runs in wave 9 alongside 16-19 and 16-20, depends on 16-18, and keeps to the Reconciliation and Reports folders and their tests. 16-19 keeps its own plan plus WR9-01 to WR9-03, IN9-02, IN9-08 and the IN9-10 tidy-up in Guards. (owner, 2026-12-16)
- **D-69:** **The import side changes to the truer rule (IN8-01, IN8-02).** The import treats as "the used order type" the type that legacy orders actually use, not the lowest id. It lists as "category dropped" only statuses that had a category. The reconciler keeps its own independent rule, and the two must agree. 16-26 does it and may edit `Planning/ImportPlan.cs` and the import reader for this. (owner, 2026-12-16)
- **D-70:** **The D-66 digit-only skip applies only to the import's committed summary.** The shared `PrivacySelfCheck` and the Phase 15 fit-check behave as before. The skip is applied where the reconcile writes its committed summary. (owner, 2026-12-16)
- **D-71:** **Wave 9 fixes go in a new plan 16-27 (wave 10, before 16-21), so the runbook documents the finished tool.** 16-27 owns WR10-01 to WR10-05, IN10-01 to IN10-09, D-72, D-74 and D-77. (owner, 2026-12-16)
- **D-72:** **The import audit entry is saved in the same save as the last batch of records (WR10-05).** Either both are saved or neither is, so there is no dead end where the target is full but the entry is missing. A run that fails partway writes no entry, and the run that finishes it writes its own. (owner, 2026-12-16)
- **D-73:** **If legacy orders use more than one order type, keep the 16-26 rule.** The import takes the type most orders carry (a tie goes to the lowest id) and rejects the other orders, which the dry run shows before any real import. (owner, 2026-12-16)
- **D-74:** **Remove the tool's InternalsVisibleTo access to Infrastructure in 16-27.** Add a small public setup step for the unit of work, as `AddCspsAuditTrail` did for the audit service, and remove the grant. This settles D-50 point 3. (owner, 2026-12-16)
- **D-75:** **`--live` with a connection that points at this PC follows the local rules** (`CSPS_Rehearsal` only, no typed-back name). (owner, 2026-12-16)
- **D-76:** **The typed-back database name must match exactly, letter case included.** (owner, 2026-12-16)
- **D-77:** **The reconciler compares the staff names inside note lines** ("received by", "removed by", "given by") with the legacy data, as D-65 intends (WR10-03). 16-27 builds it. (owner, 2026-12-16)
- **D-78:** **Two 16-26 points are approved.** The D-66 and D-70 digit-only skip also covers a legacy user id made only of digits. The private report drops the words "by the owner's choice", because the reconciler's own staff matching has no owner override. (owner, 2026-12-16)
- **D-79:** **D-72 is met by one database transaction.** The last unit's save and the audit entry are wrapped in one outer `InTransactionAsync`, so both commit or neither does, and the entry holds the real saved counts. It does not have to be a single `SaveChangesAsync` call. (owner, 2026-12-16)
- **D-80:** **D-67 is not widened.** Tests get no extra raw SQL reads to confirm the read-only flag. 16-27 shows and caps the retries instead. Revisit only if the flake keeps appearing. (owner, 2026-12-16)
- **D-81:** **A staff member renamed after the import shows as a note difference, and that is accepted.** The reconcile runs straight after the import, before staff use the site, and the runbook rule about not importing into a database staff have started using covers it. (owner, 2026-12-16)
- **D-82:** **Ctrl+C at the hidden prompt reuses the existing cancelled sentence.** No new line is added. (owner, 2026-12-16)
- **D-83:** **Wave 10 fixes go in a new plan 16-28, run alongside the runbook plan 16-21 (wave 11).** The two plans share no files. 16-28 owns WR11-01 to WR11-03, IN11-01 to IN11-05, the read-only flag flake root cause, the "1700" receipt-test flake and the direct `Program.RunAsync` test paths. 16-22 depends on 16-28. (owner, 2026-12-17)
- **D-84 (replaced by D-86):** **If the final audit-entry check fails, the message says nothing was saved.** The wording is: "The import was undone and nothing was saved. Run the dry run again, then the import." This matches the rollback and D-62. (owner, 2026-12-17)
- **D-85:** **The import tool's test suite must be fully green, with no read-only flake, before the 16-22 rehearsal.** A failure that passes when re-run alone is not enough. (owner, 2026-12-17)
- **D-86:** **D-84 is replaced.** It was asked on a wrong premise: the orchestrator said every saved record is rolled back, but earlier orders and batches commit in their own transactions (D-04). If the final audit-entry check fails, the import prints exactly: "The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again." and exits 1. (owner, 2026-12-17)
- **D-87:** **No retry when the audit entry save hits a deadlock** (IN11-04). The run stops with the standard failed-run message, as the expense importer does. (owner, 2026-12-17)
- **D-88:** **16-28 may make one comment-only edit in the protected shared folder (D-70).** It removes the review id at `tests/Csps.Legacy.Shared.Tests/LegacyTimeRulesTests.cs:10`. No code or behavior changes. (owner, 2026-12-17)
- **D-89:** **The first-Manager command may write to `CSPS_Rehearsal` on this machine.** Only that name is added to the local allow list. It still needs a matching `--confirm-database`, and every other refusal stays. The queued invite goes nowhere. New plan 16-29 does this, with tests, and removes the "known stop" paragraph from the rehearsal steps. 16-22 depends on 16-29. (owner, 2026-12-17)
- **D-90:** **The rehearsal script keeps its fixed path to the shared-machine preflight check.** If the check is missing, the script stops before changing anything. (owner, 2026-12-17)
- **D-91:** **The Manager's email and names never go on a command line** (WR12-01). The first-Manager command also reads them from environment variables set only on its own process. The command line still wins when both are given, and the rehearsal script uses the variables. Plan 16-29 does this. (owner, 2026-12-17)
- **D-92:** **The rehearsal script waits for the owner to press Enter after it shows the preflight result, before it changes anything** (WR12-02). This is a documented owner prompt. Script tests never run it. (owner, 2026-12-17)
- **D-93:** **D-37 is widened to `sqlcmd -b -I -i`** (IN12-01): without `-I`, the filtered index fails. A Ctrl+C during `rehearsal-reset` prints: "The reset was stopped. Run rehearsal-reset again before the next step." (IN12-07). (owner, 2026-12-17)
- **D-94:** **The 16-29 wording is approved as planned.** That covers the usage addition naming `CSPS_BOOTSTRAP_EMAIL`, `CSPS_BOOTSTRAP_FIRST_NAME` and `CSPS_BOOTSTRAP_LAST_NAME`, the prompt "Press Enter to start the rehearsal, or Ctrl+C to stop", and the three commit line forms. The script's "value cannot be used as an argument" check and its sentence are removed, because no value is an argument any more under D-91. The script may run read-only `git rev-parse HEAD` and `git status --porcelain` to record the commit (IN12-02). (owner, 2026-12-17)
- **D-95:** **A `-StopAfterOrders` value at or above the order count is handled by a rule in the docs and help only** (IN12-03). The script does not check it. The import already fails safe. (owner, 2026-12-17)
- **D-96:** **The harness's repeated read-only switches are accepted for now.** That is about 4 percent of switches, roughly 30 per full run, all shown and none failing. The cause is AUTO_CLOSE on the throwaway test databases. A later change to the shared test kit may create the fake restore with AUTO_CLOSE off. That change is recorded as a follow-up and is not part of Phase 16. (owner, 2026-12-17)
- **D-97:** **`Restore-LegacyReceipt.ps1` turns AUTO_CLOSE off on `CSPS_Legacy_Restore` right after the restore and before it marks the database read-only.** That keeps an idle restore from reopening and looking writable to the tool. The statement goes in the same style as that script's existing ALTER statements, it names only `CSPS_Legacy_Restore`, and a script source rule pins it. Plan 16-29 does this. (owner, 2026-12-17)
- **D-98:** **The 16-28 review findings go in a new plan 16-30 (wave 13), after 16-29 and before the 16-22 rehearsal.** That covers WR13-01, IN13-01 to IN13-06 and the older bug IN13-07, where a stop-limit run's entry can count fewer orders than were saved. 16-22 and 16-23 move to waves 14 and 15. (owner, 2026-12-17)
- **D-99:** **The end-of-run read-only summary stays hidden in a passing default run** (WR13-02, 16-28 open question 3). Each wait and repeat shows with detailed output, and a loss always fails its test. D-83's end-of-run line requirement is met this way. 16-30 still adds a fact that runs the repeated switch, and adds the repeat count to the failure line. (owner, 2026-12-17)
- **D-100:** **Stop-limit rule (IN13-07, 16-30 "Rule S").** A stop-limit run ends at its closing order, which is the limit-th order left, whether it was saved or skipped. The audit entry counts only the orders actually saved, and the lost-entry check stays reachable and tested. On an empty target nothing changes. (owner, 2026-12-22)
- **D-101:** **The stop line is unchanged** even when it can read "after 1 orders" with 2 asked. That only happens when the target already holds orders, which the runbook forbids. (owner, 2026-12-22)
- **D-102:** **New plan 16-31 (wave 14) fixes the 16-29 review findings** (CR14-01, WR14-01..03, IN14-01..07) after 16-30 and before the practice import. 16-22 moves to wave 15 and 16-23 to wave 16. (owner, 2026-12-22)
- **D-103:** **`git status` in the rehearsal script gets `--no-optional-locks`**, so the commit check is truly read-only. This amends the command D-94 named; the output is unchanged. (owner, 2026-12-22)
- **D-104:** **AUTO_CLOSE on an already read-only restore:** `Restore-LegacyReceipt.ps1` reads the setting first. If AUTO_CLOSE is already off it skips the change. If it is on and the restore is already read-only, it stops with a clear plain-English message telling the operator to restore again. It never unlocks the restore. (owner, 2026-12-22)
- **D-105:** **Plan 16-31 wording N1 to N8 is approved as written** in 16-31-PLAN.md's "New wording" section. This includes N2 as its own auto close failure sentence and N6 with `-ErrorAction SilentlyContinue`. (owner, 2026-12-22)
- **D-106:** **16-31 keeps behavior and fixes tests and docs only:** the work-folder step stays before the Enter prompt and gets a test (IN14-01), and the Total row keeps measuring from Enter, with the guide saying it includes the LocalDB start and builds (IN14-06). (owner, 2026-12-22)
- **D-107:** **Linux proof of the CR14-01 fix** comes from the CI run on the phase branch, pushed after 16-31 runs and before 16-22. The push still needs the owner's yes at that time. (owner, 2026-12-22)
- **D-108:** **The 16-30 review findings (WR15-01, WR15-02, IN15-01..06) are test-only gaps and are fixed after the practice import (16-22)** in a follow-up plan, not before it. The import's behavior is correct. (owner, 2026-12-22)
- **D-109:** **The D-96 test-kit change (AUTO_CLOSE off on the test databases) joins the same follow-up.** The 16-30 run showed 50 repeats over 42 switches, far above the about 4% accepted in D-96; it only slows the tests. (owner, 2026-12-22)
- **D-110:** **The 16-31 review findings (WR16-01, IN16-01..05) join the post-rehearsal test follow-up (D-108).** The scripts behave correctly; these are test and help gaps. IN16-04 gets a note in the 16-22 handoff: N1 on the restore path would only show for a read-only backup with auto close on, which the legacy backup is not. (owner, 2026-12-22)
- **D-111:** **The restore script's failure lines show only the database's own message** (`GetBaseException().Message`), not PowerShell's wrapper text, for the auto close (N2) and read-only failure lines. Done in the follow-up. (owner, 2026-12-22)
- **D-112:** **PR #49 is marked ready for review after the quick-check fixes**, so CI runs the full gate, including the Linux integration tests that prove CR14-01. Ready is not a merge: merging still needs the owner's word through the merge script. (owner, 2026-12-22)
- **D-113:** **The new npm advisories are fixed by lock-file-only updates:** parse5 8.0.1 to 8.1.1 (GHSA-wp8c-jm64-5g84, high, via jsdom, test only) and semver 7.8.5 to 7.8.6 and 6.3.1 to 6.3.2 (GHSA-rfgr-cjwv-66j6, moderate, build tools only). Both are past the 14-day cool-down, MIT and ISC. The stale exception GHSA-c6wh-w8c3-cv3g (glob), which matches no advisory now, is removed. (owner, 2026-12-22)
- **D-114:** **The PR title becomes `feat(16): legacy data import`, and commit 9f50116d (`docs(16-24,16-25): ...`, a comma in the scope) is added to the commit-lint skip list**, the same case as 14 D-159: the PR is squash-merged, so only its title lands on main, and the branch history is not rewritten. (owner, 2026-12-22)
- **D-115:** **entities 8.1.0 to 9.0.0 is allowed** (BSD-2-Clause, released 2026-10-29, test only through jsdom and parse5). parse5 8.1.1 (D-113) requires it. The web suite passed with it: 483 files, 12,828 tests. (owner, 2026-12-22)
- **D-116:** **CI runs the legacy test projects (LegacyFitCheck, Legacy.Shared, LegacyMigration) in their own job, side by side with the gate**, instead of raising the gate's 120-minute limit. PR #49's full run hit that limit with 1,192 of 1,195 browser tests passed and none failed; the Linux integration tests all passed (LegacyMigration 753 in 12m 38s), which proves CR14-01. The required check "gate result" must still fail unless both jobs pass on a full run. New plan 16-32 (wave 15) does it; 16-22 moves to wave 16 and 16-23 to wave 17. (owner, 2026-12-22)
- **D-117:** 16-32 Q1: a push to main gets package mode only when the pull request head has a green "gate (full)" and a green "legacy tests" check. (owner, 2026-12-22)
- **D-118:** 16-32 Q2: the gate keeps its 120-minute limit. The coordinator reads the gate time from the next full run and opens a follow-up only if it gets close to the limit (past about 110 minutes). (owner, 2026-12-22)
- **D-119:** 16-32 Q3: tests/Csps.CiMailbox.Tests, which no CI job runs today, goes to a later quick task: add it to the gate unit tests plus a fact that every solution test project runs in some CI job. Not part of 16-32. (owner, 2026-12-22)
- **D-120:** 16-32 wording rows W1 to W10 are approved as written in the plan. (owner, 2026-12-22)
- **D-121:** The 16-32 review warnings WR17-01 and WR17-02 are fixed before the push, in new plan 16-33 (wave 15b, before 16-22). WR17-01: the package proof counts only the "legacy tests" run from the same CI run (check suite) as the green "gate (full)". WR17-02: facts forbid continue-on-error, a step-level if or a shell without -e on the legacy job, and pin the result case block exactly. IN17-01 to IN17-03 join the post-rehearsal follow-up. (owner, 2026-12-22)
- **D-122:** The W7 checkout row wording "Fetches the commit being tested, without history, because these tests use none" replaces the approved D-120 text, since the legacy job checks out without history. (owner, 2026-12-22)
- **D-123:** Push the phase branch with 16-32 and 16-33 to PR #49 for the full CI run (no merge). The guide sentence that gate (full) and legacy tests must come from one CI run goes to the post-rehearsal follow-up. (owner, 2026-12-22)
- **D-124:** Push the Domain coverage fix (36cf718c, one GetValueOrDefault comparison in ImportedAttribution.Check, behavior unchanged) to PR #49 for another full CI run (no merge). (owner, 2026-12-22)
- **D-125:** Lock-file-only update of postcss-selector-parser 7.1.6 to 7.2.1 (MIT, released 2026-11-12, past the cool-down) for GHSA-67xj-gfww-g738 (moderate, published 2026-12-22), inside license-checker-rseidelsohn only; cssesc 3.0.0 drops out. Then push to PR #49 for a new full run. (owner, 2026-12-22)
- **D-126:** The owner signed off the rehearsal reconciliation report of 2026-12-22 (final clean run, report reconciliation-20261222T235905Z): 100%, zero unexplained differences. The pass bar holds (D-27): runs 1 and 2 clean, run 3 interrupted after 40 orders and resumed, run 4 clean and watched (D-28), all on commit cd536f47. (owner, 2026-12-22)
- **D-127:** The live dry run (16-23) waits for the merge. When the owner is ready, PR #49 merges through the merge script, the owner applies that build's reviewed `csps-migrations.sql` to the live database (adds `AddCompanyExpenseLegacyId`, per D-20), and then runs `dry-run --live`. No script generated from the unmerged branch goes to live. (owner, 2026-12-22)
- **D-128:** PR #49 merges before /gsd-verify-work 16 and /gsd-secure-phase 16. Its Definition of Done ticks the requirement trace, the verify step and the full security gate as deferred: they run after the live dry run (16-23), because D-127 puts that run after the merge and verification has to include it. (owner, 2026-12-22)
- **D-129:** PR #50 is not merged on its own. The rest of Phase 16 joins it: the 16-23 record, the post-rehearsal follow-up (deferred-items.md, plans 16-34 to 16-36), the code review, /gsd-verify-work 16 and /gsd-secure-phase 16. (owner, 2026-12-23)
- **D-130:** The test kit change of D-96 and D-109 is approved in its smallest form: `tests/Csps.Legacy.Testing/FakeLegacyRestore.cs` turns AUTO_CLOSE off on the fake legacy copy just before its read-only switch. `tests/Csps.Testing/CspsDatabase.cs` is not changed. This narrows the wording of D-109. (owner, 2026-12-23)
- **D-131:** The four npm audit exceptions (glob GHSA-3g3m-2fjr-6pw4 and GHSA-qxr8-q827-836c, minimatch GHSA-g3hv-75wg-m249 and GHSA-c859-jr93-m5j4) are checked again, and renewed 30 days to 2027-01-27 if the tools still do not accept the fixed versions. Checked 2026-12-23: workbox-build 7.4.1 (newest) needs glob 11, and license-checker-rseidelsohn 5.0.1 (newest) pins glob 13 and minimatch 10, so they are renewed. (owner, 2026-12-23)
- **D-132:** The reconciliation also compares, row by row on the real data: order status and order date; the quantity and price of each item; the date, method and reference of each payment; and the date and category of each order expense (P16-BL-06, option A). Any difference is unexplained and fails the result. (owner, 2026-12-23)
- **D-133:** The owner signed off the reconciliation report of 2026-12-23, made by the stricter check of D-65 and D-132 on the database of the last rehearsal: 100%, zero unexplained differences, 104 changed rows. It replaces the report signed off in D-126 (P16-BL-04, option A: no new rehearsal run). (owner, 2026-12-23)
- **D-134:** The wording of the new Manager file messages, the first Manager command messages and the "Order rows" report lines is approved as built. A name that ends in a single or curly quotation mark is refused too, with the same sentence (P16-BL-01, IN18-05). (owner, 2026-12-23)
- **D-135:** The CI mailbox tests stay in the gate's integration step, in full mode only, because they need a database. This changes the step named in D-119 (P16-BL-02). (owner, 2026-12-23)
- **D-136:** Two low risks are accepted: T-16-87 (a private report written through a linked folder, which the tool refuses) and T-16-103 (the Manager's email and name in the environment of one short child process during a rehearsal) (P16-BL-05). (owner, 2026-12-23)
- **D-137:** The row check of D-132 also covers the amount of each discount, which the list in P16-BL-06 had missed (part of "add all the skipped fields"). The screen output and the committed summary say "Order rows: {n} orders compared, {m} differ.". (owner, 2026-12-23)
- **D-138:** The 96 "MUST NOT" items in the Phase 16 plans are accepted as a group, based on the code reviews, the security check (131 of 131 closed) and the verification. (owner, 2026-12-23)
- **D-139:** A check that each record is credited to the right person (created, received, paid) and has the right created and updated times is planned as an early step of Phase 17, before the real import. (owner, 2026-12-23)
- **D-140:** The owner signed off the final reconciliation report (reconciliation-20261223T154643Z), made with the row check of D-132 and D-137: 100%, zero unexplained differences, 91 order rows compared and 0 differ. Claude ran the command on the owner's yes, because another project was using LocalDB; the owner read the report. It replaces the report of D-133. (owner, 2026-12-23)
- **Not asked, kept as locked:** `MoneyTransfer.Import` (P4) is built and unit-tested as approved but not called by the tool; any transfer outside the 15 D-36 skip class (LEGACY-MAPPING) is a D-01 rejected row. Note: 16 D-36 above is a different ruling from 15 D-36. Company expense writes go through a small `ImportCompanyExpensesHandler` in Application (Claude's call, research Q8).

### Claude's Discretion
- How fresh a dry run must be for D-06 (the time window) and how its result is stored.
- Company expense batch size and log format.
- The size of the per-row tie offset (15 D-42), tested with a made-up tie.
- The exact shape of the committed counts-only summary and where it sits in the phase folder.
- The name and layout of the shared library in D-33, within the onion and ArchUnitNET rules.
- How the private `_local/` file for the rehearsal Manager account (D-25) is laid out.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Phase scope and requirements
- `.planning/ROADMAP.md`: the Phase 16 and Phase 17 entries (what this phase must not take over)
- `.planning/REQUIREMENTS.md`: MIG-03 to MIG-10 (as amended by 15 D-38 and D-57), SEC-08 (amended by P2)

### The approved mapping (locked)
- `.planning/LEGACY-MAPPING.md`: every table, column and value rule; proposals P1 to P10; questions Q1 to Q17 with their rulings. MUST read in full.
- `.planning/LEGACY-SCHEMA.md`: all 17 legacy tables and columns, with counts
- `.planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md`: 15 D-01 to D-72
- `.planning/phases/15-legacy-discovery-mapping/15-SECURITY.md`: AR-15-02 and the Phase 15 threat rows the shared code carries
- `.planning/phases/15-legacy-discovery-mapping/15-REVIEW.md`: IN-04 and IN-05 (folded in by D-35)
- `.planning/phases/15-legacy-discovery-mapping/15-OWNER-REVIEW-ITEMS.md`: the tool-only review items

### Earlier legacy and order work
- `.planning/phases/07.1-legacy-fit-check-read-only/07.1-CONTEXT.md`: D-22 to D-46, and D-86 (raw-SQL exceptions)
- `.planning/phases/07-order-domain-api/07-18-SUMMARY.md`: `Order.Import` and its named relaxations
- `.planning/phases/07-order-domain-api/07-CONTEXT.md`: D-22, D-23 and D-37 (import exceptions, the number counter, the Legacy holder)
- `.planning/phases/03-ci-cd-staging-deploy/03-18-SUMMARY.md`: the `.bak` restore and its receipt (the SHA-256 for D-07)

### Hosting and operations
- `.planning/HOSTING-RECORD.md`: the host database facts (SQL Server 2025, compatibility level 170, a 1000 MB quota, one database). Remote SQL access is not yet recorded (D-17 research).
- `docs/operations/legacy-fit-check.md`: the fit-check runbook the shared code must keep true
- `docs/operations/cutover-runbook.md`: the Phase 17 runbook this phase's rehearsal practises
- `docs/operations/backup-restore.md`: the restore drill pattern
- `tools/scripts/Restore-LegacyReceipt.ps1` and `tools/scripts/Restore-BackupDrill.ps1`: the read-only restore and receipt (15 D-64 raw-SQL exception)

### Rules for every step
- `CLAUDE.md` and `.claude/CLAUDE.md`: shared machine, `CSPS_` names (add `CSPS_Rehearsal`, D-24), `_local/` never committed, the preflight, the public-repo guard, no inline SQL, OR-7 no triggers

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `tools/Csps.LegacyFitCheck`: a read-only reader of `CSPS_Legacy_Restore`, with `Source`, `Mapping` (the shared people resolver, 15 D-60), `Discovery`, `Checks` and `Trial` (`TrialImport`, `TrialSeeder`, `TrialDatabase`), all under tests in `tests/Csps.LegacyFitCheck.Tests`. The readers and the matcher move to the shared library (D-33).
- `Order.Import` (Domain) with `OrderImportRules.Default` (`KeepLegacyNumber`, the missing due date and contact number relaxations). `TrialImportTests.ALegacyNumberImportsAndLiftsNoYearCounter` already proves the `L` number lifts no counter.
- The Legacy / unassigned holder: one seeded hidden user with a fixed id (07 D-37). It is also "Legacy import" (15 D-10).
- The seeded Cash payment method and the two seeded Others categories (P8).
- `AuditChangeLines`: the audit display that P1 teaches the `L` form.

### Established Patterns
- Counts-only output for anything committed. Full findings stay in `_local/` (07.1 D-02, D-22). A privacy check refuses a run that would print a name or value.
- The record stamp interceptor stamps the current actor and clock on every save (SEC-08). P2 adds the narrow pre-stamped seam.
- Manager-editable lists support retired values (07 D-19), which is how Garments lands (P7).
- Money on hand is a ledger union in `src/Csps.Infrastructure/Money/`. Payments, order expenses and company expenses count, and the holder never shows.
- No inline SQL in application code. The only raw-SQL spots are the named exceptions (07.1 D-86, 15 D-64, D-68).

### Integration Points
- New migration for `CompanyExpenses.LegacyId` (filtered unique index), then the idempotent production script.
- `CompanyExpense.Import` and `MoneyTransfer.Import` (P4), next to `Order.Import`.
- The import snapshot and child records gain created and updated name and time fields (P3).
- The audit log gets one summary event type for the import run (D-29). Add it to the audit event catalog.

</code_context>

<specifics>
## Specific Ideas

- Real data counts (from the approved map): 91 orders, 202 items, 155 payments (152 import, 3 become notes), 52 discounts, 455 expenses (189 company, 266 order), 6 transfers (skipped), 3 images (listed), 5 users (listed, 1 matched).
- The owner wants to watch the final clean rehearsal and sign off its report, as practice for Phase 17.
- The live CSPS database is empty and has one user, the owner's Manager account.

</specifics>

<deferred>
## Deferred Ideas

- **Removing the import tool** after Phase 17 (D-34): a later cleanup.
- **The live route if remote SQL is blocked** (D-18): decided again before Phase 17, as an owner question.
- **The cutover window, monitoring period, legacy backup retention and point of no return:** Phase 17 discuss step.

</deferred>

---

*Phase: 16-legacy-data-import*
*Context gathered: 2026-12-12*
