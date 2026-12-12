# Legacy database schema record

*Created: 2026-12-11T12:15:00-06:00 · Updated: 2026-12-12T09:10:00-06:00*

This page records the whole legacy database as it was restored for Phase 15 (MIG-01, success criterion 2). It holds counts and schema names only. It holds no value, name, amount, address or credential.

## How this record was made

- **Source.** The old production backup, `_local/legacy-20261006.bak`, taken on 2026-10-06. Its SHA-256 starts with `c9100fb0a39086fc` and matches the Phase 3 receipt (D-19). The file never leaves `_local/`.
- **Restore.** The backup was restored once as `CSPS_Legacy_Restore` on the default LocalDB instance, with `Restore-LegacyReceipt.ps1`. Nothing else on that instance was touched. No other database was created, changed or dropped.
- **Run.** The `schema` verb of the legacy tool read the restore on 2026-12-11 and wrote a counts-only facts file. This page is written from that one file. No second run was made for it (D-26).
- **Read-only layers.** The tool reads through one read-only transaction that is never committed. It refuses every write statement. It counts the tables, rows and index updates before and after, and fails the run if they differ.
- **The engine read-only flag (D-20).** The restore is also marked read-only by the database engine, so that any program is refused a write, not only this tool. During this run that flag was found off, because it is lost when the LocalDB instance restarts. The tool's own read-only layers held: its write evidence says `unchanged`, so no row, table or index changed. The flag was applied again afterwards. Every later run checks it first and stops if it is off (D-24). The owner accepted this run's facts on those grounds (D-26).
- **Counts only.** Before it writes, the tool checks its own text against every value stored in the restore, and refuses to write the file if any real value would appear in it. This run passed that check.

## Database

- **Name:** `CSPS_Legacy_Restore`, on the default LocalDB instance.
- **Tables:** 17.
- **Total rows:** 988.
- **Compatibility level:** 150.
- **Write evidence:** unchanged. The counts before and after the run were equal.
- **Engine read-only flag at the time of the run:** off (see the section above). It is on again now, and every run checks it before it starts.
- **Model coverage:** 0 unknown tables, 0 unknown columns, 0 missing columns. The tool's model of the legacy database matches the restore exactly.

## Tables

The row count of each table at the time of the run.

| Table | Rows |
|---|---|
| AspNetRoleClaims | 0 |
| AspNetRoles | 4 |
| AspNetUserClaims | 0 |
| AspNetUserLogins | 0 |
| AspNetUserRoles | 5 |
| AspNetUserTokens | 0 |
| AspNetUsers | 5 |
| Discounts | 52 |
| Expenses | 455 |
| MoneyTransfers | 6 |
| OrderImages | 3 |
| OrderItems | 202 |
| OrderTypes | 2 |
| Orders | 91 |
| Payments | 155 |
| Statuses | 3 |
| __EFMigrationsHistory | 5 |

## Columns

One table per legacy table, in the order the database stores the columns. Type is the SQL Server type. Null says whether the column accepts a missing value. Length is a number of characters, and `max` means no limit. Precision and scale describe numbers and dates. Money columns hold four decimal places in the old database.

### AspNetRoleClaims

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | Id | int | no |  | 10 | 0 |
| 2 | RoleId | nvarchar | no | 450 |  |  |
| 3 | ClaimType | nvarchar | yes | max |  |  |
| 4 | ClaimValue | nvarchar | yes | max |  |  |

### AspNetRoles

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | Id | nvarchar | no | 450 |  |  |
| 2 | Name | nvarchar | yes | 256 |  |  |
| 3 | NormalizedName | nvarchar | yes | 256 |  |  |
| 4 | ConcurrencyStamp | nvarchar | yes | max |  |  |

### AspNetUserClaims

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | Id | int | no |  | 10 | 0 |
| 2 | UserId | nvarchar | no | 450 |  |  |
| 3 | ClaimType | nvarchar | yes | max |  |  |
| 4 | ClaimValue | nvarchar | yes | max |  |  |

### AspNetUserLogins

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | LoginProvider | nvarchar | no | 128 |  |  |
| 2 | ProviderKey | nvarchar | no | 128 |  |  |
| 3 | ProviderDisplayName | nvarchar | yes | max |  |  |
| 4 | UserId | nvarchar | no | 450 |  |  |

