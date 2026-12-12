---
phase: 15-legacy-discovery-mapping
created: 2026-12-11T17:10:00-06:00
updated: 2026-12-12T11:36:00-06:00
verified: 2026-12-12T11:36:00-06:00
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
  - docs/operations/legacy-fit-check.md
  - tests/Csps.ArchitectureTests/CutoverRunbookTests.cs
  - tests/Csps.LegacyFitCheck.Tests/LegacyMappingDocCoverageTests.cs
  - tests/Csps.LegacyFitCheck.Tests/LegacySchemaDocCoverageTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs
  - tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs
  - tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs
  - tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs
  - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
  - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
  - tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs
  - tools/Csps.LegacyFitCheck/Mapping/LegacyPersonResolver.cs
  - tools/Csps.LegacyFitCheck/Mapping/PeopleMatching.cs
  - tools/Csps.LegacyFitCheck/Source/LegacyFullModel.cs
  - tools/Csps.LegacyFitCheck/Source/LegacyModel.cs
  - tools/scripts/Restore-BackupDrill.ps1
  - tools/scripts/Restore-LegacyReceipt.ps1
covered_digest: "v4:sha256:1497a34210f0bc3c98c6afbd006bec92f2b7647d473ffb7fe6d06df14074bc3d"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: passed
  previous_score: 4/4
  gaps_closed: []
  gaps_remaining: []
  regressions: []
  note: "Re-run after the code review fixes (WR-01 to WR-05, IN-01 to IN-06), the security audit, the UAT and the goal rewording (D-63). The earlier report was stale: the restore script and the discovery tool changed after it."
---

# Phase 15: Legacy Discovery and Mapping: Verification Report

*Created: 2026-12-11T17:10:00-06:00 · Updated: 2026-12-12T11:36:00-06:00*

**Phase Goal:** As a shop owner, I want to approve a complete, written map of how every legacy table and field fits the new schema, so that no import code is written before the mapping is agreed. (Reworded as a user story by D-63; same meaning as before.)
**Verified:** 2026-12-12T11:36:00-06:00 at HEAD d2f34eec (working tree clean)
**Status:** passed
**Re-verification:** Yes, after the review fixes, the security audit, the UAT and the goal rewording. The earlier pass (HEAD 83a56042) is superseded.

## Goal Achievement

