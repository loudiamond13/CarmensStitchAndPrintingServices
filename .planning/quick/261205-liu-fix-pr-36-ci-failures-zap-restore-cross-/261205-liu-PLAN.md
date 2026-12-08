---
created: 2026-12-05T15:40:37-06:00
updated: 2026-12-05T15:40:37-06:00
phase: quick-261205-liu
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  - web/package-lock.json
  - web/.npmrc
  - docs/audit-exceptions.json
  - docs/operations/security-checklist.md
  - docs/dependencies.md
  - web/scripts/commit-lint.test.ts
  - web/scripts/commit-lint.mjs
  - docs/operations/ci.md
  - tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
  - .github/workflows/zap.yml
  - .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
autonomous: true
requirements: [OPS-03, OPS-01, SEC-05]

estimate:
  tokens: 90000
  raw_tokens: 90000
  tasks: 3
  confidence: low

must_haves:
  truths:
    - "Per D-157, web/package-lock.json resolves cross-spawn to 7.1.2 only (one hoisted copy, still dev), with no overrides entry and no change to web/package.json; `npm --prefix web ls cross-spawn` shows no 7.1.0"
    - "Per D-158, docs/audit-exceptions.json accepts GHSA-c6wh-w8c3-cv3g for glob only, approved 2026-12-05 by owner, reviewBy 2026-12-14, with a reason naming 14 D-158, and the security checklist's Dependency gate row names it with that date"
    - "`npm --prefix web run audit:check` prints 'npm audit gate: no unaccepted advisories.' (it audits web/ and tools/openapi-gen/)"
    - "Per D-159, commit-lint skips exactly one commit, d1bbe4ae895894f7bcb10dfbe858585e494d02e9, matched by full id; any other commit, including another wip commit or an id that only starts the same way, still fails, and a log line with no commit id is still checked"
    - "commit-lint over origin/main..HEAD with PR_TITLE 'feat(14): hardening and release readiness' exits 0"
    - "Per D-156, the zap.yml 'migrate database' step runs `dotnet restore Csps.slnx --locked-mode` before `dotnet ef database update`, and ZapWorkflowTests pins the command and its order"
    - "D-156 to D-159 are one-line dated owner rulings in 14-CONTEXT.md after D-155, each saying D-154 does not apply, and the Reserved ruling numbers paragraph names D-160 as the next free number"
  artifacts:
    - path: web/package-lock.json
      provides: "cross-spawn 7.1.2 lock entry (D-157)"
      contains: "cross-spawn-7.1.2.tgz"
    - path: docs/audit-exceptions.json
      provides: "Owner acceptance of glob GHSA-c6wh-w8c3-cv3g (D-158)"
      contains: "GHSA-c6wh-w8c3-cv3g"
    - path: web/scripts/commit-lint.mjs
      provides: "The one listed commit, skipped by full id (D-159)"
      contains: "d1bbe4ae895894f7bcb10dfbe858585e494d02e9"
    - path: .github/workflows/zap.yml
      provides: "Locked restore before the ZAP migration (D-156)"
      contains: "dotnet restore Csps.slnx --locked-mode"
    - path: .planning/phases/14-hardening-release-readiness/14-CONTEXT.md
      provides: "Rulings D-156 to D-159 and the next free number D-160"
      contains: "**D-159 ("
  key_links:
    - from: web/scripts/audit-gate.mjs
      to: docs/audit-exceptions.json
      via: "the gate reads npmAuditExceptions and fails on any unaccepted, expired or stale advisory"
      pattern: "npmAuditExceptions"
    - from: tests/Csps.ArchitectureTests/SecurityChecklistDocTests.cs
      to: docs/operations/security-checklist.md
      via: "TheDependencyRowNamesEachAuditExceptionAndItsReviewDate needs every exception id and reviewBy in the Dependency gate row"
      pattern: "GHSA-c6wh-w8c3-cv3g"
    - from: .github/workflows/hygiene.yml
      to: web/scripts/commit-lint.mjs
      via: "the check subjects step runs the script with PR_TITLE, BASE_SHA and HEAD_SHA from env (unchanged)"
      pattern: "run: node web/scripts/commit-lint.mjs"
    - from: tests/Csps.ArchitectureTests/ZapWorkflowTests.cs
      to: .github/workflows/zap.yml
      via: "StepText(\"migrate database\") must hold the locked restore before the ef command"
      pattern: "dotnet restore Csps.slnx --locked-mode"
---

<objective>
Fix the four CI failures on pull request #36 (the Phase 14 branch) exactly as the owner ruled on 2026-12-05, and record the rulings as D-156 to D-159 in 14-CONTEXT.md.

