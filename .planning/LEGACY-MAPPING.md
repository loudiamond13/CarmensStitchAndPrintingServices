# Legacy data mapping

*Created: 2026-12-11T12:24:00-06:00 · Updated: 2026-12-11T12:24:00-06:00*

This page maps the old production database to the CSPS model (MIG-02, success criterion 3). It names tables, columns, rules and the owner rulings behind them. It holds no value, person's name, amount, address or credential. People appear only as "Legacy staff N". The repo is public.

## How to read this map

- **One table per legacy table.** Each has three columns: the legacy column, the CSPS target and the rule. The legacy column names come from `.planning/LEGACY-SCHEMA.md`, which lists every column of all 17 legacy tables.
- **CSPS target.** The CSPS table and column the value goes to, written `Table.Column`. A column that CSPS computes itself and the import never copies says so. A column that has no place in CSPS reads `Not migrated: <reason>`.
- **Rule.** The owner ruling (a D-number from `.planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md`) or the earlier 07.1 ruling that decides the row, and a short note.
- **Order of this page.** The tables come first, then the value rules that apply across tables, then the approval. Rules that need the owner's private review of real records (unfinished orders, staff pairs, the balance preview) are added in a later step, before the owner is asked to approve. Where a row points to such a rule, it says which heading will hold it.
- **Proposals and questions.** Anything that needs the owner's choice is written as a proposal with its options, the recommended one first. Nothing here decides for the owner.
- **Counts.** Counts come from the schema record. They are counts only.

## Scope and gate

- **What is mapped.** All 17 tables of the restored legacy database (`CSPS_Legacy_Restore`), 988 rows, every column. Each column ends up in a CSPS target or in `Not migrated:` with a reason.
- **What this page is not.** It is not the import. The import, the reconciliation report and the dress rehearsal belong to Phase 16. The run on the live database belongs to Phase 17.
- **The gate (success criterion 4).** No import code, no migration and no schema change is written until the owner approves this page with a dated entry in the Approval section. Phase 16 builds the import from the approved page.
- **No decision made here.** Every owner ruling used below was made earlier and is cited by its number. Anything not yet ruled is a proposal.

## AspNetRoleClaims

`AspNetRoleClaims` has 0 rows. Nothing is carried over.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `Id` | Not migrated: the table is empty and no role is carried over | D-09: no account, role link or credential is carried over. |
| `RoleId` | Not migrated: the table is empty and no role is carried over | D-09: no account, role link or credential is carried over. |
| `ClaimType` | Not migrated: the table is empty and no role is carried over | D-09: no account, role link or credential is carried over. |
| `ClaimValue` | Not migrated: the table is empty and no role is carried over | D-09: no account, role link or credential is carried over. |

## AspNetRoles

`AspNetRoles` has 4 rows. No role is created in CSPS. The role names are read only, to apply the matching rule of D-08.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `Id` | Not migrated: no role record is created | D-08, D-09: CSPS has its own roles. The legacy id is only the link from a user to a role name. |
| `Name` | Not migrated: read only to match people | D-08: Company maps to CSPS Manager, Employee maps to CSPS Admin, and Admin maps to staff (07.1 D-33). The matching itself is written under People. |
| `NormalizedName` | Not migrated: derived from `Name` | Nothing to carry over. |
| `ConcurrencyStamp` | Not migrated: secret column, never read | D-09. The schema record counts it as present or missing only. |

## AspNetUserClaims

`AspNetUserClaims` has 0 rows. Nothing is carried over.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `Id` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `UserId` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `ClaimType` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `ClaimValue` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |

## AspNetUserLogins

`AspNetUserLogins` has 0 rows. Nothing is carried over.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `LoginProvider` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `ProviderKey` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `ProviderDisplayName` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `UserId` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |

## AspNetUserRoles

