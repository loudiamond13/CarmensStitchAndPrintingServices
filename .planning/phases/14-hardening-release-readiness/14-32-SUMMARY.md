---
phase: 14-hardening-release-readiness
plan: 32
subsystem: dependencies, nuget
tags: [nuget, central-package-management, lock-files, sec-05, r-27, d-75]
created: "2026-12-01T18:21:00-06:00"
updated: "2026-12-01T18:21:00-06:00"
requires:
  - phase: 14-hardening-release-readiness
    provides: "14-10 review pack R-27 and ruling 14 D-75 (pin Newtonsoft.Json 13.0.4 centrally, exact-version check shown first)"
provides:
  - "Newtonsoft.Json 13.0.4 pinned once in Directory.Packages.props, so every project, test and tool resolves the app's version"
  - "A complete Newtonsoft.Json 13.0.4 entry in docs/dependencies.json"
  - "The exact-version check and the owner's answer in 14-RESEARCH.md (Gap plan 14-32 block)"
affects: []
actuals:
  tokens: 6551
  tasks: 2
  commits: 4
plan_head_before: 74bf1df58e997f48b6f1078bbc3cd1733209a0f4
plan_head_after: 876869c7a82b1d3c8d0b860940e28abe3950dde7
tech-stack:
  added: []
  patterns:
    - "A transitive package gets one PackageVersion line (CentralPackageTransitivePinningEnabled) plus a registry entry; the lock files then record it as CentralTransitive"
    - "A restore that follows a pin is checked entry by entry: every lock-file package other than the pinned one must stay identical"
key-files:
  created: []
  modified:
    - Directory.Packages.props
    - docs/dependencies.json
    - docs/dependencies.md
    - .planning/phases/14-hardening-release-readiness/14-RESEARCH.md
    - src/Csps.Infrastructure/packages.lock.json
    - src/Csps.Server/packages.lock.json
    - tests/Csps.ArchitectureTests/packages.lock.json
    - tests/Csps.CiMailbox.Tests/packages.lock.json
    - tests/Csps.Infrastructure.IntegrationTests/packages.lock.json
    - tests/Csps.LegacyFitCheck.Tests/packages.lock.json
    - tests/Csps.Server.IntegrationTests/packages.lock.json
    - tests/Csps.Testing/packages.lock.json
    - tools/Csps.BootstrapManager/packages.lock.json
    - tools/Csps.CiMailbox/packages.lock.json
    - tools/Csps.CloudinarySetup/packages.lock.json
    - tools/Csps.DevSeed/packages.lock.json
    - tools/Csps.EmailPreview/packages.lock.json
    - tools/Csps.LegacyFitCheck/packages.lock.json
key-decisions:
  - "14 D-75 (owner, 2026-12-01, package gate answer): \"Yes, pin 13.0.4 (Recommended)\", option-a, relayed by the phase orchestrator. It matches D-75 as ruled, so no new ruling number"
requirements-completed: []
duration: 15min
completed: 2026-12-01
status: complete
---

# Phase 14 Plan 32: One Newtonsoft.Json version, 13.0.4, in every project Summary

*Created: 2026-12-01T18:21:00-06:00 · Updated: 2026-12-01T18:21:00-06:00*

**Newtonsoft.Json 13.0.4 is pinned once in `Directory.Packages.props`, so the tests and tools now use the same version as the live app. The registry has its entry, and the restore changed nothing but that one package.**

## Performance

- Executor time: about 15 minutes (the package gate wait is not counted)
- Tasks: 2 of 2
- Files changed: 18 (14 lock files, 4 config and docs files)

## What was done

