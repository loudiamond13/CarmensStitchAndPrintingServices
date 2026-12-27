# Legacy data mapping

*Created: 2026-12-11T12:24:00-06:00 · Updated: 2026-12-27T00:38:21-06:00*

This page maps the old production database to the CSPS model (MIG-02, success criterion 3). It names tables, columns, rules and the owner rulings behind them. It holds no value, person's name, amount, address or credential. People appear only as "Legacy staff N". The repo is public.

## How to read this map

- **One table per legacy table.** Each has three columns: the legacy column, the CSPS target and the rule. The legacy column names come from `.planning/LEGACY-SCHEMA.md`, which lists every column of all 17 legacy tables.
- **CSPS target.** The CSPS table and column the value goes to, written `Table.Column`. A column that CSPS computes itself and the import never copies says so. A column that has no place in CSPS reads `Not migrated: <reason>`.
- **Rule.** The owner ruling (a D-number from `.planning/phases/15-legacy-discovery-mapping/15-CONTEXT.md`) or the earlier 07.1 ruling that decides the row, and a short note. A number with `17` in front, like 17 D-36, is from `.planning/phases/17-legacy-data-cutover/17-CONTEXT.md` and is newer.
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

`AspNetUsers` has 5 rows. D-09: the import creates no CSPS user, carries over no password and sends no email. The legacy users are read only, to match the person columns of other tables to people who already have CSPS accounts (D-07). The owner makes those accounts by hand before the import (17 D-35). The real pairs stay in a private list in `_local/`. In committed text they are "Legacy staff N". The matching rules are written under People.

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
| `DiscountDate` | `OrderDiscounts.CreatedAtUtc` | D-18 keeps the legacy date, but all 52 are empty, so there is nothing to keep. D-33: the discount takes its order's created time. |
| `UpdateDate` | `OrderDiscounts.UpdatedAtUtc` | D-18 keeps the legacy value. All 52 are empty, so it stays empty. |

**The created time of a discount.** All 52 legacy discounts have no date, and `OrderDiscounts.CreatedAtUtc` must hold a value. Ruled by D-33 (Q3): every discount takes its order's created time, so none is dated after its order. MIG-10 now says the same (D-57).

## Expenses

`Expenses` has 455 rows. One legacy table holds both kinds. `isCompanyExpenses` tells them apart: 189 company expenses (none has an order) and 266 order expenses (each has an order, 0 are without one). Order expenses go to `OrderExpenses`. Company expenses go to `CompanyExpenses`. D-11: all of it counts in money on hand.

| Legacy column | CSPS target | Rule |
|---|---|---|
| `ExpenseId` | `CompanyExpenses.LegacyId` (company expenses only; proposal P6, approved by D-37 and D-51) | P6 is a nullable column with a unique index that only checks rows that have a value. It makes a re-run of the import safe. It is an additive schema change, built in Phase 16. Order expenses keep no legacy id: they import inside their order, and the id only names the row in the reconciliation report. |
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

`MoneyTransfers` has 6 rows. None has a blank side and none has the same person on both sides. The 6 are imported between the people of 17 D-35 (17 D-36), and the reconciliation compares each of them with its old row. Before that, D-36 (Q6) left the 6 out, because both sides of all 6 matched the Legacy holder. Replaced by 17 D-36 (owner, 2026-12-26).

| Legacy column | CSPS target | Rule |
|---|---|---|
| `MoneyTransfersId` | Not migrated: CSPS keeps no old id for a transfer (17 D-36) | A second run knows an old transfer by its created time, so `MoneyTransfers.LegacyId` is not needed (D-51). The private report names a transfer by this id when it differs. |
| `TransferFrom` | `MoneyTransfers.FromUserId` | D-07, D-11 and 17 D-35: the matched account. A side with no matched account stops the run. All 6 values are user names. |
| `TransferTo` | `MoneyTransfers.ToUserId` | D-07 and D-11, as `TransferFrom`. |
| `TransferDate` | `MoneyTransfers.TransferDate` | D-18 and 07.1 D-24: the stored time is read as UTC and the date is the Manila date. All 6 carry a time of day and none falls in the late-day shift. |
| `TransferAmount` | `MoneyTransfers.Amount` | All amounts are above zero, which the CSPS check needs. Two decimals. |
| `TransferBy` | `MoneyTransfers.CreatedById` | D-10 and D-18: the named person, else Legacy import. 1 of 6 has a value and 5 are empty. See Who and when columns. |
| `UpdatedBy` | `MoneyTransfers.UpdatedById` | D-10 and D-18. All 6 are empty. See Who and when columns. |
| `UpdatedDate` | `MoneyTransfers.UpdatedAtUtc` | D-18 keeps the legacy value. All 6 are empty, so it stays empty. |

Two CSPS fields have no legacy column. An imported transfer has no note (`MoneyTransfers.Note` stays empty) and is not a hand-over (`MoneyTransfers.IsHandover` is false).

