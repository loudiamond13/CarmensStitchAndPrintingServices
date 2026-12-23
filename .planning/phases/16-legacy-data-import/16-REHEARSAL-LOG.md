# Phase 16 rehearsal log
*Created: 2026-12-22T18:02:00-06:00 · Updated: 2026-12-22T18:02:00-06:00*

Counts and times only, copied from the run tables the owner pasted (16 D-26). No names, amounts, emails or connection details. The full report of each run stays private in the owner's local folder.

- Date of all runs: 2026-12-22
- Commit: cd536f47990a6fac0e20f1d4adc1937851169586. Runs 2 to 4 report "working tree has changes" only because the tool-written summary was not yet committed.
- Pass bar (16 D-27): two clean runs in a row, plus one interrupted run that resumes. Met.
- Signed off: 16 D-126 (the owner watched run 4 and signed off its report, 16 D-28).

Two earlier attempts the same day do not count toward the pass bar. In one, the script's text was pasted into the console instead of running the file, so no step ran. In the other, the dry run refused with exit code 2 because the Manager file's email had a trailing comma, so people matching did not equal 15 D-30. Nothing was imported in either.

## Run 1 (clean)

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 3.2 | 0 |
| schema script | 9.3 | 0 |
| schema | 4.5 | 0 |
| manager | 3.7 | 0 |
| dry run | 5.8 | 0 |
| import | 15.1 | 0 |
| reconciliation | 3.4 | 0 |
| Total | 50.0 | |

Reconciliation: 100%, zero unexplained differences.

## Run 2 (clean)

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 3.1 | 0 |
| schema script | 8.9 | 0 |
| schema | 4.6 | 0 |
| manager | 3.7 | 0 |
| dry run | 5.5 | 0 |
| import | 16.1 | 0 |
| reconciliation | 3.5 | 0 |
| Total | 50.2 | |

Reconciliation: 100%, zero unexplained differences.

## Run 3 (interrupted and resumed)

Stopped after 40 orders. The resumed import skipped the 40 already saved and imported the other 51.

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 3.1 | 0 |
| schema script | 9.0 | 0 |
| schema | 4.5 | 0 |
| manager | 3.7 | 0 |
| dry run | 5.8 | 0 |
| import (stopped) | 9.1 | 0 |
| dry run (resume) | 5.6 | 0 |
| import (resume) | 11.4 | 0 |
| reconciliation | 3.4 | 0 |
| Total | 60.4 | |

Reconciliation: 100%, zero unexplained differences.

## Run 4 (clean, watched)

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 3.0 | 0 |
| schema script | 11.1 | 0 |
| schema | 4.9 | 0 |
| manager | 4.0 | 0 |
| dry run | 5.6 | 0 |
| import | 15.4 | 0 |
| reconciliation | 3.4 | 0 |
| Total | 52.3 | |

Reconciliation: 100%, zero unexplained differences.

## Counts every run reported

Orders 91, order items 202, payments 155 legacy and 152 kept (3 explained, 15 D-34), discounts 52, order expenses 266, company expenses 189. Every sum matched, 0 orders differed, and nobody's money on hand changed. The committed summary is `16-RECONCILIATION-SUMMARY.md`.
