---
status: complete
phase: 14-hardening-release-readiness
source: [14-01-SUMMARY.md, 14-02-SUMMARY.md, 14-03-SUMMARY.md, 14-04-SUMMARY.md, 14-05-SUMMARY.md, 14-06-SUMMARY.md, 14-07-SUMMARY.md, 14-08-SUMMARY.md, 14-09-SUMMARY.md, 14-10-SUMMARY.md, 14-11-SUMMARY.md, 14-12-SUMMARY.md, 14-13-SUMMARY.md, 14-14-SUMMARY.md, 14-15-SUMMARY.md, 14-16-SUMMARY.md, 14-17-SUMMARY.md, 14-18-SUMMARY.md, 14-19-SUMMARY.md, 14-20-SUMMARY.md, 14-21-SUMMARY.md, 14-22-SUMMARY.md, 14-23-SUMMARY.md, 14-24-SUMMARY.md, 14-25-SUMMARY.md, 14-26-SUMMARY.md, 14-27-SUMMARY.md, 14-28-SUMMARY.md, 14-29-SUMMARY.md, 14-30-SUMMARY.md, 14-31-SUMMARY.md, 14-32-SUMMARY.md, 14-33-SUMMARY.md, 14-34-SUMMARY.md, 14-35-SUMMARY.md, 14-36-SUMMARY.md, 14-37-SUMMARY.md, 14-38-SUMMARY.md, 14-39-SUMMARY.md, 14-40-SUMMARY.md, 14-41-SUMMARY.md, 14-42-SUMMARY.md, 14-43-SUMMARY.md]
started: 2026-12-09T17:16:01-06:00
created: 2026-12-09T17:16:01-06:00
updated: 2026-12-10T01:19:34.402Z
---

# Phase 14 UAT: Hardening & Release Readiness
*Created: 2026-12-09T17:16:01-06:00 · Updated: 2026-12-09T19:19:13-06:00*

All 43 plans are built and the release is live. Tests 1 to 17 are hands-on checks for the owner: user flow first (1 to 8), then documents and release evidence (9 to 17).
Tests 18 to 55 are passed by automated tests (coverage blocks); they are not asked.
The roadmap marks this phase mvp, but the goal is not a user story; as in earlier phases no story was invented and the success criteria are the flow.
Notes from setup: COVERAGE.md row 1 was shortened to pass the API coverage check (owner, 2026-12-09). Coverage blocks in 14-07, 14-08 and 14-09 are malformed (missing human_judgment flags; 14-08 D4 and 14-09 D5 have a bad verification status); their entries are asked in tests 12, 13 and 15, never dropped. Commit counts: 14-14 and 14-19 ranges include another plan's interleaved commits (explained in their SUMMARYs); 14-43 still says commits TBD (verification F-4). 14-VERIFICATION.md is stale (three docs changed after it ran); /gsd-execute-phase 14 regenerates it.

## Current Test

[testing complete]

## Tests

### 1. Cold Start Smoke Test
expected: Stop any running API and web server. Run the preflight (`C:\Work\dev-tools\preflight.ps1 -Ports 5180,5115,7028,5199`). Phase 14 adds no migrations, so CSPS_Dev needs none. Start the API (5115) and the web app (5180) from scratch. The API starts with no errors or warnings, /health answers, the home page and /admin/login load, and the browser console is clean.
covers: cold start
result: pass
note: "Run by Claude on the owner's word (run it), 2026-12-09. Preflight clear. API built and started in Development with no warning or error logged since start; /health 200 Healthy (self, database, time-zone). Home and /admin/login load. Console clean apart from the by-design POST /api/v1/auth/refresh 401 on the sign-in page (no session; the e2e console guard expects it), and 502s from the first page load before the API was up."

