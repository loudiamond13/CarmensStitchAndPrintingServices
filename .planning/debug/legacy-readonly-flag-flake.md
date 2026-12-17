---
status: recorded-flake
created: 2026-12-16T17:28:30-06:00
updated: 2026-12-16T21:25:00-06:00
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
