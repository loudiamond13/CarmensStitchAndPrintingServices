---
phase: 15-legacy-discovery-mapping
plan: 12
subsystem: legacy-discovery-docs
tags: [markdown, doc-tests, runbook, privacy, blocked]
created: "2026-12-11T11:30:00-06:00"
updated: "2026-12-11T12:20:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-04 read-only restore, plan 15-10 anomaly and image facts, plans 15-15 and 15-16 the column facts and full model"
provides:
  - "docs/operations/legacy-fit-check.md: a Discovery runs (Phase 15) section, checked by a test"
  - "LegacyDocsTests: three RED facts that will pin LEGACY-SCHEMA.md once it exists, and one GREEN runbook fact"
  - "D-22 fix: the privacy refusal of schema, review and fit-check names the facts section of the clash, never the value"
  - "D-23: the ten fixed words of the schema facts Database section are on the allow-list"
  - "D-25: the six remaining fixed words (CSPS, Legacy, Restore, Read, only, yes) are on the allow-list; the real schema run now exits 0"
affects: [15-13]

# The measured range is the last resume run only (D-25). Earlier commits are listed in the Tasks table.
plan_head_before: 8b8f972c6c3d0a6ac790615e29a311dee25808e4
plan_head_after: e4bf5aaa8b47f33564d0738a26d275b431d405b0
actuals:
  tokens: 14000
  tasks: 1
  commits: 2

key-files:
  created:
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
  modified:
    - docs/operations/legacy-fit-check.md
    - tools/Csps.LegacyFitCheck/Findings/PrivacySelfCheck.cs
    - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/ReviewRunner.cs
    - tools/Csps.LegacyFitCheck/FitCheckRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
    - tests/Csps.LegacyFitCheck.Tests/DiscoveryRunnerTests.cs
    - tests/Csps.LegacyFitCheck.Tests/ImageFactsTests.cs

key-decisions:
  - "Stopped at the real schema run: it exited 1 with the privacy refusal, and the plan says to report that and not look for the value"
  - "Did the runbook task (Task 3) anyway, because it does not depend on the real run"
  - "D-22 applied test-first in the resume run; the check is as strict as before and no allow-list word was added"
  - "D-23 applied test-first: the ten fixed words the Database section prints were added to SchemaFactsRenderer.Vocabulary and nothing else"
  - "The real schema run after D-23 is refused a third time, still naming the section 'Database'; D-25 followed"
  - "D-25 applied test-first; the real schema run exited 0 and wrote the facts, but -Status after the run printed read-only: no, so per D-24 I stopped before the doc"

requirements-completed: []

duration: 25min
completed: 2026-12-11
status: blocked
---

# Phase 15 Plan 12: LEGACY-SCHEMA.md and the discovery runbook Summary

**Status: BLOCKED, partly done. D-22, D-23 and D-25 are in (all test first). The real `schema` run now exits 0 and the counts-only facts file exists, but `-Status` after the run printed `read-only: no` (the D-24 anomaly again), so I stopped as ruled. LEGACY-SCHEMA.md was not written. The runbook section is done and tested.**

*Created: 2026-12-11T11:30:00-06:00 · Updated: 2026-12-11T12:20:00-06:00*

## Third resume run (2026-12-11): D-25 and the real run

**Part A, D-25 (test first).**

