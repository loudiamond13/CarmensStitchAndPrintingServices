---
phase: 14-hardening-release-readiness
plan: 14-10
created: "2026-11-28T03:12:00-06:00"
updated: "2026-12-01T09:40:00-06:00"
---

# Phase 14 review pack (14 D-26)

*Created: 2026-11-28T03:12:00-06:00 · Updated: 2026-12-01T09:40:00-06:00*

Status: ruled on 2026-11-28. The owner answered "Approve all (Recommended)", so every item takes option A. See Rulings and Builds chosen at the end.

Items: 50. Closed already: 23 (21 STATE lines and 2 parked entries). Excluded: 9 (8 STATE lines and 1 parked entry).
STATE had 101 open `- [ ]` lines; every one is named below.

You may answer "approve all recommendations" or rule item by item (for example "R-03 option B, rest approved").

## How to use this pack

- Every item is one choice. Option A is always Claude's recommendation, and the reason is one line under it.
- Nothing here is decided yet. Your answers become dated rulings numbered from 14 D-49. Items marked "keep as built" close with no work. Items that need work are listed with their files and the test that proves them, so they can be planned.
- "STATE L123" means line 123 of `.planning/STATE.md` (the open `- [ ]` item that this pack closes). Every one of the 101 open STATE lines is placed in one of the three lists: Items, Closed already, or Excluded. A line may also be named again in a second item that depends on it.
- Pictures: the screenshot tool (`npm --prefix web run review`) was tried on 2026-11-28 and did not make the admin pictures. R-30 says what happened. No screenshot is committed anywhere. Where an item says "look at", the check is on your dev site.
- Items that came from the Phase 14 plans (14-03 to 14-09, 14-11) are R-37 to R-50. The wave 1 gate flake is in R-20, and the wave 1 review fix note (WR-01) is in R-48.
- Parked backlog files (`999.5`, `999.7`, `999.9`): most entries there are "built as the recommended option". They are in R-32, with the few that need a real answer pulled out into their own items.

## Items

### R-01 Order photo list: looks and wording (six points)

**Source:** STATE L1009 (09-08), UI-SPEC W5.
**What it is:** The photo list on an order was built with choices the spec left open: (1) Move left, Move right and Edit description are outlined icon buttons; Delete and Remove are the quiet red button. (2) On a phone no drag grip is drawn. (3) In a read-only list (Completed or Cancelled), a file that has not uploaded yet keeps its Remove button. (4) On a narrow card, "Choose Photos" wraps under "Take Photo" (one row only when the card is 318 px or wider inside). (5) The photo list is not covered by the look-equality test, so only your eyes check it at 390, 820 and 1440 px. (6) Two first-load flakes in the accessibility e2e were re-run alone.
**Options:**
- A (recommended): keep points 1 to 4 as built; you look at the list at 390, 820 and 1440 px on your dev site; point 6 is re-run alone inside the full e2e (R-21, R-22).
- B: make the move and edit buttons quiet (ghost) like Delete.
- C: hide Remove for a file that has not uploaded in a read-only list.

**Recommendation:** A, because the spec only fixes the 44 px size, every point is a look choice, and nothing is wrong or unsafe.
**If chosen we build:** A: nothing. B: `web/src/modules/admin/components/OrderPhotosCard` button variants and their tests. C: the read-only branch of the same card and its test.

### R-02 Footer Legal row fails the look-equality test

**Source:** STATE L1064 (12-13), UI-SPEC W5.
**What it is:** `npm run parity -- --grep @layouts-public` has 6 failed rows because the approved reference footer has no Legal row, and `web/visual/intentional-differences.ts` has no entry kind for an added element.
**Options:**
- A (recommended): add an "inserted element" exception kind, so the real footer stays under test.
- B: hide the Legal row in the dev preview.
- C: allow a pixel tolerance.

**Recommendation:** A, because the real footer stays tested and only the one honest difference is named.
**If chosen we build:** A: `web/visual/intentional-differences.ts` (new kind) and the parity runner that reads it, with a test that the six rows pass and an unlisted extra element still fails. Plan: gap.

### R-03 Staff Login link target size at 390 px

**Source:** STATE L1065 (12-13), UI-SPEC W5.
**What it is:** One axe target-size finding on the Staff Login link at 390 px showed in the parity run but not in single-page probes. It looks like a scroll effect of the test harness. The project rule is a 44 px hit area.
**Options:**
- A (recommended): measure the link in a real browser at 390 px; if the hit area is under 44 px, give it the existing `hitAreaClasses` with no change to its look.
- B: leave it, because it was not seen on its own.

**Recommendation:** A, because the 44 px rule already requires it and the fix does not change the look.
**If chosen we build:** `web/src/modules/public/components/SiteFooter.tsx` (Staff Login link) only if the measurement is under 44 px; test: a Playwright target-size check at 390 px. Plan: 14-18 (it already runs the browser sweeps).

### R-04 Two document slips in the Phase 12 UI spec

**Source:** STATE L1066 (12-13), UI-SPEC W5.
**What it is:** (1) CB1 says Cookie Settings opens with nothing ticked, but a later row says it opens on the old choice. The cookie bar was removed in Phase 12.1 (D-54, D-59), so this is moot. (2) The Visitor Stats hint says "13 months" in the spec but "about 13 months" in the code (D-36).
**Options:**
- A (recommended): mark (1) as no longer needed; fix the one hint wording in the document only.
- B: leave both documents as they are.

**Recommendation:** A, because it removes a trap for the next reader and changes no screen.
**If chosen we build:** `.planning/phases/12-consent-analytics-legal/12-UI-SPEC.md` (two edits, timestamps updated). Test: a grep in the review. Plan: gap.

### R-05 Map card notes

**Source:** STATE L1082 (12-20), UI-SPEC W5.
**What it is:** (1) After "Always show maps?" the status line stayed until the page changed. That button was removed in Phase 12.1, so this point is gone. (2) The status line takes focus and shows the default focus ring.
**Options:**
- A (recommended): leave (2) as built; close (1) as gone.
- B: remove the focus ring on the status line.

**Recommendation:** A, because moving focus to the status line is how a screen reader hears it, and the ring shows keyboard users where they are.
**If chosen we build:** A: nothing. B: the map card status line style and its focus test.

### R-06 /gallery Lighthouse score on the dev database, and notes

**Source:** STATE L1085 and L1088 (12-24), UI-SPEC W5, 14 D-05.
**What it is:** The Lighthouse gate scored /gallery at 0.91 to 0.94 on `CSPS_Dev` because the gallery's biggest picture is a real Cloudinary photo. On seeded `CSPS_E2E` every page scored 0.95 to 0.97. Notes in L1088: the consent test and the focus-walk note refer to the removed cookie bar (gone); two test-only waits were added for 320 px and WebKit.
**Options:**
- A (recommended): run the gate host on seeded `CSPS_E2E`, as plan 11-36 did. The live D-05 audit (plan 14-20 and 14-27) then checks the real photos, and a shortfall caused by the host goes to you with evidence.
- B: keep `CSPS_Dev` and plan a Gallery photo speed fix.
- C: accept the miss for now.

**Recommendation:** A, because the dev database has an unrealistic photo and the live audit is the real test.
**If chosen we build:** A: `web/scripts/lighthouse.mjs` host database setting and its test (small tooling change). Plan: gap.

### R-07 Visitor Stats trend chart choices

**Source:** STATE L1091 (12-25), UI-SPEC W5.
**What it is:** (1) The card title was "Visits over time" but shows page views. It already reads "Page views over time" (`web/src/modules/admin/visitorStatsCopy.ts` line 64), so (1) is done. (2) Day labels are at least 44 px apart instead of "every other label". (3) On small counts, the scale top under 10 is not yet raised to the next even number. (4) Keyboard focus in the chart starts on the oldest day or month.
**Options:**
- A (recommended): keep (2) and (4) as built; build (3) so the middle line is a whole count.
- B: keep all four as built.

**Recommendation:** A, because (3) stops a half-visit line, and the other two follow the reading order and phone width.
**If chosen we build:** the scale function behind `web/src/modules/admin/components/VisitorTrendCard.tsx` and a unit test with counts 1 to 9. Plan: gap.

### R-08 Component showcase choices

**Source:** STATE L1101 (12-29), UI-SPEC W5.
**What it is:** (1) Showcase section names "Visitor stats" and "Cookies and legal". (2) A trigger labelled "Cookie Settings: GPC". (3) These parts live in the showcase, not `/dev/public`. (4) The cleared demo showed the Clear wording. The cookie bar and Clear were removed in 12.1.
**Options:**
- A (recommended): keep as built; retire any showcase part that only exists for the removed cookie bar.
- B: split into one section per phase.

