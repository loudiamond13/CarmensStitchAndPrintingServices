---
phase: "16"
slug: "legacy-data-import"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
created: "2026-12-23T08:36:04-06:00"
updated: "2026-12-23T10:23:52-06:00"
---

# Phase 16: Security

*Created: 2026-12-23T08:36:04-06:00 · Updated: 2026-12-23T10:23:52-06:00*

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register comes from the `<threat_model>` blocks of the plans. Each mitigation was looked for in the code, tests, scripts and docs by a separate auditor at commit d164c165. Depth is ASVS level 1, and the block threshold is `high`.

**One threat was open, and is now closed.** T-16-71: payment notes (the old payer text) were imported but never compared, so a lost or changed note would have passed. The reconcile now compares them. The coordinator closed it after seeing the new tests fail without the fix and pass with it.

---

## Trust Boundaries

| Boundary | What crosses it | Guard |
|---|---|---|
| Import tool to the legacy restore | Old rows | Read-only context, command guard, read-only flag check |
| Old data to CSPS domain | Untrusted values | Mapping rules, domain import checks, rejected rows |
| Old name text to staff accounts | Who gets the credit | Owner-confirmed pairs, Legacy holder fallback |
| HTTP request to the API | Request bodies | No import members in requests, stamp seam off |
| Server host and import tool host | Active stamp scope | Only the tool registers it |
| Tool to target database | Writes, connection string | Target guard, hidden prompt, encryption, dry-run receipt |
| Tool to private and committed reports | Names, amounts | Local folder guard, privacy self-check |
| Shared local SQL instance | Database drops | Exact name and deny list checks |
| Repository and CI | PR code, job results | Least permissions, pinned actions, gate result |
| Owner gates | Review pass, sign-off, live run | Dated rulings and records |

## Threat Register

Path short forms: `D` = src/Csps.Domain, `A` = src/Csps.Application, `I` = src/Csps.Infrastructure, `S` = src/Csps.Server, `LS` = tools/Csps.Legacy.Shared, `LM` = tools/Csps.LegacyMigration, `FC` = tools/Csps.LegacyFitCheck, `SC/` = tools/scripts, `TA` = tests/Csps.ArchitectureTests, `TM` = tests/Csps.LegacyMigration.Tests, `TD` = tests/Csps.Domain.UnitTests, `TI` = tests/Csps.Infrastructure.IntegrationTests, `TS` = tests/Csps.Server.IntegrationTests, `TLS` = tests/Csps.Legacy.Shared.Tests, `TFC` = tests/Csps.LegacyFitCheck.Tests, `P` = .planning/phases/16-legacy-data-import. IDs drop the `T-16-` prefix. STRIDE: S spoofing, T tampering, R repudiation, I information disclosure, D denial of service, E elevation of privilege.

