---
phase: 16-legacy-data-import
plan: 18
subsystem: legacy-tools
tags: [legacy, reconciliation, reports, privacy, mig-05, mig-06, mig-07, d-09, d-10, d-11, d-15, d-16]
created: "2026-12-16T15:50:00-06:00"
updated: "2026-12-16T15:50:00-06:00"
requires: ["16-16"]
provides:
  - tools/Csps.LegacyMigration/Reports (CommittedSummary, PrivateReport, ReportFormat)
  - tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs and ReportWriteResult.cs
  - tools/Csps.Legacy.Shared/Findings/PrivacySelfCheck.cs (moved from the fit-check)
  - ReconcileCommand.RunAsync writes both reports when the request carries their paths
affects: [16-19 reconcile verb, 16-22 owner sign-off run]
tech-stack:
  added: []
  patterns: [fixed-template counts-only summary behind a privacy self-check, sorted private report, result type instead of exceptions for refusals]
key-files:
  created:
    - tools/Csps.LegacyMigration/Reports/CommittedSummary.cs
    - tools/Csps.LegacyMigration/Reports/PrivateReport.cs
    - tools/Csps.LegacyMigration/Reports/ReportFormat.cs
    - tools/Csps.LegacyMigration/Reconciliation/RowComparison.cs
    - tools/Csps.LegacyMigration/Reconciliation/ReportWriteResult.cs
    - tests/Csps.LegacyMigration.Tests/ReportTests.cs
    - tests/Csps.LegacyMigration.Tests/RowComparisonTests.cs
  modified:
    - tools/Csps.LegacyMigration/Reconciliation/ReconcileCommand.cs
    - tools/Csps.LegacyMigration/Reconciliation/LegacySide.cs
    - tools/Csps.LegacyMigration/Reconciliation/CspsSide.cs
    - tools/Csps.LegacyMigration/Reconciliation/TargetReadContext.cs
    - tools/Csps.Legacy.Shared/Findings/PrivacySelfCheck.cs (git mv from tools/Csps.LegacyFitCheck/Findings)
    - tools/Csps.Legacy.Shared/Csps.Legacy.Shared.csproj (comment only)
    - tools/Csps.LegacyFitCheck/Csps.LegacyFitCheck.csproj
    - tests/Csps.LegacyFitCheck.Tests/Csps.LegacyFitCheck.Tests.csproj
key-decisions:
  - "Report writers are named Save, not Write: the tool source rule bans any .Write( call outside Program and RunLog"
  - "Refusals are returned as ReportWriteResult (no exception), and the type lives in the Reconciliation namespace so the reconciler's signatures stay free of other tool namespaces"
  - "The summary guard passes the summary's own template words as allowed words, so a legacy value such as Numbers is not a clash"
requirements-completed: [MIG-05, MIG-06, MIG-07]
duration: about 3 h with a usage-limit pause
completed: 2026-12-16
status: complete
commits: 3
plan_head_before: bd47dbd001ef27ae5b9f959bf93a12ce296332db
plan_head_after: 30acbe0d840ec17fb3e539ab6f66c610a963f615
actuals:
  tokens: 25000
  tasks: 3
  commits: 3
---

# Phase 16 Plan 18: Reconciliation reports: a private full report and a committed counts-only summary Summary

*Created: 2026-12-16T15:50:00-06:00 · Updated: 2026-12-16T15:50:00-06:00*

`ReconcileCommand` now writes two reports. The private Markdown report goes into a `_local` folder and holds every section the owner ruled. The committed summary holds counts only, and it is written only after the privacy self-check (now in the shared library) finds none of the values the run read.

`actuals.tokens` is chars/4 over the diff from the plan base to HEAD (101,414 characters). `commits` is measured from the ledger base to HEAD before this SUMMARY commit.

## What was built