**How the 6 are saved (17 D-36, 17 D-38).** The created time is the transfer date (D-33). All 6 are saved in one transaction with the closing audit entry, so either all are there or none. No old id is kept. If a run finds only some of them, it stops and adds nothing.

**Holder-only transfers (the state before 17 D-35).** CSPS refuses a transfer whose sender and recipient are the same account (`CK_MoneyTransfers_FromTo_Different`). If two different legacy people both resolve to the Legacy holder, the transfer cannot be imported as it is. The private review found that all 6 do this (4 of the 5 legacy users go to the Legacy holder). The rule for that case is question Q6, written under Money on hand and transfers and Open questions for the owner. Proposal P4 is a `MoneyTransfer` import path with named relaxations.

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

**The done flag.** Ruled by D-40 (Q12): the 2 items with a done flag import, and only the flag is lost and listed in the report (zero loss of order lines).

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
| Legacy staff 1 | Admin | Yes | Admin | email | The matched CSPS Admin |
| Legacy staff 2 | Admin | Yes | Admin | email | The matched CSPS Admin |
| Legacy staff 3 | Company | No | none | none | Legacy holder |
| Legacy staff 4 | Admin | Yes | Admin | email | The matched CSPS Admin |
| Legacy staff 5 | Admin | Yes | Manager | email | The matched CSPS Manager |

- **Result.** 4 matched by email, 0 by user name, 0 by display name, 1 unmatched, 0 ambiguous, 0 role-rule flags and 0 overrides.
- **The owner's confirmation (17 D-35, D-07).** Legacy staff 1, 2, 4 and 5 are matched by email, with no overrides and no overrides file. Legacy staff 3 goes to the Legacy holder. This replaces D-30, where only Legacy staff 5 was matched.
- **The accounts (17 D-35).** The owner makes the three Admin accounts by hand on the Users page, with the same email as in the old system. Legacy staff 3 gets no account. It has no payment, expense or transfer, so no money on hand is touched.
- **Display names (D-08).** Records name people by user name. The 17 staff columns hold 0 display names. Only `Payments.PaidBy` differs: 1 of 155 values matches a display name and 154 match nothing, so it is kept as payment note text and never read as a staff link.
- **Rules the preview used.** The balance preview matched money rows by user name first, then by display name. A value that equals only a legacy email goes to the Legacy holder. A user name held by two legacy users is unresolved and goes to the Legacy holder. The matching also lists inactive or deleted CSPS accounts. Questions Q15 and Q17 ask the owner to confirm these details.

### Money on hand and transfers

- **All legacy money counts (D-11, costly).** Imported payments, order expenses and company expenses count toward the matched staff member's money on hand. Staff balances change at import, and undoing it later means removing the imported records after staff worked from the new balances. No refunds are known.
- **The 6 transfers count for the matched people (17 D-36).** The person who gave the money has less on hand and the person who got it has more. The import and the reconciliation both need an account for each side (17 D-35).
- **Money credited to the Legacy holder never shows (D-11).** The money reader leaves the holder out of every balance, so only a matched person can see imported money. In the preview, with one matched person, no balance changed on the live copy (0 staff). With the four people of 17 D-35 their balances change at import.
- **No opening balances (D-12).** Money on hand counts only recorded records.
- **The preview was reviewed (D-13, D-31).** The owner reviewed the private balance preview and confirmed nothing was recorded in the live system since the Dec 3 backup. The live copy was then dropped. Counts: 1 staff member in the preview, 0 staff whose balance changes, 3 deleted legacy payments left out.
- **Holder-only transfers (Q6).** The 6 legacy transfers have two sides that match different legacy people. Four of the five legacy users go to the Legacy holder, so all 6 transfers have the holder on both sides: 6 skipped and 0 counted in the preview. CSPS refuses a transfer from an account to itself (`CK_MoneyTransfers_FromTo_Different`). Because the holder never shows in a balance, skipping them changes no staff balance. D-11 said the 6 transfers import, so the owner decides in question Q6, and proposal P4 covers the import path. Replaced by 17 D-36 (owner, 2026-12-26): with the people of 17 D-35 no transfer has the holder on a side.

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

1. **Receiver.** `Payments.PaidTo` is matched by D-07 to a CSPS staff member. A blank, unknown or unmatched name goes to the hidden Legacy holder. All 155 values are user names. The result goes to `OrderPayments.ReceivedByUserId`. Of the 5 legacy users, 4 match: Legacy staff 1, 2, 4 and 5 (17 D-35, which replaces D-30).
2. **Exact fields.** The amount, the payment date (the Manila date of the stored time, D-18) and the order link stay exact. The legacy table has no reference column, so no reference is written. The payer text (`Payments.PaidBy`) is kept in the payment note (07.1 D-32).
3. **Method.** Every imported payment gets the method Cash (D-15, costly). The count is question Q11.
4. **Money on hand.** Imported payments count toward the receiver's money on hand (D-11, costly). A payment received by the Legacy holder never shows in a balance.
5. **Who and when.** The created and updated attribution follows D-10 and D-18, as written under Who and when columns.
6. **Reconciliation.** The report covers every payment: the 152 that import and the 3 deleted ones that become notes.

