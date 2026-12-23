---
status: fixed
trigger: "LegalPages.test.tsx 'the old Cookie Policy address (D-72)' failed in the PR 49 gate (CI run 51206905538) and passed alone."
goal: record_flake
created: 2026-12-22T19:55:00-06:00
updated: 2026-12-22T19:55:00-06:00
---

# Flake: the legal pages title check ran before the title was set

## What happened

- PR 49 gate, step "web vitest + coverage" (2026-12-22): 1 of 12,871 web tests failed. The page showed "Error 404" and stayed on `/cookies`, but `document.title` was still "Privacy Policy · CSPS", left by the test before it, not "Page Not Found · CSPS".
- PR 49 did not touch the legal pages, the not-found page or this test.
- Run alone on this machine 3 times: 20 of 20 passed each time.

## Cause

`usePageTitle` sets the title in a `useEffect`, which React runs after it draws the page. The test helper returns as soon as the h1 is on screen, so on a slow CI runner the title check could run before the effect. The privacy title check had the same race but was hidden because the earlier tests had already left that title in place.

## Fix (quick 261222-rg4)

Each test in the file now starts with a blank title, and both title checks wait for the title with `waitFor`. A test can no longer pass on a title an earlier test left, and it no longer fails while the effect is still pending. Run alone 3 times after the fix: 20 of 20 passed each time.
