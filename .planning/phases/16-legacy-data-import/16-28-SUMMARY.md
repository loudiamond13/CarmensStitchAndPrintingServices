---
phase: 16-legacy-data-import
plan: 28
subsystem: legacy-tools
tags: [legacy, import, test-harness, read-only-flag, flake, audit, first-write-check, mig-04, d-83, d-85, d-86, d-87, d-88]
created: "2026-12-17T10:50:00-06:00"
updated: "2026-12-17T10:59:43-06:00"
requires: ["16-21", "16-27"]
provides:
  - tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs (the facts of the harness read-only handling and the source rule)
  - tests/Csps.LegacyMigration.Tests/ToolHarness.cs (SwitchRestoreReadOnlyAsync, RunDirectAsync, ReadOnlyFlagLog)
  - tools/Csps.LegacyMigration/RunLog.cs (EntryNotSaved sentence, D-86)
  - tools/Csps.LegacyMigration/Importing/ImportCommand.cs (fresh read inside the first-write check, final entry check)
  - .planning/debug/legacy-readonly-flag-flake.md (cause, fix, three-run bar)
affects: [16-22 rehearsal, 16-23 live dry run]
tech-stack:
  added: []
  patterns: [one connection kept open to the fake restore while it is read-only, one switch method that confirms three views and shows every wait, a loss fails the test that saw it, the fresh read is the recompute of the first-write check]
key-files:
  created:
    - tests/Csps.LegacyMigration.Tests/ReadOnlyFlagTests.cs
  modified:
    - tests/Csps.LegacyMigration.Tests/ (ToolHarness, FirstWriteGuardTests, BackupGuardTests, FreshReadTests, EndToEndTests, ProgramTests, DryRunReceiptTests, RunAuditEntryTests, ImporterTests)
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs, RunAuditEntry.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs, RunLog.cs
    - src/Csps.Infrastructure/Persistence/UnitOfWorkRegistration.cs
    - tests/Csps.ArchitectureTests/ (LegacyDocsTests, ImportStampSeamTests, InfrastructureInternalsTests, ReleaseBuildTests, SeamFixtures)
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/OrderImportStampTests.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyTimeRulesTests.cs (one comment, D-88)
    - .planning/debug/legacy-readonly-flag-flake.md
key-decisions:
  - "The flake is a LocalDB effect (the throwaway databases close themselves when idle and a read-only one can start up again as writable), so the fix keeps one connection open to the fake restore while it is read-only; it is a harness fix, the tool and its guard are unchanged"
  - "A read-only switch that does not show within 1.5 s is made again before the tool starts; every such repeat is shown and counted, and a loss after the tool started fails the test at once with no rerun"
  - "The final entry check prints the D-86 sentence and exits 1; D-84 is gone"
  - "No retry on a deadlock during the audit save (D-87): the unit rolls back, the run fails with the existing failed-run sentence, the next run finishes it"
requirements-completed: [MIG-04]
status: complete
commits: 4
plan_head_before: b70843b5e6ea4a24476e823c899b522c93fdb920
plan_head_after: 9c413112a9a2640c437b7171d512e52ed4e1f802
actuals:
  tokens: 17000
  tasks: 4
  commits: 4
metrics:
  duration: "about 5 h of work with a usage-limit pause, most of it test runs"
completed: 2026-12-17
---

# Phase 16 Plan 28: Wave 10 review fixes and the read-only flag flake Summary

**The read-only flake is found and fixed at its cause (LocalDB closes an idle read-only test database and starts it up as writable), three full runs of the import tool's tests are clean, a real run reads fresh inside the first-write check, and a run that loses its summary entry now says so in the owner's D-86 words and exits 1.**

## Performance

- **Started:** 2026-12-17T06:53:00-06:00 (first diagnostic run at 06:59)
- **Completed:** 2026-12-17T10:50:00-06:00
- **Tasks:** 4 of 4, one commit each
- **Files modified:** 23 (one new)

## The D-85 bar (three full runs in a row, final tree, each alone on the instance)

Command each time: `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --output Detailed`. The preflight before each run listed no other test process.

| Run | Result line | Time | Losses no test armed | Waits shown | Switches repeated |
|-----|-------------|------|----------------------|-------------|-------------------|
| 1 | total: 714, failed: 0, succeeded: 714 | 4m 16s | 0 | 294 | 38 |
| 2 | total: 714, failed: 0, succeeded: 714 | 4m 34s | 0 | 204 | 28 |
| 3 | total: 714, failed: 0, succeeded: 714 | 4m 46s | 0 | 273 | 36 |

No run passed after a re-run of a test. Each run also shows 2 losses that tests armed on purpose. Before the fix the same suite had 14 to 21 lines per run that no test armed and 2 failed tests per run (two full runs, 702 tests each). The first full run after the fix (before Task 3 and 4) was 707 tests, 0 failed.

