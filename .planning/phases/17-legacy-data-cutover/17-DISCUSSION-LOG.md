# Phase 17: Legacy Data Cutover - Discussion Log

*Created: 2026-12-23T18:02:03-06:00 · Updated: 2026-12-23T18:02:56-06:00*

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md. This log preserves the alternatives considered.

**Date:** 2026-12-23
**Phase:** 17-legacy-data-cutover
**Areas discussed:** Cutover day, Automatic backups, Undo and point of no return, Checks and watching after

(R) marks the option Claude recommended.

## Cutover day

| Question | Options | Owner's choice |
|---|---|---|
| Time slot | Night in Manila, 3 hours (R) / Weekend, 3 hours / Any time you are free | Any time you are free |
| Holding page | Whole site paused (R) / Keep the site open | Whole site paused |
| Deploy the new version | A few days before (R) / On the day, after the import / On the day, before the import | A few days before |
| Staff accounts | After sign-off (R) / Before the import | After sign-off |

## Automatic backups

| Question | Options | Owner's first choice |
|---|---|---|
| Way | PC fetches a copy (R) / Site makes a copy on the host / By hand, with a reminder | PC fetches a copy |
| How often | Daily (R) / Weekly / Monthly | Weekly |
| Keep | 14 recent + 6 monthly (R) / Last 14 / Last 3 | Last 14 |
| If it fails | Message on the PC (R) / Notice in the admin / Log file | Message on the PC |
| Timing | Before the import (R) / Soon after go-live | Before the import |

**All five were then replaced.** Owner: "we can ignore back up I will manually get a back up from the host every month"

## Undo and point of no return

The owner first sent the backup message instead of answering. Asked again in the closing summary, the owner said "yes to all four", which takes every (R) option (D-10 to D-13).

| Question | Options |
|---|---|
| Point of no return | When you accept the samples (R) / When the holding page comes down / When staff enter the first new order |
| Practise the undo | Once, before the import (R) / Ask the host how it works |
| If the import fails | One resume, then undo (R) / Undo at the first problem / Fix on the spot |
| Keep the legacy backup | 1 year, then ask (R) / 10 years / 90 days |

## Checks and watching after

| Question | Options | Owner's choice |
|---|---|---|
| Samples | 10 mixed orders (R) / 5 you choose / All 91 | 10 mixed orders |
| Last changed by, status changed time | Yes, both (R) / Only what was planned | Yes, both |
| Watch period | 2 weeks (R) / 1 week / 30 days | 2 weeks |
| Who watches | Owner, with a checklist (R) / Only when staff report a problem | Owner, with a checklist |

## Claude's Discretion

Runbook layout, the watch checklist, and how the 10 sample orders are picked.

## Deferred Ideas

Automatic backups (declined for now). Removing the import tool (16 D-34).
