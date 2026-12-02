---
phase: 14-hardening-release-readiness
created: 2026-12-01T22:25:00-06:00
updated: 2026-12-01T22:25:00-06:00
reviewed: 2026-12-01T22:25:00-06:00
depth: standard
scope: wave 7 (gap plans 14-31 to 14-36), diff 74bf1df5..HEAD
files_reviewed: 54
files_reviewed_list:
  - .github/workflows/ci.yml
  - .github/workflows/deploy.yml
  - .github/workflows/maintenance.yml
  - Directory.Packages.props
  - docs/dependencies.json
  - docs/dependencies.md
  - docs/operations/a11y-manual-passes.md
  - docs/operations/breach-response.md
  - docs/operations/ci.md
  - docs/operations/cloudinary-setup.md
  - docs/operations/deploy.md
  - docs/operations/lockout.md
  - docs/operations/maintenance.md
  - docs/web/e2e.md
  - docs/web/owner-review.md
  - docs/web/parity.md
  - docs/web/release-gates.md
  - src/Csps.Server/Http/ClientClosedRequestMiddleware.cs
  - src/Csps.Server/Program.cs
  - tests/Csps.ArchitectureTests/A11yManualRecordTests.cs
  - tests/Csps.ArchitectureTests/CiWorkflowTests.cs
  - tests/Csps.ArchitectureTests/DeployWorkflowTests.cs
  - tests/Csps.ArchitectureTests/LockoutRunbookTests.cs
  - tests/Csps.ArchitectureTests/MaintenanceWorkflowTests.cs
  - tests/Csps.ArchitectureTests/ReleaseBuildTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Csps.Infrastructure.IntegrationTests.csproj
  - tests/Csps.Server.IntegrationTests/Csps.Server.IntegrationTests.csproj
  - tests/Csps.Server.IntegrationTests/Logging/CancelledRequestLoggingTests.cs
  - tests/Csps.Server.IntegrationTests/Users/CreateUserEndpointTests.cs
  - web/e2e/gallery.spec.ts
  - web/scripts/deploy.mjs
  - web/scripts/deploy.test.ts
  - web/scripts/lighthouse-assert.test.ts
  - web/scripts/lighthouse.mjs
  - web/scripts/lighthouse.test.ts
  - web/scripts/owner-review.mjs
  - web/scripts/owner-review.test.ts
  - web/scripts/verify.mjs
  - web/scripts/verify.test.ts
  - web/src/components/data/VisitorTrendChart.test.tsx
  - web/src/modules/admin/components/OrderPhotoPicker.test.tsx
  - web/src/modules/admin/components/OrderPhotoPicker.tsx
  - web/src/modules/admin/orderPhotosCopy.ts
  - web/src/modules/public/components/GalleryLightbox.test.tsx
  - web/src/modules/public/components/GalleryLightbox.tsx
  - web/src/modules/public/copy.ts
  - web/src/modules/public/pages/GalleryPage.test.tsx
  - web/visual/compare.test.ts
  - web/visual/compare.ts
  - web/visual/intentional-differences.ts
  - web/visual/parity.spec.ts
  - web/visual/reference/fragments/PublicShell.tsx
  - web/visual/reference/rulings.css
  - web/visual/reference/rulings.test.ts
findings:
  critical: 0
  warning: 8
  info: 5
  total: 13
status: issues_found
---

# Phase 14: Code Review Report (wave 7)

*Created: 2026-12-01T22:25:00-06:00 · Updated: 2026-12-01T22:25:00-06:00*

**Reviewed:** 2026-12-01
**Depth:** standard
**Scope:** wave 7, gap plans 14-31 to 14-36 (diff `74bf1df5..HEAD`)
**Files Reviewed:** 54 (the 14 `packages.lock.json` changes of plan 14-32 are excluded)
**Status:** issues_found

## Summary

I read the diff of all 54 files and the full current text of the middleware, `deploy.mjs` (offline action and executor), `lighthouse.mjs`, `verify.mjs`, the parity helpers and the three workflows. I read the plans' SUMMARYs 14-31 to 14-36, the rulings D-50 to D-118 that apply, and the review pack rows R-17, R-18, R-34, R-45 and R-46. I ran no tests, builds or servers. Read and grep only.