- RED `7d5fd578`: `AStoredValueThatIsOneOfTheRestoreNameOrReadOnlyWordsDoesNotStopTheRun` stores each of `CSPS`, `Legacy`, `Restore`, `Read`, `only`, `yes` in a made-up order note on a throwaway fake restore and expects exit 0 with the facts written. The refusal tests for `Procedures` (section `Other objects`) and `User accounts` stay as they were. RED run (`*DiscoveryRunnerTests`): total 16, failed 1, succeeded 15. The failure message was the refusal naming `a heading line` (the title line holds `Legacy` and `only`).
- GREEN `e4bf5aaa`: the six words were added to `SchemaFactsRenderer.Vocabulary` and nothing else.
- `dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors. `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` (after preflight): total 540, failed 0, succeeded 538, skipped 2 (the same 2 as before).

**Part B, the real run (once).**

- Preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes, the restore showed 0 sessions.
- `Restore-LegacyReceipt.ps1 -Status` before: `CSPS_Legacy_Restore: present (read-only: yes)`.
- `dotnet run --project tools/Csps.LegacyFitCheck -- schema`: exit code 0. Console: `Schema facts (counts only): _local/legacy-discovery/schema-facts-20261211-180740.md` and `Tables: 17`.
- Lines of the facts file (counts and fixed words only): `Tables: 17`, `Total rows: 988`, `Unknown columns: 0`, `Missing columns: 0`, `Write evidence: unchanged`, `Compatibility level: 150`. The facts file also says `Read-only: no`: the flag was already off when the tool read it.
- `Restore-LegacyReceipt.ps1 -Status` after: `CSPS_Legacy_Restore: present (read-only: no)`. Checked a second time after the copy step and the test runs: still `no`.
- This is D-24's stop condition. The ruling says: if it prints `no`, stop and report, and do not re-mark it. I did not re-mark it, did not write LEGACY-SCHEMA.md and did not do Task 2.
- The write-evidence check says `unchanged`, so the tool saw no change to the data. The tool's own read-only layers (read-only connection intent, no write statements) were in force. What is lost while the flag is off is the extra engine layer (D-20).
- The facts file was copied to the main checkout's `_local/legacy-discovery/` (byte-for-byte compared, then the worktree copy was deleted). `git status --porcelain -- _local` prints nothing. The file is the only `_local/` file I read, and I read only the Database and coverage lines above.
- `tests/Csps.ArchitectureTests`: total 610, failed 3, succeeded 607. The same three LEGACY-SCHEMA.md facts are the only failures.
- Not run: a second `schema` run (told to run once), and no `-MakeReadOnly` re-mark.

**Owner choice needed (recommendation first):**

1. Decide whether the facts from this run may be used. The tool's write evidence says unchanged and the three counts that matter are clean (0 unknown, 0 missing). Recommendation: accept the file, and re-mark the restore read-only yourself (or tell me to) before the next step. Then 15-12 resumes at Task 1 GREEN and Task 2 from that facts file, with no new run. The `read-only: no` line in the file is a fact about the run, and the doc will say so in plain words.
2. Re-mark read-only, run `schema` again, and use that file. Cleaner record, one more run on the shared instance.
3. Find what turns the flag off (another program on the shared instance, as D-24 suspects) before any further run.

## Second resume run (2026-12-11): D-23 and the real run

**Part A, D-23 (test first).**

- RED `83a7941d`: `AStoredValueThatIsOneOfTheDatabaseSectionWordsDoesNotStopTheRun` stores each of the ten words in a made-up order note on a throwaway fake restore and expects exit 0 with the facts written. `AStoredValueOutsideTheAllowListThatTheFactsPrintStillStopsTheRunAndNamesItsSection` stores `Procedures` (printed only in `Other objects`, not allowed) and expects the refusal naming `Other objects`. The older `...ConfirmedWord...` fact (`User accounts`) stayed as the second still-refused case. The old "unchanged is refused" test was replaced by the first test. RED run: total 15, failed 1 (the new success fact).
- GREEN `3cfe759a`: the ten words `Database`, `Tables`, `Total`, `rows`, `Write`, `evidence`, `unchanged`, `Compatibility`, `level`, `Read-only` were added to `SchemaFactsRenderer.Vocabulary`. Nothing else was added. `Read-only` is added exactly as written: `PrivacySelfCheck` compares the whole stored value with the allow-list (trimmed, any letter case), so the hyphenated form is the form it compares. No tokenizer change was needed.
- Side effect, fixed in the same commit: `ImageFactsTests.ACloudNameThatTheFactsFileWouldPrintStopsTheRunWithNoFile` used the cloud name `unchanged` as its clash word, which D-23 now allows. It uses `Procedures` instead and expects section `Other objects`. The test still proves the same thing.
- After GREEN, `dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors. `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` (after preflight): total 539, failed 0, succeeded 537, skipped 2 (the same 2 skipped before).

**Part B, the real run.**

- Preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes.
- `Restore-LegacyReceipt.ps1 -Status` before the run printed: `CSPS_Legacy_Restore: present (read-only: yes)`.
- `dotnet run --project tools/Csps.LegacyFitCheck -- schema` printed only this line and exited 1: `Failed: the facts held a personal value in section 'Database', so they were not written.`
- As ruled, I did not look for the value, did not touch the allow-list further and did not run the tool again. No `_local` folder was created in this worktree.
- `-Status` after the run printed: `CSPS_Legacy_Restore: present (read-only: yes)`. The flag held through this run.
- `tests/Csps.ArchitectureTests`: total 610, failed 3, succeeded 607. The same three LEGACY-SCHEMA.md facts are the only failures. `git status --porcelain -- _local` printed nothing.
- Task 1 GREEN and Task 2 were not done: the doc needs the counts-only facts file, and none was written.

**What else the section `Database` prints that is not on the allow-list (from the renderer, not the data).** After D-23 the section still prints: the restore name `CSPS_Legacy_Restore` (as whole words `CSPS`, `Legacy`, `Restore`), the read-only state word `yes` (or `no`), the word `Read` and the word `only` on their own (the hyphen splits `Read-only` into two whole words for a stored value of just `Read` or `only`), and three numbers (tables, total rows, compatibility level). A stored value equal to any of these (3 letters or more, or 3 digits or more, any letter case) is refused, and so is a stored value that contains one of them as a whole word. The short word `yes` is the most likely harmless clash for a legacy order or product table, and a three-digit number equal to the compatibility level or the total rows is the next. I do not know which one it is and did not try to find out.

**Owner choice needed (recommendation first):**

1. Allow the read-only state words `yes` and `no` and the restore name words `CSPS`, `Legacy` and `Restore`, and print the three numbers so that a stored value cannot match them (for example, a fixed prefix inside the line). Fastest to a clean run, but it needs a ruling because it loosens the check by a few words and changes the facts text.
2. Name exactly which words to add (for example `yes`, `no`, `Read`, `only`, `CSPS`, `Legacy`, `Restore`), and a follow-up plan adds those and nothing else.
3. Leave the `Database` section out of the facts file and let the doc state the database name, table count, total rows and compatibility level by hand from the owner. Less automated, strictest guard.

Once the owner picks, the same run order applies: `-Status` must say `yes`, preflight, `schema`, then Task 1 GREEN and Task 2.

## Resume run (2026-12-11): D-22 fix and the real run

**Part A, the fix (test first).**

- RED `2351f90f`: new `PrivacySelfCheck.Examine` tests in `FindingsTests` (clean run names no section, section of the first clash, nested `Columns > Payments` path, title section, first clash in text order, a clash inside a heading never repeats it, peso sign names its section). Runner tests: schema (`Database`, and `User accounts` for a stored word that only that section prints), image facts, review (`People by pseudonym`) and fit-check (`Run facts`). Each asserts the console line holds no part of the stored value. The test project did not build (`Examine` missing), which is the RED.
- GREEN `c23ffbfb`: `PrivacySelfCheck.Examine` returns the verdict and the heading path of the first clash in the text (`##` heading, then the `###` under it; the `#` title before any `##`). The refusal reads `Failed: the facts held a personal value in section '<heading>', so they were not written.` Review and fit-check say `the summary` and `so it was not written`. The matching rules are unchanged (whole word, any case, 3 letters or more, peso sign, allow-list). No word was added to any allow-list. A hit on a heading line itself prints `a heading line`, so a heading can never repeat the value. The old `Check` stays and calls `Examine`.
- Shared path: review and the fit-check use the same `PrivacySelfCheck`, so both got the section naming, each with a test.

**Part B, the real run.**

- Preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes.
- `Restore-LegacyReceipt.ps1 -Status` printed: `CSPS_Legacy_Restore: present (read-only: no)`. The first run printed `read-only: yes`. The tool's own write-evidence check passed (it did not report a change), but the owner may want to look at why the flag changed. I did not touch it.
- `dotnet run --project tools/Csps.LegacyFitCheck -- schema` printed only this line and exited 1: `Failed: the facts held a personal value in section 'Database', so they were not written.`
- As ruled, I did not look for the value, did not change an allow-list and did not drop the section. No `_local` folder was created in this worktree. Task 1 GREEN and Task 2 were therefore not done.

**What the section `Database` prints (from the renderer, not the data), for choosing an allow-list word.** The fixed words `Database`, `Tables`, `Total`, `rows`, `Write`, `evidence`, `unchanged`, `Compatibility`, `level` and `Read-only`, the restore database name, and three numbers (tables, total rows, compatibility level). (Superseded by D-23: those ten words are now on the allow-list.) A stored value that equals one of them (any letter case, 3 or more characters, standing alone) is refused, and so is a stored value that equals one of the numbers when it has 3 or more digits. I do not know which one it is and did not try to find out. The owner can approve any harmless word by name.

