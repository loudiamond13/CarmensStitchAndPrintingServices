# Owner items parked during Phase 16 execution

*Created: 2026-12-23T01:29:03-06:00 · Updated: 2026-12-23T01:36:31-06:00*

The owner went away on 2026-12-23 while the rest of Phase 16 was being added to PR #50 (16 D-129). Anything that needs the owner is parked here. Nothing here was decided for the owner: where the code had to pick something, the pick is labelled "built" and can be changed. PR #50 is not merged.

## P16-BL-01 · Wording of the new Manager file and bootstrap messages (plan 16-35)

**Status:** open · **Blocks:** the merge of PR #50, because the wording is the owner's call.

The rehearsal script prints, before anything is dropped:

- "The email in the Manager file is not a plain address. Nothing was dropped."
- "The Manager file has extra punctuation at the end of the key: {key}. Nothing was dropped."

The command that creates the first Manager prints:

- "First name must not end with a comma, semicolon, colon or quotation mark."
- "Last name must not end with a comma, semicolon, colon or quotation mark."

For a bad email it prints the sentence the sign-in page already uses. The rehearsal guide has matching new text in "Before you start" and in its table of sentences.

- **A (built, recommended):** keep them.
- **B:** give other wording.

Also, which names to refuse (review IN18-05). Today `Carmen,` is refused, `'Carmen'` in single quotes is accepted, and a name that ends in a quoted nickname, such as `Carmen "Baby"`, is refused.

- **A (recommended):** also refuse a single or curly quotation mark at the end, because the message already says "quotation mark". Quoted nicknames stay refused.
- **B:** keep it as built.

## P16-BL-02 · Where the CI mailbox tests run (plan 16-36, D-119)

**Status:** open · **Blocks:** nothing. Built as A.

D-119 says to add them to the gate's unit tests. They need a database, and the unit test step also runs in modes that have none.

- **A (built, recommended):** they run in the integration step, in full mode only.
- **B:** split the project, so its few tests without a database run in the unit step. More work for little gain.

## P16-BL-03 · Two facts for the live dry run record (review IN18-08)

**Status:** open · **Blocks:** nothing. The record will say "not confirmed" until you answer.

1. Was the connection string the app login's (`ConnectionStrings__Csps` from the control panel), not the database's main login?
2. Did it have `Encrypt=True` or `Encrypt=Strict`?

Answer in words only. Never paste the string.
