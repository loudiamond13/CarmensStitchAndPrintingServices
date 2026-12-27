# Runbook: bring the legacy data into the live site

*Created: 2026-12-24T01:10:00-06:00 · Updated: 2026-12-27T09:13:43-06:00*

This is the Phase 17 plan for putting the shop's old orders, payments and expenses into the live site. You do every step on the host, on GitHub and on your PC. Claude checks each result before the next step starts.

Every step has the same five lines:

- **Who:** who does it.
- **What to do:** the actions.
- **Paste back:** what you send to Claude.
- **Claude checks:** how Claude verifies it.
- **Stop if:** the case where you stop and tell Claude, instead of going on.

Go one step at a time. Do not start step N+1 until Claude has said step N is verified. Claude records each result in `.planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md`.

Words used here: "the panel" is the SmarterASP.NET control panel. "The holding page" is the "Updating, back in a minute" page. "The drill" is the script that proves a backup by restoring it on your PC. "The log" is `17-CUTOVER-LOG.md`, the file Claude writes each result into.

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
2. In Windows PowerShell, in the project folder, paste the whole block as it is. Change nothing in it. When it asks, type or paste your Web Deploy server and press Enter: the `win####.site4now.net` part of the Web Deploy address, with your own numbers. If more of the address comes along, the block takes it off. It then saves the fingerprint as a GitHub secret and prints only the end date. If it says that this is not a Web Deploy server name, nothing was saved: paste the block again.

   ```powershell
   & {
       $ErrorActionPreference = 'Stop'
       $typed = Read-Host 'Web Deploy server, like win####.site4now.net'
       $webDeploy = $typed.Trim() -replace '^[a-z]+://', '' -replace '[/?].*$', '' -replace ':\d+$', ''
       if ($webDeploy -notmatch '^win\d+\.site4now\.net$') { throw 'This is not a Web Deploy server name. Nothing was saved.' }
       $client = New-Object System.Net.Sockets.TcpClient($webDeploy, 8172)
       $ssl = New-Object System.Net.Security.SslStream($client.GetStream(), $false, { $true })
       $ssl.AuthenticateAsClient($webDeploy)
       $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($ssl.RemoteCertificate)
       $hash = [System.Security.Cryptography.SHA256]::Create().ComputeHash($cert.RawData)
       ($hash | ForEach-Object { $_.ToString('x2') }) -join '' | gh secret set WEBDEPLOY_CERT_SHA256 -R loudiamond13/CarmensStitchAndPrintingServices
       if ($LASTEXITCODE -ne 0) { throw 'The secret was not saved.' }
       "Certificate ends: $($cert.NotAfter.ToString('yyyy-MM-dd'))"
       $ssl.Dispose(); $client.Dispose()
   }
   ```

3. The dry run in step 2 proves the saved value.
4. Know what a renewed certificate does. If the host renews it, `deploy`, `offline` and `online` all refuse to run, say that the certificate does not match, and change nothing. Run this step again to save the new value.
5. If the holding page is up at that moment and you must take it down without the workflow, delete the file `app_offline.htm` from the site's folder, by FTP or with the panel's file manager. Nobody has tried this on this host. If you do not find the file, or it will not delete, tell Claude.

**Paste back:** "set", and the certificate's end date. Never paste the fingerprint or the server's name.

**Claude checks:** `gh secret list -R loudiamond13/CarmensStitchAndPrintingServices` shows `WEBDEPLOY_CERT_SHA256` with today's date. It shows names and dates only, never values.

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
2. Nothing to write down here. You know the site content by heart and chose to keep no written copy (17 D-29). Only a rebuild from an empty database would need it: Business Info, opening hours, closures, product line prices, testimonials, the Gallery, the quote alerts address and the quote requests.
3. Read the three counts from the staff pages and write them down. Do this while the site is open, because the holding page hides these pages.
   - Orders: on the Orders page, the first number in the line under the page title (it counts every order, also the finished ones the list hides), plus the Deleted Orders list (Manager only), added together.
   - Users: the Users page with Status set to All statuses.
   - Quote requests: the Quote Requests page with each Status filter in turn (Open, Converted, Closed and Spam), added together.
4. In the panel, read the names of the buttons beside the database. Look only and press nothing. On 2026-12-26 you saw **Backup** and **Restore** as icons beside the live database. The name shows when the mouse is over the icon. Restore worked in the practice of that day.

**Paste back:** support's answers in your own words (no ticket number or account name), the three counts and the button names.

**Claude checks:** the answers and the button names against the two routes of "The undo" below, and writes down which route the panel offers. If the host does it with other clicks, or support has to do it, Claude first writes those steps under the route with the same result: over the live database, or into a new one.

**Stop if:** support says a restore is not possible on this plan, or it costs money. Then the import waits (17 D-17).

## Step 5. Practise the undo (17 D-11, D-17, D-18)

**Who:** You, one item at a time. Claude checks each answer.

**What to do:**

1. Start only after Claude has said which route the panel offers.
2. Wait 10 minutes after the last email the site sent: a failing email is tried again for up to 10 minutes. A queued email inside the backup would be sent again after a restore.
3. Read the three counts again (step 4, item 3), then go straight to item 4. A quote request can still arrive in between. Item 6 says what to do then.
4. Put the holding page up and wait until the run is green. Then open the home page and the staff sign-in page: both show "Updating, back in a minute".

   ```powershell
   gh workflow run deploy.yml --ref main -f action=offline
   ```

