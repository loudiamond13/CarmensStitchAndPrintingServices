---
phase: "15"
slug: "legacy-discovery-mapping"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
created: "2026-12-12T10:00:00-06:00"
updated: "2026-12-12T10:00:00-06:00"
---

# Phase 15: Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register comes from the `<threat_model>` blocks in all 19 plans (15-01 to 15-19) and the `## Threat Flags` of their summaries. No summary raised a new flag. Verification depth is ASVS level 1 (each mitigation found in code, tests, scripts or plan gates); block threshold is `high`.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| tool to the shared LocalDB instance | the tool and restore scripts run beside TheBETSLLC's databases | fixed database names only; no server or database parameter |
| restore to tool memory | discovery contexts can read legacy tables, person and credential columns | production data (high), read through a guarded, no-tracking, never-committed context |
| tool to the live copy | the review verb reads a copy of current production money and staff | production data (high), read-only |
| restore to `_local` facts and private files | facts, people pairs, unfinished orders and the balance preview leave the database | counts (low) in facts; real names and balances (high) only in git-ignored `_local` files |
| counts-only facts to committed docs | LEGACY-SCHEMA.md, LEGACY-MAPPING.md and the runbook are published in a public repo | table and column names, counts, pseudonyms only |
| legacy numbers to CSPS numbering | imported order numbers share one column with CSPS numbers | order numbers (low) |
| legacy people to CSPS staff | money and orders are credited to a person through the pairs | identity mapping (medium) |
| Claude to owner | review and approval gates and security-posture choices | owner decisions |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|-----------|----------|-----------|----------|-------------|------------|--------|
| T-15-01 | Tampering | `DiscoveryRunner.SchemaAsync` target | high | mitigate | `LegacySource` constant target and refusal tests (`LegacySourceTests`, `DiscoveryRunnerTests`); no verb takes a value | closed |
| T-15-02 | Tampering | restore writes during a run | high | mitigate | `ReadOnlyCommandGuard` (`ReadOnlyGuardTests`), never-committed transaction, `EveryRunnerHoldsAReadTransactionItNeverCommits` in `ToolSourceRulesTests` | closed |
| T-15-03 | Information disclosure | facts file | medium | mitigate | `PrivacySelfCheck` and `FindingsWriter` (`_local` only, link refusal) in `DiscoveryRunner.cs`; `FindingsTests` | closed |
| T-15-04 | Elevation of privilege | Q8/Q9 checkpoints | high | mitigate | `gate="blocking-human"` in 15-02-PLAN.md, no auto-select | closed |
| T-15-05 | Repudiation | rulings | low | mitigate | dated `(owner, date)` rulings in 15-CONTEXT.md | closed |
| T-15-06 | Tampering | order-number counters | medium | mitigate | `ALegacyNumberImportsAndLiftsNoYearCounter` in `TrialImportTests` | closed |
| T-15-07 | Information disclosure | test data | low | mitigate | fake ids and neutral names; gitleaks clean per 15-03-SUMMARY | closed |
| T-15-08 | Tampering | read-only and drop statements | high | mitigate | `ReceiptScriptMarksOnlyTheRestoreReadOnly` (`CutoverRunbookTests`) and `ScriptMarksOnlyTheDrillCopyReadOnly` (`RestoreDrillScriptTests`); the live copy is the drill database, so no separate live-copy script exists | closed |
| T-15-09 | Denial of service | shared instance plan cache | low | accept | see Accepted Risks Log AR-15-01 | closed |
| T-15-10 | Information disclosure | .bak copy and private outputs | high | mitigate | restore from main checkout; `_local` is git-ignored with 0 tracked files and empty `git status --porcelain -- _local` | closed |
| T-15-11 | Information disclosure | credential columns | high | mitigate | `CredentialAnnotation` (`ColumnProfile.cs`) and `CredentialColumnsAreMarkedAndNamedNowhereElse` (`DiscoveryModelTests`) | closed |
| T-15-12 | Tampering | `DiscoveryDbContext` | high | mitigate | guard wiring; every `SaveChanges` overload throws (`DiscoveryDbContext.cs:60-66`); `DiscoveryModelTests` | closed |
| T-15-13 | Information disclosure | fake dataset | low | mitigate | sentinel values and `example.invalid`; gitleaks per 15-16-SUMMARY | closed |
| T-15-14 | Information disclosure | procedure and view bodies | medium | mitigate | names and counts only; no `sql_modules` or `OBJECT_DEFINITION` anywhere under `tools/` | closed |
| T-15-15 | Tampering | new catalog reads | medium | mitigate | keyless rows read through `ReadOnlyCommandGuard` inside the never-committed transaction | closed |
| T-15-16 | Tampering | live-copy target | high | mitigate | `LiveCopySource` fixed name (D-21) and refusal theory in `LiveCopySourceTests` | closed |
| T-15-17 | Tampering | writes to the live copy | high | mitigate | `ReadOnlyCommandGuard`, NoTracking, never-committed transaction, runner scan | closed |
| T-15-18 | Information disclosure | people pairs and overrides | high | mitigate | `_local` only with link refusal; summary passes `PrivacySelfCheck`; errors name line numbers only | closed |
| T-15-19 | Spoofing | legacy user credited to the wrong staff member | medium | mitigate | ambiguous matches never merged; role flags; owner confirmed pairs in 15-11 | closed |
| T-15-20 | Tampering | overrides file content | low | mitigate | strict line form; unknown email or number fails the run | closed |
| T-15-21 | Information disclosure | value profile | high | mitigate | counts only, no money sums, minimums or maximums; text values feed `PrivacySelfCheck` | closed |
| T-15-22 | Information disclosure | credential columns | high | mitigate | server-side null counts only, reached by annotation; `CredentialColumnsAreMarkedAndNamedNowhereElse` | closed |
| T-15-23 | Information disclosure | person names in memory | medium | accept | see Accepted Risks Log AR-15-02 | closed |
| T-15-24 | Information disclosure | unfinished-order list | high | mitigate | `FindingsWriter` (`_local`, link refusal, CreateNew); no customer names; summary passes `PrivacySelfCheck` | closed |
| T-15-25 | Tampering | CSPS orders | high | mitigate | `Order.Import` in memory only; `SaveChanges` throws on the discovery context; never-committed transaction | closed |
| T-15-26 | Repudiation | balance changes after import | medium | mitigate | owner reviewed the preview in 15-11 (D-31); D-11 costly rating carried into LEGACY-MAPPING.md | closed |
| T-15-27 | Spoofing | money credited to the wrong person | medium | mitigate | only confirmed pairs credit staff; ambiguous names go to the holder | closed |
| T-15-28 | Information disclosure | image URLs (cloud account id) | high | mitigate | URLs, hosts, path segments and public ids feed `PrivacySelfCheck`; sentinel cloud-name test | closed |
| T-15-29 | Information disclosure | anomaly lines | low | mitigate | counts and list-row ids only; privacy check before writing | closed |
| T-15-30 | Information disclosure | live copy and private lists | high | mitigate | fixed-name restore, read-only, dropped (15-11-SUMMARY: "live copy dropped"); only the counts-only summary read | closed |
| T-15-31 | Elevation of privilege | owner review gate | high | mitigate | `gate="blocking-human"` in 15-11-PLAN.md; resumed by the owner | closed |
| T-15-32 | Repudiation | owner answers | medium | mitigate | dated rulings in 15-CONTEXT.md | closed |
| T-15-33 | Information disclosure | rulings text | medium | mitigate | legacy ids, pseudonyms and counts only; gitleaks before commit | closed |
| T-15-34 | Information disclosure | LEGACY-SCHEMA.md | high | mitigate | `LegacySchemaHoldsNoPrivateDetail` (`LegacyDocsTests`, `PrivateDetailsIn`) | closed |
| T-15-35 | Information disclosure | runbook | medium | mitigate | `RunbookExplainsBothDiscoveryVerbs` runs `PrivateDetailsIn` | closed |
| T-15-36 | Repudiation | completeness of the record | medium | mitigate | `EveryModeledTableAndColumnIsInTheSchemaDoc` (`LegacySchemaDocCoverageTests`) | closed |
| T-15-37 | Information disclosure | LEGACY-MAPPING.md | high | mitigate | `LegacyMappingHoldsNoPrivateDetail` (`LegacyDocsTests`) | closed |
| T-15-38 | Tampering | completeness of the map | high | mitigate | `EveryModeledColumnHasATargetOrAReasonInTheMap` (`LegacyMappingDocCoverageTests`) | closed |
| T-15-39 | Elevation of privilege | security-sensitive proposal P2 | medium | mitigate | written as a proposal marked security-sensitive; nothing built in Phase 15 | closed |
| T-15-40 | Elevation of privilege | approval gate | high | mitigate | `gate="blocking-human"` on `checkpoint:human-verify` in 15-14-PLAN.md | closed |
| T-15-41 | Repudiation | approval and answers | medium | mitigate | dated rulings in 15-CONTEXT.md and `Ruled:` marks in the map | closed |
| T-15-42 | Tampering | SC4 (no ETL before approval) | high | mitigate | 15-14-PLAN.md automated pre-gate check: no import tool folder, no `src/` change, no unexpected `tools/` change, no new project, tool-source rules pass | closed |
| T-15-43 | Tampering | `-Status` switch | medium | mitigate | `ReceiptScriptReportsTheRestoreStateWithoutChangingIt` (`CutoverRunbookTests`) | closed |
| T-15-44 | Information disclosure | column metadata in the facts file | low | mitigate | names, types and counts only; `PrivacySelfCheck`; `_local` only | closed |
| T-15-45 | Denial of service | a real run cut off by ROLLBACK IMMEDIATE | low | mitigate | ordered after 15-16; 0-session `-Status` check before the flag (15-04-SUMMARY) | closed |
| T-15-46 | Information disclosure | balance preview | high | mitigate | `FindingsWriter` (`_local`, link refusal, CreateNew); summary passes `PrivacySelfCheck` | closed |
| T-15-47 | Tampering | live money sums | high | mitigate | ledger reader on the guarded no-tracking context inside a never-committed transaction | closed |
| T-15-48 | Information disclosure | people table in LEGACY-MAPPING.md | high | mitigate | `LegacyMappingNamesPeopleOnlyByPseudonym` plus `LegacyMappingHoldsNoPrivateDetail` | closed |
| T-15-SC | Tampering | NuGet and npm installs | high | mitigate | no package added or bumped: no `*.csproj`, `Directory.Packages.props` or `web/package*.json` change on this branch versus `main` | closed |

*Status: open · closed · open, below high threshold (non-blocking)*
*Severity: critical > high > medium > low. Only open threats at or above workflow.security_block_on count toward threats_open.*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-15-01 | T-15-09 | Setting a database read-only flushes the shared instance plan cache once per restore. It changes no data and costs TheBETSLLC at most a brief recompile. | owner (ruling D-20) | 2026-12-12 |
| AR-15-02 | T-15-23 | Person names are read into tool memory only to classify rows and feed the privacy check. Nothing is written or logged (the tool has no logging, enforced by `ToolSourceRulesTests`). | plan 15-08 threat model (accepted at plan time, not ruled by the owner by name) | 2026-12-12 |

*Accepted risks do not resurface in future audit runs.*

---

## Security Audit 2026-12-12

| Metric | Count |
|--------|-------|
| Threats found | 49 |
| Closed | 49 |
| Open | 0 |

Run by: Claude (`/gsd-secure-phase 15`, ASVS L1 grep-depth classification; the auditor was not spawned because the register was authored at plan time and no threat was open).

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-12
