---
phase: 17-legacy-data-cutover
created: 2026-12-24T01:43:16-06:00
updated: 2026-12-27T04:18:12-06:00
reviewed: 2026-12-24T01:43:16-06:00
depth: standard
files_reviewed: 30
files_reviewed_list:
  - tools/Csps.LegacyMigration/Reconciliation/SampleOrders.cs
  - tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs
  - tests/Csps.LegacyMigration.Tests/SampleOrdersTests.cs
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
  - tools/Csps.LegacyMigration/Reconciliation/RowMultiset.cs
  - tools/Csps.LegacyMigration/Reconciliation/ReconcileCommand.cs
  - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
  - tools/Csps.LegacyMigration/Program.cs
  - tests/Csps.LegacyMigration.Tests/EndToEndTests.cs
  - tests/Csps.LegacyMigration.Tests/ReconcileAgreementTests.cs
  - tests/Csps.LegacyMigration.Tests/ReconcileStaffMatchTests.cs
  - tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs
  - tests/Csps.LegacyMigration.Tests/ReportTests.cs
  - tests/Csps.LegacyMigration.Tests/TargetGuardTests.cs
  - tests/Csps.LegacyMigration.Tests/ToolHarness.cs
  - docs/operations/legacy-rehearsal.md
findings:
  critical: 0
  warning: 8
  info: 7
  total: 15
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
**Outcome:** fixed: the owner chose a second copy and the upload before the deletion (17 D-24, 2026-12-24)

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

## Waves 3 and 4

**Reviewed:** 2026-12-24T03:26:34-06:00
**Depth:** standard
**Range:** `2e4f4d9e..8d410954`
**Status:** issues_found

**Files:**

- `tools/Csps.LegacyMigration/Reconciliation/`: `AttributionComparison.cs`, `RowMultiset.cs`, `OrderRowComparison.cs`, `CspsSide.cs`, `ReconcileCommand.cs`
- `tools/Csps.LegacyMigration/`: `Hosting/MigrationSeams.cs`, `Program.cs`, `Reports/CommittedSummary.cs`
- `tests/Csps.LegacyMigration.Tests/`: `EndToEndTests.cs`, `ReconcileAgreementTests.cs`, `ReconcileAttributionTests.cs`, `ReconcileStaffMatchTests.cs`, `ReconcileTestSides.cs`, `ReconcilerIndependenceTests.cs`, `ReportTests.cs`, `TargetGuardTests.cs`, `ToolHarness.cs`
- `tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs`
- `docs/operations/`: `legacy-rehearsal.md`, `legacy-cutover.md` (the changes in this range)

### Summary

No blocker was found. There is one warning and one note, both about words in the guides and about an unusual setup. No fault was found in the people and times check itself.

Checked and found sound:

- **Wrong or swapped person or time that would still pass:** none found. Missing or extra rows fail on the count check. Rows inside an order are compared with and without their text, and the order row and text checks cover the other values. Company expenses are paired by a legacy id that the database keeps unique.
- **Correct import that would fail:** none found. The expected values agree with the table in 17-RESEARCH section 1 and with the import's rules, the tie step included.
- **Null dates and duplicate legacy ids:** a missing date gives a difference or leaves the order to the other checks. It does not stop the run.
- **Summary files:** no run writes the signed Phase 16 file. The resolved target picks the rehearsal or the live file. One narrow case is IN-05.
- **Privacy:** the new lines hold counts and field names only. The two new database words do not hide a clash, because the summary prints them anyway and only a value that is exactly one of them is skipped.
- **Shared code with the import:** none added. The check reads raw legacy rows and domain constants.
- **Tests:** no changed test was found that cannot fail.

No build or test was run (read-only review).

### Warnings

#### WR-04: A quote request during the practice leaves no way to a passing drill

**File:** `docs/operations/legacy-cutover.md:178`, also `:212`, `:227` and `:268`
**Issue:** Step 5 item 3 now says that a quote request arriving between the count and the pause makes the drill count one more, and that this is "explained". The drill compares the count exactly and then says "Needs attention" (`tools/scripts/Restore-BackupDrill.ps1:456`). The guide gives no way on from there. The "Stop if" line says to open the site, and "The undo" item 3 and Route B item (a) need "Overall: All checks passed" for this very file.
**Failure case:** One quote request arrives in the gap. The drill fails on the quote count. The backup is never proven under the guide's own rule, so the practice stops. If the written count is kept, the count after the restore (`:268`) is also one higher than written.
**Fix:** In item 3 say: "If only the quote count differs, by exactly the new requests, run the drill again with that number and `-Replace`. Write the new number down as the count of this backup." Keep the stop for any other mismatch.
**Outcome:** fixed in 96771204 (test) and f1892c14

