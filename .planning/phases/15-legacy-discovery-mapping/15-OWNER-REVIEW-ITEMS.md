# Phase 15: items for the owner at the approval gate (plan 15-14)

*Created: 2026-12-11T09:10:00-06:00 · Updated: 2026-12-11T13:45:00-06:00*

Raised by executors in waves 1 to 8. None blocked later plans. Each needs an owner outcome (accept, change, or defer) before approval.

## Security posture

1. **Privacy self-check allow-list (15-08).** Digit-only values under 7 characters and fixed words the facts file prints (table, column, role and heading names) are no longer checked, so harmless stored values like "Other" or "150" do not stop a run.
2. **"Completed" added to the allow-list (15-10).** The plan's fixed line "Completed orders with a stored balance" collides with the stored status "Completed". The executor added it without stopping first.
3. **Cloudinary resource word (15-10).** The fixed word after the cloud name (`image`, `video`, `raw`) is not checked. The cloud name, file names and other path parts still are.

## Behavior choices

4. **People matching ignores deactivated or deleted CSPS accounts (15-17).** A legacy user can be proposed against one. Skip, flag, or keep?
5. **Overrides file format (15-17).** Blank lines and lines starting with `#` or `*` are skipped. Keep or make stricter?
6. **Role words in the review summary (15-17).** If a real name is exactly Admin, Company, Employee or Manager, the summary is refused (fails safe).
7. **Totals differences (15-09, D-06)** count only stored-total mismatches, not orders the import refuses or that store no total.
8. **Unfinished list (15-09)** leaves out orders with no date or a status other than Open, In Progress or Completed. An unfinished order with no items shows as owing with a zero balance.
9. **Model coverage mismatch (15-05)** is reported, not a run failure.
10. **Precision column (15-15)** shows date precision for date types (datetime shows 3).
11. **Lockout counts (15-08)** print both "Lockout set" and "Lockout enabled".

## Other

12. **Commit trailers.** Executor commits name `Claude Sonnet 5.5` (the model that did the work), not `Claude Opus 5.5`. Not rewritten.
13. **Audit display and the L-form order number (15-03).** Not checked whether `AuditChangeLines.cs` shows `ORD-YYYY-L####` correctly (RESEARCH P1).
14. **Composite foreign keys (15-06)** are paired by column position. That is exact for the single-column links in the legacy database.

## Balance preview choices (15-18)

15. **Orphan money rows.** A payment or order expense whose order matches no order is still counted. Only orders marked deleted are left out.
16. **Expense with no order** that is not marked company counts as an order expense.
17. **Inactive staff.** The preview lists every account the ledger reader returns, including inactive or soft-deleted staff, and can credit them.
18. **Matching money rows to people.** User name first, then display name. A value that equals only the legacy Email goes to the Legacy holder.
19. **Shared user name.** A user name held by two legacy users is unresolved and goes to the Legacy holder. It does not fall through to the display name rule.

## Runbook wording (15-12)

20. **Runbook text changed to pass the new privacy fact.** The LocalDB instance name became "the default LocalDB instance" and the preflight path became relative.

## Schema record (15-12)

21. **Payments with no method: 152** while the Payments table has 155 rows and no method column. The doc states both and does not explain the gap. Plan 15-13 should check it before D-15 is relied on.
22. **Payments.PaidBy:** 154 of 155 values match no account. The doc advises not to read it as a staff link without a check. Executor reading, not a ruling.
23. **"Manila day shift"** is explained as a stored time of 16:00 or later (the tool's constant).
24. **Privacy refusal message (D-22).** `review` and the older fit check also name the section now (`...the summary held a personal value in section '<heading>'...`). The runbook does not mention this yet.
25. **Read-only flag lost on LocalDB restart (D-24, D-26).** Cause not confirmed. Must close before plan 15-11's real runs.