### AspNetUserRoles

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | UserId | nvarchar | no | 450 |  |  |
| 2 | RoleId | nvarchar | no | 450 |  |  |

### AspNetUserTokens

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | UserId | nvarchar | no | 450 |  |  |
| 2 | LoginProvider | nvarchar | no | 128 |  |  |
| 3 | Name | nvarchar | no | 128 |  |  |
| 4 | Value | nvarchar | yes | max |  |  |

### AspNetUsers

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | Id | nvarchar | no | 450 |  |  |
| 2 | UserName | nvarchar | yes | 256 |  |  |
| 3 | NormalizedUserName | nvarchar | yes | 256 |  |  |
| 4 | Email | nvarchar | yes | 256 |  |  |
| 5 | NormalizedEmail | nvarchar | yes | 256 |  |  |
| 6 | EmailConfirmed | bit | no |  |  |  |
| 7 | PasswordHash | nvarchar | yes | max |  |  |
| 8 | SecurityStamp | nvarchar | yes | max |  |  |
| 9 | ConcurrencyStamp | nvarchar | yes | max |  |  |
| 10 | PhoneNumber | nvarchar | yes | max |  |  |
| 11 | PhoneNumberConfirmed | bit | no |  |  |  |
| 12 | TwoFactorEnabled | bit | no |  |  |  |
| 13 | LockoutEnd | datetimeoffset | yes |  | 7 |  |
| 14 | LockoutEnabled | bit | no |  |  |  |
| 15 | AccessFailedCount | int | no |  | 10 | 0 |
| 16 | CodeSentAt | datetime2 | yes |  | 7 |  |
| 17 | LoginVerificationCode | nvarchar | yes | max |  |  |
| 18 | FirstName | nvarchar | no | max |  |  |
| 19 | LastName | nvarchar | no | max |  |  |

### Discounts

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | OrderDiscountId | int | no |  | 10 | 0 |
| 2 | OrderId | int | no |  | 10 | 0 |
| 3 | Description | nvarchar | no | 100 |  |  |
| 4 | Amount | money | no |  | 19 | 4 |
| 5 | DiscountedBy | nvarchar | no | 30 |  |  |
| 6 | UpdatedBy | nvarchar | yes | 30 |  |  |
| 7 | DiscountDate | datetime | yes |  | 3 |  |
| 8 | UpdateDate | datetime | yes |  | 3 |  |

### Expenses

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | ExpenseId | int | no |  | 10 | 0 |
| 2 | OrderId | int | yes |  | 10 | 0 |
| 3 | Description | nvarchar | no | 100 |  |  |
| 4 | SpentDate | datetime | yes |  | 3 |  |
| 5 | isCompanyExpenses | bit | no |  |  |  |
| 6 | Amount | money | no |  | 19 | 4 |
| 7 | PaidBy | nvarchar | no | 50 |  |  |
| 8 | UpdatedBy | nvarchar | yes | 50 |  |  |
| 9 | UpdatedDate | datetime | yes |  | 3 |  |

### MoneyTransfers

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | MoneyTransfersId | int | no |  | 10 | 0 |
| 2 | TransferFrom | nvarchar | no | 50 |  |  |
| 3 | TransferTo | nvarchar | no | 50 |  |  |
| 4 | TransferDate | datetime | no |  | 3 |  |
| 5 | TransferAmount | money | no |  | 19 | 4 |
| 6 | TransferBy | nvarchar | yes | 50 |  |  |
| 7 | UpdatedBy | nvarchar | yes | 50 |  |  |
| 8 | UpdatedDate | datetime | yes |  | 3 |  |

### OrderImages

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | ImageId | int | no |  | 10 | 0 |
| 2 | OrderId | int | no |  | 10 | 0 |
| 3 | ImageUrl | nvarchar | yes | 400 |  |  |
| 4 | PublicId | nvarchar | yes | 200 |  |  |

### OrderItems

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | OrderItemId | int | no |  | 10 | 0 |
| 2 | OrderId | int | no |  | 10 | 0 |
| 3 | Description | nvarchar | no | 100 |  |  |
| 4 | Quantity | int | no |  | 10 | 0 |
| 5 | Price | money | no |  | 19 | 4 |
| 6 | IsDone | bit | yes |  |  |  |
| 7 | CreatedBy | nvarchar | no | 50 |  |  |
| 8 | UpdatedBy | nvarchar | yes | 50 |  |  |
| 9 | UpdatedDate | datetime | yes |  | 3 |  |
| 10 | CreatedDate | datetime | yes |  | 3 |  |