**Recommendation:** A, because the showcase is dev only and the removed parts have no use.
**If chosen we build:** A: remove leftover consent demos from the showcase if any are found, with the showcase test updated. Plan: gap (only if a leftover is found; otherwise nothing).

### R-09 Visitor Stats choices still standing after Phase 12.1

**Source:** STATE L1073 (12-18), L1087 (12-23), L1100 (12-28), L1104 (12-30), L1118 and L1119 (12.1-08).
**What it is:** (a) A visit written after its Manila day was rolled up is never counted; a day with no visits writes no rows, so the read treats a missing day as zero. (b) If the business-day call fails while a custom range is chosen, the cards stay loading: show an error. (c) The CSV export has no rate limit (the stats read has none), and the download link is freed 10 seconds after the click. (d) Back and Forward across a trip to the Dashboard is tested; a range change replaces the history entry (UI spec). (e) The Page views card keeps the old third-of-row grid. (f) "No pages were opened in these dates." is executor wording. Points about browsers, sources, devices and page speed are gone with 12.1 (see Closed already).
**Options:**
- A (recommended): keep (a), (c), (d), (e), (f) as built. For (b), check on the live-like dev site that an error shows; build it only if it does not.
- B: change the wording (f) to a line you give.

**Recommendation:** A, because these are small, low-risk and tested, and 12.1 made the page much simpler.
**If chosen we build:** (b) only if missing: `web/src/modules/admin/pages/VisitorStatsPage.tsx` error state and a test that a failed business-day call shows an error. Plan: gap (only if needed).

### R-10 Unused cursor row in the maintenance table

**Source:** STATE L1111 (12.1-03).
**What it is:** The `analytics-retention` row in the maintenance cursors table is no longer read, but `AnalyticsRetentionJob.cs` still names the job (JobName `analytics-retention`).
**Options:**
- A (recommended): leave it. Removing it is a data change.
- B: remove it in a migration.

**Recommendation:** A, because it is harmless and a data removal is a one-way door.
**If chosen we build:** A: nothing.

### R-11 Phase 9 wording written by the executor

**Source:** STATE L1003, L1006, L1007, L1011, L1015, L1019 (09-01, 09-05, 09-06, 09-11, 09-14, 09-16).
**What it is:** Sentences the plans did not supply: "Choose a photo to upload."; "The photo couldn't be saved. Try again."; the over-size message built from the setting ("{file} is over 10 MB. Choose a smaller photo."); "The expired request keys could not be removed."; the count line "Expired request keys removed: {n}" that adds two kinds of key; "The job failed. Check the server log." with the job's technical name as a label; the upload limit message "Too many uploads right now. Wait a minute, then try again."; the leave-dialog line "1 photo hasn't uploaded yet. If you leave now, it's lost."; "Couldn't check this photo. Check your connection, then try again."; "The server didn't accept this photo."; and the server's "Photos can be at most 25 megapixels."
**Options:**
- A (recommended): approve all as built.
- B: name the sentences you want changed.

**Recommendation:** A, because they are short, plain and shown rarely; changing any is one constant.
**If chosen we build:** A: nothing.

### R-12 Wording when a draft photo is removed

**Source:** STATE L1027 (09-21).
**What it is:** Removing a draft photo is announced as "Photo deleted. N photos left." A draft was never saved, so "removed" is more exact.
**Options:**
- A (recommended): change the line to "Photo removed. N photos left."
- B: keep it.

**Recommendation:** A, because it is a one-word fix of a screen reader announcement.
**If chosen we build:** `web/src/modules/admin/orderPhotosCopy.ts` and its tests (`Photo deleted` search). Plan: gap.

### R-13 Phase 9 behavior choices built as recommended

**Source:** STATE L1005, L1010, L1017, L1022, L1025, L1026, L1031, L1034, L1036, L1041 (09-02, 09-10, 09-15, 09-17, 09-20, 09-18, 09-23, 09-27, 09-28, 09-30).
**What it is:** Photo size fallbacks and caps (09-02); HEIC turn numbers (no action); cut-off files are refused and Android HDR or animated PNGs lose extras (09-15); invites and reset links are removed 7 days after expiry and sessions after 1 day (09-17); a move that changes the cover writes two audit rows and the description audit row holds the text (09-20); no finer 2x picture sizes (09-18); the e2e host lifts the photo upload limit, production keeps 30 per 10 minutes (09-23); the description length uses UTF-16 like the server (09-27, fixed); the removal job refuses files outside `orders/` and releases rows it did not reach (09-28); earlier specs find an order by its number (09-30, test only).
**Options:**
- A (recommended): keep all as built.
- B: name any you want changed.

**Recommendation:** A, because each was built as its own plan recommended and is covered by tests.
**If chosen we build:** A: nothing.

### R-14 Two logic changes from the Phase 7 code review

**Source:** STATE L988 and L989 (07 review: DOM-WR-04, APO-WR-01).
**What it is:** (1) Edits on an order re-check only the fields they change. The overpayment, discount and refund caps still run on every edit. A legacy order with no due date still needs one on edit, unlike a missing contact number. (2) A deadlock inside the duplicate-request guard now answers 409 "busy" instead of 500.
**Options:**
- A (recommended): confirm both as built.
- B: ask for changes.

**Recommendation:** A, because tests (`OrderLegacyEditTests`, `LegacyEditHandlerTests`) pin both and they were reviewed.
**If chosen we build:** A: nothing.

### R-15 Order audit lines: who is the current payer, receiver or refunder

**Source:** STATE L991 (APX-IN-01, owner confirmed 2026-10-29 for the Phase 8 UI review).
**What it is:** An "order created" line does not show the total. An "expense changed", "payment changed" or "refund changed" line says who changed it ("Payer changed" with both names, `web/src/modules/admin/auditCopy.ts`) but not the current payer, receiver or refunder.
**Options:**
- A (recommended): keep as built; the history already shows who changed it.
- B: add the total to "order created" and the current person to the other lines.

**Recommendation:** A, because the money is shown on the order itself and extra audit detail has no use case yet.
**If chosen we build:** A: nothing. B: the audit detail writers in `src/Csps.Application` for orders, `auditCopy.ts`, and tests for each line.

### R-16 Two-minute wait after a crash in the duplicate-request guard

**Source:** STATE L981 (06-21, D-50), UI-SPEC W5.
**What it is:** If the app stops in the middle of a request, a retry with the same key answers "This request is already being processed" for up to 2 minutes.
**Options:**
- A (recommended): keep 2 minutes.
- B: shorten to about 30 seconds (a slow request could start twice).

**Recommendation:** A, because nothing is lost or saved twice either way, and the wait is rare.
**If chosen we build:** A: nothing. B: `IdempotencyGate.ClaimLease` (one constant) and its test.

### R-17 Log a cancelled request as cancelled, not as a server error

**Source:** STATE L976 (06 D-59 quick task), UI-SPEC W5.
**What it is:** A request the browser cancels (a `TaskCanceledException`, for example `GET /api/v1/staff` in `StaffDirectory.ListActiveStaffAsync`) is logged as an Error with status 500, though no one saw a 500. This floods the log and could hide a real error.
**Options:**
- A (recommended): fix it now.
- B: leave it.

**Recommendation:** A, because a log that cries "500" for a closed tab hides real errors, and the fix is small.
**If chosen we build:** the request logging or exception handling in `src/Csps.Server` (find where `OperationCanceledException` is caught) so a cancelled request logs as Information with status 499, and a test that a cancelled call writes no Error. Plan: gap.

### R-18 Rare 500 when two accounts are created with the same email at once

**Source:** STATE L998 (Phase 5 code, seen on CI 2026-10-31).
**What it is:** `CreateUserEndpointTests.TwoCreatesWithTheSameEmailSent...` once got `[Created, InternalServerError]`. A real user could see "Something went wrong". The server exception was not logged in CI. Likely a deadlock on the insert or a violation on another path.
**Options:**
- A (recommended): a short debug plan: log the exception in the test host, then map the race to the email field error.
- B: accept as a rare flake.

**Recommendation:** A, because a 500 is never an acceptable answer and the guard for deadlocks already exists (`SqlErrors.DeadlockVictim` in `UserAccounts.cs`).
**If chosen we build:** `src/Csps.Infrastructure/Identity/UserAccounts.cs` (and the endpoint test); test: the existing race test 100 rounds with zero 500s. Plan: gap.

