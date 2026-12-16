---
phase: 16-legacy-data-import
plan: 06
subsystem: docs
tags: [shared-machine-rules, legacy-import, docs-test]
requires: []
provides:
  - "CSPS_Rehearsal named as an allowed CSPS_ database in the three rule files"
  - "Backup wording widened to the legacy discovery and import phases (15 to 17)"
  - "A docs fact that guards the new wording"
affects: [16-21, 16-22]
tech-stack:
  added: []
  patterns: []
key-files:
  created: []
  modified:
    - CLAUDE.md
    - .claude/CLAUDE.md
    - docs/development.md
    - .planning/PROJECT.md
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
key-decisions:
  - "Followed owner rulings 16 D-24 and D-41 as written; no new decision taken"
requirements-completed: [MIG-08]
status: complete
commits: 2
plan_head_before: e1e480c4fd00a25fbac8d1ce561d276f977c8a3d
plan_head_after: a1f39b1621e16b64b7101fcc8208a3ed221fd80c
actuals:
  tokens: 2500
  tasks: 2
  commits: 2
created: 2026-12-15T17:51:27-06:00
updated: 2026-12-15T17:51:27-06:00
---

# Phase 16 Plan 06: Shared-machine rules name the rehearsal database Summary

*Created: 2026-12-15T17:51:27-06:00 · Updated: 2026-12-15T17:51:27-06:00*

The binding rules now allow `CSPS_Rehearsal` and let the legacy backup be opened in phases 15 to 17, and a new docs fact fails if either wording goes back.

## What was done

- **Task 1 (RED, commit 566b11a0):** added `SharedMachineRulesNameTheRehearsalDatabaseAndTheImportPhases` to `LegacyDocsTests`. It failed at HEAD on the missing `CSPS_Rehearsal` (16 passed, 1 failed).
- **Task 2 (GREEN, commit a1f39b16):**
  - Added `CSPS_Rehearsal` after `CSPS_Legacy_Restore` in `CLAUDE.md`, `.claude/CLAUDE.md` and `docs/development.md`.
  - Replaced "legacy-discovery phase" with "legacy discovery and import phases (15 to 17)" in `CLAUDE.md` and `docs/development.md`.
  - Appended "; widened to phases 15 to 17 by 16 D-41" to the `.planning/PROJECT.md` Key Decision row. The Outcome column is unchanged.
  - Changed only the `Updated:` value on the top timestamp line of each file.
- The restore target is still only `CSPS_Legacy_Restore`, never `CSPS_Dev`. The cleanup pattern `^CSPS_Test_[0-9a-f-]{36}$` is unchanged and pinned by the fact.

## Verification

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"`: RED 1 failed of 17, then GREEN 17 of 17 passed.
- Full `Csps.ArchitectureTests` project: 626 passed, 0 failed, 0 skipped.
- Acceptance greps: "legacy-discovery phase" 0 in `CLAUDE.md` and `docs/development.md`; `CSPS_Rehearsal` 1 in each of the three rule files; "16 D-41" 1 in `PROJECT.md`.
- gitleaks on both staged changes: no leaks found.

## Deviations from Plan

None - plan executed exactly as written.

The `.planning/PROJECT.md` footer line ("Last updated ... after Phase 14 verification") was left alone. It narrates a phase transition and is not the top timestamp line.

## Known Stubs

None.

## Threat Flags

None. T-16-09 is mitigated: one name added, restore target and cleanup pattern unchanged and guarded by the fact. T-16-SC: no package added.

## Self-Check: PASSED

- FOUND: tests/Csps.ArchitectureTests/LegacyDocsTests.cs, CLAUDE.md, .claude/CLAUDE.md, docs/development.md, .planning/PROJECT.md
- FOUND commits: 566b11a0, a1f39b16
