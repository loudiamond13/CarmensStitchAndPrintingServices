---
phase: 16-legacy-data-import
plan: 01
subsystem: database
tags: [ef-core, migration, domain, legacy-import, sql-server]
created: "2026-12-15T18:02:00-06:00"
updated: "2026-12-15T18:02:00-06:00"

requires:
  - phase: 15-legacy-data-mapping
    provides: approved map (P3 stamp shape, P4 expense rules, P6 LegacyId column, D-49, D-51)
provides:
  - CompanyExpenses.LegacyId (nullable int) with filtered unique index UX_CompanyExpenses_LegacyId
  - CompanyExpense.Import factory carrying the legacy id and the four legacy stamp values
  - ImportedAttribution record and IImportStamped marker in Csps.Domain.Common
affects: [16-07 stamp seam, 16-12 stamp review, later import mapping plans, the import tool]

actuals:
  tokens: 50400
  tasks: 2
  commits: 3
plan_head_before: e1e480c4fd00a25fbac8d1ce561d276f977c8a3d
plan_head_after: fda2bd24960dbfacabdab93ef337da00e9614bf3
commits: 3

tech-stack:
  added: []
  patterns:
    - "Import factory per aggregate: the only place that sets a legacy id and the import marker"
    - "Filtered unique index on a nullable legacy key (same shape as UX_GalleryEntries_OrderId)"

key-files:
  created:
    - src/Csps.Domain/Common/ImportedAttribution.cs
    - src/Csps.Domain/Common/IImportStamped.cs
    - src/Csps.Infrastructure/Persistence/Migrations/20261215234849_AddCompanyExpenseLegacyId.cs
    - src/Csps.Infrastructure/Persistence/Migrations/20261215234849_AddCompanyExpenseLegacyId.Designer.cs
    - tests/Csps.Domain.UnitTests/Expenses/CompanyExpenseImportTests.cs
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/CompanyExpenseLegacyIdTests.cs
  modified:
    - src/Csps.Domain/Expenses/CompanyExpense.cs
    - src/Csps.Infrastructure/Persistence/Configurations/CompanyExpenseConfiguration.cs
    - src/Csps.Infrastructure/Persistence/Migrations/CspsDbContextModelSnapshot.cs

key-decisions:
  - "The import marker is a private field behind an expression-bodied getter, so EF maps no column for it and no ignore line was needed"
  - "CheckFields takes a limitDate switch; Import turns off only the future-date rule and keeps every other Create rule"
  - "Import field errors reuse the expense error code and message; attribution errors use import.invalid-attribution"

requirements-completed: [MIG-03, MIG-10]

coverage:
  - id: D1
    description: "CompanyExpenses has a nullable LegacyId with a filtered unique index, added by the AddCompanyExpenseLegacyId migration"
    requirement: MIG-03
    verification:
      - kind: integration
        ref: "tests/Csps.Infrastructure.IntegrationTests/Persistence/CompanyExpenseLegacyIdTests.cs"
        status: pass
      - kind: integration
        ref: "tests/Csps.Infrastructure.IntegrationTests/Persistence/MigrationScriptTests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "CompanyExpense.Import carries the legacy id and the four stamp values, relaxes only the future-date rule and never cuts text"
    requirement: MIG-10
    verification:
      - kind: unit
        ref: "tests/Csps.Domain.UnitTests/Expenses/CompanyExpenseImportTests.cs"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-15
status: complete
---

# Phase 16 Plan 01: Imported company expenses carry their legacy id and stamps Summary

*Created: 2026-12-15T18:02:00-06:00 · Updated: 2026-12-15T18:02:00-06:00*

**CompanyExpenses gets a nullable LegacyId with a filtered unique index, and CompanyExpense.Import carries the legacy id and the four legacy stamps while refusing, never cutting, any text over a limit.**

## Performance

- **Duration:** about 25 min
- **Tasks:** 2 of 2
- **Commits:** 3 code commits (RED, GREEN, characterization tests), plus this summary commit

## Accomplishments

- Migration `AddCompanyExpenseLegacyId`: one nullable `int` column and one filtered unique index `UX_CompanyExpenses_LegacyId`. Up and Down touch only those two. No drop, rename, trigger or JSON column.
- `ImportedAttribution` (creator never null, an updater needs its time) and `IImportStamped.CarriesImportStamp` in Domain.
- `CompanyExpense.Import`: refuses a legacy id of 0 or below, accepts `int.MaxValue`, keeps every Create rule except the future-date limit, stores 1234.50 as 1234.50, keeps non-ASCII text and the peso sign exactly after edge trimming, and sets the marker. `Create` is unchanged (LegacyId null, marker false).
- Nothing in `src/Csps.Application` or `src/Csps.Server` names `LegacyId` (T-16-01 guard returns 0).

