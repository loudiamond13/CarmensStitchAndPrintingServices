# Pre-release security checklist

*Created: 2026-11-30T10:46:00-06:00 · Updated: 2026-12-07T10:30:00-06:00*

This is the security checklist the owner signs before the first release (SEC-05, PRD section 11.5). Each row is one check. It names its evidence and says whether the check is finished. A test in the architecture suite (`SecurityChecklistDocTests.cs`) keeps it honest. It fails if a required check has no row, if a status is not valid, if an evidence path does not exist, or if the checklist is signed while a row is still Pending.

## How to read this

- **Status** is `Done`, `Pending` or `N/A`.
  - `Done` means the cited tests passed when they last ran, and the date is the day of that run. A Done row always names a test file or a workflow, except an owner acceptance row (see below). If a cited file changes after that run, the row goes back to Pending until the tests run again.
  - `Pending` means the check needs something that has not happened yet: a run on GitHub, a run on the live site, or the owner. The Evidence cell says which plan finishes it and why. Its date reads "Not yet".
  - `N/A` means the check does not apply. The Evidence cell gives the reason as `N/A: reason`. A check the test requires is never N/A.
  - Any other status, even a typo, fails the test and blocks the signing.
- **Evidence** names files by their path from the top of the repository. A workflow job is written as the workflow file, then `#`, then the job id (for example `.github/workflows/zap.yml#zap-ci`). The job id is the key under `jobs:` in the file, which is not always the name GitHub shows on the Actions page.
- **Owner acceptance rows** (the D-86 row and the five AR-09 rows) are things only the owner can accept, so no test can prove them. Such a row turns Done only when its Evidence cites the owner's dated ruling, written as the path of `14-CONTEXT.md`, then `#`, then the ruling id (for example `.planning/phases/14-hardening-release-readiness/14-CONTEXT.md#D-NNN`). The test checks that the ruling is in that file and is marked "(owner, YYYY-MM-DD)".
- The full CWE and ATT&CK review, with a test file for every control, is in `security-review.md`. This checklist does not repeat it. It lists the checks that must hold on release day.

## Checks

