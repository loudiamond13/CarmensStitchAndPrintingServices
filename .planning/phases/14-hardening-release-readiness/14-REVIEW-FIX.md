---
phase: 14-hardening-release-readiness
created: 2026-11-29T18:20:40-06:00
updated: 2026-11-29T18:40:00-06:00
fixed_at: 2026-11-29T18:20:40-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
findings_in_scope: 6
fixed: 5
skipped: 0
accepted_by_owner: 1
status: all_resolved
---

# Phase 14: Code Review Fix Report (wave 4)

*Created: 2026-11-29T18:20:40-06:00 · Updated: 2026-11-29T18:40:00-06:00*

**Fixed at:** 2026-11-29
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md` (wave 4, diff 818ab9fe..c9622fc2)
**Iteration:** 1 (wave 4; this file replaces the wave 3 report, which is in git history at commit c9622fc2)

**Summary:**
- Findings in scope: 6 (WR-01, WR-02, IN-01 to IN-04)
- Fixed: 5
- Accepted by the owner: 1 (IN-03, D-111: left as is; a tap-area fix keeps the look but does not fit the public JS budget)
- Every finding has an outcome below.

Work ran inside the phase worktree on `gsd/phase-14-hardening-release-readiness`, with no extra worktree. Each fix is one commit. Before each one, gitleaks ran on the staged change (no leaks each time), and the staged diff was checked for local paths, emails, machine names and long dashes (none). No package, limit value, schema or GitHub setting was changed.

## Outcomes

| Finding | Outcome | Commit |
|---|---|---|
| WR-01 | fixed | 5ca3f78d |
| WR-02 | fixed: requires human verification (logic change) | 3ceca070 |
| IN-01 | fixed | fa127bf3 |
| IN-02 | fixed | b3660fc1 |
| IN-03 | accepted by the owner (D-111, left as is); measured | none |
| IN-04 | fixed | 66bc66b7 |

## Fixed Issues

### WR-01: The last D-05 showcase part accepted "revisit" as proof that the walk went round

**Files modified:** `web/e2e/a11y-rulings.spec.ts`
**Commit:** 5ca3f78d
**Applied fix:**
- A walk held on one element for more than 4 presses now ends as `stuck`, not `revisit`. `tabThrough` also returns the key of its last stop.
- A new `lastPartWentRound` check finds the page's last tabbable element in document order. It uses the `COUNT_TABBABLE` filter, plus drawn, not hidden and not inert, and one radio per group. WebKit's Tab skips plain links, so in WebKit it ignores them.
- The last part passes only in two cases:
  - it wrapped to before its start (`before`) after the walk focused that last element (Chromium, WebKit);
  - it is `stuck` on exactly that element (Firefox keeps focus there).
- `revisit`, or `stuck` on any other control, fails. The reason line ("ended stuck on stop 1; the page's last tabbable element is button "Three" (stop null)") is in the failure message and in a `d05-end` annotation.

**Proof that the check fails on a stuck walk (red, then green):** two self-tests run on a small page with the same part markers as the showcase. In the first, a control in the middle holds Tab (its keydown handler cancels Tab).
- Red, before the new rule: the stuck walk passed the old rule in both engines. Chromium and Firefox both gave `Expected: false, Received: true` with "ended stuck on stop 1; the page's last tabbable element is button "Three" (stop null)".
- Green, with the new rule:
  - Chromium: 35 of 35 pass (4.3 min): all 8 parts of `/dev/components` in light and dark, both self-tests, and every `@fixture` self-test.
  - Firefox: 35 of 35 pass (3.1 min), the same set.
- Each engine ran in its own Playwright invocation, one after the other. As instructed, the D-05 parts ran on Chromium and Firefox only.

### WR-02: A Reload could be dropped when the new worker took over after 5 seconds

**Files modified:** `web/src/modules/admin/hooks/useAppUpdate.ts`, `web/src/modules/admin/hooks/useAppUpdate.test.ts`
**Commit:** 3ceca070
**Applied fix:** The 5 second timer now resets only the button's pending look. `reloadAsked` stays set until one of two things happens:
- the takeover (`onNeedReload`) uses it up and reloads this tab;
- the next press resets it (a press with nothing waiting does a plain reload and clears it).

`controlling` fires once per takeover, so a takeover reloads the tab at most once. D-33 and D-109 are unchanged: no new check timing and no automatic reload.
**Test (red first):** the old case "a later takeover does not reload it" pinned the bug. It is now "goes back to Reload 5 seconds after the press, and a takeover after that still reloads this tab once (WR-02)". It was red on the old code (`expected "vi.fn()" to be called 1 times, but got 0 times`). Now it passes, and a second `onNeedReload` does not reload again. `useAppUpdate.test.ts` plus `UpdateBanner.test.tsx`: 29 of 29 pass.
**Status:** fixed: requires human verification. This is a state change, and a slow takeover cannot be timed in the e2e host. One look on a slow phone during the D-10 device pass would confirm it.

### IN-01: The Firefox font ignore was wider than its doc said

**Files modified:** `web/e2e/fixtures.ts`, `web/e2e/fixture-selftest.spec.ts`, `docs/web/e2e.md`
**Commit:** fa127bf3
**Applied fix:**
- The family is no longer any name. It must be one of the app's two self-hosted fonts, `Archivo Variable` or `Barlow Condensed` (both are `.woff2` under `/assets/`, and either can be cut off by a navigation).
- The source may not contain `?` or `#`, so a query or fragment, even an empty one, stays a finding.
- The doc row now gives the whole line with its placeholders and says exactly what is matched: the whole line, one of the two families, console type error only, status 2152398850 only, and a `.woff2` directly under `/assets/` on the app's own origin with no query or fragment. The `@fixture` row lists the new self-tests.

