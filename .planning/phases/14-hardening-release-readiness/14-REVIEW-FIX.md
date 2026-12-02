---
phase: 14-hardening-release-readiness
created: 2026-12-01T23:18:00-06:00
updated: 2026-12-01T23:40:20-06:00
fixed_at: 2026-12-01T23:11:00-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
findings_in_scope: 13
fixed: 12
skipped: 1
accepted_by_owner: 0
status: partial
---

# Phase 14: Code Review Fix Report (wave 7)

*Created: 2026-12-01T23:18:00-06:00 · Updated: 2026-12-01T23:40:20-06:00*

**Fixed at:** 2026-12-01
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md` (wave 7, gap plans 14-31 to 14-36, diff `74bf1df5..370a215c`)
**Iteration:** 1 (wave 7; this file replaces the wave 6 report, which is in git history at commit 370a215c)

**Summary:**
- Findings in scope: 13 (WR-01 to WR-08, IN-01 to IN-05)
- Fixed: 12
- Skipped: 1 (IN-05, deferred to wave 8 by the orchestrator's instruction)
- Accepted by the owner: 0
- Every finding has an outcome below. No new owner ruling was needed; D-119 (owner, 2026-12-01) shaped WR-06. The next free ruling number stays **D-120**.

Work ran inside the phase worktree (`.claude/worktrees/p14`, branch `gsd/phase-14-hardening-release-readiness`), with no extra worktree, branch switch, merge or push. Each fix is one commit. Before each one, the root pin printed nothing, `gitleaks protect --staged` found no leaks, and the added lines were read for local paths, emails, hosts, ids and long dashes. The only matches were JSDoc `@` tags. No package, schema, trigger or SQL changed. No workflow was run.

## Outcomes

| Finding | Outcome | Commit |
|---|---|---|
| WR-01 | fixed | 5febf374 |
| WR-02 | fixed | 6259585f |
| WR-03 | fixed | 3178f3db |
| WR-04 | fixed: requires human verification (which cancels count as the client's) | 9d9d1033 |
| WR-05 | fixed: requires human verification (rule change for local runs) | 96e51176 |
| WR-06 | fixed: requires human verification (reader logic); no CI step, by owner ruling D-119 | c2b97c21 |
| WR-07 | fixed | 06b1cd7d |
| WR-08 | fixed | 5803dde1 |
| IN-01 | fixed | 87ba00cd |
| IN-02 | fixed (ci.md got its real time in the WR-02 commit) | 58bb9009, 6259585f |
| IN-03 | fixed | 6f204fee |
| IN-04 | fixed | bd784c4f |
| IN-05 | skipped: deferred to wave 8 | none |

IN-01 went before WR-06 because both touch `ReleaseBuildTests.cs`, so each commit holds one finding.

## Fixed Issues

### WR-01: deploy.md told the owner to deploy a local build

**Files modified:** `docs/operations/deploy.md`, `tests/Csps.ArchitectureTests/DeployWorkflowTests.cs`
**Commit:** 5febf374
**Applied fix:** the kill-switch section now says a build made on your own PC is a check only: "It cannot be deployed: the Deploy workflow ships only what CI built." The one way to ship is the list below it: set the repository variable, push to `main`, let CI build the package, then ZAP and Deploy.
**Test (red first):** `KillSwitchStepsShipOnlyThroughCi` fails if "Deploy that build" comes back, and requires the "cannot be deployed" sentence and the repository-variable step. It failed before the doc change.

### WR-02: ci.md listed three Deploy actions

**Files modified:** `docs/operations/ci.md`, `tests/Csps.ArchitectureTests/DeployWorkflowTests.cs`
**Commit:** 6259585f
**Applied fix:** the `action` row now says `offline` puts the holding page up and leaves it, and links to `deploy.md#put-the-holding-page-up-with-the-offline-action`. `online` now "takes the holding page down".
**Test (red first):** `CiGuideListsEveryDeployAction` reads the action choices from `deploy.yml` and fails if the ci.md row misses any of them or the link. It failed on `offline` before the fix.

### WR-03: nothing warned that a Deploy ends the holding page

