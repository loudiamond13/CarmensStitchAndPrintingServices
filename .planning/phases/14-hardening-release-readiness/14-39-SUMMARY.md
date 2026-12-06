---
phase: 14-hardening-release-readiness
plan: 39
subsystem: web, fonts, performance
tags: [fonts, fonttools, woff2, subsetting, perf-07, r-33, d-81, d-120, lighthouse]
created: "2026-12-02T07:05:00-06:00"
updated: "2026-12-02T07:37:49-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-33 and ruling 14 D-81 (font follow-up, package check first); 14-36 Lighthouse on seeded CSPS_E2E; 14-34 public parity groups"
provides:
  - "The font tool check and the owner's answer (14 D-120: fontTools 4.68.0 and brotli 1.2.1, local venv only)"
  - "tools/fonts/subset_fonts.py with hashed pins, which cuts the @fontsource latin files and checks every kept glyph against its source"
  - "Six cut font files, OFL.txt and the fonts.json manifest in web/src/assets/fonts, checked by fonts-subset.test.ts"
  - "The brand @font-face rules in web/src/ui/base.css (D-33 stylesheet contract); App.tsx and the parity entry no longer import @fontsource CSS"
  - "Archivo's peso sign in a 1.3 KB file of its own, so a price no longer downloads the 32.6 KB latin-ext file"
affects: [14-41, 14-27]
actuals:
  tokens: 26000
  tasks: 3
  commits: 8
plan_head_before: b00f244a337dd83e541b43402f0f59309296a858
plan_head_after: 6cd1d44a0f5079952aeabb1ff8fd82aa4a300939
tech-stack:
  added:
    - "fonttools 4.68.0 (PyPI, MIT), local tool only, tools/fonts/.venv (D-120)"
    - "brotli 1.2.1 (PyPI, MIT), local tool only, tools/fonts/.venv (D-120)"
  patterns:
    - "A generated asset is committed with a manifest (source package, version, ranges, sha256) and a test that fails on any drift from the pinned source"
    - "A pip tool is pinned with hashes in a requirements file that the dependency registry reads as tool pins (PackagePins.ReadPipRequirements)"
key-files:
  created:
    - tools/fonts/subset_fonts.py
    - tools/fonts/requirements.txt
    - web/src/assets/fonts/fonts.json
    - web/src/assets/fonts/OFL.txt
    - web/src/assets/fonts/archivo-latin-wght-normal.woff2
    - web/src/assets/fonts/archivo-peso-wght-normal.woff2
    - web/src/assets/fonts/barlow-condensed-latin-600-normal.woff2
    - web/src/assets/fonts/barlow-condensed-latin-700-normal.woff2
    - web/src/assets/fonts/barlow-condensed-latin-800-normal.woff2
    - web/src/assets/fonts/barlow-condensed-latin-800-italic.woff2
    - web/scripts/fonts-subset.test.ts
  modified:
    - .gitignore
    - docs/dependencies.json
    - docs/dependencies.md
    - docs/web/budgets.md
    - tests/Csps.ArchitectureTests/PackagePins.cs
    - tests/Csps.ArchitectureTests/DependencyRegistryTests.cs
    - web/scripts/font-metrics.mjs
    - web/scripts/font-metrics.test.ts
    - web/e2e/fonts.spec.ts
    - web/src/ui/base.css
    - web/src/App.tsx
    - web/src/dev/parity-main.tsx
    - web/visual/reference/rulings.test.ts
    - .planning/phases/14-hardening-release-readiness/14-RESEARCH.md
    - .planning/phases/14-hardening-release-readiness/deferred-items.md
key-decisions:
  - "D-120 (owner, 2026-12-02): the font tool is fontTools 4.68.0 with brotli 1.2.1, hashed pins, git-ignored tools/fonts/.venv on this PC only. Answer: \"fontTools (Recommended)\". Written in 14-CONTEXT.md by the orchestrator. The next free ruling number is D-121."
  - "The cut latin files keep the whole @fontsource latin range, and the latin-ext and vietnamese faces stay the unchanged @fontsource files, so every character draws from the same glyph as before. The saving comes from unreachable glyphs and from moving the peso into its own file."
  - "The brand @font-face rules live in base.css, not a new fonts.css: the D-33 stylesheet contract (OR-6) allows only app.css and base.css in web/src/ui, and base.css is where @font-face belongs."
