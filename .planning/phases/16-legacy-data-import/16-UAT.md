---
status: testing
phase: 16-legacy-data-import
source: 16-01-SUMMARY.md, 16-02-SUMMARY.md, 16-03-SUMMARY.md, 16-04-SUMMARY.md, 16-05-SUMMARY.md, 16-06-SUMMARY.md, 16-07-SUMMARY.md, 16-08-SUMMARY.md, 16-09-SUMMARY.md, 16-10-SUMMARY.md, 16-11-SUMMARY.md, 16-12-SUMMARY.md, 16-13-SUMMARY.md, 16-14-SUMMARY.md, 16-15-SUMMARY.md, 16-16-SUMMARY.md, 16-17-SUMMARY.md, 16-18-SUMMARY.md, 16-19-SUMMARY.md, 16-20-SUMMARY.md, 16-21-SUMMARY.md, 16-22-SUMMARY.md, 16-23-SUMMARY.md, 16-24-SUMMARY.md, 16-25-SUMMARY.md, 16-26-SUMMARY.md, 16-27-SUMMARY.md, 16-28-SUMMARY.md, 16-29-SUMMARY.md, 16-30-SUMMARY.md, 16-31-SUMMARY.md, 16-32-SUMMARY.md, 16-33-SUMMARY.md, 16-34-SUMMARY.md, 16-35-SUMMARY.md, 16-36-SUMMARY.md
started: 2026-12-23T01:32:38-06:00
updated: 2026-12-23T08:38:56-06:00
created: 2026-12-23T01:32:38-06:00
mode: mvp
---

## Current Test
<!-- OVERWRITE each test - shows where we are -->

number: 1
name: Read the committed reconciliation summary
expected: |
  Open .planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md. It says "Result: pass". Orders are 91 and 91, order items 202 and 202, payments 155 and 152 with 3 explained, discounts 52 and 52, order expenses 266 and 266, and company expenses 189 and 189. Every row shows 0 unexplained and every sum says "match". You see counts only: no amount, name, email or order number.
awaiting: user response

## Tests

<!-- The owner's checks. Tests 4 to 6 carry results the owner already gave. -->

### 1. Read the committed reconciliation summary
expected: Open .planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md. It says "Result: pass". Orders are 91 and 91, order items 202 and 202, payments 155 and 152 with 3 explained, discounts 52 and 52, order expenses 266 and 266, and company expenses 189 and 189. Every row shows 0 unexplained and every sum says "match". You see counts only: no amount, name, email or order number.
result: [pending]

### 2. Read your private report
expected: Open the newest reconciliation-....md file in _local/legacy-migration/. It lists every row that was changed or left out, each with a reason. The 3 old images, the 5 old accounts and the 6 old money transfers are listed as left out on purpose, not missing. For a few orders you know, Total, Paid and Balance are right. Do this after the new reconcile run (P16-BL-04), because the earlier report leaves out 5 payments. Do not paste anything from this file: just say if it looks right.
result: [pending]

### 3. Approve the new messages
expected: The rehearsal script now stops before anything is dropped and says "The email in the Manager file is not a plain address. Nothing was dropped." or "The Manager file has extra punctuation at the end of the key: first-name. Nothing was dropped." The command that creates the first Manager says "First name must not end with a comma, semicolon, colon or quotation mark." and the same for the last name. The wording reads right to you (P16-BL-01).
result: [pending]

### 4. Timed rehearsal and sign-off
expected: You run the rehearsal on the real backup: two clean runs in a row and one interrupted run that resumes, each at 100% with zero unexplained differences, and you sign off the report.
result: pass
note: "Owner result on record: signed off on 2026-12-22 (16 D-126, 16-REHEARSAL-LOG.md)."

### 5. Look-only live dry run
expected: You run the dry run against the live database from your PC. It ends with exit code 0, 91 orders and 189 company expenses would be imported, 0 skipped, no warnings, and nothing is written.
result: pass
note: "Owner result on record: passed on 2026-12-23 (16-LIVE-DRY-RUN.md)."

### 6. The legacy restore is read-only
expected: Restore-LegacyReceipt.ps1 -Status says "CSPS_Legacy_Restore: present (read-only: yes)".
result: pass
note: "Owner result on record: pasted on 2026-12-23, after -MakeReadOnly."

<!-- Automated (not presented). -->

### 7. Cold start on an empty database
expected: The app builds, creates its database from the migrations alone, seeds it, starts and serves real pages.
result: pass
source: automated
note: "Full CI on commit 4da4b2dd (run 51221873518) built a new SQL Server database and ran Playwright against it. The commits after it are covered by the next CI run."

### 8. CompanyExpenses has a nullable LegacyId with a filtered unique index, added by the AddCompanyExpenseLegacyId migration
expected: CompanyExpenses has a nullable LegacyId with a filtered unique index, added by the AddCompanyExpenseLegacyId migration
result: pass
source: automated
coverage_id: 16-01 D1

### 9. CompanyExpense.Import carries the legacy id and the four stamp values, relaxes only the future-date rule and never cuts text
expected: CompanyExpense.Import carries the legacy id and the four stamp values, relaxes only the future-date rule and never cuts text
result: pass
source: automated
coverage_id: 16-01 D2