`AspNetUserRoles` has 5 rows. They are read to find each legacy user's role. No link row is created.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `UserId` | Not migrated: read only to match people | D-08, D-09: the role of a legacy user decides how that person is matched to a CSPS account. No account or role link is created. |
| `RoleId` | Not migrated: read only to match people | D-08, as `UserId`. |

## AspNetUserTokens

`AspNetUserTokens` has 0 rows. Nothing is carried over.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `UserId` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `LoginProvider` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `Name` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |
| `Value` | Not migrated: the table is empty and no account is carried over | D-09: no account, role link or credential is carried over. |

## AspNetUsers

`AspNetUsers` has 5 rows. D-09: the import creates no CSPS user, carries over no password and sends no email. The legacy users are read only, to match the person columns of other tables to people who already have CSPS accounts (D-07). The real pairs stay in a private list in `_local/`. In committed text they are "Legacy staff N". The matching rules are written under People.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `Id` | Not migrated: no account is created | D-09. The legacy id is only the link from a role to a user. |
| `UserName` | Not migrated: read only to match people | D-07, D-08: the person columns of the other tables hold a user name or nothing. The match is by user name. The value is never written to a committed file. |
| `NormalizedUserName` | Not migrated: derived from `UserName` | Nothing to carry over. |
| `Email` | Not migrated: read only to match people | D-07: used to match a legacy user to a CSPS account. D-09: no email is carried over and none is sent. |
| `NormalizedEmail` | Not migrated: derived from `Email` | Nothing to carry over. |
| `EmailConfirmed` | Not migrated: sign-in state of an account that is not carried over | D-09. |
| `PasswordHash` | Not migrated: a password is never copied | D-09. The column is secret: only its null count was read. |
| `SecurityStamp` | Not migrated: secret column, never read | D-09. |
| `ConcurrencyStamp` | Not migrated: secret column, never read | D-09. |
| `PhoneNumber` | Not migrated: empty on all 5 accounts, and no account is carried over | D-09. |
| `PhoneNumberConfirmed` | Not migrated: sign-in state of an account that is not carried over | D-09. |
| `TwoFactorEnabled` | Not migrated: sign-in state of an account that is not carried over | D-09. No account has it on. |
| `LockoutEnd` | Not migrated: sign-in state of an account that is not carried over | D-09. No account has a lockout set. |
| `LockoutEnabled` | Not migrated: sign-in state of an account that is not carried over | D-09. |
| `AccessFailedCount` | Not migrated: sign-in state of an account that is not carried over | D-09. |
| `CodeSentAt` | Not migrated: a one-time sign-in code state | D-09. |
| `LoginVerificationCode` | Not migrated: secret column, never read | D-09. |
| `FirstName` | Not migrated: read only to check for display-name matches | D-08 asked whether records name people by display name. The schema record answers it: all person columns hold user names or nothing, except `Payments.PaidBy`, which is text for the payment note. No CSPS target. |
| `LastName` | Not migrated: read only to check for display-name matches | D-08, as `FirstName`. |

## Discounts

`Discounts` has 52 rows. Every legacy discount becomes one CSPS order discount (C-1: many discounts per order). All amounts are above zero, which the CSPS check on the discount value needs.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `OrderDiscountId` | Not migrated: CSPS makes its own id | The legacy id is used only to name the row in the reconciliation report. |
| `OrderId` | `OrderDiscounts.OrderId` | The CSPS order built from the legacy order. Children import inside their order. |
| `Description` | `OrderDiscounts.Reason` | Trimmed. The CSPS limit is 100 characters and the longest legacy text is 24. Two have a space at an edge. |
| `Amount` | `OrderDiscounts.Value`, with `OrderDiscounts.Kind` set to Fixed | 07.1 draft mapping: a legacy discount is a fixed amount. Money is kept to two decimals (0 values have more). |
| `DiscountedBy` | `Orders.Notes` (one appended line per discount) | 07.1 D-36 and D-18: CSPS keeps no giver field, so the giver is kept as a note. The name comes from the D-07 match or "Legacy import". The exact wording is proposal P9. |
| `UpdatedBy` | `OrderDiscounts.UpdatedById` | D-10 and D-18. All 52 are empty. See Who and when columns. |
| `DiscountDate` | `OrderDiscounts.CreatedAtUtc` | D-18 keeps the legacy date, but all 52 are empty, so there is nothing to keep. See the question below. |
| `UpdateDate` | `OrderDiscounts.UpdatedAtUtc` | D-18 keeps the legacy value. All 52 are empty, so it stays empty. |

