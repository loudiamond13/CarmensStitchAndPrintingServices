---
phase: 16-legacy-data-import
plan: 38
created: "2026-12-23T09:07:30-06:00"
updated: "2026-12-23T09:43:16-06:00"
status: complete
key-decisions:
  - "D-132: the reconciliation compares every order row on the real data (owner, 2026-12-23)"
---

# 16-38 summary: the reconcile compares every order row

The reconcile now compares each order's date and status, and every item, payment and order expense as a whole row. A changed value fails the result even when all counts and sums agree. So do two values swapped between rows. The import is unchanged.

- New: `OrderRowComparison.cs` and the report area "Order rows". The expected values come from the raw old rows only.
- 23 of the 27 new test cases failed before the comparison existed. The other 4 check that nothing is reported when it should not be.
- One test runs a real import into a test database, passes, then moves the stored dates, method and reference and sees each one reported.

## Checks

- `Csps.LegacyMigration.Tests`: 806 passed, 0 failed, 0 skipped. `Csps.ArchitectureTests`: 841 passed.
- Build with `-warnaserror`: 0 warnings. Format check clean.

## Deviations

- One older test held an order whose stored date did not match its new year number. Its made-up data was corrected.

## Not compared

Which person created a record, and the created and updated times. The reconcile checks that a creator exists. The verification listed this, and it was not part of P16-BL-06.

## Settled afterwards

The owner ran it on the real data and signed off the report (16 D-133), and approved the wording of the report lines (16 D-134).

The second review then added the discount amounts and a line that says how many orders the row check compared (16 D-137).
