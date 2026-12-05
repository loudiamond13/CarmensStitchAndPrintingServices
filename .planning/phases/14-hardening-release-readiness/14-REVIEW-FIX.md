---
phase: 14-hardening-release-readiness
created: 2026-12-01T23:18:00-06:00
updated: 2026-12-05T04:35:00-06:00
fixed_at: 2026-12-05T04:30:00-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
wave: 9 and 10
findings_in_scope: 13
fixed: 12
skipped: 0
accepted_by_owner: 1
status: partial
---

# Phase 14: Code Review Fix Report (waves 9 and 10)

*Created: 2026-12-05T04:35:00-06:00 · Updated: 2026-12-05T04:35:00-06:00*

**Fixed at:** 2026-12-05
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md` (waves 9 and 10, commit 3121fc67, diff `101981a3..HEAD`)
**Iteration:** 1 (waves 9 and 10). The wave 8 and wave 7 reports follow below, unchanged; the frontmatter above counts waves 9 and 10 only.

**Summary:**
- Findings in scope: 13 (WR-01 to WR-03, IN-01 to IN-10)
- Fixed: 12 (IN-01 is fixed by the WR-01 commit)
- Skipped: 0
- Accepted by the owner: 1 (IN-06, D-149, no code change)
- Needs owner: none. The owner ruled three findings before this pass (owner, 2026-12-05, commit 81b20000, `14-CONTEXT.md`): **D-148** (WR-01: the drill counts only the users the Users page counts, option 1, which also settles IN-01), **D-149** (IN-06: no Performance floor) and **D-150** (IN-09: Take Photo is not linked to the rules line). The next free ruling number is **D-151**.

Work ran in this worktree (`.claude/worktrees/busy-ramanujan-180ea7`, branch `claude/gsd-execute-phase-14-4b540b`), as the orchestrator asked, with no extra worktree, branch switch, merge or push. Each fix is one commit, staged by path. Before each commit `gitleaks protect --staged --no-banner` found no leaks, and the added lines were read for local paths, emails, hosts and long dashes. No package, version, schema or trigger changed, and no SQL went into `src/`. The only new SQL is the drill's one Users count, in the owner-run ops script (D-148).

## Outcomes

| Finding | Outcome | Commit |
|---|---|---|
| WR-01 | fixed: requires human verification (count rule, D-148; the drill was not run against a backup) | ea2cc757 |
| WR-02 | fixed | 1c393d0f |
| WR-03 | fixed (e2e, not run in a browser) | 5c834c59 |
| IN-01 | fixed by WR-01 (D-148: no "+ 1" any more) | ea2cc757 |
| IN-02 | fixed | cfc7fd6f |
| IN-03 | fixed (e2e, not run in a browser) | b7f1e020 |
| IN-04 | fixed (e2e, not run in a browser) | c7094854 |
| IN-05 | fixed (e2e, not run in a browser) | 2851ae2a |
| IN-06 | accepted by owner (D-149), no code change | none |
| IN-07 | fixed | bffc86be |
| IN-08 | fixed | 5ad371fa |
| IN-09 | fixed (first bullet; second bullet ruled D-150, no change) | 5b452dba |
| IN-10 | fixed | 23082c05 |

Commit order differs from the table: the .NET findings went first (WR-01, IN-02, IN-10), then the web unit-tested ones (IN-08, IN-07, IN-09, WR-02), then the e2e spec edits (IN-04, WR-03, IN-03, IN-05).

## Fixed Issues

### WR-01: The restore drill's Users count missed deleted staff accounts

**Files modified:** `tools/scripts/Restore-BackupDrill.ps1`, `tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs`, `docs/operations/backup-restore.md`
**Commit:** ea2cc757
**Applied fix (D-148, option 1):**
- The script now runs `SELECT COUNT_BIG(*) FROM [CSPS_RestoreDrill].[dbo].[AspNetUsers] WHERE [DeletedAtUtc] IS NULL AND [Id] <> @holder;` with `@holder` set to `LegacyHolder.Id` (`18ed889a-...`). It compares that count with `-ExpectedUsers` as given. The `$legacyHolderRows` "+ 1" is gone.
- The read sits in its own try/catch like the other reads, so a failure is listed under "Reads after the restore" and the receipt is still written.
- Orders and Quote Requests still come from the catalog row counts. The help text and the `-ExpectedUsers` note now say how Users is counted.
- `backup-restore.md` step 2 now says the script counts every row of Orders and Quote Requests. For Users, it counts the accounts the page lists, so deleted accounts and the holder are left out on both sides (14 D-148). The "Check it" note now says which counts come from catalog views. Its `Updated` stamp changed.

**Tests (red first):** 4 failed before the script change. They were the new `ScriptCountsOnlyTheUsersTheUsersPageCounts` (it pins the exact query, `@holder` as `LegacyHolder.Id`, and no "+" on `$ExpectedUsers`), two new rows of the read-failure theory, and the runbook step 2 test, which now also asks for "deleted accounts" and "D-148". `ScriptReadsMetadataAndTheMigrationIdOnly` now allows `AspNetUsers` only inside that one count. All 24 drill tests passed after.
**Why human verification:** the rule is pinned by text tests only. The script has not been run against a real backup since this change. The next owner drill will be the first real run.

### WR-02: The public icon guard had no lasting test and missed the shared parts

**Files modified:** `web/src/modules/public/publicIconSet.test.tsx` (new), `web/src/test/public-icons.node.test.ts` (new)
**Commit:** 1c393d0f
**Applied fix:** two lasting tests.
- `publicIconSet.test.tsx` lives under `modules/public/`, so the setup gives it the public set only. It expects `findIcon('archive')` to throw "staff-only" and `findIcon('phone')` to draw. If `testPath` is ever empty at setup time, it fails instead of every public test quietly passing.
- `public-icons.node.test.ts` reads every icon name written out in code outside `modules/admin`, `dev`, `test` and the two icon tables. It reads `<Icon name="...">` and the icon props (`icon`, `iconRight`, `confirmIcon`, `emptyIcon`) as props, object fields or default values. It fails on any name not in `PUBLIC_ICONS`. It reads the `PUBLIC_ICONS` names from `icons.ts` as text, because the node type-check has no `vite/client` types. `iconRegistry.test.tsx` still pins that list.
- Eleven shared parts are named as staff-only and may use staff icons: OrderCard, DateInput, ResponsiveTable, SearchBox, PhotoTile, OrderTotals, Sidebar, Topbar, UserMenu, ConfirmDialog and EmptyValue. A third test fails if any of them is missing, stops naming a staff icon, or is imported by a public page, the public shell or `core/routes`.

**Why this way and not a wider `PUBLIC_TEST` pattern:** EmptyState and Toast are shared with the staff side. Their own tests (`feedback.test.tsx`) draw staff icons such as `receipt`, `plus` and `search` on purpose, because staff pages pass those. A wider pattern would break those tests, or it would need a hand list of test files that goes stale. The scan checks the parts themselves, so ErrorBoundary, SiteHeader, Toast, Note, EmptyState and any shared part added later are covered whatever their tests draw. It also checks the icon names in public pages and copy, even where no test renders them. It cannot see a name built at run time, for example from a ternary. A name like that is still caught by the public tests when it renders.
**Tests:** both guards are new and pass on today's code. Its first run found one more staff-only part, ConfirmDialog (its default `confirmIcon` is `trash-2`, and no public file imports it), which went on the list. To show the tests can fail, two temporary breaks were each reverted with `git checkout`. Making the setup always register the full set failed "throws for a staff-only icon". Putting `icon="archive"` in `ErrorBoundary.tsx` failed the scan with `core/routes/ErrorBoundary.tsx: archive`.

### WR-03: The step 1.12 check "Enter on the disabled Resend sends nothing" could not fail

**Files modified:** `web/e2e/keyboard-flows.spec.ts`
**Commit:** 5c834c59
**Applied fix:** around the Enter press, step 1.12 records every request to `/api/v1/auth/two-factor/resend`, and it checks that focus stays on Resend. Then a new `expectNoneFor` helper reads the request count plus the new emails after the cursor every half second for 5 seconds (`RESEND_WATCH_MS`). It fails as soon as either one is not 0. The mail dispatcher wakes as soon as mail is queued, so a resend that went out would show up well inside that window, and the request shows at once. The listener is removed in a `finally`.
**Test:** e2e only. Lint, Prettier and the type-check passed. **Not run in a browser.**

### IN-01: The receipt showed the owner's Users number plus 1

**Files modified:** see WR-01
**Commit:** ea2cc757
**Applied fix:** settled by D-148. The Users row now compares the owner's number as typed, so Expected shows that number. The WR-01 test fails on any `$ExpectedUsers +`.

### IN-02: The case-clash test missed an assignment in the parameter's own spelling

**Files modified:** `tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs`, `tools/scripts/Restore-BackupDrill.ps1`
**Commit:** cfc7fd6f
**Applied fix:** the new test `ScriptNeverAssignsToAParameter` fails on any `$name =`, `+=` or `-=` whose name matches a parameter, in any case. It skips the param block and does not count `==`. A sample line (`$Drop = $connection.CreateCommand()`, `+=`, `-=`, `-eq`, `==`) proves the pattern. The script used to assign its default to `$ReceiptPath`. It now leaves `-ReceiptPath` as given and puts the path in `$receiptGiven`.
**Test (red first):** the new test failed on the real script with `["ReceiptPath"]`. All 25 drill tests passed after the change. The PowerShell parser reports 0 errors on the script.

### IN-03: Three one-shot "focus is not on the page body" reads could race

**Files modified:** `web/e2e/keyboard-flows.spec.ts`
**Commit:** b7f1e020
**Applied fix:** all three (steps 3.6, 4.8 and 5.7) are now `await expect.poll(() => page.evaluate<boolean>('document.activeElement !== document.body')).toBe(true)`.
**Test:** e2e only. Lint, Prettier and the type-check passed. **Not run in a browser.**

### IN-04: Flow 6 kept two broad failure allowances on after the offline step

**Files modified:** `web/e2e/fixtures.ts`, `web/e2e/fixture-selftest.spec.ts`, `web/e2e/keyboard-flows.spec.ts`, `docs/web/e2e.md`
**Commit:** c7094854
**Applied fix:**
- `guard.expectFailure(urlPart)` now returns a function that ends that allowance. Callers that ignore it work as before: the allowance lasts for the rest of the test.
- Step 6.10 keeps both end functions. Once the page is back online, it calls `guard.peek()` so every offline failure reaches the guard first, and then ends both allowances. A failed load in 6.11 or 6.12 is a finding again.
- A new fixture self-test, "a network failure allowance covers nothing once it is ended", aborts a declared fetch (no finding), ends the allowance, and aborts a second fetch (exactly one finding).
- `e2e.md` says the allowance lasts for the rest of the test unless its returned function is called. Its `Updated` stamp changed.

**Test:** e2e only. Lint, Prettier and the type-check passed, and `WebFontDocsTests` (which reads `e2e.md`) passes, 2 of 2. **Not run in a browser,** including the new self-test.

### IN-05: Flows 4 and 5 left test rows behind when they failed part way

**Files modified:** `web/e2e/keyboard-flows.spec.ts`
**Commit:** 2851ae2a
**Applied fix:** both flows are wrapped in `try/finally`, like Flow 3.
- Flow 4 calls `removeOrderQuietly`: `DELETE /api/v1/orders/{id}/permanent?confirm=<number>`, with 204 or 404 both fine (404 after a run that finished). That removes the order for good from any state, so no TEST order stays in Deleted Orders either.
- Flow 5 calls `deleteExpenseQuietly`. It searches the active and deleted expense lists for the TEST description and removes each match for good. A run that finished finds nothing.
- A clean-up that fails becomes a `cleanup` annotation, as in Flow 3, so it never hides the test's own failure.

**Test:** e2e only. Lint, Prettier and the type-check passed. **Not run in a browser.**

### IN-07: The ProductStates header still said it held the error banner

**Files modified:** `web/src/modules/public/components/ProductStates.tsx`
**Commit:** bffc86be
**Applied fix:** the header now begins "The public loading regions (UI-SPEC P1 and H1 States); the error banner is ProductsError.tsx." The rest says the file copies only the shared LoadingRegion, and that Home uses the same region. Comment only.
**Test:** none, because this is a comment. Lint, Prettier and `no-long-dash.node.test.ts` (2 passed) were run.

### IN-08: The missing-icon fallback dropped the icon's label

**Files modified:** `web/src/components/brand/Icon.tsx`, `web/src/components/brand/iconRegistry.test.tsx`
**Commit:** 5ad371fa
**Applied fix:** in production, when a staff icon is missing and `label` is set, the empty box gets `role="img"` and `aria-label` and no `aria-hidden`. Without a label it stays hidden, as before.
**Test (red first):** "keeps the label on the empty box in production" failed before the fix (`role` was null). `iconRegistry.test.tsx` and `Icon.test.tsx`: 110 passed after.

### IN-09: The quote slot's rules line was hard-coded

**Files modified:** `web/src/modules/public/components/QuotePhotoSlot.tsx`, `web/src/modules/public/components/QuoteFormPhotos.test.tsx`, `web/src/modules/public/hooks/useQuoteTicket.ts`, `web/src/modules/public/quotePhotos.ts`, `web/src/utils/images.ts`, `web/src/utils/fileSize.ts` (new)
**Commit:** 5b452dba
**Applied fix (first bullet):**
- Before the first tap, the slot reads the `limits` it already receives. The line under Choose Photos, which is its description since D-143, shows the ticket's numbers once the ticket is read, and the built-in ones until then.
- The built-in limits are now one constant, `BUILT_IN_PHOTO_LIMITS`, next to `QuotePhotoLimits`, and `QUOTE_PHOTO_RULES` spreads it.
- `sizeText` and `fileSizeText` moved to `utils/fileSize.ts`, and `images.ts` re-exports them, the same split as `calendarDate.ts`. Importing `images.ts` would have pulled the photo code into the form's first download.
- Second bullet: no change, by D-150. Take Photo stays unlinked.

**Test (red first):** "builds the photo rules line before any tap from the limits the form's ticket carries" uses a ticket with 3 photos and 4 MB. It failed before the fix, with the line still reading 10 MB and 5. After the fix, 15 related files (QuoteForm, QuoteFormPhotos, QuotePhotoPicker, ContactPage, quote scenario, quotePhotos, quotePhotoKit, useQuoteTicket, images, admin OrderPhotoPicker and PhotoSlot, layout and no-long-dash tests) all passed, 346 tests.
**Size:** `npm --prefix web run build:budget` (a build, no server) shows the Quote form at **44.96 of 45.00 KB**, up from 44.61 KB before this change (measured on the same tree with the change taken out). Contact is 147.05 of 150 KB (was 147.04) and Privacy is 146.66 KB (unchanged). The budget passes, but the Quote form now has only 0.04 KB of room. See the note for the owner below.

### IN-10: A release checklist test added nothing, and the anchor helper differed from GitHub

**Files modified:** `tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs`
**Commit:** 23082c05
**Applied fix:** `NothingIsMarkedDoneWithoutTheOwnersReportedResult` is removed, because the two row tests above it already cover it. `NotAnchorCharacter` is now `[^\p{L}\p{M}\p{Nd} _\-]`, so letters in any script, digits, `_`, `-` and spaces stay, as GitHub keeps them.
**Test (red first):** `TheAnchorFollowsGitHubsRules` is now a theory. It has the old heading plus `### Set Maintenance__Key (step 1)` and `## Café hours`, and the two new rows failed before the fix. All 13 release checklist tests passed after.

