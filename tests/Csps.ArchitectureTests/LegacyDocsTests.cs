using System.Globalization;
using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Doc-lint for the Phase 15 legacy schema record (MIG-01, SC2) and the legacy mapping (MIG-02, SC3). The repo is public, so
/// both docs hold counts and schema names only: these checks keep their shape, their timestamp line and their privacy.
/// </summary>
public sealed class LegacyDocsTests
{
    private const string SchemaPath = ".planning/LEGACY-SCHEMA.md";
    private const string MappingPath = ".planning/LEGACY-MAPPING.md";
    private const string NotMigrated = "Not migrated:";
    private const string RunbookPath = "docs/operations/legacy-fit-check.md";
    private const string RunbookHeading = "## Discovery runs (Phase 15)";
    private const string RootRulesPath = "CLAUDE.md";
    private const string ProjectRulesPath = ".claude/CLAUDE.md";
    private const string DevelopmentGuidePath = "docs/development.md";
    private const string TablesHeading = "## Tables";
    private const string RehearsalPath = "docs/operations/legacy-rehearsal.md";
    private const string RehearsalScript = "tools/scripts/Invoke-LegacyRehearsal.ps1";
    private const string ToolFolder = "tools/Csps.LegacyMigration";
    private const string LiveDryRunPath = "docs/operations/legacy-live-dry-run.md";
    private const string SqlHostSuffix = "site4now.net";
    private const string MaskedSqlHost = "sql####.site4now.net";
    private const string MaskedDatabase = "db_…_cspsdb";
    private const char PesoSign = '₱';
    private const string TransfersPartlyThere = "Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again.";

    private static readonly string[] RequiredSections =
    [
        "## How this record was made",
        "## Database",
        "## Tables",
        "## Columns",
        "## Keys and links",
        "## Other objects",
        "## Value shapes",
        "## People in records",
        "## User accounts",
        "## Anomalies",
        "## Image storage",
        "## What this record leaves out",
    ];

    private static readonly string[] RequiredTables = ["Orders", "MoneyTransfers", "OrderImages", "__EFMigrationsHistory"];

    // Tool sentences that hold a number: the doc shows {n}, the tool holds the fixed halves around its own number.
    private static readonly (string Before, string After)[] ToolSentencesWithANumber =
    [
        ("The target database is missing migrations: ", " to apply. Apply the reviewed script first."),
        ("The target database has migrations this tool does not know: ", ". Use the tool build that matches the database."),
    ];

    // The rehearsal script's own sentences: each is quoted in the steps exactly as the script prints it.
    private static readonly string[] ScriptSentences =
    [
        "The _local folder was not found. Put the verified backup in it first.",
        "Refusing to run: the _local folder must not be a link.",
        @"Refusing to run: _local\legacy-migration must not be a link.",
        "The shared-machine preflight script was not found. Run the rehearsal on the owner PC.",
        "sqlcmd was not found. Install the SQL Server command-line tools, then run this again.",
        "The email in the Manager file is not a plain address. Nothing was dropped.",
        @"The Manager file was not found: _local\legacy-migration\rehearsal-manager.txt. Create it with the keys email, first-name and last-name.",
        @"The Admins file was not found: _local\legacy-migration\rehearsal-admins.txt. Create it as the rehearsal guide says.",
        "LocalDB could not be started.",
        "The step stopped with an error. No details are printed.",
        "The bootstrap command did not seed the Manager (exit codes: 2 refused, 64 a problem with the arguments or settings, 1 failed).",
        @"The rehearsal finished and the reconciliation passed. The step times are saved in _local\legacy-migration.",
        "Read the preflight lines above. If another project is busy, press Ctrl+C now and wait. Nothing has been changed yet.",
        "Press Enter to start the rehearsal, or Ctrl+C to stop",
    ];

    // Script sentences with a variable in them: the fixed parts the script holds, and how the steps show the sentence.
    private static readonly (string[] Parts, string Shown)[] ScriptSentencesWithAPlaceholder =
    [
        (["The Manager file has no value for the key: ", "$key."], "The Manager file has no value for the key: {key}."),
        (["The Manager file has a value that is longer than ", "100 characters for the key: $key. Nothing was dropped."], "The Manager file has a value that is longer than 100 characters for the key: {key}. Nothing was dropped."),
        (["The Manager file has extra punctuation at the end of the key: ", "$key. Nothing was dropped."], "The Manager file has extra punctuation at the end of the key: {key}. Nothing was dropped."),
        (["The Manager file still has an angle bracket in the key: ", "$key. Nothing was dropped."], "The Manager file still has an angle bracket in the key: {key}. Nothing was dropped."),
        (["The build of ", " failed (exit code ", "). Nothing was changed."], "The build of {project} failed (exit code {n}). Nothing was changed."),
        (["The local tools could not be restored (exit code ", "). Nothing was changed."], "The local tools could not be restored (exit code {n}). Nothing was changed."),
        (["The Admins file was refused (exit code ", "). Nothing was dropped."], "The Admins file was refused (exit code {n}). Nothing was dropped."),
        (["The rehearsal stopped at the step '", "' (exit code ", "). Nothing after it was run."], "The rehearsal stopped at the step '{name}' (exit code {n}). Nothing after it was run."),
    ];

    // The refusals of the Admins file with no variable in them.
    private static readonly string[] AdminsFileSentences =
    [
        "The Admins file was not found: _local/legacy-migration/rehearsal-admins.txt. Create it with the keys email, first-name and last-name for each of the 3 people.",
        "The Admins file could not be read. Save it as UTF-8 text and close it in other programs.",
        "The Admins file must hold exactly 3 people.",
        "The Admins file has a line that is not in the form key=value.",
        "The Admins file has a key that is not email, first-name or last-name.",
        "The Admins file must start each person with the key: email.",
        "The Admins file has the same email for two people.",
    ];

    // The refusals that name a key or a person: the fixed parts the tool holds, in order on one line, and how the steps show the sentence.
    private static readonly (string[] Parts, string Shown)[] AdminsFileSentencesWithAPlaceholder =
    [
        (["The Admins file has no value for the key: ", " (person ", ")."], "The Admins file has no value for the key: {key} (person {n})."),
        (["The Admins file has a key twice: ", " (person ", ")."], "The Admins file has a key twice: {key} (person {n})."),
        (["The Admins file has an email that is not a plain address (person ", ")."], "The Admins file has an email that is not a plain address (person {n})."),
        (["The Admins file has a value that is longer than 100 characters for the key: ", " (person ", ")."], "The Admins file has a value that is longer than 100 characters for the key: {key} (person {n})."),
        (["The Admins file has extra punctuation at the end of the key: ", " (person ", ")."], "The Admins file has extra punctuation at the end of the key: {key} (person {n})."),
        (["The Admins file still has an angle bracket in the key: ", " (person ", ")."], "The Admins file still has an angle bracket in the key: {key} (person {n})."),
        (["The Admins file has the same email as the Manager file (person ", ")."], "The Admins file has the same email as the Manager file (person {n})."),
    ];

    // The refusals of the two files for an angle bracket that is left, as the steps show them.
    private static readonly string[] AngleBracketSentences =
    [
        "The Admins file still has an angle bracket in the key: {key} (person {n}).",
        "The Manager file still has an angle bracket in the key: {key}. Nothing was dropped.",
    ];

    // The three forms of the commit line, with a placeholder for the 40 hex characters.
    private static readonly string[] CommitLineForms =
    [
        "Commit: {40 hex characters} (working tree clean)",
        "Commit: {40 hex characters} (working tree has changes)",
        "Commit: unknown (git could not be read)",
    ];

