# Phase 17 cutover log

*Created: 2026-12-24T07:57:35-06:00 · Updated: 2026-12-27T10:35:46-06:00*

Dates, exit codes, run numbers and counts only. No names, amounts, emails, order numbers or connection details. The full report of each run stays private in the owner's local folder.

Rehearsal signed off: 17 D-41

Rehearsal commit: 20cb6cc4118ab8a58e8976a3e550d6cc671718ae

Restore route: over the live database

## Rehearsal

The owner ran the changed tool twice on 2026-12-27, on this PC, on commit 20cb6cc4118ab8a58e8976a3e550d6cc671718ae with the working tree clean. The step tables are as the owner pasted them. The count lines were not in the pastes. Claude read them after each run in the counts-only summary the tool wrote, [17-REHEARSAL-RECONCILIATION.md](17-REHEARSAL-RECONCILIATION.md).

### Run 1, stopped after 40 orders and continued

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 3.0 | 0 |
| schema script | 19.3 | 0 |
| schema | 4.5 | 0 |
| manager | 4.6 | 0 |
| admins | 3.3 | 0 |
| dry run | 5.2 | 0 |
| import (stopped) | 10.4 | 0 |
| dry run (resume) | 5.1 | 0 |
| import (resume) | 11.9 | 0 |
| reconciliation | 3.6 | 0 |
| Total | 106.9 | |

### Run 2, straight through (the signed one)

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 1.3 | 0 |
| schema script | 9.4 | 0 |
| schema | 4.0 | 0 |
| manager | 3.9 | 0 |
| admins | 3.5 | 0 |
| dry run | 5.2 | 0 |
| import | 15.4 | 0 |
| reconciliation | 3.7 | 0 |
| Total | 52.6 | |

Both pastes end: "The rehearsal finished and the reconciliation passed." Both summaries say the same: result pass, 91 orders, 189 company expenses and 6 money transfers in the old system and in the new one, 91 orders compared and 0 differ, 958 people and times records compared and 0 differences, money on hand of 4 people compared and 0 differences, 0 rejected.

### The rehearsal before the change

This one is for the tool as it was before 17 D-33. Its sign-off (17 D-22, on commit 909edbdc22c68dd1398f2dc78abffcbe00618e2c) opens nothing any more.

Run on 2026-12-24 by the owner, on this PC, with the working tree clean. The step table is as the owner pasted it.

| Step | Seconds | Exit code |
|---|---|---|
| restore and fingerprint | 3.3 | 0 |
| schema script | 12.0 | 0 |
| schema | 5.9 | 0 |
| manager | 5.4 | 0 |
| dry run | 6.2 | 0 |
| import | 15.6 | 0 |
| reconciliation | 3.6 | 0 |
| Total | 61.0 | |

The owner's paste ends: "The rehearsal finished and the reconciliation passed." The count lines were not in the paste. Claude read them in the counts-only summary the tool wrote in the same run, [17-REHEARSAL-RECONCILIATION.md](17-REHEARSAL-RECONCILIATION.md): result pass, 91 orders compared and 0 differ, 952 people and times records compared and 0 differences, 0 rejected.

## Before the practice

Host support answered the ticket of runbook step 4 on 2026-12-24. The answer reads like an automated one, so the panel's own buttons still have to be seen.

- The panel can restore a backup over an existing database. It replaces what is there. This points to Route A.
- With one database allowed, a restore into a second database beside the live one is not possible.
- What happens to the extra database user is not answered. The practice checks it.
- A deleted database can be brought back with Undelete for 7 days, from an available backup point. That can be older than the owner's own backup.

## The cutover

