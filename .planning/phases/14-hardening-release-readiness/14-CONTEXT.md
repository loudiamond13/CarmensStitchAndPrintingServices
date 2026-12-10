# Phase 14: Hardening & Release Readiness - Context
*Created: 2026-11-26T13:45:00-06:00 · Updated: 2026-12-10T14:00:00-06:00*

**Gathered:** 2026-11-26
**Status:** Ready for planning

<domain>
## Phase Boundary

The complete app, still on an empty database, is proven ready for release:
- reviewed end to end for security (CWE Top 25 and ATT&CK, CodeQL, ZAP);
- tested by hand for accessibility (keyboard, NVDA and VoiceOver);
- installable for staff as a PWA, with View Transitions on route changes;
- backed by runbooks for data requests, breaches, break-glass mail, lockout and backup restore.

Requirements: SEC-05, A11Y-05, PERF-06, PERF-07, LEGAL-06.

**Also in scope (owner, 2026-11-26, this discussion):**
- the full end-to-end suite goes green on every browser (D-25);
- every open "your review" item from earlier phases is closed through one review pack (D-26);
- a local restore drill of a real control-panel backup (D-07).

**Owner decisions closed here:** OD-13 (D-23), C-32 (D-24) and the "no staging site" question (D-01 to D-05).
- OD-10 was already closed by Phase 12 (12 D-01 to D-07, amended by 12.1 D-53, D-61, D-64).
- No open OD-14 item is known. Any WCAG clash found in this phase goes into the D-26 review pack.

**Not in scope:**
- automated database backups (D-51, chosen before the Phase 17 cutover);
- the D-56 table-drop list (needs its own owner yes);
- legacy data work (Phases 15 to 17).

</domain>

<decisions>
## Implementation Decisions

All rulings below: owner, 2026-11-26, in this discussion. Cite them as "14 D-xx".

### Security scans and audits with no staging site
- **D-01:** **ZAP runs in two places.**
  - (1) In CI, against a production-mode build of the app (Production settings) on CI's own SQL container with an empty test database.
  - (2) Once against the live site after each release deploy, started by the owner from GitHub Actions (`workflow_dispatch`).
  - Both runs use the ZAP **baseline** scan, which is passive: it crawls and reads answers but never attacks or submits forms. An active scan never points at the live site.
  - ZAP is Apache-2.0. Record its legitimacy and license check, and pin the action or image by SHA or digest.
- **D-02:** **The CI ZAP scan runs weekly** (added to `.github/workflows/weekly.yml`) **and once before each release** (part of the release gate). It does not run on every pull request.
- **D-03:** **Finding rules:**
  - High (and Critical) and Medium findings are fixed, or brought to the owner for a named acceptance.
  - Low and Info findings are listed in the report, each with an outcome: fixed, accepted, or false alarm.
  - Nothing is dropped silently.
- **D-04:** **The CI scan also scans signed in**, as a seeded test Manager on the empty test database, so the staff API answers are scanned. The live scan stays signed out. No real account, sign-in code or live data is used by a scanner.
- **D-05:** **Lighthouse is re-audited on the live site, on every public page, on mobile, at 95 or more.**
  - A shortfall caused by our code is fixed.
  - A shortfall caused by the host (for example a slow first response on shared hosting) goes to the owner for a named acceptance, with the evidence.
  - The CI Lighthouse check stays as it is.
  - The open `/gallery` choice (12-24) goes into the D-27 review pack.
- **D-06:** **Scanner visits are not counted in Visitor Stats.** The bot filter (12 D-21, `AnalyticsBots`) recognises the ZAP and Lighthouse user agents, and a test proves it.
- **D-07:** **Local restore drill.**
  - The owner makes one SmarterASP.NET control-panel backup and downloads it by FTP into `_local/`. It is never committed, uploaded or deployed.
  - It is restored into `(localdb)\MSSQLLocalDB` under a `CSPS_` name. It never goes into `CSPS_Dev`, `CSPS_Legacy_Restore` or any `BetsLLC_*` database.
  - The restore is checked (tables and row counts match, and the app opens against it), then the drill database is dropped.
  - The steps become a runbook, `docs/operations/backup-restore.md`.
  - The backup holds real data (staff accounts, quote requests), so the drill output stays on the owner's PC.
  - **Reversibility:** reversible. The drill only reads a copy.

### Manual accessibility passes (A11Y-05)
- **D-08:** **Claude writes, the owner runs.**
  - Claude writes a step-by-step script for each flow: the keys to press and what the screen reader should say.
  - Claude runs and records the keyboard-only pass itself.
  - The owner runs NVDA on their Windows PC and VoiceOver on their iPhone, and ticks pass or fail per step.
  - Each failure gets a recorded outcome, and any WCAG 2.2 AA failure is fixed before release.
- **D-09:** **Eight critical flows.** "Consent" is gone (12.1 D-59), so these are the flows:
  1. sign-in with the emailed code
  2. forgot password
  3. create an order
  4. record a payment
  5. add an expense
  6. Get a Quote with photos, on a phone
  7. Gallery and lightbox, including the phone tap zones (02 D-06)
  8. Quote inbox to order
- **D-10:** **Where each pass runs.**
  - **NVDA:** every flow, on the owner's PC against `CSPS_Dev`. Run the preflight first.
  - **VoiceOver:** every flow, on the iPhone against the live site.
  - **Staff flows on live** use the owner's own account. The test order and expense are named `TEST` and deleted afterwards.
  - **The test quote request is marked Spam.** Its photos then go within a day (13 D-04), and its text at the 6-month purge.
  - Audit entries from the test stay, because the audit log is append-only.

### Staff app install (PERF-06) and motion (PERF-07)
- **D-11:** **Built with `vite-plugin-pwa`** (MIT; pulls in Workbox, MIT), as the stack plan names it, with `injectRegister: null` so registration stays under the strict CSP. Before installing, Claude checks the exact version and the owner says yes:
  - age at least 14 days
  - advisories
  - open bugs and regressions
  - deprecation
  - license
- **D-12:** **Only the staff portal is installable.** The manifest scope covers the admin pages, and the installed app opens at the staff sign-in. Public pages get no manifest link, no service worker registration and no install prompt, so the public bundle budget and Lighthouse scores are untouched.
- **D-13:** **The service worker caches only static build assets and the app shell.** It never caches `/api/*` or any signed-in response, and tests prove it.
- **D-14:** **Update prompt:**
  - After a deploy, a banner says "A new version is available." with a Reload button.
  - The app never reloads by itself, so a half-filled form is never lost.
  - The banner stays until it is tapped or the app is next opened.
- **D-15:** **Offline page:**
  - With no signal, the installed app shows a plain page: "You're offline. Orders and payments need a connection. Try again when you have signal." with a Try again button.
  - Nothing is stored on the device.
  - The final wording goes through `/gsd-ui-phase 14` (OR-4: no long dash).

### Runbooks and sign-off (LEGAL-06, SEC-05)
- **D-16:** **A deletion request covers quote requests only.**
  - That person's quote requests and their photos are deleted.
  - Orders, payments and other money records stay unchanged, because they are kept forever as financial records (OD-10).
  - The reply to the customer says what was kept and why.
  - No "remove personal details" action is built.
  - **Researcher check:** confirm the inbox can truly delete a request. Today, Spam deletes the photos but keeps the text until the 6-month purge (13 D-04). If there is no real delete, the planner brings the gap to the owner before building anything.
  - **Researcher check:** confirm the Privacy Policy says orders are kept as financial records. Any wording change needs the owner's approval (12.1 D-73).
- **D-17:** **The owner is the Data Protection Officer (DPO).**
  - A Manager may do the day-to-day steps but brings every request and every possible breach to the owner.
  - The runbooks say "the owner" and put no name, email or phone in git.
- **D-18:** **Request handling:**
  - Requests to see, fix or delete data are answered within **15 days**.
  - We act only when the request comes from the email or phone number already on that person's quote or order, or they confirm by replying from it. Anything else gets one polite question before any data is shared.
  - No ID photos are asked for or kept.
- **D-19:** **Breach first steps:**
  - On a suspected breach, a Manager may at once, using the existing screens: deactivate the account, end its sessions, and set a temporary password. They then message the owner straight away.
  - These stay with the owner: changing host secrets, taking the site down (holding page), and any notice to the NPC or customers.
  - The breach steps follow the NPC 72-hour notice rule (RA 10173, NPC Circular 16-03) by default.
  - Claude is not a lawyer: the runbook marks the points the owner should confirm with the NPC or an adviser.
- **D-20:** **One active Manager is fine, with no two-Manager rule and no in-app warning.**
  - The lockout runbook documents waiting out the 15-minute lock, and the password reset by email.
  - A Manager lock with no second Manager to lift it (05 D-16) is fixed by a reviewed one-off step that Claude prepares on request. The owner says yes before it runs. It uses the ORM API, never inline SQL. It is not built in advance.
- **D-21:** **Break-glass mail and lockout runbooks** become their own pages in `docs/operations/`. They follow 04 D-29 and `bootstrap-manager.md`: if mail breaks, fix the SMTP settings (`mail-setup.md`). There is never a bypass of the emailed code.
- **D-22:** **How the owner signs:**
  - The security checklist (and the screen-reader results record) is a markdown file in `docs/operations/`.
  - The owner reads it and replies "signed" in chat.
  - Claude then adds `Signed: owner, <date>`, with no name, email or device id.