**Files modified:** `docs/operations/deploy.md`, `docs/operations/breach-response.md`, `DeployWorkflowTests.cs`, `OperationsRunbookTests.cs`
**Commit:** 3178f3db
**Applied fix:** both places now say: "**Warning:** while the holding page is up, do not run a Deploy unless you mean to put the site live: a Deploy removes the page when it finishes." deploy.md adds what a Deploy does (copies the build, deletes `app_offline.htm`, opens the site). The optional `deploy.mjs` refusal marker the review mentioned is a design change and was not built; it would need an owner ruling.
**Tests (red first):** `OfflineSectionWarnsThatADeployEndsTheHoldingPage` (deploy.md, inside the offline section only) and a new breach-response phrase in `EveryRunbookKeepsItsRulingPhrases`. Both failed before the doc change.

### WR-04: the cancel catch hid every aborted-request cancel

**Files modified:** `src/Csps.Server/Http/ClientClosedRequestMiddleware.cs`, `tests/Csps.Server.IntegrationTests/Http/ClientClosedRequestMiddlewareTests.cs` (new)
**Commit:** 9d9d1033
**Applied fix:**
- A cancel from the client's own token (`exception.CancellationToken == RequestAborted`) still ends as a quiet 499. It writes one Debug line only.
- A cancel from any other token, while the client has also left, still answers 499 but writes one Information line with the request path and the exception type name. It never logs the query string or the exception message.
- An exception with a `TimeoutException` inside (an outbound `HttpClient` or resilience timeout) is no longer caught. It reaches the exception handler and the generic 500, as a server fault should.
- When the response had already started, the status stays as it was, and an Information line says the response to that path was cut short.
- The logger comes in through the constructor and uses source-generated `LoggerMessage` methods, as elsewhere in the server.

**Tests (red first; the new constructor did not exist):** four unit tests on `DefaultHttpContext` with `FakeLogger`: a client-only cancel (499, nothing at Information or above), a cancel from another token (499, one Information line with the path and without the fake query value), a server timeout (thrown, status not 499) and the response-already-started branch (no throw, status 200 kept, one Information "cut short" line, nothing at Warning or above). The three existing `CancelledRequestLoggingTests` still pass.
**Why human verification:** which cancels count as "the client's alone" is a judgment. A cancel that comes through a linked token (for example a resilience pipeline that links `RequestAborted`) logs at Information even when the client caused it. That is one extra Information line per such request, never an Error.

### WR-05: an inherited `ConnectionStrings__Csps` skipped the seed

**Files modified:** `web/scripts/lighthouse.mjs`, `web/scripts/lighthouse.test.ts`, `web/scripts/lighthouse-assert.test.ts`, `docs/web/release-gates.md`
**Commit:** 96e51176
**Applied fix:**
- The value counts as inherited only when `CI` is exactly `true` (GitHub sets it on every step). A value left in a local terminal is ignored.
- A local run always seeds and hosts CSPS_E2E. If `CSPS_E2E_CONNECTION` names any database but CSPS_E2E (by its `Database` or `Initial Catalog` key, any letter case), or names none, the plan is one refusal and the run stops with exit 1 before the lock-holding work starts. The message never prints the connection or the database it named.
- The script header and release-gates.md step 4 say the same.

**Tests (red first):** a local run with `ConnectionStrings__Csps` set still seeds and hosts CSPS_E2E; `CI=1` is not CI; three overrides (`Database=CSPS_Dev`, `Initial Catalog=CSPS_Dev`, no database) are refused without printing the marker or `CSPS_Dev`; a lower-case `csps_e2e` is accepted. `CI_ENV` in both test files now carries `CI: 'true'`. Five tests failed before the fix.

### WR-06: the Release guard could not see every Debug-only type and matched text in comments

