---
phase: "16"
slug: "legacy-data-import"
plan: "16-12"
status: passed
created: "2026-12-15T23:05:12-06:00"
updated: "2026-12-15T23:28:54-06:00"
---

# Phase 16: Focused security review of the stamp seam (P2)

*Created: 2026-12-15T23:05:12-06:00 · Updated: 2026-12-15T23:28:54-06:00*

Verdict: **Passed by the owner (D-45, 2026-12-15)**

This is the focused review the owner asked for in 16 D-32. Nothing is imported, even locally, until the owner passes it (16 D-31). It follows the format of `15-SECURITY.md`.

**Short answer.** I found no way for server code, a request body or a staff action to keep a forged stamp. The seam fails closed. I found nine open points, none of them a hole in the seam. Each one needs the owner's ruling (see Findings and Decisions for the owner).

---

## Scope

What "P2" means: the legacy import must save records with their old creator and old times (MIG-10), while every other save still gets its creator and time from the signed-in user and the clock (SEC-08). The seam is the one place that decides which of the two happens.

Code under review (diff from `cf6551df`):

- `src/Csps.Application/Ports/IImportStampScope.cs`: the port that says whether an import is running.
- `src/Csps.Infrastructure/Persistence/NoImportStampScope.cs`: the default scope, always off.
- `src/Csps.Infrastructure/Persistence/RecordStampInterceptor.cs`: the one stamping point and the fail-closed check.
- `src/Csps.Infrastructure/DependencyInjection.cs` (line 149): registers the off scope with `TryAddSingleton`.
- `src/Csps.Domain/Common/IImportStamped.cs` and `ImportedAttribution.cs`: the in-memory marker and the stamp values with their check.
- The `Import` factories and `ApplyImportStamp` methods: `CompanyExpense`, `MoneyTransfer`, `Order` and its five child types (`OrderItem`, `OrderDiscount`, `OrderPayment`, `OrderRefund`, `OrderExpense`), plus `OrderImportSnapshot` and `OrderImportChecks`.

The SEC-08 amendment (16 D-40) is in `.planning/REQUIREMENTS.md` under SEC-08. Its wording is word for word what the owner approved: "Records written by the legacy import tool keep the creator and times from the approved legacy mapping. Only the import factories can carry them, and only the import tool can let the stamp keep them. The server never can. Anything else saved with an import stamp is refused."

Out of scope: the people matcher (plan 16-09), the mapping (16-11), the tool itself (16-13 onward). `/gsd-secure-phase 16` still covers the whole phase at the end (16 D-32).

---

## How the seam works (one paragraph)

An import factory (`Order.Import`, `CompanyExpense.Import`, `MoneyTransfer.Import`) builds a record and marks it with a private flag, exposed read-only as `CarriesImportStamp`. The flag is never stored. On save, `RecordStampInterceptor.Stamp` reads `IImportStampScope.IsActive` once. If the scope is off and any new (`Added`) record carries the flag, it throws `InvalidOperationException("An imported record was saved outside an import.")` at line 52, before the loop that writes any value (line 57 onward). If the scope is on, a new marked record keeps the four values its factory set (line 61). Every other record, marked or not, is stamped from the actor and the clock as before. Every host registers the off scope (`DependencyInjection.cs:149`). Only the import tool, outside `src/`, will register an on scope.

---

## Trust boundaries

| Boundary | Description | Data crossing |
|----------|-------------|---------------|
| HTTP request to the stamp members | a client must not set creator, times, legacy id or the marker | request bodies (untrusted) |
| Server host to the scope | the running API must never be able to switch the seam on | one DI registration |
| import tool to the save | the one place that may keep legacy stamps | legacy creator and times (medium) |
| Claude to owner | the review gate itself | owner decision |

---

## Threat register

Severity scale as in `15-SECURITY.md`: critical, high, medium, low. Disposition is "mitigate" for all rows. Status is open until the owner passes the review.

