# Guide: running the legacy fit check

*Created: 2026-10-29T10:30:00-05:00 · Updated: 2026-12-12T09:10:00-06:00*

The legacy fit check (Phase 7.1) answers one question before Phase 8 builds on the order rules: which legacy records break the CSPS order and expense rules? It lists them. It changes nothing. This page says what it reads, what it writes, how to run it, and what to do with its two output files.

## What the check does

- It reads the legacy orders, items, payments, discounts, expenses, lists and the people tables from the restored legacy database (07.1 D-07). It never writes to it and never restores over anything.
- From each legacy user it reads the user name, the email, the first name and the last name, in memory only (D-60). It uses them to match the person text on payments and expenses to a legacy user: the user name first, then a display name (first and last name) held by exactly one user. A name held by two users, or by none, goes to the Legacy holder. The review verb uses the same rule for its balance preview (D-59). The names are never printed and never written to any file the check produces, and the privacy self-check looks for them.
- It turns each legacy order into the shape the Phase 7 import expects, using a draft mapping that is provisional (D-04), and runs it through the order rules. It lists every rule a record breaks, every relaxation it relies on, and every stored total that differs from the CSPS math (D-08).
- It imports each mappable order into a throwaway trial database, to prove the real import path accepts it. It also judges each legacy company expense against the Phase 6 expense rules, report only (D-12). Nothing is saved to any real database.
- A legacy expense that belongs to no order and is not marked as a company expense is read by no rule. The check only counts these (D-87), so the real run shows how many exist.
- A legacy expense that is linked to an order that is not in the restore is read by no rule either. The check only counts these too (D-19), apart from the rows with no order. An expense of a soft-deleted order is not counted here, because that order is in the restore.
- It never derives a schema. The CSPS schema comes from the EF migrations, as always (D-33).

## What it touches

| What | How |
|---|---|
| `CSPS_Legacy_Restore` on the default LocalDB instance | Read only. One read transaction, never committed. The tool counts the tables, rows and index updates before and after, and fails the run if they differ. |
| `CSPS_Test_{guid}` on the same instance | Created at the start of the import step and dropped at the end. The run then asks the server again and fails if the database is still there. |
| `_local/legacy-fit-check/` in the repository | The two output files below. Nothing else is written. |

The targets are fixed in code. No argument or environment variable can point the tool somewhere else. The tool refuses to start against any other database name.

## Before a run

Run the shared-machine check and wait if another project is busy.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\dev-tools\preflight.ps1 -Ports 5180,5115,7028,5199
```

The restore must already be in place. It is replaced only with `tools/scripts/Restore-LegacyReceipt.ps1`, and never over `CSPS_Dev`. The first real run waits for the owner's go-ahead (plan 07.1-10).

## How to run it

```powershell
dotnet run --project tools/Csps.LegacyFitCheck
```

It takes no arguments. Any argument is refused with a usage message.

| Exit code | Meaning |
|---|---|
| 0 | Done. Both files were written. |
| 1 | Failed. The restore changed during the run, a mapped column is missing from the restore (the full list then holds only the column findings and no table is read), the trial database could not be removed, the summary held a personal value, or something threw. The message names the kind of failure only. |
| 2 | Refused. The source or the trial server is not one the tool may use. Nothing was created. |
| 64 | Usage error. Arguments were given. |

The console shows counts and two repository-relative paths, never a name, a note or an amount:

```text
Orders checked: 1200. Company expenses checked: 340. Findings: 2100.
Full list (never commit): _local/legacy-fit-check/findings-20261029-153000.md
Summary (counts only): _local/legacy-fit-check/summary-20261029-153000.md
```

## The two output files

| File | Holds | What to do with it |
|---|---|---|
| `findings-{stamp}.md` | The full list: legacy keys, names, notes, amounts, people text and messages. | Private. Never commit, upload or deploy it (D-01). The `_local/` folder is ignored by git. |
| `summary-{stamp}.md` | Counts per rule in plain words, such as "Payments with no payment method: 155 payments". No name, phone, email, note, order number or legacy row id. | Review it. After the owner's review it is copied into `07.1-FINDINGS.md` and committed (D-02). |

How the split is kept:

- The full list is written only inside the repository's `_local/legacy-fit-check` folder. A folder not named `_local`, a path that escapes it, a link (reparse point) on the folder or the file, and a file that already exists are all refused.
- The summary is built only from counts and the type of each finding. A list word (an order type, status or role name read in the run, or a CSPS list name) is printed only when it is on the allow-list. Any other list word shows as "(a list value)". A rule break with no plain-English label shows only its field name, never its message, because a message can hold an amount.
- Before the summary is written, a self-check searches it for every personal-looking text the run read: order names and notes, payer and receiver text, discount givers, user names, emails, first and last names, descriptions and the derived order numbers. It also looks for any peso sign, because amounts stay in `_local/`. If one appears, the summary is not written, the run exits with 1 and prints "Failed: the summary held a personal value, so it was not written." The full list is still written, because it stays private. Do not copy anything from `_local/` in that case. Tell the developer.
- The self-check is strict on purpose. A read value of three or more characters that stands as a whole word in the summary will refuse it. A value inside a longer word does not (D-21). A refusal never says which value matched.

## Clean-up after a killed run

A run that is killed hard can leave its trial database behind. Remove it with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Remove-StaleTestDatabases.ps1 -WhatIf
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Remove-StaleTestDatabases.ps1
```

