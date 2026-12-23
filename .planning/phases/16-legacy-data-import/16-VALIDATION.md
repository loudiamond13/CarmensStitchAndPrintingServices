---
phase: "16"
slug: "legacy-data-import"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: validated
nyquist_compliant: true
wave_0_complete: true
created: "2026-12-12T16:15:00-06:00"
updated: "2026-12-23T10:18:54-06:00"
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

Requirement-level map (test class names as the plans define them):

| Requirement | Behavior | Test Type | Automated Command | Plan | Status |
|-------------|----------|-----------|-------------------|------|--------|
| MIG-03 | `CompanyExpenses.LegacyId` nullable, filtered unique index; script applies twice | integration | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CompanyExpenseLegacyIdTests" --filter-class "*MigrationScriptTests"` | 16-01 | ✅ green |
| MIG-04 | Shared legacy library: one source guard, one read-only base, one raw-SQL Theory, source rules over both tool folders (D-33, D-35) | architecture + unit | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*ToolSourceRulesTests"` and `dotnet test --project tests/Csps.Legacy.Shared.Tests` | 16-03, 16-04, 16-05 | ✅ green |
| MIG-04 | Tool skeleton: bad usage exits 64; the tool's source rules hold before any import code (D-31, D-33) | unit + architecture | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ProgramTests" --filter-class "*MigrationToolSourceRulesTests"` | 16-13 | ✅ green |
| MIG-04 | Dry run writes nothing; real run lands `ORD-yyyy-L####` with counters unchanged | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*EndToEndTests"` | 16-14 | ✅ green |
| MIG-04 | Rejected row stops the run (D-01, D-38); totals compare (15 D-06); resume (D-04, D-05); second full import refused (D-34) | tool e2e + unit | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RunGuardsTests" --filter-class "*ImportPlanTests"` | 16-15 | ✅ green |
| MIG-04 | Backup hash (D-07), read-only restore (P10), dry-run receipt (D-06) | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*BackupGuardTests" --filter-class "*DryRunReceiptTests"` | 16-17 | ✅ green |
| MIG-04 | Target guard (D-21), live route and encryption (D-19, D-39), pending migrations (D-22) | unit + tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*TargetGuardTests" --filter-class "*ProgramTests"` | 16-19 | ✅ green |
| MIG-04 | One summary audit entry per writing run (D-29, D-30) | domain + tool e2e | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*AuditActionsTests"` and `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RunAuditEntryTests"` | 16-20 | ✅ green |
| MIG-05 | Images listed with their legacy order, not migrated | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReportTests"` | 16-18 | ✅ green |
| MIG-06 | People resolve to staff or the holder; no account created | unit | `dotnet test --project tests/Csps.Legacy.Shared.Tests` | 16-09 | ✅ green |
| MIG-07 | Counts, sums, per-order totals, attribution; planted difference blocks; independent of the import | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcilerTests" --filter-class "*ReconcilerIndependenceTests"` | 16-16 | ✅ green |
| MIG-07 | Private report and counts-only committed summary with the privacy self-check | tool e2e | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReportTests"` | 16-18 | ✅ green |
| MIG-07, MIG-09, MIG-10 | Every order row, payment note, discount and company expense is compared with the old data, row by row | tool e2e + unit | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileOrderRowTests" --filter-class "*ReconcileTextTests" --filter-class "*ReconcileCompanyExpenseTests"` | 16-26, 16-37, 16-38 | ✅ green |
| MIG-08 | Rehearsal reset guarded to `CSPS_Rehearsal`; script targets and sqlcmd line (D-37) | tool e2e + architecture | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RehearsalDatabaseTests"` and `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests"` | 16-21 | ✅ green |
| MIG-09 | Every payment has Received by; mapping rules | domain + unit | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderImportAttributionTests"` and `dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyImportMappingTests"` | 16-08, 16-11 | ✅ green |
| MIG-10 | Paid by and creator attribution kept through the seam; D-36 updated time | domain + infra | `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*RecordStampInterceptorTests"` and `dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyAttributionTests"` | 16-07, 16-11 | ✅ green |
| SEC-08 (D-40) | Forged stamps on HTTP still use token and clock; server scope off; marker with scope off throws | server integration + architecture | `dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*AttributionTests"` and `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*ImportStampSeamTests"` | 16-07 | ✅ green |