### OrderTypes

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | OrderTypeId | int | no |  | 10 | 0 |
| 2 | OrderTypeName | nvarchar | yes | 50 |  |  |

### Orders

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | OrderId | int | no |  | 10 | 0 |
| 2 | OrderName | nvarchar | yes | 100 |  |  |
| 3 | OrderDate | datetime | yes |  | 3 |  |
| 4 | TotalAmount | money | yes |  | 19 | 4 |
| 5 | Note | nvarchar | yes | 100 |  |  |
| 6 | CreatedBy | nvarchar | yes | 50 |  |  |
| 7 | UpdatedBy | nvarchar | yes | 50 |  |  |
| 8 | DeletedBy | nvarchar | yes | 50 |  |  |
| 9 | IsDeleted | bit | yes |  |  |  |
| 10 | PaidAmount | money | no |  | 19 | 4 |
| 11 | TotalDiscount | money | no |  | 19 | 4 |
| 12 | TotalBalance | money | no |  | 19 | 4 |
| 13 | TotalExpenses | money | no |  | 19 | 4 |
| 14 | OrderTypeId | int | yes |  | 10 | 0 |
| 15 | StatusId | int | yes |  | 10 | 0 |

### Payments

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | PaymentId | int | no |  | 10 | 0 |
| 2 | OrderId | int | no |  | 10 | 0 |
| 3 | PaymentDate | datetime | no |  | 3 |  |
| 4 | PaidBy | nvarchar | yes | 30 |  |  |
| 5 | CreatedBy | nvarchar | no | 50 |  |  |
| 6 | UpdatedBy | nvarchar | yes | 50 |  |  |
| 7 | DeletedBy | nvarchar | yes | 50 |  |  |
| 8 | IsDeleted | bit | yes |  |  |  |
| 9 | Amount | money | no |  | 19 | 4 |
| 10 | PaidTo | nvarchar | no | 50 |  |  |
| 11 | UpdatedDate | datetime | yes |  | 3 |  |

### Statuses

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | StatusId | int | no |  | 10 | 0 |
| 2 | StatusName | nvarchar | yes | 30 |  |  |
| 3 | StatusCategory | nvarchar | yes | 50 |  |  |

### __EFMigrationsHistory

| # | Column | Type | Null | Length | Precision | Scale |
|---|---|---|---|---|---|---|
| 1 | MigrationId | nvarchar | no | 150 |  |  |
| 2 | ProductVersion | nvarchar | no | 32 |  |  |

## Keys and links

The old database declares these keys and links. A link reads `Column -> Table.Column`, then its delete rule. `CASCADE` removes the child rows with the parent. `NO ACTION` refuses to delete a parent that still has children. `none` means the table declares nothing of that kind.

| Table | Primary key | Foreign keys | Unique indexes |
|---|---|---|---|
| AspNetRoleClaims | Id | RoleId -> AspNetRoles.Id (CASCADE) | none |
| AspNetRoles | Id | none | RoleNameIndex (NormalizedName) |
| AspNetUserClaims | Id | UserId -> AspNetUsers.Id (CASCADE) | none |
| AspNetUserLogins | LoginProvider, ProviderKey | UserId -> AspNetUsers.Id (CASCADE) | none |
| AspNetUserRoles | UserId, RoleId | RoleId -> AspNetRoles.Id (CASCADE); UserId -> AspNetUsers.Id (CASCADE) | none |
| AspNetUserTokens | UserId, LoginProvider, Name | UserId -> AspNetUsers.Id (CASCADE) | none |
| AspNetUsers | Id | none | UserNameIndex (NormalizedUserName) |
| Discounts | OrderDiscountId | OrderId -> Orders.OrderId (NO ACTION) | none |
| Expenses | ExpenseId | OrderId -> Orders.OrderId (NO ACTION) | none |
| MoneyTransfers | MoneyTransfersId | none | none |
| OrderImages | ImageId | OrderId -> Orders.OrderId (NO ACTION) | none |
| OrderItems | OrderItemId | OrderId -> Orders.OrderId (NO ACTION) | none |
| OrderTypes | OrderTypeId | none | none |
| Orders | OrderId | none | none |
| Payments | PaymentId | OrderId -> Orders.OrderId (NO ACTION) | none |
| Statuses | StatusId | none | none |
| __EFMigrationsHistory | MigrationId | none | none |

