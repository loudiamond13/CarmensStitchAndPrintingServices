# Legacy database schema record

*Created: 2026-12-11T12:15:00-06:00 · Updated: 2026-12-11T12:15:00-06:00*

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