### R-19 Speed tests that fail only when the machine is busy

**Source:** STATE L1004 (09-01, `ExpenseListTimingTests` 300 ms p95) and L1018 (09-13, order list name search).
**What it is:** The 300 ms limits pass alone but fail under full-run load (357 ms, 316 ms). D-76 already ruled "keep 300 ms and re-run alone first".
**Options:**
- A (recommended): keep 300 ms; run them alone first, as the runbook says.
- B: allow a wider limit in CI only.
- C: run these tests only in CI.

**Recommendation:** A, because it matches your D-76 ruling and the limit is the real promise to users.
**If chosen we build:** A: nothing.

### R-20 Load flakes in full runs (recorded, each passes alone)

**Source:** STATE L1059, L1060, L1076, L1089, L1092, L1102, L1112, L1121, and the wave 1 gate in `14-WAVE-GATES.md`.
**What it is:** In full runs on a busy machine, some tests fail and pass alone. The one that matters: `AuthorizationMatrixTests.ParallelCallersEachGetTheirOwnStatus` got a 500 again in the wave 1 gate (`DbUpdateConcurrencyException` in `TestingSiteContentSeeder.ResetAsync`, a test-only seeder race). Web ones: `OrderFormPage`, `GalleryPage`, `EditUserPanel`, `OrderItemModal`, `PublicLayout`, and others.
**Options:**
- A (recommended): watch in later gates; if `ParallelCallersEachGetTheirOwnStatus` repeats, fix the test-only seeder race in plan 14-18 or a gap plan. Every other flake is re-run alone and recorded, never loosened.
- B: fix the seeder race now.
- C: accept all as flakes.

**Recommendation:** A, because the seeder is test-only code and it failed once in this phase, so a fix now would be a guess.
**If chosen we build:** B: `TestingSiteContentSeeder.ResetAsync` concurrency handling and a test running the parallel callers 20 times. Plan: gap.

### R-21 Firefox logs an aborted font download and the e2e guard fails the test

**Source:** STATE L1053 (12-31), L1104 point 2 (12-30), `P11-BL-55` in `999.7`; 14 D-25 blocker.
**What it is:** Firefox sometimes logs `downloadable font: download failed ... status=2152398850` for a cancelled Archivo font request, and the console guard then fails whatever test is running. Tests pass alone.
**Options:**
- A (recommended): let the Firefox console guard ignore exactly that message, for Firefox only, with the same limits as the WebKit rule D-111.
- B: preload that font (adds bytes to every page).
- C: leave it and re-run on failure.

**Recommendation:** A, because a cancelled font fetch is not an app error and A changes no page.
**If chosen we build:** the console guard in `web/e2e` (the shared fixture that fails tests on console errors) and a test that other Firefox console errors still fail. Plan: 14-18.

### R-22 Showcase page and other waits too short when the machine is busy (WebKit, iPhone)

**Source:** STATE L1054 (12-31), L1040 and L1132 (09-30, 12.1 gate), `P9-BL-10` and `P11-BL-56` in the parked files, 14-11 item (o).
**What it is:** `/dev/components` takes 7 to 8 seconds to show in WebKit under load, and several 5 second waits fail: showcase h1 in `expenses-sweep` and the shell sweep, the iPhone D-05 `@a11y-rulings` case taking 7 to 8 minutes, the motion 350 ms sample, and `orders-sweep` UIC-70. Other e2e files still splice `JSON.stringify` into page code (`expenses-sweep`, `fixtures.ts`, `fixture-selftest`, `focus.ts`); if CodeQL flags them, use the function-plus-argument pattern from plan 14-11.
**Options:**
- A (recommended): give the showcase waits the same 30 seconds as `openDeleteOrder`; let plan 14-18 speed up or split the slow D-05 case. Nothing is skipped or loosened.
- B: move the Order photos cases to their own dev page, so the showcase page is small again (needs a small plan: a new dev page adds a chunk).
- C: run WebKit and iPhone with fewer workers.

**Recommendation:** A, because it is test-only and fast, and B stays open if A is not enough.
**If chosen we build:** the waits in `web/e2e/expenses-sweep.spec.ts`, the shell sweep and the showcase helper; test: the same cases pass in a full WebKit and iPhone run. Plan: 14-18.

### R-23 Contact page: the quote form message box and the contact bar

**Source:** 14-11 item (n) (a real failure for 14-18).
**What it is:** In `public-sweep`, "Contact at 390 px" and "Contact at 1440 px" tabbing fail alone on WebKit and iPhone. At 390 px the quote form's message box (textarea) sits partly under the contact bar; at 1440 px it sits partly outside the window.
**Options:**
- A (recommended): plan 14-18 finds the cause first. If the fix changes the Contact page (scroll padding or spacing), you see before and after pictures first.
- B: skip those two cases.

**Recommendation:** A, because it is a real defect a keyboard user would meet, and the page is an approved one.
**If chosen we build:** the Contact page spacing or scroll padding only if the cause is there, with the `public-sweep` Contact cases as the test. Plan: 14-18.

### R-24 `dotnet build -c Release` fails with 27 errors in two test projects

**Source:** STATE L1104 (12-30 note), `deferred-items.md`.
**What it is:** Tests that use Testing-only image types do not compile in a Release build. Not re-checked in this plan.
**Options:**
- A (recommended): exclude those tests from Release builds in a small follow-up, after re-checking that it still fails.
- B: leave it, because CI only publishes the Server in Release.

**Recommendation:** A, because a release gate that runs a full Release build would fail for a test-only reason.
**If chosen we build:** the two test project files (a Release exclusion) and a Release build of `Csps.slnx` with zero errors as the test. Plan: gap.

### R-25 Stale Vitest cache hides new test files

**Source:** STATE L1099 (tooling follow-up).
**What it is:** `web/node_modules/.vitest-cache` keeps an old file list, so a newly added scenario group file is not seen until the cache is deleted.
**Options:**
- A (recommended): clear that cache at the start of `verify`.
- B: stop caching the scenario glob.
- C: leave it.

**Recommendation:** A, because it is a one-line script change that stops a silent skip.
**If chosen we build:** `web/package.json` (the `verify` script) or `web/scripts` helper; test: add a scenario file and see it run on the first `verify`. Plan: gap.

### R-26 Public JavaScript size: very little room left

**Source:** STATE L1067, L1079, L1084, L1095 (12 waves), 14-06 note, `P11-BL-24` in `999.7`.
**What it is:** After plan 14-06 the Privacy page is 149.90 KB of the 150 KB limit (0.10 KB left). Any change that touches the public entry chunk must pass `npm --prefix web run build:budget` before and after. The limit is never moved (D-42). Public pages also grew 0.02 KB per admin plan, cause not traced.
**Options:**
- A (recommended): keep the limit and the rule; when a plan needs room it stops and asks you.
- B: plan a small task to regroup the shared public code so every page gets about 1 KB back (also covers the 0.02 KB growth).

**Recommendation:** A, because nothing planned in Phase 14 touches the public entry, and B is cheap to start later if a fix such as R-23 needs room.
**If chosen we build:** B: the shared public chunks in `web/vite.config.ts` and the entry code; test: `build:budget` with at least 1 KB spare on the tightest row. Plan: gap.

### R-27 Newtonsoft.Json version in tools and tests (package rule)

**Source:** STATE L1023 (09-19) and L1029 (09-25).
**What it is:** CloudinaryDotNet 1.29.3 locked Newtonsoft.Json 13.0.3 (MIT, no known issue) in 10 test and tool lock files; the live app keeps 13.0.4. The tool lock files also carry 30 extra framework entries, the same as every tool.
**Options:**
- A (recommended): pin 13.0.4 centrally (one `PackageVersion` line and a `docs/dependencies.json` record), so every project uses the version already approved.
- B: approve 13.0.3 for tests and tools as is.

**Recommendation:** A, because it uses the version you already approved and makes one version everywhere.
**If chosen we build:** `Directory.Packages.props`, `docs/dependencies.json`, lock files (restored); test: `DependencyRegistryTests`. It is not a new package, but I will still show the exact version check before installing. Plan: gap.

### R-28 Live setup and device checks that only you can do

