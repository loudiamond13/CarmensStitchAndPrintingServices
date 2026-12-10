---
phase: "14"
slug: "hardening-release-readiness"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2026-12-05T09:06:00-06:00"
updated: "2026-12-10T08:00:00-06:00"
---

# Phase 14: Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

Scope audited: plans 14-01 to 14-26 and 14-30 to 14-42, at commit 12608d33 plus the phase verification (aa517d4a). Plans 14-27, 14-28 and 14-29 run after the pull request (CI scans, the owner's deploy and live audit, manual passes, sign-off). Plan 14-43 (Roboto fallback face, record lines) was executing during the audit. Rows those plans carry are marked "carried", not open. Re-audit them when they finish.

Delta re-audit 2026-12-07: commits 12608d33 to 4822e1fb. Plan 14-43 is done, so its rows are closed. The three CI fix quick tasks (261205-liu, 261205-sj2, 261207-7ss) are added as their own rows below the register.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| GitHub Actions to the CI app and its database | ZAP baseline and authenticated scans of CI's own container; CI mailbox tool reads the sign-in code | CI-only tokens and codes, masked in logs |
| GitHub Actions to the live site | Deploy (gated on a green ZAP run for the exact commit) and the passive live audit | Deploy credentials (secrets), public pages |
| Staff browser to the service worker | PWA caches static assets only; `/admin` navigations are network only | No API data is cached |
| Owner PC to backups | Restore drill reads a production `.bak` from the git-ignored `_local` into `CSPS_RestoreDrill` only | Production data (never leaves the PC) |
| Dev and test tooling to LocalDB | e2e, Lighthouse and seed tools on `CSPS_E2E` / `CSPS_*` only | Test data |
| App to SQL connection pool | Pooled connections reused across requests | Session state (isolation level), fixed by D-151 |

---

## Threat Register

122 register rows from the plan threat models: 80 unique T-14-xx ids and 42 T-14-SC (supply chain) rows. 109 closed, 13 carried, 0 open at the 2026-12-05 audit. After the 2026-12-07 delta: 140 rows with the 18 quick task rows, 131 closed, 9 carried, 0 open.

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|------------------------|--------|
| T-14-01 | DoS | Bot check on long User-Agent | low | mitigate | `AnalyticsBots.cs` caps scan length, no regex; `AnalyticsBotsTests` | closed |
| T-14-02 | Tampering | ZAP image | high | mitigate | Digest-pinned in `zap.yml` and `live-audit.yml` (D-45); `ZapWorkflowTests` | closed |
| T-14-03 | Tampering | Install tags on public pages | medium | mitigate | `ShellPage.cs` adds them for Admin only; `ShellPageTests` | closed |
| T-14-04 | Info disclosure | Manifest paths | low | accept | Names only admin and icon paths | closed (accepted, AR-14-01) |
| T-14-05 | Tampering | Clickjacking | medium | mitigate | `web.config` DENY, CSP `frame-ancestors 'none'`; `WebConfigTests`, `SecurityHeadersTests` | closed |
| T-14-06 | Tampering | Review script injection | low | mitigate | `design-side-by-side.mjs` passes theme as an argument | closed |
| T-14-07 | Info disclosure | Test cookie | low | mitigate | Secure and HttpOnly in the probe controller | closed |
| T-14-08 | Elevation | CI mailbox tool on a real DB | high | mitigate | `CiMailboxTargetGuard.cs` (CI only, loopback, `CSPS_Zap`) | closed |
| T-14-09 | Info disclosure | Code or token in public log | medium | mitigate | `zap-signin.mjs` drops stderr; `zap.yml` masks before use | closed |
| T-14-10 | Info disclosure | Review doc details | low | mitigate | `SecurityReviewDocTests` | closed |
| T-14-11 | DoS (a11y) | Page fades | low | mitigate | `viewTransitionGuard.ts`; `motion.spec.ts`, `reduced-motion.spec.ts` | closed |
| T-14-12 | Spoofing | Data request identity | medium | mitigate | `data-requests.md`; `OperationsRunbookTests` | closed |
| T-14-13 | Info disclosure | Personal details in runbooks | medium | mitigate | `OperationsRunbookTests` | closed |
| T-14-14 | Repudiation | Late breach handling | medium | mitigate | `breach-response.md` (72-hour clock) | closed |
| T-14-15 | Tampering | Drill restores over another DB | high | mitigate | `Restore-BackupDrill.ps1` fixed target; `RestoreDrillScriptTests` | closed |
| T-14-16 | Info disclosure | Backup data leaving the PC | high | mitigate | `.bak` and receipt only in `_local`; `.gitignore` | closed |
| T-14-17 | Info disclosure | Drill copy sends mail | medium | mitigate | `backup-restore.md` (smtp.invalid) | closed |
| T-14-18 | Tampering | Live test records | low | mitigate | Rules in `a11y-manual-passes.md` | closed |
| T-14-19 | Info disclosure | Screenshots in git | low | mitigate | `artifacts/` ignored | closed |
| T-14-20 | Tampering | e2e on the shared machine | medium | mitigate | `e2e.mjs` preflight wait, `CSPS_E2E` only | closed |
| T-14-21 | Info disclosure | CI keys in log | medium | mitigate | `zap.yml` masks each value | closed |
| T-14-22 | Info disclosure | Report artifact holds a secret | medium | mitigate | Pinned, hash-checked gitleaks before upload, 7-day retention | closed |
| T-14-23 | Tampering | Scanner or action changed upstream | high | mitigate | Image digest and action SHA pins | closed |
| T-14-24 | Repudiation | Alerts silently ignored | medium | mitigate | `zap-triage.mjs` fails on unlisted or unruled High/Medium | closed |
| T-14-25 | Info disclosure | Signed-in data cached | high | mitigate | `pwa-config.ts` static glob, NetworkOnly `/admin`; `pwa-build.test.ts` | closed |
| T-14-26 | Tampering | Stale worker | medium | mitigate | no-cache outside `/assets`; `SpaHostTests` | closed |
| T-14-27 | Tampering | Build-tool advisories | medium | accept | Owner D-35, D-47; `docs/audit-exceptions.json` | closed (owner-accepted) |
| T-14-28 | Tampering | Open redirect during swap | low | mitigate | `useTransitionNavigate.ts` passes `to` unchanged | closed |
| T-14-29 | DoS (a11y) | Motion | low | mitigate | Motion inventory test, reduced-motion e2e | closed |
| T-14-30 | Info disclosure | Backup values in git | high | mitigate | Summary holds Pass/Match only | closed |
| T-14-31 | Info disclosure | Drill host mailing people | medium | mitigate | `backup-restore.md` | closed |
| T-14-32 | Repudiation | Console guard hides errors | medium | mitigate | Exact matchers in `fixtures.ts`; negative self-tests | closed |
| T-14-33 | Info disclosure | Token, code or password in log | high | mitigate | Masked; token file 0600, never uploaded | closed |
| T-14-34 | Tampering | Scanner writes data | medium | mitigate | `zap-requests.mjs` GET only | closed |
| T-14-35 | Elevation | Token minting path | high | mitigate | Real sign-in flow; `BootstrapTargetGuard.cs` | closed |
| T-14-36 | DoS | Live scan load | medium | mitigate | `live-plan.yaml` one thread, one minute | closed |
| T-14-37 | Tampering | Active scan on live | high | mitigate | Passive jobs only; `LiveAuditWorkflowTests` | closed |
| T-14-38 | Info disclosure | Live report | low | mitigate | gitleaks, 7-day retention | closed |
| T-14-39 | Spoofing | Deploy certificate check | high | mitigate | `deploy.mjs` validation on plus pin; `deploy.test.ts` | closed |
| T-14-40 | Tampering | Deploy without ZAP | medium | mitigate | `findZapRun` before msdeploy; `deploy.test.ts` | closed |
| T-14-41 | DoS | Broken worker | low | mitigate | Kill switch in `pwa-config.ts`; `deploy.md` | closed |
| T-14-42 | Info disclosure | Cached data on a lost phone | high | mitigate | `pwa.spec.ts` cache inspection | closed |
| T-14-43 | Tampering | Worker or manifest on public pages | medium | mitigate | Dynamic import in staff layouts only; `pwa.spec.ts` | closed |
| T-14-44 | DoS | Worker breaks e2e | low | mitigate | `serviceWorkers: 'block'` | closed |
| T-14-45 | Tampering | Stale code after a fix | medium | mitigate | Update banner, hourly check | closed |
| T-14-46 | DoS | Lost form data | medium | mitigate | Reload only the pressing tab; `pwa.spec.ts` | closed |
| T-14-47 | Info disclosure | Offline screen shows data | medium | mitigate | No storage calls, no `/api` route | closed |
| T-14-48 | Spoofing | 5xx shown as offline | low | mitigate | `guard.ts`; `pwa.spec.ts` | closed |
| T-14-49 | Repudiation | Wrong signature | medium | mitigate | `SecurityChecklistDocTests` | closed |
| T-14-50 | Tampering | Full runs on the shared machine | high | mitigate | e2e guards, preflight | closed |
| T-14-51 | Tampering | Release with open High/Medium | high | mitigate | Gate code exists; owner stop and green run in 14-27 | carried (14-27) |
| T-14-52 | Info disclosure | Run artifacts in git | low | mitigate | `artifacts/` ignored | carried (14-27) |
| T-14-53 | Tampering | TEST records left on live | low | mitigate | Rules in the a11y record | carried (14-28) |
| T-14-54 | Repudiation | Signature without the owner's word | medium | mitigate | Doc tests exist | carried (14-29) |
| T-14-55 | Tampering | Open redirect in order/quote call sites | low | mitigate | Helpers unchanged | closed |
| T-14-56 | Repudiation | False 500s from closed tabs | medium | mitigate | `ClientClosedRequestMiddleware.cs` | closed |
| T-14-57 | Tampering | Real fault hidden as a cancel | medium | mitigate | Only when RequestAborted fired; timeouts excluded | closed |
| T-14-58 | Info disclosure | 500 in same-email race | low | mitigate | Generic text kept; watch test | closed |
| T-14-59 | Tampering | Restore moves other packages | medium | mitigate | Lock files change only Newtonsoft.Json | closed |
| T-14-60 | Info disclosure | Copy changes | low | accept | Static strings only | closed (accepted, AR-14-02) |
| T-14-61 | Tampering | Inserted-element exception | medium | mitigate | `compare.test.ts` | closed |
| T-14-62 | Tampering | Cache clear outside its folder | low | mitigate | `verify.mjs`; `verify.test.ts` | closed |
| T-14-63 | DoS | Deploy action misuse | medium | mitigate | Dispatch only, concurrency, main only | closed |
| T-14-64 | Tampering | Kill switch left on | low | mitigate | Exact "true"; `deploy.md` | closed |
| T-14-65 | Elevation | Expression in a run line | medium | mitigate | Inputs via env only; `CiWorkflowTests` | closed |
| T-14-66 | Info disclosure | MAINTENANCE_KEY readable by a branch copy | high | mitigate | Repo part closed (`maintenance.yml` main only, environment); owner's GitHub environment setup Pending in the checklist | carried (14-27) |
| T-14-67 | Tampering | Lighthouse seed hits the wrong DB | high | mitigate | `lighthouse.mjs` `CSPS_E2E` only | closed |
| T-14-68 | Info disclosure | Connection string in log | low | mitigate | `lighthouse.mjs`; tests | closed |
| T-14-69 | Tampering | Bad queued id sent to Cloudinary | medium | mitigate | `PublicIds.cs`; `PublicIdsTests` | closed |
| T-14-70 | Repudiation | First run removes backlog unseen | medium | mitigate | `maintenance.md`; release checklist row | closed |
| T-14-71 | Repudiation | Live security step never done | medium | mitigate | Pending rows; `ReleaseChecklistDocTests` | closed |
| T-14-72 | Info disclosure | Real details in release steps | medium | mitigate | Doc tests | closed |
| T-14-73 | Tampering | Subset fonts drift | medium | mitigate | `fonts.json`; `fonts-subset.test.ts` | closed |
| T-14-74 | Tampering | Off-origin font or looser CSP | low | mitigate | Bundled fonts; `font-src 'self'` unchanged | closed |
| T-14-75 | Info disclosure | Live counts written down | medium | mitigate | `RestoreDrillScriptTests` | closed |
| T-14-76 | DoS | Public JS over budget | low | mitigate | `budget.ts` limits unchanged | closed |
| T-14-77 | Tampering | Downloaded Roboto file | medium | mitigate | `web/scripts/font-metrics.mjs:87-91` records source, size and SHA-256; no font file tracked; blob id and size match the GitHub API | closed |
| T-14-78 | Info disclosure | Scratch path in tracked files | low | mitigate | No user or scratch path in the 38 commits; gitleaks clean; `A11yManualRecordTests.cs` guards the record | closed |
| T-14-79 | Tampering | Local font named Roboto | low | accept | `web/src/ui/base.css:368-376` uses local() sources only; CSP `font-src 'self'` unchanged | closed (accepted, AR-14-04) |
| T-14-80 | DoS | CSS change over budget | low | mitigate | `web/scripts/budget.ts:81` keeps 35 KB; CSS measured at 20.71 KB (14-43 SUMMARY) | closed |
| T-14-SC (38 rows) | Tampering | Package installs, plans 01 to 26 and 30 to 41 | high | mitigate | Only owner-approved packages changed (D-45, D-46, D-75, D-99, D-120, D-125, D-127, D-128); `.npmrc` save-exact, min-release-age, ignore-scripts; NuGetAudit as error | closed |
| T-14-SC (3 rows) | Tampering | Package installs, plans 27, 28, 29 | high | mitigate | Those plans add no package | carried |
| T-14-SC (plan 43) | Tampering | Package installs, plan 43 | high | mitigate | No package file changed in the 14-43 commits | closed |
| D-151 (debug flag) | DoS / Tampering | Pooled connection left at SERIALIZABLE | medium | mitigate | `StaffMoneyReader.cs` resets to read committed in a `finally` (a08b5cf5); `IsolationLevelGuardTests`, `StaffLedgerConnectionReset*Tests` | closed |

*Status: open · closed · carried (mitigation owned by a plan that runs after the pull request; re-audit when it finishes)*
*Severity: critical > high > medium > low. Only open threats at or above `high` count toward threats_open.*

---

### Quick task rows (delta, 2026-12-07)

| Threat ID | Category | Component | Severity | Disposition | Evidence | Status |
|-----------|----------|-----------|----------|-------------|----------|--------|
| T-liu-01 | Elevation | commit-lint listed commit (D-159) | medium | mitigate | `web/scripts/commit-lint.mjs:28-38,121-134`; `commit-lint.test.ts:189-216` | closed |
| T-liu-02 | Tampering | cross-spawn 7.1.2 (D-157) | high | mitigate | Only the lock entry changed (`web/package-lock.json:6516-6521`); integrity matches the registry; `ignore-scripts=true` kept | closed |
| T-liu-03 | Tampering | glob advisory exception (D-158) | low | accept | `docs/audit-exceptions.json:36-43`; gate fails after 2026-12-14 (`audit-policy.mjs:107-110`) | closed (accepted, AR-14-05) |
| T-liu-04 | Tampering | zap.yml NuGet restore (D-156) | low | mitigate | `zap.yml:134` `--locked-mode`; `ZapWorkflowTests.cs:172-176` | closed |
| T-liu-05 | Info disclosure | commits | medium | mitigate | Range scan: no local paths, server names or personal emails; gitleaks clean | closed |
| T-liu-SC | Tampering | npm installs | high | mitigate | Only cross-spawn 7.1.2, owner-approved (D-157), in `docs/dependencies.md` | closed |
| T-sj2-01 | Info disclosure | ZAP plan and signed-in report | high | mitigate | `zap-requests.mjs:131-132` (no Authorization); tests `zap-requests.test.ts:154-162,216-224`; gitleaks on reports before upload (`zap.yml:278-299`) | closed |
| T-sj2-02 | Info disclosure | `ZAP_AUTH_HEADER_SITE=localhost` (D-161) | low | accept | Passive-only signed-in plan; requests stay on localhost under /api/v1 | closed (accepted, AR-14-06) |
| T-sj2-03 | Spoofing | unsigned scan counted clean | medium | mitigate | `zap-requests.mjs:135` responseCode 200; `zap-signin.mjs:184-193` proves the token | closed |
| T-sj2-04 | Info disclosure | zap-signin messages | medium | mitigate | `zap-signin.mjs:32,92-95,191`; token masked in `zap.yml:248`; tests `zap-signin.test.ts:115-127,401-419` | closed |
| T-sj2-05 | Tampering | CI e2e build step (D-160) | low | accept | `ci.yml:159-160` runs `build:e2e` after locked `npm ci --ignore-scripts`, with no secrets | closed (accepted, AR-14-07) |
| T-sj2-06 | Info disclosure | commits | medium | mitigate | Same range scan as T-liu-05 | closed |
| T-sj2-SC | Tampering | npm/NuGet installs | high | mitigate | No package file changed (see audit note on the install) | closed |
| T-7ss-01 | Spoofing | Chromium certificate switch (D-162) | low | mitigate | `web/playwright.config.ts:78-83` one project, pwa.spec only; origin fixed; `serviceWorkers: 'block'` elsewhere; `playwright-projects.test.ts` | closed |
| T-7ss-02 | Repudiation | CI dropping the worker tests | medium | mitigate | `ci.yml:233`; `CiWorkflowTests.cs:527` | closed |
| T-7ss-03 | Tampering | font settle hiding a failed download (D-163) | low | mitigate | `web/e2e/fixtures.ts:230-246` still fails on any failed woff2 request | closed |
| T-7ss-04 | Info disclosure | commits | medium | mitigate | Same range scan as T-liu-05 | closed |
| T-7ss-SC | Tampering | npm/NuGet installs | high | mitigate | No package file changed; nothing installed | closed |

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-14-01 | T-14-04 | The manifest names only admin and icon paths, which are already public URLs. | Planner (owner to confirm at the 14-29 signing) | 2026-12-05 |
| AR-14-02 | T-14-60 | Copy changes are static strings with no data. | Planner (owner to confirm at the 14-29 signing) | 2026-12-05 |
| AR-14-03 | T-14-27 | Build-tool advisories under the dated exceptions in `docs/audit-exceptions.json`. The D-126 pair was renewed to 2026-12-28 (D-175). | Owner (14 D-35, D-47, D-126) | 2026-11-28 |
| AR-14-04 | T-14-79 | The Roboto fallback face uses local() sources only, so nothing is fetched, and it shapes only the first paint. | Owner (14 D-153) | 2026-12-07 |
| AR-14-05 | T-liu-03 | The glob advisory affects build time only, on the project's own folders, and the exception was renewed to 2026-12-28 (D-175). | Owner (14 D-158) | 2026-12-05 |
| AR-14-06 | T-sj2-02 | ZAP matches the host name only, and the signed-in scan is passive and stays on localhost /api/v1. | Owner (14 D-161) | 2026-12-05 |
| AR-14-07 | T-sj2-05 | The CI e2e build runs an existing script on locked, script-free installs with no secrets. | Owner (14 D-160) | 2026-12-05 |

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-12-05 | 122 | 109 | 0 (13 carried) | gsd-security-auditor |
| 2026-12-07 | 140 | 131 | 0 (9 carried: 14-27, 14-28, 14-29) | gsd-security-auditor (delta) |

Notes from the audit:
- The D-126 audit exceptions (GHSA-qxr8-q827-836c, GHSA-c859-jr93-m5j4) were renewed to 2026-12-28 (D-175, owner, 2026-12-09). A CI run after that date fails the audit gate unless a fixed version exists or the owner extends them.
- 14-17, 14-40 and 14-42 have no Threat Flags section, and 14-38, 14-39 and 14-41 title it "Threat model". The auditor read what each changed and found no new attack surface.
- Not verifiable from git: the chat part of T-14-30 and T-14-75, and the preflight runs (taken from the SUMMARY records).

Notes from the 2026-12-07 delta audit:
- The sj2 executor ran `npm ci --prefix web --ignore-scripts` although its plan said to stop if node_modules was missing (`261205-sj2-SUMMARY.md:72`). It used the committed lock with scripts off and changed no package file, so no risk reached the repository. Accepted by the owner as no risk (14 D-164, 2026-12-07); the stop rule stays.
- Expiry dates: the D-126 and D-158 audit exceptions end 2026-12-28 (renewed by D-175), and the cross-spawn waiver in `.npmrc` ages out 2026-12-13.
- The full CI gate on 3f0fa5e9 passed (run 47816725481), which covers the license gate and the 7ss worker and visitor-stats tests.

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-05 for the executed scope. Delta re-audit 2026-12-07: 14-43 and the three quick tasks closed. Re-audit the 9 carried rows after 14-27, 14-28 and 14-29.