patterns-established:
  - "Generated fonts: tools/fonts/subset_fonts.py --check rebuilds in memory and compares with the committed files"
# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
requirements-completed: []
duration: 110min
completed: 2026-12-02
---

# Phase 14 Plan 39: Cut-down brand fonts with fontTools (R-33, D-120) Summary

*Created: 2026-12-02T07:05:00-06:00 · Updated: 2026-12-02T07:37:49-06:00*

**The public pages now load cut-down Archivo and Barlow Condensed files made by a hash-pinned local fontTools, and Archivo's peso sign comes from a 1.3 KB file instead of the 32.6 KB latin-ext file. /products downloads 37 KB less font data. Every kept glyph has the same outline and width, and the look checks show no change. LCP did not move measurably, and /contact still scores under 0.95 on performance, as it did before.**

## Performance

- **Duration:** about 110 min of work. Task 1 ran on 2026-12-02 from 00:45 to 00:52. Tasks 2 and 3 ran from 06:00 to 07:40, after the owner's answer, including three Lighthouse runs, two parity runs, two @fonts e2e runs and three full unit runs.
- **Tasks:** 3 of 3
- **Files:** 26 created or modified

## The owner's answer (14 D-120)

- **Answer:** on 2026-12-02 the owner answered the Task 1 gate with "fontTools (Recommended)" (option-a).
- **Where it is recorded:** the orchestrator wrote it in 14-CONTEXT.md as **D-120** (commit 9117293e). This plan recorded it in the RESEARCH gate block and in `docs/dependencies.json` (approvals and two `tool` entries) and `docs/dependencies.md`.
- **The install:**
  - `python -I -m venv tools/fonts/.venv` (Python 3.14.8; its own pip 26.2.1 from the standard library, no download).
  - Then `pip install --only-binary=:all: --require-hashes --no-deps -r tools/fonts/requirements.txt`.
  - It downloaded and installed exactly `fonttools-4.68.0-cp314-cp314-win_amd64.whl` and `brotli-1.2.1-cp314-cp314-win_amd64.whl`, nothing else (`pip list`: brotli 1.2.1, fonttools 4.68.0, pip 26.2.1).
  - I checked that `tools/fonts/.venv/` is git-ignored before creating it (`git check-ignore -v`).

## Accomplishments

- **Task 1 (package gate):** the "Gap plan 14-39: font tool" block in 14-RESEARCH.md. It checks fontTools plus brotli and subset-font with its eight packages, each as an exact version, and explains the OFL-1.1 license in plain words.
- **Task 2: `tools/fonts/subset_fonts.py`.** For each face the app uses (Archivo Variable wght, and Barlow Condensed 600, 700, 800 and 800 italic):
  - It cuts the @fontsource latin file to the whole @fontsource latin range.
  - It cuts Archivo's latin-ext file down to the peso sign alone.
  - It keeps every layout feature, the hinting, all name records (copyright and license URL included) and the .notdef outline.
  - Before writing, it compares every kept glyph with its source. The outline (components resolved) and the advance width must match at 7 weights for Archivo (100 to 900) and at the one weight of each Barlow file. Each glyph's hinting program, the fpgm, prep and cvt tables, the vertical metrics and the layout feature list must also be the same. It stops on any difference.
  - `--check` rebuilds in memory and compares with the committed files: "7 files match a fresh build", so the output is the same on every run.
  - A scratch mutation run proved the check is not empty: comparing the Barlow 700 source with the cut 800 file fails at U+0021.