5. In the panel, back up the database with the **Backup** icon beside it. Download the file into `_local`, named like `csps-live-practice.bak`. The help pages say the file lands in the account's `db` folder, which you reach by FTP. If what you get is not a `.bak` file, stop and tell Claude.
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

1. On the panel's database page, find the **Restore** icon beside the live database, next to **Backup**. The help pages call it "Restore Database". If the page looks different, stop and tell Claude.
2. Give it the downloaded file. If the panel wants the file in a folder first, the help pages name the account's `db` folder, reached by FTP.
3. Pick the CSPS backup you proved, by its name and date. Never the old system's backup.
4. Read what the page says before you confirm: it must be the live database. Then restore. If it asks for an empty or a new database instead, stop and tell Claude. That is Route B, which needs your yes.

### Route B: into a new database

Use this when the panel restores only into a newly created database. The plan allows one database, so the live one is deleted first, and only with the proven backup and your yes at that moment (17 D-18). The site stays paused until the new database works.

- **(a)** The backup is proven (item 3 above). Copy the file to a second place off this PC, such as a USB drive you keep safe (17 D-24). Then put the file into the account's `db` folder on the host, by FTP, and check that it has the same size there, in bytes, as on your PC. Tell Claude "second copy made, same size on the host". Go on when Claude has said so.
- **(b)** Claude asks you right then whether the live database may be deleted. Do nothing until you have answered. Only your yes to that question counts (17 D-18). An earlier yes does not. If you say no, open the site again with action `online`.
- **(c)** Delete the live database in the panel, only after that yes (17 D-18).
- **(d)** Create a new SQL Server 2025 database. If the panel shows a price, stop and tell Claude: only free options are allowed.
- **(e)** Check that the file of (a) is still in the `db` folder, with the same size. Nobody has seen whether item (c) also clears that folder: if the file is gone, put it there again. If the panel wants it in another place, put it there. Then use "Restore Database" beside the new database and pick the CSPS backup you proved. If the page looks different, stop and tell Claude.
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
6. Read the three counts (step 4, item 3). They must equal the counts written down with the backup. A quote request sent after the site opened adds one. If a count is wrong in any other way, put the page up again with action `offline` and tell Claude.
7. Do this before the next daily Maintenance run (about 03:17 Manila time, often later). If a photo was added after the backup, tell Claude: the restored database does not know it, so the run treats it as a stray and removes it for good once it is 2 days old ([maintenance.md](maintenance.md)). If the run went red while the page was up, press Run now after that check.

## The rebuild

Use this only if a restore fails and the site stays down. Go one item at a time with Claude, and keep the proven backup on your PC.

The plan allows one database. If an item here needs a database deleted first, that is done only after the drill has proven the downloaded backup, the second copy and the upload of Route B (a) are done (17 D-24), and you say yes right before it (17 D-18).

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

10. Only for an empty database: Type in again the site content from memory (17 D-29: Business Info, opening hours, closures, product line prices, testimonials, the Gallery, the quote alerts address). Answer customers from the quote requests you copied before the undo, if you have them. The quote alert emails hold only the first 300 characters of a message.

A rebuild from empty brings the site back, but it is never the way back for the import. The import waits until a restore has worked once on the live site (17 D-17).

## The day

Steps 6 to 15 bring the data in. There is no fixed time for the day (17 D-01): you name it when everything under "Before the day" is done. The holding page goes up before the backup and stays up until you have signed off the report (17 D-02).

## Step 6. Get ready (17 D-01, D-03, D-07)

Do this step again before every try, also after an undo.

**Who:** You name the day. Claude checks the tool and the site. Then you get your PC ready.

**What to do:**

1. Open the site in a browser and read the end date of its certificate, as in step 3, item 5. Tell Claude the date. If it still ends 2027-01-06, it was not renewed. Then Claude asks you first whether to wait or to go on (17 D-30), and the day is not named before you have answered.
2. Say that today is the day.
3. Claude confirms by name that everything under "Before the day" is done, including the live restore of step 5 and the route it took (17 D-17, D-18).
4. Claude checks the tool and the site, and tells you each result (17 D-03, D-07):
   - The log has the line "Rehearsal signed off" with a ruling newer than 17 D-39, and Claude reads the newest "Rehearsal commit" in it.
   - Since that commit, nothing the tool is built from has changed: the tool, its shared code, the domain, application and infrastructure projects, and the files that set the package and SDK versions.
   - The newest release is the one in the log's "Deployed" row, and the shared code in it is the same as in this checkout.
   - This checkout equals merged `main`, and it has no uncommitted change.
   - The last CI run on `main` is green, and the certificate of step 1 does not end within three weeks.
   - The table "The cutover" in the log holds no row of an undone try.