## Accepted by the owner

### IN-06: The Performance waiver has no lower limit

**File:** `web/scripts/lighthouse-assert.mjs:43`, `web/scripts/lighthouse-assert.mjs:115`
**Outcome:** accepted by owner (D-149, owner, 2026-12-05). No floor: the Performance score stays report-only as D-133 set it. No code change.

## Note for the owner

1. **IN-09 size (no decision needed now):** the Quote form download is 44.96 of its 45.00 KB budget after IN-09 (+0.35 KB). The next feature on the quote form will probably go over. Options: A) keep it as is and decide when that happens (recommended: the budget passes today and the line now matches the server); B) take IN-09 back out and keep the fixed "10 MB, 5" line, which wins back 0.35 KB; C) raise the Quote form budget, which is your call under PERF-01.

Seen while fixing, not changed (out of scope):
- The drill's Orders count still includes every row (the Orders page plus Deleted Orders, D-132). This is unchanged and correct by D-132. Only Users moved to a filtered count.

## Verification

All checks ran in this worktree, the branch's own working tree, so they can be repeated from it. No dev server, Playwright or e2e run was started, and no full suite was run. No database was used: the drill and checklist tests read files only, so `CSPS_TEST_SQL` was not set.

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*RestoreDrillScriptTests*" --filter-class "*ReleaseChecklistDocTests*"`: total 38, failed 0, succeeded 38. The build showed no warnings.
- PowerShell parser on `Restore-BackupDrill.ps1`: 0 parse errors.
- Vitest (targeted): WR-02 tests 6 passed; IN-08 `iconRegistry` and `Icon` 110 passed; IN-09 15 related files, 346 passed; `no-long-dash.node.test.ts` and `source-layout.node.test.ts` passed.
- `npm --prefix web run lint` (`--max-warnings 0`): exit 0, after the last change. `npm --prefix web run typecheck`: exit 0. Prettier `--check` on every changed web file: clean.
- `npm --prefix web run build:budget`: every budget ok (see IN-09 for the numbers).
- e2e spec edits (WR-03, IN-03, IN-04, IN-05, and the new fixture self-test): type-checked, linted and Prettier-checked only. **Not run in a browser.** The next `@keyboard-flows` and `@fixture` runs are their first real runs.
- Warnings in total: 0.
- Left running: nothing. The one long command (the full lint) ran in the background and finished with exit 0.

