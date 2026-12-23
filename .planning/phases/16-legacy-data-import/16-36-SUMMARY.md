---
phase: 16-legacy-data-import
plan: 36
created: "2026-12-23T01:29:03-06:00"
updated: "2026-12-23T09:26:28-06:00"
status: complete
key-decisions: []
---

# 16-36 summary: CI follow-ups and the audit exceptions

Done as planned.

- **D-119:** the CI mailbox tests run in the gate, and a fact checks that every test project runs once in `ci.yml`.
- **D-118:** the last full gate that passed took about 88 minutes (run 51221873518). That is under 110, so no follow-up is needed.
- **IN17-01 to IN17-03:** the legacy job has its own NuGet cache key, the ship-note rule has three more rows, and the check name fact reads the job's own name.
- **D-123:** both guides say the two checks must pass in the same CI run.
- **D-131:** the four audit exceptions run to 2027-01-27.
- **Local gate:** no script holds it. The guides already list `Invoke-CoverageGate.ps1`, and it was run for this work: Domain 100%, Application 97.6%.

The four CI facts failed first.

## Checks

- `Csps.ArchitectureTests`: 835 passed. `Csps.CiMailbox.Tests`: 56 passed. Coverage gate passed.
- Web script tests: 1,694 passed. 11 `pwa-build` cases failed because no e2e build was on the machine, and passed after `npm run build:e2e`, which CI also runs first.
- `npm run audit:check`: no unaccepted advisories.

## Deviations

- D-119 says "the gate unit tests". The CI mailbox tests need a database, and that step also runs in modes without one, so they run in the integration step (full mode only). The owner kept it that way (16 D-135).
