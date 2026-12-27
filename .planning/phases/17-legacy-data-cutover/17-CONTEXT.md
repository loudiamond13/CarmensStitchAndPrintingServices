# Phase 17: Legacy Data Cutover - Context

*Created: 2026-12-23T18:02:03-06:00 · Updated: 2026-12-27T10:39:24-06:00*

**Gathered:** 2026-12-23
**Status:** Ready for planning

<domain>
## Phase Boundary

Phase 17 runs the legacy import once on the live site, proves the result, and closes the go-live checks.

1. **Before the day (CUT-01):** the last reconciliation checks are added and signed off, the new version is deployed, and the production facts are re-checked (app login, certificate and HSTS, mail records, compatibility level).
2. **The day (CUT-02):** a written runbook, with the owner present: holding page, a fresh host backup, dry run, import, 100% reconciliation, sample checks.
3. **After (CUT-03):** two weeks of watching, then the checks carried over from Phases 13 and 14, ending with the owner's signature on the security checklist.

The site switch itself already happened in Phase 3. The mapping and the import rules are locked (15 D-55, Phase 16) and are not reopened.

</domain>

<decisions>
## Implementation Decisions

### Already settled (carried forward, do not re-ask)
- **Route:** the owner runs the tool from their own PC with `--live`, the hidden prompt and the app login (16 D-17, D-19 to D-21). Claude never sees the connection string. The connection is `Encrypt=True` with the certificate checked, without `TrustServerCertificate=True` (16-LIVE-DRY-RUN.md).
- **Safety:** a fresh dry run comes before a real run (16 D-06). A rejected row stops the run before anything is written (16 D-01). A re-run finishes an interrupted import (16 D-04, D-05, D-62). Changed people pairs stop the run (16 D-46, D-51).
- **Pass bar:** any unexplained difference blocks the cutover (16 D-12). The owner reads and signs off the live report with a dated number (16 D-13).
- **No data on the live site before the import** (14 D-168).
- **No legacy accounts are imported** (15 D-09), so there are no set-password emails. CUT-03 in REQUIREMENTS.md still mentions them. Align it with the approved Phase 17 SC3 wording (15 D-38).

### Cutover day
- **D-01:** **The import runs at any time the owner is free.** There is no fixed kind of time slot. The owner names the date once the preparation is finished. (owner, 2026-12-23)
- **D-02:** **The whole site is paused with the holding page during the import.** Use the existing `offline` and `online` actions of the Deploy workflow. No Deploy runs while the page is up, because a Deploy takes it down. (owner, 2026-12-23)
- **D-03:** **The new version is deployed a few days before the import.** On the day only the data changes. The live site was last deployed on 2026-12-11 and lacks the Phase 16 code. This changes roadmap SC2, which puts "deploy and smoke test" after the import: the planner rewords SC2 and CUT-02 to match. (owner, 2026-12-23)
- **D-04:** **Other staff get their accounts only after the owner signs off the import.** The people match stays as confirmed in 15 D-30. (owner, 2026-12-23)

### Backups
- **D-05:** **No automatic backup is built.** The owner makes a backup from the host by hand every month. This closes 09 D-51. Plans 09-31 and 09-32 are not revived. It replaces answers given a few minutes earlier in the same discussion (a weekly copy fetched by the PC). Owner's words: "we can ignore back up I will manually get a back up from the host every month". (owner, 2026-12-23) — **Reversibility:** reversible — a job can be planned later.
  - Effect: at worst, about a month of entered work could be lost.
  - The planner rewords "scheduled DB backups" in CUT-01 and roadmap SC1 to the monthly backup by hand, and updates the D-51 sentence in `docs/operations/backup-restore.md`.
- **Claude's reading, not a ruling:** D-05 covers routine backups. The one fresh backup right before the import stays, because CUT-02 requires it and it is the only way to undo. The owner was told this reading in the discussion.

### Checks
- **D-06:** **The owner checks 10 mixed orders by eye in the live admin.** They cover a discount, a deleted payment kept as a note, expenses, an unpaid balance, the oldest and the newest. The owner also checks the dashboard and their money on hand. The list of order numbers stays in `_local/`, never in git. (owner, 2026-12-23)
- **D-07:** **The new reconciliation check is complete.** On top of 16 D-139 (who created, received and paid; created and updated times), it also compares who last changed each record and when each order's status last changed. Any difference is unexplained and fails the result. It is built and run on the rehearsal database, and the owner signs off the new report before the live import. (owner, 2026-12-23)

