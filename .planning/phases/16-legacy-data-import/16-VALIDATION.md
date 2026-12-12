---
phase: "16"
slug: "legacy-data-import"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-12T16:15:00-06:00"
updated: "2026-12-12T16:15:00-06:00"
---

# Phase 16: Validation Strategy

> Per-phase validation contract for feedback sampling during execution. Source: `16-RESEARCH.md` § Validation Architecture.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xunit.v3 4.0.1 on Microsoft.Testing.Platform; Shouldly 4.3.0; NSubstitute 6.2.0 |
| **Config file** | per-project `.csproj`; `global.json` selects MTP |
| **Quick run command** | `dotnet test --project <touched test project>` (for example `tests/Csps.LegacyMigration.Tests`) |
| **Full suite command** | `dotnet test --solution Csps.slnx` (run the preflight first) |
| **Estimated runtime** | quick ~30-90 s; full ~10 min |

LocalDB-backed tests set `CSPS_TEST_SQL=localdb` for that one process only. CI uses the SQL container. No test reads the real `.bak`; the fakes stand in.

---

## Sampling Rate

- **After every task commit:** the touched project's tests.
- **After every plan wave:** `dotnet test --solution Csps.slnx` after `C:\Work\dev-tools\preflight.ps1 -Ports 5180,5115,7028,5199`.
- **Before `/gsd-verify-work`:** full suite green, coverage thresholds met (Domain 100%, Application at least 95%), the D-31 P2 review recorded, the D-27 rehearsal pass recorded by the owner.
- **Max feedback latency:** 120 seconds for a per-task run.

---

## Per-Task Verification Map

Filled in by the planner per task. Requirement-level map:

| Requirement | Behavior | Test Type | Automated Command | File Exists | Status |
|-------------|----------|-----------|-------------------|-------------|--------|
| MIG-03 | `CompanyExpenses.LegacyId` nullable, filtered unique index | integration | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CompanyExpenseLegacyIdTests"` | ❌ W0 | ⬜ pending |
| MIG-03 | Script applies twice, no pending model changes, empty DB works | integration | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*MigrationScriptTests"` | ✅ | ⬜ pending |
| MIG-04 | Dry run writes nothing | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*DryRunTests"` | ❌ W0 | ⬜ pending |
| MIG-04 | Real run: `ORD-yyyy-L####`, counters unchanged | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ImportRunTests"` | ❌ W0 | ⬜ pending |
| MIG-04 | Second run changes nothing; full import refuses (D-34) | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RerunTests"` | ❌ W0 | ⬜ pending |
| MIG-04 | Interrupted run resumes (D-04, D-05) | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ResumeTests"` | ❌ W0 | ⬜ pending |
| MIG-04 | Rejected row stops the run, writes nothing (D-01, D-38) | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RejectedRowTests"` | ❌ W0 | ⬜ pending |
| MIG-04 | Guards: target, encryption (D-39), dry-run receipt (D-06), backup hash (D-07) | unit | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*MigrationTargetGuardTests" --filter-class "*DryRunReceiptTests" --filter-class "*BackupFingerprintTests"` | ❌ W0 | ⬜ pending |
| MIG-05 | Images listed, not migrated | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconciliationReportTests"` | ❌ W0 | ⬜ pending |
| MIG-06 | Users listed, no `AspNetUsers` row added | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ImportRunTests"` | ❌ W0 | ⬜ pending |
| MIG-07 | Counts, sums, per-order totals; planted difference blocks | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcilerTests"` | ❌ W0 | ⬜ pending |
| MIG-07 | Committed summary is counts-only | unit | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*SummaryPrivacyTests"` | ❌ W0 | ⬜ pending |
| MIG-08 | Rehearsal script only targets `CSPS_Rehearsal`, sqlcmd `-b` (D-37) | architecture | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests"` | ❌ W0 | ⬜ pending |
| MIG-09 | Every payment has Received by | domain + e2e | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderImportAttributionTests"` | ❌ W0 | ⬜ pending |
| MIG-10 | Paid by and creator attribution kept through the seam; D-36 updated time | domain + infra | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*RecordStampInterceptorTests"` | ✅ extend | ⬜ pending |
| SEC-08 (D-40) | Forged stamps on HTTP still use token and clock; server scope off; marker with scope off throws | server integration + architecture | `dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*AttributionTests"` | ✅ extend | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/Csps.LegacyMigration.Tests/` project with the fake legacy database, a migrated target per test class, and an interrupt hook seam.
- [ ] Shared library test project for the moved reader, matcher and mapping tests (IN-04 duplicate removed).
- [ ] Source-rules tests for the new tool and shared library (banned SQL tokens).
- [ ] `SolutionLayoutTests.ExpectedProjects` updated for the new projects.
- [ ] `AuditActionsTests` updated for the D-29 code.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Timed rehearsal on the real `.bak` (2 clean runs plus 1 interrupted) | MIG-08 | Real production data lives only on the owner's PC (`_local/`) | Owner runs `tools/scripts/Invoke-LegacyRehearsal.ps1` and pastes the counts-only result |
| Look-only dry run against the live database | D-22 | Needs the owner's host login and network | Owner runs the tool with `--dry-run` against live and pastes the counts-only result |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 120 s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
