---
phase: 15-legacy-discovery-mapping
created: 2026-12-11T23:25:00-06:00
updated: 2026-12-12T05:25:00-06:00
fixed_at: 2026-12-12T00:05:00-06:00
review_path: .planning/phases/15-legacy-discovery-mapping/15-REVIEW.md
iteration: 1
findings_in_scope: 5
fixed: 5
skipped: 0
partial: 0
status: all_fixed
---

# Phase 15: Code Review Fix Report

*Created: 2026-12-11T23:25:00-06:00 · Updated: 2026-12-12T05:25:00-06:00*

**Fixed at:** 2026-12-12T00:05:00-06:00 (WR-02 matcher part added in a second pass, after owner ruling D-60)
**Source review:** `.planning/phases/15-legacy-discovery-mapping/15-REVIEW.md`
**Iteration:** 1

**Summary:**
- Findings in scope: 5 (WR-01 to WR-05; Info items were not in scope)
- Fixed: 5 (WR-01 to WR-05)
- Skipped: 0

Each fix was written test first. The new tests failed (compile error or assertion) before the change and pass after it. The fixes were made in isolated git worktrees and fast-forwarded onto `gsd/phase-15-legacy-discovery-mapping`. The worktrees and their temporary branches are removed.

**Where verification ran:** in the isolated worktree (a copy of the repo at the fix commits), with `CSPS_TEST_SQL=localdb` set for that one process. The same commits are now on the phase branch, so the numbers can be reproduced from the main checkout.

## Verification

- `tests/Csps.LegacyFitCheck.Tests` (final, after the second pass): total 583, failed 0, succeeded 581, skipped 2 (the two skips are the existing "may not create symbolic links" cases). The first pass ended at 565 total, the D-60 pass at 579.
- `tests/Csps.ArchitectureTests`: total 622, failed 0, succeeded 622, skipped 0.
- `dotnet build tests/Csps.LegacyFitCheck.Tests --no-incremental`: 0 warnings, 0 errors.
- `ToolSourceRulesTests` is inside the 583 and passes. No SQL was added anywhere.
- `gitleaks git --staged` ran before each of the six commits: no leaks. No local paths in any diff.

## Fixed Issues

### WR-01: The unfinished-order list silently drops orders the draft mapping cannot place

**Status:** fixed
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/UnfinishedOrders.cs`, `tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs`, `tests/Csps.LegacyFitCheck.Tests/UnfinishedOrdersTests.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commit:** 312c1b94
**Applied fix:** `UnfinishedOrdersResult` has a new `NotListed` list of legacy ids (an order that is not deleted, and has no snapshot or no known status). The summary prints "Orders not listed (no date or unknown status): N". The private unfinished-orders file gets a section "Orders not listed (no date or unknown status)" with the ids, only when there are some. Tests: a null date, an unknown status word, a deleted undated order (not listed), none listed on clean data, and two end-to-end runner tests.

### WR-02: The balance preview adds money that the import path would drop or refuse

**Status:** fixed (preview rules in the first pass; one matcher in the second pass, after owner ruling D-60)
**Files modified:** `tools/Csps.LegacyFitCheck/Discovery/BalancePreview.cs`, `tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs`, `tests/Csps.LegacyFitCheck.Tests/BalancePreviewTests.cs`, `tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs`
**Commits:** b3de76f0 (preview rules), c9470879 (one matcher)
**Applied fix:**
- Order expenses with no `SpentDate` are skipped and counted (company expenses with no date are kept, as the mapping keeps them).
- Payments whose order is not importable are skipped and counted. "Importable" is "the draft mapping gave the order a snapshot" (so no date, unknown status, no usable type, deleted or missing order). `LegacyMoney` has a new `ImportableOrderIds`.
- A transfer with the same account on both sides (the Legacy holder or one staff member) now counts as skipped, not counted.
- New result counts `UnplacedPaymentsLeftOut` and `UndatedOrderExpensesLeftOut`. They are not printed in the summary (see open items).
- One test per case in `BalancePreviewTests`, plus an end-to-end test in `ReviewRunnerTests`. An existing runner fixture expense had no date, so it now has one.
- One matcher (D-59, D-60, commit c9470879): the resolver (user name, then a display name held by exactly one legacy user) moved to `Mapping/LegacyPersonResolver.cs`, generic over a new `ILegacyPerson`. `PeopleMatching.Resolve` (trial mapping) and `BalancePreview` both call it. A display name or user name held by two legacy users now goes to the Legacy holder in the trial too (it used to go to the first user), with the existing `person.unknown-name` reason.
- The 7.1 read model `LegacyUserRow` now reads `FirstName` and `LastName`, in memory only. They join the fit-check privacy values, so the self-check refuses a summary that holds one. `LegacyModelTests` now allows only those two person columns (creator stamps and every other person column stay banned); the test is renamed `TheModelReadsNoCreatorStampOrPersonColumnBeyondTheFirstAndLastName`. `docs/operations/legacy-fit-check.md` says so (updated timestamp bumped).
- New tests: display-name match in the trial, shared display name, shared user name, user name beats display name, role name on a display-name match, a theory that the trial matching and the preview resolver agree, and a fit-check test that a summary holding a first name is refused (it fails when the names are left out of the privacy values).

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

## Follow-ups (D-61)

The owner approved the four open items (ruling D-61). Commit 8b9a9ef3 applies them, test first (the new tests failed before the change):

1. The summary label is now exactly "Legacy transfers skipped (same account on both sides)". The test that pinned the old text is updated.
2. The summary prints the two new counts: "Payments left out (order will not import): N" and "Order expenses left out (no date): N". Both are pinned in tests. The privacy check's allowed vocabulary gained the fixed words of these lines, so a person named like one of them (such as Will) does not block the run. A test runs the review with legacy users named `will`, `import` and `date`. The last two failed before the vocabulary change. `date` was also a gap from the WR-01 line "Orders not listed (no date or unknown status)", so `unknown` and `status` were added too.
3. The balance preview now also leaves out order expenses whose order will not import (same test as payments: the draft mapping gives the order a snapshot). Folding them into the undated count would not be honest, so there is a third count, printed as "Order expenses left out (order will not import): N". An expense with no date is counted once, in the undated line. An expense on a deleted order is still left out without a count, as before. One preview test and an end-to-end runner test cover it.
4. The sentence in the private unfinished list ("The draft mapping cannot place these orders, so they are not in the table above.") is kept as is. No code change.

## Earlier open items (now resolved by D-61)

- The summary line "Legacy transfers skipped (both sides Legacy holder)" is now too narrow, because the count also holds same-staff transfers. I left the text alone. A suggested replacement is "Legacy transfers skipped (same account on both sides)". Its test pin is in `ReviewRunnerTests`.
- The two new counts (`UnplacedPaymentsLeftOut`, `UndatedOrderExpensesLeftOut`) are on the result but not printed. If the owner wants them in the summary, that is a wording choice.
- The owner's list for expenses was "order expenses with no `SpentDate`" only. An order expense on an order that will not import (no date, unknown status) is still added, the same as before. If the preview should also skip those, say so.
- The section text in the private unfinished list ("The draft mapping cannot place these orders, so they are not in the table above.") is my wording; change it if you prefer other words.

---

_Fixed: 2026-12-11T23:25:00-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
