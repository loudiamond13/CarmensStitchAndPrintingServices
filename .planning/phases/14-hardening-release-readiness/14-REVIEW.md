---
phase: 14-hardening-release-readiness
created: 2026-12-02T09:45:00-06:00
updated: 2026-12-02T09:45:00-06:00
reviewed: 2026-12-02T09:45:00-06:00
depth: standard
scope: wave 8 (gap plans 14-37, 14-39, 14-41), diff b00f244a..HEAD
files_reviewed: 35
files_reviewed_list:
  - .gitignore
  - docs/dependencies.json
  - docs/dependencies.md
  - docs/operations/cloudinary-setup.md
  - docs/operations/maintenance.md
  - docs/web/budgets.md
  - src/Csps.Application/Images/PublicIds.cs
  - src/Csps.Application/Maintenance/StraySweepJob.cs
  - src/Csps.Infrastructure/Images/CloudinarySettings.cs
  - tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs
  - tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs
  - tests/Csps.ArchitectureTests/DependencyRegistryTests.cs
  - tests/Csps.ArchitectureTests/PackagePins.cs
  - tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs
  - tests/Csps.Infrastructure.IntegrationTests/Images/CloudinarySettingsTests.cs
  - tools/fonts/requirements.txt
  - tools/fonts/subset_fonts.py
  - web/e2e/fonts.spec.ts
  - web/e2e/layout-shift.spec.ts
  - web/scripts/font-metrics.mjs
  - web/scripts/font-metrics.test.ts
  - web/scripts/fonts-subset.test.ts
  - web/src/App.tsx
  - web/src/assets/fonts/OFL.txt
  - web/src/assets/fonts/archivo-latin-wght-normal.woff2
  - web/src/assets/fonts/archivo-peso-wght-normal.woff2
  - web/src/assets/fonts/barlow-condensed-latin-600-normal.woff2
  - web/src/assets/fonts/barlow-condensed-latin-700-normal.woff2
  - web/src/assets/fonts/barlow-condensed-latin-800-italic.woff2
  - web/src/assets/fonts/barlow-condensed-latin-800-normal.woff2
  - web/src/assets/fonts/fonts.json
  - web/src/dev/parity-main.tsx
  - web/src/ui/base.css
  - web/visual/reference/rulings.css
  - web/visual/reference/rulings.test.ts
findings:
  critical: 0
  warning: 4
  info: 9
  total: 13
status: issues_found
---

# Phase 14: Code Review Report (wave 8)

*Created: 2026-12-02T09:45:00-06:00 · Updated: 2026-12-02T09:45:00-06:00*

**Reviewed:** 2026-12-02T09:45:00-06:00
**Depth:** standard
**Files Reviewed:** 35 (plus the planning edits to `13-REVIEW-W12.md`, `13-CONTEXT.md`, `14-CONTEXT.md` and the 999.9 `DECISIONS.md`)
**Status:** issues_found

## Summary

Wave 8 holds three gap plans. 14-37 tightens the removal job's folder check and adds the runbook count step. 14-39 swaps the @fontsource stylesheets for cut-down brand fonts. 14-41 drops Arial Narrow from the Barlow fallback face.

Nothing here is a blocker. I read only and ran nothing (no tests, builds or Python), so every claim below comes from reading the code and the git history.

What I checked and found sound:

- **`IsInOwnFolder` only refuses more.** The new rule is the old prefix test plus "something after the folder" and "no empty, `.` or `..` part". Case and lookalike characters stay refused because the match is ordinal. The unit tests cover both directions: the refuse cases, and the accept cases for ids with a real name.
- **`CloudinarySettings.cs`.** Only the unused `OrdersPrefix` property is gone. Its two test cases moved to `PublicIdsTests`, and a grep finds no other user. No real cloud name or key appears anywhere in the diff.
- **`StraySweepJob.cs`.** The change is one comment.
- **The runbook count query.**
  - The SQL is a read-only `SELECT` against the right table (`ImageDeletions`) and the right columns (`PublicId`, `LastFailureCode`).
  - It is safe to paste. A `PublicId` with fewer than two slashes gives an empty folder name and no error.
  - It is a step the owner runs by hand, not app code.
  - The 2026-11-26 date is right: the tag `deploy-20261126195640-777a428` already holds `IsInOwnFolder` and the three-folder removal job.
  - The cron time is right: `17 19 * * *` UTC is 03:17 Manila.
