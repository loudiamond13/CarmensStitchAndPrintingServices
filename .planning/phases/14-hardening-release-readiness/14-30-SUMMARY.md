---
phase: 14-hardening-release-readiness
plan: 30
subsystem: web, motion, lint
tags: [view-transitions, navigation, eslint, perf-07, ui-spec-w4]
created: "2026-11-29T00:02:00-06:00"
updated: "2026-11-29T00:02:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-15: useTransitionNavigate, its navigate-call table, 14 D-100 and 14 D-101"
provides:
  - "Order, deleted-order, product line and quote page changes started in code fade through useTransitionNavigate"
  - "ESLint no-restricted-imports entry that bans useNavigate from react-router outside seven listed files, each with its reason"
  - "The navigate-call table below for the eight files of this plan"
affects: [14-26]
actuals:
  tokens: 5083
  tasks: 2
  commits: 4
plan_head_before: 12394b04d0e1072ad0fd6631bf55563f4629fd58
plan_head_after: dda90a3e55f5b2ab5b953f1d5a17163ca90da2ce
tech-stack:
  added: []
  patterns:
    - "One importBans flag lifts a single ban for a listed file set, so every other import ban still fires there (Pitfall 33)"
    - "Page tests prove a fade by spying on the data router's navigate after allowViewTransitions(); MemoryRouter pages get a small data router in the fade test"
key-files:
  created: []
  modified:
    - web/src/modules/admin/pages/OrderFormPage.tsx
    - web/src/modules/admin/pages/OrdersPage.tsx
    - web/src/modules/admin/pages/DeletedOrderPage.tsx
    - web/src/modules/admin/pages/DeletedOrdersPage.tsx
    - web/src/modules/admin/pages/ProductLinePage.tsx
    - web/src/modules/admin/pages/QuoteRequestPage.tsx
    - web/src/modules/admin/components/DeleteOrderDialog.tsx
    - web/src/modules/admin/components/QuoteRequestsTable.tsx
    - web/eslint.config.mjs
    - web/src/test/lint-rules.node.test.ts
    - web/src/modules/admin/pages/OrderFormPage.test.tsx
    - web/src/modules/admin/pages/OrdersPage.test.tsx
    - web/src/modules/admin/pages/DeletedOrderPage.test.tsx
    - web/src/modules/admin/pages/DeletedOrdersPage.test.tsx
    - web/src/modules/admin/pages/ProductLinePage.test.tsx
    - web/src/modules/admin/pages/QuoteRequestPage.test.tsx
    - web/src/modules/admin/pages/QuoteRequestsPage.test.tsx
    - web/src/modules/admin/components/DeleteOrderDialog.test.tsx
key-decisions:
  - "The quote request back link's navigate(-1) goes through the hook too (the plan allowed either); the hook passes a number on unchanged, so history Back never fades and the page needs no allowlist entry"
  - "The one test file that drives a plain navigation (useUnsavedChangesGuard.test.tsx) is listed by name, instead of exempting every test file, so a new test cannot skip the hook unnoticed"
requirements-completed: []
coverage:
  - id: D1
    description: "Save, Cancel, Restore, permanent delete, soft delete, row to record and back to the inbox ask for the page fade when the browser can and motion is allowed"
    requirement: PERF-07
    verification:
      - kind: unit
        ref: "web/src/modules/admin/pages/*.test.tsx and components/DeleteOrderDialog.test.tsx#page fades (PERF-07, 14 D-33)"
        status: pass
    human_judgment: false
  - id: D2
    description: "History Back on the quote request page never fades"
    requirement: PERF-07
    verification:
      - kind: unit
        ref: "web/src/modules/admin/pages/QuoteRequestPage.test.tsx#goes back one history step with no fade, even when the browser could fade"
        status: pass
    human_judgment: false
  - id: D3
    description: "Lint refuses useNavigate outside the hook and the listed files, and the listed files keep every other import ban"
    requirement: PERF-07
    verification:
      - kind: unit
        ref: "web/src/test/lint-rules.node.test.ts#PERF-07: a page change started in code goes through useTransitionNavigate"
        status: pass
      - kind: other
        ref: "npm --prefix web run lint"
        status: pass
    human_judgment: false
  - id: D4
    description: "How the fade looks after a delete that closes a dialog and leaves the page (the dialog's own exit and the page fade together)"
    verification: []
    human_judgment: true
    rationale: "jsdom cannot draw a View Transition; only a real Chromium run or the owner's look at /gsd-ui-review 14 shows it"
duration: 28min
completed: 2026-11-29
status: complete
---

# Phase 14 Plan 30: Order and quote page changes fade too, and lint keeps every new one on the hook Summary
*Created: 2026-11-29T00:02:00-06:00 · Updated: 2026-11-29T00:02:00-06:00*