- **Manifest and test:**
  - `fonts.json` records the ruling, the tool versions, and for every face its package, version and stylesheet. For every file it records the role, the kind (subset or unchanged source), the source path, sha256 and bytes, the unicode-range, and the cut file's sha256 and bytes.
  - `fonts-subset.test.ts` fails if any of these drift from the pinned @fontsource versions or the files.
  - It also fails if a character the source has in a file's range is missing, or has a different advance width.
  - It also fails if a face no longer covers what its @fontsource stylesheet covered (Barlow without the peso), if the folder holds a stray file, if OFL.txt loses the license or either copyright line, or if base.css and the manifest disagree.
- **The registry knows the tool:** `PackagePins.ReadPipRequirements` reads `tools/fonts/requirements.txt` as `tool` pins. It refuses anything that is not `name==version` with a sha256 hash. `docs/dependencies.json` has `brotli` and `fonttools` entries (kind `tool`, scope `font`) and the D-120 approval.
- **Task 3: the app uses the cut files.**
  - `web/src/ui/base.css` declares 16 brand `@font-face` rules in manifest order (6 cut files, 10 unchanged @fontsource files): the cut latin files, the peso file, and the unchanged @fontsource latin-ext and vietnamese files (`../../node_modules/...`) with U+20B1 left out of their ranges.
  - `App.tsx` and `parity-main.tsx` import only `@/ui/app.css`, and `app.css` is unchanged.
  - Family names, weights, styles, `font-display: swap` and the one preload (`archivo-latin-wght-normal-*.woff2`) are unchanged.
  - The `@fonts` e2e test now expects the peso file and no latin-ext file for a peso in display text.
- **Docs:** "Brand font files" in `docs/web/budgets.md` covers how to make the files again, bytes before and after, and the Lighthouse table. `docs/dependencies.md` has a section on the font tool.

## Font files, before and after

| File | @fontsource source | Cut file |
|---|---|---|
| Archivo Variable latin | 34,928 B | 32,800 B |
| Archivo Variable peso sign | 32,608 B (whole latin-ext file) | 1,312 B |
| Barlow Condensed 600 latin | 22,308 B | 21,208 B |
| Barlow Condensed 700 latin | 22,444 B | 21,324 B |
| Barlow Condensed 800 latin | 22,464 B | 21,284 B |
| Barlow Condensed 800 italic latin | 23,780 B | 22,652 B |

Font bytes each page downloaded, from the Lighthouse reports (transfer sizes):

| Page | Before | After |
|---|---|---|
| `/` | 103,936 B, 4 files | 98,380 B, 4 files |
| `/products` | 137,371 B, 5 files (incl. Archivo latin-ext 32,725 B) | 100,509 B, 5 files (incl. the peso file 2,036 B) |
| `/gallery` | 81,448 B, 3 files | 77,093 B, 3 files |
| `/contact` | 103,977 B, 4 files | 98,442 B, 4 files |

## Lighthouse (local, seeded CSPS_E2E, mobile profile)

Before each run, the preflight showed ports 5180, 5115, 7028 and 5199 free and no dev processes. Each run dropped, created and migrated CSPS_E2E, then built production. LCP is report-only (11 D-29); its target stays 2000 ms.

- Runs 1 and 2 had the faces in a separate `fonts.css`.
- Run 3 is the final code, with the faces in `base.css`. The CSS rules are the same; only where they sit changed.

| Page | Before: perf / a11y / bp / SEO | Before CLS | Before LCP | After perf (runs 1, 2, 3) | After CLS | After LCP (runs 1, 2, 3) |
|---|---|---|---|---|---|---|
| / | **0.94** / 1 / 1 / 1 | 0.0043 | 2409 ms | 0.95, **0.93**, 0.95 | 0.0043, 0.0043, 0.0000 | 2368, 2350, 2354 ms |
| /products | 0.97 / 1 / 1 / 1 | 0.0409 | 2271 ms | 0.95, 0.96, 0.95 | 0.0409 | 2265, 2402, 2440 ms |
| /gallery | 0.97 / 1 / 1 / 1 | 0.0248 | 2272 ms | 0.97, 0.96, 0.97 | 0.0125, 0.0186, 0.0125 | 2268, 2280, 2274 ms |
| /contact | **0.93** / 1 / 1 / 1 | 0.0432 | 2777 ms | **0.94**, **0.93**, **0.92** | 0.0432 | 2666, 2766, 2799 ms |

