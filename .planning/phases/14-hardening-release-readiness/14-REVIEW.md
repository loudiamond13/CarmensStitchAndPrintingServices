---
phase: 14-hardening-release-readiness
created: 2026-11-29T08:03:59-06:00
updated: 2026-11-29T08:03:59-06:00
reviewed: 2026-11-29T08:03:59-06:00
depth: standard
scope: wave 3 (plans 14-19, 14-20, 14-21, 14-22, 14-30), diff 552dc6c2..HEAD
files_reviewed: 64
files_reviewed_list:
  - .github/workflows/live-audit.yml
  - .github/workflows/zap.yml
  - .github/zap/ci-signed-in-plan.yaml
  - .github/zap/live-plan.yaml
  - docs/operations/bootstrap-manager.md
  - docs/operations/ci.md
  - docs/operations/deploy.md
  - docs/web/budgets.md
  - docs/web/e2e.md
  - docs/web/release-gates.md
  - src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs
  - tests/Csps.ArchitectureTests/LiveAuditWorkflowTests.cs
  - tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Seeding/BootstrapManagerTests.cs
  - web/e2e/fixtures.ts
  - web/e2e/pwa.spec.ts
  - web/eslint.config.mjs
  - web/playwright.config.ts
  - web/scripts/deploy.mjs
  - web/scripts/deploy.test.ts
  - web/scripts/lighthouse-live.mjs
  - web/scripts/lighthouse-live.test.ts
  - web/scripts/lighthouse.mjs
  - web/scripts/live-checks.mjs
  - web/scripts/live-checks.test.ts
  - web/scripts/pwa-build.test.ts
  - web/scripts/pwa-config.test.ts
  - web/scripts/pwa-config.ts
  - web/scripts/vite-budget-plugin.test.ts
  - web/scripts/vite-budget-plugin.ts
  - web/scripts/zap-requests.mjs
  - web/scripts/zap-requests.test.ts
  - web/scripts/zap-signin.mjs
  - web/scripts/zap-signin.test.ts
  - web/src/layouts/AdminLayout.test.tsx
  - web/src/layouts/AdminLayout.tsx
  - web/src/layouts/AuthLayout.test.tsx
  - web/src/layouts/AuthLayout.tsx
  - web/src/modules/admin/components/DeleteOrderDialog.test.tsx
  - web/src/modules/admin/components/DeleteOrderDialog.tsx
  - web/src/modules/admin/components/QuoteRequestsTable.tsx
  - web/src/modules/admin/hooks/useAdminHeadTags.test.ts
  - web/src/modules/admin/hooks/useAdminHeadTags.ts
  - web/src/modules/admin/hooks/useAppUpdate.test.ts
  - web/src/modules/admin/hooks/useAppUpdate.ts
  - web/src/modules/admin/pages/DeletedOrderPage.test.tsx
  - web/src/modules/admin/pages/DeletedOrderPage.tsx
  - web/src/modules/admin/pages/DeletedOrdersPage.test.tsx
  - web/src/modules/admin/pages/DeletedOrdersPage.tsx
  - web/src/modules/admin/pages/OrderFormPage.test.tsx
  - web/src/modules/admin/pages/OrderFormPage.tsx
  - web/src/modules/admin/pages/OrdersPage.test.tsx
  - web/src/modules/admin/pages/OrdersPage.tsx
  - web/src/modules/admin/pages/ProductLinePage.test.tsx
  - web/src/modules/admin/pages/ProductLinePage.tsx
  - web/src/modules/admin/pages/QuoteRequestPage.test.tsx
  - web/src/modules/admin/pages/QuoteRequestPage.tsx
  - web/src/modules/admin/pages/QuoteRequestsPage.test.tsx
  - web/src/test/lint-rules.node.test.ts
  - web/src/test/orders-boundaries.node.test.ts
  - web/src/test/pwaRegisterStub.ts
  - web/src/types/vite-env.d.ts
  - web/vite.config.ts
  - web/vitest.config.ts