Two id columns have no declared link: `Orders.OrderTypeId` and `Orders.StatusId`. The map has to match them by value, `OrderTypeId` to `OrderTypes.OrderTypeId` and `StatusId` to `Statuses.StatusId`. All 91 orders carry both ids (no missing values, see Value shapes).

The five child tables (OrderItems, Payments, Discounts, OrderImages and Expenses) all link to Orders by `OrderId`. An expense may have no order: 189 expense rows have none, and they are the company expenses. MoneyTransfers, OrderTypes and Statuses stand alone.

The person columns (who created, paid, updated, deleted, discounted or transferred) hold plain text. They have no link to the user table, so the map has to match them by text. See People in records.

## Other objects

The restore holds 2 stored procedures, 0 views, 0 functions and 0 triggers.

- Procedure: `OpenOrdersSummary`
- Procedure: `OverAllPrintExpenses`

They are old report queries. This record holds their names only. The tool did not run them.

## Value shapes

One table per legacy table. It holds counts, never values. How to read the columns:

- **Kind** is how the tool read the column: whole number, decimal, text, yes or no, or date.
- **Rows** is the row count. **Nulls** counts missing values. **Blanks** counts empty text.
- **Longest** is the longest text, in characters. **Edge spaces** counts text that starts or ends with a space.
- **>2 decimals** counts money values with more than two decimal places. **Negative** and **Zero** count negative and zero numbers.
- **Time part** counts dates that carry a time of day. **Manila day shift** counts dates whose stored time is 16:00 or later, so the day in Manila time is the next day (stored times are read as UTC, 07.1 D-24). **Years** is the first and last year seen.
- **True** counts the yes values of a yes or no column.
- An empty cell means the count does not apply to that kind of column.
- A secret column (a password hash, stamp, code or token) shows its null count only. Its values were never read.
- A table with 0 rows shows 0 in every count.

### AspNetRoleClaims

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Id | int | 0 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| RoleId | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| ClaimType | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| ClaimValue | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |

### AspNetRoles

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Id | text | 4 | 0 | 0 | 36 | 0 |  |  |  |  |  |  |  |
| Name | text | 4 | 0 | 0 | 8 | 0 |  |  |  |  |  |  |  |
| NormalizedName | text | 4 | 0 | 0 | 8 | 0 |  |  |  |  |  |  |  |
| ConcurrencyStamp | secret (secret column: null count only) | 4 | 4 |  |  |  |  |  |  |  |  |  |  |

### AspNetUserClaims

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Id | int | 0 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| UserId | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| ClaimType | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| ClaimValue | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |

### AspNetUserLogins

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| LoginProvider | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| ProviderKey | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| ProviderDisplayName | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| UserId | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |

### AspNetUserRoles

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| UserId | text | 5 | 0 | 0 | 36 | 0 |  |  |  |  |  |  |  |
| RoleId | text | 5 | 0 | 0 | 36 | 0 |  |  |  |  |  |  |  |

### AspNetUserTokens

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| UserId | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| LoginProvider | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| Name | text | 0 | 0 | 0 |  | 0 |  |  |  |  |  |  |  |
| Value | secret (secret column: null count only) | 0 | 0 |  |  |  |  |  |  |  |  |  |  |

