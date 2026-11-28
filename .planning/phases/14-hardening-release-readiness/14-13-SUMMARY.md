---
phase: 14-hardening-release-readiness
plan: 13
subsystem: pwa, build
tags: [pwa, service-worker, workbox, vite-plugin-pwa, budget, notices]
created: "2026-11-28T03:40:00-06:00"
updated: "2026-11-28T03:40:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-02: manifest, icons and the owner's yes for vite-plugin-pwa 2.0.0 (14 D-46)"
provides:
  - "vite-plugin-pwa 2.0.0 as an exact dev pin, installed with --ignore-scripts"
  - "web/scripts/pwa-config.ts: the plugin options as plain data (ADMIN_SHELL_URL, PWA_MODES, pwaOptions)"
  - "A built sw.js that precaches only /assets scripts, styles and fonts, mark.svg, the app icons and /admin/app-shell, with one NetworkOnly route for /admin navigations and no /api text"
  - "A budget rule that fails any public page chunk holding workbox-window or the virtual register module"
  - "Workbox runtime packages credited in web/THIRD-PARTY-NOTICES.txt"
  - "Host tests that /sw.js and workbox-*.js answer no-cache"
affects: [14-14, 14-18, 14-22, 14-23, 14-26]
actuals:
  tokens: 6200
  tasks: 2
  commits: 2
plan_head_before: 205a91ccaaa2d40475777feb00d940584f80f68b
plan_head_after: 6806c5f34661f7d052b13427fd3864379b8aabe2
tech-stack:
  added: ["vite-plugin-pwa 2.0.0 (dev, build scope)", "workbox-build 7.4.1 and workbox-window 7.4.1 (peer, MIT)", "@trickfilm400/rollup-plugin-off-main-thread 3.0.0-pre1 (Apache-2.0, build time only)"]
  patterns:
    - "Plugin options as plain data in web/scripts, wired in vite.config.ts only for the production, e2e and budget modes"
    - "Shipped dev-dependency code is added to the notices by a named list, checked against the built worker"
key-files:
  created:
    - web/scripts/pwa-config.ts
    - web/scripts/pwa-config.test.ts
    - web/scripts/pwa-build.test.ts
    - tests/Csps.Testing/Fixtures/webroot/sw.js
    - tests/Csps.Testing/Fixtures/webroot/workbox-fixture.js
  modified:
    - web/package.json
    - web/package-lock.json
    - web/vite.config.ts
    - web/scripts/budget.ts
    - web/scripts/budget.test.ts
    - web/scripts/third-party-notices.mjs
    - web/scripts/third-party-notices.test.ts
    - web/THIRD-PARTY-NOTICES.txt
    - docs/license-exceptions.json
    - docs/dependencies.json
    - tests/Csps.Server.IntegrationTests/Http/SpaHostTests.cs
key-decisions:
  - "14 D-46 used as ruled: exact pin 2.0.0, nothing else added, no overrides"
  - "14 D-34 used as ruled: BlueOak-1.0.0 exception now lists the build scope"
requirements-completed: []
status: complete
---

# Phase 14 Plan 13: The build makes a staff-only service worker that caches static files and the app shell, never the API

**vite-plugin-pwa 2.0.0 builds a sw.js that can only serve static build files and one admin shell URL, public pages carry no worker code, and the public JS figures did not move.**

## Performance

- **Started:** 2026-11-28T03:15:50-06:00
- **Completed:** 2026-11-28T03:40:00-06:00
- **Tasks:** 2 of 2
- **Files changed:** 16 (11 modified, 5 created)

## What was done

**Task 1 (tracer).** Checked 14 D-46 in 14-02-SUMMARY, then re-checked the exact versions on 2026-11-28: vite-plugin-pwa 2.0.0 is MIT, published 2026-10-03 (56 days), not deprecated, about 7.4M weekly downloads; the prerelease fork @trickfilm400/rollup-plugin-off-main-thread 3.0.0-pre1 is Apache-2.0 and not deprecated. Nothing changed since the approval. Wrote the failing tests first (pwa-config and pwa-build), then installed with `npm --prefix web install --save-dev --save-exact --ignore-scripts vite-plugin-pwa@2.0.0`, widened the BlueOak-1.0.0 exception to the build scope, added the registry entry and the approval record, and wrote `pwa-config.ts` and the vite.config.ts wiring.