### 2. Install the staff portal as an app
expected: Open /admin in Chrome or Edge (desktop or Android). The browser offers Install. The installed app opens on the sign-in page with the CSPS name and icon. No public page offers Install. What you see matches docs/operations/install-staff-app.md.
covers: criterion 3, PERF-06, 14-02, 14-07
result: pass

### 3. The app never keeps API or signed-in answers
expected: In /admin (or the installed app), open DevTools > Application > Cache Storage. Only static files and the app shell are stored, never an /api/ answer or a signed-in page. After Sign Out, going back shows no staff data from the cache.
covers: criterion 3, 14-13, 14-22
result: pass

### 4. "A new version is available." banner
expected: After a deploy (or a local rebuild and refresh), open the staff app. The banner "A new version is available." appears once, does not take keyboard focus, and Reload loads the new version.
covers: criterion 3, 14-23
result: pass

### 5. Offline screen with Try Again
expected: With the staff app open, go offline (airplane mode, or DevTools Offline). The offline screen shows with focus on its heading. Try Again shows Checking, then the failed-retry line; nothing retries by itself. Back online, Try Again returns to the app. The screen looks right to you.
covers: 14-24, D-15, D-29, D-31 to D-33
result: pass

### 6. Page fades and reduced motion
expected: In Chrome or Edge, moving between pages (links, sign-in, account, sign-out, order and quote pages, a delete that closes a dialog and leaves the page) cross-fades briefly, and it looks right to you. With Reduce motion turned on in the system settings, there is no fade and no other motion anywhere.
covers: criterion 4, PERF-07, 14-06, 14-15, 14-16, 14-30
result: pass

### 7. Headlines and layout on a phone
expected: On an Android phone, open the home page, /products and /contact on the live site. Headlines do not jump when the fonts load, and /products and /contact do not shift after they first appear.
covers: criterion 5, 14-39, 14-41, 14-43 (D-122)
result: pass

### 8. Contact tabbing on iPhone (D-110)
expected: On an iPhone in Safari, open /contact and move through the form with the keyboard's next button. The message box stays clear of the bottom bar and inside the screen.
covers: 14-18
result: pass

### 9. Security review wording
expected: Read docs/operations/security-review.md (CWE Top 25 2025 and ATT&CK) and docs/operations/security-checklist.md. Each mitigation and checklist row describes the real control in plain English.
covers: criterion 1, SEC-05, 14-05, 14-25
result: pass

### 10. Release scans are clean
expected: The release pull request's CodeQL run is clean, including the alerts fixed in 14-03 and 14-11. ZAP run 47816725639 has no high or critical finding (3 Info signed out, 1 signed in, each with its row in .github/zap/rules.tsv). The deploy refused to run without a passing ZAP scan for its commit, and the signed-in scan used the CI mailbox tool.
covers: criterion 1, 14-03, 14-04, 14-11, 14-12, 14-19, 14-21, 14-27
result: pass

### 11. Live audit and budgets
expected: The owner-started live audit recorded Lighthouse on seven pages with the accessibility, best-practices and SEO scores at 95 or more (performance and LCP are report-only), and the exposure checks passed (no /openapi or /scalar in production). docs/web/budgets.md shows the current bundle sizes.
covers: criterion 5, PERF-06, 14-16, 14-20, 14-27, 14-36
result: pass

### 12. Runbooks for data requests, breaches, mail, lockouts and install
expected: Read data-requests.md, breach-response.md, break-glass-mail.md, lockout.md and install-staff-app.md in docs/operations. A Manager can answer an access, correction or deletion request step by step, with a reply that says what was kept and why. Breach steps are split between Manager actions on existing screens and owner-only steps, with the 72-hour rule and each legal point marked for confirmation. No page describes a way around the emailed sign-in code.
covers: criterion 5, LEGAL-06, 14-07
result: pass

