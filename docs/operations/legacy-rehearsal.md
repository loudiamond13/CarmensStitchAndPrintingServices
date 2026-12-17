# Runbook: the legacy rehearsal

*Created: 2026-12-17T06:40:00-06:00 · Updated: 2026-12-17T06:40:00-06:00*

The rehearsal moves the whole legacy database into a throwaway CSPS database on this PC, then checks the result. It proves the migration on the real backup before the Phase 17 cutover, and it times each step so the cutover window can be chosen from real numbers (16 D-24 to D-28). One script runs it. You read the output and the reports.

Never run the import against a database staff have started using.

## What the script does

`tools/scripts/Invoke-LegacyRehearsal.ps1` runs these steps in order. The names in backticks are the names in the time table.

| Step | What happens |
|---|---|
| Preflight | The shared-machine check lists busy ports and other projects. Read it. If another project is busy, press Ctrl+C and wait. Nothing has been changed yet. |
| LocalDB and build | LocalDB is started and the two tools are built. These are not timed. |
| `restore and fingerprint` | The verified `.bak` is restored into the legacy restore database, which is then marked read-only. The script writes its own receipt, so the Phase 3 receipt is never touched. |
| `schema script` | The reviewed idempotent migration script is generated into `_local/legacy-migration`. |
| `schema` | The tool drops and creates the empty rehearsal database. Then `sqlcmd` runs only that generated script into it. |
| `manager` | The one Manager is created from your private file. The script prints only `Manager seeded`. |
| `dry run` | The tool checks every row and writes nothing. |
| `import` | The tool writes the orders and company expenses. |
| `reconciliation` | The tool reads both databases again and compares them. |

The rehearsal database is built like the live one: the reviewed script gives it the seeded lists (Cash, both Others) and the Legacy holder, and the Manager comes from your file (16 D-25). Every rehearsal drops it and starts again.

## Before you start

1. The verified backup is in `_local` under its file name, and the Phase 3 receipt is next to it. Never commit, upload or paste either.
2. `sqlcmd` is installed. The script stops before it changes anything if it is not.
3. The Manager file exists at `_local/legacy-migration/rehearsal-manager.txt`, with one `key=value` per line and these three keys:

   ```
   email=<the owner's sign-in address>
   first-name=<given name>
   last-name=<family name>
   ```

   A missing key or a blank value stops the script before anything is dropped. The script never prints the values. The file never goes in git.
4. The import tool's whole test suite is green, with no failure that passes only when run again alone (16 D-85):

   ```powershell
   dotnet test --project tests/Csps.LegacyMigration.Tests
   ```

5. Nobody else is using the rehearsal database or the legacy restore.

## Run a clean rehearsal

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Invoke-LegacyRehearsal.ps1
```

## Run an interrupted rehearsal

This stops the first import after 40 orders, then starts again and finishes (16 D-27). It proves that a re-run only finishes what is left (16 D-04, D-05).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Invoke-LegacyRehearsal.ps1 -StopAfterOrders 40
```

The steps are `dry run`, `import (stopped)`, `dry run (resume)`, `import (resume)` and `reconciliation`. The second dry run is needed because a finished import has to be preceded by a fresh dry run on the rows still to import (16 D-62).

## What you see

When a step ends, the script prints a table of step, seconds and exit code, and saves it as `_local/legacy-migration/rehearsal-<yyyyMMddTHHmmssZ>.txt`. A step that fails stops the run, and the times so far are still saved.

The tool uses these exit codes:

| Exit code | Meaning |
|---|---|
| 0 | Done. |
| 1 | Failed or cancelled. |
| 2 | Refused before anything was written. |
| 64 | A usage error. |

### Step `schema`

The tool prints `Rehearsal database ready.` Exit code 1 with "The rehearsal database's compatibility level is not 170." means the new database did not get the host's level. Stop and ask for help.

### Step `manager`

The script prints `Manager seeded` and nothing else. On a failure it prints the command's text with your three values replaced by `[hidden]`, and the exit code (2 refused, 64 a problem with the arguments or settings, 1 failed).

If the step stops with exit code 2 and says the command touches only the development and test databases, the first-Manager command does not yet accept the rehearsal database. Do not work around it by hand. The rehearsal waits for the owner's decision (see the 16-21 summary, open question 1).

### Steps `dry run` and `import`

Lines you may see, all fixed sentences with counts and legacy ids only:

- `Orders: 91 would be imported, 0 skipped.` for a dry run, and `Orders: 91 imported, 0 skipped.` for an import. The same shape for `Company expenses`.
- `Transformed: ...`, `Listed: ...` and `Skipped: ...` lines. Each skipped row names its 15 ruling.
- `Staff orders already in the target (not legacy orders), n:` lists orders staff made. The run goes on.
- `Warning: ...` for a restore that is not read-only. Fix it before the real run.
- `Rejected: ...` lines and `Rejected rows: n. Nothing was written.` A rejected row stops the run before any write. Rule on each one, then run the dry run again (16 D-01).
- With `-StopAfterOrders`, the first import prints `The run stopped after 40 orders, as asked. Run import again to finish the rest.`

### Refusals

Each refusal is one fixed sentence, exit code 2, and nothing is written.