---

_Fixed: 2026-12-05T04:30:00-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1 (waves 9 and 10)_

# Phase 14: Code Review Fix Report (wave 8)

*Created: 2026-12-02T17:00:00-06:00 · Updated: 2026-12-02T17:01:00-06:00*

**Fixed at:** 2026-12-02
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md` (wave 8, gap plans 14-37, 14-39 and 14-41, diff `b00f244a..be5b3b87`)
**Iteration:** 1 (wave 8). The wave 7 report follows below, unchanged; the frontmatter above counts wave 8 only.

**Summary:**
- Findings in scope: 13 (WR-01 to WR-04, IN-01 to IN-09)
- Fixed: 12
- Skipped: 1 (IN-09, waiting on the owner by the orchestrator's instruction)
- Accepted by the owner: 0
- Every finding has an outcome below. No owner ruling was needed for the fixes. While they ran, the owner ruled **D-122** on IN-09 (commit 52efaf51, `14-CONTEXT.md`), and then D-123 and D-124 on the two follow-up questions below, so the next free ruling number is **D-125**.

Work ran in the phase worktree (`.claude/worktrees/p14`, branch `gsd/phase-14-hardening-release-readiness`), with no extra worktree, branch switch, merge or push. Each fix is one commit, staged by path. Before each commit, `gitleaks git --staged` found no leaks, and the added lines were read for local paths, emails, hosts, connection strings and long dashes. No package, version, schema, trigger or application SQL changed. The only SQL touched is the owner-run runbook query, and both of its blocks are SELECT only.

## Outcomes

| Finding | Outcome | Commit |
|---|---|---|
| WR-01 | fixed: requires human verification (the sweep now skips files the job would refuse) | 66f61929 |
| WR-02 | fixed: requires human verification (parser rule) | 372210a6 |
| WR-03 | fixed | d1ba44d3 |
| WR-04 | fixed | 8092ecc2 |
| IN-01 | fixed: requires human verification (the folder rule now refuses more) | a343dde9 |
| IN-02 | fixed | 8cf4e60d |
| IN-03 | fixed | 0b0ac5b0 |
| IN-04 | fixed | 66a3c9d3 |
| IN-05 | fixed | faf7cccd |
| IN-06 | fixed | 857d9b8e |
| IN-07 | fixed | 023494b5 |
| IN-08 | fixed | 6e8e11fa |
| IN-09 | skipped: waiting on owner (now ruled D-122, to be built in a new gap plan) | none |

Commit order differs from the table in two places. IN-08 (planning notes only) was committed while the WR-04 browser run was going. IN-05 went before IN-04, because IN-04 adds a second query block and IN-05 makes the test read every block.

## Fixed Issues

### WR-01: The stray sweep queued files the removal job will always refuse

**Files modified:** `src/Csps.Application/Maintenance/StraySweepJob.cs`, `tests/Csps.Application.UnitTests/Maintenance/StraySweepJobTests.cs`
**Commit:** 66f61929
**Applied fix:** the sweep keeps its folder prefix check and also asks `PublicIds.IsInOwnFolder`, the same question the removal job asks. A stored file with an empty, `.` or `..` part, or a trailing slash, is never queued and never takes a place under the 50-per-run cap.
**Test (red first):** `AStrayTheRemovalJobWouldRefuseIsNeverQueued`, four cases (`csps-test/quotes//x`, `/./x`, `/../x`, `x/`). All four failed before the fix (the refused id was sent to the inventory and queued). All 46 sweep tests pass after.
**Why human verification:** such a file is now left in storage by both jobs, and no run line counts it. That is the safe direction (nothing is removed), but see the owner question below.

