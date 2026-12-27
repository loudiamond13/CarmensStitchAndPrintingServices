---
phase: 17-legacy-data-cutover
plan: 32
subsystem: migration-tool
tags: [legacy-import, legacy-reconcile, attribution, money-transfers, end-to-end, tdd]
created: 2026-12-27T01:03:00-06:00
updated: 2026-12-27T01:03:00-06:00
requires:
  - phase: 17-legacy-data-cutover (17-26, 17-27, 17-28)
    provides: "the import and the check of the old money transfers"
  - phase: 17-legacy-data-cutover (17-29)
    provides: "the rehearsal-admins verb"
  - phase: 17-legacy-data-cutover (17-30)
    provides: "money on hand per person in the check"
provides:
  - "OldPeopleEndToEndTests: a whole run with five made-up old users and four accounts, in the shape of D-35"
  - "Proof that an import works with the accounts rehearsal-admins makes"
  - "Import and check agree on every field of a transfer and on the five people"
affects: [17-33]
actuals:
  tokens: 14152
  tasks: 2
  commits: 3
plan_head_before: 6f456fc8b1bc06224ce157860a425a81a4aa70ff
plan_head_after: f413e588b3c21c2490aaa303cfd5e144c5a45493
tech-stack:
  added: []
  patterns:
    - "The people of an imported record are read through the readers the site uses, and compared with a list written by hand"
    - "Every role of an order belongs to a different person, so a mixed-up role shows as a wrong name"
key-files:
  created:
    - tests/Csps.LegacyMigration.Tests/OldPeopleEndToEndTests.cs
  modified:
    - tests/Csps.LegacyMigration.Tests/ReconcileAgreementTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileStaffMatchTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcileTextTests.cs
    - tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs
key-decisions: []
requirements-completed: []
coverage:
  - id: D1
    description: "Dry run, import and reconcile pass with the owner's own pairs, and every place that shows a person shows the right one"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/OldPeopleEndToEndTests.cs#FourOfFiveOldPeopleKeepTheirOwnRecordsThroughAWholeRun"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/OldPeopleEndToEndTests.cs#EachPersonHasEveryKindOfRecordAndTheirOwnMoneyOnHand"
        status: pass
    human_judgment: false
  - id: D2
    description: "One wrong transfer field, or one record on another matched person, fails the reconcile"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/OldPeopleEndToEndTests.cs#MovingAnyOneFieldOfAnImportedTransferFailsTheReconcileAndPuttingItBackPasses"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/OldPeopleEndToEndTests.cs#MovingAnyRecordFromOneMatchedPersonToAnotherFailsTheReconcile"
        status: pass
    human_judgment: false
  - id: D3
    description: "The import works with the accounts of the rehearsal: no password, email not confirmed"
    requirement: "CUT-01"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/OldPeopleEndToEndTests.cs#AnImportWorksWithTheAccountsTheRehearsalMakes"
        status: pass
    human_judgment: false
  - id: D4
    description: "The import and the check agree on transfers and people and share no code"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcileAgreementTests.cs#TheImportAndTheReconcilerAgreeOnEveryFieldOfATransfer"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/ReconcilerIndependenceTests.cs#TheScanCatchesATransferImportNamePlantedInAFileOfTheTransferCheck"
        status: pass
    human_judgment: false
duration: 39min
completed: 2026-12-27
status: complete
---

# Phase 17 Plan 32: A whole run with five old people and four accounts Summary

*Created: 2026-12-27T01:03:00-06:00 · Updated: 2026-12-27T01:03:00-06:00*

**The run the owner will do was done with made-up people in the same shape. Every record kept the right person, and no fault was found in the import or in the check.**

Made-up people on throwaway databases only. The tool was not run on the real backup or on the live site.

## Accomplishments

- Five old users, four accounts, the owner's own confirmed pairs (`ConfirmedPeople.OwnerConfirmed`). Dry run, import and reconcile each ended with 0.
- The check said `People and times: 49 records compared, 0 differences.` (44 records and 5 transfers) and `Money on hand: 4 people compared, 0 differences.`
- Each person's money equals figures worked out by hand, read through the site's own reader.
- A second import is refused with exit code 2, and nothing changes.
- With any one of the four accounts missing, the dry run and the import both end with 2, and nothing is written.
- An import works with the three accounts `rehearsal-admins` makes (no password, email not confirmed) plus the Manager.
- One gap was in a test: the independence scan did not know the names of the transfer import. It does now.

## Faults found

**None in the tool.** No tool file was changed.

One behavior to know about: **the check uses the names the accounts have when it runs.** The import writes "First Last" into the order notes. If someone's name is changed on the Users page after the import and before the check, the check ends with 2 and lists the orders whose notes hold the old name, in the area `Text`. The records themselves are still right. In the test, one renamed person gave 5 lines for 3 orders. This follows the rule of 16 D-77. The case is now held by a test.

## Every place that shows a person

Read through the site's own readers. "Matched" is one of the four people. "Other" is Legacy staff 3, who has no account.