**Open question: the created time of a discount.** All 52 legacy discounts have no date, and `OrderDiscounts.CreatedAtUtc` must hold a value. MIG-10 says to use the import time when there is no legacy date, and D-05 asks for old dates elsewhere. Options, recommended first:

1. **Use the order's created time (recommended).** Every discount is dated with its own order, so none is ever dated after the order and old records stay in old time.
2. **Use the import time.** This is what the MIG-10 wording says. Every legacy discount would then look as if it was made on the day of the import.

## Expenses

`Expenses` has 455 rows. One legacy table holds both kinds. `isCompanyExpenses` tells them apart: 189 company expenses (none has an order) and 266 order expenses (each has an order, 0 are without one). Order expenses go to `OrderExpenses`. Company expenses go to `CompanyExpenses`. D-11: all of it counts in money on hand.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `ExpenseId` | `CompanyExpenses.LegacyId` (company expenses only; proposal P6, not yet approved) | P6 is a nullable column with a unique index that only checks rows that have a value. It makes a re-run of the import safe. It is a schema change, so it needs the owner's approval. Order expenses keep no legacy id: they import inside their order, and the id only names the row in the reconciliation report. |
| `OrderId` | `OrderExpenses.OrderId` (order expenses only) | The CSPS order built from the legacy order. A company expense has none. |
| `Description` | `OrderExpenses.Description` or `CompanyExpenses.Description` | Trimmed. The CSPS limit is 200 characters and the longest legacy text is 33. 41 have a space at an edge. |
| `SpentDate` | `OrderExpenses.ExpenseDate` or `CompanyExpenses.ExpenseDate` | D-18 and 07.1 D-24: the stored time is read as UTC and the date is the Manila date. All 455 have a date, and 147 fall in the late-day shift to the next Manila day. |
| `isCompanyExpenses` | Not migrated as a column: it chooses the table, `CompanyExpenses` (true) or `OrderExpenses` (false) | 07.1 draft mapping. The 189 company expenses never become part of an order. |
| `Amount` | `OrderExpenses.Amount` or `CompanyExpenses.Amount` | All amounts are above zero, which the CSPS check needs. Money is kept to two decimals (0 values have more). |
| `PaidBy` | `OrderExpenses.PaidByUserId` or `CompanyExpenses.PaidByUserId` | D-07: a legacy user who is a CSPS staff member today is credited to their CSPS account. Unknown, blank and unmatched names go to the hidden Legacy / unassigned holder. All 455 values are user names. D-11: the amount counts in that person's money on hand. |
| `UpdatedBy` | `OrderExpenses.UpdatedById` or `CompanyExpenses.UpdatedById` | D-10 and D-18. 33 of 455 have a value. See Who and when columns. |
| `UpdatedDate` | `OrderExpenses.UpdatedAtUtc` or `CompanyExpenses.UpdatedAtUtc` | D-18 keeps the legacy value. 1 of 455 has one. See Who and when columns. |

Two CSPS fields have no legacy column:

- **Category.** D-16: all 455 expenses import as "Others", with no further sorting. Order expenses use the seeded order expense category Others. Company expenses use the seeded company expense category Others. Staff may recategorize later with the normal edit screens.
- **Company expense import.** `CompanyExpense` can only be created through the normal path, which refuses a date more than 30 days ahead, an inactive payer and an inactive category. Proposal P4 adds an import path with named relaxations, as `Order.Import` has. It is written in full under Proposals.