| ID | Cat | Component | Sev | Disp | Mitigation found (file:line) | Status |
|---|---|---|---|---|---|---|
| 01 | T | Company expense legacy id | medium | mitigate | D/Expenses/CompanyExpense.cs:66 private setter. TS/CompanyExpenses/CompanyExpenseAttributionTests.cs:56,82 | CLOSED |
| 02 | R | Expense import stamps | high | mitigate | CompanyExpense.cs:69,176. TD/Expenses/CompanyExpenseImportTests.cs:267,279 | CLOSED |
| 03 | T | Legacy id migration | medium | mitigate | I/Persistence/Migrations/20261215234849_AddCompanyExpenseLegacyId.cs:13-20. TI/Persistence/MigrationScriptTests.cs:50,101 | CLOSED |
| 04 | S | Actor names | medium | mitigate | I/Identity/ActorRefs.cs:18. TI/Identity/LegacyImportLabelTests.cs:37-60 | CLOSED |
| 05 | T | Legacy order number parse | low | mitigate | D/Orders/OrderNumber.cs:60, normal parse :28. TD/Orders/OrderNumberTests.cs:59,81 | CLOSED |
| 06 | T | Legacy source guard | high | mitigate | LS/Guards/LegacySourceGuard.cs:24,78. Called at LS/Source/LegacySource.cs:38 and FC/Source/LiveCopySource.cs:33 | CLOSED |
| 07 | T | Read-only legacy context | high | mitigate | LS/Source/ReadOnlyLegacyContext.cs:8-14. DiscoveryDbContext.cs:58-59. TLS/ReadOnlyGuardTests.cs:14-133 | CLOSED |
| 08 | I | Moved tool code | medium | mitigate | TFC/ToolSourceRulesTests.cs:8-16,43,124-126 | CLOSED |
| 09 | T | Shared machine rules | medium | mitigate | CLAUDE.md:11. .claude/CLAUDE.md:100. TA/LegacyDocsTests.cs:730. SC/Remove-StaleTestDatabases.ps1:41 | CLOSED |
| 10 | S | Forged stamps | high | mitigate | I/Persistence/RecordStampInterceptor.cs:50-53. I/DependencyInjection.cs:149. TS/Security/ImportStampScopeTests.cs:11 | CLOSED |
| 11 | T | Request body reaching the seam | high | mitigate | TA/LayerTests.cs:75. Forged body tests: TS orders :114, money :65, company expenses :56 | CLOSED |
| 12 | E | Seam used outside an import | high | mitigate | RecordStampInterceptor.cs:50-53. TI/Persistence/RecordStampInterceptorTests.cs:152. TA/ImportStampSeamTests.cs:53,99 | CLOSED |
| 13 | R | Unmarked records with scope on | medium | mitigate | RecordStampInterceptor.cs:62-68. RecordStampInterceptorTests.cs:190 | CLOSED |
| 14 | S | Order snapshot attribution | high | mitigate | D/Orders/OrderImportSnapshot.cs:39-48. Order.cs:162,438,1596 | CLOSED |
| 15 | T | Mismatched stamp lists | medium | mitigate | D/Orders/OrderImportChecks.cs:151,171. TD/Orders/OrderImportAttributionTests.cs:160,171,179 | CLOSED |
| 16 | S | Crediting the wrong staff | high | mitigate | LS/People/LegacyPeople.cs:92-120. LM/Importing/ConfirmedPeople.cs:37-53. ImportCommand.cs:218-219,236 | CLOSED |
| 17 | E | Accounts for old users | high | mitigate | Resolver has no write member: TLS/LegacyPeopleTests.cs:403 | CLOSED |
| 18 | I | People pairs | medium | mitigate | Test people use reserved domains. My scan of added lines found no real address | CLOSED |
| 19 | E | Import handlers over HTTP | high | mitigate | TA/ImportStampSeamTests.cs:86. TA/LayerTests.cs:96-109. S/Testing/TestingHostRegistration.cs:1,30 (Debug only, S/Csps.Server.csproj:4-5) | CLOSED |
| 20 | T | Duplicate expenses on re-run | medium | mitigate | A/Expenses/ImportCompanyExpensesHandler.cs:52-55. I/Expenses/CompanyExpenseStore.cs:33-41. TI/Expenses/ImportCompanyExpensesTests.cs:83 | CLOSED |
| 21 | R | Missing run trace | low | accept | 16 D-29 (P/16-CONTEXT.md:73). Summary entry: LM/Importing/RunAuditEntry.cs:260 | CLOSED |
| 22 | T | Silent value change | high | mitigate | LS/Mapping/LegacyValues.cs:9-31. LM/Planning/ImportPlan.cs:90-103,152-165 | CLOSED |
| 23 | I | Row notes and reasons | medium | mitigate | LS/Mapping/MappedRows.cs:13. ImportPlan.cs:183 | CLOSED |
| 24 | R | Wrong creator | medium | mitigate | LS/Mapping/LegacyAttribution.cs:52,61,81-90. TLS/LegacyAttributionTests.cs:10 | CLOSED |
| 25 | E | Unreviewed seam used | high | mitigate | P/16-12-PLAN.md:112. 16-13-PLAN.md:106. 16-14-PLAN.md:119. P/16-CONTEXT.md:95 (D-45) | CLOSED |
| 26 | R | Review outcomes | medium | mitigate | P/16-P2-SECURITY-REVIEW.md:121-129, verdict :14 | CLOSED |
| 27 | E | Active scope outside tool | high | mitigate | LM/Hosting/ActiveImportStampScope.cs:9. MigrationHost.cs:38-40. TM/MigrationToolSourceRulesTests.cs:169 | CLOSED |
| 28 | T | Writes to the legacy source | high | mitigate | LM/Reading/LegacyImportSource.cs:65, never committed. Read-only guard (row 07) | CLOSED |
| 29 | I | Run log | medium | mitigate | LM/RunLog.cs:15. TM/EndToEndTests.cs:276,395 | CLOSED |
| 30 | T | Duplicate orders on re-run | medium | mitigate | LM/Importing/OrderImporter.cs:72,101,149. TM/EndToEndTests.cs:238,258. RunGuardsTests.cs:201 | CLOSED |
| 31 | T | Partial writes on a bad row | high | mitigate | ImportCommand.cs:242-245. A/Orders/ImportOrderHandler.cs:62. TM/RunGuardsTests.cs:18 | CLOSED |
| 32 | T | Money changed by import | high | mitigate | LM/Planning/TotalsCheck.cs:45. ImportPlan.cs:161-164. TM/RunGuardsTests.cs:70 | CLOSED |
| 33 | D | Double import on live | medium | mitigate | ImportCommand.cs:248. LM/Planning/TargetFacts.cs:45 | CLOSED |
| 34 | R | Bug hidden by shared code | high | mitigate | TM/ReconcilerIndependenceTests.cs:51,87 | CLOSED |
| 35 | T | Reconciler writing | medium | mitigate | LM/Reconciliation/TargetReadContext.cs:94-99. LegacySide.cs:69. ReconcilerIndependenceTests.cs:62,105,132 | CLOSED |
| 36 | T | Difference explained without ruling | high | mitigate | LM/Reconciliation/ExplainedClasses.cs:10-34. ReconcileCommand.cs:89. TM/ReconcilerTests.cs:193 | CLOSED |
| 37 | T | Wrong or altered backup | high | mitigate | LM/Guards/RunGuard.cs:201,230-237. TM/BackupGuardTests.cs:17,76,101 | CLOSED |
| 38 | T | Writes to the legacy restore | high | mitigate | RunGuard.cs:98,120-122. BackupGuardTests.cs:142 | CLOSED |
| 39 | T | Stale assumptions | medium | mitigate | LM/Guards/DryRunReceipt.cs:20,37. RunGuard.cs:126-132. TM/DryRunReceiptTests.cs:91 | CLOSED |
| 40 | I | Receipt file | low | mitigate | DryRunReceipt.cs:22-30 (five keys, no secret). DryRunReceiptTests.cs:224. BackupGuardTests.cs:230 | CLOSED |
| 41 | I | Committed summary | high | mitigate | LM/Reports/CommittedSummary.cs:38. LS/Findings/PrivacySelfCheck.cs:26,53 | CLOSED |
| 42 | I | Private report path | medium | mitigate | LM/Reports/LocalFolder.cs:17-37. PrivateReport.cs:29-36. TM/ReportFolderTests.cs:23 | CLOSED |
| 43 | R | Report not matching data | medium | mitigate | TM/ReportTests.cs:127,276. The 5 trimmed payment rows missing at d164c165 are listed since 16-37 (55 trimmed texts) | CLOSED |
| 44 | T | Writes to wrong database | high | mitigate | LM/Guards/TargetGuard.cs:86-93,189-197. Program.cs:175-177. TM/TargetGuardTests.cs:57,90,272 | CLOSED |
| 45 | I | Live connection string | high | mitigate | LM/Guards/HiddenPrompt.cs:38,75. TM/MigrationToolSourceRulesTests.cs:114. TargetGuardTests.cs:410,437 | CLOSED |
| 46 | I | Traffic to host | high | mitigate | TargetGuard.cs:211-222. TargetGuardTests.cs:221,248 | CLOSED |
| 47 | T | Receipt on rebuilt database | medium | mitigate | TargetGuard.cs:146-153. TargetGuardTests.cs:631,651 | CLOSED |
| 48 | R | Run with no trace | medium | mitigate | RunAuditEntry.cs:260. LM/Hosting/LegacyImportRequestContext.cs:12,24. TM/RunAuditEntryTests.cs:48 | CLOSED |
| 49 | I | Audit detail | medium | mitigate | RunAuditEntry.cs:63. RunAuditEntryTests.cs:24,82 | CLOSED |
| 50 | T | Audit entries changed later | low | accept | Existing append-only trigger: I/Persistence/Migrations/20261007165906_AddAuditLog.cs:59. TI/Auditing/AuditLogAppendOnlyTests.cs:88. Phase adds no trigger | CLOSED |
| 51 | T | Dropping wrong database | high | mitigate | LM/Rehearsal/RehearsalDatabase.cs:58-67. SC/Invoke-LegacyRehearsal.ps1:71-72. TA/RehearsalScriptTests.cs:73,131 | CLOSED |
| 52 | T | Ad hoc SQL by sqlcmd | medium | mitigate | Invoke-LegacyRehearsal.ps1:328. RehearsalScriptTests.cs:104 | CLOSED |
| 53 | I | Manager email | medium | mitigate | Invoke-LegacyRehearsal.ps1:187-234,250-257. RehearsalScriptTests.cs:400 | CLOSED |
| 54 | T | Phase 3 receipt overwritten | medium | mitigate | Invoke-LegacyRehearsal.ps1:65,316. RehearsalScriptTests.cs:165 | CLOSED |
| 55 | I | Rehearsal log | medium | mitigate | TA/LegacyRehearsalRecordTests.cs:20,64-71 | CLOSED |
| 56 | R | Pass without proof | medium | mitigate | P/16-REHEARSAL-LOG.md:9. P/16-CONTEXT.md:176 (D-126). LegacyRehearsalRecordTests.cs:49. Signed off again after the 71 fix (D-133) and on the final report (D-140) | CLOSED |
| 57 | I | Live details in git | high | mitigate | docs/operations/legacy-live-dry-run.md:9,119-131. TA/LegacyLiveDryRunRecordTests.cs:37-46 | CLOSED |
| 58 | T | Write to live in Phase 16 | high | mitigate | MigrationHost.cs:38-48. TM/DryRunHostTests.cs:24,41,81. EndToEndTests.cs:28 | CLOSED |
| 59 | E | IP allow entry left open | low | mitigate | P/16-LIVE-DRY-RUN.md "Network": no address added (D-23) | CLOSED |
| 60 | T | Read-only proof tests moving | high | mitigate | TLS/ReadOnlyGuardTests.cs:95-133. TFC/ToolSourceRulesTests.cs:21,154 | CLOSED |
| 61 | T | Fake restore raw SQL | medium | mitigate | tests/Csps.Legacy.Testing/FakeLegacyRestore.cs:102,157,172,191 | CLOSED |
| 62 | E | Wider internals grant | medium | mitigate | Replaced by 81: the grant is gone. TA/InfrastructureInternalsTests.cs:22-28,32,44 | CLOSED |
| 63 | I | Tool source rules | medium | mitigate | TM/MigrationToolSourceRulesTests.cs:17,114 | CLOSED |
| 64 | T | Test databases | medium | mitigate | TM/ToolHarness.cs:248,326-340,943-946. Owner PC defaults are used only for property checks, not "never" as planned | CLOSED |
| 65 | T | Attribution check | medium | mitigate | D/Common/ImportedAttribution.cs:50-77. TD/Orders/OrderImportAttributionTests.cs:204-285 | CLOSED |
| 66 | T | Import handlers bad input | medium | mitigate | ImportOrderHandler.cs:188-246. ImportCompanyExpensesHandler.cs:80,179-191. TI/Persistence/CspsUnitOfWorkTests.cs:147-190 | CLOSED |
| 67 | R | Saving a record twice | low | mitigate | RecordStampInterceptor.cs:14-15. docs/api/orders.md:757-759. TI/Persistence/ImportSavesOnceTests.cs:34,51,69 | CLOSED |
| 68 | E | Scope implementers, Server use | high | mitigate | TA/ImportStampSeamTests.cs:53-170. TA/LayerTests.cs:75-128 | CLOSED |
| 69 | I | Import error messages | low | mitigate | ImportCompanyExpensesHandler.cs:98-107. tests/Csps.Application.UnitTests/Expenses/ImportCompanyExpensesHandlerTests.cs:112 | CLOSED |
| 70 | R | "Legacy import" display | low | mitigate | I/Money/StaffMoneyReader.cs:231. StaffLedgerDetails.cs:193. I/Expenses/CompanyExpenseReader.cs:126,197. LegacyImportLabelTests.cs:138 | CLOSED |
| 71 | R | Totals hiding wrong text or rows | high | mitigate | CompanyExpenseRows.cs:22. Reconciler.cs:36-38. LM/Reconciliation/OrderRowComparison.cs compares every order row (16-38). LM/Reconciliation/TextComparison.cs compares names, notes, payment notes, items, discounts and expenses; TM/ReconcileTextTests.cs `ALostOrChangedPaymentNoteIsUnexplained`, `APayerTextStoredTrimmedIsExplainedAndListedAsTrimmed`. Open at d164c165 (payment notes), closed by the fix of 2026-12-23 | CLOSED |
| 72 | R | Shared code in reconciler | high | mitigate | ReconcilerIndependenceTests.cs:51,87. LM/Reconciliation/StaffMatching.cs:46. TM/ReconcileStaffMatchTests.cs:114,159 | CLOSED |
| 73 | I | Privacy check inputs | high | mitigate | ReconcileCommand.cs:85,98-99. LegacySide.cs:101-110 (every text column, payer text included). TM/ReconcileReadValuesTests.cs:50-76 | CLOSED |
| 74 | I | Report outside local folder | medium | mitigate | LocalFolder.cs:17-37. ReportFolderTests.cs:23-121 | CLOSED |
| 75 | R | Unexplained seen as tool fault | medium | mitigate | ReconcileCommand.cs:39,89. TM/TargetGuardTests.cs:138,180 | CLOSED |
| 76 | I | Digit-only values | low | accept | 16 D-66, D-70 (P/16-CONTEXT.md:116,120) | CLOSED |
| 77 | T | Wrong used order type | medium | mitigate | ImportPlan.cs:79,138-142. LegacyImportMapping.cs:181-183. Reconciler.cs:39,51. TM/ReconcileAgreementTests.cs:37 | CLOSED |
| 78 | T | First write on an old read | high | mitigate | ImportCommand.cs:107-116. RunGuard.cs:110,125-132. TM/FreshReadTests.cs:23,123,158 | CLOSED |
| 79 | E | Attach file or failover partner | medium | mitigate | TargetGuard.cs:179-186. TargetGuardTests.cs:537,552 | CLOSED |
| 80 | R | Entry and records split | medium | mitigate | RunAuditEntry.cs:227-241. RunAuditEntryTests.cs:191,219 | CLOSED |
| 81 | E | Internals grant to tool | medium | mitigate | I/Csps.Infrastructure.csproj:18-22 (no grant). MigrationToolSourceRulesTests.cs:85 | CLOSED |
| 82 | R | Wrong name in note line | medium | mitigate | LM/Reconciliation/NoteNames.cs:12,30. TM/ReconcileTextTests.cs:279,302 | CLOSED |
| 83 | T | Old receipt left valid | low | mitigate | RunGuard.cs:72-74. TM/FirstWriteGuardTests.cs:122,139 | CLOSED |
| 84 | T | New verb without name prompt | medium | mitigate | Program.cs:56-59,76 (no default). TM/ProgramTests.cs:284 | CLOSED |
| 85 | T | Older model on newer target | medium | mitigate | RunGuard.cs:190-198. TargetGuard.cs:168. TargetGuardTests.cs:578 | CLOSED |
| 86 | D | Ctrl+C swallowed | low | mitigate | HiddenPrompt.cs:78-81. Program.cs:99. TargetGuardTests.cs:468-520 | CLOSED |
| 87 | I | Report through a link | low | accept | LocalFolder.cs:34-37 refuses a linked folder. ReportFolderTests.cs:100 | CLOSED |
| 88 | T | Read before slow checks | medium | mitigate | RunGuard.cs:125. ImportCommand.cs:111-112. FreshReadTests.cs:56 | CLOSED |
| 89 | R | Final entry check untested | medium | mitigate | ImportCommand.cs:192-197. RunAuditEntryTests.cs:328,366 | CLOSED |
| 90 | R | D-86 sentence | medium | accept | LM/RunLog.cs:18 says earlier records stay saved, which is true. D-86 (P/16-CONTEXT.md:136) | CLOSED |
| 91 | T | Recorded before commit | low | mitigate | RunAuditEntry.cs:241. RunAuditEntryTests.cs:380 | CLOSED |
| 92 | T | Flaky read-only test | medium | mitigate | TM/ToolHarness.cs:658-663 fails at once. The harness may repeat the flag switch, accepted in D-96 | CLOSED |
| 93 | I | Diagnostic lines | low | mitigate | TM/ReadOnlyFlagTests.cs:71,165,254. The debug note has no user path or other project database | CLOSED |
| 94 | E | Wider first Manager allow list | medium | mitigate | I/Seeding/BootstrapTargetGuard.cs:76-101,174. TI/Seeding/BootstrapManagerTests.cs:46-72,156 | CLOSED |
| 95 | I | Manager values on command line | medium | mitigate | Invoke-LegacyRehearsal.ps1:222-235. RehearsalScriptTests.cs:265,284 | CLOSED |
| 96 | D | Start while machine busy | medium | mitigate | Invoke-LegacyRehearsal.ps1:286-289. RehearsalScriptTests.cs:181,305,589 | CLOSED |
| 97 | T | Denied-name tests on real databases | high | mitigate | TM/RehearsalDatabaseTests.cs:27,83-135 (reserved address, throwaway database) | CLOSED |
| 98 | T | Reset's own check | medium | mitigate | RehearsalDatabase.cs:61-62. RehearsalDatabaseTests.cs:169,187 | CLOSED |
| 99 | R | Result not tied to commit | low | mitigate | Invoke-LegacyRehearsal.ps1:105-138. RehearsalScriptTests.cs:357,375 | CLOSED |
| 100 | T | Other sqlcmd or database use | medium | mitigate | RehearsalScriptTests.cs:104,131 | CLOSED |
| 101 | R | Old exit code | medium | mitigate | Invoke-LegacyRehearsal.ps1:88-101. RehearsalScriptTests.cs:325 | CLOSED |
| 102 | R | Wrong cancel sentence | low | mitigate | Program.cs:51,233. RehearsalDatabaseTests.cs:338 | CLOSED |
| 103 | I | Values in child environment | low | accept | P/16-29-PLAN.md. D-91 chose variables (P/16-CONTEXT.md:141) | CLOSED |
| 104 | I | Error repeats a value | medium | mitigate | I/Seeding/BootstrapManagerOptions.cs:154-160. BootstrapManagerTests.cs:286 | CLOSED |
| 105 | R | Entry count on stop limit | medium | mitigate | RunAuditEntry.cs:127,132. RunAuditEntryTests.cs:264,404 | CLOSED |
| 106 | R | Two stop sentences | medium | mitigate | ImportCommand.cs:151. RunAuditEntryTests.cs:308 | CLOSED |
| 107 | T | Hidden restore switch in tests | medium | mitigate | TM/ReadOnlyFlagTests.cs:471-509 | CLOSED |
| 108 | R | Second error hides the first | low | mitigate | ReadOnlyFlagTests.cs:316,392 | CLOSED |
| 109 | I | Diagnostics leak text | low | mitigate | ReadOnlyFlagTests.cs:71,407 | CLOSED |
| 110 | I | Amount not searched | low | mitigate | ToolHarness.cs:22-66. DryRunReceiptTests.cs:275. EndToEndTests.cs:415. The gap WR18-01 (amounts in a comma list) is fixed in 16-37 | CLOSED |
| 111 | D | Linux-only test failures | high | mitigate | RehearsalDatabaseTests.cs:27,95,106. TA/PortableTestAddressTests.cs:20 | CLOSED |
| 112 | T | Reset with attached file | medium | mitigate | RehearsalDatabase.cs:63-64. RehearsalDatabaseTests.cs:213 | CLOSED |
| 113 | T | git index lock | low | mitigate | Invoke-LegacyRehearsal.ps1:130. RehearsalScriptTests.cs:357 | CLOSED |
| 114 | T | Auto close on read-only restore | medium | mitigate | SC/Restore-LegacyReceipt.ps1:155-185. RehearsalScriptTests.cs:522,541. TA/CutoverRunbookTests.cs:209 | CLOSED |
| 115 | R | Wrong failure sentence | low | mitigate | Restore-LegacyReceipt.ps1:182. RehearsalScriptTests.cs:569 | CLOSED |
| 116 | D | Change before the prompt | medium | mitigate | RehearsalScriptTests.cs:589,629 | CLOSED |
| 117 | I | Manager variables left behind | low | mitigate | docs/operations/bootstrap-manager.md:60-62. LegacyDocsTests.cs:564-585 | CLOSED |
| 118 | R | Doc quotes a comment | low | mitigate | TA/LegacyDocsTests.cs:482,515 | CLOSED |
| 119 | R | Total row misread | low | mitigate | docs/operations/legacy-rehearsal.md:72. LegacyDocsTests.cs:524 | CLOSED |
| 120 | E | Gate passes without legacy tests | high | mitigate | .github/workflows/ci.yml:391-413 (needs :393, pass line :406). TA/CiWorkflowTests.cs:299,326 | CLOSED |
| 121 | S | Job named like the gate | medium | mitigate | ci.yml:339. CiWorkflowTests.cs:344,561 | CLOSED |
| 122 | T | Package mode skips legacy tests | medium | mitigate | web/scripts/ci-classify.mjs:25,235-252. ci-classify.test.ts:416-426 | CLOSED |
| 123 | E | New job token | high | mitigate | ci.yml:21,345,354. CiWorkflowTests.cs:138,192,441-452 | CLOSED |
| 124 | T | Unpinned action | high | mitigate | ci.yml:352,357,363. CiWorkflowTests.cs:94,483 | CLOSED |
| 125 | D | Hung test | low | mitigate | ci.yml:343. CiWorkflowTests.cs:177,449 | CLOSED |
| 126 | I | Secret in logs | medium | mitigate | ci.yml:338-389 holds no secret. CiWorkflowTests.cs:1026 | CLOSED |
| 127 | T | Shared cache key | low | accept | No longer shared: ci.yml:366-369. CiWorkflowTests.cs:495 | CLOSED |
| 128 | R | Stale CI guides | low | mitigate | CiWorkflowTests.cs:655,681,695,703 | CLOSED |
| 130 | T | One-line yml edit beats the gate | none | mitigate | CiWorkflowTests.cs:326,519,527 | CLOSED |
| 131 | D | Stale runs block the package proof | none | mitigate | ci-classify.mjs:235-252. ci-classify.test.ts:461 | CLOSED |
| SC | T | Package installs | high | mitigate | No new NuGet package or version across the phase. npm lock-only security updates, ruled in D-113, D-115, D-125 | CLOSED |