**Self-tests (red first):** five new lines or cases.
- In the "still a finding" list: the family "Comic Sans MS", `?x=1`, `#x` and an empty `?`.
- A new case writes the exact own-origin line as a console warning. It must be a `console.warning:` finding in every engine.
- A new case shows the Barlow Condensed line is ignored in Firefox only.
- Red in Firefox before the fix: the guard ignored the Comic Sans, `?x=1` and `#x` lines. The warning line was already a finding (coverage only), and the empty `?` line was added with the fix.

**Green:** `@fixture` 17 of 17 in each engine (Chromium, Firefox and WebKit), each in its own invocation. The real cut-off-download case still shows Firefox writes its line and the guard ignores it.

### IN-02: The sign-in page scrolled by the banner's height when the banner showed

**Files modified:** `web/src/layouts/AuthLayout.tsx`, `web/src/modules/admin/components/AuthFrame.tsx`, `web/e2e/pwa.spec.ts`
**Commit:** b3660fc1
**Applied fix:**
- The AuthLayout page root also gets `flex flex-col`.
- `AuthFrame` gets an optional `fill` prop (used only by AuthLayout). With it, the `.s-login` grid is the same grid with `grow` in place of `min-h-dvh`, so it fills what the banner leaves.
- The pinned App. C recipes (`authPageRootClasses`, `loginClasses`) are unchanged. The new classes live in the two admin files, so no public chunk carries them.
- The skip link and the toast layer are out of flow (absolute or fixed), so the column changes nothing else. The parity preview still uses `minHeight`.

**Test (red first):** a new Chromium case in `pwa.spec.ts`. It opens `/admin/login` at 1280 x 800, serves a new worker version and waits for the banner. Then it checks that `scrollHeight` equals the window height and that the frame ends at the window's bottom edge.
- Red: `Expected: 800, Received: 869` (the banner is 69 px tall).
- Green: all 7 `@pwa` cases pass (Chromium).

**Look unchanged without the banner:** full-page screenshots of `/admin/login` before and after the change are byte-identical, at 1280 x 800 (sha256 `208c56991f4bf382...`) and 390 x 844 (`d553bc1e65e9e02e...`). The scroll height also matched: 800 and 844.

