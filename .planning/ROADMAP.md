# Roadmap: CSPS — Carmen's Stitch & Printing Services

*Created: 2026-10-07T00:08:54-05:00 · Updated: 2026-12-27T04:29:41-06:00*

## Overview

CSPS replaces the shop's live legacy system with a strict, test-first .NET 10 + React 19 app. The work runs in four stretches:

- **Platform (Phases 1–3).** The backend foundation comes first, with the SmarterASP.NET hosting facts verified before anything else. Next comes the UI-spec design system with every quality gate in place. CI and the deploy follow once the owner supplies the GitHub repo and host credentials. The Basic plan has only the live site, so every deploy goes there, and in Phase 3 CSPS replaces the legacy site (owner, 2026-10-15).
- **Staff portal (Phases 4–10), in vertical slices.** Sign-in with mandatory email 2FA, then profiles and user management, then company expenses as the slice that proves the pattern. The order aggregate follows in three phases (domain and API, then screens, then images and maintenance jobs), and the dashboard comes last.
- **Public site and hardening (Phases 11–14).** The public site and its content management, then consent, analytics and legal pages, then quote inquiries. Phase 14 hardens the complete app.
- **Legacy data and cutover (Phases 15 to 17).** The legacy site and database are retired in Phase 3 (owner override of Prime Directive 1, 2026-10-15), and the legacy data is kept unchanged in a verified `.bak`. Phase 3 reads that `.bak` once, for table names and row counts only. Phases 1 to 14 build and test on an empty, EF-migrated database, and the live CSPS database starts empty too. Phase 15 maps the `.bak`, Phase 16 builds and rehearses the import, and Phase 17 runs it on the live database with the owner present (Prime Directive 11).

## Roadmap Conventions

- **Requirement mapping.** Each v1 requirement maps to exactly one phase: the one that establishes it. Cross-cutting QUAL/SEC/A11Y/PERF requirements map to the phase where their gate is first built. **From then on, every later phase enforces them through the PRD §22 Definition of Done:**
  - zero warnings, coverage gates and architecture tests
  - authorization-matrix rows for every new endpoint
  - an `Idempotency-Key` on every new POST, or a written allow-list entry (SEC-06)
  - `rowversion` 409s and a two-writer test for every new mutable aggregate (SEC-07)
  - `CreatedBy`/`CreatedAt`/`UpdatedBy`/`UpdatedAt` set server-side on every record a phase makes creatable or editable, plus a test proving client-sent values are ignored (SEC-08)
  - every list page keeps its filters, search, sort and page in the URL via the shared WEB-10 parsers
  - axe at zero violations, plus a keyboard pass
  - bundle budgets and Lighthouse scores
  - a UI-spec match at 320/768/1280 px
  - CWE rows mitigated and tested
  - production data untouched
- **Orders split.** Phase 7 builds the whole order API, including the server side of list/search (ORD-01, ORD-02) and delete (ORD-06). Those three IDs map to Phase 8, where they become true end to end. Phase 8 also delivers ORD-03's UI flow, ORD-08's conflict UX, ORD-22's "Received by" field and ORD-23's "Paid by" field, against IDs that stay mapped to Phase 7.
- **Pieces that grow.** Each of these is set up once, then extended by every later phase for its own entities and endpoints:
  - the dev seed (FND-04)
  - the audit event catalog (AUDIT-01)
  - rate-limit policies (SEC-03)
  - maintenance jobs (JOB-01)
  - the authorization matrix (SEC-02)
  - the idempotency allow-list (SEC-06)
- **Per-phase workflow:**
  1. `/gsd-discuss-phase N` closes the listed owner decisions before the first test.
  2. `/gsd-plan-phase N --tdd`.
  3. Phases with a UI hint run `/gsd-ui-phase N`, with `CSPS-UI-SPEC.md` as the source of truth.
  4. `/gsd-secure-phase N`, `/gsd-ui-review N` and `/gsd-verify-work` all complete before `/gsd-ship N`.
- **Owner decisions** are [OWNER DECISION] items: ask, never assume. They come from two places: OD-1…OD-21 and C-1…C-21 in PROJECT.md, and C-22…C-45 and S-1…S-12 in research/SUMMARY.md. See the Decision Calendar below.
- **Shared machine.** CLAUDE.md binds every phase:
  - Run the preflight before any dev server, Playwright run or full test run.
  - Use only ports 5180, 5115, 7028 and 5199.
  - Use only `CSPS_` databases.
  - Never kill another project's processes.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

- [x] **Phase 1: Hosting Verification & Backend Foundation** - Verified host facts, a zero-warning onion API on an empty EF-migrated database, the platform contract and shared backend primitives (completed 2026-10-07)
- [x] **Phase 2: Web Foundation & Design System** - UI-spec design system imported and reconciled, layouts, primitives, `httpClient`/`api.ts`, golden vectors and all front-end gates (completed 2026-10-14)
- [x] **Phase 3: CI/CD & Deploy** *(deferred until after Phase 4, owner 2026-10-14)* - Owner-created GitHub repo, full PR pipeline, supply-chain checks, and an owner-run Web Deploy to the live SmarterASP.NET site with a smoke test and automatic rollback; CSPS replaces the legacy site (owner, 2026-10-15) (completed 2026-10-17)
- [x] **Phase 4: Identity & Authentication** - Email + password + mandatory emailed code, remember me, rotating refresh, lockout, reset, bootstrap Manager, auth audit (completed 2026-10-17)
- [x] **Phase 5: Profile & User Management** - Own profile, email change, password and theme; Manager-only roster with guard rules and the audit-log viewer (completed 2026-10-19)
- [x] **Phase 6: Company Expenses** - Pattern-proving CRUD slice with filters, period totals, Manila-month KPIs and query-count guards (completed 2026-10-26)
- [x] **Phase 7: Order Domain & API** - Order aggregate, numbering, invariants, transitions, concurrency and import path, proven by fixtures and race tests (completed 2026-10-29)
- [x] **Phase 8: Order Screens** - Order list, search and filters, create flow, detail page with tabs, modals, totals and profit, safe delete (completed 2026-10-31)
- [ ] **Phase 9: Order Images & Maintenance Jobs** - Server-signed Cloudinary uploads, accessible reorder/cover, responsive delivery, cleanup job framework
- [x] **Phase 10: Admin Dashboard** - Greeting, KPIs, income vs expenses chart, orders by status, recent orders, staff money on hand and coworker transfers (completed 2026-11-13)
- [x] **Phase 11: Public Site & Content Management** - Home/Products/Gallery/Contact from database content, OG/JSON-LD in server HTML, Manager content editing (completed 2026-11-26)
- [x] **Phase 12: Consent, Analytics & Legal** - Cookie consent with GPC and clear-my-data, consented analytics, metrics dashboard, DRAFT legal pages (completed 2026-11-21)
- [x] **Phase 13: Quote Inquiries** - Get a Quote form with safe attachments, staff notification, admin inbox, convert to order, retention
 (completed 2026-11-26)
- [x] **Phase 14: Hardening & Release Readiness** - Full security review and ZAP, manual accessibility passes, PWA, View Transitions, runbooks and DSR/breach procedures (completed 2026-12-09)
- [x] **Phase 15: Legacy Discovery & Mapping** - Read-only restore, `LEGACY-SCHEMA.md`, owner-approved `LEGACY-MAPPING.md` (completed 2026-12-11)
- [x] **Phase 16: Legacy Data Import** - Test-driven idempotent ETL from the verified `.bak`, image and user migration, 100% reconciliation, a timed local dress rehearsal (completed 2026-12-23)
- [ ] **Phase 17: Legacy Data Cutover** - The legacy data import runs on the live CSPS database with the owner present, with a rollback plan and post-go-live monitoring; CSPS has served the live site since Phase 3

## Phase Details

### Phase 1: Hosting Verification & Backend Foundation

**Goal**: A developer can clone the repo and run a zero-warning onion API against an empty, EF-migrated `CSPS_` database. The API carries the platform contract (ProblemDetails, health, logging, security headers, default-deny authorization) and the shared primitives every slice needs (business calendar, SiteSettings core, append-only audit log, SQL test fixture). A verified record of the SmarterASP.NET hosting facts sits alongside it.
**Mode:** mvp
**Depends on**: Nothing (first phase)
**Requirements**: FND-01, FND-02, FND-03, FND-04, FND-05, FND-06, FND-07, FND-08, FND-09, FND-10, FND-11, FND-12, FND-13, QUAL-01, QUAL-03, QUAL-06, SEC-01, SEC-02, SEC-04
**Success Criteria** (what must be TRUE):
  1. **Empty-database schema.** From a fresh clone with no `.bak` anywhere, `dotnet ef database update` builds the full schema on an empty `CSPS_` LocalDB database, and the dev seed makes it usable. The idempotent migration script applies twice without error at the host's compatibility level.
  2. **Strict build.** `Csps.slnx` (four `src/` projects, the test projects, `tools/`) builds with zero warnings, and the VS template scaffold is gone. Each of these fails the build or the architecture tests:
     - a forbidden layer or package reference
     - a floating version
     - a package with no recorded license or legitimacy check

     Missing a coverage threshold fails the test run.
  3. **Platform contract.** The running API behaves as follows:
     - `/health` reports liveness, DB reachability and time-zone resolution without exposing internals.
     - An unknown `/api/*` route returns a ProblemDetails 404 with `traceId`, never `index.html`.
     - Every response carries the strict CSP/HSTS header set.
     - An endpoint without a policy or matrix row fails the discovery-driven authorization test.
  4. **Shared backend primitives:**
     - Under a fake clock at Manila boundaries, "today" and the month and year boundaries resolve in the business time zone.
     - SiteSettings (name, time zone, currency/locale, contact placeholders) are read through a cached port.
     - Audit rows can be appended, but DB-level UPDATE and DELETE fail.
     - Logs carry a correlation id and mask secrets.
     - Data Protection keys survive an app restart.
  5. **Test fixture and hosting record.** Integration tests run in parallel against isolated `CSPS_Test_<guid>` databases with Respawn resets (Testcontainers in CI). The hosting verification record lists:
     - .NET runtime patch, `@@VERSION`, compatibility level and collation
     - in-process hosting and the proxy/client-IP topology
     - the SMTP SPF/DKIM/DMARC result
     - scheduler availability, DB quota and the staging-site option

**Owner decisions to close at discuss step:**
- **OD-1** currency/locale
- **OD-2** business time zone
- **OD-12** sender address/domain (needed for the SMTP deliverability check)
- **OD-13** OpenAPI in production
- **C-20** LocalDB vs container test databases
- **C-28** amend the CLAUDE.md line "restore the `.bak` into LocalDB as `CSPS_Dev`" to `CSPS_Legacy_Restore`
- **C-29** Testcontainers' random ports vs the 49152–65535 rule
- **C-30** dedicated `CSPS` LocalDB instance
- **C-31** confirm: no JSON columns, and pin the compatibility level to the host's
- **C-32** Data Protection key encryption at rest
- **C-45** the owner prerequisites below
- **S-3** NetArchTest vs ArchUnitNET
- **S-4** coverlet.MTP + ReportGenerator
- **S-5** license exceptions: MPL-2.0 for axe-core, OFL-1.1 for fonts
- **S-10** release cool-down
- **S-11** remove SpaProxy

**Owner prerequisites:**
- SmarterASP.NET control-panel access, or the owner runs the verification queries, for the hosting record (FND-13).
- A sender domain with DNS access, for the SPF/DKIM/DMARC check.

If access lags, the hosting-spike plan runs last. The other plans then proceed on LocalDB with a provisional compatibility-level pin.

**Research flag:** Needs research.
- Host facts are LOW confidence.
- The sources contradict each other on EF compatibility level and the `json` type (C-31).
- MapStaticAssets cache headers and `AllowAnonymous` on static files and the SPA fallback need a spike.

**Plans**: 13/13 plans complete in 7 waves

