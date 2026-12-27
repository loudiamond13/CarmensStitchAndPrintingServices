# Runbook: the legacy rehearsal

*Created: 2026-12-17T06:40:00-06:00 · Updated: 2026-12-27T04:16:17-06:00*

The rehearsal moves the whole legacy database into a throwaway CSPS database on this PC, then checks the result. It proves the migration on the real backup before the Phase 17 cutover, and it times each step so the cutover window can be chosen from real numbers (16 D-24 to D-28). One script runs it. You read the output and the reports.

Never run the import against a database staff have started using.

## What the script does

`tools/scripts/Invoke-LegacyRehearsal.ps1` runs these steps in order. The names in backticks are the names in the time table.

| Step | What happens |
|---|---|
| Preflight | The shared-machine check lists busy ports and other projects. Read it. If another project is busy, press Ctrl+C and wait. Nothing has been changed yet. The script then waits for you to press Enter, and nothing else starts until you do. |
| LocalDB and build | LocalDB is started and the two tools are built. Then the tool checks your Admins file and prints `Admins file: 3 people, ready.` These are not timed. Nothing has been dropped yet. |
| `restore and fingerprint` | The verified `.bak` is restored into the legacy restore database, which is then marked read-only. The script writes its own receipt, so the Phase 3 receipt is never touched. |
| `schema script` | The reviewed idempotent migration script is generated into `_local/legacy-migration`, with the same command CI uses, from the files in this checkout. |
| `schema` | The tool drops and creates the empty rehearsal database. Then `sqlcmd` runs only that generated script into it. |
| `manager` | The one Manager is created from your private file. The script prints only `Manager seeded`. |
| `admins` | The three Admins are added from your second private file. The tool prints only `Admins added: 3.` |
| `dry run` | The tool checks every row and writes nothing. |
| `import` | The tool writes the orders, the company expenses and, last, the old money transfers. |
| `reconciliation` | The tool reads both databases again and compares them. |

The rehearsal database is built like the live one: the reviewed script gives it the seeded lists (Cash, both Others) and the Legacy holder, and the Manager and the three Admins come from your two private files (16 D-25, 17 D-35). Every rehearsal drops it and starts again.

The schema script comes from the files in this checkout, so run the script from a checkout of the commit you mean to ship. The first line of the time table names that commit and says whether the checkout had changes, so a result can be tied to the code that produced it.

## Before you start

1. The verified backup is in `_local` under its file name, and the Phase 3 receipt is next to it. Never commit, upload or paste either.
2. `sqlcmd` is installed. The script stops before it changes anything if it is not.
3. The Manager file exists at `_local/legacy-migration/rehearsal-manager.txt`, with one `key=value` per line and these three keys:

   ```
   email=<the owner's sign-in address>
   first-name=<given name>
   last-name=<family name>
   ```

   The email must be the address of `Legacy staff 5`, which is your own account in the old system (17 D-35). With another address the people do not match the way they do live, and the dry run refuses.

   A missing key, a blank value, a `<` or `>` that is left, an email that is not a plain address, a name over 100 characters, or a name that ends in a comma, semicolon, colon or quotation mark stops the script before anything is dropped. The script never prints the values. The file never goes in git.
4. The Admins file exists at `_local/legacy-migration/rehearsal-admins.txt`. It holds the three people who become Admins: `Legacy staff 1`, `Legacy staff 2` and `Legacy staff 4` (17 D-35). They are the three other people who had the role Admin in the old system. Make the file like this:

   - Open Notepad and write these nine lines. Put your own words where the angle brackets are, and leave the brackets out.

   ```
   email=<old email of Legacy staff 1>
   first-name=<given name>
   last-name=<family name>

   email=<old email of Legacy staff 2>
   first-name=<given name>
   last-name=<family name>

   email=<old email of Legacy staff 4>
   first-name=<given name>
   last-name=<family name>
   ```

   - Each email is the same as in the old system. It is how the old records find their person.
   - The order of the three people does not matter. The email decides who is who. Only keep the three lines of one person together.
   - **Where to find the old emails:** open the report of an earlier rehearsal, a file `reconciliation-....md` in `_local/legacy-migration`. Go to the part `Skipped`, and in it to the table with the columns `Legacy staff` and `Who`. Under `Who` is the name, and in brackets the old user name. In the old system the user name is the email. If what is in brackets is not an email, stop and tell Claude, without pasting it.
   - Write each name as you will type them on the live Users page.
   - Leave `Legacy staff 3` out. That is the old account with the role Company, and it gets no account.
   - Before you save, check that no `<` or `>` is left anywhere in the file.
   - Choose Save As, pick the folder `_local/legacy-migration`, type the file name `rehearsal-admins.txt`, and choose UTF-8 next to Encoding.

   The script checks the file before anything is dropped, and it never shows what you wrote. Never paste this file or send it to anyone, also not to Claude. It never goes in git.