## First run (before the ruling)


- Preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes, the restore showed 0 sessions.
- `Restore-LegacyReceipt.ps1 -Status` printed: `CSPS_Legacy_Restore: present (read-only: yes)`.
- `dotnet run --project tools/Csps.LegacyFitCheck -- schema` printed `Failed: the facts held a personal value, so they were not written.` and exited with code 1. I ran it a second time with the same result (exit 1), so it is not a one-off. No facts file was written, and no `_local` folder was created in this worktree.
- The tool is built to refuse when any real stored value appears as a whole word in the text it is about to write. It never says which value. As the plan requires, I did not try to find out. I did not read any other `_local/` file either.

## Why this needs the owner

Every earlier plan that ran `schema` on the real restore (15-15, 15-16) ran before the value-shape, people, user-account, anomaly and image groups existed. Those groups print more words, so a real value now matches one of them. Plans 15-10 and 15-17 both warned about this case (15-17: role words such as Admin or Company; 15-10: a status or list word equal to a heading word). The guard failing safe is the intended behavior. Letting the facts through needs a change to the tool or its allow-list. That changes the security posture, and this plan forbids changing the tool's code, so I left it for the owner.

Options for the owner (recommendation first):

1. Let a follow-up plan add a way to find the matching word without printing it (for example, the tool names only the heading or section where the match happened, never the value), then add that word to the allow-list if it is a harmless list word. Safest, because the privacy check stays strict.
2. Widen the allow-list by hand for words the owner approves. Fast, but it loosens the guard.
3. Leave out of the facts file the one section that causes the clash, and describe it by hand. Less complete.

## Tasks

| Task | Status | Commit |
|---|---|---|
| 0 D-22: refusal names the section (resume run) | Done | `2351f90f` (RED), `c23ffbfb` (GREEN) |
| 0b D-23: ten Database section words on the allow-list | Done | `83a7941d` (RED), `3cfe759a` (GREEN) |
| 0c D-25: six more Database section words on the allow-list | Done | `7d5fd578` (RED), `e4bf5aaa` (GREEN) |
| 1 Real run feeds LEGACY-SCHEMA.md | Blocked. RED facts committed. Real run exit 0 and facts written, but `-Status` after said `read-only: no` (D-24 stop), no doc | `dd509fec` (RED) |
| 2 Every SC2 section and the column coverage test | Not started (it needs the doc and the facts) | none |
| 3 Runbook explains `schema` and `review` | Done | `f6a818ba` (RED), `dbf1be78` (GREEN) |

## Test evidence

Resume run, after the D-22 fix:

- `dotnet build Csps.slnx -warnaserror`: 0 warnings, 0 errors.
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyFitCheck.Tests` (the tool tests): total 538, failed 0, succeeded 536, skipped 2 (skipped before this change too).
- `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests`: total 610, failed 3, succeeded 607. The same three LEGACY-SCHEMA.md facts are the only failures (`LegacySchemaHoldsNoPrivateDetail`, `LegacySchemaListsSeventeenTablesWithRowCounts`, `LegacySchemaHasItsTimestampLine`).
- gitleaks on each staged change: no leaks.

First run:

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"` after the runbook change: total 4, failed 3, succeeded 1. The three failures are the LEGACY-SCHEMA.md facts, with the message `.planning/LEGACY-SCHEMA.md is missing.` The passing fact is `RunbookExplainsBothDiscoveryVerbs`.
- Full `tests/Csps.ArchitectureTests` project: total 610, failed 3, succeeded 607. The same three are the only failures.
- The tool test project was not run in the first run (no tool code changed then); the resume run above ran it.

The three RED facts will fail the architecture suite until LEGACY-SCHEMA.md exists. This is expected. If the orchestrator merges this branch before the doc exists, the suite is red on those three facts only.

## Deviations from Plan

