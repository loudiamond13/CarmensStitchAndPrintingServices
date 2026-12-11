---
phase: 15-legacy-discovery-mapping
plan: 07
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, tdd, read-only]
created: "2026-12-11T07:26:00-06:00"
updated: "2026-12-11T07:26:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-02 ruling D-21 (live copy is CSPS_RestoreDrill); plan 15-16 FakeLegacyRestore and the full discovery model; plan 15-01 verb pattern, FindingsWriter and the runner scan"
provides:
  - "`dotnet run --project tools/Csps.LegacyFitCheck -- review` verb: counts-only review summary of the legacy restore and the private live copy"
  - "LiveCopySource: fixed-target guard that allows only CSPS_RestoreDrill on LocalDB, or a disposable CSPS_Test database"
  - "LiveCopyReader: guarded CspsDbContext, ReadStaffAsync (LiveStaff), ReadListFactsAsync (LiveListFacts)"
  - "ReviewRunner, ReviewRenderer, ReviewSummary; FakeLiveCopy test fake"
affects: [15-09, 15-11, 15-17, 15-18]

plan_head_before: 9555f9e572a1b24e4c2db94db64e583ba7840196
plan_head_after: 084f68130a7247997c9eb019da8b3ebe3a8f2787
actuals:
  tokens: 11000
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Live copy is read through the real CspsDbContext plus ReadOnlyCommandGuard, NoTracking and one never-committed read transaction"
    - "DiscoveryTargets gains a second field with an empty default, so every existing one-argument caller still compiles"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Source/LiveCopySource.cs
    - tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/LiveCopySourceTests.cs
    - tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs
    - tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLiveCopy.cs
  modified:
    - tools/Csps.LegacyFitCheck/Program.cs
    - tools/Csps.LegacyFitCheck/DiscoveryTargets.cs
    - tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs

key-decisions:
  - "The live-copy name is CSPS_RestoreDrill, from owner ruling D-21 (2026-12-11); no name was picked by the executor"
  - "ReadStaffAsync returns the Admin and Manager accounts through StaffMoneyReader.ListStaffPeopleAsync (the ledger page's own definition of staff), then adds address and names"
  - "The restore's user names and addresses are read (four columns, no credential column) only to feed PrivacySelfCheck; they are never written"
  - "Program.Accepts(args) is the one place that says which argument lists run, so a test can prove [\"review\"] is accepted without connecting to a real database"

requirements-completed: [MIG-02]

coverage:
  - id: D1
    description: "The live-copy guard allows only CSPS_RestoreDrill on LocalDB or a disposable CSPS_Test database, and refuses CSPS_Dev, CSPS_E2E, BetsLLC_*, master, CSPS_Legacy_Restore, blank names, other servers, AttachDBFilename and Failover Partner with a fixed sentence"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/LiveCopySourceTests.cs#ARefusedTargetFailsWithAFixedReason"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs#EveryOtherLiveCopyDatabaseIsRefused"
        status: pass
    human_judgment: false
  - id: D2
    description: "A3: a CspsDbContext with ReadOnlyCommandGuard runs the real staff reader without a guard refusal, and refuses every write"
    requirement: MIG-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs#TheGuardedLiveContextReadsStaffWithTheRealStaffReaderWithoutAGuardRefusal"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs#TheLiveContextRefusesEveryWriteAndChangesNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "review writes one counts-only, privacy-checked summary with Legacy users and CSPS staff counts, and fails with no file when the restore changes during the run"
    requirement: MIG-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (TheFakesGiveOneCountsOnlySummaryOfLegacyUsersAndLiveStaff, TheSummaryNeverHoldsAValueEitherCopyHolds, ARestoreThatChangedDuringTheRunFailsAndWritesNoFile)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The summary says yes or no for the Legacy holder, Cash and both Others, and absent, present or present and retired for Garments"
    requirement: MIG-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (AMigratedLiveCopyHasTheHolderCashAndBothOthersAndNoGarments, AGarmentsProductTypeIsReportedAsPresentOrPresentAndRetired, ACopyWithoutTheLegacyHolderSaysNo)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Program accepts exactly none, schema or review; every other list is a usage error before any connection; ReviewRunner is covered by the plan 15-01 runner scan with no edit to that test"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/ProgramTests.cs#AnyArgumentListOtherThanNoneOrAFixedVerbIsAUsageErrorBeforeAnythingConnects"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs#EveryRunnerHoldsAReadTransactionItNeverCommits"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 07: The `review` verb reads the restore and the live copy read-only and says which list entries already exist Summary

