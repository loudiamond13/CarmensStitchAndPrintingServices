---
phase: 14-hardening-release-readiness
plan: 19
subsystem: ci, security
tags: [zap, signed-in-scan, passive-scan, github-actions, bootstrap-manager, sec-05]
created: "2026-11-28T21:00:00-06:00"
updated: "2026-11-28T21:00:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-04: tools/Csps.CiMailbox (invite token and sign-in code from the CI outbox); 14-12: zap.yml, the ZAP image by digest (14 D-45), zap-triage, the pinned gitleaks step"
provides:
  - "web/scripts/zap-requests.mjs: getOperations, toRequestorJob, renderPlan, runCli (GET-only list from tools/openapi-gen/openapi.v1.json, 54 operations)"
  - "web/scripts/zap-signin.mjs: signIn, createMailbox, createPost, runCli (the real sign-in; prints only the access token)"
  - ".github/zap/ci-signed-in-plan.yaml: passive signed-in plan template, no spider, no active scan job"
  - ".github/workflows/zap.yml: eight new steps, signed-in scan after the signed-out upload and before stop host"
  - "BootstrapTargetGuard: CSPS_Zap allowed only on 127.0.0.1,<port> or localhost,<port> (14 D-102)"
  - "ZapWorkflowTests: 7 new tests for the signed-in steps"
affects: [14-21, 14-26, 14-27, 14-29]
actuals:
  tokens: 19000
  tasks: 2
  commits: 4
plan_head_before: 552dc6c2a6032485e55ef271fba2ae6c18b0e24a
plan_head_after: 9034437da7bd7d28c64a48692ca0111f00e4bbd3
tech-stack:
  added: []
  patterns:
    - "A secret handed to a container by name (-e NAME) from a file read on that one step, never written into the command line or the job environment"
    - "Node scripts with injected deps (post, mailbox) so the sign-in walk is unit-tested without a server"
key-files:
  created:
    - web/scripts/zap-requests.mjs
    - web/scripts/zap-requests.test.ts
    - web/scripts/zap-signin.mjs
    - web/scripts/zap-signin.test.ts
    - .github/zap/ci-signed-in-plan.yaml
  modified:
    - .github/workflows/zap.yml
    - tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
    - src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs
    - tests/Csps.Infrastructure.IntegrationTests/Seeding/BootstrapManagerTests.cs
    - docs/operations/bootstrap-manager.md
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
key-decisions:
  - "14 D-102 (owner, 2026-11-28): the bootstrap-manager guard allows CSPS_Zap only on a loopback server with an explicit port and still requires --confirm-database CSPS_Zap; LocalDB and every other name stay refused"
  - "No new package, no image pull; the image is 14 D-45 exactly and the user agent is 14 D-06 exactly"
requirements-completed: []
status: complete
---

# Phase 14 Plan 19: The CI scan also reads the staff API answers, signed in the real way

**The CI ZAP job now makes a test Manager on the empty CSPS_Zap database, signs in the way a person does (invite, password, sign-in, emailed code), and passively scans a GET-only list of 54 staff API requests with that token. Every secret is masked before use and never printed.**

## Performance

- **Tasks:** 2 of 2 (plus one owner-ruled guard change, see Deviations)
- **Files:** 6 new, 6 modified

## Accomplishments