    // The final order of the '## ' headings of LEGACY-MAPPING.md.
    private static readonly string[] MappingSections =
    [
        "## How to read this map",
        "## Scope and gate",
        "## AspNetRoleClaims",
        "## AspNetRoles",
        "## AspNetUserClaims",
        "## AspNetUserLogins",
        "## AspNetUserRoles",
        "## AspNetUserTokens",
        "## AspNetUsers",
        "## Discounts",
        "## Expenses",
        "## MoneyTransfers",
        "## OrderImages",
        "## OrderItems",
        "## OrderTypes",
        "## Orders",
        "## Payments",
        "## Statuses",
        "## __EFMigrationsHistory",
        "## Value rules",
        "## Received by rule (MIG-09)",
        "## Paid by and creator attribution (MIG-10)",
        "## Proposals",
        "## Open questions for the owner",
        "## Rulings real data stresses",
        "## Proposed roadmap and requirement wording",
        "## Approval",
    ];

    private static readonly string[] ValueRuleSubsections =
    [
        "### Order numbers",
        "### Order status and unfinished orders",
        "### Dates",
        "### Totals",
        "### Lists",
        "### People",
        "### Money on hand and transfers",
        "### Who and when columns",
        "### Deleted records",
        "### Images",
    ];

    [Fact]
    public void LegacySchemaHasItsTimestampLine()
    {
        MarkdownDoc.HasTimestampLine(MarkdownDoc.Read(SchemaPath)).ShouldBeTrue(
            "LEGACY-SCHEMA.md needs the '*Created: ... · Updated: ...*' line under its title.");
    }

    [Fact]
    public void LegacySchemaHoldsNoPrivateDetail()
    {
        var text = MarkdownDoc.Read(SchemaPath);

        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty("The schema record is public: no email, path, server, address or host.");
        text.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The schema record holds no amount, so no peso sign.");
    }

    [Fact]
    public void LegacySchemaHasEverySectionInOrder()
    {
        var headings = MarkdownDoc.Lines(MarkdownDoc.Read(SchemaPath))
            .Where(static line => line.StartsWith("## ", StringComparison.Ordinal))
            .Select(static line => line.Trim())
            .ToList();

        headings.ShouldBe(RequiredSections, ignoreOrder: false, customMessage: "LEGACY-SCHEMA.md must hold these twelve sections once each, in this order.");
    }

    [Fact]
    public void LegacySchemaListsSeventeenTablesWithRowCounts()
    {
        var (header, rows) = MarkdownDoc.TableAfter(MarkdownDoc.Read(SchemaPath), TablesHeading);

        string.Join(" | ", header).ShouldBe("Table | Rows");
        rows.Count.ShouldBe(17, "The legacy database has 17 tables.");
        foreach (var row in rows)
        {
            long.TryParse(row[1], NumberStyles.None, CultureInfo.InvariantCulture, out _).ShouldBeTrue(
                $"The row count of '{row[0]}' must be a whole number, not '{row[1]}'.");
        }

        var names = rows.Select(static row => row[0]).ToList();
        names.Distinct(StringComparer.Ordinal).Count().ShouldBe(17, "Each table is listed once.");
        foreach (var required in RequiredTables)
        {
            names.ShouldContain(required);
        }
    }

    [Fact]
    public void RunbookExplainsBothDiscoveryVerbs()
    {
        var runbook = MarkdownDoc.Read(RunbookPath);
        var section = string.Join('\n', MarkdownDoc.SectionAfter(runbook, RunbookHeading));

        foreach (var phrase in new[] { "-- schema", "-- review", "legacy-discovery", "people-overrides.md", "Restore-BackupDrill.ps1 -Drop", "Nothing to drop." })
        {
            section.ShouldContain(phrase, Case.Sensitive, $"The Phase 15 runbook section must mention '{phrase}'.");
        }

        MarkdownDoc.HasTimestampLine(runbook).ShouldBeTrue("The runbook needs its '*Created: ... · Updated: ...*' line.");
        MarkdownDoc.PrivateDetailsIn(runbook).ShouldBeEmpty("The runbook is public: no email, path, server, address or host.");
    }

    [Fact]
    public void LegacyMappingHasItsTimestampLine()
    {
        MarkdownDoc.HasTimestampLine(MarkdownDoc.Read(MappingPath)).ShouldBeTrue(
            "LEGACY-MAPPING.md needs the '*Created: ... · Updated: ...*' line under its title.");
    }

    [Fact]
    public void LegacyMappingHoldsNoPrivateDetail()
    {
        var text = MarkdownDoc.Read(MappingPath);

        MarkdownDoc.PrivateDetailsIn(text).ShouldBeEmpty("The mapping is public: no email, path, server, address or host.");
        text.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The mapping holds no amount, so no peso sign.");
    }

    [Fact]
    public void LegacyMappingWaitsForApprovalOrRecordsIt()
    {
        var approval = string.Join('\n', MarkdownDoc.SectionAfter(MarkdownDoc.Read(MappingPath), "## Approval"));

        var waiting = approval.Contains("Waiting for the owner", StringComparison.Ordinal);
        var approved = Regex.IsMatch(approval, @"Approved by the owner on \d{4}-\d{2}-\d{2}", RegexOptions.CultureInvariant)
            && Regex.IsMatch(approval, @"\bD-\d+\b", RegexOptions.CultureInvariant);

        (waiting || approved).ShouldBeTrue("'## Approval' must say 'Waiting for the owner' or 'Approved by the owner on <date>' with a D-number.");
    }

    [Fact]
    public void LegacyMappingMapsEveryOrdersColumn()
    {
        var modeled = SchemaColumnsOf(MarkdownDoc.Read(SchemaPath), "Orders");
        modeled.Count.ShouldBe(15, "LEGACY-SCHEMA.md lists 15 Orders columns.");

        var (header, rows) = MarkdownDoc.TableAfter(MarkdownDoc.Read(MappingPath), "## Orders");
        string.Join(" | ", header).ShouldBe("Legacy column | CSPS target | Rule");

        var mapped = rows.Select(static row => row[0].Trim('`')).ToList();
        foreach (var column in modeled)
        {
            mapped.ShouldContain(column, $"The Orders map has no row for the column {column}.");
        }

        foreach (var row in rows)
        {
            var target = row[1];
            target.ShouldNotBeNullOrWhiteSpace($"The target of Orders.{row[0]} is empty.");
            if (target.StartsWith(NotMigrated, StringComparison.Ordinal))
            {
                target[NotMigrated.Length..].Trim().ShouldNotBeEmpty($"Orders.{row[0]} says 'Not migrated:' with no reason.");
            }
        }
    }

    [Fact]
    public void LegacyMappingNamesPeopleOnlyByPseudonym()
    {
        var text = MarkdownDoc.Read(MappingPath);
        text.Contains('@', StringComparison.Ordinal).ShouldBeFalse("The mapping holds no '@': no email and no handle.");

        var rows = SubsectionLines(text, "### People").Where(static line => line.StartsWith('|')).Skip(2).Select(MarkdownDoc.Cells).ToList();
        rows.Count.ShouldBeGreaterThan(0, "'### People' needs the pseudonym table.");
        foreach (var row in rows)
        {
            Regex.IsMatch(row[0], @"^Legacy staff [1-9]\d*$", RegexOptions.CultureInvariant).ShouldBeTrue(
                $"The first cell of a People row must be 'Legacy staff N', not '{row[0]}'.");
        }
    }

