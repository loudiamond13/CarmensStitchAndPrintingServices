# Runbook: bring the legacy data into the live site

*Created: 2026-12-24T01:10:00-06:00 · Updated: 2026-12-24T03:27:18-06:00*

This is the Phase 17 plan for putting the shop's old orders, payments and expenses into the live site. You do every step on the host, on GitHub and on your PC. Claude checks each result before the next step starts.

Every step has the same five lines:

- **Who:** who does it.
- **What to do:** the actions.
- **Paste back:** what you send to Claude.
- **Claude checks:** how Claude verifies it.
- **Stop if:** the case where you stop and tell Claude, instead of going on.

Go one step at a time. Do not start step N+1 until Claude has said step N is verified. Claude records each result in `.planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md`.

Words used here: "the panel" is the SmarterASP.NET control panel. "The holding page" is the "Updating, back in a minute" page. "The drill" is the script that proves a backup by restoring it on your PC.

## Rules for every step

- A secret goes only into the place a step names (a host settings page, a GitHub secret prompt, your password manager). It never goes into chat, an issue, a file in the project folder or an email.
- You paste counts, dates, exit codes and the short answers a step asks for. Never names, amounts, log lines or connection details.
- Claude never sees the connection string and never opens the `_local` folder. Claude never contacts the live site, the host or its database unless you say so in so many words.
- While the holding page is up, do not run the Deploy workflow with action `deploy`: a Deploy takes the page down (17 D-02). The actions `offline` and `online` only put the page up and take it down.
- The import and the reconcile use the app login, never the owner login (16 D-20). The app login is the extra database user with the two read and write roles. The owner login is the database's main login.
- Before the drill or any other database work on your PC, run the shared-machine check in [backup-restore.md](backup-restore.md), "Restore it on this PC", step 1.
- Backups, screenshots and notes with shop data stay in `_local`. Never commit them, upload them to GitHub, email them or paste them into chat.
- The old system's backup is never uploaded anywhere.

## Before the day

Steps 1 to 5 are done days before the import. They import nothing. No import happens until a restore has worked once on the live site (17 D-17).

## Step 1. The certificate fingerprint (17 D-15)

**Who:** You.

**What to do:**

1. The Deploy workflow can check that it talks to your host by the fingerprint of the Web Deploy certificate. Save it once, before the deploy. It is an extra check on top of the normal one ([deploy.md](deploy.md), "Secrets and variables").
2. In Windows PowerShell, in the project folder, put your own host name in the third line. It is the `win####.site4now.net` part of the Web Deploy address. Then paste the whole block. It saves the fingerprint as a GitHub secret and prints only the end date.

   ```powershell
   & {
       $ErrorActionPreference = 'Stop'
       $webDeploy = 'win####.site4now.net'   # your real Web Deploy server
       $client = New-Object System.Net.Sockets.TcpClient($webDeploy, 8172)
       $ssl = New-Object System.Net.Security.SslStream($client.GetStream(), $false, { $true })
       $ssl.AuthenticateAsClient($webDeploy)
       $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($ssl.RemoteCertificate)
       $hash = [System.Security.Cryptography.SHA256]::Create().ComputeHash($cert.RawData)
       ($hash | ForEach-Object { $_.ToString('x2') }) -join '' | gh secret set WEBDEPLOY_CERT_SHA256
       "Certificate ends: $($cert.NotAfter.ToString('yyyy-MM-dd'))"
       $ssl.Dispose(); $client.Dispose()
   }
   ```

3. The dry run in step 2 proves the saved value.
4. Know what a renewed certificate does. If the host renews it, `deploy`, `offline` and `online` all refuse to run, say that the certificate does not match, and change nothing. Run this step again to save the new value.
5. If the holding page is up at that moment and you must take it down without the workflow, delete the file `app_offline.htm` from the site's folder, by FTP or with the panel's file manager. Nobody has tried this on this host. If you do not find the file, or it will not delete, tell Claude.

**Paste back:** "set", and the certificate's end date. Never paste the fingerprint or the server's name.

**Claude checks:** `gh secret list` shows `WEBDEPLOY_CERT_SHA256` with today's date. It shows names and dates only, never values.

**Stop if:** the block shows an error (nothing is proven, so tell Claude), `gh` is not signed in, or the certificate ends before the day you expect to import, or within three weeks.