### AspNetUsers

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Id | text | 5 | 0 | 0 | 36 | 0 |  |  |  |  |  |  |  |
| UserName | text | 5 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| NormalizedUserName | text | 5 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| Email | text | 5 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| NormalizedEmail | text | 5 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| EmailConfirmed | bool | 5 | 0 |  |  |  |  |  |  |  |  |  | 5 |
| PasswordHash | secret (secret column: null count only) | 5 | 0 |  |  |  |  |  |  |  |  |  |  |
| SecurityStamp | secret (secret column: null count only) | 5 | 0 |  |  |  |  |  |  |  |  |  |  |
| ConcurrencyStamp | secret (secret column: null count only) | 5 | 0 |  |  |  |  |  |  |  |  |  |  |
| PhoneNumber | text | 5 | 5 | 0 |  | 0 |  |  |  |  |  |  |  |
| PhoneNumberConfirmed | bool | 5 | 0 |  |  |  |  |  |  |  |  |  | 0 |
| TwoFactorEnabled | bool | 5 | 0 |  |  |  |  |  |  |  |  |  | 0 |
| LockoutEnd | datetimeoffset | 5 | 5 |  |  |  |  |  |  |  |  |  |  |
| LockoutEnabled | bool | 5 | 0 |  |  |  |  |  |  |  |  |  | 5 |
| AccessFailedCount | int | 5 | 0 |  |  |  |  | 0 | 5 |  |  |  |  |
| CodeSentAt | datetime | 5 | 4 |  |  |  |  |  |  | 1 | 0 | 2025-2025 |  |
| LoginVerificationCode | secret (secret column: null count only) | 5 | 4 |  |  |  |  |  |  |  |  |  |  |
| FirstName | text | 5 | 0 | 0 | 6 | 0 |  |  |  |  |  |  |  |
| LastName | text | 5 | 0 | 0 | 9 | 0 |  |  |  |  |  |  |  |

### Discounts

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| OrderDiscountId | int | 52 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderId | int | 52 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| Description | text | 52 | 0 | 0 | 24 | 2 |  |  |  |  |  |  |  |
| Amount | decimal | 52 | 0 |  |  |  | 0 | 0 | 0 |  |  |  |  |
| DiscountedBy | text (person column) | 52 | 0 | 0 | 22 | 0 |  |  |  |  |  |  |  |
| UpdatedBy | text (person column) | 52 | 52 | 0 |  | 0 |  |  |  |  |  |  |  |
| DiscountDate | datetime | 52 | 52 |  |  |  |  |  |  | 0 | 0 |  |  |
| UpdateDate | datetime | 52 | 52 |  |  |  |  |  |  | 0 | 0 |  |  |

### Expenses

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ExpenseId | int | 455 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderId | int | 455 | 189 |  |  |  |  | 0 | 0 |  |  |  |  |
| Description | text | 455 | 0 | 0 | 33 | 41 |  |  |  |  |  |  |  |
| SpentDate | datetime | 455 | 0 |  |  |  |  |  |  | 455 | 147 | 2025-2026 |  |
| isCompanyExpenses | bool | 455 | 0 |  |  |  |  |  |  |  |  |  | 189 |
| Amount | decimal | 455 | 0 |  |  |  | 0 | 0 | 0 |  |  |  |  |
| PaidBy | text (person column) | 455 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| UpdatedBy | text (person column) | 455 | 422 | 0 | 21 | 0 |  |  |  |  |  |  |  |
| UpdatedDate | datetime | 455 | 454 |  |  |  |  |  |  | 1 | 0 | 2026-2026 |  |

### MoneyTransfers

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| MoneyTransfersId | int | 6 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| TransferFrom | text (person column) | 6 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| TransferTo | text (person column) | 6 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| TransferDate | datetime | 6 | 0 |  |  |  |  |  |  | 6 | 0 | 2025-2025 |  |
| TransferAmount | decimal | 6 | 0 |  |  |  | 0 | 0 | 0 |  |  |  |  |
| TransferBy | text (person column) | 6 | 5 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| UpdatedBy | text (person column) | 6 | 6 | 0 |  | 0 |  |  |  |  |  |  |  |
| UpdatedDate | datetime | 6 | 6 |  |  |  |  |  |  | 0 | 0 |  |  |

### OrderImages

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ImageId | int | 3 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderId | int | 3 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| ImageUrl | text | 3 | 0 | 0 | 91 | 0 |  |  |  |  |  |  |  |
| PublicId | text | 3 | 0 | 0 | 25 | 0 |  |  |  |  |  |  |  |

### OrderItems

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| OrderItemId | int | 202 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderId | int | 202 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| Description | text | 202 | 0 | 0 | 28 | 5 |  |  |  |  |  |  |  |
| Quantity | int | 202 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| Price | decimal | 202 | 0 |  |  |  | 0 | 0 | 0 |  |  |  |  |
| IsDone | bool | 202 | 0 |  |  |  |  |  |  |  |  |  | 2 |
| CreatedBy | text (person column) | 202 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| UpdatedBy | text (person column) | 202 | 202 | 0 |  | 0 |  |  |  |  |  |  |  |
| UpdatedDate | datetime | 202 | 202 |  |  |  |  |  |  | 0 | 0 |  |  |
| CreatedDate | datetime | 202 | 197 |  |  |  |  |  |  | 5 | 5 | 2026-2026 |  |