### IN-04: The showcase held five regions with the same name

**Files modified:** `web/src/modules/admin/components/UpdateBanner.tsx`, `web/src/modules/admin/components/showcase/Phase14Demos.tsx`, `web/src/modules/admin/components/showcase/Phase14Demos.test.tsx`
**Commit:** 66bc66b7
**Applied fix:**
- `UpdateBanner` takes an optional `label`. With a label, the region is named "A new version is available." followed by the label.
- The five demos pass "Blush demo", "Espresso demo", "Pending Blush demo", "Pending Espresso demo" and "320px demo".
- The real banner has no label, so it keeps its name "A new version is available.", and the e2e and layout tests that find it by that name are unchanged. The demo copy is unchanged apart from the labels.

**Test (red first):** a new case runs axe's `landmark-unique` rule alone over the demos. It was red before the fix (`expected [ 'landmark-unique' ] to deeply equal []`) and passes after it. The five per-case tests now look up each region by its own name. Phase14Demos: 11 of 11 pass.

## Not fixed

### IN-03: The Staff Login tap area covers 6 px of a Legal link

**File:** `web/src/modules/public/components/SiteFooter.tsx:124`
**Outcome:** not fixed. The fix that keeps the look does not fit the public JS budget, so the owner decides. The code is unchanged.

**Measured** in Chromium at 390 x 844 (Playwright, demo site content, `elementFromPoint` over every pixel row of each Legal link):

| Footer | Staff Login (drawn) | Legal row | Overlap |
|---|---|---|---|
| Full (`/`) | 16 px tall, under the copyright on a second line (y 731.7 to 747.7) | ends at y 695.7 | none: the tap area starts at y 717.7, 22 px clear |
| Base (`/gallery`) | 16 px tall, at the right of the copyright line (y 680.1 to 696.1, x 297 to 374) | starts at y 704.1, 8 px below | yes: rows 705 to 710 (6 px) of "Accessibility Statement" across 65 px of its width hit Staff Login |

- "Accessibility Statement" keeps its full 44 px at its centre. It keeps 38 px only in the 65 px strip under Staff Login.
- Privacy Policy and Terms of Use are not touched.
- Staff Login keeps its full 44 px.

**What was tried:** a tap-area-only change for the base footer. The 44 px area ends 8 px under the link and grows upward, so it stops exactly at the Legal row, and nothing drawn changes. Above the link there is only the logo, the copyright text or the footer's 64 px top padding (the logo is not a link).
- A red test was written for it: the new target-size case failed on `/gallery` with rows 705 to 710.
- But the change costs about 0.14 KB of public JS (a new class string and a prop in the public entry). `npm run build:budget` then failed: Privacy 150,049 bytes against the 150,000 byte limit.
- The brief says to stop when a row goes over, so the change and its test were reverted. The budget is back to 149.91 KB.

**Options for the owner:**
1. **Leave it as is (recommended).** Nothing drawn changes and no budget is spent. Both links stay far above WCAG 2.2 AA's 24 px minimum target. The Legal link loses 6 px of its 44 px only in a 65 px strip on base-footer pages at phone width.
2. **Tap-area-only fix once there is room.** It keeps the look exactly, but needs about 0.15 KB of public JS. Today Privacy has 0.07 KB left. It could ride with the D-100 budget work ("Get a Quote" fade), which also waits for room.
3. **Spacing fix:** `mt-2` to `mt-4` above the base footer's Legal row (16 px gap instead of 8 px). It costs no budget, but the base footer looks different (the Legal row moves down 8 px).

Recommendation: option 1. It is a minor overlap on a link that is still large, and no fix keeps the look within today's budget.

## Public JS budget (`npm --prefix web run build:budget`)

Measured after the WR-02 and IN-04 commits (both admin-only), with the IN-03 attempt, and after the last commit. No limit was moved.