## MoneyTransfers

`MoneyTransfers` has 6 rows. D-11: the 6 legacy transfers import as CSPS transfers, with the two sides matched by D-07. None has a blank side and none has the same person on both sides.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `MoneyTransfersId` | `MoneyTransfers.LegacyId` (proposal P6, not yet approved) | P6 as for company expenses: a nullable column with a unique index that only checks rows that have a value, for a safe re-run. It needs the owner's approval. |
| `TransferFrom` | `MoneyTransfers.FromUserId` | D-07 and D-11: matched to a CSPS staff member, else the Legacy holder. All 6 values are user names. |
| `TransferTo` | `MoneyTransfers.ToUserId` | D-07 and D-11, as `TransferFrom`. |
| `TransferDate` | `MoneyTransfers.TransferDate` | D-18 and 07.1 D-24: the stored time is read as UTC and the date is the Manila date. All 6 carry a time of day and none falls in the late-day shift. |
| `TransferAmount` | `MoneyTransfers.Amount` | All amounts are above zero, which the CSPS check needs. Two decimals. |
| `TransferBy` | `MoneyTransfers.CreatedById` | D-10 and D-18. 1 of 6 has a value and 5 are empty. See Who and when columns. |
| `UpdatedBy` | `MoneyTransfers.UpdatedById` | D-10 and D-18. All 6 are empty. See Who and when columns. |
| `UpdatedDate` | `MoneyTransfers.UpdatedAtUtc` | D-18 keeps the legacy value. All 6 are empty, so it stays empty. |

Two CSPS fields have no legacy column. `MoneyTransfers.Note` stays empty and `MoneyTransfers.IsHandover` is false.

**Held for the private review.** CSPS refuses a transfer whose sender and recipient are the same account (`CK_MoneyTransfers_FromTo_Different`). If two different legacy people both resolve to the Legacy holder, the transfer cannot be imported as it is, and the holder's money never shows in any balance. How many of the 6 do this is known only after the private people review. The rule for that case, and proposal P4 (a `MoneyTransfer` import path with named relaxations), are written before approval.

## OrderImages

`OrderImages` has 3 rows. D-17: the 3 images are left out of the import and listed in the reconciliation report. They sit in the old system's Cloudinary account. This narrows MIG-05, and the roadmap wording is amended in planning.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `ImageId` | Not migrated: images are left out (D-17) | Listed in the reconciliation report by legacy id. |
| `OrderId` | Not migrated: images are left out (D-17) | The report names the order of each image by its CSPS order number. |
| `ImageUrl` | Not migrated: images are left out (D-17) | The address points at the old system's image account, so it is never written to a committed file. |
| `PublicId` | Not migrated: images are left out (D-17) | The old account's image id. Nothing is copied or uploaded. |

## OrderItems

`OrderItems` has 202 rows. Every legacy item becomes one CSPS order item.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `OrderItemId` | Not migrated: CSPS makes its own id | The legacy id is used only to name the row in the reconciliation report. |
| `OrderId` | `OrderItems.OrderId` | The CSPS order built from the legacy order. |
| `Description` | `OrderItems.Description` | Trimmed. The CSPS limit is 200 characters and the longest legacy text is 28. 5 have a space at an edge. |
| `Quantity` | `OrderItems.Quantity` | As stored. None is negative or zero. |
| `Price` | `OrderItems.UnitPrice` | As stored, to two decimals. CSPS computes `OrderItems.LineTotal` as quantity times unit price. |
| `IsDone` | Not migrated: CSPS items have no done flag | 07.1 D-38 and D-18: the flag is dropped and each item that has it (2) is listed in the reconciliation report. The item itself still imports. See the note below. |
| `CreatedBy` | `OrderItems.CreatedById` | D-10 and D-18. See Who and when columns. |
| `UpdatedBy` | `OrderItems.UpdatedById` | D-10 and D-18. All 202 are empty. |
| `UpdatedDate` | `OrderItems.UpdatedAtUtc` | D-18 keeps the legacy value. All 202 are empty, so it stays empty. |
| `CreatedDate` | `OrderItems.CreatedAtUtc` | D-18 keeps the legacy value. 5 of 202 have one and 197 are empty. The rule for an empty value is written under Who and when columns. |

