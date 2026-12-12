---
phase: "15"
slug: "legacy-discovery-mapping"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: validated
nyquist_compliant: true
wave_0_complete: true
created: "2026-12-10T21:10:00-06:00"
updated: "2026-12-12T11:31:17-06:00"
---

# Phase 15: Validation Strategy

> Per-phase validation contract for feedback sampling during execution. Source: 15-RESEARCH.md "Validation Architecture".

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xunit.v3 on Microsoft.Testing.Platform, Shouldly |
| **Config file** | `global.json` (MTP runner), `tests/Directory.Build.props` |
| **Quick run command** | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*<ClassName>*"` (run preflight first) |
| **Doc lint command** | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests*"` |
| **Full suite command** | `dotnet test --project tests/Csps.LegacyFitCheck.Tests` and `dotnet test --project tests/Csps.ArchitectureTests` |
| **Estimated runtime** | ~120 seconds |

---

## Sampling Rate

- **After every task commit:** the class-filtered command for the file touched.
- **After every plan wave:** both full suites, after preflight.
- **Before `/gsd-verify-work 15`:** both suites green with zero warnings, doc lint green on both docs, owner approval recorded.
- **Max feedback latency:** 120 seconds

---

## Per-Task Verification Map

| Req / SC | Behavior | Test Type | Automated Command | File Exists | Status |
|----------|----------|-----------|-------------------|-------------|--------|
| MIG-01 / SC1 | Restore script sets READ_ONLY only on `[CSPS_Legacy_Restore]`, after RECOVERY | script text | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CutoverRunbookTests*"` (covers `Restore-LegacyReceipt.ps1`) | ✅ | ✅ green |
| MIG-01 / SC1 | Tool refuses every target but the restore (and the live copy for `review`) | unit | `--filter-class "*LegacySourceTests*"`, `"*LiveCopySourceTests*"` | ✅ | ✅ green |
| MIG-01 / SC1 | `schema` run leaves write evidence unchanged | integration | `--filter-class "*DiscoveryRunnerTests*"`, `"*WriteEvidenceTests*"`, `"*DiscoveryModelTests*"` | ✅ | ✅ green |
| MIG-01 / SC1 | Only fixed verbs accepted; anything else exits 64 | unit | `--filter-class "*ProgramTests*"` | ✅ | ✅ green |
| MIG-01 / SC2 | Catalog reads every table, column, type, nullability, PK, FK, index, procedure | integration | `--filter-class "*SchemaCatalogTests*"`, `"*ConstraintCatalogTests*"` | ✅ | ✅ green |
| MIG-01 / SC2 | Column profile counts shapes without materializing values | integration | `--filter-class "*ColumnProfileTests*"` | ✅ | ✅ green |
| MIG-01 / SC2 | Credential columns never projected | source scan | `--filter-class "*LegacyModelTests*"`, `"*DiscoveryModelTests*"` | ✅ | ✅ green |
| MIG-01 / SC2 | Schema facts hold no read value | integration | `--filter-class "*SchemaCatalogTests*"` (renderer lines), `"*DiscoveryRunnerTests*"` (sentinel never in output). No separate `SchemaFactsRendererTests` file. | ✅ | ✅ green |
| MIG-01 / SC2 | LEGACY-SCHEMA.md complete and private-data free | doc lint | `--filter-class "*LegacyDocsTests*"` (ArchitectureTests), `"*LegacySchemaDocCoverageTests*"` | ✅ | ✅ green |
| MIG-02 / SC3 | Every legacy column mapped or "Not migrated:"; MIG-09/MIG-10 rules; pseudonyms only | doc lint | `LegacyDocsTests`, `"*LegacyMappingDocCoverageTests*"` | ✅ | ✅ green |
| MIG-02 / SC3 | `LegacyColumnMap` covers all 17 tables | unit | `--filter-class "*ColumnInventoryTests*"` | ✅ | ✅ green |
| D-07, D-08 | People proposal | unit | `--filter-class "*PeopleProposalTests*"`, `"*PeopleMatchingTests*"` | ✅ | ✅ green |
| D-04 | Unfinished-order list | unit | `--filter-class "*UnfinishedOrdersTests*"` | ✅ | ✅ green |
| D-13 | Balance preview via `StaffMoneySums.Balance()` | unit | `--filter-class "*BalancePreviewTests*"` | ✅ | ✅ green |
| D-01 | `ORD-{Manila year}-L{OrderId D4}` | unit | `--filter-class "*DraftMappingTests*"` | ✅ | ✅ green |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [x] `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyDatabase.cs`: all 17 tables, one FK, one procedure, sentinel values.
- [x] A fake live copy: migrated `CSPS_Test_<guid>` with two staff, one payment, one company expense.
- [x] New test files: `SchemaCatalogTests`, `ColumnProfileTests`, (renderer tests folded into `SchemaCatalogTests` and `DiscoveryRunnerTests`), `DiscoveryRunnerTests`, `LiveCopySourceTests`, `PeopleProposalTests`, `UnfinishedOrdersTests`, `BalancePreviewTests`.
- [x] `tests/Csps.ArchitectureTests/LegacyDocsTests.cs`.
- [x] No framework install needed.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| No ETL before approval | SC4 | Process gate (checked in 15-VERIFICATION truth 4) | `git diff --name-only main...HEAD` shows no `tools/Csps.LegacyMigration`, no `Migrations/`, no change to `RecordStampInterceptor.cs`, `OrderImportSnapshot.cs`, `MoneyTransfer.cs`, `CompanyExpense.cs` before the approval ruling |
| Owner approval recorded | SC4 | Human gate (D-55 recorded) | LEGACY-MAPPING.md "Approval" section dated, and a ruling in 15-CONTEXT |
| Live copy dropped after review | D-13 | Runtime state | `Restore-BackupDrill.ps1 -Drop` reports nothing to drop |

---

## Validation Sign-Off

- [x] All tasks have `<automated>` verify or Wave 0 dependencies
- [x] Sampling continuity: no 3 consecutive tasks without automated verify
- [x] Wave 0 covers all MISSING references
- [x] No watch-mode flags
- [ ] Feedback latency < 120s (full LegacyFitCheck suite takes ~135 s; class-filtered runs stay under it)
- [x] `nyquist_compliant: true` set in frontmatter

**Approval:** validated 2026-12-12 by /gsd-validate-phase 15 (re-run after the IN-01 to IN-06 fixes). Evidence: LegacyFitCheck.Tests 613 total, 611 passed, 0 failed, 2 skipped (symbolic-link cases this account cannot create); ArchitectureTests 625 passed, 0 failed.

## Validation Audit 2026-12-12

| Metric | Count |
|---|---|
| Gaps found | 0 |
| Resolved | 0 |
| Escalated | 0 |
