---
phase: 16-legacy-data-import
plan: 09
subsystem: legacy-tools
tags: [legacy, people-matching, shared-library, in-05]
requires: ["16-05"]
provides:
  - tools/Csps.Legacy.Shared/People (PeopleProposal, LiveStaff, StaffReader, LegacyPersonResolver, LegacyPeople)
  - tools/Csps.Legacy.Shared/Mapping/LegacyDates
  - CatalogForeignKeyColumnRow and DiscoveryDbContext.ForeignKeyColumns
affects: [16-13, 16-14, 16-18]
tech-stack:
  added: []
  patterns: [the reviewed Phase 15 matcher is shared, not copied; one read-only resolver for legacy names]
key-files:
  created:
    - tools/Csps.Legacy.Shared/People/LegacyPeople.cs
    - tools/Csps.Legacy.Shared/People/LiveStaff.cs
    - tools/Csps.Legacy.Shared/People/StaffReader.cs
    - tests/Csps.Legacy.Shared.Tests/LegacyPeopleTests.cs
  moved:
    - tools/Csps.Legacy.Shared/People/PeopleProposal.cs
    - tools/Csps.Legacy.Shared/People/LegacyPersonResolver.cs
    - tools/Csps.Legacy.Shared/Mapping/LegacyDates.cs
    - tests/Csps.Legacy.Shared.Tests/PeopleProposalTests.cs
  modified:
    - src/Csps.Infrastructure/Csps.Infrastructure.csproj
    - tools/Csps.LegacyFitCheck/Discovery/LiveCopyReader.cs
    - tools/Csps.LegacyFitCheck/Discovery/ConstraintCatalog.cs
    - tools/Csps.Legacy.Shared/Source/CatalogViews.cs
    - tools/Csps.Legacy.Shared/Source/DiscoveryDbContext.cs
    - tests/Csps.LegacyFitCheck.Tests/ConstraintCatalogTests.cs
key-decisions:
  - "Reason keys: person.matched, person.blank, person.unknown-name, person.email-only, person.ambiguous, person.unmatched, listed once in LegacyPeople.ReasonKeys"
  - "A deleted CSPS account is never matched (15 D-58, already in the moved code), so it resolves to the holder with person.unmatched; only a deactivated account is kept and flagged"
  - "Infrastructure grants InternalsVisibleTo to Csps.Legacy.Shared so the shared staff reader can use the internal staff money reader"
requirements-completed: [MIG-06]
duration: 1 h 10 min
completed: 2026-12-15
status: complete
commits: 3
plan_head_before: 91ded287badcb1b28363ffdc12eff5a4514cdf60
plan_head_after: 15b933f786f4bb4690c5d1b04a7987216ac18374
actuals:
  tokens: 14000
  tasks: 3
  commits: 3
---

# Phase 16 Plan 09: Shared library part 2, the people matcher and IN-05 Summary

*Created: 2026-12-15T23:30:00-06:00 · Updated: 2026-12-15T23:30:00-06:00*

The approved people matcher and the legacy date and person readers now live in `Csps.Legacy.Shared`. A new `LegacyPeople` turns any legacy name into a CSPS staff id or the Legacy holder using the reviewed Phase 15 rules, and cannot write. Foreign keys are now paired through `sys.foreign_key_columns` (IN-05).

`commits` counts the three task commits; the SUMMARY commit that follows is not included.

## What was built

- **Move (tracer):** `PeopleProposal` (with pairs and overrides), `LegacyPersonResolver` and `LegacyDates` moved with `git mv` to `People/` and `Mapping/`. `LiveStaff` and the staff read moved into `LiveStaff.cs` and `StaffReader.cs`. `LiveCopyReader.ReadStaffAsync` stays as a one-line call to `StaffReader.ReadStaffAsync`, so the fit-check callers and tests did not change. Only namespaces and usings changed in the fit-check.
- **LegacyPeople:** `Build(users, roles, userRoles, staff)` runs `PeopleProposal.Build` with no overrides (15 D-30) and keeps the pairs. `Resolve(text)` finds the legacy user with the resolver, then reads that user's pair. Results carry `UserId`, a reason key and `InactiveAccount`. Blank, unknown, email-only, ambiguous and unpaired values go to `LegacyHolder.Id`. It takes no database, user manager or store type; a reflection test and the negative grep prove it.
- **LegacyPersonResolver.Find:** a new method that also says "shared" when more than one legacy user fits. `Resolve` now calls it and returns the same answers as before (the existing balance preview and people matching tests pass unchanged).
- **IN-05:** new keyless `CatalogForeignKeyColumnRow` over `sys.foreign_key_columns`, exposed as `DiscoveryDbContext.ForeignKeyColumns`. `ConstraintCatalog` pairs child column id to referenced column id and resolves names through the table and column catalogs. Delete rules still come from `REFERENTIAL_CONSTRAINTS`. `CatalogObjectRow` gained `ObjectId` so the constraint name can be read.

## Task commits

