# Phase 16: Legacy Data Import - Research

*Created: 2026-12-12T15:30:00-06:00 · Updated: 2026-12-12T16:15:00-06:00*

**Researched:** 2026-12-12
**Domain:** one-time ETL from a restored legacy SQL Server database into the EF Core 10 CSPS schema, through the domain factories, with reconciliation and a timed rehearsal
**Confidence:** HIGH for the in-repo design (every seam was read this session). MEDIUM for the live route (remote SQL is proven by the Phase 3 cutover, but the certificate and port details are not). LOW for nothing that blocks planning.

<user_constraints>
## User Constraints (from CONTEXT.md)

Copied verbatim from `16-CONTEXT.md`.

### Locked Decisions

#### Already settled (carried forward, do not re-ask)
- **The whole data mapping** is the approved `.planning/LEGACY-MAPPING.md` (15 D-55). Every table, column, value rule, proposal (P1 to P10) and question (Q1 to Q17) there carries its ruling (15 D-01 to D-72). It covers the `L` order numbers (D-01), every order imported with no duplicate check (D-02), dates and ties (D-05, D-32, D-33, D-42), totals computed and any difference blocking (D-06), people matching (D-07, D-08, D-30, D-43, D-45, D-58, D-59), no accounts (D-09), "Legacy import" attribution (D-10, D-35), money on hand (D-11, D-12), Cash (D-15, D-39), Others (D-16), images left out (D-17), deleted payments and discount givers as order notes (D-34, P9), the 6 transfers skipped (D-36), done flags (D-40), the unused order type left out (D-41) and the edge cases reported line by line (D-44).
- **P2 condition (15 D-37, D-47):** the stamp seam is built only with a SEC-08 requirement amendment, new tests next to the forged-value tests and a passing security review before anything is imported.
- **Read-only legacy restore (15 D-20, D-24):** re-mark and re-check the engine read-only flag on `CSPS_Legacy_Restore` before each real run.
- **Live database empty (14 D-168):** no orders or photos are made on the live site before the legacy import.
- **Owner facts given in this discussion (owner, 2026-12-12):** the live CSPS database holds no data yet, and has exactly one user, the Manager, who is the owner.

#### Rejected rows and run safety
- **D-01:** **A rejected row stops the run and changes nothing.** The real run checks every row before it writes. If any row would be rejected (a value the domain refuses, a note that would go over 2000 characters after the P9 lines, text over a CSPS limit, a row with no order to go to), nothing is written, and the run lists each problem row by legacy id and class for the owner to rule on. A totals difference already works this way (15 D-06). (owner, 2026-12-12)
- **D-02:** **Only the fixes the map names happen automatically.** Trimming spaces at the edges of text and keeping money to two decimals. Each is listed in the report as "transformed" with its reason. Nothing else is changed on the tool's own judgment: no text is shortened. (owner, 2026-12-12)
- **D-03:** **A later ruling on a problem row becomes code.** Each owner ruling on a rejected row is a named rule in the tool, with a test and a D-number. There is no private overrides file for data fixes. (owner, 2026-12-12)
- **D-04:** **One transaction per order, and a re-run is safe.** Each order saves with its items, payments, discounts, expenses, status history row and note lines in one transaction, so no order is ever half saved. Company expenses save in batches, each keyed by `LegacyId`. Re-running skips what already landed (the `L` number for orders, `LegacyId` for company expenses) and finishes the rest. (owner, 2026-12-12)
- **D-05:** **A re-run only finishes an interrupted import.** The live CSPS database holds no data, so an already imported order or company expense is skipped. It is never compared or overwritten. (owner, 2026-12-12)
- **D-06:** **A real run needs a fresh dry run.** The real run refuses unless a dry run passed a short time before, on the same backup fingerprint and the same target database. The time window is Claude's choice. (owner, 2026-12-12)
- **D-07:** **The backup must be the verified file.** The tool compares the `.bak`'s SHA-256 with the Phase 3 receipt and refuses any other file. (owner, 2026-12-12)
- **D-08:** **Staff orders in the target: warn, list, continue.** Before a real run, the tool lists any order in the target that is not a legacy (`L`) order, so the owner can see it, then carries on. `L` numbers cannot clash with new numbers. (owner, 2026-12-12)

#### Reconciliation report
- **D-09:** **A private full report and a committed counts-only summary.** The full report goes to `_local/`, which is never committed. The repo gets a counts-only summary: row counts per entity, matched, transformed, skipped and rejected counts, and pass or fail. This is the Phase 15 pattern (07.1 D-02, D-22). (owner, 2026-12-12)
- **D-10:** **The private report is one Markdown file.** Sections: summary, per entity, per order, transformed, skipped, rejected, money on hand. (owner, 2026-12-12)
- **D-11:** **The committed summary shows no peso figures.** Each sum (items, payments, discounts, order expenses, company expenses) reads only "match" or "differ". The figures stay in the private report. (owner, 2026-12-12)
- **D-12:** **Only the classes the approved map names count as explained.** They are the 6 skipped transfers (D-36), the 3 deleted payments kept as notes (D-34, P9), the 3 images (D-17), the 5 users (D-09), the 2 done flags (D-40), the status category (D-18) and the unused order type (D-41), each shown with its 15 D-number. Any other difference is unexplained and blocks cutover. A new class needs an owner ruling first. (owner, 2026-12-12)
- **D-13:** **The owner signs off a passing report with a dated D-number,** after reading the private report, as 15 D-55 approved the map. (owner, 2026-12-12)
- **D-14:** **A separate checker reads both databases fresh.** After the import, the reconciliation reads the legacy restore and the target database again and compares them. It does not reuse the import's in-memory results, so an import bug cannot hide itself. (owner, 2026-12-12)
- **D-15:** **The private report shows each matched person's money-on-hand change.** Today that is one person (Legacy staff 5). 15 D-11 is rated costly, so the owner sees the change before it happens live. (owner, 2026-12-12)
- **D-16:** **The private per-order section lists every order,** with legacy and CSPS Total, Paid and Balance side by side and a match mark. This also serves the Phase 17 sample check. (owner, 2026-12-12)

#### Route to the live database (built here, run in Phase 17)
- **D-17:** **The tool runs on the owner's PC and connects to the host's SQL server.** The live run uses the same tool the rehearsals prove. Nothing new is added to the public website. Research must confirm that SmarterASP.NET Basic allows remote SQL connections and how. (owner, 2026-12-12) — **Reversibility:** reversible: no live write happens in Phase 16.
- **D-18:** **If remote SQL is blocked: stop and ask.** Research records the finding and parks it as an owner question. Phase 16 still builds and rehearses the local tool, and the live route is decided again before Phase 17. No fallback route is pre-approved. (owner, 2026-12-12)
- **D-19:** **The live connection string comes from a hidden prompt at run time.** Typing is hidden, the value stays in memory only, is never logged or written, and is forgotten on exit. The owner types it in their own terminal. Claude never runs that prompt or handles the value. (owner, 2026-12-12)
- **D-20:** **The import uses the least-privilege app login.** It only inserts rows. The `LegacyId` schema change reaches production first through the normal reviewed idempotent migration script. The import needs no owner rights. (owner, 2026-12-12)
- **D-21:** **Target guard.** Locally the tool writes only to `CSPS_Rehearsal` (never `CSPS_Dev`, `CSPS_E2E` or any `BetsLLC_*` database). On a remote server it shows the server and database name, and a real run waits until the owner types that database name back. It refuses an unencrypted connection. (owner, 2026-12-12)
- **D-22:** **One look-only dry run against the live database at the end of Phase 16.** The owner runs it from their PC. It proves the connection, the login rights, the encryption and that the live schema matches. It writes nothing. (owner, 2026-12-12)
- **D-23:** **Host IP access is an owner checklist.** If the host only lets listed IP addresses connect, Claude writes the control-panel steps, the owner does them and pastes back the result (no passwords or connection strings), and the entry is removed after Phase 17. (owner, 2026-12-12)

#### Dress rehearsal
- **D-24:** **The rehearsal database is `CSPS_Rehearsal`.** One fixed name, dropped and rebuilt from the production migration script for each rehearsal. It settles the open roadmap item on the rehearsal database name. Add it to the shared-machine `CSPS_` name list. Automated test cleanup must still drop only `CSPS_Test_<guid>`. (owner, 2026-12-12)
- **D-25:** **The rehearsal starting state copies the live database.** Built from the production migration script, the seeded lists (Cash, both Others), the Legacy holder, and one Manager account, the owner, added from a private file in `_local/`. The email never enters git. People matching then behaves as it will live. (owner, 2026-12-12)
- **D-26:** **Time is recorded, with no limit.** The rehearsal records each step's time (restore and fingerprint, schema, dry run, import, reconciliation) so the Phase 17 window is chosen from real numbers. (owner, 2026-12-12)
- **D-27:** **Pass bar: two clean runs in a row, plus one interrupted run.** Two full runs from scratch with 100% reconciliation, plus one run stopped partway that resumes and still reconciles 100% (proves D-04 and D-05). (owner, 2026-12-12)
- **D-28:** **The owner watches the final clean run,** reads the private report and signs it off (D-13). It is practice for the Phase 17 window. (owner, 2026-12-12)