### Info

#### IN-05: "Database: live" means "another server name", not "the live database"

**File:** `tools/Csps.LegacyMigration/Program.cs:185-190`; `tools/Csps.LegacyMigration/Guards/TargetGuard.cs:227-228`; `docs/operations/legacy-rehearsal.md:212`
**Issue:** A target counts as this PC only when its server text is exactly the LocalDB instance name (letter case ignored). The guide says a `--live` connection that points at this PC counts as a rehearsal. The test covers only that one spelling (`TargetGuardTests.ALiveStringThatPointsAtThisPcStaysARehearsal`). `reconcile` also asks for no typed database name.
**Failure case:** A `--live` string that names a server on this PC another way (`localhost`, a named pipe) with encryption on, or any other remote database such as a newly made or restored copy on the host, writes `17-RECONCILIATION-SUMMARY.md` with `Database: live`. It can replace the live record that was signed off. The change would show in git before a commit.
**Fix:** Say in the guide that only the LocalDB instance name counts as this PC, and that after the sign-off `reconcile --live` is not run again without saving the signed file. Changing what the guard treats as this PC is the owner's call.
**Outcome:** fixed in f1892c14: the guide says which name counts as this PC, and warns against a new live reconcile after sign-off. The guard is unchanged

## Waves 5 and 6

**Reviewed:** 2026-12-24T04:16:00-06:00
**Depth:** standard
**Range:** `8d410954..e39e3089`
**Status:** issues_found

**Files:**

- `tools/Csps.LegacyMigration/`: `Reconciliation/SampleOrders.cs`, `Reconciliation/RowComparison.cs`, `Reports/PrivateReport.cs`
- `tests/Csps.LegacyMigration.Tests/`: `SampleOrdersTests.cs`, `ReportTests.cs`
- `tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs`
- `docs/operations/`: `legacy-cutover.md`, `legacy-rehearsal.md`

### Summary

No blocker was found. There are four warnings and two notes. All four warnings are places where the page can send the owner the wrong way on or after the day.

Checked and found sound:

- **Error count command:** the server writes its log with `CompactJsonFormatter`, so an error line holds `"@l":"Error"` or `"@l":"Fatal"`, as the command expects.
- **Commands:** the script parameters, workflow actions and tool verbs on the page exist. The CI package holds `csps-migrations.sql` where step 2 looks for it.
- **Tool sentences:** no quoted line was found that the tool does not print.
- **Sample orders and privacy:** the order numbers go only to the private report. None reaches the screen or the committed summary.
- **Tests:** no new test was found that cannot fail.

No build or test was run (read-only review).

### WR-05: A command typed without `--live` reads as success, and the stop table can turn it into an undo

**File:** `docs/operations/legacy-cutover.md:569` and `:579`, also `:433-441`, `:457-474` and `:480-486`; `tools/Csps.LegacyMigration/Program.cs:152-164`; `tools/Csps.LegacyMigration/Importing/ImportCommand.cs:74-84` and `:248-252`
**Issue:** Without `--live`, the tool runs on the rehearsal database, which still holds the full rehearsal import. `import` then prints `This database already holds the full legacy import.` and ends with 2, before it looks for a dry run receipt. Row 569 says "Everything is in. Go on to step 11", and `:579` says the import counts as started. `reconcile` without `--live` can pass with the same numbers as a live pass and prints both `Written:` lines. Neither the screen nor the private report says which database was used. No step checks for the target lines or for `Database: live`.
**Failure case:** The owner types `import` without `--live`. No hidden prompt shows. The row for the sentence on screen says everything is in, so step 11 runs. A correct `reconcile --live` then compares an empty live database and says `Cutover is blocked`. Row 571 orders the undo: a restore of the live database (or a delete and a new one, on Route B) for a run that wrote nothing. If `--live` is left out of the reconcile too, the rehearsal result is taken as the live proof until the sample orders are not found.
**Fix:** In row 569 add: "Only if the two `Target` lines showed above it. If they did not, you left out `--live`: the live database was not touched. Type the command again. This does not use up the resume." Say the same in `:579`. In step 11 add to "Stop if": no hidden prompt or no `Target` lines means the command ran on the PC, so run it again with `--live`. In step 12, before the sign-off, have Claude confirm that `17-RECONCILIATION-SUMMARY.md` says `Database: live` and was written by this run. A code change would help too: print the `Database:` line on the screen and in the private report.
**Outcome:** fixed in baaf53bb (test) and 2cc03538

