---
phase: 14-hardening-release-readiness
plan: 38
subsystem: docs, release checklist, a11y record, security checklist
tags: [live-steps, device-checks, owner-only, release-gates, security-checklist, r-28, d-76, d-79, sec-05, a11y-05]
created: "2026-12-03T20:40:00-06:00"
updated: "2026-12-03T20:40:00-06:00"
status: complete
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-28 and ruling 14 D-76; 14-36 maintenance.md environment steps (14 D-79); 14-37 maintenance.md count step (14 D-84); 14-28 device pass; 14-29 signing rule"
provides:
  - "docs/web/release-gates.md section 5: six numbered owner steps after the release deploy, each with a Result cell that starts as Not run"
  - "docs/operations/a11y-manual-passes.md section Device checks (real phones): D.1 to D.3, each with a Result that starts as Not run"
  - "docs/operations/security-checklist.md: two new Pending rows (14 D-79 maintenance key limited to main, 14 D-76 live setup and phone checks) and seven Done rows re-dated"
  - "tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs (new) and new cases in A11yManualRecordTests"
affects: [14-27, 14-28, 14-29]
actuals:
  tokens: 10000
  tasks: 3
  commits: 3
plan_head_before: cb44698e56e82e3b56e9629f1fc57e549cbba086
plan_head_after: 72a5357bf983af55325f511a67943c51b8264b40
tech-stack:
  added: []
  patterns:
    - "A doc test ties a Pending checklist row to the result cells it waits for: the row may turn Done only when every step it names reads Done or Pass"
key-files:
  created:
    - tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs
  modified:
    - docs/web/release-gates.md
    - docs/operations/a11y-manual-passes.md
    - docs/operations/security-checklist.md
    - tests/Csps.ArchitectureTests/A11yManualRecordTests.cs
key-decisions:
  - "No new ruling. The plan carries 14 D-76 and 14 D-79, and nothing was left open for the owner. The next free ruling number is still D-131."
patterns-established:
  - "Owner-only live steps live in one ordered table with a Result cell that only the owner's reported result can change"
# Phase 14 requirements are marked at phase verification by the orchestrator (executor rules), so none are marked here.
requirements-completed: []
duration: 65min
completed: 2026-12-03
---

# Phase 14 Plan 38: The live setup and device checks are numbered steps, and the signing waits for them (R-28, 14 D-76) Summary

*Created: 2026-12-03T20:40:00-06:00 · Updated: 2026-12-03T20:40:00-06:00*

**Everything only the owner can do after the release is now one ordered list of six steps in `docs/web/release-gates.md`, plus three real-phone photo checks in the a11y record. Every result starts as "Not run". The security checklist has two new Pending rows, so the owner cannot sign while these are undone. Seven Done rows whose cited files changed in the gap plans were tested again and dated 2026-12-03.**

## What was built

- **Release checklist, section 5 "After the release deploy: live setup and checks".** One table, columns Step, What to do, Where it is explained, Result. The six steps, in order:
  1. The maintenance key in the main-only `maintenance` environment, the host's `Maintenance__Key`, and `SITE_ORIGIN` checked. It says to do only steps 1 to 3 and 6 of the environment list now, because that list's Run now would come before the count.
  2. The read-only count of stuck photo removals (`outside-folder`), linked to the exact heading in `maintenance.md` (14 D-84).
  3. Press Run now once, check it is green, delete the old repository secret, and compare "Photos removed from storage" with the count.
  4. The Cloudinary setup command, `--check` first, then the real run, then `--check` again. It adds the 21 Phase 11 sizes and the 15 centre-cut ones, and the last line must say `49 exist`.
  5. The four Phase 13 live checks (Quote alerts address, Send Test Email, first public Gallery photo, a phone with no CSP error), linked to `13-26-SUMMARY.md`.
  6. The real-phone photo checks, pointing to the Device checks section.
  - Section 3 step 7 now ends with one sentence that sends the owner to section 5 after the live audit.
- **A11y record, section "Device checks (real phones)".** Between Results and Sign-off. Table: Check, Do this, Pass when, Result, Date, Outcome. D.1 iPhone HEIC with a location (upright, no location kept). D.2 Take Photo with 12 MP (camera opens, uploads). D.3 Android JPEG with a location (no location kept). Sign-off now says the device checks count like the flow steps.
- **Security checklist.** Two Pending rows with "Not yet": the maintenance key limited to main (14 D-79, finished in plan 14-27) and the live setup and device checks (14 D-76, finished in plan 14-28). "How to sign" step 1 now names plan 14-28.