**A fixed `review` verb reads the legacy restore and the private live copy (CSPS_RestoreDrill, D-21) read-only through guarded contexts and writes a privacy-checked, counts-only summary of legacy users, live staff, the Legacy holder, Cash, both Others and the Garments product type.**

*Created: 2026-12-11T07:26:00-06:00 · Updated: 2026-12-11T07:26:00-06:00*

## Accomplishments

- `LiveCopySource` copies the `LegacySource` shape with `DatabaseName = "CSPS_RestoreDrill"`. Server first (default LocalDB or a loopback container), then the database: the drill name on LocalDB or a disposable `CSPS_Test_{guid}`. Its refusal sentence is fixed and never repeats the input. The restore guard and the live-copy guard never allow each other's name (tested both ways).
- `LiveCopyReader.Open` builds a `CspsDbContext` through `CspsDbContextOptions.Configure`, then adds `ReadOnlyCommandGuard` and NoTracking. `ReadStaffAsync` runs the real `StaffMoneyReader.ListStaffPeopleAsync` (the A3 proof), then adds each account's address and names. `ReadListFactsAsync` uses only `AnyAsync` reads for the Legacy holder, the seeded Cash, the order expense Others, the company expense Others, and a product type whose normalized name equals `GARMENTS` (and whether it is retired).
- `ReviewRunner.RunAsync` checks both targets first (exit 2 with a fixed sentence, no read, no file). It then holds one never-committed read transaction on the restore with write evidence before and after, and one on the live copy. The summary passes `PrivacySelfCheck` with every legacy and live name and address as read values, and is written by `FindingsWriter.WriteDiscoveryFileAsync` as `review-summary-{stamp}.md`. The console gets the path and two counts only.
- `Program` accepts `["review"]`, and the usage line names both verbs. `Program.Accepts` is the single list of accepted argument lists.
- `FakeLiveCopy` is a migrated `CSPS_Test_{guid}` database with two staff (Admin and Manager, `@example.invalid` addresses, `SENTINEL-LIVE-` names) and helpers to add or retire a product type and to remove the Legacy holder.
- No change under `src/`. `ToolSourceRulesTests.cs` is not edited; its every-runner scan picked up `Discovery/ReviewRunner.cs` by itself.

## Task Commits

1. **Task 1 RED:** `4bf8e704` test(15-07): add failing tests for the review verb and the live-copy guard
2. **Task 1 GREEN:** `63ab8ebe` feat(15-07): review reads the restore and the live copy read-only and counts legacy users and live staff
3. **Task 2 RED:** `e060114f` test(15-07): add failing tests for the live list facts in the review summary
4. **Task 2 GREEN:** `084f6813` feat(15-07): the review summary says which list entries and the Legacy holder the live copy has

## TDD Gate Compliance

The plan is `type: execute`; the `check tdd-red-evidence` classifier was not run because the xunit v3 Microsoft Testing Platform output is not one of its formats (same as plans 15-01, 15-05, 15-15 and 15-16).

- **Task 1 RED:** the tests compiled against skeleton types (guard refused everything, runner returned exit 1, reader returned no staff, usage text lacked "review"). `total: 87, failed: 27, succeeded: 60`. Semantic assessment: each failing test ran and failed on the planned assertion (for example `exit should be 2 but was 1`, staff count 0 instead of 2, `EveryRunnerHoldsAReadTransactionItNeverCommits` flagging "no BeginTransactionAsync" in the skeleton runner), not on a build, load or fixture fault.
- **Task 1 GREEN:** same four classes: `Passed! total: 87 failed: 0 succeeded: 87`.
- **Tracer gate:** the Task 1 verify command passed before Task 2 started (`⚡ Tracer verified end-to-end — expanding`).
- **Task 2 RED:** `ReviewRunnerTests`: `total: 17, failed: 6, succeeded: 11`. All six failed on `should contain ... but was actually` (the five list lines were not in the summary yet).
- **Task 2 GREEN:** `ReviewRunnerTests`: `Passed! total: 17 failed: 0 succeeded: 17`.
- No REFACTOR change.

## Verification Evidence

