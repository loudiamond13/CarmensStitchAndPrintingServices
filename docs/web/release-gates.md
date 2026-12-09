# Release gates: every check the web app must pass, and the order to run them

*Created: 2026-10-09T04:45:00-05:00 · Updated: 2026-12-09T07:00:00-06:00*

This page lists every automated gate for the web app (Phase 2, plan 02-35), the command that runs it and the rule it passes on. Run them in the order of section 3 before `/gsd-verify-work`. A gate that fails is fixed in the code. **No gate is ever passed by loosening a limit, adding a tolerance or skipping a check.** If the only fix would change how an approved screen looks, its words or its accessibility structure, stop and take it to the owner (decision D-08).

> **This machine is shared** with another project (TheBETSLLC). Before any gate that starts a server or a browser (E2E, parity, Lighthouse, and the full `verify` run), run the **preflight** and read its report:
>
> ```powershell
> powershell -NoProfile -ExecutionPolicy Bypass -File C:\Work\dev-tools\preflight.ps1 -Ports 5180,5115,7028,5199
> ```
>
> If a port is in use by another project, or TheBETSLLC's test processes are listed, **wait** and try again later. Never stop another project's process. The E2E, parity, Lighthouse and owner-review runners also run this preflight themselves, read it, and wait (up to 15 minutes, then exit 1) while a port of this project is in use by another program or TheBETSLLC's dev/test processes are listed (`web/scripts/shared-machine.mjs`, TOOL-WR-08); they also refuse to start when port 5199 is busy.

## 1. The gates

