---
phase: 15-legacy-discovery-mapping
plan: 11
subsystem: legacy-discovery-review
tags: [legacy-restore, live-copy, owner-review, privacy, read-only]
created: "2026-12-11T14:30:00-06:00"
updated: "2026-12-11T14:30:00-06:00"

requires:
  - phase: 15-legacy-discovery-mapping
    provides: "Restore-BackupDrill.ps1 -MakeReadOnly (15-04), Restore-LegacyReceipt.ps1 -Status (15-15), the review command (15-18)"
provides:
  - "The Dec 3 live copy was restored, checked, reviewed once by the owner and dropped"
  - "Owner rulings D-28 to D-31 in 15-CONTEXT.md"
affects: [15-14, 15-19]

plan_head_before: 0b696af29313d314906f42cd9ae16580005701d4
plan_head_after: dcf45bcbcb75a848046456ff1a4a457301dd23b0
actuals:
  tokens: 2000
  tasks: 3
  commits: 1

key-files:
  created: []
  modified:
    - .planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md

key-decisions:
  - "D-28 Unfinished-order marks (D-04): none, all 60 stay live"
  - "D-29 Owing orders marked done (Q2): Delivered, should any later be marked"
  - "D-30 People pairs confirmed (D-07): 0 overrides"
  - "D-31 Balance preview reviewed (D-13): nothing recorded since Dec 3; live copy dropped"

requirements-completed: [MIG-02]

duration: n/a
completed: 2026-12-11
status: complete
---

# Phase 15 Plan 11: Live copy reviewed by the owner and dropped Summary

**The Dec 3 live backup was restored under the D-21 name, summarised once with counts only, reviewed by the owner, and dropped. The owner's four answers are recorded as D-28 to D-31.**

*Created: 2026-12-11T14:30:00-06:00 · Updated: 2026-12-11T14:30:00-06:00*

## What was done

**Task 1 (restore and review).** Run from the main checkout with its own scripts and tool, no fallback. Preflight was clear. The Dec 3 backup count was exactly 1 and its name was never printed.

| Step | Result |
|------|--------|
| `Restore-BackupDrill.ps1 -MakeReadOnly` | Pass, exit 0. "DBCC CHECKDB: Passed." "CSPS_RestoreDrill is now read-only." "Overall: All checks passed". Tables 56, total rows 413 |
| Legacy restore `-Status` before the run | read-only yes |
| `review`, run once | Pass, exit 0 |
| Legacy restore `-Status` after the run | read-only no (D-27 flag drop, see below) |
| Re-marked with `-MakeReadOnly`, re-checked | read-only yes |

Counts from `review-summary-20261211-184944.md`:

| Item | Count |
|------|-------|
| Legacy users | 5 |
| CSPS staff on the live copy | 1 |
| Legacy holder present | yes |
| Garments product type | absent |
| Cash, Others (order), Others (company) | yes, yes, yes |
| Matched by email / user name / display name | 1 / 0 / 0 |
| Unmatched | 4 |
| Ambiguous | 0 |
| Role rule flags | 0 |
| Overrides applied | 0 |
| Unfinished orders | 60 (In Progress 58, Open 2) |
| Fully paid / owing / could not compute | 33 / 27 / 0 |
| Completed with a balance | 0 |
| Deleted orders | 0 |
| Totals differences (D-06) | 0 |
| Staff in preview / staff whose balance changes | 1 / 0 |
| Transfers counted | 0 |
| Skipped (both Legacy holder) | 6 |
| Deleted legacy payments left out | 3 |

Pseudonyms: Legacy staff 1, 2 and 4 are Admin, unmatched. Legacy staff 3 is Company, unmatched. Legacy staff 5 is Admin, matched by email to a CSPS Manager.

**Task 2 (owner review).** Answered by the owner in chat on 2026-12-11. No unfinished order is marked done. The owner chose Delivered for any owing order later marked done. The people pairs were confirmed with no overrides file. The balance preview was reviewed, and nothing was recorded in the live system since Dec 3.

**Task 3 (drop and record).** No overrides were written, so `review` was not run again. Run from the main checkout after a clear preflight.

| Step | Result |
|------|--------|
| `Restore-BackupDrill.ps1 -Drop` (output filtered for the backup name) | Pass, exit 0. Printed "Dropped CSPS_RestoreDrill." |
| Second `-Drop` | Pass, exit 0. Printed "CSPS_RestoreDrill is not on (localdb)\MSSQLLocalDB. Nothing to drop." |
| `Restore-LegacyReceipt.ps1 -Status` | Pass, exit 0. "CSPS_Legacy_Restore: present (read-only: yes)". No re-mark needed |
| `grep -c 'Unfinished-order marks (D-04)'` on 15-CONTEXT.md | 1 |
| `grep -c 'Balance preview reviewed (D-13)'` on 15-CONTEXT.md | 1 |
| gitleaks on the staged change | Pass, no leaks found |
| `git status --porcelain -- _local` | Pass, prints nothing |

No sqlcmd or inline query was run. No .bak or overrides copy exists in the worktree.

## Task Commits

Tasks 1 and 2 changed no tracked files, so they have no commits. The only commit for this plan before this summary:

1. **Task 3:** `dcf45bcb` docs(15-11): record owner rulings D-28 to D-31 from the live-copy review

## Deviations from Plan

None. The D-27 flag drop followed the ruling and is listed below.

## Owner review items

1. **Garments product type is absent on the live copy.** The mapping and import need an owner ruling on how legacy Garments rows are handled, or confirmation that none exist.
2. **D-27 flag drop confirmed again.** The read-only flag on `CSPS_Legacy_Restore` changed from yes to no across the `review` run, although the run exited 0 with write evidence unchanged. It was re-marked with `-MakeReadOnly` and checked yes, and the run was accepted under D-27. The cause of the drop is still open (review item 25). At the Task 3 `-Status` check the flag read yes.
3. **Four of five legacy staff are unmatched.** Legacy staff 1, 2 and 4 (Admin) and 3 (Company) go to the Legacy holder (D-30). Six items were skipped because both sides were the Legacy holder.

## Known Stubs

None.

## Threat Flags

None.

## Self-Check: PASSED

- `15-CONTEXT.md` holds D-28 to D-31: FOUND.
- Commit `dcf45bcb`: FOUND on this branch.
- STATE.md and ROADMAP.md untouched, as instructed.
