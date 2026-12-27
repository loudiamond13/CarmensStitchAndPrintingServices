# Runbook: the look-only live dry run

*Created: 2026-12-22T18:08:58-06:00 · Updated: 2026-12-27T01:24:45-06:00*

This is one dry run against the live database, from your PC (16 D-22). It writes nothing to the live database. No import is run.

It proves four things: your PC can connect, the app login can read what the import needs, the connection is encrypted, and the live database has every migration.

Run it yourself, in your own terminal window. Claude never runs this command and never sees the connection string (16 D-19). Never paste the string into a chat.

## Before you start

1. **The live database has every migration of the code you run.** This code adds a migration named `AddCompanyExpenseLegacyId`. Until the live database has it, the run stops and says that a migration is missing. Adding it changes the live database, so it is your decision and your step. You apply the reviewed script `csps-migrations.sql` with the database's main login, as in [deploy.md](deploy.md) "Migrations before a deploy" and [cutover-runbook.md](cutover-runbook.md) Step 6. Ask Claude which package holds the script.
2. **You are in the project folder that holds `_local`.** It is the folder with `Csps.slnx`. The run reads the verified backup and the Phase 3 receipt from `_local`. Never commit, upload or paste either.
3. **The legacy restore from the rehearsal is still there.** Check it:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -Status
   ```

   It should print `CSPS_Legacy_Restore: present (read-only: yes)`. `read-only: no` is fine here, because the run below starts with that. If it says `absent`, run the rehearsal again ([legacy-rehearsal.md](legacy-rehearsal.md)).
4. **You have the app login's connection string.** It is the value of the host setting `ConnectionStrings__Csps` in the control panel (see [cutover-runbook.md](cutover-runbook.md) Step 4). That is the app login, with `db_datareader` and `db_datawriter` only. Never use the owner login (16 D-20). The string names the database and has `Encrypt=True` or `Strict`. Use it without `TrustServerCertificate=True`: if yours holds that part, take it out where you keep the string, in your password manager. Type it only at the hidden prompt. Do not save it in a file.

## Run the dry run

In your own PowerShell window, in the project folder. First make the old data on this PC read-only. Do this every time, right before the dry run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -MakeReadOnly
```

It must say `CSPS_Legacy_Restore is now read-only.` If it says anything else, do not run the dry run. Tell Claude the sentence.

Then run:

```powershell
dotnet run --project tools/Csps.LegacyMigration -- dry-run --live
```

The hidden prompt shows `Connection string (hidden): `. Paste or type the string and press Enter. Nothing shows while you do. A dry run does not ask you to type the database name back.

When it ends, this shows the exit code:

```powershell
$LASTEXITCODE
```

## What a pass looks like

You see these, in this order:

1. `Target server: ...` and `Target database: ...`. Your screen shows the real names. Check that they are the live ones.
2. Maybe some `Transformed: ...`, `Listed: ...` and `Skipped: ...` lines. `Skipped:` at the start of a line is an old row left out on purpose, by one of your rulings.
3. `Orders: 91 would be imported, 0 skipped.`
4. `Company expenses: 189 would be imported, 0 skipped.`
5. `Money transfers: 6 would be imported, 0 skipped.`

The exit code is 0. There is no separate pass line: exit code 0 with all three count lines is the pass. The number before `skipped.` in a count line is what is in CSPS already. If a count differs, or that number is not 0, stop and tell Claude. Only in a resume on the day is it not 0 ([legacy-cutover.md](legacy-cutover.md), step 9).

The run leaves a small file, `_local/legacy-migration/dry-run.txt`, that names the live target. It stays on your PC. Never paste or commit it.

## The people check

It applies here too. The dry run reads the staff accounts from the live database and pairs the legacy users with them. You confirmed four matches by email and one unmatched user (17 D-35):

- Legacy staff 1, Legacy staff 2 and Legacy staff 4 each match one account with the role Admin.
- Legacy staff 5 is you, the Manager.
- Legacy staff 3 matches nobody and has no account.

So the three Admin accounts must be on the live site before this dry run, each with the same email as in the old system. You make them on the day ([legacy-cutover.md](legacy-cutover.md), step 7). An account that was not used yet, or that is inactive, still counts. An account that is missing, or has another email or role, stops the run. So does an account for Legacy staff 3.

If the pairs differ, the run stops with exit code 2 and "The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written." Then come lines with `Legacy staff` numbers and counts, and "Ask the owner to confirm the new pairs, then run again." Paste those lines to Claude. They hold no names.

## Encryption

Use `Encrypt=True` or `Strict` (16 D-39). With `Strict` the certificate is always checked, and `TrustServerCertificate=True` has no effect.