5. If the tool or the shared code has changed, the day waits: you rehearse again and sign again ([legacy-rehearsal.md](legacy-rehearsal.md)). When the change is in `src`, you also deploy again (step 2), and you save that version's `csps-migrations.sql` again (step 2, item 6).
6. Plug in the laptop, turn sleep off, and use a wired network if you can.
7. Run the shared-machine check in [backup-restore.md](backup-restore.md), "Restore it on this PC", step 1.
8. Tell Claude you are about to use the PC's database server, so Claude can stop its own copy of it. Close any other session in the Claude app that uses it. The app's copy and your terminal's copy can lock each other out.
9. Check the restore of the old system's data:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -Status
   ```

10. On GitHub, open the Actions page and check that no Deploy run is in progress.
11. Have the Admins file of the rehearsal at hand: `_local/legacy-migration/rehearsal-admins.txt`. Step 7 needs its emails and names. Never paste it.
12. On the Users page, set Status to All statuses and look which accounts exist. Change nothing yet. The first time you see only yourself. After an earlier try you see four people: you, and the three Admins, who are Inactive or still Active.

**Paste back:** the end date of the site's certificate, the status line, "no deploy running", "plugged in, sleep off", "Admins file at hand", and how many users you see and how many are Inactive.

**Claude checks:** the status line starts with `CSPS_Legacy_Restore: present`, and each check of item 4 passes.

**Stop if:** the certificate was not renewed and you have not decided yet, or a check fails. Nothing has changed yet. Claude says which check failed, and the day waits until it passes.

## Step 7. Make the accounts, count, then put the holding page up (17 D-02, D-35)

The accounts come first for two reasons. The import finds the old staff by their email, so the accounts must be there. And an account that is in the backup is still there after an undo (17 D-33).

**Who:** You, by hand (17 D-35). No tool makes them, and Claude does not.

**What to do:**

1. Open the Users page and the Admins file side by side.
   - **If the three accounts are not there yet:** press **Add User**, once each for Legacy staff 1, Legacy staff 2 and Legacy staff 4. Use the same email and the same names as in the Admins file. Leave the role on Admin and the access on "Email an invitation" (17 D-37), then press **Create User**. Make no account for Legacy staff 3.
   - **If they are there from an earlier try:** they may be Inactive or still Active. Look at each row. If it says Inactive, press the small button whose name starts with **Activate**. The name shows when the mouse is over it. If it says Active already, leave it as it is. Make no new one.
   - **If only some of them are there:** look at those rows in the same way, and make only the missing ones.
2. Set Status to All statuses. You must see 4 users, all Active, and in the Role column 3 Admins and 1 Manager. The tool refuses any other role. "Invite pending" or "Invite expired" beside a name is fine. Compare the three emails with the Admins file, letter by letter.
3. Tell the three to wait. They keep the email with the link and enter nothing on the site until you say so in step 17. The link works once and for 7 days. While the holding page is up it does not open.
4. Wait 10 minutes after the last email the site sent, the invitations included (17 D-26). A queued email inside the backup would be sent again after a restore. The holding page stops the site from sending, so wait before you put it up.
5. Read the three counts (step 4, item 3) and write them down. Users must be 4. Then go straight to item 6.
6. Put the holding page up and wait until the run is green.

   ```powershell
   gh workflow run deploy.yml --ref main -f action=offline
   ```

7. Open the home page and the staff sign-in page. Both show "Updating, back in a minute".
8. From here until step 13, run no Deploy (17 D-02).

**Paste back:** "3 Admins and the Manager, all active", "emails compared", "waited 10 minutes", the three counts and "both pages paused". Never a name or an email.

**Claude checks:** the counts show 4 users, the pause run is green, and writes it into the log.

**Stop if:** you do not see 4 users, or an email or a role is not the one in the Admins file: do not put the page up, and tell Claude. If the run is red, or a page still shows the site, nothing is imported: open the site with action `online` and tell Claude.

## Step 8. Make and prove the fresh backup

This backup is the only way back from the import.

**Who:** You.

**What to do:**

1. In the panel, back up the database. Download the file straight into `_local` and give it a name no other file there has, like `csps-live-before-import-2.bak`. Keep the older backup files where they are. If what you get is not a `.bak` file, stop and tell Claude.
2. Check that it is a new file. The drill alone cannot tell: on 2026-12-26 an old backup was taken by mistake. Paste this block as it is, in the project folder. When it asks, type the name of the new file. It changes nothing.

   ```powershell
   & {
       $ErrorActionPreference = 'Stop'
       $name = (Read-Host 'Name of the new backup file').Trim().Trim('"')
       $new = Get-Item -LiteralPath (Join-Path '_local' $name)
       $older = @(Get-ChildItem -Path _local -Filter *.bak -File -Recurse | Where-Object { $_.FullName -ne $new.FullName })
       $hash = (Get-FileHash -LiteralPath $new.FullName -Algorithm SHA256).Hash
       $same = @($older | Where-Object { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash -eq $hash })
       "Older files compared: $($older.Count). Same as an older file: $($same.Count)."
       "SHA-256 starts with $($hash.Substring(0, 8).ToLowerInvariant())."
   }
   ```

   It must say `Same as an older file: 0.` If it says 1 or more, it is an old file, whatever its name says: do not use it. Download the backup of today again and run the block again. If it says `Older files compared: 0`, nothing was compared: tell Claude. If it shows a red error, check the name and paste the block again.
3. Prove the new file with the drill, as in step 5, item 6, with the counts of step 7. The users are 4.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -BakPath _local\<file>.bak -ExpectedOrders <n> -ExpectedUsers 4 -ExpectedQuoteRequests <n>
   ```