findings:
  critical: 0
  warning: 3
  info: 8
  total: 11
status: issues_found
---

# Phase 14: Code Review Report (wave 3)

*Created: 2026-11-29T08:03:59-06:00 · Updated: 2026-11-29T08:03:59-06:00*

**Reviewed:** 2026-11-29
**Depth:** standard
**Files Reviewed:** 64
**Status:** issues_found

## Summary

Wave 3 added the signed-in CI ZAP scan (14-19), the live audit workflow (14-20), the ZAP deploy gate, the validated certificate pin and the worker kill switch (14-21), the staff worker registration and head tags (14-22), and the page fades on order and quote pages with a lint rule (14-30). The diff since 552dc6c2 was read, with the surrounding code. Nothing was run, because the orchestrator has a gate running.

The security-sensitive focus items hold up.

- **Secrets in CI logs and artifacts.** The password, token, invite value and keys are all made in the job and masked before use. The token goes only to a file under `$RUNNER_TEMP/zap-secrets`, which no upload reads. It reaches ZAP by name (`-e ZAP_AUTH_HEADER_VALUE`), never on the command line. The signed-in report folder is gitleaks-scanned (same pinned, hash-checked tarball) and uploaded only when that scan passed. The sign-in script prints only the access token, and every error names a step and a status.
- **Workflow injection.** No `${{ }}` sits in any `run:` block of `zap.yml` or `live-audit.yml`. The values appear only in `env:`, `with:` and `if:`. Both token blocks are `permissions: {}` with `contents: read` on the one job. No `secrets.` use, no `pull_request_target`. `live-audit.yml` runs only from `refs/heads/main`.
- **TLS (`deploy.mjs` `pinnedTlsOptions`).** `rejectUnauthorized: true` stays on. The custom `checkServerIdentity` runs the standard host-name check first and only then compares the pin. An IP host falls back correctly (Node uses `options.host` when `servername` is empty). The sign-in script checks TLS against the job's own public certificate and has no `rejectUnauthorized: false`. One residual risk is WR-02.
- **BootstrapTargetGuard (D-102).** The narrowing is correct. `CSPS_Zap` passes only for exactly `127.0.0.1,<port>` or `localhost,<port>` (port 1 to 65535). `tcp:`, pipes, named instances, IPv6, LocalDB and every remote host are refused, and the name still needs `--confirm-database`. As a side effect `CSPS_Zap` is now refused on remote servers, which the old code allowed (a remote server had no name rule). The 13 refusal cases in `BootstrapManagerTests` cover the forms.
- **Service worker.** The generated worker has one runtime route (navigations under `/admin`, `NetworkOnly`, shell as fallback), `navigateFallback: null`, scope `/admin`, and precaches only `assets/**`, `mark.svg` and `pwa/*.png` plus the one shell URL. A non-navigation request (including `/api/`) matches no route, so it goes to the network and is never stored. `pwa.spec.ts` proves it in a real Chromium: no `/api/` cache entry, the only HTML entry is `/admin/app-shell`, and an `/api` fetch fails offline.
- **Public chunks and worker code.** The register module is loaded by a dynamic import inside `useAppUpdate.ts`, called only from the two admin layouts. `pwa-build.test.ts` now reads the real module ids from `graph.e2e.json` and shows the ban fires on them. That closes wave 2 WR-02. The wave 2 WR-01 (navigate in an effect dependency) was fixed in `NewPasswordPage.tsx`, and none of the eight files switched in 14-30 lists `navigate` in a hook dependency.
- **Budget.** Nothing in wave 3 touches a public chunk (the vite alias is for development and parity only). Privacy is 149.92 of 150.00 KB, so 0.08 KB is free. D-100 still holds.
- **Project rules.** No em dash or en dash was added in `web`, `src`, `tests`, `.github` or `docs` (checked on the added lines). No inline SQL. No API call outside a module service was added to `web/src`.

Three warnings and eight info items follow. Items the owner already ruled on (D-100, D-101, D-104, D-105, D-106) are not reported.