5. Run the preflight command from the project rules first, and wait if another project is busy. Then the import tool's whole test suite must be green, with no failure that passes only when run again alone (16 D-85):

   ```powershell
   dotnet test --project tests/Csps.LegacyMigration.Tests
   ```

6. Nobody else is using the rehearsal database or the legacy restore.

## Run a clean rehearsal

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Invoke-LegacyRehearsal.ps1
```

## Run an interrupted rehearsal

This stops the first import after 40 orders, then starts again and finishes (16 D-27). It proves that a re-run only finishes what is left (16 D-04, D-05).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Invoke-LegacyRehearsal.ps1 -StopAfterOrders 40
```

The number must be lower than the number of orders the dry run reports (the first number on its `Orders:` line). 40 is lower than the 91 orders in the committed counts. If the number is not lower, the first import finishes everything and `import (resume)` stops with exit code 2 and "This database already holds the full legacy import." Run the script again with a lower number.

The steps are `dry run`, `import (stopped)`, `dry run (resume)`, `import (resume)` and `reconciliation`. The second dry run is needed because a finished import has to be preceded by a fresh dry run on the rows still to import (16 D-62).

The money transfers are saved last, all six together. So `import (stopped)` saves none of them, and `import (resume)` prints `Money transfers: 6 imported, 0 skipped.` No transfer is saved twice.

## What you see

At the end of the run or when a step fails, the script prints a table of step, seconds and exit code, and saves it as `_local/legacy-migration/rehearsal-<yyyyMMddTHHmmssZ>.txt`. A step that fails stops the run, and the times so far are still saved. The Total row starts after you press Enter, so your waiting time is not in it, and it includes the LocalDB start and the builds, which have no row of their own.

The first line of the table is the commit line. The script also prints it before the first step. It has one of three forms and never holds a file name:

- `Commit: {40 hex characters} (working tree clean)`
- `Commit: {40 hex characters} (working tree has changes)`
- `Commit: unknown (git could not be read)`

A rehearsal you rely on should show the clean form, from a checkout of the commit you mean to ship.

The tool uses these exit codes:

| Exit code | Meaning |
|---|---|
| 0 | Done. |
| 1 | Failed or cancelled. |
| 2 | Refused before anything was written. |
| 64 | A usage error. |

### Step `schema`

The tool prints `Rehearsal database ready.` Exit code 1 with "The rehearsal database's compatibility level is not 170." means the new database did not get the host's level. Stop and ask for help.

Exit code 1 with "The rehearsal database could not be reset. No details are printed. Check that LocalDB is running and that nothing else is using the rehearsal database, then run it again." means the reset did not finish. Do what it says and run the whole script again.

A sqlcmd error after the reset means the generated schema script failed. Do not work around it by hand: ask for help.

### Step `manager`

The script prints `Manager seeded` and nothing else. On a failure it prints the command's text with your three values replaced by `[hidden]`, and the exit code (2 refused, 64 a problem with the arguments or settings, 1 failed).

The script hands your three values to the command through variables set for that one command only (16 D-91), so none of them is on a command line. The command accepts the rehearsal database because of 16 D-89.

### Step `admins`

The tool prints `Admins added: 3.` and nothing else. The three accounts exist only in the rehearsal database. They have no password, and nobody gets an email. You make the live accounts yourself on the Users page, on the day of the import (17 D-35, D-37).

Exit code 1 has one of two sentences. In both cases no Admin was added. The file was checked before, so the form of your file is not the cause:

- "The Admins could not be added to the rehearsal database, so none was added. No details are printed, because they can hold names or emails. Check that no email in the Admins file is also the Manager's email, then start the rehearsal again." Look at that one thing. If the Manager's email is not in the Admins file, ask for help.
- "The command was stopped. Start the rehearsal again." You pressed Ctrl+C. Run the whole script again.

### Steps `dry run` and `import`

Lines you may see, all fixed sentences with counts and legacy ids only:

- `Orders: 91 would be imported, 0 skipped.` for a dry run, and `Orders: 91 imported, 0 skipped.` for an import. The same shape for `Company expenses`.
- `Money transfers: 6 would be imported, 0 skipped.` for a dry run, and `Money transfers: 6 imported, 0 skipped.` for an import.
- `Transformed: ...`, `Listed: ...` and `Skipped: ...` lines.
- `Skipped:` at the start of a line means a row that is left out on purpose, with the ruling that says so. The number before `skipped.` in a count line is something else: rows that are in CSPS already.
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
| The backup file or its receipt could not be read. | Check that the verified `.bak` and the Phase 3 receipt are in `_local`, and that no program holds them open. Then run the script again. |
| The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again. | Close the program that has `dry-run.txt` open, then run the script again. |
| The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first. | Mark the restore read-only again. A dry run only warns. |
| Run a dry run first: no recent passing dry run matches this backup and target. | A real run needs a dry run that passed in the last 60 minutes on the same backup and target (16 D-06). |
| The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people. | A staff account changed between the two runs. |
| This database already holds the full legacy import. | A second real import is refused (16 D-34). |
| Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again. | Stop and tell Claude. Do not add or delete a transfer by hand (17 D-38). |
| Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again. | Stop and tell Claude. An account was changed between a stopped import and the one that finishes it. |
| The target database is missing migrations: {n} to apply. Apply the reviewed script first. | The `schema` step did not finish. |
| The target database has migrations this tool does not know: {n}. Use the tool build that matches the database. | The tool is older than the database. |

The import can also find this about the transfers only while it saves them. Then the same sentence comes with exit code 1. No transfer was added, but the orders and expenses of that run stay saved.

If the people pairs differ from the ones you confirmed, the tool prints "The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written." and the differences. Ask the owner to confirm the new pairs before running again (16 D-46). In a rehearsal, first check the emails in your two private files: a wrong email gives this sentence too.

### Refusals of the Admins file

The tool prints one of these sentences with exit code 2, and then the script says that the file was refused. Nothing was dropped. `{key}` is `email`, `first-name` or `last-name`. `{n}` is the person's place in your file: 1, 2 or 3. The sentence never shows what you wrote. Fix the file, save it and run the script again.

| Sentence | What to do |
|---|---|
| The Admins file was not found: _local/legacy-migration/rehearsal-admins.txt. Create it with the keys email, first-name and last-name for each of the 3 people. | Make the file as in "Before you start". Check its name and folder. |
| The Admins file could not be read. Save it as UTF-8 text and close it in other programs. | Save it again with Encoding UTF-8, then close Notepad. |
| The Admins file must hold exactly 3 people. | Write three people: Legacy staff 1, 2 and 4. |
| The Admins file has no value for the key: {key} (person {n}). | Add the missing line, or write something after the `=`. |
| The Admins file still has an angle bracket in the key: {key} (person {n}). | Take the `<` and the `>` out of that line. |
| The Admins file has the same email as the Manager file (person {n}). | Your own email belongs only in the Manager file. Give that person their own old email. |
| The Admins file has a key twice: {key} (person {n}). | Take out the second line. |
| The Admins file has a key that is not email, first-name or last-name. | Check the spelling before the `=` on each line. |
| The Admins file has a line that is not in the form key=value. | A line has no `=`. Fix it or take it out. |
| The Admins file must start each person with the key: email. | Put the `email` line first. |
| The Admins file has an email that is not a plain address (person {n}). | Write only the address, with no space, comma, quotation mark or bracket. |
| The Admins file has a value that is longer than 100 characters for the key: {key} (person {n}). | Shorten that name. |
| The Admins file has extra punctuation at the end of the key: {key} (person {n}). | Take out the comma, quotation mark, colon or semicolon at the end of the line. |
| The Admins file has the same email for two people. | Give each person their own old email. |

### Failures and Ctrl+C

A failed or cancelled run prints where it was: the step name, the last legacy record it reached and what was saved. It never prints details of the error, because they can hold names or amounts.

- "The dry run passed, but its receipt could not be saved, so a real run will be refused." comes with exit code 1. Nothing is wrong with the data. Close the program that has `dry-run.txt` open, then run the script again. If it happens again, ask for help.
- After a failure before any record is saved, fix the cause and run the dry run again.
- After a failure that began saving records, run the import again to finish. What is saved is skipped. The money transfers are saved last and all together, so either all six are there or none. If it asks for a dry run first, do that first (16 D-62).
- The first Ctrl+C stops the run cleanly: "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved." A second Ctrl+C ends the process. This works at the hidden prompts too (16 D-82).
- A Ctrl+C during the reset in step `schema` prints "The reset was stopped. Run rehearsal-reset again before the next step." The database may be half made. Run the whole script again: its `schema` step starts with the reset, so that is the simple fix (16 D-93).

