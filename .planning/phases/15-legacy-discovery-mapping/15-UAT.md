---
status: complete
phase: 15-legacy-discovery-mapping
source: 15-01-SUMMARY.md, 15-02-SUMMARY.md, 15-03-SUMMARY.md, 15-04-SUMMARY.md, 15-05-SUMMARY.md, 15-06-SUMMARY.md, 15-07-SUMMARY.md, 15-08-SUMMARY.md, 15-09-SUMMARY.md, 15-10-SUMMARY.md, 15-11-SUMMARY.md, 15-12-SUMMARY.md, 15-13-SUMMARY.md, 15-14-SUMMARY.md, 15-15-SUMMARY.md, 15-16-SUMMARY.md, 15-17-SUMMARY.md, 15-18-SUMMARY.md, 15-19-SUMMARY.md
started: 2026-12-12T08:17:07-06:00
updated: 2026-12-12T14:26:25.361Z
created: 2026-12-12T08:17:07-06:00
mode: mvp
---

## Current Test

[testing complete]

## Tests

<!-- User flow (MVP section a): run first. If one fails, the technical checks do not run. -->

### 1. Read the schema record
expected: Open .planning/LEGACY-SCHEMA.md. It lists all 17 legacy tables with row counts, then every column with its type, keys and links, value shapes, how records name people, user account counts, anomalies with counts and image storage. You see no real customer or staff name, phone number, email or peso amount anywhere in it.
result: pass

### 2. Read the mapping
expected: Open .planning/LEGACY-MAPPING.md. It has one section for each of the 17 legacy tables, and every column says where it goes in CSPS or why it is dropped. The Value rules section gives the order number form ORD-{Manila year}-L{legacy id}, the Manila date rule and the totals rule, and the Received by (MIG-09) and Paid by (MIG-10) rules are there.
result: pass

### 3. Your approval is on record
expected: The Approval section at the end of LEGACY-MAPPING.md says you approved it on 2026-12-11 (D-55). Every proposal (P1 to P10) and open question (Q1 to Q17) shows the ruling that settled it, and it states that no import code, migration or schema change existed at approval.
result: pass

### 4. Approved wording reached the roadmap and requirements
expected: The wording you approved in "Proposed roadmap and requirement wording" now appears in .planning/ROADMAP.md (Phase 16 onward) and .planning/REQUIREMENTS.md. One row, Phase 16 success criterion 2, was skipped on purpose because the quoted text did not match the file (two bullets, not one line); it either still reads as before or was fixed later.
result: pass

### 5. Private files stay private
expected: _local/legacy-discovery/ holds the facts files, the people pairs, the balance preview, the unfinished orders list and the review summary. Real names and amounts appear only in the people-pairs, balance-preview and unfinished-orders files. None of these files shows up in git (git status is clean for _local).
result: pass

<!-- Technical checks (MVP section b): deferred, run only after the user flow passes. -->

### 6. Restore state check
expected: Run powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -Status. It prints one line saying CSPS_Legacy_Restore exists and is read-only, and changes nothing.
result: pass

### 7. Fresh schema run matches the model
expected: Run dotnet run --project tools/Csps.LegacyFitCheck -- schema. It exits 0, prints Tables: 17 and writes a new schema-facts file under _local/legacy-discovery/. In that file the model coverage shows Unknown tables 0, Unknown columns 0, Missing columns 0, and write evidence unchanged.
result: pass

### 8. Fit check still passes
expected: Run dotnet run --project tools/Csps.LegacyFitCheck with no verb. The Phase 7.1 fit check still exits 0, showing the original model was not broken by the new discovery model.
result: pass
note: "Run 2026-12-12: exit 0, 91 orders and 189 company expenses checked, summary written. Findings 1340, up from 1249 in the 07.1-10 run (2026-10-29); the change is not explained in any phase record."

<!-- Automated (coverage blocks, not presented). -->