#### Audit trail
- **D-29:** **One summary audit entry per real run.** It holds the run time and the counts (orders, items, payments, discounts, order and company expenses, skipped and transformed), with no amount or name. No per-record audit entries are written. (owner, 2026-12-12)
- **D-30:** **The summary entry's actor is "Legacy import"** (the hidden holder record, 15 D-10). No one signs in for the tool to run. (owner, 2026-12-12)

#### P2 security review
- **D-31:** **P2 passes its security review before the first local rehearsal.** P2 is built first with its tests and the SEC-08 amendment, then reviewed, then rehearsed. Nothing is imported, even locally, through unreviewed stamp code. This is the strict reading of 15 D-37. (owner, 2026-12-12)
- **D-32:** **P2 gets a focused security review inside Phase 16,** with its own threat rows (forged stamps, a request body reaching the seam, the seam used outside an import) and a recorded outcome for each finding. `/gsd-secure-phase 16` still covers the whole phase at the end. (owner, 2026-12-12)

#### Tool home and its future
- **D-33:** **A new `tools/Csps.LegacyMigration`, sharing code with the fit-check.** The legacy readers, the people matcher and the mapping rules move to a small shared library that both tools use, so the preview and the import never disagree (follows 15 D-59). The fit-check stays look-only, with its read-only guarantees and tests unchanged. (owner, 2026-12-12)
- **D-34:** **Keep the tool after Phase 17, and let it refuse a second import.** It stays in the repo as the record of how the data moved. After a complete import it refuses another real run on a database that already holds every legacy order. Removing it can be a later cleanup. (owner, 2026-12-12)
- **D-35:** **Fold in Phase 15 IN-04 and IN-05** (duplicated guard checks and tests; foreign keys paired by position, deferred by 15 D-66) while moving the shared code. (owner, 2026-12-12)

### Claude's Discretion
- How fresh a dry run must be for D-06 (the time window) and how its result is stored.
- Company expense batch size and log format.
- The size of the per-row tie offset (15 D-42), tested with a made-up tie.
- The exact shape of the committed counts-only summary and where it sits in the phase folder.
- The name and layout of the shared library in D-33, within the onion and ArchUnitNET rules.
- How the private `_local/` file for the rehearsal Manager account (D-25) is laid out.

### Deferred Ideas (OUT OF SCOPE)
- **Removing the import tool** after Phase 17 (D-34): a later cleanup.
- **The live route if remote SQL is blocked** (D-18): decided again before Phase 17, as an owner question.
- **The cutover window, monitoring period, legacy backup retention and point of no return:** Phase 17 discuss step.
</user_constraints>

<phase_requirements>
## Phase Requirements

Requirement text is quoted from `.planning/REQUIREMENTS.md:263-270` [VERIFIED: .planning/REQUIREMENTS.md:263-270].

| ID | Description | Research Support |
|----|-------------|------------------|
| MIG-03 | "Approved legacy-only columns (`LegacyId` on the tables the approved mapping names, proposal P6) are added as nullable via normal migrations. No legacy order number column is added" | One migration: `CompanyExpenses.LegacyId int NULL` plus a filtered unique index, copying the existing `UX_GalleryEntries_OrderId` pattern (Pattern 2). `MigrationScriptTests` covers the new migration with no new test code. |
| MIG-04 | "The `tools/Csps.LegacyMigration` ETL is test-driven, idempotent and re-runnable, with `--dry-run`, batched transactions and clear logs ... gives each legacy order the number `ORD-{year}-L{id}` ... and leaves the per-year order counters untouched. Every legacy order is imported" | Reuse `ImportOrderHandler` (one transaction per order with the order-number lock row; an L number moves no counter). Check-all-then-write (Pattern 4). Idempotency keys: `Orders.Number` and `CompanyExpenses.LegacyId` (Pattern 5). |
| MIG-05 | "The 3 legacy order images are not migrated ... listed in the reconciliation report with their legacy order." | The reconciliation reads `OrderImages` through the shared legacy reader and lists legacy id plus CSPS L number. URLs only in the private report. |
| MIG-06 | "No legacy account is migrated ... Legacy people are matched to existing CSPS staff ... or to the Legacy / unassigned holder." | The shared people matcher (moved from `Mapping/PeopleMatching`) resolves into memory only (AR-15-02). There is no write path to `AspNetUsers` in the import. |
| MIG-07 | "An automated reconciliation report compares legacy source vs new: row counts per entity; sums ...; per-order Total/Paid/Balance. Every transformed or rejected row is listed with a reason. Cutover is blocked unless it is 100%" | A separate `reconcile` verb with fresh reads of both databases (D-14). Explained classes come from a fixed table (D-12). It exits nonzero on any unexplained difference (Pattern 6). |
| MIG-08 | "A timed local dress rehearsal with the verified legacy `.bak` kept in Phase 3 succeeds end to end" | A `rehearse` orchestration in five timed steps (D-26) into `CSPS_Rehearsal`, built from the generated idempotent script (Pattern 7). |
| MIG-09 | "Every migrated payment gets a Received by (ORD-22) under the rule in the approved `LEGACY-MAPPING.md` ... the method is Cash" | `NewOrderPayment.ReceivedByUserId` is required; PaidTo goes through the matcher, else `LegacyHolder.Id`. Method = the seeded Cash id `01a17fce-7806-77e1-91b7-d3b852f2fd1d` (P8). |
| MIG-10 | "Every migrated company expense and order expense gets a Paid by ... and every migrated record gets its SEC-08 attribution ... 'Legacy import' ... CreatedAt comes from the legacy timestamp where the mapping finds one ... otherwise from its order's created time for an item or a discount, or from its own date" | P3 attribution fields on the snapshot and child imports, plus the P2 stamp seam so the interceptor keeps them (Pattern 1). Category Others: the order id `01a17fce-7810-7507-bf1d-5a04ac95175a` and the company id `f85e6b1c-b46f-4a00-8c4e-5148eb3b9704`. |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

Directives that bind every plan in this phase. They come from the global `~/.claude/CLAUDE.md`, the project `CLAUDE.md` and `.claude/CLAUDE.md`.

- **No inline SQL in application code.** Use LINQ, `ExecuteUpdate`/`ExecuteDelete` and row versions. The only exceptions are generated migrations, migration scripts and spots the owner names. Today's named spots are 07.1 D-86 and 15 D-64, D-68 and D-71. The tool's source scan bans `ExecuteSql`, `FromSql`, `SqlQuery`, `SqlCommand`, `CreateCommand(`, `ExecuteReader`, `ExecuteNonQuery`, `ExecuteScalar`, `EnableSensitiveDataLogging`, `LogTo(` and `LoggerFactory`. A new raw-SQL spot needs a named owner approval.
- **OR-7: no triggers.** `TR_AuditLog_AppendOnly` is the only allowed trigger.
- **No JSON columns.** Schema drops, renames and lossy changes are one-way doors. This phase is additive only.
- **OR-1, LocalDB:** `(localdb)\MSSQLLocalDB` only, with `CSPS_` names. Never touch `BetsLLC_*`. Cleanup drops only `^CSPS_Test_[0-9a-f-]{36}$`. D-24 adds `CSPS_Rehearsal` to the name list in `CLAUDE.md`, `.claude/CLAUDE.md` and `docs/development.md`.
- **`_local/`:** never commit or upload it. Committed output is counts-only and passes a privacy self-check. **Note:** the current wording says the backup is opened "only in the legacy-discovery phase" [VERIFIED: CLAUDE.md:17; docs/development.md:226]. Phase 16 restores it again (D-26 step 1). That wording needs a recorded owner amendment (Open Question 7).
- **Shared machine:** ports 5180/5115/7028/5199 only. Run the preflight before full test runs. No User or Machine environment variables. Never run a command that reads stdin. Kill only processes you started.
- **Public repo:** never write server names, connection strings, local user paths or customer data in tracked files. Hosts appear only as `sql####.site4now.net` and databases as `db_…_cspsdb`. Run gitleaks before commit. Stage files by path.
- **Packages:** none expected. Any new one needs the exact version, license, advisories, an age of at least 14 days, and owner approval.
- **Quality:** TDD (red first), zero warnings, and evidence before "done". Coverage: Domain 100%, Application at least 95%.
- **Architecture:** onion, enforced by ArchUnitNET. No mediator; `Result<T>`. Money is `decimal(18,2)` and computed on the server. Use `TimeProvider`, never `DateTime.Now`.
- **Markdown:** every created or edited `.md` carries the created and updated timestamp line. Plain English. No long dashes in `web/src` (this phase does not touch the web).
- **Merges:** only through `tools/scripts/Merge-PullRequest.ps1`, and only on the owner's word. Never auto-approve a checkpoint or gate.

## Summary

Almost everything this phase needs already exists and was proven by the Phase 7.1 trial import. `Order.Import` builds a whole order from a snapshot under `OrderImportRules.Default` [VERIFIED: src/Csps.Domain/Orders/Order.cs:362]. `ImportOrderHandler` saves one order per transaction under the order-number lock row, and an L number moves no year counter. The fit-check's `TrialDatabase` already creates and drops a database through EF with no raw SQL. The seeded Cash, the two Others and the Legacy holder all have fixed ids. What is missing is attribution and keys:
- **Attribution:** the snapshot and the `New*` child records carry no created or updated fields (P3). `RecordStampInterceptor` overwrites `CreatedById` and `CreatedAtUtc` on every added row from the current actor and the clock [VERIFIED: src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs:52-55]. So the legacy times and people would be lost unless the narrow P2 seam exists.
- **Keys:** company expenses have no `LegacyId` (MIG-03), and `CompanyExpense` and `MoneyTransfer` have no `Import` factory (P4).

