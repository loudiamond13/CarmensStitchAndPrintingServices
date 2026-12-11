---
phase: 15-legacy-discovery-mapping
plan: 16
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, tdd, read-only]
created: "2026-12-11T07:08:00-06:00"
updated: "2026-12-11T07:08:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-05 DiscoveryDbContext, InventoryCheck and FakeLegacyRestore; plan 15-15 the real 17-table inventory"
provides:
  - "LegacyFullModel: typed rows for all 17 legacy tables, every real column, with CredentialAnnotation and PersonAnnotation"
  - "DiscoveryDbContext: one IQueryable per legacy table"
  - "FakeLegacyRestore: one standard sentinel dataset and id constants that plans 15-06 to 15-18 use without editing the file"
  - "A real run showing the model and the restore agree column for column (0 unknown, 0 missing)"
affects: [15-06, 15-07, 15-08, 15-09, 15-10, 15-17, 15-18]

plan_head_before: 93d6351fe028335b0cff2a42efbd57315194a7d3
plan_head_after: 62a5b97a361a18700d613803599c1189bdce05ab
actuals:
  tokens: 10800
  tasks: 2
  commits: 2

tech-stack:
  added: []
  patterns:
    - "Credential columns are EF shadow properties marked with CredentialAnnotation: in the model and the catalog check, but on no row type, so no code can read a value off a row"
    - "Person columns are real row properties marked with PersonAnnotation"
    - "No relationships are modeled, so the fake has no foreign keys (plan 15-06 expects that)"

key-files:
  created: []
  modified:
    - tools/Csps.LegacyFitCheck/Source/LegacyFullModel.cs
    - tools/Csps.LegacyFitCheck/Source/DiscoveryDbContext.cs
    - tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyRestore.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs

key-decisions:
  - "Credential columns are shadow properties, not row properties: a whole-row read can no longer hand a hash to code"
  - "TransferBy is marked as a person column along with TransferFrom, TransferTo and UpdatedBy (it is a person's name); 18 person columns in all"
  - "AspNetUsers identity columns (UserName, Email, FirstName, LastName, PhoneNumber) carry no PersonAnnotation: the plan names only the who-and-when columns, and plan 15-08 reads the user identity columns by name"
  - "AspNetRoles.ConcurrencyStamp is a credential column too (6 in all)"

requirements-completed: [MIG-01]

coverage:
  - id: D1
    description: "The model maps exactly the 17 legacy tables, and the 7.1 model, context and LegacyModelTests are untouched"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#EveryLegacyTableHasOneRowType"
        status: pass
      - kind: command
        ref: "git diff --stat -- Source/LegacyModel.cs Source/LegacyDbContext.cs LegacyModelTests.cs (prints nothing)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Credential columns are marked, have no row property, and are named in no other tool file"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#CredentialColumnsAreMarkedAndNamedNowhereElse"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#TheCredentialScannerFlagsAFileThatNamesAColumn"
        status: pass
    human_judgment: false
  - id: D3
    description: "The 18 who-and-when columns are marked as person columns"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#PersonColumnsAreMarked"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every table reads back on the fake restore with money and dates exact, and the four empty Identity tables are modeled with 0 rows"
    requirement: MIG-01
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs#EveryTableReadsBackOnTheFakeRestore"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#AnEmptyTableIsListedWithZeroRowsAndNeverSkipped"
        status: pass
    human_judgment: false
  - id: D5
    description: "On the real restore the facts file shows Unknown tables 0, Unknown columns 0, Missing columns 0 and Write evidence unchanged"
    requirement: MIG-01
    verification:
      - kind: command
        ref: "dotnet run --project tools/Csps.LegacyFitCheck -- schema (exit 0), counts-only facts file schema-facts-20261211-130221.md"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 16: The discovery model covers all 17 legacy tables and matches the real restore column for column Summary

**`LegacyFullModel` now maps all 17 legacy tables with every real column, secrets are marked and unreadable off a row, who-and-when columns are marked, `FakeLegacyRestore` carries one standard sentinel dataset, and the real restore shows 0 unknown tables, 0 unknown columns and 0 missing columns.**