4. If only the quote request count is off because a request came in late, do what step 5, item 6 says.
5. Drop the drill copy.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -Drop
   ```

**Paste back:** the two lines of the block, and "All checks passed" from the drill.

**Claude checks:** the first 8 characters of the SHA-256 are not those of an earlier backup in the log, the drill passed with those counts and 4 users, and the pause of step 7 is still the last Deploy run. Claude writes the backup into the log.

**Stop if:** the file is still the same as an older one after a second download, or the drill does not say "Overall: All checks passed". Nothing is imported: open the site with action `online` and tell Claude.

## Step 9. The dry run

It reads and writes nothing.

**Who:** You, in your own terminal window.

**What to do:**

1. Make the old data on this PC read-only. Do this every time, right before the dry run, also when step 6 said yes.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -MakeReadOnly
   ```

   It must say `CSPS_Legacy_Restore is now read-only.` If it says anything else, do not run the dry run. Tell Claude the sentence.

2. Have the app login's connection string ready, without `TrustServerCertificate=True`. If yours holds that part, take it out where you keep the string, in your password manager, before you copy it.
3. In the project folder, run:

   ```powershell
   dotnet run --project tools/Csps.LegacyMigration -- dry-run --live
   ```

4. Paste or type the app login's connection string only at the hidden prompt, `Connection string (hidden):`. [legacy-live-dry-run.md](legacy-live-dry-run.md), "Before you start", item 4, says where it is. Nothing shows while you type.
5. Look at the two target lines on your screen. They must name the live server and database.
6. Show the exit code with `$LASTEXITCODE`.

The first run shows three count lines, with exit code 0:

- `Orders: 91 would be imported, 0 skipped.`
- `Company expenses: 189 would be imported, 0 skipped.`
- `Money transfers: 6 would be imported, 0 skipped.`

In a resume, what is saved already shows as skipped, so the two numbers on each line add up to 91 orders, 189 company expenses and 6 money transfers. The six transfers are always together: 6 and 0, or 0 and 6.

Lines that start `Transformed:` or `Listed:` are normal.

"Skipped" means two things: a line that starts `Skipped:` is an old row left out on purpose, by one of your rulings, and the number before `skipped.` in a count line is what is in CSPS already. Both are normal.

A line that starts `Warning:` means: do not import yet.

- If it is about the server certificate, do item 2 again, then run the dry run again.
- If it is about the legacy restore, do item 1 again, then run the dry run again.

**Paste back:** the three count lines and the exit code. Never the target lines.

**Claude checks:** the numbers, and that the exit code is 0.

**Stop if:** the run ends with exit code 0 but the numbers are not these: do not import, and follow "If the day cannot go on". For every other end, find the line in "What the screen says, and what to do".

## Step 10. The import

Start within 60 minutes of the dry run.

**Who:** Claude checks first. Then you run the command.

**What to do:**

1. Claude confirms two things: the tool is still the signed one, and only the logged pause has run since step 7. If one of them is not so, nobody imports, and "If the day cannot go on" says what follows.
2. Claude writes "started" into the log's row `Live import`, and only then says go.
3. Run:

   ```powershell
   dotnet run --project tools/Csps.LegacyMigration -- import --live
   ```

4. Paste or type the connection string at the hidden prompt, as in step 9.
5. At `Type the database name to continue:`, look at the lines above it first.
   - If a line that starts `Warning:` shows, do not type the name. Press Ctrl+C. Take `TrustServerCertificate=True` out of the string in your password manager, tell Claude, then run the command again. Nothing was written, and this does not use up the resume.
   - If no such line shows, type the database name exactly as the line `Target database:` shows it, then press Enter.
6. Show the exit code with `$LASTEXITCODE`.

A pass shows three count lines, with exit code 0:

- `Orders: 91 imported, 0 skipped.`
- `Company expenses: 189 imported, 0 skipped.`
- `Money transfers: 6 imported, 0 skipped.`

**Paste back:** the three count lines and the exit code. Never the target lines or the name you typed.

**Claude checks:** the numbers and the exit code, and writes them into the row `Live import`. When the first import ends with exit code 2 or 64, or was cancelled at a prompt, Claude writes "refused, nothing written" into that row, and "started" again before you run the command again. The line `This database already holds the full legacy import.` is the exception: it counts as started. In a resume the row is never set back.

**Stop if:** the run does not end with those three lines and exit code 0. Find the line in "What the screen says, and what to do" and do only what its row says. Before the one resume, Claude confirms the two things of item 1 again. If one of them is not so, nobody imports, and "If the day cannot go on" says what follows: it is not the same before and after the import has started.

## Step 11. The reconcile (17 D-19)

Do it straight after the import, while the holding page is still up and before anyone records a money transfer on the site. A transfer that staff record looks like a mistake to the check. The page stays up until you have signed in step 12, so nobody can record one. Nobody changes a name on the Users page or in a profile before the check has passed. A changed name would show as a difference in the notes. The check reads both databases and compares them. It changes no data.

**Who:** You.

**What to do:**

1. Run:

   ```powershell
   dotnet run --project tools/Csps.LegacyMigration -- reconcile --live
   ```