**Files modified:** `tests/Csps.ArchitectureTests/ReleaseBuildTests.cs`
**Commit:** c2b97c21
**Owner ruling:** D-119 (owner, 2026-12-01): no Release build of the test projects in CI; make the local guard sturdier. No CI step was added.
**Applied fix:**
- Debug-only types now come from every `#if CSPS_TESTING` (or `DEBUG`) branch in any `src` file, not only from files that start with the guard, minus every name a Release build also declares.
- The declaration reader takes modifiers in any order and finds `readonly` and `ref` structs, `record struct`, delegates, nested and generic types. It keeps only public and internal ones.
- Before matching, a small scanner blanks comments, string text (plain, verbatim, raw, interpolated) and character literals, keeping line breaks and the code in interpolation holes. A directive walker (`#if`, `#elif`, `#else`, `#endif`, with `!` and `&&`) then drops Debug-only branches from test files.
- An attribute type also matches its short form (`[TestingOnly]`).
- With no Debug-only types found, it throws one plain message ("found no Debug-only types under src, so it would pass for any test file") instead of building an empty pattern.

**Tests (red first; the helpers did not exist):** 16 cases for what a Release build compiles (comments, strings of every kind, holes, `#if DEBUG`, `#if CSPS_TESTING && X`, `#if !DEBUG`/`#else`, an apostrophe in `#region`), one for every kind of declaration, one for names declared in both builds, and one for the no-types failure. The real Compile Remove lists did not change, and the list test still passes on them.
**Extra evidence:** see "Verification" for the local Release build of the two test projects.

### WR-07: `verify.mjs` could crash with a raw stack on a locked cache

**Files modified:** `web/scripts/verify.mjs`, `web/scripts/verify.test.ts`
**Commit:** 06b1cd7d
**Applied fix:** the clear passes `maxRetries: 3, retryDelay: 200` to `rmSync`, which retries EBUSY and EPERM itself. If the folder is still locked, verify prints one line, for example "verify: could not clear the Vitest cache (EBUSY): a file in it is in use. Close other test runs and editors that use web/node_modules/.vitest-cache, then run npm run verify again." and exits 1 before any step. The path is still the fixed `web/node_modules/.vitest-cache`.
**Why stop rather than continue with a note:** the cache is cleared because a stale one hides new test files (14 D-73). Going on with it could give a green verify that never ran a new test. A brief retry covers the usual short lock; a lasting lock is a real problem the person should see.
**Tests (red first):** the injected remover throws EBUSY and EPERM (one plain line, exit 1, no step run) and a plain `Error` (the message is shown plainly). The happy-path test now also pins the retry options. Four tests failed before the fix.

### WR-08: the Flow 7 test did not prove the phone row names the tap zones

**Files modified:** `tests/Csps.ArchitectureTests/A11yManualRecordTests.cs`
**Commit:** 5803dde1
**Applied fix:** the test finds the single `| 7.7 |` row and requires "Previous image, button", "Next image, button" and "each name is heard once" in it.
**Red check:** the names were removed from row 7.7 by a throwaway script; the new test failed (the old one would have passed on row 7.6). The doc was then restored with `git checkout`, and all 17 `A11yManualRecordTests` pass.

### IN-01: a raw byte-order mark sat in a character literal

**Files modified:** `tests/Csps.ArchitectureTests/ReleaseBuildTests.cs`
**Commit:** 87ba00cd
**Applied fix:** the literal is now the escape `'\uFEFF'` (checked by bytes: no `EF BB BF` left). No behavior change; the 5 tests passed before and after. WR-06 later replaced that line with the new reader.

### IN-02: four `updated` stamps were later than their commits

**Files modified:** `docs/operations/maintenance.md`, `docs/operations/cloudinary-setup.md`, `docs/operations/lockout.md` (58bb9009); `docs/operations/ci.md` (6259585f)
**Applied fix:** maintenance.md and cloudinary-setup.md 22:05:00 to 22:02:00 (commit 22:02:34); lockout.md 22:10:00 to 22:04:00 (commit 22:04:20). Only `updated` changed. ci.md was edited for WR-02, so its stamp became the real edit time then (22:51:27, commit 22:51:41), and later 23:09:49 for IN-04.

### IN-03: the owner-review summary line skipped inserted elements

**Files modified:** `web/scripts/owner-review.mjs`, `web/scripts/owner-review.test.ts`
**Commit:** 6f204fee
**Applied fix:** the line now also says "2 elements only the app has, on purpose (D-50)", counted from `STRUCTURAL_EXCEPTIONS` of kind `inserted-element`.
**Test (red first):** a `renderIndex` case builds the expected text from the same list; it failed before the fix.