### WR-02: The pip parser joined a comment line that ends in a backslash

**Files modified:** `tests/Csps.ArchitectureTests/PackagePins.cs`, `tests/Csps.ArchitectureTests/DependencyRegistryTests.cs`
**Commit:** 372210a6
**Applied fix:** whole comment lines are dropped before backslash continuations are joined, as pip does. A pin after `# note \` is now read and must meet the registry gate.
**Test (red first):** `ReadPipRequirementsKeepsAPinThatFollowsACommentEndingInABackslash` failed before the fix (the pin was dropped). All 83 registry tests pass after, including the read of the real `requirements.txt`.
**Why human verification:** an inline comment that ends in a backslash (`pkg==1 # note \`) still joins the next line. pip does the same (it only refuses to join whole comment lines), so the reader still matches pip there.

### WR-03: `budgets.md` still reported the fixed layout shift, and `e2e.md` did not list the spec

**Files modified:** `docs/web/budgets.md`, `docs/web/e2e.md`, `tests/Csps.ArchitectureTests/WebFontDocsTests.cs` (new)
**Commit:** d1ba44d3
**Applied fix:** `budgets.md` has a note under the 14-39 table, "Plan 14-41 (D-121) removed Arial Narrow from the Barlow fallback face. CLS is now 0.0011 on `/products` and 0.0009 on `/contact`", with the cause in one sentence. The older "0.041 / 0.043, as in Phase 11" line points to that note. `e2e.md` lists `@layout-shift` in its Tags table: what the spec does, that only a PC with Arial Narrow can see the old shift, and which check holds on CI. Both `Updated` stamps changed.
**Test (red first):** `WebFontDocsTests` (two tests) failed before the doc change.

