---
phase: 14-hardening-release-readiness
plan: 10
subsystem: owner review
tags: [review-pack, owner-rulings, d-26, a11y-05]
created: "2026-11-28T07:30:00-06:00"
updated: "2026-11-28T07:30:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-03, 14-05, 14-07, 14-08, 14-09, 14-11: the items they sent to the pack"
provides:
  - "14-REVIEW-PACK.md: 50 items, each with a recommendation first, ruled by the owner on 2026-11-28"
  - "Rulings 14 D-49 to D-98 (one per item, R order) and 14 D-99 (14-13 lock-file bump approval)"
  - "Builds chosen: 27 builds, each with files, test and a Plan field (4 for plan 14-18, 23 gap)"
affects: [14-12, 14-17, 14-18, 14-21, 14-25, 14-26, 14-28, 14-29]
actuals:
  tokens: 18900
  tasks: 3
  commits: 6
plan_head_before: 965f9ec341383b820ffe80770eb17f3e7dca4e23
plan_head_after: c696815d
key-files:
  created:
    - .planning/phases/14-hardening-release-readiness/14-REVIEW-PACK.md
  modified:
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
key-decisions:
  - "14 D-49 to D-98: the owner approved every recommendation (option A) in the review pack"
  - "14 D-99: the 14-13 lock-file bump (14 dev and build only packages moved within range) is accepted"
requirements-completed: []
status: complete
---

# Phase 14 Plan 10: One review pack closes every open owner-review item

**The owner ruled all 50 pack items with their recommendations, and 27 builds are now listed with files, tests and a plan field so the gap plans can be made.**

## What was done

- Task 1 (commit 205a91cc): the pack was written. Counts: Items: 50. Closed already: 23 (21 STATE lines and 2 parked entries). Excluded: 9 (8 STATE lines and 1 parked entry). STATE had 101 open `- [ ]` lines; every one is named in one of the three lists.
- Task 2 (checkpoint): the owner ruled the pack.
- Task 3 (commit c696815d): rulings and builds were recorded in the pack and in 14-CONTEXT.md.

## Owner answers, word for word

Pack answer (2026-11-28): "Approve all (Recommended)". Every item R-01 to R-50 takes option A.

Second answer (2026-11-28), about plan 14-13, whether to accept that installing the approved vite-plugin-pwa 2.0.0 moved 14 dev and build only packages to newer patch versions within range: "Accept the bumps (Recommended)". Recorded as 14 D-99.

## Rulings

14 D-49 to D-98 map to R-01 to R-50 in order (D = R + 48). 14 D-99 is the 14-13 lock-file bump approval. States:

- Closed, 16 (kept as built, nothing to do): R-01, R-05, R-10, R-11, R-13, R-14, R-15, R-16, R-19, R-26, R-29, R-32, R-39, R-40, R-44, R-47.
- Carried, 7 (an existing plan or gate owns the check): R-20 (wave gates), R-37 (pull request CodeQL run, plan 14-25), R-38 (plan 14-29 signing), R-41 and R-42 (plan 14-21 deploy.md), R-48 (plan 14-17), R-50 (plan 14-28).
- Build, 27: listed below.

## Builds chosen (for the orchestrator)

Plan 14-18 (4 builds, 14-26 already waits for 14-18): R-03 Staff Login 44 px check (only if under 44 px), R-21 Firefox font guard, R-22 30 second showcase and other waits, R-23 Contact page tabbing cause.

Gap (23 builds, each needs a plan id):

