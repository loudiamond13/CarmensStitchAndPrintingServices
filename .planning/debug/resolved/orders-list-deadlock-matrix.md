---
status: resolved
trigger: "AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus: Admin GET /api/v1/orders answered 500, SQL deadlock victim in OrderReader.ListAsync (2026-12-05 full .NET gate)"
goal: find_and_fix
created: 2026-12-05T06:10:00-06:00
updated: 2026-12-05T08:09:44-06:00
---

# Orders list deadlock in the parallel authorization matrix test

*Created: 2026-12-05T06:10:00-06:00 · Updated: 2026-12-05T08:09:44-06:00*

## Symptoms

- **Expected:** every request in the parallel burst of `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus` gets its own authorization status (200, 401, 403 as the matrix row says). No 500.
- **Actual:** one Admin `GET /api/v1/orders` answers 500. Server error: `Microsoft.Data.SqlClient.SqlException (0x80131904): Transaction (Process ID 77) was deadlocked on lock resources with another process and has been chosen as the deadlock victim.` Stack: `OrderReader.ListAsync` (`src/Csps.Infrastructure/Orders/OrderReader.cs:34`, the `CountAsync`) via `ListOrdersHandler.HandleAsync`, `OrdersController.List`, `IdempotencyMiddleware.InvokeAsync`.
- **Reproduction (2026-12-05, LocalDB, `CSPS_TEST_SQL=localdb`):** full .NET suite: failed 1 of 1. Class alone (`--filter-class "*AuthorizationMatrixTests"`, 599 tests): failed 2 of 3 runs. Method alone (`--filter-method "*ParallelCallersEachGetTheirOwnStatus"`): passed 6 of 6.
- **Timeline / earlier sightings** (`.planning/phases/14-hardening-release-readiness/14-WAVE-GATES.md` flake log): wave 1, Admin `POST /api/testing/site-content` 500 from `DbUpdateConcurrencyException` in `TestingSiteContentSeeder.ResetAsync`; wave 6, Admin `GET /api/v1/dashboard/summary` 500, deadlock victim in `OrderReader.ListNewestAsync`. Owner ruling 14 D-68: a repeat goes to a fix.
- **Known facts:** `READ_COMMITTED_SNAPSHOT` is turned on by migration `20261114042819_TurnOnReadCommittedSnapshot`, and test databases get every migration (`tests/Csps.Testing/CspsDatabase.cs`), so a plain read should not take shared locks. Related, fixed earlier: `.planning/debug/create-user-deadlock-500.md` (Identity create deadlock, 1205 was not caught).
- **Owner decision (2026-12-05):** investigate and fix before the Phase 14 pull request opens.

## Current Focus

- bug_class: Mandelbug / concurrency (non-deterministic, load dependent); SBFL skipped (flaky spectrum)
- hypothesis (CONFIRMED): a ledger read leaves its pooled SQL connection at SERIALIZABLE. The next request that borrows that connection reads (and writes) at SERIALIZABLE even though it has no transaction, so its plain `SELECT` takes range locks and deadlocks against a read committed writer.
- reasoning_checkpoint:
  - hypothesis: "`StaffMoneyReader.GetLedgerPageAsync` opens `BeginTransactionAsync(IsolationLevel.Serializable)`. SqlClient/SQL Server do not reset the session isolation level when the transaction ends or when the connection returns to the pool (Microsoft KB 972915, by design). Any later request on that pooled connection runs at SERIALIZABLE, so its reads take RangeS-S locks (no RCSI benefit) and can deadlock with a writer."
  - confirming_evidence:
    - "23 of 23 deadlock graphs captured by an extended events session: the victim is always `isolationlevel=serializable (4)`, `trancount=0`, `lockMode=RangeS-S`, a plain read on Orders (order list count, dashboard counts, orders/deleted, gallery); the other side is the Testing seeder transaction at read committed (DELETE/INSERT Orders)"
    - "Probe: after a serializable EF transaction commits, the same connection and the next borrow of the pool report `transaction_isolation_level = 4`, trancount 0; a pool nobody poisoned reports 2"
    - "Intervention: 10-burst runs with the staff-money rows left in: orders/deleted/dashboard 500s in 4 of 10 bursts, then 9, 5, 2 distinct 500s per run. Same runs with the staff-money rows removed: 0 deadlocks in 3 runs x 10 bursts (30 bursts)"
    - "grep: `IsolationLevel.Serializable` is used in one place in src, `StaffMoneyReader.GetLedgerPageAsync`, reached by GET /api/v1/staff-money/me/ledger and /staff-money/{userId}/ledger"
  - falsification_test: "if a pool that never ran a ledger read also produced a serializable victim, or the deadlocks stayed with the staff-money rows removed, the hypothesis is wrong. Neither happened."
  - fix_rationale: "restore the session level to READ COMMITTED after the serializable ledger transaction ends (success, failure or deadlock). Probe: begin and commit one `IsolationLevel.ReadCommitted` EF transaction on the same connection puts the level back to 2 for the next borrow, with no SQL text."
  - blind_spots: "not run on the production host's SQL Server version (SQL Server 2025 CU3 here; the KB says the behavior is by design on on-premises SQL Server, Azure SQL differs). The Phase 14 wave 1 `DbUpdateConcurrencyException` flake in the seeder is a different failure and is not explained by this."
  - candidate_causes:
    - "code: ledger read leaks SERIALIZABLE into the pool (confirmed)"
    - "environment: SQL Server/SqlClient do not reset isolation level on pool reuse (by design, the reason the code cause bites)"
    - "config: RCSI on in every test database (checked: `is_read_committed_snapshot_on = 1` on migrated databases), so it is not the cause; the poisoned connection simply ignores its benefit"
    - "data: cumulative test data (checked: not needed to reproduce)"
  - and_gate: "yes. Two things are needed together: a poisoned pooled connection and a concurrent writer on the same table range. In the matrix burst the writer is the Testing-only seeder (POST /api/testing/site-content, 12 calls per burst); in production it would be any order write."
