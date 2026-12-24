# Phase 17: Legacy Data Cutover - Pattern Map

*Created: 2026-12-23T18:26:00-06:00 · Updated: 2026-12-23T19:45:29-06:00*

**Mapped:** 2026-12-23
**Files analyzed:** 43 (9 new, 2 tool-written, 32 modified)
**Analogs found:** 43 / 43 (the undo practice and rebuild sections have only a partial one)

Every existing path below is git-tracked. A path marked (new) does not exist yet. No server, database, person or amount from live data appears here. `_local/` was not opened and no tool or database was run.

Short names used below: `Recon/` is `tools/Csps.LegacyMigration/Reconciliation/`, `Tool/` is `tools/Csps.LegacyMigration/`, `MigTests/` is `tests/Csps.LegacyMigration.Tests/`, `Arch/` is `tests/Csps.ArchitectureTests/`.

## Read this first: four things that change the plan

1. **The tie rule is more than "1 ms steps".** `tools/Csps.Legacy.Shared/Mapping/TieOffsets.cs` lines 22-31 shrinks the step when the group would reach the next stored time: `min(1 ms, (next stored time - this time) / group size)`, in ticks. RESEARCH.md section 1 gives only the 1 ms part. The check must write the full rule again, without naming `TieOffsets`.
2. **The new check must not repeat a difference another area already reports.** Two tests pin the exact list of lines after a stored date is moved (see "Tests that break"). See "Avoid double lines" under `AttributionComparison.cs`.
3. **Leaving text out entirely misses a swap.** Two payments with the same date and amount, but different payer text and swapped receivers, look the same without text. Compare once with the text and once without it. The same section gives the rule.
4. **Pick the summary file by `target.Remote`, not by the `--live` option.** A `--live` string that points at this PC follows the local rules (16 D-75), so it is still a rehearsal run.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `Recon/AttributionComparison.cs` (new) | service (pure comparer) | transform | `Recon/OrderRowComparison.cs` + `Recon/CompanyExpenseRows.cs` | exact |
| `Recon/LegacyPersonLookup.cs` (new) | utility | transform | `Recon/NoteNames.cs` lines 23-68 (extract) | exact |
| `Recon/SampleOrders.cs` (new) | utility (pure picker) | transform | `Reconciler.UsedOrderType` (`Recon/Reconciler.cs` 51-63) + `Recon/RowComparison.cs` | role-match |
| `Recon/NoteNames.cs` (modify) | utility | transform | itself | exact |
| `Recon/CspsSide.cs` (modify) | model + reader | batch read | itself | exact |
| `Recon/ReconciliationResult.cs` (modify) | model | transform | itself, lines 23-37 and 174-202 | exact |
| `Recon/Reconciler.cs` (modify) | service | transform | itself, lines 31-40 | exact |
| `Recon/ReconcileCommand.cs` (modify) | command | batch, file-I/O | itself | exact |
| `Recon/RowComparison.cs` (modify, if it carries the sample list) | model | transform | itself, lines 42-53 | exact |
| `Tool/Reports/CommittedSummary.cs` (modify) | report writer | file-I/O | itself | exact |
| `Tool/Reports/PrivateReport.cs` (modify) | report writer | file-I/O | itself, `PerOrder` and `MoneyOnHand` | exact |
| `Tool/Hosting/MigrationSeams.cs` (modify) | config | n/a | itself, lines 43-44 and 63-73 | exact |
| `Tool/Program.cs` (modify) | entry / CLI | request-response | itself, lines 185-191 and 209-215 | exact |
| `MigTests/ReconcileAttributionTests.cs` (new) | test | unit + integration | `MigTests/ReconcileOrderRowTests.cs` | exact |
| `MigTests/SampleOrdersTests.cs` (new) | test | unit | `MigTests/ReconcileOrderRowTests.cs` + `MigTests/ReportTests.cs` | role-match |
| `MigTests/ReconcileTestSides.cs` (modify) | test fixture | n/a | itself, lines 59-106 | exact |
| `MigTests/ReconcilerTests.cs` (modify) | test | unit | itself, lines 357-368 | exact |
| `MigTests/ReconcileCompanyExpenseTests.cs` (modify) | test | unit | itself, lines 187-191 | exact |
| `MigTests/ReconcilerIndependenceTests.cs` (modify) | test (source scan) | static | itself, lines 20-46 and 69-84 | exact |
| `MigTests/ReconcileAgreementTests.cs` (modify) | test (cross-check) | unit | itself, lines 35-61 | exact |
| `MigTests/ReconcileStaffMatchTests.cs` (modify) | test (cross-check) | unit | itself, line 192 | exact |
| `MigTests/TargetGuardTests.cs` (modify) | test | unit | itself, lines 68-79 and 322-346 | exact |
| `MigTests/ReportTests.cs` (modify) | test | integration | itself | exact |
| `MigTests/EndToEndTests.cs` (modify) | test | integration | itself, lines 43-103 | exact |
| `MigTests/ToolHarness.cs` (modify) | test harness | n/a | itself, line 252 | exact |
| `docs/operations/legacy-cutover.md` (new) | runbook | n/a | `docs/operations/cutover-runbook.md` (steps) + `docs/operations/legacy-live-dry-run.md` (tool) | exact, partial for undo |
| `Arch/LegacyCutoverRunbookTests.cs` (new) | doc test | static | `Arch/CutoverRunbookTests.cs` + `Arch/LegacyDocsTests.cs` | exact |
| `.planning/phases/17-legacy-data-cutover/17-CUTOVER-LOG.md` (new) | record | n/a | `16-REHEARSAL-LOG.md` + `03-CUTOVER-LOG.md` | exact |
| `Arch/LegacyCutoverRecordTests.cs` (new, suggested name) | doc test | static | `Arch/LegacyRehearsalRecordTests.cs` | exact |
| `17-REHEARSAL-RECONCILIATION.md`, `17-RECONCILIATION-SUMMARY.md` (tool-written, new) | record | file-I/O | `16-RECONCILIATION-SUMMARY.md` | exact |
| `docs/operations/legacy-rehearsal.md` (modify) | runbook | n/a | itself, lines 190-204 | exact |
| `docs/operations/backup-restore.md`, `docs/operations/cloudinary-setup.md`, `docs/api/company-expenses.md` (modify) | docs | n/a | themselves | exact |
| `docs/operations/security-checklist.md`, `docs/web/release-gates.md`, `docs/operations/a11y-manual-passes.md`, `.planning/HOSTING-RECORD.md` (modify, results) | record | n/a | themselves | exact |
| `.planning/REQUIREMENTS.md`, `.planning/ROADMAP.md`, `.planning/STATE.md`, `CSPS-PRD.md` (modify, wording) | planning docs | n/a | RESEARCH.md section 8 lists each line | exact |

