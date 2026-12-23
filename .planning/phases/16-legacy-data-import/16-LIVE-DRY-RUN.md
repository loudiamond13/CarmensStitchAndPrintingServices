# Phase 16: record of the look-only live dry run

*Created: 2026-12-23T00:55:08-06:00 · Updated: 2026-12-23T00:55:08-06:00*

The owner ran `dry-run --live` from their own PC, following [legacy-live-dry-run.md](../../../docs/operations/legacy-live-dry-run.md) (16 D-22). This record is written from what the owner pasted or said. Claude did not run the command, connect to the live database or see the connection string (16 D-19).

## Result

Passed. The result was given on 2026-12-23.

| Item | Value |
|------|-------|
| Exit code | 0 |
| Orders | 91 would be imported, 0 skipped |
| Company expenses | 189 would be imported, 0 skipped |
| Rejected rows | none |
| Warnings | none |
| Target server | `sql####.site4now.net` (masked) |
| Target database | `db_…_cspsdb` (masked) |

The owner confirmed that the two target lines showed the live server and database. Their real names were not pasted. The counts match the rehearsal. A dry run writes nothing to the target.

This was the second run. The first gave the same counts with two warnings: the server certificate was not checked, and the legacy restore on the PC was not read-only. The owner made the restore read-only (`-Status` said `present (read-only: yes)`) and took `TrustServerCertificate=True` out of the pasted string. The exit code of the first run was not noted.

## Encryption

Encrypted, with the server certificate checked. `TrustServerCertificate=True` is not needed, so there is no exception to rule on (16 D-39). The tool refuses a connection that is not encrypted, and it printed no certificate warning. The owner did not say whether the string has `Encrypt=True` or `Strict`.

For Phase 17: use the same string, without `TrustServerCertificate=True`.

## Schema

Current. The tool stops when the live database is missing a migration, and it did not stop. The owner's script step came from the package of commit 0d2c0691 (16 D-127).

## Read rights

Proven. The login could read what the dry run needs. The steps call for the app login, never the owner login (16 D-20). The write side is first used in Phase 17.

## Network

Direct from the owner's PC. No IP address was added in the control panel, so there is no entry to remove after Phase 17 (16 D-23).
