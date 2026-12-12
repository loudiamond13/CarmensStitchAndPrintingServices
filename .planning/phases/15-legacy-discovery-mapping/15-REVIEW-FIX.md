---
phase: 15-legacy-discovery-mapping
created: 2026-12-11T23:25:00-06:00
updated: 2026-12-11T23:25:00-06:00
fixed_at: 2026-12-11T23:25:00-06:00
review_path: .planning/phases/15-legacy-discovery-mapping/15-REVIEW.md
iteration: 1
findings_in_scope: 5
fixed: 4
skipped: 0
partial: 1
status: partial
---

# Phase 15: Code Review Fix Report

*Created: 2026-12-11T23:25:00-06:00 · Updated: 2026-12-11T23:25:00-06:00*

**Fixed at:** 2026-12-11T23:25:00-06:00
**Source review:** `.planning/phases/15-legacy-discovery-mapping/15-REVIEW.md`
**Iteration:** 1

**Summary:**
- Findings in scope: 5 (WR-01 to WR-05; Info items were not in scope)
- Fixed: 4 (WR-01, WR-03, WR-04, WR-05)
- Partly fixed: 1 (WR-02: the preview rules are done; the one-matcher part is stopped for an owner decision)
- Skipped: 0

Each fix was written test first. The new tests failed (compile error or assertion) before the change and pass after it. The fixes were made in an isolated git worktree and fast-forwarded onto `gsd/phase-15-legacy-discovery-mapping`. The worktree and its temporary branch are removed.

**Where verification ran:** in the isolated worktree (a copy of the repo at the fix commits), with `CSPS_TEST_SQL=localdb` set for that one process. The same commits are now on the phase branch, so the numbers can be reproduced from the main checkout.

## Verification

- `tests/Csps.LegacyFitCheck.Tests`: total 565, failed 0, succeeded 563, skipped 2 (the two skips are the existing "may not create symbolic links" cases).
- `tests/Csps.ArchitectureTests`: total 622, failed 0, succeeded 622, skipped 0.
- `dotnet build tests/Csps.LegacyFitCheck.Tests --no-incremental`: 0 warnings, 0 errors.
- `ToolSourceRulesTests` is inside the 565 and passes. No SQL was added anywhere.
- `gitleaks git --staged` ran before each of the five commits: no leaks. No local paths in any diff.

## Fixed Issues

### WR-01: The unfinished-order list silently drops orders the draft mapping cannot place

**Status:** fixed
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs`, `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs`, `tests/Csps.LegacyFitCheck.Tests/UnfinishedOrdersTests.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commit:** 312c1b94
**Applied fix:** `UnfinishedOrdersResult` has a new `NotListed` list of legacy ids (an order that is not deleted, and has no snapshot or no known status). The summary prints "Orders not listed (no date or unknown status): N". The private unfinished-orders file gets a section "Orders not listed (no date or unknown status)" with the ids, only when there are some. Tests: a null date, an unknown status word, a deleted undated order (not listed), none listed on clean data, and two end-to-end runner tests.

### WR-02: The balance preview adds money that the import path would drop or refuse

**Status:** partly fixed (the one-matcher part is NOT done: see "Needs an owner decision")
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs`, `tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs`, `tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commit:** b3de76f0
**Applied fix:**
- Order expenses with no `SpentDate` are skipped and counted (company expenses with no date are kept, as the mapping keeps them).
- Payments whose order is not importable are skipped and counted. "Importable" is "the draft mapping gave the order a snapshot" (so no date, unknown status, no usable type, deleted or missing order). `LegacyMoney` has a new `ImportableOrderIds`.
- A transfer with the same account on both sides (the Legacy holder or one staff member) now counts as skipped, not counted.
- New result counts `UnplacedPaymentsLeftOut` and `UndatedOrderExpensesLeftOut`. They are not printed in the summary (see open items).
- One test per case in `BalancePreviewTests`, plus an end-to-end test in `ReviewRunnerTests`. An existing runner fixture expense had no date, so it now has one.