## Pattern Assignments

### `Recon/AttributionComparison.cs` (new; pure comparer)

**Analog 1:** `Recon/OrderRowComparison.cs`. Copy the shape: `internal static class`, one `Compare(LegacySide, CspsSide)` that returns `List<UnexplainedLine>`, the same lookups, and the "not in the target, skip" rule.

Lookups and skip (lines 25-38):
```csharp
var byNumber = csps.Orders.ToDictionary(static order => order.Number, StringComparer.Ordinal);
var items = legacy.Items.ToLookup(static row => row.OrderId);
var payments = legacy.Payments.Where(static row => row.IsDeleted != true).ToLookup(static row => row.OrderId);
var discounts = legacy.Discounts.ToLookup(static row => row.OrderId);
var expenses = legacy.Expenses.Where(static row => !row.IsCompanyExpenses && row.OrderId is not null).ToLookup(static row => row.OrderId.GetValueOrDefault());

foreach (var order in legacy.Orders.OrderBy(static order => order.OrderId))
{
    var number = BusinessDates.ExpectedNumber(order);
    if (number is null || !byNumber.TryGetValue(number, out var target))
    {
        continue;
    }
```

Multiset compare (lines 98-102) and `RowKey` (lines 122-141). Both are private today. Move them to one shared internal file in the same folder, or make them internal. Do not copy them twice.
```csharp
private static bool SameRows(List<object?[]> left, List<object?[]> right, Func<object?[], RowKey> keyOf)
{
    var counts = left.CountBy(keyOf).ToDictionary();
    return left.Count == right.Count && right.CountBy(keyOf).All(pair => counts.GetValueOrDefault(pair.Key) == pair.Value);
}
```

Values must be read the same way as the row check (lines 116-120): `ManilaDate`, `Money` (2 decimals, away from zero) and `Text` (trimmed).