    [Fact]
    public void LegacyMappingCitesEveryPhaseDecision()
    {
        var text = MarkdownDoc.Read(MappingPath);

        for (var number = 1; number <= 19; number++)
        {
            var id = $"D-{number.ToString("00", CultureInfo.InvariantCulture)}";
            MarkdownDoc.ContainsId(text, id).ShouldBeTrue($"LEGACY-MAPPING.md never cites {id}.");
        }
    }

    [Fact]
    public void LegacyMappingHasEverySectionInOrder()
    {
        var lines = MarkdownDoc.Lines(MarkdownDoc.Read(MappingPath));
        var headings = lines.Where(static line => line.StartsWith("## ", StringComparison.Ordinal)).Select(static line => line.Trim()).ToList();

        headings.ShouldBe(MappingSections, ignoreOrder: false, customMessage: "LEGACY-MAPPING.md must hold these sections once each, in this order, with '## Approval' last.");

        var valueRules = SubsectionHeadingsOf(lines, "## Value rules");
        valueRules.ShouldBe(ValueRuleSubsections, ignoreOrder: false, customMessage: "'## Value rules' must hold these subsections once each, in this order.");

        var (_, whoAndWhen) = TableUnder(lines, "### Who and when columns");
        whoAndWhen.Count.ShouldBe(16, "D-18 lists 16 who-and-when columns.");
    }

    [Fact]
    public void LegacyMappingProposesP1ToP10()
    {
        var lines = MarkdownDoc.Lines(MarkdownDoc.Read(MappingPath));
        var proposals = SubsectionBlocks(lines, "## Proposals");

        proposals.Keys.ShouldBe(Enumerable.Range(1, 10).Select(static number => $"P{number}"), ignoreOrder: false, customMessage: "'## Proposals' must hold P1 to P10, once each, in order.");
        foreach (var (id, block) in proposals)
        {
            block.ShouldContain("What changes:", Case.Sensitive, $"{id} needs 'What changes:'.");
            block.ShouldContain("Why:", Case.Sensitive, $"{id} needs 'Why:'.");
            block.ShouldContain("Kind:", Case.Sensitive, $"{id} needs 'Kind:'.");
            Regex.IsMatch(block, @"Door: [^\n]*(reversible|costly|additive)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).ShouldBeTrue($"{id} needs a 'Door:' line with reversible, costly or additive.");
        }

        proposals["P2"].ShouldContain("security-sensitive", Case.Insensitive);
        proposals["P6"].ShouldContain("additive schema", Case.Insensitive);
        proposals["P6"].ShouldContain("owner's approval", Case.Insensitive);
        proposals["P10"].ShouldContain("Ruled: D-20", Case.Sensitive);
    }

    [Fact]
    public void LegacyMappingPutsEveryOpenQuestionToTheOwnerRecommendationFirst()
    {
        var lines = MarkdownDoc.Lines(MarkdownDoc.Read(MappingPath));
        var questions = SubsectionBlocks(lines, "## Open questions for the owner");

        for (var number = 1; number <= 10; number++)
        {
            questions.ShouldContainKey($"Q{number}");
        }

        var settled = new Dictionary<string, string> { ["Q2"] = "Ruled: D-29", ["Q8"] = "Ruled: D-20", ["Q9"] = "Ruled: D-21" };
        foreach (var (id, block) in questions)
        {
            if (settled.TryGetValue(id, out var ruling))
            {
                block.ShouldContain(ruling, Case.Sensitive, $"{id} is settled and must show '{ruling}'.");
                continue;
            }

            var recommended = block.IndexOf("Recommended:", StringComparison.Ordinal);
            var others = block.IndexOf("Other options:", StringComparison.Ordinal);
            recommended.ShouldBeGreaterThanOrEqualTo(0, $"{id} needs 'Recommended:'.");
            others.ShouldBeGreaterThan(recommended, $"{id} needs 'Other options:' after the recommendation.");
        }

        MarkdownDoc.Lines(MarkdownDoc.Read(MappingPath)).Count(static line => line.Contains("Ruled: D-", StringComparison.Ordinal)).ShouldBeGreaterThanOrEqualTo(4);
    }

    [Fact]
    public void LegacyMappingCitesTheExecutionRulings()
    {
        var text = MarkdownDoc.Read(MappingPath);

        foreach (var id in new[] { "D-20", "D-21", "D-28", "D-29", "D-30", "D-31" })
        {
            MarkdownDoc.ContainsId(text, id).ShouldBeTrue($"LEGACY-MAPPING.md never cites {id}.");
        }
    }

    [Fact]
    public void LegacyMappingProposesTheRoadmapAndRequirementWording()
    {
        var lines = MarkdownDoc.Lines(MarkdownDoc.Read(MappingPath));
        var (header, rows) = TableUnder(lines, "## Proposed roadmap and requirement wording");

        string.Join(" | ", header).ShouldBe("Where | Current text | Proposed text | Basis");
        var where = rows.Select(static row => row[0]).ToList();
        foreach (var expected in new[] { "MIG-03", "MIG-04", "MIG-05", "MIG-06", "MIG-09", "MIG-10", "Phase 16 goal", "Phase 16 SC2", "Phase 16 SC3", "Phase 16 owner-decision bullets", "Phase 17 SC3" })
        {
            where.ShouldContain(row => row.Contains(expected, StringComparison.Ordinal), $"The wording table has no row for {expected}.");
        }

        foreach (var row in rows)
        {
            row[1].ShouldNotBeNullOrWhiteSpace($"The current text of '{row[0]}' is empty.");
            row[2].ShouldNotBeNullOrWhiteSpace($"The proposed text of '{row[0]}' is empty.");
        }
    }

    [Fact]
    public void RehearsalStepsExistWithTheirTimestampAndNoPrivateDetail()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        MarkdownDoc.HasTimestampLine(doc).ShouldBeTrue("The rehearsal steps need their created and updated line under the title.");
        MarkdownDoc.PrivateDetailsIn(doc).ShouldBeEmpty("The rehearsal steps are public: no email, path, server, address or host.");
        doc.Contains('\u2014', StringComparison.Ordinal).ShouldBeFalse("No em dash.");
        doc.Contains('\u2013', StringComparison.Ordinal).ShouldBeFalse("No en dash.");
        doc.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The steps hold no amount.");
    }

    [Fact]
    public void RehearsalStepsNameTheScriptTheManagerFileItsKeysAndThePassBar()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        foreach (var phrase in new[]
        {
            "Invoke-LegacyRehearsal.ps1",
            "-StopAfterOrders",
            "rehearsal-manager.txt",
            "email=",
            "first-name=",
            "last-name=",
            "must be the address of `Legacy staff 5`",
            "Manager seeded",
            "two clean runs in a row",
            "one interrupted run",
            "Never run the import against a database staff have started using.",
            "Result: pass",
            "exit code",
        })
        {
            doc.ShouldContain(phrase, Case.Sensitive, $"The rehearsal steps must mention '{phrase}'.");
        }

        var paste = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## What to paste back"));
        foreach (var phrase in new[] { "exit codes", "step times", "result line", "never" })
        {
            paste.ShouldContain(phrase, Case.Insensitive, $"'What to paste back' must say '{phrase}'.");
        }

