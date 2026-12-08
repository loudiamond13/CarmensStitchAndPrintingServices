---
schema_version: 1
open_count: 6
waived_count: 1
fixed_count: 3
total_count: 10
last_updated: 2026-12-02T04:06:00.908Z
---

# Broken Windows Ledger

> Cross-phase defect register. With `workflow.windows_enforce` enabled, `/gsd-ship` blocks while `open_count > 0`.
> Waive with `gsd-tools windows waive <id> "<reason>"` (reason required).
> Mark fixed with `gsd-tools windows fixed <id>`.

| id | phase | kind | file | line | description | status | reason | recorded_at | resolved_at |
|----|-------|------|------|------|-------------|--------|--------|-------------|-------------|
| 1 | 03 | unmet-truth | web/scripts/lighthouse.mjs |  | Lighthouse LCP 2187 ms median on the public route (limit 2000 ms) after quick task 261016 moved TanStack Query out of the public entry (was 2189 ms); fonts, not JavaScript, are the main cost; see .planning/phases/03-ci-cd-staging-deploy/deferred-items.md | waived | Owner, 2026-10-16: keep the current fonts and look for now and move on; the public LCP of about 2.19 s (limit 2.0 s) is accepted until the Phase 11 public pages revisit fonts (options in 03 deferred-items.md). The limit itself is unchanged. D-29 (2026-11-11) keeps this waiver after Phase 11 (REPORT_ONLY_METRICS keeps LCP, the 2000 ms target is unchanged). Plan 11-36 measured the four public pages on 2026-11-13 (mobile profile, this machine, LCP ms): / 2348 to 2367, /products 2134 to 2530, /gallery 2298 to 2337, /contact 2119 to 2563; precompressed Brotli files are served and the useless Barlow latin-ext peso downloads are gone, but the font requests of the four pages did not change, so LCP is still over 2000 ms. Font subsetting is the next step (D-124: a follow-up /gsd-quick, with a package check and the owner's yes before any tool is added). | 2026-10-16T12:57:26.932Z | 2026-10-16T15:45:12.233Z |
| 2 | 03 | unmet-truth | .planning/HOSTING-RECORD.md |  | __Secure-csps_2fa cookie on the live HTTPS host not observed by the owner (exists only during the code step); attributes pinned by AuthRegistrationTests and SignInEndpointTests; Unverified until the owner signs off or checks it in dev tools during a code step | fixed |  | 2026-10-17T14:30:35.495Z | 2026-10-17T14:42:20.134Z |
| 3 | 05 | deviation | web/scripts/owner-review.mjs |  | Still lists /admin/profile as an unsigned dev preview; plan 05-13 made it a real guarded page. Deferred to 05-37. | fixed |  | 2026-10-18T04:59:55.135Z | 2026-10-18T21:39:08.059Z |
| 4 | 08 | stub | web/src/modules/admin/pages/OrderPage.tsx |  | Payments, Discounts and Expenses tab panels draw nothing yet; plan 08-12 fills them | fixed |  | 2026-10-30T04:23:49.842Z | 2026-10-30T05:31:15.926Z |
| 5 | 08 | unrun-verify | .planning/phases/08-order-screens/08-VALIDATION.md |  | Browser beforeunload prompt on a dirty New Order and Edit Order form is a manual check (ORD-15); owner to confirm | open |  | 2026-10-30T18:16:25.367Z |  |
| 6 | 08 | unrun-verify | .planning/phases/08-order-screens/08-UI-SPEC.md |  | Visual Review screenshot set at 390, 820 and 1440 px in Blush and Espresso (UIC-71) awaits the owner; run npm --prefix web run review | open |  | 2026-10-30T18:16:26.158Z |  |
| 7 | 08 | deviation | web/e2e/dialog-fit.spec.ts |  | Full e2e not green: dialog-fit 1274x585, dialog-scrollbars, long-text four-chip and shell 1440x900 fail at the pre-08-24 commit too (see deferred-items 08-24 item 8) | open |  | 2026-10-30T18:16:26.940Z |  |
| 8 | 09 | stub | src/Csps.Infrastructure/Images/UnconfiguredImageStorage.cs |  | Image storage answers 503 on every non-Testing host until plan 09-19 adds Cloudinary | open |  | 2026-11-03T13:11:22.204Z |  |
| 9 | 12 | unmet-truth | web/scripts/lighthouse.mjs |  | 12-24 PERF truth unmet: npm run lighthouse not green in 3 runs; /gallery performance 0.91 to 0.94 on CSPS_Dev (LCP is a real Cloudinary photo); with seeded CSPS_E2E data all four pages reach 0.95 with the consent bar. Owner choice in 12-24-SUMMARY. | open |  | 2026-11-18T03:19:08.076Z |  |
| 10 | 14 | unmet-truth | web/scripts/lighthouse.mjs |  | Local Lighthouse on seeded CSPS_E2E: /contact performance 0.93 in two runs (/ and /products 0.94 once each); gate exits 1; see 14 deferred-items.md (14-36) | open |  | 2026-12-02T04:06:00.908Z |  |

````json
[
  {
    "id": 1,
    "kind": "unmet-truth",
    "phase": "03",
    "file": "web/scripts/lighthouse.mjs",
    "line": null,
    "description": "Lighthouse LCP 2187 ms median on the public route (limit 2000 ms) after quick task 261016 moved TanStack Query out of the public entry (was 2189 ms); fonts, not JavaScript, are the main cost; see .planning/phases/03-ci-cd-staging-deploy/deferred-items.md",
    "status": "waived",
    "reason": "Owner, 2026-10-16: keep the current fonts and look for now and move on; the public LCP of about 2.19 s (limit 2.0 s) is accepted until the Phase 11 public pages revisit fonts (options in 03 deferred-items.md). The limit itself is unchanged. D-29 (2026-11-11) keeps this waiver after Phase 11 (REPORT_ONLY_METRICS keeps LCP, the 2000 ms target is unchanged). Plan 11-36 measured the four public pages on 2026-11-13 (mobile profile, this machine, LCP ms): / 2348 to 2367, /products 2134 to 2530, /gallery 2298 to 2337, /contact 2119 to 2563; precompressed Brotli files are served and the useless Barlow latin-ext peso downloads are gone, but the font requests of the four pages did not change, so LCP is still over 2000 ms. Font subsetting is the next step (D-124: a follow-up /gsd-quick, with a package check and the owner's yes before any tool is added).",
    "recorded_at": "2026-10-16T12:57:26.932Z",
    "resolved_at": "2026-10-16T15:45:12.233Z",
    "milestone": null
  },
  {
    "id": 2,
    "kind": "unmet-truth",
    "phase": "03",
    "file": ".planning/HOSTING-RECORD.md",
    "line": null,
    "description": "__Secure-csps_2fa cookie on the live HTTPS host not observed by the owner (exists only during the code step); attributes pinned by AuthRegistrationTests and SignInEndpointTests; Unverified until the owner signs off or checks it in dev tools during a code step",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-10-17T14:30:35.495Z",
    "resolved_at": "2026-10-17T14:42:20.134Z",
    "milestone": null
  },
  {
    "id": 3,
    "kind": "deviation",
    "phase": "05",
    "file": "web/scripts/owner-review.mjs",
    "line": null,
    "description": "Still lists /admin/profile as an unsigned dev preview; plan 05-13 made it a real guarded page. Deferred to 05-37.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-10-18T04:59:55.135Z",
    "resolved_at": "2026-10-18T21:39:08.059Z",
    "milestone": null
  },
  {
    "id": 4,
    "kind": "stub",
    "phase": "08",
    "file": "web/src/modules/admin/pages/OrderPage.tsx",
    "line": null,
    "description": "Payments, Discounts and Expenses tab panels draw nothing yet; plan 08-12 fills them",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-10-30T04:23:49.842Z",
    "resolved_at": "2026-10-30T05:31:15.926Z",
    "milestone": null
  },
  {
    "id": 5,
    "kind": "unrun-verify",
    "phase": "08",
    "file": ".planning/phases/08-order-screens/08-VALIDATION.md",
    "line": null,
    "description": "Browser beforeunload prompt on a dirty New Order and Edit Order form is a manual check (ORD-15); owner to confirm",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-10-30T18:16:25.367Z",
    "resolved_at": null,
    "milestone": null
  },
  {
    "id": 6,
    "kind": "unrun-verify",
    "phase": "08",
    "file": ".planning/phases/08-order-screens/08-UI-SPEC.md",
    "line": null,
    "description": "Visual Review screenshot set at 390, 820 and 1440 px in Blush and Espresso (UIC-71) awaits the owner; run npm --prefix web run review",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-10-30T18:16:26.158Z",
    "resolved_at": null,
    "milestone": null
  },
  {
    "id": 7,
    "kind": "deviation",
    "phase": "08",
    "file": "web/e2e/dialog-fit.spec.ts",
    "line": null,
    "description": "Full e2e not green: dialog-fit 1274x585, dialog-scrollbars, long-text four-chip and shell 1440x900 fail at the pre-08-24 commit too (see deferred-items 08-24 item 8)",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-10-30T18:16:26.940Z",
    "resolved_at": null,
    "milestone": null
  },
  {
    "id": 8,
    "kind": "stub",
    "phase": "09",
    "file": "src/Csps.Infrastructure/Images/UnconfiguredImageStorage.cs",
    "line": null,
    "description": "Image storage answers 503 on every non-Testing host until plan 09-19 adds Cloudinary",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-03T13:11:22.204Z",
    "resolved_at": null,
    "milestone": null
  },
  {
    "id": 9,
    "kind": "unmet-truth",
    "phase": "12",
    "file": "web/scripts/lighthouse.mjs",
    "line": null,
    "description": "12-24 PERF truth unmet: npm run lighthouse not green in 3 runs; /gallery performance 0.91 to 0.94 on CSPS_Dev (LCP is a real Cloudinary photo); with seeded CSPS_E2E data all four pages reach 0.95 with the consent bar. Owner choice in 12-24-SUMMARY.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-18T03:19:08.076Z",
    "resolved_at": null,
    "milestone": null
  },
  {
    "id": 10,
    "kind": "unmet-truth",
    "phase": "14",
    "file": "web/scripts/lighthouse.mjs",
    "line": null,
    "description": "Local Lighthouse on seeded CSPS_E2E: /contact performance 0.93 in two runs (/ and /products 0.94 once each); gate exits 1; see 14 deferred-items.md (14-36)",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-02T04:06:00.908Z",
    "resolved_at": null,
    "milestone": null
  }
]
````
## Notes

- Entry 1, 2026-10-16: in CI and in `npm --prefix web run lighthouse`, LCP is report-only (`REPORT_ONLY_METRICS` in `web/scripts/lighthouse-assert.mjs`) until Phase 11. The 2000 ms limit is unchanged and every other Lighthouse assertion still fails the build. Remove the waiver in Phase 11 (reminder in ROADMAP Phase 11, "Owner decisions to close at discuss step").