### WR-04: The layout-shift guard failed only on a PC with Arial Narrow, and its last read was one-shot

**Files modified:** `web/e2e/layout-shift.spec.ts`, `docs/web/e2e.md`
**Commit:** 8092ecc2
**Applied fix:**
- Each case reads the page's `Barlow Condensed Fallback` @font-face rule from the stylesheets (also inside `@layer` or `@media`), requires exactly one, and fails if its `src` lists Arial Narrow. This fails in every engine on every machine.
- "The display font has loaded" is now `expect.poll`, not one read after `networkidle`.
- The header comment says which part can fail where: the face check everywhere, the position check only where Arial Narrow is installed, the layout-shift entries only on Chromium. The `e2e.md` row says the same.

**Test (red first):** with `local("Arial Narrow")` put back in `base.css` for the run only, `npm --prefix web run e2e -- --grep @layout-shift --project chromium` gave 4 failed, each on the new face check ("the Barlow fallback face lists no Arial Narrow (D-121)"). `base.css` was then restored with `git checkout` and the same command gave 4 passed (22.8 s). Prettier only rewrapped lines after the green run.

### IN-01: `IsInOwnFolder` was a deny-list

**Files modified:** `src/Csps.Application/Images/PublicIds.cs`, `tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs`
**Commit:** a343dde9
**Applied fix:** every part after the folder must start with an ASCII letter or digit and hold only ASCII letters, digits, `.`, `_` and `-`. Every id the app makes (Guid parts, lowercase base32 names, lowercase area names) still passes, so the check only refuses more.
**Test (red first):** `APartWithACharacterOutsideTheAllowListIsNotInTheOwnFolders`, nine cases (`%2e%2e`, `..\x`, `a\b`, a space part, a space inside, a tab, `.hidden`, `-x`, `café`). All nine failed before the fix. One accept case (`csps/quotes/AbC/x_y-z.1`) was added. The 126 PublicIds, sweep and removal job tests pass after.
**Why human verification:** a live queue row with such an id would now stay queued as `outside-folder` instead of being removed. No app path makes such an id, and that is the safe direction.