### OrderTypes

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| OrderTypeId | int | 2 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderTypeName | text | 2 | 0 | 0 | 8 | 0 |  |  |  |  |  |  |  |

### Orders

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| OrderId | int | 91 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderName | text | 91 | 0 | 0 | 43 | 2 |  |  |  |  |  |  |  |
| OrderDate | datetime | 91 | 0 |  |  |  |  |  |  | 91 | 31 | 2025-2026 |  |
| TotalAmount | decimal | 91 | 0 |  |  |  | 0 | 0 | 0 |  |  |  |  |
| Note | text | 91 | 2 | 0 | 12 | 0 |  |  |  |  |  |  |  |
| CreatedBy | text (person column) | 91 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| UpdatedBy | text (person column) | 91 | 1 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| DeletedBy | text (person column) | 91 | 91 | 0 |  | 0 |  |  |  |  |  |  |  |
| IsDeleted | bool | 91 | 0 |  |  |  |  |  |  |  |  |  | 0 |
| PaidAmount | decimal | 91 | 0 |  |  |  | 0 | 0 | 5 |  |  |  |  |
| TotalDiscount | decimal | 91 | 0 |  |  |  | 0 | 0 | 44 |  |  |  |  |
| TotalBalance | decimal | 91 | 0 |  |  |  | 0 | 0 | 64 |  |  |  |  |
| TotalExpenses | decimal | 91 | 0 |  |  |  | 0 | 0 | 31 |  |  |  |  |
| OrderTypeId | int | 91 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| StatusId | int | 91 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |

### Payments

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| PaymentId | int | 155 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| OrderId | int | 155 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| PaymentDate | datetime | 155 | 0 |  |  |  |  |  |  | 155 | 27 | 2025-2026 |  |
| PaidBy | text (person column) | 155 | 0 | 0 | 17 | 5 |  |  |  |  |  |  |  |
| CreatedBy | text (person column) | 155 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| UpdatedBy | text (person column) | 155 | 150 | 0 | 21 | 0 |  |  |  |  |  |  |  |
| DeletedBy | text (person column) | 155 | 152 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| IsDeleted | bool | 155 | 0 |  |  |  |  |  |  |  |  |  | 3 |
| Amount | decimal | 155 | 0 |  |  |  | 0 | 0 | 0 |  |  |  |  |
| PaidTo | text (person column) | 155 | 0 | 0 | 27 | 0 |  |  |  |  |  |  |  |
| UpdatedDate | datetime | 155 | 155 |  |  |  |  |  |  | 0 | 0 |  |  |

### Statuses

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| StatusId | int | 3 | 0 |  |  |  |  | 0 | 0 |  |  |  |  |
| StatusName | text | 3 | 0 | 0 | 11 | 0 |  |  |  |  |  |  |  |
| StatusCategory | text | 3 | 0 | 0 | 6 | 0 |  |  |  |  |  |  |  |

### __EFMigrationsHistory

| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| MigrationId | text | 5 | 0 | 0 | 28 | 0 |  |  |  |  |  |  |  |
| ProductVersion | text | 5 | 0 | 0 | 6 | 0 |  |  |  |  |  |  |  |

## People in records

Each row is a person column, matched against the 5 user accounts. **User name** counts values equal to an account's user name or sign-in email. **Display name** counts values equal to an account's first name or its first and last name together. **Blank** counts rows with a missing or empty value. **Other** matches neither.