**Source:** STATE L1012 (09-12), L1016 and L1021 (09-15, 09-16), L1024 (09-22), L1030 (09-25); `P9-BL-04`, `P9-BL-05`, `P11-BL-21`; the Phase 13 live checks at the top of STATE Pending Todos.
**What it is:** (1) Set `MAINTENANCE_KEY` (GitHub secret) and `Maintenance__Key` (host) to the same 32+ character value; check `SITE_ORIGIN`; press Run now once after the merge. (2) Run the Cloudinary setup command once (`--check` first), including the 21 Phase 11 picture sizes (`docs/operations/cloudinary-setup.md`). (3) Real phone: a real iPhone HEIC with a location shows upright and without its location; "Take Photo" opens the camera and a 12 MP photo uploads; an Android JPEG's location is gone. (4) The Phase 13 live checks (Quote alerts address, Send Test Email, first public Gallery photo, no CSP error on a phone).
**Options:**
- A (recommended): add all of these as numbered steps to the release checklist (`docs/operations/release-gates.md`) and the device pass in plan 14-28, so they are done once, in order, and recorded.
- B: keep them in STATE only.

**Recommendation:** A, because they block "nothing open at release" and a checklist is the place you will look.
**If chosen we build:** `docs/web/release-gates.md` and `docs/operations/a11y-manual-passes.md` (new steps), with `OperationsRunbookTests` or `A11yManualRecordTests` updated. Plan: gap.

### R-29 Information-only lines (no action)

**Source:** STATE L1013, L1032, L1033, L1048, L1049, L1077, L1129.
**What it is:** A tooling note from wave 3 (no action); commit sign-off lines that name the model that ran (`Claude Sonnet 5.5`) instead of the line you asked for in 09-24, 12-03, 12-04, 12-16, 12-19, 12-20; a running host probe that locked one build folder (wave 6 only, closed when the probe was stopped); one `npx` command that may have fetched `eslint` into the npm cache (no project file changed); 12.1-15 now takes the CSV file name from the server header.
**Options:**
- A (recommended): accept all. History is not rewritten.
- B: ask for one to be changed.

**Recommendation:** A, because each is accurate, harmless and already recorded.
**If chosen we build:** A: nothing.

### R-30 The owner screenshot tool (`npm --prefix web run review`)

