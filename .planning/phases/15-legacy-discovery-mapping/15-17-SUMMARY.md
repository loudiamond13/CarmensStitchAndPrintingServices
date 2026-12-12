---
phase: 15-legacy-discovery-mapping
plan: 17
subsystem: legacy-discovery-tooling
tags: [csharp, linq, localdb, tdd, read-only, people-matching]
created: "2026-12-11T07:50:00-06:00"
updated: "2026-12-11T07:50:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-07 review verb, LiveCopyReader, LiveStaff, FakeLiveCopy and the PrivacySelfCheck summary guard; plan 15-16 full discovery model and FakeLegacyRestore"
provides:
  - "PeopleProposal.Build: D-07 pseudonyms, matching by email then user name then display name, ambiguity and the D-08 role rule, as a pure function"
  - "PeopleOverrides.Parse: strict `Legacy staff N: email or none` lines; errors name the line number only"
  - "review verb writes the private people-pairs-{stamp}.md under _local and adds match counts and a `## People by pseudonym` table (no names) to the summary"
affects: [15-11, 15-18, 15-19]

plan_head_before: b870a50930beaafba4c79716f0ec04c2b7257162
plan_head_after: 1141a28e06669f9f1311d008b433f53e7c0d861b
actuals:
  tokens: 18700
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Matching is pure (rows in, pairs out); the runner only reads and writes"
    - "Anything that could echo the owner's file reports a line number only"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Discovery/PeopleProposal.cs
    - tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs

key-decisions:
  - "An ambiguous pair keeps no account and is never merged; an override (or two) from the owner resolves it, and an override clears the flag on that pair only"
  - "Overrides skip blank lines and lines starting with # or * (a title and the timestamp line the owner's rules require in markdown files); every other line must be `Legacy staff N: email or none`, each N once"
  - "An override that names no live staff email, or a legacy staff number that does not exist, fails the run (no guessing), by line number only"
  - "The pairs file is written before the summary, and only after the restore-unchanged check and the summary privacy check pass"

requirements-completed: [MIG-02]

coverage:
  - id: D1
    description: "D-07 pseudonyms are numbered in ordinal order of the legacy user id, and matching goes email, then user name, then display name; blank values never match; unmatched users go to the Legacy holder"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs (PseudonymsAreNumberedInOrdinalOrderOfTheLegacyUserId, EmailBeatsUserNameAndDisplayName, UserNameThatIsACspsEmailMatchesWhenTheLegacyEmailIsBlank, DisplayNameMatchesFirstAndLastNameIgnoringCaseAndSpaces, AnUnmatchedUserAndOneWithBlankValuesGoToTheLegacyHolder)"
        status: pass
    human_judgment: false
  - id: D2
    description: "An account two legacy users would both get, or two accounts one user could mean, is marked ambiguous and merged with nobody"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs (TwoLegacyUsersThatMatchTheSameAccountAreBothAmbiguousAndNeitherIsMerged, OneLegacyUserWhoseNamesFitTwoAccountsIsAmbiguous, AnAmbiguousPairStaysAmbiguousUntilTheOwnerNamesIt)"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs#TwoLegacyUsersWhoMatchTheSameAccountAreMarkedForTheOwnerToChoose"
        status: pass
    human_judgment: false
  - id: D3
    description: "D-08 role rule: Company to Manager, Employee to Admin, Admin to any staff role pass; any other matched pair, and a matched user with no legacy role, is flagged"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs (TheRoleRuleChecksEachMatchedPair, AMatchedUserWithNoLegacyRoleIsFlaggedAndAUserWithTwoRolesPassesWhenOneRoleFits)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The real pairs go only to _local/legacy-discovery/people-pairs-{stamp}.md; the summary lists pseudonyms and role words only and holds no name or email; the console shows counts and paths only"
    requirement: MIG-02
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (ThePeoplePairsFileHoldsTheRealPairsAndTheSummaryOnlyCounts, ThePseudonymTableInTheSummaryHoldsRolesAndMatchStateButNoNames, TheConsoleShowsCountsAndPathsOnly, TheSummaryNeverHoldsAValueEitherCopyHolds)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Owner overrides parse strictly, are applied on the next run and counted, and are never printed; a bad line, an unknown email, an unknown number or a linked overrides file fails by line number or a fixed sentence with no files written"
    requirement: MIG-02
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/PeopleProposalTests.cs (OverridesParse..., ALineInAnotherFormThrowsWithItsLineNumberAndNeverItsText, AnOverrideNamesTheAccountAndIsAppliedAfterMatching, AnOverrideEmailThatMatchesNoLiveStaff...)"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/ReviewRunnerTests.cs (OwnerOverridesAreAppliedAndCountedWithoutBeingPrinted, AMalformedOverridesFileFailsWithTheLineNumberOnlyAndWritesNoFiles, AnOverrideThatNamesNothingRealFailsWithTheLineNumberOnlyAndWritesNoFiles, AnOverridesFileInsideALinkedFolderIsRefusedAndNothingIsWritten)"
        status: pass
    human_judgment: false

