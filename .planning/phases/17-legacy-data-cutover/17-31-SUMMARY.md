---
phase: 17-legacy-data-cutover
plan: 31
subsystem: migration-tool
tags: [legacy-import, rehearsal, runbook, privacy, tdd]
created: 2026-12-26T23:46:29-06:00
updated: 2026-12-26T23:46:29-06:00
requires:
  - phase: 17-legacy-data-cutover (17-29)
    provides: "the command rehearsal-admins, its file check and its refusal sentences"
  - phase: 17-legacy-data-cutover (17-26)
    provides: "the transfers are saved last with the audit entry; partly present transfers stop the run"
  - phase: 17-legacy-data-cutover (17-27, 17-28)
    provides: "the confirmed people of 17 D-35; the reconcile compares the transfers"
provides:
  - "The rehearsal script checks the Admins file before anything is dropped and adds the three Admins in the timed step admins"
  - "The rehearsal guide covers the Admins file, the transfers and the money on hand of the four people"
affects: [17-33, 17-35]
actuals:
  tokens: 12569
  tasks: 2
  commits: 4
plan_head_before: 84c5cd95cb33ebcbe1610dcdc1df94a1de68c110
plan_head_after: 4518e779fcc039b46c3992cf79bc93d2afdc530e
tech-stack:
  added: []
  patterns:
    - "Every tool sentence about a private file is counted in a doc test, so a new refusal without an explanation in the guide fails"
key-files:
  created: []
  modified:
    - tools/scripts/Invoke-LegacyRehearsal.ps1
    - docs/operations/legacy-rehearsal.md
    - tests/Csps.ArchitectureTests/RehearsalScriptTests.cs
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
key-decisions: []
requirements-completed: []
coverage:
  - id: D1
    description: "A missing or refused Admins file stops the script before anything is dropped"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/RehearsalScriptTests.cs#AMissingOrRefusedAdminsFileStopsTheScriptBeforeAnythingIsDropped"
        status: pass
    human_judgment: true
    rationale: "The tests read the script's text. The script itself has not been run; the owner runs it in 17-35."
  - id: D2
    description: "The three Admins are added after the Manager and before the dry run, in both kinds of run"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/RehearsalScriptTests.cs#TheAdminsStepCallsOnlyTheVerbAndRunsInBothKindsOfRun"
        status: pass
    human_judgment: true
    rationale: "Proven on the script's text only, until the owner runs it in 17-35."
  - id: D3
    description: "The script never reads the Admins file"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/RehearsalScriptTests.cs#TheScriptNeverReadsTheAdminsFile"
        status: pass
    human_judgment: false
  - id: D4
    description: "The owner can prepare, run and read the rehearsal from the guide"
    requirement: "CUT-02"
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyDocsTests.cs#RehearsalStepsShowHowToWriteTheAdminsFile"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/LegacyDocsTests.cs#RehearsalStepsExplainTheAdminsStepAndEveryRefusalOfTheAdminsFile"
        status: pass
    human_judgment: true
    rationale: "Only the owner can say if the steps are clear enough."
duration: 10min
completed: 2026-12-26
status: complete
---

# Phase 17 Plan 31: The rehearsal script adds the three Admins Summary

*Created: 2026-12-26T23:46:29-06:00 · Updated: 2026-12-26T23:46:29-06:00*

**The owner's rehearsal script now checks the private Admins file before it drops anything, and adds the three Admins right after the Manager. The guide says how to write that file and how to read the transfers and the money on hand.**

The script was not run. It was checked by reading its text and with the PowerShell parser. Its first real run is the owner's, in 17-35. Nobody opened `_local/`.

## What the script does now

| When | What happens |
|---|---|
| Before the Enter prompt | It looks if `rehearsal-admins.txt` is there. If not, it stops. |
| After the build, before the restore | `rehearsal-admins --dry-run`: the import tool checks the file. If the tool refuses it, the script stops and nothing is dropped. |
| After `manager`, before `dry run` | The timed step `admins` calls `rehearsal-admins`, in a clean and in an interrupted run. |