**The order form, the Orders and Deleted Orders lists, the deleted order page, the product line editor, the quote request page and inbox, and the Delete Order dialog now change pages through `useTransitionNavigate`. A new lint rule refuses `useNavigate` everywhere else except seven listed files, each with its reason.**

## Performance

- **Started:** 2026-11-28T23:41:54-06:00
- **Completed:** 2026-11-29T00:12:00-06:00 (about 30 min, 10 of them the full unit suite)
- **Tasks:** 2 of 2
- **Files changed:** 18 (8 source files, 8 page and dialog test files, the ESLint config and its test), plus this summary

## What was done

**Task 1.** Tests first: a `page fades (PERF-07, 14 D-33)` block in each touched page's test file and in `DeleteOrderDialog.test.tsx`. Each case calls `allowViewTransitions()`, spies on the data router's `navigate` and checks the options it gets. The four pages tested in a `MemoryRouter` (Orders, Deleted Orders, the quote inbox, the Delete Order dialog) get a small data router inside the fade test, because a `MemoryRouter` drops the `viewTransition` option. RED: 13 cases failed on the missing `viewTransition: true`; the history Back case passed, as it must. Then the eight files swapped `useNavigate` for `useTransitionNavigate`. Every `to`, `state` and `replace` value is unchanged (T-14-55).

**Task 2.** Tests first in `lint-rules.node.test.ts` (8 cases failed: the rule did not exist). `importBans` in `eslint.config.mjs` gained a `navigate` flag. Without it, the paths list holds `{ name: 'react-router', importNames: ['useNavigate'] }` with the plan's message. A new block, `csps/restrictions/plain-navigate`, lifts only that ban for the listed files by calling the same `importBans`, so every other import ban still fires there (flat config replaces a rule's options per block).

## Navigate-call table (this plan's eight files)

Line numbers are from commit 80962815.

| File | Line | Call | Class |
|------|------|------|-------|
| web/src/modules/admin/pages/OrderFormPage.tsx | 385 | save, then `navigate(/admin/orders/{id})` (replace when filled from a request) | page change, hook |
| web/src/modules/admin/pages/OrderFormPage.tsx | 548 | Cancel on New Order, `navigate(backTo)` | page change, hook |
| web/src/modules/admin/pages/OrderFormPage.tsx | 721 | save on Edit Order, `navigate(orderPath)` | page change, hook |
| web/src/modules/admin/pages/OrderFormPage.tsx | 828 | Cancel on Edit Order, `navigate(orderPath)` | page change, hook |
| web/src/modules/admin/pages/OrdersPage.tsx | 207 | View order and Edit details, `navigate(path, { state: { from } })` | page change, hook |
| web/src/modules/admin/pages/DeletedOrderPage.tsx | 295 | Restore Order, `navigate(/admin/orders/{id})` | page change, hook |
| web/src/modules/admin/pages/DeletedOrderPage.tsx | 388 | after Delete Order Permanently, `navigate(LIST_PATH)` | page change, hook |
| web/src/modules/admin/pages/DeletedOrdersPage.tsx | 237 | View, `navigate(/admin/orders/deleted/{id})` | page change, hook |
| web/src/modules/admin/pages/ProductLinePage.tsx | 268 | save a new line, `navigate(editorPath(id), { replace: true })` | page change, hook |
| web/src/modules/admin/pages/ProductLinePage.tsx | 516 | Cancel, `navigate(PRODUCTS_TAB_PATH)` | page change, hook |
| web/src/modules/admin/pages/QuoteRequestPage.tsx | 85 | back link, `navigate(-1)` | history Back, hook passes the number on, no fade (14 D-33) |
| web/src/modules/admin/pages/QuoteRequestPage.tsx | 159 | after Delete Request, `navigate(inbox, { replace: true, state })` | page change, hook |
| web/src/modules/admin/components/DeleteOrderDialog.tsx | 55 | after the delete, `navigate(backTarget(state))` | page change, hook |
| web/src/modules/admin/components/QuoteRequestsTable.tsx | 71 | name link, `navigate(to, { state: { from } })` | page change, hook |

None of these files changes URL state through `navigate`: their filters, search, paging, sort and tabs go through nuqs, so no call stayed plain. Every call is one UI-SPEC W4 names ("a list row to its record, back links, View Request, a page change after an action"), so nothing new goes to the D-26 pack.

## The lint allowlist (`plainNavigateFiles`)

| File | Reason |
|------|--------|
| src/hooks/useTransitionNavigate.ts | the hook itself wraps useNavigate |
| src/modules/public/hooks/useLightboxHistory.ts | the Gallery photo viewer: same-page URL state and history Back (14 D-33) |
| src/layouts/AdminLayout.tsx | the session-ended redirect (14 D-101) and the topbar search on Orders, URL state only (14 D-33) |
| src/layouts/AuthLayout.tsx | the session-ended redirect (14 D-101) |
| src/modules/admin/pages/NewPasswordPage.tsx | the load-time redirect is not a move the person starts (14 D-101) |
| src/components/navigation/SiteHeader.tsx | Get a Quote stays plain because of the public JS budget (14 D-100) |
| src/modules/admin/hooks/useUnsavedChangesGuard.test.tsx | its test router drives a plain navigation to prove the guard blocks it |

