---
phase: 16-legacy-data-import
plan: 34
created: "2026-12-23T01:29:03-06:00"
updated: "2026-12-23T01:29:03-06:00"
status: complete
key-decisions: []
---

# 16-34 summary: import tool test gaps and the test kit change

Done as planned. The product code is unchanged except one doc comment (`stopAfter` in `OrderImporter.cs`).

- **Test kit (D-130):** the fake legacy copy turns AUTO_CLOSE off once, before its first read-only switch. The new fact failed first (the setting was on), then passed.
- **WR15-01:** a closing order whose number is taken at save ends the run there. The fact fails when that check is disabled (tried, then taken back out).
- **WR15-02, IN15-01:** the amount check sees `₱1,600.00` and `₱125.50`, and five more amounts are on the list.
- **IN15-02 to IN15-06:** done as the findings ask. The switch-back failure now comes after the real switch.

## Checks

- `Csps.LegacyMigration.Tests`: 758 passed, 0 failed, 0 skipped (6 min 31 s).
- `Csps.LegacyFitCheck.Tests`: 505 passed, 2 skipped as before. `Csps.Legacy.Shared.Tests`: 270 passed.
- Build with `-warnaserror`: 0 warnings.

## Deviations

- The plan was run inline, not by subagents.
