---
phase: 15-legacy-discovery-mapping
created: 2026-12-11T12:00:00-06:00
updated: 2026-12-11T12:00:00-06:00
reviewed: 2026-12-11T18:00:00Z
depth: standard
files_reviewed: 58
files_reviewed_list:
  - docs/operations/backup-restore.md
  - docs/operations/legacy-fit-check.md
  - tests/Csps.ArchitectureTests/CutoverRunbookTests.cs
  - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
  - tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs
  - tests/Csps.LegacyFitCheck.Tests/AnomaliesTests.cs
  - tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ColumnProfileTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ConstraintCatalogTests.cs
  - tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs
  - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs
  - tests/Csps.LegacyFitCheck.Tests/DraftMappingTests.cs
  - tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyRestore.cs
  - tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLiveCopy.cs
  - tests/Csps.LegacyFitCheck.Tests/FindingsTests.cs
  - tests/Csps.LegacyFitCheck.Tests/FitCheckRunnerTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ImageFactsTests.cs
  - tests/Csps.LegacyFitCheck.Tests/InventoryCheckTests.cs
  - tests/Csps.LegacyFitCheck.Tests/LegacyMappingDocCoverageTests.cs
  - tests/Csps.LegacyFitCheck.Tests/LegacySchemaDocCoverageTests.cs
  - tests/Csps.LegacyFitCheck.Tests/LiveCopySourceTests.cs
  - tests/Csps.LegacyFitCheck.Tests/PeopleMentionsTests.cs
  - tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs
  - tests/Csps.LegacyFitCheck.Tests/SchemaCatalogTests.cs
  - tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs
  - tests/Csps.LegacyFitCheck.Tests/TrialImportTests.cs
  - tests/Csps.LegacyFitCheck.Tests/UnfinishedOrdersTests.cs
  - tools/Csps.LegacyFitCheck/Discovery/Anomalies.cs
  - tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs
  - tools/Csps.LegacyFitCheck/Discovery/ColumnProfile.cs
  - tools/Csps.LegacyFitCheck/Discovery/ConstraintCatalog.cs
  - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
  - tools/Csps.LegacyFitCheck/Discovery/ImageFacts.cs
  - tools/Csps.LegacyFitCheck/Discovery/InventoryCheck.cs
  - tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs
  - tools/Csps.LegacyFitCheck/Discovery/PeopleMentions.cs
  - tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs
  - tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs
  - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
  - tools/Csps.LegacyFitCheck/Discovery/SchemaCatalog.cs
  - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
  - tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs
  - tools/Csps.LegacyFitCheck/DiscoveryTargets.cs
  - tools/Csps.LegacyFitCheck/Findings/FindingsWriter.cs
  - tools/Csps.LegacyFitCheck/Findings/PrivacySelfCheck.cs
  - tools/Csps.LegacyFitCheck/FitCheckRunner.cs
  - tools/Csps.LegacyFitCheck/Mapping/DraftMapping.cs
  - tools/Csps.LegacyFitCheck/Mapping/LegacyOrderSet.cs
  - tools/Csps.LegacyFitCheck/Program.cs
  - tools/Csps.LegacyFitCheck/Source/CatalogViews.cs
  - tools/Csps.LegacyFitCheck/Source/DiscoveryDbContext.cs
  - tools/Csps.LegacyFitCheck/Source/LegacyFullModel.cs
  - tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs
  - tools/Csps.LegacyFitCheck/Source/WriteEvidence.cs
  - tools/scripts/Restore-BackupDrill.ps1
  - tools/scripts/Restore-LegacyReceipt.ps1
findings:
  critical: 0
  warning: 5
  info: 6
  total: 11
  necessity: 0
status: issues_found
---

# Phase 15: Code Review Report

*Created: 2026-12-11T12:00:00-06:00 · Updated: 2026-12-11T12:00:00-06:00*

**Reviewed:** 2026-12-11T18:00:00Z
**Depth:** standard
**Files Reviewed:** 58
**Status:** issues_found

## Summary

I reviewed the discovery tool, the two restore scripts, the two runbooks and the tests.

I found no blocker. The safety and privacy design holds up under attack. The five warnings are about wrong or misleading numbers in the private owner lists, one false refusal in the privacy check, and one stale hard-coded date. None of them can leak data.

What I checked, with the result:

1. **Privacy.** No path sends a real name, phone, email, address, server name or connection string to a committed file, a log or the console.
   - Counts-only files go through `PrivacySelfCheck` before they are written.
   - The three private files (pairs, unfinished orders, balance preview) skip the check on purpose. They are written only under `_local/`, which `.gitignore` covers (confirmed with `git check-ignore`).
   - Console output is counts, relative paths, line numbers and exception type names only.
   - Credential columns are shadow properties, so no row type can hold their values.
