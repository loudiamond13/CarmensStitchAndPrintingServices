---
phase: 14-hardening-release-readiness
created: 2026-11-30T11:10:00-06:00
updated: 2026-11-30T11:10:00-06:00
reviewed: 2026-11-30T11:10:00-06:00
depth: standard
scope: wave 6 (plan 14-25), diff 34ccb6bf..HEAD
files_reviewed: 4
files_reviewed_list:
  - docs/operations/security-checklist.md
  - docs/operations/security-review.md
  - tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs
  - tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs
findings:
  critical: 0
  warning: 9
  info: 7
  total: 16
status: issues_found
---

# Phase 14: Code Review Report (wave 6)

*Created: 2026-11-30T11:10:00-06:00 · Updated: 2026-11-30T11:10:00-06:00*

**Reviewed:** 2026-11-30
**Depth:** standard
**Scope:** plan 14-25, the pre-release security checklist and the Phase 14 additions to the security review (diff `34ccb6bf..HEAD`)
**Files Reviewed:** 4
**Status:** issues_found

## Summary

I read all four files in full. I opened the tests that the Done rows cite, read the workflow files for the `#job` ids, and checked the audit exceptions file, the 14-03 alert table and `09-SECURITY.md`. I ran no tests (a gate is running). Read and grep only.

What holds up:

- Every back-ticked evidence path in the checklist exists.
- Every `#job` names a real job id: `analyze`, `gate`, `secrets`, `dependency-review`, `zap-ci`, `zap` (weekly) and `live-audit`.
- Step names cannot match a job, because the job match needs a two-space key.
- A substring of another job cannot match, because the compare is an exact one.
- The D-47 ids and the `2026-12-28` review date match `docs/audit-exceptions.json`.
- The 11 CodeQL alerts match the 14-03 table.
- AR-09-01 to AR-09-05 match `09-SECURITY.md`.
- No private data, no em dash and no en dash in the four files.
- Both docs carry created and updated timestamps. The review doc's updated value (10:55:05) is before its commit (10:56:15).

There are no blockers. The problems are in three places. The first is the sign-off guard, which can be bypassed in ways the tests do not see. The second is a few rows whose evidence does not fully prove the claim. The third is a design choice that blocks plan 14-29 from closing the owner-acceptance rows.

## Warnings

### WR-01: A row after a blank line, or outside the table, is silently ignored

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:423-440` (lines 425-428)
**Issue:** `TableAfter` reads the first block of lines that start with `|` and stops at the first line that does not. One blank line inside the Checks table cuts it in two. Every later row is dropped. The same happens to a row that is added after the table. A dropped row gets no status check, no evidence check and no date check. A dropped Pending row does not stop `SignOffProblems`, so the checklist can be signed while a Pending row exists. Only the 27 required rows are protected, and only because their absence shows up as "found 0". The D-86, D-38, D-39, live X-Frame-Options, gitleaks, CodeQL-runs and package-approval rows are not required, so they can vanish this way with all tests green.
**Fix:** After the table, fail if any later line in the same section still starts with `|`.
```csharp
var rest = SectionAfter(text, heading).SkipWhile(l => !l.TrimStart().StartsWith('|'))
    .SkipWhile(l => l.TrimStart().StartsWith('|'));
rest.Where(l => l.TrimStart().StartsWith('|')).ShouldBeEmpty(
    $"A table row sits outside the '{heading}' table (a blank line splits it).");
```
Add fixture tests for a blank line in the table and for a Pending row after the table.

### WR-02: The Sign-off rule only looks inside the Sign-off section, so a Signed line elsewhere passes

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:263-293` (line 266 takes the section, then trims every line)
**Issue:** A `Signed: owner, 2026-12-01` line placed in any other section, such as under "How to sign", is never read. All tests stay green while a row is Pending. Plan 14-29's own acceptance check is `grep -c "^Signed: owner, ..."` on the whole file, so the doc would count as signed. Two smaller gaps sit in the same code. First, `Trim()` accepts a line indented four spaces, which renders as a code block, not as a signature. Second, `SectionAfter` stops only at `## `, so a `# ` heading does not end the Sign-off section. A line hidden in a code fence or an HTML comment inside Sign-off does fail, but only because the fence or comment line itself is "not a Signed line". Its error message does not say why.
**Fix:** Scan the whole text first, and use `TrimEnd` for the Sign-off lines.
```csharp
var stray = text.ReplaceLineEndings("\n").Split('\n')
    .Select((l, i) => (l, i)).Where(x => x.l.Contains("Signed:", StringComparison.Ordinal)
        && !x.l.Contains('`'))   // the how-to sentence quotes the form in back-ticks
    .Where(x => !InSignOff(x.i)).ToList();