**Analog 2:** `Recon/CompanyExpenseRows.cs` lines 28-63, for rows paired by legacy id: `ToLookup` by id, a `reasons` list, one joined line. Subject text (lines 70-71): `string.Create(CultureInfo.InvariantCulture, $"Company expense {legacyId}")`. Skip an id that is missing in the target: that area already reports it.

**Expected values:** the rules are in RESEARCH.md section 1 and `.planning/LEGACY-MAPPING.md` lines 439-447. The import's own copy is `tools/Csps.Legacy.Shared/Mapping/LegacyAttribution.cs` (lines 15-92) and `LegacyImportMapping.cs` line 71 (one history row, from nothing to the status, by `Orders.UpdatedBy` or the holder). Read them to understand the rules. **Do not call or name them.**

- `FullExpensesRow.SpentDate` is nullable. A test in another file uses a null one (`RowComparisonTests.cs` line 191), so the check must not throw. A null date has no expected created time and is a difference.
- An order with no `OrderDate` has no expected number and is skipped.
- Status history is a list. Compare the count too: exactly one row, `FromStatus` null, `ToStatus` equal to the order's status, the person (D-14) and the time (D-07).

**Avoid double lines.** Build each child row as three parts: the existing fields, the text, and the people and times. Then:

| What differs | Report here |
|---|---|
| A person or time column differs on its own | yes, name those columns |
| No column differs on its own, and the existing fields agree, but the whole rows do not (with or without the text part) | yes, "values are on other rows" |
| Only the existing fields or the text differ | no: `Order rows` or `Text` already reports it |

`OrderRowComparison.Differs` (lines 78-96) is the model for naming columns. Its wording form is `"{kind} rows differ: {names}"`.

**Reasons name fields only.** Never a value, name or time (16 D-11).

### `Recon/LegacyPersonLookup.cs` (new) and `Recon/NoteNames.cs`

**Analog:** `Recon/NoteNames.cs`. Move `FindUser` (lines 48-63), `Normalize` and the `Whitespace` regex (lines 65-68) as they are:
```csharp
var byUserName = _users.Where(user => Normalize(user.UserName).Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
if (byUserName.Count > 0)
{
    return byUserName.Count == 1 ? byUserName[0].Id : null;
}
var byDisplayName = _users.Where(user => Normalize($"{user.FirstName} {user.LastName}").Equals(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
return byDisplayName.Count == 1 ? byDisplayName[0].Id : null;
```

- The new class maps a legacy user to `match.StaffId` from `UserMatcher.Match(users, staff)` (`Recon/StaffMatching.cs` line 54), else `LegacyHolder.Id` (`Csps.Domain.Identity`).
- **Do not copy the `name.Length > 0` filter** (lines 30-36). It is right for names. For ids, an account with a blank name is still the right person.
- Keep the constructor `NoteNames(users, staff)` and `For(text)`. Callers: `Recon/TextComparison.cs` line 32, `MigTests/ReconcileStaffMatchTests.cs` line 192, `MigTests/ReconcileTextTests.cs` lines 326, 339 and 358.
- Keep the regex timeout and `RegexOptions.CultureInvariant`.
- **Names:** the guard is a plain text search, comments included. `LegacyPersonLookup` is safe. A name that holds `LegacyPeople`, `LegacyPersonResolver`, `LegacyAttribution`, `LegacyDates`, `TieOffsets` or `ImportPlan` is not.

### `Recon/CspsSide.cs` (modify)

- The records use optional trailing parameters whose default means "not read" (lines 22, 38, 59-77, 87). Add the new fields the same way, with an XML `<param>` line each: a default that never equals a real value. Then existing positional constructor calls still compile.
- Fields: `CreatedAtUtc`, `UpdatedById`, `UpdatedAtUtc` on all six; `StatusChangedAtUtc` and a small `CspsStatusChange` list on `CspsOrder`.
- Read (lines 115-125): add `.Include(static order => order.StatusChanges)` beside the other includes. `AsSplitQuery()` is already there. The entity is `src/Csps.Domain/Orders/OrderStatusChange.cs` (`FromStatus`, `ToStatus`, `ChangedById`, `ChangedAtUtc`).
- Company expenses go through the `Select` at line 144, child rows through `Map` (lines 171-190). Change both.
- `ReadValues()` (lines 160-169) lists text only. Ids and times need no entry, because reports never print them.

