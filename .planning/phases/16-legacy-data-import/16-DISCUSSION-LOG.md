# Phase 16: Legacy Data Import - Discussion Log

*Created: 2026-12-12T13:05:00-06:00 · Updated: 2026-12-12T13:05:00-06:00*

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md. This log keeps the options that were considered.

**Date:** 2026-12-12
**Phase:** 16-legacy-data-import
**Areas discussed:** Rejected rows, Reconciliation report, Route to live database, Dress rehearsal, Audit trail of the import, When the P2 security review runs, Tool home and its future

---

## Rejected rows

| Question | Options | Selected |
|---|---|---|
| A single row can't import: what does the real run do? | Stop, change nothing / Import the rest, block cutover / Depends on the kind of row | Stop, change nothing |
| Which fixes may the tool apply on its own? | Only the fixes the map names / Also cut over-long text | Only the fixes the map names |
| How does a later ruling reach the tool? | A code change with a test / A private overrides file in `_local/` / You decide | A code change with a test |
| The run fails partway | One transaction per order, safe re-run / One transaction for the whole import | One transaction per order |
| Dry run required before a real run? | Yes, refuse without a fresh dry run / No, separate choice | Yes |
| A re-run finds an imported order that differs | Leave it, list it / Stop the run / Overwrite from legacy | Free text (see notes) |
| Refuse a backup that is not the verified file? | Yes, check the fingerprint / No, trust the restore name | Yes |
| The target holds staff-recorded orders | Warn and list, then continue / Refuse unless none | Warn and list, then continue |

**Notes:** On the changed-order question the owner answered "There's no data in the new CSPS." Recorded as: a re-run only finishes an interrupted import, and an already imported record is skipped, never compared or overwritten (D-05).

---

## Reconciliation report

| Question | Options | Selected |
|---|---|---|
| Report split | Private full report + committed counts summary / Private only | Private full + committed counts |
| Private report format | One Markdown file / Markdown plus CSV / HTML page | One Markdown file |
| Sums in the committed summary | Only "match" or "differ" / Show the totals | Only match or differ |
| What counts as explained | Only the classes the approved map names / Anything the owner signs off | Only the map's classes |
| Sign-off | A dated D-number ruling / The tool's pass is enough | A dated D-number ruling |
| Check method | Read back from the database, separately / Report what the import did | Read back separately |
| Money-on-hand change per matched person | Yes / No | Yes |
| Per-order list | All orders side by side / Only differences | All orders |

---

## Route to live database

| Question | Options | Selected |
|---|---|---|
| Live route | Tool on the owner's PC connects to host SQL / Protected one-time endpoint / Generated SQL script in the control panel | Tool on the owner's PC |
| If remote SQL is blocked | Stop and ask / Fall back to the endpoint | Stop and ask |
| Connection string | Hidden prompt at run time / user-secrets / Environment variable for one terminal | Hidden prompt |
| Login | Least-privilege app login / Database owner login | Least-privilege |
| Target guard | Allow-list + type the name to confirm / Allow-list only | Allow-list + type the name |
| Early proof | One look-only dry run in Phase 16 / Keep Phase 16 fully local | One look-only dry run |
| Host IP access | Owner adds it from a checklist / Decide when research finds out | Owner from a checklist |

---

## Dress rehearsal

| Question | Options | Selected |
|---|---|---|
| Database name | `CSPS_Rehearsal` / `CSPS_Rehearsal_<date>` | `CSPS_Rehearsal` |
| Time budget | Record the time only / Within 30 minutes / Within 2 hours | Record the time only |
| Pass bar | Two clean runs plus one interrupted run / One clean run | Two clean plus one interrupted |
| Starting state | Migration script + private staff setup / Restore a live backup | Free text (see notes) |
| Watch a run | Yes, the final clean run / No, just the report | Yes, the final clean run |

**Notes:** On the starting state the owner answered "There's only one user in the live new CSPS, just the Manager, which is me." Recorded as the recommended option with exactly one Manager account, the owner, from a private `_local/` file (D-25).

---

## Audit trail of the import

| Question | Options | Selected |
|---|---|---|
| How the import shows in the audit log | One summary entry per run / One entry per record / None | One summary entry |
| Actor of the summary entry | Legacy import / The owner as Manager | Legacy import |

---

## When the P2 security review runs

| Question | Options | Selected |
|---|---|---|
| When P2 must pass | Before the first local rehearsal / Before the live run only | Before the first rehearsal |
| Which review | Focused security review inside Phase 16 / Only `/gsd-secure-phase 16` at the end | Focused review inside Phase 16 |

---

## Tool home and its future

| Question | Options | Selected |
|---|---|---|
| Where the import lives | New `Csps.LegacyMigration` sharing the fit-check readers / Grow the fit-check tool | New tool, shared readers |
| After cutover | Keep it, refuse to run again / Remove it after Phase 17 | Keep it, refuse to run again |
| Phase 15 IN-04 and IN-05 | Fold them in / Leave them for later | Fold them in |

---

## Claude's Discretion

- The dry-run freshness window, company expense batch size, log format, tie offset size, the shape of the committed summary, the shared library's name and layout, and the layout of the private rehearsal Manager file.

## Deferred Ideas

- Removing the import tool after Phase 17.
- The live route if remote SQL is blocked (decided again before Phase 17).
- The cutover window, monitoring period, backup retention and point of no return (Phase 17).