The work splits cleanly into a tracer-first order:
1. **Thin slice:** the migration, the P3 fields, the P2 seam with its tests and the SEC-08 amendment, then the D-31 security review gate.
2. **Tool tracer:** the shared library move (D-33, folding in IN-04 and IN-05). The new tool imports one legacy order and one company expense end to end into a `CSPS_Test_<guid>` target built from the fake legacy database, with dry run, real run and a second run that changes nothing.
3. **Widen:** every entity, the P9 note lines, P7 Garments, P1 and P5 display, guards (D-06, D-07, D-21), the summary audit entry (D-29), then the separate reconciliation checker.
4. **Rehearsal:** the `CSPS_Rehearsal` build from the generated idempotent script, the timed rehearsal script, two clean runs plus one interrupted run, then the owner-run look-only dry run against live (D-22).

Remote SQL from the owner's PC is already proven. In the Phase 3 cutover the owner ran `tools/Csps.BootstrapManager` from their PC against the hosted database as the lower-rights user and got exit 0 [VERIFIED: .planning/phases/03-ci-cd-staging-deploy/03-CUTOVER-LOG.md, Step 8 row: "Owner ran tools/Csps.BootstrapManager against `db_…_cspsdb` with CSPS_BOOTSTRAP_CONNECTION set for that one process: exit 0, invite queued."]. So D-18's stop condition does not trigger. Three details stay open: whether the host certificate validates without "Trust server certificate", the port, and whether an IP allow-list exists. D-22 is the step that proves them.

**Primary recommendation:** build P2 as a fail-closed, opt-in seam:
- **Domain:** a marker that only the `Import` factories set.
- **Application:** an import-scope port whose default is "off".
- **Infrastructure:** the interceptor keeps pre-set stamps only when both are present, and throws when an import-marked row arrives with the scope off.
- **Server:** never registers an active scope, and an architecture test proves it.

Then reuse `ImportOrderHandler` and the fit-check readers unchanged and put the new work in the tool.

## Architectural Responsibility Map

The "tiers" here are the onion layers plus the tool and the scripts. This is a backend and ops phase with no browser work.

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| `LegacyId` column and filtered unique index (MIG-03) | Infrastructure (EF config plus migration) | Domain (`CompanyExpense.LegacyId` property) | Schema comes only from EF migrations (Prime Directive 11). |
| Import factories with attribution (P3, P4) | Domain | none | Invariants and private setters live on the aggregate. `Order.Import` is the precedent. |
| Stamp seam (P2) | Infrastructure (`RecordStampInterceptor`) | Application (scope port), Domain (marker) | SEC-08 says stamps are set "in one place". The seam stays inside that one place. |
| Save one order per transaction | Application (`ImportOrderHandler`) | Infrastructure (`CspsUnitOfWork`, `OrderNumberAllocator`) | Already built and tested. Reuse it, do not rewrite it. |
| Company expense batches by `LegacyId` | Tool (`Csps.LegacyMigration`) through Domain `CompanyExpense.Import` plus `IUnitOfWork` | Infrastructure | No HTTP use case exists, so the tool composes the domain and unit of work like `TrialImport` does. A small Application handler is optional (see Open Question 8). |
| Legacy readers, people matcher, mapping rules | Shared tool library (`tools/Csps.Legacy.Shared`, D-33) | none | Tools sit outside the onion. Both tools must agree (15 D-59). |
| Reconciliation checker (D-14) | Tool (`reconcile` verb, read-only contexts) | Shared library (readers) | It must not share in-memory state with the import. |
| Rehearsal database build | `tools/scripts` (PowerShell plus sqlcmd for the generated script) | Tool (EF create and drop, guarded) | The "from the production script" wording requires applying the generated script itself (Pattern 7). |
| Display of "Legacy import" and the L number (P1, P5) | Application (`AuditChangeLines`, staff name read models) | Web shows what the API returns | Labels are computed on the server. P1's spot is at `AuditChangeLines.cs:446` and `:518`. |
| Summary audit entry (D-29) | Domain (`AuditActions` new code) plus the tool | Infrastructure (audit writer) | Append-only audit table. The actor is `LegacyHolder.Id`. |

## Standard Stack

No new package is needed. Everything is already pinned in `Directory.Packages.props` or resolved in the lock files.

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.16 [VERIFIED: Directory.Packages.props:12] | Target writes, migrations, database create and drop | The project's ORM. The tool uses `AddCspsPersistence`. |
| Microsoft.Data.SqlClient | 6.1.8, transitive [VERIFIED: src/Csps.Infrastructure/packages.lock.json:70] | `SqlConnectionStringBuilder` for the D-21 guard (Encrypt, DataSource, InitialCatalog) | Already in the graph. `Encrypt` is the `SqlConnectionEncryptOption` enum since 5.0 [CITED: learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlclient.sqlconnectionencryptoption]. |
| System.Security.Cryptography (BCL) | .NET 10 | SHA-256 of the `.bak` for D-07 | Built in. Use `SHA256.HashDataAsync(stream)`. Do not hand-roll a hash. |

### Supporting (tests)
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| xunit.v3 | 4.0.1 [VERIFIED: Directory.Packages.props:37] | Test framework (MTP v2) | All new test projects. |
| Shouldly | 4.3.0 [VERIFIED: Directory.Packages.props:41] | Assertions | All tests. |
| NSubstitute | 6.2.0 [VERIFIED: Directory.Packages.props:42] | Doubles for the Application unit tests | Handler tests. |
| Microsoft.Extensions.TimeProvider.Testing | 10.10.0 [VERIFIED: Directory.Packages.props:49] | `FakeTimeProvider` for the D-06 window and the tie offsets | Tool and domain tests. |
| Csps.Testing (in-repo) | n/a | `CspsDatabase` (`CSPS_Test_<guid>`, LocalDB or container per `CSPS_TEST_SQL`) | Every database-backed test. |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| EF per-order `SaveChanges` | `SqlBulkCopy` / EFCore.BulkExtensions | Rejected. It bypasses the domain (MIG-04 says "writes through the domain"), counts as raw data access, and BulkExtensions is a new package. The data is about 1,000 rows, so speed is not a problem. |
| sqlcmd applying the generated script | `MigrateAsync()` | Rejected for the rehearsal. D-24 says "rebuilt from the production migration script". `MigrateAsync` runs the migrations, not the reviewed script. Keep `MigrateAsync` only for the `CSPS_Test_<guid>` targets in tests. |
| sqlcmd | C# GO-splitting executor (as in `MigrationScriptTests`) | A C# executor needs `CreateCommand`/`ExecuteNonQuery` in tool code, which is a new named raw-SQL exception. sqlcmd is already installed and handles `GO` natively. |

**Installation:** none.

## Package Legitimacy Audit

No external package is added in this phase. Every library above is already pinned and was approved in earlier phases.

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| (none new) | n/a | n/a | n/a | n/a | n/a | n/a |

**Packages removed due to [SLOP] verdict:** none.
**Packages flagged as suspicious [SUS]:** none.
If a plan later proposes a package, it must stop for the owner (global rule) with the exact version, license, advisories and age.

## Architecture Patterns

### System Architecture Diagram

```
            _local/legacy-20261006.bak ──SHA-256──► compare with _local/legacy-receipt.md (D-07)
                         │                              plus the committed prefix c9100fb0a39086fc
                         ▼
   Restore-LegacyReceipt.ps1 -Replace / -MakeReadOnly ──► CSPS_Legacy_Restore (engine read-only, P10)
                         │
                         ▼   (read-only LegacyDbContext: ReadOnlyCommandGuard, NoTracking, SaveChanges throws)
   ┌──────────────────── Csps.Legacy.Shared ─────────────────────┐
   │ readers ─► people matcher (in memory, AR-15-02) ─► mapping   │
   │ rules (trim, 2 decimals, P9 lines, L number, ties, D-32/33)  │
   └──────────────────────────────┬───────────────────────────────┘
                                  ▼
             Csps.LegacyMigration  [verb: dry-run | import | reconcile | rehearsal-*]
                                  │
         target guard (D-21) ─────┤  local: CSPS_Rehearsal only │ remote: Encrypt on, owner types the DB name
                                  │
         PLAN (check every row) ──┤  build snapshots ─► Order.Import / CompanyExpense.Import (no save)
                                  │  ─► reference checks ─► any rejected row? ── yes ─► list rows, exit 2, write nothing (D-01)
                                  │                                          └─ no
         dry run ─────────────────┤  write receipt _local/legacy-migration/dry-run.txt (D-06), exit 0
                                  │
         import ──────────────────┤  fresh receipt? same fingerprint and target? ── no ─► exit 2
                                  │  skip landed (L number / LegacyId) ─► per order: ImportOrderHandler
                                  │  (one tx, lock row) ─► company expenses in batches ─► one summary audit entry
                                  ▼
                     target CSPS database (CSPS_Rehearsal or the live db_…_cspsdb)
                                  │
         reconcile (new process) ─┴─► fresh read of the legacy restore + fresh read of the target
                                       ─► _local/legacy-migration/reconciliation-<utc>.md (private, D-10)
                                       ─► 16-RECONCILIATION-SUMMARY.md (counts only, privacy check, D-09/D-11)
                                       ─► exit 0 only when 100% with zero unexplained (MIG-07 gate)
```