## Paid by and creator attribution (MIG-10)

Every migrated expense gets a Paid by, and every migrated record gets a created and an updated attribution. The source is the verified legacy backup (D-19). No expense or record is dropped or changed (amount, date, category and order link stay exact, except the category rule D-16).

- **Paid by.** `Expenses.PaidBy` is matched by D-07 to a CSPS staff member. A blank, unknown or unmatched name goes to the hidden Legacy holder. All 455 values are user names. The expense counts toward that person's money on hand (D-11). The category is "Others" (D-16).
- **Created by and updated by (D-10).** A legacy name that matches a CSPS staff member is used. Otherwise the record shows "Legacy import", which reuses the Legacy holder record (D-10, settles MIG-10).
- **Created at and updated at (D-05, D-18).** Legacy times are kept, read as UTC. Where a legacy time is empty, D-33 applies: an item or a discount takes its order's created time, and a payment, an expense or a transfer takes its own date. A record gets an updated stamp only when the legacy row has an updated name or time. D-32 sets the order's status-changed time.

| CSPS record | Created by | Created at | Updated by and at |
|---|---|---|---|
| Order | `Orders.CreatedBy`, else Legacy import | `Orders.OrderDate` (D-05) | `Orders.UpdatedBy`; time by D-32 |
| Order item | `OrderItems.CreatedBy`, else Legacy import | `OrderItems.CreatedDate`, else the order's created time (D-33) | `OrderItems.UpdatedBy` and `UpdatedDate` |
| Order payment | `Payments.CreatedBy`, else Legacy import | no legacy column: the payment date (D-33) | `Payments.UpdatedBy` and `UpdatedDate` |
| Order discount | no legacy creator: Legacy import | `Discounts.DiscountDate` (all empty): the order's created time (D-33) | `Discounts.UpdatedBy` and `UpdateDate` |
| Order expense and company expense | no legacy creator: Legacy import | no legacy column: the spent date (D-33) | `Expenses.UpdatedBy` and `UpdatedDate` |
| Money transfer | `MoneyTransfers.TransferBy`, else Legacy import | no legacy column: the transfer date (D-33); the 6 are imported (17 D-36), which replaces D-36 | `MoneyTransfers.UpdatedBy` and `UpdatedDate` |

The reconciliation report covers every expense and every record. Keeping legacy times and creators needs proposals P2 and P3, because the normal save path stamps the current actor and the current clock.

## Proposals

Each proposal says what changes, why, the kind of change and how reversible it is. The owner approved each one (D-46 to D-54; P2 on the condition in D-37), and its `Ruled:` line records the ruling. All are built in Phase 16. None was built in Phase 15 (success criterion 4).

### P1: The audit display accepts the L form of the order number

- What changes: the code that shows audit entries (`AuditChangeLines`) also accepts `ORD-{YYYY}-L{4 or more digits}`. The counter path for new orders stays as it is.
- Why: without it, audit entries for a legacy order lose their order number, and the delete, restore and permanent-delete entries of a legacy order are dropped from the audit view (Pitfall 4). Orders, payments and money are not affected. The three options are written under Order numbers.
- Kind: code (display only).
- Door: reversible.
- Ruled: D-46 (owner, 2026-12-11). Option 1: teach the audit display the L form. Display only; the counter path stays unchanged.

### P2: The save path keeps stamps that an import sets

- What changes: a narrow seam in the record stamp interceptor keeps the created and updated name and time on an added record that an import factory marked as pre-stamped. Request bodies still never reach entities.
- Why: the normal save path stamps every new record with the current actor and the clock, so legacy creators and times (D-05, D-10, D-18) cannot survive without it. It needs a SEC-08 requirement amendment, a security review and new tests next to the existing forged-value tests.
- Kind: code, security-sensitive. Written here as a proposal only, and built only after approval (T-15-39).
- Door: costly after import, because imported data then carries the stamps.
- Ruled: D-47 (owner, 2026-12-11). Approved as written, on the condition that its security review passes before anything is imported (D-37). Costly after import, because imported data then carries the stamps.

### P3: Import attribution on the order snapshot and its children

- What changes: the import snapshot and its child records (items, payments, expenses, discounts) get created and updated name and time fields, set by the import factories.
- Why: the snapshot has no such fields today, so P2 has nothing to keep.
- Kind: domain code.
- Door: reversible before import.
- Ruled: D-48 (owner, 2026-12-11). Approved as written.