There are no blockers. The code changes are small and mostly sound. The weak spots are the docs (two stale lines and one missing warning), one middleware that hides more than it needs to, and a few guards that are weaker than their comments say.

What I checked and found sound:

- **ClientClosedRequestMiddleware (R-17).** It sits right after `UseSerilogRequestLogging` and inside `UseExceptionHandler` and `UseStatusCodePages`. It catches only `OperationCanceledException` while `RequestAborted` is cancelled. Every other exception, and a cancel the client did not cause, still reaches the exception handler and the generic 500 with a reference (test 2 pins this). Serilog sees a normal 499 completion, and its default level for a status under 500 is Information, so the log stays correct. When the response has started it leaves the status alone. `PlainEnglish.TitleFor(499)` has a branch for 4xx, so the status-code page does not throw.
- **Release `Compile Remove` groups (R-24).** The groups are conditioned on Release only. CI never runs tests in Release (`ci.yml` only publishes `Csps.Server` in Release), so no CI test is dropped, and Debug keeps every file. The 14-31 summary shows 3257 and 1324 tests before and after. `ReleaseBuildTests` requires the list to equal the set of files that name a Testing-only type and that every listed file exists. See WR-06 for what it cannot see.
- **`deploy.mjs` offline action (R-45).** The pin check, the secrets check and the `-allowUntrusted` guard run before the plan, for `offline` as for every other action. The dry run adds `-whatif` and does not mark the page as up, so a dry run never trips the "may still be on the site" clean-up. A real run sets `leavesOffline`, ends green with a clear line, and a failed upload exits 1 with no clean-up. The action input reaches the script through `env:` only (`INPUT_ACTION`), and the script checks it against a fixed list, so there is no script injection. The `sha` is required only for `deploy`.
- **Kill switch (K-01).** `ci.yml` passes `vars.CSPS_PWA_SELF_DESTROY` as `env:` on the one "7 package web build" step. `vars` is empty when unset, and `pwa-config.ts` accepts only the exact value `true`. `KillSwitchReachesOnlyThePackageWebBuild` fails if any other workflow line names the variable. No other web build in CI (budget, e2e, Lighthouse) sets it. See IN-04 for ZAP.
- **`maintenance.yml` (R-31).** The job keeps `permissions: {}`, the `main` guard and a single `environment: maintenance`. The test pins the one environment line and rejects the word `production`. The docs tell the owner the order, the branch rule, no reviewer, no wait timer, and the warning that a missing environment is created with no protection.
- **`lighthouse.mjs` (R-06).** The seed runs only through `tools/Csps.DevSeed` with `--database CSPS_E2E` or the e2e override, so `DevSeedTargetGuard` still refuses any other database. The connection string is never printed (tests check the log and events). A failed seed stops the run before the build. The host runs in the `finally` stop path as before. See WR-05 for the one hole.
- **`verify.mjs` (R-25).** The cleared path is a fixed `path.join(<scripts dir>, '..', 'node_modules', '.vitest-cache')`. Nothing comes from input or env, so no path escapes it. The folder exists in `web/node_modules` today.
- **Parity (R-02, D-116, D-117).** `checkInserted` fails a missing element or a different tag. `setAsideInserted` removes only the listed path and its subtree, and renumbers later siblings. This matches how the page walker works: a hidden element is skipped but its index is still counted, so the renumber is needed and is applied once. A truly unlisted element still fails (test "still reports an extra element the registry does not list"). The set-aside is undone before `axeBoth` in the rest, viewport and state rows. The reference changes are a plain wrapper (D-116) and a rulings-layer tap area (D-117), pinned by `rulings.test.ts`. There is no tolerance entry.
- **Owner review (R-30, D-118).** The wording before/after code, tests, docs and folder entry are removed together. No `BEFORE_AFTER` reference is left. The settled item is listed apart from the open ones.
- **Gallery names and "Photo removed".** Both pairs now share the names "Previous image" and "Next image". Exactly one pair is shown at a time, because the 56 px buttons use `vp-lt-md:hidden` and the zones use `hidden vp-lt-md:block`. The e2e spec checks one visible match, two with hidden included, and clean axe. No "Previous photo" or "Next photo" is left in `web/src`. `removed(next.length)` is used only for drafts. The saved-photo path still says "Photo deleted". No em or en dash was added anywhere in the diff.
- **Packages.** The 14 lock files change only the Newtonsoft.Json entry (13.0.3 to 13.0.4, `Transitive` to `CentralTransitive`). `CentralPackageTransitivePinningEnabled` is on, so the central pin takes effect. No new `uses:` line was added, and the existing ones are SHA-pinned. No SQL, trigger or raw SQL was added.