### Recommended Project Structure
```
tools/
├── Csps.Legacy.Shared/            # class library, internal + InternalsVisibleTo both tools and their tests
│   ├── Source/                    # LegacyDbContext, LegacyFullModel, catalog views, ReadOnlyCommandGuard
│   ├── Guards/                    # one LegacySourceGuard.Check(builder, allowedName) (IN-04)
│   ├── People/                    # PeopleMatching, PersonMatch (15 D-59, D-60)
│   └── Mapping/                   # LegacyMapping (approved rules), LegacyDates, NoteLines (P9), TieOffsets
├── Csps.LegacyFitCheck/           # look-only, references Shared; behavior and tests unchanged (D-33)
├── Csps.LegacyMigration/
│   ├── Program.cs                 # verbs, exit codes 0/1/2/64, hidden prompt (BootstrapManager pattern)
│   ├── Targets/                   # MigrationTargetGuard (D-21), RehearsalDatabase (EF create/drop)
│   ├── Planning/                  # ImportPlan: every row checked, rejected list, transformed list
│   ├── Running/                   # OrderImportRunner, CompanyExpenseRunner, DryRunReceipt, RunLog
│   ├── Reconciliation/            # Reconciler, ExplainedClasses (D-12), report writers, PrivacySelfCheck
│   └── Fingerprint/               # BackupFingerprint (D-07)
└── scripts/
    └── Invoke-LegacyRehearsal.ps1 # timed steps (D-26); applies the generated script with sqlcmd
tests/
├── Csps.Legacy.Shared.Tests/      # moved reader, matcher and mapping tests; IN-04 dedup
├── Csps.LegacyFitCheck.Tests/     # unchanged guarantees
└── Csps.LegacyMigration.Tests/    # end to end over FakeLegacyDatabase + CspsDatabase target
```
New projects must be added to `Csps.slnx` and to `SolutionLayoutTests.ExpectedProjects`, which fails on any unlisted project [VERIFIED: tests/Csps.ArchitectureTests/SolutionLayoutTests.cs:14-52; it lists "tools/Csps.LegacyFitCheck/Csps.LegacyFitCheck.csproj" among the expected projects].

### Pattern 1: The P2 stamp seam (fail-closed, opt-in)
**What:** today the interceptor does this on every added row [VERIFIED: src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs:52-55]:
```csharp
case EntityState.Added:
    entry.Property(nameof(IAttributedRecord.CreatedById)).CurrentValue = actorId;
    entry.Property(nameof(IAttributedRecord.CreatedAtUtc)).CurrentValue = now;
```
Here `actorId = actor.UserId` and `now = time.GetUtcNow().ToUniversalTime()` (lines 46-47). The tool's default actor is `NoCurrentActor`, registered with `services.TryAddSingleton<ICurrentActor, NoCurrentActor>();` [VERIFIED: src/Csps.Infrastructure/DependencyInjection.cs:146]. The server registers `builder.Services.AddSingleton<ICurrentActor, HttpCurrentActor>();` [VERIFIED: src/Csps.Server/Program.cs:53].

**Recommended design** (for the D-32 review to confirm):
1. **Domain:** an `ImportedAttribution(Guid? CreatedById, DateTimeOffset CreatedAtUtc, Guid? UpdatedById, DateTimeOffset? UpdatedAtUtc)` value. It has an `internal` apply method on `Order`, `OrderItem`, `OrderPayment`, `OrderDiscount`, `OrderExpense`, `OrderStatusChange`, `CompanyExpense` and `MoneyTransfer`, reachable only from their `Import` factories. A read-only, not-mapped `bool CarriesImportStamp` (EF `Ignore`) marks the row in memory.
2. **Application:** `public interface IImportStampScope { bool IsActive { get; } }`. Infrastructure registers `TryAddSingleton<IImportStampScope, NoImportStampScope>()` (always false).
3. **Infrastructure interceptor:** on Added, if `entry.Entity is IImportStamped { CarriesImportStamp: true }`:
   - `scope.IsActive` true: keep the four values the factory set.
   - `scope.IsActive` false: **throw** `InvalidOperationException("An imported record was saved outside an import.")`. Fail closed: the seam cannot be used outside an import.
   - Otherwise the current behavior is unchanged.
4. **Tool:** only `Csps.LegacyMigration` registers an active scope, before `AddCspsPersistence`, like the host registers its own actor first.
5. **Proof tests:**
   - An architecture test that no type in `Csps.Server` implements or registers an active `IImportStampScope`.
   - A server integration test that resolves `IImportStampScope` from the host and asserts `IsActive == false`.
   - The forged-value tests in `tests/Csps.Server.IntegrationTests/Orders/OrderAttributionTests.cs`, `CompanyExpenses/CompanyExpenseAttributionTests.cs` and `Money/MoneyTransferAttributionTests.cs` stay green, plus a new case per aggregate: the HTTP create of a body with forged stamp fields still gets the token and clock values.
   - A request DTO has no attribution fields, so a body cannot reach `ImportedAttribution`. An architecture test can assert no `*Request` type has a property of that type.
   - The interceptor unit tests in `tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs` add: marker with scope off throws; marker with scope on keeps the values; no marker with scope on is still stamped by the clock.

**When to use:** only through the `Import` factories. **SEC-08 amendment text** to propose: "Records written by the legacy import tool keep the creator and times from the approved legacy mapping. Only the import factories can carry them, and only the import tool can let the stamp keep them. The server never can. Anything else saved with an import stamp is refused."

**Precedent:** the dev seed already sets `CreatedById` and `CreatedAtUtc` on Added entries itself, because its context has no stamp interceptor (`OrdersSeedStep.cs`). That is a seed for `CSPS_Dev`/`CSPS_E2E` only. It is not a production path, and it is not a reason to skip the seam.

### Pattern 2: `CompanyExpenses.LegacyId` (MIG-03)
Copy the existing filtered unique index pattern [VERIFIED: src/Csps.Infrastructure/Persistence/Configurations/GalleryEntryConfiguration.cs:44: `builder.HasIndex(entry => entry.OrderId).IsUnique().HasFilter("[OrderId] IS NOT NULL").HasDatabaseName("UX_GalleryEntries_OrderId");`]:
```csharp
// CompanyExpenseConfiguration.Configure
builder.Property(expense => expense.LegacyId);   // int?, nullable
builder.HasIndex(expense => expense.LegacyId).IsUnique().HasFilter("[LegacyId] IS NOT NULL").HasDatabaseName("UX_CompanyExpenses_LegacyId");
```
Then `dotnet ef migrations add AddCompanyExpenseLegacyId --project src/Csps.Infrastructure --startup-project src/Csps.Server`. `MigrationScriptTests` checks that the idempotent script applies twice and that each migration has its own transaction. `ModelHasNoPendingChanges` catches a forgotten snapshot. The property is `int?` with a private setter, set only by `CompanyExpense.Import`. The HTTP `Create` never sets it. Do not expose it in request DTOs. The read DTO need not show it.

### Pattern 3: Reuse `ImportOrderHandler` per order
`ImportOrderHandler.HandleAsync(snapshot, rules, ct)` calls `Order.Import(snapshot, rules, clock.UtcNow, clock.Today)`, checks references (retired list entries and the holder are allowed by the Default rules), then inside `unitOfWork.InTransactionAsync` runs: number taken check, `numbers.ReserveLegacyAsync` (lock row in `DatabaseLocks`, no counter change), `orders.Add`, `SaveChanges`. Errors: NumberTaken 422, Busy 409, validation 400. Use one DI scope per order, and retry a Busy result once, as `TrialImport` does. On a re-run, check that the number exists **before** calling the handler (D-05 skip). Treat a NumberTaken result during a run as "landed by a concurrent or earlier run" and recheck, never as an overwrite.

`OrderImportRules.Default` turns on: `KeepLegacyNumber, DueDateOptional, ContactNumberOptional, AllowOverpaid, AllowCompletedWithBalance, AllowDiscountAboveSubtotal, IgnoreAmountCaps, AllowFutureDates, AllowRetiredListEntries, AllowLegacyHolder, AllowInactivePeople, AllowAnyStatusHistory, IgnoreChildCaps, AllowNoItems` [VERIFIED: src/Csps.Domain/Orders/OrderImportRules.cs, read this session]. Text over a limit is still refused, never cut (`OrderImportChecks`). That matches D-01 and D-02.

### Pattern 4: Check every row, then write (D-01)
Build the full plan in memory first:
- every snapshot;
- `Order.Import(...)` without saving, to get the domain's verdict;
- `CompanyExpense.Import(...)` likewise;
- reference checks (list ids, people);
- the note length after the P9 lines;
- totals comparison (15 D-06).

Collect every problem with its legacy id and class. Write only when the list is empty. The dry run is exactly this plan plus the receipt. The real run repeats the plan (same code, fresh read) before its first write, so D-01 holds even if the receipt is stale.