Evidence for the acceptance lines:

| Check | Result |
|---|---|
| `git grep -c "## 5. After the release deploy: live setup and checks" -- docs/web/release-gates.md` | 1 (baseline 0) |
| `git grep -c "## Device checks (real phones)"` in the a11y record | 1 (baseline 0); lines: `## Results` 213, `## Device checks (real phones)` 309, `## Sign-off` 319 |
| `git grep -c "14 D-79"` and `"14 D-76"` in the security checklist | 1 and 1 (baseline 0 each) |
| Result cells in section 5 | all six read "Not run"; D.1, D.2, D.3 read "Not run" |

## TDD evidence

| Step | RED | GREEN |
|---|---|---|
| Task 1, `ReleaseChecklistDocTests` (section 5) | total 9, failed 7, succeeded 2 (the two self-tests): "The doc must have exactly one '## 5. After the release deploy: live setup and checks' heading (found 0)" | total 9, failed 0, succeeded 9. One test needed a fix first: it took step 1's text "Run now" as the first run, so it now looks for the row that starts "Press Run now" |
| Task 2, `A11yManualRecordTests` (device checks) | total 21, failed 4, succeeded 17 | total 21, failed 0, succeeded 21 |
| Task 3, the two checklist rows | total 12, failed 3: "The security checklist needs exactly one row that names 14 D-79" (and 14 D-76) | total 12, failed 0 |

Final runs, one class at a time, after the last edit:

- `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*ReleaseChecklistDocTests"`: total 12, failed 0, succeeded 12.
- `... "*SecurityChecklistDocTests"`: total 30, failed 0, succeeded 30.
- `... "*A11yManualRecordTests"`: total 21, failed 0, succeeded 21.
- Whole project `dotnet test --project tests/Csps.ArchitectureTests` (before the date edit, which only changed Date cells): **total 576, failed 0, succeeded 576, skipped 0**.

## Date refresh of the security checklist (Task 3)

Method: for every Done row, `git log -1 --format=%cs -- <cited path>` for each cited file, compared with the row's Date (2026-11-30). A workflow cited as `file#job` is covered by its workflow test class. Today is 2026-12-03.

| Done row | Cited file that changed (last commit date) | Tests run | New Date |
|---|---|---|---|
| CodeQL runs on every pull request | `SecurityWorkflowTests.cs` (2026-12-03) | `SecurityWorkflowTests` | 2026-12-03 |
| Gitleaks scans for secrets | `hygiene.yml` (2026-12-03), `ci.yml` (2026-12-01) | `HygieneWorkflowTests`, `CiWorkflowTests` | 2026-12-03 |
| Dependency gate | `ci.yml` (2026-12-01), `docs/audit-exceptions.json` (2026-12-03), `CiWorkflowTests.cs` (2026-12-01) | `audit-policy.test.ts`, `CiWorkflowTests`, `BuildConfigTests` | 2026-12-03 |
| License gate | `ci.yml` (2026-12-01), `CiWorkflowTests.cs` (2026-12-01) | `license-policy.test.ts`, `CiWorkflowTests` | 2026-12-03 |
| Dependency review | `hygiene.yml` (2026-12-03), `SecurityWorkflowTests.cs` (2026-12-03) | `SecurityWorkflowTests` | 2026-12-03 |
| New packages need a recorded approval | `DependencyRegistryTests.cs` (2026-12-02) | `DependencyRegistryTests`, `package-check.test.ts` | 2026-12-03 |
| LEGAL-06 runbooks | `breach-response.md`, `lockout.md`, `OperationsRunbookTests.cs` (2026-12-01) | `OperationsRunbookTests` | 2026-12-03 |

- .NET: the whole architecture project passed, 576 of 576 (all the classes above are in it).
- Web: `npx vitest run scripts/audit-policy.test.ts scripts/license-policy.test.ts scripts/package-check.test.ts` in `web/`: **Test Files 3 passed (3), Tests 108 passed (108)**.
- No row turned Pending: no cited test failed.
- The other 12 Done rows (CWE review, per-phase reviews, CAPEC-66, 63, 62, 112, 593, 1, authorization matrix, security headers, service worker rule, scanner traffic) cite files with no commit after 2026-11-30, so their Date stays.
- The Dependency gate row text from cb44698e (react-router 8.5.2, 14 D-127, D-129) and plan 14-42 (D-130) was kept as it is.