## Task Commits

1. **Task 1 RED:** `c42ced1f` test(16-01): add failing test for imported company expense legacy id
2. **Task 1 GREEN:** `a95a5563` feat(16-01): add company expense legacy id and the import factory
3. **Task 2:** `fda2bd24` test(16-01): pin the import factory rules, the date relaxation and the stamp marker

## TDD Gate Compliance

- **RED (Task 1):** `CompanyExpenseLegacyIdTests` (4 facts) was run before any production code. The run failed to build: `CS1061 'CompanyExpense' does not contain a definition for 'LegacyId'`, `CS0246 ImportedAttribution`, `CS0117 'CompanyExpense' does not contain a definition for 'Import'`. The plan names this compile failure as its RED. Semantic assessment: the failure is the planned missing API, not a fixture or syntax fault. Strictly, the generic classifier would label a build failure `INVALID_RED`, and `gsd_run check tdd-red-evidence` was not run because it has no adapter for xUnit v3 MTP output.
- **GREEN (Task 1):** the 4 facts and `MigrationScriptTests` passed (10 of 10, 3m 18s, `CSPS_TEST_SQL=localdb`).
- **Task 2 RED was an unexpected green.** The plan has the factory built in Task 1, so every Task 2 fact already passed against it (77 of 77 with `CompanyExpenseTests`). To prove the facts are not vacuous, three mutations were applied to `Import` and reverted: future-date limit left on, marker not set, stamp not converted to UTC. The run failed many facts (at least 13 were listed), so the facts are not vacuous. No production change was needed in Task 2.
- No REFACTOR commit: `Import` and `Create` already share `CheckFields`, differing only in the `limitDate` switch.

## Evidence

- `dotnet build Csps.slnx -warnaserror`: Build succeeded, 0 Warning(s), 0 Error(s).
- `dotnet test --project tests/Csps.Domain.UnitTests --no-build`: 2275 passed, 0 failed.
- `dotnet test --project tests/Csps.ArchitectureTests --no-build`: 625 passed, 0 failed.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*CompanyExpenseLegacyIdTests" --filter-class "*MigrationScriptTests"`: 10 passed, 0 failed. This covers the migration applying on top of `AddQuoteRequestOrderLink`, the idempotent script twice, and no pending model changes.
- Acceptance greps: `UX_CompanyExpenses_LegacyId` in the configuration = 1; migration file count = 1; DropTable/RenameColumn/AlterColumn in the migration = 0; `Import(` factory = 1; `LegacyId` in Application and Server = 0.
- gitleaks (pre-commit hook): no leaks found on all three commits. No emails, server or database names, or local paths in the added files.
- Domain coverage was argued per branch, not measured with the coverage gate: every branch of `Import`, `ImportedAttribution.Check` and the `limitDate` switch has a fact.

## Deviations from Plan

- **Commit attribution trailer:** the dispatch asked for "Claude Opus 5.5". The running model is Sonnet 5.5, so commits carry `Co-Authored-By: Claude Sonnet 5.5`. The first commit was amended before anything else was built on it.
- **Snapshot product version:** the generated snapshot moved its `ProductVersion` annotation from 10.0.13 to 10.0.16 because the local `dotnet-ef` tool is 10.0.16. Left as generated; no hand edit.
- **Concurrent processes:** the preflight listed other `dotnet build` and `dotnet test` processes. They belong to sibling CSPS worktrees, not TheBETSLLC, and no port was in use.

None of these changed scope, behavior or security posture.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or file access. T-16-01 (private setter, no DTO names it), T-16-02 (marker set only by `Import`, `Create` leaves it false, tested) and T-16-03 (additive migration, `MigrationScriptTests` pass) are mitigated as planned.

## Notes for later plans

- The stamp seam (plan 16-07) must read `IImportStamped.CarriesImportStamp` to keep the legacy creator and times. Until then, a normal save through the app's stamp interceptor would overwrite them. The integration tests here build the context without that interceptor on purpose.
- `ImportedAttribution.Check` is `internal`. Other Import factories in Domain can call it; code outside Domain cannot.

## Self-Check: PASSED

- FOUND: all six created files and three modified files listed under key-files.
- FOUND commits: c42ced1f, a95a5563, fda2bd24 (all ancestors of HEAD).
