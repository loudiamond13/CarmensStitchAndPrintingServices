---
phase: 14-hardening-release-readiness
created: 2026-11-30T12:22:20-06:00
updated: 2026-11-30T13:25:00-06:00
fixed_at: 2026-11-30T12:22:20-06:00
review_path: .planning/phases/14-hardening-release-readiness/14-REVIEW.md
iteration: 1
findings_in_scope: 16
fixed: 16
skipped: 0
accepted_by_owner: 0
status: all_fixed
---

# Phase 14: Code Review Fix Report (wave 6)

*Created: 2026-11-30T12:22:20-06:00 · Updated: 2026-11-30T13:25:00-06:00*

**Fixed at:** 2026-11-30
**Source review:** `.planning/phases/14-hardening-release-readiness/14-REVIEW.md` (wave 6, plan 14-25, diff 34ccb6bf..HEAD at review time)
**Iteration:** 1 (wave 6; this file replaces the wave 5 report, which is in git history at commit bcb4cd2a)

**Summary:**
- Findings in scope: 16 (WR-01 to WR-09, IN-01 to IN-07)
- Fixed: 16
- Skipped: 0
- Accepted by the owner: 0
- Every finding has an outcome below. No owner ruling was written, and no Signed line was added.

Work ran inside the phase worktree (`.claude/worktrees/p14`, branch `gsd/phase-14-hardening-release-readiness`), with no extra worktree. Each fix is one commit. Before each one, the root pin printed nothing, `gitleaks protect --staged` found no leaks, and the added lines were read for local paths, emails, hosts, IP addresses and long dashes. The only matches are the clearly fake detector samples the tests need (`example.invalid`, `example.org`, `example.net`, `shop.invalid`, `192.0.2.10` from the documentation range, `someone`, `SomeShop`). No package, schema, workflow or app code changed.

## Outcomes

| Finding | Outcome | Commit |
|---|---|---|
| WR-01 | fixed: requires human verification (parser logic) | 48205391 |
| WR-02 | fixed: requires human verification (parser logic) | a11c9b7b |
| WR-03 | fixed: requires human verification (rule change) | 18354230 |
| WR-04 | fixed | 15c37142 |
| WR-05 | fixed: requires human verification (rule change) | b9dc8c2e |
| WR-06 | fixed | a0281347 |
| WR-07 | fixed: the orchestrator re-ran @pwa on Chromium (17 of 17, 2026-11-30, after the last spec change), so the row is Done with that date | 8f125b4d, then the wave 6 fix-report commit |
| WR-08 | fixed | 6703eaae |
| WR-09 | fixed | 151f69e9 |
| IN-01 | fixed | 4e94e6fd |
| IN-02 | fixed | 4edf42b9 |
| IN-03 | fixed | d41d87ed |
| IN-04 | fixed; the "Signed on or after the last Done date" part is not added, by owner ruling D-114 | f74b579c |
| IN-05 | fixed | 1d5fdb44 |
| IN-06 | fixed | b93b7e49 |
| IN-07 | fixed | 1e83f451 |

IN-03 went first, so every later fix to the shared parser and detectors was made once.

## Fixed Issues

### IN-03: the two doc test classes copied the same parser and detectors

**Files modified:** `tests/Csps.ArchitectureTests/MarkdownDoc.cs` (new), `SecurityChecklistDocTests.cs`, `SecurityReviewDocTests.cs`
**Commit:** d41d87ed
**Applied fix:** one internal `MarkdownDoc` helper, next to `RepoRoot`, holds the doc reader, sections, tables, cells, back-ticked names, the timestamp check and the private-detail detectors. Both classes use it through `using static`. No behavior change: 32 of 32 before and after.

### WR-09: the timestamp check broke on CRLF text

**Files modified:** `MarkdownDoc.cs`, both doc test classes
**Commit:** 151f69e9
**Applied fix:** `Read` returns LF text, and `HasTimestampLine` normalizes its input.
**Tests (red first):** `TheTimestampCheckReadsLfAndCrlfText` in each class runs the check on its doc as LF and as CRLF. Both failed on "CRLF text" before the fix.

### IN-05: a lone pipe crashed, root files were refused, and path case was ignored on Windows

**Files modified:** `MarkdownDoc.cs`, `SecurityChecklistDocTests.cs`
**Commit:** 1d5fdb44
**Applied fix:**
- `Cells("|")` returns no cells, so the row-width check reports "0 cells instead of 4" with the raw line.
- A root file such as `Directory.Packages.props` may be evidence.
- `ExistsWithExactName` walks the path one name at a time and compares each with the name on disk (ordinal), so a wrong letter case or a trailing space fails on Windows as it would on Linux CI.