## Accepted Risks Log

T-16-87 and T-16-103 were accepted in their plans, and the owner confirmed both on 2026-12-23 (16 D-136).

| Threat | Ruling | Note |
|---|---|---|
| T-16-21 | 16 D-29 | One summary entry per run, none per record |
| T-16-50 | Existing append-only audit trigger (project D-32) | No new trigger |
| T-16-76 | 16 D-66, D-70 | Digit-only values are not searched in the committed summary |
| T-16-87 | Accepted in plan 16-27, basis 16 D-68 | Confirmed by 16 D-136. The code refuses, so nothing leaks |
| T-16-90 | 16 D-86 | The current sentence is true, so little is left to accept |
| T-16-103 | Accepted in plan 16-29, follows 16 D-91 | Confirmed by 16 D-136 |
| T-16-127 | Accepted in plan 16-32 | Removed by the separate cache key. No risk left |

## Follow-up plans 16-34 to 16-36 (no threat table)

| Check | Result |
|---|---|
| (a) No package added or bumped | Pass. NuGet and npm lock files match between 0d2c0691 and HEAD. The audit exception file only renews dates and text (D-131) |
| (b) No endpoint, auth path or schema change | Pass. The only `src` change is `A/Users/BootstrapManagerCommandValidator.cs`, which tightens the first Manager command input. No controller calls that handler |
| (c) CI adds no permission, secret or unpinned action | Pass. One new test step and a separate cache key |
| (d) New Manager file messages print no file value | Pass. `Invoke-LegacyRehearsal.ps1:204-212` prints fixed text and at most the key name. The validator messages are constants |