The script drops only names that match `^CSPS_Test_[0-9a-f-]{36}$` and are older than two hours. It never touches `CSPS_Legacy_Restore`, `CSPS_Dev`, `CSPS_E2E` or any `BetsLLC_*` database.

## Limits of the summary

- Within one field only the first message shows.
- The figure rules of an order with a structural break are not judged.
- The date reading (as stored, or moved to the business zone) is a provisional guess. The summary counts the records where the two readings differ, so the owner can rule on it.

## Discovery runs (Phase 15)

Phase 15 adds two more verbs to the same tool. They study the legacy database so the import can be mapped before it is built. Both are read only, like the fit check. Neither one ever writes to a database.

| Verb | What it reads | What it writes |
|---|---|---|
| `-- schema` | The legacy restore: every table, column, key, link, row count, value shape, anomaly and the image storage. It never reads a value into a file. | One counts-only file, `schema-facts-{stamp}.md`. |
| `-- review` | The legacy restore and the private copy of the live backup (the drill copy). It matches legacy staff to CSPS staff and lists unfinished orders and each staff member's money on hand before and after the import. | A counts-only summary, plus the private lists below. |

Run the shared-machine check first, as in "Before a run", and wait if another project is busy. Then run one verb at a time from the repository root:

```powershell
dotnet run --project tools/Csps.LegacyFitCheck -- schema
dotnet run --project tools/Csps.LegacyFitCheck -- review
```

The exit codes mean the same as for the fit check: 0 done, 1 failed, 2 refused (a database the tool may not use), 64 usage. A run that exits 1 with "held a personal value" found a real stored value in the text it was about to write, so it wrote nothing. Do not hunt for the value. Tell the developer.

### Check the restore first

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -Status
```

It prints one line saying whether `CSPS_Legacy_Restore` is present and whether it is read only. It changes nothing. A restore made by the receipt script is marked read only in the database engine with the `-MakeReadOnly` switch (D-20). A later re-restore must use the switch again.

### Output files

Everything is written under `_local/legacy-discovery/`, which git ignores. Nothing in `_local/` is ever committed, uploaded or deployed.

| File | Holds | Private? |
|---|---|---|
| `schema-facts-{stamp}.md` | Counts and schema names only. It feeds `.planning/LEGACY-SCHEMA.md`. | Counts only. Safe to read, and only after the run passed its own privacy check. |
| `review-summary-{stamp}.md` | Counts and pseudonyms only. | Counts only. |
| `people-pairs-{stamp}.md` | Which legacy staff member is proposed for which CSPS account. | Private. Real names. |
| `unfinished-orders-{stamp}.md` | The orders that look unfinished, with their details. | Private. Real names and amounts. |
| `balance-preview-{stamp}.md` | Each staff member's money on hand now and after the import. | Private. Real names and amounts. |
| `people-overrides.md` | The owner's corrections to the proposed pairs. The owner writes it. | Private. Real accounts. |

The overrides file has one line per correction, in the form `Legacy staff N: ` followed by a CSPS account email or the word `none`. Blank lines and lines that start with `#` or `*` are skipped. Any other line stops the run and names only the line number. The next `review` applies the file.

### The live copy and how it is dropped

The balance preview needs the live system's figures. The owner provides the live backup, and it is restored under one fixed name, `CSPS_RestoreDrill` (D-21), with the existing drill script. The `-MakeReadOnly` switch is expected for `review`: it makes the engine refuse writes to the copy. If the copy is not marked read only, `review` prints this line and still finishes: `Warning: the live copy is not marked read-only. Run the drill script with -MakeReadOnly before review.`

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -BakPath _local\{backup file} -ExpectedOrders {n} -ExpectedUsers {n} -ExpectedQuoteRequests {n} -ExpectedMigration {name} -MakeReadOnly
```

A restore drill and the preview cannot run at the same time, because they share the name. When the owner has reviewed the lists, drop the copy:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -Drop
```

The script drops only `CSPS_RestoreDrill`, even when it is read only. A second `-Drop` changes nothing and prints a line that ends with `Nothing to drop.` The legacy restore itself stays in place.