| Task | Commit | What |
| ---- | ------ | ---- |
| 1 (tracer) | ec7ff47b | moves, staff reader, Infrastructure visibility, proof test |
| 2 | 36bda0c5 | `LegacyPeople` and 20 tests |
| 3 | 15b933f7 | IN-05 catalog pairing and 2 tests |

RED evidence: Task 1, the moved `PeopleProposalTests` failed to compile (`People` and `Mapping` namespaces missing). Task 2, `LegacyPeopleTests` failed to compile (`LegacyPeople` missing). Task 3, `AForeignKeyToAUniqueIndexShowsTheParentTableAndColumn` failed with the old "(unknown)" parent.

## Test counts (no test lost)

| Project | Before | After |
| ------- | ------ | ----- |
| Csps.LegacyFitCheck.Tests | 549 (547 passed, 2 skipped) | 506 (504 passed, 2 skipped) |
| Csps.Legacy.Shared.Tests | 65 | 131 |
| Combined | 614 | 637 |

The 45 `PeopleProposalTests` facts moved to the shared project (+1 new proof test), then 20 `LegacyPeopleTests` and 2 `ConstraintCatalogTests` were added: 614 + 1 + 20 + 2 = 637. The 2 skips are the existing file-link tests.

## Verification

- `dotnet build Csps.slnx -tl:off -warnaserror`: 0 warnings, 0 errors.
- `dotnet format Csps.slnx --verify-no-changes --no-restore`: clean.
- `Csps.LegacyFitCheck.Tests`: 506 total, 504 passed, 2 skipped, 0 failed.
- `Csps.Legacy.Shared.Tests`: 131 total, 131 passed.
- `Csps.ArchitectureTests`: 638 total, 638 passed.
- `ConstraintCatalogTests` plus `ToolSourceRulesTests`: 72 total, 72 passed.
- Acceptance greps: `PeopleProposal.Build(` in `LegacyPeople.cs` = 1; write-member grep = 0; `ForeignKeyColumns` in `ConstraintCatalog.cs` = 2; old pairing comment = 0; old `PeopleProposal.cs` path gone; `StaffReader.ReadStaffAsync(` in `LiveCopyReader.cs` = 1.
- gitleaks on all three commits: no leaks.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The staff money reader is internal to Infrastructure**
- **Found during:** Task 1 build
- **Issue:** `StaffReader` in the shared library could not see `StaffMoneyReader` (CS0122). Only `Csps.LegacyFitCheck` had visibility.
- **Fix:** added `InternalsVisibleTo Include="Csps.Legacy.Shared"` to `src/Csps.Infrastructure/Csps.Infrastructure.csproj`, with a one-line comment. No behavior or package change. This is a src file outside the plan's list, so the owner may want to look at it (it widens internal visibility for a tool library that no src project references).
- **Commit:** ec7ff47b

**2. [Rule 1 - Bug in the plan's test case] A reversed parent key list is refused by SQL Server**
- **Found during:** Task 3 RED run
- **Issue:** the planned case (child `(X, Y)` references a primary key `(A, B)` as `(B, A)`) cannot be created: SQL Server answers "There are no primary or candidate keys in the referenced table that match the referencing column list". So the old position pairing never swapped columns on a constraint. The real old defect is the second case: a key to a unique index read as "(unknown)".
- **Fix:** the order test now adds a unique index on `(B, A)` next to the primary key `(A, B)` and references that, which is a valid reversed-order key. Both cases pass with the new pairing and the "(unknown)" case failed before it.
- **Commit:** 15b933f7

**3. [Rule 3 - Blocking] Constraint names needed a catalog object id**
- **Found during:** Task 3 design
- **Issue:** `sys.foreign_key_columns` holds the constraint object id, not its name. `CatalogObjectRow` did not read `object_id`.
- **Fix:** `CatalogObjectRow.ObjectId` added (mapped to `object_id`), and constraints are read as type `F`. No new view beyond the planned one.
- **Commit:** 15b933f7

None other.

## Notes for the owner

- **Wider matcher than "email":** the approved matcher (15 D-07) also pairs by user name and by display name when the email does not match; `LegacyPeople` credits those pairs the same way. This is the reviewed Phase 15 behavior, moved unchanged. On the real data (15 D-30) only one person matches, by email.
- **Deleted accounts:** the plan's behavior list says "deactivated or deleted ... kept and flagged". The moved code follows 15 D-58, which narrowed D-43: a deleted account is never matched and goes to the holder. I kept D-58 and tested it. If you want deleted accounts flagged instead, that is your ruling.
- **Unmatched key:** `person.unmatched` is my name for "known legacy user, no staff account paired". Phase 15's trial matcher called this `person.role-no-match`, which stays in the fit-check only.

## Known Stubs

None.

## Threat Flags

None. `LegacyPeople` reads only; no endpoint, auth path or schema change.

## Self-Check: PASSED

- Created and moved files exist: `LegacyPeople.cs`, `LiveStaff.cs`, `StaffReader.cs`, `PeopleProposal.cs`, `LegacyPersonResolver.cs`, `LegacyDates.cs`, `LegacyPeopleTests.cs`, `PeopleProposalTests.cs`.
- Commits ec7ff47b, 36bda0c5 and 15b933f7 are ancestors of HEAD.