1. ZAP job: the "migrate database" step gets a locked restore before `dotnet ef` (D-156).
2. npm audit gate: cross-spawn moves to 7.1.2 in the lock file only, cool-down waived as a security fix (D-157).
3. npm audit gate: glob GHSA-c6wh-w8c3-cv3g is accepted like the earlier glob advisories (D-158).
4. commit-lint: one exact commit, d1bbe4ae895894f7bcb10dfbe858585e494d02e9, is skipped with its reason (D-159).

These four are fixed now by the owner's direct ruling, which overrides D-154 (new findings go on the after-release list) for these items only.

Purpose: PR #36 goes green without rewriting history or widening any gate beyond what the owner approved.
Output: the edited files listed in files_modified, four commits (Task 1, Task 2, two in Task 3), and the SUMMARY.
</objective>

<execution_context>
@~/.claude/gsd-core/workflows/execute-plan.md
@~/.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@.planning/STATE.md
@./CLAUDE.md
@./.claude/CLAUDE.md
@.planning/phases/14-hardening-release-readiness/14-CONTEXT.md
@docs/audit-exceptions.json
@web/scripts/commit-lint.mjs
@web/scripts/commit-lint.test.ts
@.github/workflows/zap.yml

<owner_rules>
Subagents do not see the owner's global rules, so they are repeated here. Follow all of them.
- Test-driven: a failing test (or failing gate) first, quoted, then the fix. Zero warnings in build, lint, types and tests.
- Evidence before done: run every check named here and quote its result. Never claim a pass you did not see. If a test fails, re-run it alone before calling it flaky, and record any flake.
- No package changes beyond the approved cross-spawn 7.1.2 bump. Nothing installs silently. No new override.
- Never run a command that reads stdin (no bare `cat > file`, no `read`, no interactive prompt). Write files with the Write or Edit tool. Leave no background shell running.
- Stage files by path. Never `git add -A` or `git add .`. Before each commit run `gitleaks git --staged --redact --no-banner --config .gitleaks.toml` (gitleaks 8.30.1 is installed) and look at the staged diff for what scanners miss: real server or database names, connection strings, emails, local paths such as C:/Users/<name> (note `npm ls` prints the local web folder path: never paste its output into a tracked file), machine names. If gitleaks flags anything, stop and report; do not add an allow comment.
- Plain English in comments and docs. Minimal comments. No em dash or en dash anywhere you write (use a colon, a period or "to").
- Every markdown file you edit keeps its created stamp and gets a new updated stamp, ISO 8601 with offset (-06:00), for example 2026-12-05T16:10:00-06:00. On an edit change only the updated value.
- Commit messages: Conventional Commits with an allowed type (feat, fix, docs, style, refactor, perf, test, build, ci, chore, revert), scope `quick-261205-liu` or `14`, and the last line exactly: Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com> . Use several `-m` arguments to `git commit`, never a heredoc into stdin.
- Do not push. The orchestrator pushes.
- Shared machine: before any dotnet test run, run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Work\dev-tools\preflight.ps1 -Ports 5180,5115,7028,5199` once and wait if another project is busy. Never touch another project's processes, ports or databases.
</owner_rules>

<package_legitimacy>
The one package change (no RESEARCH.md for a quick task, so the audit sits here):

| Package | Version | Registry | License | Published | Dependencies | Status |
|---------|---------|----------|---------|-----------|--------------|--------|
| cross-spawn | 7.1.2 (from 7.1.0, already in the tree) | npmjs.com/package/cross-spawn | MIT | 2026-11-29T03:57Z (6 days old; cool-down waived as a security fix, 14 D-157) | which ^2.0.1, path-key ^3.1.0, shebang-command ^2.0.0 (the same three as 7.1.0) | [VERIFIED: npm registry, read by the planner 2026-12-05]; owner-approved by name and exact version |

It fixes GHSA-w3gc-668g-rf8f (high, affects 7.0.0 to 7.1.0, fixed in 7.1.1). It is a dev package (eslint, and foreground-child through workbox-build's glob, both ask for ^7.0.6) and never ships to the browser. `web/.npmrc` already excludes cross-spawn from `min-release-age=14` (the PR #34 waiver), so npm may resolve 7.1.2.
</package_legitimacy>

<baselines>
Read by the planner on 2026-12-05 at HEAD a26197ce:
- `npm --prefix web run audit:check` exits 1 with exactly two unaccepted advisories: cross-spawn GHSA-w3gc-668g-rf8f (high) and glob GHSA-c6wh-w8c3-cv3g (moderate). The four existing glob and minimatch acceptances print as Accepted.
- commit-lint over origin/main (d40ec3f2) to HEAD with the PR title exits 1 on exactly one subject: "wip(14-26): rescue the keyboard pass spec and the parked owner questions". The script requires real commit ids in BASE_SHA and HEAD_SHA (it refuses the literal text origin/main), so pass `$(git rev-parse origin/main)` and `$(git rev-parse HEAD)`.
- `git rev-parse d1bbe4ae` is d1bbe4ae895894f7bcb10dfbe858585e494d02e9.
- Counts at HEAD, all 0: "GHSA-c6wh-w8c3-cv3g" in docs/audit-exceptions.json, "dotnet restore Csps.slnx --locked-mode" in .github/workflows/zap.yml, the full listed id in web/scripts/commit-lint.mjs, "cross-spawn 7.1.2" in web/.npmrc and docs/dependencies.md, bullet lines starting "- **D-156 " to "- **D-159 " in 14-CONTEXT.md, "D-160" in 14-CONTEXT.md. "the next free number is" appears once in 14-CONTEXT.md.
- tools/openapi-gen/package-lock.json has no glob entry, so the one new glob acceptance covers the gate for both npm folders.
- actionlint and zizmor are not installed locally; hygiene.yml runs the pinned actionlint on the pull request.
</baselines>
</context>

<tasks>

<task type="tracer" tdd="true">
  <name>Task 1: Audit gate green end to end: cross-spawn 7.1.2 and the glob GHSA-c6wh-w8c3-cv3g acceptance (D-157, D-158)</name>
  <files>web/package-lock.json, web/.npmrc, docs/audit-exceptions.json, docs/operations/security-checklist.md, docs/dependencies.md</files>
  <precondition>`npm --prefix web view cross-spawn@7.1.2 version license deprecated dependencies` prints version 7.1.2, license MIT, no deprecated value and the same three dependencies as the package_legitimacy table; web/node_modules is installed (`npm --prefix web ls cross-spawn` answers). If either differs, stop and report.</precondition>
  <behavior>
    - RED 1: `npm --prefix web run audit:check` exits 1 naming cross-spawn GHSA-w3gc-668g-rf8f and glob GHSA-c6wh-w8c3-cv3g (quote both lines).
    - After the lock bump the gate names only glob GHSA-c6wh-w8c3-cv3g.
    - RED 2: after the exception is added, `SecurityChecklistDocTests.TheDependencyRowNamesEachAuditExceptionAndItsReviewDate` fails because the checklist row does not name GHSA-c6wh-w8c3-cv3g (quote the failure).
    - GREEN: the gate prints "npm audit gate: no unaccepted advisories."; scripts/audit-policy.test.ts passes (its committed-file checks need "D-" with the phase before it in the reason); SecurityChecklistDocTests passes; the license and notices gates pass.
  </behavior>
  <action>
1. Run the preflight from owner_rules once. Run `npm --prefix web run audit:check` and quote RED 1.

2. Per D-157, move cross-spawn in the lock file only: `npm --prefix web update cross-spawn --ignore-scripts`. Do not add an overrides entry (the owner prefers none) and do not touch web/package.json. Then check: `git status --short` lists only web/package-lock.json; `git diff web/package-lock.json` changes only the version, resolved and integrity lines of the "node_modules/cross-spawn" entry (7.1.2 has the same three dependencies); `npm --prefix web ls cross-spawn` shows 7.1.2 under eslint and deduped under foreground-child. If npm changes anything else (another package, package.json, the lock layout), restore the lock with `git checkout -- web/package-lock.json`, then set only those three fields of that one entry by hand from `npm --prefix web view cross-spawn@7.1.2 dist.tarball dist.integrity`, and prove the lock installs with `npm --prefix web ci --ignore-scripts`. If that still moves another package, stop and report: only cross-spawn is approved.

3. In web/.npmrc keep the line `min-release-age-exclude[]=cross-spawn` and replace only the two comment lines above it with a comment in the same style as its neighbours (wrapped near 120 characters) saying: security fixes GHSA-ghv9-86vm-4v8m (critical, owner-approved 2026-12-02, PR #34) and GHSA-w3gc-668g-rf8f (high, owner-approved 2026-12-05, 14 D-157): cross-spawn 7.1.2, moved only in the lock file (eslint and foreground-child ask for ^7.0.6). Ages out of the cool-down on 2026-12-13.

4. Re-run the gate and quote that only glob GHSA-c6wh-w8c3-cv3g is left. Run `npm --prefix web ls glob` and `npm --prefix tools/openapi-gen ls glob` to confirm the copies (expected: glob 11.1.0 through vite-plugin-pwa and workbox-build, glob 13.0.6 through the lint and license tools, none in tools/openapi-gen). Do not paste their output (it holds a local path) into any file.

5. Per D-158, append one entry to the npmAuditExceptions array in docs/audit-exceptions.json, in the same field order and one-line packages style as the others: id GHSA-c6wh-w8c3-cv3g; packages ["glob"]; approved 2026-12-05; approvedBy owner; reviewBy 2026-12-14; reason (adjust the parent names only if step 4 showed otherwise): "Moderate. An absolute ignore pattern is skipped when the root or working folder path contains braces. glob 11.1.0 (workbox-build through vite-plugin-pwa) and glob 13.0.6 (the lint and license tools) run only at build time on this project's own folders, which have no braces, and never ship to the browser. The only fix is glob 14.0.6, a major version the tools do not support yet, the same case as GHSA-qxr8-q827-836c. Accepted by owner ruling 14 D-158 (2026-12-05, PR #36) to the same review date." The review date mirrors GHSA-qxr8-q827-836c, the glob acceptance with the same fix version, so both are reviewed on the same day (planner choice under the owner's "mirror the existing glob acceptances"; D-158 records it). Re-run the gate: it must print "npm audit gate: no unaccepted advisories." (a stale or unmatched entry would fail it).

6. Run `dotnet test --project tests/Csps.ArchitectureTests --filter-class *SecurityChecklistDocTests` and quote RED 2 (the Dependency gate row lacks the new id).

7. In docs/operations/security-checklist.md, in the "Dependency gate" row, add right after the sentence that ends "accepted by 14 D-126 with a review date of 2026-12-14." the sentence: "GHSA-c6wh-w8c3-cv3g (glob), accepted by 14 D-158 with a review date of 2026-12-14." Change that row's date cell from 2026-12-03 to 2026-12-05 (the row was re-checked today). Change only the file's Updated stamp. Re-run SecurityChecklistDocTests: green.

8. In docs/dependencies.md add one paragraph right after the paragraph that starts "On the Phase 14 branch, **terser 5.51.3**", in the same plain style: "On the same branch (PR #36), **cross-spawn 7.1.2** (eslint and the build's workbox-build glob, never shipped) moves in the lock file only for GHSA-w3gc-668g-rf8f (high). It was 6 days old, so the owner waived the rest of the cool-down as a security fix (14 D-157, owner, 2026-12-05), and the cross-spawn waiver in `web/.npmrc` now names 7.1.2. The new glob advisory GHSA-c6wh-w8c3-cv3g (moderate) is accepted to 2026-12-14, the same case as GHSA-qxr8-q827-836c (14 D-158)." Leave the PR #34 bullet about cross-spawn 7.1.0 as it is (it is history). Change only the Updated stamp.

9. GREEN runs, quote each: `npm --prefix web run audit:check`; `npm --prefix web run test -- --run scripts/audit-policy.test.ts`; `dotnet test --project tests/Csps.ArchitectureTests --filter-class *SecurityChecklistDocTests`; `npm --prefix web run license:check`; `npm --prefix web run notices:check` (if notices:check reports a cross-spawn change, regenerate with `npm --prefix web run notices`, add that file to this commit and say so in the SUMMARY).

10. Stage by path the five files (plus the notices file only if step 9 needed it). Run gitleaks on the staged change. Check that no added line has a long dash: `git diff --cached -U0 | perl -ne 'print if /^\+.*\xE2\x80[\x93\x94]/' | wc -l` must print 0. Commit: `fix(quick-261205-liu): move cross-spawn to 7.1.2 and accept glob GHSA-c6wh-w8c3-cv3g`, a body line naming 14 D-157 and 14 D-158 (PR #36 audit gate), and the Co-Authored-By line.
  </action>
  <verify>
    <automated>npm --prefix web run audit:check && npm --prefix web run test -- --run scripts/audit-policy.test.ts && dotnet test --project tests/Csps.ArchitectureTests --filter-class *SecurityChecklistDocTests</automated>
  </verify>
  <done>Both RED states were quoted. The gate prints "npm audit gate: no unaccepted advisories."; audit-policy and SecurityChecklistDocTests pass; license and notices gates pass. `npm --prefix web ls cross-spawn` shows only 7.1.2; `git diff HEAD~1 -- web/package.json` is empty; the lock diff touches only the cross-spawn entry. `grep -c GHSA-c6wh-w8c3-cv3g docs/audit-exceptions.json` prints 1 (baseline 0), `grep -c "cross-spawn 7.1.2" web/.npmrc` prints 1 (baseline 0), `grep -c "cross-spawn 7.1.2" docs/dependencies.md` prints 1 (baseline 0). One commit, staged by path, gitleaks clean, no long dash added.</done>
</task>

<task type="auto" tdd="true">
  <name>Task 2: commit-lint skips the one owner-listed commit by full id (D-159)</name>
  <files>web/scripts/commit-lint.test.ts, web/scripts/commit-lint.mjs, docs/operations/ci.md</files>
  <behavior>
    - Test A: the exported LISTED_COMMITS list is frozen and holds exactly one entry: sha "d1bbe4ae895894f7bcb10dfbe858585e494d02e9" with a reason that contains "14 D-159".
    - Test B: a range holding that full id with its real subject "wip(14-26): rescue the keyboard pass spec and the parked owner questions" plus one good commit exits 0, prints no error, and logs a skip line that names d1bbe4ae and 14 D-159.
    - Test C: the same wip subject under any other full 40-character id exits 1, and the error names the subject and the type "wip".
    - Test D: an id that shares the listed id's first 39 characters but differs in the last one exits 1 (exact full-id match only, never a prefix).
    - Test E: a log line with no leading commit id (for example "wip: x") is checked as a whole subject and exits 1, so a format surprise can never skip a commit.
    - Existing tests keep their meaning: git now runs with args log, --no-merges, --format=%H %s, base..head; the fixtures carry a 40-character id before each subject; the "2 commit subjects" log, the offender listing (title included, good subjects not listed), the exit 2 cases and the empty range case still hold.
  </behavior>
  <action>
1. Test first, per D-159. In web/scripts/commit-lint.test.ts import LISTED_COMMITS with the existing imports, add Tests A to E in a new describe block (for example "the owner-listed commit (14 D-159)"), and change the existing main tests: the expected git args become log, --no-merges, the format string "%H %s" (as one argument "--format=%H %s"), and the range; every stdout fixture line gets a distinct 40-character hex id and one space before its subject (a small helper that builds such lines keeps it short). Add one line to the file's header comment: one commit the owner listed by full id is skipped (14 D-159). Run `npm --prefix web run test -- --run scripts/commit-lint.test.ts` and quote the failures (the new tests and the changed args fail on the current script).

2. Implement in web/scripts/commit-lint.mjs:
   - Export LISTED_COMMITS: a frozen array of frozen objects with fields sha and reason, holding exactly one entry: sha "d1bbe4ae895894f7bcb10dfbe858585e494d02e9", reason "14 D-159 (owner, 2026-12-05): the pull request is squash-merged, so only its title lands on main, and the branch history is not rewritten." Add a JSDoc type for it (the file is @ts-check). Do not name it with the words key, token or secret (gitleaks keywords).
   - Change the git log format argument to "--format=%H %s". Split each non-empty output line with a regex that takes a leading 40- or 64-character hex id, one space, then the subject. A line that does not match keeps its whole text as the subject and has no id, so it is always checked (fail closed).
   - Compare ids case-insensitively against the listed shas by exact full match only. A listed commit is not checked; log one line for it, for example: commit-lint: skipped listed commit d1bbe4ae "<subject>": <reason>. Every other commit is checked as before. The PR title is never skipped.
   - Offender lines may show the first 8 characters of the id after the word commit; keep the subject and reason in the message as today.
   - The success line keeps "the PR title and N commit subjects follow Conventional Commits", where N counts checked commits, and adds ", 1 listed commit skipped" (or the number) only when a commit was skipped.
   - Add one short sentence to the header comment about the listed-commit exception. Keep Node built-ins only (the CI job runs this file without npm ci). Inputs still come only from env.

3. Run the test file again: all green, quote the count. Then run the real range check and quote it: `git fetch origin main` (read only), then `BASE_SHA=$(git rev-parse origin/main) HEAD_SHA=$(git rev-parse HEAD) PR_TITLE="feat(14): hardening and release readiness" node web/scripts/commit-lint.mjs` must exit 0 and log the skip line for d1bbe4ae.

4. In docs/operations/ci.md, in the table row for the step named check subjects, add one sentence to its description cell: "It skips only a commit listed by full id in the script with an owner ruling (today one, 14 D-159)." Change only the Updated stamp.

5. Zero warnings: `npm --prefix web run lint`, `npm --prefix web run typecheck` and `npm --prefix web run format:check` must pass; quote each.

6. Stage the three files by path, run gitleaks on the staged change, run the long dash check from Task 1 step 10 (must print 0), and commit: `fix(quick-261205-liu): let commit-lint skip the one owner-listed commit`, a body line naming 14 D-159 (PR #36 is squash-merged; no history rewrite), and the Co-Authored-By line.
  </action>
  <verify>
    <automated>npm --prefix web run test -- --run scripts/commit-lint.test.ts && BASE_SHA=$(git rev-parse origin/main) HEAD_SHA=$(git rev-parse HEAD) PR_TITLE="feat(14): hardening and release readiness" node web/scripts/commit-lint.mjs</automated>
  </verify>
  <done>The new and changed tests were quoted failing, then the whole file green. The real range check exits 0 and logs one skip line for d1bbe4ae; another wip commit and a near-match id fail in the tests. `grep -c d1bbe4ae895894f7bcb10dfbe858585e494d02e9 web/scripts/commit-lint.mjs` prints 1 (baseline 0). Lint, typecheck and format:check pass with zero warnings. hygiene.yml is unchanged. One commit, staged by path, gitleaks clean, no long dash added.</done>
</task>

<task type="auto" tdd="true">
  <name>Task 3: Locked restore before the ZAP migration (D-156) and the rulings D-156 to D-159 in 14-CONTEXT.md</name>
  <files>tests/Csps.ArchitectureTests/ZapWorkflowTests.cs, .github/workflows/zap.yml, .planning/phases/14-hardening-release-readiness/14-CONTEXT.md</files>
  <behavior>
    - RED: `ZapWorkflowTests.TheDatabaseIsCspsZapOnTheLoopbackContainerAndNeverMigratedAtStartup` fails because the "migrate database" step has no `dotnet restore Csps.slnx --locked-mode`.
    - GREEN: the step holds the restore, and the restore comes before `dotnet ef database update` in the step text. ZapWorkflowTests and CiWorkflowTests pass.
    - After the rulings are written, the whole architecture test project passes (SecurityChecklistDocTests reads each ruling bullet in 14-CONTEXT.md and needs one line per id with "(owner, YYYY-MM-DD)").
  </behavior>
  <action>
1. Test first, per D-156. In tests/Csps.ArchitectureTests/ZapWorkflowTests.cs, in TheDatabaseIsCspsZapOnTheLoopbackContainerAndNeverMigratedAtStartup, after the existing migrate assertions, add: the migrate text should contain "dotnet restore Csps.slnx --locked-mode"; and the ordinal index of that text should be less than the ordinal index of "dotnet ef database update", with the message "dotnet ef reads the restored project files, so the locked restore runs first (14 D-156)." Run `dotnet test --project tests/Csps.ArchitectureTests --filter-class *ZapWorkflowTests` and quote the failure.

2. In .github/workflows/zap.yml, step "migrate database": add `dotnet restore Csps.slnx --locked-mode` as the first command after `set -eu`, before `dotnet tool restore` and the ef command. It is the same command as ci.yml's "1 restore (locked)" step and codeql.yml (proven on ubuntu), and it restores Server, Infrastructure and the two tools the later steps build. Extend the comment above the step with one short sentence: a locked restore runs first, because dotnet ef needs the restored project files (14 D-156). Change no other step: publish release, build mailbox tool and bootstrap manager restore on their own and find the packages in place (CI=true keeps restores locked through Directory.Build.props). Optional local sanity, quote if run: `dotnet restore Csps.slnx --locked-mode` exits 0 (it writes only obj/ folders). Do not run dotnet ef against any database: the real migration is proven by the ZAP job in CI after the orchestrator pushes (zap.yml is in its own pull_request paths, so the change triggers it).

3. Run `dotnet test --project tests/Csps.ArchitectureTests --filter-class *ZapWorkflowTests` and `dotnet test --project tests/Csps.ArchitectureTests --filter-class *CiWorkflowTests`: both green, quote counts. Run `command -v actionlint`; if found, run `actionlint .github/workflows/zap.yml` and quote it; if not, record "actionlint not installed locally; hygiene.yml's pinned actionlint checks zap.yml on the pull request". Never download it here.

4. Stage the test and zap.yml by path, gitleaks, long dash check (0), and commit: `ci(quick-261205-liu): restore the solution before the ZAP migration`, a body line naming 14 D-156 (NETSDK1004 on the first ZAP run, PR #36), and the Co-Authored-By line.

5. In .planning/phases/14-hardening-release-readiness/14-CONTEXT.md, insert four bullets right after the D-155 bullet and before the "### Reserved ruling numbers" heading. Each bullet is one line, starts with "- **D-15x (", and ends with "(owner, 2026-12-05)". Use this text (backticks as shown are markdown code marks):
   - D-156: "- **D-156 (PR #36 CI, ZAP migrate step):** the ZAP job's \"migrate database\" step runs `dotnet restore Csps.slnx --locked-mode` (the same locked restore as CI's restore step) before `dotnet tool restore` and `dotnet ef database update`. The first ZAP run, on PR #36, failed with NETSDK1004 because no step had restored the projects. `ZapWorkflowTests` pins the restore and its order; a full run needs SQL, so CI proves it after the push. Fixed now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)"
   - D-157: "- **D-157 (PR #36 CI, cross-spawn):** cross-spawn moves from 7.1.0 to 7.1.2 in `web/package-lock.json` only, with no override (eslint and foreground-child, through workbox-build's glob, ask for ^7.0.6), to fix GHSA-w3gc-668g-rf8f (high, command injection on Windows, affects 7.0.0 to 7.1.0). 7.1.2 is MIT and was published 2026-11-29, so the owner waived the rest of the 14-day cool-down as a security fix; the cross-spawn waiver in `web/.npmrc` names 7.1.2 and ages out on 2026-12-13. It is a dev tool part and never ships. Fixed now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)"
   - D-158: "- **D-158 (PR #36 CI, glob):** glob GHSA-c6wh-w8c3-cv3g (moderate: an absolute ignore pattern is skipped when the root or working folder path contains braces) is accepted to 2026-12-14 in `docs/audit-exceptions.json`. The copies are glob 11.1.0 (vite-plugin-pwa through workbox-build) and 13.0.6 (the lint and license tools), used at build time only on this project's own folders; the only fix is glob 14.0.6, a major version those tools do not support yet. The review date matches GHSA-qxr8-q827-836c, which has the same fix (D-126). `tools/openapi-gen` has no glob. The security checklist's Dependency gate row names it. Accepted now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)"
   - D-159: "- **D-159 (PR #36 CI, commit-lint):** `web/scripts/commit-lint.mjs` skips exactly one commit, listed by its full id d1bbe4ae895894f7bcb10dfbe858585e494d02e9 (\"wip(14-26): rescue the keyboard pass spec and the parked owner questions\"), with the reason in the script: the pull request is squash-merged, so only its title lands on main, and the branch history is not rewritten. Every other commit, including any other `wip` commit, is still checked; `commit-lint.test.ts` proves both sides. Fixed now by the owner's direct ruling, so D-154 does not apply. (owner, 2026-12-05)"
   If Task 1 step 4 showed different glob parents, use those in D-158.

6. In the same file, in the "Reserved ruling numbers" paragraph, replace its closing clause that names the next free number (today D-156) with: "**D-156** to **D-159** (the ZAP restore, cross-spawn 7.1.2, the glob GHSA-c6wh-w8c3-cv3g acceptance and the one listed commit-lint commit) came from the PR #36 CI failures (quick 261205-liu, owner, 2026-12-05, written above); the next free number is **D-160**." Keep "Never reuse these numbers." after it. Plan 14-28 reads its ruling numbers from this paragraph, so it will start at D-160. Change only the file's Updated stamp. Leave 14-VERIFICATION.md as it is (a dated record).

7. Run the whole architecture project: `dotnet test --project tests/Csps.ArchitectureTests`, quote the pass count (it covers SecurityChecklistDocTests reading the new bullets, DependencyRegistryTests and the workflow tests).

8. Stage 14-CONTEXT.md by path, gitleaks, long dash check (0), commit: `docs(14): rulings D-156 to D-159 for the PR #36 CI fixes` with the Co-Authored-By line.