### After go-live
- **D-08:** **The live site is watched closely for 2 weeks.** Daily for the first 3 days, then twice a week. (owner, 2026-12-23)
- **D-09:** **The owner does the watching with a short checklist, about 5 minutes each time.** Look for errors in the host log, sign in, open an order and a payment. The owner pastes counts only, never log lines with personal data, and Claude looks into anything odd. (owner, 2026-12-23)

### Undo and point of no return
- **D-10:** **The point of no return is when the owner accepts the sample orders** (D-06). The holding page comes down for those checks, so any quote request sent in that gap is copied by hand before an undo. After the owner's yes, problems are fixed forward. (owner, 2026-12-23) — **Reversibility:** one-way — after this point, restoring the backup would lose newer live data.
- **D-11:** **The undo is practised once on the live site before the import,** while the database is nearly empty: holding page up, make and download a host backup, restore it in the control panel, check that the owner can sign in. The control-panel restore has never been tried on this site. The owner accepted the risk that a failed restore could keep the site down until the database is rebuilt. The rebuild steps are written down before the practice. (owner, 2026-12-23)
- **D-12:** **A failed import gets one resume, then the undo.** If the run stops partway, resume it once. After a second stop, or any difference in the report, restore the backup, reopen the site and try another day. Nothing is fixed on the spot. (owner, 2026-12-23)
- **D-13:** **The legacy backup and the old site's files are kept for 1 year after go-live, then the owner is asked.** Nothing is deleted without the owner's yes. (owner, 2026-12-23) — **Reversibility:** one-way — a deleted backup is the only full record of what was not imported.

### Rulings after the research (owner, 2026-12-23)
- **D-14:** **The new check also covers who set each order's status.** The person on the order's status history line is compared too, next to the time D-07 names. A difference fails the result. (owner, 2026-12-23)
- **D-15:** **The certificate fingerprint is set before the pre-import deploy.** The owner sets `WEBDEPLOY_CERT_SHA256`, and the deploy dry run proves it. This settles 14 D-39 and D-173. If the host renews its certificate, deploy, `offline` and `online` stop until the value is updated. (owner, 2026-12-23)
- **D-16:** **"Ask for help before running it again" counts as the one resume.** The owner pastes the counts and Claude checks them first. If they make sense, use the resume from D-12. If not, undo. (owner, 2026-12-23)
- **D-17:** **No import until a restore has worked once on the live site.** If the D-11 practice fails, the import waits, with host support's help if needed. "Rebuild from empty" is not accepted as the way back for the import. (owner, 2026-12-23)
- **D-18:** **Either restore route counts for D-17.** Restoring over the live database counts, and so does restoring into a newly created one. Both routes are written down before the practice. The live database is deleted only after the downloaded backup is proven on the owner's PC and the owner says yes at that moment. Rebuilding from empty still does not count. (owner, 2026-12-23) — **Reversibility:** one-way — the host's help pages say a deleted database can be brought back for 7 days, not proven on this site.
- **D-19:** **A reconcile that stops without finding a difference is run again.** It only reads, so it is not a "stop" under D-12. The site stays paused. If it still cannot finish, Claude looks at it with the owner before anything else. A real difference still means undo. (owner, 2026-12-23)
- **D-20:** **A failed phone or VoiceOver check holds back only the signature.** The import records merge and the two-week watch closes on time. The failed check stays open and visible until it is fixed, and the phase stays open until the owner signs. (owner, 2026-12-23)
- **D-21:** **A typing slip does not use up the one resume.** If the database name or the connection details are mistyped, the tool refuses and writes nothing. The owner types it again. Only a resume that really ran and stopped counts as the second stop in D-12. (owner, 2026-12-23)

