---
phase: 17-legacy-data-cutover
created: 2026-12-24T01:43:16-06:00
updated: 2026-12-24T02:50:24-06:00
reviewed: 2026-12-24T01:43:16-06:00
depth: standard
files_reviewed: 15
files_reviewed_list:
  - tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs
  - tools/Csps.LegacyMigration/Reconciliation/LegacyPersonLookup.cs
  - tools/Csps.LegacyMigration/Reconciliation/NoteNames.cs
  - tools/Csps.LegacyMigration/Reconciliation/ReconciliationResult.cs
  - tools/Csps.LegacyMigration/Reconciliation/Reconciler.cs
  - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
  - tools/Csps.LegacyMigration/Reconciliation/OrderRowComparison.cs
  - tools/Csps.LegacyMigration/Reports/CommittedSummary.cs
  - tools/Csps.LegacyMigration/Reports/PrivateReport.cs
  - tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs
  - tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs
  - tests/Csps.LegacyMigration.Tests/ReconcilerTests.cs
  - tests/Csps.LegacyMigration.Tests/ReconcileCompanyExpenseTests.cs
  - tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs
  - docs/operations/legacy-cutover.md
findings:
  critical: 0
  warning: 3
  info: 4
  total: 7
  necessity: 0
status: issues_found
---

# Phase 17: Code Review Report (waves 1 and 2)

**Reviewed:** 2026-12-24T01:43:16-06:00
**Depth:** standard
**Files Reviewed:** 15
**Range:** `b969a6e8..2e4f4d9e`
**Status:** issues_found

## Summary

No blocker was found. There are three warnings and four notes.

Checked and found sound, at the order level:

- **Wrong person or time that would still pass:** none found. Items, payments, discounts and expenses are not compared yet, on purpose (plan 17-03).
- **Correct import that would fail:** none found. The people pairing, the tie rule, the status-changed time, the updater and the history row agree with the import's own rules.
- **Created-time tie rule:** matches the import, including the shrinking step.
- **Privacy:** the screen lines and the committed summary hold counts and fixed words only. Difference reasons name fields, never values. Order numbers go only to the private report.
- **Shared code with the import:** the new comparison reads raw legacy rows and one domain constant (the Legacy holder id). It calls no import code.

No build or test was run (read-only review).

## Narrative Findings (AI reviewer)

## Warnings

### WR-01: Route B deletes the live database while only one copy of the backup is proven and in our hands

**File:** `docs/operations/legacy-cutover.md:239-247`, also `:227` and `:275`
**Issue:** Route B deletes the live database at item (c) and uploads the backup file afterwards, at item (e). The only copy the runbook asks for is the one in `_local` on one PC. Nothing asks for a second copy, or for the file to be on the host, before the deletion.
**Failure case:** The database is deleted. The upload then fails or arrives cut short, or the PC or its disk fails. The only way back is the panel's "Undelete", which nobody has seen on this account. The earlier cutover runbook asked for two copies off the host before it deleted a database (`docs/operations/cutover-runbook.md`, Step 3, item 1).
**Fix:** This adds steps, so the owner decides. Before item (b): (1) copy the proven `.bak` to a second place off this PC; (2) put the file in the host's `db` folder and check that its size equals the local file. Only then may Claude ask for the yes. Use the same rule in "The rebuild".
**Outcome:** parked for the owner (2026-12-24, away mode) in the STATE.md Phase 17 backlog; it adds steps, so it is the owner's choice

### WR-02: Step 4 can give a wrong order count, so a good backup reads as failed

**File:** `docs/operations/legacy-cutover.md:158-159` (used again at `:177`, `:189`, `:268`)
**Issue:** The step says "Orders: the Orders page plus the Deleted Orders list". The Orders page opens on the filter "Active + recent", which hides Completed and Cancelled orders whose status changed more than 30 days ago (`src/Csps.Infrastructure/Orders/OrderReader.cs:105-108`, `OrderRules.RecentEndStateDays`). The drill counts every row in `dbo.Orders` (`tools/scripts/Restore-BackupDrill.ps1:440`). The Users item names its Status filter, the Orders item does not.
**Failure case:** The live site has one order that was completed two months ago. The owner counts the listed orders. The drill then reports a count mismatch for a correct backup, step 5 stops, and the practice is recorded as not done.
**Fix:** Say which number to read: "Orders: the first number in the line under the Orders title (all orders, not the active ones), plus the Deleted Orders list". Or: "set Status to All statuses first".
**Outcome:** fixed in af67466b (test) and 9e0f6752