        paste.ShouldContain("names, amounts or connection strings", Case.Insensitive);
    }

    [Fact]
    public void RehearsalStepsQuoteTheMessagesTheToolPrintsAndTheRulingsAgree()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);
        var tool = ToolSource();

        // Each sentence is quoted in the steps exactly as the tool prints it.
        foreach (var sentence in new[]
        {
            "Rehearsal database ready.",
            "This backup is not the verified file.",
            "The restore does not match the receipt.",
            "The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first.",
            "The backup file or its receipt could not be read.",
            "The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again.",
            "The dry run passed, but its receipt could not be saved, so a real run will be refused.",
            "Run a dry run first: no recent passing dry run matches this backup and target.",
            "The matched staff accounts are not the ones the dry run saw. Run the dry run again and check the people.",
            "Refusing: this database is not the rehearsal database.",
            "Refusing: a server that is not on this PC needs --live.",
            "Refusing: the live connection must be encrypted (Encrypt=True or Strict).",
            "Refusing: the typed name is not the database name.",
            "Refusing: AttachDBFilename is not allowed.",
            "Refusing: Failover Partner is not allowed.",
            "Type the database name to continue:",
            "Connection string (hidden): ",
            "This database already holds the full legacy import.",
            "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved.",
            "orders, as asked. Run import again to finish the rest.",
            "Reconciliation: passed. Every difference is explained.",
            "The import stopped before its summary entry was saved. Records saved before this stay saved. Ask for help before running it again.",
            "--stop-after-orders works only on the local rehearsal database, not with --live.",
            "The rehearsal database's compatibility level is not 170.",
            "The rehearsal database could not be reset. No details are printed. Check that LocalDB is running and that nothing else is using the rehearsal database, then run it again.",
            "The reset was stopped. Run rehearsal-reset again before the next step.",
            "The reconcile failed with an unexpected error. No details are printed. Check that both databases can be reached and run it again.",
            "The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written.",
            "Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again.",
        })
        {
            doc.ShouldContain(sentence.TrimEnd(), Case.Sensitive, $"The steps must quote: {sentence}");
            tool.ShouldContain(sentence.TrimEnd(), Case.Sensitive, $"The tool no longer prints: {sentence}");
        }

        ShouldQuoteTheSentencesWithANumber(doc, tool);

        doc.ShouldNotContain("The import was undone", Case.Sensitive, "The D-84 wording was replaced by D-86.");
        doc.ShouldContain("Legacy data imported", Case.Sensitive, "The audit entry's label.");
        doc.ShouldContain("D-62", Case.Sensitive);
        doc.ShouldContain("D-81", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsPutEachReceiptSentenceUnderItsExitCode()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        var refusals = string.Join('\n', SubsectionLines(doc, "### Refusals"));
        refusals.ShouldContain("exit code 2", Case.Sensitive);
        refusals.ShouldContain("| The backup file or its receipt could not be read. |", Case.Sensitive);
        refusals.ShouldContain("| The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again. |", Case.Sensitive);
        SubsectionLines(doc, "### Failures and Ctrl+C").ShouldContain(static line =>
            line.Contains("The dry run passed, but its receipt could not be saved, so a real run will be refused.", StringComparison.Ordinal) && line.Contains("exit code 1", StringComparison.Ordinal));
    }

    [Fact]
    public void RehearsalStepsExplainAnAngleBracketThatIsLeft()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        string.Join('\n', SubsectionLines(doc, "### Refusals of the Admins file")).ShouldContain($"| {AngleBracketSentences[0]} |", Case.Sensitive);
        string.Join('\n', SubsectionLines(doc, "### The script's own stop sentences")).ShouldContain($"| {AngleBracketSentences[1]} |", Case.Sensitive);
        string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Before you start")).ShouldContain("check that no `<` or `>` is left", Case.Sensitive);
    }

    // The old user name in the report is the old email, so the owner never opens the old database.
    [Fact]
    public void RehearsalStepsSayWhereTheOldEmailsAre()
    {
        var before = string.Join('\n', MarkdownDoc.SectionAfter(MarkdownDoc.Read(RehearsalPath), "## Before you start"));
        foreach (var phrase in new[]
        {
            "The order of the three people does not matter", "The email decides", "Where to find the old emails", "report of an earlier rehearsal", "`Skipped`", "`Legacy staff`", "`Who`", "in brackets",
        })
        {
            before.ShouldContain(phrase, Case.Sensitive, $"'Before you start' must say '{phrase}'.");
        }

        var report = File.ReadAllText(RepoRoot.PathOf($"{ToolFolder}/Reports/PrivateReport.cs"));
        report.ShouldContain("| Legacy staff | Who | Matched to | How |", Case.Sensitive);
        report.ShouldContain("({ReportFormat.Cell(user.LegacyUserName)})", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsSayThatAnAdminsCheckWithExitCode1IsNotAboutTheFile()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        var check = SubsectionLines(doc, "### The script's own stop sentences").Single(static line => line.StartsWith("| The Admins file was refused", StringComparison.Ordinal));
        check.ShouldContain("exit code 2", Case.Sensitive);
        check.ShouldContain("With exit code 1 it is not about the file: ask for help.", Case.Sensitive);
        string.Join('\n', SubsectionLines(doc, "### Step `admins`")).ShouldContain("the form of your file is not the cause", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsShowHowToWriteTheAdminsFile()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);
        var before = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Before you start"));

        foreach (var phrase in new[]
        {
            "`_local/legacy-migration/rehearsal-admins.txt`",
            "`Legacy staff 1`, `Legacy staff 2` and `Legacy staff 4`",
            "Leave `Legacy staff 3` out",
            "the same as in the old system",
            "as you will type them on the live Users page",
            "UTF-8",
            "17 D-35",
        })
        {
            before.ShouldContain(phrase, Case.Sensitive, $"'Before you start' must say '{phrase}'.");
        }

        before.ShouldNotContain("the one old account you confirmed", Case.Sensitive, "Four old accounts are confirmed now (17 D-35).");

        // The Manager file and the three people: each key has a placeholder in angle brackets, never a value that looks real.
        var values = Regex.Matches(doc, @"^\s*(?<key>email|first-name|last-name)=(?<value>.*)$", RegexOptions.Multiline | RegexOptions.CultureInvariant);
        foreach (var key in new[] { "email", "first-name", "last-name" })
        {
            values.Count(match => match.Groups["key"].Value == key).ShouldBe(4, $"The key {key} is shown once for the Manager and once for each Admin.");
        }

        values.Select(static match => match.Groups["value"].Value.Trim()).ShouldAllBe(static value => value.Length > 2 && value.StartsWith('<') && value.EndsWith('>'));
        doc.Contains('@', StringComparison.Ordinal).ShouldBeFalse("No example email.");
    }

    [Fact]
    public void RehearsalStepsExplainTheAdminsStepAndEveryRefusalOfTheAdminsFile()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);
        var tool = ToolSource();

        var refusals = string.Join('\n', SubsectionLines(doc, "### Refusals of the Admins file"));
        foreach (var sentence in AdminsFileSentences)
        {
            refusals.ShouldContain($"| {sentence} |", Case.Sensitive, $"The steps must quote: {sentence}");
            tool.ShouldContain(sentence, Case.Sensitive, $"The tool no longer prints: {sentence}");
        }

        foreach (var (parts, shown) in AdminsFileSentencesWithAPlaceholder)
        {
            refusals.ShouldContain($"| {shown} |", Case.Sensitive, $"The steps must quote: {shown}");
            CodeHoldsPartsInOrder(tool, parts).ShouldBeTrue($"The tool no longer prints, on one line and in this order: {string.Join(" | ", parts)}");
        }

        // Every sentence of the tool about the file is in one of the two lists.
        Regex.Count(tool, "\"The Admins file ", RegexOptions.CultureInvariant).ShouldBe(AdminsFileSentences.Length + AdminsFileSentencesWithAPlaceholder.Length, "The tool has a refusal the steps do not explain.");

        var step = string.Join('\n', SubsectionLines(doc, "### Step `admins`"));
        foreach (var sentence in new[]
        {
            "Admins added: 3.",
            "The Admins could not be added to the rehearsal database, so none was added. No details are printed, because they can hold names or emails. Check that no email in the Admins file is also the Manager's email, then start the rehearsal again.",
            "The command was stopped. Start the rehearsal again.",
        })
        {
            step.ShouldContain(sentence, Case.Sensitive, $"The steps must quote: {sentence}");
            tool.ShouldContain(sentence, Case.Sensitive, $"The tool no longer prints: {sentence}");
        }

        doc.ShouldContain("Admins file: 3 people, ready.", Case.Sensitive);
        tool.ShouldContain("Admins file: 3 people, ready.", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsTellHowTheOldTransfersAreImportedAndResumed()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        var steps = string.Join('\n', SubsectionLines(doc, "### Steps `dry run` and `import`"));
        steps.ShouldContain("Money transfers: 6 would be imported, 0 skipped.", Case.Sensitive);
        steps.ShouldContain("Money transfers: 6 imported, 0 skipped.", Case.Sensitive);
        MarkdownDoc.Lines(steps).Count(static line => line.Contains("`Skipped:`", StringComparison.Ordinal) && line.Contains("left out on purpose", StringComparison.Ordinal) && line.Contains("ruling", StringComparison.Ordinal))
            .ShouldBe(1, "One line says what Skipped means.");
        doc.ShouldNotContain("15 ruling", Case.Sensitive, "A skipped row can name a ruling of another phase.");

        var entry = string.Join('\n', SubsectionLines(doc, "### The summary audit entry"));
        foreach (var phrase in new[] { "the money transfers", "`orders=0`, `company-expenses=0` and `transfers=6`", "That is right" })
        {
            entry.ShouldContain(phrase, Case.Sensitive, $"'The summary audit entry' must say '{phrase}'.");
        }

        var refusals = string.Join('\n', SubsectionLines(doc, "### Refusals"));
        refusals.ShouldContain($"| {TransfersPartlyThere} |", Case.Sensitive);
        refusals.ShouldContain("17 D-38", Case.Sensitive);
        refusals.ShouldContain("exit code 1", Case.Sensitive, "The same sentence found while saving ends with another exit code.");
        ToolSource().ShouldContain(TransfersPartlyThere, Case.Sensitive);

        string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Run an interrupted rehearsal")).ShouldContain("The money transfers are saved last", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsTellTheOwnerToCheckTheMoneyOnHandOfTheFourPeople()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        var reconcile = string.Join('\n', SubsectionLines(doc, "### Step `reconciliation`"));
        foreach (var phrase in new[]
        {
            "It counts orders, the rows inside them, company expenses and money transfers.",
            "`Money on hand: {n} people compared, {m} differences.`",
            "every money transfer",
        })
        {
            reconcile.ShouldContain(phrase, Case.Sensitive, $"The reconcile step must say '{phrase}'.");
        }

        var reports = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## How to read the two reports"));
        foreach (var phrase in new[]
        {
            "the four people",
            "before anything goes live",
            "nothing goes live",
            "paste the number, never the name",
            "Five of the six old transfers do not say who entered them",
            "Legacy import",
            "The people who gave and got the money are right.",
        })
        {
            reports.ShouldContain(phrase, Case.Sensitive, $"'How to read the two reports' must say '{phrase}'.");
        }

        var paste = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## What to paste back"));
        MarkdownDoc.Lines(paste).ShouldContain(static line => line.StartsWith("Never paste", StringComparison.Ordinal) && line.Contains("the Admins file", StringComparison.Ordinal), "The Admins file is never pasted.");
        paste.ShouldContain("Money transfers", Case.Sensitive);
        paste.ShouldContain("People and times", Case.Sensitive);
        paste.ShouldContain("Money on hand", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsQuoteTheScriptsOwnSentencesAndTheScriptStillPrintsThem()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);
        var script = RehearsalScriptTests.CodeOnly(File.ReadAllText(RepoRoot.PathOf(RehearsalScript)).ReplaceLineEndings("\n"));

        foreach (var sentence in ScriptSentences)
        {
            doc.ShouldContain(sentence, Case.Sensitive, $"The steps must quote the script's sentence: {sentence}");
            script.ShouldContain(sentence, Case.Sensitive, $"The script code no longer prints: {sentence}");
        }

        // Sentences with a placeholder: the doc shows {key}, {project}, {name} or {n}; the script holds the fixed parts around its own variable, in order on one line.
        foreach (var (parts, shown) in ScriptSentencesWithAPlaceholder)
        {
            doc.ShouldContain(shown, Case.Sensitive, $"The steps must quote the script's sentence: {shown}");
            CodeHoldsPartsInOrder(script, parts).ShouldBeTrue($"The script code no longer prints, on one line and in this order: {string.Join(" | ", parts)}");
        }

        foreach (var form in CommitLineForms)
        {
            doc.ShouldContain(form, Case.Sensitive, $"The steps must show the commit line: {form}");
        }

        script.ShouldContain("Commit: unknown (git could not be read)", Case.Sensitive);
        script.ShouldContain(" (working tree clean)", Case.Sensitive);
        script.ShouldContain(" (working tree has changes)", Case.Sensitive);
    }

    [Theory]
    [InlineData("function F {\n    Stop-Script \"The build of $p failed (exit code $n). Nothing was changed.\"\n}", true)]
    [InlineData("Stop-Script \"The build of $p failed (exit code $n). Nothing was changed.\"", true)]
    [InlineData("Stop-Script \"The build of $p failed\n(exit code $n). Nothing was changed.\"", false)]
    [InlineData("Stop-Script \"Nothing was changed. The build of $p failed (exit code $n).\"", false)]
    [InlineData("# Stop-Script \"The build of $p failed (exit code $n). Nothing was changed.\"", false)]
    [InlineData("<#\n    The build of $p failed (exit code $n). Nothing was changed.\n#>\nWrite-Host 'x'", false)]
    public void ThePlaceholderSentenceScannerReadsOnlyCodeAndNeedsEveryPartInOrderOnOneLine(string script, bool found) =>
        CodeHoldsPartsInOrder(RehearsalScriptTests.CodeOnly(script), ["The build of ", " failed (exit code ", "). Nothing was changed."]).ShouldBe(found);

    internal static bool CodeHoldsPartsInOrder(string code, string[] parts) =>
        code.Split('\n').Any(line => RehearsalScriptTests.PartsInOrderOnALine(line, parts));

    [Fact]
    public void RehearsalStepsTellTheOwnerAboutTheEnterWaitTheCommitLineAndTheInterruptedRunRule()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);
        doc.ShouldContain("The Total row starts after you press Enter, so your waiting time is not in it, and it includes the LocalDB start and the builds, which have no row of their own.", Case.Sensitive);

        doc.ShouldContain("waits for you to press Enter", Case.Sensitive);
        MarkdownDoc.SectionAfter(doc, "## What you see").ShouldContain(static line => line.Contains("the end of the run or when a step fails", StringComparison.Ordinal), "'What you see' says when the table is printed.");
        MarkdownDoc.SectionAfter(doc, "## What you see").ShouldContain(static line => line.Contains("commit line", StringComparison.Ordinal), "'What you see' names the commit line.");
        var paste = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## What to paste back"));
        paste.ShouldContain("commit line", Case.Sensitive);

        var checklist = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Before you start"));
        checklist.ShouldContain("preflight command from the project rules", Case.Sensitive);
        checklist.ShouldNotContain("preflight.ps1", Case.Sensitive);

        var interrupted = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Run an interrupted rehearsal"));
        interrupted.ShouldContain("must be lower than the number of orders the dry run reports", Case.Sensitive);
        interrupted.ShouldContain("`import (resume)` stops with exit code 2", Case.Sensitive);
        interrupted.ShouldContain("This database already holds the full legacy import.", Case.Sensitive);

        doc.ShouldContain("the same command CI uses", Case.Sensitive);
        doc.ShouldContain("from the files in this checkout", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsCoverTheSchemaReconcileAndCtrlCFailures()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        var schema = string.Join('\n', SubsectionLines(doc, "### Step `schema`"));
        schema.ShouldContain("The rehearsal database could not be reset.", Case.Sensitive);
        schema.ShouldContain("sqlcmd error", Case.Sensitive);

        var reconcile = string.Join('\n', SubsectionLines(doc, "### Step `reconciliation`"));
        reconcile.ShouldContain("unexpected error", Case.Sensitive);
        reconcile.ShouldContain("The reconcile failed with an unexpected error.", Case.Sensitive);

        var failures = string.Join('\n', SubsectionLines(doc, "### Failures and Ctrl+C"));
        failures.ShouldContain("The reset was stopped. Run rehearsal-reset again before the next step.", Case.Sensitive);
        failures.ShouldContain("`schema` step starts with the reset", Case.Sensitive);
    }

    [Fact]
    public void BootstrapRunbookNamesTheRehearsalDatabaseAndTheThreeVariables()
    {
        const string path = "docs/operations/bootstrap-manager.md";
        var doc = MarkdownDoc.Read(path);

        MarkdownDoc.HasTimestampLine(doc).ShouldBeTrue("The runbook needs its created and updated line under the title.");
        doc.ShouldContain("`CSPS_Rehearsal`", Case.Sensitive);
        doc.ShouldNotContain("works only on `CSPS_Dev`, `CSPS_E2E` and `CSPS_Test_<guid>`.", Case.Sensitive);
        foreach (var variable in new[] { "CSPS_BOOTSTRAP_EMAIL", "CSPS_BOOTSTRAP_FIRST_NAME", "CSPS_BOOTSTRAP_LAST_NAME" })
        {
            doc.ShouldContain(variable, Case.Sensitive, $"The runbook must name {variable}.");
        }

        doc.ShouldContain("an argument wins over its variable", Case.Insensitive);
        doc.ShouldContain("Invoke-LegacyRehearsal.ps1", Case.Sensitive);

        doc.ShouldContain("No error message repeats a value taken from a variable. On success the command still prints the email it queued.", Case.Sensitive);
        doc.ShouldNotContain("No message repeats a value taken from a variable.", Case.Sensitive);
        File.ReadAllText(RepoRoot.PathOf("tools/Csps.BootstrapManager/Program.cs")).ShouldContain("Invite queued for ", Case.Sensitive, "The success claim is tied to the command's own line.");
        doc.ShouldContain("`Remove-Item Env:CSPS_BOOTSTRAP_CONNECTION, Env:CSPS_BOOTSTRAP_EMAIL, Env:CSPS_BOOTSTRAP_FIRST_NAME, Env:CSPS_BOOTSTRAP_LAST_NAME -ErrorAction SilentlyContinue`, so a later run in this terminal cannot reuse them.", Case.Sensitive);
        doc.ShouldNotContain("run `Remove-Item Env:CSPS_BOOTSTRAP_CONNECTION`, when you are done", Case.Sensitive);
        doc.ShouldContain("so other programs cannot read them from the process list. A `$env:` line you type by hand still goes into the PowerShell history, like any other command.", Case.Sensitive);
        doc.Contains('\u2014', StringComparison.Ordinal).ShouldBeFalse("No em dash.");
        doc.Contains('\u2013', StringComparison.Ordinal).ShouldBeFalse("No en dash.");
    }

    [Fact]
    public void RehearsalStepsHaveNoKnownStopUnderTheManagerStep()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);

        doc.ShouldNotContain("does not yet accept the rehearsal database", Case.Sensitive);
        doc.ShouldNotContain("open question 1", Case.Sensitive);
        doc.ShouldNotContain("If the step stops with exit code 2", Case.Sensitive);
        doc.ShouldContain("### Step `manager`", Case.Sensitive);
        doc.ShouldContain("2 refused, 64 a problem with the arguments or settings, 1 failed", Case.Sensitive);
    }

    [Fact]
    public void RehearsalScriptAndStepsAgreeOnTheStepNames()
    {
        var doc = MarkdownDoc.Read(RehearsalPath);
        var script = File.ReadAllText(RepoRoot.PathOf(RehearsalScript));

        foreach (var step in new[] { "restore and fingerprint", "schema script", "schema", "manager", "admins", "dry run", "import", "reconciliation" })
        {
            script.ShouldContain($"Invoke-Step '{step}'", Case.Sensitive);
            doc.ShouldContain($"`{step}`", Case.Sensitive, $"The steps must name the timed step '{step}'.");
        }
    }
    [Fact]
    public void LiveDryRunStepsGiveTheOwnerTheCommandTheIpChecklistAndAMaskedPasteBack()
    {
        var doc = MarkdownDoc.Read(LiveDryRunPath);

        MarkdownDoc.HasTimestampLine(doc).ShouldBeTrue("The live dry run steps need their created and updated line under the title.");
        MarkdownDoc.PrivateDetailsIn(doc).ShouldBeEmpty("The live dry run steps are public: no email, path, server, address or host.");
        doc.ShouldContain(MaskedSqlHost, Case.Sensitive);
        Regex.Count(doc, Regex.Escape(SqlHostSuffix), RegexOptions.IgnoreCase).ShouldBe(Regex.Count(doc, Regex.Escape(MaskedSqlHost)), "Every host is the masked one.");
        Regex.Matches(doc, @"\bdb_[^\s`,.)]*").Select(static match => match.Value)
            .ShouldAllBe(static name => name == MaskedDatabase || name == "db_datareader" || name == "db_datawriter" || name == "db_owner");
        doc.ShouldNotContain("Password=", Case.Insensitive);
        doc.Contains('\u2014', StringComparison.Ordinal).ShouldBeFalse("No em dash.");
        doc.Contains('\u2013', StringComparison.Ordinal).ShouldBeFalse("No en dash.");
        doc.Contains(PesoSign, StringComparison.Ordinal).ShouldBeFalse("The steps hold no amount.");

        foreach (var phrase in new[]
        {
            "dotnet run --project tools/Csps.LegacyMigration -- dry-run --live",
            "hidden prompt",
            "Encrypt=True",
            "Strict",
            "TrustServerCertificate=True",
            "app login",
            "Never use the owner login",
            "writes nothing to the live database",
            "AddCompanyExpenseLegacyId",
        })
        {
            doc.ShouldContain(phrase, Case.Sensitive, $"The live dry run steps must mention '{phrase}'.");
        }

        var cannot = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## If it cannot connect"));
        foreach (var phrase in new[] { "control panel", "IP address", "after Phase 17", ",1433" })
        {
            cannot.ShouldContain(phrase, Case.Sensitive, $"'If it cannot connect' must say '{phrase}'.");
        }

        var blocked = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## If remote SQL is blocked"));
        foreach (var phrase in new[] { "Stop", "tell Claude", "Nothing else is tried" })
        {
            blocked.ShouldContain(phrase, Case.Sensitive, $"'If remote SQL is blocked' must say '{phrase}'.");
        }

        var paste = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## What to paste back"));
        foreach (var phrase in new[]
        {
            "exit code",
            "the target lines name the live site: yes or no",
            "Never paste the two target lines",
            "Encrypt=True",
            "Strict",
            "TrustServerCertificate=True",
            "would be imported",
            "no separate pass line",
            "leave the address out",
        })
        {
            paste.ShouldContain(phrase, Case.Sensitive, $"'What to paste back' must say '{phrase}'.");
        }

        paste.ShouldNotContain("Target server:", Case.Sensitive);
        paste.ShouldNotContain("Target database:", Case.Sensitive);
    }

    [Fact]
    public void LiveDryRunStepsQuoteTheMessagesTheToolPrints()
    {
        var doc = MarkdownDoc.Read(LiveDryRunPath);
        var tool = ToolSource();

        foreach (var sentence in new[]
        {
            "Connection string (hidden): ",
            "Target server: ",
            "Target database: ",
            "Warning: the server certificate is not checked (TrustServerCertificate=True). Record this choice.",
            "No connection string was entered.",
            "Refusing: the connection string could not be read.",
            "Refusing: the connection string must name the database.",
            "Refusing: the live connection must be encrypted (Encrypt=True or Strict).",
            "Refusing: this database is not the rehearsal database.",
            "Refusing: AttachDBFilename is not allowed.",
            "Refusing: Failover Partner is not allowed.",
            "This backup is not the verified file.",
            "The restore does not match the receipt.",
            "The backup file or its receipt could not be read.",
            "The legacy restore is not read-only. Run Restore-LegacyReceipt.ps1 -MakeReadOnly first.",
            "The receipt of an earlier dry run could not be removed. Close what holds it and run the dry run again.",
            "The dry run passed, but its receipt could not be saved, so a real run will be refused.",
            "The people pairs are not the ones the owner confirmed (17 D-35). Nothing was written.",
            "Some records already imported belong to an account that is not the one this run found. Nothing was written. Ask for help before running it again.",
            "Ask the owner to confirm the new pairs, then run again.",
            "Rejected rows: ",
            "would be imported",
            "checking the backup and the restore",
            "The run failed with an unexpected error. No details are printed, because they can hold names or amounts. Fix the problem named by the step and run the dry run again. If it fails the same way, ask for help.",
            "The run was cancelled. Nothing partial was written: an order or batch being saved was rolled back, and a second run skips what is already saved.",
        })
        {
            doc.ShouldContain(sentence.TrimEnd(), Case.Sensitive, $"The steps must quote: {sentence}");
            tool.ShouldContain(sentence.TrimEnd(), Case.Sensitive, $"The tool no longer prints: {sentence}");
        }

        ShouldQuoteTheSentencesWithANumber(doc, tool);
    }

    [Fact]
    public void LiveDryRunStepsExpectTheTransfersAndTheFourPeople()
    {
        var doc = MarkdownDoc.Read(LiveDryRunPath);

        var pass = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## What a pass looks like"));
        foreach (var line in new[] { "Orders: 91 would be imported, 0 skipped.", "Company expenses: 189 would be imported, 0 skipped.", "Money transfers: 6 would be imported, 0 skipped." })
        {
            pass.ShouldContain($"`{line}`", Case.Sensitive, $"The pass must show '{line}'.");
        }

        pass.ShouldContain("all three count lines", Case.Sensitive);
        ToolSource().ShouldContain("\"Money transfers\"", Case.Sensitive);

        var people = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## The people check"));
        people.ShouldContain("four matches by email and one unmatched user (17 D-35)", Case.Sensitive);
        people.ShouldContain("before this dry run", Case.Sensitive, "The three accounts must be on the live site first.");
        people.ShouldNotContain("15 D-30", Case.Sensitive);

        var messages = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Messages that stop the run"));
        messages.ShouldContain($"| {TransfersPartlyThere} |", Case.Sensitive);
        messages.ShouldContain("17 D-38", Case.Sensitive);
        messages.ShouldNotContain("Fix it before Phase 17", Case.Sensitive);

        string.Join('\n', MarkdownDoc.SectionAfter(doc, "## What to paste back")).ShouldContain("the three `would be imported` lines", Case.Sensitive);
    }

    [Fact]
    public void LiveDryRunStepsMakeTheOldDataReadOnlyFirstAndKeepTheCertificateCheck()
    {
        var doc = MarkdownDoc.Read(LiveDryRunPath);

        var run = string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Run the dry run"));
        var readOnly = run.IndexOf("Restore-LegacyReceipt.ps1 -MakeReadOnly", StringComparison.Ordinal);
        readOnly.ShouldBeGreaterThanOrEqualTo(0, "The read-only step comes first.");
        run.IndexOf("every time", StringComparison.Ordinal).ShouldBeInRange(0, readOnly);
        var good = run.IndexOf("`CSPS_Legacy_Restore is now read-only.`", StringComparison.Ordinal);
        good.ShouldBeGreaterThan(readOnly);
        var other = run.IndexOf("If it says anything else, do not run the dry run. Tell Claude the sentence.", StringComparison.Ordinal);
        other.ShouldBeGreaterThan(good, "Any other answer stops here.");
        run.IndexOf("-- dry-run --live", StringComparison.Ordinal).ShouldBeGreaterThan(other);

        string.Join('\n', MarkdownDoc.SectionAfter(doc, "## Before you start")).ShouldContain("without `TrustServerCertificate=True`", Case.Sensitive);
        string.Join('\n', MarkdownDoc.SectionAfter(doc, "## If it cannot connect")).ShouldContain("Never import with it", Case.Sensitive);
    }

    [Fact]
    public void RehearsalStepsQuoteTheMoneyOnHandLineOfTheTool()
    {
        MarkdownDoc.Read(RehearsalPath).ShouldContain("`Money on hand: {n} people compared, {m} differences.`", Case.Sensitive);
        CodeHoldsPartsInOrder(ToolSource(), ["Money on hand: ", " people compared, ", " differences."]).ShouldBeTrue("The tool no longer prints the money on hand line.");
    }

    [Fact]
    public void LegacyMappingSaysTheTransfersAreImported()
    {
        var text = MarkdownDoc.Read(MappingPath);

        var transfers = string.Join('\n', MarkdownDoc.SectionAfter(text, "## MoneyTransfers"));
        foreach (var phrase in new[]
        {
            "17 D-36", "17 D-35", "The 6 are imported", "Manila date", "no note", "not a hand-over", "created time is the transfer date (D-33)", "Legacy import",
            "one transaction with the closing audit entry", "No old id is kept", "Replaced by 17 D-36 (owner, 2026-12-26)",
        })
        {
            transfers.ShouldContain(phrase, Case.Sensitive, $"'## MoneyTransfers' must say '{phrase}'.");
        }

        var money = string.Join('\n', SubsectionLines(text, "### Money on hand and transfers"));
        money.ShouldContain("The 6 transfers count for the matched people (17 D-36)", Case.Sensitive);
        money.ShouldContain("Replaced by 17 D-36 (owner, 2026-12-26)", Case.Sensitive);

        var paid = string.Join('\n', MarkdownDoc.SectionAfter(text, "## Paid by and creator attribution (MIG-10)"));
        paid.ShouldContain("the 6 are imported (17 D-36)", Case.Sensitive);
        foreach (var heading in new[] { "## Proposals", "## Open questions for the owner", "## Rulings real data stresses" })
        {
            string.Join('\n', MarkdownDoc.SectionAfter(text, heading)).ShouldContain("Replaced by 17 D-36 (owner, 2026-12-26)", Case.Sensitive, $"'{heading}' must name the new ruling.");
        }
    }

    [Fact]
    public void LegacyMappingNamesTheNewRulingWhereverAnOldOneIsReplaced()
    {
        OldRulingLines("All 6 transfers are skipped (D-36).").Count.ShouldBe(1);
        OldRulingLines("Of the 5 legacy users, only Legacy staff 5 matches (D-30).").Count.ShouldBe(1);
        OldRulingLines("The 6 transfers were skipped (D-36). Replaced by 17 D-36.").ShouldBeEmpty();

        OldRulingLines(MarkdownDoc.Read(MappingPath)).ShouldBeEmpty("A line with an old people or transfer ruling also names 17 D-35 or 17 D-36.");
    }

    // Lines that tell the old transfer or people rule without the ruling of 2026-12-26 beside it.
    private static List<string> OldRulingLines(string text) =>
        MarkdownDoc.Lines(text)
            .Where(static line => !line.Contains("17 D-35", StringComparison.Ordinal) && !line.Contains("17 D-36", StringComparison.Ordinal))
            .Where(static line =>
                Regex.IsMatch(line, @"^(?=.*\btransfers?\b)(?=.*(\bskip(ped|ping)?\b|holder on both sides|both sides are the holder|cannot import))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                || Regex.IsMatch(line, @"only Legacy staff 5|4 of 5 legacy users|Four of the five legacy users|4 of the 5 legacy users", RegexOptions.CultureInvariant))
            .ToList();

    // A sentence with a number in it: the doc shows {n}, one line of the tool holds the fixed halves around its own number.
    private static void ShouldQuoteTheSentencesWithANumber(string doc, string tool)
    {
        foreach (var (before, after) in ToolSentencesWithANumber)
        {
            doc.ShouldContain(before + "{n}" + after, Case.Sensitive, $"The steps must quote: {before}{{n}}{after}");
            CodeHoldsPartsInOrder(tool, [before, after]).ShouldBeTrue($"The tool no longer prints, on one line and in this order: {before} | {after}");
        }
    }

    // Every code line of the import tool, as one text. A comment is not something the tool says.
    internal static string ToolSource() =>
        string.Join('\n', Directory.EnumerateFiles(RepoRoot.PathOf(ToolFolder), "*.cs", SearchOption.AllDirectories)
            .Where(static file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(File.ReadAllLines)
            .Where(static line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    [Fact]
    public void SharedMachineRulesNameTheRehearsalDatabaseAndTheImportPhases()
    {
        const string cleanupPattern = "^CSPS_Test_[0-9a-f-]{36}$";
        const string newWording = "legacy discovery and import phases (15 to 17)";
        const string oldWording = "legacy-discovery phase";

        foreach (var path in new[] { RootRulesPath, ProjectRulesPath, DevelopmentGuidePath })
        {
            var text = MarkdownDoc.Read(path);
            text.ShouldContain("CSPS_Rehearsal", Case.Sensitive, $"{path} must list CSPS_Rehearsal as an allowed database.");
            text.ShouldContain("CSPS_Legacy_Restore", Case.Sensitive, $"{path} must still name CSPS_Legacy_Restore.");
        }

        foreach (var path in new[] { RootRulesPath, DevelopmentGuidePath })
        {
            var text = MarkdownDoc.Read(path);
            text.ShouldContain(newWording, Case.Sensitive, $"{path} must say the backup may be opened in the {newWording}.");
            text.ShouldNotContain(oldWording, Case.Sensitive, $"{path} must not go back to '{oldWording}'.");
        }

        foreach (var path in new[] { RootRulesPath, ProjectRulesPath })
        {
            MarkdownDoc.Read(path).ShouldContain(cleanupPattern, Case.Sensitive, $"{path} must keep the cleanup pattern for CSPS_Test databases only.");
        }
    }

    // The '### ' headings inside one '## ' section.
    private static List<string> SubsectionHeadingsOf(string[] lines, string heading)
    {
        var (start, end) = MarkdownDoc.SectionRange(lines, heading);
        return lines[start..end].Where(static line => line.StartsWith("### ", StringComparison.Ordinal)).Select(static line => line.Trim()).ToList();
    }

    // The '### Pn: ...' or '### Qn: ...' blocks of a '## ' section, keyed by their id in order, each as the text under the heading.
    private static Dictionary<string, string> SubsectionBlocks(string[] lines, string heading)
    {
        var (start, end) = MarkdownDoc.SectionRange(lines, heading);
        var blocks = new Dictionary<string, string>(StringComparer.Ordinal);
        string? current = null;
        var text = new System.Text.StringBuilder();
        for (var index = start; index < end; index++)
        {
            var match = Regex.Match(lines[index], @"^### (?<id>[PQ]\d+)\b", RegexOptions.CultureInvariant);
            if (lines[index].StartsWith("### ", StringComparison.Ordinal))
            {
                Flush();
                current = match.Success ? match.Groups["id"].Value : null;
                if (current is not null)
                {
                    blocks.ContainsKey(current).ShouldBeFalse($"{current} appears twice under '{heading}'.");
                }
            }

            if (current is not null)
            {
                text.AppendLine(lines[index]);
            }
        }

        Flush();
        return blocks;

        void Flush()
        {
            if (current is not null)
            {
                blocks[current] = text.ToString();
            }

            text.Clear();
        }
    }

    // The first table under a '##' or '###' heading, up to the next heading of any level.
    private static (List<string> Header, List<List<string>> Rows) TableUnder(string[] lines, string heading)
    {
        var table = SubsectionLines(string.Join('\n', lines), heading).Where(static line => line.StartsWith('|')).ToList();
        table.Count.ShouldBeGreaterThanOrEqualTo(2, $"'{heading}' has no table.");
        return (MarkdownDoc.Cells(table[0]), table.Skip(2).Select(MarkdownDoc.Cells).ToList());
    }

    // The lines under a '###' heading, up to the next heading of any level. The heading must appear once.
    private static List<string> SubsectionLines(string text, string heading)
    {
        var lines = MarkdownDoc.Lines(text);
        var starts = Enumerable.Range(0, lines.Length).Where(index => string.Equals(lines[index].Trim(), heading, StringComparison.Ordinal)).ToList();
        starts.Count.ShouldBe(1, $"The doc must have exactly one '{heading}' heading (found {starts.Count}).");

        var end = starts[0] + 1;
        while (end < lines.Length && !lines[end].StartsWith('#'))
        {
            end++;
        }

        return lines[(starts[0] + 1)..end].ToList();
    }

    // The column names in the '### Table' section under '## Columns' of the schema record: the second cell of each table row.
    private static List<string> SchemaColumnsOf(string schema, string table)
    {
        var lines = MarkdownDoc.Lines(schema);
        var columns = MarkdownDoc.SectionRange(lines, "## Columns");
        var start = Enumerable.Range(columns.Start, columns.End - columns.Start)
            .First(index => string.Equals(lines[index].Trim(), $"### {table}", StringComparison.Ordinal));

        var names = new List<string>();
        for (var index = start + 1; index < columns.End && !lines[index].StartsWith('#'); index++)
        {
            if (lines[index].StartsWith('|') && !lines[index].Contains("---", StringComparison.Ordinal))
            {
                var cells = MarkdownDoc.Cells(lines[index]);
                if (cells.Count > 1 && cells[0] != "#")
                {
                    names.Add(cells[1]);
                }
            }
        }

        return names;
    }
}
