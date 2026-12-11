# Phase 15: Legacy Discovery & Mapping - Discussion Log

*Created: 2026-12-10T19:18:00-06:00 · Updated: 2026-12-10T19:18:00-06:00*

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md. This log preserves the alternatives considered.

**Date:** 2026-12-10
**Phase:** 15-legacy-discovery-mapping
**Areas discussed:** Order numbers, Staff and money on hand, List values, Deleted rows and leftovers, Old open jobs, Old dates, Totals, Backups

---

## Order numbers

| Option | Description | Selected |
|--------|-------------|----------|
| Marked old number | `ORD-{year}-L{old id}`: never clashes, counter untouched | ✓ |
| Plain old id | `ORD-{year}-{old id}`: can clash with this year's numbers | |
| Fresh numbers per year | Renumber old orders and raise the counter | |

| Option | Description | Selected |
|--------|-------------|----------|
| Not sure: list them | Flag likely duplicates for review | |
| No, none | Import every old order, no duplicate check | ✓ |
| Yes, some | List and skip chosen ones | |

| Option | Description | Selected |
|--------|-------------|----------|
| Live, like any order | Unfinished old orders become active CSPS orders | ✓ |
| Close them as history | Import all as Completed or Cancelled | |
| Decide after the count | Rule once counts are known | |

---

## Staff and money on hand

| Option | Description | Selected |
|--------|-------------|----------|
| Match real staff | Matched people to their CSPS account, rest to Legacy holder | ✓ |
| All to Legacy holder | Everything to "Legacy / unassigned" | |
| Company to its own holder | Separate hidden holder for the Company account | |

| Option | Description | Selected |
|--------|-------------|----------|
| Match, else Legacy import | Legacy import reuses the Legacy holder record | ✓ |
| Always Legacy import | Old creator names not kept | |
| Match, separate record | Legacy import gets its own hidden record | |

| Option | Description | Selected |
|--------|-------------|----------|
| No, history only | Old money left out of money on hand | |
| Yes, all of it | Old payments, expenses and the 6 transfers all count | ✓ |
| Yes, then balance out | Count all, plus a balancing entry per person | |

| Option | Description | Selected |
|--------|-------------|----------|
| No, start from zero | No opening balances | ✓ |
| Yes, you set them | One opening entry per person | |

| Option | Description | Selected |
|--------|-------------|----------|
| Yes, private preview | Before-and-after balances in `_local/` only | ✓ |
| No, see it in the rehearsal | Wait for Phase 16 | |

---

## List values

| Option | Description | Selected |
|--------|-------------|----------|
| Add "Garments", retired | Kept for old items, hidden from pickers | ✓ |
| Add "Garments", active | Also pickable for new orders | |
| Map to Custom Design | Old word lost | |

| Option | Description | Selected |
|--------|-------------|----------|
| "Unknown (legacy)", retired | Honest placeholder method | |
| Cash | Treat all 152 as Cash | ✓ |

| Option | Description | Selected |
|--------|-------------|----------|
| Keep "Others" | No guessing, nothing to review | ✓ |
| Suggest, you approve | Proposed category per expense | |

---

## Deleted rows and leftovers

| Option | Description | Selected |
|--------|-------------|----------|
| Copy into CSPS storage | Copy the 3 images to CSPS Cloudinary | |
| Link to the old copy | Keep old URLs | |
| Leave them out | List them in reconciliation | ✓ |

**Old users, user's free-text answer:** "company turns into manager and employee turns into admin".
**Follow-up:** the user asked whether any Employee user exists. A read-only count showed 4 Admin, 1 Company, 0 Employee and 0 Manager users, and by user name the Company account appears in no money record. The user then chose "Yes, no new accounts": keep the role rule for matching and create no accounts.

| Option | Description | Selected |
|--------|-------------|----------|
| Keep the old values | Old updated time and matched person | ✓ |
| Show the import | Updated by Legacy import at import time | |

---

## Extra topics

Counts first: 31 Completed (all fully paid), 58 In Progress (33 fully paid, 25 owing), 2 Open, 0 deleted. The two old backups have the same checksum. "Completed but unpaid" was moot.

| Option | Description | Selected |
|--------|-------------|----------|
| Live, you review a list | Owner marks really-done orders from a private list | ✓ |
| Fully paid ones as Completed | 33 import as Completed | |
| Keep all 60 live | As first ruled | |

| Option | Description | Selected |
|--------|-------------|----------|
| Use the old dates | Created and status-changed times from old dates, per-row offset for ties | ✓ |
| Use the import time | Everything dated import day | |

| Option | Description | Selected |
|--------|-------------|----------|
| Block until you rule | Any total difference stops the run | ✓ |
| CSPS math wins, note it | Import and report | |

**Live backup, user's free-text answer:** "there are no new records". Recorded as: use the Dec 3 live backup for the preview.

---

## Claude's Discretion

Document layout, read-only restore method, reuse of `tools/Csps.LegacyFitCheck`, how the retired "Garments" value and the `L` number form are proposed, and the format of the private `_local/` lists.

## Deferred Ideas

- Roadmap wording for MIG-05, MIG-06 and Phase 16 criterion 3 (images left out, no new accounts).
- Recategorizing old expenses beyond "Others", by staff later.