### WR-03: The tests for "delete only with a proven backup and a yes" cannot fail for the real runbook

**File:** `tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs:246-258` and `:323-352`
**Issue:** Two weaknesses:

1. `UnguardedDeletions` takes as "proof" the first line of the whole page that names `Restore-BackupDrill.ps1`. That is line 189, in step 5. Every later delete block passes this part, whether or not its own section asks for a proven backup.
2. `BothRestoreRoutesAreWritten` looks for "proven", then "your yes", then "Delete the live database". The Route B introduction (line 241) already holds the first two.

**Failure case:** Remove items (a) and (b) of Route B (lines 243-244), so that the runbook no longer asks the owner at that moment (17 D-18). Every test in the class still passes. A block that says "delete the database, do not wait for a yes (17 D-18)" also passes, because any word "yes" counts.
**Fix:** In `BothRestoreRoutesAreWritten`, search from the first list item, with its label: `"**(a)**", "proven", "**(b)**", "Only your yes to that question counts", "**(c)**", "Delete the live database"`. In the deletion test, require the proof inside the same section as the delete block, not anywhere earlier on the page. Add a planted sample for a section with no proof. Consider adding "remove" and "drop" to `DeleteWords`.
**Outcome:** fixed in af67466b; removing Route B items (a) and (b) now fails a test

## Info

### IN-01: One wrong status can still show as two differences, and the count counts lines

**File:** `tools/Csps.LegacyMigration/Reconciliation/AttributionComparison.cs:68-78`; `ReconciliationResult.cs:183-184`; `tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs` (`AWrongOrderStatusIsReportedOnceByTheRowCheck`)
**Issue:** The test changes only the order's status. The import writes the order status and the history row from the same value, so a real mapping fault gives both "order status differs" and "status history: to status differs". Also, `People and times: {n} records compared, {m} differences` counts lines, up to two per order, while the order-rows line counts orders. A wrong updater on one order reads as "2 differences". Cutover is blocked either way.
**Fix:** Keep the comparison against the legacy row. Rename the test to say what it covers, or add a second case that changes both values and states that two lines are expected. Optionally count distinct subjects, as the order-rows line does.
**Outcome:** fixed in 4052b10a (plan 17-20): the test says what it covers, and a second case expects two lines. Counting lines stays as it is

### IN-02: The account checks after a restore are incomplete

**File:** `docs/operations/legacy-cutover.md:267`
**Issue:** Item 5 covers deactivated accounts and changed passwords. A restore also undoes changed emails, changed roles, locks and new accounts. A restored old email address would receive that person's sign-in codes again. The site is also open (item 4) before any account is deactivated again.
**Fix:** Add: "also recheck email addresses, roles and locked accounts, and add again any account made after the backup". Do item 5 straight after item 4.
**Outcome:** fixed in af67466b (test) and 9e0f6752

### IN-03: Two details of the rebuild can fail on the day

**File:** `docs/operations/legacy-cutover.md:281` and `:288`
**Issue:** (1) Item 5 uses the script saved in step 2. If a later deploy added a database change, that script is older than the running code. (2) The command in item 9 has no quotes around the name values, so a two-word first name breaks it (the tool refuses, nothing is changed).
**Fix:** (1) Say "from the package of the commit that is deployed now", and save the script again after every later deploy. (2) Write `--first-name "<first name>" --last-name "<last name>"`.
**Outcome:** fixed in 9e0f6752; plan 17-07 repeats the script save after a later deploy

### IN-04: The practice can report a false mismatch

**File:** `docs/operations/legacy-cutover.md:177-189`
**Issue:** The counts are read at item 2, then there is a wait, then the pause. A quote request sent in that gap makes the drill's count differ. Item 6 also does not say to close any Claude app session that uses LocalDB first, which can block the drill in the owner's terminal. Both stop safely.
**Fix:** Do the wait first, read the counts, then pause at once. Say that a quote count that is higher by the new requests is explained. Add the close-the-session line that plan 17-07 already has for the day.
**Outcome:** fixed in 9e0f6752

---

_Reviewed: 2026-12-24T01:43:16-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