### P4: Import paths for money transfers and company expenses

- What changes: `MoneyTransfer.Import` and `CompanyExpense.Import` with named relaxations, as `Order.Import` has. The transfer path skips the balance and active checks and keeps the rule that the two sides differ. The company expense path skips the 30-day future date rule and the active payer and active category checks.
- Why: the normal paths refuse legacy data (Pitfall 5, D-11). With the people pairs as ruled (D-30), all 6 transfers have the Legacy holder on both sides and cannot import as a transfer (question Q6). The company expense path is needed for the 189 company expenses. Replaced by 17 D-36 (owner, 2026-12-26): the 6 transfers use the transfer path.
- Kind: domain code.
- Door: reversible before import.
- Ruled: D-49 (owner, 2026-12-11). Approved as written. The 6 transfers cannot import as a transfer (Q6, D-36), and the company expense path is needed for the 189 company expenses. Replaced by 17 D-36 (owner, 2026-12-26) for the transfers.

### P5: The holder reads "Legacy import" on Recorded by and Last changed by

- What changes: on Recorded by and Last changed by, the Legacy holder id shows "Legacy import". On Received by and Paid by it keeps "Legacy / unassigned".
- Why: D-10 says unknown creators show "Legacy import" and reuses the holder record, so the name lookups would otherwise show the wrong words.
- Kind: UI copy.
- Door: reversible.
- Ruled: D-50 (owner, 2026-12-11). Approved as written.

### P6: A nullable LegacyId on company expenses and money transfers

- What changes: a nullable `LegacyId` column with a unique index that only checks rows that have a value, on `CompanyExpenses` and `MoneyTransfers`. Orders use the unique `L` number. Children save inside their order's transaction.
- Why: MIG-03 and a safe re-run of the import (a second run changes nothing). If the 6 transfers are skipped (question Q6), `MoneyTransfers.LegacyId` is not needed. The 6 are imported now (17 D-36) and it is still not needed, because a second run knows them by their created time.
- Kind: schema.
- Door: an additive schema change. It is nullable and is not a drop, a rename or a lossy change, but it is still a schema change, so it needs the owner's approval. No migration is written in Phase 15.
- Ruled: D-51 (owner, 2026-12-11). Approved as written. If the 6 transfers are skipped (Q6, D-36), `MoneyTransfers.LegacyId` is not needed. An additive schema change; no migration is written in Phase 15. The column was not added for transfers, also not after 17 D-36.

### P7: "Garments" is created and retired by the import step

- What changes: the Phase 16 import looks for a product type named Garments (active or retired). If there is none, it creates it and retires it in the same transaction.
- Why: a seed row would add an entry to every database (dev, E2E and tests), change the model snapshot, and could collide with the unique name if staff already added "Garments". The live copy has no Garments entry, so the import step will create it (D-14).
- Kind: import step.
- Door: reversible.
- Ruled: D-52 (owner, 2026-12-11). Approved as written.

### P8: The seeded Cash and Others entries are reused

- What changes: nothing in code or schema. The import uses the ids of the seeded Cash method, the seeded order expense category Others and the seeded company expense category Others. It creates none of them.
- Why: D-15 and D-16 name these entries. The live copy has all three.
- Kind: mapping.
- Door: reversible.
- Ruled: D-53 (owner, 2026-12-11). Approved as written.

### P9: Deleted payments and discount givers become order-note lines

- What changes: each of the 3 deleted payments and each of the 52 discount givers becomes one line in the order's notes. Proposed forms: `Legacy payment removed: {date}, {amount}, received by {name}, removed by {name}.` and `Legacy discount "{reason}" given by {name}.` A name comes from the D-07 match or reads "Legacy import".
- Why: CSPS payments have no soft delete and discounts have no giver field. D-18 and 07.1 D-35 and D-36 say these facts are kept as notes. The order notes hold 2000 characters. Question Q4 asks where the note goes.
- Kind: mapping.
- Door: reversible before import.
- Ruled: D-54 (owner, 2026-12-11). Approved as written.

### P10: The restores are marked read-only by the database engine

- What changes: `CSPS_Legacy_Restore` and the live-copy restore are set to read-only right after restore, by a tested switch in the restore scripts. Phase 15 itself carries this.
- Why: it adds a layer that refuses writes from any program, not only the discovery tool (SC1). Ruled: D-20 (question Q8, owner, 2026-12-11). The plan cache of the shared LocalDB instance is cleared briefly when the switch runs.
- Kind: script.
- Door: reversible (the switch can be undone with a read-write command).

## Open questions for the owner

Each open question lists Claude's recommendation first and the other options after it. Nothing here is decided for the owner. Q2, Q8 and Q9 were settled by earlier owner rulings, and each shows its ruling. Q1 and Q3 to Q7 and Q10 come from the research. Q11 to Q17 come from the executor review items (plans 15-13 and 15-17 to 15-18, listed in `15-OWNER-REVIEW-ITEMS.md`).