- tdd_checkpoint:
  - test_files: tests/Csps.Infrastructure.IntegrationTests/Money/StaffLedgerConnectionResetTests.cs (4 tests), tests/Csps.Infrastructure.IntegrationTests/Money/StaffLedgerConnectionResetOrderListTests.cs (1 test), helper PoolOfItsOwn.cs
  - commit: 6916a326
  - status: green (red: 5 of 5 failed for the right reason, level 4 seen and a command timeout on the order list; green: 5 of 5 pass with fix a08b5cf5)
- next_action: none. Fix applied (a08b5cf5), verified, ruling 14 D-151 and the flake log recorded, session resolved.

## Evidence

- timestamp: 2026-12-05T07:05:00-06:00
  checked: preflight, LocalDB state, test DB RCSI flags
  found: ports free, no other project processes. `is_read_committed_snapshot_on = 1` on CSPS_Dev and CSPS_E2E (migrated), so migrations do turn it on.
  implication: RCSI is on in test databases, so a read committed reader would not block; the victim must not be running at read committed.
- timestamp: 2026-12-05T07:10:00-06:00
  checked: AuthorizationMatrixTests.cs, AuthorizationMatrix.cs, TestingSiteContentSeeder.cs
  found: the burst is 4 x every row x 3 callers, 16 at a time, on one database with no reset. Rows include POST /api/testing/site-content (12 calls per burst). The seeder runs one at a time per process (static SemaphoreSlim) in one transaction under the SiteContent app lock, and in it removes the 5 DEMO-GALLERY orders (cascade items, photos) and inserts 5 new ones with photos and gallery entries. The seeder is `#if CSPS_TESTING`, Debug builds only. Rows also include GET /api/v1/staff-money/me/ledger (Admin and Manager answer 200).
  implication: real writes on Orders run at the same time as the order readers, and the ledger rows run the serializable read.
- timestamp: 2026-12-05T07:20:00-06:00
  checked: class parallelism
  found: no `CollectionBehavior`, no `DisableTestParallelization`, no assembly fixture in the tests. xUnit v3 runs the tests of one class one at a time and different classes in parallel. The matrix class has its own `CspsDatabase` (IClassFixture) and never calls `ResetAsync`. SqlClient pools are keyed by connection string, which holds the database name, so each class has its own pool.
  implication: no other test of the class runs during the burst. The burst itself, and the 598 theory cases that ran before it in the same class (staff-money ledger rows for Admin and Manager), poison the class's pool. That is why the method alone passed 6 of 6 (a cleaner pool at the start) and the class failed.
- timestamp: 2026-12-05T07:25:00-06:00
  checked: class runs with an extended events session (temporary `csps_dbg_deadlock`, ring buffer, dropped afterwards) and a temporary repeated-burst test (10 bursts per run)
  found: class alone passed 4 of 4 this time (load dependent). The repeated-burst test failed in 4 of 10 bursts in its first run. Deadlock graphs: every victim `isolationlevel="serializable (4)"`, `trancount="0"`, `lockMode="RangeS-S"`, a plain SELECT on `dbo.Orders` / `PK_Orders` (COUNT for the list, list rows, orders/deleted count, gallery, site phone numbers). The other process is the seeder transaction at `read committed (2)` doing `DELETE FROM [Orders]` or inserting orders (`RangeI-N`).
  implication: the reader is not deadlocking at read committed under RCSI. It runs at serializable by itself, with no transaction of its own.