| Threat ID | STRIDE | Component | Severity | Mitigation in the code | Evidence test | Status |
|-----------|--------|-----------|----------|------------------------|---------------|--------|
| T-16-10 | Spoofing (CWE-345) | forged stamps through the seam | high | The marker is a private field behind a get-only property (`Order.cs:17`, `:159`). Only the `Import` factories set it. The server registers only `NoImportStampScope` (`DependencyInjection.cs:149`), so a marked record cannot be kept. | `AnImportStampedRecordWithTheScopeOffIsRefused`, `AnImportStampedRecordWithTheScopeOnKeepsItsValues` (`RecordStampInterceptorTests`); `TheRunningApiHasOnlyTheInactiveScope` (`ImportStampScopeTests`) | open, awaiting owner |
| T-16-11 | Tampering (CWE-915) | a request body reaching the seam | high | No request type carries the stamp members. A body with forged `createdById`, `createdAtUtc`, `legacyId` or marker values is ignored. `LayerTests.ServerNeverNamesTheImportAttribution` forbids Server types from naming `ImportedAttribution`. | `ForgedImportMembersInTheBodyAreIgnored` in `CompanyExpenseAttributionTests`, `OrderAttributionTests`, `MoneyTransferAttributionTests`; `ServerNeverNamesTheImportAttribution` | open, awaiting owner (see P2-03) |
| T-16-12 | Elevation of privilege (CWE-269) | the seam used outside an import | high | Fail closed: a new marked record with the scope off throws before any value is written (`RecordStampInterceptor.cs:50-53`). Under `src/` only `NoImportStampScope` implements the port (source scan). | `AnImportStampedRecordWithTheScopeOffIsRefused`; `OnlyTheInactiveScopeImplementsThePortUnderSrc`, `ServerNeverImplementsTheImportStampScope` | open, awaiting owner (the source scan has a bypass, P2-03) |
| T-16-13 | Repudiation | unmarked records while a scope is on | medium | The keep path needs `Added` and the marker (`:61`). An unmarked record falls to the normal stamp at `:63-65`. | `AnUnstampedRecordWithTheScopeOnIsStillStampedByTheClock` | open, awaiting owner |
| T-16-14 | Spoofing (CWE-915) | order snapshot attribution | high | The attribution is init-only on `OrderImportSnapshot`. `ApplyImportStamp` is `internal` on all six order types and has one caller chain: `Order.Import` (`Order.cs:437`) to `ApplyImportStamps` (`Order.cs:1595`). Staff create and child-add paths never call it. The save seam refuses marked records outside the tool. `CheckAttributions` makes the marker all or nothing across the graph. | `OrderImportAttributionTests` (domain side); `ForgedImportMembersInTheBodyAreIgnored` in `OrderAttributionTests`; `RecordStampInterceptorTests` | open, awaiting owner (see P2-01, P2-03; the order graph is not yet pushed through the real interceptor, which plans 16-13 and 16-14 add) |
| T-16-19 | Elevation of privilege | `ImportCompanyExpensesHandler` and `ImportOrderHandler` reachable from HTTP | high | No controller or route uses either handler in production. `ImportCompanyExpensesHandler` is registered nowhere in `src/Csps.Server` (grep: 0). `ImportOrderHandler` is registered in Server DI (`OrdersApplicationRegistration.cs:75`, not under `#if`), but its only Server caller, `TestingOrdersController`, is inside `#if CSPS_TESTING` and builds its snapshot with no attribution. Any stamp that did arrive is refused by the seam. | grep results below; `ImportStampScopeTests`; no architecture test pins this (P2-03, P2-04) | open, awaiting owner |
| T-16-25 | Elevation of privilege | an unreviewed seam used for an import (16 D-31) | high | This gate. Plans 16-13 and 16-14 depend on this plan. | the owner's own reply | open until the owner passes |
| T-16-26 | Repudiation | review outcomes not recorded | medium | Every finding carries an Outcome. The pass is a dated D-number in `16-CONTEXT.md`. | Findings table | closed (D-45) |
| T-16-SC | Tampering | package installs | high | This plan adds and bumps no package. | `git diff --stat` shows only `.planning/` files | closed |

CWE notes. CWE-345 (insufficient verification of data authenticity): a forged creator or time must not be kept; handled by the marker plus scope plus fail-closed refusal. CWE-915 (mass assignment): a request body must not set the stamp or marker; handled by request types that have no such members. CWE-269 (improper privilege management): no host code can turn the seam on; handled by one off registration, with the source-scan weakness noted in P2-03.

---

## Checks by reading the code

Each claim below was checked against the code in this checkout.