If the string has `TrustServerCertificate=True` (with `Encrypt=True`), the tool prints "Warning: the server certificate is not checked (TrustServerCertificate=True). Record this choice." Use it only as the last check in "If it cannot connect", and never for an import.

## Messages that stop the run

With these, the exit code is 2 and nothing is written.

| Message | What to do |
|---|---|
| No connection string was entered. | You pressed Enter with nothing typed, or this was not your own terminal window. Run it again there. |
| Refusing: the connection string could not be read. | Copy the whole host setting value again. |
| Refusing: the connection string must name the database. | Use the whole host setting value. |
| Refusing: the live connection must be encrypted (Encrypt=True or Strict). | Give the string with `Encrypt=True` or `Strict`. |
| Refusing: this database is not the rehearsal database. | The string points at this PC, or at a database the tool always refuses. Use the live string. |
| Refusing: AttachDBFilename is not allowed. | Remove that part from the string. |
| Refusing: Failover Partner is not allowed. | Remove that part from the string. |
| This backup is not the verified file. | The `.bak` in `_local` is not the verified one. Ask Claude. |
| The restore does not match the receipt. | Run the rehearsal again to rebuild the restore, or ask Claude. |
| The backup file or its receipt could not be read. | Check that you are in the project folder that holds `_local`. |
| The target database is missing migrations: {n} to apply. Apply the reviewed script first. | See "Before you start", item 1. |
| The target database has migrations this tool does not know: {n}. Use the tool build that matches the database. | The live database is newer than this code. Ask Claude which code to run. |
| Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again. | Paste the sentence to Claude and do nothing else. Never add or remove a transfer by hand (17 D-38). |
| Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again. | Paste the sentence to Claude and do nothing else. Never delete an account or make one again to fix it. |
| The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again. | Close the program that has `dry-run.txt` open, then run it again. |

Other messages:

- Lines that start with `Rejected:`, then `Rejected rows: {n}. Nothing was written.` The exit code is 2. Paste them to Claude. They hold legacy ids and reasons only.
- "Warning: The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first." The dry run goes on. Do not import yet: make the old data read-only as in "Run the dry run", then run the dry run again.
- "The dry run passed, but its receipt could not be saved, so a real run will be refused." The exit code is 1. Tell Claude.
- "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved." You pressed Ctrl+C. The exit code is 1. There is nothing to undo.

## If it cannot connect

The tool gives no reason when it cannot connect or sign in. You see the two target lines, then "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Fix the problem named by the step and run the dry run again. If it fails the same way, ask for help." The next line names the step "checking the backup and the restore". The exit code is 1.

If that line names another step, such as "reading the people of the target", the tool did connect. Skip this list and paste the lines to Claude.

1. Check the restore with `-Status`, as in "Before you start". The same step covers it.
2. Copy the host setting value again, in case part of it was lost.
3. Check that your PC can reach the server. Put the real server name in place of the masked one, and look for `TcpTestSucceeded`:

   ```powershell
   Test-NetConnection -ComputerName sql####.site4now.net -Port 1433
   ```

4. **The IP checklist** (16 D-23), in case the host only lets listed addresses connect:
   1. Find your PC's public IP address. A web search for "what is my IP" shows it.
   2. In the control panel, open the database and look for the list of addresses allowed to connect from outside. We have not seen that page, so its name may differ. If there is no such list, go to item 5.
   3. Add your IP address and give the entry a name such as `CSPS import`.
   4. Run the dry run once more.
   5. Make a note to remove the entry after Phase 17.
5. **The port.** Add `,1433` right after the server name in the string, like `sql####.site4now.net,1433`. If the control panel shows another port, use that one.
6. **The certificate, last.** If the server can be reached and the user and password are right, the host certificate may be the cause. Add `TrustServerCertificate=True` to the string and run once. The connection stays encrypted, but your PC no longer checks that it is really talking to the host, so do this only on a network you trust. It is for this tool only. If it works, say so: the choice is recorded. Never import with it: Claude first looks with you at why the certificate is not trusted.

## If remote SQL is blocked

If it still cannot connect, treat remote SQL as blocked. Stop and tell Claude what you saw. Nothing else is tried: no other route, tool or upload (16 D-18). You then decide how the live route goes.

## What to paste back

The tool prints the real server and database names. Never paste the two target lines. Look at them and say only if they are right. Paste only these:

- the exit code,
- the target lines name the live site: yes or no,
- which one you used: `Encrypt=True`, `Strict` or `TrustServerCertificate=True`,
- the three `would be imported` lines (there is no separate pass line),
- any line that starts with `Warning:`, and the messages of a run that stopped,
- if you added an IP entry, say so and give its name, but leave the address out.

Never paste the connection string, a user name, a password, a full server or database name, an IP address, or any file from `_local`.