### 9. schema verb reads the catalog of the restore only and writes one counts-only facts file under _local/legacy-discovery
expected: schema verb reads the catalog of the restore only and writes one counts-only facts file under _local/legacy-discovery
result: pass
source: automated
coverage_id: 15-01 D1

### 10. Ordering, empty tables, changed-restore failure and no read values in the facts file
expected: Ordering, empty tables, changed-restore failure and no read values in the facts file
result: pass
source: automated
coverage_id: 15-01 D2

### 11. Only no arguments or exactly schema is accepted; every other list exits 64 before any connection
expected: Only no arguments or exactly schema is accepted; every other list exits 64 before any connection
result: pass
source: automated
coverage_id: 15-01 D3

### 12. Every runner holds a read transaction and never commits it, covering later runners without edits
expected: Every runner holds a read transaction and never commits it, covering later runners without edits
result: pass
source: automated
coverage_id: 15-01 D4

### 13. The facts file has a Model coverage section, and a column added to or dropped from a restore shows up by name
expected: The facts file has a Model coverage section, and a column added to or dropped from a restore shows up by name
result: pass
source: automated
coverage_id: 15-05 D2

### 14. The discovery context refuses SaveChanges, bulk update, bulk delete and raw SQL and changes nothing
expected: The discovery context refuses SaveChanges, bulk update, bulk delete and raw SQL and changes nothing
result: pass
source: automated
coverage_id: 15-05 D3

### 15. The plan 15-01 facts keep running on FakeLegacyDatabase and still pass
expected: The plan 15-01 facts keep running on FakeLegacyDatabase and still pass
result: pass
source: automated
coverage_id: 15-05 D4

### 16. The live-copy guard allows only CSPS_RestoreDrill on LocalDB or a disposable CSPS_Test database, and refuses CSPS_Dev, CSPS_E2E, BetsLLC_*, master, CSPS_Legacy_Restore, blank names, other servers, AttachDBFilename and Failover Partner with a fixed sentence
expected: The live-copy guard allows only CSPS_RestoreDrill on LocalDB or a disposable CSPS_Test database, and refuses CSPS_Dev, CSPS_E2E, BetsLLC_*, master, CSPS_Legacy_Restore, blank names, other servers, AttachDBFilename and Failover Partner with a fixed sentence
result: pass
source: automated
coverage_id: 15-07 D1

### 17. A3: a CspsDbContext with ReadOnlyCommandGuard runs the real staff reader without a guard refusal, and refuses every write
expected: A3: a CspsDbContext with ReadOnlyCommandGuard runs the real staff reader without a guard refusal, and refuses every write
result: pass
source: automated
coverage_id: 15-07 D2

### 18. review writes one counts-only, privacy-checked summary with Legacy users and CSPS staff counts, and fails with no file when the restore changes during the run
expected: review writes one counts-only, privacy-checked summary with Legacy users and CSPS staff counts, and fails with no file when the restore changes during the run
result: pass
source: automated
coverage_id: 15-07 D3

### 19. The summary says yes or no for the Legacy holder, Cash and both Others, and absent, present or present and retired for Garments
expected: The summary says yes or no for the Legacy holder, Cash and both Others, and absent, present or present and retired for Garments
result: pass
source: automated
coverage_id: 15-07 D4

### 20. Program accepts exactly none, schema or review; every other list is a usage error before any connection; ReviewRunner is covered by the plan 15-01 runner scan with no edit to that test
expected: Program accepts exactly none, schema or review; every other list is a usage error before any connection; ReviewRunner is covered by the plan 15-01 runner scan with no edit to that test
result: pass
source: automated
coverage_id: 15-07 D5

### 21. Every column of every table has a counts-only shape: rows, nulls, blanks, longest text, edge spaces, more than two decimals, negatives, zeros, time part, Manila day shift, earliest and latest year, true count; an empty table is still listed
expected: Every column of every table has a counts-only shape: rows, nulls, blanks, longest text, edge spaces, more than two decimals, negatives, zeros, time part, Manila day shift, earliest and latest year, true count; an empty table is still listed
result: pass
source: automated
coverage_id: 15-08 D1