| Measure | After WR-02 and IN-04 | With the IN-03 attempt (reverted) | Final | Limit |
|---|---|---|---|---|
| public JS (home) | 147.37 KB | 147.50 KB | 147.37 KB | 150.00 KB |
| public JS (products) | 144.27 KB | 144.40 KB | 144.27 KB | 150.00 KB |
| public JS (gallery) | 145.41 KB | 145.54 KB | 145.42 KB | 150.00 KB |
| public JS (contact) | 149.06 KB | 149.20 KB | 149.07 KB | 150.00 KB |
| public JS (privacy) | 149.91 KB | **150.05 KB (over)** | 149.93 KB | 150.00 KB |
| public JS (terms) | 148.05 KB | 148.18 KB | 148.06 KB | 150.00 KB |
| public JS (accessibility) | 147.61 KB | 147.74 KB | 147.61 KB | 150.00 KB |
| public JS (notFound) | 140.13 KB | 140.26 KB | 140.14 KB | 150.00 KB |
| admin JS | 229.25 KB | 229.27 KB | 229.25 KB | 250.00 KB |
| Quote form | 44.51 KB | 44.51 KB | 44.51 KB | 45.00 KB |
| CSS | 20.58 KB | 20.60 KB | 20.58 KB | 35.00 KB |

- The attempt column was read in bytes from the failed build's report (`artifacts/budget/budget.budget.json`) before later builds overwrote it. The build stopped before it printed its table.
- Privacy ends at 149.93 KB (0.07 KB left). The final 0.01 to 0.02 KB rise in some public rows comes from IN-02's admin files: the public entry holds the lazy chunk file names, and admin edits change their hashes.
- No measurement was taken at c9622fc2 itself. The brief gave 149.88 KB.

## Checks and where they ran

All checks ran in the phase worktree (`.claude/worktrees/p14`), not the main checkout. The preflight showed ports 5180, 5115, 7028 and 5199 free, with no other project's test processes, before every Playwright run. Each run was one invocation, one after the other, and none was left running.

- **Playwright:**
  - Chromium red pass (IN-02, IN-03, WR-01 self-tests, IN-01 self-tests).
  - Firefox red pass (WR-01 self-tests, IN-01).
  - Chromium `@pwa` plus the before and after screenshots: 13 of 13.
  - D-05 parts, self-tests and `@fixture`: Chromium 35 of 35 and Firefox 35 of 35.
  - WebKit `@fixture`: 17 of 17.
  - No test failed except the intended red runs, so no flake was recorded.
- **Vitest, 11 files:** `useAppUpdate`, `UpdateBanner`, `Phase14Demos`, `AuthLayout`, `AdminLayout`, `LoginScreen`, `layout.recipe.node`, `SignInPage`, `VerifyCodePage`, `no-long-dash.node` and `source-layout.node`. 238 of 238 pass.
- **Lint:** `npm --prefix web run lint` exits 0 (`--max-warnings 0`).
- **Type check:** `npm --prefix web run typecheck` exits 0 (app, node and reference configs).
- **Prettier:** all touched files pass. `a11y-rulings.spec.ts` needed one quote-style change, made before its commit.
- **Budget:** `npm --prefix web run build:budget` exits 0 (table above).
- The full gate was not run, as instructed.

**Process note:** early on, a stray empty `python -` heredoc (against the rules) hung a shell for about two minutes. Its process tree was the fixer's own: bash 17208 and python 20316. It was stopped with `taskkill /T`, and nothing else was touched. Every later command ran with stdin closed.

## For the owner

- **IN-03:** ruled D-111 (owner, 2026-11-29): left as is. Answer: "Leave it as is (Recommended)".
- **WR-02:** one look on a slow phone during the D-10 device pass: press Reload and confirm the tab reloads even if it takes longer than 5 seconds.
- **Budget:** Privacy has 0.07 KB left (149.93 of 150).

---

_Fixed: 2026-11-29T18:20:40-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