### 10. An audit entry about a legacy order (ORD-yyyy-L0000) keeps its order number; delete, restore and permanent-delete entries are no longer dropped
expected: An audit entry about a legacy order (ORD-yyyy-L0000) keeps its order number; delete, restore and permanent-delete entries are no longer dropped
result: pass
source: automated
coverage_id: 16-02 D1

### 11. The counter path still refuses every L number
expected: The counter path still refuses every L number
result: pass
source: automated
coverage_id: 16-02 D2

### 12. The holder reads Legacy import as recorder, last changer, status changer and audit actor, and Legacy / unassigned on Received by and Paid by
expected: The holder reads Legacy import as recorder, last changer, status changer and audit actor, and Legacy / unassigned on Received by and Paid by
result: pass
source: automated
coverage_id: 16-02 D3

### 13. A marked record keeps its legacy creator, created time, updater and updated time only with an active scope; with the scope off the save is refused and nothing is written; an unmarked record is stamped from the actor and clock either way
expected: A marked record keeps its legacy creator, created time, updater and updated time only with an active scope; with the scope off the save is refused and nothing is written; an unmarked record is stamped from the actor and clock either way
result: pass
source: automated
coverage_id: 16-07 D1

### 14. The server never names ImportedAttribution, never implements IImportStampScope, only NoImportStampScope implements it under src, and the running API resolves only the inactive scope
expected: The server never names ImportedAttribution, never implements IImportStampScope, only NoImportStampScope implements it under src, and the running API resolves only the inactive scope
result: pass
source: automated
coverage_id: 16-07 D2

### 15. Forged legacy id, marker and attribution in a create body are ignored for company expenses, orders and money transfers; SEC-08 carries the D-40 amendment
expected: Forged legacy id, marker and attribution in a create body are ignored for company expenses, orders and money transfers; SEC-08 carries the D-40 amendment
result: pass
source: automated
coverage_id: 16-07 D3

### 16. An imported order, item and payment each hold their own creator, created time, updater and updated time, marked import-stamped, with milliseconds kept and offset zero
expected: An imported order, item and payment each hold their own creator, created time, updater and updated time, marked import-stamped, with milliseconds kept and offset zero
result: pass
source: automated
coverage_id: 16-08 D1

### 17. Payment amount, date, method, receiver and order link come through unchanged when a stamp is added
expected: Payment amount, date, method, receiver and order link come through unchanged when a stamp is added
result: pass
source: automated
coverage_id: 16-08 D2

### 18. Discounts, refunds and order expenses carry their stamps by position; mismatched lists, part stamps without an order stamp and invalid stamps are refused
expected: Discounts, refunds and order expenses carry their stamps by position; mismatched lists, part stamps without an order stamp and invalid stamps are refused
result: pass
source: automated
coverage_id: 16-08 D3

### 19. Order 42 dated in Manila 2025 gets ORD-2025-L0042, 12345 keeps five digits, the year follows the Manila date at the new-year boundary, and orders 41 and 42 with the same name and date both map to different numbers
expected: Order 42 dated in Manila 2025 gets ORD-2025-L0042, 12345 keeps five digits, the year follows the Manila date at the new-year boundary, and orders 41 and 42 with the same name and date both map to different numbers
result: pass
source: automated
coverage_id: 16-11 D1

### 20. Payer text of 500 characters is kept in the payment note and 501 is a rejected row; a kept and a deleted payment give a Cash payment and one note line; blank PaidTo gives the holder and blank PaidBy gives no note; non-ASCII payer text is kept exactly; money zeros are listed as transformed and a nonzero extra decimal is rejected
expected: Payer text of 500 characters is kept in the payment note and 501 is a rejected row; a kept and a deleted payment give a Cash payment and one note line; blank PaidTo gives the holder and blank PaidBy gives no note; non-ASCII payer text is kept exactly; money zeros are listed as transformed and a nonzero extra decimal is rejected
result: pass
source: automated
coverage_id: 16-11 D2

### 21. Every record kind gets the approved creator and times; 16 D-36 (name without time, time without name, neither); ties get one millisecond each in legacy id order; one status row at the latest part time
expected: Every record kind gets the approved creator and times; 16 D-36 (name without time, time without name, neither); ties get one millisecond each in legacy id order; one status row at the latest part time
result: pass
source: automated
coverage_id: 16-11 D3

### 22. The P9 note lines read exactly as approved, and notes over 2000 characters after the lines are a rejected row
expected: The P9 note lines read exactly as approved, and notes over 2000 characters after the lines are a rejected row
result: pass
source: automated
coverage_id: 16-11 D4

### 23. LegacyPeople exposes the pairs (with the match rule) and the counts, gives a deleted account its own reason key, and the parity test asserts every input
expected: LegacyPeople exposes the pairs (with the match rule) and the counts, gives a deleted account its own reason key, and the parity test asserts every input
result: pass
source: automated
coverage_id: 16-11 D5

## Summary

total: 23
passed: 20
issues: 0
pending: 3
skipped: 0
blocked: 0

## Gaps

[none yet]
