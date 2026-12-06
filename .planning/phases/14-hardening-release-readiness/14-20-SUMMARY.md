---
phase: 14-hardening-release-readiness
plan: 20
subsystem: ci, security, performance
tags: [live-audit, zap, passive-scan, lighthouse, github-actions, sec-05, perf-07]
created: "2026-11-28T11:30:00-06:00"
updated: "2026-11-28T11:30:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-12: zap.yml, the ZAP image by digest (14 D-45), rules.tsv, zap-triage.mjs, the pinned gitleaks step"
provides:
  - ".github/workflows/live-audit.yml: the owner-started live audit (workflow_dispatch, main only, token rights none, contents: read on the job)"
  - ".github/zap/live-plan.yaml: passive, signed-out, GET-only plan with the address taken from SITE_ORIGIN"
  - "web/scripts/live-checks.mjs: runLiveChecks, runCli, parseOrigin, originFromArgs (404 on /openapi/v1.json and /scalar, one X-Frame-Options DENY, strict CSP)"
  - "web/scripts/lighthouse-live.mjs: LIVE_PAGES, runLiveLighthouse (seven pages, no host start, same limits as the CI gate)"
  - "web/scripts/lighthouse.mjs: now exports lighthouseArgs, runLighthousePage and playwrightChromium (CI behavior unchanged)"
  - "tests/Csps.ArchitectureTests/LiveAuditWorkflowTests.cs: 16 tests that pin the workflow, the plan and the two scripts"
affects: [14-21, 14-27, 14-29]
actuals:
  tokens: 22900
  tasks: 2
  commits: 2
plan_head_before: 85dcbda134bfb6018a5c51f2334e46ab4c89ba1d
plan_head_after: 8203c044b1216f9b74777474b7f8cf4043cb3dc2
tech-stack:
  added: []
  patterns:
    - "A plan file that reads the target address from an environment variable (${SITE_ORIGIN}), so no host name is in the repository"
    - "One audit step never hides another: later steps run on !cancelled(), and the job still fails"
    - "A script's one-page runner shared by the CI run and the live run through injected process IO"
key-files:
  created:
    - .github/workflows/live-audit.yml
    - .github/zap/live-plan.yaml
    - tests/Csps.ArchitectureTests/LiveAuditWorkflowTests.cs
    - web/scripts/live-checks.mjs
    - web/scripts/live-checks.test.ts
    - web/scripts/lighthouse-live.mjs
    - web/scripts/lighthouse-live.test.ts
  modified:
    - web/scripts/lighthouse.mjs
key-decisions:
  - "Image used exactly as 14 D-45 (tag and digest); user agent exactly as 14 D-06"
  - "No package, no image pull and no network call was made on this PC; nothing was run against the live site"
requirements-completed: []
status: complete
---

# Phase 14 Plan 20: The owner can run one live audit after each release deploy

**`live-audit.yml` is a button the owner presses on main: it checks the live site hides its API docs and sends the right headers, scans it with a passive signed-out ZAP run, and scores all seven public pages with Lighthouse on mobile.**

## Performance

- **Duration:** about 20 min
- **Started:** 2026-11-28T11:08:00-06:00
- **Completed:** 2026-11-28T11:28:00-06:00
- **Tasks:** 2 of 2
- **Files modified:** 8 (7 new)

## Accomplishments

