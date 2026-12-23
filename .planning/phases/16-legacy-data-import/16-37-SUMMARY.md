---
phase: 16-legacy-data-import
plan: 37
created: "2026-12-23T08:38:56-06:00"
updated: "2026-12-23T08:38:56-06:00"
status: complete
key-decisions: []
---

# 16-37 summary: the reconcile compares payment notes, and the wave 19 review fixes

The verification found that the reconcile never compared payment notes, where the import keeps the old payer text. A lost or changed note would have passed, and 5 trimmed payer texts were missing from the report. The import itself was correct and is unchanged.

- **Payment notes:** the reconcile reads each note and compares it with the old payer text, per order. Eight test cases failed first, then passed.
- **Review warnings:** the amount check sees amounts in a comma list and ignores guids in database names. The rehearsal script checks the length of the Manager values. The npm exception reasons are rewritten from the installed versions.
- **Restore script:** a failure line now shows the first SQL error in the chain. Tried against an unreachable reserved address: the old form showed only "No such host is known".
- **Review notes:** the scanner, the facts and the harness are tightened as the findings ask.

## Checks

Results are in `16-REVIEW.md`, "Wave 19 fixes".

## Still open

- The committed reconciliation summary still shows the old counts. The owner step P16-BL-04 replaces it. Expected: `text.trimmed` 55 and Transformed 104, with Result: pass.
- IN18-05 (which names are refused) and the new sentence about 100 characters are in P16-BL-01.

## Deviations

- The plan was written and run inline after the verification, not by subagents.
