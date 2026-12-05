---
phase: 14-hardening-release-readiness
created: 2026-12-02T09:45:00-06:00
updated: 2026-12-05T03:50:00-06:00
reviewed: 2026-12-05T03:50:00-06:00
depth: standard
scope: waves 9 and 10 (plans 14-17 fixes, 14-26, 14-38, 14-40, 14-42, the react-router and terser bumps), diff 101981a3..HEAD (code only; files changed only by the main merge d40ec3f2 skipped)
files_reviewed: 47
files_reviewed_list:
  - .github/workflows/live-audit.yml
  - tests/Csps.ArchitectureTests/A11yManualRecordTests.cs
  - tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs
  - tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs
  - tools/scripts/Restore-BackupDrill.ps1
  - web/e2e/fixture-selftest.spec.ts
  - web/e2e/fixtures.ts
  - web/e2e/keyboard-flows.spec.ts
  - web/scripts/lighthouse-assert.mjs
  - web/scripts/lighthouse-assert.test.ts
  - web/scripts/lighthouse-live.test.ts
  - web/scripts/lighthouse.mjs
  - web/src/components/actions/UiLink.tsx
  - web/src/components/actions/links.test.tsx
  - web/src/components/brand/Icon.test.tsx
  - web/src/components/brand/Icon.tsx
  - web/src/components/brand/allIcons.ts
  - web/src/components/brand/brand.test.tsx
  - web/src/components/brand/iconRegistry.test.tsx
  - web/src/components/brand/icons.ts
  - web/src/components/forms/Field.test.tsx
  - web/src/components/forms/Field.tsx
  - web/src/dev/parity-main.tsx
  - web/src/layouts/AdminLayout.test.tsx
  - web/src/modules/admin/components/QuoteNotesCard.test.tsx
  - web/src/modules/admin/components/QuoteNotesCard.tsx
  - web/src/modules/admin/components/showcase/ShowcaseDemos.tsx
  - web/src/modules/admin/devRoutes.test.ts
  - web/src/modules/admin/devRoutes.tsx
  - web/src/modules/admin/pages/ComponentShowcasePage.test.tsx
  - web/src/modules/admin/routes.tsx
  - web/src/modules/public/components/CategoryStates.tsx
  - web/src/modules/public/components/GalleryBody.tsx
  - web/src/modules/public/components/LegalFacts.tsx
  - web/src/modules/public/components/ProductStates.tsx
  - web/src/modules/public/components/ProductsError.test.tsx
  - web/src/modules/public/components/ProductsError.tsx
  - web/src/modules/public/components/QuoteFormPhotos.test.tsx
  - web/src/modules/public/components/QuotePhotoPicker.test.tsx
  - web/src/modules/public/components/QuotePhotoPicker.tsx
  - web/src/modules/public/components/QuotePhotoSlot.tsx
  - web/src/modules/public/legalCopy.ts
  - web/src/modules/public/pages/ProductsPage.tsx
  - web/src/test/setup.ts
  - web/src/test/viewTransitionSpy.tsx
  - web/src/utils/calendarDate.ts
  - web/src/utils/format.ts
findings:
  critical: 0
  warning: 3
  info: 10
  total: 13
status: issues_found
---

# Phase 14: Code Review Report (waves 9 and 10)

*Created: 2026-12-02T09:45:00-06:00 · Updated: 2026-12-05T03:50:00-06:00*

**Reviewed:** 2026-12-05T03:50:00-06:00
**Depth:** standard
**Files Reviewed:** 47 (the three files only the main merge `d40ec3f2` changed, `hygiene.yml`, `SecurityWorkflowTests.cs` and `third-party-notices.test.ts`, are skipped: they were reviewed on main)
**Status:** issues_found

## Summary

Waves 9 and 10 hold the restore drill fixes (14-17, 14-40), the Lighthouse Performance waiver (D-133), the staff icon split (14-42, D-130), the react-router 8.5.2 trim (D-127, D-129), the release checklist and a11y record doc tests (14-38), the keyboard-only pass spec (14-26), and the D-143 to D-146 follow-ups.

Nothing here is a blocker. I read only. I ran no tests, builds or dev servers. The one tool I ran was gitleaks on the new keyboard spec ("no leaks found"), to check the fake password in it. Every other claim below comes from reading the code and the git history.

What I checked and found sound:

- **Restore drill `-Drop` and `-Replace`.** The old `$drop = $connection.CreateCommand()` wrote to the `[switch]$Drop` parameter, because PowerShell names ignore case. So a `-Replace` run dropped the copy and then quit at `if ($Drop) { exit 0 }`. Renaming it to `$dropCommand` fixes that. A grep finds no other variable that differs from a parameter only in case.
- **Icon split.**
  - I listed every icon name used outside `modules/admin`, both literal names and names that come from props or copy (`copy.ts`, `Note`, `Toast`, `EmptyState`, `ProcessSteps`, `BigContactButton`, the error boundary). Every name a public page, the public shell or the boundaries can draw is in `PUBLIC_ICONS`. `EmptyValue` (the `minus` icon) is never used on a public path.
  - The admin and dev tables load through `patchRoutesOnNavigation`, so `allIcons.ts` stays out of the public entry.
  - The brand barrel exports only the `IconName` type from `icons.ts`.
  - `icons.ts` imports from `allIcons.ts` only as a type, so the two files have no import cycle when the code runs.
- **`Field` `aria-describedby`.** Before this change, `{...rest}` came after `common`, so a caller's id replaced the field's message id. Now the two ids are joined. The only `Field` caller that passes one is `QuoteNotesCard`. The `describedBy` values in `EditUserPanel`, `GalleryPhotoModal` and `QuoteAlertsCard` go to `Button`s and `fieldset`s, so nothing else changes.
- **`QuotePhotoPicker` and `QuotePhotoSlot` ids.** The ids come from `useId`, so they are unique per instance, and each one points at an element that is drawn with it.
- **`calendarDate.ts` split.** It has the same regex, the same day check and the same `en-US` UTC options as before. `format.ts` re-exports `formatCalendarDate`, and `formatBusinessDate` still uses `calendarParts` on the INSTANT captures, which has only three capture groups.
- **Lighthouse waiver.** It applies only to a score miss. A missing or null Performance score still fails. `assertReport` with no extra arguments stays strict, and both runners print the warnings.
- **Firefox guard allowance.** It matches the whole line, only `type === 'warning'`, only in Firefox and only for the `debugger eval code` file. The self-tests cover a different file, different case, extra text, a prefix and the error type.
- **Doc tests.** `result is "Pass" or "Fail" && ...` binds as intended. The step-number scan skips the `2. ` prefix. The private-detail detector samples are fake values.
- **Owner rules.**
  - No em or en dash appears in any added line under `web/src`, `web/e2e`, `web/scripts`, `tools` or `tests`.
  - No real email, host or local user path appears in the added lines.
  - The new password `Kalesa#Burda2031` is a fake test value, and gitleaks does not flag it.
  - No new SQL goes into app code. The drill's SQL is in an owner tool.
  - No trigger is added.
  - No API call is added outside `modules/*/services`.

## Warnings

### WR-01: The restore drill's Users count misses deleted staff accounts, so a good backup reads "Mismatch"

**File:** `tools/scripts/Restore-BackupDrill.ps1:403-405` (with `src/Csps.Infrastructure/Identity/UserDirectory.cs:46`, `src/Csps.Infrastructure/Identity/UserAccounts.cs:317-333`, `docs/operations/backup-restore.md:19`)
**Issue:** The script compares `dbo.AspNetUsers` (every row, read from `sys.partitions`) with the owner's Users page count plus 1 for the Legacy holder. The Users page query is `DeletedAtUtc == null && Id != LegacyHolder.Id`. Deleting a staff account is a soft delete: `SoftDeleteAsync` scrambles the email, sets `DeletedAtUtc` and keeps the row. No admin screen lists deleted accounts. So once any staff account has been deleted, live or in the migrated data, the table holds more rows than "Users page (All statuses) + 1". The receipt then says Mismatch and "needs attention" for a backup that is fine. The D-132 table (plan 14-40) names hidden orders, the holder and quote filters, but it does not mention deleted users, and the 14-17 fix (`f2ed3ac8`) hard-codes only the holder. A false Users mismatch also teaches the owner to ignore that row, which would hide a real loss.
**Fix:** This is the owner's call, because D-132 is a ruling and the script reads catalog views only by design. Options:

1. (Recommended) Have the script count only the rows the Users page counts. This is a count, not row data:
   ```sql
   SELECT COUNT_BIG(*) FROM [CSPS_RestoreDrill].[dbo].[AspNetUsers] WHERE [DeletedAtUtc] IS NULL AND [Id] <> @holder;
   ```
   Pass `LegacyHolder.Id` as `@holder`. Compare that count with `-ExpectedUsers`, and drop the `+ 1`.
2. Keep the catalog count, and show the hidden-row difference in the receipt as "not on any screen (holder and deleted staff)", not as Mismatch.
3. Change step 2 of the runbook to say that a Users mismatch is expected after any account was deleted. This is the weakest option.

Add a test that pins the chosen rule, and record the ruling next to D-132.

### WR-02: The guard that keeps staff icons off public pages has no lasting test and does not cover shared public parts

