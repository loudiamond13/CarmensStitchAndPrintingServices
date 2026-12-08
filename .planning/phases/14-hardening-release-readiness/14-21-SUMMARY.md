---
phase: 14-hardening-release-readiness
plan: 21
subsystem: deploy, security, docs
tags: [deploy, zap-gate, certificate-pin, checkServerIdentity, service-worker, kill-switch, release-gates, sec-05]
created: "2026-11-28T21:20:00-06:00"
updated: "2026-11-28T21:20:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-12: zap.yml; 14-13: pwa-config.ts and the staff worker; 14-19: the signed-in ZAP steps; 14-20: live-audit.yml"
provides:
  - "web/scripts/deploy.mjs: findZapRun (a deploy needs a green zap.yml run for the exact sha, 14 D-38), pinnedTlsOptions and an exported connectTls (validation on, pin in checkServerIdentity, 14 D-39), certificateFailure (plain messages)"
  - "web/scripts/pwa-config.ts: pwaOptions(mode, outDir, env) reads CSPS_PWA_SELF_DESTROY=true and sets selfDestroying"
  - "docs/operations/deploy.md: ZAP scan before deploy, live audit after the smoke test, older releases, the worker kill switch, the new certificate paragraphs"
  - "docs/web/release-gates.md: rows for the CI ZAP scan, the live audit and CodeQL"
  - "docs/operations/ci.md: the signed-in ZAP steps, zap-ci-signed-in-report and the live-audit.yml workflow"
affects: [14-22, 14-27, 14-29]
actuals:
  tokens: 13800
  tasks: 3
  commits: 2
plan_head_before: 1f470d2c915002b18d1a63115f9dd74a45087678
plan_head_after: 1de5e98613f1d3d526ccabdde5f82da2fde15ffc
tech-stack:
  added: []
  patterns:
    - "A gate lookup that mirrors the CI package lookup: gh run list with --commit, then an exact headSha match"
    - "tls.connect with validation on and a custom checkServerIdentity that runs the standard host-name check first, then the pin"
    - "A build flag read from an injected environment at call time, so a test can pass it"
key-files:
  created: []
  modified:
    - web/scripts/deploy.mjs
    - web/scripts/deploy.test.ts
    - web/scripts/pwa-config.ts
    - web/scripts/pwa-config.test.ts
    - docs/operations/deploy.md
    - docs/operations/ci.md
    - docs/web/release-gates.md
key-decisions:
  - "No new owner ruling. D-38, D-39, D-89 and D-90 were applied as written. Next free ruling number is still D-103."
requirements-completed: []
status: complete
---

# Phase 14 Plan 21: A deploy needs a passing ZAP scan for its exact commit, and the certificate check keeps validation on

**`deploy.mjs` now refuses a commit with no green `zap.yml` run for that exact sha (real run and dry run), and its certificate check keeps normal validation on and keeps the SHA-256 pin inside `checkServerIdentity`. The staff worker has a one-build kill switch, and the release order (ZAP scan, deploy, smoke test, live audit) is written down.**

## Performance

- **Tasks:** 3 of 3
- **Files:** 0 new, 7 modified

## Accomplishments