## Warnings

### WR-01: the live audit hands the raw `SITE_ORIGIN` to ZAP and triage, but the scripts accept and normalize forms the raw value does not match

**File:** `.github/workflows/live-audit.yml:77-93`, `web/scripts/live-checks.mjs:31-40`, `.github/zap/live-plan.yaml:11-14, 40-99`
**Issue:** `parseOrigin` accepts any `https` URL whose path is `/` and returns `url.origin`. So `https://example.com/` (trailing slash), `https://EXAMPLE.com` and `https://example.com:443` all pass the first two steps (`live checks`, `lighthouse`). The `zap scan` step then passes the raw text to ZAP through `-e SITE_ORIGIN`, and the plan builds `${SITE_ORIGIN}/products`, which becomes `https://example.com//products`. Those requests expect a 200, so ZAP fails. The `triage` step compares the raw text with the report's site name (`https://example.com`), so it refuses with "no site entry". The owner sees two red steps with a confusing message after a clean pass of the first two. The only guard in the workflow is `case "$SITE_ORIGIN" in https:*)`, which also lets `https:evil` through to the scanner. The three tools disagree about what a valid address is.
**Fix:** Make one rule everywhere. Easiest: make `parseOrigin` refuse a value that is not already its own origin, so the first step stops with the existing message.

```js
// live-checks.mjs
const trimmed = (raw ?? '').trim();
// ... after building url:
return plain && url.username === '' && url.password === '' && url.origin === trimmed ? url.origin : null;
```

and in the workflow, replace the `case` with a strict shape check before the container starts:

```sh
if ! printf '%s' "$SITE_ORIGIN" | grep -Eq '^https://[A-Za-z0-9.-]+(:[0-9]{1,5})?$'; then
  echo "SITE_ORIGIN must be https://host with no path, so the scan did not start."
  exit 1
fi
```

Add a test in `live-checks.test.ts` for the trailing-slash and upper-case forms.

### WR-02: Web Deploy still gets `-allowUntrusted`, so the pin and the new validation only protect one separate connection, never the one that carries the deploy password

**File:** `web/scripts/deploy.mjs:929-942, 102-104, 122`, `docs/operations/deploy.md` ("What the certificate pin still does not do")
**Issue:** When `WEBDEPLOY_CERT_SHA256` is set, `certificatePinOk` opens its own TLS connection (now validated, good) and returns true. That true value becomes `allowUntrusted`, and every msdeploy command then gets `-allowUntrusted` and opens its own connections with no certificate check at all, sending `WEBDEPLOY_PASSWORD`. Someone on the network path can answer the pin probe with the real host and the msdeploy connections with their own certificate. Before D-39 this was a known gap because the pin was the only check. Now the probe itself requires a certificate that Node trusts for the host name. A certificate that passes that check is one Windows will normally trust too, so `-allowUntrusted` has lost its reason, yet it is still the default whenever the pin is set (which the docs recommend). The summary and deploy.md disclose it, and this review does not call the disclosure wrong. It is still the one place the CodeQL fix (CWE-295) does not reach, so the alert is closed by the code but the exposure remains.
**Fix:** After the probe passes, do not pass `-allowUntrusted` by default. Keep it only behind an explicit opt-in the owner sets, for example `WEBDEPLOY_ALLOW_UNTRUSTED=true`, for a host whose certificate Windows does not trust.

```js
const allowUntrusted = pinOk && env.WEBDEPLOY_ALLOW_UNTRUSTED?.trim() === 'true';
```

Update the unit test that expects `-allowUntrusted` after a passing pin, and the doc paragraph. If the owner prefers to keep it, record that as a named acceptance in plan 14-29 so the open exposure is not forgotten.

### WR-03: the signed-in scan relies on ZAP reading `ZAP_AUTH_HEADER_VALUE` under `-cmd -autorun`, which nothing in the repo shows

