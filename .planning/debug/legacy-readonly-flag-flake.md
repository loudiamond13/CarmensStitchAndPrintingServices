---
status: fixed
created: 2026-12-16T17:28:30-06:00
updated: 2026-12-17T10:39:15-06:00
---

# Flake: the fake legacy restore reads as not read-only under load

## What failed

`DryRunReceiptTests.AnImportOnAnotherTargetThanTheDryRunWasOnIsRefused` (LegacyMigration tests) failed once in the phase 16 Wave 8 gate on 2026-12-16. The tool printed the read-only refusal instead of the expected dry-run-receipt refusal.

## Re-runs

The whole `DryRunReceiptTests` class (16 tests) was run alone twice and passed both times. Every other project in the gate was green, Server included (3266 of 3266).

## Known cause area

16-17 saw the same thing in about 2 of 320 runs under full parallel load. The tool's refusal is correct: the test harness's read-only switch briefly reads as off. The harness retry from 16-17 does not cover this path.

## Follow-up

Review item WR9-03 is assigned to 16-19 (it owns `ToolHarness`). 16-19 counts the retries, confirms the flag through a separate master query, and covers this test path.

## Plan 16-19 findings (2026-12-16)

- **Harness changes.** The harness now sets the flag from the master database and confirms it through a separate LINQ read of `sys.databases` on master, not through `RestoreFacts` (the code under test). It counts every retry, and a run that needs more than one fails the test. The three direct `Program.RunAsync` paths in `DryRunReceiptTests` (the flaked test, the sixty-minute theory and the future-receipt fact) now go through the harness, so they are covered by the retry and the count.
- **New evidence.** In three probe runs the fake restore was read-only on master and then, after the test dropped and rebuilt the target database (same calls each time), read as writable on both the restore connection and master within about a second. A fourth probe with the same calls, and a probe that only waited 20 seconds, or cleared the connection pools, or dropped and created the target in steps, never saw it. A second CSPS test run from a sibling plan was using the same LocalDB instance at the time. So the flag can become writable without any call from the run under test, which matches the 16-17 and Wave 8 reports.
- **Cause.** Not proven. Not caused by `ClearAllPools`, by waiting, or by the tool. Not reproduced on demand.
- **Status.** Stays `recorded-flake`. The harness now makes any occurrence visible (retry count) instead of hiding it.
- **Two views.** When the harness confirmed the flag through master only, the tool saw "not read-only" in 6 of 473 runs, and in one case right after master had said read-only. With the harness confirming through both master and the restore's own connection (as the tool reads it), the rate went back to about 2 in 473. So the two views can disagree for a moment after the switch, and the flag can also be lost later. The harness now requires both views, counts retries (one per command is tolerated, a second fails the test) and still shows the refusal when the flag is lost twice.

## Plan 16-27 findings (2026-12-17)

- **Retries are now shown.** Every harness retry prints one line (the two flag values, no connection text) in the test output (run the project with `--output Detailed` to see them). A suite-wide total is kept and nothing resets it. A command may retry once; a second retry in one command fails the test. Retries a test arms on purpose are marked "armed by the test" and do not count toward the suite limit (25).
- **Numbers seen in full runs of the LegacyMigration tests (683 tests, nothing else running on the PC):** run 1: 17 environment retries; run 2: 10; run 3: 13; run 4: 15. Wave 9 saw 6 and Wave 8 saw 2. The rate is higher than before, but earlier runs did not print their retries, so part of the rise may be that they are now seen. It also rose with 20 more database tests in the suite.
- **What the lines show.** In about two thirds of the retries the master database already said "read-only" while the restore's own connection still said "writable". In the rest neither said read-only right after the switch. This matches the "two views" note above. The cause is still not proven.
- **What it costs.** In the four full runs, 1 to 2 tests failed each time on this flake (one failed because a command needed two retries, two because the harness had no retry on a direct `Program.RunAsync` call, and one with an exit code of 2 that did not repeat). Each re-ran green alone. The first run also showed that a suite limit of 10 is too low, so it is 25.
- **Status.** Stays `recorded-flake`. Next step if it must go: find why the restore's own view lags (a cause probe, not a retry count).

## Plan 16-28 findings (2026-12-17)

### Diagnostic (the harness shows time, test and three views for every loss; nothing was fixed yet)

- **Runs.** Two full runs of the LegacyMigration tests (702 tests), alone on the instance, plus probe runs. Run 1: 21 retry lines no test armed, 2 failed (each failed on a second retry in one command). Run 2: 14 retry lines no test armed, 2 failed the same way. Each run also shows 4 lines a test armed on purpose, which are not counted below.
- **Line content.** Each line holds the UTC time, the test, the fake restore's name, the flag through master, through the tool's own connection string, through a fresh unpooled connection, how many catalog rows that fresh view saw, and the last three switches. The fresh view always saw exactly 1 row, so a missing or doubled catalog row is not the cause.
- **Class counts over the 35 lines (classes A to E of the plan).**
  - A (own view false, fresh and master true, a stale pooled connection): 0.
  - B (views disagree for a moment, agree after a wait): 0 seen; the lines are taken after the tool already refused, so a later probe checked this (see below).
  - C (the error log shows a READ_WRITE setting with no harness switch): 0. For all 35 lines the last option change the instance logged before the line was READ_ONLY. Nothing switched the restore to writable behind the harness.
  - D (class C while a second run used the instance): 0.
  - E (no line seen): 0.
  - Shape seen in all 35: master read-only, but both connections into the restore itself say writable (27 lines: master=True own=False fresh=False), or all three say writable although the harness switch was logged as done (8 lines: master=False own=False fresh=False).