**1. [Rule 3 - Blocking] The runbook already held two details its new privacy check refuses**
- **Found during:** Task 3
- **Issue:** `RunbookExplainsBothDiscoveryVerbs` runs `PrivateDetailsIn` over the whole runbook. The old text named the LocalDB instance by its connection name and the preflight script by a full `C:\Work\...` path, and both are flagged.
- **Fix:** the table row now says "the default LocalDB instance", and the preflight command uses the relative path `..\dev-tools\preflight.ps1` (it works from the repository root). Only the `Updated:` timestamp changed.
- **Files modified:** `docs/operations/legacy-fit-check.md`
- **Commit:** `dbf1be78`

**2. [Owner review item] Runbook wording about the live copy**
- The runbook says the live copy is restored with `Restore-BackupDrill.ps1 -MakeReadOnly` under `CSPS_RestoreDrill` and dropped with `-Drop`, following D-20 and D-21. The balance preview file name `balance-preview-{stamp}.md` comes from plan 15-18, which runs in parallel. If 15-18 renames it, the runbook line needs the same change.

**3. [Owner review item] Task 3 done while Task 1 is blocked**
- The plan says to stop when `schema` does not exit 0. I read that as applying to the schema record and the tasks that depend on it. The runbook does not depend on the run, so I finished it.

**4. [Owner review item] D-22 reached the fit-check too**
- The ruling named the facts file. The same shared check serves `review` and the older fit-check summary, so I gave all three the section naming (D-22 says the refusal should name the section; one code path). Their messages changed from `...personal value, so...` to `...personal value in section '<heading>', so...`. If the owner wants the fit-check left alone, revert the one line in `FitCheckRunner.cs` and its test.

**5. [Owner review item] Section path format**
- A clash inside a `###` sub-section prints `Columns > Orders` style paths (the `##` heading, then the table or list heading under it). Table names are already allowed in committed docs (07.1 D-26). The text does not give the value, its length, letters or position.

**6. [Owner review item] Restore flag**
- In the first resume run `-Status` printed `read-only: no` (D-24 anomaly, cause unknown). In the second resume run it printed `yes` before and after the real run. Not investigated.

**7. [Owner review item] D-23 changed one older test**
- The image-storage refusal test used the allowed word `unchanged` as its clash word. It now uses `Procedures` and the section `Other objects`. The intent (a printed word that is not allowed still refuses) is the same.

**8. [Owner review item] Words still printed by the Database section**
- Settled by D-25: the six words were added. The three numbers stay checked.

**9. [Owner review item] The read-only flag was off again (D-24)**
- Before the third real run it said `yes`; after the run, and in the facts file, it said `no`. Nothing in this repo or this run turns it off. I did not re-mark it, as ruled.

## Known Stubs

None.

## Threat Flags

None. T-15-34 held: the guard refused, so nothing private reached a facts file or a doc. T-15-35 is mitigated by `RunbookExplainsBothDiscoveryVerbs` (private-detail scan of the whole runbook). No package was added or bumped.

## What the next run needs

0. (Third resume run) The facts file `schema-facts-20261211-180740.md` is in the main checkout's `_local/legacy-discovery/`. After the owner's choice on the read-only flag, write LEGACY-SCHEMA.md from it (or from a new run). The doc must describe the D-24 anomaly in plain words: the engine flag was found off more than once and re-applied, and every run checks it first.

1. An owner choice for the section `Database` (see the options in the second resume run above). Recommendation: option 2, name the exact words, because it keeps the guard strictest.
2. Before the run: preflight, then `Restore-LegacyReceipt.ps1 -Status` must print `read-only: yes` (D-24).
3. Re-run Task 1 (real `schema`), then Task 2 (all twelve sections of LEGACY-SCHEMA.md and `LegacySchemaDocCoverageTests`). The doc's read-only description must also say, in plain words, that the flag was found off once and re-applied, and that every run checks it first (D-24).
4. Copy the new facts file into the main checkout's `_local/legacy-discovery/` and delete any worktree copy.
5. The runbook does not yet mention that a refusal now names a section; add one line when the run succeeds.

## Self-Check: PASSED

- `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` exists. `docs/operations/legacy-fit-check.md` has the new section.
- Commits `dd509fec`, `f6a818ba`, `dbf1be78`, `2351f90f`, `c23ffbfb`, `83a7941d`, `3cfe759a`, `7d5fd578` and `e4bf5aaa` are in HEAD's history.
- `git status --porcelain -- _local` prints nothing. STATE.md and ROADMAP.md were not touched.