- **GET-only request list** (`zap-requests.mjs`): `getOperations` keeps only `get` operations under `/api/v1/`, never `/api/testing`, and fills each path parameter with a fixed fake value (uuid `00000000-0000-4000-8000-000000000000`, integer `1`, string `test`). `node web/scripts/zap-requests.mjs --print-count` prints **54**. The requestor job has one request per operation, each with the scanner user agent, and `/api/v1/profile` expects a 200, so the plan fails when the token is not applied. The finished plan is written to `artifacts/zap-plan/ci-signed-in-plan.yaml` (git-ignored).
- **The real sign-in** (`zap-signin.mjs`): mailbox(invite), POST `invite/accept`, POST `sign-in`, mailbox(code), POST `two-factor/verify`, with the headers the web client sends (Origin, `Idempotency-Key`, `X-CSPS-CSRF`, the pending-login cookie). It returns only the access token. Every error names the step and the HTTP status, never a secret. TLS is checked against the job's own certificate; the origin must be `https://localhost:<port>`.
- **Workflow** (`zap.yml`), after the signed-out upload and before `stop host`: `build mailbox tool`, `bootstrap manager`, `sign in`, `signed-in plan`, `signed-in zap scan`, `signed-in triage` (`... https://localhost:7028 0 0`), `signed-in secret scan` (same pinned gitleaks 8.30.1 and SHA-256), `upload signed-in report` (`zap-ci-signed-in-report`, 7 days).
  - `bootstrap manager`: `zap-manager@example.test`, first name ZAP, last name Scanner, `--confirm-database CSPS_Zap`, `--public-base-url https://localhost:7028`. `CSPS_BOOTSTRAP_CONNECTION` is set on that step only.
  - `sign in`: makes the password with `openssl rand`, masks it on the next line, runs the script with `ZAP_MANAGER_PASSWORD` on that one command, masks the token at once and writes it to `$RUNNER_TEMP/zap-secrets/token` (folder 700, file 077 umask). `CSPS_CI_MAILBOX_CONNECTION` is set on that step only. Nothing is echoed and nothing goes to `$GITHUB_ENV`.
  - `signed-in zap scan`: reads the token file on that step only and hands `ZAP_AUTH_HEADER_VALUE` to the container by name, with `ZAP_AUTH_HEADER_SITE=localhost:7028`. Its report folder is `zap-wrk-signed-in`, apart from the token folder.
  - The throwaway-secrets step now keeps the public part of the Kestrel certificate (`ZAP_CI_KESTREL_CERT`), so the sign-in checks TLS. The private key and the PFX files are still removed. No `rejectUnauthorized: false` anywhere.
  - The job stays `contents: read`, uses no `secrets.` value and only job-made values, so a fork pull request (14 D-91) runs the same steps.
- **Guard change** (14 D-102): see Deviations.

## Task Commits

| Task | Name | Commit |
|---|---|---|
| 1 RED | tests plus stubs (39 failed, 5 passed) | 65183d6d |
| 1 GREEN | GET-only request list and the real sign-in walk | 85dcbda1 |
| (guard) | bootstrap-manager guard allows CSPS_Zap narrowly (14 D-102) | 75587bd3 |
| 2 | zap.yml signed-in steps and workflow tests | 9034437d |

Plan 14-20's commits (f588df23, 8203c044, 454fcf58) sit between these on the branch and are not counted. `git rev-list --count 552dc6c2..HEAD` gave 7 before this SUMMARY commit: 4 for this plan plus those 3.

## Verification (quoted)