2. Paste or type the same connection string at the hidden prompt. If the tool did not ask for the connection string, `--live` was missing: that result is not about the live site. That run also wrote over the signed rehearsal summary, `17-REHEARSAL-RECONCILIATION.md`. Tell Claude, who puts the signed file back from git. Then run the command again as written above.
3. Show the exit code with `$LASTEXITCODE`.

A pass shows `Reconciliation: passed. Every difference is explained.` with exit code 0, and ends with `Written: the private report.` and `Written: the committed summary.` Expect 91 orders, 202 items, 152 payments (3 more became notes), 52 discounts, 266 order expenses, 189 company expenses and 6 money transfers. Then expect these lines:

- `Order rows: 91 orders compared, 0 differ.`
- `People and times: 952 records compared, 0 differences.`
- `Money on hand: 4 people compared, 0 differences.`

If the reconcile stops, is refused or cannot write a report, the page stays up and you run it again. It only reads, so this is not a stop (17 D-19). If it still cannot finish, Claude looks at it with you before anything else.

**Paste back:** the exit code, the result line, the count lines, the "People and times" line and the "Money on hand" line. They hold no names or amounts. Never the target lines.

**Claude checks:** each number against the expected one, 952 included, that the money of 4 people was compared, and that `17-RECONCILIATION-SUMMARY.md` was written just now and says `Database: live`.

**Stop if:** a number is not the expected one: do not sign, and let Claude look at it with you. For anything but a pass, find the line in "What the screen says, and what to do".

## Step 12. Read the report and sign it off

**Who:** You.

**What to do:**

1. Open the newest `reconciliation-....md` in `_local\legacy-migration`. It is private: it holds names and amounts.
2. Check that it says "Result: pass", every sum reads "match", no order row reads DIFFERS, 952 records were compared with 0 differences, and nothing is rejected.
3. Look at "Money on hand". It has one row for each of the four people: you and the three Admins. Open the rehearsal report you signed. It is the file whose name you wrote down at the sign-off, in the same folder. The time in a file name is UTC, so an evening run can show the next day. Compare each of the four rows. What the person received and paid, the transfers in and out, and the change must be the same as in the rehearsal. If one is not, do not sign. Say only which person, like "Legacy staff 2", and which column. The table in the report that has the column "Legacy staff" says which number each person has. Paste the number, never the name.
4. Reply in your own words "Live report signed off", with the date. The page stays up until then (17 D-02).
5. Do not run `reconcile --live` again until Claude says the signed summary file is committed: a new run writes over it.

**Paste back:** "Live report signed off" with the date, or what looks wrong, without names or amounts.

**Claude checks:** that the words are yours and that the summary says `Database: live`, records them as a dated ruling, and commits `17-RECONCILIATION-SUMMARY.md`.

**Stop if:** something looks wrong. Do not sign. A report you do not trust means "The undo" with the backup of step 8. Nothing is fixed on the spot (17 D-12).

## Step 13. Open the site

**Who:** You.

**What to do:**

1. Open the site and wait until the run is green.

   ```powershell
   gh workflow run deploy.yml --ref main -f action=online
   ```

2. Open `/health`, which must say Healthy. Then open the home page and sign in with the emailed code.
3. If the daily Maintenance run went red while the page was up, open it on GitHub (Actions, Maintenance) and press Run now.

**Paste back:** "open, Healthy, signed in".

**Claude checks:** the run is green, and writes it into the log.

**Stop if:** the run is red, `/health` is not Healthy or you cannot sign in: tell Claude, and do not go on to step 14. If the workflow refuses because of the certificate, step 1, item 5 says how to take the page down.

## Step 14. Check 10 sample orders (17 D-06)

The site is open now, so a visitor can send a quote request. Until your yes in step 15, the backup of step 8 is still the way back.

**Who:** You.

**What to do:**

1. Open the report of step 12 and go to its last section, "Sample orders". It lists 10 sample orders with the total, paid and balance to expect.
2. Look only: never press Save or Delete, and change nothing. On the Orders page, set Status to All statuses, then search for the order number: the page hides finished orders older than 30 days until you do. Open each of the 10 sample orders in the staff pages. Compare total, paid and balance, and look at the discount, the note about a deleted payment and the expenses.
3. Open the dashboard and your money on hand. Both have changed, because the old payments, expenses and transfers now count. The report shows the change in money on hand, under "Money on hand".
4. Open **My Money** and then the tab **Transfers**. It shows the six old transfers between the people. Five of them say "Legacy import" under "Recorded by", because the old system did not keep who entered them. That is right. The tab "All Staff" shows the money on hand of each person.
5. If you used the resume, look at nothing more, but know this. The audit log says "Legacy data imported" and shows no counts. If the first run stopped while it saved the transfers, it left no entry, and the entry of the second run holds `orders=0` and `company-expenses=0`, because it counts only what that run saved. That is right: the reconcile of step 11 decides, not this entry.

**Paste back:** only "10 of 10 match" or how many do not, then "dashboard OK" or not, "money on hand OK" or not, and "6 transfers seen" or not. No order numbers, names or amounts.

**Claude checks:** your answers, and writes them into the log.

**Stop if:** something does not look right. Change nothing and tell Claude. Do not say yes in step 15.

## Step 15. The point of no return (17 D-10)

**Who:** You.

**What to do:**