### Q1: The status-changed time and updated time of an order (D-05, D-10)

Ruled: D-32 (owner, 2026-12-11). Chosen: The latest date found on the order's own parts, never earlier than the order date, else the order date.

The legacy `Orders` table has no completion date and no updated date, so "completion, else last update" has no column to read (Pitfall 1). 89 of 91 orders have a part dated after the order.

Recommended: the latest date found on the order's own parts (items, payments, discounts, expenses), never earlier than the order date, else the order date. It is the closest to D-05 that the data allows, and no part is ever dated before its order (0 cases).
Other options: (2) the order's created time, which is simple but shows every order as changed the moment it was made. (3) The import time, which contradicts D-05 and is not recommended.

### Q2: An owing order that is later marked done (D-04)

Ruled: D-29 (owner, 2026-12-11). The owner chose Delivered ("a balance may still be owed") instead of a locked Completed. No order is affected now. D-28 records that no unfinished order was marked done.

### Q3: The created time and updated stamp of a record with no legacy time (D-05, D-18, MIG-10)

Ruled: D-33 (owner, 2026-12-11). Chosen: An item or a discount takes its order's created time. A payment, an expense or a transfer takes its own date. A record gets an updated stamp only when the legacy row has an updated name or time.

All 52 discounts have no date, 197 of 202 items have no created date, and payments, expenses and transfers have no created column at all. MIG-10 says to use the import time when there is no legacy date, while D-05 asks for old dates.

Recommended: an item or a discount takes its order's created time. A payment, an expense or a transfer takes its own date (payment date, spent date, transfer date). A record gets an updated stamp only when the legacy row has an updated name or an updated time. Old records then stay in old time and none is dated before its order.
Other options: (2) use the import time, which is the MIG-10 wording and makes every legacy record look as if it was made on the day of the import.

### Q4: Where the note for a deleted payment or a discount giver goes (D-18, D-35, D-36)

Ruled: D-34 (owner, 2026-12-11). Chosen: A line in the order's notes (proposal P9).

D-18 says a deleted payment's `DeletedBy` goes into that payment's note. CSPS payments have no soft delete and the legacy paid total leaves deleted payments out, so a deleted payment cannot import as a payment without breaking the D-06 comparison.

Recommended: a line in the order's notes (proposal P9). It keeps every fact, and the notes have room (2000 characters).
Other options: (2) put the giver text in the discount reason (100 characters; the longest legacy reason is 24) and keep the deleted payments as order notes only. (3) Drop the giver and deleted-payment details, which is not recommended because it breaks zero loss.

### Q5: Who made the status-history change (07.1 D-37)

Ruled: D-35 (owner, 2026-12-11). Chosen: The matched `Orders.UpdatedBy`, else "Legacy import" (the Legacy holder).

Each order gets one status history row, and the legacy data has no status change record.

Recommended: the matched `Orders.UpdatedBy`, else "Legacy import" (the Legacy holder).
Other options: (2) always "Legacy import". (3) The matched `Orders.CreatedBy`.

### Q6: Transfers whose two sides are both the Legacy holder (D-11, Pitfall 5)

Ruled: D-36 (owner, 2026-12-11). Chosen: Skip the 6 transfers, with a reconciliation note listing each by legacy id. The rows stay in the restored copy and the report. D-12 stays true. Replaced by 17 D-36 (owner, 2026-12-26): the 6 are imported between the people of 17 D-35. D-12 still stays true.

Before 17 D-35: all 6 legacy transfers have the Legacy holder on both sides under the confirmed pairs (D-30), and CSPS refuses a transfer from an account to itself. 6 were skipped and 0 counted in the preview. Staff balances do not change either way (0 staff), because the holder never shows in a balance.

Recommended: skip the 6 with a reconciliation note listing each by legacy id. Nothing is lost: the rows stay in the restored copy and the report. D-12 (no opening balances) stays true.
Other options: (2) import them against a second hidden holder record for unmatched legacy staff. That needs a new hidden record, which touches D-09 and D-10. (3) Add overrides so some legacy staff match CSPS staff and the transfers get two different sides. The owner confirmed no overrides in D-30, so this would reopen that ruling. In the end no override was needed: the accounts of 17 D-35 match by email.

### Q7: P6 and P2 (additive schema and the stamp seam)

Ruled: D-37 (owner, 2026-12-11). Chosen: Approve P6 as written, and approve P2 for Phase 16 on the condition that its security review passes before anything is imported.

P6 adds a nullable `LegacyId` column (additive schema). P2 changes how SEC-08 stamps are kept for imports (security-sensitive).

Recommended: approve P6 as written, and approve P2 for Phase 16 on the condition that its security review passes before anything is imported.
Other options: (2) approve P6 only and reject P2, so legacy records carry import-time stamps, which gives up D-05 and D-10 attribution. (3) Reject P6 and make re-runs safe another way, for example a separate mapping table, which is a bigger schema change.