1. **Only the Import factories call `ApplyImportStamp` or set the marker. Holds.** `grep` over `src/` for `ApplyImportStamp`, `_carriesImportStamp = ` and `CarriesImportStamp`: the marker is set in exactly three places. `CompanyExpense.cs:176` and `MoneyTransfer.cs:252` are inside their `Import` methods. The six order types set it inside `ApplyImportStamp`, called only from `Order.ApplyImportStamps` (`Order.cs:1595-1626`), which is called only from `Order.Import` (`Order.cs:437`). There is no other setter.
2. **`ApplyImportStamp` is internal. Holds.** `Order.cs:162`, `OrderItem.cs:74`, `OrderDiscount.cs:62`, `OrderPayment.cs:83`, `OrderRefund.cs:74`, `OrderExpense.cs:79` all read `internal void ApplyImportStamp`. The three `Import` factories themselves are public, so any project that references Domain could call them. The seam is the defense for that case, which is why it must fail closed.
3. **The server never registers a scope. Holds.** `IImportStampScope` appears in `src/` only in its declaration, `NoImportStampScope` and `DependencyInjection.cs:149` (`TryAddSingleton`, so a host that registers its own first would win; no host in `src/` does). `TheRunningApiHasOnlyTheInactiveScope` proves it on the running API.
4. **The fail-closed path throws before any value is written. Holds.** `RecordStampInterceptor.cs:49-53` reads the scope and throws; the loop that writes `CreatedById`, `CreatedAtUtc` and the updater starts at `:57`. `Entries<IImportStamped>()` runs change detection first, so children added through a navigation are seen as `Added`.
5. **The marker is never stored. Holds.** It is a get-only property over a private field, so EF does not map it. `MigrationScriptTests.ModelHasNoPendingChanges` passes (see Evidence), so no column or migration is pending.
6. **No request type can carry the stamp. Holds.** `TestingOrdersController` (the only Server code that builds an `OrderImportSnapshot`) is wrapped in `#if CSPS_TESTING` and `[TestingOnly]`. Its `ToSnapshot` (lines 187 to 196) sets no `Attribution`.
7. **No SQL triggers, no inline SQL, no JSON columns, no package change** in the code under review (OR-7). The wave reviews in `16-REVIEW.md` found the same.

---

## Evidence

Each command was run in this worktree on 2026-12-15, with `CSPS_TEST_SQL=localdb` set on the database-backed commands only, after the preflight (ports 5180, 5115, 7028, 5199 all free; no TheBETSLLC process listed). The preflight also listed one `dotnet test` process for `Csps.LegacyFitCheck.Tests`, which belongs to this project's parallel plan 16-09, not to another project.

| # | Command | Result line |
|---|---------|-------------|
| 1 | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*RecordStampInterceptorTests"` | `Test run summary: Passed!  total: 11  failed: 0  succeeded: 11  skipped: 0` |
| 2 | `dotnet test --project tests/Csps.ArchitectureTests --filter-class "*LayerTests" --filter-class "*ImportStampSeamTests"` | `Test run summary: Passed!  total: 20  failed: 0  succeeded: 20  skipped: 0` |
| 3 | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Server.IntegrationTests --filter-class "*ImportStampScopeTests" --filter-class "*AttributionTests"` | `Test run summary: Passed!  total: 24  failed: 0  succeeded: 24  skipped: 0` |
| 4 | `dotnet test --project tests/Csps.Domain.UnitTests --filter-class "*CompanyExpenseImportTests" --filter-class "*OrderImportAttributionTests" --filter-class "*MoneyTransferImportTests"` | `Test run summary: Passed!  total: 68  failed: 0  succeeded: 68  skipped: 0` |
| 5 | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.Infrastructure.IntegrationTests --filter-class "*MigrationScriptTests"` (includes `ModelHasNoPendingChanges`) | `Test run summary: Passed!  total: 6  failed: 0  succeeded: 6  skipped: 0` |

Facts the evidence covers: the three seam facts in run 1 are `AnImportStampedRecordWithTheScopeOffIsRefused`, `AnImportStampedRecordWithTheScopeOnKeepsItsValues` and `AnUnstampedRecordWithTheScopeOnIsStillStampedByTheClock`. Run 2 holds the two rules `ServerNeverNamesTheImportAttribution` and `ServerNeverImplementsTheImportStampScope`, plus the source scan `OnlyTheInactiveScopeImplementsThePortUnderSrc`. Run 3 holds `TheRunningApiHasOnlyTheInactiveScope` and the three `ForgedImportMembersInTheBodyAreIgnored` facts.

Two further results found while checking the findings:

