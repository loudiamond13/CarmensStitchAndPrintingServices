# Runbook: deploy the site to production

*Created: 2026-10-16T01:38:00-05:00 · Updated: 2026-12-01T23:09:49-06:00*

CSPS goes live only when you press Run on the **Deploy** workflow (OPS-04, D-11). Pressing Run is the approval. A merge to `main` never deploys by itself, and the workflow refuses to run from any other branch.

The release order is: ZAP scan, deploy, smoke test, live audit. A deploy takes a build that already passed CI, and a ZAP scan of the same commit, and does this, in order:

1. Puts a branded "back in a minute" page on the site (`app_offline.htm`) and waits 5 seconds, so visitors see that page instead of an error.
2. Copies the new files to the host with Web Deploy, deleting files that no longer belong.
3. Takes the "back in a minute" page down.
4. Runs the smoke test against the live site.
5. If the smoke test passes, records a release named `deploy-<date and time>-<first 7 characters of the sha>`. That release keeps the package, so it can be put back later.

If step 2 or 4 fails, the workflow rolls back by itself (see "What the automatic rollback does").

## Before you deploy: the ZAP scan

The Deploy workflow refuses a commit that has no passing ZAP scan of that exact commit (14 D-38). Run the scan first:

1. Open Actions, then **ZAP**, then **Run workflow**. Keep the branch on `main` and press **Run workflow**. The scan runs on the newest commit of `main`, so do this after the commit you want to deploy is the newest one.
2. Wait for the run to finish green. How to read it is in [ci.md](ci.md#zap-scan).
3. Only then deploy that same commit.

The same from a terminal:

```powershell
gh workflow run zap.yml --ref main
```

A run on a different commit does not count. If `main` moves on after the scan, scan again, or deploy the commit that was scanned. When the check fails, the Deploy run stops at once, says `No successful ZAP scan (zap.yml)` and the first seven characters of the sha, and deploys nothing. A dry run stops the same way.

## How to deploy

1. Find the commit to deploy: the newest commit on `main` whose CI run is green and whose ZAP scan has passed (see above). On GitHub, open Actions, then CI, and pick the latest green run for the `main` branch. Copy its full 40-character commit sha.
2. Open Actions, then **Deploy**, then **Run workflow**.
3. Keep the branch on `main`. Set **action** to `deploy`, paste the sha, leave **dry_run** off, and press **Run workflow**.

The same from a terminal:

```powershell
gh workflow run deploy.yml --ref main -f action=deploy -f sha=<the 40-character sha>
```

Open the run to watch it. When it ends, the run summary shows a table with one row per step and, on success, the name of the release. A red run means something failed. The summary says what the workflow already did about it (rolled back, or left the "back in a minute" page up).

The sha must be 40 lowercase letters and digits. The workflow refuses anything else. It also refuses a sha whose CI run on `main` did not pass, and a sha with no passing ZAP scan.

## After the smoke test: the live audit

The deploy ends with its own smoke test. Once that is green, start the live audit (14 D-01 (2)). It looks at the real site and changes nothing on it:

1. Open Actions, then **Live audit**, then **Run workflow**, on `main`. Nothing else starts it.
2. Wait for it to finish, then read the run: the three exposure and header checks, the Lighthouse scores for the seven public pages, and the ZAP triage. The full report is the artifact `live-audit-report`, kept for 7 days. Its workflow is `live-audit.yml`; the steps are in [ci.md](ci.md#live-audit-live-audityml).
3. A page scoring under 95 is not blamed on the host straight away (14 D-44). Run Lighthouse from your own PC on that page first. If the score is still under 95 there, bring the result to the owner as a host-caused shortfall.

The audit only reads. It shows the public address of the site in its log, which is already public.

## Dry run first

Before a real deploy, and especially before the first one, run it with **dry_run** switched on:

```powershell
gh workflow run deploy.yml --ref main -f action=deploy -f sha=<sha> -f dry_run=true
```

A dry run only reads. It checks that the commit has a passing ZAP scan, finds the package, checks the Web Deploy login, reaches port 8172 on the host, and, if `WEBDEPLOY_CERT_SHA256` is set, checks the host certificate (it must pass normal checks and match the pin, see "Secrets and variables"). It then asks Web Deploy what it *would* change and prints the list. It puts no "back in a minute" page up, changes nothing on the site, and creates no release.

A dry run does not prove the new version starts on the host. Only a real deploy and its smoke test show that.

## What the automatic rollback does

If the file copy or the smoke test fails, the workflow puts the last good release back on its own (D-13): the "back in a minute" page goes up, the files of that release are copied, the page comes down, and the smoke test runs again. The run still ends red, so you are told, and the summary names the release it went back to.

If the rollback fails too, the "back in a minute" page stays up on purpose. Use "Recover with the online action" once the cause is fixed, or the manual rollback below.

## Roll back by hand

To go back to an older version yourself, deploy its sha again:

1. Find the sha you want. The releases page lists every good deploy as `deploy-<date and time>-<sha7>`, and each release says which commit it holds.
2. Run the Deploy workflow with action `deploy` and that sha (see "How to deploy").

Where the package comes from:

- For 14 days after a merge, from the CI run's stored package.
- After that, from the `deploy-*` release for that sha, which keeps the package for good.
- If neither exists, the workflow stops and says so. Nothing is changed.

A rollback is a normal deploy, so it also shows the "back in a minute" page and runs the smoke test. Read "Migrations before a deploy" first when the version you left behind changed the database.

## Redeploying an older release

A manual rollback or redeploy of an older commit needs a passing ZAP scan of that commit too (14 D-90). If the release has no passing scan yet, scan it first, on its release tag:

1. Find the release's tag on the releases page, for example `deploy-<date and time>-<sha7>`.
2. Run the scan on that tag, from a terminal: `gh workflow run zap.yml --ref <the release tag>`. In the browser, open Actions, then **ZAP**, then **Run workflow** and pick the tag in the branch list.
3. Wait for it to pass, then run the Deploy workflow with that release's full sha.

The scan runs against the code of that tag, so the sha it passes is the sha the release holds. The automatic rollback after a failed deploy does not need this: it puts back a package that was already live.

**Releases made before the ZAP gate cannot be redeployed.** GitHub runs a workflow from the file at the chosen tag. A commit made before `zap.yml` existed has no such file, so step 2 fails and that commit can never get a passing scan. On 2026-11-29 this is true of every existing release (the newest is from 2026-11-26). To go back to the code of such a release, put that code back on `main` as a new commit (for example, revert the changes made since), let CI and the ZAP scan pass on it, and deploy that commit. The automatic rollback is not affected, because it puts back a package that was already live.

## Turning the staff app's offline helper off

The staff app installs a small helper (a service worker) on each device, so the staff screens open when the connection drops. If a bad helper ever sticks on staff devices, one build can switch it off everywhere. That build writes a `sw.js` that, when a device loads it, removes itself, clears the helper's caches and reloads the open pages. Each device picks it up the next time it checks for a new helper, usually on the next visit.

To check the effect on your own PC first, make a build with `CSPS_PWA_SELF_DESTROY=true` set in that one terminal only, open it and watch the helper remove itself. Close the terminal afterwards. Never set the variable for your user or the machine. This local build is for checking only. It cannot be deployed: the Deploy workflow ships only what CI built. To switch the helper off on every device, use the steps below.

The staff app works the same without the helper, only without the offline start. A self-destroying build is a normal build for everything else, so it still needs CI and a ZAP scan like any other.

The Deploy workflow deploys the package that CI built. CI's package build reads the switch from a repository variable with the same name, `CSPS_PWA_SELF_DESTROY` (14 D-103). The variable is not set by default, so CI builds the normal helper. Only the exact value `true` builds the self-destroying one. The ZAP scan's web build reads the same variable, so the scan covers the `sw.js` that ships. No other step reads it, so the size check, the end-to-end tests and the Lighthouse run always use the normal helper.

To switch the helper off on every device through the normal release path:

1. On GitHub, open **Settings**, **Secrets and variables**, **Actions**, then the **Variables** tab. Add a repository variable named `CSPS_PWA_SELF_DESTROY` with the value `true`.
2. Then push to `main`, for example by merging a pull request. Every push to `main` runs CI in full or package mode, and both build and upload the package, even for a change that only touches docs. A pull request run in full mode builds the package too but does not upload it. The variable must be set before that push: a package CI built earlier keeps the helper it was built with.
3. Run the ZAP scan and the Deploy for that commit as usual (see [How to deploy](#how-to-deploy)).
4. Every package CI builds while the variable is `true` self-destroys. Once the fixed build is ready, delete the variable (or set it to anything other than `true`), push the fix to `main`, and deploy a package CI built after that change. Devices install the helper again.

Changing the variable changes nothing on the live site by itself; only a deploy does.

## Recover with the online action

If the run summary says `app_offline.htm may still be on the site`, or visitors still see "back in a minute" after a failed run, take the page down:

```powershell
gh workflow run deploy.yml --ref main -f action=online
```

The **online** action needs no sha. It only deletes `app_offline.htm`. It does not copy files or run the smoke test, so check the site yourself afterwards. With **dry_run** on, it only asks Web Deploy what it would delete and changes nothing.

## Put the holding page up with the offline action

To keep visitors away on purpose, for example during a possible breach (see [breach-response.md](breach-response.md)), put the holding page up (14 D-93):

```powershell
gh workflow run deploy.yml --ref main -f action=offline
```

The **offline** action copies the branded "Updating, back in a minute" page (`app_offline.htm`) to the site. While that file is there, the site answers every visitor with that page, including the staff portal and the API. The action needs no sha. It deploys no package, makes no release, needs no ZAP scan and runs no smoke test.

**Warning:** while the holding page is up, do not run a Deploy unless you mean to put the site live: a Deploy removes the page when it finishes. A Deploy (for a fix, or a re-run) copies the new build, deletes `app_offline.htm` and opens the site to everyone.

Otherwise the page stays up until you take it down with the online action (see [Recover with the online action](#recover-with-the-online-action)):

```powershell
gh workflow run deploy.yml --ref main -f action=online
```

A successful offline run ends green, and its summary says the holding page is up. If the run fails, the summary names the failed step; check the site yourself, because a failed copy may or may not have reached it. With **dry_run** on, the offline action only asks Web Deploy what it would copy and changes nothing.

Like every Deploy action, it runs only from `main`, never at the same time as another Deploy run, and with the same Web Deploy secrets and certificate check.

## The first deploy

The first deploy has no earlier release to go back to. That changes what a failure does:

- If the copy or the smoke test fails, the workflow does not roll back. It puts the "back in a minute" page back up and stops. The run summary says that no earlier release exists.
- You then fix the cause and run the deploy again, or use the legacy rollback kit below.

Before the first deploy:

1. Do a dry run (see above).
2. Make sure the secrets and the variable below are set.
3. Have the legacy rollback kit ready.
4. Apply the migration script (see "Migrations before a deploy"). The site never migrates its own database.
5. Optional: the one-time host check (action `hostprobe`) answers questions about the host, such as whether it accepts the compression setting CSPS ships. It needs the `HOSTPROBE_KEY` secret and may be used only once, after the legacy site is retired and before the first CSPS deploy. Its rules are in `tools/Csps.HostProbe/README.md`. The next deploy removes the probe. The workflow enforces the "once": it refuses the `hostprobe` action as soon as any `deploy-*` release exists, because the probe would replace the live site. There is no override; after the first deploy, use the `deploy` action.

## The legacy rollback kit (D-05)

CSPS replaces the legacy site on the live host (D-01). Before the first deploy, download the legacy site's files and a fresh database backup (the `.bak`) from the host, as set out in D-04 and D-05. If CSPS will not start on the host, the legacy site can be put back the same day: copy its files back and restore the `.bak` into a new database. Once you have accepted CSPS as live, "rolling back" means deploying an earlier CSPS version, not the legacy kit.

Keep the kit outside the repository. The backup holds production data and must never be committed, uploaded to GitHub or shared.

## Secrets and variables

Set these under Settings, then Secrets and variables, then Actions, on the repository. Only the names are written here. Never paste a value into the repository, an issue, a pull request or a chat.

| Name | Kind | What it is |
|---|---|---|
| `WEBDEPLOY_SERVER` | Secret | The host name of the Web Deploy endpoint, with no `https://` and no port |
| `WEBDEPLOY_SITE` | Secret | The site name as the host calls it |
| `WEBDEPLOY_USERNAME` | Secret | The Web Deploy user name |
| `WEBDEPLOY_PASSWORD` | Secret | The Web Deploy password |
| `WEBDEPLOY_CERT_SHA256` | Secret, optional | The SHA-256 fingerprint of the host's certificate. When set, the host certificate must pass normal checks and match this pin, or the deploy stops before anything changes. It is not full protection (see below). |
| `HOSTPROBE_KEY` | Secret, optional | At least 32 characters, only for the one-time `hostprobe` action |
| `SITE_ORIGIN` | Variable | The public address of the site, for example `https://cspstailoring.com`, used by the smoke test |

The Web Deploy password must not contain a comma, a quote (single or double), a semicolon, a space or any control character. Web Deploy reads those characters as part of its own command line, so the workflow refuses such a password and does not print it. If the host gives you one with those characters, ask for a new one.

If the host renews its certificate and you use `WEBDEPLOY_CERT_SHA256`, update the secret, or the next deploy stops with a certificate mismatch. The deploy also needs `actions: read` on its token to find the ZAP run, which the Deploy workflow already has.

**What the certificate check does (14 D-39, D-89).** When `WEBDEPLOY_CERT_SHA256` is set, the deploy first opens one separate connection to port 8172 with normal certificate checks switched on: the certificate must come from an authority Node trusts, must be in date and must be for the host name. Only then is its SHA-256 fingerprint compared with the pin. A certificate that fails any normal check, or has a different fingerprint, stops the deploy with a plain message and nothing is deployed. So the pin no longer replaces the normal checks, it adds to them.

The consequence is that the host's certificate must be one Node trusts. Node uses its own list of authorities, not the Windows list. A self-signed certificate, or one from an authority that is not on Node's list, now stops the deploy with `is not trusted`, even when its fingerprint matches the pin. The owner accepted this (D-89). If the first dry run shows it, the reason is in the message, and it goes to the owner.

**Web Deploy checks the certificate too (14 D-107).** The pin check is made on that one separate connection. Web Deploy then opens its own connections, which carry the deploy password, and by default it checks the host certificate on them itself, against the Windows list of authorities. So a normal deploy needs a certificate that both Node and Windows trust, and the pin only adds to that. Web Deploy does not compare the pin itself.

**The one-run opt-out: `allow_untrusted_certificate`.** If a deploy stops because Web Deploy rejects a certificate that the pin check accepted, you can tick **allow_untrusted_certificate** for that one run. Web Deploy then skips its own certificate check (`-allowUntrusted`) on every connection of that run, and the log shows a warning that says so. The pin check still runs first, and the option is refused (nothing is deployed) when `WEBDEPLOY_CERT_SHA256` is not set. While it is on, someone on the network path could pass the pin check and then intercept the later connections, so the password is not proven to reach only the real host. Leave it off for the next deploy, and ask the host to fix the certificate.

```bash
gh workflow run deploy.yml --ref main -f action=deploy -f sha=<sha> -f allow_untrusted_certificate=true
```

## Migrations before a deploy

The site never changes its own database when it starts. A build that adds a migration needs the matching change applied first:

1. Take the reviewed, idempotent script `csps-migrations.sql` from the package of the build you are about to deploy.
2. Apply it to the production database. It is safe to run more than once.
3. Then run the deploy.

Going the other way, an older version running over a newer database works only when the migration that was added is backward compatible (for example, a new nullable column). If it is not, a rollback of the app alone will fail its smoke test. Plan such a rollback with the developer before pressing Run.

### The read committed snapshot step (D-P11-BL-35)

The migration `TurnOnReadCommittedSnapshot` changes one database setting. After it, reading a page of data no longer waits for someone else's unfinished save. Before it, two staff saving at the same moment (for example photos on two orders) could block each other, and one of them saw "Something went wrong". The script turns the setting on once.

- **Where it sits in the script.** It is its own step between two `GO` lines, outside the script's transaction blocks, because SQL Server does not allow this change inside a transaction. The step checks the current value first, so running the script again changes nothing. The line after it, in the next piece, records the migration as done.
- **Apply it while the shop is quiet.** The step ends other connections' open work on the database one time. Anyone saving at that moment may see "Something went wrong" once and can simply try again. The site reconnects by itself.
- **In the control panel's query tool,** run this step as its own piece, like every other piece between two `GO` lines.
- **If that piece shows an error, stop and send the error to Claude.** The next piece would still record the migration as done while the setting stays off. Running that one piece again later turns it on.
- **Check the result.** Run `SELECT name, is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME();` and expect `1` in the second column. Paste only the value, never the database name.
- **Space.** SQL Server keeps earlier copies of changed rows for a short time, in tempdb (shared on the host) or inside the database when Accelerated Database Recovery is on. Each row changed after the switch grows by 14 bytes. At the shop's size that is small against the 1000 MB quota.
- **Undo.** The migration's undo turns the setting off, but production never runs an undo.

The go-live list for the public site pages (Phase 11) is in [go-live-public-site.md](go-live-public-site.md): what to fill in right after the deploy, the Cloudinary setup step and the checks on the live site.

## Who can deploy

Only you. The workflow starts only from the Run button or `gh workflow run`, and its job runs only on `main`. Claude starts it only when you say so in so many words.

The deploy credentials are repository secrets, so any workflow file pushed to the repository could in principle read them. (The repository was private when this was written, and a private repository on GitHub Free has no environment secrets or required reviewers. Since it became public on 2026-10-16, both are available for free: an environment can hold the secrets and name you as a required reviewer. Nothing has been created yet; that is a separate change for you to approve.) This risk is accepted (T-03-50): you are the only person who can write to the repository, `.github/` is covered by CODEOWNERS, and the deploy job gets the smallest token it can work with (`contents: write` to create the release, `actions: read` to find the package). Revisit this if another person ever gets write access.