*Created: 2026-12-11T07:08:00-06:00 · Updated: 2026-12-11T07:08:00-06:00*

## Accomplishments

- 16 new row types (`FullOrderItemsRow` to `FullEfMigrationsHistoryRow`) beside `FullOrdersRow`, with the real types and lengths from the counts-only inventory: `money`, `datetime`, `nvarchar(n)`, and nullability as the facts list it. Expenses keeps the real column name `isCompanyExpenses`. `__EFMigrationsHistory` is modeled, as plan 15-05 asked.
- Keys are the usual ones (the inventory has no key information): one id per business table, composite keys for user-roles, logins and tokens, `MigrationId` for the history. No relationships are modeled, so the fake has no foreign keys and plan 15-06 can add its own.
- `CredentialAnnotation` marks six columns: `AspNetUsers.PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `LoginVerificationCode`, `AspNetRoles.ConcurrencyStamp` and `AspNetUserTokens.Value`. They are shadow properties, so they are in the model (the coverage check counts them) but no row type has a property for them. Later profiles reach them with `EF.Property<string?>(row, column)` and server-side counts. The model file is the only tool file that names them (the Trial seeder is the stated exception).
- `PersonAnnotation` marks 18 columns: CreatedBy, UpdatedBy, DeletedBy, DiscountedBy, PaidBy, PaidTo and the four MoneyTransfers person columns, across Orders, OrderItems, Payments, Discounts, Expenses and MoneyTransfers.
- `DiscoveryDbContext` has one `IQueryable` per table (`Orders`, `OrderItems`, `Payments`, `Discounts`, `Expenses`, `MoneyTransfers`, `OrderImages`, `OrderTypes`, `Statuses`, `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `EfMigrationsHistory`).
- `FakeLegacyRestore.CreateAsync` seeds the standard dataset (33 rows in 13 tables, the other 4 empty): 3 orders (`CompletedOrderId` with a stored balance of 800, `InProgressOrderId`, `OpenOrderId`), the first two on the exact same date (`TiedOrderDate`), a trailing-space name (`TrailingSpaceName`), 4 items, 3 payments (`DeletedPaymentId` with a DeletedBy, `NoPayerPaymentId` with no payer), 2 discounts given by display name, 3 expenses (`CompanyExpenseId` plus two order expenses), 2 transfers between two users, 1 image on `example.invalid`, 3 users with 3 roles (one blank email), 1 migration history row, and the procedure `OpenOrdersSummary`. All ids and names are constants. Credential placeholders (`SENTINEL-HASH-...`) are set through the entry.
- The plan 15-01 runner facts now run on `FakeLegacyRestore` (17 tables, 33 rows, Orders 3, `AspNetUserClaims` for the empty case, the hook adds an order with `AddRowAsync`). The "no value in the facts file" fact now also forbids any `SENTINEL` text and `example.invalid`.

## Task Commits

1. **Task 1 RED:** `8bfffe32` test(15-16): add failing tests for the full discovery model
2. **Task 1 GREEN:** `62a5b97a` feat(15-16): model all 17 legacy tables and fill the fake restore
3. **Task 2:** real run only, no code change and no commit (the facts file is private under `_local/`)

## TDD Gate Compliance

- **RED:** `CSPS_TEST_SQL=localdb dotnet test` on the three classes gave `total: 26, failed: 10, succeeded: 16`. The 10 failures were on the planned assertions: `EveryLegacyTableHasOneRowType`, `PersonColumnsAreMarked`, `CredentialColumnsAreMarkedAndNamedNowhereElse`, the three runner facts that expect 17 tables, and the four context facts that expect 3 seeded orders. Only the two annotation constants were added as scaffolding. The `check tdd-red-evidence` classifier was not run, because xunit v3 Microsoft Testing Platform output is not one of its formats (same as plans 15-01, 15-05 and 15-15).
- **GREEN:** the same three classes: `Passed! total: 27 failed: 0 succeeded: 27`. Full tool suite: `Passed! total: 328 failed: 0 succeeded: 327 skipped: 1` (the one skip is the symbolic-link test noted in plan 15-15).
- **Order note:** `EveryTableReadsBackOnTheFakeRestore` could not compile before the row types existed, so it was written in the GREEN commit, not the RED one. All other facts were committed red first.
- No REFACTOR change.