duration: 30min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 17: The `review` verb proposes legacy-to-CSPS people pairs, flags every doubt and applies the owner's corrections Summary

**`review` now proposes a CSPS account for every legacy user (pseudonym `Legacy staff N`, matched by email, user name, then display name), flags ambiguous and role-breaking pairs for the owner, writes the real pairs only to a private file under `_local`, and applies the owner's `people-overrides.md` corrections on the next run.**

*Created: 2026-12-11T07:50:00-06:00 · Updated: 2026-12-11T07:50:00-06:00*

## Accomplishments

- `PeopleProposal.Build` is pure. It numbers pseudonyms with an ordinal sort of the legacy user id, tries email, then user name (against CSPS emails), then trimmed case-insensitive first and last name, and sends unmatched or blank users to the Legacy holder (no account, `MatchedBy` none). If two legacy users land on one account, or one user's names fit two accounts, every pair involved is `Ambiguous` with no account and a candidate list. Nobody is merged.
- The D-08 role rule: legacy Company to CSPS Manager, Employee to Admin, Admin to any staff role pass. Anything else matched, including a matched user with no legacy role or an unknown role word, is `Flagged`.
- `PeopleOverrides.Parse` accepts `Legacy staff N: <email or none>`; a bad line throws `PeopleOverridesFormatException` holding the line number only. Overrides apply after matching, clear the ambiguity on that pair, and are counted.
- `ReviewRunner` reads the overrides first (inside `_local`, with link refusal on `_local`, `legacy-discovery` and the file), reads legacy users (five columns, no credential column), roles and role links inside the existing never-committed transaction, builds the proposal, and writes `people-pairs-{stamp}.md` then `review-summary-{stamp}.md`.
- The summary gains `Matched by email`, `Matched by user name`, `Matched by display name`, `Unmatched (Legacy holder)`, `Ambiguous`, `Role rule flags`, `Owner overrides applied` and the `## People by pseudonym` table. It still passes `PrivacySelfCheck`. The private pairs file skips that check on purpose.
- Console: the summary path, the pairs path, `Legacy users`, `CSPS staff on the live copy`, `Ambiguous` and `Role rule flags`. No names, emails or override text.
- No change under `src/`. No package added or bumped. No real database run.

## Task Commits

1. **Task 1 RED:** `ceee59d0` test(15-17): add failing tests for people pairs, the role rule and owner overrides
2. **Task 1 GREEN:** `a0d476a5` feat(15-17): propose a CSPS account for each legacy user and check the role rule
3. **Task 2 RED:** `b66d15fe` test(15-17): add failing tests for the private pairs file, the pseudonym table and overrides
4. **Task 2 GREEN:** `1141a28e` feat(15-17): review writes the private people pairs and a pseudonym table, and applies owner overrides

## TDD Gate Compliance

The plan is `type: execute`; the `check tdd-red-evidence` classifier was not run because the xunit v3 Microsoft Testing Platform output is not one of its formats (same as earlier phase 15 plans).

- **Task 1 RED:** the tests compiled against a skeleton `PeopleProposal` that proposed nothing: `total: 34, failed: 33, succeeded: 1`. Each failure was on a planned assertion (for example `result.Pairs should have single item but had 0 items`, index out of range on the empty pair list), not on a build or fixture fault.
- **Task 1 GREEN:** `Passed! total: 34 failed: 0 succeeded: 34`.
- **Tracer gate:** not a tracer plan.
- **Task 2 RED:** `ReviewRunnerTests`: `total: 27, failed: 9, succeeded: 17, skipped: 1`. All nine failed on assertions about the new files, counts and messages (for example no `people-pairs` file, exit code not 1), not on build or fixture faults.
- **Task 2 GREEN:** the three-class verify: `Passed! total: 100 failed: 0 succeeded: 99 skipped: 1`.
- No REFACTOR change.

## Verification Evidence

