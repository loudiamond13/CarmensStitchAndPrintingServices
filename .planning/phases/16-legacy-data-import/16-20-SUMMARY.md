---
phase: 16-legacy-data-import
plan: 20
subsystem: legacy-tools
tags: [legacy, audit, d-29, d-30, d-44, d-50, mig-04]
created: "2026-12-16T20:45:00-06:00"
updated: "2026-12-16T20:45:00-06:00"
requires: ["16-17"]
provides:
  - AuditActions.LegacyImportCompleted ("legacy.import-completed"), catalog now 138 codes
  - RunCounts and RunAuditEntry in tools/Csps.LegacyMigration/Importing (counts-only detail, one entry per writing real run)
  - public AddCspsAuditTrail registration in Csps.Infrastructure
  - "Legacy data imported" label in the Orders group of the admin audit log screen
affects: [16-19, 16-21, 16-22]
tech-stack:
  added: []
  patterns: [fixed key=value audit detail, public registration method instead of an Infrastructure internals grant]
key-files:
  created:
    - tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs
    - src/Csps.Infrastructure/Auditing/AuditRegistration.cs
    - tests/Csps.LegacyMigration.Tests/RunAuditEntryTests.cs
  modified:
    - src/Csps.Domain/Auditing/AuditActions.cs
    - src/Csps.Infrastructure/DependencyInjection.cs
    - tools/Csps.LegacyMigration/Importing/ImportCommand.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationHost.cs
    - tools/Csps.LegacyMigration/RunProgress.cs
    - tests/Csps.Domain.UnitTests/Auditing/AuditActionsTests.cs
    - tests/Csps.LegacyMigration.Tests/EndToEndTests.cs
    - web/src/modules/admin/auditCopy.ts
    - web/src/modules/admin/auditCopy.test.ts
key-decisions:
  - "The tool registers the audit trail through a new public AddCspsAuditTrail method, because the source-rule test forbids the tool to name AuditTrail (the grant is for CspsUnitOfWork only)"
  - "The grant itself is not changed; a recommendation is under Open owner questions"
requirements-completed: [MIG-04]
duration: about 2 h across two sessions (a usage pause in the middle)
completed: 2026-12-16
status: complete
commits: 2
plan_head_before: 4816d90a5750f81888a1e85842f251fdcd7e0b0b
plan_head_after: ec1722059c14a6b3a3f9cdc4e328be054d15ccfb
actuals:
  tokens: 45000
  tasks: 2
  commits: 2
---

# Phase 16 Plan 20: One summary audit entry per real import run Summary

*Created: 2026-12-16T20:45:00-06:00 · Updated: 2026-12-16T20:45:00-06:00*

A real import run that saves at least one record now ends with one audit entry, `legacy.import-completed`, by the Legacy holder. Its detail holds the run start time and counts only. The audit log screen shows it as "Legacy data imported" in the Orders group. (`commits` counts the two task commits; the SUMMARY commit follows them.)

## What was built