## Warnings

### WR-01: deploy.md still tells the owner to "Deploy that build" for a local build

**File:** `docs/operations/deploy.md:109` (steps 1 to 3 at lines 107 to 111)
**Issue:** Steps 1 and 2 say to make a build on your own PC with `CSPS_PWA_SELF_DESTROY=true` and then "Deploy that build". The Deploy workflow deploys only a package that CI built for a commit (`findPackage` downloads the CI artifact for the sha). A local build cannot be deployed. The 14-35 summary admits the line was kept on purpose. The page now gives two different recipes under one heading, and the first one cannot work in a breach, when the owner is under stress.
**Fix:** Reword the first list as a local check only, and point to the CI path as the one way to ship. For example, replace lines 107 to 111 with: "1. To check the effect on your own PC, make a build with `CSPS_PWA_SELF_DESTROY=true` set in that one terminal only (never for your user or the machine), open it and watch the helper remove itself. 2. This local build is for checking only. It cannot be deployed: the Deploy workflow ships only what CI built. To switch the helper off on every device, use the steps below."

### WR-02: ci.md still lists three Deploy actions

**File:** `docs/operations/ci.md:409`
**Issue:** The input table says `action` is `deploy`, `online` or `hostprobe`. The workflow now has `offline` too (`deploy.yml` options and description). This is the page the owner reads to learn what the Deploy buttons do, and the new action is the one meant for a breach.
**Fix:** Change the row to: "`deploy` puts a CI-passed build live. `offline` puts the holding page up and leaves it. `online` takes the holding page down. `hostprobe` is the one-time host check", and link to `deploy.md#put-the-holding-page-up-with-the-offline-action`. Add a doc test phrase for it in `DeployWorkflowTests` (the existing `offline action` heading check only covers `deploy.md`).

### WR-03: nothing warns that a normal Deploy takes the holding page down again

**File:** `docs/operations/deploy.md:135-154` and `docs/operations/breach-response.md` (step 2, the holding page)
**Issue:** A `deploy` run uploads the holding page, syncs, then deletes `app_offline.htm` and smoke-tests (steps 1 to 3 at the top of deploy.md). So if the owner puts the page up during a breach and anyone then runs Deploy (for a fix, or a re-run), the run ends by putting the site live and the page is gone, with no warning. The offline section says only that the page stays "until you take it down with the online action". That is not true if a Deploy runs in between. This is the opposite risk to "left offline by accident", and it matters most in the exact case the action was built for.
**Fix:** Add one sentence to both places: "While the holding page is up, do not run a Deploy unless you mean to put the site live: a Deploy removes the page when it finishes." Optionally make `deploy.mjs` refuse a `deploy` when a marker (for example a repository variable `HOLDING_PAGE=on`, set by the offline action) is present, but that is a design change for the owner to rule on.

### WR-04: the cancel catch hides every aborted-request cancel and leaves no trace, and its response-started branch is untested

