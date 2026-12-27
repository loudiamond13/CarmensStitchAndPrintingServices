---
phase: 17-legacy-data-cutover
plan: 29
subsystem: migration-tool
tags: [legacy-import, rehearsal, staff-accounts, privacy, tdd]
created: 2026-12-26T23:11:17-06:00
updated: 2026-12-26T23:11:17-06:00
requires:
  - phase: 17-legacy-data-cutover (17-25)
    provides: "each old person has a confirmed role, checked by the people gate"
  - phase: 17-legacy-data-cutover (17-CONTEXT D-35)
    provides: "three old people become Admins with the same email; the tool makes no live account"
provides:
  - "The verb rehearsal-admins, with the one option --dry-run"
  - "RehearsalAdminsFile: reads and checks the private file, with fixed refusal sentences"
  - "RehearsalDatabase.RequireAllowed: the target checks of the reset, now shared"
affects: [17-31]
actuals:
  tokens: 14494
  tasks: 2
  commits: 4
plan_head_before: 7f215598be8e069a7d666304986bc30034ccca18
plan_head_after: 89b39b27da8cf3d0dcd5f878bfbb4be6f75b12c2
tech-stack:
  added: []
  patterns:
    - "A private file is read, checked and dropped in one place; a refusal names at most the key and the person's place"
key-files:
  created:
    - tools/Csps.LegacyMigration/Rehearsal/RehearsalAdmins.cs
    - tools/Csps.LegacyMigration/Rehearsal/RehearsalAdminsFile.cs
    - tests/Csps.LegacyMigration.Tests/RehearsalAdminsTests.cs
    - tests/Csps.LegacyMigration.Tests/RehearsalAdminsFileTests.cs
  modified:
    - tools/Csps.LegacyMigration/Rehearsal/RehearsalDatabase.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationHost.cs
    - tools/Csps.LegacyMigration/Hosting/MigrationSeams.cs
    - tools/Csps.LegacyMigration/Program.cs
    - tests/Csps.LegacyMigration.Tests/ProgramTests.cs
key-decisions:
  - "Only the rehearsal-admins verb registers the account services, so the import with --live has no way to make an account"
  - "The file must also pass the stricter email form and the end punctuation rule the rehearsal script has for the Manager file"
requirements-completed: []
coverage:
  - id: D1
    description: "The three Admins are added to the rehearsal database, all or none, and the people check finds them by email"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/RehearsalAdminsTests.cs#ItAddsThreeActiveAdminsWithoutAPasswordOrAnEmail"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/RehearsalAdminsTests.cs#ThePeopleCheckFindsTheThreeByTheirEmail"
        status: pass
    human_judgment: false
  - id: D2
    description: "No other database can be reached: no live option, no typed target, and two checks before any connection"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/RehearsalAdminsTests.cs#AWrongTargetIsRefusedOnBothLevelsBeforeAnyConnection"
        status: pass
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/RehearsalAdminsTests.cs#AnyOtherWordIsAUsageErrorAndThePromptIsNeverReached"
        status: pass
      - kind: unit
        ref: "tests/Csps.LegacyMigration.Tests/RehearsalAdminsTests.cs#OnlyThisCommandOfTheToolCanMakeAccounts"
        status: pass
    human_judgment: false
  - id: D3
    description: "A wrong file is refused with a fixed sentence, and nothing from the file is ever shown"
    requirement: "CUT-02"
    verification:
      - kind: integration
        ref: "tests/Csps.LegacyMigration.Tests/RehearsalAdminsFileTests.cs#NoWrongFileShowsAnyOfItsTextOrAddsAnAccount"
        status: pass
    human_judgment: false
duration: 75min, with a pause
completed: 2026-12-26
status: complete
---

# Phase 17 Plan 29: The rehearsal gets its three Admins Summary

*Created: 2026-12-26T23:11:17-06:00 · Updated: 2026-12-26T23:11:17-06:00*

**The new command `rehearsal-admins` adds the three Admins of D-35 to the rehearsal database from a private file. It can reach no other database and shows nothing from the file.**

This was tested with made-up people on throwaway databases only. The command was not run on the rehearsal database, and nobody opened the real file.

## Accomplishments

- `rehearsal-admins` adds three active accounts with the role Admin, all or none. They get no password, no invitation and no email. It prints `Admins added: 3.`
- `rehearsal-admins --dry-run` only checks the file and connects to nothing. It prints `Admins file: 3 people, ready.`
- The database, the server and the file place are fixed. `--live`, a name, a path or any other word gives the usage line and exit code 64, and the prompt is never reached.
- The target is checked twice before any connection: by the usual guard, then by the same checks the reset uses.
- Only this command can make accounts. A test fails if another file of the tool gets the account services, so the live import cannot.
- `MigrationHost` with `AddCspsIdentity()` works without any host setting, so the way of `TrialSeeder` was not needed.

## Sentences for the guide (17-31)