### IN-02: `subset_fonts.py --check` skipped `fonts.json`, and the stylesheet reader had no guards

**Files modified:** `tools/fonts/subset_fonts.py`, `tools/fonts/test_subset_fonts.py` (new), `docs/web/budgets.md`
**Commit:** 8cf4e60d
**Applied fix:**
- `--check` now compares every built file, `fonts.json` included, and fails on any file in the fonts folder that the build does not make. Before the change, a fresh `fonts.json` was checked to be byte-equal to the committed one.
- A face whose `src` is not `url(./files/<name>.woff2)` (lowercase letters, digits and `-` only, so no `..`), or that has no `unicode-range`, stops with a plain `subset_fonts:` message instead of a traceback.
- `budgets.md` says what `--check` covers and how to run the new tests.

**Test (red first):** `tools/fonts/.venv/Scripts/python -I -B -m unittest discover -s tools/fonts`: 7 tests, 5 errors and 1 failure before the fix (`stale_files` missing, `AttributeError`, `KeyError`, and a `..` path accepted). 7 passed after. The real `--check` then printed "all 8 files, fonts.json included, match a fresh build and the folder holds nothing else". The tests use the Python standard library only; no package was added.

### IN-03: The registry parser accepted a hash of any length

**Files modified:** `tests/Csps.ArchitectureTests/PackagePins.cs`, `tests/Csps.ArchitectureTests/DependencyRegistryTests.cs`
**Commit:** 0b0ac5b0
**Applied fix:** the pattern needs exactly 64 lowercase hex characters per hash. The test samples use one clearly fake 64-character value (`0123456789abcdef` four times).
**Test (red first):** new refuse cases for a 1, 63 and 65-character hash and a short second hash. All four failed before the fix. All 87 registry tests pass after, including the real `requirements.txt`.

