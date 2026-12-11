# Legacy data mapping

*Created: 2026-12-11T12:24:00-06:00 · Updated: 2026-12-11T13:50:00-06:00*

This page maps the old production database to the CSPS model (MIG-02, success criterion 3). It names tables, columns, rules and the owner rulings behind them. It holds no value, person's name, amount, address or credential. People appear only as "Legacy staff N". The repo is public.

## How to read this map

- **One table per legacy table.** Each has three columns: the legacy column, the CSPS target and the rule. The legacy column names come from `.planning/LEGACY-SCHEMA.md`, which lists every column of all 17 legacy tables.
- **CSPS target.** The CSPS table and column the value goes to, written `Table.Column`. A column that CSPS computes itself and the import never copies says so. A column that has no place in CSPS reads `Not migrated: <reason>`.
- **Rule.** The owner ruling (a D-number from `.planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md`) or the earlier 07.1 ruling that decides the row, and a short note.
- **Order of this page.** The tables come first, then the value rules that apply across tables, then the approval. The value rules include the rulings from the owner's private review of real records (unfinished orders, staff pairs, the balance preview). After them come the Received by and Paid by rules, the proposals, the open questions, the rulings that real data stresses and the proposed wording. Where a row points to a rule, it names the heading that holds it.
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

**Holder-only transfers.** CSPS refuses a transfer whose sender and recipient are the same account (`CK_MoneyTransfers_FromTo_Different`). If two different legacy people both resolve to the Legacy holder, the transfer cannot be imported as it is. The private review found that all 6 do this (4 of the 5 legacy users go to the Legacy holder). The rule for that case is question Q6, written under Money on hand and transfers and Open questions for the owner. Proposal P4 is a `MoneyTransfer` import path with named relaxations.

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

### Order status and unfinished orders

The legacy status words map to CSPS statuses one to one (OD-3, 07 D-01). The restored copy has 91 orders.

| Legacy status | CSPS status | Orders |
|---|---|---|
| Open | Pending | 2 |
| In Progress | In Production | 58 |
| Completed | Completed | 31 |

- **Unfinished orders import as live orders (D-03).** The 60 unfinished orders (58 In Progress and 2 Open) import like any CSPS order. Staff can add payments, change the status and finish them in CSPS, and they count on the dashboard. A fully paid unfinished order stays In Production until staff finish it.
- **The owner's review of the unfinished orders (D-04, D-28).** The owner saw the private list (legacy id, order date, status and balance) and marked no order as done. The marks by legacy id are therefore none, and all 60 stay live under D-03. Of the 60, 33 are fully paid and 27 owe money. The owner's ruling is D-28.
- **An owing order that is later marked done (Q2, D-29).** Completed is a locked end state: staff could never record the rest of the payment. The owner ruled that an owing order marked done takes Delivered ("a balance may still be owed"). No order is affected now, because no mark was made.
- **Completed orders.** 31 orders are Completed. All are fully paid, and none shows a stored balance (0), so no "completed but unpaid" exception is needed.
- **Deleted orders.** 0 orders are marked deleted. If a re-read finds one, it imports as a soft-deleted CSPS order, so nothing is lost (see Deleted records).
- **Status history.** Each order gets one status history row (07.1 D-37). Who made that change is question Q5. The status-changed time is question Q1.
- **What the review list leaves out.** The private unfinished list leaves out an order with no date or with a status other than the three above. This copy has none (every order has a date and one of the three statuses). Question Q16 asks the owner about this edge case.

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
- **Result of the review run (D-13, D-31).** The totals check found 0 differences on the live copy as well. The check counts only stored totals that differ from the computed ones. It does not count an order the import refuses, or an order that stores no total. Question Q16 covers that edge.

### Lists