### `Recon/ReconciliationResult.cs` and `Recon/Reconciler.cs` (modify)

Area list, `ReconciliationResult.cs` lines 33-36: add one constant (suggested `People and times`) and put it at the end of `All`.

Count line, lines 174-176, is the pattern for the new line:
```csharp
public string OrderRowsLine =>
    Text($"Order rows: {Orders.Count(static row => row.CspsTotal is not null)} orders compared, {Unexplained.Where(static line => line.Area == ReconcileArea.OrderRows).DistinctBy(static line => line.Subject).Count()} differ.");
```
Print the new line in the same three ways as this one: `SummaryLines()` (line 202, which `RunLog.Targets.cs` lines 34-41 prints on screen), `CommittedSummary.cs` line 107, and the private report's Summary. The number compared must be counted by the check itself, so a check that ran on nothing shows 0. If the count needs a new value on the result, use an `init` property, so the positional constructor stays as it is.

Wire-up, `Reconciler.cs` lines 36-40: one more `unexplained.AddRange(...)`. Keep `AttributionGaps` (lines 232-254) as it is: tests pin its count and kinds (`ReconcilerTests.cs` lines 440-445).

`ExplainedClasses` gets no new class.

### `Tool/Hosting/MigrationSeams.cs` and `Tool/Program.cs` (modify: summary path)

Today (`MigrationSeams.cs` lines 43-44 and 71):
```csharp
public string SummaryPath { get; init; } = string.Empty;
SummaryPath = Path.Combine(root, ".planning", "phases", "16-legacy-data-import", "16-RECONCILIATION-SUMMARY.md"),
```
Pattern: keep `SummaryPath` for the rehearsal, add `LiveSummaryPath`, and set both in `ForOwnerPc()`. Folder: `17-legacy-data-cutover`.

Choose the file in `Program.cs` line 185, where the target is already resolved:
```csharp
var run = seams with { LocalTargetConnection = target.Connection! };
```
`target.Remote` (set in `Tool/Guards/TargetGuard.cs`, `Check`) is the right test. The reconcile verb builds its request at `Program.cs` line 212.

`MigrationSeams.ToString()` prints only the type name, so connection strings never leak. Keep that. Every line the tool prints goes through `RunLog`: `MigrationToolSourceRulesTests` fails on console use, exception text or a file named `*Runner.cs` in the tool.

### `Recon/ReconcileCommand.cs` and `Tool/Reports/CommittedSummary.cs` (modify)

- Add the kind to `ReconcileRequest` (line 13) as an optional last parameter. Many tests build it with 4 to 6 positional values.
- `CommittedSummary.Render` is called with 4 values by `ReconcileOrderRowTests.cs` line 40, and `Save` with 5 by `ReportTests.cs`. Add the new parameter last, with the rehearsal as its default.
- Put `Database: rehearsal` or `Database: live` right after the result line (line 62), before the first `## ` heading. Never a real name.
- **Privacy words:** `TemplateWords()` (lines 143-158) learns the template's own words by rendering an empty result. It renders one kind only, so add the words of the other kind by hand. Otherwise a stored value that is just that word would refuse the summary.
- `KeptCreated` (lines 160-169) keeps the created stamp of an existing file. The two new paths start fresh.

### `Recon/SampleOrders.cs` (new) and `Tool/Reports/PrivateReport.cs`

- Picker style: `Reconciler.UsedOrderType` (lines 51-63): pure, ordered, tie goes to the lowest id. Same data gives the same list.
- Figures come from `OrderFigureRow` (`ReconciliationResult.cs` lines 91-106): number, `ExpectedTotal`, `ExpectedPaid`, `ExpectedBalance`. Categories come from the raw `LegacySide` rows (`Payments` with `IsDeleted == true` for a deleted payment).
- Table style: `PrivateReport.PerOrder` (lines 118-132). Use `Heading`, `Line`, `Count`, `ReportFormat.Cell` for text and `ReportFormat.Money` for amounts.
- Carry the list on an `init` property, for example on `RowComparisonResult`: 8 places call its 4-value constructor. `ReconcileCommand.Finish` line 74 can replace the rows with planted ones in tests, so an empty list must render cleanly.
- `CommittedSummary` must never read the list. Add a test that no picked number is in the summary.
- The report's class comment (lines 7-11) names its sections. Update it.