- **Source-scan bypass (P2-03).** The pattern used by `ImportStampSeamTests` (`\b(class|record|struct|interface)\s+\w+[^{;=]*?:[^{;=]*\bIImportStampScope\b`), run on the text `internal sealed class AlwaysOn(bool unused = false) : IImportStampScope { }`, returns `False` (not flagged). The same text without the default value, `AlwaysOn(bool unused)`, returns `True`. So a scope type with a defaulted constructor parameter is not seen by the scan.
- **Handler registration (P2-04).** `grep -rn "ImportOrderHandler" src/Csps.Server` finds `OrdersApplicationRegistration.cs:75` (`services.AddScoped<ImportOrderHandler>()`, no `#if`) and `TestingOrdersController.cs:29` (inside `#if CSPS_TESTING`). `grep -rn "ImportCompanyExpensesHandler" src/Csps.Server` finds nothing. The fit-check tool registers its own copy (`tools/Csps.LegacyFitCheck/Trial/TrialImport.cs:42`), so the tool does not rely on the Server registration.

All five runs passed on the first run. No failure, so nothing was re-run as a flake check.

---

## Findings

Nothing in this table is fixed in this plan. The plan says a real defect is recorded here and the owner chooses (fix now, defer with a reason, or accept). Items from the code reviews in `16-REVIEW.md` that the orchestrator deferred to this gate are carried here with their review IDs. The options and my recommendation for each are in the next section.

| ID | What | Review IDs | Severity | Outcome |
|----|------|-----------|----------|---------|
| P2-01 | `ImportedAttribution.Check` accepts a default created time, an update time with no updater, `Guid.Empty` as updater and an update before the creation. A part's created time is not compared with its order's. This reaches `Order` and its five parts, `CompanyExpense` and `MoneyTransfer`. | WR-02, WR2-01, IN3-01 | medium | Owner (D-45): "Tighten all four". Refuse all four cases, test first, before the first rehearsal import (16-13/16-14). The part versus order created-time comparison is not ruled; current behavior stays. |
| P2-02 | An unknown stamp user, payer or category id fails at save as a raw database error and rolls the whole batch back, not as a plain "bad reference" 400. Orders miss the stamp ids; expenses miss the stamp ids, payer and category. | WR2-02, IN3-01 | low | Owner (D-45): "Check orders and expenses". Look up ids before saving and return a plain 400 naming the row, in 16-14. |
| P2-03 | The seam's guard-rail tests are weaker than they look: the source scan can be bypassed by a defaulted constructor parameter (shown above); no test stops Server from using the import types or handlers; "import handlers stay out of the server" was a one-time grep. | WR2-04, WR3-04 | medium | Owner (D-45): "Strengthen fully". ArchUnit rules replace the text scan; Server never depends on the import types or handlers (TestingOrdersController is the named Debug exception). In 16-13/16-14. |
| P2-04 | `ImportOrderHandler` is registered in the production Server DI (`OrdersApplicationRegistration.cs:75`) although only the Testing-only controller uses it. Is that intended? | WR3-04 | low | Owner (D-45): "Strengthen fully". Register `ImportOrderHandler` only under `CSPS_TESTING`. In 16-13/16-14. |
| P2-05 | A marked record that is `Modified` (not `Added`) while the scope is on is stamped as a staff edit and loses its legacy updater. Only `Added` records are gated. | IN2-01, 16-07 note | low | Owner (D-45): "Write the rule, add a test". The rule "an import saves each record once" is written down and pinned by a test. No behavior change. |
| P2-06 | A permanently deleted ("delete forever") imported row is gone from the re-run check, so a re-run can create it again. | IN3-03 | low | Owner (D-45): "Accept, add a runbook line". The runbook says never to run the import against a database staff have started using (matches D-05). |
| P2-07 | The import tool must live outside `src/`, or the source scan must be changed by name with the owner's approval. | 16-07 note | info | Owner (D-45): "Strengthen fully". Keep the rule: the import tool lives under `tools/`. |
| P2-08 | New staff-visible-in-principle wording "Choose who sent the cash." (`MoneyRules.FromRequired`, `MoneyRules.cs:49`) needs the owner's yes. It is shown only if the import is called with an empty sender. | 16-10 note | info | Owner (D-45): "Keep it". The wording "Choose who sent the cash." stays. |
| P2-09 | "Legacy import" display gaps: money transfer Recorded by, the audit person filter, expense search, and three screens that build names by hand. | WR-01, IN-02, IN-03 | low | Owner (D-45): "Fix the two that matter". Transfers show "Legacy import" as Recorded by, and expense search finds "Legacy import", in one small follow-up plan. The audit person filter (07 D-37) and the three list screens stay as they are. |

