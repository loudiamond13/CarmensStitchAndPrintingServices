---
quick_id: 261210-idp
created: 2026-12-10T13:40:00-06:00
updated: 2026-12-10T13:40:00-06:00
mode: quick
---

# Quick 261210-idp: handle Dependabot PRs 40, 41, 42 and 46

Owner rulings (2026-12-10) are recorded in `.planning/STATE.md` under [Deps]. Planned and run inline by the orchestrator: the work spans two branches (PR 40's own branch and a new update branch) and closes and merges pull requests, which a single executor run does not cover.

## Task 1: PR 40, approve four action updates

- files: `tests/Csps.ArchitectureTests/{CiWorkflowTests,HygieneWorkflowTests,SecurityWorkflowTests}.cs`, `docs/dependencies.json`, `docs/dependencies.md`
- action: on PR 40's branch (main merged in), move the approved pins to codeql-action v4.39.5, zizmor-action v0.9.2 and dependency-review-action v5.0.1; add an owner approval entry and update the action rows.
- verify: `dotnet test --project tests/Csps.ArchitectureTests` passes; PR 40 CI green.

## Task 2: one update PR with 9 npm and 6 NuGet updates

- files: `web/package.json`, `web/package-lock.json`, `web/.npmrc`, `web/THIRD-PARTY-NOTICES.txt`, `Directory.Packages.props`, `.config/dotnet-tools.json`, `**/packages.lock.json`, `THIRD-PARTY-NOTICES.md`, `docs/dependencies.json`, `docs/dependencies.md`, `.planning/STATE.md`
- action: install the 9 web versions exactly; bump the 4 NuGet packages and 2 tools; `dotnet restore --force-evaluate`; regenerate both notices files; update the registry entries and add an owner approval.
- verify: `npm run verify`, `npm run audit:check`, `dotnet build` with 0 warnings, Domain, Application, Architecture and Server integration tests, `New-ThirdPartyNotices.ps1` license gate; PR CI green.

## Task 3: close and merge

- action: close PRs 41, 42 and 46 with a note pointing at the update PR; merge PR 40 and the update PR with `tools/scripts/Merge-PullRequest.ps1` once every check passes (owner: "Merge when green").
- done: no open Dependabot PRs; main holds both changes.