9. Final checks, quote each: the real commit-lint range check from Task 2 step 3 (now covering all four new commits) exits 0; `npm --prefix web run audit:check` still prints no unaccepted advisories; `git status --short` shows nothing staged or modified that this plan owns; no background shell is left running.
  </action>
  <verify>
    <automated>dotnet test --project tests/Csps.ArchitectureTests --filter-class *ZapWorkflowTests && dotnet test --project tests/Csps.ArchitectureTests</automated>
  </verify>
  <done>The new ZAP assertion was quoted failing, then ZapWorkflowTests, CiWorkflowTests and the whole architecture project pass. `grep -c "dotnet restore Csps.slnx --locked-mode" .github/workflows/zap.yml` prints 1 (baseline 0). In 14-CONTEXT.md `grep -c '^- \*\*D-15[6-9] (' ` prints 4 (baseline 0), `grep -c 'the next free number is \*\*D-160\*\*'` prints 1 (baseline 0) and `grep -o 'the next free number is' | wc -l` still prints 1; only the Updated stamp moved in the header. actionlint result or its absence is recorded. Two commits, staged by path, gitleaks clean, no long dash added. Nothing pushed.</done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| npm registry to web/package-lock.json | A new package version enters the build and lint toolchain |
| pull request commits to the commit-lint gate | A listed exception could let unchecked commit subjects through |
| CI runner to NuGet | The ZAP job now restores packages before migrating its throwaway database |
| working tree to a public repository | Commits may carry secrets, local paths or infrastructure names |