Three CSPS fields have no legacy column:

- **Product type.** D-14: every item takes the retired product type "Garments", so old items keep their word and can be filtered, but it never shows in the picker.
- **Size or variant.** `OrderItems.SizeVariant` stays empty.
- **Position.** `OrderItems.Position` follows the legacy id order within the order.

**To confirm: the done flag.** The 15-CONTEXT summary of D-38 reads "items with a done flag (2) are dropped", while the 07.1 draft mapping drops only the flag. This map follows the draft mapping, so the 2 items import and only the flag is lost (zero loss of order lines). If the owner means the items themselves, say so at approval.

## OrderTypes

`OrderTypes` has 2 rows. The first is the one every order and item uses (D-14, "Garments"). No order and no item uses the second.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `OrderTypeId` | Not migrated: used only to find the product type word | Matched by value from `Orders.OrderTypeId`, because the schema declares no link. |
| `OrderTypeName` | `ProductTypes.Name`, as a retired entry (the first row only) | D-14: "Garments" is added as a retired product type. The CSPS limit is 40 characters and the longest legacy name is 8. Proposal P7: the Phase 16 import step creates and retires it, instead of a seed row that every database would get. |

**The second row.** It holds no data that any record uses (0 orders, 0 items). Options, recommended first:

1. **Leave it out (recommended).** Nothing refers to it, so nothing is lost, and CSPS gets no unused product type.
2. **Import it as a second retired product type.** Keeps every legacy list word, at the cost of an entry nobody uses.

## Orders

One row per legacy `Orders` column (15). Legacy orders are 91 in the restored copy: none deleted, and every one has an order date, a name, an order type and a status.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `OrderId` | `Orders.Number` | D-01: the number is built as `ORD-{Manila year of OrderDate}-L{OrderId, 4 digits or more}`. The legacy id is not kept in a column of its own, because the number holds it. See Order numbers. |
| `OrderName` | `Orders.CustomerName` | Trimmed. Two names carry a space at an edge. The CSPS limit is 100 characters and the longest legacy name is 43. |
| `OrderDate` | `Orders.CreatedAtUtc` and `Orders.OrderDate` | D-05: the created time is the legacy order date, read as UTC (07.1 D-24). `Orders.OrderDate` is the same moment as a Manila date. Orders that share a created time get a small per-row offset. See Dates. |
| `TotalAmount` | Not migrated: CSPS computes `Orders.Total` from the items and discounts | D-06: the stored figure is compared with the computed one, never copied. Any difference stops the import. See Totals. |
| `Note` | `Orders.Notes` | Trimmed. An empty note means none. Two orders have none. The CSPS limit is 2000 characters and the longest legacy note is 12. Notes for deleted payments and discount givers are added to this field by a later rule (see Payments and Discounts). |
| `CreatedBy` | `Orders.CreatedById` | D-10 and D-18: a name that matches a CSPS staff member is used, otherwise the Legacy holder, shown as "Legacy import". The rule is written under Who and when columns. |
| `UpdatedBy` | `Orders.UpdatedById` | D-10 and D-18, as `CreatedBy`. One order has none. The legacy `Orders` table has no updated date, so the updated time rule is written under Who and when columns. |
| `DeletedBy` | `Orders.DeletedById` | D-18. It is empty on all 91 orders. A deleted order would import as a soft-deleted order (zero loss). See Who and when columns and Deleted records. |
| `IsDeleted` | `Orders.DeletedAtUtc` (set only for a deleted order) | No legacy order is marked deleted. If a re-read finds one, it imports as a soft-deleted CSPS order, so nothing is lost (15-CONTEXT facts, 2026-12-10). |
| `PaidAmount` | Not migrated: CSPS computes `Orders.PaidTotal` from the payments | D-06: compared, never copied. The legacy figure leaves out deleted payments (07.1 draft mapping). See Totals. |
| `TotalDiscount` | Not migrated: CSPS computes `Orders.DiscountTotal` from the discounts | D-06: compared, never copied. See Totals. |
| `TotalBalance` | Not migrated: CSPS computes `Orders.Balance` | D-06: compared, never copied. The old "open orders summary" subtracted discounts twice, so old profit figures are not a reference. See Totals. |
| `TotalExpenses` | Not migrated: CSPS computes `Orders.ExpensesTotal` from the order expenses | D-06: compared, never copied. See Totals. |
| `OrderTypeId` | `OrderItems.ProductTypeId` of every item of the order, through `OrderTypes` | The id has no declared link, so it is matched by value to `OrderTypes.OrderTypeId`. D-14: every legacy item takes the retired product type "Garments". CSPS has no product type on the order itself. See the OrderTypes table above. |
| `StatusId` | `Orders.Status` and one `OrderStatusChanges` row | Matched by value to `Statuses.StatusId`. OD-3: Open is Pending, In Progress is In Production, Completed is Completed. D-37 (07.1): one status history row per order. The owner's marks on unfinished orders (D-04) decide which unfinished orders import as Completed. Those rules are written under Order status and unfinished orders. |