- **Catalog code (task 1).** `AuditActions.LegacyImportCompleted = "legacy.import-completed"`, added after `QuoteRequestConverted` and at the end of `All` (138 codes).
- **Entry (task 1).** `RunAuditEntry.Detail` gives fixed text, for example `started=2026-12-20T10:00:00Z; orders=12; items=40; payments=30; discounts=3; order-expenses=5; company-expenses=10; skipped=17; transformed=60`. No target type or id. The actor is the Legacy holder through the tool's request context (D-30). The correlation id is the run id.
- **Counts.** Orders and company expenses are what the run actually saved. Items, payments, discounts and order expenses are those of the orders saved in this run (read from the plan's snapshots, skipping orders the target already held). `skipped` and `transformed` are the plan's counts.
- **When it is written.** Only a real run, after its last write, and only if it saved at least one order or company expense. That covers a run that finishes and a run that stops cleanly on `--stop-after-orders`. A dry run, a run refused before it starts (backup, receipt, people pairs, D-34 "already full"), a run that saved nothing and a run that stopped on an error write nothing.
- **Resumed runs (D-62).** A resumed run that saves records writes its own entry with its own counts for orders, items, payments, discounts, order expenses and company expenses. Its `skipped` and `transformed` are plan-wide, so they repeat the first run's numbers.
- **Registration (task 1).** New `AddCspsAuditTrail()` in `Csps.Infrastructure.Auditing`; `AddInfrastructure` calls it instead of its own line, and `MigrationHost` calls it. No grant was added or changed.
- **Label (task 2).** `{ code: 'legacy.import-completed', label: 'Legacy data imported', group: ORDERS }`. `auditCopy.test.ts` lists the code, both length checks read 138, and a new test checks label and group. No other web file changed and no other copy was added.

## Deviations from Plan

**1. [Rule 3 - Blocking] A public registration instead of registering `AuditTrail` in the host.**
The plan said `MigrationHost` registers `AuditTrail` itself. `MigrationToolSourceRulesTests.TheToolNamesNoInfrastructureInternalExceptTheUnitOfWork` forbids the tool to name any Infrastructure internal except `CspsUnitOfWork`, and the 16-14 review (WR5-07) rejected widening the grant. I added the public `AddCspsAuditTrail()` (new file `AuditRegistration.cs`, same pattern as `AddCspsMoney`) and used it in `MigrationHost` and `AddInfrastructure`. This is the "public registration" option of D-50 point 3. Files: `src/Csps.Infrastructure/Auditing/AuditRegistration.cs`, `DependencyInjection.cs`, `MigrationHost.cs`.

**2. [Rule 3 - Blocking] `RunProgress.cs` got one new step.** Added `RunStep.WritingAuditEntry` (4 lines: the enum member and its plain name "writing the audit entry"). Why: if the audit save fails after the records are saved, the failure message prints the step the run was in (`RunLog` uses `RunProgress.NameOf`). Without it the message would blame "saving company expenses". It is the smallest edit that keeps that message true. Not listed in the plan; no other plan lists this file.

**3. [Rule 1 - Bug caused by this change] `EndToEndTests.cs` had one assertion that the import writes no audit row.** `GarmentsIsCreatedRetiredByTheHolderAndWritesNoAuditRow` compared the audit count before and after a real import, which now rises by exactly one. I changed that one assertion to expect `+1` and to check the single new row is `legacy.import-completed`, and renamed the test to `...WritesNoAuditRowOfItsOwn` (Garments still writes no row of its own). One using line added. Nothing else in the file changed.

**4. Task 1 touches `ImportCommand.cs` only through its own members.** `Prepared` gained the set of legacy order numbers the target held before the run (needed to count this run's items, payments, discounts and expenses), and a `RecordRunAsync` helper was added. 16-19 and 16-26 do not own this file (16-26's plan names it as 16-20's).

No other deviations. No SQL, no trigger, no schema change, no package added or bumped.

## Open owner questions

**Q1. Should the tool keep its Infrastructure grant (D-50 point 3, WR5-07)?** After this plan the tool needs the grant only for `CspsUnitOfWork`. Options:
1. **Recommended: add a public `AddCspsUnitOfWork()` registration (same pattern as the audit one) in a small follow-up, then remove the grant.** The tool then names no Infrastructure internal at all, and the source-rule test can become "no internal at all". Needs a check that nothing else in the tool or its tests relies on the grant.
2. Keep the grant for the unit of work only, as now. The source-rule test pins it. No more `src/` change.
3. Widen the grant to `AuditTrail` as well. Not recommended: the review rejected it and the test forbids it.

**Q2. Runs that fail or are cut by an error leave records but no audit entry.** The plan and D-29 say "each real run that writes at least one record", and I read "completed" as: finished, or stopped cleanly on `--stop-after-orders`. A run that stops on an order or expense error after saving some records writes nothing, and the later resumed run counts only its own records. Options:
1. **Recommended: leave as is.** The failure is printed with the last record reached, and the resumed run records the rest.
2. Also write an entry when a run fails after saving records, with the same counts and a new `outcome=` key. It would reuse the same label, so it would read "Legacy data imported" for a failed run, or need a second label (new copy, your call).
3. Write the entry after every batch. Many entries, against D-29 ("one per real run").

A related small gap: if the audit save itself fails after every record is saved, the advice "run again" ends in the D-34 "already full" refusal and the entry is never written. The failure message does name the step, "writing the audit entry". Say if you want a retry for that case.

## Verification (quoted from runs in this worktree)

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors. Same with `-c Release`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes --no-restore`: exit 0, no output.
- Domain unit tests: 2354 passed, 0 failed. `AuditActionsTests` alone: 124 passed (RED first: 2 failed before the constant existed, then 1 failed on the code-order test until the new code was added to it).
- Application unit tests: 3582 passed, 0 failed.
- Architecture tests: 680 passed, 0 failed.
- Infrastructure integration tests, audit classes (`*Audit*`): 19 passed, 0 failed.
- LegacyMigration tests, whole project: 381 total, 380 passed, 1 failed: `DryRunReceiptTests.TheReceiptCountsForSixtyMinutes`, "The legacy restore is not read-only", which is the recorded read-only flag flake (commit ff35fd28). Re-run alone as `*DryRunReceiptTests`: 16 passed, 0 failed. `*RunAuditEntryTests` alone: 11 passed, 0 failed.
- Web: `npm run lint` (`eslint . --max-warnings 0`): no output, clean. `npm run typecheck`: exit 0, no output. `npm run test -- --run no-long-dash auditCopy`: 2 files, 104 tests passed (RED first: 3 failed before the label existed).
- Server integration tests were not run: `AddInfrastructure` only swapped one registration line for the method that makes the same registration.

## Known Stubs

None.

## Threat Flags

None. The public `AddCspsAuditTrail` method only registers an existing service; it adds no endpoint, file access or schema.

## Notes

- `web/node_modules` was missing in the worktree, so I ran `npm ci --ignore-scripts` from the existing lockfile. No package was added or bumped. It printed a deprecation notice for `glob@11.1.0`, which is not mine to touch (a transitive package); you may want it in a dependency review.
- Threat T-16-49: the test `TheDetailHoldsNoNameAmountNoteOrAddress` matches the whole detail against a strict key=count pattern and checks that no fake name or address from the fake restore appears.

## Self-Check: PASSED

- FOUND: tools/Csps.LegacyMigration/Importing/RunAuditEntry.cs, src/Csps.Infrastructure/Auditing/AuditRegistration.cs, tests/Csps.LegacyMigration.Tests/RunAuditEntryTests.cs
- FOUND commits: 4c046262 (task 1), ec172205 (task 2)
