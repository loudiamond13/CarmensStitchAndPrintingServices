# Phase 16 deferred items
*Created: 2026-12-22T07:43:17-06:00 · Updated: 2026-12-23T01:29:03-06:00*

Work the owner chose to do after the practice import (16-22). Each item names its ruling.

**Status (2026-12-23):** every item is done in plans 16-34, 16-35 and 16-36. The Dependabot alerts were not fixed: their exceptions were renewed to 2027-01-27 (D-131).

## Post-rehearsal test follow-up (D-108, D-109)

- **Test kit AUTO_CLOSE off (D-96, D-109).** Turn AUTO_CLOSE off on the CSPS_Test_ databases in the shared test kit, so the read-only switch no longer needs a repeat. The 16-30 run showed 50 repeats over 42 switches. The kit is in a protected folder, so the plan must name that change and get it approved.
- **WR15-01.** Add a pure ImporterTests fact for the closing order whose save reports the number as taken (OrderImporter.cs, the second stop place). Expect StoppedEarly and no later writes.
- **WR15-02.** FakeAmounts.HoldsWholeNumber must catch the printed money format with a thousands comma (ReportFormat.Money). Add one case per amount.
- **IN15-01.** Add the other fake-restore amounts (800, 450, 120, 125.5, 200) to the amount list.
- **IN15-02.** The direct-switch source rule's comment states its limits (built-up words, raw SQL text, this project only).
- **IN15-03.** The gap test measures from the end of one read to the start of the next.
- **IN15-04.** Pin a stop-limit run that saves nothing: "after 0 orders, as asked", exit 0, no entry (D-101).
- **IN15-05.** Cover the "last views" branch of the view-read error line, and name the step that failed.
- **IN15-06.** Exercise a real switch-back failure, and correct the stopAfter doc comment.

## From the 16-31 review (D-110, D-111)

- **WR16-01.** PortableTestAddressTests matches `\bSqlException\b` (built from parts), not only the literal generic form.
- **IN16-01.** The Enter-prompt scanner ignores letter case and covers aliases (mkdir, cp) and .NET calls (CreateDirectory, File::Copy, Process::Start), and one-line functions.
- **IN16-02.** Pin that the auto close catch in Restore-LegacyReceipt.ps1 returns N2, and the guard above each stop.
- **IN16-03 (D-111).** Failure lines show `GetBaseException().Message`, not the PowerShell wrapper.
- **IN16-05.** A fact pins N3, and N3 moves to the end of its help paragraph.

Full text of each finding: 16-REVIEW.md, "Wave 13 review (16-30)" and "Wave 14 review (16-31)".

## CI follow-ups (D-118, D-119)

- **CiMailbox tests in CI (D-119).** `tests/Csps.CiMailbox.Tests` runs in no CI job. A quick task adds it to the gate's unit tests, plus a fact that every test project in `Csps.slnx` runs in some CI job.
- **Gate time check (D-118).** After 16-32, read the gate's time from the next full run of PR #49. If it is past about 110 of its 120 minutes, open a follow-up (next options: move the other integration tests or Playwright to their own job).

## From the 16-32 review (D-121)

- **IN17-01:** give the `legacy` job its own NuGet cache key (restore-keys falling back to the gate's), so the gate's runtime packs and tools stay cached.
- **IN17-02:** merge-gate tests for the ship-note parent rule with a failed, cancelled or running `legacy tests` check.
- **IN17-03:** make `OnlyTheGateJobHasAGateCheckName` handle a job with a second `name:` line with a clear message.
- **Guide sentence (D-123):** `docs/operations/ci.md` ("Pushes to main") and `docs/operations/branch-rules.md` should say that `gate (full)` and `legacy tests` must pass in the same CI run (one check suite) for main to skip the heavy suite (16-33).
- **Local gate runs the coverage gate.** PR #49's full run (51150276208) failed only on Domain branch coverage (99.9%): a compiler-made branch in `ImportedAttribution.Check` (from 16-24) that no test can reach, fixed on 2026-12-22 by one `GetValueOrDefault()` comparison. The coordinator's local gate never ran `Invoke-CoverageGate.ps1`, so it surfaced only in CI. Add it to the local gate script.

## From the 16-22 rehearsal (owner runs, 2026-12-22)

- **Manager file values are not checked for shape.** A line written as `email=address,` kept the comma, and the bootstrap command accepted an email ending in a comma. The dry run then refused, correctly, because the pairs no longer matched 15 D-30, but the message did not point at the file. Fix: the rehearsal script and the bootstrap command refuse an email that is not a plain address, and refuse stray punctuation at the end of a name, with a plain message before anything is dropped. Test first.
- **The guide should say the Manager email must be Legacy staff 5's address,** the account confirmed by email in 15 D-30, so people matching behaves as it will live (16 D-25).
- **Two moderate Dependabot alerts in dev tooling (seen 2026-12-22).** GHSA-c859-jr93-m5j4 (minimatch 10.2.6, fixed in 11.0.8) and GHSA-qxr8-q827-836c (glob 13.0.6, fixed in 14.0.6), both in `web/package-lock.json`, dev dependencies only (`npm audit --omit=dev` finds 0). Both fixes are major versions, so each needs the package check and the owner's yes before any override. CI passed with them present (run 51181285681).