## STRIDE Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-liu-01 | Elevation of privilege | web/scripts/commit-lint.mjs listed commit (D-159) | medium | mitigate | Exact, case-insensitive full-id match against a frozen one-entry list; Tests C and D prove another wip commit and a near-match id still fail; Test E proves a line without an id is still checked; the PR title is never skipped. |
| T-liu-02 | Tampering | cross-spawn 7.1.2 in web/package-lock.json (D-157) | high | mitigate | Owner-approved exact version; registry integrity hash in the lock; the diff is checked to touch only the one entry; ignore-scripts stays on; the audit, license and notices gates run green. |
| T-liu-03 | Tampering | glob GHSA-c6wh-w8c3-cv3g acceptance (D-158) | low | accept | Build-time only on the project's own folders, which have no braces; never shipped; the gate fails after 2026-12-14, which forces a new owner review. |
| T-liu-04 | Tampering | zap.yml NuGet restore (D-156) | low | mitigate | `--locked-mode` refuses any version not in the committed packages.lock.json files, the same as ci.yml; ZapWorkflowTests pins the command. |
| T-liu-05 | Information disclosure | the four commits | medium | mitigate | gitleaks on every staged change plus a manual scan for server and database names, emails, machine names and local user paths; `npm ls` output (it prints the local folder path) is never pasted into tracked files; files are staged by path. |
| T-liu-SC | Tampering | npm installs | high | mitigate | Package legitimacy table above: cross-spawn 7.1.2 is [VERIFIED: npm registry, 2026-12-05] and owner-approved by name and exact version (14 D-157); the Task 1 precondition re-reads the registry before the change; no other package may move, and the executor stops and reports if one does. No blocking checkpoint is added because the package is verified, not assumed, and the owner already gave the yes for this exact version. |
</threat_model>