- timestamp: 2026-12-05T07:35:00-06:00
  checked: probe tests (raw SqlClient and EF)
  found: serializable transaction, commit, same connection: level 4, trancount 0. Next borrow of the pool: level 4. Pool nobody poisoned: level 2. Begin and commit one ReadCommitted EF transaction after the serializable one: level 2 on the same connection and on the next borrow.
  implication: the leak is real and a code-only reset (no SQL text) works.
- timestamp: 2026-12-05T07:45:00-06:00
  checked: intervention, 10-burst runs (TMP_SKIP removes rows by path prefix)
  found: with the staff-money rows: 9, 5 and 2 distinct 500s per run of 10 bursts (all deadlock victims). Without the staff-money rows: 0 deadlocks in three runs x 10 bursts.
  implication: causal link. Removing the serializable ledger read removes the deadlocks.
- timestamp: 2026-12-05T07:50:00-06:00
  checked: web search for known behavior
  found: Microsoft KB 972915 / Jimmy May blog: "sp_reset_connection does NOT reset TRANSACTION ISOLATION LEVEL", by design. Workarounds named: `BeginTransaction(ReadCommitted).Commit()`, a `SET TRANSACTION ISOLATION LEVEL` statement, or a different connection string. Azure SQL resets it, on-premises SQL Server does not.
  implication: not a SqlClient bug we can wait out. The application has to put the level back.
- timestamp: 2026-12-05T07:40:00-06:00
  checked: TDD red phase, five tests on a connection pool of their own each (unique Application Name), run with `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*StaffLedgerConnectionReset*"`
  found: 5 of 5 fail today. After a successful, a failed and a cancelled ledger read the next borrower of the pool reads `should be 2 but was 4`. A borrower that opens a connection at the moment EF closes the ledger's connection (DbConnectionInterceptor.ConnectionClosedAsync) reads `[4]`. The order list on the ledger's pool, with an uncommitted Orders insert held elsewhere, fails with `SqlException (0x80131904): Execution Timeout Expired` (3 s command timeout); a pool the ledger never used lists fine. Build: 0 warnings, 0 errors (Debug and Release).
  implication: the leak is reproduced for the success, failure, cancellation and concurrent-borrower paths. The concurrent-borrower test also fails against a reset that runs only after EF closes the connection, because the pool hands the just-returned connection to the next borrower at the close event. The cancelled-read test fails against a reset that passes the request token.
- timestamp: 2026-12-05T07:40:00-06:00
  checked: why the order list test passed in 4 of 4 combined runs at first, while failing alone 3 of 3
  found: `CspsDatabase.DisposeAsync` calls `SqlConnection.ClearAllPools()`, which clears every pool in the process, so a neighbouring class's fixture closing its database emptied the ledger pool's idle poisoned connection during the test's setup (the cold code paths made that window about a second long). A warm-up pass before the ledger read shortens the window to milliseconds: 6 of 6 combined runs then fail.
  implication: a "pool of its own" is not immune to ClearAllPools. A residual false pass (only while red) is possible but rare. Scoping the fixture's clear to its own connection string would remove it; that touches shared test code and is left to the owner.
- timestamp: 2026-12-05T08:09:44-06:00
  checked: green phase. Fix a08b5cf5 in `StaffMoneyReader.GetLedgerPageAsync` (open the connection, serializable retry loop, then in a `finally` one read committed EF transaction on the same connection with `CancellationToken.None`, then close). Five red tests, then every staff money test, the guard, the repeated burst, the matrix class and the full infrastructure project.
  found: all green (the quoted result lines are in Resolution.verification). The repeated-burst run, with the staff money rows left in, had 0 deadlock 500s in 30 bursts (it had 2 to 9 distinct 500s per 10 bursts before the fix).
  implication: confirms the causal link in both directions: the serializable leak causes the deadlocks, and putting the level back removes them.

## Eliminated

- hypothesis: RCSI is off in the test database
  evidence: `is_read_committed_snapshot_on = 1` on migrated databases. Not the cause.
  timestamp: 2026-12-05T07:05:00-06:00
