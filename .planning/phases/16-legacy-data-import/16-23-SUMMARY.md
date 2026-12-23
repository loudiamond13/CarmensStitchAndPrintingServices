---
phase: 16-legacy-data-import
plan: 23
subsystem: legacy-tools
tags: [legacy, live-dry-run, owner-gate, mig-04, d-22, d-23, d-39]
created: "2026-12-23T00:57:33-06:00"
updated: "2026-12-23T00:57:33-06:00"
requires: ["16-22", "16-27"]
provides:
  - docs/operations/legacy-live-dry-run.md
  - .planning/phases/16-legacy-data-import/16-LIVE-DRY-RUN.md
  - tests/Csps.ArchitectureTests/LegacyLiveDryRunRecordTests.cs
affects: [Phase 17 cutover]
key-files:
  created:
    - docs/operations/legacy-live-dry-run.md
    - .planning/phases/16-legacy-data-import/16-LIVE-DRY-RUN.md
    - tests/Csps.ArchitectureTests/LegacyLiveDryRunRecordTests.cs
  modified:
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
key-decisions: []
---

# 16-23 summary: the owner's look-only live dry run

The owner ran the dry run against the live database from their own PC, after PR #49 merged (16 D-127). It passed: exit code 0, 91 orders and 189 company expenses would be imported, 0 skipped, no warnings. The counts match the rehearsal.

## Tasks

1. Owner's steps: `docs/operations/legacy-live-dry-run.md`, with its facts in `LegacyDocsTests` (merged in PR #49).
2. Owner gate: the owner ran it twice and pasted the output. The second, clean run is the one that counts.
3. Record: the test came first (RED, 7 of 8 failing on the missing record), then the record (GREEN).

## Checks

- `dotnet test --project tests/Csps.ArchitectureTests`: 817 passed, 0 failed, the 8 new cases included.
- `dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

## Deviations

- `16-CONTEXT.md` got no new ruling: the server certificate passes its check, so there is no `TrustServerCertificate=True` choice to record (16 D-39).
- The masked target lines were not pasted. The owner confirmed in words that they were the live ones.

## For Phase 17

- Use the same connection string, without `TrustServerCertificate=True`.
- The legacy restore was found writable before the second run and was made read-only again. Check it with `-Status` before the real import.