| Sentence | What to do |
|---|---|
| Refusing: this database is not the rehearsal database. | The target is not the rehearsal database. Never point the tool anywhere else. |
| Refusing: a server that is not on this PC needs --live. | The target is not this PC. This is for the live route only. |
| Refusing: AttachDBFilename is not allowed. | A connection string names a file to attach. Remove it. |
| Refusing: Failover Partner is not allowed. | A connection string names a second server. Remove it. |
| This backup is not the verified file. | The `.bak` is not the one in the Phase 3 receipt. |
| The restore does not match the receipt. | The restore's table counts differ from the receipt. |
| The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first. | Mark the restore read-only again. A dry run only warns. |
| Run a dry run first: no recent passing dry run matches this backup and target. | A real run needs a dry run that passed in the last 60 minutes on the same backup and target (16 D-06). |
| The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people. | A staff account changed between the two runs. |
| This database already holds the full legacy import. | A second real import is refused (16 D-34). |
| The target database is missing migrations: {n} to apply. Apply the reviewed script first. | The `schema` step did not finish. |
| The target database has migrations this tool does not know: {n}. Use the tool build that matches the database. | The tool is older than the database. |

If the people pairs differ from the ones you confirmed, the tool prints "The people pairs are not the ones the owner confirmed (15 D-30). Nothing was written." and the differences. Ask the owner to confirm the new pairs before running again (16 D-46).

### Failures and Ctrl+C

A failed or cancelled run prints where it was: the step name, the last legacy record it reached and what was saved. It never prints details of the error, because they can hold names or amounts.

- After a failure before any record is saved, fix the cause and run the dry run again.
- After a failure that began saving records, run the import again to finish. What is saved is skipped. If it asks for a dry run first, do that first (16 D-62).
- The first Ctrl+C stops the run cleanly: "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved." A second Ctrl+C ends the process. This works at the hidden prompts too (16 D-82).

### The summary audit entry

Each real run that saves records writes one summary entry, shown in the audit log as `Legacy data imported`. It holds the run time and counts only. No amount, name or order number is in it. The entry is saved in the same transaction as the last batch, so both are saved or neither is (16 D-72, D-79). A run that fails partway writes no entry, and the run that finishes it writes its own.

If the check of that entry fails at the end, the import prints "The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again." and exits with 1 (16 D-86). Do not run it again until you have asked for help.

### Step `reconciliation`

The tool reads both databases fresh and compares them (16 D-14). It never reuses the import's own numbers.

| Exit code | Meaning |
|---|---|
| 0 | Passed. |
| 1 | The checks passed, but a report could not be written. |
| 2 | There are unexplained differences. Cutover is blocked. |

It prints `Reconciliation: passed. Every difference is explained.` or `Reconciliation: n unexplained differences. Cutover is blocked.`, then one line per entity, per sum and per check, then `Written: the private report.` and `Written: the committed summary.` A line that starts `Not written:` says why a report was refused.

## How to read the two reports

**The private report** is `_local/legacy-migration/reconciliation-<yyyyMMddTHHmmssZ>.md`. It holds names and amounts, so it never leaves your PC. Read it from the top:

1. `Summary`. The first line is `Result: pass` or `Result: fail`. Read the counts under it.
2. `Per entity`. Legacy and CSPS counts side by side, the explained rows with their ruling, and the sums. Every sum should read `match`.
3. `Per order`. Every legacy order with its total, paid and balance side by side. Any row marked `DIFFERS` needs a look.
4. `Transformed`, `Skipped` and `Rejected`. Skipped rows each name a 15 ruling. `Rejected` must say "Nothing was rejected or left unexplained."
5. `Money on hand`. The change each matched staff member gets (16 D-15). Check it by eye.

A staff member renamed after the import shows as an order notes difference. That is accepted (16 D-81), which is why the rule above matters: the reconcile runs straight after the import, before staff use the site.

**The committed summary** is `.planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md`. It holds counts only. Its result line is `Result: pass` or `Result: fail`. Its sums read only `match` or `differ`.

## The pass bar

The rehearsal passes with two clean runs in a row, plus one interrupted run, each reconciling at 100% (16 D-27). You watch the final clean run, read its private report and sign it off with a dated ruling (16 D-13, D-28).

## What to paste back

Paste only these:

- the exit codes,
- the step times from the table,
- the result line of the committed summary.

Never paste names, amounts or connection strings, and never paste the private report or the Manager file.

## How to stop safely

Press Ctrl+C once. The tool stops cleanly. The next rehearsal drops the rehearsal database and starts again, so there is nothing to undo. Do not stop the restore step halfway if you can help it: run it again with the whole script.

## The live route (not part of the rehearsal)

The same tool can reach the live database with `--live` (16 D-17, D-19, D-22). The rehearsal never uses it.

- The tool asks for the connection string at a hidden prompt: `Connection string (hidden): `. The value stays in memory, is never printed or saved, and you type it in your own terminal.
- It shows `Target server: ...` and `Target database: ...`. A real import then prints `Type the database name to continue:` and waits for you to type the name back, letter case included.
- It refuses a connection that is not encrypted: "Refusing: the live connection must be encrypted (Encrypt=True or Strict)." and a wrong typed name: "Refusing: the typed name is not the database name."
- A connection that points at this PC follows the local rules: only the rehearsal database, and no typed name (16 D-75).
- `--stop-after-orders` is local only: "--stop-after-orders works only on the local rehearsal database, not with --live."
- A look-only dry run against the live database is the check in plan 16-23.