2. **Safety.** Both connection strings are constants.
   - The restore must be `CSPS_Legacy_Restore` on LocalDB.
   - The live copy must be `CSPS_RestoreDrill` on LocalDB.
   - `CSPS_Test_{guid}` is accepted only as the disposable fake.
   - `CSPS_Dev` and `BetsLLC_*` are refused (tested).
   - `ReadOnlyCommandGuard` lets through only EF LINQ reads that start with SELECT. It refuses non-queries, scalars, `FromSql`, `SqlQuery` and bulk updates.
   - Every runner opens a transaction and never commits it.
   - Before and after write evidence is compared on the legacy restore.
3. **Raw SQL.** There is none in the tool source. See IN-01 for the details and for the test and script exceptions.
4. **Money math.** All of it is `decimal`. There is no rounding anywhere except display (`C2`), and a test pins that. Nulls are handled. Findings WR-01 and WR-02 are about what the money lists include, not about arithmetic.
5. **PowerShell.** Targets are fixed and no database name is a parameter. The `.bak` must be inside `_local`. The backup is verified before any drop. The drill script also walks every folder on the way to `_local` for links. Details are in IN-03.

Limits of this review:
- I read every tool source file in the list in full.
- I read the two scripts, both runbooks and the three architecture test files in full.
- I read `BalancePreviewTests`, `UnfinishedOrdersTests`, `ToolSourceRulesTests`, `LiveCopySourceTests`, `ProgramTests`, `FakeLiveCopy` and the first 300 lines of `DiscoveryRunnerTests` in full.
- I scanned the remaining test files by test name and by search, not line by line.
- I did not run any test.

## Warnings

### WR-01: The unfinished-order list silently drops orders the draft mapping cannot place

**File:** `tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs:74-79` (cause: `tools/Csps.LegacyFitCheck/Mapping/DraftMapping.cs:77-102`)
**Issue:** `UnfinishedOrders.Build` skips any order whose `Snapshot` is null (`continue` at line 78).
- The mapper returns a null snapshot for an order with no date, a status other than Open, In Progress or Completed, or no usable order type.
- Those orders are not in `Rows`, not in `CouldNotCompute`, not in `CountsByStatus` and not in `Unfinished`. Only soft-deleted orders get a count.
- The owner uses this list to "mark the orders that are really done". An order that never appears cannot be marked.
- The mapping doc admits the gap (Q16) and says the real copy has none. The tool still gives no signal when a re-run finds one. `UnfinishedOrdersTests` has no case for it.

**Fix:** Count and list the skipped orders.
```csharp
// UnfinishedOrdersResult gets: IReadOnlyList<int> NotListed  (legacy ids)
if (snapshot is null || status is null)
{
    if (order.IsDeleted != true)
    {
        notListed.Add(order.OrderId);   // no date, unknown status or no type
    }

    continue;
}
```
Print "Orders not listed (no date or unknown status): N" in the summary, and print the ids in the private list. Add tests with an order with a null date and an order with a fourth status word.

### WR-02: The balance preview adds money that the import path would drop or refuse

**File:** `tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs:103-142`
**Issue:** The preview adds legacy money row by row. The mapper and the CSPS rules do not accept every one of those rows. So "After" can differ from what the import produces.
- **Order expenses with no date.** `DraftMapping.MapExpenses` drops them ("left out", `DraftMapping.cs:272-276`). The preview adds `expense.Amount` for them at line 123.
- **Payments on orders that will not import.** Those are orders with no date, an unknown status, or an order id that does not exist. The preview skips only deleted payments and payments on deleted orders. It still adds the others (lines 105-111).
- **A transfer whose two sides resolve to the same staff member.** The preview counts it (line 139). The mapping doc says CSPS refuses a transfer from an account to itself (`CK_MoneyTransfers_FromTo_Different`). The balance effect is zero, but `TransfersCounted` is wrong.
- **Two different person matchers.** `LegacyPersonResolver` matches the user name and then a unique display name. The trial mapping `PeopleMatching.Resolve` matches the user name only, and the first user wins on a duplicate. The same payer text can land on a staff member in one and on the Legacy holder in the other.

On the real data none of these cases exist (the doc says so), and the owner already reviewed the preview (D-31). The tool is still the record of that review, and a re-run on a new backup would be quietly wrong.
**Fix:** Make the preview use the same acceptance rules as the mapping. Skip order expenses with no `SpentDate`, skip payments whose order is not importable, and count a same-staff transfer as skipped. Add one test for each case in `BalancePreviewTests`. Either reuse one resolver for both paths, or write down why they differ.