- Task 1 verify (`--filter-class` LiveCopySourceTests, ReviewRunnerTests, ProgramTests, ToolSourceRulesTests): `Test run summary: Passed! total: 87 failed: 0 succeeded: 87 skipped: 0`.
- Task 2 verify: `ReviewRunnerTests` `total: 17 failed: 0`; `dotnet build Csps.slnx -warnaserror`: `0 Warning(s) 0 Error(s)`.
- Full tool suite after preflight (ports free, no other dev or test processes): `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` gave `Passed! total: 376 failed: 0 succeeded: 375 skipped: 1` (the one skip is the symbolic-link test noted in plan 15-15).
- Acceptance: `grep -c '["review"]' Program.cs` = 2, `grep -c 'LiveCopyConnectionString' DiscoveryTargets.cs` = 2, `grep -c 'Garments product type' ReviewRenderer.cs` = 1, `git diff --stat -- src` prints nothing, `ToolSourceRulesTests.cs` not edited.
- gitleaks found no leaks on each staged change. No real host, database id, e-mail, local user path or real data in the new files: the fakes use `SENTINEL-` values and `example.invalid`. No em dash or en dash in the new code.
- No real run: the verb was never run against `CSPS_Legacy_Restore` or `CSPS_RestoreDrill` (plan 15-11 does that). No file under `_local/` was read or created, and this worktree has no `_local` folder.

## Deviations from Plan

**1. [Rule 1 - Bug] The write-refusal test expected the wrong exception type**
- **Found during:** Task 1 GREEN.
- **Issue:** `SaveChangesAsync` on the guarded `CspsDbContext` wraps the guard's `InvalidOperationException` in a `DbUpdateException`, so my first assertion (`ThrowAsync<InvalidOperationException>`) failed even though the write was refused and nothing changed.
- **Fix:** the test now expects `DbUpdateException` whose inner exception is the guard's `InvalidOperationException` ("read-only"), and `ExecuteDeleteAsync` still throws `InvalidOperationException` directly. The row count is checked unchanged.
- **Files modified:** `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
- **Commit:** `63ab8ebe`

**Total deviations:** 1 auto-fixed (test expectation). **Impact:** none on behavior.

Notes on plan wording, not deviations:

- The plan says `FakeLiveCopy` adds staff "through `OrderSeeding.AddStaffAsync`". That helper creates users with no role and an `@example.com` address. The fake calls it, then sets an `@example.invalid` address and an Admin or Manager role, because the real staff reader (and so `CSPS staff on the live copy`) counts only Admin and Manager accounts.
- "CSPS staff on the live copy" therefore means Admin and Manager accounts that are not the Legacy holder, the same definition the ledger recipients list uses. An account with no staff role is not counted.
- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, from the harness attribution rule. The plan text asked for "Claude Opus 5.5".

## Limits worth knowing

- `ReviewRunner` reads the restore's `UserName`, `Email`, `FirstName` and `LastName` into memory (four columns, never a credential column) so the privacy check covers them. In a real run a staff or legacy name that equals a word in the summary of three or more letters would make the privacy check refuse the file. Plan 15-11 will show that as `Failed: the summary held a personal value, so it was not written.`
- The live-copy transaction is `ReadCommitted`, not `Serializable`. `StaffMoneyReader.ListStaffPeopleAsync` opens no transaction of its own, so it runs inside the never-committed one. The ledger read (`GetLedgerPageAsync`) would refuse to run inside it, so plans 15-09 and 15-18 should use `GetSumsAsync` or their own reads for the balance preview.
- Write evidence is captured for the restore only. The live copy is guarded by the command guard and its transaction is rolled back on disposal; there is no before and after snapshot for it.
- The parallel plan 15-04 may mark `CSPS_Legacy_Restore` read-only at engine level. This plan never writes to either copy, so that does not affect it.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. T-15-16 is mitigated by `LiveCopySource` and its refusal theory. T-15-17 is mitigated by `ReadOnlyCommandGuard` on the `CspsDbContext`, NoTracking, never-committed transactions and the runner scan. T-15-SC: no package was added or bumped.

## Issues Encountered

None.

## Self-Check: PASSED

- Created files exist on disk: `LiveCopySource.cs`, `LiveCopyReader.cs`, `ReviewRunner.cs`, `ReviewRenderer.cs`, `LiveCopySourceTests.cs`, `ReviewRunnerTests.cs`, `FakeLiveCopy.cs`.
- Commits `4bf8e704`, `63ab8ebe`, `e060114f` and `084f6813` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them). `_local` is not staged and the worktree has no `_local` folder.