stray.ShouldBeEmpty("A Signed line may sit only in the Sign-off section, at column 0.");
```
Add fixtures for a Signed line in another section, in an HTML comment, in a code fence and indented four spaces.

### WR-03: The owner-acceptance rows cannot turn Done under the test's own rule

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:140-145` (and rows `docs/operations/security-checklist.md:22, 49-53`)
**Issue:** A Done row must cite a `tests/*.cs`, `*.test.ts`, `*.spec.ts` or workflow path. Row 22 (D-86) cites only `security-review.md`. Rows 49 to 53 (AR-09-01 to AR-09-05) cite only `09-SECURITY.md`. Plan 14-29 must close these six rows when the owner accepts them ("write each accepted item ... in the row it closes"). The row can only reach Done by adding an unrelated test path as padding, or by being switched to N/A, which has no check (see WR-05). Either route weakens the checklist.
**Fix:** Let a Done row cite an owner ruling as evidence. Accept `14 D-\d{2,3}` with `(owner, yyyy-MM-dd)` in the Evidence cell as an alternative to a test or workflow path. Require it only for rows that are acceptance rows, so test rows keep the stricter rule. Add a fixture that proves an AR row with a ruling passes and one without fails.

### WR-04: The tests do not pin the evidence each required row must keep, and several binding rows are not required at all

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:36-65` (and `:84-99`)
**Issue:** `EveryRequiredCheckHasExactlyOneRow` checks only that a title id appears in one Check cell. It does not check the Evidence cell. The plan says the D-23 row cites `OpenApiExposureTests.cs` and the live check in `live-audit.yml`, and the D-24 row cites the key-protection test. A later edit can drop those paths and keep the tests green. Also missing from `RequiredChecks`: the D-86 row (owner reads the review sentences), the D-38 row, the D-39 and D-107 row, the live X-Frame-Options row, the gitleaks row, the CodeQL-runs row and the package-approval row. Rulings D-38, D-39, D-86 and D-107 are binding. One row can also satisfy two ids if its Check cell names both (for example "AR-09-01 and AR-09-02").
**Fix:** Make `RequiredChecks` a list of (id, evidence path that must be in the row). For example `("OpenAPI and Scalar answer 404 in Production", "OpenApiExposureTests.cs")`, `("OpenAPI ...", "live-audit.yml#live-audit")`, `("Data Protection keys ...", "DataProtectionTests.cs")`, `("A deploy needs a passing ZAP scan", "deploy.test.ts")`. Add the D-86, D-38, D-39, live header, gitleaks, CodeQL-runs and package rows. Also assert that no row matches two required ids.

### WR-05: N/A needs no reason, can replace any required row, and the signing guard treats a mistyped status as "not Pending"

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:140-151, 265, 287`
**Issue:** The doc says N/A comes "with the reason in the row", but nothing tests it. The N/A branch only checks for a real date. Any required row, even "CodeQL has zero open alerts", can be set to `N/A` with any evidence and sign-off then passes. Separately, `anyPending` is `row[2] == Pending`. A row with a typo status such as `Pendng` is "not pending" for this test, so the sign-off test stays green. Only `EveryRowHasAValidStatus` fails. The sign-off guard should not depend on a second test.
**Fix:** Require an N/A row to hold the word `N/A:` followed by at least a short reason, and an owner ruling id (`14 D-nnn`) for any N/A on a required row. In `SignOffProblems`, set `notReady = rows.Any(r => r[2] is not (Done or "N/A"))` and refuse the Signed line on that.