| R | Ruling | Build | Notes |
|---|---|---|---|
| R-02 | D-50 | look-equality "inserted element" exception kind (`web/visual/intentional-differences.ts`, parity runner) | |
| R-04 | D-52 | two edits in `12-UI-SPEC.md` | document only |
| R-06 | D-54 | `web/scripts/lighthouse.mjs` host on seeded `CSPS_E2E` | before 14-20 and 14-27 live audit |
| R-07 | D-55 | trend chart scale top for counts 1 to 9 | |
| R-08 | D-56 | remove leftover consent demos from the showcase | only if one is found |
| R-09 | D-57 | error state for a failed business-day call | only if the check finds none |
| R-12 | D-60 | `orderPhotosCopy.ts` "Photo removed. N photos left." | |
| R-17 | D-65 | log a cancelled request as Information 499 (`src/Csps.Server`) | |
| R-18 | D-66 | same-email create race: log in the test host, map to the email field error (`UserAccounts.cs`) | 100 round test |
| R-24 | D-72 | exclude Testing-image tests from Release builds | re-check it still fails first |
| R-25 | D-73 | clear the Vitest cache at the start of `verify` | |
| R-27 | D-75 | pin Newtonsoft.Json 13.0.4 centrally | package rule: exact version check shown to the owner before install |
| R-28 | D-76 | numbered live setup and device steps in `release-gates.md` and `a11y-manual-passes.md` | touches a file in 14-26's list; runs before 14-28 |
| R-30 | D-78 | remove the stale Phase 2 section from `owner-review.mjs` | |
| R-31 | D-79 | `environment: maintenance` in `maintenance.yml` and the doc | the owner does the GitHub setting |
| R-33 | D-81 | font subset follow-up and the /products and /contact layout shift | the font tool needs its package check and the owner's yes first |
| R-34 | D-82 | "Previous image" / "Next image" in `copy.ts` and its test | items (2) and (3) wait for the NVDA pass |
| R-35 | D-83 | AR-09-01 to AR-09-05 rows in `security-review.md` | plan 14-25 does not mention them today; could be folded into 14-25 |
| R-36 | D-84 | `outside-folder` count step, runbook row, D-45 done note | |
| R-43 | D-91 | `pull_request` trigger with paths filter in `zap.yml`, `ZapWorkflowTests` | plan 14-12 has not run; can be folded into it. Its D-02 truth ("does not run on every pull request") still holds with a paths filter |
| R-45 | D-93 | `offline` action in `deploy.yml` and `deploy.mjs`, `breach-response.md` | |
| R-46 | D-94 | one sentence in `lockout.md` | |
| R-49 | D-97 | `backup-restore.md` screen names | after plan 14-17's first live drill |

Next step before plan 14-26: plan every build marked gap with `/gsd-plan-phase 14 --gaps`, write its new plan id in place of gap on its line, add that id to the depends_on of plan 14-26 (and move plans 14-26 to 14-29 to later waves if a gap plan lands in wave 7 or later), then run those plans before 14-26. Plan 14-26 checks this first and stops if a build is missing.

## Things for the orchestrator to check

1. Plan 14-18's text (files and tasks) names the Firefox font guard and `showcase.spec.ts` only. The pack gives it R-03, R-22 (expenses-sweep, shell sweep, the iPhone D-05 case, the motion 350 ms sample, orders-sweep UIC-70) and R-23 (Contact cases and before and after pictures). 14-18 needs a revision to list them, or those three move to gap plans.
2. Plan 14-26 already checks that every pack ruling id is in a `### Execution rulings (Phase 14)` section with bold ids. That section now exists in 14-CONTEXT.md with D-49 to D-99. 14-26 still needs to add D-45 to D-48 (D-47 comes from plan 14-14).
3. Plans 14-12 (R-43) and 14-25 (R-35) can take their builds by revision instead of new gap plans; they are in earlier waves than 14-26 so no depends_on change is needed for them.
4. Owner-side actions that are not builds: R-01 look at the order photo list at 390, 820 and 1440 px on the dev site; R-31 create the GitHub `maintenance` environment; R-28 live setup steps.
5. The next free ruling number is D-100 (14-29's named acceptances). D-47 stays reserved for plan 14-14.

## Deviations from Plan

- None in the work. The `docs/dependencies.json` vite-plugin-pwa entry has no note field (only scope, purpose and legitimacy text), so the D-99 pointer is in 14-CONTEXT.md only, as the dispatch said to do in that case. `docs/audit-exceptions.json` was not touched.
- The `commits:` count of 6 is the measured ledger count. Four of the six commits are plan 14-13's (the ledger base was taken before 14-13 ran in between). The plan's own commits are 205a91cc, c696815d and the final docs commit.

## Checks

- Task 3 automated check: `ok 50 builds 27` (50 items, 50 ruling lines, 27 builds, 27 plan fields, next-step sentence present).
- 14-26's context check run for the pack ids against 14-CONTEXT.md: 50 of 50 present, D-99 present.
- gitleaks on both commits: no leaks found. No long dash in the new text. No screenshot is committed.

## Known Stubs

None.

## Threat Flags

None. T-14-19: only markdown was committed.

## Self-Check: PASSED

Found: the pack, this summary, commits 205a91cc and c696815d (both ancestors of HEAD).
