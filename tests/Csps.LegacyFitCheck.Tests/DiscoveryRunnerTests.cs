using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The schema verb end to end on a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class DiscoveryRunnerTests
{
    private const string DiscoveryFolder = "legacy-discovery";

    [Fact]
    public async Task ADatabaseThatIsNotTheRestoreIsRefusedAndNothingIsWritten()
    {
        var targets = new DiscoveryTargets(new SqlConnectionStringBuilder
        {
            DataSource = LegacySource.LocalDbInstance,
            InitialCatalog = "CSPS_Dev",
            IntegratedSecurity = true,
            ConnectTimeout = 1,
        }.ConnectionString);
        var localRoot = NewLocalRoot();
        using var output = new StringWriter();
        using var error = new StringWriter();

        try
        {
            var exit = await DiscoveryRunner.SchemaAsync(targets, localRoot, NewTime(), output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Refused);
            error.ToString().ShouldStartWith("Refused: ");
            output.ToString().ShouldBeEmpty();
            Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
        }
        finally
        {
            DeleteRoot(localRoot);
        }
    }

    [Fact]
    public async Task TheFakeRestoreGivesOneCountsOnlyFactsFileWithEveryTableAndItsRows()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Succeeded, error.ToString());
                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                lines[0].ShouldBe("# Legacy schema facts (counts only)");
                lines[1].ShouldStartWith("*Created: ");

                lines.ShouldContain("Tables: 17");
                lines.ShouldContain("Total rows: 33");
                lines.ShouldContain("Write evidence: unchanged");
                lines.ShouldContain("## Database");
                lines.ShouldContain("## Tables and row counts");
                lines.ShouldContain("| Table | Rows |");
                lines.ShouldContain("| Orders | 3 |");
                lines.ShouldContain("| AspNetUserClaims | 0 |");

                var console = output.ToString();
                console.ShouldContain("Schema facts (counts only): _local/legacy-discovery/schema-facts-");
                console.ShouldContain("Tables: 17");
                console.ShouldNotContain("SENTINEL", Case.Insensitive);
                error.ToString().ShouldBeEmpty();
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task TablesAreListedInOrdinalNameOrder()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Succeeded, error.ToString());
                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var names = (await File.ReadAllLinesAsync(file, token))
                    .SkipWhile(static line => line != "| Table | Rows |")
                    .Skip(2)
                    .TakeWhile(static line => line.StartsWith('|'))
                    .Select(static line => line.Split('|', StringSplitOptions.TrimEntries)[1])
                    .ToList();

                names.Count.ShouldBe(17);
                names.ShouldBe([.. names.Order(StringComparer.Ordinal)]);
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task TwoRunsOnTheSameRestoreDifferOnlyInTheTimestampLine()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var first = new FakeTimeProvider(new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero));
                var second = new FakeTimeProvider(new DateTimeOffset(2026, 10, 30, 8, 30, 0, TimeSpan.Zero));
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, first, output, error, token)).ShouldBe(Program.Succeeded, error.ToString());
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, second, output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var files = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").Order(StringComparer.Ordinal).ToList();
                files.Count.ShouldBe(2);
                var a = await File.ReadAllLinesAsync(files[0], token);
                var b = await File.ReadAllLinesAsync(files[1], token);
                a.Length.ShouldBe(b.Length);
                var differing = a.Zip(b).Select(static (pair, index) => (pair, index)).Where(static item => item.pair.First != item.pair.Second).Select(static item => item.index).ToList();
                differing.ShouldBe([1]);
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task AnEmptyTableIsListedWithZeroRowsAndNeverSkipped()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                string[] empty = ["AspNetUserClaims", "AspNetRoleClaims", "AspNetUserLogins", "AspNetUserTokens"];
                foreach (var table in empty)
                {
                    lines.ShouldContain($"| {table} | 0 |");
                }
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task ARestoreThatChangedDuringTheRunFailsAndWritesNoFile()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();
            var hooks = new FitCheckHooks(BetweenEvidence: ct => fake.AddRowAsync(new FullOrdersRow { OrderId = 99, OrderName = FakeLegacyRestore.SentinelName + " Extra" }, ct));

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token, hooks);

                exit.ShouldBe(Program.Failed);
                error.ToString().TrimEnd().ShouldBe("Failed: the restore changed during the run.");
                Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task TheFactsFileNeverHoldsAValueTheRestoreHolds()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var text = await File.ReadAllTextAsync(file, token);
                text.ShouldNotContain("SENTINEL", Case.Insensitive);
                text.ShouldNotContain("example.invalid", Case.Insensitive);
                text.ShouldNotContain("₱");
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task ARestoreThatMatchesTheModelReportsZeroUnknownAndZeroMissing()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                lines.ShouldContain("## Model coverage");
                lines.ShouldContain("Unknown tables: 0");
                lines.ShouldContain("Unknown columns: 0");
                lines.ShouldContain("Missing columns: 0");
                (await File.ReadAllTextAsync(file, token)).ShouldNotContain(FakeLegacyRestore.SentinelName);
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task AColumnAddedToTheRestoreShowsUpInTheModelCoverageByName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("ALTER TABLE [Orders] ADD [SentinelExtra] int NULL", token);
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                lines.ShouldContain("Unknown columns: 1");
                lines.ShouldContain("- Orders.SentinelExtra");
                lines.ShouldContain("Missing columns: 0");
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task TheFactsFileHoldsTheValueShapeOfEveryOrdersColumnAndNeverTheName()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                lines.ShouldContain("## Value shapes");
                var orders = lines.SkipWhile(static line => line != "## Value shapes").SkipWhile(static line => line != "### Orders").Skip(1).TakeWhile(static line => !line.StartsWith("###", StringComparison.Ordinal)).ToList();
                orders.ShouldContain("| Column | Kind | Rows | Nulls | Blanks | Longest | Edge spaces | >2 decimals | Negative | Zero | Time part | Manila day shift | Years | True |");
                orders.ShouldContain(line => line.StartsWith($"| OrderName | text | 3 | 0 | 0 | {FakeLegacyRestore.CompletedOrderName.Length} | 1 |", StringComparison.Ordinal));
                (await File.ReadAllTextAsync(file, token)).ShouldNotContain(FakeLegacyRestore.SentinelName, Case.Insensitive);
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task EachValueShapeTableListsItsColumnsInTheDatabaseOrder()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                var columns = lines.SkipWhile(static line => line != "## Value shapes").SkipWhile(static line => line != "### AspNetUserClaims").Skip(4)
                    .TakeWhile(static line => line.StartsWith('|'))
                    .Select(static line => line.Split('|', StringSplitOptions.TrimEntries)[1])
                    .ToList();

                columns.ShouldBe(["Id", "UserId", "ClaimType", "ClaimValue"]);
                lines.ShouldContain(static line => line.StartsWith("| ClaimType | text | 0 | 0 | 0 |  |", StringComparison.Ordinal));
                var text = string.Join('\n', lines);
                text.ShouldNotContain("1700");
                text.ShouldNotContain("55.25");
                text.ShouldNotContain("125.5");
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task TheFactsFileCountsHowRecordsNamePeopleAndDescribesTheUserAccounts()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullPaymentsRow { PaymentId = 300, OrderId = FakeLegacyRestore.OpenOrderId, PaymentDate = FakeLegacyRestore.TiedOrderDate, PaidTo = "SENTINEL-UNKNOWN-9" }, token);
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                (await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                var lines = await File.ReadAllLinesAsync(file, token);
                lines.ShouldContain("## People in records");
                lines.ShouldContain("| Table | Column | User name | Display name | Blank | Other |");
                lines.ShouldContain("| Discounts | DiscountedBy | 0 | 2 | 0 | 0 |");
                lines.ShouldContain("| Payments | PaidTo | 3 | 0 | 0 | 1 |");
                lines.ShouldContain("## User accounts");
                lines.ShouldContain("Users: 3");
                lines.ShouldContain("Users per role: Admin: 1, Company: 1, Employee: 1");
                lines.ShouldContain("Users with no role: 0");
                lines.ShouldContain("Users with more than one role: 0");
                lines.ShouldContain("Email confirmed: 2");
                lines.ShouldContain("Lockout set: 0");
                lines.ShouldContain("Lockout enabled: 1");
                lines.ShouldContain("Two-factor on: 0");
                lines.ShouldContain("Password hash present: 3");
                var text = string.Join('\n', lines);
                text.ShouldNotContain("SENTINEL", Case.Insensitive);
                text.ShouldNotContain("example.invalid", Case.Insensitive);
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task AStoredValueThatIsOneOfTheDatabaseSectionWordsDoesNotStopTheRun()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            // D-23: the Database section prints these ten fixed words itself, so a stored value equal to one reveals nothing.
            string[] words = ["Database", "Tables", "Total", "rows", "Write", "evidence", "unchanged", "Compatibility", "level", "Read-only"];
            for (var index = 0; index < words.Length; index++)
            {
                await fake.AddRowAsync(new FullOrdersRow { OrderId = 77 + index, Note = words[index] }, token);
            }

            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Succeeded, error.ToString());
                error.ToString().ShouldBeEmpty();
                var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
                (await File.ReadAllLinesAsync(file, token)).ShouldContain("Write evidence: unchanged");
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task AStoredValueThatIsOneOfTheRestoreNameOrReadOnlyWordsDoesNotStopTheRun()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            // D-25: the restore name and the read-only line print these six fixed words themselves, so a stored value equal to one reveals nothing.
            string[] words = ["CSPS", "Legacy", "Restore", "Read", "only", "yes"];
            for (var index = 0; index < words.Length; index++)
            {
                await fake.AddRowAsync(new FullOrdersRow { OrderId = 77 + index, Note = words[index] }, token);
            }

            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Succeeded, error.ToString());
                error.ToString().ShouldBeEmpty();
                Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "schema-facts-*.md").ShouldHaveSingleItem();
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task AStoredValueOutsideTheAllowListThatTheFactsPrintStillStopsTheRunAndNamesItsSection()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            // The facts print "Procedures" only in the other objects section, and it is not an allowed word.
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 77, Note = "Procedures" }, token);
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Failed);
                error.ToString().TrimEnd().ShouldBe("Failed: the facts held a personal value in section 'Other objects', so they were not written.");
                error.ToString().ShouldNotContain("Procedures", Case.Insensitive);
                output.ToString().ShouldBeEmpty();
                Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task ARefusalNamesTheFactsSectionWhereAStoredValueClashedAndNothingElse()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            // The facts print "Email confirmed" only in the user accounts section.
            await fake.AddRowAsync(new FullOrdersRow { OrderId = 77, Note = "confirmed" }, token);
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Failed);
                error.ToString().TrimEnd().ShouldBe("Failed: the facts held a personal value in section 'User accounts', so they were not written.");
                error.ToString().ShouldNotContain("confirmed", Case.Insensitive);
                Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    private static string NewLocalRoot() => Path.Combine(Path.GetTempPath(), $"csps-discovery-{Guid.NewGuid():N}", "_local");

    private static FakeTimeProvider NewTime() => new(new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero));

    private static void DeleteRoot(string localRoot)
    {
        var root = Path.GetDirectoryName(localRoot);
        if (root is not null && Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