| Table | Column | User name | Display name | Blank | Other |
|---|---|---|---|---|---|
| Discounts | DiscountedBy | 52 | 0 | 0 | 0 |
| Discounts | UpdatedBy | 0 | 0 | 52 | 0 |
| Expenses | PaidBy | 455 | 0 | 0 | 0 |
| Expenses | UpdatedBy | 33 | 0 | 422 | 0 |
| MoneyTransfers | TransferBy | 1 | 0 | 5 | 0 |
| MoneyTransfers | TransferFrom | 6 | 0 | 0 | 0 |
| MoneyTransfers | TransferTo | 6 | 0 | 0 | 0 |
| MoneyTransfers | UpdatedBy | 0 | 0 | 6 | 0 |
| OrderItems | CreatedBy | 202 | 0 | 0 | 0 |
| OrderItems | UpdatedBy | 0 | 0 | 202 | 0 |
| Orders | CreatedBy | 91 | 0 | 0 | 0 |
| Orders | DeletedBy | 0 | 0 | 91 | 0 |
| Orders | UpdatedBy | 90 | 0 | 1 | 0 |
| Payments | CreatedBy | 155 | 0 | 0 | 0 |
| Payments | DeletedBy | 3 | 0 | 152 | 0 |
| Payments | PaidBy | 0 | 1 | 0 | 154 |
| Payments | PaidTo | 155 | 0 | 0 | 0 |
| Payments | UpdatedBy | 5 | 0 | 150 | 0 |

The answer to D-08's question: records name people by user name. In the 17 staff columns (every person column except `Payments.PaidBy`), 0 values match a display name and 0 are other text. Each value is a user name or blank. Only `Payments.PaidBy` differs: 1 of its 155 values matches a display name, 154 match neither, and 0 are blank. Because almost none of its values match an account, the map should not read this column as a staff link without a check of what it holds.

## User accounts

There are 5 user accounts. This is the whole list of counts. No credential value was read. The password hash was only counted as present, and the stamps and verification code were only counted as missing or not (see Value shapes).

- Users: 5
- Users per role: Admin 4, Company 1, Employee 0, Manager 0
- Users with no role: 0
- Users with more than one role: 0
- Email confirmed: 5
- Lockout set: 0
- Lockout enabled: 5
- Two-factor on: 0
- Password hash present: 5

The user table has no phone number on any account (5 of 5 missing). There are 4 roles in the role table and 5 user-to-role links. The old role names are not the CSPS role names, so D-08 gives the match rule (Company to Manager, Employee to Admin).

## Anomalies

Every check the tool ran, with its count and why it matters.

- **Orphan rows: 0** in OrderItems, Payments, Discounts, OrderImages and Expenses. Every child row points to an order that exists, so no row is lost for want of a parent.
- **Orders sharing an order date: 0 groups, 0 orders.** No two orders tie, so the D-05 per-row offset has nothing to separate in this copy. The rule stays in case a later copy has ties.
- **Orders with a child dated after the order: 89.** Payments and expenses that come after the order are normal. It matters for D-05, which takes the best legacy date for the status-changed time.
- **Child rows dated before their order: 0.** No created time would run backwards.
- **Discounts with no date: 52.** All 52 discounts have no date, so the import needs a date rule for them (research question Q3).
- **Deleted rows: 0 orders, 3 payments.** The 3 deleted payments are soft-deleted. D-18 puts a deleted payment's DeletedBy into its note.
- **Items marked done: 2.** The done flag is one of the 3 "cannot map" columns (D-18).
- **Completed orders with a stored balance above zero: 0.** No completed order still shows a balance, so there is no completed order to treat as an exception when balances are compared.
- **Items per order type row: row 1 has 202, row 2 has 0. Orders per order type row: row 1 has 91, row 2 has 0.** This is D-14's question. The second OrderTypes row exists and no order or item uses it. All 202 items belong to the first type, "Garments" (D-14).
- **Payments with no method: 152.** The Payments table has no method column. D-15 imports these as Cash. The count is 152 of 155 payments.
- **Company expenses: 189. Order expenses: 266.** Together they are all 455 expenses. D-16 imports all of them as "Others".
- **Order expenses with no order: 0.** Every order expense points to an order.
- **Transfers: 6.** None has a blank side, and none has the same person on both sides.

## Image storage

- Image rows: 3
- With a public id: 3
- Cloudinary delivery address: 3 of 3
- Other address: 0
- Blank address: 0
- Orders with images: 3

The addresses point at the old system's image account. They are not recorded here. The 3 images are left out of the import and listed in the reconciliation report (D-17).

## What this record leaves out

It holds no value, name, amount, address or credential. The repo is public, and a copy cannot be recalled, so only counts and schema names are written here. The tool refuses to write its facts file if a stored value would appear in it, and the full findings stay in `_local/`, which is never committed. The row-level lists (people pairs, unfinished orders, the balance preview) are private files and are not part of this record.
