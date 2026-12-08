---
phase: 14-hardening-release-readiness
plan: 25
subsystem: security, docs
tags: [security-checklist, sign-off, security-review, doc-lint, codeql, sec-05]
created: "2026-11-30T10:58:16-06:00"
updated: "2026-11-30T10:58:16-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-03 alert table; 14-05 security review and its doc test; 14-07 runbooks; 14-08 restore drill script; 14-14 D-47; 14-19 signed-in ZAP; 14-20 live audit; 14-21 deploy ZAP gate and certificate pin; 14-24 offline screen"
provides:
  - "docs/operations/security-checklist.md: 34 checks (17 Done, 17 Pending), the 11-row CodeQL alert table, How to sign, an empty Sign-off section"
  - "tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs: 16 tests (shape, required rows, statuses, evidence paths from the repo root with #job checks, Done and Pending rules, D-47 cross-check with docs/audit-exceptions.json, CodeQL table, How to sign, the Signed line rule, timestamps, private details, no long dash)"
  - "docs/operations/security-review.md: Phase 14 additions table (8 controls) and Accepted risks (Phase 9) table (AR-09-01 to AR-09-05)"
  - "SecurityReviewDocTests: 4 new tests and the status and test-file rules extended to the Phase 14 table"
affects: [14-17, 14-26, 14-27, 14-29]
actuals:
  tokens: 12200
  tasks: 2
  commits: 4
plan_head_before: 34ccb6bf62adbfe76a678602220d559cc6b6b02b
plan_head_after: 6268e78502616be9ed102da556c502a9862565a6
tech-stack:
  added: []
  patterns:
    - "Checklist evidence is a back-ticked repository path; a workflow job is written as path#job and checked against the jobs: block"
    - "A Pending row names the plan that finishes it (Plan 14-NN: reason) and its date reads Not yet"
    - "The Sign-off rule is a pure function over the doc text, proven both ways with in-memory fixtures"
key-files:
  created:
    - docs/operations/security-checklist.md
    - tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs
  modified:
    - docs/operations/security-review.md
    - tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs
key-decisions:
  - "No new owner ruling. D-22, D-23, D-24, D-47, D-83, D-85 and D-86 applied as written. Next free ruling number is still D-114."
  - "Rows that have a passing test today but also need a live or GitHub run (D-23, D-24, D-38, D-39) are Pending, with 'the test passes today' in the reason"
  - "The Sign-off section is empty. The signing is plan 14-29 (the plan text said 14-27; 14-27 only turns Pending rows to Done)"
requirements-completed: []
coverage:
  - id: D1
    description: "Every pre-release check in PRD 11.5 and the plan must_haves has one row with evidence and a status"
    requirement: SEC-05
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs#EveryRequiredCheckHasExactlyOneRow"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs#EveryEvidencePathExistsFromTheRepositoryRoot"
        status: pass
    human_judgment: false
  - id: D2
    description: "The checklist cannot be signed except as 'Signed: owner, YYYY-MM-DD', and never while a row is Pending (14 D-22, T-14-49)"
    requirement: SEC-05
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs#ASignedLineMustReadSignedOwnerAndARealDate"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs#ASignedLineWhileAnyRowIsPendingFails"
        status: pass
    human_judgment: false
  - id: D3
    description: "The security review lists the Phase 14 controls and the Phase 9 accepted risks with tests that exist"
    requirement: SEC-05
    verification:
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs#ThePhase14TableListsEachPhase14ControlExactlyOnce"
        status: pass
      - kind: unit
        ref: "tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs#TheAcceptedRisksTableListsEveryPhase9AcceptedRiskAndTheChecklistHasARowForEach"
        status: pass
    human_judgment: false
  - id: D4
    description: "Each checklist and review sentence describes its control well"
    requirement: SEC-05
    verification: []
    human_judgment: true
    rationale: "A test proves the rows and files exist, not that the wording is right. The owner reads them at the plan 14-29 signing (14 D-86); the checklist has a Pending row for it."
duration: 16min
completed: 2026-11-30
---

# Phase 14 Plan 25: The security checklist is ready for the owner to sign, and the review covers Phase 14 Summary

*Created: 2026-11-30T10:58:16-06:00 · Updated: 2026-11-30T10:58:16-06:00*

**One pre-release checklist with 34 checks (17 Done with tests that pass today, 17 Pending with the plan that finishes each), the 11 CodeQL alert outcomes, and a doc test that refuses any evidence path that does not exist and any Signed line except "Signed: owner, YYYY-MM-DD" while a row is Pending. The security review gains its Phase 14 controls and the five Phase 9 accepted risks.**

