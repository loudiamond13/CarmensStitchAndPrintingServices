---
phase: 14-hardening-release-readiness
plan: 12
subsystem: ci, security
tags: [zap, owasp-zap, github-actions, passive-scan, triage, sec-05]
created: "2026-11-28T08:05:00-06:00"
updated: "2026-11-28T08:05:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-01: the owner's yes for the ZAP 2.17.0 image by digest (14 D-45) and the scanner user agent (14 D-06)"
provides:
  - ".github/workflows/zap.yml: a passive, signed-out ZAP scan of a Production-mode Release build on CI's own SQL container (database CSPS_Zap)"
  - ".github/zap/ci-plan.yaml: spider with forms off, GET list of the 11 seed pages and files, passive scan, JSON and Markdown report, exact scanner user agent on every request"
  - "web/scripts/zap-triage.mjs: parseRules, triage, spiderUrlCount, runCli (14 D-03 outcomes, fail-closed on an empty or missing report)"
  - ".github/zap/rules.tsv: header row only"
  - "weekly.yml job `zap` (weekly zap scan) that calls zap.yml with contents: read"
  - "R-43 (14 D-91): zap.yml also runs on a pull request that changes the ZAP files, so the first scan happens before the merge"
  - "docs/operations/ci.md: a ZAP scan section, a zap.yml workflow section and table rows"
affects: [14-19, 14-21, 14-27, 14-29]
actuals:
  tokens: 19000
  tasks: 2
  commits: 5
plan_head_before: 0fe0097bded30c8f43a7661c0a1fa476e13d82cd
plan_head_after: 3e67ebe2cc7c801014e43a99b788cb74b3db4e01
tech-stack:
  added: []
  patterns:
    - "Throwaway secrets made in the job with openssl, masked on the next line, passed on through the job environment and mapped to config names on the host step only; a test checks the order"
    - "A report triage script with pure functions plus an injected-IO CLI, node built-ins only"
key-files:
  created:
    - .github/workflows/zap.yml
    - .github/zap/ci-plan.yaml
    - .github/zap/rules.tsv
    - web/scripts/zap-triage.mjs
    - web/scripts/zap-triage.test.ts
    - tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
  modified:
    - .github/workflows/weekly.yml
    - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
    - docs/operations/ci.md
    - docs/development.md
    - .planning/phases/14-hardening-release-readiness/14-REVIEW-PACK.md
key-decisions:
  - "14 D-45 used as ruled: ghcr.io/zaproxy/zaproxy:2.17.0@sha256:9624669d... (tag and digest, exactly as the owner approved it)"
  - "14 D-91 (R-43) built as ruled: a pull_request trigger with a paths filter (zap.yml, .github/zap/**, web/scripts/zap-triage.mjs), still contents: read only"
  - "No package, no image pull and no network call was made on this PC; the image runs only on GitHub runners"
requirements-completed: []
status: complete
---

# Phase 14 Plan 12: CI runs a passive ZAP scan of a Production build, weekly, by hand and on a pull request that changes the ZAP files

**`zap.yml` builds the Release app, starts it in Production mode on a throwaway database with throwaway keys, scans it signed out with the owner-approved ZAP image, and fails unless every alert has an outcome in `rules.tsv`.**

## Performance

- **Duration:** about 30 min
- **Started:** 2026-11-28T07:36:00-06:00
- **Completed:** 2026-11-28T08:05:00-06:00
- **Tasks:** 2 of 2
- **Files modified:** 11 (6 new)

## Accomplishments

- **The workflow** (`zap-ci`, `ubuntu-24.04`, 45 minutes, `contents: read` only): checkout, SDK, Node, a loopback SQL container, throwaway secrets, web build, `dotnet ef database update` into `CSPS_Zap`, `dotnet publish -c Release`, the host on `https://localhost:7028` (Production on that one step only), the ZAP scan, triage, a pinned-gitleaks scan of the report folder, an upload kept 7 days (only if the secret scan passed), and a last step that stops only the process this job started.
- **The plan** is passive: the spider has forms off (`processForm: false`, `postForm: false`), two threads and a 2 minute limit, and a statistics test that fails the run if it finds fewer than 5 URLs. A GET list asks for `/`, `/products`, `/gallery`, `/contact`, `/privacy`, `/terms`, `/accessibility`, `/admin/login`, `/robots.txt`, `/sitemap.xml` and `/health`, each expecting 200. Every request carries the exact user agent `Mozilla/5.0 (compatible; OWASP-ZAP/2.17.0; CSPS security scan)`. There is no active scan job and a test makes sure none can be added.
- **Triage** (14 D-03): a High or Medium alert passes only as `accepted` with a `14 D-nn` ruling named in the reason. A fixed rule that still fires fails. A Low or Info alert needs a row with any valid outcome. A missing, unreadable or empty report, a report with no site entry for the target, or too few spider URLs fails, so a skipped scan is never clean. A duplicate rule id, an unknown outcome or an empty reason in `rules.tsv` fails the job. The output is sorted by risk then rule id, so equal alerts print equal text.
- **The weekly run** has a second job, `weekly zap scan`, that calls `zap.yml` with `contents: read`.
- **R-43 (14 D-91)**: `zap.yml` also runs on a pull request to `main` that changes `zap.yml`, `.github/zap/**` or `web/scripts/zap-triage.mjs`. The triggers test pins exactly that, still with `contents: read` and no other permission. In `14-REVIEW-PACK.md` "Builds chosen" the R-43 line now says `Plan: 14-12` (that word and the updated timestamp are the only changes).
- **Docs**: `docs/operations/ci.md` explains what the scan does, when it runs, how to read a run and how a new alert gets a row, and lists `zap.yml` step by step. `docs/development.md` lists the new triggers.