---

### `MigTests/ReconcileAttributionTests.cs` (new)

**Analog:** `MigTests/ReconcileOrderRowTests.cs`.

- Unit form (lines 43-50): `ReconcileTestSides.Clean()`, change one value with `with { ... }`, then assert the exact line.
- Helpers (lines 291-298): `Lines(sides)` filters by area. `ShouldFailWith` asserts the one line and `Passed` false.
- One `[Theory]` with an `[InlineData]` per field (lines 123-129), so removing a field from the check fails a test.
- Integration form (lines 260-286): import, reconcile passes, move stored values with `ExecuteUpdateAsync` through `harness.Target.CreateContext()`, reconcile fails with only the expected reasons.
- Count line (lines 24-41): `ShouldSay` checks both the screen lines and the committed summary.
- A matched person: `ReportTests.cs` has `AddAdminAsync` (line 578) and `ConfirmedPeopleWithThirdMatched` (line 569). Without one, every fake person is the holder, and a wrong-person bug would not show.
- Cases to cover: the list at the end of RESEARCH.md "Validation Architecture", plus a tie group whose next stored time is closer than 1 ms per order, and two payments that differ only in text with swapped receivers.

Agreement with the import: `ReconcileAgreementTests.cs` lines 35-61 feeds both sides the same made-up rows and compares the answers. A test may use both; the reconciler may not. Use it for ties, the updated stamp and the status-changed time.

### `MigTests/ReconcileTestSides.cs` (modify)

`Clean()` (lines 59-106) has no `CreatedBy` on any legacy row but credits every CSPS row to `Staff`. By the rules all of them belong to the holder, so every "clean" test fails until this changes:

- Creator becomes `LegacyHolder.Id` on all rows.
- Orders 1 and 2 share one stored date, so order 2 is created 1 ms later. Its item and discount have no date of their own, so they take that same time.
- Status-changed time: order 1 is its expense date (3 days after the order), order 2 its expense date (4 days after).
- `UpdatedBy` is blank, so nothing is updated. The history row is by the holder.

A small helper that sets the stamps of one order would keep the edited tests short. Write the values in the test kit; do not call the import's rules.

### `docs/operations/legacy-cutover.md` (new runbook)

**Step format:** `docs/operations/cutover-runbook.md` lines 7-15 explain it and lines 47-62 show one step. Heading `## Step N. Title`, then `**Who:**`, `**What to do:**`, `**Paste back:**`, `**Claude checks:**`, `**Stop if:**`. "Go one step at a time. Do not start step N+1 until Claude has said step N is verified." Copy "Rules for the whole day" (lines 17-22) and the masked name forms.

**Tool wording:** `docs/operations/legacy-live-dry-run.md` lines 65-90 (message table) and `docs/operations/legacy-rehearsal.md`, "The live route". Quote tool sentences exactly.

**Undo and rebuild:** `cutover-runbook.md` "If something goes wrong" (lines 282-294) and Steps 3, 4, 6 and 8. The control-panel restore has never been seen, so this part has no proven model. Use RESEARCH.md section 3.

**Privacy rules the tests apply** (`Arch/MarkdownDoc.cs` lines 15-31): no email, `C:\Work` or user path, IP address, `(localdb)`, `Server=` or `Database=`, or any host that is not on the allowed list. The shop's own address is **not** on that list. Write "the site" or `/health`. The preflight line holds a `C:\Work` path, so link to `docs/development.md` or the backup guide instead of quoting it. No long dash and no peso sign.

### `Arch/LegacyCutoverRunbookTests.cs` (new)

Steps and labels: `Arch/CutoverRunbookTests.cs` lines 213-229. That test checks four labels. The new one checks all five, so add `What to do`.
```csharp
foreach (var label in new[] { "Who", "Paste back", "Claude checks", "Stop if" })
{
    Regex.IsMatch(section, $@"^\*\*{label}:\*\*", RegexOptions.Multiline | RegexOptions.CultureInvariant)
        .ShouldBeTrue($"Step {number} has no '**{label}:**' line.");
}
```

Sentences that must match the tool: `Arch/LegacyDocsTests.cs` lines 677-713, with `ToolSource()` (lines 724-727, private, so move it or copy it):
```csharp
doc.ShouldContain(sentence.TrimEnd(), Case.Sensitive, $"The steps must quote: {sentence}");
tool.ShouldContain(sentence.TrimEnd(), Case.Sensitive, $"The tool no longer prints: {sentence}");
```
A sentence with a number is checked as two fixed halves (lines 49-53 and 715-720).

