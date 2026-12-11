---
phase: 15-legacy-discovery-mapping
plan: 12
subsystem: legacy-discovery-docs
tags: [markdown, doc-tests, runbook, privacy, blocked]
created: "2026-12-11T11:30:00-06:00"
updated: "2026-12-11T11:50:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-04 read-only restore, plan 15-10 anomaly and image facts, plans 15-15 and 15-16 the column facts and full model"
provides:
  - "docs/operations/legacy-fit-check.md: a Discovery runs (Phase 15) section, checked by a test"
  - "LegacyDocsTests: three RED facts that will pin LEGACY-SCHEMA.md once it exists, and one GREEN runbook fact"
  - "D-22 fix: the privacy refusal of schema, review and fit-check names the facts section of the clash, never the value"
affects: [15-13]

# The measured range is this resume run only. The first run's three commits are listed in the Tasks table.
plan_head_before: 3f1d77eb0defd5f9dd33e362725cba37fed81caf
plan_head_after: c23ffbfba32eeef3962e8be2ff16cf4eaec63e72
actuals:
  tokens: 19000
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

key-decisions:
  - "Stopped at the real schema run: it exited 1 with the privacy refusal, and the plan says to report that and not look for the value"
  - "Did the runbook task (Task 3) anyway, because it does not depend on the real run"
  - "D-22 applied test-first in the resume run; the check is as strict as before and no allow-list word was added"
  - "The resumed real schema run is refused again, now naming the section 'Database'; still blocked on an owner choice of allow-list word"

requirements-completed: []

duration: 25min
completed: 2026-12-11
status: blocked
---

# Phase 15 Plan 12: LEGACY-SCHEMA.md and the discovery runbook Summary

**Status: BLOCKED, partly done. The D-22 fix is in (test first). The real `schema` run on CSPS_Legacy_Restore still exits 1, and now says the clash is in the section `Database`. LEGACY-SCHEMA.md was not written. The runbook section is done and tested.**

*Created: 2026-12-11T11:30:00-06:00 · Updated: 2026-12-11T11:30:00-06:00*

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

**What the section `Database` prints (from the renderer, not the data), for choosing an allow-list word.** The fixed words `Database`, `Tables`, `Total`, `rows`, `Write`, `evidence`, `unchanged`, `Compatibility`, `level` and `Read-only`, the restore database name, and three numbers (tables, total rows, compatibility level). None of those ten fixed words is in `SchemaFactsRenderer.Vocabulary` today. A stored value that equals one of them (any letter case, 3 or more characters, standing alone) is refused, and so is a stored value that equals one of the numbers when it has 3 or more digits. I do not know which one it is and did not try to find out. The owner can approve any harmless word by name.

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
| 1 Real run feeds LEGACY-SCHEMA.md | Blocked. RED facts committed, run exit 1 again (section `Database`), no doc | `dd509fec` (RED) |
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
- `-Status` printed `read-only: no`; the first run printed `yes`. Not investigated.

## Known Stubs

None.

## Threat Flags

None. T-15-34 held: the guard refused, so nothing private reached a facts file or a doc. T-15-35 is mitigated by `RunbookExplainsBothDiscoveryVerbs` (private-detail scan of the whole runbook). No package was added or bumped.

## What the next run needs

1. An owner choice for the section `Database`: name the harmless word to add to the allow-list (one of the fixed words listed above, or the restore name), or say what else to do. Options: (a) approve the word by name and a small change adds it; (b) allow all ten fixed words of the section as a group; (c) change the section so it prints fewer words. Recommendation: (a), because it keeps the guard strictest.
2. Re-run Task 1 (real `schema`), then Task 2 (all twelve sections of LEGACY-SCHEMA.md and `LegacySchemaDocCoverageTests`).
3. Copy the new facts file into the main checkout's `_local/legacy-discovery/` and delete any worktree copy.
4. The runbook does not yet mention that a refusal now names a section; add one line when the run succeeds.

## Self-Check: PASSED

- `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` exists. `docs/operations/legacy-fit-check.md` has the new section.
- Commits `dd509fec`, `f6a818ba`, `dbf1be78`, `2351f90f` and `c23ffbfb` are in HEAD's history.
- `git status --porcelain -- _local` prints nothing. STATE.md and ROADMAP.md were not touched.