### WR-06: The CAPEC-62 row cites tests that do not prove "the refresh cookie is SameSite Strict"

**File:** `docs/operations/security-checklist.md:36`
**Issue:** The row says the refresh cookie is SameSite Strict and needs a custom header. `CsrfHeaderTests.cs` proves the header. `StaffMarkerCookieTests.cs:38` asserts `SameSite.Strict` on the staff marker cookie, not on the refresh cookie. No SameSite assertion exists in `RefreshEndpointTests.cs` or `CsrfHeaderTests.cs`. The refresh cookie's `SameSiteMode.Strict` is asserted in `VerifyCodeEndpointTests.cs:51` (and `SignInEndpointTests.cs:39` for the sign-in ticket), which the row does not cite. A Done row must have evidence that proves the claim.
**Fix:** Add `tests/Csps.Server.IntegrationTests/Auth/VerifyCodeEndpointTests.cs` to the Evidence cell of row 36.

### WR-07: The pwa.spec.ts row says it passed on 2026-11-30, but the plan did not run it

**File:** `docs/operations/security-checklist.md:45` (and the Done rule at `:11`)
**Issue:** "How to read" says Done means the evidence "passed on the date shown". The 14-25 SUMMARY says `web/e2e/pwa.spec.ts` "was not run here" and relies on an earlier wave 5 gate. The wave 5 summary records a pass on 2026-11-29, and `pwa.spec.ts` changed again in the review fixes on 2026-11-30 (00:53 to 01:02). So the date on the row is a claim no run backs. The unit test `pwa-build.test.ts` in the same row was run.
**Fix:** Cite only `web/scripts/pwa-build.test.ts` in the Done row, and move `web/e2e/pwa.spec.ts` to the Pending row for plan 14-27 (the CI e2e run). Or re-run the `@pwa` cases and keep the date. Say in "How to read" that a Done date is the day the owner's tooling last ran the cited tests.

### WR-08: The private-data detectors miss what plan 14-27 is about to paste

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:68-76, 464-474`
**Issue:** The checklist is public, and plan 14-27 will add live-audit results and run ids to the Evidence prose. `live-audit.yml` itself says "no host name is written in the repository". The detectors catch only e-mail, `X:\Users\`, connection-string keys and `(localdb)`. They do not catch a URL or host name, an IP address, `C:\Work\...`, `/home/<name>` or `/Users/<name>`, or a machine name. The e-mail pattern also false-positives on a pinned action ref such as `checkout@v7.0.1`, which 14-27 may quote.
**Fix:** Add detectors with samples: `https?://` followed by a host that is not `github.com` or `cwe.mitre.org`, `\b\d{1,3}(\.\d{1,3}){3}\b`, `[A-Za-z]:[\\/]Work[\\/]`, `/(home|Users)/[^/\s]+`. Narrow the e-mail pattern to a TLD of 2 or more letters after the last dot.