**File:** `web/src/test/setup.ts:67-70`, `web/src/components/brand/icons.ts:96-101`, `web/src/components/brand/Icon.tsx:25-29`
**Issue:**
1. Public tests get only the public set because `expect.getState().testPath` matches `PUBLIC_TEST` while the setup file runs. Nothing permanent proves this. The 14-42 SUMMARY says a throwaway test confirmed it and was then deleted. If `testPath` is empty at setup time (a vitest change, or a move to a non-isolated pool), the `?? ''` makes every file register the full set. Every public test then stays green while the guard is silently off.
2. The pattern covers only `modules/public/` and `layouts/PublicLayout`. Shared parts that public pages draw are tested with the full set, so a staff icon added there fails no test. Examples are `core/routes/ErrorBoundary.tsx` (the public 404 and crash screens), `components/navigation/SiteHeader.tsx`, `components/feedback/Toast.tsx`, `components/states/Note.tsx` and `components/feedback/EmptyState.tsx`.
3. In production that mistake is silent: `findIcon` returns `undefined` and `Icon` draws an empty box. `PUBLIC_NAMES` in `iconRegistry.test.tsx` is a hand-kept list from a one-off scan, so it does not catch the gap either.
**Fix:**
- Add a permanent guard test under `src/modules/public/` (for example `publicIconSet.test.tsx`) that checks `expect(() => findIcon('archive')).toThrow('staff-only')`. A broken setup then fails loudly.
- Add a node test that collects the literal icon names (`name="..."`, `icon="..."`, `icon: '...'`) in every file outside `src/modules/admin` and `src/dev`, and fails on any name that is not in `PUBLIC_ICONS` and not on a short, named allow-list of admin-only shared parts (for example `Sidebar`, `UserMenu`, `PhotoTile`, `OrderCard`).
- Or widen `PUBLIC_TEST` to `core[\\/]routes[\\/]ErrorBoundary` and the shared parts the public shell draws.

### WR-03: The keyboard pass check "Enter on the disabled Resend sends nothing" cannot fail

**File:** `web/e2e/keyboard-flows.spec.ts:285-286`
**Issue:** Step 1.12 presses Enter on the counting-down Resend button and then calls `readEmails(...)` right away, expecting 0 new emails. A resend that did go out would need an API round trip plus the email write before it shows up, so the read almost always runs first and finds nothing either way. The guard would catch a 429 answer, but a 200 answer (the button wrongly enabled) passes. The a11y record lists 1.12 as checked, so this weak check counts toward the 89 recorded steps.
**Fix:** Watch for the request itself instead of the mailbox:

```ts
const resendCalls: string[] = [];
const onRequest = (r: Request) => { if (r.url().includes('/api/v1/auth/two-factor/resend')) resendCalls.push(r.url()); };
page.on('request', onRequest);
await page.keyboard.press('Enter');
await expect(resend).toBeFocused();
await expect.poll(() => resendCalls.length, { timeout: 2_000 }).toBe(0);
page.off('request', onRequest);
```

Use the real resend path. Or keep the mailbox check but run it after a fixed settle wait taken from the email helper's own delivery time.

## Info

### IN-01: The drill receipt shows the owner's Users number plus 1 as "Expected"

**File:** `tools/scripts/Restore-BackupDrill.ps1:399`, `tools/scripts/Restore-BackupDrill.ps1:405`
**Issue:** The script passes `$ExpectedUsers + $legacyHolderRows` into `New-CountComparison`, which prints it as Expected. The owner types 4, and the receipt says "Expected 5" with no reason given. That reads like a typo in the receipt.
**Fix:** Label it, for example Expected "4 (+1 hidden holder row) = 5". Or pass the holder count as its own field and print it. This depends on the WR-01 decision.

### IN-02: The case-clash test misses an assignment that uses the parameter's exact spelling

**File:** `tests/Csps.ArchitectureTests/RestoreDrillScriptTests.cs:46-58`
**Issue:** The test only flags a variable whose spelling differs from a parameter in case. `$Drop = $connection.CreateCommand()` in the exact same case breaks `-Drop` and `-Replace` the same way, and the test passes it.
**Fix:** Also fail on any assignment to a parameter name, using `\$(?<name>\w+)\s*(?:=|\+=|-=)(?!=)` checked against the parameter list, ignoring case.

### IN-03: Three one-shot "focus is not on the page body" checks can race

**File:** `web/e2e/keyboard-flows.spec.ts:557`, `web/e2e/keyboard-flows.spec.ts:729`, `web/e2e/keyboard-flows.spec.ts:878`
**Issue:** `expect(await page.evaluate('document.activeElement === document.body')).toBe(false)` reads the page once, right after a row or a dialog goes away. The app moves focus in an effect after the removed element took focus with it. On a slow runner the read can land in between and fail, so the test is flaky rather than wrong.
**Fix:** `await expect.poll(() => page.evaluate('document.activeElement !== document.body')).toBe(true);`