## Payments

`Payments` has 155 rows, of which 3 are marked deleted. CSPS payments have no soft delete, so the 152 payments that are not deleted become CSPS payments, and the 3 deleted ones do not (see below). D-11: imported payments count in the receiver's money on hand.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `PaymentId` | Not migrated: CSPS makes its own id | The legacy id is used only to name the row in the reconciliation report. |
| `OrderId` | `OrderPayments.OrderId` | The CSPS order built from the legacy order. |
| `PaymentDate` | `OrderPayments.PaymentDate` | D-18 and 07.1 D-24: the stored time is read as UTC and the date is the Manila date. All 155 carry a time of day, and 27 fall in the late-day shift. |
| `PaidBy` | `OrderPayments.Notes` | 07.1 D-32: the payer text, trimmed, is kept in the payment notes. The CSPS limit is 500 characters and the longest legacy text is 17. 154 of 155 values match no staff account, so this is text and never a staff link. |
| `CreatedBy` | `OrderPayments.CreatedById` | D-10 and D-18. See Who and when columns. |
| `UpdatedBy` | `OrderPayments.UpdatedById` | D-10 and D-18. 5 of 155 have a value. See Who and when columns. |
| `DeletedBy` | `Orders.Notes` (a line for each deleted payment) | D-18 and 07.1 D-35: the name goes into the note of the deleted payment. 3 payments have one. See the deleted payments below. |
| `IsDeleted` | `Orders.Notes` (a line for each deleted payment) | 07.1 D-35: a deleted payment is kept as a note, not as a payment. CSPS payments have no soft delete, and the legacy paid total leaves them out (07.1 draft mapping). The exact wording is proposal P9. |
| `Amount` | `OrderPayments.Amount` | All amounts are above zero, which the CSPS check needs. Two decimals. |
| `PaidTo` | `OrderPayments.ReceivedByUserId` | D-07: the receiver, matched to a CSPS staff member, else the Legacy holder. All 155 values are user names. D-11: the amount counts in that person's money on hand. |
| `UpdatedDate` | `OrderPayments.UpdatedAtUtc` | D-18 keeps the legacy value. All 155 are empty, so it stays empty. |

**Payment method.** The legacy table has no method column. D-15: the payments that import with no method are imported as **Cash**, the seeded method. D-15 and the schema record count these as 152.