- **Evidence from the instance's error log (`<localdb-log>`).** Around every line the log shows the harness's own switch (`Setting database option READ_ONLY to ON for database 'CSPS_Test_...'`) followed by several `Starting up database 'CSPS_Test_...'` lines for the same database, a few seconds apart, with no READ_WRITE line in between. Example, local time: READ_ONLY set at 06:59:29.26, start-up at 06:59:32.30, start-up at 06:59:33.39, the tool refuses and the harness switches again at 06:59:34.39. A database that starts up again and again with no connection of the tests open between the reads is a database with AUTO_CLOSE on. A query of the catalog on master confirms it: the throwaway CSPS_Test databases have is_auto_close_on = 1 (they inherit it from the instance's model database).
- **Probe 1 (alone on the instance, 50 switches, the flag read every 100 ms for 3 s, a connection always open).** 0 losses. So the switch itself and the catalog reads are stable while a connection to the restore stays open.
- **Probe 2 (8 restores at once, 160 switches per variant, every pool cleared, then no connection to the restore for 0.5 to 2.1 s, then the three views).** With no connection kept: 160 of 160 later reads show master True, own False, fresh False. With one unpooled connection kept open to the restore: 159 of 160 clean.
- **Probe 3 (8 restores at once, 480 switches, a connection kept open, the views read every 100 ms until three reads in a row agree or 4 s pass).** 478 clean. 2 had all three views writable from the first read and for the whole 4 s: the switch did not take although the instance logged it. No READ_WRITE was logged for them (every probe database shows 20 READ_ONLY and 20 READ_WRITE settings).

### Cause class

Cause class: F (not in the plan's list A to E): the fake restore has AUTO_CLOSE on. A read-only database that has no open connection for a moment is closed by the instance and starts up again on the next connection. A connection that starts it again sees the flag as writable inside the database, while master still says read-only (27 of 35 lines, and 160 of 160 in probe 2 with no connection kept). A rarer second effect (8 of 35 lines, 2 of 480 in probe 3) is that the switch to read-only is lost altogether in the first moments, with all views writable, and no READ_WRITE logged. The harness and the tool do nothing wrong; the harness only left no connection open between its confirmation and the tool's own read, and the tool (rightly) reads the flag from inside the restore. It is not a stale pooled connection (class A), not a change by anyone else (classes C and D), and it shows up under load because a busy instance closes idle databases sooner and starts them up slower.

### What this means for the fix

The fix stays inside the test harness and uses no raw SQL: keep one unpooled connection open to the restore from its confirmed switch until it is switched back, so AUTO_CLOSE never fires while the tool runs; confirm the flag through the three views with two agreeing reads; show every wait. A switch that is lost in its first moments (the rare effect) cannot be told apart from a late view by waiting alone, so the confirm step switches again after a settle window and shows that as a counted line, before the tool starts. The tool's guard is not changed, and the tool still refuses a restore that reads as writable.

### The fix (harness only, no raw SQL, the tool and its guard unchanged)

- **Same connection mode as production.** The restore string the tool is given has pooling off, as `MigrationSeams.OnLocalDb` builds it for the real tool. Every flag read of the harness uses that string.
- **One connection kept open to the restore** from the confirmed read-only switch until the harness switches it back. While it is open the instance cannot close the database, so the restore cannot start up again as writable.
- **One switch method.** `SwitchRestoreReadOnlyAsync` is the only caller of the kit's read-only switch (a source rule keeps it so). It switches, opens the held connection, then reads the three views until two reads in a row all say read-only with one catalog row. A read that does not agree is a shown wait (100 ms apart). If the views still disagree after 1.5 s the switch is made again; that is shown and counted too. After 10 s it fails with the line.
- **A loss fails at once.** A run that ends refused as not read-only on a restore the harness confirmed fails the test that saw it, with one line (time, test, database, three views, last switches). There is no rerun, no retry limit and no dispose-time failure. A loss a test armed on purpose is marked "armed by the test" and counted apart.
- **Direct runs covered.** The cancel theory, the clock fact and the unreachable-database fact go through `RunDirectAsync`, which confirms the flag right before the call and runs the tool once.
- **Why a repeated switch is not a hidden retry.** The tool has not started yet when it happens, the line is always shown and counted, and the run summary prints the number. The tool still refuses any restore that reads as writable.
- **First full run after the fix:** 707 tests, 0 failed, 4 min. Waits shown 264 over 28 switches that needed them (33 of those switches were repeated), 0 losses no test armed, 2 losses armed by tests. After every repeat all three views agreed before the tool ran.

### The D-85 bar: three full runs in a row (final tree, each alone on the instance)

| Run | Tests | Failed | Read-only losses no test armed | Shown waits | Switches repeated | Time |
|-----|-------|--------|-------------------------------|-------------|-------------------|------|
| 1 | 714 | 0 | 0 | 294 | 38 | 4 min 17 s |
| 2 | 714 | 0 | 0 | 204 | 28 | 4 min 34 s |
| 3 | 714 | 0 | 0 | 273 | 36 | 4 min 47 s |

Each run also shows 2 losses the tests armed on purpose and 1 lag a test armed (3 waits). Before the fix the same suite had 14 to 21 lines per run that no test armed, and 2 failed tests per run. The flake is fixed at its cause: the fake restore is kept open while it is read-only. The status is `fixed`.

One thing stays visible and is not hidden: a read-only switch is lost in its first moments in about 4 percent of the switches (28 to 38 per run), and the harness repeats that switch before the tool runs and shows it. If that rate matters to the owner, the next step is a change to the shared test kit (create the fake restore with AUTO_CLOSE off), which this plan may not make.