## Deviations from Plan

**1. [Process] Installed the locked npm packages in this fresh worktree to run the cited web tests**
- **Found during:** Task 3 date refresh.
- **What:** `npm ci --ignore-scripts` in `web/` and in `tools/openapi-gen/`. This installs exactly what the lock files name; no package was added or bumped, and `git status` stayed clean (`node_modules` is ignored).
- **First run:** `license-policy.test.ts` failed one case ("exits 1 on a stricter policy ... No packages found in this path") because `tools/openapi-gen` had no `node_modules` yet. That was missing setup, not a flake. After the second install the three files passed together (108 of 108).

**2. [Rule 1 - test] One test of my own was wrong first**
- `TheCountComesBeforeTheFirstRunNow` took step 1 ("Do only steps 1 to 3 and 6 of that list now. Its Run now and the secret delete come in step 3 here") as the first run. It now finds the row that starts with "Press Run now". Fixed before the first commit.

**3. Step 4 wording follows the repository, not only the plan**
- The plan says "the 21 Phase 11 picture sizes". `cloudinary-setup.md` and `go-live-public-site.md` step 6 say the full result is `49 exist` (21 Phase 11 sizes, 15 centre-cut sizes and 13 older ones). Step 4 names the 21 and the 15 and the `49 exist` line, so the owner is not told to stop at a line that never appears.

**4. Step 1 and step 3 split the environment list**
- `maintenance.md` "What the workflow needs in GitHub" has its own Run now (its step 4) and secret delete (step 5). Done in that order they would put a run before the count. Step 1 says to do only its steps 1 to 3 and 6, and step 3 here does its steps 4 and 5 after the count.

**5. "How to sign" names plan 14-28**
- `SecurityChecklistDocTests.TheHowToSignStepsNameEveryPlanThatFinishesAPendingRow` requires every plan named in a Pending row to be named in "How to sign". Step 1 there now reads "plan 14-28 the live setup and phone checks".

**6. Extra guard in the tests**
- `ReleaseChecklistDocTests` also fails if either new checklist row is Done without its steps (steps 1 to 3 for the key row, all six steps and D.1 to D.3 Pass for the live setup row), and if both rows are not Pending while nothing is recorded. This backs the prohibition "never mark Done without the owner's reported result".

Working-tree note: the docs in this checkout are CRLF, and some of my edits are LF. Git normalizes both to LF in the index, so the commits are clean.

## Not done on purpose (owner steps)

- None of the six steps, the three phone checks or the two checklist rows was done or marked. Every result reads "Not run" or "Pending". The owner reports results after the release deploy, and Claude records each one.

## Known Stubs

None. No code or UI changed.

## Threat model

- **T-14-71 (a live security step never done, with no record):** mitigated. Two Pending rows keep the checklist unsignable until the key move and the live steps are done (plan 14-29's signing rule).
- **T-14-72 (real addresses, accounts or secret values in the public steps):** mitigated. The steps name settings and screens only. `ReleaseChecklistDocTests` scans section 5 for emails, phone numbers and local user paths, and `SecurityChecklistDocTests` scans the checklist for private details. gitleaks ran on all three commits: "no leaks found".
- **T-14-SC (installs):** mitigated. No package added or bumped.
- No new threat surface: docs and doc tests only.

## Commits

| Hash | Message |
|---|---|
| e866da44 | feat(14-38): the release checklist lists six owner live steps in order, with result cells (R-28, 14 D-76) |
| e8c2f179 | feat(14-38): the a11y record has the real-phone photo checks D.1 to D.3 (R-28, 14 D-76) |
| 72a5357b | docs(14-38): the security checklist keeps the live steps open and its Done dates match the latest runs (R-28) |

The measured count from the plan base (cb44698e) to 72a5357b is 3. This SUMMARY is committed after them.

## Self-Check: PASSED

- FOUND: `tests/Csps.ArchitectureTests/ReleaseChecklistDocTests.cs`
- FOUND: section 5 in `docs/web/release-gates.md`, Device checks in `docs/operations/a11y-manual-passes.md`, the two Pending rows in `docs/operations/security-checklist.md`
- FOUND: commits e866da44, e8c2f179 and 72a5357b are ancestors of HEAD
