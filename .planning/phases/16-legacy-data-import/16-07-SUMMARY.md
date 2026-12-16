---
phase: 16-legacy-data-import
plan: 07
subsystem: infrastructure
tags: [stamp-seam, import, security, sec-08, legacy-import]
created: "2026-12-15T19:35:00-06:00"
updated: "2026-12-15T19:35:00-06:00"

requires:
  - phase: 16-legacy-data-import
    provides: IImportStamped marker and ImportedAttribution (plan 16-01)
provides:
  - IImportStampScope port and the inactive NoImportStampScope default
  - RecordStampInterceptor seam that keeps imported stamps only with an active scope and refuses them otherwise
  - Proof the server can never activate the scope, and that forged import members in request bodies are ignored
  - SEC-08 carries the 16 D-40 amendment
affects: [16-12 stamp seam security review, the import tool, later import mapping plans]

actuals:
  tokens: 24000
  tasks: 3
  commits: 4
plan_head_before: 6e809ab3b67aae8272e302d22c351abd84fd1fb3
plan_head_after: c1b91cae033c87c77af32aec6892643265cca864
commits: 4

tech-stack:
  added: []
  patterns:
    - "Inactive-by-default port registered with TryAddSingleton; only the import tool brings an active one"
    - "Source scan plus ArchUnit rules to prove a seam cannot be switched on from the server"

key-files:
  created:
    - src/Csps.Application/Ports/IImportStampScope.cs
    - src/Csps.Infrastructure/Persistence/NoImportStampScope.cs
    - tests/Csps.ArchitectureTests/ImportStampSeamTests.cs
    - tests/Csps.Server.IntegrationTests/Security/ImportStampScopeTests.cs
  modified:
    - src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs
    - src/Csps.Infrastructure/DependencyInjection.cs
    - tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs
    - tests/Csps.ArchitectureTests/LayerTests.cs
    - tests/Csps.Server.IntegrationTests/CompanyExpenses/CompanyExpenseAttributionTests.cs
    - tests/Csps.Server.IntegrationTests/Orders/OrderAttributionTests.cs
    - tests/Csps.Server.IntegrationTests/Money/MoneyTransferAttributionTests.cs
    - .planning/REQUIREMENTS.md

key-decisions:
  - "The marker is checked in a first pass, before any record is stamped, so a refused save changes nothing in memory or in the database"
  - "The refusal covers only records in the Added state, as the plan says; edits to an already stored imported record are stamped as before"

requirements-completed: [MIG-10]

coverage:
  - id: D1
    description: "A marked record keeps its legacy creator, created time, updater and updated time only with an active scope; with the scope off the save is refused and nothing is written; an unmarked record is stamped from the actor and clock either way"
    requirement: MIG-10
    verification:
      - kind: integration
        ref: "tests/Csps.Infrastructure.IntegrationTests/Persistence/RecordStampInterceptorTests.cs"
        status: pass
    human_judgment: false
  - id: D2
    description: "The server never names ImportedAttribution, never implements IImportStampScope, only NoImportStampScope implements it under src, and the running API resolves only the inactive scope"
    requirement: MIG-10
    verification:
      - kind: architecture
        ref: "tests/Csps.ArchitectureTests/LayerTests.cs"
        status: pass
      - kind: architecture
        ref: "tests/Csps.ArchitectureTests/ImportStampSeamTests.cs"
        status: pass
      - kind: integration
        ref: "tests/Csps.Server.IntegrationTests/Security/ImportStampScopeTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "Forged legacy id, marker and attribution in a create body are ignored for company expenses, orders and money transfers; SEC-08 carries the D-40 amendment"
    requirement: MIG-10
    verification:
      - kind: integration
        ref: "tests/Csps.Server.IntegrationTests/CompanyExpenses/CompanyExpenseAttributionTests.cs"
        status: pass
      - kind: integration
        ref: "tests/Csps.Server.IntegrationTests/Orders/OrderAttributionTests.cs"
        status: pass
      - kind: integration
        ref: "tests/Csps.Server.IntegrationTests/Money/MoneyTransferAttributionTests.cs"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-15
status: complete
---

# Phase 16 Plan 07: The import stamp seam (P2) Summary

*Created: 2026-12-15T19:35:00-06:00 · Updated: 2026-12-15T19:35:00-06:00*

**The record stamp now keeps a legacy record's creator and times only while an import scope is active, refuses such a record otherwise, and the server is proven to hold only the inactive scope.**

## Accomplishments

- `IImportStampScope` (Application port, `bool IsActive`) and `NoImportStampScope` (Infrastructure, always false).
- `RecordStampInterceptor` takes the scope as a third parameter. With the scope off, any added record whose `CarriesImportStamp` is true makes the save throw `InvalidOperationException("An imported record was saved outside an import.")` before any record is stamped. With the scope on, that record keeps the four values its factory set. Everything else is stamped exactly as before.
- `AddCspsPersistence` registers `TryAddSingleton<IImportStampScope, NoImportStampScope>()` before the interceptor, so the import tool can register its own scope first and every other host gets the inactive one. The server registers none.
- Proof that the server cannot switch it on: two ArchUnit rules, a source scan, and a live check on the running API.
- Three forged-body cases (company expense, order, money transfer) and the SEC-08 amendment, word for word.
- No package, schema, trigger or SQL change.

## Task Commits

