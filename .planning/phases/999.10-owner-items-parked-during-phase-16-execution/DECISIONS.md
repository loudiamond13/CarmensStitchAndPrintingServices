# Owner items parked during Phase 16 execution

*Created: 2026-12-23T01:29:03-06:00 · Updated: 2026-12-23T09:25:22-06:00*

The owner went away on 2026-12-23 while the rest of Phase 16 was being added to PR #50 (16 D-129). Anything that needs the owner is parked here. Nothing here was decided for the owner: where the code had to pick something, the pick is labelled "built" and can be changed. PR #50 is not merged.

## P16-BL-01 · Wording of the new Manager file and bootstrap messages (plan 16-35)

**Status:** answered.
**Answer:** wording approved as built, and A for the names: a single or curly quotation mark at the end is refused too (owner, 2026-12-23, 16 D-134).

The rehearsal script prints, before anything is dropped:

- "The email in the Manager file is not a plain address. Nothing was dropped."
- "The Manager file has extra punctuation at the end of the key: {key}. Nothing was dropped."
- "The Manager file has a value that is longer than 100 characters for the key: {key}. Nothing was dropped."

The command that creates the first Manager prints:

- "First name must not end with a comma, semicolon, colon or quotation mark."
- "Last name must not end with a comma, semicolon, colon or quotation mark."

For a bad email it prints the sentence the sign-in page already uses. The rehearsal guide has matching new text in "Before you start" and in its table of sentences.

- **A (built, recommended):** keep them.
- **B:** give other wording.

The private report has a new area, "Order rows". Its reasons read like "order date differs", "order status differs", "payment rows differ: date, method" and "item rows differ: values are on other rows". They follow the wording of the other areas (same choice, A or B).

Also, which names to refuse (review IN18-05). Today `Carmen,` is refused, `'Carmen'` in single quotes is accepted, and a name that ends in a quoted nickname, such as `Carmen "Baby"`, is refused.

- **A (recommended):** also refuse a single or curly quotation mark at the end, because the message already says "quotation mark". Quoted nicknames stay refused.
- **B:** keep it as built.

## P16-BL-02 · Where the CI mailbox tests run (plan 16-36, D-119)

**Status:** open · **Blocks:** nothing. Built as A.

D-119 says to add them to the gate's unit tests. They need a database, and the unit test step also runs in modes that have none.

- **A (built, recommended):** they run in the integration step, in full mode only.
- **B:** split the project, so its few tests without a database run in the unit step. More work for little gain.

## P16-BL-03 · Two facts for the live dry run record (review IN18-08)

**Status:** part answered. Question 2: `Encrypt=True` (owner, 2026-12-23). Question 1 is open. · **Blocks:** nothing. The record says "not confirmed" for the login until you answer.

1. Was the connection string the app login's (`ConnectionStrings__Csps` from the control panel), not the database's main login?
2. Did it have `Encrypt=True` or `Encrypt=Strict`?

Answer in words only. Never paste the string.

## P16-BL-04 · Run the reconciliation again and sign off the new report

**Status:** answered.
**Answer:** A. Reconcile passed with exit code 0, and the owner signed off the new report (owner, 2026-12-23, 16 D-133).

**Why:** the check you signed off on 2026-12-22 (16 D-126) did not compare the "paid by" text of payments. Nothing shows that any of it was lost or changed, but the report could not prove it, and it left out 5 payments whose text only had spaces trimmed. The check now covers them. It also compares the fields you chose in P16-BL-06.

**What to do,** in your own PowerShell window, from the project folder, with this branch checked out:

```powershell
dotnet run --project tools/Csps.LegacyMigration -- reconcile
```

It uses the database of your last rehearsal, so there is no new import. It writes a new private report and updates the committed summary. If it cannot reach LocalDB, wait about ten minutes and try again, because Claude's session may still hold it.

**What a pass looks like:** exit code 0. In `16-RECONCILIATION-SUMMARY.md`: Result: pass, Transformed 104 (was 99), text.trimmed 55 (was 50), and 0 unexplained.

Then read the new private report and say whether you sign it off. Paste only the exit code and the counts.

- **A (recommended):** reconcile only, as above. The import code did not change.
- **B:** a full new rehearsal run, then the sign-off.

## P16-BL-05 · Confirm two accepted risks

**Status:** open · **Blocks:** nothing. Both were accepted in their plans, with no ruling number.

1. **T-16-87 (low):** a private report could be written through a linked folder. The tool refuses a linked folder, so little is left.
2. **T-16-103 (low):** during a rehearsal the Manager's email and name are in the environment of one short child process on your PC.

- **A (recommended):** accept both.
- **B:** ask for a change.

## P16-BL-06 · Should the reconciliation also check these fields on the real data?

**Status:** answered.
**Answer:** A, add them all (owner, 2026-12-23, 16 D-132). Built in plan 16-38.

Tests with made-up data show these fields import correctly. The reconciliation does not compare them on your real data: payment date, method and reference, and order expense date and category. Order status, order date, and the quantity and price of each item are not compared row by row either.

- **A (recommended):** add them all now. The check becomes complete, and it gets harder to add once staff edit the records. Best done before P16-BL-04, so you run it only once.
- **B:** add only payment date, method and reference, and order expense date and category.
- **C:** accept the tests as proof, as a dated ruling.