### IN-04: Flow 6 keeps two broad failure allowances on after the offline step

**File:** `web/e2e/keyboard-flows.spec.ts:1008`, `web/e2e/keyboard-flows.spec.ts:1014`
**Issue:** `guard.expectFailure('/assets/')` and `guard.expectFailure('/api/v1/public/quote-requests')` are declared for step 6.10 (offline). They last for the rest of the test, so a real chunk, font or image failure under `/assets/` in 6.11 or 6.12 (online) is no longer a finding.
**Fix:** Run 6.11 and 6.12 after a `guard.take()` that keeps only the allowed lines, or add a way to clear an allowance. At least say in the comment that the allowance covers the rest of the flow.

### IN-05: Flows 4 and 5 leave test rows behind when they fail part way

**File:** `web/e2e/keyboard-flows.spec.ts:616-766`, `web/e2e/keyboard-flows.spec.ts:768-897`
**Issue:** Flow 3 wraps its steps in `try/finally` and calls `deleteOrderQuietly`. Flow 4 creates an order through the API, and Flow 5 creates an expense, and both remove them only in their last step. Any earlier failure leaves a TEST order or expense in `CSPS_E2E`, and that can change counts in later runs.
**Fix:** Wrap both flows like Flow 3: in Flow 4, `finally { await deleteOrderQuietly(page, id); }`. In Flow 5, add an expense clean-up helper.

### IN-06: The Performance waiver has no lower limit

**File:** `web/scripts/lighthouse-assert.mjs:43`, `web/scripts/lighthouse-assert.mjs:115`
**Issue:** D-133 makes the Performance score report-only, and the code does exactly that. But a drop to 0.40 now passes both the local gate and the live audit, with one warning line. TBT and CLS still fail, but a slow LCP plus a heavy bundle can pull the score down without tripping either of them.
**Fix:** Ask the owner whether to add a hard floor, for example fail below 0.85, while keeping 0.95 as the target. Do not change the gate without a ruling.

### IN-07: The ProductStates header still says it holds the error banner

**File:** `web/src/modules/public/components/ProductStates.tsx:1-5`
**Issue:** The comment begins "The public loading region and error banner". The banner moved to `ProductsError.tsx` in `cb44698e`, so the comment is stale (OR-2: comments say what the code does).
**Fix:** "The public loading regions (UI-SPEC P1 and H1 States); the error banner is ProductsError.tsx."

### IN-08: The missing-icon fallback drops the icon's label

**File:** `web/src/components/brand/Icon.tsx:26-29`
**Issue:** When a staff icon is missing in production, `Icon` returns `<svg aria-hidden />` even if the caller passed `label`. An icon that carries a control's only name, with `role="img"` and `aria-label`, then leaves the control unnamed. That is worse for a screen reader user than a missing picture.
**Fix:** Keep the name in the fallback: when `label` is set, render `role="img"` and `aria-label={label}` on the empty box, not `aria-hidden`.

### IN-09: The quote slot's rules line is hard-coded, and is now a button's description

**File:** `web/src/modules/public/components/QuotePhotoSlot.tsx:114`, `web/src/modules/public/components/QuotePhotoPicker.tsx:298-307`
**Issue:**
- `QuotePhotoSlot` writes `COPY.hint('10 MB', 5)`, while the picker builds the line from the server's `rules`. Since D-143 the line is the accessible description of Choose Photos, so a change in the server limits would leave the first button read out with old numbers. This is older than these waves, but D-143 now gives the line more weight.
- Take Photo sits beside Choose Photos above the same line and is not described by it. D-143 named only Choose Photos, so this is a note for the owner, not a defect.
**Fix:** Pass the limits into the slot (it already takes `limits`) and build the line from them. Ask the owner whether Take Photo should share the description.

### IN-10: One release checklist test adds nothing, and the anchor helper differs from GitHub

**File:** `tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs:167-178`, `tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs:193-194`
**Issue:**
- `NothingIsMarkedDoneWithoutTheOwnersReportedResult` already follows from the two row tests above it: a row can be Done only when the steps read Done. Once any step reads Done, it checks nothing.
- `Anchor` removes underscores and every non-ASCII letter, but GitHub keeps both. The current heading does not hit this. A later heading with `Maintenance__Key` in it would get a link that does not work, and the test would still pass.
**Fix:** Remove the first test, or make it check something new, such as a Fail row forcing Pending. Keep `_` in `NotAnchorCharacter` (`[^a-z0-9 _\-]`).

---

_Reviewed: 2026-12-05T03:50:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