- **Other metrics:** accessibility, best practices and SEO were 1 everywhere in every run. TBT stayed between 0 and 57 ms, and CLS stayed under 0.05 everywhere.
- **For the owner, LCP:** every page is still over 2.0 s (report-only, D-29). First paint (FCP about 1.9 to 2.3 s) waits for the entry script and the CSS, and about 5 KB less font data on most pages does not move it beyond the usual 200 to 400 ms noise between runs.
- **For the owner, performance score:**
  - `/contact` stays under 0.95 on performance, as it did before this change. The 14-36 note and ledger item 10 already cover it.
  - `/` sometimes dips under 0.95 (0.94 before this change, 0.93 to 0.95 after).
  - This plan's must-have "0.95 or more in every category on all four pages" is therefore **not met**. The miss was already there before this change and is the open ledger item 10. No limit was moved.

## Budgets (gzip, KB), both builds, before and after

| Row | Production before | Production after | Budget build before | Budget build after | Limit |
|---|---|---|---|---|---|
| public JS home | 147.15 | 147.19 | 147.19 | 147.23 | 150.00 |
| public JS products | 144.07 | 144.10 | 144.10 | 144.15 | 150.00 |
| public JS gallery | 145.21 | 145.23 | 145.24 | 145.28 | 150.00 |
| public JS contact | 148.88 | 148.91 | 148.93 | 148.98 | 150.00 |
| public JS privacy | 149.72 | 149.75 | 149.75 | 149.81 | 150.00 |
| public JS terms | 147.86 | 147.89 | 147.89 | 147.94 | 150.00 |
| public JS accessibility | 147.41 | 147.45 | 147.45 | 147.50 | 150.00 |
| public JS notFound | 139.97 | 139.99 | 140.01 | 140.04 | 150.00 |
| admin JS | 230.45 | 230.46 | 231.38 | 231.50 | 250.00 |
| Quote form | 43.91 | 43.92 | 44.46 | 44.47 | 45.00 |
| CSS | 20.58 | 20.68 | 20.58 | 20.68 | 35.00 |

"After" is the final code (`npm --prefix web run build` and `build:budget` after the move to base.css). Every row is within its limit in both builds, and no limit was moved.

- **Public JS:** moved by 0.02 to 0.06 KB. No script changed; the hashed asset file names the bundle carries changed.
- **CSS:** grew by 0.10 KB, because 16 `@font-face` rules replace 15 and the latin-ext ranges are written out.
- **Headroom:** Privacy is now at 149.75 of 150.00 KB in production and 149.81 in the budget build.

## Look check

- **Public parity groups:** `npm --prefix web run parity -- --grep "@layouts-public|@marketing|@quote|@legal|@brand|@money"` (preflight first, all three engines).
  - The implementation side uses the cut fonts and the reference side the original @fontsource files, so this is a real side-by-side check.
  - **Final code (faces in base.css): 96 passed, 6 failed.** Every `@layouts-public`, `@marketing`, `@quote`, `@legal` and `@brand` row passed with 0 differing pixels, as did every Firefox and WebKit `@money` row.
  - First run (faces in fonts.css): 95 passed, 7 failed.
- **The 6 Chromium `@money` failures came before this change:**
  - They are all the `kpi-loading` case: differing pixels only inside the paused skeleton shimmer gradient, none in any text.
  - Re-run alone, the same 6 rows fail.
  - With `App.tsx`, `parity-main.tsx` and `app.css` put back to the @fontsource imports for one run (then restored), the same 6 rows fail with exactly the same pixel counts (488, 2116, 349, 1453).
  - Logged in deferred-items.md.