### Pattern 5: Idempotency and "refuse a second import"
| Entity | Landed key | Re-run behavior |
|--------|-----------|-----------------|
| Order (and all its children) | `Orders.Number` unique (`ORD-{yyyy}-L{id:D4}`) | Skip when the number exists (D-05). The whole order is one transaction, so a present number means complete. |
| Company expense | `CompanyExpenses.LegacyId` filtered unique | Skip present ids. Each batch is one transaction. |
| Garments product type (P7) | `ProductTypes.NormalizedName` unique (`IX_{table}_NormalizedName`) | Look up first; create and retire only if missing, in its own transaction before any order. |
| Summary audit entry (D-29) | none (append-only) | Written once at the end of each run that wrote at least one row. A resumed run writes its own entry with its own counts. |

D-34: when all 91 L numbers and all 189 company `LegacyId` values are present, exit 2 with "This database already holds the full legacy import."

### Pattern 6: Reconciliation as a separate read-only pass (D-14)
- **Separate verb, separate process.** It reads the legacy restore through the shared read-only context, and the target through a `CspsDbContext` whose options add the fit-check `ReadOnlyCommandGuard` interceptor and `NoTracking`, inside one read transaction that is never committed.
- **Expected values come from raw legacy rows with plain sums.** For example: Σ quantity × price over non-deleted orders' items; Σ non-deleted payments; Σ discounts; Σ order expenses; Σ company expenses. Do not get them by calling the mapping code, so an import bug cannot hide itself.
- **Per-order:** legacy stored `TotalAmount`/`PaidAmount`/`TotalBalance` against CSPS stored Total/Paid/Balance, matched by `L{id}`.
- **Counts per entity,** with each gap assigned to one row of a fixed `ExplainedClasses` table (D-12: transfers 6/D-36, deleted payments 3/D-34 P9, images 3/D-17, users 5/D-09, done flags 2/D-40, status category D-18, order type D-41). Any gap with no class means "unexplained", and the run exits 2.
- **Money on hand (D-15):** before and after for each matched person, read from the target's money ledger, computed from legacy rows assigned to that person.
- **Outputs:** the private Markdown at `_local/legacy-migration/reconciliation-<utc>.md` (sections per D-10), and the counts-only `16-RECONCILIATION-SUMMARY.md`. The summary passes `PrivacySelfCheck`, shows sums only as "match"/"differ" (D-11), and carries a timestamp line and the `MarkdownDoc` lint.

### Pattern 7: Building `CSPS_Rehearsal` from the production script
1. **Generate the script** with the CI command [VERIFIED: .github/workflows/ci.yml:306]:
   `dotnet ef migrations script --idempotent --project src/Csps.Infrastructure --startup-project src/Csps.Server --output artifacts/package/csps-migrations.sql`.
   Locally, write it to a git-ignored path (`artifacts/` or `_local/legacy-migration/`).
2. **Drop and create** `CSPS_Rehearsal` through the tool with EF: `EnsureDeletedAsync` and `IRelationalDatabaseCreator.CreateAsync`, as `TrialDatabase` does. Both are guarded to the exact name `CSPS_Rehearsal` on `(localdb)\MSSQLLocalDB`. No raw SQL.
3. **Apply the script** with `sqlcmd -S "(localdb)\MSSQLLocalDB" -d CSPS_Rehearsal -b -i <script>`. sqlcmd is installed. `-b` stops on the first error. This is the "migration scripts" exception, but confirm it with the owner (Open Question 2).
4. **Check compatibility:** the tool checks that `sys.databases` compat equals `SqlCompatibility.Level` (`170`), through the LINQ catalog view as `TrialDatabase.CheckCompatibilityAsync` does. It also checks no pending migrations (`GetPendingMigrationsAsync`, as `BootstrapManager` does).
5. **Seed the Manager:** the tool seeds the one Manager from `_local/legacy-migration/rehearsal-manager.txt` (see Code Examples). Insert it TrialSeeder-style: `ApplicationUser` active, Manager role, no usable password. Guard this to `CSPS_Rehearsal`. Do not widen `BootstrapTargetGuard` (it sends an email invite and is a security guard).

### Anti-Patterns to Avoid
- **Setting stamps after the interceptor runs, or turning the interceptor off for the tool.** This is invisible to review and is exactly the CWE-915 path SEC-08 guards. Use the seam.
- **Copying legacy stored totals into CSPS.** 15 D-06 says compare, never copy. CSPS computes `LineTotal` and the totals.
- **Shortening text to fit.** D-02 forbids it. Refuse and list the row (D-01).
- **Reusing the import's results in reconciliation.** D-14 forbids it.
- **Writing names, amounts, URLs or the connection string to console logs or committed files.** Logs carry legacy ids, L numbers, counts and times. Exceptions print the type only, as the fit-check catch-all does.
- **A `*Runner.cs` name in the new tool.** `ToolSourceRulesTests.EveryRunnerHoldsAReadTransactionItNeverCommits` scans `*Runner.cs`, but only under `tools/Csps.LegacyFitCheck`. Give the new tool its own rule test class with its own rules, and do not move import runners into the fit-check tree.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Order save, number, lock | A new order writer | `ImportOrderHandler` + `OrderNumberAllocator.ReserveLegacyAsync` | Already proven: an L number lifts no counter (`TrialImportTests.ALegacyNumberImportsAndLiftsNoYearCounter`). |
| Totals | Legacy totals copy | `Order.Import` → `Recalculate` | Server-computed money is the core value. |
| Database create and drop | `CREATE DATABASE` SQL | `IRelationalDatabaseCreator.CreateAsync` / `EnsureDeletedAsync` | No raw SQL; `TrialDatabase` precedent. |
| Script application | A GO splitter in C# | `sqlcmd -b -i` | Handles batches and errors; no new raw-SQL code. |
| Connection string parsing | String splits | `SqlConnectionStringBuilder` | Handles aliases and quoting; `Encrypt` is a typed enum. |
| Hidden prompt | A new reader | Copy `BootstrapManager.PromptForConnection()` (`Console.ReadKey(intercept: true)`, null when input is redirected) | Proven; never echoes; D-19. |
| Target guard reasons | New text | Follow `BootstrapTargetGuard` (refuses `AttachDBFilename`, `Failover Partner`, no catalog, `BetsLLC_*`, `CSPS_Legacy_Restore`, system DBs; never echoes the string) | Same threats; add the Encrypt rule. |
| People matching | A second matcher | The shared `PeopleMatching` | 15 D-59/D-60: one resolver for preview and import. |
| SHA-256 | Anything custom | `SHA256.HashDataAsync` | BCL. |
| Read-only legacy access | New guards | `ReadOnlyCommandGuard`, NoTracking, `SaveChanges` throws (one base class per IN-04) | Already reviewed in 15. |

**Key insight:** this phase is mostly wiring proven parts together. Every new piece of logic (stamp seam, guard, checker) is a security or integrity surface. Keep each one small and test it on its own.

## Runtime State Inventory

This phase is a data migration, so the inventory applies.

| Category | Items Found | Action Required |
|----------|-------------|-----------------|
| Stored data | `CSPS_Legacy_Restore` on LocalDB (17 tables, 988 rows per 03-18-SUMMARY); its engine read-only flag is lost on a LocalDB restart (15 D-26). Live `db_…_cspsdb` is empty except the owner Manager, the seeded lists and the holder (owner, 2026-12-12). | Re-run `Restore-LegacyReceipt.ps1 -MakeReadOnly` and check `-Status` before each real run (P10). No live writes in Phase 16. |
| Live service config | Host control panel: maybe an IP allow-list for remote SQL (unknown, D-23). The lower-rights SQL user exists with `db_datareader` + `db_datawriter` [VERIFIED: docs/operations/cutover-runbook.md:100 "select only `db_datareader` and `db_datawriter`"]. | Owner checklist only if D-22 fails to connect. The import needs no new rights (inserts, plus the lock-row update, which datawriter covers). |
| OS-registered state | None. The tool is run by hand with no scheduler; the Basic plan has none. Verified by the CONTEXT scope. | None. |
| Secrets and env vars | The live connection string comes only from the hidden prompt (D-19). Do not add a `CSPS_*_CONNECTION` env var for live use. The rehearsal uses a fixed local string built in code. `_local/legacy-receipt.md` holds the full SHA-256. | The tool reads no secret from files. The Manager file holds an email, not a secret, but stays in `_local/`. |
| Build artifacts | The generated `csps-migrations.sql` (local copy). `CSPS_Rehearsal` itself. | Write the script to a git-ignored path. Add `CSPS_Rehearsal` to the docs name lists (D-24). The cleanup regex is unchanged. |

## Common Pitfalls

### Pitfall 1: The interceptor silently overwrites legacy stamps
**What goes wrong:** every imported row reads "System" and the import time.
**Why:** `RecordStampInterceptor` stamps all Added rows (lines 52-55).
**How to avoid:** Pattern 1, plus an end-to-end tool test asserting that a known legacy row's `CreatedAtUtc` equals the mapped legacy instant and `CreatedById` equals the matched person or the holder.
**Warning signs:** `CreatedAtUtc` values all within one minute.

