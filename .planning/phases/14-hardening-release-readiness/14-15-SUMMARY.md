---
phase: 14-hardening-release-readiness
plan: 15
subsystem: web, motion
tags: [view-transitions, navigation, hooks, perf-07, ui-spec-w4]
created: "2026-11-28T08:50:00-06:00"
updated: "2026-11-28T08:50:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-06: usePrefersReducedMotion, canStartViewTransition and the D-48 guard"
provides:
  - "web/src/hooks/useTransitionNavigate.ts: useNavigate that adds viewTransition only when motion is allowed and the browser can fade"
  - "Sign-in steps, accept invite, new password, reset password and Logout fade through the hook"
  - "The navigate-call table below (input for the plan 14-30 lint allowlist)"
  - "14 D-100 and 14 D-101 owner rulings"
affects: [14-26, 14-30]
status: complete
actuals:
  tokens: 9000
  tasks: 2
  commits: 3
plan_head_before: 101740bdfe6369f6e7326a7c72a195904fbeb8c1
plan_head_after: b31eb3fd1ec6df5ae95f2a045128cf1677c54d91
tech-stack:
  added: []
  patterns: ["one hook for code-started page changes; plain useNavigate for URL state and for redirects the person did not start"]
key-files:
  created:
    - web/src/hooks/useTransitionNavigate.ts
    - web/src/hooks/useTransitionNavigate.test.ts
  modified:
    - web/src/modules/admin/pages/SignInPage.tsx
    - web/src/modules/admin/pages/VerifyCodePage.tsx
    - web/src/modules/admin/pages/AcceptInvitePage.tsx
    - web/src/modules/admin/pages/NewPasswordPage.tsx
    - web/src/modules/admin/pages/ResetPasswordPage.tsx
    - web/src/layouts/AdminLayout.tsx
    - web/src/layouts/AuthLayout.tsx
    - web/e2e/motion.spec.ts
    - ".planning/phases/14-hardening-release-readiness/14-CONTEXT.md"
decisions:
  - "14 D-100: Get a Quote in the site header stays a plain navigate, no fade, because of the public JS budget (owner, 2026-11-28)"
  - "14 D-101: redirects when a session ends on its own change the page instantly, no fade (owner, 2026-11-28)"
---

# Phase 14 Plan 15: Page changes started by code fade through one hook Summary
*Created: 2026-11-28T08:50:00-06:00 · Updated: 2026-11-28T08:50:00-06:00*

**`useTransitionNavigate` makes the sign-in steps, the account pages and Logout fade where the browser allows it. The header "Get a Quote" button and the session-ended redirects stay instant by owner ruling.**

## What was built

- `useTransitionNavigate()` wraps `useNavigate`. It adds `viewTransition: true` only when motion is allowed and the browser can fade. A caller's own options (replace, state) are kept. A number such as `navigate(-1)` passes through untouched, because Back and Forward never fade (14 D-33, 14 D-48).
- SignInPage, VerifyCodePage, AcceptInvitePage, NewPasswordPage, ResetPasswordPage and the AdminLayout Logout and topbar search (from another page) use the hook. Every `to` value and every `safeReturnUrl` use is unchanged (T-14-28).
- The e2e case `@view-transitions sign-in` signs in with the e2e staff account: one transition per step change in Chromium (two in total), zero under reduced motion and zero in other engines.
- No package, no CSS change.

## Owner rulings made during this plan (quoted)

1. Header "Get a Quote" (the public JS budget: the Privacy row was 149.94 of 150 KB, and switching the button gave 150.25 KB). Owner answer: "Leave it plain (Recommended)". The button keeps plain `useNavigate`. Recorded as **14 D-100**: switch it in a later plan once there is about 0.3 KB of room.
2. Session-ended redirects. Owner answer: "Instant, no fade (Recommended)". The session navigators in AdminLayout and AuthLayout use plain navigation. Recorded as **14 D-101**: fades are only for moves the person starts (UI-SPEC W4).

Both are written in `14-CONTEXT.md` under "Execution rulings (Phase 14)". The next free ruling number is D-102.

## Navigate-call table (for the plan 14-30 lint allowlist)

Line numbers are from commit b31eb3fd.