Per-task map (every task's `<automated>` line, copied from the plans; LocalDB-backed commands carry `CSPS_TEST_SQL=localdb` for that one process):

| Task | Wave | Requirements | Type | Task name | Automated command | Status |
|------|------|--------------|------|-----------|-------------------|--------|
| 16-01-01 | 1 | MIG-03, MIG-10 | tracer | Tracer: one imported company expense lands with its legacy id, and a duplicate legacy id is refused | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CompanyExpenseLegacyIdTests" --filter-class "*MigrationScriptTests"` | ✅ green |
| 16-01-02 | 1 | MIG-03, MIG-10 | auto | The import factory's rules: what P4 relaxes, what stays, and how the stamp is carried | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*CompanyExpenseImportTests" --filter-class "*CompanyExpenseTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-02-01 | 1 | MIG-04, MIG-10 | tracer | Tracer: an audit entry about a legacy order keeps its number end to end | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderNumberTests" && dotnet test --project tests/Csps.Application.UnitTests --filter-class "*AuditChangeLinesTests"` | ✅ green |
| 16-02-02 | 1 | MIG-04, MIG-10 | auto | One helper names the recorder, the changer and the audit actor, and the holder reads "Legacy import" | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*LegacyImportLabelTests" && dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*LegacyHolderTests"` | ✅ green |
| 16-02-03 | 1 | MIG-04, MIG-10 | auto | The order, company expense and audit readers use the helper for attribution only | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*LegacyImportLabelTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*LegacyHolderHiddenTests" --filter-class "*OrderAttributionTests" --filter-class "*CompanyExpenseAttributionTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-03-01 | 1 | MIG-04 | tracer | Tracer: the shared library exists, the fit-check reads through it, and both source checks share one guard | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*SolutionLayoutTests" && dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*LegacySourceTests" --filter-class "*LiveCopySourceTests"` | ✅ green |
| 16-03-02 | 1 | MIG-04 | auto | The source rules scan the shared library too, only the shared guard is exempt, and the redundant runner test goes | `dotnet build Csps.slnx -warnaserror && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` | ✅ green |
| 16-04-01 | 2 | MIG-04 | tracer | Tracer: the narrow context, its model and the catalog views read through the shared library behind one read-only base | `dotnet build Csps.slnx -warnaserror && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*ReadOnlyGuardTests" --filter-class "*LegacyModelTests"` | ✅ green |
| 16-04-02 | 2 | MIG-04 | auto | The discovery context and the full model move behind the same base | `dotnet build Csps.slnx -warnaserror && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` | ✅ green |
| 16-05-01 | 3 | MIG-04 | tracer | Tracer: the kit and the shared test project exist, and the moved tests pass from their new home | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*SolutionLayoutTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` | ✅ green |
| 16-05-02 | 3 | MIG-04 | auto | One raw-SQL refusal Theory over both contexts, and the allowed list shrinks to 3 | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*ToolSourceRulesTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-06-01 | 1 | MIG-08 | auto | A docs fact pins the widened backup wording and the rehearsal database name | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"` | ✅ green |
| 16-06-02 | 1 | MIG-08 | auto | Change the four docs to the ruled wording | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"` | ✅ green |
| 16-07-01 | 2 | MIG-10 | tracer | Tracer: the stamp keeps an imported record's values only with an active scope, and refuses it otherwise | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*RecordStampInterceptorTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-07-02 | 2 | MIG-10 | auto | Prove the server can never activate the seam | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LayerTests" --filter-class "*ImportStampSeamTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*ImportStampScopeTests"` | ✅ green |
| 16-07-03 | 2 | MIG-10 | auto | Forged import members in a request body are ignored, and SEC-08 carries the D-40 amendment | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*CompanyExpenseAttributionTests" --filter-class "*OrderAttributionTests" --filter-class "*MoneyTransferAttributionTests"` | ✅ green |
| 16-08-01 | 2 | MIG-09, MIG-10 | tracer | Tracer: one imported order with one item and one payment carries its legacy stamps through Order.Import | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderImportAttributionTests" --filter-class "*OrderImportTests"` | ✅ green |
| 16-08-02 | 2 | MIG-09, MIG-10 | auto | Every child kind carries its stamp, and the checks refuse mismatched lists | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*OrderImportAttributionTests" --filter-class "*OrderImportTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-09-01 | 4 | MIG-06 | tracer | Tracer: the approved matcher and the legacy readers run from the shared library with unchanged fit-check results | `dotnet build Csps.slnx -warnaserror && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` | ✅ green |
| 16-09-02 | 4 | MIG-06 | auto | LegacyPeople resolves any legacy name to a staff id or the holder, by the approved rules | `dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyPeopleTests"` | ✅ green |
| 16-09-03 | 4 | MIG-06 | auto | IN-05: foreign keys pair through sys.foreign_key_columns | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*ConstraintCatalogTests" --filter-class "*ToolSourceRulesTests"` | ✅ green |
| 16-10-01 | 3 | MIG-04, MIG-10 | tracer | Tracer: a batch of two legacy company expenses lands with its stamps, and a re-run saves nothing new | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*ImportCompanyExpensesTests"` | ✅ green |
| 16-10-02 | 3 | MIG-04, MIG-10 | auto | The handler's refusal and rollback rules, at unit level | `dotnet test --project tests/Csps.Application.UnitTests --filter-class "*ImportCompanyExpensesHandlerTests"` | ✅ green |
| 16-10-03 | 3 | MIG-04, MIG-10 | auto | MoneyTransfer.Import (P4): sides must differ, balance and active checks skipped, stamp carried | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*MoneyTransferImportTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-11-01 | 5 | MIG-04, MIG-06, MIG-09, MIG-10 | tracer | Tracer: one legacy order with one item and one payment maps to a snapshot the domain accepts | `dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyImportMappingTests"` | ✅ green |
| 16-11-02 | 5 | MIG-04, MIG-06, MIG-09, MIG-10 | auto | Who and when: attribution, the D-36 rule, ties and the status history row | `dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyAttributionTests" --filter-class "*LegacyImportMappingTests"` | ✅ green |
| 16-11-03 | 5 | MIG-04, MIG-06, MIG-09, MIG-10 | auto | Values, note lines, discounts, expenses, company expenses and every rejection class | `dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyValuesTests" --filter-class "*NoteLinesTests" --filter-class "*LegacyImportMappingTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-12-01 | 4 | MIG-10 | auto | Write the P2 review with threat rows, evidence and findings | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*RecordStampInterceptorTests" && dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LayerTests" --filter-class "*ImportStampSeamTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*ImportStampScopeTests" --filter-class "*AttributionTests" && grep -c "T-16-1[0-4]\\|T-16-19" .planning/phases/16-legacy-data-import/16-P2-SECURITY-REVIEW.md` | ✅ green |
| 16-12-02 | 4 | MIG-10 | checkpoint human-verify | Owner reviews P2 (16 D-31, D-32) | `grep -c "Outcome" .planning/phases/16-legacy-data-import/16-P2-SECURITY-REVIEW.md` | ✅ green |
| 16-12-03 | 4 | MIG-10 | auto | Record the owner's outcome as a dated ruling | `grep -c "Passed by the owner\\|Fixes requested" .planning/phases/16-legacy-data-import/16-P2-SECURITY-REVIEW.md` | ✅ green |
| 16-13-01 | 5 | MIG-04 | tracer | Tracer: the tool runs through its seam, answers bad usage with exit 64, and the harness drives it over a fake restore and a migrated target | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*SolutionLayoutTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ProgramTests"` | ✅ green |
| 16-13-02 | 5 | MIG-04 | auto | The tool's own source rules, in force before any import code exists | `dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*MigrationToolSourceRulesTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-14-01 | 6 | MIG-04 | tracer | Tracer: dry-run writes nothing, and import lands one legacy order with its stamps | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*EndToEndTests"` | ✅ green |
| 16-14-02 | 6 | MIG-04 | auto | One company expense lands in batches of 50, and Garments is handled (P7) | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*EndToEndTests"` | ✅ green |
| 16-14-03 | 6 | MIG-04 | auto | Counts-only run log, a second run that changes nothing, and the dry-run option | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-15-01 | 7 | MIG-04, MIG-06, MIG-09, MIG-10 | tracer | Tracer: one bad row stops the real run and nothing is written | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RunGuardsTests" --filter-class "*EndToEndTests"` | ✅ green |
| 16-15-02 | 7 | MIG-04, MIG-06, MIG-09, MIG-10 | auto | Totals compare, deleted orders, transfers and the transformed list | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ImportPlanTests"` | ✅ green |
| 16-15-03 | 7 | MIG-04, MIG-06, MIG-09, MIG-10 | auto | Resume after interruption, staff-order listing and the second-import refusal | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-16-01 | 7 | MIG-07, MIG-09, MIG-10 | tracer | Tracer: after an import, the reconciler reads both sides fresh and passes on matching counts | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcilerTests"` | ✅ green |
| 16-16-02 | 7 | MIG-07, MIG-09, MIG-10 | auto | Sums, per-order figures, attribution coverage and the explained classes | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcilerTests"` | ✅ green |
| 16-16-03 | 7 | MIG-07, MIG-09, MIG-10 | auto | Prove the reconciler is independent of the import and cannot write | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-17-01 | 8 | MIG-04 | tracer | Tracer: a run with a backup that is not the verified file is refused end to end | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*BackupGuardTests" --filter-class "*EndToEndTests"` | ✅ green |
| 16-17-02 | 8 | MIG-04 | auto | Read-only restore and the fresh dry-run receipt | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests` | ✅ green |
| 16-17-03 | 8 | MIG-04 | auto | Privacy of the receipt and refusal lines | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*DryRunReceiptTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-18-01 | 8 | MIG-05, MIG-06, MIG-07 | tracer | Tracer: reconcile writes the counts-only committed summary end to end | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReportTests"` | ✅ green |
| 16-18-02 | 8 | MIG-05, MIG-06, MIG-07 | auto | The private report with every section, images, users and money on hand | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReportTests" --filter-class "*ReconcilerIndependenceTests"` | ✅ green |
| 16-18-03 | 8 | MIG-05, MIG-06, MIG-07 | auto | The privacy self-check guards the committed summary | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*FindingsTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-19-01 | 9 | MIG-04, MIG-07 | tracer | Tracer: every verb resolves its target through the guard, and reconcile runs end to end | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*TargetGuardTests" --filter-class "*ReportTests"` | ✅ green |
| 16-19-02 | 9 | MIG-04, MIG-07 | auto | The live route: hidden prompt, typed-back name and required encryption | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*TargetGuardTests" --filter-class "*ProgramTests"` | ✅ green |
| 16-19-03 | 9 | MIG-04, MIG-07 | auto | The receipt names the exact target database, and the target schema must be current | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-20-01 | 9 | MIG-04 | tracer | Tracer: a real run writes one counts-only audit entry as Legacy import | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*AuditActionsTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RunAuditEntryTests"` | ✅ green |
| 16-20-02 | 9 | MIG-04 | auto | Add the "Legacy data imported" label to the audit log screen (16 D-44) | `npm --prefix web run lint && npm --prefix web run typecheck && npm --prefix web run test -- --run auditCopy` | ✅ green |
| 16-21-01 | 10 | MIG-08 | tracer | Tracer: rehearsal-reset drops and creates the empty rehearsal database through EF and checks its level | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RehearsalDatabaseTests"` | ✅ green |
| 16-21-02 | 10 | MIG-08 | auto | The rehearsal script and its source rules | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests"` | ✅ green |
| 16-21-03 | 10 | MIG-08 | auto | The owner's rehearsal steps in plain English | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-22-01 | 11 | MIG-04, MIG-05, MIG-06, MIG-07, MIG-08, MIG-09, MIG-10 | checkpoint human-action | Owner runs the three rehearsals (16 D-26, D-27) | `test -f tools/scripts/Invoke-LegacyRehearsal.ps1 && echo ready` | ✅ green |
| 16-22-02 | 11 | MIG-04, MIG-05, MIG-06, MIG-07, MIG-08, MIG-09, MIG-10 | checkpoint human-verify | Owner reads the private report and signs it off (16 D-13, D-28) | `grep -c "Result: pass" .planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md` | ✅ green |
| 16-22-03 | 11 | MIG-04, MIG-05, MIG-06, MIG-07, MIG-08, MIG-09, MIG-10 | auto | Record the runs and the sign-off | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyRehearsalRecordTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-23-01 | 12 | MIG-04 | auto | The owner's steps for the look-only live dry run, with the IP checklist | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"` | ✅ green |
| 16-23-02 | 12 | MIG-04 | checkpoint human-action | Owner runs the look-only live dry run (16 D-22, D-23, D-39) | `test -f docs/operations/legacy-live-dry-run.md && echo ready` | ✅ green |
| 16-23-03 | 12 | MIG-04 | auto | Record the live dry run and any choice it needed | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyLiveDryRunRecordTests" && dotnet build Csps.slnx -warnaserror` | ✅ green |
| 16-24-01 | 6 | SEC-08, MIG-04, MIG-10 | tracer | Tracer: a bad import stamp stops an order import with one plain 400, from the domain rule through the handler to the real host | `dotnet test --project tests/Csps.Domain.UnitTests && dotnet test --project tests/Csps.Application.UnitTests --filter-class "*ImportOrderHandlerTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*ImportOrderEndToEndTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests -c Release --filter-class "*ImportOrderEndToEndTests"` | ✅ green |
| 16-24-02 | 6 | SEC-08, MIG-04, MIG-10 | auto | The expense batch checks every id up front and reports every bad row with its legacy id; a failed save leaves nothing tracked | `dotnet test --project tests/Csps.Application.UnitTests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*ImportCompanyExpensesTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CspsUnitOfWorkTests"` | ✅ green |
| 16-25-01 | 7 | SEC-08, MIG-04, MIG-10 | auto | Seam proofs for the order graph and the transfer, the save-once rule, and the doc and assertion tidy-ups | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*OrderImportStampTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*ImportSavesOnceTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*RecordStampInterceptorTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*AttributionTests" && dotnet test --project tests/Csps.Domain.UnitTests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests --filter-class "*LegacyAttributionTests"` | ✅ green |
| 16-25-02 | 7 | SEC-08, MIG-04, MIG-10 | auto | "Legacy import" for transfer Recorded by and expense search, and seam guards that fail on a planted violation | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*LegacyImportLabelTests" && dotnet test --project tests/Csps.ArchitectureTests && dotnet test --project tests/Csps.ArchitectureTests -c Release` | ✅ green |
| 16-26-01 | 9 | MIG-06, MIG-07, MIG-10 | tracer | Tracer: a company expense whose stored date, category or amount differs from its legacy row fails the reconcile end to end, and a malformed legacy-style order number counts as extra | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileCompanyExpenseTests" --filter-class "*ReconcilerTests" --filter-class "*RowComparisonTests" --filter-class "*ReportTests" --filter-class "*ReconcilerIndependenceTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-26-02 | 9 | MIG-06, MIG-07, MIG-10 | auto | Changed text blocks the reconcile, removed payments must appear as note lines, the committed summary skips digit-only values, and read values prove they reach the privacy check | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileTextTests" --filter-class "*ReconcileReadValuesTests" --filter-class "*ReconcileCompanyExpenseTests" --filter-class "*ReconcilerTests" --filter-class "*RowComparisonTests" --filter-class "*ReportTests" --filter-class "*ReconcilerIndependenceTests" --filter-class "*MigrationToolSourceRulesTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*FindingsTests"` | ✅ green |
| 16-26-03 | 9 | MIG-06, MIG-07, MIG-10 | auto | The independence guard bans the shared mapping and people code, the reconciler matches people itself, the private folder is anchored to the repository, exit 2 wins, comments are tidy | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcilerIndependenceTests" --filter-class "*ReconcileStaffMatchTests" --filter-class "*ReportFolderTests" --filter-class "*ReconcileReadValuesTests" --filter-class "*ReconcileTextTests" --filter-class "*ReconcileCompanyExpenseTests" --filter-class "*ReconcilerTests" --filter-class "*RowComparisonTests" --filter-class "*ReportTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-26-04 | 9 | MIG-06, MIG-07, MIG-10 | auto | The import and the reconciler agree on the used order type and on the statuses whose category is dropped (16 D-69) | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileAgreementTests" --filter-class "*ImportPlanTests" --filter-class "*ReconcilerTests" --filter-class "*RowComparisonTests" --filter-class "*ReconcilerIndependenceTests" --filter-class "*RunGuardsTests" --filter-class "*EndToEndTests" --filter-class "*ImporterTests" --filter-class "*MigrationToolSourceRulesTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` | ✅ green |
| 16-27-01 | 10 | MIG-04, MIG-07 | tracer | Tracer: a real run saves its audit entry in the same transaction as its last batch, through a public unit-of-work setup step, and the tool has no Infrastructure grant | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RunAuditEntryTests" --filter-class "*ImporterTests" --filter-class "*EndToEndTests" --filter-class "*MigrationToolSourceRulesTests" && dotnet test --project tests/Csps.ArchitectureTests --filter-class "*InfrastructureInternalsTests" && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CspsUnitOfWorkTests"` | ✅ green |
| 16-27-02 | 10 | MIG-04, MIG-07 | auto | Before the first write the run reads again and writes what it read, and the harness shows every read-only retry | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*FreshReadTests" --filter-class "*FirstWriteGuardTests" --filter-class "*DryRunReceiptTests" --filter-class "*RunGuardsTests" --filter-class "*PeopleGateTests" --filter-class "*RunAuditEntryTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-27-03 | 10 | MIG-04, MIG-07 | auto | Target guard, prompt and guard fixes: no attach file or failover partner, migrations checked both ways, Ctrl+C on the first press, a fail-closed verb flag, a held receipt, reconcile advice | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*TargetGuardTests" --filter-class "*ProgramTests" --filter-class "*FirstWriteGuardTests" --filter-class "*RunGuardsTests" --filter-class "*DryRunReceiptTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-27-04 | 10 | MIG-04, MIG-07 | auto | The reconciler compares the staff names in note lines, a _local link is refused with a clear line, the junction test has a time limit, and the last review ids go | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileTextTests" --filter-class "*ReconcileStaffMatchTests" --filter-class "*ReconcilerIndependenceTests" --filter-class "*ReportFolderTests" --filter-class "*ReportTests" --filter-class "*TargetGuardTests" --filter-class "*ReconcilerTests" --filter-class "*RowComparisonTests" --filter-class "*ImportPlanTests" --filter-class "*ImporterTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-28-01 | 11 | MIG-04 | tracer | Tracer: every read-only loss the harness sees is shown with its time, test name and three views, and the diagnostic matches those lines with the LocalDB error log | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReadOnlyFlagTests" --filter-class "*FirstWriteGuardTests"` | ✅ green |
| 16-28-02 | 11 | MIG-04 | auto | The cause fix: the tool sees the restore the way production does, every switch is confirmed before the tool reads, a loss fails the test that saw it, and every direct run goes through the harness | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReadOnlyFlagTests" --filter-class "*FirstWriteGuardTests" --filter-class "*FreshReadTests" --filter-class "*BackupGuardTests" --filter-class "*EndToEndTests" --filter-class "*ProgramTests" --filter-class "*DryRunReceiptTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-28-03 | 11 | MIG-04 | auto | The fresh read happens inside the first-write check, the final entry check is tested and speaks the approved sentence, and the closing entry counts as recorded only after the commit | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*FreshReadTests" --filter-class "*RunAuditEntryTests" --filter-class "*ImporterTests" --filter-class "*FirstWriteGuardTests" --filter-class "*EndToEndTests" --filter-class "*MigrationToolSourceRulesTests" --filter-class "*ReadOnlyFlagTests" && dotnet test --project tests/Csps.ArchitectureTests --filter-class "*InfrastructureInternalsTests"` | ✅ green |
| 16-28-04 | 11 | MIG-04 | auto | The receipt test no longer trips on 1700, the last review ids go, and the suite is shown fully green three times in a row | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*DryRunReceiptTests" --filter-class "*ReadOnlyFlagTests" && dotnet test --project tests/Csps.ArchitectureTests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*OrderImportStampTests"` | ✅ green |
| 16-29-01 | 12 | MIG-08 | auto | The guard allows CSPS_Rehearsal on this machine and nothing else changes | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*BootstrapManagerTests"` | ✅ green |
| 16-29-02 | 12 | MIG-08 | auto | The rehearsal steps lose the known-stop paragraph | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"` | ✅ green |
| 16-29-03 | 12 | MIG-08 | auto | The reset checks its own server and name, prints its own cancel sentence, and its denied-name facts cannot reach a real database | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RehearsalDatabaseTests" --filter-class "*ProgramTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-29-04 | 12 | MIG-08 | auto | The Manager values travel in the child's environment, the script waits for Enter, records the commit and checks its native calls | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*BootstrapManagerTests" && dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests" --filter-class "*ZapWorkflowTests"` | ✅ green |
| 16-29-05 | 12 | MIG-08 | auto | The steps and the bootstrap runbook are corrected, and the doc facts check every sentence they quote | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests" --filter-class "*CutoverRunbookTests" --filter-class "*RehearsalScriptTests"` | ✅ green |
| 16-29-06 | 12 | MIG-08 | auto | The legacy restore has AUTO_CLOSE off before it is marked read-only (16 D-97) | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests"` | ✅ green |
| 16-30-01 | 13 | MIG-04 | tracer | Tracer: a stop-limit run that skips an order before its closing order saves an entry that counts every order it saved, and a skipped closing order ends the run with the one approved sentence | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RunAuditEntryTests" --filter-class "*ImporterTests" --filter-class "*EndToEndTests" --filter-class "*FreshReadTests" --filter-class "*RunGuardsTests" --filter-class "*MigrationToolSourceRulesTests"` | ✅ green |
| 16-30-02 | 13 | MIG-04 | auto | The repeated switch has a fact, the failure line carries the repeats, the agreeing reads are a gap apart, the direct-run confirm and loss check are covered, and a second error cannot hide the diagnostic line | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReadOnlyFlagTests" --filter-class "*FirstWriteGuardTests" --filter-class "*FreshReadTests" --filter-class "*BackupGuardTests" --filter-class "*EndToEndTests" --filter-class "*ProgramTests" --filter-class "*DryRunReceiptTests" --filter-class "*RehearsalDatabaseTests"` | ✅ green |
| 16-30-03 | 13 | MIG-04 | auto | The source rule cannot be walked around, and the amount checks look for the amounts a run really holds | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReadOnlyFlagTests" --filter-class "*DryRunReceiptTests" --filter-class "*EndToEndTests"` | ✅ green |
| 16-30-04 | 13 | MIG-04 | auto | The last review ids go from comments, and one full run of the import tool's tests plus the architecture tests is shown green | `dotnet test --project tests/Csps.ArchitectureTests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*ImportSavesOnceTests"` | ✅ green |
| 16-31-01 | 14 | MIG-08 | tracer | The reset facts run the same on Windows and on the Linux CI, and the reset refuses an attached file or a failover partner | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*RehearsalDatabaseTests" --filter-class "*MigrationToolSourceRulesTests" && dotnet test --project tests/Csps.ArchitectureTests --filter-class "*PortableTestAddressTests"` | ✅ green |
| 16-31-02 | 14 | MIG-08 | auto | The restore reads auto close first and never touches it on a read-only restore, git status takes no lock, and nothing changes before the prompt | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RehearsalScriptTests" --filter-class "*CutoverRunbookTests"` | ✅ green |
| 16-31-03 | 14 | MIG-08 | auto | The runbooks say what the code does, the doc fact reads only the script's code, and the guard summary holds no review id | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests" --filter-class "*RehearsalScriptTests" && dotnet build src/Csps.Infrastructure -tl:off -warnaserror` | ✅ green |
| 16-32-01 | 15 | MIG-04 | tracer | The legacy projects run in their own job, and gate result needs both jobs on a full run | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CiWorkflowTests" && dotnet build tests/Csps.LegacyFitCheck.Tests --no-restore -tl:off && dotnet build tests/Csps.Legacy.Shared.Tests --no-restore -tl:off && dotnet build tests/Csps.LegacyMigration.Tests --no-restore -tl:off && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Legacy.Shared.Tests --no-build` | ✅ green |
| 16-32-02 | 15 | MIG-04 | auto | A push to main skips the heavy suite only when both jobs passed on the pull request, and the merge gate case is pinned | `npm --prefix web run test -- --run scripts/ci-classify.test.ts scripts/merge-gate.test.ts && npm --prefix web run lint && npm --prefix web run typecheck && npm --prefix web run format:check && dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CiWorkflowTests"` | ✅ green |
| 16-32-03 | 15 | MIG-04 | auto | The CI guides describe the legacy job, the gate result rule and the real limits, and doc facts keep them true | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CiWorkflowTests" --filter-class "*RepoRulesTests" --filter-class "*LegacyDocsTests"` | ✅ green |
| 16-33-01 | 16 | MIG-04 | auto | Match legacy tests to the green gate (full) by check suite | `npm --prefix web run test -- --run scripts/ci-classify.test.ts scripts/merge-gate.test.ts` | ✅ green |
| 16-33-02 | 16 | MIG-04 | auto | Facts that forbid the legacy bypass edits and pin the result case block | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CiWorkflowTests"` | ✅ green |
| 16-34 | 19 | MIG-04 | auto | Import tool test gaps and the test kit change | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests` | ✅ green |
| 16-35 | 19 | MIG-04 | auto | Script facts, Manager file checks and the guides | `dotnet test --project tests/Csps.ArchitectureTests && CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*BootstrapManagerTests"` | ✅ green |
| 16-36 | 19 | MIG-04 | auto | CI follow-ups and the audit exceptions | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CiWorkflowTests" && npm --prefix web run test -- --run scripts/ci-classify.test.ts scripts/merge-gate.test.ts` | ✅ green |
| 16-37 | 20 | MIG-07 | auto | The reconcile compares payment notes | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileTextTests"` | ✅ green |
| 16-38 | 21 | MIG-07, MIG-09, MIG-10 | auto | The reconcile compares every order row | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests --filter-class "*ReconcileOrderRowTests"` | ✅ green |

Plans 16-34 to 16-38 are listed as one row each. Their plan files have no separate tasks.

Two test classes moved after their plans were written: `LegacySourceTests` and `ReadOnlyGuardTests` now live in `tests/Csps.Legacy.Shared.Tests` (16-05). The commands of 16-03-01 and 16-04-01 no longer reach them in `Csps.LegacyFitCheck.Tests`. The whole shared project was run instead.

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [x] `tests/Csps.LegacyMigration.Tests/` project with the fake legacy database, a migrated target per test class, and an interrupt hook seam.
- [x] Shared library test project for the moved reader, matcher and mapping tests (IN-04 duplicate removed).
- [x] Source-rules tests for the new tool and shared library (banned SQL tokens).
- [x] `SolutionLayoutTests.ExpectedProjects` updated for the new projects.
- [x] `AuditActionsTests` updated for the D-29 code.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions | Result |
|----------|-------------|------------|-------------------|--------|
| Timed rehearsal on the real `.bak` (2 clean runs plus 1 interrupted) | MIG-08 | Real production data lives only on the owner's PC (`_local/`) | Owner runs `tools/scripts/Invoke-LegacyRehearsal.ps1` (plan 16-22) and pastes the counts-only result | Passed, signed off 2026-12-22 (D-126); final report signed off 2026-12-23 (D-140) |
| Focused security review of the P2 seam | MIG-10, SEC-08 | Owner ruling (D-31, D-32) | Owner reads `16-P2-SECURITY-REVIEW.md` (plan 16-12) and replies | Passed by the owner 2026-12-15 (D-45) |
| Look-only dry run against the live database | D-22 | Needs the owner's host login and network | Owner runs `dotnet run --project tools/Csps.LegacyMigration -- dry-run --live` (plan 16-23) and pastes the masked, counts-only result | Passed 2026-12-23 (16-LIVE-DRY-RUN.md) |

---

## Validation Sign-Off

- [x] All tasks have `<automated>` verify or Wave 0 dependencies
- [x] Sampling continuity: no 3 consecutive tasks without automated verify
- [x] Wave 0 covers all MISSING references
- [x] No watch-mode flags
- [ ] Feedback latency < 120 s (the full import tool project takes about 6 to 8 minutes; the class-filtered runs measured here took 25 to 78 s)
- [x] `nyquist_compliant: true` set in frontmatter

**Approval:** validated 2026-12-23 by /gsd-validate-phase 16, at commit 4b9ec741.

### Evidence (2026-12-23)

| Tests | Result |
|-------|--------|
| Build with `-warnaserror` | 0 warnings, 0 errors |
| Domain unit tests, whole project | 2,354 passed |
| Application unit tests, whole project | 3,597 passed |
| Architecture tests, whole project | 845 passed |
| Shared legacy library, whole project | 270 passed |
| Import tool, whole project, in three parts | 811 tests: 807 passed, 4 failed under load, then passed on the re-run |
| Fit check, whole project | 507 tests: 501 passed, 2 skipped, 4 failed under load, then passed on the re-run |
| Infrastructure, the phase's classes | 162 tests: 142 passed, 20 failed under load, then passed on the re-run |
| Server, the phase's classes | 41 tests: 40 passed, 1 failed under load, then passed on the re-run |
| Web: audit labels, CI classify, merge gate | 446 passed; lint and type check clean |
| CI `legacy tests` job on the same commit | passed |

**Recorded flake:** the first run used six database lanes at once on one LocalDB. 29 tests failed with SQL errors: 26 were timeouts, 2 could not alter their test database, and 1 did not print its SQL error. Every class with a failure was run again in full with two lanes: 266 passed, 0 failed. Run at most two database lanes at once on this machine.

The 2 skipped tests need symbolic links, which this Windows account cannot create.

**Not run here:** the full solution suite. `gate (full)` was still running on PR 50 when this was written, and it must pass before the merge.

**Not a gap:** the reconcile does not check that the right person and times were used. The owner planned that check for Phase 17 (16 D-139).

## Validation Audit 2026-12-23

| Metric | Count |
|---|---|
| Gaps found | 0 |
| Resolved | 0 |
| Escalated | 0 |
