---
phase: 15-legacy-discovery-mapping
created: 2026-12-11T17:10:00-06:00
updated: 2026-12-11T17:10:00-06:00
verified: 2026-12-11T17:10:00-06:00
status: passed
score: 4/4 must-haves verified
covered_files:
  - .planning/phases/15-legacy-discovery-mapping/15-01-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-01-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-02-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-02-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-03-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-03-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-04-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-04-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-05-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-05-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-06-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-06-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-07-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-07-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-08-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-08-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-09-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-09-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-10-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-10-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-11-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-11-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-12-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-12-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-13-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-13-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-14-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-14-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-15-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-15-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-16-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-16-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-17-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-17-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-18-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-18-SUMMARY.md
  - .planning/phases/15-legacy-discovery-mapping/15-19-PLAN.md
  - .planning/phases/15-legacy-discovery-mapping/15-19-SUMMARY.md
  - tests/Csps.LegacyFitCheck.Tests/LegacyMappingDocCoverageTests.cs
  - tests/Csps.LegacyFitCheck.Tests/LegacySchemaDocCoverageTests.cs
  - tools/scripts/Restore-LegacyReceipt.ps1
covered_digest: "v4:sha256:fb2a4cfd4e480aebcab599329d2b624377c84674c6238d079f6861d6ff8e65ce"
behavior_unverified: 0
overrides_applied: 0
---

# Phase 15: Legacy Discovery and Mapping: Verification Report

**Phase Goal:** The owner approves a complete, written map of how every legacy table and field fits the new schema, before any import code exists.
**Verified:** 2026-12-11T17:10:00-06:00 at HEAD 83a56042
**Status:** passed (with 4 documentation warnings, none blocking)
**Re-verification:** No, initial verification

## Goal Achievement

### Observable Truths (ROADMAP success criteria)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Read-only restore into a disposable `CSPS_` database behind a prefix guard; no `BetsLLC_*`, `CSPS_Dev` or live system touched; the `.bak` never leaves `_local/` | VERIFIED | `tools/scripts/Restore-LegacyReceipt.ps1` fixes both the instance (`(localdb)\MSSQLLocalDB`) and the target name `CSPS_Legacy_Restore` in the script, not as parameters (header lines 13 to 16). `-Status` and a read-only mark use `ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY` (line 137, D-20). `git ls-files` lists no `.bak` and no `_local` path; `git check-ignore -v _local` returns `.gitignore:2:_local/`. LEGACY-SCHEMA.md "How this record was made" records the SHA-256 prefix, the one restore, the write-evidence check (counts before equal counts after) and the read-only layers. I did not read `_local/` or touch any database, as ordered. |
| 2 | `LEGACY-SCHEMA.md` documents every table, column, type, key, relationship, row count, value shapes without real data, anomalies with counts, image storage and user accounts | VERIFIED | `.planning/LEGACY-SCHEMA.md` (577 lines) has sections Tables (17 tables, 988 rows), Columns (one subsection per table, all 17), Keys and links, Other objects, Value shapes (per table), People in records, User accounts, Anomalies, Image storage and What this record leaves out. Model coverage line: 0 unknown tables, 0 unknown columns, 0 missing columns. `LegacySchemaDocCoverageTests` passes (run below). |
| 3 | `LEGACY-MAPPING.md` maps every legacy field to the new model or "Not migrated: reason", proposes new columns and tables, revisits stressed rulings, and includes the MIG-09 Received by rule and the MIG-10 Paid by and attribution rules | VERIFIED | `.planning/LEGACY-MAPPING.md` (730 lines) has one three-column section per legacy table (all 17: AspNetRoleClaims to `__EFMigrationsHistory`), then Value rules, "Received by rule (MIG-09)", "Paid by and creator attribution (MIG-10)", Proposals P1 to P10, Open questions Q1 to Q17, "Rulings real data stresses" (11 rows) and the wording table. `LegacyMappingDocCoverageTests.EveryModeledColumnHasATargetOrAReasonInTheMap` passes: every column of the 17-table model has a target or a non-empty "Not migrated:" reason, no column is mapped twice, none is invented. |
| 4 | The owner approved `LEGACY-MAPPING.md`, and no ETL code was written before approval | VERIFIED | Approval: D-55 in `15-CONTEXT.md` (line 99) and the `## Approval` section of the map; 15-14-SUMMARY records the owner's "Yes" to "approve with every recommended option"; every open question and proposal shows a `Ruled:` line (27 lines) tied to D-20, D-21, D-29 and D-32 to D-54; D-56 and D-57 record the two later wording applications. No ETL: `tools/Csps.LegacyMigration` does not exist; `git diff --name-only ed15ee07 HEAD -- src web` is empty; `git diff --name-only ed15ee07 HEAD -- '*.csproj' '*.slnx' '*.props'` is empty (no new project). Everything under `tools/` changed since then is the read-only discovery tool (`tools/Csps.LegacyFitCheck/Discovery`, `Source`, `Findings`) and the two restore scripts. The discovery tool's own guard tests (read transaction never committed, write-evidence, tool-source rules) are part of the 540 passing tests the orchestrator reported. |