## Second check: code changed after the audit

The audit read the code at d164c165. This check read every later change to `src`, `tools`, `.github` and the package files, up to 6a14e0f5 (plans 16-37 and 16-38, and the fixes after the second review). It was done by the coordinator, without a separate auditor, as the workflow allows at ASVS level 1 with no open threat.

| Check | Result |
|---|---|
| (a) Packages and workflows | Pass. No package, lock file or workflow change. The audit exception file has new reason text only, with the same advisories and dates |
| (b) New access or writes | Pass. No endpoint, permission or schema change. The new row check only compares rows already read by the read-only contexts |
| (c) Independence (34, 72) | Pass. `OrderRowComparison.cs` uses the raw old rows and nothing from the import. The scan in `ReconcilerIndependenceTests` covers it |
| (d) Explained differences (36) | Pass. No new explained class. Every row difference is unexplained and fails the run |
| (e) Privacy (41, 73) | Pass. A reason names fields, never a value. The new summary line holds two counts. The payment note and reference are now among the values the committed summary must not hold |
| (f) Scripts (53, 95, 114, 115) | Pass. The Manager file checks are stricter and print the key name only. The restore script shows the database's own error on the owner's screen (D-111) |
| (g) The register | All 131 planned threats are listed. Line numbers that had shifted were updated |

No new threat was found and none was reopened.

## Not checked

- The auditor ran no tests and opened no database. The phase's tests were run afterwards and passed (see `16-VALIDATION.md`, evidence of 2026-12-23).
- The rehearsal, the sign-off and the live dry run rest on the owner's records. The owner said the live run used the app login with `Encrypt=True` (P16-BL-03).

## Security Audit 2026-12-23

| Metric | Count |
|---|---|
| Threats found | 131 |
| Closed | 131 |
| Open | 0 |