1. Decide whether the import stays, and say yes or no in your own words.
2. Your yes is the point of no return. It ends the way back: the backup of step 8 is no longer used to undo, and a later problem is fixed on the live site.
3. If you say no, do "The undo" with the backup of step 8. Its first item copies the quote requests of the open time.

**Paste back:** your yes or no.

**Claude checks:** that the answer is yours, and records it with the time in the log.

**Stop if:** you are not sure. Do not say yes yet. Look again, and remember that the longer the site is open, the more an undo would lose.

## What the screen says, and what to do

Find the line on your screen and do what its row says. The command you typed decides which rows are yours: dry run, import or reconcile. The exit code alone does not decide: a refused reconcile also ends with 2, but it compared nothing. `$LASTEXITCODE` shows the exit code.

**First check that the run was on the live site.** If the tool did not ask for the connection string, `--live` was missing. Then the run was on the practice database on this PC, and its lines say nothing about the live site, whatever they are. Tell Claude, and type the command again with `--live`. If it was the reconcile, Claude first puts the signed rehearsal summary back from git, because that run wrote over it. Such a run does not count as started and does not use up the resume (17 D-21).

**The one resume** is a fresh dry run (step 9) and then the import again (step 10), from the same checkout, with nothing changed in between (17 D-12). You get it once. Before it, Claude confirms the two things of step 10, item 1. A second stop of the import, or a real difference, means "The undo" with the backup of step 8. Nothing is fixed on the spot. Never delete an account or make one again between a stop and its resume: the records already imported belong to the old account.

| What you see | Exit code | What to do |
|---|---|---|
| The import ends with `Orders: 91 imported, 0 skipped.`, `Company expenses: 189 imported, 0 skipped.` and `Money transfers: 6 imported, 0 skipped.` In a resume, more show as skipped | 0 | Go on to step 11. If the two numbers on a line do not add up to 91 orders, 189 company expenses and 6 transfers, tell Claude. The reconcile still decides. |
| A typing slip or a mistyped command, in the dry run or the import, also in the resume: `No connection string was entered.`, `Refusing: the connection string could not be read.`, `Refusing: the connection string must name the database.`, `Refusing: AttachDBFilename is not allowed.`, `Refusing: Failover Partner is not allowed.`, `Refusing: the live connection must be encrypted (Encrypt=True or Strict).`, `Refusing: this database is not the rehearsal database.`, `Refusing: the typed name is not the database name.`, or the line that starts `Usage: dotnet run --project tools/Csps.LegacyMigration -- <` | 2, or exit code 64 for the usage line | Nothing was written. Type it again, in your own terminal window. This does not use up the resume (17 D-21). |
| The import: `Run a dry run first: no recent passing dry run matches this backup and target.` | 2 | The dry run is older than 60 minutes or no longer fits. Run the dry run again, then the import. This does not use up the resume. If the sentence comes back right after a new dry run, treat it as any other refusal. |
| The dry run or the import: `The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again.`, `The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first.` or `The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people.` | 2 | Nothing was written. If the file dry-run.txt is open in a program, close it. Do step 9 again from item 1, then go on. This does not use up the resume (17 D-21). |
| The dry run: the window closed, or no last line shows | none | It only reads. Run it again. This does not use up the resume. |
| The dry run ends with exit code 1, whatever it says, for example `Fix the problem named by the step and run the dry run again.` | 1 | Nothing was written: this is not a stop (17 D-12) and does not use up the resume (17 D-21). Put right what the step names (the network, LocalDB or a typed detail; never code, data or a setting) and run the dry run again. |
| The dry run fails the same way again, after you did what the row above says | 1 | Claude looks at it with you. Before the import has started: open the site again and take another day. After the import has started: the page stays up, no new backup is made, and "The undo" follows only if the resume cannot run at all. |
| The dry run or the import: `The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written.`, then lines about "Legacy staff" and `Ask the owner to confirm the new pairs, then run again.` | 2 | An account is missing, or it has another email or role than the one of step 7. Paste the lines to Claude: they hold no names. Before the import has started: open the site again with action `online`, put the account right as step 7 says, and start again at step 6 with a new backup. After the import has started: Claude looks at it with you first. The page stays up, and no new backup is made. |
| The dry run or the import: `Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again.` | 2, or 1 | No transfer was added (17 D-38). Paste the sentence and the exit code to Claude, and do nothing else. Never add or remove a transfer by hand. The page stays up until Claude has looked at it with you. With exit code 1 the import has started, and the orders and expenses of that run stay saved. |
| The dry run or the import: `Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again.` | 2 | This can come only after the import has started, because records are in already. The page stays up, and no new backup is made. Paste the sentence to Claude and do nothing else. Never fix it on the spot. |
| Any other refusal, or rejected rows (`Rejected rows:` and `Nothing was written.`), before the import has started | 2 | Paste the sentence or the rejected lines to Claude. Open the site again with action `online` and take another day. |
| Any other refusal of the resume, or rejected rows in it, after the import has started | 2 | The page stays up, and no new backup is made. Claude reads the sentence with you first. If nothing has to change, the resume goes on with a new dry run. If code, data or a setting would have to change, the resume cannot run: do "The undo" with the backup of step 8. |
| The import: `The run failed with an unexpected error.` | 1 | First look at the step it names. With `checking the backup and the restore` and `Saved so far: 0 orders, 0 company expenses, 0 money transfers.`, check the typed details: a wrong server name, user name or password is not refused, and a lost connection looks the same. A slip found there is typed again (17 D-21). Every other time it is a stop: use the one resume. If you have used it already, do "The undo". |
| The import: `The run was cancelled. Nothing partial was written` | 1 | Look at the next line. If it says `in the step "starting"`, you cancelled at a prompt and nothing was read or written: type it again. That does not use up the resume (17 D-21). Every other time, use the one resume. If you have used it already, do "The undo". |
| The import: `The run stopped on`, with a record and a code, then `Run it again after fixing the cause: what is already saved is skipped.` | 1 | Fix nothing today (17 D-12), whatever the line says. Use the one resume. A cause in the data stops it again. If you have used the resume already, do "The undo". |
| The import: `The import stopped before its summary entry was saved.` with `Ask for help before running it again.` | 1 | Paste the count lines. Claude checks them. If they make sense, use the one resume. If the resume then says `This database already holds the full legacy import.`, everything is in: go on to step 11. If the counts do not make sense, or you have used the resume already, do "The undo" (17 D-16). |
| The import: the window closed, or no last line shows | none | It counts as a stop: use the one resume. If you have used it already, do "The undo". |
| The import: `This database already holds the full legacy import.` | 2 | Everything is in. Go on to step 11. |
| The reconcile: `Reconciliation: passed. Every difference is explained.`, with `Written: the private report.` and `Written: the committed summary.` | 0 | Go on to step 12. |
| The reconcile: `unexplained differences` and `Cutover is blocked.`, whatever else it shows | 2 | Do "The undo" with the backup of step 8. Nothing is fixed on the spot (17 D-12). |
| The reconcile: `The reconcile failed with an unexpected error.` | 1 | The page stays up. Run the reconcile again; it only reads (17 D-19). If it still cannot finish, Claude looks at it with you before anything else. |
| The reconcile is refused: `No connection string was entered.`, a line that starts `Refusing:`, or the usage line | 2, or exit code 64 | Nothing was compared. The page stays up. Type it right and run the reconcile again (17 D-19). If it still cannot finish, Claude looks at it with you before anything else. |
| The reconcile: `The run was cancelled. Nothing partial was written`, or its window closed | 1 | The page stays up. Run the reconcile again (17 D-19). If it still cannot finish, Claude looks at it with you before anything else. |
| The reconcile: `Not written:`, with `Every difference is explained.` | 1 | The page stays up. Run the reconcile again (17 D-19). If it still cannot write the report, Claude looks at it with you before anything else. |