Timestamp, privacy, dashes, masked host and database: `LegacyDocsTests.cs` lines 615-628.

### `17-CUTOVER-LOG.md` (new) and its record test

How Phase 16 did it (`16-22-PLAN.md`, Tasks 1 to 3):

1. The owner runs the commands and pastes step times, exit codes and the result line only.
2. The owner reads the private report and signs off in their own words. No agent message stands in for it.
3. Claude writes the test first, then the log from the paste. It appends the sign-off to the phase CONTEXT as the next free number and keeps the tool-written summary as it is.

Ruling form to copy (16 D-126, D-140): "The owner signed off the rehearsal reconciliation report of (date): 100%, zero unexplained differences. (owner, (date))". Phase 17's next free number is **D-22**.

- Log layout: `16-REHEARSAL-LOG.md`: date, commit, `Signed off: 16 D-NN`, one table per run (Step, Seconds, Exit code), then "Reconciliation: 100%, zero unexplained differences."
- For the day itself, the table of `03-CUTOVER-LOG.md` fits: Step, Date, Evidence, Checked by Claude.
- Test: `Arch/LegacyRehearsalRecordTests.cs`. `LogCitesTheOwnersSignOffRuling` (lines 48-59) checks that the cited ruling exists, says "signed off" and is marked `(owner, `. `RecordIsCountsOnly` (lines 61-71) blocks the peso sign, `@`, passwords and unmasked hosts. Change the pattern at line 93 to `17 D-`. Take the database check from `LegacyLiveDryRunRecordTests.cs`.
- A test may only require a record after that record exists. Write it in the plan that makes the record, or CI stays red.

A reconcile alone, with no new rehearsal, is the 16 D-133 and D-140 precedent.

## Shared Patterns

### The reconciler stays independent
**Source:** `MigTests/ReconcilerIndependenceTests.cs` lines 20-48 and 86-102
**Apply to:** every file in `Recon/`

It scans each file as plain text, comments included, for 24 import names and 5 write calls. It also fails if a member signature uses a type outside `Csps.LegacyMigration.Reconciliation` and `Csps.Legacy.Shared.Source`. So a reconciler type may not take `MigrationSeams` or a type from `Reports`. Put a "rehearsal or live" enum in the Reconciliation namespace. New files are picked up by themselves.

### Null checks, culture and comments
**Source:** `Recon/OrderRowComparison.cs` lines 21-22, `Recon/ReconciliationResult.cs` line 215
**Apply to:** all new tool code

`ArgumentNullException.ThrowIfNull` first, `CultureInfo.InvariantCulture` for all text, `static` lambdas, `ConfigureAwait(false)` on awaits, XML comments that cite the ruling. Comments say what the code does, with no history.

### Database reads
**Source:** `Recon/TargetReadContext.cs` lines 90-107
**Apply to:** any new read in the reconcile step

Only LINQ through this read-only context. Its transaction is never committed. No SQL text.

### Doc tests
**Source:** `Arch/MarkdownDoc.cs` (`Read`, `HasTimestampLine`, `SectionAfter`, `TableAfter`, `PrivateDetailsIn`)
**Apply to:** all new and changed docs

## Tests that break, and why

| Test | What it pins | What to do |
|---|---|---|
| `ReconcileCompanyExpenseTests.TheAreaNamesAreTheOnesTheReportsAlreadyPrint` (187-191) | the 9 area names, in order | add the new name at the end |
| `ReconcilerTests.CleanSnapshotsPass` (176) and `ANullStoredLegacyTotalIsItsOwnNonBlockingLine` (297) | `Clean()` passes | fixed by new `Clean()` values |
| `ReconcilerTests.TheNumberYearFollowsTheManilaDateAtTheNewYear` (358-368) | passes after order 1 moves to another date | the move also changes order 1's created, item, discount and status times, and removes order 2's 1 ms tie step. Set the new stamps in the test |
| `ReportTests.AnUnexplainedResultAlwaysExitsTwo...` (501-521) | `Clean()` passes in two of its four cases | fixed by new `Clean()` values |
| `ReconcileCompanyExpenseTests.AMovedCompanyExpenseDate...` (43) | exactly one unexplained line | holds if the new check leaves existing fields to their own area |
| `ReconcileOrderRowTests.ARealImportPassesAndEachStoredFieldMovedAfterItFails` (282-284) | every line is in `Order rows` | same |
| `TargetGuardTests.TheOwnerPcDefaultsAllowOnlyTheRehearsalDatabase` (77) | the Phase 16 file name | change first, and pin both new names |
| `ReportTests.ThePrivateReportHasTheSevenSectionsInOrder` (118) | exactly 7 sections, in order | add "Sample orders" and rename the test |
| `LegacyDocsTests` (425-476, 677-721) | quoted tool sentences in two guides | change the guide and the tool together |