## Performance

- **Duration:** 16 min
- **Started:** 2026-11-30T10:42:28-06:00
- **Completed:** 2026-11-30T10:58:16-06:00
- **Tasks:** 2
- **Files:** 4 (2 created, 2 modified), plus this summary

## Accomplishments

- `docs/operations/security-checklist.md` has the `Check | Evidence | Status | Date` table, the CodeQL alerts table, "How to sign" (14 D-22) and an empty Sign-off section. The Sign-off section is empty at the end of this plan. The owner signs in plan 14-29.
- Every evidence cell names repository paths. Workflow jobs are written as `path#job` (for example `.github/workflows/zap.yml#zap-ci`), and the test checks the job exists under `jobs:`.
- The D-23 row cites `OpenApiExposureTests.cs` and `live-audit.yml#live-audit`. The D-24 row cites `DataProtectionTests.cs` (which already checks for no "No XML encryptor configured" warning in the test host) and the owner's live-log check.
- The dependency row names both D-47 advisories and the 2026-12-28 review date. The test reads `docs/audit-exceptions.json`, so a renewal that is not copied into the checklist fails the test.
- The CodeQL table copies plan 14-03's 11 alerts, with alert 3 fixed by plan 14-11 and alert 5 by plan 14-21 (14 D-39). None was dismissed (14 D-85).
- The review's "Phase 14 additions" table covers CWE-1021, CWE-295, CWE-524, CWE-614, scanner traffic, the CI ZAP scan, the live audit and the CI mailbox tool. The "Accepted risks (Phase 9)" table lists AR-09-01 to AR-09-05 as in `09-SECURITY.md` (R-35, 14 D-83), and the test checks each also has a checklist row.

## Checklist rows

**Done (17), checked 2026-11-30:** CWE Top 25 and ATT&CK review; per-phase security reviews; CodeQL runs on every pull request, push and week; gitleaks on commits, the local hook and the package; dependency and license gates (D-47); package approvals; CAPEC-66; CAPEC-63; CAPEC-62; CAPEC-112; CAPEC-593; CAPEC-1; authorization matrix; security headers; service worker cache rule; scanner traffic; LEGAL-06 runbooks.

**Pending (17), each with its reason:**

| Row | Finished by | Reason |
|-----|-------------|--------|
| The owner reads the review sentences (D-86) | Plan 14-29 | The owner reads them at the signing |
| CodeQL has zero open alerts | Plan 14-27 | Only the CodeQL run on the pull request shows the count |
| Secret scanning has zero open alerts | Plan 14-27 | Only GitHub shows the count |
| CI ZAP scan, signed out | Plan 14-27 | First real run on GitHub and its alert outcomes |
| CI ZAP scan, signed in | Plan 14-27 | First real run on GitHub and its alert outcomes |
| A deploy needs a passing ZAP scan (D-38) | Plan 14-27 | Test passes today; the release deploy run shows it |
| Deploy certificate check (D-39, D-107) | Plan 14-27 | Test passes today; the deploy dry run shows it |
| Live ZAP scan | Plan 14-27 | The owner starts it after the release deploy |
| The live site sends one X-Frame-Options DENY and the strict policy | Plan 14-27 | Live checks run after the release deploy |
| OpenAPI and Scalar answer 404 in Production (D-23) | Plan 14-27 | Test passes today; the live check confirms it |
| Data Protection keys are encrypted with the host certificate (D-24) | Plan 14-27 | Test passes today; the owner checks the live logs |
| Restore drill | Plan 14-17 | Waits on the owner's backup; written as Pass or Fail |
| AR-09-01 to AR-09-05 (five rows) | Plan 14-29 | The owner reads and accepts each at the signing (D-83) |

## Task Commits

1. **Task 1 (tracer): the checklist and its test**
   - RED `acdc1dd0` (test). 13 of 16 failed, each on "docs/operations/security-checklist.md is missing." The 3 in-memory tests (made-up path, Signed line, Pending) passed, which shows the helpers work before the doc exists. Build: no warnings.
   - GREEN `fc1bccb1` (docs). 16 of 16 pass.
   - Made-up path proof (temporary, reverted from a copy, never committed): with `MadeUpSqlTests.cs` and `codeql.yml#made-up-job` put into two rows, `EveryEvidencePathExistsFromTheRepositoryRoot` failed with "'tests/Csps.ArchitectureTests/MadeUpSqlTests.cs' does not exist in the repository" and "'.github/workflows/codeql.yml' has no job 'made-up-job'" (15 of 16 passed). After the restore, 0 matches remained.
   - Tracer gate: verify re-run on the committed doc, 16 of 16. Expansion continued.