The lint test also proves: a namespace import (`import * as router from 'react-router'`) is an error, other react-router imports stay clean, a new test file is not exempt, and each listed file still gets the transport and axios bans.

## Evidence (quoted)

- RED, Task 1: `Tests 13 failed | 1 passed` in the fade blocks; each failure diff shows `- "viewTransition": true` against `+ "fromRouteId": ...` (the option was missing). The passing case is the history Back guard.
- GREEN, Task 1: `npm --prefix web run test -- --run src/modules/admin/pages src/modules/admin/components/DeleteOrderDialog.test.tsx`: `Test Files 31 passed (31)`, `Tests 1334 passed (1334)`, no warning lines.
- RED, Task 2: `Tests 8 failed | 121 passed (129)`; the failures read `expected [] to deeply equal [ Array(1) ]` (no finding yet).
- GREEN, Task 2: `npm --prefix web run test -- --run src/test/lint-rules.node.test.ts src/test/eslint-config.node.test.ts`: `Test Files 2 passed (2)`, `Tests 144 passed (144)`.
- `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0, no output.
- `npm --prefix web run typecheck`: exit 0, no output.
- `npm --prefix web run format:check`: "All matched files use Prettier code style!"
- Full unit suite after the preflight (ports 5180, 5115, 7028, 5199 free, no other project's test processes): `npm --prefix web run test -- --run`, exit 0, `Test Files 470 passed (470)`, `Tests 12591 passed (12591)`, 617 s. No failure, so the known load flake did not appear.
- `npm --prefix web run build:budget` after Task 1: Privacy 149.92 KB of 150.00 KB (14-22 measured 149.95), Contact 149.06, Home 147.37, admin JS 228.27 of 250.00 KB, Quote form 44.46 of 45.00 KB, CSS 20.55 of 35.00 KB, all ok. Only admin chunks changed; the limit was not touched. Task 2 is lint-only and changes no bundle.
- gitleaks `--staged` before each commit: no leaks found.

## Task commits

| Task | Name | Commit |
|------|------|--------|
| 1 (RED) | Page changes must ask for the fade | 8a7f1733 |
| 1 (GREEN) | The eight files change pages through the hook | 80962815 |
| 2 (RED) | Lint must refuse useNavigate outside the list | 8e92e9d3 |
| 2 (GREEN) | The no-restricted-imports entry and its allowlist | dda90a3e |

## Deviations from Plan

**1. [Note] Test files outside the plan's file list.** The plan lists the eight source files; their fade tests went into the existing page and dialog test files (the plan's verify command runs them). No other file changed.

**2. [Note] One test file on the allowlist.** The plan's allowlist names the hook, the lightbox hook and the files that still import useNavigate. `useUnsavedChangesGuard.test.tsx` is one of them (a test harness), so it is listed by name with its reason, rather than exempting all test files.

Otherwise the plan ran as written. No package, no CSS change, no Playwright run (the plan says none).

## Items for the owner and later plans

- **Dialog then page fade (for 14-26 or `/gsd-ui-review 14`).** The Delete Order dialog and the permanent-delete dialog start the page change and close in the same step, as before (the permanent-delete dialog does this by design: "the screen hears about it first, then the dialog closes"). The route changes only after the next page's loader, so the dialog close is queued first, but jsdom cannot show what the fade draws. Recommendation: look once in Chromium at a soft delete and a permanent delete; if the closing dialog shows inside the fade, close it before navigating in those two places.
- **14 D-100 unchanged.** SiteHeader's Get a Quote is still plain; Privacy has 0.08 KB left (149.92 of 150), short of the about 0.3 KB D-100 asks for.

## Known Stubs

None.

## Threat Flags

None. T-14-55 (a back target changed while swapping): only the navigate function changed; every `to`, `state`, `replace` and the `backTarget` and `quoteBackTarget` helpers are as before, and the fade tests check the exact targets. T-14-SC: no package added.

## Self-Check: PASSED

- All 18 modified files exist; no file was created or deleted by the task commits.
- Commits 8a7f1733, 80962815, 8e92e9d3 and dda90a3e are ancestors of HEAD (`git merge-base --is-ancestor`), and `check evaluation-scope --plan 14-30 --commits-only` lists all four.
- `git rev-list --count 12394b04..dda90a3e` is 4.
- Acceptance: `grep -l useTransitionNavigate` lists all eight files of this plan plus the five 14-15 pages; `grep -c useTransitionNavigate web/eslint.config.mjs` is 3 (baseline 0).