### IN-04: ZAP scanned a build made without the kill switch

**Files modified:** `.github/workflows/zap.yml`, `tests/Csps.ArchitectureTests/CiWorkflowTests.cs`, `docs/operations/deploy.md`, `docs/operations/ci.md`
**Commit:** bd784c4f
**Applied fix:** the ZAP `web build` step has `env: CSPS_PWA_SELF_DESTROY: ${{ vars.CSPS_PWA_SELF_DESTROY }}`, the same line as `7 package web build`. Actions stay SHA-pinned; permissions are unchanged; no workflow was run. deploy.md and ci.md's ZAP table say the scan covers the `sw.js` that ships.
**Test (red first):** `KillSwitchReachesOnlyThePackageWebBuild` is now `KillSwitchReachesOnlyThePackageAndZapWebBuilds`. It checks both steps carry the line and that exactly those two lines name the variable across all workflows. It failed on the ZAP step before the change.

## Skipped Issues

### IN-05: the local Lighthouse gate is still red on seeded CSPS_E2E

**File:** `web/scripts/lighthouse.mjs` (R-06 acceptance)
**Reason:** deferred to wave 8 by the orchestrator. Plans 14-39 and 14-41 work on `/contact`, and Lighthouse is re-measured after them. No code changed here, and the 0.95 limit stays.
**Original issue:** after the seed change `/contact` scores 0.93 on performance (LCP near 2.8 s), and `/` and `/products` scored 0.94 once, so R-06's green repeatable gate is not met locally yet.

## Verification

All checks ran in this worktree (`.claude/worktrees/p14`), which is the branch's working tree, not an isolated copy. The preflight showed ports 5180, 5115, 7028 and 5199 free and no other dev or test process before the .NET runs. `CSPS_TEST_SQL=localdb` was set on each test command only. No local Lighthouse, Playwright or verify run.

- `dotnet test --project tests/Csps.ArchitectureTests` (whole project, after the last code change): total 538, failed 0, succeeded 538, skipped 0. No warning lines in the build output.
- `dotnet test --project tests/Csps.Server.IntegrationTests` (whole project, LocalDB): total 3261, failed 0, succeeded 3261, skipped 0, 15 m 05 s. That is the 3257 of the 14-36 run plus the 4 new middleware tests. Zero lines with "warning" in the log.
- A first full Server run was stopped by my own 590 s shell time limit after 2523 of 3261 tests, all passed. It was run again in full (the line above). That stopped run left 8 `CSPS_Test_<guid>` databases on LocalDB, created 2026-12-01 23:19 to 23:21. They are this project's disposable test databases. `tools/scripts/Remove-StaleTestDatabases.ps1` removes them once they are 120 minutes old; I did not drop anything by hand.
- Web script tests (`lighthouse`, `lighthouse-assert`, `verify`, `owner-review`, `e2e`): 5 files, 252 tests, all passed.
- `npm --prefix web run typecheck`: exit 0. `npm --prefix web run lint` (`--max-warnings 0`): exit 0. `npm --prefix web run format:check`: "All matched files use Prettier code style!".
- `dotnet build src/Csps.Server -c Release`: 0 warnings, 0 errors.
- Local check for WR-06 (not a CI step, D-119): `dotnet build tests/Csps.Server.IntegrationTests -c Release` and the same for `tests/Csps.Infrastructure.IntegrationTests`: 0 warnings, 0 errors each. So the Compile Remove lists the guard checks still give a clean Release build, with the new middleware test included.
- Warnings in total: 0.
- Left running: nothing I started that runs on. My background test and wait shells all finished. MSBuild node reuse was off for the later runs, and the earlier nodes have exited. One `VBCSCompiler.exe` (the C# compiler server, started by the Release build at 23:38) was still idle at the end; it stops by itself after its idle time, and I left it because another project on this machine may share it.

**One slip to know about:** commit 87ba00cd (IN-01) has an invisible U+FEFF in its message where the text `\uFEFF` was meant. The Write tool turned the escape into the real character. The code change in that commit is right (the file holds the escape, checked by bytes). I did not rewrite history to fix a commit message. The same thing happened in this report and was fixed before saving.

---

_Fixed: 2026-12-01T23:11:00-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
