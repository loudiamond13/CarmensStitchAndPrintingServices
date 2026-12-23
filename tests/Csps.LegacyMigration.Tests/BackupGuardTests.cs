using System.Text.RegularExpressions;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-07 and P10: the tool reads only the verified backup's restore. The backup file is hashed and must equal the receipt and start with the
/// committed prefix; the restore's table counts must equal the receipt; a real run needs a read-only restore. Made-up files in a temp folder only.
/// </summary>
public sealed partial class BackupGuardTests
{
    [Fact]
    public async Task AChangedByteInTheBackupRefusesTheDryRunAndTheImportAndNothingIsWritten()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.CorruptBackupAsync();

            var dry = await harness.DryRunAsync();
            var import = await harness.ImportAsync();

            foreach (var run in new[] { dry, import })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe(RunGuard.NotVerified);
                run.Output.ShouldBeEmpty();
            }

            (await OrderCountAsync(harness)).ShouldBe(0);
            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task ARestoreWhoseTableCountDiffersFromTheReceiptIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.ReceiptShowsRowsAsync("dbo.Orders", 4);

            var dry = await harness.DryRunAsync();
            var import = await harness.ImportAsync();

            foreach (var run in new[] { dry, import })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe(RunGuard.RestoreDiffers);
            }

            (await OrderCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task ATableTheReceiptDoesNotListIsARestoreMismatchToo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.ReceiptShowsRowsAsync("dbo.NotInTheRestore", 1);

            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(RunGuard.RestoreDiffers);
        }
    }

    [Fact]
    public async Task AHashThatMatchesTheReceiptButNotTheCommittedPrefixIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.CorruptBackupAsync();
            await harness.ReceiptNamesTheCurrentBackupAsync();

            var dry = await harness.DryRunAsync();
            var import = await harness.ImportAsync();

            foreach (var run in new[] { dry, import })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe(RunGuard.NotVerified);
            }

            (await OrderCountAsync(harness)).ShouldBe(0);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("c9100fb0")]
    [InlineData("zzzzzzzzzzzzzzzz")]
    public async Task APrefixThatIsTooShortOrNotHexIsRefusedSoItCannotMatchEverything(string prefix)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var seams = harness.Seams with { Files = harness.Seams.Files with { ExpectedHashPrefix = prefix } };
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync(["dry-run"], seams, output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Refused);
            error.ToString().Trim().ShouldBe(RunGuard.NotVerified);
        }
    }

    [Fact]
    public async Task AMissingBackupOrReceiptIsRefusedWithoutNamingAnyFile()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var missingBackup = harness.Seams with { Files = harness.Seams.Files with { BackupPath = harness.BackupPath + ".missing" } };
            using var output = new StringWriter();
            using var error = new StringWriter();

            var exit = await Program.RunAsync(["dry-run"], missingBackup, output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Refused);
            error.ToString().Trim().ShouldBe(RunGuard.Unreadable);

            harness.DeleteReceipt();
            var withoutReceipt = await harness.DryRunAsync();

            withoutReceipt.ExitCode.ShouldBe(Program.Refused);
            withoutReceipt.Error.Trim().ShouldBe(RunGuard.Unreadable);
            withoutReceipt.Error.ShouldNotContain("fake");
        }
    }

    [Fact]
    public async Task ARealRunOnARestoreThatIsNotReadOnlyIsRefusedAndNamesTheScriptSwitch()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var import = await harness.RunOnWritableRestoreAsync("import");

            import.ExitCode.ShouldBe(Program.Refused);
            import.Error.Trim().ShouldBe(RunGuard.NotReadOnly);
            import.Error.ShouldContain("-MakeReadOnly");
            import.Output.ShouldBeEmpty();
            (await OrderCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task ADryRunOnARestoreThatIsNotReadOnlyWarnsAndGoesOn()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var dry = await harness.RunOnWritableRestoreAsync("dry-run");

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Warning: " + RunGuard.NotReadOnly);
            dry.Error.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ADryRunOnAReadOnlyRestoreHasNoWarning()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldNotContain("Warning");
        }
    }

    [Fact]
    public async Task TheVerifiedBackupAndAReadOnlyRestorePassAndTheImportLands()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var import = await harness.ImportAsync();

            import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
            (await OrderCountAsync(harness)).ShouldBe(3);
        }
    }

    [Fact]
    public async Task TheRestoreFactsAreTheCatalogCountsOfTheFakeRestoreAndItsReadOnlyFlag()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;

            var before = await RestoreFacts.ReadAsync(harness.Seams.SourceConnection, token);
            await harness.SwitchRestoreReadOnlyAsync(token);
            var after = await RestoreFacts.ReadAsync(harness.Seams.SourceConnection, token);

            before.IsReadOnly.ShouldBeFalse();
            after.IsReadOnly.ShouldBeTrue();
            after.TableRows["dbo.Orders"].ShouldBe(await harness.Restore.CountAsync<FullOrdersRow>(token));
            after.TableRows["dbo.OrderItems"].ShouldBe(await harness.Restore.CountAsync<FullOrderItemsRow>(token));
            after.TableRows["dbo.Payments"].ShouldBe(await harness.Restore.CountAsync<FullPaymentsRow>(token));
            after.TableRows.Keys.ShouldAllBe(static name => name.StartsWith("dbo.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TheCommittedPrefixInTheToolIsTheOneInTheSchemaPage()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot(), ".planning", "LEGACY-SCHEMA.md"));

        var match = SchemaPagePrefix().Match(text);

        match.Success.ShouldBeTrue("The schema page names the start of the backup's SHA-256.");
        MigrationSeams.VerifiedHashPrefix.ShouldBe(match.Groups["prefix"].Value);
    }

    [Fact]
    public void TheOwnerPcFilesAreTheFourPathsInTheIgnoredLocalFolderAndTheDefaultPrefix()
    {
        var files = MigrationSeams.ForOwnerPc().Files;

        Path.GetFileName(files.BackupPath).ShouldBe("legacy-20261006.bak");
        Path.GetFileName(files.ReceiptPath).ShouldBe("legacy-receipt.md");
        Path.GetFileName(files.DryRunReceiptPath).ShouldBe("dry-run.txt");
        files.ExpectedHashPrefix.ShouldBe(MigrationSeams.VerifiedHashPrefix);
        new[] { files.BackupPath, files.ReceiptPath, files.DryRunReceiptPath }
            .ShouldAllBe(static path => path.Replace('\\', '/').Contains("/_local/", StringComparison.Ordinal));
        File.ReadAllText(Path.Combine(RepoRoot(), ".gitignore")).ShouldContain("_local/");
    }

    [Fact]
    public void TheRestoreReceiptParserReadsTheScriptShape()
    {
        var hash = new string('a', 64);
        var text = $"# Receipt\r\n\r\n| Item | Value |\r\n|---|---|\r\n| .bak SHA-256 | {hash} |\r\n| Tables | 2 |\r\n| Total rows | 1,300 |\r\n\r\n## Tables\r\n\r\n| Schema.Table | Rows |\r\n|---|---:|\r\n| dbo.Orders | 1,234 |\r\n| dbo.Users | 66 |\r\n";

        var receipt = RestoreReceipt.TryParse(text).ShouldNotBeNull();

        receipt.Sha256.ShouldBe(hash);
        receipt.TableRows.ShouldBe(new Dictionary<string, long> { ["dbo.Orders"] = 1234, ["dbo.Users"] = 66 });
    }

    [Theory]
    [InlineData("hash-upper")]
    [InlineData("hash-short")]
    [InlineData("no-hash-row")]
    [InlineData("two-hash-rows")]
    [InlineData("no-total")]
    [InlineData("total-differs")]
    [InlineData("repeated-table")]
    [InlineData("no-tables")]
    [InlineData("no-heading")]
    public void TheRestoreReceiptParserRefusesAnyOtherShape(string fault)
    {
        var hash = new string('a', 64);
        var text = fault switch
        {
            "hash-upper" => Receipt(new string('A', 64), "3", "| dbo.A | 3 |"),
            "hash-short" => Receipt(new string('a', 63), "3", "| dbo.A | 3 |"),
            "no-hash-row" => Receipt(hash, "3", "| dbo.A | 3 |").Replace("| .bak SHA-256 |", "| .bak hash |", StringComparison.Ordinal),
            "two-hash-rows" => Receipt(hash, "3", "| dbo.A | 3 |") + $"| .bak SHA-256 | {hash} |\n",
            "no-total" => Receipt(hash, "3", "| dbo.A | 3 |").Replace("| Total rows |", "| Rows altogether |", StringComparison.Ordinal),
            "total-differs" => Receipt(hash, "4", "| dbo.A | 3 |"),
            "repeated-table" => Receipt(hash, "6", "| dbo.A | 3 |\n| dbo.A | 3 |"),
            "no-tables" => Receipt(hash, "0", string.Empty),
            _ => Receipt(hash, "3", "| dbo.A | 3 |").Replace("## Tables", "## Other", StringComparison.Ordinal),
        };

        RestoreReceipt.TryParse(text).ShouldBeNull();
    }

    private static string Receipt(string hash, string total, string rows) =>
        $"| Item | Value |\n|---|---|\n| .bak SHA-256 | {hash} |\n| Total rows | {total} |\n\n## Tables\n\n| Schema.Table | Rows |\n|---|---:|\n{rows}\n";

    private static async Task<int> OrderCountAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Orders.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken);
        }
    }

    private static string RepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (Csps.slnx) was not found.");
    }

    [GeneratedRegex(@"SHA-256 starts with `(?<prefix>[0-9a-f]{16})`", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SchemaPagePrefix();
}