### Q8: Engine read-only on the restore (P10)

Ruled: D-20 (owner, 2026-12-11). The restores are also marked read-only by the database engine, by a tested switch.

### Q9: The name of the live-copy restore (D-13)

Ruled: D-21 (owner, 2026-12-11). The Dec 3 live copy uses `CSPS_RestoreDrill` with the existing drill script.

### Q10: The roadmap and requirement wording

Ruled: D-38 (owner, 2026-12-11). Chosen: Approve the table as written, every row.

The wording changes are in the table at the end of this map. They are the owner's call, and nothing was edited.

Recommended: approve the table as written, so Phase 16 and 17 match D-01, D-09, D-15, D-16 and D-17.
Other options: (2) approve it row by row. (3) Leave the roadmap and requirement wording as it is and carry the narrowing in the Phase 16 plans only, which leaves the roadmap contradicting D-09 and D-17.

### Q11: The count of payments that get the method Cash (D-15)

Ruled: D-39 (owner, 2026-12-11). Chosen: Cash applies to the 152 payments that import. The 3 deleted payments are not imported as payments, so they need no method.

D-15 says 152 legacy payments import as Cash. The schema record says "Payments with no method: 152" beside a table of 155 rows that has no method column. 152 is 155 minus the 3 deleted payments (the tool counts rows not marked deleted).

Recommended: confirm that Cash applies to the 152 payments that import, and that the 3 deleted ones are not imported as payments, so they need no method.
Other options: (2) import the 3 deleted payments as Cash payments too. All 155 then get a method, but the paid total no longer matches the legacy paid total, and D-06 stops the import, so it is not recommended.

### Q12: The done flag on items (07.1 D-38)

Ruled: D-40 (owner, 2026-12-11). Chosen: Follow the draft mapping. The 2 items import, and only the flag is lost and listed in the report.

The summary of D-38 reads "items with a done flag (2) are dropped", while the 07.1 draft mapping drops only the flag.

Recommended: follow the draft mapping. The 2 items import and only the flag is lost and listed in the report (zero loss of order lines).
Other options: (2) drop the 2 items, which loses order lines. (3) Keep the flag as a note line on the order.

### Q13: The second OrderTypes row

Ruled: D-41 (owner, 2026-12-11). Chosen: Leave it out, so CSPS gets no unused product type.

No order and no item uses it (0 and 0).

Recommended: leave it out, so CSPS gets no unused product type.
Other options: (2) import it as a second retired product type, to keep every legacy list word.

### Q14: The size of the per-row offset for ties (D-05)

Ruled: D-42 (owner, 2026-12-11). Chosen: Leave the size to Phase 16, which tests it with a made-up tie.

D-05 says "a small per-row offset". This copy has 0 tie groups.

Recommended: leave the size to Phase 16, which tests it with a made-up tie.
Other options: (2) the owner names the step now.

### Q15: People matching and deactivated or deleted CSPS accounts (review items 4 and 17)

Ruled: D-43 (owner, 2026-12-11). Chosen: Flag it. The match stays, the private pairs list marks the account as inactive, and the owner confirms it with the pairs.

The matching can propose a legacy user against a deactivated or deleted CSPS account, and the preview can credit one. The live copy has 1 staff member, matched, so nothing changes today.

Recommended: flag it. The match stays, the private pairs list marks the account as inactive, and the owner confirms it with the pairs, as D-30 did.
Other options: (2) skip such accounts, so the legacy user goes to the Legacy holder. (3) Keep matching them without a flag.

### Q16: Edge cases the review figures leave out (review items 7 and 8)

Ruled: D-44 (owner, 2026-12-11). Chosen: The Phase 16 reconciliation reports each of these as its own line.

The totals check counts only stored totals that differ from the computed ones, not an order the import refuses or an order that stores no total. The unfinished list leaves out an order with no date or an unusual status, and shows an unfinished order with no items as owing with a zero balance. This copy has none of these.

Recommended: have the Phase 16 reconciliation report each of these as its own line, so nothing is silent.
Other options: (2) leave the figures as they are.

### Q17: How money rows are matched to people in the preview (review items 15, 16, 18 and 19)

Ruled: D-45 (owner, 2026-12-11). Chosen: Confirmed as the matching rules for the import too.

The preview counts a payment or order expense whose order matches no order (only deleted orders are left out). It counts an expense with no order that is not marked company as an order expense. It matches user name first, then display name, and sends a value that equals only a legacy email to the Legacy holder. A user name held by two legacy users goes to the Legacy holder. This copy has 0 orphan rows and 0 expenses with no order.

Recommended: confirm these as the matching rules for the import too.
Other options: (2) change one or more of them.

### Settled tool rulings and open follow-ups

