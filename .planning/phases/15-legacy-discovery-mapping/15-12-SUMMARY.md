---
phase: 15-legacy-discovery-mapping
plan: 12
subsystem: legacy-discovery-docs
tags: [markdown, doc-tests, runbook, privacy, blocked]
created: "2026-12-11T11:30:00-06:00"
updated: "2026-12-11T11:30:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "plan 15-04 read-only restore, plan 15-10 anomaly and image facts, plans 15-15 and 15-16 the column facts and full model"
provides:
  - "docs/operations/legacy-fit-check.md: a Discovery runs (Phase 15) section, checked by a test"
  - "LegacyDocsTests: three RED facts that will pin LEGACY-SCHEMA.md once it exists, and one GREEN runbook fact"
affects: [15-13]

plan_head_before: 34496f9eaa151a7835e6989581f084fe45ad2cc6
plan_head_after: dbf1be783467266cd8220c25242a25904db1fbd1
actuals:
  tokens: 14000
  tasks: 1
  commits: 3

key-files:
  created:
    - tests/Csps.ArchitectureTests/LegacyDocsTests.cs
  modified:
    - docs/operations/legacy-fit-check.md

key-decisions:
  - "Stopped at the real schema run: it exited 1 with the privacy refusal, and the plan says to report that and not look for the value"
  - "Did the runbook task (Task 3) anyway, because it does not depend on the real run"

requirements-completed: []

duration: 25min
completed: 2026-12-11
status: blocked
---

# Phase 15 Plan 12: LEGACY-SCHEMA.md and the discovery runbook Summary

**Status: BLOCKED, partly done. The real `schema` run on CSPS_Legacy_Restore exits 1 ("the facts held a personal value, so they were not written"), so LEGACY-SCHEMA.md was not written. The runbook section is done and tested.**

*Created: 2026-12-11T11:30:00-06:00 · Updated: 2026-12-11T11:30:00-06:00*

## What happened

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
| 1 Real run feeds LEGACY-SCHEMA.md | Blocked. RED facts committed, run exit 1, no doc | `dd509fec` (RED) |
| 2 Every SC2 section and the column coverage test | Not started (it needs the doc and the facts) | none |
| 3 Runbook explains `schema` and `review` | Done | `f6a818ba` (RED), `dbf1be78` (GREEN) |

## Test evidence

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LegacyDocsTests"` after the runbook change: total 4, failed 3, succeeded 1. The three failures are the LEGACY-SCHEMA.md facts, with the message `.planning/LEGACY-SCHEMA.md is missing.` The passing fact is `RunbookExplainsBothDiscoveryVerbs`.
- Full `tests/Csps.ArchitectureTests` project: total 610, failed 3, succeeded 607. The same three are the only failures.
- Not run: the tool test project (no tool code changed, and the coverage test of Task 2 was not written).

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

## Known Stubs

None.

## Threat Flags

None. T-15-34 held: the guard refused, so nothing private reached a facts file or a doc. T-15-35 is mitigated by `RunbookExplainsBothDiscoveryVerbs` (private-detail scan of the whole runbook). No package was added or bumped.

## What the next run needs

1. An owner ruling on the privacy refusal (options above).
2. Re-run Task 1 (real `schema`), then Task 2 (all twelve sections of LEGACY-SCHEMA.md and `LegacySchemaDocCoverageTests`).
3. Copy the new facts file into the main checkout's `_local/legacy-discovery/` and delete any worktree copy.

## Self-Check: PASSED

- `tests/Csps.ArchitectureTests/LegacyDocsTests.cs` exists. `docs/operations/legacy-fit-check.md` has the new section.
- Commits `dd509fec`, `f6a818ba` and `dbf1be78` are in HEAD's history.
- `git status --porcelain -- _local` prints nothing. STATE.md and ROADMAP.md were not touched.