**Tests (red first):** the lone-pipe test crashed with `ArgumentOutOfRangeException`, and the root-file test failed on the old code.

### WR-01: a row after a blank line, or outside the table, was silently ignored

**Files modified:** `MarkdownDoc.cs`, both doc test classes
**Commit:** 48205391
**Applied fix:**
- `TableAfter` fails when any other table-looking line sits in the section. A table-looking line starts with a pipe (also inside a quote) or is a `---|---` separator row.
- `StrayTableLines` lists every table-looking line in the whole doc outside the named tables.
- Both docs have a test that it is empty (`NoTableLineSitsOutsideTheNamedTables`), and the checklist's sign-off rule reports each one.

**Tests (red first):** fixtures with a blank line inside the table, a Pending row in another section, a quoted row and a table with no leading pipe. The checklist fixture and the review fixture both passed silently on the old parser.

### WR-02: a Signed line outside the Sign-off section passed

**Files modified:** `MarkdownDoc.cs`, `SecurityChecklistDocTests.cs`
**Commit:** a11c9b7b
**Applied fix:**
- The whole doc is scanned. A `Signed:` anywhere outside Sign-off fails, in any letter case, also inside a comment, a code fence or a quote. Only the back-ticked form `` `Signed: owner, YYYY-MM-DD` `` in the how-to text is allowed.
- Inside Sign-off only `TrimEnd` is used, so an indented line is refused ("it shows as code").
- Any other line there gets a message that says the section holds that one line and nothing else.
- A `# ` heading now ends a section, and each heading must appear exactly once.

**Tests (red first):** `ASignedLineAnywhereButTheStartOfALineInSignOffFails`. A Signed line under another section passed on the old code.

### WR-05: N/A needed no reason, and a mistyped status counted as "not Pending"

**Files modified:** `SecurityChecklistDocTests.cs`, `docs/operations/security-checklist.md`
**Commit:** b9dc8c2e
**Applied fix:**
- The sign-off rule refuses a Signed line while any row is not exactly Done or N/A.
- It also reports every status that is not exactly Done, Pending or N/A, so the signing guard does not depend on a second test.
- An N/A row must give `N/A: <reason of three words or more>` in its Evidence cell.
- A required check may be N/A only if the test lists it in `RequiredMayBeNotApplicable`. The list is empty; adding one needs the owner's ruling.
- "How to read" says so.

**Tests (red first):** the typo statuses (`Pendng`, `done`, `DONE`, `N/a`, `Done.`, `Pending?`, empty) and the N/A fixtures all passed the old rule.

### IN-04: dates were not bounded

**Files modified:** `SecurityChecklistDocTests.cs`
**Commit:** f74b579c
**Applied fix:**
- A Done or N/A date and the Signed date may not be after the latest allowed day.
- The real-doc tests take that day from `TimeProvider.System`: one day past today in UTC, so today in any time zone passes.
- The in-memory fixtures use a fixed clock (2026-12-31).
- The sign-off rule also reports a future row date.

**Tests (red first):** a Done row dated 2027-01-01 passed the old rule.
**Not added:** the review also suggested "the Signed date is on or after the latest Done date". That would force a new signature whenever a Done row is re-run after the signing, which is the owner's call. It can be added on request.

### WR-06: the CAPEC-62 row did not cite the test that proves the refresh cookie flags

**Files modified:** `docs/operations/security-checklist.md`, `docs/operations/security-review.md`
**Commit:** a0281347
**Applied fix:** checked first. `VerifyCodeEndpointTests.cs` lines 48 to 51 assert that the refresh cookie (`__Secure-csps_rt`) is HttpOnly, Secure and SameSite Strict. The CAPEC-62 row now cites it, and so do the review's CWE-352 and T1539 rows, which make the same claim. `VerifyCodeEndpointTests` and `CsrfHeaderTests` ran today: 28 of 28, so the row's date stays backed by a run. WR-04 pins the citation.

### WR-07: the service worker row claimed a run of `pwa.spec.ts`

**Files modified:** `docs/operations/security-checklist.md`
**Commit:** 8f125b4d
**Applied fix:**
- The row is Pending: "Plan 14-27: re-run @pwa after the wave 5 changes. The unit test passed on 2026-11-30."
- "How to read" says a Done date is the day the cited tests last ran, and a row goes back to Pending when a cited file changes after that run.
- Playwright was not run, as instructed.