Plans:
**Wave 1**
- [x] 01-01-PLAN.md — Owner package-legitimacy gate, strict onion solution (scaffold removed), /health liveness, architecture/build/registry tests (W1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 01-02-PLAN.md — Empty-DB schema from InitialCreate, SiteSettings singleton + cached port, LocalDB `CSPS_Test_` fixture, zone fallback chain (W2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 01-03-PLAN.md — /health database + time-zone checks over IBusinessCalendar; Manila day/month/year boundaries; health failure modes (W3)
- [x] 01-04-PLAN.md — Guarded `tools/Csps.DevSeed`, migration verification (idempotent ×2 at 160/170), startup-safety rule, Respawn + isolation, stale-DB cleanup (W3)
- [x] 01-05-PLAN.md — AuditEntry domain record with /24 and /48 IP truncation and regex-free UA family (W3)
- [x] 01-06-PLAN.md — ProblemDetails contract + /api 404 fallback, Result/Error mapping, strict security headers, web.config, Development-only OpenAPI/Scalar (W3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 01-07-PLAN.md — Serilog compact JSON with correlation id, secret masking, D-21 file retention, IRequestContext without forwarded headers (W4)
- [x] 01-12-PLAN.md — Owner D-28 decision, key-protected HostProbe, HOSTING-RECORD checklist + doc-lint test (W4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 01-08-PLAN.md — JWT validation, default-deny + Staff/Manager policies, GET /api/v1/site-settings, discovery-driven authorization matrix, 401/403/500 paths (W5)
- [x] 01-09-PLAN.md — Owner D-25 decision, append-only AuditLog (trigger, truncate guard, EF interceptor), IAuditTrail (W5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 01-10-PLAN.md — Data Protection keys in DB encrypted by certificate, rotation runbook, local full-stack run (W6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 01-11-PLAN.md — Coverage gate, third-party notices + license gate, exact solution layout, developer guide, clean-clone proof (W7)
- [x] 01-13-PLAN.md — Owner runs the approved host checks; record completed; compatibility level kept at 160, provisional (D-33; re-pin at Phase 17 cutover) (W7)

### Phase 2: Web Foundation & Design System

**Goal**: Visitors and staff see the approved UI-spec design system in working public and admin layouts, served from `wwwroot` by a strict TypeScript app. Its primitives, formatters, HTTP client and quality gates are all in place, so feature phases only compose. The gates are lint, axe, bundle budgets, Lighthouse and the Playwright host.
**Mode:** mvp
**Depends on**: Phase 1
**Requirements**: WEB-01, WEB-02, WEB-03, WEB-04, WEB-05, WEB-06, WEB-07, WEB-08, WEB-09, WEB-10, ORD-09, QUAL-02, QUAL-04, A11Y-01, A11Y-02, A11Y-04, PERF-01, PERF-02, PERF-03, PERF-05
**Success Criteria** (what must be TRUE):
  1. **Build and dev server:**
     - `npm run build` emits the app into `src/Csps.Server/wwwroot`.
     - `npm run dev` serves it on 5180 (`strictPort`), proxies `/api` to 5115/7028 and sets no machine-level env vars.
     - Typecheck, ESLint and Prettier pass at `--max-warnings 0`.
     - The build fails if public initial JS exceeds 150 KB gz, admin initial JS 250 KB gz or total CSS 35 KB gz.
     - The self-hosted fonts render the ₱ glyph in the brand font.
  2. **Layouts.** Public and admin layouts render the approved Appendix D design styled with Tailwind utilities (D-33, 2026-10-08: replaces "verbatim markup, DOM-snapshot equal"), proven visually equal to the approved design in both themes, with every reconciliation marked `// SPEC-DEVIATION`. They work from 320 to 1920 px with no horizontal scroll and have:
     - a skip link
     - labelled landmarks
     - focus-trapped dialogs
     - one `h1` per page
  3. **Shared primitives.** Every primitive passes unit tests and axe with zero violations:
     - skeletons with `aria-busy`
     - empty and error states
     - ConfirmDialog, Toast
     - DataTable (becomes cards on phones), Pagination, FilterBar/SearchBox
     - LazyImage, OtpInput, PasswordInput and the money input

     Money shows as `₱12,450.00`, with U+2212 for negatives, and dates as `Oct 6, 2026`. Money inputs accept only 2-decimal amounts on a numeric keypad.
  4. **Money math, HTTP and data fetching:**
     - The shared golden-vector file (≥ 200 cases, including half-centavo values) passes identically in xUnit and Vitest.
     - `httpClient.ts` has 100% coverage, including the single-flight 401 refresh.
     - Every POST carries an `Idempotency-Key` created once per form submission and reused on retry, and submit buttons stay disabled while a request is pending (WEB-09).
     - Lint rejects `fetch`, `httpClient` or `axios` imports outside `api.ts`.
     - TanStack Query defaults are in place: stale time, keep-previous pagination, and a 300 ms debounced search that can be cancelled.
  5. **E2E, Lighthouse and WCAG rulings:**
     - After the preflight, Playwright runs on 5199 across Chromium, Firefox, WebKit and phone viewports. It fails on any console error, CSP violation or axe violation.
     - Lighthouse CI scores the public shell ≥ 95 on mobile.
     - Every UI-spec item that conflicts with WCAG 2.2 AA has an owner ruling applied.
  6. **URL state.** List state lives in the URL query string through nuqs (WEB-10). The shared hook and parsers pass their unit and component tests: `?size=9999`, `?page=0` and `?status=bogus` fall back to their defaults and the URL is rewritten once; a page change adds a history entry, while a filter, search, sort, tab or view change replaces it and returns to page 1; defaults never appear in the URL; date filters stay `YYYY-MM-DD` in Manila time; and the search query key waits 300 ms. `NuqsAdapter` from `nuqs/adapters/react-router/v8` sits inside the router around `<Outlet/>`, and ESLint rejects the deprecated adapter paths, the nuqs `startTransition` option and `shallow: false`. The installed version is 2.10.1, or a newer stable version at least 14 days old that the owner approved at install.

**Owner decisions to close at discuss step:**
- **OD-14** UI-spec items that conflict with WCAG
- **C-10** icons: in-house `icons.ts` vs `lucide-react` (S-12 quantifies the trade-off)
- **C-11** admin-only dark theme toggle
- **C-22** tsconfig strictness vs the verbatim Appendix D code
- **C-25** client rounding change in `csps.ts`, which fixes the golden-vector expectation
- **C-34** iOS 14 px input zoom, handled via an owner-approved `overrides.css`
- **C-35** this exact list:
  - inactive rows at 72% opacity
  - accent as the only state indicator
  - lightbox buttons hidden on phones
  - hidden hover actions that stay focusable
  - danger toasts that auto-dismiss
- **S-1** TypeScript alias pair
- **S-2** `eslint-plugin-jsx-a11y-x`
- **S-6** vitest-axe vs an in-house matcher
- **S-7** doc corrections: MSW v3, react-router 8
- **S-8** openapi-typescript isolated in `tools/` vs hand-written DTOs with a drift check

**Research flag:** Needs research:
- the TypeScript 7 alias setup
- the React Compiler vs the verbatim code
- CSP behaviour of JSON-LD data blocks
- the public bundle budget with a monolithic `ui/index.tsx`

**Plans**: 43/43 plans complete: 40/40 executed in 13 waves, plus gap-closure plans 02-41 and 02-42 (UAT G-2-199) executed; review follow-up plan 02-43 (02-REVIEW-g199-42 WR-01/WR-02: the focus trap returns focus without scrolling, the scrim close rule loses its timing window) planned 2026-10-13 (from-scratch replan under D-33, 2026-10-08; superseded plans in `superseded-2026-10-08/`; the 2026-10-08 checker revision split 02-02, 02-11, 02-13 and 02-14 into the new 02-37 to 02-40 to keep every plan within the per-plan budget, with no renumbering)

Plans:
**Wave 1**
- [x] 02-01-PLAN.md — Tracer: anonymous SPA shell (GET/HEAD) from a committed fixture web root, file and D-29 404s, L-03 probe moves, matrix rows
- [x] 02-02-PLAN.md — Tracer: owner-approved npm toolchain installed, Vite + Tailwind token theme build the D-21 placeholder into the ignored wwwroot; LF and editor rules (conditional package-drift stop)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 02-03-PLAN.md — HiddenSegmentFileProvider (dot/tilde/backslash/8.3 paths 404), static-text compression and caching, hosting docs
- [x] 02-37-PLAN.md — Tracer: strict TS 7 / TS 6 alias pair, per-mode Vite config test, dev-route env files, robots.txt; isolated tools/openapi-gen install (conditional package-drift stop)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 02-04-PLAN.md — ESLint with every architecture and D-33 ban (one syntaxBans array), Tailwind lint, Prettier class sorting, console guard, axe helper, `verify`
- [x] 02-05-PLAN.md — Stylesheet contract and class gate (every token compiles, no colour literals, D-02 opacity allow-list), styling guide
- [x] 02-38-PLAN.md — Parity inputs: shared data-only scenario list and renderNode; spec appendices extracted byte-exact and hash-pinned

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 02-06-PLAN.md — npm kind in the dependency registry, npm license gate (D-26 + addendum), repository notices (D-35)
- [x] 02-07-PLAN.md — Golden vectors (>= 200) in xUnit OrderMath and Vitest csps.ts with D-09 rounding; App. D.1 reconciled
- [x] 02-08-PLAN.md — Business-zone date formatting and exact money-text helpers (ORD-09)
- [x] 02-09-PLAN.md — Playwright on HTTPS 5199 across five projects with console/CSP/axe guards and self-tests
- [x] 02-10-PLAN.md — fetch-based httpClient: single-flight refresh, capped retries, Idempotency-Key reuse, 100% coverage
- [x] 02-12-PLAN.md — Self-hosted fonts with one preload and metric-matched fallbacks (₱ never in Barlow or a system font)
- [x] 02-13-PLAN.md — Look-equality reference: frozen spec app with the test-pinned owner-rulings layer, route-served under the real CSP
- [x] 02-39-PLAN.md — TanStack Query defaults, keep-previous cancellable list query, 300 ms debounced search key, intent prefetch (WEB-08)
- [x] 02-40-PLAN.md — `tw` class marker, page-root and visually-hidden recipes, and the spec Icon API over lucide-react 1.53.0

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 02-11-PLAN.md — nuqs URL list state (parsers, push/replace, privacy, UrlStateLayout) wired to the 02-39 list query; URL-state guide
- [x] 02-14-PLAN.md — Look-equality harness live: comparator (styles, boxes, pixels, axe, CSP) with self-test; Button proven in three engines
- [x] 02-15-PLAN.md — OpenAPI snapshot → generated types → api.ts, with the drift chain
- [x] 02-16-PLAN.md — useSubmission (one Idempotency-Key per submission), focusFirstInvalid, describeHttpError copy

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 02-17-PLAN.md — Button family, pending state (WEB-09), ButtonLink/UiLink proven equal
- [x] 02-18-PLAN.md — Mark (JSX), Logo, motifs, MediaPlaceholder and the 56-icon wrapper proven equal
- [x] 02-19-PLAN.md — Badges, Avatar (O-1), SegmentedControl, Tabs ARIA with the D-03 cue
- [x] 02-20-PLAN.md — Field, PasswordField, Select with D-01 phone 16px
- [x] 02-21-PLAN.md — EmptyState, Skeleton, Toast and the D-04/O-5/O-7 toast queue

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 02-22-PLAN.md — Focus-trapped Modal and ConfirmDialog (cascade, type-to-confirm, stay-open failure)
- [x] 02-23-PLAN.md — Money, KpiCard, OrderTotals on the spec seed orders
- [x] 02-24-PLAN.md — OrderCard, DataTable, keyboard-accessible IncomeExpenseChart
- [x] 02-25-PLAN.md — ImageUploader (D-05) and marketing cards (O-2)
- [x] 02-26-PLAN.md — SiteHeader (O-3), Sidebar (D-27, D-BL-02), Topbar
- [x] 02-27-PLAN.md — SPEC-GAP MoneyInput, OtpInput, Checkbox (D-03), SkipLink
- [x] 02-28-PLAN.md — SPEC-GAP ErrorState, skeleton family, LoadingRegion, LazyImage

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 02-29-PLAN.md — React Router 8 data router, public layout and footer, error boundaries, public parity and E2E
- [x] 02-30-PLAN.md — ResponsiveTable with every list state, Pagination, SearchBox, FilterBar, URL-state integration

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 02-31-PLAN.md — Dev-only admin shell: theme toggle (D-13), rail/tab bar, preview pages, absent from production (D-20)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 02-32-PLAN.md — SPEC-GAP MobileNavDrawer and UserMenu with keyboard E2E
- [x] 02-33-PLAN.md — Build-enforced budgets (150/250/35 KB gz), one-CSS and no-dev-code rules in verify

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 02-34-PLAN.md — `@/ui` barrel and the /dev/components showcase in both themes, page-level axe

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 02-35-PLAN.md — Lighthouse >= 95 on the real host, responsive sweep, ₱ proof, WCAG rulings, keyboard journeys, full parity matrix

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 02-36-PLAN.md — Local owner visual review (D-23) and the guarded side-by-side with the design exports (D-24)

**Gap closure** *(UAT G-2-199, planned 2026-10-13; run with `/gsd-execute-phase 2 --gaps-only`)*
- [x] 02-41-PLAN.md — Dialogs fit a short window (owner ruling D-42): the 140px top gap shrinks to 16px (96px to 0 on phones), the backdrop scrolls, its scrollbar never closes the dialog; same rule in the parity reference
- [x] 02-42-PLAN.md — Backdrop close rule (D-42, re-verification gap truth 28): the scrim closes on a primary click that did not scroll it, so classic and overlay scrollbar drags and middle/right presses never close the dialog; two real-scrollbar Chromium projects prove it

**Review follow-up** *(02-REVIEW-g199-42 WR-01/WR-02, owner 2026-10-13; run with `/gsd-execute-phase 2 --gaps-only`)*
- [x] 02-43-PLAN.md — Focus that leaves a dialog comes back to where it was without scrolling (useFocusTrap, WR-01), so a non-closing press keeps the caret in the confirm field and the backdrop in place in all seven projects; the scrim close rule drops its focus re-read and timing window (WR-02)

**UI hint**: yes

### Phase 3: CI/CD & Deploy

**Goal**: Every pull request is gated by the full pipeline. A deploy runs only when the owner presses Run on a build of `main` that passed CI. It puts CSPS on the live SmarterASP.NET site, where CSPS replaces the legacy site, and a smoke test proves it or the last good package is put back automatically.
**Mode:** mvp
**Depends on**: Phase 2, because the pipeline runs the web gates. **Owner decision (2026-10-14): deferred; runs after Phase 4.**
**Requirements**: OPS-01, OPS-02, OPS-03, OPS-04, OPS-05
**Amended** (owner, 2026-10-15; 03-CONTEXT D-01 to D-19): the Basic plan has no second site, so there is no staging site and every deploy goes to the live site. The owner overrides Prime Directive 1: the legacy site and database are retired in Phase 3, after a verified `.bak` and the legacy site files are kept.
**Success Criteria** (what must be TRUE):
  1. **Merge gate.** A pull request to `main` can't merge until every check passes, in this order:
     1. locked restore
     2. .NET build, format check
     3. unit, integration and architecture tests
     4. web typecheck, lint, Prettier, Vitest with coverage
     5. web build, Playwright, Lighthouse CI
     6. coverage gates and generated `THIRD-PARTY-NOTICES`

     GitHub Free can't enforce branch rules on a private repo, so the gate is a process (D-08): CI runs every check on every PR, and the one merge command refuses to merge unless every check on the PR head is green and the PR template's Definition of Done checklist is ticked. The intended rules (required checks, linear history, 0 required approvals, CODEOWNERS, no bypass) are written down, ready to switch on. When the free CI minutes run out, a merge needs the local full gate with its output pasted in the PR (D-16).
  2. **Supply chain.** Dependabot (NuGet, npm, Actions, with a 14-day cooldown) runs on the repo with the owner-approved free set (D-10): gitleaks in CI and before each commit, NuGetAudit as error, `npm audit`, the license gates, .NET analyzers and ESLint. CodeQL, secret scanning and dependency review are not available on a free private repo. Every action is pinned by SHA with least-privilege permissions.
  3. **Live deploy.** A merge to `main` builds a deploy package tied to its commit. The owner pressing Run (`workflow_dispatch`) is the manual approval: the chosen CI-passed package goes to the live site through Web Deploy with `app_offline.htm`. The smoke test then passes, including `/health` and an unknown `/api/*` route that returns ProblemDetails through IIS. If it fails, the last good package is redeployed automatically and the run is marked failed (D-11, D-13).
  4. **Hosting configuration.** The live site serves in-process with:
     - HTTPS redirect
     - server headers removed
     - compression
     - `immutable` hashed assets and a `no-cache` `index.html`

     The smoke test checks each of these. Production secrets exist only on the server. The first deploy also verifies every "Verify on the first deploy (Phase 3)" row in the hosting record, and the owner bootstraps the first Manager and signs in (D-06).
  5. **Legacy retired safely.** Before the legacy database is deleted, the owner keeps a fresh `.bak` and the legacy site files off the host and confirms a local restore receipt of table names and row counts (D-04, D-05). CSPS then gets a new, empty SQL Server 2025 database with its compatibility level verified and pinned (D-03). Legacy data is never changed on the host.
  6. **Holding page.** Until the Phase 11 public pages, every public path shows one branded holding page (shop name, a short "new website on the way" line, phone, Facebook link, address and hours) that passes the axe, Lighthouse, bundle-budget and no-long-dash gates (D-17). The admin portal stays as built in Phase 4.

**Owner decisions to close at discuss step:**
- **C-27 / S-9** private-repo security tooling: make the repo public, pay for GitHub code and secret security, or accept the weaker free substitute set
- **C-45** the repo and host prerequisites below

**Owner prerequisites:**
- The GitHub repository exists (owner-created, private) and Claude has access.
- SmarterASP.NET Web Deploy credentials for the live site (the Basic plan has no second site).
- The owner enters the repository secrets and the app-pool settings on the host.
- The CODEOWNERS identity.
- The control-panel steps in the cutover runbook (D-18): the fresh `.bak` and legacy file download, the database delete and create, the host settings, and the first Manager sign-in.

**Research flag:** Standard patterns for the CI pipeline. SmarterASP.NET Web Deploy specifics (the AppOffline rule, the live-site deploy and rollback) are researched in 03-RESEARCH.md. They build on Phase 1's hosting record and stay LOW confidence until the first deploy verifies them.

**Plans:** 23/23 plans complete

Plans:
**Wave 1**
- [x] 03-01-PLAN.md — CI tracer: owner approves the CI actions and tools, decides the Phase 4 ordering; the draft PR gets a green, SHA-pinned, ordered `gate (fast)` (OPS-02)
- [x] 03-02-PLAN.md — E2E and Lighthouse follow one CSPS_E2E_CONNECTION override for the CI SQL container; coverage gate Linux-safe (OPS-02)
- [x] 03-03-PLAN.md — Process merge gate (D-08) and the one merge command, with the owner's `[ci skip]` rule and the D-16 local-gate mode (OPS-01)
- [x] 03-04-PLAN.md — CI modes: docs, fast, full and package (proven-tree reuse on main) from one tested classifier (D-14)
- [x] 03-05-PLAN.md — CODEOWNERS, PR template with the Definition of Done, written branch rules and ruleset, CLAUDE.md merge rule, Dependabot with a 14-day cooldown (OPS-01, OPS-03)
- [x] 03-06-PLAN.md — Web Deploy orchestrator: app_offline, sync, smoke, release, automatic rollback, first-deploy safety, online escape hatch, optional host probe (OPS-04)
- [x] 03-07-PLAN.md — Production smoke test: health with cold-start retry, ProblemDetails through IIS, HTTPS, headers, compression, caching, AllowedHosts, requestLimits (D-06)
- [x] 03-08-PLAN.md — web.config never compresses; the win-x64 package never carries dev logs or Development settings; lock files match (OPS-05)
- [x] 03-23-PLAN.md — Owner approves the exact wording, then the Phase 3 entry, OPS-04 (and OPS-01), the Prime Directive 1 override and Phases 16 and 17 are amended to match 03-CONTEXT (wave 1, docs only)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 03-09-PLAN.md — Branded holding page with the owner's shop facts on every public path (D-17)
- [x] 03-10-PLAN.md — gitleaks secret scan on every PR and before every commit, pinned and checksum-verified (OPS-03)
- [x] 03-11-PLAN.md — Full OPS-02 order in CI with Playwright and Lighthouse on a CI SQL container; weekly all-engine run (OPS-02, D-15)
- [x] 03-12-PLAN.md — Manual-only, main-only, least-privilege deploy workflow; branded app_offline.htm; deploy runbook (OPS-04, D-11, D-12)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 03-13-PLAN.md — Deploy package on every push to main: publish, migration script, content check, secret scan, artifact (D-11, OPS-05)
- [x] 03-14-PLAN.md — Control-panel facts, guarded legacy-receipt script and the numbered D-18 cutover runbook

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 03-15-PLAN.md — Conventional Commits check and actionlint/zizmor workflow lint, as approved (OPS-01, OPS-02)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 03-16-PLAN.md — Free repository settings applied; the ready Phase 3 PR passes the full gate on GitHub; CI minutes measured

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 03-17-PLAN.md — Owner decides the mid-phase pipeline merge; the gated merge lands on main and builds the first package

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 03-18-PLAN.md — Cutover step 1: fresh legacy .bak and files kept; local restore and names-and-counts receipt (D-04, D-05)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 03-19-PLAN.md — Cutover steps 2-3: receipt confirmed, legacy database retired, SQL Server 2025 database created and compatibility pinned (D-03)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 03-20-PLAN.md — Cutover steps 4-5: host settings and deploy credentials, read-only dry run, one-time host probe, HTTPS rewrite ruling

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 03-21-PLAN.md — Cutover steps 6-7: schema script applied, first CSPS deploy on the live site with smoke and release (OPS-04)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 03-22-PLAN.md — Cutover step 8: first Manager and sign-in on the live site; every first-deploy fact verified; CSPS accepted live (D-06)

### Phase 4: Identity & Authentication

**Goal**: Staff can securely sign in with email, password and a mandatory 6-digit code sent by email. They stay signed in the way they chose, can recover a forgotten password and can sign out everywhere. Every authentication event is audited.
**Mode:** mvp
**Depends on**: Phase 2, because the sign-in screens use the layouts and OtpInput/PasswordInput. **Owner decision (2026-10-14): runs before Phase 3**, so auth is gated by the local build/test/lint run until the Phase 3 pipeline exists, and its first deploy, to the live site, happens in Phase 3.
**Requirements**: AUTH-01, AUTH-02, AUTH-03, AUTH-04, AUTH-05, AUTH-06, AUTH-07, AUTH-08, AUTH-09, AUTH-10, AUTH-11, AUTH-12, AUTH-13, QUAL-05, SEC-03, SEC-06, A11Y-03, AUDIT-01
**Success Criteria** (what must be TRUE):
  1. **Sign-in with the emailed code.** A staff member enters email and password, receives a 6-digit code by email, pastes or types it (`autocomplete="one-time-code"`) and reaches the admin portal. An unknown email, a wrong password and a deactivated or locked account all get the same generic error with similar timing, and none gets a session.
  2. **Code and lockout limits:**
     - A code works once within 15 minutes and dies after 5 wrong tries, with a per-account cap across tickets.
     - A code can be resent after 60 s, up to 5 times an hour, and each resend invalidates the previous code.
     - 5 failed passwords lock the account for 15 minutes and email the user.
     - Per-IP and per-account rate limits throttle the auth endpoints.
  3. **Sessions:**
     - With "Keep me signed in", the session survives browser restarts for 90 days.
     - Without it, the session ends when the browser closes, after 12 hours at most.
     - Several open tabs refresh without signing each other out, but replaying a rotated refresh token revokes its whole family.
     - Sign out and "sign out of all devices" end sessions immediately.
  4. **Password reset.** A staff member can request a reset link; the response never reveals whether the account exists. The new password must meet the owner's rule (D-11, D-15):
     - at least 8 and at most 64 characters with a number and a symbol
     - not in breach corpora
     - doesn't contain the user's email or name
     - a strength meter is shown

     After the reset, all of the user's sessions are revoked and a "password changed" email arrives.
  5. **Bootstrap, email and audit:**
     - On an empty, production-like database, the `bootstrap-manager` CLI creates a first Manager who can sign in.
     - Auth emails go out through the outbox, from the business sender over TLS.
     - E2E reads codes from the Testing-only sink, and a test proves the sink is absent from Release.
     - Sign-in, 2FA, lockout and reset events appear in the audit log.
  6. **Idempotent form posts.** Every state-changing POST needs an `Idempotency-Key` (SEC-06). Replaying a request returns the first response and creates nothing new; for example, a repeated forgot-password post queues one email. Reusing a key with a different body gets 422, a duplicate that arrives mid-request gets 409 and a missing key gets 400. The endpoint discovery test fails on any POST that is neither covered nor on the written allow-list (e.g. sign-in, 2FA verify, refresh, sign-out). Keys expire after 24 hours.

**Owner decisions to close at discuss step:** Send these as one security batch before the phase starts.
- **OD-12** sender address/domain, SPF/DKIM/DMARC
- **C-4** emailed invite link vs a Manager-set temporary password (ruled here, applied in Phase 5)
- **C-5** NIST policy vs "8+ characters with a number and a symbol"
- **C-6** composition of the 2FA screen
- **C-7** full email reset flow vs "Ask a Manager"
- **C-8** generic error vs "This account is deactivated."
- **C-9** email change with confirmation (ruled in this batch, applied in Phase 5)
- **C-19** whether "Keep me signed in" is checked by default
- **C-23** confirm the `__Secure-csps_rt` cookie
- **C-33** HIBP fail-open vs fail-closed
- **C-17** spec-gap screens: 2FA, forgot/reset password, invite acceptance
- **OD-14**

**Owner prerequisites:**
- SMTP mailbox credentials for the sender address on SmarterASP.NET.
- DNS access to publish SPF/DKIM/DMARC, if Phase 1 didn't finish it.

**Research flag:** Needs research:
- `__Secure-` cookies over the Vite HTTPS proxy and in Playwright WebKit (spike)
- the refresh grace-window design
- timing-parity tests

**Plans**: 35/35 plans complete in 18 waves (planned 2026-10-14; execution starts after the owner's D-34 mail prerequisite in 04-01)

**Status:** Complete (2026-10-17). Verification passed 6/6 with 18/18 requirement IDs, UAT 3/3 (C-23 confirmed on the live site on 2026-10-17), threats_open 0, and no review finding left open. The owner decisions above were closed at the discuss step (`04-CONTEXT.md`). Carried to Phase 5: the refresh cookie `Expires` check, review info notes IN-01 to IN-19, and the flaky resend-code test.

**Wave 1**
- [x] 04-01-PLAN.md — Owner prerequisites: no-reply mailbox, DKIM and the Gmail D2 check (D-34), the 10.0.13 runtime (D-35), stdin-only dev secrets (IN-02)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 04-02-PLAN.md — Owner-approved packages (D-36) with registry, notices and the npm legitimacy checkpoint; MSW test harness
- [x] 04-03-PLAN.md — Audit write path hardening (WR-01/02/03/05/06), unit of work, AUDIT-01 action catalog
- [x] 04-04-PLAN.md — Owner password rule (D-11, D-15) in the Domain and the browser mirror on shared cases; AUTH-11 amended
- [x] 04-05-PLAN.md — Emailed-code challenge rules (AUTH-02/03/04) as a pure Domain state machine
- [x] 04-06-PLAN.md — Session rotation rules R1-R5 and the coarse device label (D-32, D-43)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 04-07-PLAN.md — Controllers under the owner's rules, 401/429 error contract with machine codes, 1 MB body limit and list caps (SEC-03)
- [x] 04-08-PLAN.md — Identity accounts on schema v2 with the two roles and the account port

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 04-09-PLAN.md — Email outbox and dispatcher with the code email, SMTP over required TLS and the Debug-only Testing sink

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 04-10-PLAN.md — Testing-only email and staff-fixture endpoints, Testing E2E host (D-37), Release proof (QUAL-05)
- [x] 04-11-PLAN.md — Two-factor persistence with HMAC-bound codes and secure random values
- [x] 04-17-PLAN.md — Breach checks: HIBP k-anonymity, common-password floor, fail-open and fail-closed modes (D-12, D-14)
- [x] 04-33-PLAN.md — The other six auth emails with the UI-SPEC copy, and D-33 retries, expiry, single send and no secrets in logs

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 04-12-PLAN.md — Sign-in endpoint: ticket cookie and code email, generic failures with timing parity, lockout (AUTH-01/07/10)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 04-13-PLAN.md — Sessions, typed access tokens and immediate revocation; database-backed authorization matrix

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 04-14-PLAN.md — Code verify and resend, cross-ticket cap, must-change hand-off, anti-CSRF header
- [x] 04-34-PLAN.md — Session store lookups and bulk revocation for rotation and sign-out-others (D-05), and the caller's session id

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 04-15-PLAN.md — Rotating refresh with grace and reuse detection, sign-out, sign-out-others (AUTH-05/06, D-05, D-44)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 04-16-PLAN.md — Signed-in devices API: list my sessions, sign out one (D-43)
- [x] 04-25-PLAN.md — Web session client, route guard with safe return path, multi-tab refresh, admin behind sign-in (D-20 reversal)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 04-18-PLAN.md — Forgot password: hashed fragment-only reset links, same answer for every email (AUTH-08, D-20)
- [x] 04-26-PLAN.md — AuthLayout and the S1 sign-in screen (App. E.5) with Note, banner alignment and tap areas

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 04-19-PLAN.md — Reset password: link check, full rule with breach floor, every session ended (AUTH-09, D-19)
- [x] 04-27-PLAN.md — S2 code step, end-to-end sign-in in every browser, refresh-cookie spike in three engines

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 04-20-PLAN.md — Idempotency-Key on every state-changing POST with the written allow-list (SEC-06, D-40)
- [x] 04-28-PLAN.md — S4 and S5 reset screens with mirrored validation

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 04-21-PLAN.md — Must-change gate and late breach re-check (D-13, D-18, D-22)
- [x] 04-29-PLAN.md — S7 Signed-in devices page with per-device and other-devices sign-out

**Wave 15** *(blocked on Wave 14 completion)*
- [x] 04-22-PLAN.md — First-Manager bootstrap handler and invite acceptance with a fail-closed breach check (AUTH-12, D-29)
- [x] 04-30-PLAN.md — User-menu session items, inert page behind dialogs (R2-10), 12-hour cap warning, two-tab proof

**Wave 16** *(blocked on Wave 15 completion)*
- [x] 04-24-PLAN.md — Per-IP rate limits on every auth endpoint (SEC-03, D-39)
- [x] 04-31-PLAN.md — S3 must-change and S6 invite screens
- [x] 04-35-PLAN.md — The guarded bootstrap-manager command and the first-Manager runbook (AUTH-12, CWE-214)

**Wave 17** *(blocked on Wave 16 completion)*
- [x] 04-23-PLAN.md — Branded auth emails with the inline logo and the owner's preview tool (D-30)

**Wave 18** *(blocked on Wave 17 completion)*
- [x] 04-32-PLAN.md — S1 look-equality proof, SPEC-GAP review pack, overflow sweep, auth API guide, Phase 3 checks, full local gate

**UI hint**: yes

### Phase 5: Profile & User Management

**Goal**: Every staff member can manage their own name, email, password and theme. Managers can run the staff roster safely: invite, edit, lock, deactivate and delete users under guard rules. Every action is audited and can be reviewed.
**Mode:** mvp
**Depends on**: Phase 4
**Requirements**: PROF-01, PROF-02, PROF-03, PROF-04, USER-01, USER-02, USER-03, USER-04, USER-05, USER-06, USER-07, USER-08, AUDIT-02, SEC-07, SEC-08
**Success Criteria** (what must be TRUE):
  1. **Own profile.** A signed-in user can:
     - change their name
     - change their password after entering the current one; their other sessions end and a notice is emailed
     - change their email only by confirming a link sent to the new address, while the old address gets a notice
     - switch the admin theme between Blush and Espresso; the choice persists and the public site stays light
  2. **Roster management.** A Manager can:
     - list users with paging, search by name or email, and filters for role and status
     - add a user who is onboarded without the Manager ever seeing or setting the password
     - resend an invitation or send a reset link
     - edit name, email and role; lock and unlock; deactivate and reactivate
     - delete with confirmation; the deleted user's name stays on the orders and expenses they recorded
  3. **Guard rules.** A Manager can't delete, deactivate or demote themselves. Two simultaneous attempts can never remove the last active Manager. A role or status change signs the affected user out at once.
  4. **Manager-only access.** An Admin never sees the Users navigation item. Opening `/admin/users` redirects to `/admin`, and the API answers 403.
  5. **Audit-log viewer.** A Manager can open the audit log, filter it by actor, action, target and date range, and find every user-management action.
  6. **Conflict-safe edits.** Two people saving the same record never both succeed (SEC-07). The stale save gets 409 with "This was changed by someone else. Reload and try again.", and the screen shows that message and reloads the latest version. A two-writer integration test proves it, and the same rule applies to every later aggregate.
  7. **Who entered it.** Every user a Manager creates or edits, and every profile change, records who did it and when (SEC-08): `CreatedBy`, `CreatedAt`, `UpdatedBy` and `UpdatedAt`, set by the server from the signed-in user and the clock. Values a client sends for them are ignored, and an integration test proves it. Users created before this phase, such as the bootstrap Manager, show "System". The user detail shows "Recorded by" and "Last changed by" read-only (SPEC-GAP), and the names survive deactivation and deletion. The same rule applies to every later record staff create or edit.

**Owner decisions to close at discuss step:**
- **C-41** soft-delete users: scramble the email, block sign-in, keep the name. The ruling also decides how "Recorded by" and "Last changed by" (SEC-08) keep a deleted user's name: the soft-deleted user's kept name, or a stored name snapshot
- **C-4 and C-9** apply the Phase 4 rulings, or ask now if still open
- **C-35** apply the Phase 2 ruling on inactive-row contrast
- **C-17** spec-gap screens: email-change confirmation, audit log
- **OD-14**

**Carried over from Phase 4** (owner, 2026-10-15; production was not deployed yet):
- **UAT: production Set-Cookie behaviour.** After the first HTTPS deploy, sign in and check that the responses set `__Secure-csps_rt` and `__Secure-csps_2fa` with HttpOnly, Secure, SameSite=Strict and Path=/api/v1/auth, with Expires only when "Keep me signed in" is ticked. The cookie attributes were confirmed on the live site on 2026-10-17 and 04-UAT Test 2 passed; Phase 5 UAT still checks the Expires part.
- **Phase 4 review info notes (IN-01 to IN-19).** Triage and fix the 19 info-level findings in `04-REVIEW.md`, test first where behavior changes (for example IN-09 response size cap, IN-10 URL user info, IN-08 outbox recipient retention, IN-07 loopback forms). Record each outcome in `04-REVIEW-DISPOSITION.md` (owner, 2026-10-17).
- **Flaky `ResendCodeEndpointTests.TheSixthCodeInAnHourIsRefusedWithNoWaitTime`** (from `.planning/phases/04-identity-authentication/deferred-items.md`): make it pass reliably in full runs without weakening the per-hour cap it proves.

**Research flag:** Standard patterns.

**Plans**: 52/52 plans complete: 43 in 21 waves, plus 9 gap-closure plans (05-44 to 05-52) in 3 gap waves planned 2026-10-19 (planned 2026-10-17; revised the same day so no plan exceeds the context budget; the owner's shell and motion items come first, in Waves 1-2)

**Wave 1**
- [x] 05-01-PLAN.md — Full-bleed shell, phone tab bar at the viewport bottom, sticky sidebar and top bar, no sideways scroll (D-01..D-05, D-36)
- [x] 05-02-PLAN.md — Open and close motion for every dialog and slide-over with an in-house presence hook (D-38, D-39)
- [x] 05-03-PLAN.md — Manager-only route guard, fail-closed role mapping (IN-17), six new icons (USER-08)
- [x] 05-04-PLAN.md — No-new-triggers schema test (D-06) and the flaky resend-code test
- [x] 05-05-PLAN.md — Staff account schema (edit version, attribution, Manager lock, soft-delete marker, pending email); blocked accounts cannot sign in
- [x] 05-06-PLAN.md — Invitation links last 7 days (D-13)
- [x] 05-07-PLAN.md — Review notes IN-07, IN-08, IN-09, IN-10, IN-12

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 05-08-PLAN.md — Drawer and user-menu motion; existing dialogs close with motion (D-34, D-35, D-39)
- [x] 05-09-PLAN.md — Profile API: name save with the edit version and the two-writer helper (PROF-01, SEC-07)
- [x] 05-10-PLAN.md — Every auth path refuses Manager-locked and deleted accounts (D-16, D-17, D-41 Q5)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 05-11-PLAN.md — Server-set attribution in one stamping point (SEC-08)
- [x] 05-13-PLAN.md — My Profile page: tabs, name save with the conflict banner, theme (PROF-01, PROF-04, D-20, D-23)
- [x] 05-38-PLAN.md — Profile name change audited by field names only; profile handler unit tests (USER-06, D-40)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 05-12-PLAN.md — Change password from My Profile (PROF-03, D-41 Q9)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 05-14-PLAN.md — Email change: request and confirm through a 24-hour link (PROF-02, D-25)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 05-39-PLAN.md — Email change: shared current-password check, address rules, link check and exact email copy (PROF-02, D-24, D-41 Q9)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 05-15-PLAN.md — Email change: pending state, resend, cancel, taken meanwhile (D-24)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 05-16-PLAN.md — Confirm-your-email page and shared fragment helpers (PROF-02, IN-18 part)
- [x] 05-17-PLAN.md — Users roster API: list and detail with attribution (USER-01, USER-08, D-09, D-11)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 05-18-PLAN.md — My Profile Security tab and Change Email dialog (PROF-02, PROF-03)
- [x] 05-19-PLAN.md — Create a user by invitation or temporary password (USER-02, C-4, SEC-08)
- [x] 05-20-PLAN.md — Users roster page with URL state (USER-01, USER-08)
- [x] 05-36-PLAN.md — Web review notes IN-11, IN-13..IN-16, IN-18, IN-19

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 05-21-PLAN.md — Race-safe last-Manager guard, deactivate and activate (USER-04, USER-05, D-18, D-19)
- [x] 05-22-PLAN.md — Add User panel, RadioGroup, temporary password shown once (USER-02, D-12, D-14, D-15)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 05-23-PLAN.md — Edit a user's name and role with the edit version; two-writer proof (USER-03, USER-04, USER-05, SEC-07)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 05-40-PLAN.md — A Manager changes a colleague's email the C-9 way, or cancels a pending change (USER-03, C-9)

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 05-24-PLAN.md — Manager lock and unlock (D-16, D-17)
- [x] 05-25-PLAN.md — Edit User panel with the conflict banner and Recorded by / Last changed by (SEC-08, D-11)

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 05-26-PLAN.md — Final soft delete (D-07..D-11)
- [x] 05-32-PLAN.md — Expandable table rows, grouped Select, DateInput, Audit Log navigation item

**Wave 15** *(blocked on Wave 14 completion)*
- [x] 05-27-PLAN.md — Resend invitation, send reset link, set temporary password (USER-07, C-4)
- [x] 05-28-PLAN.md — Roster row actions: deactivate, activate, delete

**Wave 16** *(blocked on Wave 15 completion)*
- [x] 05-29-PLAN.md — Audit log API: list, filters and date bounds (AUDIT-02, D-26..D-29, D-40)
- [x] 05-30-PLAN.md — Edit panel Account access, Lock and Temporary Password dialogs, email notes (USER-07, C-9)
- [x] 05-31-PLAN.md — Owner review of the Phase 5 emails (checkpoint)

**Wave 17** *(blocked on Wave 16 completion)*
- [x] 05-34-PLAN.md — Application review notes IN-01, IN-03, IN-05, IN-06
- [x] 05-41-PLAN.md — Audit filter people list and the viewer docs (AUDIT-02, D-11)

**Wave 18** *(blocked on Wave 17 completion)*
- [x] 05-33-PLAN.md — Audit Log page (AUDIT-02)
- [x] 05-43-PLAN.md — Application review notes IN-02, IN-04: one home for audit words, keys and messages

**Wave 19** *(blocked on Wave 18 completion)*
- [x] 05-35-PLAN.md — Component showcase for Managers at /admin/components (D-30..D-33)

**Wave 20** *(blocked on Wave 19 completion)*
- [x] 05-42-PLAN.md — Phase 5 demos in the showcase (UI-SPEC C1)

**Wave 21** *(blocked on Wave 20 completion)*
- [x] 05-37-PLAN.md — Phase gate: overflow and long-text sweeps, owner review pack and OQ rulings, review dispositions, full local gate (checkpoint)

**Gap closure** (planned 2026-10-19 from 05-VERIFICATION.md gaps_found and owner rulings D-49, D-50; 9 plans in 3 waves)

**Gap wave 1**
- [x] 05-44-PLAN.md — Sign Out Other Devices works on every use again; Resend Code too (CR-01, AUTH-06)
- [x] 05-45-PLAN.md — Temporary password, profile password change and at-once email move end open reset links (WR-01)
- [x] 05-46-PLAN.md — Temporary-password address unproved until the first correct code; sign-in still reaches the code (D-49, WR-03)
- [x] 05-48-PLAN.md — One active-Manager rule for the bootstrap gate; bootstrap tests can never reach TheBETSLLC's database (WR-05, WR-14, WR-08)
- [x] 05-49-PLAN.md — Keyed idempotency request hash and a real 24-hour lifetime (D-50, security D-1)

**Gap wave 2** *(blocked on Gap wave 1 completion)*
- [x] 05-47-PLAN.md — No reset link to an unproved address; an invited person's temporary password leaves it unproved (D-49, WR-03)
- [x] 05-50-PLAN.md — 44 px tap areas for the phone menu button, sidebar toggle and filter-chip clear (WR-20, part 1)
- [x] 05-52-PLAN.md — Rate-limit test for the profile password change and a guard over every limited endpoint (WR-09)

**Gap wave 3** *(blocked on Gap wave 2 completion)*
- [x] 05-51-PLAN.md — Owner ruling D-51 on row-action spacing, row-action tap areas and the roster target-size sweep (WR-20, part 2; checkpoint)

**UI hint**: yes

### Phase 6: Company Expenses

**Goal**: Staff can record, find and total the shop's company expenses, with month KPIs that are correct in Manila time. This is the simplest aggregate, so it proves the slice pattern before the order aggregate: rowversion 409s, filters, period totals, query-count guards and ConfirmDialog.
**Mode:** mvp
**Depends on**: Phase 5, because "Recorded by" must survive user deletion
**Requirements**: CEXP-01, CEXP-02, CEXP-03, CEXP-04, CEXP-05, PERF-04
**Success Criteria** (what must be TRUE):
  1. **List and filter.** Staff can list company expenses (last 30 days by default, newest first), filter by date range and category, search by description or staff name, page through results and see the period total.
  2. **Edit with conflict protection.** Staff can add, edit and delete (after confirmation) an expense with a date, category, description and an amount above zero. Saving over someone else's newer change shows a 409 conflict instead of overwriting it. Deletion follows the OD-5 ruling.
  3. **Month KPIs.** KPI cards show this month, the last full month and this month's top category with its share. Month boundaries are in Asia/Manila, so an expense at 07:00 Manila time on the 1st counts in the new month.
  4. **Attribution.** Each expense shows a read-only "Recorded by", which is its creator even in the Edit modal, and, once edited, a read-only "Last changed by" (SEC-08). Both still show the name after that user is deleted, and values a client sends for them are ignored.
  5. **List performance.** The list endpoint runs a fixed number of queries whatever the page size (query-count test). It meets p95 < 300 ms on staging, with an index on every filter and sort column.
  6. **Paid by.** Every expense names who paid it (CEXP-05): a required, server-validated reference to an active Admin or Manager on create and edit, chosen from a staff lookup that both roles can use, with a plain-English field error otherwise. The list shows it, the staff-name search matches it, and a change of payer is audited because it moves money between staff balances (MONEY-01).

  *Notes (owner decisions, Phase 6 discuss 2026-10-25; the criteria text above is unchanged):* criterion 1's "last 30 days" default is superseded by D-23 (30 days before to 30 days after the business today, with an Upcoming badge), and criterion 5's "on staging" by D-28 (the p95 check runs locally and in CI on about 5 years of fake data, and the live request logs confirm it after release). See `phases/06-company-expenses/06-CONTEXT.md`.

**Owner decisions to close at discuss step:**
- **OD-5** hard vs soft delete for company expenses
- **OD-8** fixed vs Manager-editable categories, for both the company and the order expense lists
- **C-43** whether the categories fit, e.g. SSS, PhilHealth, Pag-IBIG, BIR
- **OD-21** whether an expense can be paid by the company (e.g. from the business bank or GCash account) instead of a staff member (default: no, a staff member is required)
- **OD-14**
- **Sequencing check:** research recommends this slice before Orders. If the owner prefers Orders first, Phase 7 becomes the slice that sets the pattern.
- **No staging site** (Phase 3, owner 2026-10-15): where the p95 < 300 ms check in criterion 5 runs, since CSPS serves the live site and the Basic plan has no second site

**Research flag:** Standard patterns.

**Plans**: 21/21 plans complete in 12 waves (planned 2026-10-25; each plan leads with an end-to-end tracer task; TDD)
- [x] 06-20-PLAN.md
- [x] 06-21-PLAN.md

**Wave 1**
- [x] 06-01-PLAN.md — Expense categories table with the ten seeded categories, the staff lookup for Paid by, and the D-27 audit catalog (D-08, D-09, D-13, D-15, D-27, D-32)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 06-02-PLAN.md — Record an expense: schema with soft delete and index set, POST and GET, every field rule, audited and attributed (CEXP-02, CEXP-04, CEXP-05)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 06-03-PLAN.md — Expense list API: default window, filters, search, period total, canEdit, e2e seeding endpoint (CEXP-01, D-23, D-26)
- [x] 06-11-PLAN.md — Dev seed for demo expenses and the no-inline-SQL architecture guard

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 06-04-PLAN.md — Company Expenses page lists rows with the server total; stored category tones (CEXP-01, D-13, D-23)
- [x] 06-05-PLAN.md — Month KPIs API in Manila time (CEXP-03, D-24)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 06-06-PLAN.md — Query-count guards, compiled detail and KPI queries and the p95 timing test (PERF-04, D-28)
- [x] 06-07-PLAN.md — Search, category and date filters in the URL (CEXP-01, WEB-10)
- [x] 06-08-PLAN.md — Edit API with rowversion 409, the own-expense rule and payer audit (CEXP-02, SEC-07, D-26, D-27)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 06-09-PLAN.md — KPI row on the page (CEXP-03)
- [x] 06-10-PLAN.md — Soft delete, restore, permanent delete and the deleted list API, Manager only (D-01 to D-07)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 06-12-PLAN.md — Add Expense modal with Paid by and browser checks (CEXP-02, CEXP-05, D-18)
- [x] 06-13-PLAN.md — Category management API: add, rename, recolor, retire, use again, delete never-used (D-10 to D-15, D-30)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 06-14-PLAN.md — Edit and View modes with the conflict banner and the D-26 notice (CEXP-02, CEXP-04)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 06-15-PLAN.md — Audit Log shows expense and category changes (D-27); after 06-14, because its e2e edits through the Edit modal
- [x] 06-16-PLAN.md — Delete dialogs and the Deleted Expenses page with restore (D-01 to D-07)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 06-17-PLAN.md — Settings page with the expense category list (D-08, D-10 to D-15)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 06-18-PLAN.md — Responsive and long-text sweeps, Phase 6 showcase cases

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 06-19-PLAN.md — Owner review pack and the slice pattern record for Phase 7 (D-29)

**UI hint**: yes

### Phase 7: Order Domain & API

**Goal**: The order aggregate and its full API enforce every owner-ruled business rule and always return correct, server-computed totals. The API covers create, read, list/search, update, child mutations, status and delete. Fixtures, invariant tests and race tests prove the Core Value before Phase 8 builds on it.
**Mode:** mvp
**Depends on**: Phase 6 (the proven slice pattern), Phase 4 (staff policies)
**Requirements**: ORD-03, ORD-05, ORD-08, ORD-13, ORD-14, ORD-16, ORD-17, ORD-18, ORD-20, ORD-21, ORD-22, ORD-23
**Success Criteria** (what must be TRUE):
  1. **Atomic create and numbering.** One API call creates an order atomically: customer details, dates, status, notes and one or more items, plus optional payments, discounts and expenses.
     - The order gets the next `ORD-{YYYY}-{NNNN}` number, with no duplicates under 20 parallel creates and the correct year across New Year in Manila.
     - Every item carries one of the 6 product types plus a size/variant.
  2. **Exact math.** The ORD-2026-0148 fixture reproduces exactly: Total ₱22,450.00 · Discount −₱1,122.50 · Paid −₱12,000.00 · Balance ₱9,327.50 · Expenses ₱6,065.00 · Profit ₱15,262.50. Every add, edit or removal of an item, payment, discount or expense revalidates the invariants and returns recomputed server totals. That includes the overpayment rule across all mutation types.
  3. **Concurrency.** Two concurrent edits to the same order never both succeed; the stale one gets 409. This holds for child-only edits too, such as two payments against one balance.
  4. **Status rules.** Status changes follow only the ruled transitions, and each one is recorded: from, to, who and when. Payments on cancelled orders and refunds follow the ruled policy, so collected-cash figures stay correct.
  5. **Legacy import path.** `Order.Import` accepts legacy-shaped data (preserved order numbers, lenient rules) through configurable rule constants. An owner ruling then becomes a constant change rather than a schema change.
  6. **Payment receiver.** Every payment names who received the money (ORD-22): a required, server-validated reference to an active Admin or Manager on payment create, payment edit and full-aggregate create, with a plain-English field error otherwise. A receiver change is audited, and a staff lookup gives both roles the list of eligible receivers.
  7. **Expense payer.** Every order expense names who paid it (ORD-23): a required, server-validated reference to an active Admin or Manager on order-expense create, order-expense edit and full-aggregate create, with a plain-English field error otherwise. A change of payer is audited because it moves money between staff balances (MONEY-01).

  *Notes (owner decisions, Phase 7 discuss 2026-10-27 and 2026-10-28; the criteria text above is unchanged):* criterion 1's "one of the 6 product types" is superseded by D-18 (a Manager-editable product type list that starts with the six), criterion 2's "overpayment rule across all mutation types" by D-12 (only a payment above the balance is refused; other changes may leave a customer credit that a refund clears), and criterion 4's refund and cancelled-order policy is D-07 to D-10 and D-34 to D-36 (payments stay collected cash unless refunded, refund caps, and cancelled-order profit). See `phases/07-order-domain-api/07-CONTEXT.md`. (owner, 2026-10-28, D-39)

**Owner decisions to close at discuss step:** All of these must close before the first test.
- **OD-3 + C-39** statuses, transitions, reopen rules and status history
- **OD-4 + C-38** overpayments, including via removed items or added discounts. *OD-4 ruled by the owner, 2026-10-13: no overpayment; the server refuses a payment above the balance and the payment form warns during input. Still to confirm here: C-38 (other mutations that would push the balance below zero) and how already-overpaid legacy orders import and display.*
- **OD-5** order delete semantics (affects the schema)
- **OD-6** whether Admins can delete orders
- **OD-7** reusable Customer entity vs customer fields on each order
- **C-1** one discount vs many
- **C-3** create-flow shape; the API accepts the full aggregate as a superset
- **C-13** Total/Subtotal naming in the DTOs
- **C-14** whether the due date is required
- **C-15 + C-24** per-year counter, and whether the year comes from the creation instant in Manila or from `OrderDate`
- **C-37** refund and cancelled-with-downpayment policy
- **C-42** optional early read-only legacy fit check. If approved, insert it as Phase 7.1, and never derive the schema from it.
- **C-43** payment methods, e.g. cheque
- **C-44** fixed `ProductType` enum with no price-item FK
- **OD-15** (shape only; the final rule is a Phase 15 ruling) how legacy payments get a receiver and legacy order expenses a payer: `Order.Import` must be able to accept both, e.g. a "Legacy / unassigned" holder that can't sign in
- **OD-21** apply the Phase 6 ruling on company payers to order expenses, or ask now if still open

**Research flag:** Needs research:
- EF 10 complex-type `Money` translation for `Sum`/`OrderBy` (spike)
- counter-table locking under the execution strategy

**Plans**: 20/20 plans complete in 14 waves (planned 2026-10-28; each code plan leads with an end-to-end tracer task; TDD)

**Wave 1**
- [x] 07-01-PLAN.md — Product types, payment methods and order expense categories: tables, seeds, read API, and the Phase 7 audit catalog (ORD-13; D-16 to D-20, D-31)
- [x] 07-02-PLAN.md — Order math learns refunds, customer credit and cancelled-order profit, v2 vectors untouched (ORD-20, ORD-18; D-12, D-13, D-36)
- [x] 07-03-PLAN.md — Seven statuses and the transition table (ORD-17; D-01 to D-05, D-38)
- [x] 07-04-PLAN.md — Draft requirement amendments and the Phase 7.1 entry for owner approval (D-33; checkpoint)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 07-05-PLAN.md — Create an order with items and read it back: schema, per-year numbering, totals, history, audit (ORD-03, ORD-13, ORD-14, ORD-16, ORD-20)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 07-06-PLAN.md — Numbering under 20 parallel creates, across New Year in Manila, gapless on rollback (ORD-14)
- [x] 07-07-PLAN.md — Edit order details with the 409 version check (ORD-05, ORD-08; D-25)
- [x] 07-08-PLAN.md — The hidden "Legacy / unassigned" holder (D-32, D-37)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 07-09-PLAN.md — Add, edit and remove items; child-only edits guarded (ORD-05, ORD-08, ORD-13)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 07-10-PLAN.md — Discounts, many per order, never above the items total (ORD-05; D-15)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 07-11-PLAN.md — Payments with Received by, no overpayment, customer credit, two-payments race (ORD-05, ORD-08, ORD-22; D-11, D-12)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 07-12-PLAN.md — Order expenses with Paid by; full ORD-2026-0148 create exact (ORD-05, ORD-20, ORD-23)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 07-13-PLAN.md — Status changes, history, reopen and the end-state lock (ORD-16, ORD-17, ORD-18)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 07-14-PLAN.md — Refunds with the owner's caps and the cancelled-order exception (ORD-18; D-07, D-09, D-34 to D-36)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 07-15-PLAN.md — Soft delete, deleted list, restore and permanent delete (ORD-06 server side; D-26 to D-29)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 07-16-PLAN.md — Order list, search, filters and sort in two commands with the p95 proof (ORD-01, ORD-02 server side; PERF-04)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 07-17-PLAN.md — Managers manage the three order lists (ORD-13; D-16 to D-19)

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 07-18-PLAN.md — Order.Import with named rule relaxations and preserved numbers (ORD-21, ORD-14)
- [x] 07-19-PLAN.md — The audit viewer reads every order event (ORD-16, ORD-22, ORD-23; D-31)

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 07-20-PLAN.md — Dev seed of the UI-spec orders and a testing-only seeding route (ORD-20, ORD-21)

### Phase 07.1: Legacy Fit Check (read-only) (INSERTED)

**Goal:** Before Phase 8 builds on the order rules, a read-only check runs the legacy orders in CSPS_Legacy_Restore through Order.Import's rules and the legacy company expenses through the Phase 6 expense rules, and lists every record that breaks them. It never derives the schema, never writes to the restore and never restores over CSPS_Dev (D-33). (owner, 2026-10-28, D-33, D-39; company expenses added by 07.1 D-16, owner, 2026-10-29)
**Requirements**: None new (a read-only check; no requirement text depends on it)
**Depends on:** Phase 7
**Plans:** 12/12 plans complete

Plans:

**Wave 1**
- [x] 07.1-01-PLAN.md — Tracer: one made-up order runs end to end on a fake restore; CI runs the tool's tests; the package never holds the tool (D-07, D-01)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 07.1-02-PLAN.md — The restore is provably read-only: fixed source, SELECT-only guard, never-committed transaction, write evidence (D-07, D-14)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 07.1-03-PLAN.md — Every legacy column accounted for, and the provisional draft mapping doc (D-04, D-05, D-09)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 07.1-04-PLAN.md — Every order part mapped; lists matched with trial-only entries (D-04, D-05, D-06)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 07.1-05-PLAN.md — People matched to pseudonymous trial staff or the Legacy holder (D-06)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 07.1-06-PLAN.md — Every rule each order breaks (probe), and legacy totals against CSPS math (D-03, D-08)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 07.1-07-PLAN.md — The trial database is safe on every path; import outcomes and counters (D-07)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 07.1-08-PLAN.md — Legacy company expenses against the Phase 6 rules, report only (D-12, D-16)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 07.1-09-PLAN.md — Private full list in _local, counts-only summary with a privacy self-check, runbook (D-01, D-02)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 07.1-10-PLAN.md — Owner go-ahead, the one real run, and the D-10 briefing (D-07, D-01)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 07.1-11-PLAN.md — Owner rulings on every findings group; counts-only findings published (D-10, D-02)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 07.1-12-PLAN.md — Approved relaxations built test first, re-run proof, hand-off to review and ship (D-11, D-13 to D-16)

### Phase 8: Order Screens

**Goal**: Staff can run every order day to day in the portal. They can find an order, create one, work its detail page (items, payments, discounts, expenses, totals and estimated profit) and delete it safely.
**Mode:** mvp
**Depends on**: Phase 7
**Requirements**: ORD-01, ORD-02, ORD-06, ORD-07, ORD-10, ORD-11, ORD-12, ORD-15, ORD-19
**Success Criteria** (what must be TRUE):
  1. **Find orders.** Staff can browse orders as grid cards or a table, and the choice persists. They can:
     - search by number, customer, team or phone
     - filter by status (default "Active + recent"), date range, product type and "has balance"
     - sort and page through the results

     Cards and rows show overdue and days-left flags computed from Manila "today". They show "Fully Paid" when Total > 0 and Balance ≤ 0 (fixture ORD-2026-0151).
  2. **Create.** Staff can create an order through the UI-spec flow. Leaving the create or edit form with unsaved changes asks "Discard changes?".
  3. **Detail page.** The detail page shows the customer card, the live OrderTotals panel and tabbed Items/Payments/Discounts/Expenses tables with counts and add/edit/delete modals.
     - After every save, the figures come from the server.
     - A 409 conflict explains itself, keeps the user's input and offers a reload.
     - The payment modal has a required "Received by" picker of active staff (ORD-22, label per OD-20). The UI spec's modal lacks this field, so it is marked SPEC-GAP.
     - The order-expense modal has a required "Paid by" picker of active staff (ORD-23), and the Expenses tab shows it. The UI spec's modal and tab lack this field, so they are marked SPEC-GAP.
     - The order header and every add/edit modal show a read-only "Recorded by" and, once changed, "Last changed by" (SEC-08). On a payment, Received by is who took the money and Recorded by is who entered it.
  4. **Internal figures.** Staff see Order Expenses and Estimated Profit on the detail page. Neither appears anywhere outside the staff portal.
  5. **Safe delete.** Deleting an order shows its child counts and requires typing the order number. The order and all its children are then removed in one transaction, under the OD-5 and OD-6 rulings.

*Notes (owner decisions, Phase 8 discuss 2026-10-29; the criteria text above is unchanged):* criterion 5 is superseded by 07 D-26 to D-28 and 08 D-21 to D-24: a normal delete is a soft delete with a Yes/Cancel confirm that shows the child counts; only a Manager's permanent delete, from the Deleted orders page, requires typing the order number and removes the rows in one transaction. Criterion 3's label for the payment receiver is "Received by" (OD-20, 08 D-09). See `phases/08-order-screens/08-CONTEXT.md`.

**Owner decisions to close at discuss step:**
- **C-13** on-screen labels for Total, Discount and Balance
- **C-18** where Estimated Profit appears
- **OD-20** payment field label: "Received by" or the owner's "Paid to"
- **OD-14**
- The Phase 7 rulings (C-3 flow, OD-5, OD-6) apply.

**Research flag:** Standard patterns, once Phase 7 is settled.

**Plans**: 29/29 plans complete in 8 waves (planned 2026-10-29; each plan leads with an end-to-end tracer task; TDD)

**Wave 1**
- [x] 08-01-PLAN.md — Order list and detail contracts: pieces, list-wide counts in 3 fixed commands, server today, item attribution (ORD-01, ORD-07, ORD-11; D-40, D-41, D-44, D-59, D-60)
- [x] 08-02-PLAN.md — Order money panel, card and the Delivered status (ORD-01, ORD-12, ORD-19; D-01 to D-08, D-45)
- [x] 08-03-PLAN.md — Dialog words, tab keep-in-view and the people picker (ORD-07, ORD-15; D-09 to D-11, D-34, D-57, D-58)
- [x] 08-04-PLAN.md — The three order lists in pickers (ORD-02, ORD-07; D-32)
- [x] 08-05-PLAN.md — Due dates and overdue flags from the server today (ORD-11; D-36 to D-38, D-59)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 08-06-PLAN.md — The Orders list shows real orders; /admin lands on Orders (ORD-01, ORD-11, ORD-12, ORD-19; D-41, D-61)
- [x] 08-07-PLAN.md — A Manager can read a deleted order (ORD-06; D-24)
- [x] 08-08-PLAN.md — Settings tabs for the order lists (ORD-07; D-31, D-32)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 08-09-PLAN.md — Search, filter and sort orders; topbar search (ORD-02; D-42, D-43, D-53)
- [x] 08-10-PLAN.md — Open an order: header, totals with profit, items (ORD-07, ORD-11, ORD-19; D-06, D-08, D-51)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 08-11-PLAN.md — Orders as a table, and the view choice that sticks (ORD-01, ORD-10, ORD-12)
- [x] 08-12-PLAN.md — The rest of the order page: tabs, customer card, history, phone balance card (ORD-07; D-12, D-13, D-17, D-33, D-50)
- [x] 08-13-PLAN.md — Create an order, with the unsaved-changes guard (ORD-15, ORD-07; D-27, D-30, D-49)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 08-14-PLAN.md — Work the items of an order; the shared window frame (ORD-07; D-05, D-44, D-48, D-58)
- [x] 08-15-PLAN.md — Edit an order's details (ORD-15, ORD-07; D-28, D-38, D-46)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 08-16-PLAN.md — Record payments with Received by (ORD-07; D-09, D-11, D-29, D-48)
- [x] 08-17-PLAN.md — Give and change discounts (ORD-07)
- [x] 08-18-PLAN.md — Record what an order cost, with Paid by (ORD-07, ORD-19)
- [x] 08-19-PLAN.md — Move, complete, cancel and reopen an order (ORD-07; D-14 to D-16, D-18, D-20, D-47)
- [x] 08-20-PLAN.md — Deleted Orders: restore and delete for good (ORD-06; D-23, D-52)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 08-21-PLAN.md — Hand money back with refunds; testing seed refunds (ORD-07, ORD-12; D-10, D-19, D-62)
- [x] 08-22-PLAN.md — Delete an order safely (ORD-06; D-21, D-22, D-39)
- [x] 08-23-PLAN.md — Look inside a deleted order before restoring it (ORD-06, ORD-07; D-24)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 08-24-PLAN.md — Prove the whole phase and hand it to the owner (all nine requirements; D-25, D-26, D-56)
- [x] 08-25-PLAN.md — Gap G-08-5: the server sends each discount's amount (ORD-07; D-94)
- [x] 08-26-PLAN.md — Gap G-08-5: payment window checks caps against current figures (ORD-07; D-95)
- [x] 08-27-PLAN.md — Gap G-08-5: the status menu reads the order again when it opens (ORD-07; D-96)
- [x] 08-28-PLAN.md — Gap G-08-5: refund and discount windows check caps against current figures (ORD-07; D-95)
- [x] 08-29-PLAN.md — Gap G-08-5: two-staff e2e and final gates (ORD-07; D-94 to D-97)

**UI hint**: yes

### Phase 9: Order Images & Maintenance Jobs

**Goal**: Staff can attach, arrange and view order photos, including straight from a phone camera. The photos load fast and stay private per the OD-9 ruling. Storage cleanup and token purges run as short, reliable, scheduled jobs.
**Mode:** mvp
**Depends on**: Phase 8, because the Images card joins the order form and detail page
**Requirements**: ORD-04, IMG-01, IMG-02, IMG-03, IMG-04, IMG-05, JOB-01, JOB-02
**Success Criteria** (what must be TRUE):
  1. **Upload.** Staff can add images to an order during creation and later, up to the ruled per-order limit.
     - Uploads go through the server to a Cloudinary signed upload.
     - Files are checked by magic bytes: JPEG/PNG/WebP/HEIC only, ≤ 10 MB, within max dimensions, SVG rejected.
     - Files never touch local disk or the webroot, and the Cloudinary secret never reaches the browser.
  2. **Arrange.** Staff can reorder images and choose the cover with a non-drag control that works from the keyboard. They can set alt text and delete images. The cover appears as the lazy thumbnail in the order list, with a placeholder when there's none.
  3. **Delivery.** Images get random public ids under `csps/orders/{orderId}/`, and delivery strips EXIF/GPS. Pages load responsive variants with explicit sizes and placeholders, never larger than they're displayed.
  4. **Phone camera.** On a phone, staff can take a photo with the camera, and it's downscaled before upload.
  5. **Cleanup jobs.** Deleting an image or an order queues the Cloudinary deletion in the same transaction. The secret-protected maintenance endpoint, triggered on a schedule:
     - processes that queue with leases and retries
     - purges expired tokens, 2FA codes and idempotency keys

     An orphan sweep reconciles storage. (09 D-21, owner 2026-10-31: everything runs in one monthly run, plus a manual "Run now".)
**Owner decisions to close at discuss step:**
- **OD-9 + C-26** public vs authenticated delivery. Authenticated delivery allows eager variants only, and signed URLs don't expire below the Advanced plan.
- **C-2** 5 vs 12 images per order
- **C-16** accessible reorder and cover instead of drag and a hover star
- **OD-14**

**Owner prerequisites:**
- A Cloudinary account with API credentials (cloud name, key, secret), and its plan tier.
- The scheduler choice (host scheduler or GitHub Actions cron), based on the hosting record.

**Research flag:** Needs research:
- Cloudinary authenticated vs public delivery
- eager variants
- caching of signed URLs

**Plans**: 33/33 plans executed in 9 waves (09-31 and 09-32 deferred, D-51), plus gap-closure plan 09-33 (UAT G-09-10, planned 2026-11-05) (planned 2026-10-31; re-sliced the same day to fit the per-plan budget; the database backup added the same day as 09-31 and 09-32, D-39 to D-48; each plan leads with an end-to-end tracer task; TDD)

**Wave 1**
- [x] 09-01-PLAN.md — Upload one photo to an order through the API: OrderImage, 5-photo domain and database guard, random ids, 503 when unset (ORD-04, IMG-01, IMG-02, IMG-03; D-01, D-08, D-11, D-12, D-19)
- [x] 09-02-PLAN.md — Named sizes and delivery addresses, folder guard (IMG-03, IMG-04; D-01, D-03, D-04, D-07, D-32, D-33)
- [x] 09-03-PLAN.md — Prepare a photo in the browser: sniff, upright, 2000 px downscale (IMG-05, IMG-02; D-18, D-34)
- [x] 09-04-PLAN.md — Photo viewer, responsive LazyImage, camera icon (ORD-04, IMG-04; D-04, D-16, D-26, D-27)
- [x] 09-31-PLAN.md — (deferred, D-51, owner 2026-11-05) One-time host probe: the site's login can back up the database; stop with the manual fallback if not (CUT-01, JOB-01; D-40, D-42, D-44, D-45, D-48)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 09-05-PLAN.md — The 5-photo limit, closed orders and the size rules refused at the endpoint; uploads never touch disk (ORD-04, IMG-01, IMG-02; D-08, D-11, D-12, D-34)
- [x] 09-06-PLAN.md — Maintenance endpoint, key check, runner and the request-key purge (JOB-01; D-21, D-36)
- [x] 09-07-PLAN.md — Photos come back in the order answer with sized addresses (IMG-04, ORD-04, IMG-03; D-04, D-07)
- [x] 09-08-PLAN.md — The photo list component: phone and computer add, always-visible controls (ORD-04, IMG-05; D-13, D-14, D-17, D-25)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 09-09-PLAN.md — Image rules endpoint, Testing image routes for e2e, upload contract docs (ORD-04, IMG-01, IMG-02; D-07, D-08, D-34)
- [x] 09-10-PLAN.md — Every photo type recognized, look-alikes and hostile files refused (IMG-02)
- [x] 09-11-PLAN.md — Maintenance lease, failure isolation and time budget (JOB-01; D-21, D-36)
- [x] 09-12-PLAN.md — Maintenance key rate limit, log masking and the runbook (JOB-01; D-21, D-36)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 09-13-PLAN.md — Orders list carries each order's cover and photo count in the same 3 commands (ORD-04, IMG-04; D-14)
- [x] 09-14-PLAN.md — Full-size uploads on one route, multipart retries exactly once, upload limits (IMG-02, IMG-01)
- [x] 09-15-PLAN.md — Location and camera data stripped before storage (IMG-03; D-02)
- [x] 09-16-PLAN.md — Add photos on the order page: queue, progress, failures, leave guard (ORD-04, IMG-05; D-09, D-10, D-29, D-31)
- [x] 09-17-PLAN.md — Monthly purge of sessions, 2FA codes, links and old emails (JOB-01; D-35)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 09-18-PLAN.md — Orders list shows each order's cover (ORD-04, IMG-04; D-14)
- [x] 09-19-PLAN.md — Cloudinary adapter with CloudinaryDotNet 1.29.3 (IMG-01, IMG-03; D-05, D-06, D-32, D-37)
- [x] 09-20-PLAN.md — Move photos, choose the cover, describe photos (API) (ORD-04; D-12 to D-15, D-30)
- [x] 09-21-PLAN.md — New-order photos upload after Save (ORD-04; D-09, D-10, D-28)
- [x] 09-22-PLAN.md — Monthly scheduled run and Run now (JOB-01, JOB-02; D-21, D-22, D-36)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 09-23-PLAN.md — Viewer on the order and deleted pages; read-only closed orders (ORD-04; D-11, D-16, D-20)
- [x] 09-24-PLAN.md — Removal queue: a permanent order delete or a failed upload save queues the storage removal (JOB-02, IMG-01; D-20)
- [x] 09-25-PLAN.md — Cloudinary size setup command and the usage report (IMG-04, JOB-01; D-03, D-24)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 09-26-PLAN.md — Delete a photo; its storage removal is queued in the same transaction (ORD-04, JOB-02; D-11, D-19, D-20)
- [x] 09-27-PLAN.md — Arrange photos on the page: move, cover, describe, audit wording (ORD-04; D-13 to D-15, D-19)
- [x] 09-28-PLAN.md — Removal job with leases and retries; stray sweep (JOB-02; D-05, D-22, D-23)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 09-29-PLAN.md — Delete photos on the page; real photo count in permanent delete (ORD-04; D-15, D-20)
- [x] 09-32-PLAN.md — (deferred, D-51, owner 2026-11-05) Monthly database backup job: first in the run, 20-day gap, keep its own newest 3, red on failure (JOB-01, CUT-01; D-39, D-41, D-43, D-46, D-47)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 09-30-PLAN.md — Prove the phase and the owner's Cloudinary setup (all eight requirements; D-03, D-06)

**Gap closure** *(UAT G-09-10, planned 2026-11-05; run with `/gsd-execute-phase 9 --gaps-only`)*
- [x] 09-33-PLAN.md — The photo viewer centres a height-capped photo between Previous and Next on wide windows, the phone layout stays as it is, and the white band under a mockup is checked to be the photo itself (ORD-04, IMG-04; D-16)

**UI hint**: yes

### Phase 10: Admin Dashboard

**Goal**: Staff land on a dashboard that shows how the business stands today: active work, money owed, money collected and money spent. Each staff member also sees the money they hold and can hand it to a coworker (owner addition, 2026-10-07).
**Mode:** mvp
**Depends on**: Phase 6, Phase 8. Until this phase ships, `/admin` redirects to Orders.
**Requirements**: DASH-01, DASH-02, DASH-03, DASH-04, DASH-05, DASH-06, MONEY-01, MONEY-02, MONEY-03, MONEY-04, MONEY-05, MONEY-06, MONEY-07, MONEY-08
**Success Criteria** (what must be TRUE):
  1. **Landing.** After sign-in, staff land on the dashboard. They see "Good morning/afternoon/evening, {firstName}", today's date in Manila time, and View Orders and New Order actions.
  2. **KPI cards,** per the C-40 definitions:
     - active orders, plus those due this week
     - total receivables: Σ max(balance, 0) over active orders
     - collected this month, plus the change vs the same day last month
     - company expenses this month, plus their count and top category
  3. **Chart and lists:**
     - The income vs expenses chart switches between 6 and 12 months. Income is payments by payment date; expenses are company plus order expenses.
     - "Orders by status" shows the active total.
     - The 6 most recent orders link to their detail pages.
  4. **Card states.** Every card shows a skeleton while loading, an empty state when there's no data and an error state with retry.
  5. **Money on hand.** Each staff member sees their own server-computed money on hand (payments they received + transfers in − transfers out − expenses they paid) and its ledger, plus a dashboard card. An Admin sees only their own figures and transfers and gets 403 for anyone else's. A Manager sees every staff member's balance and all transfers.
  6. **Coworker transfers.** A staff member can transfer part of their money on hand to another active staff member: above zero, not to themselves, not future-dated in Manila time and, by default, never more than they hold, even under two concurrent attempts. A double-click records one transfer. Transfers can't be edited. Only a Manager can delete one (an Admin gets 403), and every delete lands in the audit log with the full record. Every new endpoint has authorization-matrix rows for anonymous, Admin and Manager.

**Owner decisions to close at discuss step:**
- **C-40** metric definitions:
  - "due this week" boundaries
  - "same day last month" on month-end days
  - whether cancelled orders appear in "Orders by status"
  - whether receivables include overdue orders
- **C-18** confirm the dashboard scope
- **OD-16** staff balance rules: transfers above the sender's balance (default: refuse); whether paying an expense may take the payer's balance below zero (default: allow it, because refusing would leave a real expense unrecorded); a payment correction or order deletion that pushes a balance below zero; whether refunds paid from a staff member's cash count (default: no). Expenses a staff member paid always count (owner ruling, 2026-10-07). Also: how money still held by a deactivated or deleted staff member is handed over (otherwise the sender is always the signed-in user)
- **OD-17** transfer edits (default: none; delete and re-create)
- **OD-18** soft vs hard delete for transfers (recommended: soft)
- **OD-19** apply the 2026-10-07 ruling: only Managers delete transfers, an Admin sees only their own money and transfers, and a Manager sees everyone's
- **OD-14**

**Research flag:** Standard patterns, once the C-40 definitions are settled.

**Plans**: 21/21 plans complete in 11 waves (planned 2026-11-05; each plan leads with an end-to-end tracer task; TDD; the plans that change the API contract, 10-05, 10-06, 10-08, 10-10, 10-12, 10-14, 10-16 and 10-18, each sit in their own wave)

**Wave 1**
- [x] 10-01-PLAN.md — Ledger union query proven on SQL Server, the Wave 0 spike (MONEY-02; RESEARCH A1, A2)
- [x] 10-02-PLAN.md — Business week, same-day comparison, greeting part and overdue statuses as pure rules (DASH-01, DASH-02, DASH-04; D-01, D-05, D-55)
- [x] 10-03-PLAN.md — Transfer rules, money on hand and the money audit codes in the Domain (MONEY-01, MONEY-04, MONEY-05, MONEY-07; D-14, D-17 to D-24, D-49, D-56)
- [x] 10-04-PLAN.md — Chart profit line, negative months and true-pixel width (DASH-03; D-36, D-50, D-51)

**Wave 2**
- [x] 10-05-PLAN.md — Dashboard summary API: greeting, KPIs, statuses, recent orders (DASH-01, DASH-02, DASH-04, DASH-05; D-01 to D-08, D-11 to D-13, D-38, D-54, D-55)

**Wave 3**
- [x] 10-06-PLAN.md — Dashboard chart API for 6 or 12 months (DASH-03; D-04, D-09 to D-11, D-36)
- [x] 10-07-PLAN.md — Sign-in lands on the dashboard greeting; the dev /admin preview is removed (DASH-01, DASH-06)

**Wave 4**
- [x] 10-08-PLAN.md — Money on hand API and the MoneyTransfers table, the phase's one migration (MONEY-01, MONEY-02, MONEY-08; D-15, D-16, D-23)
- [x] 10-09-PLAN.md — KPI cards, Orders by status and Recent orders (DASH-02, DASH-04, DASH-05, DASH-06; D-01 to D-08, D-37, D-38)

**Wave 5**
- [x] 10-10-PLAN.md — Transfer create under the staff-money lock (MONEY-04, MONEY-05, MONEY-08; D-14, D-19, D-20, D-49, D-53, D-56)
- [x] 10-11-PLAN.md — Chart card with the range in the URL; the dashboard refreshes after writes (DASH-03, DASH-06; D-13, D-36, D-50)

**Wave 6**
- [x] 10-12-PLAN.md — Manager hand-over and the recipients list (MONEY-04, MONEY-05, MONEY-06, MONEY-08; D-17, D-18, D-52, D-56)
- [x] 10-13-PLAN.md — Money strip, My Money page and the sidebar item (MONEY-02; D-21, D-39, D-40, D-46)

**Wave 7**
- [x] 10-14-PLAN.md — Own ledger API with the running balance (MONEY-02, MONEY-08; D-30, D-31, D-41)
- [x] 10-15-PLAN.md — Transfer window from the strip and My Money (MONEY-04, MONEY-05; D-13, D-14, D-20, D-47)

**Wave 8**
- [x] 10-16-PLAN.md — Manager money views and the transfer list API (MONEY-03, MONEY-08; D-31, D-42 to D-44, D-48)
- [x] 10-17-PLAN.md — Ledger table on My Money (MONEY-02; D-30, D-31, D-41)

**Wave 9**
- [x] 10-18-PLAN.md — Transfer delete, permanent remove and no edit route (MONEY-06, MONEY-07, MONEY-08; D-22 to D-28, D-33 to D-35, D-52)
- [x] 10-19-PLAN.md — All Staff tab, one person's money page and the hand-over window (MONEY-03, MONEY-04; D-17, D-42 to D-45, D-49)

**Wave 10**
- [x] 10-20-PLAN.md — Transfers tab, delete and remove dialogs, audit labels (MONEY-03, MONEY-06, MONEY-07; D-24 to D-33, D-48)

**Wave 11**
- [x] 10-21-PLAN.md — Showcase demos and the accessibility, layout and CSP sweep (DASH-06, MONEY-02)

**UI hint**: yes

### Phase 11: Public Site & Content Management

**Goal**: Visitors arriving on a phone from Facebook can browse Home, Products, Gallery and Contact, with real business info and prices from the database, and their link previews look right. Managers keep all that content current without a developer.
**Mode:** mvp
**Depends on**: Phase 4 (Manager policy), Phase 9 (the image upload pipeline, reused for gallery photos)
**Requirements**: PUB-01, PUB-02, PUB-03, PUB-04, PUB-05, PUB-06, GAL-01, GAL-02, GAL-03, CONT-01, CONT-02, CONT-03, CONT-04, CONT-05
**Success Criteria** (what must be TRUE):
  1. **Public pages.** Visitors can browse Home, Products, Gallery and Contact, built to UI-SPEC §7, from 320 to 1920 px. Prices, product lines, address, phone numbers, hours and the Messenger link come from the database. Unknown paths show the 404 page with a real 404 status.
  2. **Link previews and SEO.** Sharing any public URL on Facebook shows that page's own title, description and image, because the OG tags and `LocalBusiness` JSON-LD are in the server-sent HTML. `robots.txt` and `sitemap.xml` are served, and admin routes are `noindex`.
  3. **Contact.** The Contact page shows "Open now" or "Closed now", computed from business hours and closure dates in Manila. It has Messenger (`m.me`) and phone (`tel:`) CTAs, including the sticky bar shown only on phones.
  4. **Gallery.** Visitors can filter the masonry gallery by category pills with correct counts. They can open an item in a lightbox with:
     - its position
     - prev/next that wraps
     - Esc, ← and →
     - swipe, plus visible buttons, on phones
  5. **Content management.** A Manager can edit:
     - site settings
     - product lines and prices
     - testimonials and the "Recent work" strip
     - holiday and closure dates
     - gallery items: upload, publish/unpublish, reorder

     Each change appears publicly at once, because the cache is invalidated (`ETag`/`Cache-Control`).
**Owner decisions to close at discuss step:**
- **Closed 2026-11-11 (owner):** C-21, C-12, C-36 (scope) and the LCP follow-up are ruled in `.planning/phases/11-public-site-content-management/11-CONTEXT.md` (Phase 11 D-01 to D-29). C-35, C-17 and OD-14 carry forward unchanged.
- **C-21** content model: fixed product lines with rich copy vs a database price list (a hybrid `ProductLine` is recommended)
- **C-12** Gallery scope. Owner input from 09 CONTEXT Deferred (2026-10-31): order photos show on the public site by default, and a Manager can hide any order. Settle customer consent (Data Privacy Act, LEGAL-01) when discussing.
- **C-36** scope check only: does the quote/inquiry feature ship this milestone? The answer decides the Contact layout; the details close in Phase 13.
- **C-35** apply the Phase 2 ruling on lightbox controls on phones
- **C-17** spec-gap screens: site content and price-list management
- **OD-14**
- **Carry-over from Phase 3 (WINDOWS.md entry 1):** public LCP is about 2.1 to 2.2 s against the 2.0 s limit and is report-only in CI. Revisit fonts here (options in `.planning/phases/03-ci-cd-staging-deploy/deferred-items.md`), Ruled 2026-11-11 (owner, 11 D-28, D-29): fixes that keep the look first, and LCP **stays report-only** in CI (supersedes emptying `REPORT_ONLY_METRICS`).
- **Carry-over from Phase 10 (D-119, owner 2026-11-11):** PR 24 is merged (25bd3431). Detail for each item is in `.planning/phases/999.6-owner-items-parked-during-phase-10-execution/DECISIONS.md`.
  - **Live deploy (P10-BL-24):** done 2026-11-11. 25bd3431 is live (release `deploy-20261111122749-25bd343`).
  - **Order-number deadlock answers 500 (P10-BL-22):** fix it the way the staff-money lock was fixed, test first.
  - **Owner review (P10-BL-23):** the expense list deferred-join query, and the create-user roster lock with its 409 "busy" answer.
  - **Owner review (P10-BL-20 item 3):** the choices quick 261109-vj6 made inside D-111.
  - **UAT tests 18 and 19:** met by the green full CI run on 89d723cd; mark them passed with `/gsd-verify-work 10`.
  - **Dependabot alert 6 (minimatch, GHSA-g3hv-75wg-m249):** dev-only and pulled in by another package, fixed in 11.0.1. A package change needs the usual owner approval.

**Owner prerequisites:** Real business content: prices, hours, address, phone numbers, Messenger URL and gallery photos. The phase doesn't need it, since the seed holds placeholders, but it must be entered through the management screens before cutover.

**Research flag:** Needs research:
- how Facebook's link scraper behaves without JS (LOW–MEDIUM confidence)
- server-shaped `index.html` with HybridCache
- fitting the Contact page within the 150 KB budget

**Plans**: 39/39 plans complete: 38 in 16 waves, plus gap-closure plan 11-39 (UAT G-11-19, planned 2026-11-14) (planned 2026-11-11; each plan leads with an end-to-end tracer task; TDD; the server plans that rewrite the authorization matrix and the API contract, 11-02, 11-07, 11-09, 11-11, 11-13, 11-15, 11-17, 11-19, 11-21, 11-23, 11-26, 11-28, 11-30 and 11-33, each sit in their own wave; D-45 is the first task of 11-01)

**Wave 1**
- [x] 11-01-PLAN.md — The audit gate keeps passing (D-45, first) and an order-number deadlock answers 409 (P10-BL-22) (OPS-03, ORD-14, SEC-07)
- [x] 11-02-PLAN.md — Server-shaped shell: per-page head, real 404, admin noindex, robots.txt, sitemap.xml (PUB-04, PUB-01)
- [x] 11-03-PLAN.md — Open or closed status as one pure rule in Manila time (PUB-05, CONT-04)
- [x] 11-04-PLAN.md — Philippine phone numbers: tel: and display forms (PUB-06, CONT-01)
- [x] 11-05-PLAN.md — Weekly hours text for footer, Contact and admin preview (PUB-05, CONT-04)

**Wave 2**
- [x] 11-06-PLAN.md — Owner reviews P10-BL-23 and P10-BL-20 item 3; UAT 18 and 19 reminder (carry-over)
- [x] 11-07-PLAN.md — Site contact details from the database, cached public read, JSON-LD and boot data (PUB-02, PUB-03, PUB-04, CONT-01, CONT-05)
- [x] 11-08-PLAN.md — Public layout, the four page heads, the 404 page and per-page budgets (PUB-01)

**Wave 3**
- [x] 11-09-PLAN.md — Manager Business Info write with every rule, audit and 409 (CONT-01, PUB-02, PUB-03)
- [x] 11-10-PLAN.md — Public data store, data-driven footer and the Contact page base with tap-to-load map (PUB-02, PUB-06, PUB-01)

**Wave 4**
- [x] 11-11-PLAN.md — Opening hours and the open-status API (PUB-05, CONT-01, PUB-04)
- [x] 11-12-PLAN.md — Site Content area and the Business Info tab (CONT-01, PUB-03)

**Wave 5**
- [x] 11-13-PLAN.md — Shop closures under the site-content lock (CONT-04, PUB-05, PUB-04)

**Wave 6**
- [x] 11-14-PLAN.md — Contact hours card and open status (PUB-05, CONT-04, PUB-02)
- [x] 11-15-PLAN.md — Product lines table, six seeded lines and the public read (PUB-02, CONT-02)
- [x] 11-16-PLAN.md — Hours & Closures tab (CONT-04, CONT-01, PUB-05)

**Wave 7**
- [x] 11-17-PLAN.md — Product lines admin API: edit, move, hide, show, delete when unused, type links (CONT-02, PUB-03)
- [x] 11-18-PLAN.md — Products page (PUB-01, PUB-02, CONT-02)

**Wave 8**
- [x] 11-19-PLAN.md — Line photos, new Cloudinary sizes, content folder sweep, Products og:image (CONT-02, PUB-04, PUB-02)
- [x] 11-20-PLAN.md — Products tab and the product line editor (CONT-02, PUB-03)

**Wave 9**
- [x] 11-21-PLAN.md — Testimonials and the public Home read (CONT-03, PUB-02, PUB-03)
- [x] 11-22-PLAN.md — PhotoSlot and the editor's Photos card (CONT-02, GAL-03)

**Wave 10**
- [x] 11-23-PLAN.md — Order public settings: customer OK, show on the website, gallery entries (GAL-03, CONT-03, PUB-03) (restore ruling parked as P11-BL-29)
- [x] 11-24-PLAN.md — Testimonials tab (CONT-03, PUB-03)
- [x] 11-25-PLAN.md — Home page (PUB-01, PUB-02, CONT-03)

**Wave 11**
- [x] 11-26-PLAN.md — Public gallery read, Recent work, hero tag, privacy backstop (GAL-01, CONT-03, PUB-02, PUB-04)
- [x] 11-27-PLAN.md — Public website card and window on the order page (GAL-03, CONT-03)

**Wave 12**
- [x] 11-28-PLAN.md — Gallery admin API: uploads, edit, hide, show, delete, moves (GAL-03, CONT-03, PUB-03)
- [x] 11-29-PLAN.md — Gallery page with category pills and masonry; Home Recent work (GAL-01, CONT-03, PUB-01)

**Wave 13**
- [x] 11-30-PLAN.md — Default share picture and og:image on every page (PUB-04, CONT-01)
- [x] 11-31-PLAN.md — Gallery lightbox (GAL-02)
- [x] 11-32-PLAN.md — Gallery tab (GAL-03, CONT-03)

**Wave 14**
- [x] 11-33-PLAN.md — Order create and edit carry the public website block (GAL-03)
- [x] 11-34-PLAN.md — Link preview picture card in Business Info (PUB-04, CONT-01)

**Wave 15**
- [x] 11-35-PLAN.md — Public website card on the New Order and Edit Order forms (GAL-03)
- [x] 11-36-PLAN.md — LCP: Brotli, unused fonts dropped, measured; LCP stays report-only (D-28, D-29, D-46) (PERF-02, PUB-01)

**Wave 16**
- [x] 11-37-PLAN.md — Link-preview, layout, accessibility, CSP and focus sweeps; showcase; audit labels (PUB-01, PUB-04, CONT-05, GAL-02)
- [x] 11-38-PLAN.md — Go-live checklist (D-44), dev seed demo content, deploy-gap ruling (PUB-02, CONT-01, CONT-02)

**Gap closure** *(UAT G-11-19, planned 2026-11-14; run with `/gsd-execute-phase 11 --gaps-only`)*
- [x] 11-39-PLAN.md — Every photo the browser can open is redrawn before upload, also when it needs no shrink, so its location never leaves the phone; only a HEIC the browser cannot open goes as it is (D-P11-BL-65) (GAL-03, CONT-02, PUB-04)

**UI hint**: yes

### Phase 12: Consent, Analytics & Legal

**Goal**: Visitors get a fair cookie choice and can wipe their data. Managers see visitor metrics that respect privacy. Visitors can read versioned legal pages marked DRAFT.
**Amended by Phase 12.1 (D-53 to D-73, owner, 2026-11-18):** Phase 12 and Phase 12.1 ship together and Phase 12 is never deployed alone (D-62). The shipped result is a daily page tally only, no cookie banner, no Cookie Settings link and no Clear button (success criteria 1 to 3 below are superseded or reduced), a smaller Visitor Stats page with a `Date,Page,Page views` CSV (criterion 4 reduced), and three legal pages with the Cookie Policy folded into the Privacy Policy (criterion 5 reduced). The criteria below keep their original Phase 12 wording for history; REQUIREMENTS.md and the Phase 12.1 section hold the current meaning. D-73 owner approval: closed (D-135, 2026-11-21). MVP mark removed (D-137, owner, 2026-11-21): Phase 12 closes on Phase 12.1's UAT, verification and security review.
**Depends on**: Phase 11 (public pages), Phase 9 (maintenance jobs for aggregation and purge)
**Requirements**: ANL-01, ANL-02, ANL-03, ANL-04, ANL-05, ANL-06, ANL-07, ANL-08, ANL-09, LEGAL-01, LEGAL-02, LEGAL-03, LEGAL-04, LEGAL-05
**Carried over from Phase 11 (D-133):** add the first public Gallery photo on the live site and check that it loads (the gallery part of UAT 11-21). **Moved to Phase 13 (D-49, owner, 2026-11-18).**
**Success Criteria** (what must be TRUE):
  1. **Consent banner:**
     - On a first visit, visitors see Accept all and Reject all with equal prominence, plus Customize. Nothing non-essential is set before they choose.
     - GPC counts as "reject analytics".
     - The footer "Cookie settings" link reopens the preferences.
     - Consent is asked again after a cookie-policy version change or after 12 months, and every decision is logged.
  2. **Clear my data.** "Clear my cookies & data":
     - expires non-essential cookies (server-side for HttpOnly ones)
     - clears local and session storage
     - deletes the server-side analytics tied to that visitor
  3. **Analytics capture:**
     - With consent, visits record a random visitor id, sessions, page views, referrer host, device/browser/OS family and Core Web Vitals. IPs are never stored in clear.
     - Without consent, only anonymous path-and-day counts are recorded.
     - Raw events are aggregated and purged after the ruled retention.
  4. **Metrics dashboard.** A Manager can view metrics for a chosen date range and export them as CSV: unique visitors, sessions, page views, top pages and referrers, device/browser split, a trend chart and Core Web Vitals.
  5. **Legal pages.** Visitors can read the Privacy Policy, the Cookie Policy (linked from the banner), the Terms of Use and the Accessibility Statement. All are linked in the footer, versioned with "last updated" dates and marked DRAFT until the owner approves the text.

**Owner decisions to close at discuss step:**
- **OD-10** retention: analytics 13 months. Ask the full set now: orders and financial records, audit log, inquiries.
- **OD-11** jurisdiction (likely the Data Privacy Act of 2012, RA 10173) and who reviews the legal text
- **C-17** spec-gap screens: cookie banner and preferences, metrics dashboard, legal pages, accessibility statement
- **OD-14**

**Owner prerequisites:**
- The business's legal name and address, for the controller section.
- The legal reviewer named under OD-11.

**Research flag:** Standard patterns. The PRD and NPC guidance are already detailed.

**Plans**: 32/32 plans complete
- [x] 12-32-PLAN.md
- [x] 12-01-PLAN.md
- [x] 12-02-PLAN.md
- [x] 12-03-PLAN.md
- [x] 12-04-PLAN.md
- [x] 12-05-PLAN.md
- [x] 12-06-PLAN.md
- [x] 12-07-PLAN.md
- [x] 12-08-PLAN.md
- [x] 12-09-PLAN.md
- [x] 12-10-PLAN.md
- [x] 12-11-PLAN.md
- [x] 12-12-PLAN.md
- [x] 12-13-PLAN.md
- [x] 12-14-PLAN.md
- [x] 12-15-PLAN.md
- [x] 12-16-PLAN.md
- [x] 12-17-PLAN.md
- [x] 12-18-PLAN.md
- [x] 12-19-PLAN.md
- [x] 12-20-PLAN.md
- [x] 12-21-PLAN.md
- [x] 12-22-PLAN.md
- [x] 12-23-PLAN.md
- [x] 12-24-PLAN.md
- [x] 12-25-PLAN.md
- [x] 12-26-PLAN.md
- [x] 12-27-PLAN.md
- [x] 12-28-PLAN.md
- [x] 12-29-PLAN.md
- [x] 12-30-PLAN.md
- [x] 12-31-PLAN.md
**UI hint**: yes

### Phase 12.1: Analytics simplification: daily page tally only, no cookie banner (D-53 to D-58) (INSERTED)

**Goal:** The public site writes only the anonymous daily page tally (D-53), sets no optional cookies, and shows no cookie banner: the Contact map loads only after a tap, and the tap is saved in this browser so the map loads by itself next time (D-54; D-65 amends D-55). Visitor Stats shows total page views, the most viewed pages and a per day or month chart, with CSV export (D-57). The unused visit tables stay until a separate drop approval (D-56). The owner approves the new Privacy Policy wording, with the Cookie Policy folded in (D-72).
**Requirements**: none new; reduces ANL-01 to ANL-09, LEGAL-01, LEGAL-02, LEGAL-05 (see REQUIREMENTS.md)
**Ships with Phase 12:** Phase 12 is never deployed alone (D-62).
**D-73 owner approval: closed (D-135, owner, 2026-11-21).** The owner approved the Privacy Policy as written; it is version 1.0, last updated 2026-11-21, with no DRAFT notice (plan 12.1-16 Task 2).
**Depends on:** Phase 12
**Plans:** 17/17 plans complete

Plans:
**Wave 1**
- [x] 12.1-01-PLAN.md: every public page view is sent with only its path; speed reader and web-vitals removed (wave 1)
- [x] 12.1-02-PLAN.md: site-wide ceiling on the page view route, RateLimits:AnalyticsCeiling (D-74, D-51) (wave 1)
- [x] 12.1-03-PLAN.md: monthly cleanup without roll-up, raw rows purged by date, "Old daily page counts removed" (wave 1)
- [x] 12.1-04-PLAN.md: the Show Map tap is saved in this browser (D-65, D-66) (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 12.1-05-PLAN.md: no cookie bar, Cookie Settings or Clear; dev previews and showcase demos removed; e2e fixture plants no cookie; @no-cookies spec (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 12.1-06-PLAN.md: every client consent module and test fixture removed; web gates and public budget pass (wave 3)
- [x] 12.1-07-PLAN.md: old consent and visitor id cookies expired when a browser sends them (D-63) (wave 3)
- [x] 12.1-08-PLAN.md: Visitor Stats page: one Page views figure, bars-only chart, plain-words copy; speed and device cards and circle-x removed (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 12.1-09-PLAN.md: consent, clear and speed routes answer 404; the Application code only they used is removed (wave 4)
- [x] 12.1-10-PLAN.md: Privacy Policy rewritten with cookies and saved settings, DRAFT again at 1.0 (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 12.1-11-PLAN.md: page view only adds to the daily count; visit stores, visitor key and Domain helpers removed (wave 5)
- [x] 12.1-12-PLAN.md: only the page view limit and the ceiling remain for analytics; hosts cleaned; gpc.json cites D-60 (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 12.1-13-PLAN.md: /cookies removed, three footer legal links, cookie inventory checks the Privacy Policy (wave 6)
- [x] 12.1-14-PLAN.md: Visitor Stats answer: total page views, top 5 pages with shares, per day or month trend from the daily counts; Testing seed and e2e (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 12.1-15-PLAN.md: CSV "Date,Page,Page views" with page names from a shared fixture (D-69, D-75) (wave 7)
- [x] 12.1-16-PLAN.md: owner approves the new Privacy Policy wording (D-73 checkpoint, not autonomous) (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 12.1-17-PLAN.md: requirements, roadmap, PRD and docs describe the built site; a parked D-73 review stays an open owner item (wave 8)

### Phase 13: Quote Inquiries

**Goal**: Visitors can ask for a quote from the Contact page, and staff never lose a lead. Every inquiry is stored, announced, worked in an inbox and can be turned into an order.
**Mode:** mvp
**Depends on**: Phase 12 (Privacy Policy for the collection notice), Phase 8 (order creation), Phase 9 (private storage and jobs)
**Requirements**: INQ-01, INQ-02, INQ-03, INQ-04, INQ-05, INQ-06, INQ-07, INQ-08
**Carried over from Phase 12 (D-49, first D-133):** after the deploy, the owner adds the first public Gallery photo on the live site and checks it loads on a phone from res.cloudinary.com with no CSP error in the console (old plan 12-01; the gallery part of UAT 11-21). Owner only, no code. Moved to Phase 17 by D-52 (owner, 2026-11-26).
**Success Criteria** (what must be TRUE):
  1. **Quote form.** A visitor can submit "Get a Quote" (name, team, PH mobile, email, product type, quantity range, message), with the UI-spec validation copy and success state.
     - They see a privacy notice that links to the Privacy Policy.
     - They can attach reference files within the ruled types, size and count. Files are checked by magic bytes and stored privately.
  2. **Bot protection.** A honeypot, a minimum time-to-submit and per-IP rate limits stop bots, with no CAPTCHA.
  3. **Notification.** Each inquiry is saved before staff are emailed at the ruled address. The email carries no attachments.
  4. **Inbox and conversion.** Staff can work inquiries in an admin inbox:
     - unread badge
     - detail view with attachments
     - status New → Contacted → Quoted → Converted / Closed / Spam
     - an internal note

     They can convert an inquiry into a new order prefilled with customer, team, contact and product type, and the two stay linked.
  5. **Retention.** The maintenance job purges unconverted inquiries and their attachments after the ruled retention period.

**Owner decisions to close at discuss step:**
- **C-36** the inquiry feature's shape:
  - persistence and the inbox
  - the notification address
  - visibility: Admin and Manager, or Manager only
  - retention and attachment storage
  - whether to accept PDF/AI files at all
- **C-12** the CWE-434 upload risk for PDF/AI
- **OD-10** inquiry retention, if Phase 12 didn't close it
- **C-17** the inbox spec-gap screen
- **OD-14**

If the owner rules under C-36 that inquiries are out of this milestone, this phase is deferred and INQ-01…INQ-08 move to v2.

**Owner prerequisites:** The staff address that receives inquiry notifications.

**Research flag:** Needs research only if PDF/AI attachments are accepted (CWE-434 handling). Otherwise standard patterns, with images re-encoded through Cloudinary.

**Plans:** 27/27 plans complete

Plans:
**Wave 1**
- [x] 13-01-PLAN.md: a visitor's quote text is saved as a New request through the public API, every field checked (wave 1)
- [x] 13-02-PLAN.md: the public photo picker with previews and refusals; image and phone helpers move out of admin (wave 1)
- [x] 13-03-PLAN.md: the maintenance run becomes daily (D-34); the Cloudinary usage check keeps a monthly pace (wave 1)
- [x] 13-04-PLAN.md: Privacy Policy 1.1 draft covers quote requests and the daily cleanup (D-28) (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 13-05-PLAN.md: photos are stored privately one per call; a failed photo never loses the request (D-03) (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 13-06-PLAN.md: form ticket, honeypot, per-address, site-wide and per-sender limits, no CAPTCHA (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 13-07-PLAN.md: the Manager's Quote alerts address in Business info (D-07) (wave 4)
- [x] 13-08-PLAN.md: 6-month purge of unconverted requests, quotes folder in the storage sweep (wave 4)
- [x] 13-09-PLAN.md: the Contact page form (lazy piece with its own budget, D-35) with the privacy notice (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 13-10-PLAN.md: one staff alert email per request, at most 20 an hour (D-08, D-09) (wave 5)
- [x] 13-11-PLAN.md: staff list, search and New count reads (wave 5)
- [x] 13-12-PLAN.md: photos sent with the form; rate limit, failure and missing-photo states (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 13-13-PLAN.md: the Manager's Send Test Email (D-11) (wave 6)
- [x] 13-14-PLAN.md: Get a Quote links preselect the product (D-24) (wave 6)
- [x] 13-15-PLAN.md: the Quote Requests inbox with status pills and search in the URL (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 13-16-PLAN.md: request detail, free status moves with history, Spam removes photos (wave 7)
- [x] 13-17-PLAN.md: nav item with the New count, fifth phone tab, dashboard strip (D-19, D-30) (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 13-18-PLAN.md: add-only notes and the Manager's permanent delete (D-16, D-17) (wave 8)
- [x] 13-19-PLAN.md: the request page with photos, history and the status menu (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 13-20-PLAN.md: order prefill, conversion link, one request one order, permanent order delete takes the request (wave 9)
- [x] 13-21-PLAN.md: notes and Delete Request on the request page (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 13-22-PLAN.md: Turn into Order prefills the New Order form; the order links back (wave 10)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 13-23-PLAN.md: showcase and dev page states for the owner's UI review (wave 11)
- [x] 13-24-PLAN.md: [BLOCKING] schema applied; a11y, CSP, layout and privacy sweep; full suites (wave 11)
- [x] 13-25-PLAN.md: owner approves the Privacy Policy 1.1 wording (checkpoint, not autonomous) (wave 11)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 13-26-PLAN.md: owner's live checks after the deploy: Quote alerts test email and the first Gallery photo (checkpoint, not autonomous) (wave 12)

**Gap closure** *(UAT G-13-11, review G2A-CR-01, planned 2026-11-25; run with `/gsd-execute-phase 13 --gaps-only`)*
- [x] 13-27-PLAN.md: the photo removal job accepts the own orders, content and quotes folders (one shared source in PublicIds, lookalikes still refused), so Spam, delete and purge really remove photos; runbook corrected (INQ-05, INQ-06, INQ-07; D-04, D-22, Phase 9 D-07)

**UI hint**: yes

### Phase 14: Hardening & Release Readiness

**Goal**: The complete app, still on an empty database, is proven ready for release: reviewed end to end for security, accessible under manual testing, installable for staff, and backed by runbooks.
**Mode:** mvp
**Depends on**: Phase 13 (all features built)
**Requirements**: SEC-05, A11Y-05, PERF-06, PERF-07, LEGAL-06
**Success Criteria** (what must be TRUE):
  1. **Security review:**
     - The full MITRE CWE Top 25 / ATT&CK review is recorded, with a test for each mitigation.
     - CodeQL, or the approved substitute set, is clean.
     - A ZAP baseline against staging has no high or critical findings.
     - The owner has signed the security checklist.
  2. **Manual accessibility.** Keyboard-only and screen-reader (NVDA + VoiceOver) passes are recorded for the critical flows: sign-in with 2FA, order create, payment, expense entry and consent. No WCAG 2.2 AA issue or OD-14 item remains open.
  3. **PWA.** Staff can install the admin portal as a PWA. The service worker caches only static assets and the app shell, never API or authenticated responses. A "new version available — reload" prompt appears after a deploy.
  4. **Motion.** Route changes use View Transitions where the browser supports them, and all motion stops under `prefers-reduced-motion`.
  5. **Runbooks and final audit.** Documented Manager procedures cover data subject requests (access, correction, deletion) and breach response, including the owner notification steps. They sit alongside the break-glass mail and lockout runbooks. Budgets and Lighthouse scores are re-audited on staging across every public page.

**Owner decisions to close at discuss step:**
- **OD-10** audit-log and financial-record retention, if Phase 12 didn't close it
- **OD-13** confirm OpenAPI exposure in production
- **C-32** confirm the Data Protection key-protection ruling, or record risk acceptance
- any open **OD-14** item, which must close before release
- **No staging site** (Phase 3, owner 2026-10-15): where the ZAP baseline (criterion 1, SEC-05) and the Lighthouse re-audit (criterion 5) run, since CSPS serves the live site and the Basic plan has no second site

**Owner prerequisites:** The owner reviews and signs the security checklist.

**Research flag:** Standard patterns (checklist-driven).

**Plans:** 43/43 plans complete in 13 waves (planned 2026-11-27, revised 2026-11-27; plan 14-15 was split into 14-15 and 14-30; gap plans 14-31 to 14-41 added 2026-12-01 for the builds the owner chose in the D-26 pack; gap plan 14-43 added 2026-12-05 for the two gaps in 14-VERIFICATION.md). The gap plans run in waves 7 to 9 and are in the `depends_on` of plan 14-26, which checks this first and stops, naming the build, if one is missing. Plan 14-40 waits for the first live restore drill (14-17). Waves 11 to 13 run after `/gsd-ship 14` opens the pull request; plan 14-27 stops with no SUMMARY if no pull request is open, and plans 14-28 and 14-29 stop unless the plan before them finished without a PARKED outcome.

**Verification:** the `/gsd-verify-work 14` run that gates `/gsd-ship 14` (workflow step 4) covers waves 1 to 10. Phase 14 is not marked complete, and Phase 15 does not start, until plans 14-27, 14-28 and 14-29 each have a SUMMARY with no PARKED outcome. A second `/gsd-verify-work 14` after wave 13 checks the release evidence: CodeQL and ZAP on the pull request, the gated deploy, the live audit, the screen-reader passes and the owner's signatures.

Plans:
- [x] 14-42-PLAN.md

**Wave 1**
- [x] 14-01-PLAN.md: scanner visits are not counted (D-06); the owner rules on the ZAP image (D-45)
- [x] 14-02-PLAN.md: the staff portal is installable (manifest, icons, admin head tags); the owner rules on vite-plugin-pwa (D-46)
- [x] 14-03-PLAN.md: the CodeQL alerts in our own code are fixed (X-Frame-Options, test cookie, review script)
- [x] 14-04-PLAN.md: a CI-only mailbox tool for the signed-in scan (D-36)
- [x] 14-05-PLAN.md: the CWE Top 25 (2025) and ATT&CK review with a test per mitigation (SEC-05)
- [x] 14-06-PLAN.md: page links fade between pages, never under reduced motion (PERF-07)
- [x] 14-07-PLAN.md: runbooks for data requests, breaches, broken mail, lockouts and installing the staff app (LEGAL-06)
- [x] 14-08-PLAN.md: the restore drill script and runbook (D-07, D-40)
- [x] 14-09-PLAN.md: keyboard and screen-reader scripts for the eight critical flows (A11Y-05)
- [x] 14-11-PLAN.md: the stable WebKit and iPhone e2e failures debugged (D-25)
**Wave 2**
- [x] 14-10-PLAN.md: one review pack closes every open owner item (D-26)
- [x] 14-12-PLAN.md: CI runs a passive ZAP scan of a production build, weekly and before release (D-01 to D-03)
- [x] 14-13-PLAN.md: the build makes a staff-only worker that never caches the API (D-11 to D-13, D-34, D-42)
- [x] 14-14-PLAN.md: the two audit exceptions are renewed or fixed before 2026-12-14 (D-35)
- [x] 14-15-PLAN.md: page changes started by code fade too, through one hook: sign-in, account and sign-out steps (PERF-07)
- [x] 14-16-PLAN.md: all motion stops under reduced motion, checked by a source scan (PERF-07, D-30)
- [x] 14-17-PLAN.md: the owner's real backup is restored, checked and dropped on this PC (D-07)
**Wave 3**
- [x] 14-19-PLAN.md: the CI scan also reads the staff API, signed in the real way (D-04, D-36)
- [x] 14-20-PLAN.md: the owner-started live audit: passive ZAP, Lighthouse on seven pages, exposure checks (D-05, D-44)
- [x] 14-21-PLAN.md: a deploy needs a passing ZAP scan for its commit; the certificate check keeps validation on (D-38, D-39)
- [x] 14-22-PLAN.md: the portal registers its worker and the device never keeps API or signed-in answers (D-13, D-41)
- [x] 14-30-PLAN.md: order and quote page changes fade too, and a lint rule keeps every new page change on the hook (PERF-07)
**Wave 4**
- [x] 14-18-PLAN.md: the Firefox and WebKit full-suite flakes fixed as the owner ruled (D-25)
- [x] 14-23-PLAN.md: the "A new version is available." banner (D-14, D-27)
**Wave 5**
- [x] 14-24-PLAN.md: the offline screen with Try Again (D-15, D-29, D-31, D-32)
**Wave 6**
- [x] 14-25-PLAN.md: the security checklist ready to sign; the review covers Phase 14 (D-22 to D-24)
**Wave 7** (gap plans from the D-26 pack)
- [x] 14-31-PLAN.md: a cancelled request logs as 499, the Release build is clean, the same-email race never answers 500 (R-17, R-24, R-18)
- [x] 14-32-PLAN.md: one Newtonsoft.Json version, 13.0.4, after the owner's package yes (R-27)
- [x] 14-33-PLAN.md: the phone tap zones read "Previous image" and "Next image"; a removed draft photo is announced as removed (R-34, R-12)
- [x] 14-34-PLAN.md: the look check keeps the real footer tested, verify sees new test files, the screenshot tool drops a stale section, Visitor Stats choices proven (R-02, R-25, R-30, R-07, R-08, R-09)
- [x] 14-35-PLAN.md: an `offline` Deploy action for the holding page; the staff-app kill switch ships through CI (R-45, K-01)
- [x] 14-36-PLAN.md: Lighthouse on seeded CSPS_E2E, the maintenance key limited to main, the lockout and Phase 12 spec fixes (R-06, R-31, R-46, R-04)
- [x] 14-40-PLAN.md: the restore drill names the real admin screens for its counts, after the first drill (R-49; waits for 14-17)
**Wave 8** (gap plans that need wave 7)
- [x] 14-37-PLAN.md: the stuck photo removals are counted before they go; the runbook row and the 13-27 review follow-ups (R-36, D-115)
- [x] 14-39-PLAN.md: public pages load smaller fonts, after the owner's yes on the font tool (R-33, fonts)
- [x] 14-41-PLAN.md: /products and /contact stop shifting after first paint, no package (R-33, layout shift)
**Wave 9** (after every gap plan whose files a checklist row cites)
- [x] 14-38-PLAN.md: the release checklist lists the live setup and device checks in order, and the signing waits for them (R-28)
**Wave 10**
- [x] 14-26-PLAN.md: phase gate: every build, test, budget, Lighthouse and e2e project green; the keyboard pass recorded
**Wave 11** (after the pull request is open; 14-27 stops without it; gap plan 14-43 runs before `/gsd-ship 14`)
- [x] 14-43-PLAN.md: a measured Roboto stand-in face for Android headlines, and the 14-28 record lines for D-110, D-122 and D-82 (D-122, D-152)
- [x] 14-27-PLAN.md: release evidence: CodeQL, ZAP, the gated deploy and the live audit
**Wave 12** (after the release deploy)
- [x] 14-28-PLAN.md: the owner's NVDA, VoiceOver and device checks recorded
**Wave 13**
- [x] 14-29-PLAN.md: the owner signs the security checklist and the screen-reader record

**UI hint**: yes

### Phase 15: Legacy Discovery & Mapping

**Goal**: As a shop owner, I want to approve a complete, written map of how every legacy table and field fits the new schema, so that no import code is written before the mapping is agreed.
**Goal ruling:** D-63 (owner, 2026-12-12)
**Mode:** mvp
**Depends on**: Phase 14. Per Prime Directive 11, the complete app must run on an empty database first.
**Requirements**: MIG-01, MIG-02
**Success Criteria** (what must be TRUE):
  1. **Read-only restore.** The `_local/` `.bak` is restored read-only into a disposable, `CSPS_`-prefixed local database (named per C-28), behind a prefix guard. No `BetsLLC_*` database, `CSPS_Dev` or the live system is touched, and the `.bak` never leaves `_local/`.
  2. **Schema record.** `.planning/LEGACY-SCHEMA.md` documents:
     - every table, column, type, key and relationship, with row counts
     - value shapes, without real customer data
     - data-quality anomalies, with counts
     - image storage and user accounts
  3. **Mapping.** `.planning/LEGACY-MAPPING.md` maps every legacy field to the new model, or to "not migrated — reason". It proposes any new columns or tables and revisits the rulings that real data may stress. It includes the rules that give every migrated payment a Received by (MIG-09, OD-15), and every migrated expense a Paid by and every migrated record its creator attribution (MIG-10, OD-15).
  4. **Approval gate.** The owner has approved `LEGACY-MAPPING.md`, and no ETL code was written before that approval.

**Owner decisions to close at discuss step:**
- **C-28** final name of the legacy-restore database
- the rulings real data may break: **C-1, C-2, C-14, C-15, OD-3, OD-4, OD-7**. Examples: multiple discounts, overpayments, more than 5 images, missing due dates, unknown statuses, local-time timestamps.
- **OD-15** (final) how migrated payments get a Received by and migrated company and order expenses a Paid by; whether those payments and expenses count toward money on hand; whether a legacy record that names its creator keeps that creator as a migrated user (a record with an unknown creator gets "Legacy import", owner ruling 2026-10-07); and whether staff start with opening balances at go-live

**Owner prerequisites:** Owner approval of `LEGACY-MAPPING.md`. This is a blocking checkpoint.

**Research flag:** Needs research. The legacy schema is unknown by design.

**Plans**: 19/19 plans complete in 11 waves (planned 2026-12-10, revised the same day after the plan check: smaller plans, the first real runs no longer wait for Q8 and Q9, restore checks through a script switch instead of ad hoc SQL; code plans lead with an end-to-end tracer task; TDD; owner gates in 15-02, 15-11 and 15-14)
**Wave 1**
- [x] 15-01-PLAN.md (wave 1): `schema` verb tracer: tables and row counts in a counts-only facts file; every runner never commits
- [x] 15-02-PLAN.md (wave 1): owner decides Q8 (engine read-only) and Q9 (live-copy name), recorded as rulings
- [x] 15-03-PLAN.md (wave 1): fit check numbers legacy orders `ORD-{year}-L{id}` (D-01), proven to import without moving counters

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 15-15-PLAN.md (wave 2): column metadata, the restore script's `-Status` switch, first real `schema` run takes the full inventory

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 15-05-PLAN.md (wave 3): separate read-only discovery model and model coverage check, proven on Orders

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 15-16-PLAN.md (wave 4): discovery model of all 17 tables, full fake restore, real run shows no unknown or missing column

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 15-04-PLAN.md (wave 5): restore scripts follow D-20 and D-21; the real restore is marked as D-20 rules
- [x] 15-06-PLAN.md (wave 5): keys, links, unique indexes and object names in the facts
- [x] 15-07-PLAN.md (wave 5): `review` verb tracer: live copy guard and live list facts (D-10, D-14 to D-16)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 15-08-PLAN.md (wave 6): counts-only value shapes, people-naming counts and user account counts
- [x] 15-17-PLAN.md (wave 6): people pairs by pseudonym (D-07, D-08) with owner overrides

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 15-10-PLAN.md (wave 7): anomaly counts and image storage shape (D-17)
- [x] 15-09-PLAN.md (wave 7): private unfinished-order list (D-04) and totals blocker count (D-06)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 15-12-PLAN.md (wave 8): LEGACY-SCHEMA.md from a fresh real run, with doc and coverage tests; runbook section
- [x] 15-18-PLAN.md (wave 8): private balance preview, now and after the import (D-11 to D-13)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 15-11-PLAN.md (wave 9): owner reviews the private lists from the Dec 3 live copy; copy dropped; rulings recorded
- [x] 15-13-PLAN.md (wave 9): LEGACY-MAPPING.md: every table and column mapped, order rules, coverage test

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 15-19-PLAN.md (wave 10): LEGACY-MAPPING.md: review rulings, MIG-09 and MIG-10 rules, proposals and open questions

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 15-14-PLAN.md (wave 11): owner approval gate (SC4), rulings, approved roadmap and requirement wording

### Phase 16: Legacy Data Import

**Goal**: Every legacy order, payment, discount and expense in the verified `.bak` is proven to land in the EF-migrated CSPS schema with 100% reconciliation by a timed local dress rehearsal, ready for the Phase 17 import into the database that already serves CSPS. The legacy images and users are listed and not migrated (15 D-09, D-17).
**Mode:** mvp
**Depends on**: Phase 15 (approved mapping)
**Requirements**: MIG-03, MIG-04, MIG-05, MIG-06, MIG-07, MIG-08, MIG-09, MIG-10
**Success Criteria** (what must be TRUE):
  1. **Legacy columns.** The approved legacy-only column (`CompanyExpenses.LegacyId`) exists as a nullable column, added through a normal migration. Legacy order numbers are kept in `Orders.Number` in the `L` form (15 D-01, 16 D-43), not in a separate column. The app still builds, tests and runs on an empty database.
  2. **ETL.** The `tools/Csps.LegacyMigration` ETL:
     - supports `--dry-run`
     - runs in batched transactions with clear logs
     - writes through the domain factories, giving each legacy order the number `ORD-{year}-L{id}`
     - leaves the per-year counters untouched (legacy numbers use the `L` form, 15 D-01)

     A second run changes nothing.
  3. **Images and users.** The 3 legacy images and the 5 legacy accounts are not migrated. The reconciliation report lists them (15 D-09, D-17).
  4. **Reconciliation.** The report compares the legacy source with the new database:
     - row counts per entity
     - Σ items, payments, discounts, order expenses and company expenses
     - Total/Paid/Balance per order

     It lists every transformed or rejected row with a reason, and blocks cutover unless reconciliation is 100% with zero unexplained differences.
  5. **Dress rehearsal.** A timed dress rehearsal with the verified `.bak` runs end to end into a local `CSPS_` database built from the production migration script, and passes reconciliation. The Basic plan has only the live site, so the rehearsal runs locally.
  6. **Payment receivers.** Every migrated payment has a Received by under the approved OD-15 rule. None was dropped or changed, and reconciliation covers them all.
  7. **Expense payers and record attribution.** Every migrated company and order expense has a Paid by, and every migrated record has its creator attribution ("Legacy import" when the creator is unknown), under the approved OD-15 rules. No expense or record was dropped or changed, and reconciliation covers them all.

**Owner decisions to close at discuss step:**
- Anything the approved `LEGACY-MAPPING.md` doesn't cover. New columns or tables, drops, renames and lossy type changes are one-way doors: stop and ask.
- How each class of rejected row is treated.
- Carry legacy dates into the import (D-111, P10-BL-01): each order's created time comes from the legacy order date and its status-changed time from the best legacy date (completion or last update), so the dashboard's "Completed this month" and "Recent orders" stay true after cut-over. Settled by 15 D-05.
- Ties in "Newest first" (phase 10 review IN-04): the orders list and the dashboard break a tie in created time by the order's GUID id, which SQL Server does not order by creation, so imported orders that share a created time sort in a stable but arbitrary order. Either give imported orders distinct created times (for example a per-row offset in import order) or accept that order for ties. Settled by 15 D-05 (a per-row offset in import order).
- How imported legacy orders and numbers fit with the orders staff have already recorded in CSPS (order numbers, per-year counters, duplicates): settled by 15 D-01 and D-02. The name of the local rehearsal database (`CSPS_` prefix) stays open for the Phase 16 discuss step.

**Owner prerequisites:**
- The verified legacy `.bak` kept in Phase 3. The legacy database no longer exists on the host, so it is the only source.

**Research flag:** Needs research. The import route into the live database (the host's one database has been CSPS's since Phase 3) is LOW confidence, and whether the image mapping can resume depends on how legacy images turn out to be stored.

**Plans**: 38/38 plans complete in 21 waves (planned 2026-12-12, revised the same day to keep each plan small; code plans lead with an end-to-end tracer task; TDD; no UI contract (16 D-42); owner gates in 16-12, 16-22 and 16-23)
**Wave 1**
- [x] 16-01-PLAN.md (wave 1): company expense import factory and the `LegacyId` column with its filtered unique index (MIG-03)
- [x] 16-02-PLAN.md (wave 1): audit lines keep `L` order numbers (P1) and one attribution helper shows "Legacy import" (P5)
- [x] 16-03-PLAN.md (wave 1): shared legacy library, part 1a: the project, one source guard (IN-04), source rules over both tool folders
- [x] 16-06-PLAN.md (wave 1): docs wording for phases 15 to 17 and the `CSPS_Rehearsal` name (16 D-24, D-41)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 16-04-PLAN.md (wave 2): shared legacy library, part 1b: both read-only contexts and their models behind one base (IN-04)
- [x] 16-07-PLAN.md (wave 2): the import stamp seam (P2), fail-closed, server can never activate it; SEC-08 amended (16 D-40)
- [x] 16-08-PLAN.md (wave 2): order import snapshot carries each part's legacy attribution (P3)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 16-05-PLAN.md (wave 3): shared legacy library, part 1c: test kit, shared test project, one raw-SQL refusal Theory (IN-04)
- [x] 16-10-PLAN.md (wave 3): company expense import handler in batches, and the money transfer import factory

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 16-09-PLAN.md (wave 4): shared library, part 2: approved people matcher and readers; IN-05 foreign key pairing
- [x] 16-12-PLAN.md (wave 4): focused security review of the P2 seam; owner gate before any import code runs (16 D-31)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 16-11-PLAN.md (wave 5): the pure approved mapping: values, note lines, attribution, ties and every reject class
- [x] 16-13-PLAN.md (wave 5): import tool skeleton: projects, seams, test harness, bad usage exits 64, the tool's source rules

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 16-14-PLAN.md (wave 6): import tool tracer: dry run, one order and one company expense end to end, second run changes nothing
- [x] 16-24-PLAN.md (wave 6): owner-ruled server-side fixes, part 1 (16 D-48, D-49): tighter import stamp checks and up-front id checks with a plain 400 for orders and expenses

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 16-15-PLAN.md (wave 7): every row checked before any write; totals compare; resume; second full import refused
- [x] 16-16-PLAN.md (wave 7): independent reconciler: counts, sums, per-order totals, attribution, explained classes
- [x] 16-25-PLAN.md (wave 7): owner-ruled server-side fixes, part 2 (16 D-48, D-49): the save-once rule, "Legacy import" display fixes and the seam guards

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 16-17-PLAN.md (wave 8): source guards: verified backup, read-only restore, fresh dry-run receipt (16 D-06, D-07)
- [x] 16-18-PLAN.md (wave 8): private full report and committed counts-only summary with the privacy self-check

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 16-19-PLAN.md (wave 9): target guard, encrypted live route with the hidden prompt, `reconcile` verb
- [x] 16-20-PLAN.md (wave 9): one summary audit entry per real run; audit log label "Legacy data imported" (16 D-44)
- [x] 16-26-PLAN.md (wave 9): reconciler and report fixes (16 D-57, D-65 to D-70): company expenses and note lines checked row by row, changed text blocks, guard and folder fixes, import and reconciler agree on the used order type and dropped-category statuses

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 16-27-PLAN.md (wave 10): wave 9 review fixes (16 D-71 to D-77): the audit entry saved with the last batch, a public unit-of-work step in place of the tool's internals grant, a fresh read before the first write, target guard and prompt fixes, staff names in note lines compared

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 16-21-PLAN.md (wave 11): timed rehearsal script into `CSPS_Rehearsal` from the production script, and the owner's steps
- [x] 16-28-PLAN.md (wave 11): wave 10 review fixes (16 D-83 to D-85): the read-only flag flake found and fixed (diagnostic first, then three clean full runs), a fresh read inside the first-write check, the final audit-entry check tested with the approved sentence, direct test runs covered, the 1700 receipt-test flake and the last review ids removed

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 16-29-PLAN.md (wave 12): wave 11 review fixes and the rehearsal's Manager step (16 D-89, D-91 to D-93): the first-Manager command may seed `CSPS_Rehearsal` and reads the Manager's email and names from variables set only on its own process, the rehearsal script waits for Enter after the preflight, records the commit and checks every native call, the reset checks its own server and name and has its own cancel sentence, the denied-name tests cannot reach a real database, and the steps and bootstrap runbook are corrected and cross-checked against the tool and the script

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 16-30-PLAN.md (wave 13): wave 11 review fixes (16 D-98, D-99): a stop-limit run's audit entry counts every order the run saved, a lost entry prints one sentence, the repeated read-only switch has its own fact and its repeat count in the failure line, the harness source rule and amount checks are tightened, and the last review ids are removed

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 16-31-PLAN.md (wave 14): wave 12 review fixes (16 D-102 to D-104): the reset tests aim at an address that fails the same way on the Linux CI and a source rule keeps local instance addresses out of them, the reset refuses an attached file or a failover partner, git status takes no lock, the restore reads its auto close setting first and never unlocks, nothing changes before the Enter prompt, and the runbooks and doc facts are corrected

**Wave 15** *(blocked on Wave 14 completion)*
- [x] 16-32-PLAN.md (wave 15): the legacy test projects get their own CI job beside the gate (16 D-116): the gate keeps its 120-minute limit and runs no legacy project, `gate result` needs both jobs on a full run, a push to main skips the heavy suite only when both passed on the pull request, the merge gate case is pinned, and the CI guides and their doc facts are updated

**Wave 16** *(blocked on Wave 15 completion)*
- [x] 16-33-PLAN.md (wave 16): 16-32 review fixes before the push (16 D-121): the package proof matches legacy tests to the green gate (full) by check suite, and facts forbid the legacy bypass edits and pin the gate result case block

**Wave 17** *(blocked on Wave 16 completion)*
- [x] 16-22-PLAN.md (wave 17): owner rehearsal runs (two clean plus one interrupted) and sign-off (SC5)

**Wave 18** *(blocked on Wave 17 completion)*
- [x] 16-23-PLAN.md (wave 18): owner's look-only dry run against the live database (16 D-22)

**Wave 19** *(blocked on Wave 18 completion)*
- [x] 16-34-PLAN.md (wave 19): import tool test gaps and the test kit change (16 D-108, D-130)
- [x] 16-35-PLAN.md (wave 19): script facts, Manager file checks and the guide (16 D-110, D-111)
- [x] 16-36-PLAN.md (wave 19): CI follow-ups and the audit exceptions (16 D-119, D-121, D-131)

**Wave 20** *(gap closure)*
- [x] 16-37-PLAN.md (wave 20): the reconcile compares payment notes, and the wave 19 review fixes (16 D-65)

**Wave 21** *(gap closure)*
- [x] 16-38-PLAN.md (wave 21): the reconcile compares every order row (16 D-132)

### Phase 17: Legacy Data Cutover

**Goal**: The shop's legacy data moves into the live CSPS database in one cutover with the owner present and a rollback path, and the shop runs on CSPS with its full history from then on. CSPS has served the live site since Phase 3, so no site switch remains.
**Mode:** mvp
**Depends on**: Phase 16
**Requirements**: CUT-01, CUT-02, CUT-03
**Carried over from Phase 13 (D-52; first Phase 11 D-133, then Phase 12 D-49):** at the end of this phase, the owner adds the first public Gallery photo on the live site, opens `/gallery` on a phone and checks the photo shows, loads from res.cloudinary.com, and the browser shows no CSP error (Phase 13 UAT 23). Owner only, no code. Phase 14 release-gates step 5 (c) and (d) are this same check, moved here by 14 D-168 (owner, 2026-12-09): no orders or photos are created on the live site before the legacy data is migrated. Also carried over by 14 D-169 (owner, 2026-12-09): the phone photo checks D.1 to D.3 (Phase 14 release-gates step 6) and VoiceOver flows 3 to 8 in `docs/operations/a11y-manual-passes.md`, run on the live site after the migration. Release-gates step 6 and the D-76 row of the security checklist close then. Also by 14 D-173 (owner, 2026-12-09): set the Web Deploy certificate pin `WEBDEPLOY_CERT_SHA256` and prove it with a dry run, or rule on it (14 D-39), then the owner signs the Phase 14 security checklist (`docs/operations/security-checklist.md`) once its D-39 and D-76 rows are Done.
**Carried over from Phase 16 (16 D-139):** before the real import, the reconciliation also checks that each record is credited to the right person (created, received, paid) and has the right created and updated times.
**Success Criteria** (what must be TRUE):
  1. **Production ready.** Before the window, production has:
     - a least-privilege production SQL login
     - a database backup the owner makes by hand on the host every month (17 D-05), with one restore tested on the live site (17 D-11)
     - a live TLS certificate, with HSTS enabled after verification
     - SPF/DKIM/DMARC passing on the sender domain
     - the SQL Server 2025 database created in Phase 3 (D-03), with its compatibility level still matching the pinned `SqlCompatibility.Level`
  2. **Runbook executed.** The cutover runbook is executed with the owner present. The point of no return and the rollback plan are written down beforehand. The steps:
     - A few days before the import, the new version is deployed and smoke tested (17 D-03).

     Then, on the day:
     1. maintenance notice (`app_offline.htm`)
     2. a fresh backup of the live CSPS database, kept as the rollback
     3. ETL from the verified legacy `.bak` with 100% reconciliation
     4. the owner signs off the import
     5. the site reopens
     6. the owner checks sample orders and totals
  3. **Post-go-live.** After go-live, logs, errors and the key flows (sign-in, order create, payments) are monitored for the agreed period: 2 weeks (17 D-08).

**Owner decisions to close at discuss step:** The cutover window (closed by 17 D-01), the post-go-live monitoring period (closed by 17 D-08), how long to keep the legacy backup (closed by 17 D-13), and the point of no return (closed by 17 D-10) (PRD §19.4).

**Owner prerequisites:**
- The owner is present for the whole cutover.
- Control of the production domain and DNS.
- The production SQL login, enabled in the SmarterASP.NET control panel.
- A database backup made by hand in that control panel every month (17 D-05).
- The production TLS certificate.

**Research flag:** Closed: the tool connects to the live database from the owner's PC, proven by `16-LIVE-DRY-RUN.md`.

**Plans:** 25/36 plans executed

Plans:
**Wave 1**
- [x] 17-01-PLAN.md (wave 1): the reconcile catches a wrong creator on an order, from the database to both reports (D-07)
- [x] 17-02-PLAN.md (wave 1): requirements, guides and old notes follow the owner's rulings (D-03, D-05, D-08)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 17-19-PLAN.md (wave 2): the order's times and its status history are checked, and the report says how many records were compared (D-07, D-14)
- [x] 17-04-PLAN.md (wave 2): runbook part 1: before the day, the undo by either restore route, and the rebuild (D-10, D-11, D-15, D-17, D-18)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 17-03-PLAN.md (wave 3): the same check for items, payments, discounts, expenses and company expenses (D-07)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 17-20-PLAN.md (wave 4): the new check is proven against the real import, column by column
- [x] 17-05-PLAN.md (wave 4): a live reconcile writes its own summary, and each summary says rehearsal or live

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 17-06-PLAN.md (wave 5): the private report lists the 10 sample orders (D-06)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 17-07-PLAN.md (wave 6): runbook part 2: the day, the stop table, after the day and the watch (D-01, D-02, D-12, D-16, D-19)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 17-08-PLAN.md (wave 7): code review, then the owner rehearses the new check and signs it off

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 17-09-PLAN.md (wave 8): pull request and merge on the owner's word

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 17-10-PLAN.md (wave 9): certificate fingerprint, ZAP, dry run and deploy (D-03, D-15)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 17-11-PLAN.md (wave 10): live audit and production facts (CUT-01)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 17-12-PLAN.md (wave 11): ready for the practice: which restore route the host offers, written down first (D-11, D-18)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 17-21-PLAN.md (wave 12): the undo is practised once on the live site; the import waits until it works (D-11, D-17, D-18)

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 17-25-PLAN.md (wave 13): the old money transfers go from the old data to two people's money on hand (D-36)

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 17-26-PLAN.md (wave 14): a stopped import never doubles or loses a transfer (D-36)
- [x] 17-27-PLAN.md (wave 14): four old people match by email, one stays without an account (D-33, D-35)
- [x] 17-28-PLAN.md (wave 14): the check compares every transfer, field by field (D-36)
- [x] 17-29-PLAN.md (wave 14): one command adds the three Admins to the rehearsal database only (D-35)

**Wave 15** *(blocked on Wave 14 completion)*
- [x] 17-30-PLAN.md (wave 15): each person's money on hand is compared and shown (D-33, D-36)
- [x] 17-31-PLAN.md (wave 15): the rehearsal script and guide know the three Admins and the transfers (D-35, D-36)

**Wave 16** *(blocked on Wave 15 completion)*
- [x] 17-32-PLAN.md (wave 16): the whole run is proven with four matched people and transfers
- [x] 17-33-PLAN.md (wave 16): the runbook makes the accounts first, expects the transfers and holds the three lessons (D-33, D-35, D-36)

**Wave 17** *(blocked on Wave 16 completion)*
- [x] 17-34-PLAN.md (wave 17): code review, every finding settled, all tests green on one named commit

**Wave 18** *(blocked on Wave 17 completion)*
- [ ] 17-35-PLAN.md (wave 18): the owner rehearses, sees each person's money on hand and signs (D-34)

**Wave 19** *(blocked on Wave 18 completion)*
- [ ] 17-36-PLAN.md (wave 19): pull request and merge on the owner's word; no new deploy

**Wave 20** *(blocked on Wave 19 completion)*
- [ ] 17-13-PLAN.md (wave 20): the day starts: the signed tool and the live version are checked, the three accounts, page up, fresh backup (D-01, D-02, D-03, D-07, D-33, D-35)

**Wave 21** *(blocked on Wave 20 completion)*
- [ ] 17-22-PLAN.md (wave 21): import, reconcile, the owner's sign-off (D-12, D-16, D-19)

**Wave 22** *(blocked on Wave 21 completion)*
- [ ] 17-14-PLAN.md (wave 22): the site opens, 10 sample orders, the point of no return (D-06, D-10)

**Wave 23** *(blocked on Wave 22 completion)*
- [ ] 17-23-PLAN.md (wave 23): the undo on the day, only if it is needed (D-10, D-12, D-18)

**Wave 24** *(blocked on Wave 23 completion)*
- [ ] 17-15-PLAN.md (wave 24): backup and drill after the import, the staff start to work, the old backup kept 1 year (D-04, D-13)

**Wave 25** *(blocked on Wave 24 completion)*
- [ ] 17-16-PLAN.md (wave 25): Gallery photo, phone photo checks and VoiceOver flows 3 to 8 (carried over)

**Wave 26** *(blocked on Wave 25 completion)*
- [ ] 17-17-PLAN.md (wave 26): the records of the cutover merge, with any failed check shown as open (D-20)

**Wave 27** *(blocked on Wave 26 completion)*
- [ ] 17-18-PLAN.md (wave 27): the two-week watch closes on time (D-08, D-09, D-20)

**Wave 28** *(blocked on Wave 27 completion)*
- [ ] 17-24-PLAN.md (wave 28): the owner signs the security checklist, and the signature merges (D-20)

## Decision Calendar

Owner decisions are [OWNER DECISION] items. Each one is asked at the listed point and recorded in PROJECT.md Key Decisions. None is assumed. OD-14 (UI-spec vs WCAG conflicts) is re-checked at every phase with a UI hint.

| When to ask | Decisions | What they gate |
|---|---|---|
| **Before Phase 1** | C-45 prerequisites (SmarterASP.NET access, sender domain), OD-1, OD-2, OD-12, OD-13, C-20, C-28 (CLAUDE.md wording), C-29, C-30, C-31, C-32, S-3, S-4, S-5, S-10, S-11 | Hosting record, SiteSettings defaults, business calendar, test-DB setup, license gate, compatibility-level pin |
| **Phase 2 discuss** | OD-14, C-10 (with S-12), C-11, C-22, C-25, C-34, C-35, S-1, S-2, S-6, S-7, S-8 | Design-system import/reconcile, golden-vector expectations, lint and a11y gates |
| **Before Phase 3** | C-27 / S-9, C-45 (owner creates the GitHub repo; Web Deploy credentials; secrets) | CI security set, the process merge gate, the deploy to the live site |
| **Before Phase 4 starts** (one security batch) | OD-12, C-4, C-5, C-6, C-7, C-8, C-9, C-19, C-23, C-33 | Sign-in, 2FA, reset, onboarding and email change. Email is a hard sign-in dependency, so send this batch early |
| **Phase 5 discuss** | C-41 (+ C-4 and C-9 if still open) | User delete semantics, onboarding, email change |
| **Phase 6 discuss** | OD-5 (expenses), OD-8, C-43, OD-21 | Expense schema and categories, expense payer |
| **Before Phase 7's first test** (Orders batch) | OD-3, OD-4, OD-5 (orders), OD-6, OD-7, C-1, C-3, C-13, C-14, C-15/C-24, C-37, C-38, C-39, C-42, C-43, C-44, OD-15 (shape only) | The order aggregate, numbering, invariants and schema (Core Value) |
| **Phase 8 discuss** | C-13 (labels), C-18, OD-20 | Order screens, payment receiver label |
| **Phase 9 discuss** | OD-9 / C-26, C-2, C-16 (+ Cloudinary account) | Image delivery, per-order limit, accessible reorder |
| **Phase 10 discuss** | C-40, C-18, OD-16, OD-17, OD-18 | Dashboard metric definitions, staff money rules |
| **Phase 11 discuss** | C-21, C-12, C-36 (scope only), C-17 | Content model, Contact layout, whether Phase 13 runs |
| **Phase 12 discuss** | OD-10 (full retention set), OD-11 | Retention jobs, legal text |
| **Phase 13 discuss** | C-36 (details), OD-10 (inquiry retention) | Inquiry storage, inbox, attachment types |
| **Phase 14 discuss** | OD-10 (audit and financial records), OD-13 (confirm), C-32 (confirm), every open OD-14 item | Release readiness |
| **Phase 15** | C-28 (final), OD-15 (final), re-check C-1, C-2, C-14, C-15, OD-3, OD-4, OD-7 against real data; **LEGACY-MAPPING.md approval** | All ETL code |
| **Phase 17** | Cutover window, monitoring period, legacy-backup retention, point of no return | Go-live |

## Coverage

All 180 v1 requirements are mapped, each to exactly one phase. There are no orphans and no duplicates.

| Phase | Requirements | Count |
|---|---|---|
| 1 | FND-01…FND-13, QUAL-01, QUAL-03, QUAL-06, SEC-01, SEC-02, SEC-04 | 19 |
| 2 | WEB-01…WEB-10, ORD-09, QUAL-02, QUAL-04, A11Y-01, A11Y-02, A11Y-04, PERF-01, PERF-02, PERF-03, PERF-05 | 20 |
| 3 | OPS-01…OPS-05 | 5 |
| 4 | AUTH-01…AUTH-13, QUAL-05, SEC-03, SEC-06, A11Y-03, AUDIT-01 | 18 |
| 5 | PROF-01…PROF-04, USER-01…USER-08, AUDIT-02, SEC-07, SEC-08 | 15 |
| 6 | CEXP-01…CEXP-05, PERF-04 | 6 |
| 7 | ORD-03, ORD-05, ORD-08, ORD-13, ORD-14, ORD-16, ORD-17, ORD-18, ORD-20, ORD-21, ORD-22, ORD-23 | 12 |
| 8 | ORD-01, ORD-02, ORD-06, ORD-07, ORD-10, ORD-11, ORD-12, ORD-15, ORD-19 | 9 |
| 9 | ORD-04, IMG-01…IMG-05, JOB-01, JOB-02 | 8 |
| 10 | DASH-01…DASH-06, MONEY-01…MONEY-08 | 14 |
| 11 | PUB-01…PUB-06, GAL-01…GAL-03, CONT-01…CONT-05 | 14 |
| 12 | ANL-01…ANL-09, LEGAL-01…LEGAL-05 | 14 |
| 13 | INQ-01…INQ-08 | 8 |
| 14 | SEC-05, A11Y-05, PERF-06, PERF-07, LEGAL-06 | 5 |
| 15 | MIG-01, MIG-02 | 2 |
| 16 | MIG-03…MIG-10 | 8 |
| 17 | CUT-01…CUT-03 | 3 |
| **Total** | | **180** |

## Progress

**Execution Order:**
Phases execute in numeric order: 1 → 2 → 3 → … → 17. Decimal insertions (for example 7.1, if C-42 is approved) run between their neighbours. Two phases can run alongside others:
- **Phase 3** can run alongside Phase 4 if the owner prerequisites arrive late.
- **Phase 11's content model** (settings, product lines, closures) is independent of Phases 6–10 after Phase 5. Gallery uploads still need Phase 9.

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Hosting Verification & Backend Foundation | 13/13 | Complete    | 2026-10-07 |
| 2. Web Foundation & Design System | 43/43 | Complete    | 2026-10-14 |
| 3. CI/CD & Deploy | 23/23 | Complete    | 2026-10-17 |
| 4. Identity & Authentication | 35/35 | Complete    | 2026-10-17 |
| 5. Profile & User Management | 52/52 | Complete    | 2026-10-19 |
| 6. Company Expenses | 21/21 | Complete    | 2026-10-26 |
| 7. Order Domain & API | 20/20 | Complete    | 2026-10-29 |
| 8. Order Screens | 29/29 | Complete    | 2026-10-31 |
| 9. Order Images & Maintenance Jobs | 33/33 | In Progress | - |
| 10. Admin Dashboard | 21/21 | Complete    | 2026-11-13 |
| 11. Public Site & Content Management | 39/39 | Complete    | 2026-11-26 |
| 12. Consent, Analytics & Legal | 32/32 | Complete    | 2026-11-21 |
| 13. Quote Inquiries | 27/27 | Complete    | 2026-11-26 |
| 14. Hardening & Release Readiness | 43/43 | Complete    | 2026-12-09 |
| 15. Legacy Discovery & Mapping | 19/19 | Complete    | 2026-12-11 |
| 16. Legacy Data Import | 38/38 | Complete    | 2026-12-23 |
| 17. Legacy Data Cutover | 25/36 | In Progress | - |

## Backlog

### Phase 999.1: Owner decisions deferred during Phase 2 execution (BACKLOG)

**Goal:** Collect every owner decision, approval or sign-off that came up while the owner was away during Phase 2 execution, so they can be settled in one sitting. Each item, its options and its impact are listed in `.planning/phases/999.1-owner-decisions-deferred-during-phase-2-execution/DECISIONS.md`.
**Requirements:** TBD
**Plans:** 0 plans

Plans:
- [ ] TBD (promote with /gsd-review-backlog when ready)

### Phase 999.2: Follow-up — Phase 02 deferred UAT follow-up: Test 6 (BACKLOG)

**Goal:** Resolve the UAT checkpoint deferred during Phase 02 verification
**Source phase:** 02
**Deferred at:** 2026-10-08 during /gsd-verify-work 2 session completion
**Follow-ups:**
- [ ] Test 6: Check on the Phase 8 order screens and the Discount modal that server totals replace the client preview after a save (02-04 D7, D-09). (deferred 2026-10-08)

### Phase 999.3: Follow-up — Phase 02 deferred UAT follow-up: Test 8 (BACKLOG)

**Goal:** Resolve the UAT checkpoint deferred during Phase 02 verification
**Source phase:** 02
**Deferred at:** 2026-10-08 during /gsd-verify-work 2 session completion
**Follow-ups:**
- [ ] Test 8: Review the shared list-query defaults (staleTime 30 s, gcTime 5 min, refetchOnWindowFocus true, retry false) per list screen as later phases build them, and override per query where needed (02-08 D10). (deferred 2026-10-08)

### Phase 999.4: Follow-up — Phase 06 deferred UAT follow-up: Test 6 (BACKLOG)

**Goal:** Resolve the UAT checkpoint deferred during Phase 06 verification
**Source phase:** 06
**Deferred at:** 2026-10-26 during /gsd-verify-work 6 session completion
**Follow-ups:**
- [ ] Test 6: Check the live request logs after release: p95 under 300 ms for GET /api/v1/company-expenses and /kpis, following docs/operations/list-performance.md (D-28, D-58). (deferred 2026-10-26)

### Phase 999.5: Owner items parked during Phase 9 review and ship (BACKLOG)

**Goal:** Settle the owner decisions, sign-offs and manual checks parked while the owner was away during the Phase 9 second review, verify, validate, secure and PR steps (2026-11-06). Each item is in `.planning/phases/999.5-owner-items-parked-during-phase-9-review-and-ship/DECISIONS.md`.
**Requirements:** TBD
**Plans:** 0 plans

Plans:
- [ ] TBD (promote with /gsd-review-backlog when ready)

### Phase 999.6: Owner items parked during Phase 10 execution (BACKLOG)

**Goal:** Settle the owner decisions and manual checks parked while the owner was away during the Phase 10 run (2026-11-06 onward). Each item is in `.planning/phases/999.6-owner-items-parked-during-phase-10-execution/DECISIONS.md`.
**Requirements:** TBD
**Plans:** 0 plans

Plans:
- [ ] TBD (promote with /gsd-review-backlog when ready)

### Phase 999.7: Owner items parked during Phase 11 execution (BACKLOG)

**Goal:** Settle the owner decisions and manual checks parked while the owner was away during the Phase 11 run (2026-11-11 onward). Each item is in `.planning/phases/999.7-owner-items-parked-during-phase-11-execution/DECISIONS.md`.
**Requirements:** TBD
**Plans:** 0 plans

Plans:
- [ ] TBD (promote with /gsd-review-backlog when ready)

### Phase 999.8: Edge protection against DDoS and bot floods (BACKLOG)

**Goal:** Decide whether to put a free edge service (for example the Cloudflare free plan) in front of the public site, so traffic floods and known bots are stopped before they reach the SmarterASP.NET host. The app's own checks (rate limits, honeypot, minimum time, per-sender limit) cannot stop a real DDoS. Parked by the owner on 2026-11-21 during Phase 13 planning.
**Points to settle:** the domain's DNS would move, which touches the live site and the email records (SPF/DKIM/DMARC must be merged, never replaced, and the live site never disturbed); visitor traffic would pass through the provider, so the Privacy Policy needs a line; the real visitor address must still reach the app (forwarded headers) or the per-address limits break; free plan only. Turnstile (an invisible check) is a separate choice and conflicts with the "no CAPTCHA" rule (WCAG 3.3.8) unless the owner rules otherwise.
**Requirements:** TBD
**Plans:** 0 plans

Plans:
- [ ] TBD (promote with /gsd-review-backlog when ready)

### Phase 999.9: Owner items parked during Phase 13 execution (BACKLOG)

**Goal:** Settle the owner decisions, confirmations and manual checks parked while the owner was away during the Phase 13 run (2026-11-22 onward). Each item is in `.planning/phases/999.9-owner-items-parked-during-phase-13-execution/DECISIONS.md`.
**Requirements:** TBD
**Plans:** 0 plans

Plans:
- [ ] TBD (promote with /gsd-review-backlog when ready)

---
*Roadmap created: 2026-10-07*
*Last updated: 2026-11-11T06:10:00-06:00 after D-119 moved the open Phase 10 items into Phase 11. Earlier: 2026-10-17T09:30:00-05:00 after plans 03-20 to 03-22 were marked complete (CSPS live, first Manager signed in, owner acceptance 2026-10-17). Earlier: 2026-10-15T22:10:30-05:00 after plan 03-23 amended Phases 3, 16 and 17 to the Phase 3 owner decisions (no staging site; CSPS replaces the legacy site in Phase 3)*

### Phase 999.10: Owner items parked during Phase 16 execution (BACKLOG)

**Goal:** Settle the owner decisions and checks parked while the owner was away during the Phase 16 close-out (2026-12-23 onward). Each item is in `.planning/phases/999.10-owner-items-parked-during-phase-16-execution/DECISIONS.md`.
