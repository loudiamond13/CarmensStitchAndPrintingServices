---
phase: 15-legacy-discovery-mapping
plan: 18
subsystem: legacy-discovery-tooling
tags: [csharp, linq, localdb, tdd, read-only, balance-preview]
created: "2026-12-11T11:35:00-06:00"
updated: "2026-12-11T11:35:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-17 people pairs and overrides; plan 15-09 unfinished-order summary; plan 15-07 review verb and LiveCopyReader; plan 15-16 FakeLegacyRestore"
provides:
  - "BalancePreview.Build: legacy money added to each staff member through the people pairs, balanced with StaffMoneySums.Balance(), as a pure function"
  - "LegacyPersonResolver.Resolve: user name first, then a display name held by exactly one legacy user"
  - "LiveCopyReader.ReadSumsAsync: live staff sums through the ledger's own StaffMoneyReader"
  - "review verb writes the private balance-preview-{stamp}.md under _local and adds five count lines to the summary"
affects: [15-11, 15-19]

plan_head_before: 34496f9eaa151a7835e6989581f084fe45ad2cc6
plan_head_after: 791c6aa8a3d254b6303f0dcc78e0d8e616122c80
actuals:
  tokens: 14500
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "The preview is pure (sums, pairs, users and money rows in; rows and counts out); the runner only reads and writes"
    - "Both balances come from StaffMoneySums.Balance(), so there is one formula"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs
    - tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs
    - tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLiveCopy.cs

key-decisions:
  - "Anything that does not reach a confirmed pair on the live copy goes to the Legacy holder: blank, unknown, shared, ambiguous, unmatched, or a paired account the live sums do not hold"
  - "Order expenses and payments of a deleted order are left out; a company expense is kept whatever its order id"

requirements-completed: [MIG-02]

coverage:
  - id: D1
    description: "D-11 / D-12 / D-13: each staff member's money on hand now (live copy, ledger reader) and after adding legacy payments received, order and company expenses paid and transfers, with no opening balance, using the ledger formula only; decimal with no rounding"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs (LegacyMoneyIsAddedToThePairedStaffMemberWithTheLedgerFormula, StaffWithNoLegacyMoneyKeepTheirBalanceAndNoOpeningBalanceRowIsAdded, RefundsHandedBackStayAsTheLiveCopyHasThem, AmountsAreAddedAsDecimalWithNoRounding)"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (TheRunWritesAPrivatePreviewWithNowLegacyAndAfterForEachStaffMember, TheGuardedLiveContextReadsTheLedgerSumsWithoutAGuardRefusal)"
        status: pass
    human_judgment: false
  - id: D2
    description: "D-07 / D-11: legacy money credits only people pairs; unknown, blank, ambiguous and unmatched people go to the Legacy holder; deleted payments and money of deleted orders are left out and counted"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs (APaymentWhoseReceiverIsBlankOrUnknownGoesToTheHolderNotToAStaffRow, ALegacyUserWithNoCspsStaffGoesToTheHolder, AnAmbiguousPairGoesToTheHolderEvenWithAStaffIdOnIt, APairedStaffIdThatIsNotOnTheLiveCopyGoesToTheHolder, ADeletedPaymentAndAPaymentOnADeletedOrderAreLeftOutAndCounted, AnOrderExpenseOnADeletedOrderIsLeftOutButACompanyExpenseIsKept)"
        status: pass
    human_judgment: false
  - id: D3
    description: "RESEARCH Q6: transfers whose two sides both resolve to the Legacy holder are counted as skipped; the others are counted"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs#TransfersWithBothSidesOnTheHolderAreSkippedAndTheRestAreCounted"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs#TheSummaryGainsThePreviewCountsAndStillHoldsNoAmount"
        status: pass
    human_judgment: false
  - id: D4
    description: "Edge (ambiguity): a person value that is a legacy display name resolves only when exactly one legacy user has it; otherwise the money goes to the holder"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs (ADisplayNameResolvesWhenExactlyOneLegacyUserHasIt, ADisplayNameTwoLegacyUsersShareGoesToTheHolder, TheResolverMatchesTheUserNameThenAUniqueDisplayName, AUserNameBeatsADisplayNameThatSomeoneElseHas, ATwiceHeldUserNameIsNotResolved)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Amounts and names appear only in the private _local preview; the summary holds counts only (no amount, no peso sign), passes PrivacySelfCheck, and the console prints counts and paths only"
    requirement: MIG-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (TheSummaryGainsThePreviewCountsAndStillHoldsNoAmount, TheConsoleNamesThePreviewByPathAndShowsCountsOnly, TheSummaryNeverHoldsAValueEitherCopyHolds)"
        status: pass
    human_judgment: false
  - id: D6
    description: "No money record is saved: the live context refuses writes and the review changes neither copy"
    requirement: MIG-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (TheReviewSavesNothingToEitherCopyWhenItWritesThePreview, TheLiveContextRefusesEveryWriteAndChangesNothing); tests/Csps.LegacyFitCheck.Tests/ToolSourceRulesTests.cs"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 18: `review` previews every staff member's money on hand, now and after the legacy money is added, privately Summary