### 13. Restore drill
expected: docs/operations/backup-restore.md and the drill script restore only into CSPS_RestoreDrill on the default LocalDB, from a .bak inside _local, and drop nothing else. The backup is checked before any restore, DBCC CHECKDB runs after, and the drill copy cannot send mail. Your real backup was restored, checked and dropped (14-17), and the runbook names the real admin screens for the counts (14-40).
covers: 14-08, 14-17, 14-40
result: pass

### 14. Photo removal steps in the maintenance runbook
expected: docs/operations/maintenance.md has the read-only count step before the schedule section, and the still-failing row separates outside-folder from transient and refused failures.
covers: 14-37
result: pass

### 15. Keyboard and screen-reader record
expected: docs/operations/a11y-manual-passes.md has scripts for the eight critical flows, using the real labels and messages. Results are Pass, Fail or Not run. It is signed "Signed: owner, 2026-12-09". VoiceOver flows 3 to 8 and device checks D.1 to D.3 are Not run with reason 14 D-169 and move to Phase 17. No WCAG 2.2 AA or OD-14 item is open.
covers: criterion 2, A11Y-05, 14-09, 14-28, 14-29
result: pass

### 16. Security checklist status (D-173)
expected: docs/operations/security-checklist.md has every row Done except D-39 (certificate pin) and D-76 (live setup), both waiting for Phase 17. You accept that Phase 14 closes with the checklist unsigned and that you sign it at the end of Phase 17 (14 D-173).
covers: criterion 1, 14-29
result: pass

### 17. Owner rulings recorded
expected: The rulings for this phase stand as recorded: the ZAP image by digest (D-45), vite-plugin-pwa (D-46), and every D-26 review pack item closed (14-10).
covers: 14-01, 14-02, 14-10
result: pass

### 18. Admin documents (/admin, /admin/, /admin/login, /admin/orders) carry the manifest link, theme-color, Apple icon and app title tags
expected: Admin documents (/admin, /admin/, /admin/login, /admin/orders) carry the manifest link, theme-color, Apple icon and app title tags
result: pass
source: automated
coverage_id: 14-02 D1

### 19. No public document or the 404 carries a manifest link or the Apple icon
expected: No public document or the 404 carries a manifest link or the Apple icon
result: pass
source: automated
coverage_id: 14-02 D2

### 20. /manifest.webmanifest is served 200 as application/manifest+json with Cache-Control no-cache
expected: /manifest.webmanifest is served 200 as application/manifest+json with Cache-Control no-cache
result: pass
source: automated
coverage_id: 14-02 D3

### 21. Four icons exist at the listed sizes, the maskable and Apple icons are fully opaque, and the manifest holds no long dash
expected: Four icons exist at the listed sizes, the maskable and Apple icons are fully opaque, and the manifest holds no long dash
result: pass
source: automated
coverage_id: 14-02 D4

### 22. web.config sends one X-Frame-Options DENY header and the app adds none
expected: web.config sends one X-Frame-Options DENY header and the app adds none
result: pass
source: automated
coverage_id: 14-03 D1

### 23. The probe cookie is Secure and HttpOnly
expected: The probe cookie is Secure and HttpOnly
result: pass
source: automated
coverage_id: 14-03 D2

### 24. The design review script passes the theme as an argument, not code text
expected: The design review script passes the theme as an argument, not code text
result: pass
source: automated
coverage_id: 14-03 D3

### 25. The tool refuses, before any connection, every target except the loopback container database CSPS_Zap inside GitHub Actions
expected: The tool refuses, before any connection, every target except the loopback container database CSPS_Zap inside GitHub Actions
result: pass
source: automated
coverage_id: 14-04 D1

### 26. A queued sign-in code or invite token is printed alone; no row, a closed row, another address or another kind exits 1 with nothing on stdout
expected: A queued sign-in code or invite token is printed alone; no row, a closed row, another address or another kind exits 1 with nothing on stdout
result: pass
source: automated
coverage_id: 14-04 D2