### Pitfall 2: A record with an updated name but no updated time
**What goes wrong:** the stamp pair is half set.
**Why:** legacy Payments have 5 `UpdatedBy` values with 0 `UpdatedDate`; Expenses have 33 `UpdatedBy` with 1 `UpdatedDate` (LEGACY-SCHEMA.md). LEGACY-MAPPING says "a record gets an updated stamp only when the legacy row has an updated name or time" (D-33), but does not say which time to use when only the name exists.
**How to avoid:** ask the owner (Open Question 1) before coding. Recommended default: `UpdatedAtUtc` = the record's own `CreatedAtUtc`. This keeps the SEC-08 pair complete and invents no new instant.
**Warning signs:** `UpdatedById` not null with `UpdatedAtUtc` null in reconciliation.

### Pitfall 3: Manila date shift
**What goes wrong:** wrong `OrderDate` or wrong year in the L number.
**Why:** 31 orders, 27 payments and 147 expenses change calendar day between the as-stored and the Manila reading (LEGACY-SCHEMA.md). The approved rule reads stored values as UTC and takes the Manila date.
**How to avoid:** use the shared `LegacyDates.ToManilaDate` for every date, and compute the L number year from the Manila date (as `DraftMapping` does today: `$"ORD-{orderDate.Year...:D4}-L{order.OrderId...:D4}"` [VERIFIED: tools/Csps.LegacyFitCheck/Mapping/DraftMapping.cs:105]). Add a test with a made-up order at 2025-12-31T20:00Z, which lands in Manila 2026.

### Pitfall 4: The rehearsal passes, then live fails on rights or encryption
**What goes wrong:** LocalDB runs as a sysadmin with no TLS, so permission and certificate problems hide until Phase 17.
**How to avoid:** D-22's look-only dry run against live runs the real plan (all reads) and the schema match check (`GetPendingMigrationsAsync` empty, `LegacyId` column present). Look-only means no writes, so do not test insert rights with a rolled-back insert. Insert rights rest on the role membership the owner already verified (`db_datawriter`); the dry run proves the connection, encryption and read path. Print the connection's `Encrypt` value in the console output.
**Warning signs:** a certificate chain error. Do not let the tool add `TrustServerCertificate=True` by itself.

### Pitfall 5: Status history time earlier than the order
**What goes wrong:** `StatusChangedAtUtc` lands before `CreatedAtUtc`.
**How to avoid:** D-32 says the latest part date, never earlier than the order date. `Order.Import` sets `StatusChangedAtUtc` to the max history `ChangedAtUtc`, so give it exactly one `ImportedStatusChange(null, status, changedBy, at)` with `at = max(order instant, latest part instant)`. The record shape `ImportedStatusChange(OrderStatus? FromStatus, OrderStatus ToStatus, Guid? ChangedById, DateTimeOffset ChangedAtUtc)` already carries the person and time [VERIFIED: src/Csps.Domain/Orders/OrderImportSnapshot.cs].

### Pitfall 6: Note overflow after the P9 lines
**What goes wrong:** the domain refuses a note longer than 2000 characters.
**How to avoid:** build the notes in the plan step (the original note trimmed, plus each `Legacy payment removed: ...` and `Legacy discount "..." given by ...` line) and test the length there. It is a D-01 rejected row, never cut.

### Pitfall 7: Raw SQL creeping into the tool
**What goes wrong:** a quick `ExecuteSqlRaw("ALTER DATABASE ...")` for the read-only flag or for dropping the database.
**How to avoid:** the read-only flag stays in the existing ps1 (15 D-64 exception). Drop and create use EF. A new `ToolSourceRulesTests`-style scan covers `tools/Csps.LegacyMigration` and `tools/Csps.Legacy.Shared`.

### Pitfall 8: Soft-deleted legacy order
**What goes wrong:** an order arrives with `IsDeleted = 1`, but `Order.Import` has no way to set `DeletedAtUtc`/`DeletedById`.
**Why:** there are 0 cases today, but LEGACY-MAPPING says such an order "would import as soft-deleted".
**How to avoid:** Open Question 3. The recommendation keeps the factory unchanged and makes such a row a D-01 rejected row with a test.

### Pitfall 9: The busy lock and LocalDB auto-close
**What goes wrong:** the first order gets a Busy result while the lock row waits; LocalDB may also be Stopped.
**How to avoid:** retry once as `TrialImport` does. The rehearsal script starts LocalDB (`sqllocaldb start MSSQLLocalDB`) and checks state first. LocalDB was observed in state "Stopped" this session.

## Code Examples

### Hidden prompt and target guard (D-19, D-21)
```csharp
// Source: pattern from tools/Csps.BootstrapManager/Program.cs (PromptForConnection) and Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs
var builder = new SqlConnectionStringBuilder(connection);   // never logged
var isLocal = string.Equals(builder.DataSource, @"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase);
if (isLocal && !string.Equals(builder.InitialCatalog, "CSPS_Rehearsal", StringComparison.Ordinal))
    return Refuse("Locally the import writes only to CSPS_Rehearsal.");
if (!isLocal && builder.Encrypt == SqlConnectionEncryptOption.Optional)
    return Refuse("The connection must be encrypted (Encrypt=True or Strict).");
// Remote real run: print server and database, then wait for the owner to type the database name back.
```
`SqlConnectionEncryptOption.Optional` serializes as `Encrypt=False`, and `Mandatory` as `Encrypt=True`. With `Strict` the certificate is always validated and `TrustServerCertificate` is ignored [CITED: learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlclient.sqlconnectionencryptoption; learn.microsoft.com/en-us/sql/connect/ado-net/connection-string-syntax].

### Order snapshot with attribution (P3 shape, proposal)
```csharp
// Existing: record OrderImportSnapshot(string Number, OrderDetails Details, OrderStatus Status, IReadOnlyList<NewOrderItem> Items)
//           with init lists Discounts, Payments, Refunds, Expenses, StatusHistory.
// Add (proposal): an attribution for the order and a parallel list per child, same order and count as the child list.
public ImportedAttribution? Attribution { get; init; }
public IReadOnlyList<ImportedAttribution> ItemAttributions { get; init; } = [];
public IReadOnlyList<ImportedAttribution> PaymentAttributions { get; init; } = [];
// ... Discounts, Expenses. OrderImportChecks refuses a count mismatch (structural check).
```
Parallel lists keep the `New*` records, which the HTTP create path uses, untouched. Alternative: `ImportedItem(NewOrderItem Item, ImportedAttribution Stamp)` wrappers. Both are fine. The planner should pick one and keep it consistent.

### The values the mapping uses (verbatim)
- Legacy holder: `Id = new("18ed889a-b94d-42f5-a5b0-ee2f47b437cd")`, `DisplayName = "Legacy / unassigned"` [VERIFIED: src/Csps.Domain/Identity/LegacyHolder.cs, read this session].
- Cash: `new(new Guid("01a17fce-7806-77e1-91b7-d3b852f2fd1d"), "Cash", CategoryTones.Neutral)` [VERIFIED: src/Csps.Domain/OrderLists/OrderListSeed.cs:37].
- Order expense Others: `public static readonly Guid OrderExpenseOthersId = new("01a17fce-7810-7507-bf1d-5a04ac95175a");` [VERIFIED: src/Csps.Domain/OrderLists/OrderListSeed.cs:18].
- Company expense Others: `public static readonly Guid OthersId = new("f85e6b1c-b46f-4a00-8c4e-5148eb3b9704");` [VERIFIED: src/Csps.Domain/Expenses/ExpenseCategorySeed.cs:16].
- Compatibility level: `SqlCompatibility.Level = 170` [VERIFIED: read this session in src/Csps.Infrastructure].
- Company expense rules: `ExpenseRules.DaysAhead = 30`, `DescriptionMaxLength = 200`, Notes max 1000 [VERIFIED: src/Csps.Domain/Expenses, read this session]. All 189 company descriptions are non-blank (LEGACY-SCHEMA: "0 null, 0 blank, 41 with edge spaces"), so trimming covers them.
- Audit display today drops an L number: `number = part.From is null && OrderNumber.TryParse(part.To, out _, out _) ? part.To : number;` and `if (!OrderNumber.TryParse(number, out _, out _))` [VERIFIED: src/Csps.Application/Audit/AuditChangeLines.cs:446, 518]. P1 teaches both spots the `ORD-{yyyy}-L{digits}` form.
- Existing bootstrap audit code: `public const string BootstrapManagerCreated = "user.bootstrap-manager-created";` [VERIFIED: src/Csps.Domain/Auditing/AuditActions.cs:67]. D-29 adds one new code in the same dotted form (for example `legacy.import-completed`, name proposed [ASSUMED]) and lists it in the catalog array (around line 555). `AuditActionsTests` will need its expected list updated.

### Rehearsal Manager file (discretion; D-25)
```
# _local/legacy-migration/rehearsal-manager.txt  (never committed)
email=<owner email>
username=<owner user name>
display-name=<owner display name>
```
Plain `key=value` lines read by the tool. Refuse a missing key. Never print the values; print "Manager seeded" only.

