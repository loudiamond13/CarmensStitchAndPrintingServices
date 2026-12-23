---
phase: 16-legacy-data-import
plan: 37
created: "2026-12-23T08:38:56-06:00"
updated: "2026-12-23T09:20:34-06:00"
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

## Settled afterwards

- The owner ran reconcile again on 2026-12-23: Result: pass, `text.trimmed` 55, Transformed 104. Signed off (16 D-133).
- The wording is approved, and names ending in a single or curly quotation mark are refused too (16 D-134).

## Deviations

- The plan was written and run inline after the verification, not by subagents.