- RED, guard: `dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*BootstrapManagerTests"`: total 79, failed 10.
- GREEN, guard: same command: total 79, failed 0, succeeded 79.
- RED, workflow: `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*ZapWorkflowTests"`: total 25, failed 7 (all seven new tests).
- GREEN, workflow: `*ZapWorkflowTests` plus `*CiWorkflowTests`: after one fix to an old rule (Deviations 2), the whole `tests/Csps.ArchitectureTests` project: total 443, failed 0, succeeded 443.
- `npm --prefix web run test -- --run scripts/zap-requests.test.ts scripts/zap-signin.test.ts scripts/zap-triage.test.ts`: 3 files, 93 tests passed.
- `node web/scripts/zap-requests.mjs --print-count`: **54**, exit 0.
- `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0, no warnings. `npm --prefix web run typecheck`: exit 0.
- Acceptance greps: `ZAP_AUTH_HEADER_SITE` in zap.yml: 1 line (baseline 0); `zap-signin.mjs`: 1 line (baseline 0); `openapi.v1.json` in zap-requests.mjs: at least 1.
- gitleaks (`gitleaks git --staged --no-banner --redact`) on both code commits: no leaks. The test addresses use `example.test`, and the only passwords in tests are clearly fake.

## Decisions Made

- **14 D-102 (owner, 2026-11-28).** The checkpoint found that the CI bootstrap step would be refused: the guard allowed only `CSPS_Dev`, `CSPS_E2E` and `CSPS_Test_<guid>` on a loopback server. The owner answered: **"Allow CSPS_Zap narrowly (Recommended)"**. Result: `BootstrapTargetGuard` accepts `CSPS_Zap` only on exactly `127.0.0.1,<port>` or `localhost,<port>` (port 1 to 65535) and still needs `--confirm-database CSPS_Zap`. LocalDB, a missing or bad port, `tcp:` or pipe forms, named instances, IPv6 and every other host are refused for that name. Every existing allowed and refused case is unchanged. No token-minting path was added. Written in `14-CONTEXT.md` ("Execution rulings"), next free number is **D-103**. `docs/operations/bootstrap-manager.md` has one new sentence.
- The signed-in plan has no spider (a signed-in spider would follow staff links and POST nothing, but it is not needed: the request list is complete from the snapshot), so triage gets `0 0`.
- The token reaches ZAP through a file read on one step, not through `$GITHUB_ENV`, so no other step sees it.

## Deviations from Plan

**1. [Owner ruling, Rule 4] One app code change.** The plan said "no app code changes" and told us to stop if the flow could not be walked without one. The guard blocked the flow, so the work stopped at a checkpoint and the owner ruled 14 D-102 (above). Test first: 10 of 79 cases failed, then the guard changed. It is a narrowing rule, not a new capability.

**2. [Rule 1/3] An old workflow test banned every `dotnet run`.** `TheHostIsAReleasePublishAndOnlyTheStartStepSaysProduction` was written to stop the host being started from a Debug build. The bootstrap step runs a tool with `dotnet run --project tools/... --configuration Release`. The rule now bans a Debug build as before and allows `dotnet run` only for a tool under `tools/` in Release (the host is still never started that way). Whole architecture project passes.

**3. [Design] Plan output folder.** The plan said the CLI writes into `artifacts/zap/`. That folder holds the published host (`artifacts/zap/site`), so the plan goes to `artifacts/zap-plan/` (git-ignored) and is mounted read only into the container. Triage reads `zap-wrk-signed-in`, and the token is in `zap-secrets`, so nothing secret sits in a scanned or uploaded folder.

**4. [Design] Two reports folders.** The template writes to `/zap/wrk`; the signed-in step mounts `zap-wrk-signed-in` there, so the signed-out and signed-in reports and logs are triaged, scanned and uploaded separately (`zap-ci-report`, `zap-ci-signed-in-report`).

**5. [Plan text vs harness] Commit attribution and gitleaks.** The plan says `Claude Opus 5.5` and `gitleaks protect --staged`. Commits carry the line the harness gives (`Claude Sonnet 5.5`), and the installed gitleaks command is `gitleaks git --staged --no-banner --redact`.

**6. [Not done, by file list] Docs.** `docs/operations/ci.md` does not yet name the signed-in steps or `zap-ci-signed-in-report`. The plan's file list excludes it. Plan 14-21 (docs for the workflows) should add them.

## Not proven here: only a real run confirms these

No Docker, no image pull and no workflow run were done on this PC (rules). The shape is proven by tests. Expect a fix or two on the first run (the PR run, 14 D-91):

- that `dotnet run --project tools/Csps.BootstrapManager --configuration Release` needs no setting beyond the connection, the Data Protection certificate and the public base URL (the tool validates Auth, App links and Data Protection options at start);
- that the running host's mail dispatcher (SMTP host `smtp.invalid`) leaves the invite and the code readable by the mailbox tool, and that the code is queued within the tool's ten tries three seconds apart;
- that the real sign-in answers match what the script expects: `invite/accept` (with `Idempotency-Key`), a pending-login cookie `__Secure-csps_2fa` over HTTPS, `X-CSPS-CSRF: 1`, and `session.accessToken` in the verify answer (read from the web client and controllers, not run);
- that the generated password passes the password rules (44 characters, a number, a hyphen) and is not refused by the breached-password check;
- that the Node HTTPS call accepts the Kestrel certificate by its `localhost` name (the certificate holds `DNS:localhost`) using only the public certificate;
- that ZAP 2.17.0's `-cmd -autorun` honors `ZAP_AUTH_HEADER_VALUE` and `ZAP_AUTH_HEADER_SITE` (RESEARCH Pattern 4), shown by the `/api/v1/profile` request expecting 200;
- that the 54 requests answer without an unexpected status, which first-run alerts appear, and the `rules.tsv` rows they need (plan 14-27 records them);
- that the report folder, `zap-report.json`, is created in `zap-wrk-signed-in` and the `chmod 777` is enough;
- actionlint and zizmor, which are not installed on this PC.

## Known Stubs

None.

## Threat Flags

None beyond the plan's threat model (T-14-33 to T-14-35 mitigated by the tests above: masked values, scripts print one value, header limited to localhost, GET-only passive list, real flow only, one narrow guard exception ruled by the owner).

## Self-Check: PASSED

All files in `key-files` exist and the four plan commits (65183d6d, 85dcbda1, 75587bd3, 9034437d) are on branch `gsd/phase-14-hardening-release-readiness`.