| Place | Matched person | Other person | Nobody named in the old row |
|-------|----------------|--------------|-----------------------------|
| Order: created by | own name | Legacy import | not tried |
| Order: last changed by | own name | Legacy import | empty |
| Status history | who last changed the order | Legacy import | Legacy import |
| Item: created by, last changed by | own name | Legacy import | last changed by is empty |
| Payment: received by | own name | Legacy / unassigned | not tried |
| Payment: created by, last changed by | own name | Legacy import | last changed by is empty |
| Discount: created by | always Legacy import | always Legacy import | always Legacy import |
| Discount: last changed by | own name | Legacy import | empty |
| Order and company expense: paid by | own name | Legacy / unassigned | not tried |
| Order and company expense: created by | always Legacy import | always Legacy import | always Legacy import |
| Order and company expense: last changed by | own name | Legacy import | empty |
| Transfer: from, to | own name | the run stops (17-26) | not tried |
| Transfer: created by | own name | Legacy import | Legacy import |
| Note, removed payment: received by, removed by | own name | Legacy import | not tried |
| Note, discount: given by | own name | Legacy import | not tried |
| Private report, table of users | account name, `by email` | `the Legacy holder`, `no staff account matched` | |
| Audit log | one entry under the Legacy holder, counts only | | |
| Screen and public summary | no name and no email | no name and no email | |

"Always Legacy import" is right: the old discounts and expenses do not say who entered them. The person who gave a discount is in the note line. "Legacy / unassigned" is how the site already shows the holder where money is involved.

## Moved transfer fields

One imported transfer, changed in the database one field at a time, then put back.

| Field | Moved | Listed under | Put back |
|-------|-------|--------------|----------|
| from | exit 2 | Money on hand 2, People and times 1 | exit 0 |
| to | exit 2 | Money on hand 2, People and times 1 | exit 0 |
| from and to swapped | exit 2 | Money on hand 2, People and times 1 | exit 0 |
| amount | exit 2 | Money on hand 2, Money transfers 1, Sums 1 | exit 0 |
| date | exit 2 | Money transfers 1 | exit 0 |
| note | exit 2 | Money transfers 1 | exit 0 |
| hand-over flag | exit 2 | Money transfers 1 | exit 0 |
| created by | exit 2 | People and times 1 | exit 0 |
| created by, emptied | exit 2 | Attribution 1, People and times 1 | exit 0 |
| created time | exit 2 | People and times 1 | exit 0 |
| last changed by | exit 2 | People and times 1 | exit 0 |
| last changed time | exit 2 | People and times 1 | exit 0 |
| removed | exit 2 | Money on hand 2, Money transfers 1 | exit 0 |

Thirteen person columns of orders, status history, items, payments, discounts and expenses were also moved from one matched person to another. Each gave exit 2. The older test only moved between one account and the holder.

## Task commits

| Task | Commit |
|------|--------|
| 1. The whole run with five old people | 806ae58c |
| 2. Agreement and independence, with the failing scan test | 3764ce86 (RED) |
| 2. The scan knows the new names | f413e588 (GREEN) |

## RED and GREEN

**Task 1 has no RED of its own.** The tool was already right. On the first run 2 of 10 cases failed, and both were wrong expectations in the new test: which areas a removed transfer is listed under, and 5 lines for a renamed person where 3 were expected. Both were checked against the code before the test was corrected.

To show that the tests can fail, the tool was broken on purpose and put back:

- "received by" and "removed by" swapped in the import's note line, together with the next one: `total: 11, failed: 6`.
- The hand-over flag not read by the check: `total: 1, failed: 1`, exit code should be 2 but was 0.

GREEN: `total: 31, failed: 0`, with `EndToEndTests`. That command ended with code 143, because its own time limit cut it off after the last test had passed. The full run below has the clean exit code.

**Task 2.** RED: `total: 158, failed: 2`. A planted `TransferImporter` was not caught in `TransferComparison.cs` or in `MoneyOnHandComparison.cs`. GREEN: `total: 158, failed: 0`. The other new cases (transfers, the five people, names that differ only in letter case or spaces) passed at once.

**Tracer gate.** The two Task 1 classes were green before Task 2 was committed.

## Final run, on f413e588

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors. Then four projects side by side with `--no-build`. Another run of the same suite was active on this PC when they started.

| Project | Total | Failed | Skipped | Time |
|---------|-------|--------|---------|------|
| Csps.LegacyMigration.Tests | 1194 | 0 | 0 | 11m 12s |
| Csps.Legacy.Shared.Tests, first run | 288 | 1 | 0 | 1m 29s |
| Csps.Legacy.Shared.Tests, run again on its own | 288 | 0 | 0 | 5s |
| Csps.LegacyFitCheck.Tests | 507 | 0 | 2 | 7m 52s |
| Csps.ArchitectureTests | 934 | 0 | 0 | 1m 28s |

**One flake, recorded.** `DiscoveryModelTests.BulkDeleteAndBulkUpdateAreRefusedAndChangeNothing` failed with a connection timeout while signing in to LocalDB, under the load of the parallel runs. Run alone it passed, and so did the whole project. This plan did not touch that project.

The two skipped cases are older tests about files that are links.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| Every moved field with its exit code | met, table above |
| Every place that shows a person with what it showed | met, table above |
| Totals and time of each project | met, table above |
| `git diff --name-only 6013899c -- src tests/Csps.Legacy.Testing` prints nothing | met |

## Deviations from Plan

1. **`EndToEndTests.cs` is unchanged.** All transfer and five-people cases are in the new file, so the older test keeps its own setup.
2. **Added cases.** The names are read through the site's own readers, records are moved between two matched people, a person is renamed after the import, and an import runs with the `rehearsal-admins` accounts. The last one was asked for by the coordinator.
3. **The scan also bans** `TransferState`, `TargetFacts`, `ConfirmedPeople` and `StaffDisplayNames`, not only the transfer names.

## For the next plans

- **17-33, runbook:** say that no one changes a name on the Users page between the import and the check. If it happens, put the old name back, run the check, then change the name.
- **Rehearsal:** the line should read `Money on hand: 4 people compared, 0 differences.`

## Known Stubs

None.

## Self-Check: PASSED

The new file exists and the three commits are on this branch.