Not findings, for the record: the other review items (WR-03, WR2-03, WR3-01 to WR3-03, IN-01, IN-04 to IN-06, IN2-02 to IN2-05, IN3-02, IN3-04 to IN3-07) already have outcomes in `16-REVIEW.md`. WR2-03 and WR3-03 (push an imported order graph and a transfer through the real interceptor, and pin the implementers of `IImportStamped`) are deferred to 16-13 and 16-14. They matter to this gate because the order graph and the transfer have no real-interceptor proof yet; the expense does (run 1). I did not raise them again.

---

## Decisions for the owner

For each point the first option is my recommendation. You decide. Where you pick "fix now", plan 16-12 stops at "Fixes requested" and the fix gets its own plan, then this review is redone for the changed code (plan 16-12, Task 3). A third path for any point is "pass now, fix in plan 16-13 or 16-14, before the first rehearsal import"; tell me if you want that.

### P2-01: Tighten the attribution check

What the code does now (`src/Csps.Domain/Common/ImportedAttribution.cs:60-75`): it refuses only an empty creator and an updater with no update time. A mapping slip would store year 0001, "changed before it was created", or an updater id of all zeros (which then fails at save with a database error).

- **A (recommended): tighten four rules now, test first.** Refuse a default created time, `Guid.Empty` as updater, an update before the creation, and an update time with no updater. Reason: the same check feeds all three record types and the import has no second chance, and your D-35 already says an unknown updater becomes the Legacy holder, so a time with no updater should not occur.
- **B: tighten the three clear ones, allow an update time with no updater.** Reason: avoids rejecting a legacy row you have not seen; it would show as "changed by nobody".
- **C: leave the check as is and let the mapping code (plan 16-11) guard these cases.** Reason: no behavior change now, but the guard then lives in one caller, not in the factory every record goes through.

Also yours to rule: should a part's created time be compared with its order's? I recommend **no**, because 15 D-33 gives parts the order's time only as a fallback and real legacy parts may predate it.

### P2-02: Unknown people and categories in a batch

Today the seam is safe either way: the batch rolls back and no row is kept.

- **A (recommended): check the ids before saving and return a plain 400 on indexed paths, for orders and expenses.** Check stamp users, payers and categories, treat the Legacy holder as known, test first, in plan 16-14. Reason: with hundreds of rows a person-matching slip is the likeliest error, and a plain message beats a database error.
- **B: orders only.** Reason: orders already check payers and categories; expenses are the smaller batch (189 rows).
- **C: leave the raw error.** Reason: no code change; the tool reports a general failure. The 16-10 integration test pins the raw exception on purpose, so a later fix must change that test.

### P2-03: Make the seam's guard rails real tests

- **A (recommended): replace the text scan with an architecture rule over the compiled types, and add rules that Server never depends on the import types or handlers.** The rule: the only class that implements `IImportStampScope` is `NoImportStampScope`, in every assembly. Add: Server types do not depend on `OrderImportSnapshot`, `ImportOrderHandler` or `ImportCompanyExpensesHandler`. One caution found while reading: `TestingOrdersController` (inside `#if CSPS_TESTING`) names `ImportOrderHandler` and `OrderImportSnapshot`, so a Debug-build rule needs that one controller named as an exception, or the rule must run on a Release build. Reason: the current scan is bypassed by ordinary syntax (shown in Evidence) and T-16-12 and T-16-19 are both high.
- **B: keep the text scan and add the defaulted-parameter case to its tests.** Reason: smallest change, but it stays a text scan.
- **C: accept as is.** Reason: the interceptor still refuses the save, which is the real defense. This is a gap in the test net, not an exploit.

### P2-04: `ImportOrderHandler` registered in the production server

- **A (recommended): register it only in the Testing build (`#if CSPS_TESTING`), as its one user is.** Check `ImportOrderEndToEndTests.cs:233`, which resolves it from the Server host; it may need the same condition. Reason: the tool brings its own copy, so production gains nothing from it, and an unused import handler in production DI is an extra door for a later controller to use by accident.
- **B: keep it and add the architecture rule from P2-03.** Reason: no code change; the rule then blocks any controller from taking it.
- **C: keep it as is.** Reason: it is intended and harmless today (docs/api/orders.md line 698 says there is no HTTP route).