- Task 1 verify (`--filter-class "*PeopleProposalTests"`): `Passed! total: 34 failed: 0 succeeded: 34 skipped: 0`.
- Task 2 verify (`CSPS_TEST_SQL=localdb`, `*ReviewRunnerTests`, `*PeopleProposalTests`, `*ToolSourceRulesTests`): `Passed! total: 100 failed: 0 succeeded: 99 skipped: 1`.
- `dotnet build Csps.slnx -warnaserror`: `Build succeeded. 0 Warning(s) 0 Error(s)`.
- Full tool suite after preflight (ports free; the only other process was plan 15-08's own test run in its worktree, using its own `CSPS_Test_` databases): `Passed! total: 432 failed: 0 succeeded: 430 skipped: 2`. The two skips are the file symbolic-link cases (`FindingsTests.AFindingsFileThatIsALinkIsRefusedAndItsTargetIsLeftAlone` and my `AnOverridesFileThatIsALinkIsRefusedAndNothingIsWritten`): this account may not create file symbolic links.
- Acceptance greps: `Legacy staff` in PeopleProposal.cs = 6, `Ambiguous` = 11, `RenderPeoplePairs` in ReviewRenderer.cs = 1, `People by pseudonym` = 1, `PeopleProposal.Build` in ReviewRunner.cs = 1.
- `git diff --stat -- src` prints nothing.
- gitleaks found no leaks on each staged change. No real host, database id, email, local path or real data in the new files: fakes use `SENTINEL-` values and `example.invalid`. No em dash or en dash in the new code.
- No file under `_local/` was read or created in the repo; this worktree has no `_local` folder (tests use a temp folder they delete).

## Deviations from Plan

None to the plan's behavior. Notes on wording and choices, not rule deviations:

- The plan's `PeoplePair(Pseudonym, LegacyUserId, MatchedStaffId, MatchedBy, RoleCheck, Ambiguous)` gained three fields: `LegacyRoles`, `StaffRole` and `CandidateStaffIds`. The summary table needs the roles, and the private file needs to list the candidates of an ambiguous pair. Nothing else reads the record yet.
- `Build` takes the full-model row types (`FullAspNetUsersRow`, `FullAspNetRolesRow`, `FullAspNetUserRolesRow`) because the old `Legacy*Row` types carry no first or last name. The runner projects only five user columns into them (no phone number, no credential column).
- `ReviewSummary` gained a fourth field, `People`. Nothing outside the review runner and renderer builds it.
- The commit trailer names Claude Sonnet 5.5, the model that ran this plan, from the harness attribution rule. The plan text asked for "Claude Opus 5.5".
- The Task 2 plan text says the link refusal is for "an overrides file reached through a link". The runner also refuses a linked `_local` or `legacy-discovery` folder. The junction case runs here (a junction needs no privilege); the file-symlink case skips on this account.

## Questions for the owner (rulings the plan did not give)

- **Overrides file extras:** the parser skips blank lines and lines starting with `#` or `*` so the owner can keep a title and the timestamp line the markdown rules require. Say if you want it stricter.
- **Inactive or soft-deleted CSPS staff:** matching does not look at `IsActive` or `IsDeleted`, because the plan did not say. A legacy user can be proposed against a deactivated account. The private file does not show the state. Say if those accounts should be skipped or flagged.
- **Role words in the privacy check:** the summary now holds the role words Admin, Company, Employee and Manager. If a real legacy person's first or last name is exactly one of those, `PrivacySelfCheck` refuses the summary (`Failed: the summary held a personal value, so it was not written.`). I did not pass those words as allowed words because that loosens the guard. Plan 15-11 will show the failure if it happens.

## Limits worth knowing

- Counts: the three `Matched by` lines count automatic matches that no override replaced. A pair set by an override is counted in `Owner overrides applied`, and a pair the owner sent to `none` counts under `Unmatched (Legacy holder)`.
- If the owner overrides only one of two ambiguous legacy users, the other stays ambiguous until named.
- An overrides email that matches more than one live account (not possible with unique sign-in addresses) is reported as naming no CSPS staff account.
- The pairs file is created before the summary file; if the summary write fails after that (for example a name clash), a pairs file remains in `_local`. Both stay private.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema change. T-15-18 is mitigated: pairs and overrides are written and read only under `_local` with link refusal, console and summary hold counts and pseudonyms only, the summary passes `PrivacySelfCheck`, and parse and apply errors name the line number only. T-15-19: ambiguous matches are never merged, role-breaking pairs are flagged, and the owner confirms in plan 15-11. T-15-20: strict line form, and an unknown email or number fails the run. T-15-SC: no package was added or bumped.

## Issues Encountered

- The first Task 1 test build failed on an internal enum used in a public test theory parameter (CS0051); the theory now takes strings. The first link-folder test read the junction target after cleanup; the check now runs through an `inspect` callback before cleanup. Both were test code, fixed before the GREEN commits.
- No other fixes.

## Self-Check: PASSED

- Created files exist on disk: `PeopleProposal.cs`, `PeopleProposalTests.cs` (and the changed `ReviewRunner.cs`, `ReviewRenderer.cs`, `ReviewRunnerTests.cs`).
- Commits `ceee59d0`, `a0d476a5`, `b66d15fe` and `1141a28e` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them). `_local` is not staged and the worktree has no `_local` folder.
