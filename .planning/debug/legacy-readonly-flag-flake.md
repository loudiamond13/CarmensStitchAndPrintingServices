---
status: recorded-flake
created: 2026-12-16T17:28:30-06:00
updated: 2026-12-16T17:28:30-06:00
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
