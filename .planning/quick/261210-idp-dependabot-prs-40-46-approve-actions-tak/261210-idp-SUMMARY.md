---
quick_id: 261210-idp
status: complete
created: 2026-12-10T13:50:00-06:00
updated: 2026-12-10T13:50:00-06:00
---

# Quick 261210-idp summary: Dependabot PRs 40, 41, 42 and 46

Done on the owner rulings of 2026-12-10 (STATE.md [Deps]).

## What changed

- **PR 40 (on its own branch, commit 38833636):** the approved action pins in `CiWorkflowTests`, `HygieneWorkflowTests` and `SecurityWorkflowTests` now name codeql-action v4.39.5, zizmor-action v0.9.2 and dependency-review-action v5.0.1. Approval recorded in `docs/dependencies.json` and `docs/dependencies.md`. zizmor stays 1.30.1.
- **Update PR (branch `deps/dependabot-41-46`, commit 8d3ba106):** 9 npm and 6 NuGet updates, lock files, both notices files, registry entries and one owner approval. Replaces PRs 41 and 46. PR 42 closed as out of date.
- Held: the 2026-12-09 npm holds, and the major jumps (MailKit 5, Serilog.AspNetCore 11, Scalar 3, .NET 11 Microsoft.Extensions, dotnet-ef 11).

## Checks (local, 2026-12-10)

- PR 40 branch: `Csps.ArchitectureTests` 603 of 603.
- Update branch: `dotnet build` 0 warnings, 0 errors. Domain 2242 of 2242, Application 3549 of 3549, Architecture 603 of 603. Server integration (LocalDB) 3260 of 3261: `CreateUserEndpointTests.ARepeatedKeyAndBodyGivesTheFirstAnswerBackWithOneAccountOneInviteAndNoNewStamp` timed out waiting for the test mail sink (30 s) while the web suite ran alongside; alone it passed 1 of 1.
- Web: typecheck, lint, format pass; tests 12837 of 12838: `third-party-notices.test.ts` "--check exits 1 ... and --write fixes it" ran 220 s under the same load and failed; alone the file passed 21 of 21. `build`, `build:budget`, `license:check`, `notices:check` and `audit:check` pass. The coverage thresholds are checked by the CI gate.
- NuGet license gate (`New-ThirdPartyNotices.ps1`) passed; gitleaks: no leaks.

## Flakes recorded

Both failures above are load flakes (each passed alone). Not fixed here.