**Source:** STATE L978 (Phase 6 visual check), L1039 (09-30), `P11-BL-54`.
**What it is:** This plan ran the tool on 2026-11-28 after the preflight (ports free, no other project's processes). Result: the first attempt stopped at the build, because the e2e build measured over the size limits (public 207 to 218 KB, admin 306 KB). The same e2e build run by hand right after measured fine, and the second attempt built. This is the same unexplained build figure that STATE L1039 recorded on 2026-11-04. The second attempt took the three public Home pictures (390, 820, 1440 px, in the git-ignored `artifacts/owner-review/shots`), then stopped: it waited 30 seconds for the admin "Dashboard" heading and timed out, because the seed found no signed-in Admin or Manager ("CompanyExpenses skipped"). So no admin picture exists, and the tool never reached the old Phase 2 "wording changes" section. No picture is committed. The tool covers only the older phases and has no screen for Phases 10 to 13.
**Options:**
- A (recommended): for this pack, you look at the screens on your dev site (steps in each item); retire the stale Phase 2 "wording changes" section of the tool; add the Phase 11 to 13 screens only if you want a picture set.
- B: rebuild the tool's sections so it covers Phases 10 to 13 and the Phase 14 offline and update screens.
- C: stop using the tool.

**Recommendation:** A, because the live site and your dev site are the real check, and a picture set for old phases costs a lot for little.
**If chosen we build:** `web/scripts/owner-review.mjs` (the Phase 2 section removed) and its unit test. Plan: gap.

### R-31 Maintenance key: only `main` can read it

**Source:** `P9-BL-01` in `999.5`.
**What it is:** The Maintenance workflow checks the branch, but only stops an accidental run. Anyone who can push a branch can edit the workflow file and read the repository secret. The real guard is a GitHub environment that only `main` can use.
**Options:**
- A (recommended): in GitHub create the `maintenance` environment with "Deployment branches: main only", move `MAINTENANCE_KEY` into it, and add `environment: maintenance` to the job.
- B: keep as is. The docs say the guard stops only accidents.

**Recommendation:** A, because the repository is public and the key can reach the live maintenance endpoint.
**If chosen we build:** `.github/workflows/maintenance.yml` (one line) and `docs/operations/maintenance.md`; test: the workflow-structure test for `maintenance.yml`. You do the GitHub setting. Plan: gap.

### R-32 The parked backlog files: built as recommended

**Source:** `999.5` (`P9-BL-02`, `-03`, `-07`; `-08` recorded flakes), `999.7` (57 open entries `P11-BL-01` to `-63`), `999.9` (the Phase 13 entries; 33 already carry your answer "accepted as built", D-47 in `13-CONTEXT.md`).
**What it is:** Phase 9 and Phase 11 entries (lease 10 minutes, the 100 MP wording, rare JPEG and WebP extras, and 57 Phase 11 wording and layout choices), each "built as option A". Pulled out into their own items: `P9-BL-01` (R-31), `P9-BL-04` and `-05` and `P11-BL-21` (R-28), `P9-BL-06` (R-35), `P9-BL-10`, `P11-BL-55` to `-58` (R-21, R-22, R-20), `P11-BL-24` (R-26), `P11-BL-43` and `-44` (R-33), `P11-BL-48` (R-34), and the Phase 13 ones in R-36. `P9-BL-09` (merge the Phase 9 PR) is done: PR #23, commit `a7c40cf2`.
**Options:**
- A (recommended): approve every remaining entry as built.
- B: name entries to change (the files list them with their options).

**Recommendation:** A, because each was built as its plan recommended, tests cover them, and you passed the Phase 11 and 13 UAT.
**If chosen we build:** A: nothing.

### R-33 Slow first view and layout shift on public pages

**Source:** `P11-BL-43` and `P11-BL-44` in `999.7`, 14 D-05.
**What it is:** Every public page loaded in more than 2.0 s on the largest picture (Home about 2.35 s, Products 2.1 to 2.5 s, Gallery 2.3 s, Contact 2.1 to 2.6 s). The font files could be cut down to the characters the site uses; this needs a font tool (for example fontTools, MIT) with the usual package check and your yes. Layout shift is 0.041 on /products and 0.043 on /contact against the 0.05 limit, the same in every run.
**Options:**
- A (recommended): run the font follow-up (with the package check shown to you first) and a small task to find and stop the shift, before the D-05 live Lighthouse audit.
- B: leave both; LCP stays report-only and the shift stays under the limit.

**Recommendation:** A, because 14 D-05 needs 95 or more on the live site, and an early fix beats a failed audit.
**If chosen we build:** font files and the build step (after your yes on the tool) and the two page layouts; tests: Lighthouse on `CSPS_E2E` (see R-06) with LCP under 2.0 s and CLS under 0.05. Plan: gap.

### R-34 Screen reader names: lightbox tap zones, Show password, code screen

**Source:** 14-09 item (h), `P11-BL-48` in `999.7`.
**What it is:** (1) The two gallery viewer tap zones are named "Previous photo" and "Next photo" but move between gallery items; the desktop buttons say "image". (2) The Show password button changes its name and also sets pressed, so a reader may say "Hide password, pressed". (3) On the code screen focus lands in the first digit box, so the heading "Check your email" is skipped.
**Options:**
- A (recommended): rename (1) to "Previous image" and "Next image" now; for (2) and (3) you listen at steps 1.5 and 1.9 of the NVDA pass (plan 14-28) and decide there.
- B: keep all as built.
- C: decide all three after the NVDA pass.

**Recommendation:** A, because (1) is a clear mismatch with the buttons, while (2) and (3) are only judged by listening.
**If chosen we build:** `web/src/modules/public/copy.ts` and `GalleryLightbox.test.tsx` for (1). Plan: gap. For (2) and (3), a separate plan after plan 14-28 if you ask for it.

### R-35 Accepted risks from the Phase 9 security audit

**Source:** `P9-BL-06` in `999.5`.
**What it is:** `09-SECURITY.md` has 0 open threats and 5 accepted risks (AR-09-01 to AR-09-05) that need your yes. (The two Phase 13 accepted risks already carry your answer, D-47.)
**Options:**
- A (recommended): read the five at the security checklist signing (plan 14-29) and sign them with it.
- B: sign them now.

**Recommendation:** A, because one signing sitting covers all, and plan 14-25 copies them into the checklist.
**If chosen we build:** plan 14-25 adds a row for AR-09-01 to AR-09-05 in `docs/operations/security-review.md`. Plan: gap.

### R-36 Phase 13 leftovers that are open

**Source:** `P13-BL-35`, `-36`, `-39`, `-40` in `999.9`.
**What it is:** (1) After the first live deploy, the first maintenance run removes every queued photo that failed as `outside-folder`, with no preview; Cloudinary removals cannot be undone. (2) Runbook wording: the "Photo removals still failing" row says press Run now for every code, which never clears an `outside-folder` row; plus 5 small code and wording follow-ups. (3) Empty `quotes/{id}` folders stay in Cloudinary (no data in them). (4) Add a done note to ruling D-45 in `13-CONTEXT.md`.
**Options:**
- A (recommended): add one deploy checklist step to count the `outside-folder` queue rows by folder (read-only look) before the first run; fix the runbook row; leave empty folders; add the D-45 done note; fold the small follow-ups into the Phase 13 code review fix.
- B: accept all as they are.

**Recommendation:** A, because (1) is a one-way delete, and the other parts are one-line documents.
**If chosen we build:** `docs/web/release-gates.md`, `docs/operations/maintenance.md` (row), `.planning/phases/13-quote-inquiries/13-CONTEXT.md` (note). Test: `OperationsRunbookTests`. Plan: gap.

### R-37 CodeQL alerts: closure can only be confirmed on GitHub

**Source:** plan 14-03 (web.config alerts 14 to 19 and 23), plan 14-11 (alert 3, test code).
**What it is:** The fixes are in code, but only a CodeQL run on the pull request shows whether the alerts close. The web.config query may ignore the header (RESEARCH A7). Nothing was dismissed.
**Options:**
- A (recommended): check the alerts on the pull request run. If a web.config alert stays open, bring it to you (do not dismiss it). If alert 3 stays open, dismiss it as test-only code with a written reason, with your yes.
- B: dismiss any alert that stays open as a false positive.

**Recommendation:** A, because the web.config alerts guard real headers, while alert 3 is only test code.
**If chosen we build:** nothing in code. The alert table is copied into the security checklist by plan 14-25.

### R-38 Does each security review sentence describe its control well?

**Source:** plan 14-05, coverage item D4.
**What it is:** `docs/operations/security-review.md` has a row for each of the 25 CWE and 20 ATT&CK items. A test proves that the named files exist and every row has evidence, but not that each sentence describes the control well. Rows 6 and 21 rest on route-level tests; the ZAP scan adds outside evidence later.
**Options:**
- A (recommended): you read the document once when you sign the checklist (plan 14-29) and name any sentence that reads wrong.
- B: ask for an independent second review of the sentences first.

**Recommendation:** A, because you sign it anyway and it costs nothing extra.
**If chosen we build:** A: nothing.

### R-39 Page fades do not run in Firefox

**Source:** plan 14-06 (14 D-48).
**What it is:** The fade between pages runs only in Chromium-engine browsers (Chrome, Edge, Opera). Firefox also gets no fade, because the engine check is `navigator.userAgentData`, which only Chromium has. Safari and iPhone get none by design. The page just changes at once there.
**Options:**
- A (recommended): keep as ruled in D-48.
- B: add a different check so Firefox also fades.

**Recommendation:** A, because a fade is only a polish, D-48 chose Chromium-only, and Firefox has no stable same-page transition support to rely on.
**If chosen we build:** A: nothing. B: the check in `web/src/core/routes/viewTransitionGuard.ts` and its tests.

### R-40 Two media spinners stop fully under reduced motion

**Source:** RESEARCH Q12, 14 D-30.
**What it is:** The spinners in `media.recipe.ts` and `orderPhotos.recipe.ts` stop completely under reduced motion, while D-30 keeps the button spinner's slow turn (one turn per 2.4 s).
**Options:**
- A (recommended): keep as built. D-30 names only the loading spinner of buttons.
- B: give those two spinners the same slow turn.

**Recommendation:** A, because they sit on pictures and a still ring is calmer.
**If chosen we build:** A: nothing. B: the two recipe files and a motion test.

### R-41 The pinned Web Deploy certificate must also be trusted by Node

**Source:** 14 D-39, plan 14-21.
**What it is:** The deploy check now keeps normal certificate validation on and also compares the SHA-256 pin. If the host's certificate is not trusted by Node (for example a self-signed one), the deploy stops with a plain message and nothing is deployed. Before, the pin alone allowed it.
**Options:**
- A (recommended): accept this. If the host's certificate is not trusted, you fix the certificate or tell me and we plan a safer way. The deploy never turns validation off.
- B: allow a named exception for one host (a weaker check).

**Recommendation:** A, because it closes the CodeQL high alert in code (D-39) and a deploy that stops is safe.
**If chosen we build:** A: plan 14-21 writes the consequence into `docs/operations/deploy.md`. Nothing more.

### R-42 Redeploying an older release needs a ZAP run on that release first

**Source:** 14 D-38, plan 14-21.
**What it is:** `deploy.mjs` refuses to deploy a commit unless a successful `zap.yml` run exists for that exact commit. A release from before this gate has none. To redeploy it, run `zap.yml` on its tag first.
**Options:**
- A (recommended): keep the rule. Run `zap.yml` on the tag first; the kill switch plan 14-21 adds is for emergencies only.
- B: skip the check for releases older than this phase.

**Recommendation:** A, because a rollback is when you most want the scan, and the extra run is a few minutes.
**If chosen we build:** A: the step in `docs/operations/deploy.md` (plan 14-21).

### R-43 When the first CI ZAP run happens before release

**Source:** plan 14-12, 14 D-02.
**What it is:** GitHub starts a `workflow_dispatch` workflow only once its file is on `main`. So the first CI ZAP run cannot happen before the merge, unless the file also runs on a pull request.
**Options:**
- A (recommended): also run `zap.yml` on a pull request that changes the ZAP files, so the first scan happens before the merge.
- B: keep D-02 as written (weekly and before each release) and run the first scan after the merge.

**Recommendation:** A, because it finds a broken scan setup before it reaches `main`, and runs only when the ZAP files change.
**If chosen we build:** `.github/workflows/zap.yml` (a `pull_request` trigger with a paths filter, still `contents: read`) and `ZapWorkflowTests` (triggers test updated). If plan 14-12 has not run yet, it is folded into that plan. Plan: gap.

### R-44 A quote request's name, phone, email and message cannot be corrected

**Source:** plan 14-07 item 1.
**What it is:** On any screen, only the status and notes change. The runbook offers a note, or delete and resend the form with the person's yes.
**Options:**
- A (recommended): leave as is.
- B: build a Manager edit.

**Recommendation:** A, because corrections are rare and the workaround is safe; an edit is its own change with its own audit rules.
**If chosen we build:** A: nothing. B: a Manager edit action, its audit line, screen and tests (its own phase item).

### R-45 No way to put the holding page up on its own

**Source:** plan 14-07 item 2.
**What it is:** A breach is the one time the holding page is needed, and no workflow action puts it up. `deploy.yml` can only remove a stuck offline page (`online`).
**Options:**
- A (recommended): add a small `offline` action to the Deploy workflow.
- B: write down the host panel steps once you have checked them.

**Recommendation:** A, because it should not be improvised in a breach.
**If chosen we build:** `.github/workflows/deploy.yml` and `web/scripts/deploy.mjs` (the `offline` input), `docs/operations/breach-response.md`; tests: the workflow test and `deploy.mjs` unit test. Plan: gap.

### R-46 Two ways to unlock the only Manager

**Source:** plan 14-07 item 3, 14 D-20.
**What it is:** The one-off Manager unlock (D-20) and the `bootstrap-manager` command overlap when the only Manager is locked, because the bootstrap command also runs when no active Manager exists. `lockout.md` names both and leaves the choice to you.
**Options:**
- A (recommended): the reviewed one-off step (D-20) is preferred, because it keeps the existing account and its history; `bootstrap-manager` is the last resort.
- B: `bootstrap-manager` is preferred.

**Recommendation:** A, because it changes the least and the one-off step only runs after your yes.
**If chosen we build:** the one sentence in `docs/operations/lockout.md`. Plan: gap.

### R-47 Privacy law points in the breach runbook

**Source:** plan 14-07 item 4, RESEARCH A14.
**What it is:** The National Privacy Commission points in `breach-response.md` (the 72-hour notice and what to send) come from secondary sources. They stay marked "confirm with the NPC or an adviser".
**Options:**
- A (recommended): keep the marks until you or an adviser confirms them. I am not a lawyer.
- B: tell me they are confirmed, and I remove the marks.

**Recommendation:** A, because wrong legal text is worse than a visible "confirm" mark.
**If chosen we build:** A: nothing. B: remove the marks in `docs/operations/breach-response.md`.

### R-48 The restore drill has never run for real

**Source:** plan 14-08 item 1, `14-REVIEW-FIX.md` WR-01.
**What it is:** The drill script's restore, CHECKDB, receipt and `-Drop` paths have never run. Plan 14-17 is the first live run. The review fix changed the script's logic in WR-01 and WR-02; only the refusal path ran in a scratch copy.
**Options:**
- A (recommended): in plan 14-17, run it once on a small backup and read the receipt before trusting it. The WR-01 path gets a human check at that run.
- B: trust the tests only.

**Recommendation:** A, because it is your real backup data and the only real test of the script.
**If chosen we build:** nothing new. Plan 14-17 already runs it.

### R-49 What numbers the drill compares

**Source:** plan 14-08 item 2, RESEARCH Q9.
**What it is:** The runbook asks you to count Orders, Users and Quote Requests in the live admin. Which screens give an unfiltered total, and whether the Users list includes deactivated people, is unconfirmed. The script counts every `AspNetUsers` row.
**Options:**
- A (recommended): confirm the counting rule on the first run, then tighten `backup-restore.md` with the real screen names.
- B: tell me the rule now.

**Recommendation:** A, because the screens are only seen on your live site.
**If chosen we build:** `docs/operations/backup-restore.md` (screen names) after plan 14-17. Plan: gap.

### R-50 Rules for the screen reader and device passes

**Source:** plan 14-09 items (g), (i), (j), (k), (l).
**What it is:** (g) A Converted quote request cannot be marked Spam or deleted (14 D-10), so the live VoiceOver pass in flow 8 stops before Save Order and the request ends as Spam; the full conversion runs only on `CSPS_Dev` with NVDA. (i) Steps 1.15 to 1.17 follow UI-SPEC W2 and W3 and must be re-checked against the built update banner and offline screen before plan 14-28. (j) A signed record may keep "Not run" only with a reason. (k) The dev gallery has no photos, so plan 14-28 must prepare two or more shown orders with photos on `CSPS_Dev`. (l) Flow 2 step 2.9 changes your real password if run on the live site.
**Options:**
- A (recommended): keep (g) and (j) as written; do (i) and (k) as preparation inside plan 14-28; skip step 2.9 on live (use `CSPS_Dev`) unless you say you want to change your password then.
- B: run step 2.9 on live.

**Recommendation:** A, because it leaves no undeletable test data on the live site and no surprise password change.
**If chosen we build:** A: nothing now. Plan 14-28 handles (i), (k) and the step 2.9 note in `docs/operations/a11y-manual-passes.md`.

## Closed already

Each line below was open in STATE and is done by later work. Evidence is quoted. Nothing is hidden.

| STATE line | Item | Evidence |
|---|---|---|
| STATE L967 | "Any checkpoints, manual checks or package approvals that Phase 6 execution parks are added below this line." | A placeholder line with nothing to rule. Every Phase 6 item below it is ruled or listed here. |
| STATE L982 | Refunds on a soft-deleted order and money on hand (07-04, D-39) | Phase 10 plan 10-01 truth: a payment, refund or order expense on a soft-deleted order is not in the money-on-hand union (D-16, tests `DeletedOrder`, `DeletedExpense`). |
| STATE L993 | Phase 7.1 hand-off to reviews and joint ship | `07.1-SECURITY.md`, `07.1-VERIFICATION.md`, `07.1-REVIEW-DISPOSITION.md` exist; joint ship is PR #17, commit `ac0cff79` ("with the 7.1 legacy fit check"). |
| STATE L1014 | 09-14 upload deadlock | Commit `b0c8a4e4` (read committed snapshot through a migration so uploads stop deadlocking, D-P11-BL-35) and quick 261113-uj0. |
| STATE L1020 | 09-16 do not ship between 09-16 and 09-23 | Plan 09-23 wired the saved photo controls (`09-23-SUMMARY.md`); Phase 9 shipped as PR #23, commit `a7c40cf2`. |
| STATE L1050 | 12-04 "today" preset | The page offers five ranges only (`visitorStatsCopy.ts` `ranges`), no "today". |
| STATE L1051 | 12-31 and 12-09 clock slack on the consent cookie | The consent bar and cookie were deleted in Phase 12.1 (D-54, D-59). The budgets.md section about the bar was removed later, in commit `09c7f521`; see git history for it. |
| STATE L1074 | 12-16 CLS on iPhone | The speed reader was deleted in 12.1 (D-53, D-59, plan 12.1-01). The budgets.md line that said so was removed later, in commit `09c7f521`; see git history for it. |
| STATE L1075 | 12-17 narrow-screen Clear dialog | The Clear button was removed in 12.1 (plan 12.1-05). |
| STATE L1080 | 12-21 "today" range | Same as L1050: no "today" range on the page. |
| STATE L1081 | 12-21 daily bars count visits | The page counts page views (`visitorStatsCopy.ts`: "Page views over time"); the Visits cards were removed in 12.1-08 and 12.1-14. |
| STATE L1086 | `CSPS_Dev` one migration behind | Checked 2026-11-28 with a read-only query: the newest row in `CSPS_Dev` `__EFMigrationsHistory` is `20261124001102`, the same as the newest migration file (`AddQuoteRequestOrderLink`). |
| STATE L1094 | 12-26 stats lists choices | The browser, source and device lists were removed in 12.1; only "Most viewed pages" is left. Its empty line is in R-09 (f). |
| STATE L1097 | 12-27 page speed and states choices | Page speed was removed in 12.1 (no "Not measured" text in `web/src`). |
| STATE L1113 | Owed to later 12.1 plans (consent.spec, gpc.spec, budgets.md) | `web/e2e` has neither `consent.spec.ts` nor `gpc.spec.ts`; `docs/web/budgets.md` now says the speed reader and cookie bar are gone. |
| STATE L1115 | Do not ship before 12.1-10, 12.1-13, 12.1-17 | Privacy and Cookie wording approved (D-135, owner, 2026-11-21); 12.1 shipped with Phase 12 as PR #28, commit `189dad49`. |
| STATE L1116 | 12.1-05 visitor-stats journey cards | The Visits and Unique visitors cards were removed in 12.1-08 and 12.1-14. |
| STATE L1120 | `docs/web/budgets.md` is stale | `docs/web/budgets.md` lines 131 to 133 and 207 describe the removed cookie bar and speed reader. |
| STATE L1126 | 12.1-14 unused referrer constants | `ReferrerName.cs` now holds only `MaxLength`; the three constants are gone. |
| STATE L1127 | UI safety gate fired after wave 6 of 12.1 | D-78 says 12.1 reuses `12-UI-SPEC.md`, so the gate was a false positive; the same gate gave "no block" in the Phase 14 wave 1 gate (`14-WAVE-GATES.md`). |
| STATE L1131 | Before ship: secure-phase and ui-review for 12.1 | `12.1-SECURITY.md`, `12.1-UI-REVIEW.md`, `12.1-VERIFICATION.md`, `12.1-UAT.md` (status complete); shipped as PR #28. |
| P9-BL-09 (999.5) | Merge the Phase 9 PR | PR #23, commit `a7c40cf2`. |
| 999.9, 33 entries | Phase 13 backlog entries with an Answer | Each carries "accepted as built (owner, 2026-11-25, ruling D-47 in 13-CONTEXT.md, UAT test 19)". |

## Excluded (later work owns these)

| STATE line | Item | Owner of the work and why |
|---|---|---|
| STATE L977 | Phase 6 release day: apply `csps-migrations.sql`, then press Run | The release steps in `docs/operations/deploy.md`, run by the owner at the Phase 17 cutover (CUT-01). It is a release day action, not a choice. |
| STATE L979 | Phase 17 legacy import carry-forward: imported staff need the first sign-in mark | Phase 17 (cutover) plan; recorded in `docs/api/company-expenses.md`. |
| STATE L1008 | 09-07 non-production hosts must set `Cloudinary__RootFolder=csps-dev`; photo test route | The route part was resolved by plan 09-09. The host setting is carried by the Phase 17 cutover and runbook plans (D-07). |
| STATE L1040 | 09-30 full e2e not green | 14 D-25 and plan 14-18 (the Firefox and WebKit fixes, R-21 to R-23). |
| STATE L1043 | D-51 database backups are manual | 14 D-26 excludes it. The automated backup is chosen before the Phase 17 cutover (CUT-01). |
| STATE L1047 | 12-01 live Gallery photo (moved to Phase 13) | Phase 13 live checks (step 3) at the top of STATE Pending Todos; they are in R-28. |
| STATE L1069 | 12-13 and 12-15 Firefox and WebKit e2e still owed | 14 D-25 and plan 14-26 (full suite on every browser project). |
| STATE L1132 | 12.1 final gate: full e2e not green | 14 D-25 and plan 14-18. Of its stable failures, plan 14-11 made the iPhone `@dialog-fit`, the `@shell full bleed admin` and the iPhone `@site-content-business` cases green alone and in the full iPhone and WebKit runs; the rest are R-21 to R-23. |
| `P13-BL-42` (999.9) | Dependabot alert: minimatch below 11.0.1, dev tools only | Plan 14-14 (14 D-35, audit exceptions). |

## Rulings

The owner's answer, word for word (2026-11-28): "Approve all (Recommended)". Every item R-01 to R-50 takes option A, Claude's recommendation. All builds are planned in Phase 14 before release.

Each line ends with its state. Closed: kept as built, nothing to do. Carried: an existing plan or gate owns the check. Build: listed under Builds chosen.

- 14 D-49 (R-01): keep points 1 to 4 of the order photo list as built; point 6 is re-run alone inside the full e2e (R-21, R-22). You look at the list at 390, 820 and 1440 px on your dev site. (owner, 2026-11-28) Closed.
- 14 D-50 (R-02): add an "inserted element" exception kind to the look-equality test, so the real footer stays under test. (owner, 2026-11-28) Build.
- 14 D-51 (R-03): measure the Staff Login link at 390 px in a real browser; if its hit area is under 44 px, give it the existing `hitAreaClasses` with no change to its look. (owner, 2026-11-28) Build.
- 14 D-52 (R-04): mark CB1 as no longer needed and fix the Visitor Stats hint wording in the Phase 12 UI spec only. (owner, 2026-11-28) Build.
- 14 D-53 (R-05): leave the map status line focus ring as built; close the "Always show maps?" point as gone. (owner, 2026-11-28) Closed.
- 14 D-54 (R-06): run the Lighthouse gate host on seeded `CSPS_E2E`; the live D-05 audit (plans 14-20 and 14-27) checks the real photos. (owner, 2026-11-28) Build.
- 14 D-55 (R-07): keep the day labels and the keyboard start as built; build the scale top so the middle line is a whole count under 10. (owner, 2026-11-28) Build.
- 14 D-56 (R-08): keep the showcase as built; retire any consent demo left only for the removed cookie bar, if one is found. (owner, 2026-11-28) Build, only if a leftover is found.
- 14 D-57 (R-09): keep points (a), (c), (d), (e) and (f) as built; for (b) check that an error shows when the business-day call fails, and build it only if it does not. (owner, 2026-11-28) Build, only if the error is missing.
- 14 D-58 (R-10): leave the unused `analytics-retention` cursor row; removing it is a data change. (owner, 2026-11-28) Closed.
- 14 D-59 (R-11): approve the Phase 9 executor wording as built. (owner, 2026-11-28) Closed.
- 14 D-60 (R-12): change the draft photo line to "Photo removed. N photos left." (owner, 2026-11-28) Build.
- 14 D-61 (R-13): keep the Phase 9 behavior choices as built. (owner, 2026-11-28) Closed.
- 14 D-62 (R-14): confirm the two Phase 7 logic changes as built. (owner, 2026-11-28) Closed.
- 14 D-63 (R-15): keep the order audit lines as built (no total, no current person). (owner, 2026-11-28) Closed.
- 14 D-64 (R-16): keep the 2 minute wait in the duplicate-request guard. (owner, 2026-11-28) Closed.
- 14 D-65 (R-17): log a cancelled request as Information with status 499, not as a 500 Error. (owner, 2026-11-28) Build.
- 14 D-66 (R-18): plan a short debug task: log the exception in the test host, then map the same-email create race to the email field error. (owner, 2026-11-28) Build.
- 14 D-67 (R-19): keep the 300 ms speed limits; run them alone first, as the runbook says (matches D-76). (owner, 2026-11-28) Closed.
- 14 D-68 (R-20): watch the load flakes in later gates; if `ParallelCallersEachGetTheirOwnStatus` repeats, fix the test-only seeder race; every other flake is re-run alone and recorded, never loosened. (owner, 2026-11-28) Carried by the later wave gates.
- 14 D-69 (R-21): the Firefox console guard ignores exactly the aborted font download line, for Firefox only, with the same limits as the WebKit rule D-111. (owner, 2026-11-28) Build.
- 14 D-70 (R-22): give the showcase waits the same 30 seconds as `openDeleteOrder`; plan 14-18 speeds up or splits the slow D-05 case; nothing is skipped or loosened. (owner, 2026-11-28) Build.
- 14 D-71 (R-23): plan 14-18 finds the cause of the Contact page tabbing failure first; any page change comes with before and after pictures for you. (owner, 2026-11-28) Build.
- 14 D-72 (R-24): after re-checking that it still fails, exclude the Testing-image tests from Release builds in a small follow-up. (owner, 2026-11-28) Build.
- 14 D-73 (R-25): clear the Vitest cache at the start of `verify`. (owner, 2026-11-28) Build.
- 14 D-74 (R-26): keep the public JavaScript limit and the rule that a plan needing room stops and asks you (D-42). (owner, 2026-11-28) Closed.
- 14 D-75 (R-27): pin Newtonsoft.Json 13.0.4 centrally. The exact version check is still shown to you before anything is installed. (owner, 2026-11-28) Build.
- 14 D-76 (R-28): add the live setup and device checks as numbered steps to the release checklist and the device pass in plan 14-28. (owner, 2026-11-28) Build.
- 14 D-77 (R-29): accept the information-only lines; history is not rewritten. (owner, 2026-11-28) Closed.
- 14 D-78 (R-30): you look at the screens on your dev site; retire the stale Phase 2 section of the screenshot tool. (owner, 2026-11-28) Build.
- 14 D-79 (R-31): create the `maintenance` GitHub environment limited to `main`, move `MAINTENANCE_KEY` into it and add `environment: maintenance` to the job. You do the GitHub setting. (owner, 2026-11-28) Build.
- 14 D-80 (R-32): approve every remaining parked backlog entry as built. (owner, 2026-11-28) Closed.
- 14 D-81 (R-33): run the font follow-up and a small task to find and stop the layout shift, before the D-05 live audit. The font tool still gets its package check and your yes before it is used. (owner, 2026-11-28) Build.
- 14 D-82 (R-34): rename the gallery viewer tap zones to "Previous image" and "Next image" now; decide Show password and the code screen focus at steps 1.5 and 1.9 of the NVDA pass. (owner, 2026-11-28) Build.
- 14 D-83 (R-35): read and sign AR-09-01 to AR-09-05 at the security checklist signing (plan 14-29); the checklist gets a row for each. (owner, 2026-11-28) Build.
- 14 D-84 (R-36): add a deploy checklist step to count the `outside-folder` queue rows before the first run; fix the runbook row; leave empty folders; add the D-45 done note; fold the small follow-ups into the Phase 13 review fix. (owner, 2026-11-28) Build.
- 14 D-85 (R-37): check the CodeQL alerts on the pull request run; a web.config alert that stays open comes to you and is not dismissed; alert 3 may be dismissed as test-only code with a written reason and your yes. (owner, 2026-11-28) Carried by the pull request run and plan 14-25.
- 14 D-86 (R-38): you read the security review document once at the checklist signing (plan 14-29) and name any sentence that reads wrong. (owner, 2026-11-28) Carried by plan 14-29.
- 14 D-87 (R-39): keep page fades Chromium-engine only, as ruled in D-48. (owner, 2026-11-28) Closed.
- 14 D-88 (R-40): keep the two media spinners fully still under reduced motion. (owner, 2026-11-28) Closed.
- 14 D-89 (R-41): accept that the deploy stops if the host's certificate is not trusted by Node; validation is never turned off. (owner, 2026-11-28) Carried by plan 14-21 (`docs/operations/deploy.md`).
- 14 D-90 (R-42): keep the rule; redeploying an older release needs a `zap.yml` run on its tag first. (owner, 2026-11-28) Carried by plan 14-21 (`docs/operations/deploy.md`).
- 14 D-91 (R-43): also run `zap.yml` on a pull request that changes the ZAP files, so the first scan happens before the merge. (owner, 2026-11-28) Build.
- 14 D-92 (R-44): leave quote request contact details and message uncorrectable; the runbook workaround stays. (owner, 2026-11-28) Closed.
- 14 D-93 (R-45): add a small `offline` action to the Deploy workflow. (owner, 2026-11-28) Build.
- 14 D-94 (R-46): the reviewed one-off Manager unlock (D-20) is preferred; `bootstrap-manager` is the last resort. (owner, 2026-11-28) Build.
- 14 D-95 (R-47): keep the "confirm with the NPC or an adviser" marks until you or an adviser confirms them. (owner, 2026-11-28) Closed.
- 14 D-96 (R-48): in plan 14-17 run the restore drill once on a small backup and read the receipt before trusting it. (owner, 2026-11-28) Carried by plan 14-17.
- 14 D-97 (R-49): confirm the drill's counting rule on the first run, then tighten `backup-restore.md` with the real screen names. (owner, 2026-11-28) Build, after plan 14-17.
- 14 D-98 (R-50): keep (g) and (j) as written; do (i) and (k) inside plan 14-28; skip step 2.9 on live unless you say you want to change your password then. (owner, 2026-11-28) Carried by plan 14-28.

A second owner answer, word for word (2026-11-28), about plan 14-13 and not an R item: "Accept the bumps (Recommended)".

- 14 D-99 (14-13 lock-file bump approval): installing the approved vite-plugin-pwa 2.0.0 (D-46) moved 14 existing dev and build only packages to newer patch versions within their ranges: @babel/generator, helper-compilation-targets, helper-module-transforms, helper-string-parser, parser, traverse and types (7.29.13 or 7.29.14), @types/estree 1.0.10, baseline-browser-mapping 2.11.37, browserslist 4.29.5, caniuse-lite 1.0.30001826, electron-to-chromium 1.5.485, node-releases 2.0.64 and update-browserslist-db 1.3.4 (full list in `14-13-SUMMARY.md`). All were checked at least 14 days old with no install script. The owner accepts them. (owner, 2026-11-28)

Counts: 50 rulings, one per item. Closed 16 (R-01, R-05, R-10, R-11, R-13, R-14, R-15, R-16, R-19, R-26, R-29, R-32, R-39, R-40, R-44, R-47). Carried 7 (R-20, R-37, R-38, R-41, R-42, R-48, R-50). Build 27 (listed next).

## Builds chosen

Each line: the R number, the files, the test that proves it, and which plan carries it. Lines marked "only if" are conditional builds, planned so the check is done and the build happens only when the check finds the problem.

- R-02 (D-50): `web/visual/intentional-differences.ts` (new "inserted element" kind) and the parity runner that reads it; test: the six `@layouts-public` footer rows pass and an unlisted extra element still fails. Plan: 14-34
- R-03 (D-51): `web/src/modules/public/components/SiteFooter.tsx` (Staff Login link), only if the measured hit area at 390 px is under 44 px; test: a Playwright target-size check at 390 px. Plan: 14-18
- R-04 (D-52): `.planning/phases/12-consent-analytics-legal/12-UI-SPEC.md` (CB1 marked moot, hint wording "about 13 months", timestamps updated); test: a grep in the review. Plan: 14-36
- R-06 (D-54): `web/scripts/lighthouse.mjs` (host database setting: seeded `CSPS_E2E`) and its test. Plan: 14-36
- R-07 (D-55): the scale function behind `web/src/modules/admin/components/VisitorTrendCard.tsx`; test: a unit test with counts 1 to 9. Plan: 14-34
- R-08 (D-56): remove leftover consent demos from the component showcase, only if any are found; test: the showcase test updated. Plan: 14-34
- R-09 (D-57): `web/src/modules/admin/pages/VisitorStatsPage.tsx` error state for a failed business-day call, only if the check finds none; test: a failed business-day call shows an error. Plan: 14-34
- R-12 (D-60): `web/src/modules/admin/orderPhotosCopy.ts` ("Photo removed. N photos left.") and its tests (search for "Photo deleted"). Plan: 14-33
- R-17 (D-65): the request logging or exception handling in `src/Csps.Server` where `OperationCanceledException` is caught, so a cancelled request logs as Information with status 499; test: a cancelled call writes no Error. Plan: 14-31
- R-18 (D-66): `src/Csps.Infrastructure/Identity/UserAccounts.cs` and the endpoint test (log the exception in the test host, map the race to the email field error); test: the existing same-email race test run 100 rounds with zero 500s. Plan: 14-31
- R-21 (D-69): the console guard fixture in `web/e2e` (Firefox only, aborted status, same-origin `/assets/*.woff2`); test: fixture self-test that the line passes and other Firefox console errors still fail. Plan: 14-18
- R-22 (D-70): the 30 second waits in `web/e2e/expenses-sweep.spec.ts`, the shell sweep and the showcase helper, and the slow D-05 iPhone case; test: the same cases pass in a full WebKit and iPhone run. Plan: 14-18
- R-23 (D-71): the cause of the `public-sweep` Contact failure at 390 and 1440 px, then a Contact page spacing or scroll padding change only if the cause is there, with before and after pictures for the owner first; test: the `public-sweep` Contact cases on WebKit and iPhone. Plan: 14-18
- R-24 (D-72): the two test project files (Release exclusion for the Testing-image tests); test: a Release build of `Csps.slnx` with zero errors. Plan: 14-31
- R-25 (D-73): `web/package.json` (the `verify` script) or a `web/scripts` helper; test: add a scenario file and see it run on the first `verify`. Plan: 14-34
- R-27 (D-75): `Directory.Packages.props`, `docs/dependencies.json` and the restored lock files (Newtonsoft.Json 13.0.4, exact version check shown to the owner before install); test: `DependencyRegistryTests`. Plan: 14-32
- R-28 (D-76): `docs/web/release-gates.md` and `docs/operations/a11y-manual-passes.md` (new numbered steps: maintenance key, Cloudinary setup, real phone photo checks, Phase 13 live checks); test: `OperationsRunbookTests` or `A11yManualRecordTests` updated. Plan: 14-38
- R-30 (D-78): `web/scripts/owner-review.mjs` (the Phase 2 "wording changes" section removed) and its unit test. Plan: 14-34
- R-31 (D-79): `.github/workflows/maintenance.yml` (`environment: maintenance`) and `docs/operations/maintenance.md`; test: the workflow-structure test for `maintenance.yml`; the owner does the GitHub setting. Plan: 14-36
- R-33 (D-81): the font files and the build step (after the package check and the owner's yes on the tool) and the `/products` and `/contact` layouts; test: Lighthouse on seeded `CSPS_E2E` with LCP under 2.0 s and CLS under 0.05. Plan: 14-39, 14-41
- R-34 (D-82): `web/src/modules/public/copy.ts` ("Previous image", "Next image") and `GalleryLightbox.test.tsx`; (2) and (3) are decided after the NVDA pass and planned only if the owner asks. Plan: 14-33
- R-35 (D-83): a row for AR-09-01 to AR-09-05 in `docs/operations/security-review.md` (plan 14-25 copies the accepted risks into the checklist); test: the security review row test. Plan: 14-25
- R-36 (D-84): `docs/web/release-gates.md` (count step), `docs/operations/maintenance.md` (runbook row), `.planning/phases/13-quote-inquiries/13-CONTEXT.md` (D-45 done note); test: `OperationsRunbookTests`. Plan: 14-37
- R-43 (D-91): `.github/workflows/zap.yml` (a `pull_request` trigger with a paths filter, still `contents: read`) and `ZapWorkflowTests` (triggers test updated); plan 14-12 has not run yet, so this can be folded into it. Plan: 14-12
- R-45 (D-93): `.github/workflows/deploy.yml` and `web/scripts/deploy.mjs` (the `offline` input) and `docs/operations/breach-response.md`; test: the workflow test and the `deploy.mjs` unit test. Plan: 14-35
- R-46 (D-94): `docs/operations/lockout.md` (one sentence naming the one-off unlock as preferred); test: `OperationsRunbookTests`. Plan: 14-36
- R-49 (D-97): `docs/operations/backup-restore.md` (real screen names, after the first live drill in plan 14-17); test: `OperationsRunbookTests`. Plan: 14-40
- K-01 (D-103, raised by plan 14-21 after the pack): the CI package build step reads a repository variable (off by default) and sets `CSPS_PWA_SELF_DESTROY` for the web build; `deploy.md` says how to use it; test: the CI workflow shape test. Plan: 14-35

Next step before plan 14-26: plan every build marked gap with `/gsd-plan-phase 14 --gaps`, write its new plan id in place of gap on its line, add that id to the depends_on of plan 14-26 (and move plans 14-26 to 14-29 to later waves if a gap plan lands in wave 7 or later), then run those plans before 14-26. Plan 14-26 checks this first and stops if a build is missing.