- **Fonts.**
  - The pins are exact and hashed (two hashes for fonttools, one for brotli).
  - The script does no network fetch and builds every path from its own location.
  - `assetsInlineLimit: 0` in `vite.config.ts` stops the 1.3 KB peso file from becoming a `data:` URL, so `font-src 'self'` holds.
  - The preload pattern `archivo-latin-wght-normal-.*\.woff2$` still matches exactly one built file. The peso and latin-ext names do not match it.
  - The ranges in `base.css` match the manifest, and the test checks that the union of ranges equals what @fontsource covered. Only the peso sign moves, and it moves to the Archivo peso file.
  - `font-display: swap` is kept on every face.
  - The OFL text sits beside the files, and the binary files keep their copyright records (the script keeps all name records).
- **Dashes and private data.** No em or en dash in the new web code or comments. No emails, local paths or hosts in the new files.
- **No raw SQL in app code and no triggers.** The only SQL is the runbook's read-only query.

## Warnings

### WR-01: The stray sweep queues files the removal job will always refuse

**File:** `src/Csps.Application/Maintenance/StraySweepJob.cs:170` (with `src/Csps.Application/Images/PublicIds.cs:46-53`)
**Issue:** The sweep picks candidates with `StartsWith(folder)`. The removal job now uses `IsInOwnFolder`, which also refuses a bare folder and an empty, `.` or `..` part. A stray file in storage with such an id (for example `csps/quotes//x`) is queued by the sweep and uses up the 50-per-run cap. The removal job then fails it as `outside-folder` every run, so the run goes red ("Photo removals still failing") until the row has failed 5 times. The pin test `TheSweepListsExactlyTheFoldersTheRemovalJobAccepts` compares prefixes only, so it cannot see this gap. This is the same drift that review IN-01 meant to prevent, now one level deeper. Likelihood is low, since app-made ids never look like this, but the two jobs now disagree.
**Fix:** Make the sweep ask the same question as the job.

```csharp
var candidates = page.Entries
    .Where(entry => PublicIds.IsInOwnFolder(storage.RootFolder, entry.PublicId) && entry.CreatedAtUtc <= cutOff)
```

Keep the `folder` prefix check too if a pass must stay inside its own folder. Add a sweep test: a stray named `csps-test/quotes//x` is not queued.

### WR-02: The pip parser joins a comment line that ends in a backslash, so it can hide a pin

**File:** `tests/Csps.ArchitectureTests/PackagePins.cs:60`
**Issue:** `joined` replaces every `\` plus newline with a space before comments are removed. If a comment line ends in `\`, the next line (a real pin) joins the comment and is dropped silently. pip does not do this: it never joins a comment line. So a requirement that pip installs could escape the registry gate. The summary says the parser "fails closed", but this case fails open. The doc comment on the method promises that "any other line fails closed".
**Fix:** Strip comments per physical line first, then join continuations. Or skip a line that starts with `#` before joining.

```csharp
var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')
    .Select(l => l.TrimStart().StartsWith('#') ? string.Empty : l);
var joined = string.Join('\n', lines).Replace("\\\n", " ", StringComparison.Ordinal);
```