These change no mapping rule, and none is a new ruling.

- **D-20 and D-21** settle P10, Q8 and Q9.
- **D-22, D-23 and D-25** record that the privacy check names the section and never the value, and add fixed words to the schema facts allow-list.
- **The read-only flag (D-24, D-26, D-27, review item 25).** The engine read-only flag on the legacy restore was found off after some runs, and it was re-applied each time. D-24 says to re-mark and re-check before each real run. D-26 accepts the schema facts file written while the flag was off, because the run's write evidence stayed unchanged. D-27 says to check, re-mark and accept for plan 15-11's runs. The flag changed from yes to no across the review run too, and was re-marked and accepted under D-27. The cause is not confirmed (the likely cause is a LocalDB restart, because programs inside and outside the Claude app keep separate LocalDB settings). That follow-up is open.
- **Garments absent on the live copy.** D-14 and P7 already cover it.
- **Tool-only review items** (1 to 3, 5, 6, 9 to 12, 14, 20, 23 and 24) stay in `15-OWNER-REVIEW-ITEMS.md`.

## Rulings real data stresses

These rulings are settled, and the real data shows where they matter. They are listed so the owner sees them again at approval.

| Ruling | What the real data shows | Where it is handled |
|---|---|---|
| 07 D-22 and 07.1 D-41: import exceptions for the due date and the contact number | All 91 orders have no due date and no contact number, so both exceptions are used on every order. | Orders table, `Order.Import` |
| D-06: totals are computed, any difference blocks | 0 differences on the restored copy and on the live copy. 0 completed orders with a stored balance. 27 unfinished orders owe money. | Totals, Q16 |
| D-01: the `L` order number | All 91 orders carry the `L` form, so the audit display loses their number unless P1 is approved. | Order numbers, P1 |
| D-05, D-10, D-18: legacy creators and times | Every imported record needs them, and the normal save path overwrites them. | P2, P3, Q7 |
| D-07, 17 D-35: matched people | 4 of 5 legacy users match by email. The fifth goes to the Legacy holder and has no payment, expense or transfer. Replaces D-30, where 4 of 5 were unmatched. | People |
| D-11: legacy money counts in money on hand (costly) | The balances of the 4 matched people change at import. The 6 transfers count too. Replaced by 17 D-36 (owner, 2026-12-26): before, the 6 were skipped and 0 balances changed. | Money on hand and transfers, P4, Q6 |
| D-15: Cash (costly) | 155 payments, 152 with no method counted, 3 deleted. | Q11 |
| D-18: dates that keep their legacy value | 52 of 52 discount dates and 197 of 202 item created dates are empty. | Q3 |
| D-04, D-28: marks on unfinished orders | No mark was made, so all 60 unfinished orders stay live (D-03). | Order status and unfinished orders, Q2 |
| D-05: ties | 0 tie groups, so the offset has nothing to separate today. | Dates, Q14 |
| D-14: Garments | The live copy has no Garments entry, which D-14 expects. | Lists, P7 |

## Proposed roadmap and requirement wording

These changes were the owner's call. The owner approved every row as written (D-38). They were applied to `REQUIREMENTS.md` and `ROADMAP.md` in plan 15-14, including the Phase 16 SC2 row, whose current text the file held as two bullets (applied on the owner's go-ahead, D-56). MIG-10's "import time" phrase was also aligned with D-33 (D-57). The "Current text" column shows the text before the edit.