### 27. The protection purpose equals OutboxEmailSender.ProtectionPurpose; a reflection test fails on drift
expected: The protection purpose equals OutboxEmailSender.ProtectionPurpose; a reflection test fails on drift
result: pass
source: automated
coverage_id: 14-04 D3

### 28. The review lists exactly the 25 CWE Top 25 (2025) entries in rank order, each Mitigated or Not applicable, each naming test files that exist
expected: The review lists exactly the 25 CWE Top 25 (2025) entries in rank order, each Mitigated or Not applicable, each naming test files that exist
result: pass
source: automated
coverage_id: 14-05 D1

### 29. The seven memory-safety rows are Not applicable and rest on a test that fails on any unsafe keyword or AllowUnsafeBlocks setting
expected: The seven memory-safety rows are Not applicable and rest on a test that fails on any unsafe keyword or AllowUnsafeBlocks setting
result: pass
source: automated
coverage_id: 14-05 D2

### 30. The ATT&CK table covers the 20 required techniques once each, with ids and names read on attack.mitre.org on 2026-11-27, and links each earlier phase SECURITY.md
expected: The ATT&CK table covers the 20 required techniques once each, with ids and names read on attack.mitre.org on 2026-11-27, and links each earlier phase SECURITY.md
result: pass
source: automated
coverage_id: 14-05 D3

### 31. A click on an in-app link to another page starts exactly one View Transition in a Chromium-engine browser when motion is allowed
expected: A click on an in-app link to another page starts exactly one View Transition in a Chromium-engine browser when motion is allowed
result: pass
source: automated
coverage_id: 14-06 D1

### 32. No View Transition starts under reduced motion, and a change of the device setting applies without a reload
expected: No View Transition starts under reduced motion, and a change of the device setting applies without a reload
result: pass
source: automated
coverage_id: 14-06 D2

### 33. Back and Forward, drawer links and same-page links start no transition; Back/Forward stays instant after reduced motion is switched on
expected: Back and Forward, drawer links and same-page links start no transition; Back/Forward stays instant after reduced motion is switched on
result: pass
source: automated
coverage_id: 14-06 D3

### 34. Safari and iPhone get no fade; the page changes at once there
expected: Safari and iPhone get no fade; the page changes at once there
result: pass
source: automated
coverage_id: 14-06 D4

### 35. A second link click while the first fade runs ends on the second page
expected: A second link click while the first fade runs ends on the second page
result: pass
source: automated
coverage_id: 14-06 D5

### 36. The five stable failures from the 12.1 final gate pass on their projects alone and in the full project runs
expected: The five stable failures from the 12.1 final gate pass on their projects alone and in the full project runs
result: pass
source: automated
coverage_id: 14-11 D1

### 37. Each fix names its root cause with evidence, and no test was loosened
expected: Each fix names its root cause with evidence, and no test was loosened
result: pass
source: automated
coverage_id: 14-11 D2

### 38. Source scan of every animate-* class string, smooth scroll and transition in web/src
expected: Source scan of every animate-* class string, smooth scroll and transition in web/src
result: pass
source: automated
coverage_id: 14-16 D1

### 39. Browser proof that dialog, slide-over, toast, admin drawer and site menu leave no running animation under reduced motion, and that page changes start no View Transition
expected: Browser proof that dialog, slide-over, toast, admin drawer and site menu leave no running animation under reduced motion, and that page changes start no View Transition
result: pass
source: automated
coverage_id: 14-16 D2

### 40. The console guard ignores only Firefox's aborted self-hosted font line; every other console error still fails
expected: The console guard ignores only Firefox's aborted self-hosted font line; every other console error still fails
result: pass
source: automated
coverage_id: 14-18 D1

### 41. Showcase waits of 30 s and the D-05 showcase walk in 8 parts
expected: Showcase waits of 30 s and the D-05 showcase walk in 8 parts
result: pass
source: automated
coverage_id: 14-18 D2