1. **Package gate (Task 1).** I checked Newtonsoft.Json 13.0.4 as an exact version, from public sources and read-only. Findings:
   - Published 2025-09-16, so 441 days old.
   - MIT license, not deprecated.
   - No advisory covers 13.0.4. The only advisory, CVE-2024-21907, covers versions before 13.0.1.
   - The 13.0.4 issues either do not touch this app, or (#3080) are now caught by the tests too.

   The findings are in the "Gap plan 14-32: Newtonsoft.Json 13.0.4" block of `14-RESEARCH.md`. I returned the checkpoint, and nothing changed before the answer.
2. **Owner's answer (D-75).** On 2026-12-01 the owner answered "Yes, pin 13.0.4 (Recommended)", option-a. The phase orchestrator relayed it, and it is recorded in the RESEARCH block under D-75. No new ruling number was needed.
3. **Pin and registry (Task 2, RED to GREEN).**
   - Added the `PackageVersion` line, and `DependencyRegistryTests` failed (RED).
   - Added the registry entry, and the tests passed (GREEN).
   - Rewrote the `docs/dependencies.md` sentence: every project uses 13.0.4.
4. **Restore.** Ran `dotnet restore Csps.slnx --force-evaluate`. Every project, including all tools, is in `Csps.slnx`. I checked the lock-file diff entry by entry: only Newtonsoft.Json changed.
5. **Notices.** `New-ThirdPartyNotices.ps1` passed the license gate. It rewrote `THIRD-PARTY-NOTICES.md` with no content change (line endings only), so the file was put back.

## Lock-file diff (restore commit 876869c7)

`git show --stat 876869c7` lists only the 14 lock files (84 insertions, 70 deletions). These are the counts of the changed lines in that commit (closing braces left out):

```
14 - "Newtonsoft.Json": {          14 + "Newtonsoft.Json": {
14 - "type": "Transitive",         14 + "type": "CentralTransitive",
11 - "resolved": "13.0.3",          14 + "requested": "[13.0.4, )",
 3 - "resolved": "13.0.4",          14 + "resolved": "13.0.4",
11 - "contentHash": "HrC5BX...zQ=="  14 + "contentHash": "pdgNNM...6A=="
 3 - "contentHash": "pdgNNM...6A=="
```

- **11 lock files move from 13.0.3 to 13.0.4:**
  - tests: CiMailbox.Tests, Infrastructure.IntegrationTests, LegacyFitCheck.Tests, Server.IntegrationTests, Testing
  - tools: BootstrapManager, CiMailbox, CloudinarySetup, DevSeed, EmailPreview, LegacyFitCheck
- **3 lock files change the type only:** Infrastructure, Server and ArchitectureTests were already on 13.0.4.
- **Content hash:** the new hash is the same 13.0.4 hash the live app already used.
- **Check script:** the entry-by-entry check (`lockdiff.py`, from d580c353 to 876869c7) found 20 lock files, 14 changed, 14 Newtonsoft.Json entry changes, and **0 other changes**.

## Evidence (quoted)

- RED (pin only): `failed ... RepositoryRegistryCoversEveryPinWithACompleteEntry ["Newtonsoft.Json 13.0.4 (PackageVersion) has no registry entry."]`, total 76, failed 2, succeeded 74.
- GREEN: `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*DependencyRegistryTests"`: total 76, failed 0, succeeded 76, skipped 0.
- Whole architecture project: total 508, succeeded 508, skipped 0.
- Cloudinary JSON tests on 13.0.4 (`CloudinaryImageStorageTests`, `CloudinarySetupCommandTests`): total 52, succeeded 52, skipped 0.
- `dotnet build Csps.slnx -warnaserror -tl:off`: Build succeeded, 0 Warning(s), 0 Error(s).
- Plan check script: `Newtonsoft.Json 13.0.4 in 14 entries`, exit 0.
- License gate: "License gate passed: every package uses an allowed license or an owner-approved exception." It wrote 89 packages, the same content as before.
- Acceptance greps:
  - the `Include="Newtonsoft.Json" Version="13.0.4"` count in Directory.Packages.props is 1;
  - the `"id": "Newtonsoft.Json"` count in docs/dependencies.json is 1;
  - the `13.0.3` count in docs/dependencies.md is 0.
- Preflight before the test runs: ports 5180, 5115, 7028 and 5199 were free, with no dev or test processes.

## Task commits

| Task | Commit | Message |
|------|--------|---------|
| 1 | c38dfacc | docs(14-32): exact-version check for Newtonsoft.Json 13.0.4 (R-27, D-75) |
| 1 (answer) | 37954989 | docs(14-32): record the owner's yes to pin Newtonsoft.Json 13.0.4 (D-75) |
| 2 | d580c353 | chore(14-32): pin Newtonsoft.Json 13.0.4 centrally with its registry entry (D-75) |
| 2 (restore) | 876869c7 | chore(14-32): restore lock files with Newtonsoft.Json 13.0.4 everywhere (D-75) |

## Deviations from Plan

1. **[Rule 3 - Blocking] PowerShell 7 is not installed on this machine.**
   - The plan runs `pwsh -NoProfile -File tools/scripts/New-ThirdPartyNotices.ps1`, and `pwsh` is not on the machine.
   - I ran the same script with Windows PowerShell 5.1 instead (`powershell -NoProfile -ExecutionPolicy Bypass -File ...`). The script header says it supports 5.1.
   - CI still uses pwsh.
2. **[Rule 1 - Bug] The notices script left a line-ending-only change.**
   - Git showed `THIRD-PARTY-NOTICES.md` as modified, but `git diff` was empty.
   - The plan says to keep the file only if it changed, so I put it back with `git checkout -- THIRD-PARTY-NOTICES.md`.
3. **14 lock files changed, not "about 12".** This was expected and shown to the owner at the gate: 3 lock files that were already on 13.0.4 change their type only.
4. **The RED step has no commit of its own.** A commit holding the pin without its registry entry would fail the build at that commit. The RED output is quoted above instead. The RED artifact is a config line, not a test file, and the plan is `type: execute`.
5. **The root-pin script was blocked.** The session's auto-mode safety check refused to run `p14-root-pin.sh`. I ran its checks as plain git commands before each commit: the top level is the p14 worktree, the branch is `gsd/phase-14-hardening-release-readiness`, and the git dir is `.git/worktrees/p14`.
6. **The owner's yes came through the phase orchestrator,** not straight to the executor. It is recorded as relayed.

## Items for the owner and later plans

- **Bug #3080 has no stable fix yet.** In rare cases, putting a JSON null into a property throws in 13.0.4. The fix is only in 13.0.5-beta1, which is a test release. When a stable 13.0.5 ships and is 14 days old, it is a candidate for a later bump; that needs the owner's yes. Our tests now run the same version the app ships.

## Known Stubs

None.

## Threat Flags

None. T-14-59 is handled: the restore diff was checked entry by entry, and no other package moved. T-14-SC is handled: the exact-version check came first, there was a blocking owner gate, and NuGetAudit stays an error. The `-warnaserror` build passed.

## Self-Check: PASSED

- Files: Directory.Packages.props, docs/dependencies.json, docs/dependencies.md and this SUMMARY are all present.
- Commits: c38dfacc, 37954989, d580c353 and 876869c7 are all in HEAD's history.