| Gate | Command | Passes when | Guide |
|---|---|---|---|
| Full web check | `npm --prefix web run verify` | Every step below exits 0, with zero warnings: `typecheck` (three TS programs), `lint` (`--max-warnings 0`), `format:check`, `test:coverage` (thresholds: 90% overall, 100% for `src/core/api`), `build` (production into wwwroot, with the budget gate), `build:budget` (the dev-route topology), `license:check`, `notices:check`. | [budgets.md](budgets.md), [styling.md](styling.md) |
| Type check | `npm --prefix web run typecheck` | `tsc` passes for the app, node and reference programs. | — |
| Lint | `npm --prefix web run lint` | ESLint reports nothing (errors and warnings both fail). | [styling.md](styling.md) |
| Formatting | `npm --prefix web run format:check` | Prettier finds no file to change. | — |
| Unit and component tests | `npm --prefix web run test:coverage` | Every Vitest test passes (component tests include axe) and coverage meets its thresholds. | — |
| Bundle budgets | `npm --prefix web run build` and `npm --prefix web run build:budget` | Public initial JS ≤ 150 KB gz, admin ≤ 250 KB gz, CSS ≤ 35 KB gz; no admin, dev or parity code in production; exactly one CSS file. | [budgets.md](budgets.md) |
| License gate | `npm --prefix web run license:check` | Every package's license is on the allow-list or an owner-approved, version-pinned exception. | `docs/dependencies.md` |
| Third-party notices | `npm --prefix web run notices:check` | `web/THIRD-PARTY-NOTICES.txt` matches the production dependencies (run `npm --prefix web run notices` and commit it when they change). | — |
| Browser tests (E2E) | `npm --prefix web run e2e` | Every Playwright test passes in all seven projects: the five (chromium, firefox, webkit, Pixel 7, iPhone 15) plus the two Chromium scrollbar projects (`chromium-classic-scrollbars` and `chromium-overlay-scrollbars`), which run only `dialog-scrollbars.spec.ts`, with no console, page-error, CSP, failed-response or axe finding. | [e2e.md](e2e.md) |
| Look-equality proof | `npm --prefix web run parity` (no filter: every group, the reduced-motion pass and the touch pass) | Every case is equal to the approved design in Chromium, Firefox and WebKit: computed styles and boxes, pixels (0 differing), zero axe and zero CSP findings on both sides. | [parity.md](parity.md) |
| Lighthouse | `npm --prefix web run lighthouse` | On the production build served by the real host, mobile profile, on each of `/`, `/products`, `/gallery` and `/contact`: every category (performance, accessibility, best practices, SEO) ≥ 0.95, LCP < 2000 ms, CLS < 0.05, TBT < 200 ms (the lab stand-in for INP). **LCP is report-only (owner waiver 2026-10-16, kept after Phase 11 by D-29): it is measured and printed for every page on every run, but a miss does not fail the step. The Performance score is report-only too (owner, 2026-12-03, 14 D-133): printed for every page, a score under 0.95 is a warning. Every other limit, on every page, still fails the step.** | section 2 |
| API contract drift | `npm --prefix tools/openapi-gen run check` | The generated `web/src/types/api.generated.ts` matches the committed OpenAPI snapshot. | [api.md](api.md) |
| .NET tests | `dotnet test --solution Csps.slnx` | Every .NET test passes (architecture, authorization matrix, API, migrations). | `docs/development.md` |
| CI ZAP scan | `zap.yml` (Actions, ZAP, Run workflow on `main`; also weekly) | The run is green on the release commit: every alert has a row in `.github/zap/rules.tsv` and no High or Medium alert is left without a fix or an owner ruling. The Deploy workflow refuses a commit with no green run (14 D-38). | [ci.md](../operations/ci.md#zap-scan), [deploy.md](../operations/deploy.md) |
| Live audit | `live-audit.yml` (Actions, Live audit, Run workflow on `main`, right after the deploy's smoke test) | The three exposure and header checks pass, the seven public pages score 95 or more on mobile Lighthouse with the same limits as the CI gate, and the ZAP triage is clean. A score under 95 is re-run from your PC before it is put down to the host (14 D-44). | [ci.md](../operations/ci.md#live-audit-live-audityml), [deploy.md](../operations/deploy.md) |
| CodeQL | The `analyze (csharp)` and `analyze (javascript-typescript)` checks | Zero open alerts under Security, Code scanning, on the release commit. Fix the code; a dismissal needs a written reason and the owner's word. | [ci.md](../operations/ci.md#security-scans-public-repository) |

### The E2E tags

`npm --prefix web run e2e` runs everything. To run one area, add `-- --grep <tag>` (several: `-- --grep "@a|@b"`):

| Tag | What it proves | Spec |
|---|---|---|
| `@smoke` | The home page loads clean. | `smoke.spec.ts` |
| `@fixture` | Each guard fires (console error, CSP violation, axe finding, undeclared 404). | `fixture-selftest.spec.ts` |
| `@public` | The public frame on every public path: one h1, the current link, the skip link. | `public.spec.ts` |
| `@admin` | The admin shell on every preview path, the theme toggle, the 768/1024 layout switches. | `admin.spec.ts` |
| `@showcase` | `/dev/components` in both themes, page-level axe, toasts, the Delete Order dialog. | `showcase.spec.ts` |
| `@keyboard` | Skip link, Tabs, SegmentedControl, Modal and slide-over trap and return, ConfirmDialog focus, toast Dismiss, the phone drawer and the user menu. | `keyboard.spec.ts`, `admin-keyboard.spec.ts` |
| `@responsive` | Every page at 320, 375, 414, 768, 1024, 1280, 1536 and 1920 px in portrait and landscape: no sideways scroll, one h1, the skip link, labelled landmarks, no axe finding; 16px text-entry fields on phones (D-01); no zoom lock. | `responsive.spec.ts` |
| `@fonts` | One font preload; every font is a same-origin woff2; ₱ draws in Archivo Variable (PERF-05). On `/`, `/products`, `/gallery` and `/contact` at 390 and 1440 px: the preloaded file is one the page uses, no Barlow latin-ext file is requested, and the font files each page requests are listed in the test annotations (D-28). | `fonts.spec.ts` |
| `@a11y-rulings` | The owner's accessibility rulings on computed styles: D-02, D-03, D-05, D-BL-02, O-3, O-6. | `a11y-rulings.spec.ts` |

## 2. Lighthouse (`npm --prefix web run lighthouse`)

`web/scripts/lighthouse.mjs` does the following, in order (plan 02-35):

1. Takes the shared run lock `web/.locks/e2e.lock`. E2E and Lighthouse both start the host on port 5199, so they never run at the same time.
2. Runs the shared-machine wait (`web/scripts/shared-machine.mjs`): it runs the preflight report and **waits**, up to 15 minutes, while one of this project's ports is in use by another program or TheBETSLLC's dev/test processes are listed, then exits 1. It never stops anything. Without the preflight script (CI) it says so and goes on.
3. Refuses to start when anything answers on port 5199. It never stops or reuses another process.
4. On a local run, resets and seeds the test database `CSPS_E2E` with the guarded dev-seed tool (`dotnet run --project tools/Csps.DevSeed -- --reset --database CSPS_E2E`), the same database `npm run e2e` uses (14 D-54). The tool refuses every database except `CSPS_Dev` and `CSPS_E2E` on LocalDB or a loopback container, and the run never prints the connection. So the score measures the code, not a real photo in your own `CSPS_Dev`. A failed seed stops the run before the build. In CI (where GitHub sets `CI=true`) the step sets `ConnectionStrings__Csps` for its own freshly seeded container database, and the script then skips this step and keeps that database. On your own PC a `ConnectionStrings__Csps` left in the terminal is ignored, and a `CSPS_E2E_CONNECTION` that names any database but `CSPS_E2E` stops the run before anything starts. The real photos are checked by the live audit (`live-audit.yml`) on the live site.
5. Builds production into `src/Csps.Server/wwwroot` (`vite build`, with the budget gate).
6. Starts the real ASP.NET Core host: `dotnet run --project src/Csps.Server --no-launch-profile -- --urls https://localhost:5199 --webroot <wwwroot>`. `ASPNETCORE_ENVIRONMENT=Development`, and on a local run `ConnectionStrings__Csps` for `CSPS_E2E`, are set on that one process only. It waits up to two minutes for `/health`.
7. Runs lighthouse 13.5.0 on each of `https://localhost:5199/`, `/products`, `/gallery` and `/contact` (one run per page, on the one host, with a 15 second pause between pages because a second Chrome started within seconds of the first one closing made Lighthouse answer NO_NAVSTART) with the default mobile profile (`--form-factor=mobile`, simulated throttling), `--no-enable-error-reporting` and `--chrome-flags="--headless=new --ignore-certificate-errors"`. It drives the Chromium build of the pinned Playwright version when it is installed (set as `CHROME_PATH` on that child only), so a Chrome update on the machine does not move the score.
8. Stops the host it started (that process and the app it launched, by its own process id; nothing else), then checks the report.

The JSON reports are written to `artifacts/lighthouse/` (`report.json` for `/`, then `report-products.json`, `report-gallery.json` and `report-contact.json`). The whole `artifacts/` folder is git-ignored, and the reports are never uploaded anywhere. On Windows, deleting Chrome's temp folder can fail with EPERM after Lighthouse has saved a report and make it exit 1; a finished report (audits scored, no runtime error) still counts, and a missing report or one with a runtime error still fails the run. After the last page the run prints one line, `LCP by page (target 2000 ms, report only, D-29)`, with the number for each page.

The check (`web/scripts/lighthouse-assert.mjs`) reads the raw numbers and never rounds them: a score of 0.95 passes and 0.949 fails; LCP 1999 ms passes and 2000 ms fails. A category or metric that is missing or has no value fails. It prints one line per category and metric, then every failure, categories first and then metrics, so one run shows everything that needs fixing.

**LCP is report-only (owner waiver 2026-10-16, kept by D-29).** The owner decided on 2026-10-16 that the public LCP is reported but does not fail the build. Phase 11 planned to end the waiver; D-29 (2026-11-11) keeps it instead, with the 2000 ms target unchanged. It is one named list, `REPORT_ONLY_METRICS` in `web/scripts/lighthouse-assert.mjs`, used by `assertGateReport`, which both CI and `npm --prefix web run lighthouse` run. A waived miss prints `WAIVED metric LCP ... (report only, D-29)` and appears in the GitHub run summary with the value and the 2000 ms target, for each of the four pages. The target itself is unchanged, a missing or empty LCP value still fails, and `lighthouse-assert.test.ts` fails if any other category or metric stops being a hard failure. Do not empty that list without the owner's word.

The performance category score is built partly from LCP, so a page whose LCP is near 2.3 s can sit at 0.94 to 0.95 on the performance score, which is a hard limit. That is a real miss, not a waived one: it is fixed by making the page faster, never by loosening the limit.

## 3. The order to run them before `/gsd-verify-work`

Run them one after another, not in parallel: they share CPU, and the E2E and Lighthouse runs share port 5199 and its lock.

1. The **preflight** (above). Stop and wait if it shows another project's servers or tests.
2. `npm --prefix web run verify`. This is the fastest way to catch most problems.
3. `npm --prefix tools/openapi-gen run check` and `dotnet test --solution Csps.slnx`.
4. `npm --prefix web run e2e`, all tags in all seven projects: the five (chromium, firefox, webkit, Pixel 7, iPhone 15) plus the two Chromium scrollbar projects (`chromium-classic-scrollbars` and `chromium-overlay-scrollbars`), which run only `dialog-scrollbars.spec.ts`.
5. `npm --prefix web run parity`, the full matrix in three engines (452 rows). This is the slowest gate, at about 30 minutes on this machine.
6. `npm --prefix web run lighthouse` on an otherwise idle machine. The performance score is measured on this computer, so a busy CPU lowers it.

7. Before a release: the CI ZAP scan on the release commit and CodeQL with zero open alerts. After the deploy's smoke test: the live audit. The order of the release itself is in [deploy.md](../operations/deploy.md). After the live audit, do the owner's live setup and checks in section 5.

If any gate fails, fix the cause, then re-run that gate and every gate after it.

## 4. Known items the gates assert as they are today

These are open questions or follow-ups, logged in `.planning/phases/02-web-foundation-design-system/deferred-items.md`. The gates assert exactly today's behaviour, so a ruling or a fix, whichever way it goes, changes a test on purpose rather than by accident:

- **Admin top bar on small phones (owner item).** The approved Topbar needs a page at least 398px wide in Chromium, 406px in WebKit (so the iPhone 15 profile, 393px wide, is affected) and 418px in Firefox. Below that, admin pages scroll sideways by up to 98px. `@responsive` narrows its check there: the page is no wider than that engine's Topbar minimum, everything that sticks out is inside the Topbar, and `main` neither overflows nor reaches past the screen. Once the owner rules, remove `TOPBAR_MIN_PAGE_WIDTH` from `web/e2e/responsive.spec.ts`.
- **Tablet list tables, 22px at 768px (owner item).** The visually hidden "Actions" header of a list table that scrolls inside its frame lets the page scroll sideways. No Phase 2 page shows such a list outside a showcase frame, and `@responsive` finds no sideways scroll on any page at 768px; `web/visual/lists-overflow.spec.ts` records the list's own result.
- **Footer headings h1 → h4 (owner item).** Lighthouse's best-practice audit "heading order" flags the approved footer column titles; the accessibility score is 0.98, above the 0.95 gate.
- **Dialogs on phones.** `@keyboard` runs axe over the open dialog only: the page behind a phone bottom sheet is not `inert`, so axe measures the half-covered buttons behind it (`target-size`). Follow-up for Phase 4.
- **Lighthouse LCP is over the limit (open since plan 03-09).** LCP measured 1958–1965 ms in Phase 2. On 2026-10-16 `npm run lighthouse` measures about 2187 ms against the 2000 ms limit, with FCP about 1960 ms. Quick task 261016 moved TanStack Query out of the public entry (public initial JS 128.79 KB to 119.56 KB gzip) and the number did not move: JavaScript costs about 5 ms per gzip KB here, and the web fonts the first paint needs (about 81 KB, Archivo alone about 230 ms) are the larger part. The measurements and the options are in `.planning/phases/03-ci-cd-staging-deploy/deferred-items.md`. Never raise the limit.

## 5. After the release deploy: live setup and checks

These steps are the owner's. Nobody else can do them: they use the GitHub settings, the live host, the live site and real phones (14 D-76). Do them once, after the release is deployed and the live audit has run, in this order. Tell Claude what you saw after each step. Claude writes the result in the last column as `Not run`, `Done yyyy-MM-dd` or `Fail: <reason>`, and never fills one in without your word. Until all six read Done, the live setup row of the [security checklist](../operations/security-checklist.md) stays Pending. Never write a real address, key or site name in this table.

| Step | What to do | Where it is explained | Result |
|---|---|---|---|
| 1 | Put the maintenance key in its own place. In GitHub, make the `maintenance` environment limited to `main` (the owner waived this branch rule, 14 D-167) and put `MAINTENANCE_KEY` in it, with the same value as the host's `Maintenance__Key`. Check that the repository variable `SITE_ORIGIN` is the live site's `https` address with no path. Do only steps 1 to 3 and 6 of that list now. Its Run now and the secret delete come in step 3 here. | [maintenance.md, What the workflow needs in GitHub](../operations/maintenance.md#what-the-workflow-needs-in-github) (14 D-79) | Done 2026-12-09 |
| 2 | Count the stuck photo removals before any run. Run the read-only query on the live database. It counts the queued photo removals marked `outside-folder`, by folder. Write down the count for orders, content and quotes. Do this before the first Run now, because the first run removes those photos for good (14 D-84). (2026-12-09: the owner skipped the count; the first green run, 48292356556, removed 1 photo.) | [maintenance.md, Count the stuck photo removals before the first live run](../operations/maintenance.md#count-the-stuck-photo-removals-before-the-first-live-run-14-d-84) | Done 2026-12-09 |
| 3 | Press Run now once on the Maintenance workflow (Actions, Maintenance, Run workflow, branch `main`) and check that the run is green. Then delete the old repository secret `MAINTENANCE_KEY`. Afterwards check that "Photos removed from storage" roughly matches your count from step 2. (2026-12-09: run 48292356556 passed; no repository secret existed to delete.) | [maintenance.md, The daily schedule and Run now](../operations/maintenance.md#the-daily-schedule-and-run-now) | Done 2026-12-09 |
| 4 | Run the Cloudinary setup command once. Look first with `dotnet run --project tools/Csps.CloudinarySetup -- --check`, which changes nothing. Then run it without `--check`, then run `--check` again. It adds the 21 Phase 11 picture sizes and the 15 centre-cut sizes, and the last line must say `49 exist`. If it does not, stop and tell Claude. (2026-12-09: `--check` already read `49 exist`, so nothing was created.) | [cloudinary-setup.md](../operations/cloudinary-setup.md) and [go-live-public-site.md, step 6](../operations/go-live-public-site.md) | Done 2026-12-09 |
| 5 | Do the four Phase 13 live checks. (a) Sign in as a Manager, open Site Content, Business info, type the shop's Quote alerts address in the Quote alerts card and press Save Business Info. (b) Press Send Test Email and check that "Test: quote alerts work" arrives within a few minutes, spam folder too. (c) Add the first public Gallery photo in Site Content, Gallery. (d) On a phone open the public Gallery page and check that the photo shows and the browser shows no CSP error. Tell Claude what you saw for (b) and (d). (2026-12-09: (a) and (b) passed, the test email arrived; (c) and (d) move to the end of Phase 17, because no photos are added before the legacy data is migrated, 14 D-168.) | [13-26-SUMMARY.md](../../.planning/phases/13-quote-inquiries/13-26-SUMMARY.md) has the full steps and what counts as a pass | Done 2026-12-09 |
| 6 | Do the real-phone photo checks D.1 to D.3: an iPhone HEIC photo with a location, Take Photo with a 12 MP photo, and an Android JPEG with a location. Use a TEST order and delete it afterwards. Write each result in the Device checks table. This step is Done here when D.1 to D.3 all read Pass there. (2026-12-09: moved to the end of Phase 17, 14 D-169.) | [a11y-manual-passes.md, Device checks (real phones)](../operations/a11y-manual-passes.md#device-checks-real-phones), run in plan 14-28 | Not run |