- **Committed summary (Task 1, 3).** A fixed template: result (pass or fail), counts per entity, explained classes with key and 15 D-number, each sum as `match` or `differ`, a Rows table (orders compared, matching, differing, transformed, skipped, rejected), transformed rows by reason key, rejected rows by area and rounding counts. It keeps the `Created` value of an existing file and sets `Updated`. Before writing it runs `PrivacySelfCheck.Examine` over every value the run read and over the peso sign. On a clash nothing is written, an earlier file stays as it was, and the result names the section.
- **Private report (Task 2).** `reconciliation-<yyyyMMddTHHmmssZ>.md` with the seven D-10 sections in order. Per order lists every order in legacy id order with legacy and CSPS Total, Paid and Balance and a match mark (D-16), and lists the differing figures below the table. Skipped lists each explained class with its ruling: images with legacy order id and CSPS number (MIG-05), users with how each was matched and the sentence that no account was created (MIG-06), transfers, removed payments (order, amount, Manila date), done flags and the unused order type. Rejected lists every unexplained difference. Money on hand lists each matched person by display name (D-15). The folder must have a whole `_local` segment, or the report is refused.
- **RowComparison (Task 2).** Reads only the two snapshots and the result. Transformed rows: `text.trimmed`, `notes.lines-added`, `money.two-decimals` (only a value that rounding changed, D-47 item 1), and `text.changed`. Lists are sorted by entity then legacy id, so two runs differ only in the timestamp line.
- **Privacy self-check move (Task 3).** `git mv` to `tools/Csps.Legacy.Shared/Findings` with namespace `Csps.Legacy.Shared.Findings`. Both fit-check csproj files add it as a project-wide using, so no fit-check source file changed.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 tracer | f72fa825 | reconcile writes the counts-only summary |
| 2 | bd59b252 | private report, row comparison, side extensions |
| 3 | 30acbe0d | self-check moved to shared and guarding the summary |

## TDD and verification (real results)

- **RED:** each task's facts were written first and did not compile (`ReconcileRequest` had no `Clock`; `RowComparison`, `RowComparisonResult` and `LegacyImageRef` did not exist; `CommittedSummary.Save` took 3 arguments). `gsd_run check tdd-red-evidence` has no adapter for xUnit v3 MTP output and was not run.
- **GREEN, Task 1:** ReportTests 3 of 3. Tracer gate: the verify was re-run end to end, then Task 2 started.
- **GREEN, Task 2:** ReportTests plus RowComparisonTests 37 of 37, after fixing my own test setup (a matched staff member on Legacy staff 1 makes the fake import refuse its transfers under 16 D-01, so the test matches Legacy staff 3 by user name).
- **GREEN, Task 3:** ReportTests plus RowComparisonTests 50 of 50.
- Final runs, all with `CSPS_TEST_SQL=localdb`:
  - LegacyMigration tests: total 320, failed 0, succeeded 320, skipped 0.
  - Legacy.Shared tests: total 271, failed 0, succeeded 271.
  - LegacyFitCheck tests: total 507, failed 0, succeeded 505, skipped 2 (skips already in the fit-check tests, for example in `FindingsTests`; the privacy facts there pass after the move).
  - Architecture tests: total 680, failed 0, succeeded 680, skipped 0.
- `dotnet build Csps.slnx -tl:off -warnaserror` Debug: 0 Warning(s), 0 Error(s). Release: 0 Warning(s), 0 Error(s). `dotnet format Csps.slnx --verify-no-changes`: exit 0, no output.
- Acceptance greps: `differ` in CommittedSummary.cs at least 1; peso sign in CommittedSummary.cs is 0; `Money on hand` in PrivateReport.cs is 2; import names in RowComparison.cs is 0; old fit-check PrivacySelfCheck.cs is gone (0); `PrivacySelfCheck` in CommittedSummary.cs is 1.
- Preflight ran before the database tests: ports free, no TheBETSLLC test processes. Test data is made up. All report files went to temp folders with a `_local` segment; nothing was written to the real `_local/` or `.planning/`. gitleaks ran on every commit: no leaks.
- No flake seen.

## Deviations from Plan

**1. [Rule 3 - Blocking] `Write` renamed `Save`.** `MigrationToolSourceRulesTests` forbids any `.Write(` call outside Program and RunLog. Both writers are `Save`.