## Real Run (Task 2)

- Preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes.
- `Restore-LegacyReceipt.ps1 -Status` printed: `CSPS_Legacy_Restore: present (read-only: no)`.
- `dotnet run --project tools/Csps.LegacyFitCheck -- schema`: exit code 0.
- Facts file `schema-facts-20261211-130221.md` (counts only): `Tables: 17`, `Total rows: 988`, `Unknown tables: 0`, `Unknown columns: 0`, `Missing columns: 0`, `Write evidence: unchanged`. The per-table row counts match the earlier facts file (`schema-facts-20261211-123435.md`).
- The file was written into this worktree's `_local/`, copied to the main checkout's `_local/legacy-discovery/`, checked byte for byte with `cmp` (identical), and the worktree's `_local` folder was removed. `git status --porcelain -- _local` prints nothing.
- No model fix was needed: nothing was missing or unknown, so no table or column names are listed here.

## Verification Evidence

- `dotnet build Csps.slnx -warnaserror`: `0 Warning(s) 0 Error(s)`.
- Acceptance greps: `CredentialAnnotation` in LegacyFullModel.cs = 2, `PasswordHash` in LegacyFullModel.cs = 1, other non-Trial tool files naming `PasswordHash` = 0, `FakeLegacyDatabase` in DiscoveryRunnerTests.cs = 0.
- `git diff --stat` on `LegacyModel.cs`, `LegacyDbContext.cs` and `LegacyModelTests.cs` printed nothing.
- `ToolSourceRulesTests` (no raw SQL or logging in the tool) passes in the full suite. The only raw SQL added is test-only: the `CREATE PROCEDURE` in the fake, through `ExecuteTestSqlAsync`.
- gitleaks found no leaks on each staged change. No real value, host name, e-mail or local path is in the new files: the fake uses `SENTINEL-` values and `example.invalid`. The only `_local` file read was the counts-only `schema-facts-*.md`. No em dash or en dash in the new code.

## Deviations from Plan

None that change behavior. Notes on plan wording that did not match the real columns:

- The plan asks for "one payment with no payment method". `Payments` has no payment-method column, so the seeded payment has no payer (`PaidBy` is null), exposed as `NoPayerPaymentId`.
- The plan says the second order type is "used by one item". `OrderItems` has no order type, so the second type is used by one order (`InProgressOrderId`).
- The plan says the transfer people are "both MoneyTransfers person columns". I also marked `TransferBy` and `UpdatedBy`, because they hold people's names.
- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, from the harness attribution rule. The plan text asked for "Claude Opus 5.5".

## Limits worth knowing

- A shadow property still lives in the model, so a query that reads a whole `AspNetUsers`, `AspNetRoles` or `AspNetUserTokens` row asks the server for those columns. The values are not exposed on the row, but I did not verify whether they still cross the connection. Plan 15-08 should project only the columns it needs (it already plans server-side counts).
- The fake is created with the dataset in every call to `CreateAsync`. A test that wants an empty fake must delete rows or use a different helper; none does today.

## Known Stubs

None.

## Threat Flags

None. No new endpoint or auth path. T-15-11 is mitigated by `CredentialAnnotation`, shadow properties and `CredentialColumnsAreMarkedAndNamedNowhereElse`. T-15-13 is mitigated: sentinel values and `example.invalid` only, and gitleaks ran before each commit. T-15-SC: no package was added or bumped.

## Issues Encountered

None.

## Self-Check: PASSED

- Modified files exist on disk: `LegacyFullModel.cs`, `DiscoveryDbContext.cs`, `FakeLegacyRestore.cs`, `DiscoveryModelTests.cs`, `DiscoveryRunnerTests.cs`.
- Commits `8bfffe32` and `62a5b97a` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them). `_local` is not staged and the worktree has no `_local` folder.