- **The workflow** (`live-audit`, `ubuntu-24.04`, 40 minutes, `if: github.ref == 'refs/heads/main'`): triggers are `workflow_dispatch` only. Top-level `permissions: {}`, job `contents: read`, no environment, no secret. The address is the `SITE_ORIGIN` repository variable, read once as a job env entry and passed to every script through env only. Steps in order: checkout, setup node, `npm ci --prefix web --ignore-scripts`, Playwright Chromium, live checks, Lighthouse, ZAP scan, triage, collect reports, report secret scan (pinned gitleaks 8.30.1, same tarball and SHA-256 as Hygiene), upload `live-audit-report` for 7 days (only if the secret scan passed). The Lighthouse, ZAP, triage, collect and secret-scan steps run after an earlier failure too, so one press shows every result and the job still fails.
- **The live plan** has no active scan, no OpenAPI import and no sign-in. Spider: one thread, 1 minute, depth 3, forms off, the exact scanner user agent, and a statistics test that fails the scan when fewer than 5 URLs are found. A GET list asks for the seven public pages, `/robots.txt` and `/sitemap.xml` (no `/api` path). Every address starts with `${SITE_ORIGIN}`; no literal host appears. The report goes to `/zap/wrk/live` (JSON for triage, Markdown for people).
- **Live checks** (14 D-23): `GET /openapi/v1.json` and `GET /scalar` must answer 404 (a redirect is a failure, redirects are not followed); `GET /` must answer 200 with exactly one `X-Frame-Options` value `DENY` and a strict CSP (`default-src 'self'`, `frame-ancestors 'none'`, no `unsafe-inline`, no `unsafe-eval`, no wildcard script source, one policy only). The script prints fixed sentences and never the address or a network error text. Requests carry the scanner user agent, so the bot filter keeps them out of Visitor Stats.
- **Lighthouse on the live site**: `LIVE_PAGES` is `/`, `/products`, `/gallery`, `/contact`, `/privacy`, `/terms`, `/accessibility`. It uses `assertGateReport`, the same rule as the CI gate (every category 0.95 or more, CLS < 0.05, TBT < 200 ms, LCP printed and report-only per 11 D-29). It starts no host, keeps the certificate check on, pauses 15 s between pages, re-runs a failed page twice, and carries on to the next page so one press shows every score. Reports go to `artifacts/lighthouse-live/` and are copied next to the ZAP report so one secret scan and one upload cover both. The failure line says a score under 0.95 is re-run on the owner's PC before it counts (14 D-44).
- **`lighthouse.mjs` refactor** without a behavior change: `lighthouseArgs` (the command line) and `runLighthousePage` (one page, injected process IO) are exported and the CI `planSteps` and `runStep` use them. All 20 existing tests in `lighthouse.test.ts` pass unchanged.

## Task Commits

| Task | Name | Commit |
|---|---|---|
| 1 (tracer) | workflow, live plan, live checks, workflow tests | f588df23 |
| 2 | Lighthouse on the seven pages, shared runner, Lighthouse and collect steps | 8203c044 |

Each task wrote its tests first (RED), then the code (GREEN); the two commits hold both, as the work was one change per task.

## Verification (quoted)