**File:** `src/Csps.Server/Http/ClientClosedRequestMiddleware.cs:22-29`
**Issue:** The filter is `OperationCanceledException` plus `RequestAborted.IsCancellationRequested`. That is the right test for "the client left", but a cancel that the server itself caused (an outbound `HttpClient` timeout to Cloudinary or the mail host raises a `TaskCanceledException` with a `TimeoutException` inside) is also swallowed if the client happens to disconnect at the same time. The exception is then never logged at any level, so a real server fault becomes a quiet 499. Also, when `Response.HasStarted` is true the status stays as it was (often 200), so the request log shows a success for a response that was cut short. The test file covers the not-started path and the not-client-caused path, but not the started path, so the `if (!HasStarted)` condition has no test.
**Fix:** Keep the catch, but log the swallowed exception at Debug and let a timeout through:
```csharp
catch (OperationCanceledException exception) when (context.RequestAborted.IsCancellationRequested
    && exception.InnerException is not TimeoutException)
{
    logger.LogDebug(exception, "Request cancelled by the client.");
    if (!context.Response.HasStarted) { context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest; }
}
```
Inject `ILogger<ClientClosedRequestMiddleware>` through the constructor. Add a third test where the stall starts the response (for example writes a first chunk, then waits) and check that nothing is thrown and no Error is logged.

### WR-05: an inherited `ConnectionStrings__Csps` skips the seed and is never checked

**File:** `web/scripts/lighthouse.mjs:133`
**Issue:** The CI path is detected by "the variable is set and not blank". On a developer PC the same variable can be set in the terminal (for example pointing at `CSPS_Dev` with real photos). Then no seed runs, the host reads that database, and the score is measured on real photos again, which is exactly what D-54 set out to stop. Nothing checks the inherited value. The tests even use `Database=CSPS_Dev` as the inherited example, so the guard "never a dev database" holds only when the variable is unset.
**Fix:** Treat the connection as inherited only in CI (GitHub sets `CI=true`), and otherwise ignore it and seed `CSPS_E2E`. The host child already overrides it through `{ ...process.env, ...step.env }`.
```js
const inherited = env.CI === 'true' && (env.ConnectionStrings__Csps?.trim() ?? '') !== '';
```
Add `CI: 'true'` to `CI_ENV` in `lighthouse.test.ts` and `lighthouse-assert.test.ts`, and a case that a local run with `ConnectionStrings__Csps` set still seeds `CSPS_E2E` and hosts on it.

### WR-06: the Release guard cannot see helper methods, and nothing in CI compiles the test projects in Release

**File:** `tests/Csps.ArchitectureTests/ReleaseBuildTests.cs:66-90` (type list built at lines 76-90)
**Issue:** The guard builds its name list only from public and internal types declared in `src` files that start with `#if CSPS_TESTING`. A test that calls a Testing-only method inside a partly guarded file (the `#if CSPS_TESTING` blocks in `ImagesRegistration.cs`, `IdentityRegistration.cs`, `EmailRegistration.cs` and others) is not found, and `public readonly struct` or nested types are missed by the regex. CI compiles the tests only in Debug and publishes only the server in Release. So a new test that breaks a Release build of the test projects passes every gate, and the "0 errors in Release" result of 14-31 can decay without anyone seeing it. In the other direction, a file that only mentions a Testing type name in a comment must be removed from Release to keep the test green, which silently drops it from Release for no reason.
**Fix:** Add one cheap CI step, `dotnet build tests/Csps.Server.IntegrationTests -c Release --no-restore -tl:off` (and the Infrastructure one), in the gate job. That makes the compiler the guard and the string match a hint. Also strip `//` comments before matching, and widen the declaration regex with `readonly`.

### WR-07: `verify.mjs` can crash with a raw stack before any step, and can delete a cache another Vitest is using

**File:** `web/scripts/verify.mjs:52`
**Issue:** `rmSync(..., { recursive: true, force: true })` has no `try`/`catch` and no retries. On Windows a file held open by another Vitest or an editor makes it throw `EBUSY` or `EPERM`. `npm run verify` then dies with a stack trace and exit code 1 and no plain message, before the first step. The 14-34 summary already hit the other half of this: a test run that deleted the live cache made a parallel test file fail with `ENOENT`. Deleting the cache while another `vitest` in the same `web` folder runs has the same effect.
**Fix:** Retry and report plainly:
```js
try {
  remove(VITEST_CACHE, { recursive: true, force: true, maxRetries: 3, retryDelay: 200 });
} catch (error) {
  process.stderr.write(`verify: could not clear the Vitest cache (${error instanceof Error ? error.message : String(error)}). Close other test runs and try again.\n`);
  return 1;
}
```
Add a test with a remover that throws.

