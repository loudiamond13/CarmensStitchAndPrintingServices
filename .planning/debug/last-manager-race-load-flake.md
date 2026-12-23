---
status: recorded-flake
created: 2026-12-16T12:22:00-06:00
updated: 2026-12-16T12:22:00-06:00
---

# Flake: the last-Manager race test fails under a full test run

## What failed

The test `LastManagerGuardTests.TwoManagersDeletingEachOtherTogetherLeaveExactlyOneActiveEveryTime` (Server integration tests) failed once in the phase 16 Wave 7 gate (2026-12-16), during the full Server run.

The error was `KeyNotFoundException` at `LastManagerGuardTests.cs:321`. The losing response had no `code` property in its body. The test expects either 422 with the last-Manager code or 409 with the busy code.

## Re-runs

Run alone, the whole `LastManagerGuardTests` class (15 tests) passed four times in a row. That is 80 races for this test. Every other project in the gate was green.

## Was Wave 7 the cause?

Probably not. Wave 7's only change on this path is in `CspsUnitOfWork`. A new last catch clears the change tracker on any other failed save and rethrows the same exception. The response a failed save produces is unchanged.

## Open point

Under heavy load, the loser sometimes answers with a body that has no `code`. That could be a lock timeout or an unmapped error. The test's own message does not show the status.

Next time this fails, capture the loser's status and body. One option is to make `AssertOneWinsAsync` print the body before reading `code`. Then decide whether the API needs a mapped code for that case.

Tracked as a follow-up for the phase 16 verification.