- RED, task 1: `scripts/live-checks.test.ts` failed to load (module missing); the live workflow tests had no files to read.
- GREEN, task 1: `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LiveAuditWorkflowTests" --filter-class "*CiWorkflowTests" --filter-class "*ZapWorkflowTests"`: total 71, failed 0. `scripts/live-checks.test.ts`: 30 passed. Whole architecture project: total 435, failed 0.
- Mutation check: changing `maxDepth: 3` to 4 in the plan made `TheLivePlanIsPassiveSignedOutGetOnlyAndGentle` fail; it was put back.
- Tracer gate: the task 1 verify commands were re-run end to end after the change and pass. Tracer verified end-to-end, expanding.
- RED, task 2: after the workflow tests named the new steps, `*LiveAuditWorkflowTests` gave total 16, failed 3.
- GREEN, task 2: `*LiveAuditWorkflowTests`, `*CiWorkflowTests`, `*ZapWorkflowTests` together: total 72, failed 0. Whole architecture project: total 436, failed 0. `npm --prefix web run test -- --run scripts/lighthouse-live.test.ts scripts/lighthouse.test.ts scripts/lighthouse-assert.test.ts scripts/live-checks.test.ts`: 4 files, 130 passed. All of `scripts/`: 40 files, 1521 passed.
- `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0, no warnings. `tsc -p tsconfig.node.json`: exit 0. `prettier --check` on the five web files: clean. `dotnet format whitespace tests/Csps.ArchitectureTests --verify-no-changes`: no output, exit 0.
- Shape checks: both new YAML files parse (js-yaml); the plan holds the six expected jobs and the `${SITE_ORIGIN}` context; all 8 `run:` blocks pass `bash -n`. gitleaks on both staged changes: no leaks. No em or en dash in any new file.

## Decisions Made

- No new ruling was needed. 14 D-45 (image), D-06 (user agent), D-01 (2), D-04, D-05, D-23, D-44 are used as ruled. Next free ruling number is still D-102.
- A page that fails in the live Lighthouse run does not stop the run (the CI run does). The owner has one press per deploy, so every page should report.
- No conflict with R-06 (14 D-54, `/gallery` Lighthouse on seeded `CSPS_E2E` for the gate host) or R-33 (14 D-81, LCP/CLS follow-up before the live audit). The live run scores the live `/gallery` as it is, and LCP stays report-only until those gap builds change it.

## Deviations from Plan

**1. [Plan text vs harness] Commit attribution.** The plan says `Co-Authored-By: Claude Opus 5.5`. Commits carry the line my harness gives (`Claude Sonnet 5.5`), as the rules file says.

**2. [Plan text vs tool] `gitleaks protect --staged`.** The installed gitleaks uses `gitleaks git --staged --no-banner --redact` (the rules file command). That is what ran; the pre-commit hook also runs it.

**3. [Design] CHROME_PATH is not set in the workflow step.** The plan said to set it for that step. `lighthouse-live.mjs` instead uses `CHROME_PATH` if set, otherwise the pinned Playwright Chromium (the same lookup as `lighthouse.mjs`), and sets it on the Lighthouse child only. This avoids a `${{ }}` expression or a node one-liner in the workflow. A workflow test checks the step sets no `env:`.

**4. [Design] Two extra steps** named `playwright chromium` and `collect reports`. The second copies the Lighthouse reports into the ZAP work folder so one gitleaks scan and one upload cover both. The upload name `live-audit-report` is as planned.

**5. [Design] ZAP runs on the default Docker network**, not `--network host` as in CI: it reaches the live site over the internet, and a test forbids `--network host`. The step also refuses an address that does not start with `https:` before the scanner starts.

**6. [Not done, by file list] Docs.** `docs/operations/ci.md`, `docs/web/release-gates.md` and `deploy.md` do not mention the live audit yet. The plan's file list excludes them and 14-21 writes the deploy.md timing. See the review items.

## Not proven here: the first real run is the owner's (plan 14-27)

Nothing was run against the live site, and no Docker or image pull was done on this PC (rules). The shape is proven by the tests. Things only a real run can confirm, so expect a fix or two:

- that ZAP 2.17.0's Automation Framework replaces `${SITE_ORIGIN}` in the plan from the container environment, and that the report job creates or writes `/zap/wrk/live` (the workflow pre-creates it with mode 777);
- the log line `Job spider found N URLs` (the triage reads it) and that the live spider finds at least 5 URLs with one thread and one minute;
- that the live site answers 200 for all nine GET requests, and what the first live passive alerts are: `rules.tsv` has only its header row, so every alert needs a row before the job is green (14 D-03; plan 14-27 records them);
- that `/openapi/v1.json` and `/scalar` answer 404 (not the SPA page) and that IIS sends one `X-Frame-Options: DENY` on the live host (plan 14-03);
- Lighthouse from a GitHub runner can score a page lower than the owner's PC; a score under 0.95 is re-run on the owner's PC before it counts (14 D-44);
- actionlint and zizmor, which are not installed on this PC.

## Items for the review pack (plan 14-10 style, with the recommendation)

- **Run log and artifact show the live address.** `vars.SITE_ORIGIN` is not masked in logs, the triage prints its target, and the ZAP and Lighthouse reports name the site. The site is public, no file in git holds it, and the artifact is kept 7 days. Recommendation: accept. If the owner wants it hidden, an `::add-mask::` line and a private artifact would be a small follow-up.
- **Docs for the new workflow** (`docs/operations/ci.md` table and a short "Live audit" section, `docs/web/release-gates.md` Lighthouse live gate, `deploy.md` timing "right after the deploy's smoke test"): recommend 14-21 adds all three.
- **First-run alerts on live**: the owner presses Run once after the next deploy and plan 14-27 writes a `rules.tsv` row per alert.

## Known Stubs

None.

## Threat Flags

None beyond the plan's threat model (T-14-36 to T-14-38 mitigated by the tests above: GET only, passive, one thread, signed out, main only, gitleaks before upload, 7-day retention, no host name in the repository).

## Self-Check: PASSED

All eight files named in `key-files` exist, and both commits (f588df23, 8203c044) are on the branch `gsd/phase-14-hardening-release-readiness`.