**`review` now writes a private `balance-preview-{stamp}.md` showing each CSPS staff member's money on hand now (live copy, read through the ledger's own `StaffMoneyReader`) and after adding the legacy payments received, order and company expenses paid and transfers, credited only through the confirmed people pairs and balanced with `StaffMoneySums.Balance()`.**

*Created: 2026-12-11T11:35:00-06:00 · Updated: 2026-12-11T11:35:00-06:00*

## Accomplishments

- `BalancePreview.Build` is pure. It resolves each payment receiver (`PaidTo`), expense payer (`PaidBy`) and both transfer sides to a legacy user, then through the pair list to a live staff id, or else to the Legacy holder. It adds the legacy parts to each staff member's live Received, TransfersIn, TransfersOut, OrderExpensesPaid and CompanyExpensesPaid (RefundsHandedBack unchanged) and calls `Balance()` for both Now and After. There is no other formula and no opening-balance row.
- `LegacyPersonResolver.Resolve` matches the legacy user name first (trimmed, spaces collapsed, case-insensitive), then a display name held by exactly one legacy user. A user name held twice, or a shared display name, is unresolved.
- Deleted payments and payments of a deleted order are left out and counted. Order expenses of a deleted order are left out. Transfers whose two sides both land on the holder are counted as skipped (RESEARCH Q6); all others are counted.
- `LiveCopyReader.ReadSumsAsync` calls `StaffMoneyReader.GetSumsAsync` over the guarded `CspsDbContext`, inside the existing never-committed live transaction.
- `ReviewRunner` reads the legacy payments, expenses, transfers and deleted order ids (only the columns needed) inside its never-committed restore transaction. The private file is written with `WriteDiscoveryFileAsync` after the restore-unchanged check and the summary privacy check pass.
- The private file has a private header, a reminder to confirm nothing was recorded on the live copy since the Dec 3 backup, a `| Staff | Now | Legacy | After |` table in en-PH peso format (rows sorted by name), and one `Legacy holder (not in money on hand): ...` line.
- The summary gains `Staff in the balance preview`, `Staff whose balance changes`, `Legacy transfers counted`, `Legacy transfers skipped (both sides Legacy holder)` and `Deleted legacy payments left out`. It still holds no amount and no peso sign. The console adds the preview path and `Staff whose balance changes`.
- No change under `src/`. No package added or bumped. No real database run.

## Task Commits

1. **Task 1 RED:** `518d43e8` test(15-18): add failing tests for the balance preview math
2. **Task 1 GREEN:** `efdfaceb` feat(15-18): add legacy money to each staff member with the ledger formula
3. **Task 2 RED:** `d64e2d93` test(15-18): add failing tests for the review balance preview
4. **Task 2 GREEN:** `791c6aa8` feat(15-18): review writes a private balance preview of each staff member's money

## TDD Gate Compliance

The plan is `type: execute`; the `check tdd-red-evidence` classifier was not run because the xunit v3 Microsoft Testing Platform output is not one of its formats (same as earlier phase 15 plans).

- **Task 1 RED:** the tests built against stub types whose methods threw `NotImplementedException`: `total: 27, failed: 27, succeeded: 0`.
- **Task 1 GREEN:** the first run had one failure, a wrong expectation in my test (an unpaired transfer sender is the holder, so the holder balance was `-10.00m`, not `0m`). I fixed the test, not the code. Then `Passed! total: 27 failed: 0 succeeded: 27`.
- **Task 2 RED:** `*ReviewRunnerTests`: `total: 37, failed: 5, succeeded: 31` (one test, the no-write check, passes trivially before the feature and stays as a guard). The five failed on the not-yet-built reader and preview file.
- **Task 2 GREEN:** `Passed! total: 37 failed: 0 succeeded: 36 skipped: 1` (the skip is the existing file-symlink case: this account may not create file symbolic links).
- No REFACTOR change.