- **The 7th failure in the first run is the known Firefox load flake:** the `@layouts-auth @brand` 390 px test failed on Firefox's "preloaded font not used within a few seconds" warning (Phase 5 note). It passed alone (8 of 8), and in the final run. Logged in deferred-items.md.
- **Browser font tests:** `npm --prefix web run e2e -- --grep @fonts` (the wrapper rebuilds `.e2e-dist`) gave **60 passed** on every project, on both the first code and the final code. They cover one preload, same-origin woff2 only, the peso drawn in Archivo Variable, the four public pages at 390 and 1440 px requesting only the files their text needs, and the peso downloading `archivo-peso-wght-normal` and no latin-ext file.
- **No look change:** the fonts look the same on screen, so no pictures were needed.

## TDD evidence

| Step | RED | GREEN |
|---|---|---|
| Task 2 (vitest) | `npm --prefix web run test -- --run scripts/fonts-subset.test.ts scripts/font-metrics.test.ts`: fonts-subset failed to load (`ENOENT ... fonts.json`); font-metrics 1 failed (`archivo.advanceWidth is not a function`), 14 passed | Test Files 2 passed, Tests 48 passed |
| Task 2 (.NET) | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*DependencyRegistryTests"`: build failed, CS0117 `PackagePins` has no `ReadPipRequirements` | total 82, failed 0, succeeded 82, 0 warnings |
| Task 3 | same vitest command: 4 failed (app.css imports fonts.css; fonts.css matches the manifest; App.tsx and parity-main.tsx without @fontsource), 33 passed | Test Files 2 passed, Tests 52 passed |
| Task 3, base.css fix | after the full unit run failed the stylesheet contract: fonts-subset plus stylesheet-contract tests, 4 failed (contract "holds exactly app.css and base.css", "app.css holds only allowed at-rules", and the two new base.css checks), 52 passed | fonts-subset, font-metrics, stylesheet-contract, no-long-dash and source-layout: Test Files 5 passed, Tests 79 passed |

Commits: Task 2 RED 2cece63b, GREEN b3e8f4aa. Task 3 RED 578572cb, RED 954dddf5, GREEN e2a9206a, test fix 6cd1d44a.

## Checks

- **Full web unit suite, first run (faces in fonts.css):** `npm --prefix web run test -- --run` after the preflight gave Test Files 1 failed, 475 passed (476); Tests 2 failed, 12774 passed (12776). The 2 failures were the D-33 stylesheet contract, which led to deviation 3.
- **Full web unit suite, second run (faces in base.css):** Test Files 1 failed, 475 passed (476); Tests 1 failed, 12775 passed (12776). The 1 failure was `visual/reference/rulings.test.ts`, which led to deviation 6. After that fix, the file alone gave 64 passed, with lint and Prettier clean.
- **Full web unit suite, final code (after 6cd1d44a):** after the preflight, `npm --prefix web run test -- --run` gave **Test Files 476 passed (476), Tests 12776 passed (12776)** in 746 s, with no warning lines. `npm --prefix web run typecheck` run again after the rulings change: exit 0.
- **Focused runs after the move to base.css:**
  - fonts-subset, font-metrics, stylesheet-contract, no-long-dash and source-layout: 5 files, 79 tests passed.
  - build-output, lint-rules, eslint-config, tailwind-classes, pwa-build and vite-preload-font-plugin, on the final production build: 6 files, 267 tests passed.
- **Static checks (final code):** `npm --prefix web run typecheck` exit 0 with no warning lines. `npm --prefix web run lint` (`eslint . --max-warnings 0`) exit 0. `npm --prefix web run format:check` printed "All matched files use Prettier code style!". These ran before the rulings test fix; that one file was then linted and Prettier-checked alone (clean), and typecheck ran again (exit 0).
- **Architecture tests:** `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.ArchitectureTests` (whole project, after the preflight, the variable set for that one process only) gave total 544, failed 0, succeeded 544, skipped 0, with no warning lines.
- **Font tool:** `tools/fonts/.venv/Scripts/python -I tools/fonts/subset_fonts.py --check` printed "subset_fonts: 7 files match a fresh build". A run after the description change rewrote byte-identical fonts.
- **Acceptance greps:**
  - `git grep -c "@fontsource" -- web/src/App.tsx` prints nothing (baseline 5).
  - `git grep -c "@fontsource" -- web/src/assets/fonts/fonts.json` is 6.
  - `git grep -c "fonts.css" -- web/src/ui/app.css` prints nothing, by design (deviation 3; the faces are in base.css).
  - `git grep -c "Gap plan 14-39: font tool" -- 14-RESEARCH.md` is 1.