**Note:** the record suggests the row could have stayed Done:
- The last change to `pwa.spec.ts` is 5302c807 (2026-11-30 01:02).
- The wave 5 fixer then ran `@pwa` on Chromium, 17 of 17.
- G-05 re-ran it in the wave 5 gate, also 17 of 17, both on 2026-11-30 (`14-WAVE-GATES.md`).

Pending is still the safe choice, because plan 14-25 itself did not run it. Plan 14-27 only needs one `@pwa` run to close the row.

### IN-07: the dependency row did not name the dismissed Dependabot alert

**Files modified:** `docs/operations/security-checklist.md`, `SecurityChecklistDocTests.cs`
**Commit:** 1e83f451
**Applied fix:** the row says "Dependabot alert 6 (minimatch) was dismissed with the owner's yes, also 14 D-47". `TheDependencyRowNamesEachAuditExceptionAndItsReviewDate` requires "Dependabot alert 6" (red first: it failed on the old row).

### IN-01: "job name" and "How to sign" step 1 were not accurate

**Files modified:** `docs/operations/security-checklist.md`, `SecurityChecklistDocTests.cs`
**Commit:** 4e94e6fd
**Applied fix:**
- "How to read" says "job id": the key under `jobs:`, which is not always the name GitHub shows.
- Step 1 says the plan named in each Pending row finishes it, and names 14-17, 14-27 and 14-29.
- The new test `TheHowToSignStepsNameEveryPlanThatFinishesAPendingRow` failed on "14-29" before the change.

### IN-02: cells too hard for the owner to read

**Files modified:** `docs/operations/security-checklist.md`, `SecurityChecklistDocTests.cs`
**Commit:** 4edf42b9
**Applied fix:**
- The long dependency row is three rows: the dependency gate (with the D-47 advisories, the review date and alert 6), the license gate, and dependency review. Its nine evidence paths are kept, each under the row it proves.
- Jargon has a short gloss:
  - SameSite Strict: the browser sends it only from this site's pages.
  - HttpOnly: page scripts cannot read it.
  - Secure: sent only over HTTPS.
  - Passive scan: it only looks and sends no attacks.
  - The cross-ticket code cap: wrong sign-in codes are counted across sign-in attempts.
  - Also explained: the pinned certificate, CodeQL, ZAP, the 14-day cool-down and the OpenAPI pages.
- No evidence path, status or date changed.

### WR-04: required rows did not pin their evidence, and several binding rows were not required

**Files modified:** `SecurityChecklistDocTests.cs`
**Commit:** 15c37142
**Applied fix:**
- `RequiredChecks` is a list of `RequiredCheck(Id, Evidence, OwnerAcceptance)`. Each row must cite every listed file name as a back-ticked token, with `#job` for a workflow job. Examples:
  - D-23: `OpenApiExposureTests.cs` and `live-audit.yml#live-audit`.
  - D-24: `DataProtectionTests.cs`.
  - CAPEC-62: `CsrfHeaderTests.cs` and `VerifyCodeEndpointTests.cs`.
- New required rows: D-86 (the owner reads the review sentences), D-38 (a deploy needs a passing ZAP scan), D-39 and D-107 (the deploy keeps certificate checks on), the live X-Frame-Options check, gitleaks, CodeQL runs, and package approvals.
- A row whose Check cell matches two required checks fails.
- The test keeps its name `EveryRequiredCheckHasExactlyOneRow`, so the 14-25 SUMMARY coverage link stays valid.

**Tests (red first):** `ARequiredRowThatDropsItsEvidenceOrNamesTwoChecksIsCaught` failed against a stub that reported nothing. The cases were a dropped `live-audit.yml#live-audit`, a file named outside back-ticks or under another job, a row naming AR-09-01 and AR-09-02 together, and a missing row.

### WR-03: the owner-acceptance rows could not turn Done

**Files modified:** `SecurityChecklistDocTests.cs`, `docs/operations/security-checklist.md`
**Commit:** 18354230
**Applied fix:**
- An owner acceptance row is Done only when its Evidence cites the owner's ruling, as `.planning/phases/14-hardening-release-readiness/14-CONTEXT.md#D-NNN`. The rows are the D-86 row and every AR-09 row.
- A test path alone no longer closes such a row, because no test can prove an acceptance.
- Other rows keep the stricter rule: a ruling is not test evidence.
- The ruling must be exactly one bullet (`- **D-NNN`) in 14-CONTEXT.md, and that line must carry `(owner, YYYY-MM-DD)` with a real date.
- The sign-off rule applies the same check, and "How to read" explains it.
- The six rows stay Pending, and no ruling was written.