## What the diagnostic found (Task 1; full evidence in the debug note)

- Two full runs plus three probes. In all 35 retry lines, master said read-only (27 lines) or all three views said writable (8 lines), the fresh view always saw exactly one catalog row, and the last option change the instance logged before the line was READ_ONLY (no READ_WRITE flip, so not another actor).
- The throwaway databases have AUTO_CLOSE on. With no connection open for 0.5 to 2.1 s after the switch, 160 of 160 reads then showed master read-only but the restore itself writable. With one connection kept open: 478 of 480 clean; the 2 others were switches that did not take at all.
- This is not one of the plan's classes A to E. I called it class F in the note. The plan's baseline fix (an unpooled connection like production) is right and is in, but it does not remove the cause by itself.

## What was changed

- **Harness (Task 2).** One connection is kept open to the restore from its confirmed read-only switch until it is switched back. `SwitchRestoreReadOnlyAsync` is the only caller of the kit's read-only switch (a source rule over the test project enforces it, and also covers the writable switch). It waits for two agreeing reads of the three views, shows each wait, repeats the switch if the views still disagree after 1.5 s, and fails with the line after 10 s. A loss fails the test at once with one line (time, test, made-up database name, three views, last switches). The suite retry limit, the rerun and the dispose-time failure are gone. `RunDirectAsync` covers the cancel theory, the clock fact and the unreachable-database fact. `ToolHarness.RunWithSeamsAsync` is unchanged for the rehearsal tests.
- **Tool (Task 3).** The fresh read is the recompute of the first-write check, so it runs after the guard's backup, count and read-only checks. The final entry check is a small predicate, prints the D-86 sentence through `RunLog` and exits 1. The closing entry counts as recorded only after its transaction commits. The unit of work summary makes no registration order claim. New test seam `BeforeFirstSave`.
- **Receipt test and review ids (Task 4).** The receipt check looks for 1700 and 55.25 only as whole numbers outside hashes. No WR, IN or CR id is left in any comment (grep over `src`, `tools`, `tests`: 0).

## Task Commits

1. **Task 1: show every loss with its line, record the diagnostic** - `564c5d8f` (test)
2. **Task 2: the cause fix, one switch method, direct runs covered** - `a2551a9b` (test)
3. **Task 3: fresh read inside the first-write check, D-86 sentence, commit-then-recorded** - `8c7d0c9c` (feat)
4. **Task 4: receipt test, review ids, three clean runs recorded** - `9c413112` (test)

## Mutation checks (Task 3)

- (a) Handing the first read's hashes to the check again made `ARowAddedAfterTheGuardsSourceChecksIsCaughtByTheFreshReadHash` fail.
- (b) Making the final entry check always false made `AClosingUnitThatIsSkippedEndsTheRunWithTheEntryNotSavedSentence` fail.
- (c) Setting `Recorded` before the commit made `AnEntryIsMarkedRecordedOnlyAfterTheCommit` fail.
All three were reverted; the final tree is the committed one.

## New wording for the owner

Only the D-86 sentence, printed on the error stream, exit 1, when a real run saved records and its closing audit entry was not recorded. It is the owner's text, used exactly:

> The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again.

`docs/operations/legacy-rehearsal.md` already quotes it. The docs fact `RehearsalStepsQuoteTheMessagesTheToolPrintsAndTheRulingsAgree` now checks it against the tool source as well. The D-84 sentence is not in the tool.

## Deviations from Plan