| Check | Evidence | Status | Date |
|-------|----------|--------|------|
| CWE Top 25 and ATT&CK review: all 25 weaknesses of the 2025 list and 20 attacker techniques, each with a control and the tests that prove it | `docs/operations/security-review.md`, `tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs` | Done | 2026-11-30 |
| Per-phase security reviews: each earlier phase's threat register (phases 01 to 13, 07.1 and 12.1) is linked from the review and the link works | `docs/operations/security-review.md`, `tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs` | Done | 2026-11-30 |
| The owner reads the review sentences and agrees each one describes its control (14 D-86) | `docs/operations/security-review.md`. Plan 14-29: the owner reads them at the signing. | Pending | Not yet |
| CodeQL runs on every pull request, every push to main and once a week. CodeQL is GitHub's free code scanner, and its actions are pinned to exact versions | `.github/workflows/codeql.yml#analyze`, `tests/Csps.ArchitectureTests/SecurityWorkflowTests.cs` | Done | 2026-12-03 |
| CodeQL has zero open alerts on the release pull request. The 11 alerts that were open before Phase 14 are listed under "CodeQL alerts" below. None is dismissed without the owner's yes (14 D-85) | `.github/workflows/codeql.yml#analyze`. CodeQL run 47816725565 on pull request 36 (commit 3f0fa5e9): 0 open alerts. | Done | 2026-12-07 |
| Gitleaks scans for secrets: every commit on each pull request and push, each change before a local commit (the commit hook), and the release package | `.github/workflows/hygiene.yml#secrets`, `.github/workflows/ci.yml#gate`, `tests/Csps.ArchitectureTests/HygieneWorkflowTests.cs` | Done | 2026-12-03 |
| Secret scanning has zero open alerts in GitHub | `.github/workflows/hygiene.yml#secrets`. GitHub secret scanning: 0 open alerts on 2026-12-07; hygiene run 47816725533 passed. | Done | 2026-12-07 |
| Dependency gate: the build fails on any known security problem (advisory) in a package, unless the owner accepted it. npm audit checks both npm folders and NuGetAudit checks the .NET packages. The accepted advisories are GHSA-3g3m-2fjr-6pw4 (glob) and GHSA-g3hv-75wg-m249 (minimatch), renewed by 14 D-47 with a review date of 2026-12-28; GHSA-qxr8-q827-836c (glob) and GHSA-c859-jr93-m5j4 (minimatch), accepted by 14 D-126 with a review date of 2026-12-14. GHSA-c6wh-w8c3-cv3g (glob), accepted by 14 D-158 with a review date of 2026-12-14. The react-router advisories GHSA-2rq8-3rm6-2w8f and GHSA-qhgm-jj2j-75wj (14 D-127) are fixed: react-router is at 8.5.2 and their exceptions are gone. Dependabot alert 6 (minimatch) was dismissed with the owner's yes, also 14 D-47 | `.github/workflows/ci.yml#gate`, `docs/audit-exceptions.json`, `web/scripts/audit-policy.test.ts`, `tests/Csps.ArchitectureTests/CiWorkflowTests.cs`, `tests/Csps.ArchitectureTests/BuildConfigTests.cs` | Done | 2026-12-05 |
| License gate: every package's license must be on the allowed list (free licenses such as MIT, Apache-2.0, BSD and ISC) or be an exception the owner approved by name | `.github/workflows/ci.yml#gate`, `docs/license-exceptions.json`, `web/scripts/license-policy.test.ts`, `tests/Csps.ArchitectureTests/CiWorkflowTests.cs` | Done | 2026-12-03 |
| Dependency review: GitHub checks the new packages in each pull request for known security problems and licenses | `.github/workflows/hygiene.yml#dependency-review`, `tests/Csps.ArchitectureTests/SecurityWorkflowTests.cs` | Done | 2026-12-03 |
| New packages need a recorded approval and an exact version, and a version must be at least 14 days old (the cool-down) | `tests/Csps.ArchitectureTests/DependencyRegistryTests.cs`, `web/scripts/package-check.test.ts` | Done | 2026-12-03 |
| CI ZAP scan, signed out: ZAP, a free security scanner, reads the built app on GitHub without signing in. The scan is passive: it only looks and sends no attacks. Every alert it raises gets a recorded outcome in the rules file | `.github/workflows/zap.yml#zap-ci`, `.github/workflows/weekly.yml#zap`, `tests/Csps.ArchitectureTests/ZapWorkflowTests.cs`, `web/scripts/zap-triage.test.ts`. ZAP run 47816725639 on pull request 36 (commit 3f0fa5e9) passed: 3 informational alerts (10015, 10027, 10109), each with a row in `.github/zap/rules.tsv`. | Done | 2026-12-07 |
| CI ZAP scan, signed in: the same scan, signed in as a Manager. It signs in through the real steps, and a helper that runs only on GitHub reads the sign-in email from the test mailbox (14 D-36, D-102) | `.github/workflows/zap.yml#zap-ci`, `tests/Csps.ArchitectureTests/ZapWorkflowTests.cs`, `web/scripts/zap-signin.test.ts`, `web/scripts/zap-requests.test.ts`, `tests/Csps.CiMailbox.Tests/CiMailboxTargetGuardTests.cs`. ZAP run 47816725639 on pull request 36 (commit 3f0fa5e9) passed: 1 informational alert (10015), with its row in `.github/zap/rules.tsv`. | Done | 2026-12-07 |
| A deploy needs a passing ZAP scan of its exact commit (14 D-38) | `web/scripts/deploy.test.ts`. Plan 14-27: the test passes today; the release deploy run shows it on GitHub. | Pending | Not yet |
| The deploy keeps certificate checks on: it checks the host's certificate and also compares it with the fingerprint saved for that host (14 D-39, D-107) | `web/scripts/deploy.test.ts`. Plan 14-27: the test passes today; the deploy dry run against the host shows it. | Pending | Not yet |
| Live ZAP scan: the same passive, signed-out scan, run on the live site after the release deploy | `.github/workflows/live-audit.yml#live-audit`, `tests/Csps.ArchitectureTests/LiveAuditWorkflowTests.cs`. Plan 14-27: the owner starts it after the release deploy. | Pending | Not yet |
| The maintenance key can only be read by a run on main: it lives in the main-only maintenance environment and the repository secret is deleted (14 D-79) | `.github/workflows/maintenance.yml#run`, `tests/Csps.ArchitectureTests/MaintenanceWorkflowTests.cs`, `docs/web/release-gates.md`. Plan 14-27: the owner does steps 1 to 3 of release-gates.md section 5. Only GitHub shows the environment setting and the green run. | Pending | Not yet |
| CAPEC-66 SQL injection: all data access goes through EF Core with parameters, and no hand-written SQL exists in app code | `tests/Csps.ArchitectureTests/NoInlineSqlTests.cs` | Done | 2026-11-30 |
| CAPEC-63 cross-site scripting: code that writes raw HTML into a page fails the lint check, the page policy blocks inline and eval scripts, and values the server writes into the page head are encoded | `web/src/test/lint-rules.node.test.ts`, `tests/Csps.Server.IntegrationTests/Http/SecurityHeadersTests.cs`, `tests/Csps.Server.IntegrationTests/Http/ShellHeadTests.cs` | Done | 2026-11-30 |
| CAPEC-62 cross-site request forgery: the refresh cookie is SameSite Strict (the browser sends it only from this site's own pages), and the refresh call needs a custom header | `tests/Csps.Server.IntegrationTests/Auth/CsrfHeaderTests.cs`, `tests/Csps.Server.IntegrationTests/Auth/VerifyCodeEndpointTests.cs`, `tests/Csps.Server.IntegrationTests/Auth/StaffMarkerCookieTests.cs` | Done | 2026-11-30 |
| CAPEC-112 brute force (guessing passwords or codes): accounts lock after repeated failures, calls are rate limited, and wrong sign-in codes are counted across sign-in attempts, so starting again does not reset the count | `tests/Csps.Server.IntegrationTests/Auth/LockoutTests.cs`, `tests/Csps.Server.IntegrationTests/RateLimiting/RateLimitTests.cs`, `tests/Csps.Server.IntegrationTests/Auth/CrossTicketCapTests.cs` | Done | 2026-11-30 |
| CAPEC-593 session hijacking (taking over a signed-in session): the refresh cookie is HttpOnly (page scripts cannot read it) and Secure (sent only over HTTPS). It changes on each use, a reused old one ends the session, and sessions can be ended | `tests/Csps.Server.IntegrationTests/Auth/RefreshRotationTests.cs`, `tests/Csps.Server.IntegrationTests/Auth/SessionRevocationTests.cs`, `tests/Csps.Server.IntegrationTests/Auth/RefreshEndpointTests.cs`, `tests/Csps.Server.IntegrationTests/Auth/AccessTokenTests.cs` | Done | 2026-11-30 |
| CAPEC-1 authorization bypass: default deny (every call needs a signed-in user unless marked otherwise), and every action declares its policy or that it is anonymous on purpose | `tests/Csps.Server.IntegrationTests/Authorization/AuthorizationCoverageTests.cs`, `tests/Csps.Server.IntegrationTests/Authorization/AuthorizationFailureTests.cs` | Done | 2026-11-30 |
| Authorization matrix: every endpoint is called as anonymous, Admin and Manager, and each gets the expected answer | `tests/Csps.Server.IntegrationTests/Authorization/AuthorizationMatrixTests.cs` | Done | 2026-11-30 |
| Security headers: a strict page policy (CSP) with no unsafe-inline or unsafe-eval, and one X-Frame-Options DENY header sent by IIS only, so no other site can show this one inside a frame (CWE-1021) | `tests/Csps.Server.IntegrationTests/Http/SecurityHeadersTests.cs`, `tests/Csps.Server.IntegrationTests/Http/WebConfigTests.cs` | Done | 2026-11-30 |
| The live site sends one X-Frame-Options DENY and the strict page policy | `.github/workflows/live-audit.yml#live-audit`, `web/scripts/live-checks.test.ts`. Plan 14-27: the live checks run after the release deploy. | Pending | Not yet |
| OpenAPI and Scalar answer 404 in Production (14 D-23). They are the API description pages, for development only | `tests/Csps.Server.IntegrationTests/Http/OpenApiExposureTests.cs`, `.github/workflows/live-audit.yml#live-audit`. Plan 14-27: the test passes today; the live check in the live audit confirms it on the live site. | Pending | Not yet |
| Data Protection keys are encrypted with the host certificate (14 D-24) | `tests/Csps.Server.IntegrationTests/Security/DataProtectionTests.cs`, `docs/operations/data-protection-rotation.md`. Plan 14-27: the test passes today; the owner checks the live logs show no "No XML encryptor configured" warning. | Pending | Not yet |
| Service worker cache rule: the staff app's worker stores only scripts, styles, fonts, icons and the app shell, never an /api answer (CWE-524) | `web/scripts/pwa-build.test.ts`, `web/e2e/pwa.spec.ts` (@pwa on Chromium, 17 of 17, after the last change to the spec) | Done | 2026-11-30 |
| Scanner traffic: ZAP and Lighthouse visits are not counted as visitors (14 D-06) | `tests/Csps.Domain.UnitTests/Analytics/AnalyticsBotsTests.cs` | Done | 2026-11-30 |
| Restore drill: a production backup restores into a separate copy and checks clean (14 D-07, D-40, D-96) | `tools/scripts/Restore-BackupDrill.ps1`, `tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs`, `docs/operations/backup-restore.md`. Plan 14-17: waits on the owner's backup; the result is written here as Pass or Fail. | Pending | Not yet |
| The live setup and device checks after the release are done and recorded: release-gates.md section 5 and the a11y record's Device checks (14 D-76) | `docs/web/release-gates.md`, `docs/operations/a11y-manual-passes.md`, `tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs`. Plan 14-28: the owner does the six steps and the three phone checks, and Claude records each result as the owner reports it. | Pending | Not yet |
| LEGAL-06 runbooks: data requests, breach response, break-glass mail and lockout pages exist and keep to the rulings | `docs/operations/data-requests.md`, `docs/operations/breach-response.md`, `docs/operations/break-glass-mail.md`, `docs/operations/lockout.md`, `tests/Csps.ArchitectureTests/OperationsRunbookTests.cs` | Done | 2026-12-03 |
| Accepted risk AR-09-01: photo addresses carry only a random id and the order folder, and appear only in Staff answers | `.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`. Plan 14-29: the owner reads and accepts it at the signing (14 D-83). | Pending | Not yet |
| Accepted risk AR-09-02: the anonymous maintenance call is a keyed machine action with server logs and run history, and changes no business data | `.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`. Plan 14-29: the owner reads and accepts it at the signing (14 D-83). | Pending | Not yet |
| Accepted risk AR-09-03: cover photo addresses on the Staff-only list cannot be guessed | `.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`. Plan 14-29: the owner reads and accepts it at the signing (14 D-83). | Pending | Not yet |
| Accepted risk AR-09-04: the photo viewer layout change adds no input path and no inline style | `.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`. Plan 14-29: the owner reads and accepts it at the signing (14 D-83). | Pending | Not yet |
| Accepted risk AR-09-05: backup files at rest are not encrypted, which does not matter while backups are manual (D-51) | `.planning/phases/09-order-images-maintenance-jobs/09-SECURITY.md`. Plan 14-29: the owner reads and accepts it at the signing (14 D-83). | Pending | Not yet |

## CodeQL alerts

These are the 11 code-scanning alerts that were open before Phase 14 (plan 14-03). Each is fixed in code. None was dismissed. Whether GitHub closes each one is seen only on the CodeQL run of the release pull request (the "CodeQL has zero open alerts" row above).

| Alert | Rule | Location | Outcome |
|-------|------|----------|---------|
| 14 | cs/web/missing-x-frame-options | src/Csps.Server/web.config | Fixed in plan 14-03: IIS sends one X-Frame-Options DENY. |
| 15 | cs/web/missing-x-frame-options | build copy of web.config | Fixed in plan 14-03: the copy is built from the fixed file. |
| 16 | cs/web/missing-x-frame-options | build copy of web.config | Fixed in plan 14-03: the copy is built from the fixed file. |
| 17 | cs/web/missing-x-frame-options | build copy of web.config | Fixed in plan 14-03: the copy is built from the fixed file. |
| 18 | cs/web/missing-x-frame-options | build copy of web.config | Fixed in plan 14-03: the copy is built from the fixed file. |
| 19 | cs/web/missing-x-frame-options | build copy of web.config | Fixed in plan 14-03: the copy is built from the fixed file. |
| 23 | cs/web/missing-x-frame-options | build copy of web.config | Fixed in plan 14-03: the copy is built from the fixed file. |
| 13 | cs/web/cookie-secure-not-set | IdempotencyProbeController.cs (test code) | Fixed in plan 14-03: the test cookie is Secure and HttpOnly. |
| 4 | js/bad-code-sanitization | web/scripts/design-side-by-side.mjs | Fixed in plan 14-03: the theme goes to the page as an argument, not as code text. |
| 3 | js/bad-code-sanitization | web/e2e/deleteOrderDialog.ts (test code) | Fixed in plan 14-11: the dialog name goes to the page as an argument. |
| 5 | js/disabling-certificate-validation | web/scripts/deploy.mjs | Fixed in plan 14-21 (14 D-39): validation stays on and the pin is checked in the identity check. |

Plan 14-03 matched alerts 15 to 19 and 23 to the build copies by count and rule, not by path. If any alert stays open on the pull request run, it goes to the owner. It is never dismissed without the owner's yes (14 D-85).

## How to sign

1. The plan named in each Pending row turns it to Done with its run id and date, or keeps it Pending with the reason. Plan 14-17 finishes the restore drill, plan 14-27 the GitHub and live runs, plan 14-28 the live setup and phone checks, and plan 14-29 the owner's own reading and acceptances.
2. The owner reads this checklist and the security review.
3. When every row is Done or N/A, the owner replies "signed" in chat.
4. Claude then adds one line under Sign-off, exactly `Signed: owner, YYYY-MM-DD` with that day's date. It holds no name, email or device id (14 D-22).

The test fails if the line has any other form, or if it is there while a row is still Pending.

## Sign-off