**File:** `.github/workflows/zap.yml:255-257`, `.github/zap/ci-signed-in-plan.yaml:23-24`
**Issue:** The token reaches ZAP only through the environment variables `ZAP_AUTH_HEADER_VALUE` and `ZAP_AUTH_HEADER_SITE`. I could not confirm from the repository that the bare `zap.sh -cmd -autorun` command (as opposed to the packaged `zap-baseline.py` style scripts) reads them. The 14-19 summary lists this as unproven. The plan does fail closed (`/api/v1/profile` expects a 200), so a missing header cannot pass as a clean scan. The cost is that the central deliverable of plan 14-19 may fail on its first real run for a reason that has a simple robust answer already available in the Automation Framework.
**Fix:** Do not depend on the packaged-script variables. The plan supports environment substitution (`live-plan.yaml` already uses `${SITE_ORIGIN}`), so put the header on each request, keeping the token out of the file:

```js
// zap-requests.mjs, in toRequestorJob
`          - "Authorization: Bearer \${ZAP_ACCESS_TOKEN}"`,
```

and pass `-e ZAP_ACCESS_TOKEN` instead. Every request is already limited to `https://localhost:7028`, so the header cannot go elsewhere. If the owner prefers to wait for the first run, keep this as a named risk in plan 14-27.

## Info

### IN-01: the ZAP pull request filter does not list the files the signed-in scan now depends on

**File:** `.github/workflows/zap.yml:15-18`
**Issue:** D-91 runs ZAP on a pull request that changes the ZAP files. The filter lists `zap.yml`, `.github/zap/**` and `zap-triage.mjs`. The signed-in scan also depends on `web/scripts/zap-signin.mjs`, `web/scripts/zap-requests.mjs`, `tools/Csps.CiMailbox/**`, `tools/Csps.BootstrapManager/**`, `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs` and `tools/openapi-gen/openapi.v1.json`. A pull request that breaks the sign-in script (or the guard) gets no ZAP run before the merge. The deploy gate still catches it later, because it needs a green run on the exact commit.
**Fix:** Add the sign-in and request scripts and the two tool folders to `paths`, and update the matching assertion in `ZapWorkflowTests.cs` (line 79 onward) and the "When it runs" text in `ci.md`.

### IN-02: the live audit concurrency group can silently drop a queued press

**File:** `.github/workflows/live-audit.yml:18-20`
**Issue:** The group is the fixed name `live-audit` with `cancel-in-progress: false`. GitHub keeps only one pending run per group, so with one run active a second press waits and a third press cancels the second without a message. This is the same cause as wave 2 IN-02, which was fixed in `zap.yml` by using the run id. `ci.md` says "two presses run one after the other", which is true only for two.
**Fix:** Either accept it and say "a third press replaces the second" in `ci.md`, or use `group: live-audit-${{ github.run_id }}` and give up the serialization (the live audit is owner-started, so two at once is a small risk).

### IN-03: `BootstrapTargetGuard` is looser than `CiMailboxTargetGuard` for the same database name

**File:** `src/Csps.Infrastructure/Seeding/BootstrapTargetGuard.cs:82-91, 160-167`
**Issue:** The mailbox guard also needs `GITHUB_ACTIONS=true`. The bootstrap guard accepts `CSPS_Zap` on any loopback port with no environment check. Its own doc says the host name and database name are the real gate, and the mailbox tool says the same, so this is not a hole. But a port forwarded to loopback that reaches a database named `CSPS_Zap` would pass on a developer PC. D-102 is silent on it.
**Fix:** Optional, and only with the owner's yes because it changes the ruling's wording: also require `GITHUB_ACTIONS` equal to `true` for `CSPS_Zap`. Otherwise add one sentence to `bootstrap-manager.md` that the loopback port is the only gate.

### IN-04: the live CSP check misses scheme sources and takes the last repeated directive