### WR-08: the Flow 7 record test no longer proves the phone row names the tap zones

**File:** `tests/Csps.ArchitectureTests/A11yManualRecordTests.cs:167-178`
**Issue:** The test is called `Flow7CoversThePhoneTapZonesAndEscape`, but the new assertions look for `"Previous image, button"` and `"Next image, button"` anywhere in flow 7. Row 7.6 (the wide window, line 186 of `a11y-manual-passes.md`) already contains both strings, so the test passes even if row 7.7 (the phone row) loses them. Before the rename the strings were unique to the phone row, so the test had meaning.
**Fix:** Read the 7.7 row only and assert on it: find the line that starts with `| 7.7 |` in `FlowText(7)` and check that it contains both quoted names and the phrase "each name is heard once".

## Info

### IN-01: an invisible byte-order mark is typed into a string literal

**File:** `tests/Csps.ArchitectureTests/ReleaseBuildTests.cs:83`
**Issue:** The `TrimStart` call takes a character literal that holds a raw U+FEFF (bytes `EF BB BF`), which no editor shows. It is easy to delete by mistake, and `File.ReadAllText` already removes a BOM.
**Fix:** Remove the `TrimStart` call, or write the character as an escape (backslash, `u`, `FEFF`).

### IN-02: three docs carry an `updated` time that is later than their commit

**File:** `docs/operations/maintenance.md:3`, `docs/operations/ci.md:3`, `docs/operations/cloudinary-setup.md:3` (22:05:00, commit 22:02:34), and `docs/operations/lockout.md:3` (22:10:00, commit 22:04:20)
**Issue:** The `Updated` value is 2 to 6 minutes after the commit that wrote it. The 14-36 summary admits this for `lockout.md`; the other three have the same slip. The rule is that the stamp is the real edit time.
**Fix:** Set each to the real time of the last edit (for example 22:02:00 and 22:04:00). No other change.

### IN-03: the owner-review summary line ignores the new inserted-element kind

**File:** `web/scripts/owner-review.mjs:577-585`
**Issue:** The sentence "In the check's own list: N places where the page uses a different element on purpose (...)" counts only `kind === 'element'` entries. The two D-50 `inserted-element` entries are in the table above it (from `parity.md`) but not in this summary, so the count and the decision list the owner reads are one kind short.
**Fix:** Add `const insertedExceptions = STRUCTURAL_EXCEPTIONS.filter((entry) => entry.kind === 'inserted-element');` and add "N elements only the app has, on purpose (D-50)" to the sentence. Add one `renderIndex` test line for it.

### IN-04: ZAP scans a build made without the kill switch

**File:** `.github/workflows/zap.yml:119-123` and `docs/operations/deploy.md` (kill switch section, step 3)
**Issue:** `zap.yml` builds its own web bundle without `CSPS_PWA_SELF_DESTROY`, and its comment says "the same production web build the package uses". When the variable is `true`, the deployed package has a different `sw.js` from the one ZAP scanned. The change is one static file, so the risk is small, but the doc step "Run the ZAP scan ... as usual" reads as if the scan covers the package.
**Fix:** One sentence in the doc: "ZAP scans the normal helper. The self-destroying `sw.js` is a static file with no network calls." Or pass the same `vars` value to the ZAP web build so both builds match.

### IN-05: the local Lighthouse gate is still red on seeded CSPS_E2E

**File:** `web/scripts/lighthouse.mjs` (R-06 acceptance), recorded in the 14-36 SUMMARY and `deferred-items.md`
**Issue:** After the seed change, `/contact` scores 0.93 on performance (LCP near 2.8 s), and `/` and `/products` scored 0.94 once. The change only moved the database, so it did not cause the miss, but R-06's goal (a green, repeatable gate) is not met locally. CI's step uses the same limits and seeds a container database named `CSPS_Dev`, so CI may fail on `/contact` too. This is already logged as a follow-up; I list it so it stays visible to the release gate.
**Fix:** Plan a `/contact` speed fix, as the summary recommends. Do not lower the 0.95 limit.

---

_Reviewed: 2026-12-01T22:25:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
