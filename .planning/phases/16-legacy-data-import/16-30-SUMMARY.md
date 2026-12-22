---
phase: 16-legacy-data-import
plan: 30
subsystem: legacy-tools
tags: [legacy, import, audit-entry, stop-limit, test-harness, read-only-flag, d-98, d-99, d-100, d-101]
created: "2026-12-22T06:58:00-06:00"
updated: "2026-12-22T06:58:00-06:00"
requires: ["16-28", "16-29"]
provides:
  - tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs (the closing entry tallies the orders the run saved and ends the order step at its closing order)
  - tools/Csps.LegacyMigration/Importing/OrderImporter.cs (tells the entry about each saved order, ends at the closing order, saved or skipped)
  - tools/Csps.LegacyMigration/Importing/ImportCommand.cs (the entry check runs before the stop line)
  - tests/Csps.LegacyMigration.Tests/ToolHarness.cs (repeat count, read gap, shared two-read wait, error lines, FakeAmounts)
  - tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs (facts of the repeated switch, the direct-run loss, the error lines and the widened source rule)
affects: [16-22 rehearsal]
tech-stack:
  added: []
  patterns: [the entry is built from the ids of the orders really saved, one shared wait loop for switch and confirm, one list of the amounts the fake restore carries]
key-files:
  created: []
  modified:
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Importing/OrderImporter.cs
    - tools/Csps.LegacyMigration/Importing/CompanyExpenseImporter.cs
    - tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs
    - tools/Csps.LegacyMigration/Program.cs
    - src/Csps.Server/Testing/TestingHostRegistration.cs
    - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
    - tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs
    - tests/Csps.LegacyMigration.Tests/RunAuditEntryTests.cs
    - tests/Csps.LegacyMigration.Tests/ImporterTests.cs
    - tests/Csps.LegacyMigration.Tests/DryRunReceiptTests.cs
    - tests/Csps.LegacyMigration.Tests/EndToEndTests.cs
    - tests/Csps.ArchitectureTests/ImportStampSeamTests.cs
    - tests/Csps.ArchitectureTests/LayerTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/ImportSavesOnceTests.cs
key-decisions:
  - "Rule S (D-100): a stop-limit run ends at the limit-th order left, saved or skipped; the entry counts only the orders saved"
  - "The stop line is unchanged (D-101); the lost-entry check now runs before it"
  - "The end-of-run read-only summary stays hidden in a passing run (D-99); the counts below come from the detailed lines"
requirements-completed: [MIG-04]
status: complete
commits: 4
plan_head_before: 59dfe73458e3aeac8a7ac8123759bd51d3854064
plan_head_after: c7a6dd3f6e75d2ccb9bd5005ed56880466a1d434
actuals:
  tokens: 40000
  tasks: 4
  commits: 4
metrics:
  duration: "about 1 h of work, most of it test runs"
completed: 2026-12-22
---

# Phase 16 Plan 30: Wave 11 review fixes Summary

*Created: 2026-12-22T06:58:00-06:00 · Updated: 2026-12-22T06:58:00-06:00*

**A stop-limit run now ends at its closing order and its audit entry counts exactly the orders it saved, a lost entry prints only the approved sentence, the repeated read-only switch has a fact, the harness rules and lines are tighter, and the last review ids are out of comments.**

## Performance

- **Tasks:** 4 of 4, one commit each. **Commits measured:** 4 (`git rev-list --count 59dfe734..HEAD`).
- **Files modified:** 15, all named in `files_modified`. No package, schema change, trigger, inline SQL or new raw SQL read. `RunLog.cs`, `Guards`, `Rehearsal` and the five protected folders are unchanged (`git diff` against the base is empty for them).
- **No operator wording added or changed.** The new lines are test harness output only.

## Task Commits

1. **Task 1: stop-limit entry counts every order saved, lost-entry check first** - `74c90dfe` (fix)
2. **Task 2: repeated switch fact, read gap, two-read confirm, error lines** - `d263f29f` (test)
3. **Task 3: widened source rule and one amount list** - `0adb7d9d` (test)
4. **Task 4: last review ids out of comments** - `c7a6dd3f` (chore)

## What changed

- **IN13-07 and WR13-01 (D-98, D-100).** `ClosingEntry` keeps the legacy ids of the orders the run saved. `RunCounts.Of` sums the parts over those orders only. The company expense step reads the same tally, so no order count is passed to it. `ClosingEntry.StopLimitApplies` is the one helper `Choose` and `For` both use. With a reachable stop limit the order step ends right after the closing order, whether it was saved or skipped as taken, so nothing is saved after the entry. `ImportCommand` checks the entry before it prints the stop line, so a lost entry prints only the approved sentence.
- **WR13-02 (D-99, D-96).** `ARepeatedSwitchIsCountedShownAndKeepsThePinOpen` runs the repeat branch. The failure line of a switch that hits its limit now ends with `waits=N, repeats=N`. No code prints the end-of-run summary in a passing run.
- **IN13-02, IN13-06.** The two agreeing reads are a gap apart (100 ms default, settable, `ReadGap`). One shared loop serves the switch (repeats allowed) and the confirm before a direct run (no repeat, two agreeing reads, same limit, fails with the existing loss line). A test-only arm makes the restore writable right after a direct run's confirm.
- **IN13-03.** A switch-back error never replaces the run's own failure (shown as one line); an error in a view read or in opening the held connection is shown with the last views, waits, repeats and its type name only, then rethrown unchanged.
- **IN13-01.** The source rule scans every `.cs` file under the test project (subfolders included, `bin` and `obj` left out), finds the two switch names with or without a call and the two SQL option words in any letter case, builds those words from parts so its own file is scanned too, and has a positive control (`TheScanReadsTheRealHarnessFile`) and a line-level control.
- **IN13-04.** `FakeAmounts` (in `ToolHarness.cs`) holds the two totals the harness writes as constants, the list `1700, 1600, 550, 250, 55.25` and the whole-number check; the receipt check and the printed-text check both use it.
- **IN13-05.** The six comments lost their security-review ids; the ruling ids and the threat ids stay. The wider search prints 0.