### WR-09: Timestamp check breaks on CRLF text

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:241, 407-412, 461-462` (same pattern in `SecurityReviewDocTests.cs:244, 379`)
**Issue:** `ReadChecklist()` returns the raw text. The timestamp regex uses `RegexOptions.Multiline` with `\*$`. In .NET, `$` matches before `\n` only, so a `\r` before the newline makes it fail. `.gitattributes` forces LF only for `web/**`, `tools/openapi-gen/**`, `tests/fixtures/**` and `.githooks/**`. The git config here has `core.autocrlf=true`. A fresh Windows clone can therefore check these docs out as CRLF, and `ItCarriesCreatedAndUpdatedTimestamps` fails. (The working tree here is LF, so it passes today.) Every other parser in the class already calls `ReplaceLineEndings` inside `SectionAfter`.
**Fix:** In `ReadChecklist()` and `ReadReview()` return `File.ReadAllText(path).ReplaceLineEndings("\n")`. Or change the regexes to end with `\r?$`.

## Info

### IN-01: The "How to read" and "How to sign" wording is not accurate

**File:** `docs/operations/security-checklist.md:13, 77`
**Issue:** Line 13 calls the part after `#` the "job name". It is the job id (the YAML key). The names on the GitHub Actions page differ: `secret scan`, `analyze (csharp)`, `zap scan`, `gate (...)`. An owner searching for `zap-ci` on GitHub will not find it. Line 77 says "Plan 14-27 turns each Pending row to Done", but the rows themselves name plans 14-17 and 14-29 as the plans that finish six rows.
**Fix:** Write "the job id (the key under `jobs:`, which is not the name GitHub shows)". Change step 1 to "The plan named in each Pending row turns it to Done ...".

### IN-02: Several cells are hard for the owner to read

**File:** `docs/operations/security-checklist.md:27, 29, 30, 37`
**Issue:** Row 27 is one cell of over 100 words and nine evidence paths. Terms such as "cross-ticket code cap", "SameSite Strict", "HttpOnly", "msdeploy" and "CAPEC-593" have no plain-English gloss. The owner reads this to sign it (D-22, D-86).
**Fix:** Split row 27 into audit, license and dependency-review rows. Add a short plain-English clause for each jargon term, for example "(the sign-in cookie cannot be read by page scripts)".

### IN-03: The two doc test classes copy the same parser and detectors

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:263-293, 414-447, 449-481` and `tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs`
**Issue:** `SectionAfter`, `TableAfter`, `Cells`, `TableSeparator`, `UnescapedPipe`, `TimestampLine`, `PrivateDetails` and the four detector regexes are copied into both classes. Each fix in WR-01, WR-08 and WR-09 has to be made twice, and the copies will drift.
**Fix:** Move them into one internal `MarkdownDoc` helper in the test project, next to `RepoRoot`. No package is needed.

### IN-04: Dates are not bounded

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:147, 276, 389-390`
**Issue:** `IsRealDate` accepts any real date, including `2099-01-01`. A Done date or a Signed date may be in the future, and a Signed date may be earlier than the Done dates.
**Fix:** Compare with `TimeProvider.System.GetUtcNow()` (plus one day for time zones) and require the Signed date to be on or after the latest Done date.

### IN-05: Small edge cases in the table and path code

**File:** `tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs:442-447, 333-343`
**Issue:** First, `Cells` throws `ArgumentOutOfRangeException` for a line that is only `|` (`Substring(1, -1)`), which hides the real problem. Second, `IsRepositoryPath` requires a `/`, so a root file such as `Directory.Packages.props` can never be evidence. Third, on Windows `File.Exists` ignores case and trailing spaces, so a wrong-case path passes locally and then fails on the Linux CI.
**Fix:** Return an empty list from `Cells` when the trimmed line has fewer than 2 characters, and let the row-width check report it. Allow root files by dropping the `/` requirement. Compare the path to the real on-disk name with `Directory.EnumerateFileSystemEntries` and an ordinal match.

### IN-06: The new accepted-risk test in the review class is brittle

**File:** `tests/Csps.ArchitectureTests/SecurityReviewDocTests.cs:132, 138`
**Issue:** `recorded.Count.ShouldBe(5)` hard-codes the count. If `09-SECURITY.md` ever gains a sixth risk, the message reads "lists AR-09-01 to AR-09-05", which is wrong. The check that the checklist has "a row" for each id is `checklist.ShouldContain(row[0])` on the whole file, so the id in prose or in another row's evidence satisfies it.
**Fix:** Drop the fixed 5 and compare to the table. Read the Check cells of the checklist table and assert one cell per id, using `ContainsId`.

### IN-07: The dependency row does not mention the dismissed Dependabot alert

**File:** `docs/operations/security-checklist.md:27`
**Issue:** The row says the only accepted advisories are the two npm ones. D-47 also records that Dependabot alert 6 (minimatch) was dismissed as tolerable risk with the owner's yes. A reader who checks GitHub will see a dismissed alert the checklist never names, which reads against the "nothing dismissed without the owner's yes" line in the CodeQL rows.
**Fix:** Add "Dependabot alert 6 (minimatch) was dismissed with the owner's yes, 14 D-47" to row 27, and extend `TheDependencyRowNamesEachAuditExceptionAndItsReviewDate` to require the words "alert 6".

---

_Reviewed: 2026-11-30T11:10:00-06:00_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