## Task Commits

| Task | Name | Commit |
|---|---|---|
| 1 RED | ZapWorkflowTests for the workflow shape | 5a10f773 |
| 1 GREEN | zap.yml and ci-plan.yaml | cf1be313 |
| 2 RED | zap-triage tests, weekly job, step order and rules file tests | 4403c6c2 |
| 2 GREEN | zap-triage.mjs, rules.tsv, triage step, weekly job, ci.md | a6dc35a3 |
| R-43 | review pack: R-43 names plan 14-12 | 3e67ebe2 |

## Verification (quoted)

- RED, task 1: `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*ZapWorkflowTests"` gave total 13, failed 13.
- GREEN, task 1: `ZapWorkflowTests`, `CiWorkflowTests`, `HygieneWorkflowTests`, `SecurityWorkflowTests`, `MaintenanceWorkflowTests` together: total 93, failed 0.
- RED, task 2: the Zap and Ci workflow tests gave total 55, failed 5. The triage test file failed to load (module missing).
- GREEN, task 2: the whole architecture project `dotnet test --project tests/Csps.ArchitectureTests`: total 419, failed 0, no warnings. `npm --prefix web run test -- --run scripts/zap-triage.test.ts`: 48 passed. `npm --prefix web run typecheck`: exit 0. `npm --prefix web run lint`: exit 0, no warnings. `prettier --check` on the new web files: clean. `dotnet format --verify-no-changes` on the two changed C# files: clean.
- Tracer gate: the task 1 verify command was re-run end to end after the full change (as part of the 419) and passes. Tracer verified end-to-end, expanding.
- Shape checks done here: both new YAML files parse; each `run:` block passes `bash -n`; the "throwaway secrets" script was run locally against a scratch folder, made the five values and a Data Protection PFX that `openssl pkcs12 -info` reads (PBES2, AES-256), then the scratch folder was removed.

## Decisions Made

- The image is written exactly as 14 D-45 (`:2.17.0@sha256:...`). The plan's acceptance grep looked for `zaproxy@sha256:` without the tag; see Deviations.
- The report secret scan and the triage run even after a failed scan (`!cancelled()`), so the log shows what the report holds. The upload waits for the secret scan to succeed.
- The Data Protection PFX, the Kestrel PFX and the password variables reach the host step through `$GITHUB_ENV` with a `ZAP_CI_` prefix, and the host step maps them to the real setting names. Production is set on the host step only (a test checks the single occurrence).

## Deviations from Plan

**1. [Plan text vs ruling] Image string.** The plan's acceptance criterion greps `ghcr.io/zaproxy/zaproxy@sha256:`. The owner's ruling 14 D-45 (and the dispatch note "use the exact ZAP image from 14 D-45") is `ghcr.io/zaproxy/zaproxy:2.17.0@sha256:9624...`, with the tag. I used the ruling. The grep for the plan's exact text returns 0; `grep -c "ghcr.io/zaproxy/zaproxy:2.17.0@sha256:" .github/workflows/zap.yml` returns 1. **Commit:** cf1be313.

**2. [Rule 3 - Blocking] `CiWorkflowTests.WeeklyRunsAllEngines` said the weekly file has exactly one job.** The plan adds a second job, so the test now expects the ids `all-engines` and `zap` and still pins the first job as before. **Commit:** 4403c6c2.

**3. [Rule 2 - Missing] `docs/development.md` and the "no path filter" rule in `ci.md`.** `ci.md` said no workflow has a path filter, which D-91 makes untrue for `zap.yml`. I changed that sentence and listed the new triggers in `docs/development.md`. **Commit:** a6dc35a3.

**4. [Design] The triage CLI's last argument.** The plan says `<urlCount>`. It accepts a number, or the path of the ZAP log, from which `spiderUrlCount` reads `Job spider found N URLs`. The workflow passes the log, so the count is not typed in. A log with no such line makes the triage fail closed.

**5. [Design] Two report jobs** (traditional JSON for the triage, traditional Markdown for people), and a `concurrency` block so a newer push to a pull request cancels the older scan.

## Not proven here: the first real run is on the pull request

GitHub is the only place this runs: there is no Docker on this PC and I did not start a workflow. The shape is proven by the tests above. **The first real run is the pull request run (R-43, 14 D-91).** Plan 14-27 then records the outcome of every alert. Things only a real run can confirm, so expect a first-run fix or two:

- the spider job's log line `Job spider found N URLs` (the triage reads it; the plan's own statistics test is the second guard);
- the report file names `zap-report.json` and `zap-report.md` in `/zap/wrk`;
- that ZAP accepts the throwaway Kestrel certificate, that the `requestor` job exists in the 2.17.0 image, and that all 11 seed requests answer 200;
- that the background host process survives from the `start host` step to the `zap scan` step;
- actionlint and zizmor, which I cannot run here (no binary on this PC); the workflow follows `ci.yml`'s patterns.

## Known Stubs

None. `rules.tsv` holds only its header row on purpose (plan 14-27 fills it).

## Threat Flags

None beyond the plan's threat model. The workflow adds one outbound call: the pinned gitleaks download, with its SHA-256 checked, as in `ci.yml`.

## Self-Check: PASSED

All eight created or changed files named above exist, and the five commits (5a10f773, cf1be313, 4403c6c2, a6dc35a3, 3e67ebe2) are on the branch. Full `npm --prefix web run lint` (`eslint . --max-warnings 0`) exited 0 with no warnings.