- **Product type "Garments" (D-14).** All 202 legacy items use the first `OrderTypes` row, "Garments". CSPS gets "Garments" as a retired product type, so old items keep their word and can be filtered, and it never shows in the picker. Proposal P7: the Phase 16 import step creates and retires it, so no seed row is added to every database. The live copy has no Garments entry, which is what D-14 expects. It is consistent with D-14 and raises no new question.
- **The second `OrderTypes` row.** No order and no item uses it (0 and 0). The OrderTypes table above puts the choice to the owner (question Q13).
- **Payment method Cash (D-15, costly).** The legacy table has no method column, so every imported payment takes the seeded method Cash. The rating is costly: it is a guess written into the records and the payment-method reports. The count of payments it applies to is question Q11.
- **Expense category Others (D-16).** All 455 expenses import as "Others": 266 order expenses take the seeded order expense category Others, and 189 company expenses take the seeded company expense category Others. Staff may recategorize later.
- **Reuse of the seeded ids (P8).** The import uses the ids of the seeded Cash and both Others entries. It creates none of them. On the live copy all three exist (Cash: yes, Others for order expenses: yes, Others for company expenses: yes). If staff had added a second entry with the same name, the unique name rule would stop a duplicate.

### People

D-07: a legacy user who is a CSPS staff member today is credited to their CSPS account. Everyone else, and every blank name, goes to the hidden "Legacy / unassigned" holder (07 D-37). D-08: legacy Company maps to CSPS Manager, legacy Employee maps to CSPS Admin, and legacy Admin maps to staff (07.1 D-33). D-09: the import creates no account, carries over no password and sends no email. D-10: "Legacy import" reuses the holder record, so no new hidden record is made.

The five legacy users, numbered by legacy id order and named only by pseudonym (counts and roles only; the real pairs stay in `_local/`):

| Pseudonym | Legacy role | Matched | CSPS role | Matched by | Credited to |
|---|---|---|---|---|---|
| Legacy staff 1 | Admin | No | none | none | Legacy holder |
| Legacy staff 2 | Admin | No | none | none | Legacy holder |
| Legacy staff 3 | Company | No | none | none | Legacy holder |
| Legacy staff 4 | Admin | No | none | none | Legacy holder |
| Legacy staff 5 | Admin | Yes | Manager | email | The matched CSPS Manager |

- **Result.** 1 matched by email, 0 by user name, 0 by display name, 4 unmatched, 0 ambiguous, 0 role-rule flags and 0 overrides.
- **The owner's confirmation (D-30, D-07).** The owner confirmed the pairs with no overrides and no overrides file. Legacy staff 1, 2, 3 and 4 go to the Legacy holder. Legacy staff 5 is matched by email. The ruling is D-30.
- **Display names (D-08).** Records name people by user name. The 17 staff columns hold 0 display names. Only `Payments.PaidBy` differs: 1 of 155 values matches a display name and 154 match nothing, so it is kept as payment note text and never read as a staff link.
- **Rules the preview used.** The balance preview matched money rows by user name first, then by display name. A value that equals only a legacy email goes to the Legacy holder. A user name held by two legacy users is unresolved and goes to the Legacy holder. The matching also lists inactive or deleted CSPS accounts. Questions Q15 and Q17 ask the owner to confirm these details.

### Money on hand and transfers

- **All legacy money counts (D-11, costly).** Imported payments, order expenses and company expenses count toward the matched staff member's money on hand. Staff balances change at import, and undoing it later means removing the imported records after staff worked from the new balances. No refunds are known.
- **Money credited to the Legacy holder never shows (D-11).** The money reader leaves the holder out of every balance, so only a matched person can see imported money. On the live copy no balance changes (0 staff).
- **No opening balances (D-12).** Money on hand counts only recorded records.
- **The preview was reviewed (D-13, D-31).** The owner reviewed the private balance preview and confirmed nothing was recorded in the live system since the Dec 3 backup. The live copy was then dropped. Counts: 1 staff member in the preview, 0 staff whose balance changes, 3 deleted legacy payments left out.
- **Holder-only transfers (Q6).** The 6 legacy transfers have two sides that match different legacy people. Four of the five legacy users go to the Legacy holder, so all 6 transfers have the holder on both sides: 6 skipped and 0 counted in the preview. CSPS refuses a transfer from an account to itself (`CK_MoneyTransfers_FromTo_Different`). Because the holder never shows in a balance, skipping them changes no staff balance. D-11 said the 6 transfers import, so the owner decides in question Q6, and proposal P4 covers the import path.

### Who and when columns

D-18: these 16 columns, left open by 07.1 (D-39), follow D-10. A name that matches a CSPS staff member is used. Otherwise the record shows "Legacy import" (the Legacy holder record). Date columns keep their legacy values, read as UTC (07.1 D-24).