### Observable Truths (ROADMAP success criteria)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Read-only restore into a disposable `CSPS_` database behind a prefix guard. No `BetsLLC_*` database, `CSPS_Dev` or the live system is touched. The `.bak` never leaves `_local/`. | VERIFIED | I read `tools/scripts/Restore-LegacyReceipt.ps1` in full. The server (`(localdb)\MSSQLLocalDB`) and the target name (`CSPS_Legacy_Restore`) are fixed in the script, not parameters (lines 88 to 89, 143, 174, 199, 225, 299, 306). `Set-RestoreReadOnly` runs `ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY` and names nothing else (line 143, D-20). `Resolve-LocalBak` (lines 104 to 130) refuses a non-.bak, a path outside `_local`, a missing file, a linked file, and a link on every folder from the .bak up to and including `_local`. This is the IN-03 fix of commit 3cad4d67, which is in the file now. `-Replace` verifies the new backup (`RESTORE VERIFYONLY`) before it drops the fixed name. Receipts refuse paths inside the repo but outside `_local`. `git ls-files` lists no `.bak` and nothing under `_local/`. `git check-ignore -v _local` returns `.gitignore:2:_local/`. Tests I ran: `CutoverRunbookTests`, `LegacyDocsTests` and `RestoreDrillScriptTests` (58 passed, 0 failed) pin these script rules, including the link refusal on every folder, no parameter assignment, and read-only marking of only the restore. `ToolSourceRulesTests` (59 passed, 0 failed) pins that every runner holds a read transaction it never commits. The real restore itself was done earlier and is recorded in LEGACY-SCHEMA.md "How this record was made". I did not re-run a restore or open any database. |
| 2 | `LEGACY-SCHEMA.md` documents every table, column, type, key, relationship, row count, value shapes without real data, anomalies with counts, image storage and user accounts. | VERIFIED | `.planning/LEGACY-SCHEMA.md` (577 lines) was last changed by commit f381bfac (the IN-06 label rename), after the review fixes. The anomaly line in the doc ("Completed orders with a stored balance above zero") matches the string in `SchemaFactsRenderer.cs` line 114, so the doc and the tool agree. `LegacySchemaDocCoverageTests` passed (run below) and opens no database: it checks every table heading and column of the full discovery model against the doc. A pattern scan of both docs for email addresses, phone numbers, user paths and peso amounts found nothing. UAT test 1 (owner read the schema record) passed. |
| 3 | `LEGACY-MAPPING.md` maps every legacy field to the new model or "Not migrated: reason", proposes new columns and tables, revisits the stressed rulings, and includes the MIG-09 Received by rule and the MIG-10 Paid by and attribution rules. | VERIFIED | `.planning/LEGACY-MAPPING.md` (727 lines) has one section per legacy table (17, `AspNetRoleClaims` to `__EFMigrationsHistory`), then Value rules, "Received by rule (MIG-09)" (line 422), "Paid by and creator attribution (MIG-10)" (line 433), Proposals (line 452), Open questions (line 535), "Rulings real data stresses" (line 687), the wording table (line 705) and Approval (line 723). 28 `Ruled:` lines. `LegacyMappingDocCoverageTests` passed (run below): every modeled column has a target or a non-empty "Not migrated:" reason, none is mapped twice, none is invented. The four stale passages the first report warned about (W1 to W4) are gone: commit c06e167f replaced them, and a search for the old wording ("not yet approved", "Open question: the created", "To confirm: the done", "only after the owner approves") finds nothing. |
| 4 | The owner approved `LEGACY-MAPPING.md`, and no ETL code was written before that approval. | VERIFIED | Approval is recorded as D-55 (`15-CONTEXT.md` line 99, owner, 2026-12-11) and in the map's `## Approval` section. The owner's later rulings D-56 and D-57 (wording) and D-58 to D-72 (review fixes) were each recorded as owner rulings. UAT test 3 (approval on record) passed. No ETL: `tools/Csps.LegacyMigration` does not exist. `git diff --name-only ed15ee07 HEAD -- src web` is empty. `git diff --name-only ed15ee07 HEAD -- '*.csproj' '*.slnx' '*.props'` is empty, so there is no new project. Everything changed under `tools/` since then is the read-only discovery tool (`Discovery`, `Source`, `Findings`, `Mapping`) and the two restore scripts. `rg` for `ExecuteSql`, `FromSql`, `SqlQuery` and `SaveChanges` in the tool finds only the throwing overrides in the two read-only contexts and the pre-existing trial seeder, which writes to a throwaway trial database and was not changed in this phase. |

**Score:** 4/4 truths verified, 0 present-but-behavior-unverified.

The behavior-dependent invariants (read transaction never committed, every `SaveChanges` throws, only the restore marked read-only, link refusal) each have a named passing test, listed under spot-checks. None rests on symbol presence alone.

### Requirements Coverage

| Requirement | Source plans | Status | Evidence |
|-------------|--------------|--------|----------|
| MIG-01 | 15-01, 15-04, 15-05, 15-06, 15-08, 15-10, 15-12, 15-15, 15-16 (nine plans declare `requirements: [MIG-01]`; 15-02 declares both) | SATISFIED | Restore script guarded and read-only; LEGACY-SCHEMA.md complete (truths 1 and 2). |
| MIG-02 | 15-02, 15-03, 15-07, 15-09, 15-11, 15-13, 15-14, 15-17, 15-18, 15-19 | SATISFIED | LEGACY-MAPPING.md complete and owner approved (truths 3 and 4). |

Plan frontmatter count: 19 plans, 9 with `[MIG-01]`, 9 with `[MIG-02]`, 1 with both. Every ID is accounted for. REQUIREMENTS.md lines 261 and 262 show both as `[x]` and the traceability rows (lines 502 and 503) say Complete. No orphaned requirement: REQUIREMENTS.md maps only MIG-01 and MIG-02 to Phase 15. The earlier bookkeeping gap is closed: ROADMAP.md line 71 shows Phase 15 as `[x]` with its completion date and the Phase 15 section lists 19/19 plans complete.

### Key Links and Artifacts

I ran `verify.artifacts` and `verify.key-links` on all 19 plans. Fourteen plans pass fully. Five report a pattern miss. All five are literal-text drift after later work, not missing wiring:

