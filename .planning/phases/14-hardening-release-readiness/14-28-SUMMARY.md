---
phase: 14-hardening-release-readiness
plan: 28
subsystem: a11y record, device checks, live setup
tags: [a11y-05, perf-06, nvda, voiceover, device-checks, d-76, d-82, d-110, d-122, d-168, d-169, d-170, d-171]
created: "2026-12-09T06:16:00-06:00"
updated: "2026-12-09T06:16:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-27 the release; 14-43 device checks D.4 and D.5 and the D-82 notes"
provides:
  - "The NVDA column: every step of flows 1 to 8 reads Pass (dev site)"
  - "VoiceOver flows 1 and 2 Pass on the live site; flows 3 to 8 Not run, moved to the end of Phase 17 (14 D-169)"
  - "Device checks D.4 and D.5 Pass; D.1 to D.3 Not run, moved to the end of Phase 17 (14 D-169)"
  - "Rulings D-168 to D-171; release-gates steps 1 to 5 Done, step 6 waits for Phase 17"
affects: [14-29, 17]
key-files:
  created:
    - .planning/phases/14-hardening-release-readiness/14-28-SUMMARY.md
  modified:
    - docs/operations/a11y-manual-passes.md
    - docs/web/release-gates.md
    - docs/operations/security-checklist.md
    - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
    - .planning/ROADMAP.md
---

# Plan 14-28 summary: screen readers, phones and the live setup

*Created: 2026-12-09T06:16:00-06:00 · Updated: 2026-12-09T06:16:00-06:00*

Every check that can run before the legacy data is migrated passed. The checks that would create data on the live site move to the end of Phase 17 (14 D-168, D-169).

## Versions (owner, 2026-12-09)

- NVDA 2026.3.2 with Google Chrome 159.0.8154.59 on Windows.
- iPhone 18 Pro / Pro Max, iOS 27.2.1.
- Samsung Galaxy S26 Ultra and Galaxy Z Fold 8, Google Chrome for Android 159.0.8154.58.

## Results

| Pass | Where | Result |
|---|---|---|
| NVDA, flows 1 to 8 | dev site, `CSPS_Dev` | 89 of 89 steps Pass. Owner: "Flow 1 all passed" and the same for flows 2 to 8 |
| VoiceOver, flows 1 and 2 | live site | 27 of 27 steps Pass. Owner: "Both passed" |
| VoiceOver, flows 3 to 8 | live site | Not run: they create a TEST order, payment, expense and quote, and the live gallery is empty. Moved to the end of Phase 17 (14 D-169) |
| D.1 to D.3, phone photo checks | live site | Not run, moved to the end of Phase 17 (14 D-169) |
| D.4, iPhone Contact message box (14 D-110) | live site | Pass |
| D.5, Android headlines (14 D-122) | live site | Pass |
| Staff app install: icon, name, top bar colour, first open asks to sign in, offline screen in airplane mode | iPhone and Android | Pass. Owner: "All passed" |

No step failed, so no outcome for a Fail was needed. Every Not run row has 14 D-169 as its reason in the Outcome column. The keyboard pass (plan 14-26) is unchanged. A row's Date is now the day of its latest run, 2026-12-09.

The TEST order, payment, expense and quote request were created and removed on the dev database only, as flows 4, 5 and 8 say.

## The two 14 D-82 decisions

Owner, 2026-12-09, after the NVDA pass:

- Step 1.5, Show password: "Keep it as built (Recommended)". Recorded as **14 D-170**.
- Step 1.9, the code screen focus: "Keep it as built (Recommended)". Recorded as **14 D-171**.

Neither needs a code change.

## Release-gates section 5

| Step | Result |
|---|---|
| 1. Maintenance key in its own environment | Done 2026-12-09. The owner waived the main-only branch rule (14 D-167) |
| 2. Count the stuck photo removals | Done 2026-12-09. The owner skipped the count; the first green run removed 1 photo |
| 3. Run now, then delete the old secret | Done 2026-12-09. Run 48292356556 passed; no repository secret existed |
| 4. Cloudinary setup | Done 2026-12-09. `--check` read `49 exist`, so nothing was created |
| 5. Phase 13 live checks | Done 2026-12-09. The Quote alerts test email arrived; the first Gallery photo check moves to Phase 17 (14 D-168) |
| 6. Phone photo checks D.1 to D.3 | Not run, moved to the end of Phase 17 (14 D-169) |

## Rulings made in this plan

- **D-168:** no orders, order photos or gallery photos are created on the live site until the legacy data is migrated. The first Gallery photo check moves to the end of Phase 17.
- **D-169:** every plan 14-28 check that would create live data (D.1 to D.3, VoiceOver flows 3 to 8) moves to the end of Phase 17.
- **D-170 and D-171:** the two 14 D-82 decisions, both kept as built.

The Phase 17 entry in ROADMAP.md lists all of the moved checks.

## What this means for plan 14-29

- The screen-reader record can be signed: every Not run has a reason.
- The security checklist cannot be signed yet. Two rows stay Pending: D-76 (live setup), which waits for step 6 in Phase 17, and D-39 (the certificate pin), parked by the owner. Plan 14-29 brings this to the owner.

## Checks

- `A11yManualRecordTests`, `ReleaseChecklistDocTests` and `SecurityChecklistDocTests` passed after every change.
- gitleaks found no leaks on any commit.