**Score:** 4/4 truths verified, 0 present-but-behavior-unverified.

### Requirements Coverage

| Requirement | Source plans | Status | Evidence |
|-------------|--------------|--------|----------|
| MIG-01 | 15-01, 15-02, 15-04, 15-05, 15-06, 15-08, 15-10, 15-12, 15-15, 15-16 | SATISFIED | Restore script guarded and read-only; LEGACY-SCHEMA.md complete (truths 1 and 2). |
| MIG-02 | 15-02, 15-03, 15-07, 15-09, 15-11, 15-13, 15-14, 15-17, 15-18, 15-19 | SATISFIED | LEGACY-MAPPING.md complete, owner approved (truths 3 and 4). |

All 19 plans declare a `requirements:` value, and each is MIG-01 or MIG-02. REQUIREMENTS.md maps exactly MIG-01 and MIG-02 to Phase 15 (traceability lines 502 and 503). No orphaned requirement. MIG-10 maps to Phase 16 and its text is aligned with D-33 and D-57 (REQUIREMENTS.md line 270), as are MIG-03 to MIG-06 and MIG-09 (D-38, applied in plan 15-14; confirmed by reading lines 263 to 269 and ROADMAP.md lines 1641 to 1654).

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Mapping and schema docs cover the whole discovery model (no database opened) | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*DocCoverageTests"` | `Test run summary: Passed! total: 2 failed: 0 succeeded: 2 skipped: 0` | PASS |
| Build, architecture and full tool tests | Orchestrator evidence at HEAD 83a56042: `-warnaserror` build 0 warnings and 0 errors; architecture tests 622/622; LegacyFitCheck tests 540 passed, 2 skipped, 0 failed. I did not re-run these. | taken from the orchestrator | Not independently re-run |

No database-backed test, restore script or sqlcmd was run by me.

### Anti-Patterns and Gaps

No blocker. The files changed in this phase are planning docs, a PowerShell script, a read-only tool and tests, so the stub scan does not apply. Four warnings, all stale wording inside LEGACY-MAPPING.md that the approval did not clean up. They do not change any ruling, because each point is settled in the Q and P sections and in 15-CONTEXT.md.

| # | Where | Warning |
|---|-------|---------|
| W1 | LEGACY-MAPPING.md line 127 (Discounts, "Open question: the created time of a discount") | Still reads as open. It is settled by Q3 and D-33: a discount takes its order's created time (the option the text recommends). Phase 16 builders should read D-33, not this paragraph. |
| W2 | Lines 139 and 160 (`ExpenseId`, `MoneyTransfersId` rows) | Say "proposal P6, not yet approved". P6 is approved (D-37, D-51). Line 160 also still maps `MoneyTransfers.LegacyId`, but D-51 says it is not needed because the 6 transfers are skipped (D-36). |
| W3 | Line 207 (OrderItems, "To confirm: the done flag") | Still asks the owner. Settled by Q12 and D-40 (the 2 items import, only the flag is lost). |
| W4 | Lines 441 to 452 and 455 (MIG-10 section and the Proposals intro) | The attribution table still points to "Q3" for created time and the Proposals intro still says "only after the owner approves them". Both are now answered by D-33 and D-46 to D-54. |

Suggested follow-up (a quick doc fix, owner call whether to do it before Phase 16 planning): replace the four passages with a pointer to the ruling.

### Bookkeeping not yet done (for the orchestrator, not a gap in the goal)

- `REQUIREMENTS.md` lines 261 and 262 still show MIG-01 and MIG-02 as `[ ]`, and the traceability rows (lines 502 and 503) say Pending.
- `ROADMAP.md` line 71 still shows Phase 15 as `[ ]`, and the phase header has no completed date.
- STATE.md and ROADMAP progress should be advanced when the phase closes.

### Human Verification Required

None. The only human gate for this phase, the owner's approval, is recorded (D-55). The open follow-up on the engine read-only flag being found off after some runs (D-24, D-26, D-27, review item 25) is an operational note that the map already lists as open. It does not block this phase because every run re-marked and re-checked the flag and the tool's own read-only layers held.

### Gaps Summary

No gaps. The phase goal is met: a complete map of all 17 legacy tables and every column exists, backed by a schema record and a passing coverage test, and the owner approved it (D-55) before any import code existed.

---

_Verified: 2026-12-11T17:10:00-06:00_
_Verifier: Claude (gsd-verifier)_
