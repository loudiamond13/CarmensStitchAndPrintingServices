---
phase: 15-legacy-discovery-mapping
plan: 06
subsystem: legacy-discovery-tool
tags: [legacy-fit-check, schema-verb, catalog-views, keys]
requires: [15-16]
provides: [ConstraintCatalog, keys-and-links-section, other-objects-section]
affects: [15-legacy-discovery-mapping]
key-files:
  created:
    - tools/Csps.LegacyFitCheck/Discovery/ConstraintCatalog.cs
    - tests/Csps.LegacyFitCheck.Tests/ConstraintCatalogTests.cs
  modified:
    - tools/Csps.LegacyFitCheck/Source/CatalogViews.cs
    - tools/Csps.LegacyFitCheck/Discovery/DiscoveryRunner.cs
    - tools/Csps.LegacyFitCheck/Discovery/SchemaFactsRenderer.cs
requirements: [MIG-01]
status: complete
actuals:
  tokens: 14000
  tasks: 2
  commits: 4
plan_head_before: 9555f9e572a1b24e4c2db94db64e583ba7840196
plan_head_after: 4eb86e56
created: 2026-12-11T07:25:00-06:00
updated: 2026-12-11T07:25:00-06:00
---

# Phase 15 Plan 06: Keys, links, unique indexes and other objects in the facts file Summary

*Created: 2026-12-11T07:25:00-06:00 · Updated: 2026-12-11T07:25:00-06:00*

The `schema` verb now writes `## Keys and links` and `## Other objects` into the facts file, read from catalog views with LINQ only and without reading any object body.

## What was built

- `ConstraintCatalog.ReadAsync(DbContext, ct)` returns `ConstraintFacts(PrimaryKeys, ForeignKeys, UniqueIndexes, UnlinkedIdColumns, Objects)`. Every list is sorted with ordinal comparison, tables by name, columns by position.
- Keyless catalog rows added to `CatalogViews`: `CatalogTableConstraintRow`, `CatalogKeyColumnRow`, `CatalogReferentialRow` (INFORMATION_SCHEMA), and `CatalogIndexRow`, `CatalogIndexColumnRow`, `CatalogColumnRow`, `CatalogObjectRow` (sys views). All read through the existing `ReadOnlyCommandGuard`.
- `DiscoveryRunner.SchemaAsync` calls `ConstraintCatalog.ReadAsync` inside the never-committed read transaction, between the two write-evidence captures.
- `SchemaFactsRenderer` writes the `| Table | Primary key | Foreign keys | Unique indexes |` table (every table, `none` when empty), a line `Id columns with no link: Orders.StatusId, ...`, then `Procedures`, `Views`, `Functions` and `Triggers` counts and one `- Kind: Name` line per object. Links are written as `OrderId -> Orders.OrderId (CASCADE)`, plain ASCII.
- Unlinked id columns are int, bigint, smallint, tinyint or uniqueidentifier columns of user tables whose name ends in `Id`, that are in no primary key and are no foreign key child column. Views are excluded.

## Tasks

| Task | Commits | Result |
| ---- | ------- | ------ |
| 1 Foreign key reaches the facts file (tracer) | 3fdb98ba (RED, 3 failed), ce168666 (GREEN) | 12 of 12 passed in ConstraintCatalogTests + DiscoveryRunnerTests |
| 2 Keys, unique indexes, unlinked ids, objects | 83f60b92 (RED, 3 failed), 4eb86e56 (GREEN) | 60 of 60 passed with ToolSourceRulesTests |

## Verification (seen, not assumed)

- Tracer gate: after Task 1 the Task 1 verify command passed end to end (12 passed) before Task 2 started.
- `dotnet build Csps.slnx -warnaserror`: 0 Warning(s), 0 Error(s).
- Full `tests/Csps.LegacyFitCheck.Tests` after preflight: total 340, failed 0, succeeded 339, skipped 1 (the skipped test is not in a class this plan touched).
- `grep -c 'Id columns with no link'` in the renderer: 1. Non-comment `sql_modules` or `OBJECT_DEFINITION` in `CatalogViews.cs`: 0. `NoToolFileReadsAnObjectBody` scans every tool file for both and passes.

## Deviations from Plan

**1. [Rule 1 - Bug] `POSITION_IN_UNIQUE_CONSTRAINT` does not exist in SQL Server**
- **Found during:** Task 1 GREEN (first run failed with "Invalid column name").
- **Fix:** dropped that property. The parent column of a foreign key column is the parent key column at the same ordinal position. Exact for single-column links, which the legacy database uses. A composite link whose column order differs from the parent key order would be paired wrongly; the sys.foreign_key_columns view would be exact if that ever matters.
- **Commit:** ce168666

**2. Joins are done in memory for the INFORMATION_SCHEMA rows**
- The plan said server-side LINQ joins. The three views are small, so each is read with a simple `Where` and joined in memory. This keeps a foreign key whose parent is a unique index (no parent constraint name) in the list with `(unknown)` instead of dropping it. The sys-view joins for unique indexes are server-side.

**3. Test fix**
- Record equality on a list-valued field compares references, so the unique index test asserts properties instead of `ShouldBe` on the record.

## Known limits

- Foreign keys whose parent is a unique index are listed with `(unknown)` as parent.
- Triggers are counted from `sys.objects` (DML triggers). Database-level DDL triggers are not in that view. Nothing in this plan created a trigger.

## Auth gates, stubs, threat flags

None. No new stubs. No new trust boundary: object names only reach the git-ignored facts file (T-15-14 mitigated by the guard test and acceptance grep, T-15-15 by keyless `ToView` rows under the read-only guard).

## Self-Check: PASSED

- Files exist: `ConstraintCatalog.cs`, `ConstraintCatalogTests.cs`, changed `CatalogViews.cs`, `DiscoveryRunner.cs`, `SchemaFactsRenderer.cs`.
- Commits 3fdb98ba, ce168666, 83f60b92, 4eb86e56 are on the branch.
- STATE.md and ROADMAP.md untouched. No real restore run was made, so no `_local` output exists in this worktree.