### Confirmed earlier rulings
- **D-23:** **OD-13 confirmed: OpenAPI and Scalar stay Development-only** (01 D-14). A test proves `/openapi/v1.json` and `/scalar` answer 404 in Production.
- **D-24:** **C-32 confirmed as built:** Data Protection keys are encrypted with the host-secret certificate (`ProtectKeysWithCertificate`, `docs/operations/data-protection-rotation.md`). Phase 14 checks that the live logs show no unencrypted-key warning, and adds a row to the security checklist.

### Release blockers from the backlog
- **D-25:** **The full end-to-end suite must be green on every browser project** (Chromium, Firefox, WebKit, iPhone) before release.
  - Phase 14 includes a debug plan for the known WebKit and iPhone failures and the Firefox flakes (09-30, the 12.1 final gate, 12.1 D-139).
  - A still-flaky test is re-run alone and recorded, never hidden.
  - A green full run is the evidence for "release ready".
- **D-26:** **One review pack closes every open owner-review item.**
  - Phase 14 collects every open item in STATE.md into one review pack (the `docs/web/owner-review.md` pattern), each with Claude's recommendation first.
  - The owner rules them in one sitting, and Phase 14 builds what is chosen. Nothing is left open at release.
  - Known items:
    - 09-08 photo-list looks and wording
    - 12-13 Staff Login target size
    - 12-20 map card notes
    - 12-24 `/gallery` Lighthouse and notes
    - 12-25 trend chart choices
    - the 06-21 two-minute retry wait
    - the cancelled-request logging quick task (06 D-59)
  - The planner adds any other open item it finds.
  - Excluded: items owned by later work (D-51 backup automation, the D-56 drop list, the legacy phases).

### UI-SPEC rulings (owner, 2026-11-26, `/gsd-ui-phase 14`)
These answer the open questions in `14-UI-SPEC.md` (OQ-1 to OQ-4) and the owner calls the UI checker found.
- **D-27 (OQ-3):** the update banner adds a second line, "Save your work first, then reload." Only Site Content warns before leaving a page today, so this protects half-filled forms. Amends D-14's wording.
- **D-28 (OQ-1):** no in-app "Install app" button. Staff install from the browser menu, and a short how-to page in `docs/operations/` shows the steps.
- **D-29 (OQ-2):** no offline strip while the app is already open. Each action keeps today's failure message and every form keeps what was typed. The offline screen (D-15) shows only when a page opens with no signal.
- **D-30 (OQ-4):** under reduced motion the loading spinner keeps its slow turn (one turn every 2.4 seconds, spec §10). Every other animation, transition and smooth scroll stops. Narrows PERF-07's "all motion stops" for this one indicator.
- **D-31:** the offline screen button reads "Try Again" (Title Case, matching every other button and the existing error screen). Amends D-15's "Try again".
- **D-32:** the offline screen uses the staff sign-in card look (the AuthFrame: "CSPS Admin" label, heading, one button). Amends D-15's "plain page". The D-15 words stay as written.
- **D-33:** the smaller choices the UI-SPEC made are accepted as working defaults. The owner checks them for real at `/gsd-ui-review 14` and may change any of them then:
  - a new version is checked for when the app opens and when it comes back to the front, at most once an hour;
  - pending button text "Reloading" and "Checking";
  - the failed-retry line "Still no signal. Check your mobile data or Wi-Fi, then try again.";
  - no automatic retry on the offline screen;
  - the offline screen also shows in an ordinary admin browser tab once the service worker is installed, and on `/admin/login`;
  - the banner sits under the top bar, scrolls with the page, has no close button, also shows on the sign-in screens, and Reload in one tab updates every tab;
  - the manifest settings beyond name, icons and colour (`id`, `start_url` `/admin/login`, `display: standalone`, `background_color`, no orientation, no shortcuts), the manifest description and the iPhone app title;
  - no page fade for Back and Forward, the phone menu drawer, URL-only changes, dialogs or the lightbox;
  - the admin head tags are added on entry to `/admin` and removed on leaving.