### 42. The footer Staff Login link answers a tap anywhere in a 44 px square at 390 px with no change to its look
expected: The footer Staff Login link answers a tap anywhere in a 44 px square at 390 px with no change to its look
result: pass
source: automated
coverage_id: 14-18 D3

### 43. Full firefox, webkit and iphone runs recorded with every failure re-run alone
expected: Full firefox, webkit and iphone runs recorded with every failure re-run alone
result: pass
source: automated
coverage_id: 14-18 D5

### 44. With no signal, an /admin document shows the offline screen in place of the asked page (address unchanged), including /admin/login; a 503 keeps the admin error screen
expected: With no signal, an /admin document shows the offline screen in place of the asked page (address unchanged), including /admin/login; a 503 keeps the admin error screen
result: pass
source: automated
coverage_id: 14-24 D1

### 45. Try Again goes pending and checks again; a failed retry keeps focus on the button and is read politely; nothing retries by itself
expected: Try Again goes pending and checks again; a failed retry keeps focus on the button and is read politely; nothing retries by itself
result: pass
source: automated
coverage_id: 14-24 D2

### 46. The offline card in the showcase, and the layout sweep for the offline screen and the update banner
expected: The offline card in the showcase, and the layout sweep for the offline screen and the update banner
result: pass
source: automated
coverage_id: 14-24 D3

### 47. Every pre-release check in PRD 11.5 and the plan must_haves has one row with evidence and a status
expected: Every pre-release check in PRD 11.5 and the plan must_haves has one row with evidence and a status
result: pass
source: automated
coverage_id: 14-25 D1

### 48. The checklist cannot be signed except as 'Signed: owner, YYYY-MM-DD', and never while a row is Pending (14 D-22, T-14-49)
expected: The checklist cannot be signed except as 'Signed: owner, YYYY-MM-DD', and never while a row is Pending (14 D-22, T-14-49)
result: pass
source: automated
coverage_id: 14-25 D2

### 49. The security review lists the Phase 14 controls and the Phase 9 accepted risks with tests that exist
expected: The security review lists the Phase 14 controls and the Phase 9 accepted risks with tests that exist
result: pass
source: automated
coverage_id: 14-25 D3

### 50. Save, Cancel, Restore, permanent delete, soft delete, row to record and back to the inbox ask for the page fade when the browser can and motion is allowed
expected: Save, Cancel, Restore, permanent delete, soft delete, row to record and back to the inbox ask for the page fade when the browser can and motion is allowed
result: pass
source: automated
coverage_id: 14-30 D1

### 51. History Back on the quote request page never fades
expected: History Back on the quote request page never fades
result: pass
source: automated
coverage_id: 14-30 D2

### 52. Lint refuses useNavigate outside the hook and the listed files, and the listed files keep every other import ban
expected: Lint refuses useNavigate outside the hook and the listed files, and the listed files keep every other import ban
result: pass
source: automated
coverage_id: 14-30 D3

### 53. IsInOwnFolder refuses a bare folder and empty, '.' or '..' parts; the removal job fails those rows as outside-folder with no storage call
expected: IsInOwnFolder refuses a bare folder and empty, '.' or '..' parts; the removal job fails those rows as outside-folder with no storage call
result: pass
source: automated
coverage_id: 14-37 D2

### 54. The job accepts exactly OwnFolders (IN-01) and drops a named outside row before the folder check (IN-05)
expected: The job accepts exactly OwnFolders (IN-01) and drops a named outside row before the folder check (IN-05)
result: pass
source: automated
coverage_id: 14-37 D3

### 55. OrdersPrefix gone from Infrastructure, three-folder wording, 13-REVIEW-W12 disposition updated
expected: OrdersPrefix gone from Infrastructure, three-folder wording, 13-REVIEW-W12 disposition updated
result: pass
source: automated
coverage_id: 14-37 D4

## Summary

total: 55
passed: 55
issues: 0
pending: 0
skipped: 0
blocked: 0

## Gaps

[none yet]