### IN-04: The runbook count step had three soft spots

**Files modified:** `docs/operations/maintenance.md`, `tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs`
**Commit:** 66a3c9d3
**Applied fix:**
- "When" now starts: "The 2026-11-26 release already holds the fix." If runs have happened since, the backlog is already going out, so skip the query and read the run summaries.
- A second, optional SELECT counts every queued row by folder with no `LastFailureCode` filter. The text says why (rows not tried yet, or failed with another code, also go) and that the same run can add up to 50 stray files, counted on their own line.
- The body says "the fix of 2026-11-26" instead of "13-27" and "Phases 11 and 13". The heading keeps "(14 D-84)".

**Tests (red first):** `TheCountStepNamesTheReleaseAndWhenToSkipTheQuery`, `TheCountStepHasAnOptionalQueryOfEveryQueuedRowByFolder` and `TheCountStepBodyUsesNoInternalNames` failed before the doc change; all 9 runbook tests pass after. Both blocks are SELECT only, checked by the IN-05 test.

### IN-05: The runbook test read only the first `sql` block

**Files modified:** `tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs`
**Commit:** faf7cccd
**Applied fix:** the test reads every fenced block in the count step, whatever its language tag, and each must start with SELECT and hold no write keyword. The content checks (table, filter, GROUP BY) stay on the first block.
**Test (red first):** `TheBlockReaderReturnsEveryFencedBlockWhateverItsLanguage` (a SELECT, then a DELETE in a `sql` block, then an UPDATE in an untagged block) did not build before the new reader existed; it passes after, with both writes found.

### IN-06: `no-long-dash.node.test.ts` read binary font files as UTF-8

**Files modified:** `web/src/test/no-long-dash.node.test.ts`
**Commit:** 857d9b8e
**Applied fix:** files ending in `.woff2`, `.woff`, `.ttf`, `.otf`, `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.avif` or `.ico` are skipped. `OFL.txt` is still read.
**Test (red first):** a new case requires no `.woff2` in the scanned list and `assets/fonts/OFL.txt` in it. It failed before the fix (the six font files were listed); both tests pass after.

### IN-07: Test comments narrated review history (OR-2)

**Files modified:** `tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs`, `tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs`
**Commit:** 023494b5
**Applied fix:** the four comments now say what the test pins, for example "The orders prefix ends with a slash, so csps never matches csps-dev." No finding ids or "moved from" text remain in them.
**Test:** none written: a comment-only change has no behavior to fail. The 80 tests in the two classes pass after it.

### IN-08: Two planning notes said "done" while an owner step was still open