**About the count 152 (open item from plan 15-12).** The schema record says "Payments with no method: 152" beside a table of 155 rows that has no method column. Both are true. Every one of the 155 payments lacks a method, because the column does not exist. The 152 is the number of payments that are not marked deleted, 155 minus the 3 deleted ones (the tool counts rows where the deleted flag is not set). So 152 is the count of payments that will import. This reading needs one confirmation from the owner. Options, recommended first:

1. **Confirm: Cash applies to the 152 payments that import (recommended).** The 3 deleted payments are not imported as payments (see below), so they need no method. This matches D-15 as written.
2. **Import the 3 deleted payments as Cash payments too.** Then all 155 get a method, but the order's paid total would no longer match the legacy paid total, which leaves them out. Under D-06 that difference stops the import, so it is not recommended.

**Deleted payments.** The 3 deleted payments are not imported as payments. Each is recorded as a note on its order, naming the payment date, the receiver and who removed it. D-18 says the name goes into "that payment's note", and CSPS payments have no soft delete, so the note sits on the order instead. This is proposal P9, written in full under Proposals. The same order note also holds the discount giver lines.

## Statuses

`Statuses` has 3 rows. A legacy order is matched to its status by value (`Orders.StatusId`), because the schema declares no link.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `StatusId` | Not migrated: used only to find the status word | Matched by value from `Orders.StatusId`. |
| `StatusName` | `Orders.Status` | OD-3: Open is Pending, In Progress is In Production and Completed is Completed (07 D-01, 07.1 draft mapping). The rules for the owner's marks on unfinished orders (D-04) are written under Order status and unfinished orders. |
| `StatusCategory` | Not migrated: CSPS statuses have no category | 07.1 draft mapping, kept by D-18: dropped with a reconciliation note. |

## __EFMigrationsHistory

`__EFMigrationsHistory` has 5 rows. It is the old application's own record of the migrations it ran.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `MigrationId` | Not migrated: the old application's own bookkeeping | CSPS builds its schema from its own migrations and never from a backup (Prime Directive 11). |
| `ProductVersion` | Not migrated: the old application's own bookkeeping | As `MigrationId`. |

## Value rules

Rules that apply to a whole group of rows. Each cites its owner ruling.

### Order numbers

D-01: each legacy order gets the number `ORD-{year}-L{legacy OrderId, 4 digits}`. The year is the Manila year of the legacy order date. For example, legacy order 42 dated in Manila in 2025 becomes `ORD-2025-L0042`. An id of five digits keeps all its digits (`ORD-2025-L12345`).

**What the CSPS code does with this form** (checked in plan 15-03, with tests; no change to `src/` was needed):

- **It fits and stays unique.** The number column holds up to 32 ASCII characters (`OrderNumber.MaxLength`) and has a unique index. The longest form, with a five-digit id, is 15 characters.
- **Import accepts it.** `OrderImportRules.Default` keeps `KeepLegacyNumber` on, so the import stores a number in any format up to 32 characters. The test `TrialImportTests.ALegacyNumberImportsAndLiftsNoYearCounter` imports two such orders into a real trial database with no "invalid number" and no "counter lifted" finding.
- **No counter moves.** The number allocator reads a number only if it parses as `ORD-{YYYY}-{NNNN}`. The letter L makes the legacy form fail to parse, so every per-year counter stays as it is and new orders keep their own sequence. This is exactly what D-01 asks for.
- **The year follows Manila time.** A stored time of 15:59:59 UTC on 31 December gives the old year and 16:00:00 gives the new one (`DraftMappingTests.TheYearFollowsTheManilaDateAtTheNewYearBoundary`). In the restored copy, 31 of the 91 order dates fall in that late-day shift.
- **No duplicate check (D-02).** The owner confirmed that staff have not re-entered any legacy order in CSPS by hand, so all 91 import. Two legacy orders with the same name and date both import, with different numbers (`DraftMappingTests.TwoOrdersWithTheSameNameAndDateBothMap`).