| Step | Date | Evidence | Checked by Claude |
|---|---|---|---|
| Merged | 2026-12-24 | PR 52, merge commit `26d850cad5062b73d28f857bdffe4ba3394f8212`, on the owner's word (17 D-27) | Yes |
| Fingerprint set | 2026-12-26 | The owner saved the secret WEBDEPLOY_CERT_SHA256. The certificate ends 2027-05-15 | Yes, the secret's name is listed |
| ZAP scan | 2026-12-25 | Run 51749723491, green, on commit `26d850cad5062b73d28f857bdffe4ba3394f8212` | Yes |
| Dry run | 2026-12-26 | Run 52033699533, green, on commit `26d850cad5062b73d28f857bdffe4ba3394f8212`. The certificate passed the normal checks and matched the saved fingerprint | Yes |
| Deployed | 2026-12-26 | Run 52034260703, green, on commit `26d850cad5062b73d28f857bdffe4ba3394f8212`, release `deploy-20261227005316-26d850c`, 12 of 12 smoke checks, on the owner's word (17 D-28). The owner signed in | Yes |
| Live audit | 2026-12-26 | Run 52035065735, green, after the deploy: 3 of 3 live checks, ZAP 3 informational alerts and 0 failing. Lighthouse accessibility 1.00 on all 7 pages; the products page scored 0.87 for speed (report only, 14 D-133) | Yes |
| Production facts | 2026-12-26 | Ready, with one thing to watch: the site's own HTTPS certificate ends 2027-01-06. Auto-renew is on and the panel shows no error (17 D-30). It is looked at again on 2027-01-02, and no import day is set before the new one is in place. As expected: level 170, snapshot 1, 19.9 of 1000 MB, the app login has only the read and write roles, SPF, DKIM and DMARC pass | Yes, from the values the owner pasted |
| Restore route offered | 2026-12-26 | Route A, over the live database. The owner saw a Restore icon beside the live database, next to Backup, and pressed nothing. Host support said such a restore replaces what is there | Yes, from the owner's screenshot |
| Ready for the practice | 2026-12-26 | Host support answered (see Before the practice), the panel offers Route A, and no written copy of the site content is needed (17 D-29). The live site holds no orders and no quote requests yet, the owner said. The owner chose to start the practice | Yes, from the owner's words |
| Practice page up | 2026-12-26 | Run 52036871109, green, on the owner's word. The home page and the staff sign-in page both answered 503 with "back in a minute". Counts read before it: 0 orders, 1 user, 0 quote requests | Yes |
| Practice backup proven | 2026-12-26 | Pause run 52036871109. The owner ran the drill on the downloaded file: DBCC CHECKDB passed, orders, users and the last migration match, 56 tables, 402 rows. Quote requests: Mismatch, so the drill said "Needs attention". The owner accepted that for this practice (17 D-31) | Yes, from the owner's paste |
| Deletion of the live database | 2026-12-26 | Pause run 52036871109. not needed, Route A | Yes |
| Undo practice passed | 2026-12-26 | Route A, with the Restore icon beside the live database. The panel said success. After it: level 170, snapshot 1, the app login has only its two roles and its name is unchanged. Opening run 52037989213 is green, /health was Healthy, and the owner signed in. Orders 0 and users 1, the same as before. Not compared: the quote requests, all tests (17 D-31). Not told yet: whether the page warned that it overwrites, and whether an Undelete button shows | Yes |

The CI package of this commit is kept until 2027-01-07 (local time). The owner saved its database script on 2026-12-26. The audit exceptions in docs/audit-exceptions.json run out on 2027-01-27: after that date CI fails until the owner renews them.

## Undone attempt 1 (2026-12-26)

Why it was undone: the owner wants the old records under each person's own name (17 D-33). Nothing had gone wrong. The import had started and finished. No reconcile was run and nothing was signed.

- Ready for the day: The owner named today (17 D-32). Rehearsal commit 909edbdc22c68dd1398f2dc78abffcbe00618e2c with no change since in the tool or what it is built from. Release deploy-20261227005316-26d850c is live. The code equals main, and CI on main is green. Way back: Route A, over the live database. No lines of an earlier try. No Deploy run in progress. The host's Web Deploy certificate ends 2027-05-15.
- Page up: Counts read before it: 0 orders, 1 user, 1 quote request (a test). The old data on the owner's PC is present and read-only. The owner said to pause before the 10 minutes of 17 D-26 were over: the last email was the sign-in code, and it had arrived. Both pages answered 503 with "back in a minute". Run 52039290427, green.
- Fresh backup: Made while the page was up. File csps-live-before-import-new.bak, SHA-256 starts 1bd8e8e6. The drill said "All checks passed": 0 orders, 1 user, 1 quote request, the last migration, 56 tables, 409 rows. The first file given was the practice backup again (same SHA-256), so it was not used.
- Live dry run: Run 2 times. The first gave the right counts with two warnings: the server certificate was not checked, and the old data on the PC was not read-only. The owner fixed both. The second, before 19:50: 91 orders and 189 company expenses would be imported, 0 skipped, no warning, exit code 0.
- Live import: started, 19:49. Before it: the tool is the signed one, and the site is still paused by run 52039290427. Finished: 91 orders and 189 company expenses imported, 0 skipped, exit code 0. resume used: no.
- Deletion on the day: Pause run 52039290427. not needed, the route is over the live database. The undo was called by the owner's choice (17 D-33), not by a fault.
- The restore: over the live database, from csps-live-before-import-new.bak. The panel said success. After it: level 170, snapshot 1, 0 orders, 1 quote request, the same as before the import. The page went down with run 52041557082, green, and /health was Healthy. The users count had not been read again when this was written.
