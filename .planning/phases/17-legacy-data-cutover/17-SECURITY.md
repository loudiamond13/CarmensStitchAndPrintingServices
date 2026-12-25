---
phase: "17"
slug: "legacy-data-cutover"
# draft until the audit after the import covers the later plans
status: draft
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
created: "2026-12-24T21:55:11-06:00"
updated: "2026-12-24T21:55:11-06:00"
---

# Phase 17: Security

*Created: 2026-12-24T21:55:11-06:00 · Updated: 2026-12-24T21:55:11-06:00*

> Per-phase security contract: threat register, accepted risks, and audit trail.

**This is the first of two audits.** It covers the ten finished plans: 17-01 to 17-08, 17-19 and 17-20. The owner asked for it before pull request 52 is merged, and deferred the rest until after the import (17 D-27). A separate auditor looked for each mitigation in the code, tests and docs at commit 581071d1. Depth is ASVS level 1 and the block threshold is `high`. The auditor read the tests and did not run them. CI run 51600835123 passed on that commit.

---

## Trust Boundaries

| Boundary | What crosses it | Guard |
|---|---|---|
| Imported database to the reconcile | Stored people and times | Own rules from the raw rows, independence scan, exact comparison |
| Private data to the committed summary and the screen | Names, amounts, order numbers | Counts and field names only, privacy self-check, leak tests |
| Rehearsal to live results | Which database a result describes | Separate files and a fixed line, chosen by the resolved target |
| The runbook page to the live site | The owner's actions | Fixed step order, stop table, doc tests |
| Backup and restore on the host | The whole live database | Proven backup, second copy, the owner's yes before a deletion |
| Owner gates | Sign-off, deletion, merge | Dated rulings, record tests |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|---|---|---|---|---|---|---|
| T-17-01 | Repudiation | order creator | high | mitigate | exact comparison, with a failing test from the database to the exit code; every difference is unexplained and exits 2 | closed |
| T-17-02 | Tampering | a check that shares code with the import and repeats its mistake | high | mitigate | own rules from the raw rows; `ReconcilerIndependenceTests` scans the folder | closed |
| T-17-03 | Information disclosure | reason lines | medium | mitigate | reasons name fields only; the summary's privacy self-check stays on | closed |
| T-17-04 | Tampering | requirements that no longer match the rulings | medium | mitigate | doc facts fail when the old wording returns | closed |
| T-17-05 | Information disclosure | edited public docs | medium | mitigate | masked names only; scan of the staged change plus a read for real names before the commit | closed |
| T-17-06 | Repudiation | payment receiver and expense payer | high | mitigate | per-field tests and a swap test here; plan 17-20 moves each column in a real database | closed |
| T-17-07 | Tampering | two rows that trade values with equal totals | high | mitigate | whole-row multiset compare with and without the text | closed |
| T-17-08 | Denial of service | a null legacy date stops the reconcile | low | mitigate | reported as a difference, tested, never thrown | closed |
| T-17-09 | Denial of service | the restore fails and the site stays down | high | mitigate | rebuild written first, backup proven on the PC first, support asked first (D-11) | closed |
| T-17-10 | Tampering | the undo loses quote requests sent since the backup | medium | mitigate | copied by hand before the restore (D-10) | closed |
| T-17-11 | Information disclosure | real host, database or account names in a public page | high | mitigate | masked forms, `PrivateDetailsIn` test, staged scan and a read by eye | closed |
| T-17-12 | Spoofing | old queued emails go out again after a restore | low | mitigate | wait 10 minutes after the last email before every live backup (17 D-26), held by a test | closed |
| T-17-13 | Tampering | the signed Phase 16 record overwritten by a live run | high | mitigate | new paths, a test on both, and the record test on the old file | closed |
| T-17-14 | Repudiation | a rehearsal result read as the live one | high | mitigate | separate files and a fixed database line chosen by the resolved target | closed |
| T-17-15 | Information disclosure | a real database name in the summary | medium | mitigate | only two fixed words are printed; the privacy self-check stays on | closed |
| T-17-16 | Information disclosure | sample order numbers and amounts | medium | mitigate | private report only, with a leak test on the summary and the screen | closed |
| T-17-17 | Repudiation | a list that changes between runs | low | mitigate | pure, ordered picker with a shuffle test | closed |
| T-17-18 | Tampering | import run before a proven backup | high | mitigate | fixed step order held by a test | closed |
| T-17-19 | Information disclosure | connection string, log lines or amounts pasted into chat | high | mitigate | each step says exactly what to paste; the string goes only into the hidden prompt | closed |
| T-17-20 | Repudiation | a message read the wrong way on the day | medium | mitigate | stop table with one action per message, quotes tested against the tool | closed |
| T-17-21 | Tampering | staff edits during the reconcile give false differences | medium | mitigate | the page stays up until the sign-off (D-02) | closed |
| T-17-22 | Repudiation | a sign-off nobody gave | high | mitigate | blocking owner checkpoint; the test ties the log to a dated owner ruling | closed |
| T-17-23 | Information disclosure | names or amounts in the pasted text | medium | mitigate | paste list is fixed; anything else is not recorded and is asked for again | closed |
| T-17-24 | Tampering | code changed after the sign-off | high | mitigate | review first; the signed commit is in the log; 17-09 repeats the rehearsal if the tool or its shared code changes, and 17-13 and 17-22 compare the code again before every import | closed for the finished plans; 17-09, 17-13 and 17-22 compare the code again |
| T-17-55 | Repudiation | an order's times, its updater and its status history | high | mitigate | exact comparison with one failing test per field; every difference is unexplained and exits 2 | closed |
| T-17-56 | Repudiation | a check that ran on nothing reads as a pass | high | mitigate | the check counts what it compared, and the count is printed in all three places | closed |
| T-17-57 | Information disclosure | reason lines and count line | medium | mitigate | reasons name fields only; the summary's privacy self-check stays on | closed |
| T-17-58 | Repudiation | a checked column that is read but never compared | high | mitigate | each column is moved in a real database, one at a time, and must exit 2 | closed |
| T-17-59 | Tampering | the check repeats a mistake of the import | high | mitigate | independence scan, and agreement tests written from outside both sides | closed |
| T-17-62 | Denial of service | the live database is deleted for Route B and the new one does not work | high | mitigate | proven backup, second copy and upload (17 D-24), then the owner's yes right before the deletion (17 D-18); both routes and the rebuild are written first | closed |
| T-17-63 | Elevation of privilege | the app user made again after Route B gets owner rights | high | mitigate | the page names the two roles and the check that reads them back | closed |
| T-17-64 | Tampering | the import runs with a tool the owner did not sign, or against an old live version | high | mitigate | step 6 before every try; plan 17-13 turns it into a command that must pass | closed for the finished plans; 17-13 turns step 6 into a command that must pass |
| T-17-65 | Denial of service | good data is thrown away because a reconcile lost its connection | medium | mitigate | the stop table tells a stop from a difference (D-19), held by a test | closed |
| T-17-66 | Repudiation | the lines of an undone try open a gate of the next one | high | mitigate | an undone try is kept under its own heading in a form no gate matches; `AnUndoneAttemptOpensNoGate` holds it | closed |
| T-17-81 | Tampering | the page sends someone back to step 6 after a stopped import, and a new backup of a half-imported database takes the place of the good one | high | mitigate | the part "If the day cannot go on" splits before and after the start of the import, held by a test | closed |
| T-17-SC | Tampering | npm/pip/cargo/NuGet installs | high | mitigate | no package is added; any need for one stops the plan for the owner's approval | closed |