### WR-03: People matching ignores whether a live staff account is deleted or deactivated

**Status:** fixed (follows D-58)
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs`, `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs`, `tests/Csps.LegacyFitCheck.Tests/Fakes/FakeLiveCopy.cs`, `tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commit:** c2ac8a07
**Applied fix:** Deleted accounts are left out of the email and display-name indexes, so they are never matched and never make an active account ambiguous. An owner override that names a deleted account is reported as an unknown staff account (it follows from "left out of the indexes"). An inactive account can still be matched. `PeoplePair` has a new `AccountInactive` flag, and the private pairs file writes "{email} (account inactive)". The summary (counts only) is unchanged. `FakeLiveCopy` gained `AddInactiveStaffAsync` and `AddDeletedStaffAsync`.

### WR-04: The review privacy check refuses a clean summary when a person is named like a role word

**Status:** fixed
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs`, `tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commit:** 90e561df
**Applied fix:** The allowed list is now the legacy status words, the legacy role names, `Roles.Admin` and `Roles.Manager`, and the new `ReviewRenderer.Vocabulary` (none, email, user name, display name, owner override, ok, flagged, n/a, yes, no, absent, present, present and retired). A theory test runs the review with a legacy user named `admin`, `Manager`, `Company`, `none`, `flagged` and `email`. All six failed before the fix and pass after it.

### WR-05: The generated balance-preview file hard-codes "the Dec 3 backup"

**Status:** fixed
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commit:** c64bd7e2
**Applied fix:** The line now reads "confirm nothing was recorded on the live copy since the backup this copy was restored from." The existing test that pinned "Dec 3 backup" now pins the new wording and checks "Dec 3" is gone.

## Needs an owner decision (nothing was chosen)

### WR-02, one-matcher part (D-59): stopped

D-59 asks the trial mapping (`PeopleMatching.Resolve`) to use the same matcher as the preview (user name, then a unique display name). That matcher needs each legacy user's first and last name. The 7.1 read model (`LegacyUserRow`, used by `fit-check` and by `LegacyOrderSet`) reads only Id, UserName and Email on purpose. `LegacyModelTests.TheModelReadsNoCreatorStampOrPersonNameColumn` bans `FirstName` and `LastName` there and pins the AspNetUsers column set to Email, Id, UserName.

So doing D-59 means the 7.1 `fit-check` verb starts reading two person-name columns into memory (never printed; they would join the privacy self-check values), and that test and its rule change. That is a privacy-posture change, so it is not mine to choose. Options:

1. Recommended: allow it. Add `FirstName` and `LastName` to the 7.1 model, move the resolver into `Mapping` so both paths call it, add the two columns to the fit-check privacy values, and update the pinned column test and `docs/operations/legacy-fit-check.md`. A shared name then resolves the same way in the preview and the trial mapping. A name held by two legacy users goes to the Legacy holder in both (today the trial gives it to the first user).
2. Keep the 7.1 model narrow, and let only the `review` verb pass the names it already reads into the trial mapping. The `fit-check` verb would still match by user name only, so the two would still differ there.
3. Reverse D-59 for the display-name step: drop the display-name match from the preview so both use the user name only.

## Open items for the owner (wording, not decided)

- The summary line "Legacy transfers skipped (both sides Legacy holder)" is now too narrow, because the count also holds same-staff transfers. I left the text alone. A suggested replacement is "Legacy transfers skipped (same account on both sides)". Its test pin is in `ReviewRunnerTests`.
- The two new counts (`UnplacedPaymentsLeftOut`, `UndatedOrderExpensesLeftOut`) are on the result but not printed. If the owner wants them in the summary, that is a wording choice.
- The owner's list for expenses was "order expenses with no `SpentDate`" only. An order expense on an order that will not import (no date, unknown status) is still added, the same as before. If the preview should also skip those, say so.
- The section text in the private unfinished list ("The draft mapping cannot place these orders, so they are not in the table above.") is my wording; change it if you prefer other words.

---

_Fixed: 2026-12-11T23:25:00-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