**2. [Rule 3 - Blocking] Result type in the Reconciliation namespace.** A reconciler fact from 16-16 forbids reconciler signatures that use another tool namespace, so `ReportWriteResult` and `ReportRefusal` sit in `Reconciliation` (file `Reconciliation/ReportWriteResult.cs`, one extra file).

**3. [Rule 3 - Blocking] Reports return a refusal, not an exception.** `ReconcileOutcome` gains `Summary` and `PrivateReport`. A refusal gives exit 1 (`ReconcileCommand.ReportRefused`), the section name in `Summary.Section`, and no exception text. The private report is still written when only the summary is refused.

**4. [Rule 3] Small edits outside the plan's file list.** `LegacySide` reads image and transfer ids, users (id, user name, email, names only; secret columns are never selected), roles and user roles. `CspsSide`/`CspsOrder` read customer name, notes, staff and user names (two optional trailing parameters, so earlier tests still compile). `TargetReadContext` gained `ReadStaffAsync` and `ReadUserNamesAsync`. The staff query copies the ledger page's rule (Admin or Manager role, the Legacy holder left out) because the reader behind it is internal to Infrastructure. `ReconcileRequest` gained an optional `Clock`.

**5. MIG-06 uses the shared people matcher.** The user list calls `LegacyPeople.Build` (the same matcher the import's people gate uses) over the legacy users and the target's staff. It is not independent of the import's matching rules, but it uses no import type and only lists. A request carries no confirmed pairs, so this does not re-check them.

**6. Text comparison is full for orders only.** Order customer name and notes are compared with the stored values. Item, discount and expense text is listed as `text.trimmed` from the raw legacy edge spaces alone; the stored child text is not read. Row-by-row company expense comparison is 16-19's D-57 work.

**7. Template words are allowed words in the summary guard (my choice, please confirm).** The jersey shop's item descriptions can be "Names" or "Numbers", which are also words in the summary's own sentence, and the self-check matches whole words. Without a way out, a real run would refuse for no reason. The guard's existing `allowedWords` parameter now gets the summary's own words and phrases (built from a render with no data). A value is skipped only when it equals one of those words exactly. Names, emails, ids, order numbers, file names, server names and database names are never in that list, and the planted-value tests prove they still refuse. If you prefer the strict form (no allowed words), say so and I will remove it; the cost is a refusal whenever a legacy text equals one of those words.

**8. Commit trailer.** The plan text says "Claude Opus 5.5"; the dispatch asked for Sonnet 5.5.

## Stated limits

- A legacy value that is only digits, such as an order name "2026", clashes with a count or the date line in the summary (the check matches whole words). It is refused with the section named. This is tested on purpose. Numbers shorter than three characters are not searched.
- The committed summary has transformed counts by reason, not the rows.
- `text.changed` is informational. A stored text that differs from the legacy text does not block (no new explained class or blocking check was added; that is the owner's call).
- The optional Wave 5 count (IN4-01) is done in the private report only: legacy users whose only staff match is a deleted account (via the existing `person.deleted-account` result, no new reason key). The orchestrator's wording said "matches another user's"; I used the review's meaning (a deleted staff account). Tested in `RowComparisonTests`.

## Handoffs

**To plan 16-19 (the `reconcile` verb and D-57):**
- Build `new ReconcileRequest(seams.SourceConnection, seams.LocalTargetConnection, privateFolder, summaryPath, seams.Clock)`; `privateFolder` must contain a `_local` segment. Real paths are the owner's: `_local/legacy-migration/` and `.planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md`.
- Print through `RunLog` (only Program and RunLog may write lines): `outcome.Result.SummaryLines()`, then, when `outcome.Summary` or `outcome.PrivateReport` has `Written == false`, a fixed sentence plus `Refusal` and `Section` (the section is a heading, never a value). Return `outcome.ExitCode` (0 pass, 1 report refused, 2 unexplained). Print the report file paths only if you decide they are safe; they hold a UTC timestamp and the folder.
- D-57: add reason keys and a private method in `RowComparison` that appends `TransformedRow(Entity, LegacyId, ReasonKey)` inside `Compare`, plus a line in `RowComparison.Meaning`. The private report prints any row and key without change; the summary counts any key under "Transformed by reason". Company expense rows need the stored description, date and category added to `CspsCompanyExpense` (add optional trailing parameters, as I did for `CspsOrder`). A mismatch that must block needs an `UnexplainedLine` added in `ReconcileCommand` after the comparison; `ReconciliationResult` is a record, so `result with { Unexplained = ... }` works. The removed-payment note check can read `CspsOrder.Notes` and `SkippedRow` (deleted payments, with amount and Manila date) already in the result.
- `CspsSide.ReadValues` and `LegacySide.ReadValues` feed the summary guard. Any new text 16-19 reads must be added there or the guard cannot see it.

**To plan 16-22 (owner run):** the summary and private report are produced by the verb; the owner reads the private report. A refused summary prints the section only.

## New wording for the owner

Report headings and sentences, all plain English:

- Private report title: "Legacy reconciliation report (private)". Intro: "This report is private. It holds names and amounts, so it stays in `_local/` and is never committed (16 D-09)."
- Sections: Summary, Per entity, Per order, Transformed, Skipped, Rejected, Money on hand. Sub-headings: Sums, Rounding to two decimals, Orders that differ, By reason.
- **IN7-01 (accepted):** "The checks run in stages, so a row that was fixed after one run may show its next problem on the next run."
- Summary lines: "Differences with no explained class: N. Each one blocks cutover."; "Rows transformed: N. Rows left out on purpose: N, each explained by a 15 ruling."; "Legacy users whose only staff match is a deleted account: N."; "Orders in the target that match no legacy order: N."; "Records with no receiver, payer or creator: N."; "Orders with no stored legacy total (16 D-44, not blocking): N."
- Per order: "Every legacy order, in legacy id order, with the stored legacy figure and the stored CSPS figure side by side (16 D-16)." Marks: "match", "DIFFERS"; cell words "not stored", "missing".
- Transformed: "No row was transformed."; "N rows were changed on the way in. Each is listed once for each reason." Reason meanings: `text.trimmed` "Spaces at the start or end were removed."; `text.changed` "The stored text is not the legacy text, even after trimming."; `notes.lines-added` "Note lines were added after the legacy note, for removed payments and discount givers."; `money.two-decimals` "The amount changed when it was rounded to two decimals."
- Skipped: "Each class below is left out of the import on purpose. The ruling that explains it is named (16 D-12)."; "No account was created for any legacy user (15 D-09). Each user is only used to find the person a legacy name stands for."; user "How" words: "by email", "by user name", "by display name", "by the owner's choice", "more than one account fits, so the owner must choose", "the only account that fits is deleted", "no staff account matched"; "the Legacy holder"; "No row is left out in this class."; "The count is all there is to list: the status itself still imports."
- Rejected: "Nothing was rejected or left unexplained."; "Each difference below has no explained class, so it blocks cutover."
- Money on hand: "The change each matched staff member gets from the imported records: what they received less what they paid (16 D-15)."; "No matched staff member received or paid money in the imported records. Records credited to the Legacy holder are not listed."
- Committed summary: "Legacy reconciliation summary"; "This file holds counts only. It has no amounts, names, emails or order numbers (16 D-09, D-11). The full report is private."; "Result: pass" or "Result: fail"; headings Counts per entity, Explained classes, Sums, Rows, Transformed by reason, Rejected by area, Rounding to two decimals; "not measured".

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change; no package added or bumped. T-16-41 (summary leak): fixed template, `match` or `differ` for sums, self-check over every read value, server and database names and the peso sign, refusal tested with planted name, email, id, order number, backup file name, server name, database name and peso sign. T-16-42 (private path): the writer refuses any folder without a whole `_local` segment (tested, including `_locals` and `..`). T-16-43 (report not matching data): sorted output, a row for every order, a determinism fact, and the independence scan covers `RowComparison`. T-16-SC: no package added or bumped.

## Self-Check: PASSED

- FOUND: all 7 files listed under key-files.created, and the moved `tools/Csps.Legacy.Shared/Findings/PrivacySelfCheck.cs`.
- FOUND commits (ancestors of HEAD): f72fa825, bd59b252, 30acbe0d.
