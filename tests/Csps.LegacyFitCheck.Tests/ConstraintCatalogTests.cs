using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyFitCheck.Discovery;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>Keys, links and object names read from a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class ConstraintCatalogTests
{
    private const string AddOrderLink =
        "ALTER TABLE OrderItems ADD CONSTRAINT FK_OrderItems_Orders_Sentinel FOREIGN KEY (OrderId) REFERENCES Orders (OrderId) ON DELETE CASCADE";

    [Fact]
    public async Task AForeignKeyInTheRestoreComesBackWithItsDeleteRule()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync(AddOrderLink, token);

            var facts = await ReadAsync(fake, token);

            facts.ForeignKeys.ShouldHaveSingleItem().ShouldBe(new ForeignKeyFact("OrderItems", "OrderId", "Orders", "OrderId", "CASCADE"));
        }
    }

    [Fact]
    public async Task AForeignKeyThatListsTheParentColumnsInAnotherOrderThanThePrimaryKeyPairsEachChildColumnWithItsOwnParentColumn()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelParent ([A] int NOT NULL, [B] int NOT NULL, CONSTRAINT PK_SentinelParent PRIMARY KEY ([A], [B]))", token);
            await fake.ExecuteTestSqlAsync("CREATE UNIQUE INDEX UX_SentinelParent_BA ON SentinelParent ([B], [A])", token);
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelChild ([X] int NOT NULL, [Y] int NOT NULL)", token);
            await fake.ExecuteTestSqlAsync("ALTER TABLE SentinelChild ADD CONSTRAINT FK_SentinelChild FOREIGN KEY ([X], [Y]) REFERENCES SentinelParent ([B], [A])", token);

            var facts = await ReadAsync(fake, token);

            facts.ForeignKeys.ShouldBe(
            [
                new ForeignKeyFact("SentinelChild", "X", "SentinelParent", "B", "NO ACTION"),
                new ForeignKeyFact("SentinelChild", "Y", "SentinelParent", "A", "NO ACTION"),
            ]);
        }
    }

    [Fact]
    public async Task AForeignKeyInAnotherSchemaThatReusesADboForeignKeyNameIsNotAddedToTheDboFact()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelParent ([A] int NOT NULL CONSTRAINT PK_SentinelParent PRIMARY KEY)", token);
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelChild ([X] int NOT NULL)", token);
            await fake.ExecuteTestSqlAsync("ALTER TABLE SentinelChild ADD CONSTRAINT FK_SentinelSame FOREIGN KEY ([X]) REFERENCES SentinelParent ([A])", token);
            await fake.ExecuteTestSqlAsync("CREATE SCHEMA SentinelOther", token);
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelOther.OtherParent ([P] int NOT NULL CONSTRAINT PK_OtherParent PRIMARY KEY)", token);
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelOther.OtherChild ([Q] int NOT NULL)", token);
            await fake.ExecuteTestSqlAsync("ALTER TABLE SentinelOther.OtherChild ADD CONSTRAINT FK_SentinelSame FOREIGN KEY ([Q]) REFERENCES SentinelOther.OtherParent ([P])", token);

            var facts = await ReadAsync(fake, token);

            facts.ForeignKeys.ShouldHaveSingleItem().ShouldBe(new ForeignKeyFact("SentinelChild", "X", "SentinelParent", "A", "NO ACTION"));
        }
    }

    [Fact]
    public async Task AForeignKeyToAUniqueIndexShowsTheParentTableAndColumn()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelTarget ([Code] int NOT NULL)", token);
            await fake.ExecuteTestSqlAsync("CREATE UNIQUE INDEX UX_SentinelTarget ON SentinelTarget ([Code])", token);
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelRef ([Code] int NOT NULL)", token);
            await fake.ExecuteTestSqlAsync("ALTER TABLE SentinelRef ADD CONSTRAINT FK_SentinelRef FOREIGN KEY ([Code]) REFERENCES SentinelTarget ([Code]) ON DELETE CASCADE", token);

            var facts = await ReadAsync(fake, token);

            facts.ForeignKeys.ShouldHaveSingleItem().ShouldBe(new ForeignKeyFact("SentinelRef", "Code", "SentinelTarget", "Code", "CASCADE"));
        }
    }

    [Fact]
    public async Task TheFactsFileNamesTheLinkAndItsDeleteRuleOnTheChildTable()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync(AddOrderLink, token);

            var lines = await SchemaRunLinesAsync(fake, token);

            lines.ShouldContain("## Keys and links");
            lines.ShouldContain("| Table | Primary key | Foreign keys | Unique indexes |");
            lines.ShouldContain("| OrderItems | OrderItemId | OrderId -> Orders.OrderId (CASCADE) | none |");
        }
    }

    [Fact]
    public async Task ATableWithNoLinkIsStillListedWithNone()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var lines = await SchemaRunLinesAsync(fake, token);

            lines.ShouldContain("| OrderItems | OrderItemId | none | none |");
        }
    }

    [Fact]
    public async Task PrimaryKeysComeBackInKeyOrderSortedByTable()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var facts = await ReadAsync(fake, token);

            facts.PrimaryKeys.Single(static key => key.Table == "Orders").Columns.ShouldBe(["OrderId"]);
            facts.PrimaryKeys.Single(static key => key.Table == "AspNetUserRoles").Columns.ShouldBe(["UserId", "RoleId"]);
            facts.PrimaryKeys.Select(static key => key.Table).ShouldBe([.. facts.PrimaryKeys.Select(static key => key.Table).Order(StringComparer.Ordinal)]);
        }
    }

    [Fact]
    public async Task ATableWithNoKeyAndNoIndexShowsNoneInEveryColumn()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE TABLE SentinelKeyless ([Note] nvarchar(10) NULL)", token);

            var lines = await SchemaRunLinesAsync(fake, token);

            lines.ShouldContain("| SentinelKeyless | none | none | none |");
        }
    }

    [Fact]
    public async Task AUniqueIndexIsListedWithItsColumnsAndAPrimaryKeyIsNot()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE UNIQUE INDEX UX_OrderTypeName ON OrderTypes (OrderTypeName)", token);

            var facts = await ReadAsync(fake, token);
            var lines = await SchemaRunLinesAsync(fake, token);

            var index = facts.UniqueIndexes.ShouldHaveSingleItem();
            index.Table.ShouldBe("OrderTypes");
            index.Name.ShouldBe("UX_OrderTypeName");
            index.Columns.ShouldBe(["OrderTypeName"]);
            lines.ShouldContain("| OrderTypes | OrderTypeId | none | UX_OrderTypeName (OrderTypeName) |");
        }
    }

    [Fact]
    public async Task IdColumnsWithNoKeyAndNoLinkAreListedUntilALinkIsAdded()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var before = await ReadAsync(fake, token);

            before.UnlinkedIdColumns.ShouldContain(new UnlinkedIdColumn("Orders", "StatusId"));
            before.UnlinkedIdColumns.ShouldContain(new UnlinkedIdColumn("Orders", "OrderTypeId"));
            before.UnlinkedIdColumns.ShouldContain(new UnlinkedIdColumn("OrderItems", "OrderId"));
            before.UnlinkedIdColumns.ShouldNotContain(new UnlinkedIdColumn("Orders", "OrderId"));

            await fake.ExecuteTestSqlAsync(AddOrderLink, token);
            var after = await ReadAsync(fake, token);

            after.UnlinkedIdColumns.ShouldNotContain(new UnlinkedIdColumn("OrderItems", "OrderId"));
            after.UnlinkedIdColumns.ShouldContain(new UnlinkedIdColumn("Orders", "StatusId"));
        }
    }

    [Fact]
    public async Task TheFactsFileListsTheUnlinkedIdColumnsOnOneLine()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var lines = await SchemaRunLinesAsync(fake, token);

            var line = lines.Single(static line => line.StartsWith("Id columns with no link: ", StringComparison.Ordinal));
            line.ShouldContain("Orders.StatusId");
            line.ShouldContain("Orders.OrderTypeId");
        }
    }

    [Fact]
    public async Task OtherObjectsAreCountedAndNamedByKind()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var before = await SchemaRunLinesAsync(fake, token);

            before.ShouldContain("## Other objects");
            before.ShouldContain("Procedures: 1");
            before.ShouldContain($"- Procedure: {FakeLegacyRestore.ProcedureName}");
            before.ShouldContain("Views: 0");
            before.ShouldContain("Functions: 0");
            before.ShouldContain("Triggers: 0");

            await fake.ExecuteTestSqlAsync("CREATE VIEW SentinelView AS SELECT 1 AS [One]", token);
            await fake.ExecuteTestSqlAsync("CREATE FUNCTION SentinelFunction() RETURNS int AS BEGIN RETURN 1 END", token);
            var facts = await ReadAsync(fake, token);
            var after = await SchemaRunLinesAsync(fake, token);

            facts.Objects.ShouldContain(new ObjectFact("View", "SentinelView"));
            facts.Objects.ShouldContain(new ObjectFact("Function", "SentinelFunction"));
            after.ShouldContain("Views: 1");
            after.ShouldContain("Functions: 1");
            after.ShouldContain("- View: SentinelView");
        }
    }

    [Fact]
    public async Task ATestViewDoesNotAppearAsATableOrAnIdColumnSource()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("CREATE VIEW SentinelView AS SELECT 1 AS [SentinelId]", token);

            var facts = await ReadAsync(fake, token);

            facts.UnlinkedIdColumns.ShouldNotContain(static column => column.Table == "SentinelView");
        }
    }

    [Fact]
    public async Task TwoRunsOnTheSameRestoreWriteTheSameFile()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var first = await SchemaRunLinesAsync(fake, token);
            var second = await SchemaRunLinesAsync(fake, token);

            second.ShouldBe(first);
        }
    }

    [Fact]
    public void NoToolFileReadsAnObjectBody()
    {
        var toolRoot = Path.Combine(FindRepoRoot(), "tools", "Csps.LegacyFitCheck");
        var offenders = Directory.EnumerateFiles(toolRoot, "*.cs", SearchOption.AllDirectories)
            .Where(static file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(static file => File.ReadLines(file)
                .Where(static line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                .Any(static line => line.Contains("sql_modules", StringComparison.OrdinalIgnoreCase) || line.Contains("OBJECT_DEFINITION", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        offenders.ShouldBeEmpty("Only object names and counts are read, never a body.");
    }

    private static string FindRepoRoot()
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

    private static async Task<ConstraintFacts> ReadAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await ConstraintCatalog.ReadAsync(context, token);
        }
    }

    private static async Task<string[]> SchemaRunLinesAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var localRoot = Path.Combine(Path.GetTempPath(), $"csps-constraints-{Guid.NewGuid():N}", "_local");
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero));
            var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, time, output, error, token);

            exit.ShouldBe(Program.Succeeded, error.ToString());
            var file = Directory.EnumerateFiles(Path.Combine(localRoot, "legacy-discovery"), "schema-facts-*.md").ShouldHaveSingleItem();
            return await File.ReadAllLinesAsync(file, token);
        }
        finally
        {
            var root = Path.GetDirectoryName(localRoot)!;
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