### The script's own stop sentences

The script itself stops, before or between the steps, with one of these sentences. Each is printed exactly as written here. `{key}`, `{project}`, `{name}` and `{n}` stand for the value the script fills in.

| Sentence | What to do |
|---|---|
| The _local folder was not found. Put the verified backup in it first. | Put the verified backup in `_local`, then run the script again. |
| Refusing to run: the _local folder must not be a link. | Replace the link with a real folder. |
| Refusing to run: _local\legacy-migration must not be a link. | Replace the link with a real folder. |
| The shared-machine preflight script was not found. Run the rehearsal on the owner PC. | The rehearsal runs only on the PC that has the shared-machine preflight. |
| sqlcmd was not found. Install the SQL Server command-line tools, then run this again. | Install them. Nothing was changed. |
| The Manager file was not found: _local\legacy-migration\rehearsal-manager.txt. Create it with the keys email, first-name and last-name. | Create the file as in "Before you start". |
| The Manager file has no value for the key: {key}. | Add the key or fill in its value. Nothing was dropped. |
| The Manager file still has an angle bracket in the key: {key}. Nothing was dropped. | Take the `<` and the `>` out of that line, then run the script again. |
| The email in the Manager file is not a plain address. Nothing was dropped. | Fix the `email` line. Take out any comma, quotation mark or space. |
| The Manager file has a value that is longer than 100 characters for the key: {key}. Nothing was dropped. | Shorten that value, then run the script again. |
| The Manager file has extra punctuation at the end of the key: {key}. Nothing was dropped. | Fix that line, then run the script again. |
| Read the preflight lines above. If another project is busy, press Ctrl+C now and wait. Nothing has been changed yet. | Read the preflight. If another project is busy, stop and wait. |
| Press Enter to start the rehearsal, or Ctrl+C to stop | Press Enter to start. Ctrl+C stops with nothing changed. |
| The Admins file was not found: _local\legacy-migration\rehearsal-admins.txt. Create it as the rehearsal guide says. | Create the file as in "Before you start". Nothing was changed. |
| LocalDB could not be started. | Ask for help. Nothing was changed. |
| The build of {project} failed (exit code {n}). Nothing was changed. | Fix the build error printed above the sentence, then run the script again. |
| The local tools could not be restored (exit code {n}). Nothing was changed. | Ask for help. |
| The Admins file was refused (exit code {n}). Nothing was dropped. | With exit code 2 the tool's own sentence is above it and says what is wrong. Look it up under "Refusals of the Admins file", fix the file and run the script again. With exit code 1 it is not about the file: ask for help. |
| The step stopped with an error. No details are printed. | The step failed in a way the script could not read. The stopped-step sentence follows. Ask for help. |
| The rehearsal stopped at the step '{name}' (exit code {n}). Nothing after it was run. | Read the time table above it and the section for that step here. |
| The bootstrap command did not seed the Manager (exit codes: 2 refused, 64 a problem with the arguments or settings, 1 failed). | See the step `manager`. |
| The rehearsal finished and the reconciliation passed. The step times are saved in _local\legacy-migration. | Done. Read the private report. |

### The summary audit entry

Each real run that saves records writes one summary entry, shown in the audit log as `Legacy data imported`. It holds the run time and counts only. No amount, name or order number is in it. The entry is saved together with the last thing the run saves, which is now the money transfers. Both are saved or neither is (16 D-72, D-79). With `-StopAfterOrders` the last thing of the first import is its last order. A run that fails partway writes no entry, and the run that finishes it writes its own.

A run that stopped while it saved the transfers has saved the orders and expenses, but it has no entry. The entry of the run after it then reads `orders=0`, `company-expenses=0` and `transfers=6`. That is right: the first run saved the orders and expenses.

If the check of that entry fails at the end, the import prints "The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again." and exits with 1 (16 D-86). Do not run it again until you have asked for help.

### Step `reconciliation`

The tool reads both databases fresh and compares them (16 D-14). It never reuses the import's own numbers.

| Exit code | Meaning |
|---|---|
| 0 | Passed. |
| 1 | The checks passed, but a report could not be written. An unexpected error also gives exit code 1: "The reconcile failed with an unexpected error. No details are printed. Check that both databases can be reached and run it again." |
| 2 | There are unexplained differences. Cutover is blocked. |