- hypothesis: other tests of the matrix class run at the same time against the same database
  evidence: xUnit v3 runs one class's tests one at a time; no parallelism overrides; own database per class fixture; no Respawn reset in the class.
  timestamp: 2026-12-05T07:20:00-06:00
- hypothesis: IdempotencyMiddleware or a serializable transaction around the request holds the locks
  evidence: the victim is a GET (not covered by the gate) with `trancount=0`. The only `IsolationLevel` in src is the ledger read.
  timestamp: 2026-12-05T07:25:00-06:00
- hypothesis: sp_getapplock / DatabaseLocks rows are in the cycle
  evidence: both resources in all captured graphs are keys on `PK_Orders`.
  timestamp: 2026-12-05T07:25:00-06:00

## Fix Review Notes

Session manager notes for the fix cycle. Specialist review was skipped because TDD mode is on.

- EF Core opens the connection for `BeginTransactionAsync` and closes it when that transaction is disposed. That returns the poisoned connection to the pool before a later reset transaction runs, and under load another request can borrow it first. So for option A, open the connection on purpose (`context.Database.OpenConnectionAsync`) before the serializable transaction. Run the reset transaction in a `finally` while the same connection is still held, then call `CloseConnectionAsync`. Run the reset once after the retry loop ends, or after each attempt.
- Run the reset with `CancellationToken.None`. A cancelled request token would otherwise skip the reset and return a poisoned connection.
- The red test should cover the concurrent case: another borrower takes a connection from the same pool between the ledger read and the reset. A single-threaded probe usually gets the same connection back and can pass by luck.
- Option B has a cheaper variant: a separate connection pool for ledger reads (same connection string with a distinct `Application Name`). Only ledger reads use that pool. It keeps pooling and needs no login per page.

## Resolution

root_cause: `StaffMoneyReader.GetLedgerPageAsync` (src/Csps.Infrastructure/Money/StaffMoneyReader.cs, line 108) runs its four reads in `BeginTransactionAsync(IsolationLevel.Serializable)`. SQL Server keeps the session isolation level after the transaction ends and `sp_reset_connection` does not reset it (Microsoft KB 972915, by design), so the pooled connection goes back to the pool still at SERIALIZABLE. The next request that borrows it, a plain GET such as the order list, runs at SERIALIZABLE with no transaction: its reads take RangeS-S key-range locks on Orders instead of using row versions (RCSI), and deadlock against a read committed writer (here the Testing seeder deleting and inserting the demo orders). Production requests can deadlock the same way: any request on a poisoned connection, against any concurrent writer on the same table. It is not test-only. The matrix test only exposes it because its burst runs the ledger rows and a writer at the same time.
fix: option A (ruling 14 D-151, owner, 2026-12-05), commit a08b5cf5. `StaffMoneyReader.GetLedgerPageAsync` keeps its guard against an outer transaction, then opens the connection with `context.Database.OpenConnectionAsync` before the serializable transaction and its deadlock retry loop. A `finally` that covers the whole loop (success, failure, cancellation, retries), while the same connection is still held, begins and commits one `IsolationLevel.ReadCommitted` EF transaction with `CancellationToken.None` (new private `RestoreReadCommittedAsync`), then calls `CloseConnectionAsync`. If the reset itself throws (an `InvalidOperationException` or a database failure, meaning a broken connection that the pool drops), it is caught and dropped, so it never hides the read's own result or error. EF Core API only: no SQL text, no new package, no schema change. Guard: `tests/Csps.ArchitectureTests/IsolationLevelGuardTests.cs`.
verification: all run on 2026-12-05 against LocalDB (`CSPS_TEST_SQL=localdb` for the single command only), preflight clean before each class-level or full run.
- Build, `dotnet build Csps.slnx --no-incremental` Debug: "Build succeeded. 0 Warning(s) 0 Error(s)". Release: "Build succeeded. 0 Warning(s) 0 Error(s)".
- The five red tests (`--filter-class "*StaffLedgerConnectionReset*"`): "Test run summary: Passed! total: 5 failed: 0 succeeded: 5".
- Staff money tests: Application unit tests namespace `*.Money` "total: 225 failed: 0 succeeded: 225"; Infrastructure integration `*.Money` "total: 49 failed: 0 succeeded: 49" (includes `StaffLedgerQueryTests`, `StaffMoneyReaderTests`, `StaffMoneyLockTests`); Server integration `*.Money` "total: 163 failed: 0 succeeded: 163" (includes the ledger endpoint tests).
- Guard (`--filter-class "*IsolationLevelGuardTests"`): "total: 20 failed: 0 succeeded: 20". Mutation check: with `CloseConnectionAsync` removed from the reader and a stray `IsolationLevel` added in another src file, both guard tests failed with the named offenders; both mutations were then reverted (the file was restored byte for byte, `git diff` showed only the fix). Whole `Csps.ArchitectureTests` project: "total: 602 failed: 0 succeeded: 602".
- Repeated burst (`TmpDeadlockReproTests`, staff money rows left in, 3 runs of 10 bursts): each run "passed", total 1 failed 0, so 0 failures of any kind in 30 bursts. Deviation: the first three runs of the file as given failed only on the known `POST /api/v1/maintenance/run` 429 rate limit noise (the first 20 listed failures were all 429, so the 500 count was not visible). The working copy was edited (never committed) to skip that one 429 and assert everything else. The copy was then deleted and `git status` no longer shows it.
- `AuthorizationMatrixTests`, 3 runs after preflight: "passed total: 599 failed: 0 succeeded: 599" in each of the 3 runs.
- Full `Csps.Infrastructure.IntegrationTests` after preflight: "Test run summary: Passed! total: 1367 failed: 0 succeeded: 1366 skipped: 1" (the skip is `HibpLiveTests`, which needs `CSPS_LIVE_HIBP=1`).
files_changed:
- src/Csps.Infrastructure/Money/StaffMoneyReader.cs
- tests/Csps.ArchitectureTests/IsolationLevelGuardTests.cs
- tests/Csps.Infrastructure.IntegrationTests/Money/StaffLedgerConnectionResetTests.cs (red commit 6916a326)
- tests/Csps.Infrastructure.IntegrationTests/Money/StaffLedgerConnectionResetOrderListTests.cs (red commit 6916a326)
- tests/Csps.Infrastructure.IntegrationTests/Money/PoolOfItsOwn.cs (red commit 6916a326)
- .planning/phases/14-hardening-release-readiness/14-CONTEXT.md (ruling D-151)
- .planning/phases/14-hardening-release-readiness/14-WAVE-GATES.md (flake log)
oracle_type: specified. The expected value is the stated contract that every pooled connection must start a request at read committed (level 2), checked by reading `transaction_isolation_level` from `sys.dm_exec_sessions` for the next borrower, plus a behavior check that the order list does not wait for an uncommitted insert. The tests also cover the failed, the cancelled and the concurrent-borrower paths.