These paths name the Phase 16 file but do not break. Rename them for clarity: `ToolHarness.cs` line 252 (used through line 809) and `ReconcileTestSides.cs` line 123. If a `LiveSummaryPath` is added, the harness must set it to a temp path too.

**Leave alone:** `Arch/LegacyRehearsalRecordTests.cs` line 14 and the Phase 16 summary it reads. That file is the signed record.

**No change needed:** `tools/scripts/Invoke-LegacyRehearsal.ps1` never names the summary path. It only runs the `reconcile` verb (line 346).

`RowComparisonTests.cs` has its own small pair of sides (lines 181-225) with old attributions. It never asserts `Passed`, so it only needs the check not to throw.

For the live route in tests, copy `TargetGuardTests` lines 322-346: a `probe` verb with a made-up live string that captures the seams it gets. It opens no connection, so it can prove which summary path a remote run uses.

## Wording and records: what tests hold in place

| File | Rule | Source |
|---|---|---|
| `docs/operations/backup-restore.md` | must keep the text `D-51`. Say it is closed by 17 D-05 | `RestoreDrillScriptTests.cs` lines 353-372 |
| `docs/operations/security-checklist.md` | a Done row cites a test or workflow and a real date. It is signed only when no row is Pending, with exactly `Signed: owner, YYYY-MM-DD` | `SecurityChecklistDocTests.cs` |
| Same file, evidence rulings | the test reads owner rulings from **14-CONTEXT.md** only (line 22). Citing a 17 ruling as evidence may fail. Keep `14 D-39` in the pin row | same |
| Same file, live setup row | must keep the text `14 D-76` and `Plan 14-28`. Done only when all six steps read Done and D.1 to D.3 read Pass | `ReleaseChecklistDocTests.cs` lines 154-169 |
| `docs/web/release-gates.md` section 5 | a result cell is only `Not run`, `Done yyyy-MM-dd` or `Fail: reason`. Step 5 already reads Done, so the Gallery check goes into another cell of that row | same, line 197 |
| `.planning/HOSTING-RECORD.md` | a Verified fact needs an observed result and a `yyyy-MM-dd` date, and no secret | `HostingRecordTests.cs` |
| `docs/operations/legacy-live-dry-run.md` | must keep "after Phase 17" in "If it cannot connect" | `LegacyDocsTests.cs` line 647 |
| `docs/operations/legacy-rehearsal.md` | line 204 names the old path; the "It compares" paragraph and the report reading list need the new check and section | no test pins the path today; add one |

The search found no test that pins the CUT-01 to CUT-03 text, the Phase 17 roadmap entry, `docs/api/company-expenses.md` or `docs/operations/cloudinary-setup.md`. New doc-fact tests can require the new wording.

## No Analog Found

| File or part | Role | Reason |
|---|---|---|
| Undo practice and rebuild sections of `legacy-cutover.md` | runbook | The control-panel restore was never done on this site. Use RESEARCH.md section 3 and the finished Phase 3 steps |
| Two-week watch checklist | runbook | No recurring owner checklist exists. Use RESEARCH.md "Watch checklist" |

## Metadata

**Analog search scope:** `tools/Csps.LegacyMigration`, `tools/Csps.Legacy.Shared`, `tests/Csps.LegacyMigration.Tests`, `tests/Csps.Legacy.Testing`, `tests/Csps.ArchitectureTests`, `docs/operations`, `.planning/phases/03-*` and `16-*`
**Method:** main tool, fixture and record-test files read in full; larger test files, guides and plans read in the parts cited
**Not done:** no build, test, tool or database run. The break list comes from reading the code
**Pattern extraction date:** 2026-12-23
