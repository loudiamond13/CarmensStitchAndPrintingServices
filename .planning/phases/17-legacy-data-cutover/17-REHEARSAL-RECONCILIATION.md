# Legacy reconciliation summary
*Created: 2026-12-24T07:54:51-06:00 · Updated: 2026-12-27T10:33:59-06:00*

This file holds counts only. It has no amounts, names, emails or order numbers (16 D-09, D-11). The full report is private.

Result: pass
Database: rehearsal

## Counts per entity

| Entity | Legacy | CSPS | Explained | Unexplained |
|---|---|---|---|---|
| Orders | 91 | 91 | 0 | 0 |
| Order items | 202 | 202 | 0 | 0 |
| Payments | 155 | 152 | 3 | 0 |
| Discounts | 52 | 52 | 0 | 0 |
| Order expenses | 266 | 266 | 0 | 0 |
| Company expenses | 189 | 189 | 0 | 0 |
| Money transfers | 6 | 6 | 0 | 0 |
| Order images | 3 | 0 | 3 | 0 |
| User accounts | 5 | not measured | 5 | 0 |
| Order types | 2 | 1 | 1 | 0 |
| Item done flags | 2 | not measured | 2 | 0 |
| Status categories | 3 | not measured | 3 | 0 |

## Explained classes

| Class | Ruling | Rows |
|---|---|---|
| payments-deleted-as-notes | 15 D-34 | 3 |
| images-left-out | 15 D-17 | 3 |
| users-not-imported | 15 D-09 | 5 |
| order-type-unused | 15 D-41 | 1 |
| item-done-flag-dropped | 15 D-40 | 2 |
| status-category-dropped | 15 D-18 | 3 |

## Sums

| Sum | Result |
|---|---|
| Items | match |
| Payments kept | match |
| Discounts | match |
| Order expenses | match |
| Company expenses | match |
| Money transfers | match |

## Rows

| Outcome | Rows |
|---|---|
| Orders compared | 91 |
| Orders matching | 91 |
| Orders differing | 0 |
| Transformed | 104 |
| Skipped | 17 |
| Rejected | 0 |

Order rows: 91 orders compared, 0 differ.

People and times: 958 records compared, 0 differences.

Money on hand: 4 people compared, 0 differences.

## Transformed by reason

| Reason | Rows |
|---|---|
| notes.lines-added | 49 |
| text.trimmed | 55 |

## Rejected by area

| Area | Rows |
|---|---|

## Rounding to two decimals

| Entity | Normalized | Changed |
|---|---|---|
| Order items | 202 | 0 |
| Payments | 155 | 0 |
| Discounts | 52 | 0 |
| Order expenses | 266 | 0 |
| Company expenses | 189 | 0 |
| Money transfers | 6 | 0 |
