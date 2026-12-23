---
phase: 16-legacy-data-import
plan: 35
created: "2026-12-23T01:29:03-06:00"
updated: "2026-12-23T01:29:03-06:00"
status: complete
key-decisions: []
---

# 16-35 summary: script facts, Manager file checks and the guide

Done as planned.

- **WR16-01, IN16-01, IN16-02, IN16-05:** the rules see more forms, and the restore script's stops and help text are pinned.
- **D-111:** both restore failure lines show the database's own message.
- **Manager file:** the script and the bootstrap command refuse an email that is not a plain address and a name that ends in a comma, semicolon, colon or quotation mark. A name may end in a dot ("Reyes Jr."). The script checks before anything is dropped. The sign-in rule is unchanged.
- **Guide:** says the Manager email must be Legacy staff 5's address.

The six script and guide facts and the six bootstrap cases failed first.

## Checks

- `Csps.ArchitectureTests`: 835 passed (with 16-36). `Csps.Application.UnitTests`: 3,590 passed.
- `BootstrapManagerTests` and `BootstrapSignInTests`: passed.
- The Manager file function was run alone in Windows PowerShell with seven made-up files: one accepted, six refused.

## Deviations

- The new wording waits for the owner: P16-BL-01.