**Files modified:** `.planning/phases/999.9-owner-items-parked-during-phase-13-execution/DECISIONS.md`, `.planning/phases/13-quote-inquiries/13-REVIEW-W12.md`
**Commit:** 6e8e11fa
**Applied fix:** P13-BL-35 and the W12 IN-06 row say "built; owner still has to run the count before the first live run". P13-BL-36 says "WR-01 and IN-01 to IN-05 done; notes 2 and 4 not built". Only the status words and the `updated` stamps changed. The W12 file's title-line stamp had not followed its frontmatter, so both now carry the same time.
**Test:** none written: planning notes are not read by any test.

## Skipped Issues

### IN-09: The Barlow fallback still has no face for Android phones (not verified)

**File:** `web/src/ui/base.css` (the "Barlow Condensed Fallback" face)
**Reason:** waiting on owner, by the orchestrator's instruction. The review's fix is a question for the owner, and the face's numbers must not be guessed, so nothing was changed here. The owner has since answered: **D-122** (owner, 2026-12-02, commit 52efaf51) says to measure a second Barlow Condensed stand-in face against Roboto and add it to the fallback chain, with the same layout-shift re-check as plan 14-41, in a new gap plan.
**Original issue:** after D-121 the face lists `local("Arial")`, `local("Liberation Sans")` and `local("Arimo")`, which are probably not on a stock Android phone, so the headline there may first show in the generic sans at full size and shift when Barlow loads (R-33 is about the first paint on phones).

## Questions for the owner

1. **IN-09 (Android fallback):** answered as D-122 while this pass ran. Nothing to ask; the gap plan that builds it is still to be made. When it lands, the WR-04 face check in `layout-shift.spec.ts` (exactly one `Barlow Condensed Fallback` face) will need to allow the second face.
2. **WR-01 follow-up:** a stored file whose id the removal job refuses is now left alone by both jobs, and no run line shows it. A: leave it so (recommended: app-made ids never look like this). B: add a run line that counts such files, so the owner can remove them by hand in Cloudinary. **Answered: A, leave it so (D-123, owner, 2026-12-02).**
3. **IN-02 follow-up:** the new `tools/fonts/test_subset_fonts.py` runs only by hand with the font tool folder, like the script itself. A: keep it so (recommended: no CI change, and the tool only runs when a font package changes). B: run it in CI, which would need Python and the pinned fontTools there. **Answered: A, keep it manual (D-124, owner, 2026-12-02).**

Seen while fixing, not changed (out of scope):
- `docs/web/e2e.md`'s Tags table misses about 36 tags that specs use (for example `@dashboard`, `@money`, `@orders-*`, `@users-*`). Only `@layout-shift` was added here.
- `PhotoRemovalRunbookTests.TheStillFailingRowSplitsTheActionByCode` repeats one assertion line. It is harmless and was left as is.

## Verification

All checks ran in this worktree (`.claude/worktrees/p14`), the branch's own working tree, so they can be repeated from it. Before the browser runs, netstat showed nothing listening on 5180, 5115, 7028 or 5199, and the preflight showed those ports free and no dev or test process. The e2e runner seeded only `CSPS_E2E` on `(localdb)\MSSQLLocalDB`. `CSPS_TEST_SQL=localdb` was set on the .NET test commands only. No full web or e2e suite was run.

- `dotnet test --project tests/Csps.Application.UnitTests` (whole project): total 3549, failed 0, succeeded 3549, skipped 0.
- `dotnet test --project tests/Csps.ArchitectureTests` (whole project): total 560, failed 0, succeeded 560, skipped 0.
- `dotnet build --no-incremental` of both test projects (which also builds `Csps.Application`): 0 warnings, 0 errors each.
- `npm --prefix web run e2e -- --grep @layout-shift --project chromium`: 4 passed (red run first, see WR-04).
- `tools/fonts/.venv/Scripts/python -I -B -m unittest discover -s tools/fonts`: 7 tests, OK. `subset_fonts.py --check`: exit 0.
- Web, after the last web change: `npm run lint` (`--max-warnings 0`): exit 0. `npm run typecheck`: exit 0. `npm run format:check`: "All matched files use Prettier code style!". Vitest on `no-long-dash.node.test.ts`, `font-metrics.test.ts` and `fonts-subset.test.ts`: 3 files, 54 tests passed.
- Warnings in total: 0.
- Left running: nothing I started. Both browser runs ended and stopped their host, and no project port was in use at the end.

---

_Fixed: 2026-12-02T16:54:00-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1 (wave 8)_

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