### If the day cannot go on

**When the import has started.** The import has started as soon as you press Enter on the `import --live` command of step 10. Only when that first run ends with exit code 2, or with 64 for a mistyped command, was nothing written, and the import has not started. The same holds when you cancelled it at a prompt and the next line says the step "starting". Any other end counts as started, also a closed window or a lost connection. The sentence "This database already holds the full legacy import." counts as started too.

**Before the import has started.** Nothing was imported. Open the site again if it is not open. Nothing is restored, so the accounts of step 7 are still there. As soon as the site is open and you are signed in, make the three Admin accounts inactive on the Users page, the same way as after an undo (next part). They stay inactive until the next try (17 D-40). Tell the three. Step 7 makes them active again. Claude moves the lines of this try aside with the words "nothing was imported". The next try starts again at step 6, with a new backup.

**After the import has started.** The backup of step 8 is the only way back, so it stays as it is, and the page stays up. Do not make a new backup, do not start again at step 6, and do not write "nothing was imported". A typing slip in the resume is typed again and does not use up the resume (17 D-21). A dry run that fails is run again, and does not use it up either. If the dry run is older than 60 minutes by then, run it again first. If the tool refuses the resume for another reason, Claude reads the sentence with you first. If the resume cannot run at all, or really ran and stopped, do "The undo" with the backup of step 8 (17 D-12). If the site was open or a Deploy ran in between, do not resume: copy the quote requests of that time by hand first, then do "The undo" (17 D-10).

### After an undo on the day

Use this when the restore is done and the counts are right. The route that passed the practice is the one that is used. Claude moves that try's lines out of the table "The cutover" to a section "Undone attempt" and keeps them there. The next try is another day and starts again at step 6.

The backup of step 8 holds the three Admin accounts, so after the undo they are there again and active. Do this as soon as the site is open and you are signed in: on the Users page, look at each of the three rows. If it says Active, press the small button whose name starts with **Deactivate**, then **Deactivate User**. If it says Inactive already, leave it as it is. They stay inactive until the next try (17 D-39), so nobody enters anything on the site in between. Tell the three. Step 7 makes them active again.

## After the day

Steps 16 to 18 come after your yes in step 15.

## Step 16. A new backup with the data in it

**Who:** You.

**What to do:**

1. Start only after the yes of step 15.
2. Wait 10 minutes after the last email the site sent, then read the three counts (step 4, item 3). The orders are the 91 imported ones plus any order saved since, Deleted Orders included.
3. Back up the database in the panel straight away. Download the file into `_local` and prove it with the drill (14 D-131).

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -BakPath _local\<file>.bak -ExpectedOrders <n> -ExpectedUsers <n> -ExpectedQuoteRequests <n>
   ```

4. If only the quote request count is off because a request came in late, do what step 5, item 6 says. Then drop the drill copy.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-BackupDrill.ps1 -Drop
   ```