**Proposal P1: the audit display does not know the L form.** The code that shows audit entries (`AuditChangeLines`) reads an order number only when it parses as `ORD-{YYYY}-{NNNN}`. For a legacy order, audit entries lose their order number, and the delete, restore and permanent-delete entries of a legacy order are dropped from the audit view. Orders, payments and money are not affected. This change is not made now, because the gate forbids code before approval. It is written in full under Proposals when the map is completed. Options, recommended first:

1. **Teach the audit display the L form (recommended).** Phase 16 adds a display-only check that also accepts `ORD-{YYYY}-L{4 or more digits}`. The counter path stays unchanged. Why: it keeps D-01 as ruled and the audit view complete, and it can be undone.
2. **Leave the audit display as it is.** Legacy orders show no number in audit entries. Cheapest, but a Manager cannot trace a change to a legacy order by number.
3. **Reopen D-01 and use a digits-only number form.** Not recommended: D-01 is a one-way door, because the numbers are written into records and shown to staff and customers.

### Dates

- **Created time (D-05).** The created time of an order is its legacy order date. Stored times are read as UTC and shown in Manila time (07.1 D-24). All 91 order dates carry a time of day. `Orders.OrderDate`, the CSPS order date, is the Manila date of that same moment.
- **Ties (D-05).** Orders that share an exact created time get a small per-row offset in import order, so newest-first sorting stays stable (this settles the phase 10 IN-04 tie question). In the restored copy no two orders share an order date (0 groups), so the rule has nothing to separate today. It stays in case the live copy has ties. The size of the offset is a Phase 16 detail.
- **Status-changed time (D-05) needs a derived rule.** D-05 says "the best legacy date (completion, else last update)". The legacy `Orders` table has neither a completion date nor an updated date, so there is no column to read. Proposal: take the latest date found on the order's own parts (item created and updated dates, payment dates and updated dates, discount updated dates, expense dates and updated dates), never earlier than the order date, and use the order date if there is none. In the restored copy, 89 of 91 orders have a part dated after the order. Options, recommended first:
  1. **Latest part date (recommended).** It is the closest to "completion, else last update" that the data allows, and no part is ever dated before its order (0 cases).
  2. **The order's created time.** Simple, but every imported order then shows "status changed" at the moment it was made, even a completed one.
  3. **The import time.** Not recommended: it contradicts D-05, which asks for old dates.
- **Other dates.** Payment, expense and transfer dates keep their legacy values (D-18), read as UTC and shown as Manila dates. Discounts have no date at all (52 of 52 are empty), so they need a rule of their own, which is written with the other date rules for child rows.

### Totals

- **CSPS always computes (D-06).** For every legacy order, CSPS computes the subtotal, discount total, total, paid total, balance and expenses total from the order's imported parts. It never copies the legacy `TotalAmount`, `PaidAmount`, `TotalDiscount`, `TotalBalance` or `TotalExpenses`.
- **Any difference blocks.** If a stored legacy figure differs from the computed one, the real run stops and lists that order, by legacy id only, for the owner to rule on. It does not import around the difference. The report never prints an amount into a committed file.
- **Evidence so far.** The 07.1 fit check found no such difference. In the restored copy, no money value in any table has more than two decimal places, no money value is negative, and no completed order still shows a stored balance (0). The legacy columns hold four decimals (`money`), which CSPS stores at two (`decimal(18,2)`).
- **Old profit is not a reference.** The old "open orders summary" subtracted discounts twice (D-06). CSPS profit is computed afresh.
- **Zero loss.** The stored legacy figures stay in the restored copy and the reconciliation report, so a comparison can always be repeated.

## Approval

Waiting for the owner.

This map is not approved. It holds the table maps and the order rules only. The remaining rules, proposals and open questions are added before the owner is asked to approve. Until the owner writes a dated approval here, no import code, migration or schema change is written (success criterion 4), and the roadmap and requirement wording stays as it is.
