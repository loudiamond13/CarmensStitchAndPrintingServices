# Runbook: bring the legacy data into the live site

*Created: 2026-12-24T01:10:00-06:00 · Updated: 2026-12-24T01:10:00-06:00*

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

Steps 1 to 3 are done days before the import. They import nothing.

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