## Verification Evidence

- Task 1 verify (`--filter-class "*BalancePreviewTests"`): `Passed! total: 27 failed: 0 succeeded: 27 skipped: 0`.
- `dotnet build Csps.slnx -warnaserror`: `Build succeeded. 0 Warning(s) 0 Error(s)`.
- Full tool suite after preflight (ports free, no dev processes, `CSPS_TEST_SQL=localdb` on the one command): `Passed! total: 529 failed: 0 succeeded: 527 skipped: 2`. This includes `ToolSourceRulesTests`, `BalancePreviewTests` and `ReviewRunnerTests`. The two skips are the file symbolic-link cases.
- `git diff --stat 34496f9e HEAD -- src` prints nothing.
- gitleaks found no leaks on each staged change. Fakes use `SENTINEL-` values and `example.invalid`. No em dash or en dash in the new code. No file under `_local/` was read or created in the repo (tests use a temp folder they delete).

## Deviations from Plan

None to the plan's behavior. Notes on choices and wording:

- **Fake helper added:** `FakeLiveCopy.AddPaymentAsync` (in `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLiveCopy.cs`, not in the plan's file list) seeds one order and one payment so a live balance is not zero. Test code only.
- **Types:** `BalancePreview.Build` takes a `LegacyMoney` record (the payment, expense and transfer rows in the full-model row types, plus the deleted order ids). `BalancePreviewResult` also has a `StaffChanged` property (staff whose Legacy part is not zero) for the summary line. `ReviewSummary` gained a `Preview` field.
- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, per the harness attribution rule. The plan text asked for "Claude Opus 5.5".

## Questions for the owner (rulings the plan did not give)

- **Orphan legacy money:** a payment or order expense whose order id matches no order row is counted (only orders marked deleted are left out). Say if orphans should be left out and counted separately.
- **Order expense with no order and not marked company:** counted as an order expense of its payer.
- **Inactive or soft-deleted CSPS staff:** the preview lists every account the ledger reader returns, so a deactivated account can appear and can be credited. Say if they should be hidden or flagged.
- **Matching on the legacy email field:** money rows are matched to a legacy user by user name, then display name, as the plan says. A person value that equals a legacy user's separate Email column (but not the user name) goes to the holder. Say if the Email column should be tried too.
- **A user name held by two legacy users** is unresolved (the money goes to the holder) and does not fall through to the display name rule.

## Limits worth knowing

- The holder line is the legacy part only (the live copy's holder rows are never read, as money on hand never shows the holder).
- A legacy payment of a deleted order that is itself not deleted is counted under `Deleted legacy payments left out`; the line counts every payment left out for either reason.
- Real balances and names exist only in the private preview. The preview file itself is not run through `PrivacySelfCheck` (it is meant to hold them).

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. T-15-46 is mitigated: the preview goes only under `_local` through `FindingsWriter` (link refusal, CreateNew), the summary holds counts only and passes `PrivacySelfCheck`, and the console shows counts and paths only. T-15-47: the ledger reader runs on the guarded no-tracking `CspsDbContext` inside a never-committed transaction and no `SaveChanges` is called. T-15-26: the preview file reminds the owner to confirm nothing was recorded since the Dec 3 backup; plan 15-11 carries the review. T-15-27: only confirmed pairs credit staff; ambiguous pairs, shared names and unmatched people go to the holder. T-15-SC: no package was added or bumped.

## Issues Encountered

- One wrong expectation in my own Task 1 test (see TDD Gate Compliance). No other fixes. The first `dotnet build` attempt with two project paths on one line was a bad command (not a code fault); the solution build passed.

## Self-Check: PASSED

- Files exist: `BalancePreview.cs`, `BalancePreviewTests.cs`, and the changed `LiveCopyReader.cs`, `ReviewRunner.cs`, `ReviewRenderer.cs`, `ReviewRunnerTests.cs`, `FakeLiveCopy.cs`.
- Commits `518d43e8`, `efdfaceb`, `d64e2d93` and `791c6aa8` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them). `_local` is not staged and the worktree has no `_local` folder.