### WR-06: Step 14 does not say that the Orders page hides old orders, so sample orders look missing

**File:** `docs/operations/legacy-cutover.md:524`, also `:667`; `web/src/modules/admin/hooks/useOrdersListParams.ts:45`; `src/Csps.Infrastructure/Orders/OrderReader.cs:105-125`
**Issue:** The Orders page opens on "Active + recent". It hides orders that were completed or cancelled more than 30 days ago. A search runs inside that filter, so typing such an order number finds nothing. Imported orders keep their old status dates, so finished old samples, such as the oldest, are hidden. Step 14 only says to open each order in the staff pages.
**Failure case:** The owner searches for the first sample number and gets no result. It looks like a lost order. The owner follows "Stop if" and does not say yes, or says no in step 15, and the undo throws away a correct import. All this time the site stays open.
**Fix:** In step 14 add: "On the Orders page, set Status to All statuses first. Then search for the order number." Add a doc fact for it, as for step 4.
**Outcome:** fixed in baaf53bb (test) and 2cc03538

### WR-07: Ctrl+C at a prompt counts as a stop and can force the undo

**File:** `docs/operations/legacy-cutover.md:565` and `:568`, also `:553` and `:579`; `tools/Csps.LegacyMigration/Program.cs:153-156`, `:174-176` and `:199-204`
**Issue:** Ctrl+C at `Connection string (hidden):` or at `Type the database name to continue:` ends with exit code 1, `The run was cancelled. Nothing partial was written`, then `The run was in the step "starting"`. Nothing was read or written. Row 565 treats every cancelled import as a stop: use the one resume, or undo if it is used. Ruling 17 D-21 says only a resume that really ran and stopped counts.
**Failure case:** During the resume the owner sees that the wrong string was pasted and presses Ctrl+C at the database name prompt instead of Enter. Row 565 says the resume is now used, so the undo follows. A first import cancelled the same way counts as started and uses up the resume.
**Fix:** In row 565 add: "If the next line names the step "starting", you stopped at a prompt. Nothing was read or written. Type the command again. This does not use up the resume (17 D-21)." Add the same exception to `:579`.
**Outcome:** fixed in baaf53bb (test) and 2cc03538

### WR-08: The watch can skip log files that hold errors

**File:** `docs/operations/legacy-cutover.md:658`; `src/Csps.Server/Logging/LogFileSettings.cs:48-52`
**Issue:** Each check downloads the `csps-<date>.json` files "from the day of your last check up to today". Two gaps follow.

1. The date in the file name is the host's local date. The host's time zone is not recorded. If the host is behind Manila, as a server set to US time would be, the file of the day before is still being written after a morning check. The next check starts one date later and never downloads it again.
2. A full file rolls over at 10 MB to a name such as `csps-<date>_001.json`. That does not match `csps-<date>.json`.

**Failure case:** The host is on US time. The owner checks at 9 in the morning. An error three hours later goes into the file dated the day before. The next check skips that file, and the watch can close with 0 errors. The hours right after the import can be missed the same way, because day 1 starts at day 0.
**Fix:** Say: "download every `csps-*.json` file dated from the day before your last check up to the newest one, also those ending in `_001` and so on". For day 1, start one day before day 0. The page already allows a line to be counted twice.
**Outcome:** fixed in baaf53bb (test) and 2cc03538

### IN-06: A sample case with no fitting order is left out without a word

**File:** `tools/Csps.LegacyMigration/Reconciliation/SampleOrders.cs:57-60`; `tools/Csps.LegacyMigration/Reports/PrivateReport.cs:312-329`
**Issue:** `Take` returns when no order fits a case. The report then lists its orders with no hint that, for example, none of them has a deleted payment. 17 D-06 names these cases. A wrong legacy flag or an empty lookup would look the same as a full list. With the expected real data each case should find an order.
**Fix:** Keep the names of the cases that found no order and print them under the table, for example "No order fits: has a deleted payment kept as a note."
**Outcome:** deferred: the known counts show discounts, deleted payments and expenses in the real data (an unpaid balance is not confirmed yet), the Why column shows which cases are covered, and the owner checks them in the rehearsal (plan 17-08, Task 2). Take it up if the rehearsal report misses a case

### IN-07: No instruction if the counts are wrong after a restore