## TDD evidence

- **Task 1 RED:** at HEAD the tracer fact failed (`target.Orders` should be 2 but was 3: the run saved order 3 after the entry) and the stop-limit fact failed (the stop line came first). The full-run fact already passed at HEAD because the end-path check was reachable there; it is a coverage fact.
- **Task 1 mutation checks, each shown red then reverted:**
  - (a) sum the parts over the first N orders again: the tracer fact fails.
  - (b) `EndsRunAfterOrder` always false: the tracer fact fails.
  - (c) stop line printed before the entry check: the stop-limit fact fails (run alone).
  - (d) end-of-run entry check removed: the full-run fact fails.
  - (e) stop-branch entry check removed: the stop-limit fact fails (run alone).
  - (f) `Recorded` set before the commit: `AnEntryIsMarkedRecordedOnlyAfterTheCommit` fails.
- **Task 2 RED:** the new harness members did not exist, so the test project did not compile (seven missing members). Two facts then needed `import` instead of `dry-run` (a dry run does not need a read-only restore, so a lost flag does not refuse it); that is a fact fix, not a harness change.
- **Task 3 control:** a scratch file in a new subfolder holding a method group of the kit's switch made `NoTestOutsideTheHarnessSwitchesTheRestore` and `TheScanReadsTheRealHarnessFile` fail; the scratch file was removed and never committed.

## Verification (quoted)

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. The same with `-c Release`: 0 warnings, 0 errors. `dotnet format Csps.slnx --verify-no-changes`: no output, exit 0.
- Task class sets: Task 1 set 229 passed, 0 failed; Task 2 set 166 passed, 0 failed; Task 3 set 67 passed, 0 failed.
- `Csps.ArchitectureTests`: total 758, 758 passed, 0 failed. `Csps.Legacy.Shared.Tests`: total 270, 270 passed. `Csps.Infrastructure.IntegrationTests --filter-class "*ImportSavesOnceTests"`: total 3, 3 passed.
- **The D-85 bar: one full run of `Csps.LegacyMigration.Tests --output Detailed` on the final tree** (preflight showed no other project's test processes; nothing else used the instance): **total 750, 750 passed, 0 failed, 0 skipped, 5 m 21 s** (the last gate took 4 to 5 minutes; the two-read confirm and the read gap add some).
  - Waits shown: 43 lines (42 switch lines and 1 confirm line), 307 waits in all, some of them armed lags of the new facts.
  - Repeats shown: 50 repeated switches over those 42 switch lines (the AUTO_CLOSE behaviour D-96 accepts; the new fact now runs the branch).
  - Losses: 4 lines "Read-only flag lost", all 4 say "armed by the test" (the four facts that arm one); **0 losses no test armed**.
  - The end-of-run flag summary is hidden in a passing default run (D-99); the numbers above come from the detailed lines.
  - No test passed only after a re-run. One full run was made (the plan asks for one clean run); no flake was seen.
- Scope: `git diff --name-only` from the base lists only the 15 files above; the protected folders, `RunLog.cs`, `Guards` and `Rehearsal` show no diff; 0 added em or en dashes; 0 added `.Message` text in a harness line; the 2 added `ExecuteTestSqlAsync` lines are the two existing total edits of the importable-restore step; no `SELECT` added under `tools` or `src`.

## Deviations from Plan

None that change behavior or scope. Small notes:

- **[Plan wording] `FakeAmounts` is a small class** in `ToolHarness.cs` (constants, list, whole-number check, hash strip) rather than members of the harness class, so the same text serves two test classes. The plan's greps still hold.
- **[Plan wording] The confirm shows a line** "Read-only confirm showed after N waits" when it had to wait. It is harness output, like the switch line.
- **[Process slip] One stdin-reading command.** While preparing an edit I ran a shell command that began with `cat > /tmp/dummy`, which waits on stdin. The tool moved it to the background after 120 s and it ended on its own; no process was left (checked), no repo file was touched, and the stray empty temp file was deleted. All later commands were run with stdin closed.
- Flagged assumption 1 is closed by D-100 (Rule S) and flagged assumption 2 by D-101; nothing was left open.

## Stop-limit behaviour for the rehearsal (handoff to 16-22)

On an empty target (every rehearsal and the real import) nothing changes: the n-th order is the last one saved and carries the entry. The new behaviour shows only when an order of the run is already in the target: the run stops at the limit-th order left, saves nothing after its entry, and a skipped closing order ends the run with the one approved sentence and no entry.

## Known Stubs

None.

## Threat Flags

None. No endpoint, auth path, file access pattern or schema change was added.

## Open owner questions

None new. Two observations, no decision needed:

1. Nearly every read-only switch in the full run needed at least one repeat (50 repeats over 42 switch lines). That is the accepted D-96 behaviour; the kit change that creates the fake restore with AUTO_CLOSE off stays a follow-up outside Phase 16.
2. The full run takes about 5 m 21 s. If that grows, the read gap (100 ms default) is a settable value.

## Self-Check: PASSED

- Created and modified files exist (checked with `git diff --name-only`).
- Commits `74c90dfe`, `d263f29f`, `0adb7d9d` and `c7a6dd3f` are in the branch history.