| Plan | Report | What is actually true |
|------|--------|-----------------------|
| 15-01, 15-07, 15-17 | Link pattern `PrivacySelfCheck.Check` not found | The method is now `PrivacySelfCheck.Examine`. It is called in `DiscoveryRunner.cs:53`, `ReviewRunner.cs:92` and `FitCheckRunner.cs:132`. Wired. |
| 15-05 | `InventoryCheck.cs` missing pattern "Unknown columns" | The record field is `UnknownColumns` (line 10, built at line 54). Present. |
| 15-12 | `LegacySchemaDocCoverageTests.cs` missing pattern "LegacyFullModel" | The test builds the model through `DiscoveryDbContext.Open(...)` (line 68), which uses the full model. The test passes. Present. |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Mapping and schema docs cover the whole discovery model | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*DocCoverageTests"` (CSPS_TEST_SQL=localdb, after preflight) | total 2, failed 0, succeeded 2, skipped 0 | PASS |
| Restore script rules, legacy doc lint, drill script rules | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*CutoverRunbookTests" --filter-class "*LegacyDocsTests" --filter-class "*RestoreDrillScriptTests"` | total 58, failed 0, succeeded 58, skipped 0 | PASS |
| Tool source rules (read transaction never committed, no logging, no raw SQL outside the named spots) | `dotnet test --project tests/Csps.LegacyFitCheck.Tests --filter-class "*ToolSourceRulesTests"` | total 59, failed 0, succeeded 59, skipped 0 | PASS |
| Full suites on HEAD (evidence supplied by the orchestrator, gathered 2026-12-12 on HEAD) | `Csps.LegacyFitCheck.Tests`: 613 total, 611 passed, 0 failed, 2 skipped (symbolic-link cases this account cannot create). `Csps.ArchitectureTests`: 625 passed, 0 failed. Quick 261212-d34: `Infrastructure.IntegrationTests` 1367 total, 1366 passed, 1 skipped; `Server.IntegrationTests` 3261 passed. | taken from the orchestrator, not re-run by me | Not independently re-run |

I started no server and ran no restore, `sqlcmd` or database-backed test.

### Probe Execution

None declared in any plan and no `scripts/*/tests/probe-*.sh` exists. SKIPPED.

### Anti-Patterns Found

None. A scan of the discovery tool, both restore scripts and the tool tests for `TBD`, `FIXME`, `XXX`, `TODO` and `HACK` found no marker. The two docs and the runbook have no debt marker either.

### Review and Security Trail

- Code review (15-REVIEW.md): WR-01 to WR-05 fixed (15-REVIEW-FIX.md, status all_fixed). IN-01, IN-02, IN-03 and IN-06 (items 1 and 2) fixed. IN-06 item 3 accepted (D-67). IN-04 and IN-05 deferred to Phase 16 by owner ruling D-66. They give no wrong result on the legacy database today.
- Security audit (15-SECURITY.md): `status: verified`, `threats_open: 0`. The one accepted risk is the discovery tool reading real staff names into memory only (AR-15-02, D-62, D-60). `ToolSourceRulesTests` passing confirms the tool has no logging.
- UAT (15-UAT.md): `status: complete`, the owner-flow checks pass.
- Validation (15-VALIDATION.md): `status: validated`.

### Deferred Items

| # | Item | Addressed In | Evidence |
|---|------|--------------|----------|
| 1 | IN-04 duplicated guard checks and tests, IN-05 foreign key pairing by position | Phase 16 | Owner ruling D-66. Quality notes, not part of the Phase 15 goal. |

### Human Verification Required

None. The one human gate for this phase, the owner's approval, is recorded (D-55) and was re-confirmed in the UAT.

### Gaps Summary

No gaps. The phase goal is met. A complete map of all 17 legacy tables and every column exists (`LEGACY-MAPPING.md`), backed by a schema record (`LEGACY-SCHEMA.md`) and passing coverage tests. The owner approved the map (D-55) before any import code existed, and no import code, project or `src/` or `web/` change has appeared since. The restore script, changed after the first verification, still holds its guards and now also refuses a link on every folder between the .bak and `_local`.

---

_Verified: 2026-12-12T11:36:00-06:00_
_Verifier: Claude (gsd-verifier)_