Options as built: `generateSW`, `registerType: 'prompt'`, `injectRegister: false`, `manifest: false`, `scope: '/admin'`, `navigateFallback: null`, globs for `assets/**/*.{js,css,woff2}`, `mark.svg`, `pwa/*.png`, ignores for `index.html` and `**/*.br`, one `manifestTransforms` entry that adds `/admin/app-shell` with the SHA-256 of the built index.html, and one runtime route (NetworkOnly, `/admin` navigations, precached shell as the network-error fallback). The plugin is on for production, e2e and budget and left out of the config for development, test and parity (`pwaOptions` also returns `disable: true` for those).

**Task 2.** Added `workbox-window` and the plugin's virtual register module (`/@vite-plugin-pwa/virtual:pwa-register`, with `virtual:pwa-register` too) to the public forbidden list. The error names the page and the module. Added `SHIPPED_DEV_PACKAGES` (workbox-core, -precaching, -routing, -strategies, -window) to the notices script, so they are credited though they come from a dev dependency; a test compares the Workbox packages found in the built worker with the notices file. Added host tests that `/sw.js` and a `workbox-*.js` file answer 200, `text/javascript`, `Cache-Control: no-cache`, with no `immutable` and no `max-age`. The server already did this (the immutable rule is only for `/assets`), so these tests lock existing behavior; no server code changed.

## Evidence

- RED seen first: pwa-config import failed (no module); budget worker cases 9 failed; notices tests failed (`SHIPPED_DEV_PACKAGES` missing) and the pwa-build notices case failed (workbox-core not in notices); `SpaHostTests` 2 of 28 failed with 404 before the fixture files existed.
- `npm --prefix web run build`: exit 0, zero warning lines (no Browserslist, no DEP0 punycode: Pitfall 6 did not occur). Tail:
  ```
  ✓ built in 30.36s
  PWA v2.0.0
  mode      generateSW
  precache  253 entries (2414.69 KiB)
  files generated
    ../src/Csps.Server/wwwroot/sw.js
    ../src/Csps.Server/wwwroot/workbox-75c9e37e.js
  ```
- `npm --prefix web run build:e2e`: exit 0, zero warning lines; `precache 258 entries (2420.59 KiB)`, `.e2e-dist/sw.js`, `.e2e-dist/workbox-75c9e37e.js`. The line "Note: public JS in the admin-included topology is 149.90 KB, past the 135.00 KB trigger" is an existing budget note, not a warning.
- Built sw.js: precache is only `assets/*.js`, `mark.svg`, `pwa/*.png` and `/admin/app-shell` (revision is the SHA-256 of index.html); one `registerRoute`; `cleanupOutdatedCaches`; `grep -c "/api"` on sw.js and the workbox file is 0.
- Tests: pwa-config 16 pass, pwa-build 8 pass, budget 122 pass, third-party-notices 21 pass; `typecheck` exit 0; eslint on web exit 0 with `--max-warnings 0`.
- Gates: `license:check` passed (821 packages, 0 problems, BlueOak-1.0.0 now build/test/tool); `audit:check` passed ("no unaccepted advisories", accepted GHSA-3g3m-2fjr-6pw4 glob and GHSA-g3hv-75wg-m249 minimatch); `notices:check` up to date (33 packages); `DependencyRegistryTests` 76 of 76; `SpaHostTests` 28 of 28; `HiddenSegmentFileProviderTests` and `PrecompressedFilesTests` 68 of 68.
- Public JS budget (`build:budget`), bytes identical before and after: public JS Privacy 149.90 KB of 150.00 KB (home 147.35, products 144.25, gallery 145.40, contact 149.04, terms 148.03, accessibility 147.59, notFound 140.12), admin JS 226.78 KB of 250.00 KB, CSS 20.55 KB of 35.00 KB, Quote form 44.46 KB of 45.00 KB. No chunk holds `workbox-window` or the register module (nothing registers the worker yet; that is plan 14-22).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Fixture web root files for the host tests**
- **Found during:** Task 2
- **Issue:** The plan lists only `SpaHostTests.cs`, but the host tests serve a committed fixture web root, which had no `sw.js` or `workbox-*.js`.
- **Fix:** Added `tests/Csps.Testing/Fixtures/webroot/sw.js` and `workbox-fixture.js` (stand-in text, never run).
- **Commit:** 6806c5f3