| Where | Current text | Proposed text | Basis |
|---|---|---|---|
| MIG-03 | Approved legacy-only columns (`LegacyId`, legacy order number) are added as nullable via normal migrations | Approved legacy-only columns (`LegacyId` on the tables the approved mapping names, proposal P6) are added as nullable via normal migrations. No legacy order number column is added: each legacy order carries its number in `Orders.Number` (15 D-01). | P6 approval, D-01 |
| MIG-04 | The `tools/Csps.LegacyMigration` ETL is test-driven, idempotent and re-runnable, with `--dry-run`, batched transactions and clear logs. It writes through the domain into the EF-migrated database that already serves CSPS (live since Phase 3), preserving legacy keys and order numbers, and seeds the per-year order counters from them; how they fit with orders staff have already recorded in CSPS is settled at the Phase 16 discuss step | The `tools/Csps.LegacyMigration` ETL is test-driven, idempotent and re-runnable, with `--dry-run`, batched transactions and clear logs. It writes through the domain into the EF-migrated database that already serves CSPS (live since Phase 3), gives each legacy order the number `ORD-{year}-L{id}` (15 D-01) and leaves the per-year order counters untouched. Every legacy order is imported (15 D-02). | D-01, D-02 |
| MIG-05 | Legacy images (if any) are uploaded to Cloudinary with a resumable mapping record | The 3 legacy order images are not migrated (15 D-17). They are listed in the reconciliation report with their legacy order. | D-17 |
| MIG-06 | Legacy user accounts (if any) become profiles. Passwords are not carried over unless verifiably compatible, and users get a "set your password" email at go-live | No legacy account is migrated (15 D-09): no CSPS user, no password and no email. Legacy people are matched to existing CSPS staff (15 D-07, D-08) or to the Legacy / unassigned holder. | D-09 |
| MIG-09 | Every migrated payment gets a Received by (ORD-22) under the rule in the approved `LEGACY-MAPPING.md`, because legacy payments probably name no receiver. Example rules: a designated "Legacy / unassigned" holder that can't sign in, or an owner-chosen staff user. No migrated payment is dropped or changed (amount, date, method, reference and order link stay exact), and MIG-07 reconciliation covers every one. The same ruling says whether migrated payments count toward money on hand (MONEY-01) | Change "(amount, date, method, reference and order link stay exact)" to "(amount, date, reference and order link stay exact, and the method is Cash, 15 D-15)". Add: "The 3 deleted legacy payments are kept as order notes, not as payments (15 D-18, proposal P9). Migrated payments count toward money on hand (15 D-11)." | D-11, D-15, D-18, P9 |
| MIG-10 | Every migrated company expense and order expense gets a Paid by (CEXP-05, ORD-23), and every migrated record gets its SEC-08 attribution, under the rules in the approved `LEGACY-MAPPING.md` (owner, 2026-10-07). A record whose legacy creator is unknown is attributed to a fixed "Legacy import" identity that can't sign in. Its CreatedAt comes from the legacy timestamp where the mapping finds one (converted to UTC), otherwise from the import time. No migrated expense or record is dropped or changed (amount, date, category, description and order link stay exact), and MIG-07 reconciliation covers every one. The OD-15 ruling says who the Paid by is for migrated expenses, whether those expenses count toward money on hand (MONEY-01), and whether a legacy record that names its creator keeps that creator as a migrated user (MIG-06) | Change "(amount, date, category, description and order link stay exact)" to "(amount, date, description and order link stay exact, and the category is Others, 15 D-16)". Replace the last sentence with: "Paid by and creator follow 15 D-07 and D-10. Migrated expenses count toward money on hand (15 D-11). No legacy user is migrated (15 D-09)." The "otherwise from the import time" part follows question Q3. | D-07, D-09, D-10, D-11, D-16, Q3 |
| Phase 16 goal | Every legacy order, payment, discount, expense, image and user in the verified `.bak` is proven to land in the EF-migrated CSPS schema with 100% reconciliation by a timed local dress rehearsal, ready for the Phase 17 import into the database that already serves CSPS. | Every legacy order, payment, discount and expense in the verified `.bak` is proven to land in the EF-migrated CSPS schema with 100% reconciliation by a timed local dress rehearsal, ready for the Phase 17 import into the database that already serves CSPS. The legacy images and users are listed and not migrated (15 D-09, D-17). | D-09, D-17 |
| Phase 16 SC2 | writes through the domain factories, preserving legacy keys and order numbers; seeds the per-year counters so the next new order continues the sequence | writes through the domain factories, giving each legacy order the number `ORD-{year}-L{id}`; leaves the per-year counters untouched (legacy numbers use the `L` form, 15 D-01) | D-01 |
| Phase 16 SC3 | **Images and users.** Legacy images, if any, upload to Cloudinary with a resumable mapping, so an interrupted run resumes without duplicates. Legacy users, if any, become profiles. Their passwords aren't carried over unless verifiably compatible, and they're queued for "set your password" emails at go-live. | **Images and users.** The 3 legacy images and the 5 legacy accounts are not migrated. The reconciliation report lists them (15 D-09, D-17). | D-09, D-17 |
| Phase 16 owner-decision bullets | "Carry legacy dates into the import (D-111, P10-BL-01)...", "Ties in "Newest first" (phase 10 review IN-04)..." and "How imported legacy orders and numbers fit with the orders staff have already recorded in CSPS (order numbers, per-year counters, duplicates), and the name of the local rehearsal database (`CSPS_` prefix)." | Mark the dates, the ties and the order numbers as settled by 15 D-01, D-02 and D-05. The rehearsal database name stays open for the Phase 16 discuss step. | D-01, D-02, D-05 |
| Phase 17 SC3 | **Post-go-live.** After go-live, logs, errors and the key flows (sign-in, order create, payments) are monitored for the agreed period, and migrated users have received their set-password emails. | **Post-go-live.** After go-live, logs, errors and the key flows (sign-in, order create, payments) are monitored for the agreed period. | D-09 |

## Approval

Approved by the owner on 2026-12-11 (D-55).

Every open question and proposal above shows the ruling that settled it (D-20, D-21, D-29 and D-32 to D-54). No import code, migration or schema change existed at approval (success criterion 4). Phase 16 builds the import from this page.