<verification>
Quote every result in the SUMMARY:
- `npm --prefix web run audit:check` prints "npm audit gate: no unaccepted advisories."
- `npm --prefix web run test -- --run scripts/commit-lint.test.ts scripts/audit-policy.test.ts` passes.
- `BASE_SHA=$(git rev-parse origin/main) HEAD_SHA=$(git rev-parse HEAD) PR_TITLE="feat(14): hardening and release readiness" node web/scripts/commit-lint.mjs` exits 0 with one skip line for d1bbe4ae.
- `dotnet test --project tests/Csps.ArchitectureTests` passes (ZapWorkflowTests, CiWorkflowTests, SecurityChecklistDocTests included).
- `npm --prefix web run lint`, `typecheck`, `format:check`, `license:check` and `notices:check` pass with zero warnings.
- actionlint on zap.yml, or the recorded note that it is not installed locally.
- Not verified locally, by design: a full `dotnet ef database update` (needs SQL). The ZAP job proves it on PR #36 after the orchestrator pushes. If a later ZAP step fails there, it is a new finding for the orchestrator, not part of this plan.
</verification>

<success_criteria>
- All four PR #36 CI failures have a fix exactly as the owner ruled (D-156 to D-159), with no package change beyond cross-spawn 7.1.2, no override, no history rewrite and no wider gate.
- Each fix was preceded by a quoted failing test or failing gate.
- D-156 to D-159 are dated owner rulings in 14-CONTEXT.md, each saying D-154 does not apply, and D-160 is the next free number.
- Four commits, each Conventional with an allowed type, staged by path, gitleaks clean, ending with the Co-Authored-By line. Nothing pushed. No background shell left running.
</success_criteria>

<output>
Create `.planning/quick/261205-liu-fix-pr-36-ci-failures-zap-restore-cross-/261205-liu-SUMMARY.md` with created and updated stamps (ISO 8601, -06:00), the quoted RED and GREEN results, the commit ids, the actionlint note, and the post-push CI check the orchestrator still owes (the ZAP job on PR #36).
</output>