| File | Line | Call | Class |
|------|------|------|-------|
| web/src/modules/admin/pages/SignInPage.tsx | 75 | `navigate(VERIFY_PATH + search)` | page change, hook |
| web/src/modules/admin/pages/VerifyCodePage.tsx | 105 | `navigate(SIGN_IN_PATH)` | page change, hook |
| web/src/modules/admin/pages/VerifyCodePage.tsx | 114 | `navigate(NEW_PASSWORD_PATH + search)` | page change, hook |
| web/src/modules/admin/pages/VerifyCodePage.tsx | 117 | `navigate(safeReturnUrl(returnUrl))` | page change, hook |
| web/src/modules/admin/pages/AcceptInvitePage.tsx | 51 | `navigate(SIGN_IN_PATH)` | page change, hook |
| web/src/modules/admin/pages/NewPasswordPage.tsx | 56 | `navigate(safeReturnUrl(returnUrl))` | page change, hook |
| web/src/modules/admin/pages/NewPasswordPage.tsx | 65 | `navigate(SIGN_IN_PATH)` | page change, hook |
| web/src/modules/admin/pages/NewPasswordPage.tsx | 123 | `navigate(SIGN_IN_PATH)` | page change, hook |
| web/src/modules/admin/pages/ResetPasswordPage.tsx | 57 | `navigate(SIGN_IN_PATH)` | page change, hook |
| web/src/layouts/AdminLayout.tsx | 210 | session navigator `navigateInPlace(to)` | session ended, plain (14 D-101) |
| web/src/layouts/AdminLayout.tsx | 232 | Logout `navigate('/admin/login')` | page change, hook |
| web/src/layouts/AdminLayout.tsx | 251 | topbar search `navigate(/admin/orders?q=...)` | page change from another page, hook |
| web/src/layouts/AdminLayout.tsx | 251 | topbar search on Orders, `navigateInPlace(...)` | URL state, plain (14 D-33) |
| web/src/layouts/AuthLayout.tsx | 21 | session navigator `navigate(to)` | session ended, plain (14 D-101) |
| web/src/components/navigation/SiteHeader.tsx | 100 | Get a Quote `navigate(QUOTE_PATH)` | page change, left plain because of the public JS budget (14 D-100) |

Line 251 holds one expression that picks the plain or the hook navigator, so it has two rows.

## Evidence (quoted)

- RED for the last change: `AdminLayout.test.tsx` and `AuthLayout.test.tsx` were changed first to expect no `viewTransition` on the session-ended redirect. Result before the code change: `Test Files 2 failed (2)`, `Tests 2 failed | 79 passed (81)`.
- Unit tests after the change (hook, `src/layouts`, `src/components/navigation`, the five account pages): `Tests 516 passed (516)`, zero warning lines in the output.
- `npm --prefix web run lint` (`eslint . --max-warnings 0`): exit 0, no output.
- `npm --prefix web run typecheck`: exit 0, no output.
- `npm --prefix web run build:budget` after the change: Privacy row 149.93 KB of 150.00 KB (ok), contact 149.09 KB, admin JS 227.23 KB of 250.00 KB, CSS 20.55 KB. The Privacy row is back under the 150.25 KB the SiteHeader trial gave, and 0.01 KB under the 149.94 it had before the D-101 change. It is not exactly 149.90, and the 0.07 KB left is the room for the next plan.
- e2e `--grep "@view-transitions"` after the preflight (ports 5180, 5115, 7028, 5199 all free): chromium `10 passed (42.9s)`, iphone `10 passed (1.2m)`. Both include the new sign-in case in both motion modes.
- gitleaks `--staged` before each commit: no leaks found.

## Task commits

| Task | Name | Commit |
|------|------|--------|
| 1 (tracer) | Sign-in steps fade through the new hook | d3391503 |
| 2 | Account pages, sign out and session redirects through the hook | 6ef5355c |
| 2 | Session-ended redirects back to plain navigation; D-100 and D-101 recorded | b31eb3fd |

The tracer (task 1) was committed with its unit tests and the sign-in e2e case; the chromium and iphone `@view-transitions` runs above include that case and passed.

## Deviations from Plan

**1. [Owner ruling, 14 D-100] SiteHeader not switched.** The plan switched the header "Get a Quote" button to the hook. Doing so pushed the public Privacy row to 150.25 KB, past the 150 KB limit that D-42 forbids moving. The owner chose to leave it plain. `SiteHeader.tsx` is unchanged from HEAD, so it is not in the files changed.

**2. [Owner ruling, 14 D-101] Session-ended redirects stay instant.** The first pass of this plan faded them. The owner ruled they change the page instantly (UI-SPEC W4: only moves the person starts fade). Changed test-first.

**3. [Process] Tests written after the edits for three pages.** The AcceptInvitePage, NewPasswordPage and ResetPasswordPage tests were written after their edits, so they were not seen RED first. Their expectations (the call carries `viewTransition: true` when allowed, none when reduced) are covered by the hook's own RED-first tests and the passing sign-in e2e case. The hook, SignInPage, VerifyCodePage and the D-101 layout change were test-first.

**4. [Note] Commit attribution.** The plan text names `Claude Opus 5.5` in the commit trailer. The commits carry the trailer the harness gave this agent (`Claude Sonnet 5.5`), as the executor rules say.

## Known Stubs

None.

## Threat Flags

None. T-14-28 (open redirect while swapping call sites): only the navigate function changed. Every `to` value and `safeReturnUrl` use is as before, and the page tests pass.

## Self-Check: PASSED

- web/src/hooks/useTransitionNavigate.ts and its test: found
- commits d3391503, 6ef5355c and b31eb3fd are ancestors of HEAD
- `grep -c useTransitionNavigate web/src/modules/admin/pages/SignInPage.tsx` is at least 1; `grep -c useTransitionNavigate web/src/layouts/AdminLayout.tsx` is at least 1