**2. [Rule 2 - Missing critical] Revision hints and explicit worker mode**
- **Issue:** Without them the precache list would carry an MD5 revision for every hashed asset, and the worker text depends on NODE_ENV.
- **Fix:** `dontCacheBustURLsMatching: /^assets\//` (every asset has a content hash) and `workbox.mode: 'production'` so the worker is always minified and the post-build assertions read the same text.
- **Commit:** abe6804d

### Other notes

- The plan text says commits end with a "Claude Opus 5.5" line; the harness gave "Claude Sonnet 5.5" for this run, so that line is used.
- The notices script now reads the full dev tree as well as the production tree, so `notices` and the notices test take about 38 s instead of about half that.
- `pwa-config.ts` also exports `PWA_MODES`, which the plan did not list.

## Items for the owner and for later plans

- **Lock file moved 14 existing packages (flag, owner awareness).** The approved install needed newer patch versions of Babel and its data packages, so npm moved these within their ranges: @babel/generator 7.29.8 to 7.29.14, helper-compilation-targets 7.29.7 to 7.29.13, helper-module-transforms 7.29.7 to 7.29.14, helper-string-parser 7.29.7 to 7.29.14, parser 7.29.9 to 7.29.14, traverse 7.29.8 to 7.29.14, types 7.29.8 to 7.29.14, @types/estree 1.0.9 to 1.0.10, baseline-browser-mapping 2.11.25 to 2.11.37, browserslist 4.29.1 to 4.29.5, caniuse-lite 1.0.30001812 to 1.0.30001826, electron-to-chromium 1.5.438 to 1.5.485, node-releases 2.0.57 to 2.0.64, update-browserslist-db 1.3.3 to 1.3.4. All dev or build only, none under the 14-day rule. The install added 284 packages. I checked all 298 changed or added packages against the registry: none is under 14 days old, none has an install script, licenses are MIT (275), ISC, BSD, Apache-2.0, BlueOak-1.0.0 (4) and CC-BY-4.0 (1). Only `glob@11.1.0` is marked deprecated on npm. The owner's approval named vite-plugin-pwa and its prerelease fork, not this patch movement; it is recorded here and in `docs/dependencies.json` so it can be reviewed.
- **For plan 14-14 (audit exceptions).** `npm audit` shows the same two advisories as before (GHSA-3g3m-2fjr-6pw4 on glob, GHSA-g3hv-75wg-m249 on minimatch); no new advisory id. The total went from 28 to 30 moderate findings because of a second glob copy (`workbox-build/node_modules/glob` 11.1.0, deprecated on npm) that the existing package-name entries already cover. The `reason` text in `docs/audit-exceptions.json` says only the lint and license tools pull these in; it should now also name vite-plugin-pwa. I did not touch that file.
- **For plan 14-22.** `workbox-window` is credited in the notices already, but no admin chunk contains it until registration lands. Re-check the real module id Rolldown reports for the virtual module then; the rule matches `/@vite-plugin-pwa/virtual:pwa-register` (the plugin's resolve prefix) and `virtual:pwa-register`.
- **For plan 14-18 (e2e).** Adding the worker to the e2e build means each new browser context installs the worker and precaches about 2.4 MB (Pitfall 8). Nothing registers it yet, so no spec is affected now; measure when 14-22 lands.

## Known Stubs

None.

## Threat Flags

None. The only new surface is the build-time worker file, which T-14-25 and T-14-26 already cover (post-build test reads sw.js; host tests prove revalidation). The kill switch and the live cache inspection are plans 14-21 and 14-22.

Final run before this summary: `npm --prefix web run lint` exit 0 (max-warnings 0), `format:check` exit 0, and `vitest --run scripts src/test/build-output.node.test.ts` 36 files and 1404 tests passed.

## Self-Check: PASSED

All created files exist (pwa-config.ts, pwa-config.test.ts, pwa-build.test.ts, both fixture files, the registry entry) and both task commits (abe6804d, 6806c5f3) are on the branch.