### 22. The date-shift count is exact at the boundary: 15:59:59 is the same Manila day, 16:00:00 the next, and the count matches LegacyDates for every hour
expected: The date-shift count is exact at the boundary: 15:59:59 is the same Manila day, 16:00:00 the next, and the count matches LegacyDates for every hour
result: pass
source: automated
coverage_id: 15-08 D3

### 23. Person columns are counted by how they name people (user name, display name, blank, other) and user accounts are counted per role and by settings, with no name or secret in the file
expected: Person columns are counted by how they name people (user name, display name, blank, other) and user accounts are counted per role and by settings, with no name or secret in the file
result: pass
source: automated
coverage_id: 15-08 D4

### 24. Secret columns show rows and null counts only, their values are never read, and a read value that appears in the facts stops the run with exit 1 and no file
expected: Secret columns show rows and null counts only, their values are never read, and a read value that appears in the facts stops the run with exit 1 and no file
result: pass
source: automated
coverage_id: 15-08 D5

### 25. Orphan child rows are counted per table (items, payments, discounts, images, order-linked expenses) and reach the facts file
expected: Orphan child rows are counted per table (items, payments, discounts, images, order-linked expenses) and reach the facts file
result: pass
source: automated
coverage_id: 15-10 D1

### 26. Orders sharing an exact date (groups and orders), orders with a later child date, child rows dated before their order, and discounts with no date are counted
expected: Orders sharing an exact date (groups and orders), orders with a later child date, child rows dated before their order, and discounts with no date are counted
result: pass
source: automated
coverage_id: 15-10 D2

### 27. Deleted rows per table with a deleted flag, items done, completed orders with a stored balance, items and orders per order type row, payments with no method, company and order expenses, transfers, blank sides and same person on both sides are counted
expected: Deleted rows per table with a deleted flag, items done, completed orders with a stored balance, items and orders per order type row, payments with no method, company and order expenses, transfers, blank sides and same person on both sides are counted
result: pass
source: automated
coverage_id: 15-10 D3

### 28. Image storage is described by counts only; a sentinel cloud name, path and public id never reach the facts file, and a cloud name the file would print stops the run with no file
expected: Image storage is described by counts only; a sentinel cloud name, path and public id never reach the facts file, and a cloud name the file would print stops the run with no file
result: pass
source: automated
coverage_id: 15-10 D4

### 29. Every column of every table has its type, nullability, length, precision, scale and position in the facts, in position order, and an empty table still lists its columns
expected: Every column of every table has its type, nullability, length, precision, scale and position in the facts, in position order, and an empty table still lists its columns
result: pass
source: automated
coverage_id: 15-15 D1

### 30. The facts say the compatibility level and whether the restore is read-only, and render the Columns section
expected: The facts say the compatibility level and whether the restore is read-only, and render the Columns section
result: pass
source: automated
coverage_id: 15-15 D2

### 31. -Status prints one state line, reads only master.sys.databases for the fixed name and changes nothing
expected: -Status prints one state line, reads only master.sys.databases for the fixed name and changes nothing
result: pass
source: automated
coverage_id: 15-15 D3

### 32. Credential columns are marked, have no row property, and are named in no other tool file
expected: Credential columns are marked, have no row property, and are named in no other tool file
result: pass
source: automated
coverage_id: 15-16 D2

### 33. The 18 who-and-when columns are marked as person columns
expected: The 18 who-and-when columns are marked as person columns
result: pass
source: automated
coverage_id: 15-16 D3

### 34. Every table reads back on the fake restore with money and dates exact, and the four empty Identity tables are modeled with 0 rows
expected: Every table reads back on the fake restore with money and dates exact, and the four empty Identity tables are modeled with 0 rows
result: pass
source: automated
coverage_id: 15-16 D4