1. **Task 1 RED:** `6d5becd7` test(16-07): add failing facts for the import stamp seam
2. **Task 1 GREEN:** `f3d69aad` feat(16-07): keep imported stamps only while an import scope is active
3. **Task 2:** `34820c9b` test(16-07): prove the server can never switch the import stamp seam on
4. **Task 3:** `c1b91cae` test(16-07): forged import members in a request body are ignored; record the SEC-08 amendment

## TDD Gate Compliance

- **RED (Task 1):** the three new facts and the extended helper were committed first. The build failed with `CS0246 'IImportStampScope' could not be found` (2 errors), which is the plan's stated RED (the port does not exist yet). Semantic check: the failure is the planned missing API, not a fixture fault. `gsd_run check tdd-red-evidence` has no adapter for xUnit v3 MTP output and was not run.
- **GREEN (Task 1):** `RecordStampInterceptorTests` 11 of 11 pass (8 existing, 3 new), `CSPS_TEST_SQL=localdb`.
- **Task 2 RED evidence (mutation):** the four facts passed at once against Task 1, as the plan expects. A throwaway `src/Csps.Server/ThrowawayScope.cs` that implements the port (never committed) made `OnlyTheInactiveScopeImplementsThePortUnderSrc`, `ServerNeverNamesTheImportAttribution` and `ServerNeverImplementsTheImportStampScope` fail (3 failed of 20). For the live check, the same class was also registered in a temporary line in `Program.cs`, and `TheRunningApiHasOnlyTheInactiveScope` failed (1 of 1). Both edits were removed and `git status` showed only the new test files. GREEN again after removal: 20 of 20 and 1 of 1. `grep -rl IImportStampScope src/Csps.Server --include=*.cs | wc -l` returns 0.
- **Task 3:** the forged-body cases pass at once, because request bodies never reach those members. Each asserts the sent body really held `legacyId`, `carriesImportStamp` and `attribution`, that the forged user differs from the caller, and that the stored creator is the caller and the created time is the clock (not 1999). The company expense case also asserts `LegacyId` is null and `CarriesImportStamp` is false.
- No REFACTOR commit.

## Evidence

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 Warning(s), 0 Error(s) (run after Task 1, Task 2 and Task 3).
- `RecordStampInterceptorTests`, `CompanyExpenseLegacyIdTests`, `MigrationScriptTests` (Infrastructure integration): 21 passed, 0 failed. This includes `ModelHasNoPendingChanges`.
- Whole `Csps.ArchitectureTests` project: 637 passed, 0 failed (includes the Release-build and no-inline-SQL rules).
- Server integration: `CompanyExpenseAttributionTests`, `OrderAttributionTests`, `MoneyTransferAttributionTests`, `ImportStampScopeTests`: 21 passed, 0 failed.
- Acceptance greps: `IImportStampScope` in the interceptor, `TryAddSingleton<IImportStampScope, NoImportStampScope>` in DependencyInjection, the refusal message, `Amended by 16 D-40` (1), `Only the import factories can carry them` (1), `ForgedImportMembersInTheBodyAreIgnored` in OrderAttributionTests (1): all at least 1.
- gitleaks (pre-commit hook): no leaks on all four commits. No server or database names, emails or local paths in the added files.
- The wave 1 review note IN-01 is now covered by a real interceptor: the three new facts build the context with the real `RecordStampInterceptor`. `CompanyExpenseLegacyIdTests` still builds its context without it and is unchanged.

## Deviations from Plan

- **Commit trailer:** the plan text says "Claude Opus 5.5". The running model is Sonnet 5.5, so commits carry `Co-Authored-By: Claude Sonnet 5.5`, as in plan 16-01.
- **[Rule 3 - Blocking] Banned API:** the first test build failed on `Random.Shared` (analyzer RS0030, CWE-330). The test uses `RandomNumberGenerator.GetInt32` instead. No behavior change.
- **Helper detail:** the plan says the test helper takes an optional scope and defaults to `new NoImportStampScope()`. It does, via `scope ?? new NoImportStampScope()`.
- **Server fact type check:** `NoImportStampScope` is internal and the server test project has no access to it, so the live check asserts `GetType().Name == "NoImportStampScope"` and that exactly one scope is registered. No csproj was changed.

None of these changed scope, behavior or security posture.

## Known Stubs

None.

## Threat Flags

None. T-16-10 to T-16-13 are mitigated as planned; T-16-SC: no package added.

## Notes for plan 16-12 (security review of this seam)

- The refusal and the keep path both depend only on `Entry.State == Added` and `IImportStamped.CarriesImportStamp`. A marked record that is later modified (not Added) is stamped by the normal Modified rules, and the marker never gates that path. This is as the plan states; the reviewer may want to confirm it is wanted.
- The source scan matches type declarations that list `IImportStampScope` in a base list. A type that reaches the port only through a generic or an object-initializer registration (for example a lambda returning an anonymous scope) would not be caught by the scan; the live server check and the ArchUnit rule cover the server host, and the scope is only ever resolved by DI.
- The import tool (a later plan) must live outside `src/` or the scan must be updated by name with the owner's approval.

## Self-Check: PASSED

- FOUND: all four created files and eight modified files listed under key-files.
- FOUND commits: 6d5becd7, f3d69aad, 34820c9b, c1b91cae (all ancestors of HEAD).