### Dry-run receipt (discretion; D-06)
```
# _local/legacy-migration/dry-run.txt
passed-at-utc=2026-12-20T10:00:00Z
backup-sha256=<full hash from the run>
target=<server>|<database>|<database create_date UTC>
plan-hash=<SHA-256 of the sorted list of L numbers and LegacyIds still to import>
```
**Window: 60 minutes.** The real run refuses when the receipt is older, when the hash or target differs, or when its own fresh plan hash differs. The database `create_date` catches a rebuilt `CSPS_Rehearsal` with the same name. The plan hash catches target changes in between.

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `System.Data.SqlClient` with bool `Encrypt` | `Microsoft.Data.SqlClient` 5+ with `SqlConnectionEncryptOption` (Optional/Mandatory/Strict); encrypted by default | SqlClient 4.0 and 5.0 | The guard checks the enum, not a bool. The repo's ps1 scripts still use System.Data.SqlClient under PowerShell 5.1; leave them. |
| `DbContext.Database.Migrate()` for every environment | Reviewed idempotent scripts for production; `MigrateAsync` only for tests | Project rule (Prime Directive 11) | The rehearsal uses the script (Pattern 7). |
| `Guid.NewGuid()` keys | `Guid.CreateVersion7(now)` (already used by `Order.Import`) | .NET 9 | Imported child keys sort by import time, not legacy time. That is harmless: positions carry the legacy order. |

**Deprecated/outdated:** nothing in this phase's path.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | The host's SQL certificate validates without `TrustServerCertificate=True` (so `Encrypt=True` or `Strict` works from the owner's PC). The runbook says SSMS "may" show a certificate warning, and that the bootstrap ran with "the same certificate settings as the site". | Security, Pitfall 4 | D-22 fails to connect. The owner must rule whether `TrustServerCertificate` is acceptable (Open Question 4). |
| A2 | Port 1433 works ("assumed and is not verified" in the runbook, line 37). | Environment | A connection failure. The fix is `,1433` or the host's port in the server name. |
| A3 | No IP allow-list blocks the owner's PC (the bootstrap worked from it on 2026-10-17; the owner's IP may have changed since). | D-23 | D-22 fails. Run the D-23 checklist. |
| A4 | sqlcmd applying the generated idempotent script counts as the "migration scripts" exception. | Pattern 7 | Needs an owner ruling by name (Open Question 2). |
| A5 | A LocalDB 17.0 database created by EF defaults to compatibility 170. The tool checks it anyway. | Pattern 7 | The check fails loudly. Fix with a script line under the exception. |
| A6 | EF Core SQL Server batches the inserts of one `SaveChanges` (default max batch size 42); about 15 rows per order means one or two round trips. | Performance | Only timing. D-26 records the real numbers. |
| A7 | The D-29 audit entry can be written by the tool through the existing audit writer with `LegacyHolder.Id` as actor. The audit writer's API was not read this session. | D-29 | A small Application or Infrastructure addition may be needed. |
| A8 | P5's "Legacy import" label belongs in the server read model that resolves `CreatedById`/`UpdatedById` to names. Its file was not read this session. | P5 | The planner must locate the name resolver first. |
| A9 | The import's company-expense write can go through `IUnitOfWork` plus a repository add, as `TrialImport` composes services, without a new Application handler. | Arch map | If ArchUnitNET forbids the tool from using a repository, add a small `ImportCompanyExpensesHandler`. |
| A10 | The audit code name `legacy.import-completed` is a placeholder. | Code Examples | The name is the planner's or owner's choice. |

## Open Questions (owner rulings needed before or during planning)

**Resolved (owner, 2026-12-12):** Q1 → 16 D-36, Q2 → D-37, Q3 → D-38, Q4 → D-39, Q6 → D-40, Q7 → D-41 (all recommended options). Q5 stays as locked scope; Q8 is Claude's call (a handler). See `16-CONTEXT.md`.

1. **Updated name with no updated time** (5 payments, about 32 expenses).
   - What we know: SEC-08 pairs `UpdatedById` with `UpdatedAtUtc`, and LEGACY-MAPPING gives no time for this case.
   - Recommendation: `UpdatedAtUtc` = the record's own `CreatedAtUtc`. The alternatives are the order's D-32 status time, or leaving both empty (which drops the legacy name).
   - Record as a new D-number (it is a D-03-style mapping rule).
2. **How the rehearsal database is built from the script.**
   - Recommendation: the tool drops and creates through EF, and `sqlcmd -b -i` applies the generated script.
   - Ask the owner to approve "sqlcmd runs the generated idempotent script into `CSPS_Rehearsal`" by name, as 15 D-64 approved the restore scripts.
   - Alternative: the owner applies the script in SSMS for each rehearsal (slower, and breaks the timing).
3. **A soft-deleted legacy order** (0 today).
   - Recommendation: refuse it as a D-01 rejected row with a test, rather than widen `Order.Import`. LEGACY-MAPPING says it "would import as soft-deleted", so this needs an owner ruling.
4. **Encryption policy for the live route.**
   - Recommendation: accept `Encrypt=True` (Mandatory) or `Strict`, and refuse `Encrypt=False`.
   - Ask: if the host certificate does not validate, may the owner add `TrustServerCertificate=True` for this one tool? The tool would print a warning line and the decision would be recorded. D-22 answers which case applies.
5. **`MoneyTransfer.Import` (P4) has no caller.** All 6 transfers are skipped (D-36), and there is no `MoneyTransfers.LegacyId`.
   - Recommendation: build and unit-test it as approved, but do not call it from the tool. Any transfer outside the D-36 class is a D-01 rejected row.
   - Confirm the owner still wants it built now (it is locked in scope, so it stays unless the owner says otherwise).
6. **The SEC-08 amendment wording** (P2 condition). The proposed text is in Pattern 1. The owner approves the wording and the planner records it in REQUIREMENTS.md with a D-number.
7. **The `_local/` backup wording** in `CLAUDE.md:17` and `docs/development.md:226` says "only in the legacy-discovery phase". Phase 16 restores it again for each rehearsal. Ask the owner to amend it to "the legacy discovery and import phases (15 to 17)", together with the D-24 `CSPS_Rehearsal` name list change.
8. **Company expense writes: a handler or tool composition?** Claude's call within ArchUnitNET. The recommendation is a small `ImportCompanyExpensesHandler` in Application (testable with 95% coverage, mirrors `ImportOrderHandler`, makes the batch transaction explicit). Not an owner question unless it changes behavior.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, tool, tests | ✓ | 10.0.405 | none |
| dotnet-ef (local tool) | migration, idempotent script | ✓ | 10.0.16 | none |
| LocalDB `MSSQLLocalDB` | rehearsal, legacy restore, local tests | ✓ (state Stopped; start it first) | 17.0.4025.3 (SQL Server 2025) | none |
| sqlcmd | applying the generated script | ✓ | 15.0.1300.359 (ODBC 170 tools path) | owner applies it in SSMS |
| Windows PowerShell | `Restore-LegacyReceipt.ps1`, rehearsal script | ✓ | 5.1.26100 | none |
| pwsh 7 | none | ✗ | none | not needed; keep scripts PS 5.1 compatible |
| Node | none in this phase | ✓ | 24.21.0 | none |
| `_local/legacy-20261006.bak` and `_local/legacy-receipt.md` | D-07, the rehearsal | Expected on the owner's PC (not read this session, by rule) | n/a | none: the rehearsal cannot run without them. CI uses the fakes. |
| SQL container (CI) | CI test backend | CI only (`CSPS_TEST_SQL=container`) | `mssql/server:2025-CU9-ubuntu-24.04` | LocalDB locally |
| Remote host SQL | D-22 | Proven reachable on 2026-10-17 | SQL Server 2025, compatibility 170 | D-18: stop and ask |

**Missing dependencies with no fallback:** none for building. The rehearsal needs the `_local` files on the owner's PC.
**Missing dependencies with fallback:** pwsh (not needed).

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit.v3 4.0.1 on Microsoft.Testing.Platform; Shouldly 4.3.0; NSubstitute 6.2.0 |
| Config file | per-project `.csproj`; `global.json` selects MTP |
| Quick run command | `dotnet test --project tests/Csps.Domain.UnitTests` [VERIFIED: docs/development.md:159] |
| Full suite command | `dotnet test --solution Csps.slnx` [VERIFIED: docs/development.md:161] (run the preflight first) |