- **Before every commit:** `gitleaks git --staged --no-banner --redact` (and `gitleaks protect --staged` for Task 1) found no leaks. Staged diffs were also scanned for local paths, emails and passwords: none. `git diff --check` over the plan commits is clean, and no long dash was added in web/src.

## Task Commits

The measured count (`git rev-list --count` from the recorded plan base to 6cd1d44a) is 8, which includes the orchestrator's ruling commit. The final docs commit (this SUMMARY, STATE, ROADMAP, the RESEARCH answer, deferred items and the third Lighthouse run in budgets.md) comes after it.

| Task | Commit | What |
|---|---|---|
| 1 | 226a8c92 | docs: the font tool package check (RESEARCH block) |
| (orchestrator) | 9117293e | docs: owner ruling D-120 in 14-CONTEXT.md |
| 2 RED | 2cece63b | test: fonts-subset, advance width, pip pin reader |
| 2 GREEN | b3e8f4aa | feat: subset tool, pins, cut files, manifest, registry |
| 3 RED | 578572cb | test: app loads the faces; e2e peso file |
| 3 RED | 954dddf5 | test: the faces belong in base.css (D-33) |
| 3 GREEN | e2a9206a | feat: faces in base.css, app switch, docs |
| 3 fix | 6cd1d44a | test: the rulings check compares the fallback faces only |

## Deviations from Plan

### Auto-fixed and scope additions

**1. [Rule 3 - Blocking] The dependency registry could not hold a pip tool**
- **Found during:** Task 2
- **Issue:** the plan asked for `tool` entries in `docs/dependencies.json`, but `DependencyRegistryTests` fails any entry that has no matching pin, and no pin source read pip requirements.
- **Fix:** `PackagePins.ReadPipRequirements` reads `tools/fonts/requirements.txt` (exact `==` pins with sha256 hashes only; anything else throws). `ReadAll` includes it. New tests cover it.
- **Files modified:** tests/Csps.ArchitectureTests/PackagePins.cs, DependencyRegistryTests.cs
- **Commit:** 2cece63b, b3e8f4aa

**2. [Rule 3 - Blocking] The woff2 reader returned no per-glyph width**
- **Found during:** Task 2
- **Issue:** the plan's test compares each glyph's advance width with its source, but `readFontMetrics` only returned an average.
- **Fix:** it now also returns `advanceWidth(codePoint)`, with a test.
- **Files modified:** web/scripts/font-metrics.mjs, font-metrics.test.ts
- **Commit:** 2cece63b, b3e8f4aa

**3. [CLAUDE.md OR-6 / D-33] The faces are in base.css, not a new fonts.css**
- **Found during:** Task 3, the full unit run (2 failures in `stylesheet-contract.node.test.ts`).
- **Issue:** the plan named `web/src/ui/fonts.css`, imported from app.css. The stylesheet contract (D-33, OR-6) allows only `app.css` and `base.css` in `web/src/ui`, only listed at-rules in app.css, and @font-face in base.css.
- **Fix:** the 16 rules moved into base.css, next to the existing fallback faces, and fonts.css was never committed. The test now checks base.css, and that app.css stays free of @font-face. The plan's acceptance grep `fonts.css` in app.css = 1 is therefore 0 on purpose.
- **Re-checked after the move:** both builds, the parity groups, the @fonts e2e tests and Lighthouse.
- **Files:** web/src/ui/base.css, web/scripts/fonts-subset.test.ts
- **Commit:** 954dddf5, e2a9206a