### WR-03: People matching ignores whether a live staff account is deleted or deactivated

**File:** `tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs:207-209` (data: `tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs:20,80`)
**Issue:** `LiveStaff` carries `IsActive` and `IsDeleted`. Nothing reads them (a search of `Discovery/` finds no use).
- `StaffMoneyReader.ListStaffPeopleAsync` returns deleted and inactive Admin and Manager accounts too.
- A legacy user can therefore be proposed for a former staff member's account. The preview then credits legacy money to that account.
- The summary and the pairs file show no flag, so the owner cannot see it.
- No test uses a deleted or inactive live account (`FakeLiveCopy` makes two active staff only).

**Fix:** Pick one of these and test it.
- Leave deleted accounts out of the match indexes, and mark an inactive match in the private pairs file.
- Or add a column to the pairs file and the preview ("account deleted", "account inactive") so the owner decides.

If neither is wanted, delete the two unused fields.

### WR-04: The review privacy check refuses a clean summary when a person is named like a role word

**File:** `tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs:85` (printed words: `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs:67-68`)
**Issue:** The review summary prints legacy role names ("Admin", "Company", "Employee"), CSPS role names ("Admin", "Manager") and words such as "none", "email" and "ok". The `PrivacySelfCheck` call passes only the legacy status words as allowed words. The schema verb passes role names and the fixed vocabulary.
- A legacy user whose user name or first name is "admin", or a person named "Manager", matches a printed role word as a whole word. The run exits with 1 and writes no file, not even the private ones.
- It fails closed, so nothing leaks. It still blocks the verb on ordinary data.
- The tests use "sentinel-1@example.invalid" as the admin user name, so no test covers this.

**Fix:** Add the role names and the fixed words the renderer prints to the allowed list.
```csharp
var allowed = read.StatusWords
    .Concat(legacyRoleNames)          // from legacyRoles
    .Concat(liveRoleNames)            // Roles.Admin, Roles.Manager
    .Concat(ReviewRenderer.Vocabulary); // none, email, user name, display name, owner override, ok, flagged, yes, no
```
Add a test with a legacy user named `admin`.

### WR-05: The generated balance-preview file hard-codes "the Dec 3 backup"

**File:** `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs:162`
**Issue:** The text reads "confirm nothing was recorded on the live copy since the Dec 3 backup". That date belongs to one backup. On a re-run with a newer backup the owner is told to check the wrong date, and this is the line the safety check relies on.
**Fix:** Do not name a date. Use "since the backup this copy was restored from", or pass the backup date in from the run. A test should pin the new wording.

## Info

### IN-01: Raw SQL report (owner ban on inline SQL)

**File:** `tools/Csps.LegacyFitCheck/` (whole tool), `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyRestore.cs:157-166`, `tools/scripts/*.ps1`
**Issue:** This is the report you asked for.
- **Tool source: none.**
  - A search for `FromSql`, `SqlQuery`, `ExecuteSql`, `SqlCommand`, `CreateCommand`, `ExecuteReader` and `ExecuteScalar` finds nothing in `tools/Csps.LegacyFitCheck`.
  - `ToolSourceRulesTests` enforces this and also bans `CommandText` assignment, raw `SqlConnection` and `DbCommand` outside the guard.
  - The system catalog (`sys.*` and `INFORMATION_SCHEMA.*`) is read through keyless EF entities (`CatalogViews.cs`, `ToView(...)`). That is LINQ, not SQL strings. It is the one place that touches catalog views, so it fits what the owner may have approved. Please confirm that approval is on record.
- **Test fake: raw SQL.**
  - `FakeLegacyRestore.ExecuteTestSqlAsync` calls `ExecuteSqlRawAsync` with an EF1002 pragma. Tests use it for DDL (`ALTER TABLE`, `CREATE VIEW`, `DROP TABLE`, `EXEC sp_rename`) and for one `DELETE FROM` to simulate drift.
  - It runs only on a `CSPS_Test_{guid}` database. The rule scanner skips `tests/`, so nothing fails if this spreads.
  - It needs a named owner approval, or a note in the test project that it is the one allowed spot.
- **Scripts: T-SQL strings.**
  - `Restore-BackupDrill.ps1` and `Restore-LegacyReceipt.ps1` hold `RESTORE`, `DROP DATABASE`, `ALTER DATABASE ... SET READ_ONLY`, `DBCC CHECKDB` and read-only `SELECT` strings.
  - That cannot be done through an ORM. Paths are passed as parameters. Names from the backup file are escaped through `ConvertTo-SqlLiteral`.
  - These are scripts, not application code. They are a spot the owner should name as approved.