- **ZAP gate (14 D-38).** `findZapRun(sha, { run })` runs `gh run list --workflow zap.yml --commit <sha> --status success --json databaseId,headSha` with no branch filter (a release tag run counts for an older release, D-90) and needs an exact `headSha` match. `run()` calls it for the `deploy` action right after the plan-only listing and before the msdeploy check, the certificate pin and `findPackage`, so a refused commit never reaches the host. A dry run refuses the same way and exits 1. `online` and `hostprobe` never call it. The refusal reads: `No successful ZAP scan (zap.yml) for <sha7>. On GitHub, open Actions, ZAP, Run workflow on main for this commit, wait for it to pass, then deploy again. Nothing was deployed.` A failed `gh` call says `gh could not list the ZAP runs for <sha7>. Nothing was deployed.`
- **Certificate check (14 D-39, CWE-295).** `pinnedTlsOptions(host, pin)` returns `rejectUnauthorized: true` and a `checkServerIdentity` that first calls `tls.checkServerIdentity` (host name against the certificate) and then compares the normalized `fingerprint256` with the pin. A different fingerprint, or an empty pin, gives an error with code `CSPS_PIN_MISMATCH`. `connectTls(host, port, expected, connect)` is now exported with an injectable `connect`, and `certificatePinOk` passes the pin as a third argument (its contract is the same). The one place that set `rejectUnauthorized: false` (the CodeQL high alert) is gone, with no dismissal.
- **Plain refusals (14 D-89).** `certificateFailure` maps a handshake error to one of three messages: pin mismatch (`... does not match WEBDEPLOY_CERT_SHA256. Nothing was deployed. If the host renewed ...`), untrusted certificate (`The certificate of <host> on port 8172 is not trusted (<reason>). With WEBDEPLOY_CERT_SHA256 set it must also pass normal checks. Nothing was deployed.`, for the OpenSSL chain codes and `ERR_TLS_CERT_ALTNAME_INVALID`), and anything else (`Could not read the certificate of ...`, as before).
- **Kill switch.** `pwaOptions('production', outDir, env = process.env)` sets `selfDestroying: env.CSPS_PWA_SELF_DESTROY === 'true'`, read when called. Only the exact word `true` turns it on.
- **Docs.** deploy.md: "Before you deploy: the ZAP scan", "After the smoke test: the live audit" (with the D-44 re-run from the owner's PC), "Redeploying an older release" (D-90), "Turning the staff app's offline helper off", the dry-run line, and the certificate paragraphs rewritten for D-39 and D-89. release-gates.md: three new rows plus a step 7 in the order list. ci.md: the signed-in ZAP steps and `zap-ci-signed-in-report` (left by 14-19), and the `live-audit.yml` workflow table, section and step table (left by 14-20).

## Task Commits

| Task | Name | Commit |
|---|---|---|
| 1 and 2 | ZAP gate and the validated certificate pin (one commit, see Deviations 1) | bf694b0a |
| 3 | kill switch option and the docs | 1de5e986 |

`git rev-list --count 1f470d2c..HEAD` gave 2 before this SUMMARY commit.

## Verification (quoted)

- RED, Task 1: `npm --prefix web run test -- --run scripts/deploy.test.ts`: 16 failed, 89 passed (105). GREEN: 105 passed.
- RED, Task 2: 14 failed, 106 passed (120). GREEN: 122 passed (122), after a source-scan test for the prohibition was added.
- RED, Task 3: `scripts/pwa-config.test.ts`: 9 failed, 16 passed (25). GREEN: 25 passed.
- `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0, no output. `npm --prefix web run format:check`: all files use Prettier style. `tsc -p tsconfig.node.json` and the whole `npm --prefix web run typecheck`: exit 0.
- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*DeployWorkflowTests"`: total 10, failed 0. All `*WorkflowTests` classes: total 131, failed 0.
- Acceptance greps: `findZapRun` in deploy.mjs 2 (baseline 0); `checkServerIdentity` 4 (baseline 0); `rejectUnauthorized` 2 lines, both `true` (baseline 1, was `false`); `zap.yml` in deploy.md 3; `live-audit.yml` in release-gates.md 1; `CSPS_PWA_SELF_DESTROY` in deploy.md 1.
- The kill switch on a real build: `CSPS_PWA_SELF_DESTROY=true npx vite build --mode e2e` (set on that one process) wrote a 608-byte `sw.js` that unregisters itself, deletes every cache and reloads the open pages, with no `precacheAndRoute`. A normal e2e build was then rebuilt, and its `sw.js` has `precacheAndRoute` again. Both builds went to the git-ignored `web/.e2e-dist`.
- gitleaks (`gitleaks git --staged --no-banner --redact`) on both commits: no leaks. Tests use `deploy.example.test`, `host.example` and `example.invalid`. The docs name no host, address or account.

## Decisions Made

- `findZapRun` runs before the certificate pin check, not after it. Refusing an unscanned commit before any connection to the host is the safer order, and the plan text says "right after the sha check".
- `-allowUntrusted` is unchanged: the deploy still passes it to msdeploy once the pin check passes. D-39 and D-89 ask for validation on the Node connection, not a change to msdeploy, so the old caveat (later connections are not pinned) stays, and deploy.md says so in the rewritten paragraph.

## Deviations from Plan

**1. [Process] Tasks 1 and 2 are one commit.** Both change the same two files (`deploy.mjs`, `deploy.test.ts`) in the same functions (`run`, the shared fake), and splitting the hunks needs interactive staging, which is not available. They were developed one after the other, each with its own RED run, and committed together as bf694b0a.

**2. [Rule 3] Existing deploy tests changed.** The fake `gh` in `deploy.test.ts` now labels a `zap.yml` list as `gh run list zap` and answers it with a green run for the test sha by default, so the older label lists gain one entry at the front. The "msdeploy missing" and "pin mismatch" cases now expect that one ZAP lookup instead of no calls at all. No assertion was loosened.

**3. [Design] `connectTls` is exported and takes the pin.** The plan called it private with two arguments. The pin has to reach `checkServerIdentity`, and the fake needs a way in, so it is `connectTls(host, port, expected, connect = tls.connect)`. `certificatePinOk` keeps its contract.

**4. [Docs, as the dispatch allowed] `docs/operations/ci.md` edited.** It is not in the plan's file list. The dispatch asked for the 14-19 signed-in steps and the 14-20 live audit there. The edits are the signed-in paragraph and step rows, a "live-audit.yml" table row, section and step table, and a link from the ZAP section to deploy.md. Only its `Updated` value changed.

**5. [Plan text vs harness] Attribution and gitleaks.** The plan says `Claude Opus 5.5` and `gitleaks protect --staged`. Commits carry the line the harness gives (`Claude Sonnet 5.5`), and the installed command is `gitleaks git --staged --no-banner --redact`.

## For the owner (open items)

1. **The kill switch cannot be shipped through the Deploy workflow today.** The Deploy workflow deploys the package CI built, and CI does not set `CSPS_PWA_SELF_DESTROY`. deploy.md says this plainly. The flag is proven on a local build only. Recommendation: if you want an emergency route, ask for one small change to the CI package build step (read the variable from a repository variable); it then goes through CI, the ZAP scan and the deploy like any change. Not built here, because `ci.yml` is outside this plan and the change is yours to approve.
2. **The first dry run decides D-89.** If the host certificate is not one Node trusts, the dry run now stops with `is not trusted (<reason>)`. That is the accepted behavior, and the reason goes to you.
3. **`-allowUntrusted` is still passed to msdeploy after the pin passes.** Unchanged and written in deploy.md. A change would need host facts not yet verified.

## Not proven here: only a real run confirms these

No deploy, no host connection and no GitHub call were made from this PC (rules). The behavior is proven by node tests with a fake `gh`, fake spawn and fake TLS.

- That `gh run list --workflow zap.yml --commit <sha> --status success` returns runs for a `workflow_dispatch` run on `main` and for a run on a release tag, and that `headSha` equals the commit. Plan 14-27's first live run shows it.
- That a real TLS handshake with validation on reaches `checkServerIdentity` and the pin on the real host (the injected-connect tests do not do a handshake).

## Known Stubs

None.

## Threat Flags

None beyond the plan's threat model. T-14-39 (certificate check, mitigated by the validated pin plus tests for a wrong fingerprint, a wrong host name and an untrusted chain), T-14-40 (unscanned commit, mitigated by `findZapRun`) and T-14-41 (stuck worker, mitigated by the documented self-destroying build) are covered.

## Self-Check: PASSED

All seven modified files exist, and both plan commits (bf694b0a, 1de5e986) are on branch `gsd/phase-14-hardening-release-readiness`.