**File:** `docs/operations/legacy-cutover.md:268` and `:585-587`
**Issue:** Item 6 says the counts must equal the counts written with the backup, but not what to do if they do not. "After an undo on the day" covers only the case where the counts are right. By then item 4 has already opened the site.
**Fix:** Add to item 6: "If they differ by more than new quote requests, put the holding page up again and tell Claude. Do not start another try."
**Outcome:** fixed in baaf53bb (test) and 2cc03538

## Review of plans 17-25 to 17-33

Two reviewers read the range 6013899c..dc4f7155 on 2026-12-27: one the tool and its tests, one the guides, the rehearsal script and the doc tests. Neither found a way to double or lose a transfer, an order or an expense. No name, email or amount was found on the screen, in a log or in a tracked file, and `rehearsal-admins` cannot reach another database.

### CR-01: The runbook expects 952 compared records, and a good import now shows another number

legacy-cutover.md steps 11 and 12. The 6 transfers are now compared too, so the owner could stop a good import.

**Outcome:** deferred to plan 17-35: the new number is taken from the new rehearsal, never guessed. No day is named before that plan is done.

### WR-09: A resume after an account was replaced splits one person's records over two accounts

TargetFacts and OrderImporter skip saved records by number only. The reconcile would catch it, the import did not.

**Outcome:** fixed (4e115d4d, 8cc23de0): the run is refused before a write. The runbook forbids a change of accounts between a stop and its resume.

### WR-10: The test for two runs at once could pass without the lock

TransferResumeTests waited one second.

**Outcome:** fixed (53dc17ec): the first run waits until the second one stands at the lock. With the lock line taken out once, the test failed.

### WR-11: The import goes on with TrustServerCertificate=True

Step 10 did not say what a warning line means.

**Outcome:** fixed (568da553): step 10 says to stop at the prompt.

### WR-12: The live report can be compared with the wrong rehearsal report

Several reports exist, and the time in the file name is UTC.

**Outcome:** fixed (568da553): the owner writes down the name of the report they sign.

### WR-13: Other answers of -MakeReadOnly had no action

One of them ends with exit code 0.

**Outcome:** fixed (568da553).

### WR-14: Step 7 took the accounts of an earlier try to be inactive

They can still be active, and the button names were not the real ones.

**Outcome:** fixed (568da553).

### WR-15: A placeholder left in a private file passed as a name

The email rule refused angle brackets, the name rule did not.

**Outcome:** fixed (49fe6a3e, 098a9b47): both files are refused before anything is dropped.

### WR-16: The record tests accept the old sign-off, 17 D-22

LegacyCutoverRecordTests asks for any ruling with "signed off".

**Outcome:** deferred to plan 17-35, which adds the test for the new sign-off. Plans 17-13 and 17-22 check the ruling number by command.

### IN-08: One refusal did not say that the audit entry is missing

ImportCommand returned too early.

**Outcome:** fixed (34727ab8, e5c8b47f).

### IN-09: The money on hand check did not read refunds

The import makes none, but the site's figure subtracts them.

**Outcome:** fixed (d3e85aca, 5a3ce9e8): a refund on an imported order is a difference.

### IN-10: The rounding list left out the transfers

Reconciler. A changed amount failed anyway.

**Outcome:** fixed (2f50a286, 4e4a4238).

### IN-11: Old transfers removed for good come back once with a new import

The tool has no row left to know them by.

**Outcome:** no change: it needs another live import, which the runbook forbids, and the dry run shows it first.

### IN-12: "Nothing was written" tests missed some tables

Transfers and users were not counted.

**Outcome:** fixed (9cce4681).

### IN-13: An Admins file with the Manager's email stopped only after the drop

Only practice databases are dropped.

**Outcome:** fixed (055d445c, 86bde60f): the file check finds it first.

### IN-14: A comment in src is out of date

MoneyTransfer.cs says that the tool does not call Import.

**Outcome:** deferred to the next change in src: a change there means a new scan and a new deploy.

### IN-15: Small gaps in the three guides

What to paste, look only on the Transfers page, three refusals that a new dry run fixes, a closed window, three missing sentences, where the old emails are, exit code 1 of the Admins step, the rehearsal summary written over, the masked target lines.

**Outcome:** fixed (568da553).

### IN-16: Three doc tests could pass with a wrong page

Pieces searched anywhere, "active" found inside "inactive", one old phrase only.

**Outcome:** fixed (e0170f7d, 568da553).

New sentences of the tool that no ruling holds yet: the refusal of WR-09, the refund line of IN-09 (private report only), and the same-email refusal of IN-13. The owner is told with the rehearsal steps.