**Fix:** Record the owner's ruling for the test fake and the scripts. Optionally extend `ToolSourceRulesTests` to fail when `ExecuteSqlRaw` appears in `tests/` outside `FakeLegacyRestore.cs`.

### IN-02: The review verb has no write evidence for the live copy and does not check that it is read-only

**File:** `tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs:160-194`
**Issue:** `WriteEvidence` is captured on the legacy restore only. The live copy (`CSPS_RestoreDrill`) is protected by the command guard alone. The engine read-only flag comes from the optional `-MakeReadOnly` switch on the drill script (the runbook says "Add `-MakeReadOnly`"). The guard is strong, so this is defense in depth.
**Fix:** Read `is_read_only` for the live database through `CatalogDatabaseRow` (the context already has it). Print a one-line warning when it is false. Say in `legacy-fit-check.md` that `-MakeReadOnly` is expected for `review`.

### IN-03: `Restore-LegacyReceipt.ps1` checks links less strictly than `Restore-BackupDrill.ps1`

**File:** `tools/scripts/Restore-LegacyReceipt.ps1:117-122`
**Issue:** The drill script walks every folder between the `.bak` and `_local` and refuses a link on any of them (`while ($dir.Length -ge $localRoot.Length)`). The receipt script checks only the file and `_local` itself. A junction in `_local\some-folder` would pass. The drill script's test suite also has two guards that `CutoverRunbookTests` lacks: a variable that differs from a parameter only by case, and an assigned parameter. Today the receipt script has no `$Drop` style clash, so nothing is broken. The impact is low because the owner runs it by hand on the owner's own folder.
**Fix:** Copy the folder walk into `Resolve-LocalBak` in the receipt script. Add the same three tests (`ScriptRefusesALinkOnEveryFolderBetweenTheBakAndLocal`, `ScriptNeverReusesAParameterNameInAnotherCase`, `ScriptNeverAssignsToAParameter`) to `CutoverRunbookTests`.

### IN-04: Duplicated code and tests

**File:** `tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs:32-94` (same as `LegacySource.cs:39-109`), `DiscoveryDbContext.cs` and `LegacyDbContext.cs` (same save refusals), `tests/Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs:236-254` (same as `ReadOnlyGuardTests.cs:90-108`), `ToolSourceRulesTests.cs:53-61`
**Issue:**
- `LiveCopySource.Check` and `LegacySource.Check` are near copies (the container address test, the builder checks). A fix to one can miss the other, and these are the two guards that protect the data.
- The two contexts repeat the four `SaveChanges` overrides.
- `RawSqlCommandsAreRefusedAndChangeNothing` exists twice with the same body against two contexts.
- `TheRunnerNeverCommitsTheReadTransaction` is covered by `EveryRunnerHoldsAReadTransactionItNeverCommits`.

**Fix:** Pull the shared checks into one helper that takes the allowed database name. Optionally put the save refusals in a small base class. Drop the redundant test.

### IN-05: Foreign keys are paired to the parent key by column position

**File:** `tools/Csps.LegacyFitCheck/Discovery/ConstraintCatalog.cs:150-158`
**Issue:** The code pairs child column n with parent column n of the unique constraint through `KEY_COLUMN_USAGE.ORDINAL_POSITION`. SQL Server allows a foreign key to list the parent columns in a different order than the key. Then the pairs come out swapped. A foreign key to a unique index (not a constraint) shows "(unknown)". The legacy schema is small and already reviewed, so the impact is low.
**Fix:** Read `sys.foreign_key_columns` (`parent_column_id` to `referenced_column_id`) through a keyless entity, as the other catalog views are read.

### IN-06: Smaller notes

**File:** `tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs:230-261`, `tools/Csps.LegacyFitCheck/Discovery/Anomalies.cs:100`
**Issue:**
- Two overrides can point two legacy users at the same CSPS account. The first pass marks such pairs ambiguous, but overrides run after it and are not re-checked, so the clash passes silently.
- "Completed orders with a stored balance" in `Anomalies` uses the stored balance. "Completed with a balance" in `UnfinishedOrders` uses the computed one. The labels are close and the numbers can differ.
- `PrivacySelfCheck` never checks a read value shorter than three characters. That is a documented choice (D-21) and the summaries print no names, so it is only noted.

**Fix:** Warn when two overrides name the same account. Rename one of the two completed-with-balance labels to say "stored" or "computed".

---

_Reviewed: 2026-12-11T18:00:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
