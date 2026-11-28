---
phase: 14-hardening-release-readiness
plan: 14
subsystem: security, dependencies
tags: [npm-audit, glob, minimatch, dependabot, audit-exceptions, sec-05]
created: "2026-11-28T08:07:00-06:00"
updated: "2026-11-28T08:07:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-02: vite-plugin-pwa 2.0.0 approved (14 D-46); 14-13 installed it, which added a second glob copy under workbox-build"
provides:
  - "docs/audit-exceptions.json: both accepted advisories (glob, minimatch) renewed 30 days to 2026-12-28 with reasons that name the workbox-build path and which tools accept the fix"
  - "web/scripts/audit-policy.test.ts: the committed exceptions file parses and every reason names an owner ruling"
  - "14 D-47 owner ruling"
  - "Dependabot alert 6 dismissed as tolerable risk"
affects: [14-26, 14-29]
status: complete
actuals:
  tokens: 6000
  tasks: 3
  commits: 2
plan_head_before: e2c281a76b93f7e7fa60621a318a371186584e32
plan_head_after: 5753896cb89170355015b064b160dc603ca51913
tech-stack:
  added: []
  patterns: []
key-files:
  created: []
  modified:
    - docs/audit-exceptions.json
    - web/scripts/audit-policy.test.ts
decisions:
  - "14 D-47: audit exceptions for GHSA-3g3m-2fjr-6pw4 (glob) and GHSA-g3hv-75wg-m249 (minimatch) renewed 30 days to 2026-12-28; Dependabot alert 6 dismissed as tolerable risk (owner, 2026-11-28)"
---

# Phase 14 Plan 14: The two accepted audit advisories are renewed to 2026-12-28 Summary
*Created: 2026-11-28T08:07:00-06:00 · Updated: 2026-11-28T08:07:00-06:00*

**Both build-tool advisories (glob, minimatch) are renewed 30 days to 2026-12-28 by owner ruling 14 D-47, so the CI audit gate stays green on 2026-12-15, and Dependabot alert 6 is dismissed as a tolerable risk.**

## Ruling

14 D-47: audit exceptions for GHSA-3g3m-2fjr-6pw4 (glob) and GHSA-g3hv-75wg-m249 (minimatch) renewed 30 days to 2026-12-28; Dependabot alert 6 dismissed as tolerable risk (owner, 2026-11-28)

Owner answers: "Renew 30 days (Recommended)" and "Dismiss after renewal (Recommended)".

## Proof the check is real (quoted)

Before the change, `npm --prefix web run audit:check -- --today 2026-12-15` failed:

```
glob: GHSA-3g3m-2fjr-6pw4 was accepted until 2026-12-14. Review it with the owner.
minimatch: GHSA-g3hv-75wg-m249 was accepted until 2026-12-14. Review it with the owner.
```

After the change (commit 5753896c), both runs exit 0:

```
npm --prefix web run audit:check -- --today 2026-12-15
Accepted: GHSA-3g3m-2fjr-6pw4 (glob)
Accepted: GHSA-g3hv-75wg-m249 (minimatch)
npm audit gate: no unaccepted advisories.     (exit 0)

npm --prefix web run audit:check                (same three lines, exit 0)
```

`npm --prefix web run test -- --run scripts/audit-policy.test.ts`: 1 file, 16 tests passed. `grep -c "14 D-47" docs/audit-exceptions.json` is 2 (baseline 0).

The plan's direct `node web/scripts/audit-gate.mjs` call was run through the npm script `audit:check` instead (as the dispatch said), because the gate needs `npm_execpath`.

## Renewal rule as read on the day

The gate accepts a second renewal. `validateAuditExceptions` in `web/scripts/audit-policy.mjs` checks only a GHSA id, at least one package, a non-empty reason, an `approved` date, `approvedBy` set to `owner` and `reviewBy` on or after `approved`. `evaluateAudit` fails only an advisory with no entry, an entry past its `reviewBy`, and an entry no advisory needs. There is no limit on renewals or on the window. This is the second renewal (the first was Phase 11 D-45); how many are fine is the owner's call, and the owner chose to renew.

## Findings table (read only, 2026-11-28)

Fixed versions: glob 14.0.2 was published 2026-10-27 (32 days old) and glob 14.0.6 on 2026-11-12 (16 days). minimatch 11.0.1 and later exist; 11.0.9 was published 2026-11-16 (12 days, under the 14-day rule), 11.0.8 on 2026-11-11 (17 days). So fixed versions exist and are old enough. The question is whether the tools accept them.

| Puller | Installed | Takes the fix? |
|--------|-----------|----------------|
| eslint | 10.11.0 | Not at this version. eslint 10.15.0 asks for minimatch ^11.0.5: yes, but needs a bump |
| typescript-eslint (via typescript-estree) | 8.70.1 | Not at this version. 8.73.0 asks for minimatch ^11.0.1: yes, but needs a bump |
| license-checker-rseidelsohn | 5.0.1 (latest) | No. Its npm tree uses `@npmcli/package-json` with glob ^13.0.0 |
| eslint-plugin-jsx-a11y-x | 0.2.0 (latest) | No. Asks for minimatch ^10.2.5 |
| workbox-build (via vite-plugin-pwa 2.0.0) | 7.4.1 (latest) | No. Asks for glob ^11.0.1; glob 11.1.0 is also deprecated on npm |

Because three tools that cannot take the fix remain, a real fix is not possible yet, so the owner renewed. The moderate count rose from 28 to 30 in 14-13 because of the second glob copy under workbox-build; the advisory ids did not change.

## Dependabot alert 6

After the renewal commit, the alert (minimatch GHSA-g3hv-75wg-m249, state `open` before) was dismissed with `gh api -X PATCH` and the answer was:

```
state: dismissed
dismissed_reason: tolerable_risk
dismissed_at: 2026-11-28T14:04:27Z
dismissed_comment: Build tool only (ESLint stack, license tool, workbox-build); nothing ships to the browser. Fix is a major version that not every tool accepts yet. Audit exception renewed to 2026-12-28 by owner ruling 14 D-47 (2026-11-28).
```

## Task commits

| Task | Name | Commit |
|------|------|--------|
| 1 | Prove the gate fails on 2026-12-15 and check for fixed versions (test added) | 0fe0097b |
| 2 | Owner ruling 14 D-47 | decision only, recorded above and in 14-CONTEXT.md |
| 3 | Renew both entries; dismiss alert 6 | 5753896c (alert 6 dismissed in GitHub) |

The commit range `plan_head_before..plan_head_after` holds 9 commits because plan 14-12 ran while this plan waited at its checkpoint. Only 2 are this plan's (found by the `(14-14)` tag), and `actuals.commits` counts those.

## Deviations from Plan

None. The plan executed as written. The "fix" option was not chosen, so no follow-up package plan is needed (no `## Follow-up: package fix` line, no change to plan 14-26's `depends_on`).

## Next review

Check both advisories again by 2026-12-28. By then eslint 10.15.0 and typescript-eslint 8.73.0 can be bumped, but the license tool, jsx-a11y plugin and workbox-build must also accept the fix before the exceptions can go. Plan 14-26 copies D-45 to D-48 into 14-CONTEXT.md; D-47 is already written there.

## Known Stubs

None.

## Threat Flags

None. T-14-27 is accepted by 14 D-47 with a review date of 2026-12-28.

## Self-Check: PASSED

- docs/audit-exceptions.json: found; reviewBy 2026-12-28 on both entries
- web/scripts/audit-policy.test.ts: found
- commits 0fe0097b and 5753896c are ancestors of HEAD