**4. Design choice within D-81: full latin range, peso in its own file, latin-ext and vietnamese unchanged**
- **Why:** @fontsource puts Archivo's peso in the latin-ext file, which has almost no basic Latin. Two variable-font files cannot be merged safely, so the peso became its own subset.
- **Tighter set measured:** printable ASCII, Latin-1 and General Punctuation would save only about 2.7 KB on Archivo and 1.2 KB per Barlow file. It would also drop characters the site can show, such as the euro sign, so it was not used.
- **Coverage kept:** the latin-ext and vietnamese faces point at the unchanged @fontsource files, so rare characters render as before.

**5. Files outside the plan's list**
- docs/dependencies.md (font tool section)
- web/e2e/fonts.spec.ts (peso file expectation)
- tests/Csps.ArchitectureTests/*.cs (deviation 1)
- web/src/ui/base.css (deviation 3)
- web/visual/reference/rulings.test.ts (deviation 6)
- .planning/.../deferred-items.md

**6. [Rule 1 - Bug] The rulings test counted every @font-face in base.css**
- **Found during:** Task 3, the second full unit run.
- **Issue:** `visual/reference/rulings.test.ts` ("declares the same metric-matched fallback faces") expected base.css to hold exactly 2 @font-face rules, the same as the reference rulings.css. base.css now also holds the 16 brand faces.
- **Fix:** the check now picks the "... Fallback" faces on both sides, which is what its name says. The two fallback faces must still match exactly, and the brand faces are checked by fonts-subset.test.ts.
- **Files modified:** web/visual/reference/rulings.test.ts (a test, not the frozen reference code)
- **Commit:** 6cd1d44a

**7. Process slip (no effect on the repo)**
- **What:** at 06:48 I ran a `python -I -` (an interpreter reading stdin) by mistake. It hung for about 2.5 minutes.
- **What I did:** I stopped that one process, which I had started (PID 16764). I checked that no other python process was running, and the shell finished. Nothing else was touched.

### Not met

- **Lighthouse 0.95 on every page:** `/contact` performance stays under 0.95 and `/` dips under it in some runs. Both were already under 0.95 before this change, and fonts alone cannot fix them. It stays as the open ledger item 10 (14-36); no new ledger item was added, to avoid a duplicate.

## Owner items

1. **Lighthouse performance:**
   - `/contact` and sometimes `/` are under 0.95, before and after this change.
   - LCP is still 2.2 to 2.8 s on all four pages (report-only, D-29).
   - Recommendation: let plan 14-41 (layout shift) run, then look at what holds back the first paint on `/contact` before the D-05 live audit. Never move the limit.
2. **Chromium `@money` parity `kpi-loading` (came before this change):** recommendation is a later fix pass on the FREEZE and repaint steps in `visual/parity.spec.ts`. Add no parity exception without your yes.
3. **Firefox "preloaded font not used" load flake in the parity guard (seen once, passed alone):** recommendation is to keep running the failing rows alone for now. Giving the visual guard the same exact-match allowance `web/e2e/fixtures.ts` already has would be a change to a test guard, so it needs your yes.

## Threat model

- **T-14-73:** mitigated. The manifest pins source versions, ranges and hashes, and `fonts-subset.test.ts` fails on any mismatch.
- **T-14-74:** mitigated. The fonts are same-origin under `font-src 'self'`, with no CSP change, and the @fonts e2e test checks same-origin woff2 only.
- **T-14-SC:** mitigated. The owner's yes came before any install, the pins are hashed, the venv is git-ignored, and pip got `--no-deps --only-binary=:all:`.

No new security surface.

## Self-Check: PASSED

- FOUND: tools/fonts/subset_fonts.py, tools/fonts/requirements.txt, web/src/assets/fonts/fonts.json, web/src/assets/fonts/OFL.txt, the six cut woff2 files, web/scripts/fonts-subset.test.ts, web/src/ui/base.css (16 brand faces: 6 point at the cut files and 10 at the unchanged @fontsource files; 18 @font-face rules with the 2 fallback faces)
- FOUND commits (each an ancestor of HEAD): 226a8c92, 2cece63b, b3e8f4aa, 578572cb, 954dddf5, e2a9206a, 6cd1d44a
- `tools/fonts/.venv` is git-ignored (`git check-ignore`), and no python process from this plan is left running
