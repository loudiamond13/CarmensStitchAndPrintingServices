---
phase: 14-hardening-release-readiness
plan: 27
subsystem: release, security checklist
tags: [sec-05, release, zap, live-audit, lighthouse, d-01, d-24, d-38, d-39, d-44]
created: "2026-12-09T05:20:00-06:00"
updated: "2026-12-09T06:30:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-26 phase gate; pull request 36"
provides:
  - "The release evidence in docs/operations/security-checklist.md: D-38, live ZAP, live headers, OpenAPI 404 and D-24 rows Done"
  - "One row kept Pending with a reason: D-39 (the certificate pin secret is not set); the D-79 maintenance key row is Done (ruling D-167)"
affects: [14-28, 14-29]
key-files:
  created:
    - .planning/phases/14-hardening-release-readiness/14-27-SUMMARY.md
  modified:
    - docs/operations/security-checklist.md
    - docs/web/release-gates.md
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
---

# Plan 14-27 summary: the release evidence

*Created: 2026-12-09T05:20:00-06:00 · Updated: 2026-12-09T06:30:00-06:00*

Phase 14 is live. Every run of the release passed. The checklist now holds the evidence. It is still unsigned, and one row (the D-39 certificate pin) waits for the owner.

## Task 1: the pull request was clean

- Pull request 36 (commit 3f0fa5e9): CodeQL run 47816725565 had 0 open code-scanning alerts. GitHub secret scanning had 0 open alerts on 2026-12-07.
- ZAP run 47816725639 on the pull request passed. Signed out it raised 3 Info alerts (10015, 10027, 10109) and signed in 1 (10015), each with its row in `.github/zap/rules.tsv`.
- On its last head, 044767f1, every check passed, including CodeQL, the secret scan, the ZAP scan and the full gate.

## Task 2: the owner's release steps

| Step | Run | Result |
|---|---|---|
| Merge of pull request 36 | merge commit 0456d1ba | merged 2026-12-08 |
| ZAP on main (started by the owner) | 48116496278 | success, on 0456d1ba |
| Deploy dry run | 48117732666 | success. The certificate pin did not run: `WEBDEPLOY_CERT_SHA256` is not set. Web Deploy's own certificate check stayed on. |
| Release deploy | 48118004520 | success, on 0456d1ba. Smoke test 12 of 12. Release `deploy-20261208172521-0456d1b`. |
| Live audit | 48118584643 | success |
| Live log check (owner, FTP) | logs for 2026-12-08 and 2026-12-09 | no "No XML encryptor configured" warning. The Dec 8 file covers the deploy restart. No server error since the deploy. |

No new migration was in the release (none since the last release, 777a428), so no SQL script was applied.

## Task 3: the live audit

Live checks: `/openapi/v1.json` and `/scalar` answered 404. `GET /` sent exactly one X-Frame-Options DENY and the strict Content-Security-Policy.

Lighthouse, mobile, on the live site:

| Page | Accessibility | Best practices | SEO | Performance | LCP |
|---|---|---|---|---|---|
| / | 1 | 1 | 1 | 0.92 | 2669 ms |
| /products | 1 | 1 | 1 | 0.82 | 4296 ms |
| /gallery | 1 | 1 | 1 | 0.98 | 2081 ms |
| /contact | 1 | 1 | 1 | 0.98 | 1967 ms |
| /privacy | 1 | 1 | 1 | 0.98 | 2093 ms |
| /terms | 1 | 1 | 1 | 0.98 | 1939 ms |
| /accessibility | 1 | 1 | 1 | 0.96 | 2353 ms |

The /accessibility page also scored 1 for agentic browsing, with CLS 0 and TBT 0 ms. Performance and LCP are report only (14 D-133, D-29), so the audit passed. Two pages are under 0.95: `/` at 0.92 and `/products` at 0.82. The /products score is below the 0.92 to 0.95 range that D-133 accepted. The 14 D-44 re-run from the owner's PC (2026-12-09, 3 runs each) gave `/` 0.84 to 0.90 and `/products` 0.81 to 0.83, so the host is not the cause: the first product photo on /products is lazy-loaded, and the hero headline on / waits for the app and the font. Both are on the after-release follow-up list in `deferred-items.md` (14 D-154).

Live ZAP alerts, all already in `.github/zap/rules.tsv`, so no row was added:

| Alert | Level | Outcome |
|---|---|---|
| 10015 Re-examine Cache-control Directives | Info | accepted |
| 10027 Information Disclosure, Suspicious Comments | Info | false-alarm |
| 10109 Modern Web Application | Info | accepted |

3 alerts, 0 failing, 65 URLs found by the spider.

## Checklist rows

- Done: D-38 (deploy needs a ZAP pass), Live ZAP scan, live X-Frame-Options and CSP, OpenAPI and Scalar 404, D-24 (Data Protection keys encrypted).
- Pending, D-39 certificate pin: the `WEBDEPLOY_CERT_SHA256` secret is not set, so the fingerprint comparison has never run. The owner either sets it and runs a dry run, or rules on it (next ruling number D-167).
- Done, D-79 maintenance key: before this plan, the `maintenance` environment had no `MAINTENANCE_KEY` and no repository secret of that name existed, so the daily Maintenance run failed every day from 2026-11-27. On 2026-12-09 the owner added the secret. The first try failed because the name had two underscores (`MAINTENANCE__KEY`, the host's style). After the rename, Maintenance run 48292356556 passed and removed 1 photo from storage. The owner waived the main-only branch rule (14 D-167). Release-gates steps 1 to 3 are Done. The owner skipped the photo count (step 2), so the row turned Done on 2026-12-09.

## Found along the way

- The old release logged 7 errors on 2026-12-08 for `/` and `/robots.txt`. Each was an OperationCanceledException: the visitor hung up before the page finished. The new release logs a hang-up as its own event (`ClientClosedRequestMiddleware`), not as an error.

## Open for the owner

1. D-39: set the certificate pin secret, or give a ruling.