### Research rulings (owner, 2026-11-27, `/gsd-plan-phase 14`)
These answer the open questions in `14-RESEARCH.md` § Open Questions (numbers in brackets).
- **D-34 (Q2):** BlueOak-1.0.0 is allowed in the build scope too (the glob 11 / minimatch 10 tree that vite-plugin-pwa brings). Widen the existing exception's scopes; nothing from these packages ships in the app.
- **D-35 (Q3):** before the two npm audit exceptions expire on 2026-12-14, a plan task first checks for a fixed version. If none exists, it renews both with reasons that also name the Workbox path and a new expiry, for the owner's approval. The CI audit gate must not fail on 2026-12-15.
- **D-36 (Q4, D-04):** the CI ZAP scan signs in through a CI-only console tool (option A). The tool refuses any database but a loopback container DB (like DevSeed's guard) and reads the queued invite and sign-in code emails from the outbox, so a script walks the real flow: invite, set password, sign in, code. No token minting and no change to the app.
- **D-37 (Q1, D-16):** a quote request that became an order is kept. No code change. The deletion runbook says it stays with its order as a bookkeeping record, and the reply to the person explains this in plain words.
- **D-38 (Q5, D-02):** `deploy.mjs` refuses to deploy a commit unless a successful `zap.yml` run exists for that exact SHA, the same way it already looks up the CI package.
- **D-39 (Q8):** the CodeQL high alert at `web/scripts/deploy.mjs:363` is fixed in code: normal certificate validation stays on and the SHA-256 pin is kept through a custom `checkServerIdentity`. No dismissal.
- **D-40 (Q9, D-07):** the restore drill compares against the Orders, Users and Quote Requests counts the live admin shows at backup time, plus `RESTORE VERIFYONLY`, `DBCC CHECKDB`, the metadata-only receipt and the latest `__EFMigrationsHistory` row matching the deployed release. No SQL runs on production.
- **D-41 (Q6):** if the service worker slows the e2e suite or breaks `page.route` mocking, service workers are blocked in the shared Playwright `use` and allowed only in the PWA specs.
- **D-42 (Q7):** the three UI-SPEC deviations are accepted and recorded as SPEC-DEVIATION entries: scope `/admin` (not `/admin/`, so the dashboard is included); `injectRegister: false` (not the deprecated `null`); a committed manifest file with the plugin's `manifest: false` (so public pages get no manifest link). The owner sees them again at `/gsd-ui-review 14`.
- **D-43 (Q10, D-08):** NVDA is allowed as a hand-run tool. The "never GPL" rule covers code and packages in the project, not separate programs on the owner's PC. The a11y record names NVDA as a tool, not a dependency.
- **D-44 (Q11):** the live Lighthouse re-audit runs from GitHub Actions. If a page scores under 95, it is re-run from the owner's PC before any shortfall is put down to the host.
- **Review-pack item (Q12):** the spinners in `media.recipe.ts` and `orderPhotos.recipe.ts` stop fully under reduced motion, while D-30 keeps the button spinner's slow turn. Kept as built; listed in the D-26 review pack.
- **Doc fixes, no ruling (Q13):** D-05's "D-27 review pack" means the D-26 pack; the `legalPrivacy.ts` header comment that calls the policy a draft is corrected.

### Execution rulings (Phase 14)
The D-26 review pack rulings (plan 14-10). The owner answered the whole pack on 2026-11-28 with "Approve all (Recommended)", so every item R-01 to R-50 takes option A. Full wording, states and the build list are in `14-REVIEW-PACK.md` (Rulings, Builds chosen). All builds are planned in Phase 14 before release. D-45 to D-48 were first written in their plan SUMMARYs and were added here by plan 14-26.
- **D-49 (R-01):** keep the order photo list points 1 to 4 as built; the owner looks at 390, 820 and 1440 px on the dev site. (owner, 2026-11-28)
- **D-50 (R-02):** add an "inserted element" exception kind to the look-equality test. (owner, 2026-11-28)
- **D-51 (R-03):** measure the Staff Login link at 390 px; give it `hitAreaClasses` only if under 44 px. (owner, 2026-11-28)
- **D-52 (R-04):** fix the two slips in the Phase 12 UI spec document only. (owner, 2026-11-28)
- **D-53 (R-05):** leave the map status line focus ring as built. (owner, 2026-11-28)
- **D-54 (R-06):** run the Lighthouse gate host on seeded `CSPS_E2E`; the live D-05 audit checks the real photos. (owner, 2026-11-28)
- **D-55 (R-07):** build the trend chart scale top so the middle line is a whole count under 10; keep the rest as built. (owner, 2026-11-28)
- **D-56 (R-08):** keep the showcase as built; retire a consent demo only if a leftover is found. (owner, 2026-11-28)
- **D-57 (R-09):** keep the Visitor Stats choices as built; build an error state for a failed business-day call only if it is missing. (owner, 2026-11-28)
- **D-58 (R-10):** leave the unused `analytics-retention` cursor row. (owner, 2026-11-28)
- **D-59 (R-11):** approve the Phase 9 executor wording as built. (owner, 2026-11-28)
- **D-60 (R-12):** the draft photo line reads "Photo removed. N photos left." (owner, 2026-11-28)
- **D-61 (R-13):** keep the Phase 9 behavior choices as built. (owner, 2026-11-28)
- **D-62 (R-14):** confirm the two Phase 7 logic changes as built. (owner, 2026-11-28)
- **D-63 (R-15):** keep the order audit lines as built. (owner, 2026-11-28)
- **D-64 (R-16):** keep the 2 minute duplicate-request wait. (owner, 2026-11-28)
- **D-65 (R-17):** log a cancelled request as Information with status 499. (owner, 2026-11-28)
- **D-66 (R-18):** debug the same-email create race and map it to the email field error. (owner, 2026-11-28)
- **D-67 (R-19):** keep the 300 ms speed limits; run them alone first. (owner, 2026-11-28)
- **D-68 (R-20):** watch the load flakes; fix the test-only seeder race only if it repeats; never loosen. (owner, 2026-11-28)
- **D-69 (R-21):** the Firefox console guard ignores exactly the aborted font download line, Firefox only. (owner, 2026-11-28)
- **D-70 (R-22):** 30 second showcase waits; speed up or split the slow D-05 case; nothing skipped. (owner, 2026-11-28)
- **D-71 (R-23):** find the Contact page tabbing cause first; the owner sees before and after pictures of any page change. (owner, 2026-11-28)
- **D-72 (R-24):** exclude the Testing-image tests from Release builds. (owner, 2026-11-28)
- **D-73 (R-25):** clear the Vitest cache at the start of `verify`. (owner, 2026-11-28)
- **D-74 (R-26):** keep the public JavaScript limit and the stop-and-ask rule. (owner, 2026-11-28)
- **D-75 (R-27):** pin Newtonsoft.Json 13.0.4 centrally, with the exact version check shown before install. (owner, 2026-11-28)
- **D-76 (R-28):** add the live setup and device checks to the release checklist and the plan 14-28 pass. (owner, 2026-11-28)
- **D-77 (R-29):** accept the information-only lines. (owner, 2026-11-28)
- **D-78 (R-30):** the owner checks screens on the dev site; retire the stale Phase 2 section of the screenshot tool. (owner, 2026-11-28)
- **D-79 (R-31):** a `maintenance` GitHub environment limited to `main` holds the key; the owner does the GitHub setting. (owner, 2026-11-28)
- **D-80 (R-32):** approve every remaining parked backlog entry as built. (owner, 2026-11-28)
- **D-81 (R-33):** run the font follow-up (package check and the owner's yes first) and a layout shift task before the D-05 live audit. (owner, 2026-11-28)
- **D-82 (R-34):** rename the gallery viewer tap zones to "Previous image" and "Next image"; decide the other two at the NVDA pass. (owner, 2026-11-28)
- **D-83 (R-35):** sign AR-09-01 to AR-09-05 at the security checklist signing (plan 14-29). (owner, 2026-11-28)
- **D-84 (R-36):** add the `outside-folder` count step, fix the runbook row and the D-45 done note, leave empty folders. (owner, 2026-11-28)
- **D-85 (R-37):** check the CodeQL alerts on the pull request run; no dismissal without the owner's yes. (owner, 2026-11-28)
- **D-86 (R-38):** the owner reads the security review sentences at the plan 14-29 signing. (owner, 2026-11-28)
- **D-87 (R-39):** keep page fades Chromium-engine only (D-48). (owner, 2026-11-28)
- **D-88 (R-40):** keep the two media spinners still under reduced motion. (owner, 2026-11-28)
- **D-89 (R-41):** accept that a deploy stops if Node does not trust the host certificate. (owner, 2026-11-28)
- **D-90 (R-42):** redeploying an older release needs a `zap.yml` run on its tag first. (owner, 2026-11-28)
- **D-91 (R-43):** also run `zap.yml` on a pull request that changes the ZAP files. (owner, 2026-11-28)
- **D-92 (R-44):** leave quote request contact details and message uncorrectable. (owner, 2026-11-28)
- **D-93 (R-45):** add an `offline` action to the Deploy workflow. (owner, 2026-11-28)
- **D-94 (R-46):** the one-off Manager unlock (D-20) is preferred over `bootstrap-manager`. (owner, 2026-11-28)
- **D-95 (R-47):** keep the "confirm with the NPC or an adviser" marks. (owner, 2026-11-28)
- **D-96 (R-48):** run the restore drill once on a small backup in plan 14-17 and read the receipt. (owner, 2026-11-28)
- **D-97 (R-49):** confirm the drill counting rule on the first run, then tighten `backup-restore.md`. (owner, 2026-11-28)
- **D-98 (R-50):** keep (g) and (j); do (i) and (k) in plan 14-28; skip step 2.9 on live unless asked. (owner, 2026-11-28)
- **D-99 (14-13 lock-file bump approval):** the 14 dev and build only packages that installing vite-plugin-pwa 2.0.0 moved to newer patch versions within range are accepted (Babel 7.29.13 and 7.29.14 parts, @types/estree 1.0.10, baseline-browser-mapping 2.11.37, browserslist 4.29.5, caniuse-lite 1.0.30001826, electron-to-chromium 1.5.485, node-releases 2.0.64, update-browserslist-db 1.3.4; full list in `14-13-SUMMARY.md`). Owner answer: "Accept the bumps (Recommended)". (owner, 2026-11-28)
- **D-45 (14-01 ZAP image):** the ZAP container `ghcr.io/zaproxy/zaproxy:2.17.0@sha256:9624669db72f54d86c4b46a7064518bd9bf79d8c61a4c31befa9923489f328af` is approved, pinned by its digest. It runs only on GitHub runners (the CI scan and the owner-started live audit), never on this PC, and any later ZAP version needs a new owner yes. Owner answer: "Approve 2.17.0 (Recommended)". Copied from `14-01-SUMMARY.md`. (owner, 2026-11-27)
- **D-46 (14-02 vite-plugin-pwa):** vite-plugin-pwa 2.0.0 is approved as an exact-pinned dev dependency, including its prerelease transitive @trickfilm400/rollup-plugin-off-main-thread 3.0.0-pre1 (installed by plan 14-13). Copied from `14-02-SUMMARY.md`. (owner, 2026-11-27)
- **D-47 (14-14 audit exceptions):** audit exceptions for GHSA-3g3m-2fjr-6pw4 (glob) and GHSA-g3hv-75wg-m249 (minimatch) renewed 30 days to 2026-12-28; Dependabot alert 6 dismissed as tolerable risk. Owner answers: "Renew 30 days (Recommended)" and "Dismiss after renewal (Recommended)". (owner, 2026-11-28)
- **D-48 (14-06 page-fade guard):** page fades never run for Back/Forward or under reduced motion (a guard at router creation), and run only in Chromium-engine browsers; Safari and iPhone get no fade. Copied from `14-06-SUMMARY.md`. (owner, 2026-11-27)
- **D-100 (14-15 header button):** "Get a Quote" in the site header stays a plain navigate, no fade, because of the public JS budget (the Privacy row was 149.94 of 150 KB, and switching it gave 150.25 KB). Switch it in a later plan once there is about 0.3 KB of room. Owner answer: "Leave it plain (Recommended)". (owner, 2026-11-28)
- **D-101 (14-15 session redirects):** redirects when a session ends on its own (the AdminLayout and AuthLayout session navigators) change the page instantly, no fade. Fades are only for moves the person starts (UI-SPEC W4). Owner answer: "Instant, no fade (Recommended)". (owner, 2026-11-28)
- **D-102 (14-19 CI scan database):** the bootstrap-manager guard allows CSPS_Zap only on a loopback server with an explicit port (`127.0.0.1,<port>` or `localhost,<port>`) and still requires `--confirm-database CSPS_Zap`; LocalDB and every other name stay refused. Owner answer: "Allow CSPS_Zap narrowly (Recommended)". (owner, 2026-11-28)
- **D-103 (14-21 worker kill switch):** the CI package build reads a GitHub repository variable (off by default) and passes it as `CSPS_PWA_SELF_DESTROY` to the web build, so the kill switch can ship through the normal CI and Deploy path. Built as a gap plan before 14-26. Owner answer: "Wire it to a repo variable (Recommended)". (owner, 2026-11-28)
- **D-104 (14-22 parity build size):** the look-only `parity` build (`vite build --mode parity`, never shipped) skips the public JS size check, so `npm run parity` can run again. The `budget` and `production` builds keep the 150 KB limit unchanged (D-42, D-74). Built as G-02 in the wave 3 fix pass. Owner answer: "Skip size check there (Recommended)". (owner, 2026-11-29)
- **D-105 (14-22 staff head tags):** leaving the staff portal removes the staff-app head tags, including the ones the server wrote on a direct load; the next admin layout adds them back. Built as G-03 in the wave 3 fix pass. Owner answer: "Remove on leaving (Recommended)". (owner, 2026-11-29)
- **D-106 (14-22 preload warning):** the Chromium "preload found but not used" warnings on worker-controlled pages are accepted. They stay as the two exact-match console allowances confined to `pwa.spec.ts`, with no public code change. Owner answer: "Accept it (Recommended)". (owner, 2026-11-29)
- **D-107 (wave 3 review WR-02, deploy certificate):** msdeploy no longer gets `-allowUntrusted` by default, so it checks the host certificate itself. A clearly named opt-in switch turns the skip back on for a single deploy if the host ever breaks the check. Built in the wave 3 fix pass. Owner answer: "Off unless chosen (Recommended)". (owner, 2026-11-29)
- **D-108 (wave 3 review IN-03, scan database guard):** D-102 stays as it is. The bootstrap-manager guard does not also require GitHub Actions, so the CSPS_Zap scan database can still be set up locally on a loopback server with an explicit port. Owner answer: "Keep D-102 as is (Recommended)". (owner, 2026-11-29)
- **D-109 (wave 3 fix pass, IN-06 side point):** a failed staff-app update check, for example while offline, waits for the next hourly check. It does not retry sooner. D-33 is unchanged. Owner answer: "Keep once an hour (Recommended)". (owner, 2026-11-29)
- **D-110 (plan 14-18, Task 2c, R-23/D-71):** the quote form's message box scrolls its whole box into view (within the page's scroll padding) when it gets focus, because Safari and iPhone show only its first line otherwise. Nothing drawn changes. The D-10 device pass (14-28) checks on a real iPhone that the page does not jump when the keyboard opens. Owner answer: "Approve the fix (Recommended)". (owner, 2026-11-29)
- **D-111 (wave 4 code review, IN-03):** on the shorter footer at phone width, the Staff Login 44 px tap area (D-51) overlaps about 6 px of the Accessibility Statement link's tap area. It stays as is: both links keep a full 44 px at their centre, and the fix that changes nothing on screen does not fit the public JS budget. Owner answer: "Leave it as is (Recommended)". (owner, 2026-11-29)
- **D-112 (wave 5 code review, WR-01):** a first session check that times out or is cancelled keeps today's admin error screen ("Reload Page"), not the offline screen. A slow server looks the same, and Reload fits it. A timeout or cancel is not a server answer, so it must not switch the offline check off for the rest of the visit. Owner answer: "Error screen (Recommended)". (owner, 2026-11-30)
- **D-113 (wave 5 code review, WR-06):** the reset-password, accept-invite and confirm-email pages keep their own failure message when opened with no signal, not the offline screen. People open them from an email while they have signal. This narrows UI-SPEC W3's "any /admin page" for these three routes. Owner answer: "Leave as is (Recommended)". (owner, 2026-11-30)
- **D-114 (wave 6 code review, IN-04):** the security checklist's Signed date only has to be a real date that is not in the future. It does not have to be on or after the newest Done date, so re-running a test after the signing does not force a new signature. Owner answer: "No date rule (Recommended)". (owner, 2026-11-30)
- **D-115 (gap planning, plan check warning 1):** the five Phase 13 wave 12 follow-ups (IN-01 to IN-05 in `13-REVIEW-W12.md`) that D-84 folded into "the Phase 13 review fix" are built in plan 14-37 instead, because that fix never ran. Plan 14-37 marks them done in the `13-REVIEW-W12.md` disposition table, so they are not done twice. Owner answer: "In plan 14-37 (Recommended)". (owner, 2026-12-01)
- **D-116 (plan 14-34, R-02 parity, footer wrapper):** the full public footer wraps its bottom row in one plain block that holds the Legal row and the approved flex row. The parity check pairs the trees in the test-only reference fragment: the approved bottom row gets the same plain wrapper, with the border and spacing on the wrapper. The live footer does not change, and every style is still compared exactly. Owner answer: "Fix the test copy (Recommended)". (owner, 2026-12-01)
- **D-117 (plan 14-34, R-02 parity, Staff Login tap area):** the D-51 44 px tap area on the footer Staff Login link (`position: relative` and an invisible `::before`) is added to the reference rulings layer (`web/visual/reference/rulings.css`, tested in `rulings.test.ts`), the same way the sign-in links' tap areas were handled. It is not a registry exception. Nothing on screen changes. Owner answer: "Add it to design rules (Recommended)". (owner, 2026-12-01)
- **D-118 (plan 14-34, owner-review page):** the Phase 9 owner-review item `removed-line` (should a removed draft photo say "Photo removed") is marked settled by D-60 and built by plan 14-33, so it no longer shows as an open question. Owner answer: "Mark it done (Recommended)". (owner, 2026-12-01)
- **D-119 (wave 7 code review, WR-06):** CI does not add a Release build of the test projects. The Release-only build break stays guarded by the local `ReleaseBuildTests` guard, made sturdier in the wave 7 fix pass (it reads type names reliably and ignores names in comments). Owner answer: "Keep the local test". (owner, 2026-12-01)
- **D-120 (plan 14-39, R-33 font tool):** the brand fonts are cut down with fontTools 4.68.0 and brotli 1.2.1 (both MIT), installed with exact versions and file hashes into the git-ignored `tools/fonts/.venv` on this PC only. The tool runs by hand when the fonts are made again; the cut font files are committed, and nothing new runs in CI, the build or the live site. The OFL-1.1 license text goes with the font files. Owner answer: "fontTools (Recommended)". (owner, 2026-12-02)
- **D-121 (plan 14-41, R-33 layout shift; replaces Phase 2 D-41 R2-19):** `local("Arial Narrow")` is removed from the `"Barlow Condensed Fallback"` face (in `web/src/ui/base.css`, the reference `web/visual/reference/rulings.css` and the pinned value in `web/scripts/font-metrics.test.ts`). Its `size-adjust` was measured for Arial, so on a device with Arial Narrow the stand-in was too narrow and the /products and /contact headlines moved about 46 px when Barlow Condensed loaded (CLS 0.041 and 0.043, down to about 0.001 without it). Arial Narrow stays further down `--font-display`, without the size change. The settled pages are byte-identical before and after. Owner answer: "Drop Arial Narrow (Recommended)". (owner, 2026-12-02)
- **D-122 (wave 8 code review IN-09, R-33 first paint on phones):** measure a second Barlow Condensed stand-in face against Roboto, the stock Android sans, and add it to the fallback chain. Today the face lists only Arial, Liberation Sans and Arimo, none of which a stock Android phone has, so the headline first shows in the generic sans at full size and can move when Barlow loads. The numbers are measured, never guessed, with the same layout-shift re-check as plan 14-41. No new package and no cost. Built in a new gap plan. Owner answer: "Measure Roboto face (Recommended)". (owner, 2026-12-02) **Built in plan 14-43 (2026-12-05):** the face "Barlow Condensed Roboto Fallback" (local Roboto only, right after the Arial face) with size-adjust 74.62%, measured from Roboto Regular under D-152 (Task 1 commits 172918b4 and 0614d9e1); the layout-shift guard checks it in every engine (Task 2 commit 4ed2e381). The real Android check is device check D.5 in plan 14-28.
- **D-123 (wave 8 code review WR-01 follow-up):** a stored photo file whose id the removal job refuses (an empty, `.` or `..` part, or a character outside the plain set) is left alone by both the stray sweep and the removal job, and no run line counts it. The app never makes such ids. Owner answer: "Leave it (Recommended)". (owner, 2026-12-02)
- **D-124 (wave 8 code review IN-02 follow-up):** the font tool tests in `tools/fonts/test_subset_fonts.py` run by hand only, like the tool itself (D-120). Nothing is added to CI. Owner answer: "Keep manual (Recommended)". (owner, 2026-12-02)
- **D-125 (PR #34, npm audit gate, 2026-12-02):** tar 8.0.5 is forced through `overrides` for 11 advisories published 2026-12-02 (10 high), with the 14-day cool-down waived as a security fix; the license check only reads `node_modules`, and the license gate passes. Because tar is now a pin, BlueOak-1.0.0 (already approved for tools in D-26 of Phase 2) joins the registry policy and the CI dependency-review allow-list; the npm license gate still keeps it out of shipped code. cross-spawn 7.1.0 (critical, ESLint only, cool-down waived) and ws 7.5.14 / 8.23.0 (Lighthouse only, aged) move in the lock file only. The `tar` and `cross-spawn` lines in `web/.npmrc` come out once they age (2026-12-16 and 2026-12-12). Owner answers: "Force tar 8 now", "Add BlueOak to CI list", "Yes, 7.1.0 now", "Yes, update ws". (owner, 2026-12-02)
- **D-126 (PR #34, npm audit gate):** the new glob (GHSA-qxr8-q827-836c) and minimatch (GHSA-c859-jr93-m5j4) moderate advisories are accepted to 2026-12-14. Their fixes are major versions the tools do not support yet, the same case as D-47. Owner answer: "Accept to 2026-12-14". (owner, 2026-12-02)
- **D-127 (PR #34, react-router):** react-router stays at 8.4.0 for now and its two high advisories (GHSA-2rq8-3rm6-2w8f, GHSA-qhgm-jj2j-75wj) are accepted to 2026-12-16. They hit server rendering and server data streaming, which this browser-only app does not use. The fix (8.5.2, owner-approved) pushed the Privacy page to 150.35 KB, over its 150 KB budget (8.4.0: 149.23 KB on main). **Phase 14 must bump react-router to 8.5.2 and trim the Privacy page under 150 KB before 2026-12-16**, when the exceptions expire and the audit gate fails. Owner answer: "Defer router to Phase 14". (owner, 2026-12-03) **Done 2026-12-03:** react-router is 8.5.2 and both exceptions are removed. 8.5.2 put Privacy at 150.90 KB and Contact at 150.05 KB (the router grew the entry chunk every page loads). The legal-page trim moves code only: `formatCalendarDate` moved to `web/src/utils/calendarDate.ts` (re-exported by `format.ts`), and `ProductsError` moved to its own file, so the legal pages skip the rest of `format.ts` and the loading regions. A first Contact trim (the public banner in place of `ErrorState`) pushed the Quote form over 45 KB and was undone by D-130. With the staff icons split out (plan 14-42), the production build measures Privacy 146.54 KB, Contact 146.91 KB, Home 145.37 KB, admin 232.98 KB and the Quote form 43.92 KB (44.48 in the budget build). 8.5.2 also lists the React type packages as optional peers, so the license tool now counts `@types/react-dom` (MIT, types only, nothing ships) in the production tree; `web/THIRD-PARTY-NOTICES.txt` was regenerated and credits it (34 packages).
- **D-128 (sync with main, terser):** terser moves from 5.51.2 to 5.51.3 in the lock file only (vite and workbox-build ask for ^5) to fix GHSA-6jpm-p5cq-9q44 (moderate, source maps can leak the input source). terser is build-only and never ships. 5.51.3 was 13 days old, so the owner waived the last day of the cool-down as a security fix; the `terser` line in `web/.npmrc` comes out after 2026-12-04. Owner answer: "Update now, skip 1 day". (owner, 2026-12-03)
- **D-129 (D-127 bump, page fade):** react-router 8.5 marks the `viewTransition` option on `Link` as deprecated in favour of React's `<ViewTransition>` (React 19.3 has it). The option still works in v8, so the PERF-07 page fade stays as built: the three uses (`UiLink.tsx`, `links.test.tsx`, `test/viewTransitionSpy.tsx`) carry a one-line `no-deprecated` lint exception naming this ruling. Moving to React's `<ViewTransition>` is a recorded follow-up (`deferred-items.md`), due before react-router 9. Owner answer: "Keep it, note it (Recommended)". (owner, 2026-12-03)
- **D-130 (D-127 bump, size limits):** the first D-127 trim fitted Privacy and Contact, but it moved the HttpError code (0.72 KB) from the Contact page into the Quote form's download, so the budget build measured the Quote form at 45.10 of 45.00 KB. All 73 icon drawings ship in the entry chunk every page loads (a throwaway build without them measured about 5.9 KB less on every public page). The staff-only drawings move to the staff side in gap plan 14-42, and the Contact page goes back to the shared error banner. No limit moves. Owner answer: "Split staff icons out (Recommended)". (owner, 2026-12-03)
- **D-131 (plan 14-17, restore drill):** the live database has no orders or quote requests yet (the legacy import has not run), so today's drill proves only that a real host backup restores, passes its checks, carries the deployed schema and opens the app. It runs now with the owner's live values, and it is repeated after the legacy data import and before go-live (backlog item), when the counts prove real data survives. Owner answer: "Run now, repeat later (Recommended)". (owner, 2026-12-03)
- **D-132 (plan 14-40, R-49 / D-97):** the restore drill counts are read from screens that add up to every row the script counts: Orders is the Orders page plus Deleted Orders, Users is the Users page with All statuses (the script adds the hidden Legacy / unassigned holder row), Quote Requests is the Open, Converted, Closed and Spam filters added together. Written into `docs/operations/backup-restore.md` step 2. Owner answer: "Use Claude's table (Recommended)". (owner, 2026-12-03)
- **D-133 (phase gate 14-26, PERF-02):** mobile Lighthouse Performance on the public pages measures 0.92 to 0.95 and LCP 2.35 to 2.8 s, under the 0.95 target. The owner accepts the score: the Performance category becomes report-only like LCP (D-29). It is printed on every run and a miss is a warning, while a missing score still fails. Accessibility, Best Practices, SEO, CLS and TBT keep failing the gate, locally and in the live audit. The 0.95 target is unchanged. D-122 (the Roboto stand-in measurement) stays open. Owner answers: "accept the score, adjust the gate so it wont fail", then "Performance not gated". (owner, 2026-12-03)
- **D-142 (plan 14-26, keyboard pass, owner question A):** the a11y record's scripts (`docs/operations/a11y-manual-passes.md`) are corrected to match the built screens, before the plan 14-28 NVDA and VoiceOver passes, so those passes are judged against what was built. The nine steps are 1.14 and 2.1 (first Tab stop on the new page), 2.7 (Confirm new password has its own Show password button), 3.3 (Address is one line), 3.6 (the form opens with an empty Item 1, no Preview mark), 3.8 (four tabs, Items is 1 of 4, Refunds only when owed), 4.10 (the delete dialog asks for the order number) and 6.5 and 6.7 (Take Photo and Choose Photos show only on touch screens; a PC shows the drop zone with a browse button). No app change. Run as follow-up work after plan 14-26, not inside it. (owner, 2026-12-04)
- **D-143 (plan 14-26, keyboard pass, owner question B):** two hints are linked to their control with `aria-describedby`, in a small fix plan, failing test first: 6.4 the photo rules line under Choose Photos, and 8.7 the Internal notes hint "Only staff see these. A note can't be changed or removed after it's added." to the note box. Nothing changes on screen. Run as follow-up work after plan 14-26, not inside it. (owner, 2026-12-04)
- **D-144 (plan 14-26, keyboard pass, owner question C):** the Add Expense dialog's scrollable body is added to flow 5 step 5.3 of the a11y record as one more Tab stop, as part of the D-142 correction. The dialog body takes focus only while it scrolls (a region named by the dialog title, `tabindex="0"`, so a keyboard can scroll it); it sits between Close and Date. No app change. (owner, 2026-12-04)
- **D-145 (plan 14-26, keyboard pass, owner question D):** the e2e guard (`web/e2e/fixtures.ts`) ignores exactly one Firefox console warning, "Layout was forced before the page was fully loaded. If stylesheets are not yet loaded this may cause a flash of unstyled content.", and only when its source file is `debugger eval code` (a line the test itself causes through `page.evaluate`, in the `@layout-shift` cases that hold the fonts while they measure). The same warning from any other file, and every other warning, still fails. A self-test proves both sides, and `docs/web/e2e.md` has a row in "What the guard ignores" citing D-145. No app change. (owner, 2026-12-04)
- **D-146 (plan 14-26, keyboard pass, owner question E):** on a PC the drop zone's "browse" button is linked to the photo rules line with `aria-describedby`, the same way D-143 linked Choose Photos (`QuotePhotoPicker`). Failing test first. Nothing changes on screen. The keyboard walk (flow 6) checks the description and the a11y record's step 6.5 says it. (owner, 2026-12-04)
- **D-147 (plan 14-26, keyboard pass, owner question F):** the a11y record says once, under "How to read a script", that the body of any dialog that scrolls is one more Tab stop (a region named after the dialog), shown only while it scrolls. No app change. The D-144 entry in step 5.3 stays. (owner, 2026-12-04)
- **D-148 (waves 9 and 10 code review, WR-01, restore drill Users count):** option 1. The restore drill counts only the users the Users page counts: `SELECT COUNT_BIG(*) FROM [CSPS_RestoreDrill].[dbo].[AspNetUsers] WHERE [DeletedAtUtc] IS NULL AND [Id] <> @holder`, with `LegacyHolder.Id` as `@holder`, compared with `-ExpectedUsers` with no "+ 1". Deleted staff accounts (soft deleted, kept as rows) and the hidden holder row are left out on both sides, so a good backup no longer reads Mismatch once an account was deleted. The drill is an owner-run ops script, not application code, so this one count is allowed there (it already queries SQL). A failing test in `RestoreDrillScriptTests` pins the rule first, and `docs/operations/backup-restore.md` says how Users is counted. This also settles IN-01: the receipt no longer shows the owner's number plus 1. Amends the Users part of D-132. (owner, 2026-12-05)
- **D-149 (waves 9 and 10 code review, IN-06, Lighthouse Performance floor):** no floor. The Performance score stays report-only as D-133 set it; a low score is a warning, never a failure. No code change. (owner, 2026-12-05)
- **D-150 (waves 9 and 10 code review, IN-09, Take Photo):** Take Photo is not linked to the photo rules line. Only Choose Photos is, as D-143 set it (and the drop zone's browse button, D-146). The slot's rules line is still built from the `limits` it receives, failing test first. (owner, 2026-12-05)
- **D-151 (debug session orders-list-deadlock-matrix, Admin `GET /api/v1/orders` deadlock 500 in the parallel authorization matrix test):** option A. The staff ledger read resets its pooled connection to read committed after its serializable transaction (D-105). Chosen over a separate connection pool for the ledger read and over a change to the snapshot isolation setting. Why: SQL Server keeps the serializable level on the pooled connection after the transaction ends, so the next request on that connection read at serializable, took range locks on Orders and lost a deadlock to a writer. `StaffMoneyReader.GetLedgerPageAsync` now holds its connection open, and in a `finally` begins and commits one read committed EF transaction on it before closing it (no SQL text, no new package, no schema change). A failing test came first (`StaffLedgerConnectionResetTests`, 6916a326) and an architecture test (`IsolationLevelGuardTests`) fails if any other file under `src/` names an isolation level or the reader loses the reset. Fixed in a08b5cf5. (owner, 2026-12-05)
- **D-152 (gap plan 14-43, D-122 Roboto measurement):** the owner approved downloading Roboto's regular font file (Apache-2.0) from Google's official googlefonts Roboto GitHub repository or release, into a new empty folder in the session scratchpad, only to measure it; it is never committed, shipped or served. The owner also confirmed the file is googlefonts/roboto-2 `src/hinted/Roboto-Regular.ttf`, 515,100 bytes, and approved drawing the headlines with it once in the local test browser (plan 14-43 Task 1 step 6), then deleting it. (owner, 2026-12-05)
- **D-153 (gap plan 14-43 step 8, the Roboto trial):** keep the Roboto stand-in face with the measured values. Every matched headline kept its lines and moved 0 px. The one move over 1 px, 24 px on /contact at 360 px, comes from the "Archivo Fallback" body face (the lead paragraph wraps to 4 lines before Archivo arrives and 3 after), outside D-122, and shows with Arial too. It goes on the after-release follow-up list in `deferred-items.md` and is not fixed in Phase 14. Owner answer: "Keep it, list the 24 px (Recommended)". (owner, 2026-12-05)
- **D-154 (scope rule for the rest of Phase 14):** anything new the checks find from now on goes on the after-release follow-up list in `deferred-items.md`, unless it is a real bug, a security issue or a broken test, which are still fixed or brought to the owner. Owner answer: "Yes, list them (Recommended)". (owner, 2026-12-05)
- **D-155 (UI review for this ship):** the separate `/gsd-ui-review 14` is skipped for this ship. The waves 9 and 10 code review and the browser tests cover this round's changes. This overrides the project workflow rule for Phase 14 only. Owner answer: "Skip it this time". (owner, 2026-12-05)
- **D-156 (PR #36 CI, ZAP migrate step):** the ZAP job's "migrate database" step runs `dotnet restore Csps.slnx --locked-mode` (the same locked restore as CI's restore step) before `dotnet tool restore` and `dotnet ef database update`. The first ZAP run, on PR #36, failed with NETSDK1004 because no step had restored the projects. `ZapWorkflowTests` pins the restore and its order; a full run needs SQL, so CI proves it after the push. Fixed now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)
- **D-157 (PR #36 CI, cross-spawn):** cross-spawn moves from 7.1.0 to 7.1.2 in `web/package-lock.json` only, with no override (eslint and foreground-child, through workbox-build's glob, ask for ^7.0.6), to fix GHSA-w3gc-668g-rf8f (high, command injection on Windows, affects 7.0.0 to 7.1.0). 7.1.2 is MIT and was published 2026-11-29, so the owner waived the rest of the 14-day cool-down as a security fix; the cross-spawn waiver in `web/.npmrc` names 7.1.2 and ages out on 2026-12-13. It is a dev tool part and never ships. Fixed now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)
- **D-158 (PR #36 CI, glob):** glob GHSA-c6wh-w8c3-cv3g (moderate: an absolute ignore pattern is skipped when the root or working folder path contains braces) is accepted to 2026-12-14 in `docs/audit-exceptions.json`. The copies are glob 11.1.0 (vite-plugin-pwa through workbox-build) and 13.0.6 (the lint and license tools), used at build time only on this project's own folders; the only fix is glob 14.0.6, a major version those tools do not support yet. The review date matches GHSA-qxr8-q827-836c, which has the same fix (D-126). `tools/openapi-gen` has no glob. The security checklist's Dependency gate row names it. Accepted now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)
- **D-159 (PR #36 CI, commit-lint):** `web/scripts/commit-lint.mjs` skips exactly one commit, listed by its full id d1bbe4ae895894f7bcb10dfbe858585e494d02e9 ("wip(14-26): rescue the keyboard pass spec and the parked owner questions"), with the reason in the script: the pull request is squash-merged, so only its title lands on main, and the branch history is not rewritten. Every other commit, including any other `wip` commit, is still checked; `commit-lint.test.ts` proves both sides. Fixed now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)
- **D-160 (PR #36 CI, e2e build before the web tests):** the CI gate runs a new step `4 web e2e build` (`npm --prefix web run build:e2e`) right before `4 web vitest + coverage`, in every mode, because `web/scripts/pwa-build.test.ts` reads the e2e build (`web/.e2e-dist/sw.js` and `artifacts/budget/graph.e2e.json`) and never builds it itself (D-13); the second PR #36 run failed its 11 tests with "run build:e2e first". `5 playwright` still makes its own e2e build in full mode (one extra build, accepted so `npm run e2e` keeps building its own bundle). `CiWorkflowTests` pins the step and its place. `npm run verify` has the same gap on a fresh clone; it is on the after-release list (D-154), because a build there could overwrite the bundle a running e2e suite serves. The owner approved fixing both PR #36 failures in quick 261205-sj2, so D-154 does not apply to the CI fix. (owner, 2026-12-05)
- **D-161 (PR #36 CI, ZAP signed-in token):** the signed-in ZAP scan gets the token only from ZAP's own header variables: `ZAP_AUTH_HEADER_VALUE` ("Bearer" and the token, passed by name) with `ZAP_AUTH_HEADER_SITE=localhost`. ZAP 2.17.0 compares the site value with the request's host name, which has no port, so the old value `localhost:7028` never matched; and its requestor job never fills `${...}` in a header, so every request sent the variable text and `/api/v1/profile` answered 401. The plan's own Authorization header (the second way from review WR-03) is removed because ZAP never supported it; this is WR-03's new outcome. `web/scripts/zap-signin.mjs` now opens `/api/v1/profile` with the new token before it prints it, so a refused token fails the sign in step with its status, and a 401 in the scan then points at ZAP. The scan still needs `/api/v1/profile` to answer 200, and the token stays out of the plan, the report and every upload. The owner approved fixing both PR #36 failures in quick 261205-sj2, so D-154 does not apply. (owner, 2026-12-05)
- **D-162 (PR #36 CI, worker tests and the certificate):** `web/e2e/pwa.spec.ts` runs only in the Playwright project `chromium-service-worker` (desktop Chrome started with `--ignore-certificate-errors`); every other project leaves it out and none gets the switch. The reason: the ubuntu runner does not trust the dev certificate, Chromium refused the worker script with "An SSL certificate error occurred when fetching the script.", and `ignoreHTTPSErrors` does not reach that fetch (13 chromium failures in run 47601781426). Trusting the certificate on the runner was not chosen. `serviceWorkers: 'block'` stays for every other spec (D-41). The pull request run adds `--project chromium-service-worker` to `5 playwright`, so the worker tests still run there. `web/scripts/playwright-projects.test.ts` and `CiWorkflowTests` pin both. (owner, 2026-12-07)
- **D-163 (PR #36 CI, font settle on Linux):** the visitor stats settle step waits for every font face but no longer fails when one cannot load. The reason: three fallback faces in `web/src/ui/base.css` name only local fonts that the Linux runner partly lacks, Chromium rejected their load with "NetworkError", and 18 tests failed in chromium and pixel while all 16 woff2 files answered 200. It is fixed in the tests only, through `LOAD_EVERY_FONT_FACE` in `web/e2e/helpers.ts`; product CSS is unchanged. A real failed download still fails through the guard. The other specs only wait for `document.fonts.ready` or load one named face with a catch, so they are unchanged. (owner, 2026-12-07)
- **D-164 (security delta audit, sj2 install):** the `npm ci --prefix web --ignore-scripts` that the quick 261205-sj2 executor ran, against its plan's stop rule, is accepted as no risk: it used the committed lock with install scripts off and changed no package file. The stop-and-report rule stays for later plans. (owner, 2026-12-07)
- **D-165 (PR #36 CI, offline test race):** the worker spec waits for the network to go quiet before it cuts the signal. The reason: CI run 47940238815 failed one test because three order photo thumbnails were still downloading when `/admin/orders` went offline, and the guard counted them as failed requests. It is fixed in the tests only: `web/e2e/pwa.spec.ts` waits for `networkidle` before both `setOffline(true)` calls, and `web/scripts/pwa-offline-settle.test.ts` pins it. Owner answer: "Fix the test race". (owner, 2026-12-07)
- **D-166 (PR #36 CI, unit test time limit):** each Vitest test may run 15 seconds, three times the 5 second wait that `findBy` and `waitFor` allow (`web/src/test/setup.ts`). The reason: CI run 48052647604 cut off the PublicLayout beacon test at the default 5 second limit while it was still waiting for the lazy page on a busy runner; it takes 56 ms here. The limit is set in `web/vitest.config.ts` and `web/scripts/vitest-timeouts.test.ts` pins it. Owner answer: "Yes" to fixing it before the merge. (owner, 2026-12-08)
- **D-167 (plan 14-27, release-gates step 1, maintenance environment branch rule):** the `maintenance` environment keeps no branch rule; the owner waives the main-only part of 14 D-79. `MAINTENANCE_KEY` lives only in that environment and no repository secret of that name exists. The risk left: a run of a changed workflow copy on another branch could read the key. Only people who can push branches can start one (the owner alone on 2026-12-09); runs from forks and Dependabot get no environment secrets. Owner answer: "Its ok if the branch rule isnt set". (owner, 2026-12-09)
- **D-168 (release-gates step 5, the live Gallery photo check):** no orders, order photos or gallery photos are created on the live site until the legacy data is migrated. So parts (c) and (d) of release-gates step 5 (add the first public Gallery photo, then check it on a phone with no CSP error) move to the end of Phase 17, where the same check is already carried over (Phase 13 D-52). Parts (a) and (b) passed on 2026-12-09: the Quote alerts address is saved and the test email arrived. Owner answer: "move that live gallery page to the very last phase, we have not migrated the legacy data yet and we are not creating orders or images until legacy data are moved in to the new site". (owner, 2026-12-09)
- **D-169 (plan 14-28, live-site checks that create data):** following D-168, every plan 14-28 check that would create data on the live site moves to the end of Phase 17, after the legacy data is migrated: the photo checks D.1 to D.3 (release-gates step 6) and VoiceOver flows 3 to 8 (the TEST order, payment and expense, the test quote with photos, the gallery, which is empty on the live site, and quote to order). In plan 14-28 the owner runs the NVDA passes on `CSPS_Dev`, VoiceOver flows 1 and 2 on the live site, and the page checks D.4 and D.5. The moved checks read "Not run" with this ruling as the reason. Release-gates step 6 stays "Not run", so the D-76 row of the security checklist stays Pending until Phase 17. Owner answer: "Move them to Phase 17" (recommended option). (owner, 2026-12-09)
- **D-170 (plan 14-28, 14 D-82 / R-34 part 2, step 1.5 Show password):** the password eye button stays as built: its name changes between "Show password" and "Hide password" and it also reports pressed, so a reader may say "Hide password, pressed". No code change. Owner answer after the NVDA pass of 2026-12-09: "Keep it as built (Recommended)". (owner, 2026-12-09)
- **D-171 (plan 14-28, 14 D-82 / R-34 part 3, step 1.9 the code screen focus):** after Sign In, focus stays in the first code box, as built; the tab title "Check your email" and the "Sign-in code" group name tell a reader where they are. No code change. Owner answer after the NVDA pass of 2026-12-09: "Keep it as built (Recommended)". (owner, 2026-12-09)
- **D-172 (plan 14-29, the named acceptances, 14 D-83 and D-86):** the owner accepts the five Phase 9 accepted risks by name: AR-09-01 (photo addresses carry only a random id and the order folder, and appear only in Staff answers), AR-09-02 (the anonymous maintenance call is a keyed machine action with server logs and run history, and changes no business data), AR-09-03 (cover photo addresses on the Staff-only list cannot be guessed), AR-09-04 (the photo viewer layout change adds no input path and no inline style) and AR-09-05 (backup files at rest are not encrypted, which does not matter while backups are manual, D-51). The owner has read `docs/operations/security-review.md` and agrees each sentence describes its control (14 D-86). Owner answer: "Accept all six". (owner, 2026-12-09)
- **D-173 (plan 14-29, when the security checklist is signed):** Phase 14 closes now and the security checklist is signed at the end of Phase 17. Two rows stay Pending until then: the D-76 live setup row, which waits for the phone photo checks D.1 to D.3 moved to Phase 17 (14 D-169), and the D-39 certificate pin row, which waits for the owner to set the pin or rule on it (parked 2026-12-09). Phases 15 and 16 depend on Phase 14, so it cannot wait for Phase 17. The screen-reader record is signed now. Owner answer: "Sign at end of Phase 17 (Recommended)". (owner, 2026-12-09)
- **D-174 (phase close, the TDD gate on plan 14-04):** Phase 14 is marked complete although the TDD review gate reports plan 14-04 as missing its RED and GREEN commits. The gate reads main, where Phase 14 is one squashed commit; the phase branch has test(14-04) 6ac16044 before feat(14-04) c74a5bd8, so the order was kept. The verifier re-run passed (15 of 17, the other two carried to Phase 17 by D-169 and D-173) and UAT is 55 of 55. Owner answer: "Yes, mark it complete". (owner, 2026-12-09)
- **D-175 (audit exception review, 2026-12-09):** the three exceptions due 2026-12-14, GHSA-qxr8-q827-836c and GHSA-c6wh-w8c3-cv3g (glob) and GHSA-c859-jr93-m5j4 (minimatch), are renewed to 2026-12-28 so all five glob and minimatch exceptions are checked together with the D-47 pair. The fixes (glob 14.0.6 from 2026-11-12, minimatch 11.0.8 from 2026-11-11) are past the cool-down, have no newer advisory, are not deprecated and keep the approved BlueOak-1.0.0 license, but the tools cannot take them yet: workbox-build 7.4.1 (the newest, through vite-plugin-pwa 2.0.0) needs glob 11, and license-checker-rseidelsohn 5.0.1 (the newest stable) pins @npmcli/arborist 9.6.0, which needs minimatch 10 and glob 13. All of them run only at build or lint time. Forcing the majors with overrides was not chosen. Owner answer: "Renew to 2026-12-28 (Recommended)". Written first as D-174 on PR #44 and renumbered because main had taken D-174 for the phase close. (owner, 2026-12-09)
- **D-176 (after phase close, the .NET 10.0.16 security update):** two .NET advisories published 2026-12-10 fail NuGetAudit in CI on every PR (first seen on PR #44): GHSA-47j5-f64q-w7xc (CVE-2026-136581, moderate, ASP.NET Core denial of service) and GHSA-jhxf-6qff-p2jg (CVE-2026-128145, high, .NET denial of service). The owner waives the rest of the 14-day cool-down as a security fix: every 10.0.13 pin and the dotnet-ef tool move to 10.0.16 (published 2026-12-08, MIT), Microsoft.Bcl.Cryptography is pinned at 10.0.16 (the JWT token library asked for 10.0.2, which reached the server too), and `global.json` moves to SDK 10.0.405 so the self-contained win-x64 package ships runtime 10.0.16. The live site stays exposed until it is redeployed from this change. The owner installs SDK 10.0.405 on the dev machine. The owner also approves the five transitive moves that come with it: Microsoft.Data.SqlClient 6.1.8, Microsoft.OpenApi 2.13.0 and System.Configuration.ConfigurationManager, System.Diagnostics.EventLog and System.Security.Cryptography.ProtectedData 9.0.21 (all MIT, past the cool-down, no advisories; the license exceptions stay at SNI.runtime 6.0.3 and Identity.Client 4.84.2), answer "Approve all five (Recommended)". Recorded in `docs/dependencies.md` and `docs/dependencies.json`. Owner answers: "Full fix (Recommended)", "I install it (Recommended)", "14-CONTEXT as D-176 (Recommended)". D-175 is the audit exception renewal on PR #44. (owner, 2026-12-10)

### Reserved ruling numbers (planning, 2026-11-27)
- These numbers are taken. **D-45** is the ZAP image ruling (plan 14-01), **D-46** the vite-plugin-pwa ruling (plan 14-02), **D-47** the audit exceptions ruling (plan 14-14, owner 2026-11-28, used and written above), **D-48** the page-fade guard ruling (plan 14-06, owner 2026-11-27, during execution), **D-49 to D-98** the D-26 review pack rulings in R order (plan 14-10, written above) and **D-99** the 14-13 lock-file bump approval (plan 14-10, written above). Each is first written in its plan's SUMMARY, and plan 14-26 copies D-45 to D-48 into the section above. **D-100** (the header "Get a Quote" stays plain) and **D-101** (session-ended redirects are instant) came from plan 14-15 (owner, 2026-11-28, written above). **D-102** (the bootstrap-manager guard allows CSPS_Zap narrowly) came from plan 14-19 (owner, 2026-11-28, written above). **D-103** (the kill switch is wired to a repository variable in the CI package build) came from plan 14-21 (owner, 2026-11-28, written above). **D-104** (the parity build skips the size check), **D-105** (leaving the portal removes the staff head tags) and **D-106** (the preload warning is accepted) came from plan 14-22 (owner, 2026-11-29, written above). **D-107** (msdeploy checks the certificate unless an opt-in switch is set) and **D-108** (D-102 stays without a CI-only check) came from the wave 3 code review, and **D-109** (a failed update check waits for the next hourly check) from its fix pass (owner, 2026-11-29, written above). **D-110** (the quote form's message box scrolls fully into view on focus) came from plan 14-18, and **D-111** (the footer tap-area overlap stays) from the wave 4 code review (owner, 2026-11-29, written above). **D-112** (a boot timeout keeps the error screen) and **D-113** (the three email-link pages keep their own failure) came from the wave 5 code review (owner, 2026-11-30, written above). **D-114** (no Signed-after-Done date rule on the security checklist) came from the wave 6 code review (owner, 2026-11-30, written above). **D-115** (the Phase 13 follow-ups are built in plan 14-37) came from the gap plan check, and **D-116** to **D-118** (the parity footer wrapper and Staff Login tap area, and the settled owner-review item) from plan 14-34, and **D-119** (no Release build of the test projects in CI) from the wave 7 code review (owner, 2026-12-01, written above). **D-120** (the font tool is fontTools with brotli) came from plan 14-39, and **D-121** (Arial Narrow leaves the Barlow Condensed fallback face) from plan 14-41 (owner, 2026-12-02, written above). **D-122** (measure a Roboto stand-in face for Android), **D-123** (refused stored files are left alone) and **D-124** (the font tool tests stay manual) came from the wave 8 code review (owner, 2026-12-02, written above). Any later ruling (for example plan 14-29's named acceptances) takes the next number after D-124, which is **D-125**. **D-125** to **D-127** are the PR #34 npm rulings (owner, 2026-12-02 and 2026-12-03, written above); **D-128** is the terser ruling at the sync with main and **D-129** the deprecated page-fade option kept at the react-router bump and **D-130** the staff icon split (gap plan 14-42) (owner, 2026-12-03, written above); **D-131** the restore drill on an empty live database (plan 14-17) (owner, 2026-12-03, written above); **D-132** the drill counting rule (plan 14-40) (owner, 2026-12-03, written above); **D-133** Performance report-only in the Lighthouse gate (owner, 2026-12-03, written above); **D-142** and **D-143** are the keyboard pass rulings on owner questions A and B and **D-144** and **D-145** those on C and D, and **D-146** and **D-147** those on E and F (plan 14-26, owner, 2026-12-04, written above); **D-148** (the restore drill counts only the users the Users page counts), **D-149** (no Performance floor) and **D-150** (Take Photo is not linked to the rules line) came from the waves 9 and 10 code review (owner, 2026-12-05, written above); **D-151** (the ledger read resets its pooled connection to read committed) came from the orders list deadlock debug session (owner, 2026-12-05, written above); **D-152** (downloading Roboto Regular only to measure it) came from gap plan 14-43 (owner, 2026-12-05, written above); **D-153** (keep the Roboto face, list the 24 px move), **D-154** (new findings go on the after-release list) and **D-155** (no separate UI review for this ship) came from the plan 14-43 checkpoint (owner, 2026-12-05, written above); **D-156** to **D-159** (the ZAP restore, cross-spawn 7.1.2, the glob GHSA-c6wh-w8c3-cv3g acceptance and the one listed commit-lint commit) came from the PR #36 CI failures (quick 261205-liu, owner, 2026-12-05, written above); **D-160** and **D-161** (the e2e build before the web tests and the ZAP token path) came from the second PR #36 CI run (quick 261205-sj2, owner, 2026-12-05, written above); **D-162** and **D-163** (the worker project's certificate switch and the font settle) came from the third PR #36 CI run (quick 261207-7ss, owner, 2026-12-07, written above); **D-164** (the sj2 install accepted as no risk) came from the 2026-12-07 security delta audit (owner, written above); **D-165** (the worker spec waits for the network to go quiet before going offline) came from the fourth PR #36 CI run (owner, 2026-12-07, written above); **D-166** (each unit test may run 15 seconds) came from the fifth PR #36 CI run (owner, 2026-12-08, written above); **D-167** (the maintenance environment keeps no branch rule) came from plan 14-27 (owner, 2026-12-09, written above); **D-168** (the live Gallery photo check moves to Phase 17) came from plan 14-28 (owner, 2026-12-09, written above); **D-169** (the live-site checks that create data move to Phase 17) came from plan 14-28 (owner, 2026-12-09, written above); **D-170** and **D-171** (the Show password button and the code screen focus stay as built, the two 14 D-82 decisions) came from plan 14-28 (owner, 2026-12-09, written above); **D-172** (the five Phase 9 accepted risks and the security review accepted) and **D-173** (the security checklist is signed at the end of Phase 17) came from plan 14-29 (owner, 2026-12-09, written above); **D-174** (the phase closes over the squash-merge TDD gate report) came from the phase close (owner, 2026-12-09, written above); **D-175** (the three audit exceptions renewed to 2026-12-28) came from the 2026-12-14 audit review on PR #44 (owner, 2026-12-09, written above); **D-176** (the .NET 10.0.16 security update) came from the NuGetAudit failure on PR #44 (owner, 2026-12-10, written above); the next free number is **D-177**. Never reuse these numbers.

### Claude's Discretion
- The installed app's name and short name, its icons (from `web/public/mark.svg`) and its theme colour. Final look goes through `/gsd-ui-phase 14`.
- The View Transitions style: a short, subtle change between routes, used only where the browser supports it. All motion stops under `prefers-reduced-motion`.
- The format and file layout of the full CWE Top 25 and ATT&CK review, as long as every mitigation names the test that proves it (SEC-05).
- When the live ZAP scan runs after a deploy (for example right after the smoke test).
- The name of the restore-drill database (`CSPS_` prefix, dropped by the drill steps).

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Scope and requirements
- `.planning/ROADMAP.md` § Phase 14: goal, success criteria, owner decisions, "no staging site" note
- `.planning/REQUIREMENTS.md`: SEC-05, A11Y-05, PERF-06, PERF-07, LEGAL-06
- `CSPS-PRD.md` §11.5 (pre-release security checklist), §11, §12, §7.1, §19 (hardening topics listed in PROJECT.md)
- `.planning/PROJECT.md`: OD-10, OD-13, OD-14, C-16; the Hardening bullet (includes the backup/restore test)
- `.planning/research/SUMMARY.md`: C-32, C-35

### Hosting and deploy (no staging)
- `.planning/HOSTING-RECORD.md`: A9 (no staging site), D-11
- `docs/operations/deploy.md`: the release deploy and smoke test the live ZAP and Lighthouse runs follow
- `docs/web/release-gates.md`, `docs/web/budgets.md`, `docs/web/e2e.md`: existing gates this phase extends
- `.github/workflows/weekly.yml`, `.github/workflows/ci.yml`, `.github/workflows/codeql.yml`, `.github/workflows/deploy.yml`

### Earlier rulings this phase builds on
- `.planning/phases/01-hosting-verification-backend-foundation/01-CONTEXT.md`: D-14 (OpenAPI/Scalar Development only), C-32 key protection
- `.planning/phases/02-web-foundation-design-system/02-CONTEXT.md`: D-02 to D-06 (WCAG clashes, lightbox tap zones)
- `.planning/phases/04-identity-authentication/04-CONTEXT.md`: D-29 (no bypass of the emailed code), break-glass
- `.planning/phases/05-profile-user-management/05-CONTEXT.md`: D-16 (Manager lock), last-Manager guard
- `.planning/phases/12-consent-analytics-legal/12-CONTEXT.md`: D-01 to D-07 (retention, OD-10), D-21 (bots and staff not counted)
- `.planning/phases/12.1-analytics-simplification-daily-page-tally-only-no-cookie-ban/12.1-CONTEXT.md`: D-59 (consent removed), D-73 (Privacy Policy approval), D-139 (DoD gaps on PR #28)
- `.planning/phases/13-quote-inquiries/13-CONTEXT.md`: D-04 (Spam deletes photos), the 6-month purge
- `.planning/STATE.md`: the open owner-review and blocker items for the D-26 pack; D-51 (manual backups)

### Existing runbooks to sit alongside
- `docs/operations/bootstrap-manager.md`, `docs/operations/mail-setup.md`, `docs/operations/data-protection-rotation.md`, `docs/operations/audit-log.md`, `docs/operations/maintenance.md`, `docs/operations/cutover-runbook.md`
- `docs/web/owner-review.md`: the review-pack pattern (D-26)

### Legal (cited in the runbooks, not legal advice)
- Republic Act 10173 (Data Privacy Act of 2012) and NPC Circular 16-03 (personal data breach management, 72-hour notice)

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `src/Csps.Domain/Analytics/AnalyticsBots.cs` and `CollectPageViewHandler.cs`: the bot filter to extend for ZAP and Lighthouse user agents (D-06).
- `web/scripts/lighthouse.mjs` and `lighthouse` 13.5.0 (dev dependency): reuse for the live public-page audit (D-05).
- `web/scripts/e2e.mjs`, `docs/web/e2e.md`: the end-to-end runner for the D-25 debug plan.
- `web/public/mark.svg`: source for the PWA icons.
- Existing admin screens for breach first steps: deactivate, end sessions, temporary password (Phase 5). The quote inbox for deletion requests (Phase 13).
- The owner review pack pattern (`docs/web/owner-review.md`, `artifacts/owner-review/index.html`, made locally and never committed).

### Established Patterns
- Strict CSP with no inline script: register the service worker from bundled code (`injectRegister: null`).
- Package adoption: an exact-version check, recorded in RESEARCH.md, then an owner yes (14-day cool-down, allowed licenses).
- CI uses the SQL 2025 container on ubuntu (`CSPS_TEST_SQL=container`). Local runs use LocalDB and never Docker.
- Owner sign-offs are recorded as dated rulings with no personal details (the repo is public).
- Markdown files carry created and updated timestamps.

### Integration Points
- `web/vite.config.*`: the PWA plugin, limited to the admin entry and routes.
- Admin layout and router (`web/src/layouts/AdminLayout`, `web/src/core/routes/`): the update banner, the offline page and View Transitions hooks.
- `.github/workflows/weekly.yml` and the release gate: the CI ZAP job. A new owner-dispatched workflow, or a deploy follow-up step, runs the live ZAP and Lighthouse.
- `docs/operations/`: new pages for data requests, breach response, break-glass mail, lockout, backup restore and the security checklist.

</code_context>

<specifics>
## Specific Ideas

- Update banner text: "A new version is available." with a Reload button (D-14).
- Offline page text: "You're offline. Orders and payments need a connection. Try again when you have signal." with a Try again button (D-15).
- Live test data during the VoiceOver pass is named `TEST` and removed afterwards (D-10).
- Sign-off line format: `Signed: owner, <date>` (D-22).

</specifics>

<deferred>
## Deferred Ideas

- Automated database backups (09-31, 09-32, D-51): chosen before the Phase 17 cutover (CUT-01). Backups stay manual meanwhile.
- A Manager-only "remove personal details" action for orders: considered and not chosen (D-16). It would be its own change if ever wanted.
- An in-app warning when only one active Manager exists: considered and not chosen (D-20).
- Making the public site installable: not chosen (D-12).

</deferred>

---

*Phase: 14-hardening-release-readiness*
*Context gathered: 2026-11-26*