## Prevention

Blameless postmortem.

- **Why it was not caught:** no gate existed for this class. The ledger read (D-105) was correct on its own and its tests used one connection at a time, so nothing looked at the isolation level of the connection after the read. The leak only shows as a deadlock when a poisoned connection and a writer on the same table meet, which the parallel authorization matrix burst produces only under load. Earlier sightings (wave 1, wave 6) were recorded as load flakes under D-68, which was right for a first sighting, and this third sighting gave the evidence to look for a shared cause.
- **Branching 5-Whys:** (1) the order list deadlocked, because it read at serializable and took range locks. (2) It read at serializable, because its pooled connection had been left there. (3) The connection was left there, because the ledger read sets serializable and SQL Server and the pool do not reset it (KB 972915, by design on on-premises SQL Server). (4) The code did not undo it, because nothing in the codebase or the tests treated the isolation level as state that outlives a transaction. (5) No guard watched for it, because no other code sets a level, so the risk looked local to one method.
- **Recurrence guard:** `IsolationLevelGuardTests` (tests/Csps.ArchitectureTests) fails if any file under `src/` other than `StaffMoneyReader.cs` names an isolation level, and fails if the reader loses its open, read committed and close steps. The behavior is pinned by `StaffLedgerConnectionResetTests` and `StaffLedgerConnectionResetOrderListTests` (tests/Csps.Infrastructure.IntegrationTests/Money), which also catch a reset that runs too late or with the request token.

## Follow-ups

- **Deferred, left for the owner:** `CspsDatabase.DisposeAsync` clears every connection pool in the process (`SqlConnection.ClearAllPools()`). It can empty the idle poisoned connection of a test's own pool, which gives a red-only false pass in the order list test (test 5) while the bug is present. It does not affect the green result. Narrowing it to the fixture's own connection string changes shared test code for the whole suite, so it was not done here.
- **Not applicable to this fix:** the wave 1 `DbUpdateConcurrencyException` in `TestingSiteContentSeeder.ResetAsync` is a different failure and stays a recorded load flake (D-68).
- **Note:** this repo has no `.planning/debug/knowledge-base.md`, so no entry was appended. The Prevention section above holds the same facts.