### 35. D-07 pseudonyms are numbered in ordinal order of the legacy user id, and matching goes email, then user name, then display name; blank values never match; unmatched users go to the Legacy holder
expected: D-07 pseudonyms are numbered in ordinal order of the legacy user id, and matching goes email, then user name, then display name; blank values never match; unmatched users go to the Legacy holder
result: pass
source: automated
coverage_id: 15-17 D1

### 36. An account two legacy users would both get, or two accounts one user could mean, is marked ambiguous and merged with nobody
expected: An account two legacy users would both get, or two accounts one user could mean, is marked ambiguous and merged with nobody
result: pass
source: automated
coverage_id: 15-17 D2

### 37. D-08 role rule: Company to Manager, Employee to Admin, Admin to any staff role pass; any other matched pair, and a matched user with no legacy role, is flagged
expected: D-08 role rule: Company to Manager, Employee to Admin, Admin to any staff role pass; any other matched pair, and a matched user with no legacy role, is flagged
result: pass
source: automated
coverage_id: 15-17 D3

### 38. The real pairs go only to _local/legacy-discovery/people-pairs-{stamp}.md; the summary lists pseudonyms and role words only and holds no name or email; the console shows counts and paths only
expected: The real pairs go only to _local/legacy-discovery/people-pairs-{stamp}.md; the summary lists pseudonyms and role words only and holds no name or email; the console shows counts and paths only
result: pass
source: automated
coverage_id: 15-17 D4

### 39. Owner overrides parse strictly, are applied on the next run and counted, and are never printed; a bad line, an unknown email, an unknown number or a linked overrides file fails by line number or a fixed sentence with no files written
expected: Owner overrides parse strictly, are applied on the next run and counted, and are never printed; a bad line, an unknown email, an unknown number or a linked overrides file fails by line number or a fixed sentence with no files written
result: pass
source: automated
coverage_id: 15-17 D5

### 40. D-11 / D-12 / D-13: each staff member's money on hand now (live copy, ledger reader) and after adding legacy payments received, order and company expenses paid and transfers, with no opening balance, using the ledger formula only; decimal with no rounding
expected: D-11 / D-12 / D-13: each staff member's money on hand now (live copy, ledger reader) and after adding legacy payments received, order and company expenses paid and transfers, with no opening balance, using the ledger formula only; decimal with no rounding
result: pass
source: automated
coverage_id: 15-18 D1

### 41. D-07 / D-11: legacy money credits only people pairs; unknown, blank, ambiguous and unmatched people go to the Legacy holder; deleted payments and money of deleted orders are left out and counted
expected: D-07 / D-11: legacy money credits only people pairs; unknown, blank, ambiguous and unmatched people go to the Legacy holder; deleted payments and money of deleted orders are left out and counted
result: pass
source: automated
coverage_id: 15-18 D2

### 42. RESEARCH Q6: transfers whose two sides both resolve to the Legacy holder are counted as skipped; the others are counted
expected: RESEARCH Q6: transfers whose two sides both resolve to the Legacy holder are counted as skipped; the others are counted
result: pass
source: automated
coverage_id: 15-18 D3

### 43. Edge (ambiguity): a person value that is a legacy display name resolves only when exactly one legacy user has it; otherwise the money goes to the holder
expected: Edge (ambiguity): a person value that is a legacy display name resolves only when exactly one legacy user has it; otherwise the money goes to the holder
result: pass
source: automated
coverage_id: 15-18 D4

### 44. Amounts and names appear only in the private _local preview; the summary holds counts only (no amount, no peso sign), passes PrivacySelfCheck, and the console prints counts and paths only
expected: Amounts and names appear only in the private _local preview; the summary holds counts only (no amount, no peso sign), passes PrivacySelfCheck, and the console prints counts and paths only
result: pass
source: automated
coverage_id: 15-18 D5

### 45. No money record is saved: the live context refuses writes and the review changes neither copy
expected: No money record is saved: the live context refuses writes and the review changes neither copy
result: pass
source: automated
coverage_id: 15-18 D6

## Summary

total: 45
passed: 45
issues: 0
pending: 0
skipped: 0
blocked: 0

## Gaps

[none yet]