### Phase Requirements → Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| MIG-03 | `LegacyId` nullable with a filtered unique index; a duplicate is refused, many nulls allowed | integration | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CompanyExpenseLegacyIdTests"` | ❌ Wave 0 |
| MIG-03 | The script applies twice; no pending model changes; the app works on an empty DB | integration | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*MigrationScriptTests"` | ✅ |
| MIG-04 | Dry run writes nothing (row counts unchanged, no transaction committed) | e2e tool | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*DryRunTests"` | ❌ Wave 0 |
| MIG-04 | Real run imports the fake legacy data; numbers are `ORD-yyyy-L####`; `OrderNumberCounters` unchanged | e2e tool | `... --filter-class "*ImportRunTests"` | ❌ Wave 0 |
| MIG-04 | Second run changes nothing; full import → exit 2 (D-34) | e2e tool | `... --filter-class "*RerunTests"` | ❌ Wave 0 |
| MIG-04 | Interrupted after N orders resumes and finishes (D-04, D-05, D-27) | e2e tool (hook seam) | `... --filter-class "*ResumeTests"` | ❌ Wave 0 |
| MIG-04 | Any rejected row → exit 2, zero rows written, the list names legacy id and class (D-01) | e2e tool | `... --filter-class "*RejectedRowTests"` | ❌ Wave 0 |
| MIG-04 | Guards: wrong local DB, `BetsLLC_*`, unencrypted remote, stale or missing dry run, hash mismatch | unit | `... --filter-class "*MigrationTargetGuardTests"`, `"*DryRunReceiptTests"`, `"*BackupFingerprintTests"` | ❌ Wave 0 |
| MIG-05 | The images listed with legacy id and L number in the private report; no URL in the summary | e2e tool | `... --filter-class "*ReconciliationReportTests"` | ❌ Wave 0 |
| MIG-06 | No `AspNetUsers` row added by the import; the holder used for unmatched names | e2e tool | `... --filter-class "*ImportRunTests"` | ❌ Wave 0 |
| MIG-07 | Counts, sums and per-order totals match; a planted difference → exit 2, "differ" shown; unexplained class blocks | e2e tool | `... --filter-class "*ReconcilerTests"` | ❌ Wave 0 |
| MIG-07 | The committed summary passes the privacy check and the markdown lint; no peso figures | unit | `... --filter-class "*SummaryPrivacyTests"` | ❌ Wave 0 |
| MIG-08 | Timed rehearsal on the real `.bak` (2 clean runs plus 1 interrupted) | manual-only (owner PC, real data, D-27/D-28) | `powershell -File tools/scripts/Invoke-LegacyRehearsal.ps1` | ❌ Wave 0 |
| MIG-08 | The rehearsal script refuses any database except `CSPS_Rehearsal` and uses sqlcmd `-b` | architecture (script text) | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests"` | ❌ Wave 0 |
| MIG-09 | Every payment has `ReceivedByUserId`; method Cash; matched name or holder | domain + e2e | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderImportAttributionTests"` | ❌ Wave 0 |
| MIG-10 | Expenses carry Paid by; every row keeps its mapped Created and Updated values through the seam | domain + infra + e2e | `... --filter-class "*CompanyExpenseImportTests"`, `"*RecordStampInterceptorTests"` | ✅ (interceptor tests; extend) / ❌ |
| SEC-08 (P2) | Forged values on HTTP create still get the token and clock; the server scope is inactive; an import marker with the scope off throws | server integration + architecture | `dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*AttributionTests"` | ✅ (extend) |

### Sampling Rate
- **Per task commit:** the touched project's tests (for example `dotnet test --project tests/Csps.LegacyMigration.Tests`).
- **Per wave merge:** `dotnet test --solution Csps.slnx` after the preflight.
- **Phase gate:** full suite green; coverage thresholds (Domain 100%, Application at least 95%); the D-31 P2 review recorded; the D-27 rehearsal pass recorded by the owner.

### Wave 0 Gaps
- [ ] `tests/Csps.LegacyMigration.Tests/` project: `FakeLegacyDatabase` reuse from the shared tests, a target `CspsDatabase` migrated per test class, an `ImportHooks` seam for the interrupt test.
- [ ] `tests/Csps.Legacy.Shared.Tests/` project with the moved reader, matcher and mapping tests, and the IN-04 duplicate test removed.
- [ ] A `ToolSourceRulesTests` equivalent for `tools/Csps.LegacyMigration` and `tools/Csps.Legacy.Shared` (banned tokens; no `AllowedRawSqlTestFiles` additions unless the owner names them).
- [ ] `SolutionLayoutTests.ExpectedProjects` updated for the four new projects.
- [ ] `AuditActionsTests` updated for the D-29 code.

## Security Domain

### Applicable ASVS Categories
| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no (no sign-in in the tool) | The tool authenticates to SQL with the lower-rights login typed in the hidden prompt |
| V3 Session Management | no | none |
| V4 Access Control | yes | Least-privilege SQL user (`db_datareader` + `db_datawriter`); target guard (D-21); import scope only in the tool (P2) |
| V5 Input Validation | yes | Domain factories and `OrderImportChecks` (text limits refused, never cut); the plan step refuses rows (D-01) |
| V6 Cryptography | yes | TLS to SQL (`Encrypt` Mandatory or Strict); BCL SHA-256 for the backup fingerprint |
| V7 Errors and Logging | yes | Exception type only; no connection string, names or amounts in logs; counts-only committed output with a privacy self-check |
| V8 Data Protection | yes | Real data only in `_local/`; the summary carries no peso figures or names |
| V14 Configuration | yes | No env var for the live string; no User or Machine variables |

### Known Threat Patterns for this stack
| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Forged attribution through a request body (CWE-915) | Spoofing / Tampering | DTOs have no stamp fields; only `Import` factories set the marker; the server scope is always off (tests in Pattern 1) |
| The seam used outside an import | Elevation / Repudiation | The interceptor throws when the marker is present and the scope is off; an architecture test bans an active scope in Server |
| Import pointed at the wrong database (`CSPS_Dev`, `BetsLLC_*`, live by accident) | Tampering | Fixed local name, remote confirm-by-typing, refuse system and legacy databases (BootstrapTargetGuard model) |
| Connection string leak (CWE-532) | Information disclosure | Hidden prompt; never logged; errors replace it with "[connection string]" as BootstrapManager does |
| Cleartext SQL traffic (CWE-319) | Information disclosure | Refuse `Encrypt=False` on a remote server |
| Wrong or altered backup | Tampering | SHA-256 against the receipt plus the committed prefix; restore table counts against the receipt |
| Writes to the legacy restore | Tampering | Engine read-only flag (P10) plus `ReadOnlyCommandGuard` |
| Real data in git (customer names, amounts, image URLs) | Information disclosure | Counts-only summary, privacy self-check, gitleaks, `_local/` ignored |
| Half-imported order | Tampering (integrity) | One transaction per order; resume skips complete numbers only |
| Audit gap for the import | Repudiation | One summary audit entry per real run, actor `LegacyHolder.Id` (D-29, D-30); the append-only trigger already exists |

## Sources

### Primary (HIGH confidence)
- In-repo files read this session:
  - Domain: `src/Csps.Domain/Orders/Order.cs`, `OrderImportSnapshot.cs`, `OrderImportRules.cs`, `OrderImportChecks.cs`, `OrderInputs.cs`; `src/Csps.Domain/Expenses/CompanyExpense.cs`, `ExpenseCategorySeed.cs`; `src/Csps.Domain/OrderLists/OrderListSeed.cs`; `src/Csps.Domain/Identity/LegacyHolder.cs`; `src/Csps.Domain/Auditing/AuditActions.cs`.
  - Application: `src/Csps.Application/Orders/ImportOrderHandler.cs`, `src/Csps.Application/Ports/ICurrentActor.cs`, `src/Csps.Application/Audit/AuditChangeLines.cs`.
  - Infrastructure: `src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs`, `DependencyInjection.cs`, `Seeding/BootstrapTargetGuard.cs`, `Configurations/GalleryEntryConfiguration.cs`, `Configurations/CompanyExpenseConfiguration.cs`.
  - Tools: `tools/Csps.LegacyFitCheck/**` (Trial, Mapping, Source), `tools/Csps.BootstrapManager/Program.cs`, `tools/scripts/Restore-LegacyReceipt.ps1`.
  - Tests: `tests/Csps.Infrastructure.IntegrationTests/Persistence/MigrationScriptTests.cs`, `tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs`, `tests/Csps.ArchitectureTests/NoInlineSqlTests.cs`, `SolutionLayoutTests.cs`.
  - Build: `.github/workflows/ci.yml:306`, `Directory.Packages.props`.
- Planning docs: `.planning/LEGACY-MAPPING.md`, `.planning/LEGACY-SCHEMA.md`, `.planning/REQUIREMENTS.md:73,263-270`, 15-CONTEXT, 15-PATTERNS, 15-REVIEW (IN-04, IN-05), `docs/operations/cutover-runbook.md:37,38,100,130,230,272`, `.planning/phases/03-ci-cd-staging-deploy/03-CUTOVER-LOG.md` (Step 6 and Step 8 rows), `.planning/HOSTING-RECORD.md`.

### Secondary (MEDIUM confidence)
- [SqlConnectionEncryptOption Class](https://learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlclient.sqlconnectionencryptoption): the Optional/Mandatory/Strict values; Strict always validates.
- [Connection string syntax](https://learn.microsoft.com/en-us/sql/connect/ado-net/connection-string-syntax): `TrustServerCertificate` is ignored under Strict.
- [dotnet/SqlClient issue 1702](https://github.com/dotnet/SqlClient/issues/1702): `Encrypt` changed from bool to the enum in 5.0.

### Tertiary (LOW confidence)
- The EF Core default SQL Server batch size (A6): training knowledge.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH. No new packages; every version was read from the props and lock files.
- Architecture: HIGH. Every seam was read, and the trial import already proves the order path. The P2 design is a recommendation that the D-32 review must confirm.
- Pitfalls: HIGH for the data facts (LEGACY-SCHEMA counts). MEDIUM for the live route details (certificate, port, allow-list).

**Research date:** 2026-12-12
**Valid until:** 2027-01-11 (stable in-repo design; recheck the host facts at D-22)