5. Then, with your yes, delete the backup files of this phase from the host's `db` folder. The copies on your PC stay.

**Paste back:** "All checks passed", the order count, and "deleted" or "kept" for the files on the host.

**Claude checks:** the order count is 91 plus the orders saved since, and writes it into the log.

**Stop if:** the drill does not say "Overall: All checks passed". Delete nothing, and tell Claude.

## Step 17. The three Admins sign in, and the first real order (17 D-04, D-35)

There is no account to make here. The three accounts are there since step 7 (17 D-35).

**Who:** You, then the three Admins.

**What to do:**

1. Only after the sign-off of step 12 and your yes of step 15: tell the three to open the link in the invitation email and set their own password.
2. Look on the Users page after that. A person who still shows "Invite expired" is too late, because the link works for 7 days. Open that person with the pencil and press **Resend Invitation**. The invitation is the only way: 17 D-37 allows no temporary password.
3. No old account is imported, so no password email goes out to anyone from the old system (15 D-09).
4. Wait until all three have signed in once. Each looks at **My Money** and tells you if it is not what they expect.
5. Only then do they work on the site. When one of them saves the first real order, open it and check that its total, paid and balance are right.

**Paste back:** how many of the three have signed in, how many new invitations you sent, and the date of the first real order.

**Claude checks:** three people have signed in, and writes the counts and dates into the log.

**Stop if:** an account or an order does not look right. Tell Claude, with no names or amounts.

## Step 18. Keep the old backup and files for 1 year (17 D-13)

**Who:** You keep them. Claude asks you later.

**What to do:**

1. Keep the old system's backup and the old site's files for 1 year after the point of no return.
2. On that date Claude asks you what to do with them. Nothing is deleted without your yes.

**Paste back:** "kept".

**Claude checks:** writes that date, 1 year after the point of no return, into the log.

**Stop if:** something would delete one of them earlier. Keep it, and tell Claude.

## The watch

You watch the live site for 2 weeks (17 D-08, D-09). The day of the import is day 0. You check the live site on days 1, 2 and 3 (daily), then days 5, 8, 11 and 14. Each check takes about 5 minutes. Claude writes each one into `17-WATCH-LOG.md`.

**Each check:**

1. Make a new folder, `_local\live-logs\day-<n>`. In the site's `logs` folder on the host (by FTP or the panel's file manager), download into it every `csps-<date>.json` file from the day before your last check up to today, because the host's clock can be a day behind. A busy day can have more than one file, with `_001` in the name: take them all. For day 1, start at the day before the import.
2. Count the error lines. In the project folder, change the day in the first line, then run both lines. They print one number.

   ```powershell
   $folder = '_local\live-logs\day-1'
   & { $files = @(Get-ChildItem -Path $folder -Filter csps-*.json -ErrorAction SilentlyContinue); if ($files.Count -eq 0) { 'no log' } else { @($files | Select-String -Pattern '"@l":"(Error|Fatal)"').Count } }
   ```

3. Sign in, with the emailed code.
4. Open one order and one payment, and see that the totals look right. Look only.
5. On GitHub (Actions, Maintenance), see that the last run is green.

**Before the first check,** try the command once on a file that is known to hold an error line. These two lines make one with a made-up line:

```powershell
New-Item -ItemType Directory -Force _local\live-logs\test | Out-Null
'{"@t":"2026-01-01T00:00:00Z","@l":"Error"}' | Set-Content _local\live-logs\test\csps-test.json
```

Then run the count with `$folder = '_local\live-logs\test'`. It must print 1.

Paste numbers and yes or no only: the number of log files, what the command printed, sign-in yes or no, totals right yes or no, and Maintenance green or red. Never a log line, a name, an amount or an order number.

If there was no file to download, write `no log` under Log files and under Errors, never 0. If you did download files and the command prints `no log`, the folder name in its first line is wrong: correct it and run both lines again.

**Rules:**

- A missed check is done the next day and written with its real date.
- Doing a check twice is harmless. The later row stands beside the first, and the rows stay in date order. An error from around the day of your last check can be counted a second time.
- Two people may use the site while you check it.
- A number above 0, a "no" or a red run goes to Claude. Claude asks you for the event's type only, never the line.
- The watch ends when the day 14 check is recorded and nothing it found is open. An error found on day 14 keeps it open. A failed phone or VoiceOver check does not (17 D-20).

| Date | Day | Log files | Errors | Sign-in | Order and payment | Maintenance | Result |
|---|---|---|---|---|---|---|---|
| | Day 1 | | | | | | |
| | Day 2 | | | | | | |
| | Day 3 | | | | | | |
| | Day 5 | | | | | | |
| | Day 8 | | | | | | |
| | Day 11 | | | | | | |
| | Day 14 | | | | | | |

## What never goes into chat or git

- Connection strings, passwords, keys, certificate text and the certificate fingerprint.
- Real server, database, site and account names. In files, only the masked forms `sql####.site4now.net`, `win####.site4now.net` and `db_…_cspsdb`.
- Customer and staff names, phone numbers, emails, amounts, order details and log lines.
- Backups, drill receipts, screenshots, your notes and anything else in `_local`.

If one of these slips into chat or a file, tell Claude at once, so it can be changed or removed.