### Rulings during the execution (owner)
- **D-22:** **The rehearsal report with the complete check is signed off (D-07, D-14).** The owner ran the full rehearsal on 2026-12-24 on commit 909edbdc, was asked to read the private report, and answered "signed off". Runbook step 6 checks before every try that nothing the tool is built from has changed since that commit. (owner, 2026-12-24)
- **D-23:** **Push the phase branch and open the pull request to main.** The merge is asked separately. (owner, 2026-12-24) **Reversibility:** one-way: pushed files are public for good.
- **D-24:** **A second copy of the backup and the upload to the host come before the live database is deleted.** In Route B and in the rebuild, the proven file is copied off the PC, put into the host's `db` folder and its size compared, before Claude asks for the yes of D-18. Closes 17-REVIEW.md WR-01. (owner, 2026-12-24)
- **D-25:** **Two more slips count as typing slips (D-21).** A command typed without `--live`, and a cancel at a prompt before anything was read, do not use up the one resume of D-12. (owner, 2026-12-24)
- **D-26:** **Wait 10 minutes after the last site email before every live backup.** A failing email is tried again for up to 10 minutes, and one still waiting inside a backup would be sent again after a restore. This replaces "a few minutes". (owner, 2026-12-24)
- **D-27:** **Merge pull request 52 when every check is green, and defer the rest of the audit.** The security audit of the finished plans ran first, as the owner asked. The threats of the later plans, `/gsd-verify-work 17` and the final audit run after the import. If a check fails, nothing is merged and Claude asks again. The records branch is `docs/17-cutover-records`. (owner, 2026-12-24)
- **D-28:** The owner said go to the ZAP scan (2026-12-25), to the dry run and to the live deploy of commit 26d850cad5062b73d28f857bdffe4ba3394f8212 (both 2026-12-26). Claude started each run on that word. (owner, 2026-12-26)
- **D-29:** No written copy of the site content is made before the undo practice: the owner knows it by heart. Only a rebuild from an empty database would need it. The proven backup stays the way back. The rule to copy new quote requests before an undo (D-10) stays. (owner, 2026-12-26)
- **D-30:** The site's own HTTPS certificate ends 2027-01-06. The panel shows auto-renew on and no error, so it is left to renew by itself. It is looked at again on 2027-01-02. (owner, 2026-12-26)
- **D-31:** In the undo practice of 2026-12-26 the drill said Mismatch for the quote requests, against the 0 the owner had given. The owner accepts it and the practice goes on with this backup. The file check, orders, users and the last migration all passed, and the backup was made while the site was paused, so it holds every quote request there was. The owner said that every quote request on the live site so far is a test. This is for the practice only: on the day the drill must pass in full. (owner, 2026-12-26)
- **D-32:** The day of the import is 2026-12-26 (D-01). Claude had recommended 2027-01-02 or later, after the site's own certificate is renewed, and had named the risk: the certificate ends 2027-01-06, and a problem with it would fall in the same week. The owner chose today. The new version went live the same day, not a few days before (D-03). (owner, 2026-12-26)
- **D-33:** The old records of the other legacy staff go under their own names, and those people get accounts with the Admin role in CSPS. Claude had explained that this needs an undo of today's import, the accounts first, a changed import tool, a new rehearsal and sign-off, and another import, and that their old payments and expenses then count in their money on hand. Claude had recommended keeping the import and adding the accounts after it. The owner chose the names. This replaces the pairs of 15 D-30 for Legacy staff 1 to 4, and the order in D-04: the accounts are made before the next import. The import itself had finished without a fault, and no reconcile was run. (owner, 2026-12-26)
- **D-34:** The try of 2026-12-26 is undone (D-33). Nothing of it counts for the next try: the next one starts at plan 17-13 Task 1, after the tool is changed, rehearsed and signed again (D-07). (owner, 2026-12-26)
- **D-35:** Who the old staff are in CSPS. Legacy staff 1, 2 and 4 (old role Admin) get accounts with the role Admin and the same email as in the old system, so they match by email. Legacy staff 5 is the owner, the Manager, as before. Legacy staff 3 (old role Company) gets no account and is not needed on the live site: anything it made or changed stays "Legacy import". It has no payment, expense or transfer (15 D-08), so no money on hand is touched. This replaces 15 D-30 and narrows 15 D-09: the accounts are made by hand on the Users page, never by the tool. (owner, 2026-12-26)
- **D-36:** The 6 old money transfers are imported, between the people of D-35, and count in money on hand. This replaces the skip of 15 D-36. (owner, 2026-12-26)
- **D-37:** The three Admin accounts are made by email invitation on the import day, so each person sets their own password. No temporary password is used. (owner, 2026-12-26)
- **D-38:** If the tool finds only some of the old money transfers in the target, it stops, adds nothing and says so. It never adds only the missing ones by itself. (owner, 2026-12-26)
- **D-39:** After an undo of the next import, the three Admin accounts are made inactive until the next try, so nobody enters anything on the live site in between. (owner, 2026-12-26)
- **D-40:** If the import day stops before the import has started, the three Admin accounts are made inactive too, until the next try. This is the same rule as after an undo (D-39). (owner, 2026-12-27)
- **D-41:** **The rehearsal of 2026-12-27 is signed off.** The owner ran the changed tool twice on this PC on commit 20cb6cc4, once with a stop after 40 orders and once straight through. The owner was asked to check the money on hand of the four people in the private report of the second run, and answered "Rehearsal report signed off". This closes the "rehearsed and signed again" of D-34 and takes the place of D-22. It covers the rehearsal only: the push, the merge and the import day are asked separately. (owner, 2026-12-27)
- **D-42:** Push the branch docs/17-cutover-records and open the pull request to main. The merge is asked separately. (owner, 2026-12-27) **Reversibility:** one-way: pushed files are public for good.

