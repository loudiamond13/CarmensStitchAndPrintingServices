---
phase: 15-legacy-discovery-mapping
plan: 08
subsystem: legacy-discovery-tooling
tags: [csharp, ef-core, linq, sql-server, localdb, tdd, read-only, privacy]
created: "2026-12-11T07:55:00-06:00"
updated: "2026-12-11T07:55:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-06 ConstraintCatalog and the schema facts layout; plan 15-16 the full model, credential and person annotations and FakeLegacyRestore"
provides:
  - "ColumnProfile: a counts-only shape of every column of the 17 legacy tables"
  - "PeopleMentions: how the 18 person columns name people (user name, display name, blank, other) and the user account counts"
  - "Schema facts sections: Value shapes, People in records, User accounts"
  - "The privacy check now covers every text value and name the run read"
affects: [15-09, 15-12, 15-17, 15-18]

plan_head_before: b870a50930beaafba4c79716f0ec04c2b7257162
plan_head_after: 0f450bc42f069f976ca980c2d07d505e766ff00b
actuals:
  tokens: 15400
  tasks: 3
  commits: 6

tech-stack:
  added: []
  patterns:
    - "Generic per-table profiling: the model is walked, each CLR row type is reached by reflection into a generic helper, and every count is server-side LINQ through EF.Property (no raw SQL)"
    - "Secret columns get null counts only; the password presence count is reached through a model annotation, never by name outside the model file"
    - "Only identity columns of AspNetUsers are projected, so no secret column crosses the connection"

key-files:
  created:
    - tools/Csps.LegacyFitCheck/Discovery/ColumnProfile.cs
    - tools/Csps.LegacyFitCheck/Discovery/PeopleMentions.cs
    - tests/Csps.LegacyFitCheck.Tests/ColumnProfileTests.cs
    - tests/Csps.LegacyFitCheck.Tests/PeopleMentionsTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
    - tools/Csps.LegacyFitCheck/Source/LegacyFullModel.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs

key-decisions:
  - "A new model annotation (PasswordAnnotation) marks the one credential column whose presence is counted, so the tool never names it (the four AspNetUsers secrets all carry the same CredentialAnnotation value)"
  - "Facts columns follow the database order (taken from the catalog facts), because EF lists model properties alphabetically after the key"
  - "Text values that are only digits and shorter than 7 characters are not fed to the privacy check: they would collide with the counts in the file and cannot name a person"
  - "Heading words, column names and role names are allowed words for the privacy check, so a harmless stored value such as an order type called Other cannot stop a real run by matching a heading"
  - "Both 'Lockout set' (a lockout end is stored) and 'Lockout enabled' (the setting) are printed, because the plan word 'lockouts' could mean either"
  - "A stored email counts as a user name when classifying person columns; a first name alone and 'First Last' count as display names; a last name alone is not matched"
  - "A null or empty person value counts under Blank"

patterns-established:
  - "Counts-only profile: a count that does not apply to a column kind is null and renders as an empty cell"

requirements-completed: [MIG-01]

coverage:
  - id: D1
    description: "Every column of every table has a counts-only shape: rows, nulls, blanks, longest text, edge spaces, more than two decimals, negatives, zeros, time part, Manila day shift, earliest and latest year, true count; an empty table is still listed"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/ColumnProfileTests.cs (16 facts)"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs#TheFactsFileHoldsTheValueShapeOfEveryOrdersColumnAndNeverTheName"
        status: pass
    human_judgment: false
  - id: D2
    description: "Money is described by counts only (no sum, minimum, maximum or amount), trailing spaces are found with StartsWith/EndsWith and counted in the longest length"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "ColumnProfileTests#AMoneyColumnCountsMoreThanTwoDecimalsNegativesAndZerosOnly and #TheLongestTextCountsTrailingSpaces"
        status: pass
      - kind: command
        ref: "grep -v '^\\s*//' ColumnProfile.cs | grep -c 'Sum(' prints 0"
        status: pass
    human_judgment: false
  - id: D3
    description: "The date-shift count is exact at the boundary: 15:59:59 is the same Manila day, 16:00:00 the next, and the count matches LegacyDates for every hour"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "ColumnProfileTests#ADateColumnSeparatesTheTimePartAndTheManilaDayShiftAtTheBoundary and #ADayShiftCountMatchesTheMappingRuleForEveryHourOfTheDay"
        status: pass
    human_judgment: false
  - id: D4
    description: "Person columns are counted by how they name people (user name, display name, blank, other) and user accounts are counted per role and by settings, with no name or secret in the file"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "tests/Csps.LegacyFitCheck.Tests/PeopleMentionsTests.cs (8 facts)"
        status: pass
      - kind: integration
        ref: "DiscoveryRunnerTests#TheFactsFileCountsHowRecordsNamePeopleAndDescribesTheUserAccounts"
        status: pass
    human_judgment: false
  - id: D5
    description: "Secret columns show rows and null counts only, their values are never read, and a read value that appears in the facts stops the run with exit 1 and no file"
    requirement: MIG-01
    verification:
      - kind: unit
        ref: "ColumnProfileTests#ASecretColumnShowsRowsAndNullsOnlyAndItsValuesAreNeverRead"
        status: pass
      - kind: integration
        ref: "DiscoveryRunnerTests#AReadValueThatAppearsInTheFactsStopsTheRunWithNoFile"
        status: pass
      - kind: unit
        ref: "DiscoveryModelTests#CredentialColumnsAreMarkedAndNamedNowhereElse"
        status: pass
    human_judgment: false