| Legacy column | CSPS target | Rule |
|---|---|---|
| `Orders.CreatedBy` | `Orders.CreatedById` | D-10, D-18. 91 of 91 have a user name. |
| `Orders.UpdatedBy` | `Orders.UpdatedById` | D-10, D-18. 90 have a user name and 1 is blank. |
| `Orders.DeletedBy` | `Orders.DeletedById` | D-18. All 91 are blank. Used only for a deleted order. |
| `OrderItems.CreatedBy` | `OrderItems.CreatedById` | D-10, D-18. 202 of 202 have a user name. |
| `OrderItems.UpdatedBy` | `OrderItems.UpdatedById` | D-10, D-18. All 202 are blank. |
| `OrderItems.CreatedDate` | `OrderItems.CreatedAtUtc` | D-18 keeps the legacy value. 5 of 202 have one. The other 197 follow question Q3. |
| `OrderItems.UpdatedDate` | `OrderItems.UpdatedAtUtc` | D-10, D-18. All 202 are empty. |
| `Payments.CreatedBy` | `OrderPayments.CreatedById` | D-10, D-18. 155 of 155 have a user name. |
| `Payments.UpdatedBy` | `OrderPayments.UpdatedById` | D-10, D-18. 5 have a user name and 150 are blank. |
| `Payments.DeletedBy` | A line in `Orders.Notes` | D-18. 3 have one. A deleted payment is not imported as a payment (P9, question Q4). |
| `Payments.UpdatedDate` | `OrderPayments.UpdatedAtUtc` | D-10, D-18. All 155 are empty. |
| `Discounts.UpdatedBy` | `OrderDiscounts.UpdatedById` | D-10, D-18. All 52 are blank. |
| `Discounts.DiscountDate` | `OrderDiscounts.CreatedAtUtc` | D-18 keeps the legacy value, but all 52 are empty. Question Q3. |
| `Discounts.UpdateDate` | `OrderDiscounts.UpdatedAtUtc` | D-10, D-18. All 52 are empty. |
| `Expenses.UpdatedBy` | `OrderExpenses.UpdatedById` or `CompanyExpenses.UpdatedById` | D-10, D-18. 33 of 455 have a user name. |
| `Expenses.UpdatedDate` | `OrderExpenses.UpdatedAtUtc` or `CompanyExpenses.UpdatedAtUtc` | D-10, D-18. 1 of 455 has one. |

- **Updated time keeps the legacy value (D-10).** Where a legacy updated time exists it is kept. Where it is empty the legacy row was never updated, and question Q3 gives the proposed rule for the updated stamp.
- **Money transfers.** `MoneyTransfers.TransferBy` goes to `MoneyTransfers.CreatedById` (1 of 6 has a value and 5 are blank), `MoneyTransfers.UpdatedBy` to `UpdatedById` (all 6 blank) and `MoneyTransfers.UpdatedDate` to `UpdatedAtUtc` (all 6 empty). `MoneyTransfers.TransferDate` keeps its legacy value as the transfer date. These columns were found after the 16 above were listed. They follow the same rule.
- **Records with no legacy creator column.** Discounts, expenses and a transfer with a blank `TransferBy` have no legacy creator. They show "Legacy import" (D-10, MIG-10). The people rules (D-07) still decide Paid by and the two sides of a transfer.
- **The three "cannot map" columns.** They stay as 07.1 ruled: `OrderItems.IsDone` and `Statuses.StatusCategory` are dropped with a reconciliation note, and `Discounts.DiscountedBy` is kept as a note line (D-18, P9).
- **How the holder reads (P5).** The holder record reads "Legacy / unassigned" on Received by and Paid by. On Recorded by and Last changed by it reads "Legacy import". That is UI copy, proposal P5.

### Deleted records

- **Zero loss.** Nothing is dropped without a record. Every deleted or removed legacy row is listed in the reconciliation report by legacy id.
- **Orders.** 0 are deleted. A deleted one imports as a soft-deleted order, with `Orders.DeletedAtUtc` and `Orders.DeletedById` set from the legacy row (D-18).
- **Payments.** 3 legacy payments are marked deleted. CSPS payments have no soft delete, and the legacy paid total leaves them out, so they are not imported as payments (D-06 would otherwise stop the run). Each is kept as one line in the order's notes: the payment date, the receiver and who removed it (`DeletedBy`, matched by D-07 or "Legacy import"). The proposed wording is in P9 and the question is Q4.
- **Discount givers.** `Discounts.DiscountedBy` is kept as one note line per discount (07.1 D-36, D-18). 52 lines. The order notes hold up to 2000 characters, and the longest legacy note is 12. Phase 16 checks the worst appended length per order in its dry run.