Add a test: `# note \` followed by `evil==1.0 --hash=sha256:...` must give the `evil` pin (or throw), and never drop it.

### WR-03: `budgets.md` still reports the layout shift that plan 14-41 fixed, and `e2e.md` does not list the new spec

**File:** `docs/web/budgets.md:292` and `docs/web/budgets.md:357-362` (the "CLS after" column); `docs/web/e2e.md` (no `@layout-shift` entry)
**Issue:** The 14-39 block says CLS is 0.0409 on `/products` and 0.0432 on `/contact`, and line 292 says the same "as in Phase 11". Plan 14-41 (D-121) then took those to 0.0011 and 0.0009. The plan 14-41 SUMMARY says it changed no doc, and `git diff` agrees: `budgets.md` has only the 14-39 block. A reader of `budgets.md` today would think the shift still exists and that the new guard is not needed. A grep of `docs`, `package.json`, `playwright.config.ts` and `.github` finds no mention of the new `@layout-shift` spec, so nobody can learn what it guards or why it holds fonts back.
**Fix:** In `budgets.md`, add one short note under the 14-39 table: "Plan 14-41 (D-121) removed Arial Narrow from the Barlow fallback face. CLS is now 0.0011 on /products and 0.0009 on /contact." In `docs/web/e2e.md`, add the spec: what it does (holds the font files, compares the block position before and after, reads layout-shift entries on Chromium) and the engines where it can fail (see WR-04). Update the `Updated` timestamps.

### WR-04: The layout-shift guard fails only on a PC that has Arial Narrow, and its last reads are one-shot

**File:** `web/e2e/layout-shift.spec.ts:84-100`
**Issue:**
1. The 14-41 SUMMARY says the new spec passed before the fix on WebKit, and that the ubuntu CI runner and phones have no Arial Narrow. So the spec went red only on Chromium on a Windows PC with Office fonts. If someone puts Arial Narrow back, CI (no Arial Narrow) and WebKit stay green, and the header comment ("fails if a shift comes back") overstates it. The `font-metrics.test.ts` pin on the face's `src` is the real guard on CI. That is fine, but the spec should say so, or add its own check.
2. `DISPLAY_FONT_LOADED` and the top reads are single evaluations after `networkidle`. `networkidle` fires after a 500 ms quiet period, not when font decoding ends. On a slow runner the "display font has loaded" assertion can read `false` and fail for no real reason. A retry is the normal tool for this.
**Fix:**
- Add a direct assertion that the page's `Barlow Condensed Fallback` face does not list Arial Narrow, read through `document.fonts` or `CSSFontFaceRule.style.src`. It then fails on every engine.
- Replace the one-shot read with a retry: `await expect.poll(() => page.evaluate<boolean>(DISPLAY_FONT_LOADED)).toBe(true);`
- Say in the header comment which engines can actually detect the shift.

## Info

### IN-01: `IsInOwnFolder` is a deny-list, and the new tests do not cover the odd spellings

**File:** `src/Csps.Application/Images/PublicIds.cs:52`, `tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs:78-100`
**Issue:** The check refuses `""`, `.` and `..` only. It lets through `%2e%2e`, `..\x`, a part of spaces, a part of control characters and a trailing dot (`x.`). None of these is a path walk in Cloudinary's delete call (the id travels in the request body as a literal), and every id in the table is app-made, so I rate this Info. The tests also do not pin that case (`CSPS/...`) and a backslash stay refused or accepted as intended. The whole point of the rule is defence in depth, so a short allow-list is stronger and still only refuses more.
**Fix:** Accept a part only when it matches `^[A-Za-z0-9][A-Za-z0-9._-]*$` and is not `.` or `..`. Add test cases for `csps/quotes/%2e%2e/x`, `csps/quotes/..\x` and `csps/quotes/ /x`.

### IN-02: `subset_fonts.py --check` skips `fonts.json` and parses the stylesheet without guards

**File:** `tools/fonts/subset_fonts.py:83-103`, `tools/fonts/subset_fonts.py:233-241`
**Issue:**
- `--check` leaves `fonts.json` out of the comparison, so it can say "files match a fresh build" while the manifest is stale. The vitest manifest test catches that later, but the script's own message is broader than what it checked. It also ignores extra files in the folder.
- `read_stylesheet` calls `re.search(...).group(1)` with no check. A stylesheet change gives an `AttributeError` traceback, not the clean `fail(...)` message the rest of the script uses.
- The `source` path comes from CSS text (`[^)]+`) and is joined to the package folder. It could contain `..`. The input is the pinned package, so the risk is low, but a one-line check closes it.
**Fix:** Compare `fonts.json` too (the tool versions are pinned, so the bytes are stable). Fail on files in `OUT` that are not in `files`. Check the `re.search` result and require `^files/[a-z0-9-]+\.woff2$` for `source`.

### IN-03: The registry parser accepts a hash of any length

**File:** `tests/Csps.ArchitectureTests/PackagePins.cs:84`
**Issue:** The pattern is `--hash=sha256:[0-9a-f]+`, so `sha256:a` passes. pip would refuse a short hash at install time, but the gate that is meant to be strict does not. The unit test sample uses `aaaa` for the same reason.
**Fix:** Use `[0-9a-f]{64}` and change the test samples to 64-character values.

### IN-04: The runbook count step has three soft spots

**File:** `docs/operations/maintenance.md:101-125`
**Issue:**
- "The deploy" is unclear. The release that carries the 13-27 fix is the 2026-11-26 one (verified in git). If production already runs it and the daily runs went on, the backlog is draining at 25 per run, and the text only half says that.
- The query counts only rows already marked `outside-folder`. Rows queued but never tried, or failed with another code, are also removed by the first run. The step says "before the files go" and then shows a partial number.
- Internal names ("13-27", "Phases 11 and 13", "14 D-84") sit in an owner runbook that is meant to be plain.
**Fix:** Name the release in one sentence ("the 2026-11-26 release already holds the fix; if runs have happened since, skip the query"). Add a second optional `SELECT` that groups all rows by folder without the `LastFailureCode` filter. Keep the ruling ids in the heading only, and say "the fix of 2026-11-26" in the body.

### IN-05: The runbook test reads only the first `sql` block

**File:** `tests/Csps.ArchitectureTests/PhotoRemovalRunbookTests.cs:80-85`
**Issue:** `SqlBlock` takes the first match. A second fenced block with a `DELETE` further down the section would never be scanned, and that is the owner's paste-safety guarantee.
**Fix:** Use `Regex.Matches`, require exactly one block (or check every block), and run `WriteKeyword` on each.

### IN-06: `no-long-dash.node.test.ts` now reads binary font files as UTF-8

**File:** `web/src/test/no-long-dash.node.test.ts:27` (reads `web/src/assets/fonts/*.woff2`)
**Issue:** The test scans every file under `web/src`. Since 14-39 that includes six `.woff2` files. A binary file that by chance holds the bytes `E2 80 93` or `E2 80 94` would fail the test, and the odds change each time the fonts are regenerated. It is small now, but the failure message would point at a font file, not a dash.
**Fix:** Skip binary extensions in `filesUnder` (`.woff2`, `.png`, `.webp`, `.ico`).

### IN-07: Test comments narrate review history (OR-2)

**File:** `tests/Csps.Application.UnitTests/Images/PublicIdsTests.cs:46,78`, `tests/Csps.Application.UnitTests/Maintenance/ImageRemovalJobTests.cs:362,383`
**Issue:** Comments such as "Moved from CloudinarySettingsTests when its own OrdersPrefix went (13 review IN-03, 14 D-115)" tell history. OR-2 asks for comments that say what the code does and no history.
**Fix:** Shorten each to what the test pins, for example "The orders prefix ends with a slash, so csps never matches csps-dev." The finding ids already live in the SUMMARY and the commit messages.

### IN-08: Two planning notes say "done" while an owner step is still open

**File:** `.planning/phases/999.9-owner-items-parked-during-phase-13-execution/DECISIONS.md` (P13-BL-35 and P13-BL-36 status lines)
**Issue:** P13-BL-35 says "done, A", but the owner has not yet run the count; the step is written, not done. P13-BL-36 says "done" while its security notes 2 and 4 are not built. The same words appear in the `13-REVIEW-W12.md` table for IN-06. A later reader could think the backlog was counted. The owner's decisions themselves are recorded correctly (D-84, D-115, D-120, D-121 read the same in `14-CONTEXT.md` and the plan summaries).
**Fix:** Write "built; owner still has to run the count before the first live run" for P13-BL-35, and "WR-01 and IN-01 to IN-05 done; notes 2 and 4 not built" for P13-BL-36.

### IN-09: The Barlow fallback still has no face for Android phones (not verified)

**File:** `web/src/ui/base.css` (the "Barlow Condensed Fallback" face)
**Issue:** After D-121 the face lists `local("Arial")`, `local("Liberation Sans")` and `local("Arimo")`. As far as I know none of these is on a stock Android phone, and the shop's visitors are mostly on phones. There the face would not resolve, so the headline would first show in the generic sans at full size and shift when Barlow loads. This is not a regression (the old face had the same names plus Arial Narrow), and I could not test it, so it stays Info. It matters because R-33 is about the first paint on phones.
**Fix:** Ask the owner whether to measure a second face against Roboto for Android. Do not guess its numbers. If yes, add it with the same re-check as 14-41.

---

_Reviewed: 2026-12-02T09:45:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