It prints `Reconciliation: passed. Every difference is explained.` or `Reconciliation: n unexplained differences. Cutover is blocked.`, then one line per entity, per sum and per check, then `Written: the private report.` and `Written: the committed summary.` A line that starts `Not written:` says why a report was refused.

It compares counts, sums and the figures of each order, and all imported text. It also compares each order's date and status, and every item, payment, discount and order expense row by row: quantity, price, date, amount, method, reference and category (16 D-132). Company expenses are compared by their old id. It compares every money transfer too: who gave the money, who got it, how much and when. It also checks who created, received, paid for and last changed each record, when, and who set each order's status (17 D-07, D-14).

That check has its own count line, `People and times: {n} records compared, {n} differences.` It counts orders, the rows inside them, company expenses and money transfers. A difference is listed under `People and times` and blocks the cutover. If the line says `0 records compared`, the check did not run on anything: stop and tell Claude.

It also works out each person's money on hand from the old records and compares it with CSPS: `Money on hand: {n} people compared, {m} differences.` In your rehearsal `{n}` must be 4 and `{m}` must be 0. If not, stop and tell Claude.

## How to read the two reports

**The private report** is `_local/legacy-migration/reconciliation-<yyyyMMddTHHmmssZ>.md`. It holds names and amounts, so it never leaves your PC. Read it from the top:

1. `Summary`. The first line is `Result: pass` or `Result: fail`. Read the counts under it.
2. `Per entity`. Legacy and CSPS counts side by side, the explained rows with their ruling, and the sums. Every sum should read `match`.
3. `Per order`. Every legacy order with its total, paid and balance side by side. Any row marked `DIFFERS` needs a look.
4. `Transformed`, `Skipped` and `Rejected`. Skipped rows each name their ruling. `Rejected` must say "Nothing was rejected or left unexplained."
5. `Money on hand`. One row for each of the four people: you and the three Admins (16 D-15, 17 D-36). It shows what the person received and paid, the transfers in and out, and the change. Check all four rows before anything goes live (see below).
6. `Sample orders`. The 10 orders to look at in the staff pages after the import, with the total, paid and balance to expect. Look only, change nothing.

**The money on hand of the four people.** The tool proves that these figures equal the old records. Only you can say if they are what you expect. If a row looks wrong, tell Claude only which person (for example `Legacy staff 2`) and which column, never the amount. The table under `Skipped` that has the column `Legacy staff` says which number each person has: paste the number, never the name. Then nothing goes live until the cause is found.

Five of the six old transfers do not say who entered them. For those, CSPS shows "Legacy import" as the person who recorded them. The people who gave and got the money are right.

A staff member renamed after the import shows as an order notes difference. That is accepted (16 D-81), which is why the rule above matters: the reconcile runs straight after the import, before staff use the site.

**The committed summary** holds counts only. Its result line is `Result: pass` or `Result: fail`. The line after it says which database the file describes: `Database: rehearsal` or `Database: live`. Its sums read only `match` or `differ`.

Which file a run writes:

- A run on a database on this PC, so every rehearsal, writes `.planning/phases/17-legacy-data-cutover/17-REHEARSAL-RECONCILIATION.md`.
- A run on the live database writes `.planning/phases/17-legacy-data-cutover/17-RECONCILIATION-SUMMARY.md`.
- A `--live` connection that names this PC's LocalDB counts as a rehearsal. Any other server name counts as live, also another name for this PC, such as `localhost`.
- After you have signed off the live report, do not run `reconcile --live` again unless Claude has said the signed file is committed: a new run writes over it.

No run writes `.planning/phases/16-legacy-data-import/16-RECONCILIATION-SUMMARY.md`. It is the signed record of Phase 16 and stays as it is.

## The pass bar

The rehearsal passes with two clean runs in a row, plus one interrupted run, each reconciling at 100% (16 D-27). You watch the final clean run, read its private report and sign it off with a dated ruling (16 D-13, D-28).

Write down the full file name of the report you sign. On the day of the import you open that same file again. The time in the name is UTC, so an evening run can show the next day.

## What to paste back

Paste only these:

- the exit codes,
- the step times from the table,
- the commit line, the first line of the table,
- the count lines that start with `Orders`, `Company expenses` and `Money transfers`,
- the lines that start with `People and times` and `Money on hand`,
- the result line of the committed summary,
- if the script stopped, the sentence it stopped with.

None of these lines holds a name or an amount.

Never paste names, amounts or connection strings, and never paste the private report, the Manager file or the Admins file.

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