**File:** `web/scripts/live-checks.mjs:77-103`
**Issue:** `cspProblem` flags only the literal `*` in `default-src` and `script-src`. A policy such as `script-src 'self' https: data:` passes, though it is not strict. Also, `directives.set(...)` keeps the last copy of a repeated directive, while a browser uses the first. A header with `default-src *; default-src 'self'` would pass here and be open in the browser. The real header is the app's own, so this is a weakness of the check, not of the site today.
**Fix:** Treat `http:`, `https:`, `data:` and `blob:` as unsafe in `script-src` and `default-src`, and keep the first copy of a directive (`if (!directives.has(key))`). Add two cases to `live-checks.test.ts`.

### IN-05: the documented route for redeploying a release that predates the ZAP gate may not work

**File:** `docs/operations/deploy.md` ("Redeploying an older release"), `web/scripts/deploy.mjs:560-590`
**Issue:** D-90 says to run `gh workflow run zap.yml --ref <release tag>`. GitHub starts a workflow from the file at that ref. A release made before `zap.yml` existed has no such file at its tag, so the command fails and that release can never get a green run. `findZapRun` has no other way in. If no such release exists yet (the cutover may not have happened), this costs nothing today.
**Fix:** Check whether any deploy release exists before `zap.yml`. If one does, add a line saying such a release cannot be redeployed, and the way out is to deploy a newer commit. If none exists, no change.

### IN-06: two layout tests cannot fail on a second registration, and one hook test title says more than it checks

**File:** `web/src/layouts/AdminLayout.test.tsx:1389-1395`, `web/src/layouts/AuthLayout.test.tsx:103-109`, `web/src/modules/admin/hooks/useAppUpdate.test.ts:147-153`
**Issue:** `registerCalls` is a module array that nothing resets between tests in the two layout files, and the store's `started` flag is module state too. "starts the staff worker once" therefore passes on the registration an earlier test in the file already made, and it would pass even if this test's own render did nothing. It guards that some earlier render registered, not that this layout does it once. In `useAppUpdate.test.ts`, "swallows a failed check (offline) and tries again only after the hour" only checks one call and no change of state. It never moves the clock past the hour to show a retry. Separately, the code sets `lastCheck` before the check runs, so an offline first check blocks any retry for an hour even when the device is back online a minute later.
**Fix:** In the layout tests, load the store fresh with `vi.resetModules()` (as `useAppUpdate.test.ts` does) or call `resetRegisterStub()` and a store reset in `beforeEach`. In the hook test, advance `now` by an hour and assert a second call, or rename the test. If the owner wants a retry after a failed check, set `lastCheck` only after the update promise resolves.

### IN-07: a failed load of the register chunk is never retried in that page session

**File:** `web/src/modules/admin/hooks/useAppUpdate.ts:52-77`
**Issue:** `started` is set to true before the dynamic import runs, and the import's failure is swallowed. If the lazy chunk fails to load (a deploy renamed the chunk during the session, or the network blipped), no worker is registered until the next full page load, with no sign on screen. Sign-in pages are short sessions, so the loss is small. The listener for `visibilitychange` is also never removed, which is harmless.
**Fix:** On failure set `started = false` so the next layout mount tries again, or leave as built and add a test that documents the choice.

### IN-08: the kill switch has a unit test for the option but no test of the file it builds

**File:** `web/scripts/pwa-config.test.ts:95-136`, `web/scripts/pwa-build.test.ts`
**Issue:** The 14-21 summary shows by hand that `CSPS_PWA_SELF_DESTROY=true` writes a 608-byte `sw.js` that unregisters itself, clears caches and has no `precacheAndRoute`. No automated test builds that case. If a future `vite-plugin-pwa` bump changes what `selfDestroying` writes, nothing fails, and the emergency switch would only be found broken in an emergency. D-103 (the CI wiring) is a separate planned item and is not reported here.
**Fix:** Add a node test that runs a small Vite build of the e2e mode with the variable set on that child process only, into a temp folder, and checks that `sw.js` holds no `precacheAndRoute` and does hold `unregister`. If the build is too slow for the unit suite, put it behind the same prerequisite as `pwa-build.test.ts`.

---

_Reviewed: 2026-11-29T08:03:59-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