*Severity: critical > high > medium > low. Only open threats at or above `high` count toward threats_open.*

**Not due yet.** The threats of the plans that have not run are not audited here and are not counted as closed: T-17-25 to T-17-54, T-17-60, T-17-61, T-17-67 to T-17-80 and T-17-82, and T-17-SC for those plans.

**What the runbook mitigations are.** They are the text of the page, held by doc tests. No step has been run on the host or with `--live` yet.

## Auditor's notes

| Note | Outcome |
|---|---|
| T-17-12: "a few minutes" is shorter than the 10 minutes of email retries | Fixed after the audit (17 D-26) |
| T-17-14: the private report has no line that says live or rehearsal | Covered: in runbook steps 11 and 12 Claude checks that the committed summary says `Database: live` before the sign-off |
| T-17-23: the count lines were not in the rehearsal paste | Recorded in the log: Claude read them in the counts-only summary. Nothing private was shown |
| T-17-04: the dated notes in the PRD and STATE.md have no test | Accepted as the plan built it: the requirements and the guides are tested |
| T-17-24: later checks need the rehearsed commit | The phase branch is kept after the merge |

No unregistered threat flag was found in the SUMMARY files.

---

## Accepted Risks Log

No accepted risks.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|---|---|---|---|---|
| 2026-12-24 | 36 due so far | 36 | 0 | gsd-security-auditor |

---

## Sign-Off

- [x] All threats audited so far have a disposition
- [x] No accepted risk
- [x] `threats_open: 0` confirmed for the ten finished plans
- [ ] The later plans audited, and `status: verified` set (after the import, 17 D-27)

**Approval:** pending the second audit