The script never reads the file. A test allows only five code lines to name the file or the command, and allows one file read in the whole script: the Manager file.

The two new stop sentences:

- `The Admins file was not found: _local\legacy-migration\rehearsal-admins.txt. Create it as the rehearsal guide says.`
- `The Admins file was refused (exit code {n}). Nothing was dropped.`

## What the guide says now

- How to write the Admins file in Notepad, saved as UTF-8, with placeholders in angle brackets only. Legacy staff 3 is left out.
- What each of the 12 refusals of the file means and what to do.
- The transfer lines, what "Skipped" means, and the transfers that are only partly there (17 D-38).
- The transfers are saved last. After a run that stopped while it saved them, the next audit entry reads `orders=0`, `company-expenses=0` and `transfers=6`, and that is right.
- The owner checks the money on hand of the four people before anything goes live.
- What to paste back, and never the Admins file.

## Task commits

| Task | RED | GREEN |
|------|-----|-------|
| 1. The script checks the file, then adds the three | 2870c312 | 7d0852e5 |
| 2. The guide fits the new rehearsal | edd518c8 | 4518e779 |

## RED and GREEN

Each run had the classes RehearsalScriptTests, LegacyDocsTests and LegacyCutoverRunbookTests.

**Task 1.** RED: `total: 214, failed: 7`. The check of the missing file: `missing should be greater than 217 but was -1`, because the script had no such line. GREEN: `total: 214, failed: 0`. The parser found 0 errors.

**Task 2.** RED: `total: 218, failed: 4`. For example `before should contain "_local/legacy-migration/rehearsal-admins.txt"`: the guide did not name the file. GREEN: `total: 218, failed: 0`.

The RED evidence check gave `RED_EVIDENCE_OK` for one target of each task. Each failed on its own planned assertion.

The scanner cases with planted samples passed at once, because they test the new test helpers and not the script.

**Tracer gate.** The Task 1 tests ran again in the Task 2 RED run and passed, before any Task 2 change to the guide.

## Final run, on 4518e779

`dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.

| Project | Total | Failed | Skipped |
|---------|-------|--------|---------|
| Csps.ArchitectureTests | 934 | 0 | 0 |

No flaky test was seen. Csps.LegacyMigration.Tests was not run: this plan changes no tool code.

## Acceptance criteria

| Criterion | Result |
|-----------|--------|
| `rehearsal-admins` in the script at least 3 | 6 |
| The script is plain ASCII and holds no `--live`; the tests say so | met |
| The script parses | met, 0 errors |
| `Money transfers: 6 would be imported, 0 skipped.` in the guide | 1 |
| `rehearsal-admins.txt` in the guide at least 1 | 4 |
| No em dash or en dash in the new lines, no `@` in the guide | met |
| Nothing changed in `src` since 6013899c | met, the list is empty |

## Deviations from Plan

1. **More lines to paste back than the plan named.** The guide now also asks for the three count lines, the lines "People and times" and "Money on hand", and the sentence the script stopped with. 17-35 asks the owner for the same lines, so the guide and that plan agree. None of them holds a name or an amount.
2. **[Rule 1] "Each skipped row names its 15 ruling" was no longer true.** The left-out users name 17 D-35 since 17-27. Both places now say "ruling".
3. **One extra hint.** For the refusal of the people pairs, the guide says to check the emails in the two private files first. In a rehearsal that is the likely cause.

No file outside the plan's list was changed.

## For the next plans

- **After the merge with 17-30:** the guide quotes `Money on hand: {n} people compared, {m} differences.` from the plan of 17-30. That code is not in this worktree, so no test ties the sentence to the tool yet. Compare the two after the merge. 17-33 can add the sentence to the list in `LegacyDocsTests`.
- **17-33:** `docs/operations/legacy-live-dry-run.md` and the runbook do not have the transfer sentences yet. The wording here can be used again.
- **17-35:** the owner's steps match the guide. The script stops before the prompt if the Admins file is missing, so the file comes first.

## Known Stubs

None.

## Self-Check: PASSED

The four changed files exist, and all four commits are on this branch.