2. **Task 2: the review covers Phase 14**
   - RED `3ea9c9e3` (test). 5 of 16 failed, each because "## Phase 14 additions" or "## Accepted risks (Phase 9)" did not exist.
   - GREEN `6268e785` (docs). 16 of 16 pass. Only the review's updated timestamp changed in its header.

## Verification (run in this worktree, CSPS_TEST_SQL=localdb set for each process only, after the preflight)

- Preflight: ports 5180, 5115, 7028 and 5199 free, no dev or test processes.
- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*SecurityChecklistDocTests"`: total 16, failed 0.
- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*SecurityReviewDocTests"`: total 16, failed 0.
- `dotnet test --project tests/Csps.ArchitectureTests` (full): total 462, failed 0, skipped 0.
- Evidence for the Done rows, run today:
  - Server integration tests for the 18 cited classes (security headers, shell head, CSRF, staff marker, lockout, rate limits, cross-ticket cap, refresh rotation, session revocation, refresh endpoint, access token, the three authorization classes, web.config, OpenAPI exposure, Data Protection, idempotency): total 870, failed 0.
  - `AnalyticsBotsTests`: 25 of 25. `Csps.CiMailbox.Tests`: 56 of 56. `BootstrapManagerTests`: 79 of 79.
  - Vitest, 12 files (lint rules, audit policy, license policy, package check, pwa-build, pwa-config, deploy, zap-triage, zap-signin, zap-requests, live-checks, lighthouse-live): 549 passed.
  - `npm --prefix web run audit:check`: "npm audit gate: no unaccepted advisories." (only the two D-47 advisories accepted).
  - `web/e2e/pwa.spec.ts` was not run here (no Playwright in this plan). It last passed in the wave 5 gate (`@pwa` on Chromium, 17 of 17, after G-05). No file under `web`, `src` or `tests` changed between that run and this plan except the two doc test files.
- `dotnet build Csps.slnx`: Build succeeded, 0 Warning(s), 0 Error(s).
- Acceptance greps: `CAPEC-593` in the checklist 1; `OpenApiExposureTests.cs` in the checklist 1; `CWE-1021` in the review 1 (baseline 0). No em dash or en dash in either doc (0 and 0).
- Before each commit: `gitleaks git --staged --no-banner --redact` found no leaks, and the staged diff was read for emails, user paths, connection strings, host names and database names. The only matches are the clearly fake detector samples the tests need (the same ones `SecurityReviewDocTests` already holds).

## Deviations from Plan

**1. Signing plan number.** The plan says the owner signs in plan 14-27. In the current plan list, 14-27 collects the release evidence and 14-29 is the signing. The checklist and this summary say 14-29; the D-24 live-log check stays with 14-27 as the plan says.

**2. Extra rows beyond the must_haves, from later rulings.** The checklist also has rows for the five Phase 9 accepted risks (14 D-83, R-35, which also asked for the review table), the owner's reading of the review sentences (14 D-86), the deploy ZAP gate (D-38) and certificate check (D-39, D-107), the live header check, the CodeQL and gitleaks workflows, and package approvals. Each follows the same evidence and status rules.

**3. Split rows.** CodeQL and secret scanning each have a Done row (the workflow runs and is tested) and a Pending row (the zero count only GitHub shows), so no row is Done without its evidence.

**Total deviations:** 3, none changing scope or code. No web app code was touched.

## Known Stubs

None. The empty Sign-off section is intended: only the owner's "signed" reply fills it (14 D-22).

## Threat Flags

None. Docs and doc tests only.

## User Setup Required

None.

## For the next plans and the owner

- **Plan 14-27:** each Pending row keeps the form "Plan 14-NN: reason" and the date "Not yet" until it turns Done; a Done row needs a real date and a test or workflow path. Run ids can go in the Evidence prose. If the D-47 advisories are renewed again, update the dependency row in the same change, or the checklist test fails.
- **Plan 14-29:** the owner signs only when no row is Pending. The five AR-09 rows and the D-86 row turn Done with the owner's answer as a dated ruling (next free number D-114).
- **Plan 14-17:** the restore drill row is written as Pass or Fail from the drill.
- No owner decision was needed in this plan.

## Self-Check: PASSED

- FOUND: docs/operations/security-checklist.md
- FOUND: docs/operations/security-review.md
- FOUND: tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs
- FOUND: tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs
- FOUND: acdc1dd0, fc1bccb1, 3ea9c9e3, 6268e785 (each an ancestor of HEAD)

---
*Phase: 14-hardening-release-readiness*
*Completed: 2026-11-30*