**1. [Rule 1 - the plan's cause list did not hold] The cause is class F, and the baseline fix is not enough**
- **Found during:** Task 1 (diagnostic) and Task 2.
- **Issue:** The plan expected A to E. The evidence shows a LocalDB effect (AUTO_CLOSE) that no class covers, plus a rarer switch that does not take.
- **Fix:** One connection kept open to the restore (no SQL), and a shown, counted repeat of a switch that does not show within 1.5 s. Both are harness only. The plan said a lag is waited for and "never retried silently"; the repeat is shown and counted, and it happens before the tool starts, so it cannot hide a loss the tool sees. See open question 1.
- **Files:** `tests/Csps.LegacyMigration.Tests/ToolHarness.cs`, `ReadOnlyFlagTests.cs`.
- **Committed in:** `564c5d8f`, `a2551a9b`.

**2. [Owner ruling D-86 replaces the plan's D-84 sentence]** The plan text, the facts and the constant use the D-86 sentence. The fact is named `AClosingUnitThatIsSkippedEndsTheRunWithTheEntryNotSavedSentence` (the plan named it for the D-84 wording). Flagged assumption 1 of the plan is closed by D-86.

**3. [Orchestrator note and D-88] Two edits outside `files_modified`.** `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` (the D-86 sentence added to the doc-against-source list; plan 16-21 is merged, so no clash) and `tests/Csps.Legacy.Shared.Tests/LegacyTimeRulesTests.cs` (one comment line, D-88). Nothing else in `tools/Csps.Legacy.Shared`, `tools/Csps.LegacyFitCheck`, `tests/Csps.Legacy.Testing`, `tests/Csps.LegacyFitCheck.Tests`, `Program.cs` or `Rehearsal/` changed (`git diff --quiet` over those paths exits 0).

**4. [Plan step not reproduced] The end-of-run line does not show in a passing default run.** The assembly fixture writes one line (`Read-only flag: N switches, N waits shown, N switches repeated, N losses armed by tests, N losses no test armed.`). It shows as "Standard output" of a run that fails, not in a run that passes, with or without `--output Detailed`. I tried `xunit.runner.json` with diagnostic messages on (and the project item to copy it); it changed nothing, so I removed both. The per-switch lines (waits, repeats, losses) do show with `--output Detailed`, and a loss always shows in its failure. The three run totals above were counted from those lines.

**5. [Plan detail differs] Line facts.** A loss line holds 2 or 3 switch events (the last three), not always 3. Waits are asserted as "at least" the armed lag, because a real wait under load can add to it. The "tool reports a loss after a direct run" path is shared code with the other loss path, which the `import` fact covers; it has no fact of its own because the first-write check now reads the flag before the seam that could change it.

**6. [TDD note] Strict red-first was not seen for every fact.** Task 1 and 2 facts were written together with the harness code, and the Task 3 facts were written before the code but not run red before it. The three mutation checks above show each Task 3 fact fails when its code is broken.

**Total deviations:** 6, none needing an owner decision beyond the questions below.

## Handoffs

- **16-21 runbook:** the D-86 sentence is what an operator sees. The docs fact now checks it against the tool.
- **16-22 rehearsal:** a green full run of the import tool's tests is the proof (three quoted above). A switch that is repeated shows as a line in `--output Detailed`.
- **16-23 live dry run:** the fresh read now sits inside the first-write check; nothing else new.

## Open owner questions

1. **The harness repeats about 4 percent of its read-only switches (28 to 38 per full run).** This is the rarer effect (the switch does not take in its first moments). It is shown and counted, and no test fails because of it.
   - (a) Accept it as it is. Recommended for now, because the bar is met and the lines are visible.
   - (b) Later, allow one change to the shared test kit (`tests/Csps.Legacy.Testing`, create the fake restore with AUTO_CLOSE off). It needs one ALTER DATABASE statement in the kit and would likely remove both effects.
   - (c) Ask for a clean-up plan that makes the harness stricter (a repeat fails the test). It would fail often until (b) is done.
2. **The real restore may have the same AUTO_CLOSE effect (not tested).** The evidence is from throwaway test databases only. If the real `CSPS_Legacy_Restore` also has AUTO_CLOSE on, the tool could read it as writable after it sat idle and refuse safely with the not-read-only sentence, even though it is read-only. I did not touch that database.
   - (a) Before the 16-22 rehearsal, the owner checks whether the restore has AUTO_CLOSE on (one catalog look) and, if so, turns it off in the restore script. Recommended.
   - (b) Change the tool's guard to read the flag again after a pause. This changes what the guard accepts, so it needs a ruling.
   - (c) Do nothing and see; a refusal is safe and the fix would then be (a).
3. **The end-of-run flake line is hidden in a passing run** (deviation 4). Options: (a) leave it (recommended; a loss always shows), (b) ask for a plan that prints it through a custom reporter or a file.

## Known Stubs

None.

## Threat Flags

None. The held connection is test-only and opens no new surface. The tool's output gained only the D-86 sentence (fixed text, no name, amount, hash or connection text).

## Verification

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. Same with `-c Release`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes`: exit 0.
- `dotnet test --project tests/Csps.ArchitectureTests`: 712 total, 0 failed.
- `CSPS_TEST_SQL=localdb`: `Csps.Legacy.Shared.Tests` 270 total, 0 failed; `Csps.LegacyFitCheck.Tests` 507 total, 505 passed, 2 skipped (unchanged from the Wave 10 gate); `Csps.Infrastructure.IntegrationTests` 1413 total, 1412 passed, 1 skipped, 0 failed; `Csps.Server.IntegrationTests` 3266 total, 3266 passed, 0 failed.
- Review ids: `grep -rnE "\b(WR|IN|CR)[0-9]+-[0-9]+" --include=*.cs src tools tests --exclude-dir=bin --exclude-dir=obj | wc -l` prints 0 (the protected folder's comment was edited under D-88).
- No em or en dash in the diff, no added `SELECT` text in `tools` or `src`, no added `ExecuteTestSqlAsync` call, gitleaks clean on each commit.

## Self-Check

Self-Check: PASSED. The new test file, the changed harness, run log and debug note exist; the four task commits are in the branch; no probe file or runner settings file was left behind.