## Step 2. Scan, dry run and deploy (17 D-03)

**Who:** You run each command, or say "go" for that one run in your own words and Claude starts it.

**What to do:**

1. Claude names the 40-character commit: the merged commit on `main` that you want live, with a green CI run. Do this step within 14 days of the merge, while CI still keeps the package. Claude also confirms that this commit needs no database change. If it needs one, stop: [deploy.md](deploy.md), "Migrations before a deploy", comes first.
2. Start the ZAP scan before anything else merges, because it scans the newest commit on `main`. Wait until it is green.

   ```powershell
   gh workflow run zap.yml --ref main
   ```

3. Start the dry run. It only reads, and with the secret of step 1 it also checks the certificate. Wait until it is green.

   ```powershell
   gh workflow run deploy.yml --ref main -f action=deploy -f sha=<sha> -f dry_run=true
   ```

4. Deploy the same commit. Visitors see "Updating, back in a minute" for a short time. Wait until it is green.

   ```powershell
   gh workflow run deploy.yml --ref main -f action=deploy -f sha=<sha>
   ```

5. Open the site, sign in, and open the Orders page.
6. Keep a copy of the database script from the same package. A rebuild may need it, the releases on GitHub do not hold it, and CI keeps the package for 14 days only. The first command lists the CI run of the commit: take the number of the run whose event is `push`.

   ```powershell
   gh run list --workflow ci.yml --branch main --commit <sha> --status success --json databaseId,event
   gh run download <CI run number> -n csps-package-<sha> -D _local\package-<sha>
   ```