duration: 55min
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 08: The facts file describes every column's value shape and how records name people Summary

**The `schema` facts now hold a counts-only shape of every column (with exact trailing-space, money-precision and Manila day-shift counts), a count of how each person column names people, and the user account counts, all checked by the privacy self-check against every value the run read.**

*Created: 2026-12-11T07:55:00-06:00 · Updated: 2026-12-11T07:55:00-06:00*

## Accomplishments

- **ColumnProfile** walks the EF model (the 17 table-mapped types) and builds each count with server-side LINQ through `EF.Property`. Text: rows, nulls, blanks, longest text, edge spaces. Money and whole numbers: more than two decimals, negatives, zeros. Dates: time part, Manila day shift (stored hour 16 or later), earliest and latest year. Flags: true count. Secret columns: rows and nulls only. DateTimeOffset: nulls only.
- **Exact longest length.** SQL `LEN` ignores trailing spaces, so the longest text is taken as the length of the value plus one letter, minus one. A 30-letter value with 5 trailing spaces reports 35.
- **PeopleMentions** reads only `UserName, Email, FirstName, LastName` from AspNetUsers (a projection, so no secret column crosses the connection), then classifies each person column's distinct values with their row counts: user name, display name (`First Last` or first name alone), blank (null or empty), other. Matching trims and ignores case. User accounts: total, per role, no role, more than one role, email confirmed, lockout set, lockout enabled, two-factor, password hash present.
- **Facts file** gets `## Value shapes` (one table per legacy table, columns in database order), `## People in records` and `## User accounts`. Counts that do not apply to a column are empty cells.
- **Privacy self-check** now gets every distinct text value read from non-secret columns plus every name read from the users. Heading words, column names and role names are allowed words so ordinary stored words (for example an order type named `Other`) cannot block a real run by matching a heading. A real hit still stops the run: exit 1, "Failed: the facts held a personal value, so they were not written.", no file (tested with a stored note equal to a word the file prints).

## Task Commits

1. **Task 1 RED:** `e5f63f1e` test(15-08): add failing tests for the value shape of one text column
2. **Task 1 GREEN (tracer):** `59634437` feat(15-08): profile every text column by counts and add Value shapes to the facts
3. **Task 2 RED:** `8d3b1f9b` test(15-08): add failing tests for money, date, flag and empty-table shapes
4. **Task 2 GREEN:** `d024646a` feat(15-08): profile money, whole numbers, dates and flags by counts only
5. **Task 3 RED:** `da8dcac5` test(15-08): add failing tests for people counts and user account counts
6. **Task 3 GREEN:** `0f450bc4` feat(15-08): count how records name people and describe the user accounts

## TDD Gate Compliance

- **RED (Task 1):** 6 failed of 15 on the planned assertions (the stand-in `ColumnProfile` returned nothing; the runner facts had no `## Value shapes`).
- **RED (Task 2):** `total: 28, failed: 7, succeeded: 21` (money, whole numbers, dates, day shift, flags, empty table; the secret and person facts already passed from Task 1).
- **RED (Task 3):** `total: 21, failed: 9, succeeded: 12` on people and account counts and the runner facts (the stand-in `PeopleMentions` returned nothing).
- **GREEN:** after each task the new facts passed. Final full tool suite after preflight: `Passed! total: 416 failed: 0 succeeded: 415 skipped: 1` (the one skip is the symbolic-link test noted in plan 15-15).
- The `check tdd-red-evidence` classifier was not run: xunit v3 Microsoft Testing Platform output is not one of its formats (same as plans 15-01 to 15-16).
- **Tracer gate:** after Task 1 the verify command was re-run (`total: 15, failed: 0`) before the expansion tasks; auto mode was off and the verify is automated-only, so no human checkpoint was raised.
- No REFACTOR change.

## Verification Evidence

- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` (after preflight: all four ports free, no dev or test processes): `Passed! total: 416, failed: 0, succeeded: 415, skipped: 1`.
- `dotnet build Csps.slnx -warnaserror`: `0 Warning(s) 0 Error(s)`.
- Acceptance greps: `ColumnProfile.ProfileAsync` in DiscoveryRunner.cs = 1, `Value shapes` = 1, `People in records` = 1, `User accounts` = 1 (SchemaFactsRenderer.cs), `CredentialAnnotation` in ColumnProfile.cs = 1, `Sum(` outside comments in ColumnProfile.cs = 0.
- `DiscoveryModelTests#CredentialColumnsAreMarkedAndNamedNowhereElse` and `ToolSourceRulesTests` (no raw SQL or logging in the tool) pass in the full suite.
- gitleaks found no leaks on every staged change. No real value, host name, email or local path is in the new files: the tests use `SENTINEL-` values and `example.invalid`. No real run was made (plan 15-12 runs it) and no `_local` file was read or created (`_local` does not exist in this worktree).
- No em dash or en dash in any new or edited tool or test file.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] A second model annotation to reach the password presence count**
- **Found during:** Task 3
- **Issue:** The plan says to count the password hash "through the annotation, never by name", but all four AspNetUsers secrets carry the same `CredentialAnnotation` value (`true`), so the annotation cannot tell the password hash from the others, and the name may appear in no file except the model.
- **Fix:** Added `LegacyFullModel.PasswordAnnotation` and set it on that one column. Only a `!= null` count is taken from it. `LegacyFullModel.cs` was not in the plan's file list but is the one file allowed to name credential columns.
- **Files modified:** `tools/Csps.LegacyFitCheck/Source/LegacyFullModel.cs`
- **Commit:** `0f450bc4`

**2. [Rule 2 - Missing critical functionality] Short numbers are not fed to the privacy check; heading and column words are allowed words**
- **Found during:** Task 1 design, against RESEARCH-style real data
- **Issue:** Feeding every stored text value to the privacy check would stop a real run whenever a stored value equals a printed count (a Note of `150`) or a heading word (an order type called `Other`). Those values reveal nothing, and a false stop would waste the real run in plan 15-12.
- **Fix:** Digit-only values shorter than 7 characters are not kept (a phone number is longer), and the table names, column names, role names and the renderer's fixed heading words are allowed words. Tested by `ShortNumbersAreNotKeptForThePrivacyCheck`. This relaxes the check only for values that cannot be a person.
- **Commit:** `59634437`, `0f450bc4`

**3. [Rule 1 - Bug] EF lists model columns alphabetically, not in database order**
- **Found during:** Task 2
- **Fix:** The renderer orders each table's shapes by the catalog column position. Tested by `EachValueShapeTableListsItsColumnsInTheDatabaseOrder`.
- **Commit:** `d024646a`

### Plan wording interpreted

- "Lockouts" is printed twice: `Lockout set` (a lockout end is stored) and `Lockout enabled` (the setting). The owner can drop one in the Markdown doc.
- The plan's `ProfileAsync` and `CountAsync` "return the shapes plus the text values", so each returns a result record (`ColumnProfileResult`, `PeopleMentionsResult`) holding the list and the values read.
- The commit trailer names Claude Sonnet 5.5 (the harness attribution rule), not the "Claude Opus 5.5" the plan text asked for.

## Known Limits

- The privacy self-check still refuses on any whole-word match between a read value and the file. Ordinary stored words that the file also prints and that are not column names, table names, role names or the fixed heading words (for example `unchanged`, `Database`) would stop a run. That is the existing, deliberate behavior and fails safe.
- The facts print a distinct person value count only as counts per class; the same user can appear as user name in one column and display name in another, which is the point of D-08.
- `Longest` counts characters the way `LEN` does apart from trailing spaces: leading spaces and internal spaces count.
- A column type the profile does not know (anything beyond string, decimal, int, DateTime, DateTimeOffset, bool) makes the run fail loudly with `NotSupportedException` instead of printing a false zero. The 17-table model has none.

## Known Stubs

None.

## Threat Flags

None. T-15-21 is mitigated: counts only, no sum, minimum or maximum of money, every text value read goes to `PrivacySelfCheck`. T-15-22 is mitigated: secrets get null counts only, server-side, reached by annotation, and `CredentialColumnsAreMarkedAndNamedNowhereElse` passes. T-15-23 is accepted as planned: names are held in memory only. T-15-SC: no package was added or bumped.

## Issues Encountered

- Two of my own new tests had wrong test data (a payment row with the default 0001 date, which SQL `datetime` rejects, and one wrong blank count in an expected facts line). Both were test mistakes fixed before the Task 3 GREEN commit.

## Self-Check: PASSED

- Created files exist: `ColumnProfile.cs`, `PeopleMentions.cs`, `ColumnProfileTests.cs`, `PeopleMentionsTests.cs`.
- Commits `e5f63f1e`, `59634437`, `8d3b1f9b`, `d024646a`, `da8dcac5`, `0f450bc4` are ancestors of HEAD.
- STATE.md and ROADMAP.md were not modified (orchestrator owns them). Nothing under `_local/` was read, created or staged.