### Images

D-17: the 3 legacy order images are left out of the import and listed in the reconciliation report by legacy id and by the CSPS number of their order (3 orders have images). They sit in the old system's Cloudinary account. Nothing is copied or uploaded, and the image addresses are never written to a committed file. This narrows MIG-05, and the wording change is in the proposed wording below.

## Received by rule (MIG-09)

Every migrated payment gets a receiver. The source is the verified legacy backup (D-19). No payment is dropped or changed, except the 3 deleted ones, which become notes (see Deleted records).

1. **Receiver.** `Payments.PaidTo` is matched by D-07 to a CSPS staff member. A blank, unknown or unmatched name goes to the hidden Legacy holder. All 155 values are user names. The result goes to `OrderPayments.ReceivedByUserId`. Of the 5 legacy users, only Legacy staff 5 matches (D-30).
2. **Exact fields.** The amount, the payment date (the Manila date of the stored time, D-18) and the order link stay exact. The legacy table has no reference column, so no reference is written. The payer text (`Payments.PaidBy`) is kept in the payment note (07.1 D-32).
3. **Method.** Every imported payment gets the method Cash (D-15, costly). The count is question Q11.
4. **Money on hand.** Imported payments count toward the receiver's money on hand (D-11, costly). A payment received by the Legacy holder never shows in a balance.
5. **Who and when.** The created and updated attribution follows D-10 and D-18, as written under Who and when columns.
6. **Reconciliation.** The report covers every payment: the 152 that import and the 3 deleted ones that become notes.

## Paid by and creator attribution (MIG-10)

Every migrated expense gets a Paid by, and every migrated record gets a created and an updated attribution. The source is the verified legacy backup (D-19). No expense or record is dropped or changed (amount, date, category and order link stay exact, except the category rule D-16).

- **Paid by.** `Expenses.PaidBy` is matched by D-07 to a CSPS staff member. A blank, unknown or unmatched name goes to the hidden Legacy holder. All 455 values are user names. The expense counts toward that person's money on hand (D-11). The category is "Others" (D-16).
- **Created by and updated by (D-10).** A legacy name that matches a CSPS staff member is used. Otherwise the record shows "Legacy import", which reuses the Legacy holder record (D-10, settles MIG-10).
- **Created at and updated at (D-05, D-18).** Legacy times are kept, read as UTC. Where a legacy time is empty, the rule is question Q3 (and Q1 for the order's status-changed time).

| CSPS record | Created by | Created at | Updated by and at |
|---|---|---|---|
| Order | `Orders.CreatedBy`, else Legacy import | `Orders.OrderDate` (D-05) | `Orders.UpdatedBy`; time by Q1 |
| Order item | `OrderItems.CreatedBy`, else Legacy import | `OrderItems.CreatedDate`, else Q3 | `OrderItems.UpdatedBy` and `UpdatedDate` |
| Order payment | `Payments.CreatedBy`, else Legacy import | no legacy column: Q3 | `Payments.UpdatedBy` and `UpdatedDate` |
| Order discount | no legacy creator: Legacy import | `Discounts.DiscountDate` (all empty): Q3 | `Discounts.UpdatedBy` and `UpdateDate` |
| Order expense and company expense | no legacy creator: Legacy import | no legacy column: Q3 | `Expenses.UpdatedBy` and `UpdatedDate` |
| Money transfer | `MoneyTransfers.TransferBy`, else Legacy import | no legacy column: Q3 | `MoneyTransfers.UpdatedBy` and `UpdatedDate` |

The reconciliation report covers every expense and every record. Keeping legacy times and creators needs proposals P2 and P3, because the normal save path stamps the current actor and the current clock.

## Approval

Waiting for the owner.

This map is not approved. It holds the table maps, the value rules, the Received by and Paid by rules, the proposals, the open questions and the proposed wording. The owner decides each open question and proposal, and a later step records the rulings and the approval. Until the owner writes a dated approval here, no import code, migration or schema change is written (success criterion 4), and the roadmap and requirement wording stays as it is.