### Claude's Discretion
- The layout of the runbook, the watch checklist and the way the 10 sample orders are picked.
- Whether the Phase 17 runbook is a new file. `docs/operations/cutover-runbook.md` is the finished Phase 3 site switch, so its record should not be overwritten.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Scope and requirements
- `.planning/ROADMAP.md`: the Phase 17 entry, including both "Carried over" paragraphs. Those checks are not in the numbered success criteria, so plan them explicitly
- `.planning/REQUIREMENTS.md`: CUT-01 to CUT-03
- `CSPS-PRD.md` §19.4: the original cutover runbook

### The import and its proof
- `.planning/phases/16-legacy-data-import/16-CONTEXT.md`: 16 D-01 to D-140
- `.planning/phases/16-legacy-data-import/16-LIVE-DRY-RUN.md`: the proven live route
- `.planning/phases/16-legacy-data-import/16-REHEARSAL-LOG.md`: step times (about 50 seconds, local)
- `.planning/phases/16-legacy-data-import/16-VERIFICATION.md`: what is not proven until Phase 17
- `.planning/LEGACY-MAPPING.md`: people, times and attribution rules (for D-07)
- `docs/operations/legacy-live-dry-run.md`, `docs/operations/legacy-rehearsal.md`: the owner's steps for the tool

### Hosting and operations
- `.planning/HOSTING-RECORD.md`: production facts, to be re-checked before the cutover
- `docs/operations/deploy.md`: deploy, the holding page (`offline`, `online`), the certificate pin
- `docs/operations/backup-restore.md`: the backup steps and the restore drill
- `docs/operations/cutover-runbook.md`: the Phase 3 runbook, for its step format

### Checks to close
- `docs/operations/security-checklist.md`: the two Pending rows (certificate pin, live setup)
- `docs/web/release-gates.md`: steps 5 and 6
- `docs/operations/a11y-manual-passes.md`: VoiceOver flows 3 to 8, device checks D.1 to D.3
- `.planning/phases/14-hardening-release-readiness/14-CONTEXT.md`: D-39, D-131, D-168, D-169, D-173

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `tools/Csps.LegacyMigration`: `dry-run`, `import` and `reconcile` all accept `--live`.
- `tools/Csps.LegacyMigration/Reconciliation/` (`OrderRowComparison.cs`, `CompanyExpenseRows.cs`, `RowComparison.cs`, `StaffMatching.cs`): where the D-07 check fits.
- `tools/scripts/Restore-BackupDrill.ps1`: the repeat drill after the import (14 D-131).
- `.github/workflows/deploy.yml`: the `deploy`, `offline` and `online` actions.

### Established Patterns
- Runbook steps use five lines: Who, What to do, Paste back, Claude checks, Stop if.
- The full report stays in `_local/`. Only a counts-only summary is committed (16 D-09).
- The reconciler reads both databases fresh and keeps its own rules (16 D-14, D-69).

### Integration Points
- The live database already has the `AddCompanyExpenseLegacyId` migration. Any later migration needs its reviewed script applied before the D-03 deploy.
- The holding page blocks the admin too, so the sample checks (D-06) happen after it comes down.

</code_context>

<specifics>
## Specific Ideas

- Counts expected live: 91 orders, 202 items, 152 payments (3 more become notes), 52 discounts, 266 order expenses, 189 company expenses.
- STATE.md has an older note that imported staff need the first sign-in mark. No staff are imported (15 D-09), so it no longer applies as written. The planner confirms and closes it.
- The restore drill is repeated after the import, now with real counts (14 D-131).

</specifics>

<deferred>
## Deferred Ideas

- **Automatic backups:** declined for now (D-05). They can be planned later.
- **Removing the import tool:** a later cleanup (16 D-34).

</deferred>

---

*Phase: 17-legacy-data-cutover*
*Context gathered: 2026-12-23*