**Paste back:** the three run numbers (the number at the end of each run's address), "signed in: yes or no", and "script saved: yes" when `_local\package-<sha>\csps-migrations.sql` is there.

**Claude checks:** the scan, the dry run and the deploy are green and name the same commit, and the deploy made a release.

**Stop if:** a run is red. If the dry run says the certificate is not trusted or does not match, tell Claude and do not tick `allow_untrusted_certificate`. If the deploy is red, its summary says what it already did: it rolled back, or it left the holding page up ([deploy.md](deploy.md), "Recover with the online action").

## Step 3. Check the production facts (CUT-01)

**Who:** You.

**What to do:**

1. Start the live audit, and wait for it to finish ([deploy.md](deploy.md), "After the smoke test: the live audit").

   ```powershell
   gh workflow run live-audit.yml --ref main
   ```

2. HTTPS redirect and HSTS were checked by the smoke test of the deploy in step 2. You do nothing for these two.
3. In the panel's query tool, on the live database, run these look-only queries. The first shows the compatibility level (expect 170) and read committed snapshot (expect 1). The second shows the size used, in MB, against the 1000 MB limit.

   ```sql
   SELECT compatibility_level, is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME();
   SELECT CAST(SUM(size) * 8.0 / 1024 AS decimal(10,1)) AS AllocatedMB FROM sys.database_files;
   ```

4. Check that the app login has only `db_datareader` and `db_datawriter`. This query lists every database user and its roles, so replace the user name with `extra-user` before you paste it.

   ```sql
   SELECT dp.name AS UserName, rp.name AS RoleName
   FROM sys.database_role_members AS m
   JOIN sys.database_principals AS dp ON dp.principal_id = m.member_principal_id
   JOIN sys.database_principals AS rp ON rp.principal_id = m.role_principal_id
   WHERE dp.name NOT IN ('dbo');
   ```

5. Open the site in a browser and read the end date of its certificate (from the icon beside the address).
6. Send one test email: Site Content, the Business Info tab, the Quote alerts card, **Send Test Email**. It goes to the saved Quote alerts address. In Gmail, open it, choose "Show original", and read SPF, DKIM and DMARC. Each must read pass. If that address is not read in Gmail, tell Claude.

**Paste back:** values only. The live audit's run number, the two numbers, the size, the roles (name replaced), the certificate's end date, and SPF, DKIM and DMARC as pass or fail. If a database name shows anywhere, write it as `db_…_cspsdb`.

**Claude checks:** each value against the expected one, and writes it into [HOSTING-RECORD.md](../../.planning/HOSTING-RECORD.md) with today's date. A value that was not seen stays Unverified, with the reason.

**Stop if:** the level is not 170, the snapshot reads 0, the app login has any other role, an email check does not read pass, the certificate ends soon, the database is near its limit, or the live audit is red.

## Step 4. Get ready for the practice (17 D-11, D-18)

**Who:** You. Claude writes down the route.

**What to do:**

1. Send the host's support a free ticket with four questions. If anything would cost money, stop.
   - Can the panel restore a backup over an existing database, and does that overwrite it?
   - If not, how is a backup restored into a new database, on a plan with one database?
   - What happens to the extra database user after that?
   - Can a deleted database be brought back, and for how long?
2. Write down or screenshot what lives only in the database, and keep it in `_local`: Business Info, opening hours, closures, product line prices, testimonials, the Gallery entries and page pictures (keep the picture files), the quote alerts address and the quote requests.
3. Read the three counts from the staff pages and write them down. Do this while the site is open, because the holding page hides these pages.
   - Orders: on the Orders page, the first number in the line under the page title (it counts every order, also the finished ones the list hides), plus the Deleted Orders list (Manager only), added together.
   - Users: the Users page with Status set to All statuses.
   - Quote requests: the Quote Requests page with each Status filter in turn (Open, Converted, Closed and Spam), added together.
4. In the panel, read the names of the buttons beside the database. Look only and press nothing. The host's help pages show "Backup Database" and "Restore Database". Nobody has seen on this account whether a restore button shows beside a database that is in use.

**Paste back:** support's answers in your own words (no ticket number or account name), "written down: yes", the three counts and the button names.

**Claude checks:** the answers and the button names against the two routes of "The undo" below, and writes down which route the panel offers. If the host does it with other clicks, or support has to do it, Claude first writes those steps under the route with the same result: over the live database, or into a new one.

**Stop if:** support says a restore is not possible on this plan, or it costs money. Then the import waits (17 D-17).

## Step 5. Practise the undo (17 D-11, D-17, D-18)

**Who:** You, one item at a time. Claude checks each answer.

**What to do:**

1. Start only after Claude has said which route the panel offers.
2. Wait a few minutes after the last email the site sent. A queued email inside the backup would be sent again after a restore.
3. Read the three counts again (step 4, item 3), then go straight to item 4. A quote request can still arrive in between. Item 6 says what to do then.
4. Put the holding page up and wait until the run is green. Then open the home page and the staff sign-in page: both show "Updating, back in a minute".

   ```powershell
   gh workflow run deploy.yml --ref main -f action=offline
   ```

5. In the panel, back up the database. Download the file into `_local`, named like `csps-live-practice.bak`. The help pages say the file lands in the account's `db` folder, which you reach by FTP. If what you get is not a `.bak` file, stop and tell Claude.
6. Tell Claude you are about to run the drill, so Claude can stop its own copy of the PC's database server first: the two can lock each other out. Run the shared-machine check, then prove the file with the drill, in the project folder. Replace `<file>` and each `<n>` with yours. If the drill copy already exists, add `-Replace`. If only the quote request count is wrong, and it is higher by exactly the requests whose alert emails came in after you counted, run the drill again with the higher number and `-Replace`, and write that number down as the backup's count. Any other mismatch means the backup is not proven: stop.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -BakPath _local\<file>.bak -ExpectedOrders <n> -ExpectedUsers <n> -ExpectedQuoteRequests <n>
   ```

7. Do "The undo" below, with the route the panel offers and this backup.
8. Answer six checks:
   - Which restore button did you use, and did it warn that it overwrites?
   - Does `/health` say Healthy, and does sign-in with the emailed code work?
   - Are the database and user names unchanged, or new? Say only "unchanged" or "new".
   - Are the level 170 and the snapshot setting 1?
   - Does the app user have only its two roles?
   - Is there an "Undelete" button anywhere for databases?
9. Drop the drill copy.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -Drop
   ```

The practice passes when the site is healthy, sign-in works, the counts are equal and the numbers and roles are right. Either route counts (17 D-18). If it fails, the import waits until a restore has worked once on the live site (17 D-17), with host support's help if needed.

**Paste back:** "both pages paused", the three counts, "All checks passed" from the drill, the six answers and the counts you see after the restore.

**Claude checks:** the pause and opening runs are green, the drill passed with those counts, the counts after equal the counts before, the numbers are 170 and 1 and the roles are right. Claude records whether the practice passed, and by which route.

**Stop if:** a run is red, a panel page looks different, a price shows, or `/health` is not Healthy. If the drill does not say "Overall: All checks passed", nothing has changed yet: open the site with action `online` and tell Claude.

## The undo

The undo puts the live database back as it was in the backup. Everything entered after that backup is lost: orders, settings, quote requests, password changes and deactivated accounts. Step 5 uses it for the practice. On the day it can be used until you accept the sample orders. After that, problems are fixed on the live site (17 D-10).

### Before either route

1. **Copy the quote requests.** If the site is open, or was open at any time since the backup, copy by hand every quote request sent since the backup (17 D-10). Use the Quote Requests page and look under all four Status filters. Copy the whole message, save any photo, and keep the copies in `_local`. If the holding page is already up again, open the site once more for this with action `online`, because the alert emails hold only the first 300 characters of a message.
2. **Put the holding page up.** Then compare your copies with the quote alert emails. If a request came in between, open the site once more and copy it too.

   ```powershell
   gh workflow run deploy.yml --ref main -f action=offline
   ```

3. **Check that the backup is proven.** Use the backup from before the import (in the practice, the backup of step 5). It stays as it is, and no new backup is made for an undo. The drill must have said "Overall: All checks passed" for this very file on your PC. If it has not, run `Restore-BackupDrill.ps1` now, as in step 5, item 6, with the counts written down with that backup.
4. **Follow the route that passed the practice, and no other.** In the practice itself, follow the route Claude named in step 4.

### Route A: over the live database

Use this when the panel can restore a backup over the database that is there.

1. On the panel's database page, find the button that restores a backup beside the live database. The help pages call it "Restore Database". If the page looks different, stop and tell Claude.
2. Give it the downloaded file. If the panel wants the file in a folder first, the help pages name the account's `db` folder, reached by FTP.
3. Pick the CSPS backup you proved, by its name and date. Never the old system's backup.
4. Read what the page says before you confirm: it must be the live database. Then restore. If it asks for an empty or a new database instead, stop and tell Claude. That is Route B, which needs your yes.

### Route B: into a new database

Use this when the panel restores only into a newly created database. The plan allows one database, so the live one is deleted first, and only with the proven backup and your yes at that moment (17 D-18). The site stays paused until the new database works.

- **(a)** The backup is proven (item 3 above), and Claude has said so.
- **(b)** Claude asks you right then whether the live database may be deleted. Do nothing until you have answered. Only your yes to that question counts (17 D-18). An earlier yes does not. If you say no, open the site again with action `online`.
- **(c)** Delete the live database in the panel, only after that yes (17 D-18).
- **(d)** Create a new SQL Server 2025 database. If the panel shows a price, stop and tell Claude: only free options are allowed.
- **(e)** Put the downloaded file where the panel wants it (the help pages name the account's `db` folder). Then use "Restore Database" beside the new database and pick the CSPS backup you proved. If the page looks different, stop and tell Claude.
- **(f)** Make the app user work again. The user inside the backup is cut off from the new database's login, even with the same name. If the panel shows that extra user, remove it. Make it again on "Create SQL User / Extra DB User", for the new database, with only `db_datareader` and `db_datawriter`. If the panel refuses the old name, use a new name. A name has at most 32 characters. A password has 8 to 20 letters and digits. Keep both in your password manager.
- **(g)** Put the new connection details into the host setting `ConnectionStrings__Csps`, built as in [cutover-runbook.md](cutover-runbook.md) Step 4. Never put them into chat. Keep them where you kept the old ones, because the import asks for them too. Restart the app pool.

### After the restore, by either route

1. In the panel's query tool, run the first query of step 3, item 3. Expect 170 and 1. If the level is not 170, stop and tell Claude.
2. If the snapshot setting reads 0, set it again with the main login, on the live database, in the query tool or SSMS as in [cutover-runbook.md](cutover-runbook.md) Step 6. Then run the query again.

   ```sql
   ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
   ```

3. Read the roles with the query of step 3, item 4. The app user has only `db_datareader` and `db_datawriter`. If a second user shows, such as the old one from the backup, tell Claude.
4. Open the site and then `/health`. It must say Healthy. That only proves the site reaches the database, so go on with the next two items.

   ```powershell
   gh workflow run deploy.yml --ref main -f action=online
   ```

5. Sign in with the emailed code. Do this straight after item 4. Other staff may have to sign in again. A restore can undo what happened to accounts after the backup, so deactivate or lock again any account deactivated or locked since then. On the Users page, check every email address and role: an old address would get that person's sign-in codes again. Make again any account added since the backup. A staff member who changed a password since then has the old one again and changes it. Then each staff member opens the user menu and chooses **Sign Out Other Devices**, because a sign-in that was ended after the backup can work again.
6. Read the three counts (step 4, item 3). They must equal the counts written down with the backup. A quote request sent after the site opened adds one.
7. Do this before the next daily Maintenance run (about 03:17 Manila time, often later). If a photo was added after the backup, tell Claude: the restored database does not know it, so the run treats it as a stray and removes it for good once it is 2 days old ([maintenance.md](maintenance.md)). If the run went red while the page was up, press Run now after that check.

## The rebuild

Use this only if a restore fails and the site stays down. Go one item at a time with Claude, and keep the proven backup on your PC.

The plan allows one database. If an item here needs a database deleted first, that is done only after the drill has proven the downloaded backup and you say yes right before it (17 D-18), as in Route B.

1. Keep the holding page up.
2. If the database was deleted, look for an "Undelete" button. The help pages say it works for 7 days. Nobody has seen it on this account. If the database comes back, check the app user's roles (step 3, item 4) and go to item 6.
3. If there is no working database, make an empty SQL Server 2025 database, or use the new one from Route B. Add the extra app user with only `db_datareader` and `db_datawriter` ([cutover-runbook.md](cutover-runbook.md) Step 3). Stop if a price shows.
4. Try the panel restore into that empty database, with "Restore Database" and the proven backup. If it works, make the app user again as in Route B (f) and put the connection details in place as in (g). Then do "After the restore, by either route". The rebuild ends there.
5. Only if that restore does not work, apply `csps-migrations.sql` (the copy saved in step 2; if a newer version was deployed since, the copy from that version's package) with the main login, as in [cutover-runbook.md](cutover-runbook.md) Step 6. Then run the first query of step 3, item 3, and check the level and that read committed snapshot reads 1. If the snapshot reads 0, run the statement of "After the restore", item 2. If the level is not 170, stop and tell Claude.
6. If the database name, the user or the password changed, put the new details into `ConnectionStrings__Csps`. Restart the app pool.
7. Before you open an empty database, tell Claude. It makes every stored photo look like a stray, and the daily Maintenance run would remove them for good ([maintenance.md](maintenance.md)). Claude asks you whether to switch that workflow off (Actions, Maintenance, "Disable workflow") until the photos are settled.
8. Open the site with action `online` and check `/health`.
9. Only for an empty database: make the first Manager again with `tools/Csps.BootstrapManager`, as in [bootstrap-manager.md](bootstrap-manager.md), with the same email and the same first and last name as before. It needs the open site, because the site sends the invite. Set the certificate settings first ("What must be ready first" there). The command asks for the connection string at a hidden prompt.

   ```powershell
   dotnet run --project tools/Csps.BootstrapManager -- --email <your sign-in email> --first-name "<first name>" --last-name "<last name>" --confirm-database <database name> --public-base-url <the https address of the site>
   ```

10. Only for an empty database: Type in again what step 4 wrote down (Business Info, opening hours, closures, product line prices, testimonials, the Gallery, the quote alerts address). Answer the customers in your copied quote requests from your copies.

A rebuild from empty brings the site back, but it is never the way back for the import. The import waits until a restore has worked once on the live site (17 D-17).

## What never goes into chat or git

- Connection strings, passwords, keys, certificate text and the certificate fingerprint.
- Real server, database, site and account names. In files, only the masked forms `sql####.site4now.net`, `win####.site4now.net` and `db_…_cspsdb`.
- Customer and staff names, phone numbers, emails, amounts, order details and log lines.
- Backups, drill receipts, screenshots, your notes and anything else in `_local`.

If one of these slips into chat or a file, tell Claude at once, so it can be changed or removed.