Exit code 2, the file is refused, with and without `--dry-run`. `<key>` is `email`, `first-name` or `last-name`. `<n>` is 1, 2 or 3.

| When | Sentence |
|------|----------|
| No file | `The Admins file was not found: _local/legacy-migration/rehearsal-admins.txt. Create it with the keys email, first-name and last-name for each of the 3 people.` |
| Not UTF-8, or locked by another program | `The Admins file could not be read. Save it as UTF-8 text and close it in other programs.` |
| Not three people | `The Admins file must hold exactly 3 people.` |
| A missing or empty key | `The Admins file has no value for the key: <key> (person <n>).` |
| A key twice for one person | `The Admins file has a key twice: <key> (person <n>).` |
| Another key | `The Admins file has a key that is not email, first-name or last-name.` |
| No `=`, or nothing before it | `The Admins file has a line that is not in the form key=value.` |
| A name before the first email | `The Admins file must start each person with the key: email.` |
| A bad email | `The Admins file has an email that is not a plain address (person <n>).` |
| A name over 100 characters | `The Admins file has a value that is longer than 100 characters for the key: <key> (person <n>).` |
| A name that ends in a quote, comma, colon or semicolon | `The Admins file has extra punctuation at the end of the key: <key> (person <n>).` |
| The same email twice | `The Admins file has the same email for two people.` |

Exit code 1:

- `The Admins could not be added to the rehearsal database, so none was added. No details are printed, because they can hold names or emails. Check that no email in the Admins file is also the Manager's email, then start the rehearsal again.`
- `The command was stopped. Start the rehearsal again.`

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. The command adds three Admins | dddfcac8 | 1e48a114 |
| 2. A wrong file is refused | 88caf1a8 | 89b39b27 |

## RED and GREEN

**Task 1.** RED: `total: 60, failed: 31`. `run.ExitCode should be 0 but was 64`: the verb did not exist. GREEN: `total: 202, failed: 0` for RehearsalAdminsTests, RehearsalDatabaseTests, ProgramTests and MigrationToolSourceRulesTests.

**Task 2.** RED: `total: 42, failed: 38`. `run.Error.Trim() should be "The Admins file must hold exactly 3 people." but was "The Admins file could not be read."` GREEN: `total: 42, failed: 0`.

The RED evidence check gave `RED_EVIDENCE_OK` for one target of each task. Each failed on its own assertion.

**Tracer gate.** Task 1's check passed before Task 2 began. It was not run a second time on its own. Its tests ran again in the final run and passed.

## Final run, on 89b39b27

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.LegacyMigration.Tests | 1045 | 2 | 0 |
| Csps.ArchitectureTests | 906 | 0 | 0 |

The whole LegacyMigration run was **not** fully green. Both failures are in classes this plan does not touch, and both passed when run again alone (`total: 4, failed: 0`):

- `ReadOnlyFlagTests.AViewReadErrorOnTheFirstReadHasNoViewsAndOnlyItsTypeName`: `Connection Timeout Expired` while opening LocalDB.
- `DryRunReceiptTests.TheReceiptCountsForSixtyMinutes(minutes: 59)`: the import gave exit code 1 in the step "checking the backup and the restore". The tool hides the cause on purpose, so it is not proven.

The run took 13m 44s instead of about 6 minutes, because other builders used LocalDB at the same time. Load is the likely cause of both. The project was not run whole a second time.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `rehearsal-admins` in Program.cs at least 2 | 2 |
| A test asserts that the options are exactly `--dry-run` | met, `TheVerbTakesOnlyTheDryRunOptionAndSaysItWrites` |
| Nothing changed in `src` or `tools/Csps.BootstrapManager` since 6013899c | met, the list is empty |
| Every refusal sentence is listed here | met |
| The private file is git-ignored | met, `git check-ignore` succeeds |

## Deviations from Plan

1. **[Rule 3] One file outside the plan's list: `MigrationHost.cs`.** `Build` got an optional last parameter for extra services. The other verbs do not use it.
2. **[Rule 2] Two refusals the plan did not name.** A file that is not UTF-8 or is locked, so that a letter such as ñ is never lost. And a name before the first email.
3. **The email rule is stricter than the Users page.** The page accepts an address with a space or a comma. The file is also checked with the script's rule for the Manager file, so such a typing slip is caught.
4. **Task 1's RED commit holds small empty stand-ins in the tool,** so that the tests compile.
5. **`--dry-run` for a good file came in Task 1,** because an accepted option that still wrote would be unsafe.

## For the next plans

- **17-31:** run `rehearsal-admins --dry-run` before anything is dropped, and `rehearsal-admins` after the schema step and the Manager step. A second run without a reset ends with exit code 1 and adds nothing.
- **17-31:** the file must be saved as UTF-8. Keys can be in any letter case. Blank lines and lines that start with `#` are skipped.
- The accounts have no password and no confirmed email, so the app shows these three as not set up yet. The import accepts them.

## Known Stubs

None.

## Self-Check: PASSED

The four new files exist, and all four commits are on this branch.