### P2-05: A marked record that is changed after it was saved

The import saves each record once (plan 16-09), and images are not migrated (D-17), so nothing does this today.

- **A (recommended): write the rule down and pin it with a test; no behavior change.** The rule: an import saves each record once; changing an imported record afterwards is stamped as an edit. Reason: smallest seam, and nothing in the plans needs more.
- **B: skip marked records that are `Modified` while the scope is on, so they keep the legacy updater.** Reason: protects MIG-10 if a later step ever edits a record in the same context; costs more code in the seam.
- **C: refuse a `Modified` marked record while the scope is on.** Reason: loudest, but it can break a legitimate re-save in the tool.

### P2-06: A permanently deleted imported row coming back

D-05 says the live database holds no data during the import, so this should not happen before cutover. Orders are re-run by their number, expenses by the legacy id (`CompanyExpenseStore.cs:33-44`); both lose the key when the row is deleted for good.

- **A (recommended): accept it and write one line in the runbook: never run the import against a database staff have started using.** Reason: no code, and it matches D-05.
- **B: keep a list of legacy ids that were deleted for good.** Reason: closes the gap, but it needs a new table, which is your decision (schema), and the tool would have more to check.
- **C: block "delete forever" for imported rows.** Reason: stops it at the source but changes staff behavior.

### P2-07: The import tool lives outside `src/`

- **A (recommended): keep the rule.** The tool lives under `tools/` (plan 16-13). If it ever moves into `src/`, the scan changes by name with your approval. Reason: the scan stays simple and any move needs your yes anyway.
- **B: let the scan list a named exception now.** Reason: not needed while the tool is outside `src/`.

### P2-08: New wording "Choose who sent the cash."

It is the message for an import call with no sender (`MoneyRules.cs:49`). Staff cannot reach it; the nearby staff message is "Choose whose money to hand over." (`MoneyErrors.cs:19`).

- **A (recommended): keep it.** Reason: it is not shown to staff and reads plainly.
- **B: use your own words.** Tell me the sentence.

### P2-09: "Legacy import" display gaps

Where the holder reads "Legacy / unassigned" instead of "Legacy import", or cannot be found by that name:

- **Money transfer Recorded by:** `StaffMoneyReader.cs:230-231` and `StaffLedgerDetails.cs:192-193` build the name by hand. No transfer is imported today (the 6 are skipped, 15 D-36), so this is latent.
- **Expense search:** `CompanyExpenseReader.cs:297-302` matches the recorder's real name, so typing "Legacy import" finds nothing while "Legacy" does.
- **Audit person filter:** `AuditLogReader.cs:176-178` leaves the holder out (07 D-37) and the System filter keeps only entries with no actor. The one summary entry of a run (D-29, D-30) has the holder as actor, so it appears as "Legacy import" in the list but matches no person filter. It can still be found by its action, which D-44 labels "Legacy data imported".
- **Three screens that build names by hand:** `ExpenseCategoryStore.cs:95-97`, `OrderListStore.cs:83-85`, `QuoteRequestReader.cs:221-235`. The import creates none of these records (it reuses the seeded entries, P8), so the holder should not reach them. I did not check whether a seeded list entry has the holder as creator.

Choices:

- **A (recommended): fix the two reachable ones in a small plan, test first.** Use `ActorRefs.Named` for the money transfer Recorded by (two places) and make the expense search match "Legacy import". Leave the audit person filter as it is (07 D-37) and the three screens as they are. Reason: these are the ones imported data can show or that a person can type; the action filter already finds the run entry.
- **B: also add "Legacy import" to the audit person filter.** Reason: one place to find the run entry, but it reverses 07 D-37 and changes a screen.
- **C: fix none and note it in the docs.** Reason: no code change; some imported rows would read differently from others.

---

## What this review did not cover

- The tool itself, the people matcher, the mapping and the import order (plans 16-09 and 16-11 onward).
- The two parts of the proof that plans 16-13 and 16-14 still add: an imported order graph pushed through the real interceptor (scope off refuses, scope on keeps all six kinds), and an imported transfer through it (WR2-03, WR3-03).
- Real legacy data. None was read; all test values are made up.

---

## Verdict

**Passed by the owner (D-45, 2026-12-15).** The owner passed the review in chat and chose "pass now, fix before import": the fixes in the Findings table are built in 16-13, 16-14 and one small follow-up plan, all before the first rehearsal import.