**Tests (red first):**
- `AnOwnerAcceptanceRowIsDoneOnlyWithAnOwnerRuling` failed under the old rule: an AR row with a ruling was refused.
- `ARulingCitedAsEvidenceMustExistAndBeMarkedAsTheOwners` failed too: the ruling token was refused as "a #job may follow only a workflow file". It uses an in-memory 14-CONTEXT text and also checks the real file: D-68 passes, and D-22 has no owner mark, so it fails.

### IN-06: the accepted-risk test hard-coded 5 and searched the whole checklist

**Files modified:** `MarkdownDoc.cs`, both doc test classes
**Commit:** b93b7e49
**Applied fix:**
- The review test reads the AR-09-NN rows from `09-SECURITY.md` and needs exactly one review row for each, with no fixed count.
- It needs exactly one Check cell per id in the checklist table, so a mention in prose or in another row's evidence no longer counts.
- The checklist test builds its AR required rows from the same record.
- `ContainsId` and `AcceptedRiskIds` moved into `MarkdownDoc`.

**Tests (red first):** a fixture with six risks failed on the fixed count. A fixture with AR-09-02 only in prose passed the old whole-file search.

### WR-08: the private-data detectors missed hosts, URLs, IPs and local paths

**Files modified:** `MarkdownDoc.cs`, `MarkdownDocTests.cs` (new), both doc test classes
**Commit:** 6703eaae
**Applied fix:**
- **New detectors:**
  - a URL whose host is not on `AllowedHosts`: github.com, learn.microsoft.com, owasp.org, cwe.mitre.org, capec.mitre.org, attack.mitre.org, example.com and localhost, with an optional `www.`;
  - a bare lower-case host name with a common top-level domain;
  - an IPv4 address that is not part of a longer dotted version;
  - `C:\Work` and `C:/Work` paths;
  - absolute `/home/<name>` and `/Users/<name>` paths.
- attack.mitre.org was added to the brief's list, because the review cites it.
- The email pattern needs a domain ending in two or more letters, so `checkout@v7.0.1` and `vite@8.0.3` no longer match.
- Findings read "detector: value".

**Tests (red first):** `MarkdownDocTests` has, for each detector, samples it must catch and look-alikes it must leave alone. The look-alikes include `deploy.test.ts`, `web.config`, `System.Net.Http`, versions, and repository paths with a `home` or `Users` folder. 12 of 28 cases failed on the old detectors.
**Limit:** a bare machine name (one word with no dots) cannot be told apart from ordinary words. It is still left to the by-eye check before each commit.

## Checks and where they ran

All checks ran in the phase worktree (`.claude/worktrees/p14`), not the main checkout, after the preflight showed ports 5180, 5115, 7028 and 5199 free with no other project's test processes. `CSPS_TEST_SQL=localdb` was set for each test process only.

- Each red run is quoted under its finding. Each green run of the two doc classes passed before its commit.
- One slip, caught and corrected: the first WR-07 commit went in with a failing run, because the helper script returned 0 whatever the result. The row's prose named `pwa-build.test.ts` in back-ticks, which the evidence check reads as a path. The script was fixed to return the real exit code, the prose was changed, the commit was amended before any later commit, and the run passed (44 of 44).
- `dotnet test --project tests/Csps.ArchitectureTests` (full): **508 total, 0 failed**, no warnings in the output (462 before this pass).
- Server integration, for WR-06: `VerifyCodeEndpointTests` and `CsrfHeaderTests`, 28 of 28.
- Playwright: not run, as instructed.

## For the owner

- **WR-07:** settled. The orchestrator re-ran `@pwa` on Chromium (17 of 17) after the last change to `pwa.spec.ts`, and the row is Done with that date.
- **WR-03:** at the plan 14-29 signing, each of your acceptances is written as a dated ruling from D-114 on. The D-86 and AR-09 rows then cite it as `14-CONTEXT.md#D-NNN`.
- **IN-04:** ruled D-114 (owner, 2026-11-30): no Signed-after-Done rule. Answer: "No date rule (Recommended)".

---

_Fixed: 2026-11-30T12:22:20-06:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
