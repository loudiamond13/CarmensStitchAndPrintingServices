using System.Text.RegularExpressions;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>
/// The fit check holds no hand-written SQL (owner rule, D-50) and no EF logging hooks (D-02, T-07.1-06). Every C# file under
/// tools/Csps.LegacyFitCheck is scanned. Reading the command text EF generated is allowed, because the read-only guard needs it;
/// assigning it is not. Raw commands and connections are banned in every form, and only the read-only guard may name DbCommand.
/// It also scans tests/ for raw SQL calls outside the named files (D-64, D-68).
/// </summary>
public sealed partial class ToolSourceRulesTests
{
    private const string ToolFolder = "tools/Csps.LegacyFitCheck";
    private const string GuardFile = "Source/ReadOnlyCommandGuard.cs";
    private const string TestsFolder = "tests";

    private static readonly string[] RawSqlTokens = ["ExecuteSql", "FromSql", "SqlQuery"];

    // Test files that may hold raw SQL calls, relative to tests/. Each entry names its ruling.
    private static readonly string[] AllowedRawSqlTestFiles =
    [
        // D-64: the one raw SQL helper in the fakes, used only on throwaway CSPS_Test databases.
        "Csps.LegacyFitCheck.Tests/Fakes/FakeLegacyRestore.cs",

        // 07.1 D-86: proves the read-only guard refuses raw SQL.
        "Csps.LegacyFitCheck.Tests/ReadOnlyGuardTests.cs",

        // D-68: same purpose as the D-86 proof, against the discovery context.
        "Csps.LegacyFitCheck.Tests/DiscoveryModelTests.cs",

        // D-68: SET DEADLOCK_PRIORITY LOW has no EF call.
        "Csps.Server.IntegrationTests/Users/CreateUserDeadlockTests.cs",
    ];

    // Not allowed. D-68 rewrites these with ExecuteUpdateAsync or LINQ in a follow-up quick task. The list can only shrink.
    private static readonly string[] ToBeRewritten =
    [
        "Csps.Infrastructure.IntegrationTests/Persistence/CspsUnitOfWorkTests.cs",
        "Csps.Server.IntegrationTests/Auth/PasswordResetTests.cs",
        "Csps.Server.IntegrationTests/Orders/OrderPublicSettingsEndpointTests.cs",
    ];

    private static readonly string[] BannedTokens =
    [
        "ExecuteSql",
        "FromSql",
        "SqlQuery",
        "SqlCommand",
        "CreateCommand(",
        "ExecuteReader",
        "ExecuteNonQuery",
        "ExecuteScalar",
        "EnableSensitiveDataLogging",
        "LogTo(",
        "LoggerFactory",
    ];

    [Fact]
    public void NoToolFileHoldsHandWrittenSqlOrLogging()
    {
        var root = FindRepoRoot();
        var toolRoot = Path.Combine(root, ToolFolder);
        Directory.Exists(toolRoot).ShouldBeTrue();

        var files = Directory.EnumerateFiles(toolRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => IsScanned(Path.GetRelativePath(toolRoot, file).Replace('\\', '/')))
            .ToList();
        files.ShouldNotBeEmpty();

        var offenders = files
            .SelectMany(file =>
            {
                var relative = Path.GetRelativePath(toolRoot, file).Replace(Path.DirectorySeparatorChar, '/');
                return FileOffences(File.ReadLines(file), relative).Select(offence => $"{relative}: {offence}");
            })
            .ToList();

        offenders.ShouldBeEmpty("The tool holds no raw SQL and no EF logging hooks.");
    }

    [Fact]
    public void TheRunnerNeverCommitsTheReadTransaction()
    {
        var runner = File.ReadAllText(Path.Combine(FindRepoRoot(), ToolFolder, "FitCheckRunner.cs"));

        runner.ShouldContain("BeginTransactionAsync");
        runner.ShouldNotContain("CommitAsync");
        runner.ShouldNotContain(".Commit(");
    }

    [Fact]
    public void EveryRunnerHoldsAReadTransactionItNeverCommits()
    {
        var toolRoot = Path.Combine(FindRepoRoot(), ToolFolder);
        var runners = Directory.EnumerateFiles(toolRoot, "*Runner.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(toolRoot, file).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(IsScanned)
            .ToList();

        runners.ShouldContain("FitCheckRunner.cs");
        runners.ShouldContain("Discovery/DiscoveryRunner.cs");

        var offenders = runners
            .SelectMany(relative => RunnerOffences(File.ReadAllText(Path.Combine(toolRoot, relative))).Select(offence => $"{relative}: {offence}"))
            .ToList();

        offenders.ShouldBeEmpty("Every runner holds one read transaction and never commits it.");
    }

    [Theory]
    [InlineData("var rows = 1;", "no BeginTransactionAsync")]
    [InlineData("await source.Database.BeginTransactionAsync(ct); await transaction.CommitAsync(ct);", "CommitAsync")]
    [InlineData("await source.Database.BeginTransactionAsync(ct); transaction.Commit();", ".Commit(")]
    public void TheRunnerScannerFlagsAMissingTransactionOrACommit(string text, string expected) =>
        RunnerOffences(text).ShouldContain(expected);

    [Fact]
    public void TheRunnerScannerAllowsATransactionThatIsNeverCommitted() =>
        RunnerOffences("var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);").ShouldBeEmpty();

    [Theory]
    [InlineData("await context.Database.ExecuteSqlRawAsync(\"DELETE FROM X\", ct);")]
    [InlineData("var rows = context.Orders.FromSqlRaw(\"SELECT * FROM Orders\");")]
    [InlineData("var ids = context.Database.SqlQuery<int>($\"SELECT Id FROM X\");")]
    [InlineData("command.CommandText = sql;")]
    [InlineData("command.CommandText=sql;")]
    [InlineData("command.CommandText += \" OR 1 = 1\";")]
    [InlineData("var command = new SqlCommand(sql, connection);")]
    [InlineData("var count = command.ExecuteNonQueryAsync(ct);")]
    [InlineData("var count = command.ExecuteScalar();")]
    [InlineData("builder.EnableSensitiveDataLogging();")]
    [InlineData("builder.LogTo(Console.WriteLine);")]
    [InlineData("builder.UseLoggerFactory(factory);")]
    [InlineData("SqlCommand command = new(sql, connection);")]
    [InlineData("var command = new Microsoft.Data.SqlClient.SqlCommand(sql, connection);")]
    [InlineData("var command = connection.CreateCommand();")]
    [InlineData("var command = context.Database.GetDbConnection().CreateCommand();")]
    [InlineData("var reader = command.ExecuteReader();")]
    [InlineData("await using var reader = await command.ExecuteReaderAsync(ct);")]
    [InlineData("private static void Run(DbCommand command)")]
    [InlineData("await using var connection = new SqlConnection(text);")]
    [InlineData("SqlConnection connection = new(text);")]
    public void TheScannerFlagsEachBannedLine(string line) => FileOffences([line], "Checks/Sample.cs").ShouldNotBeEmpty();

    [Theory]
    [InlineData("var allowed = ReadOnlyCommandGuard.IsAllowedRead(eventData.CommandSource, command.CommandText);")]
    [InlineData("if (command.CommandText == \"x\")")]
    [InlineData("var text = command.CommandText;")]
    [InlineData("var rows = await context.Orders.Where(row => row.OrderId == id).ToListAsync(ct);")]
    [InlineData("await context.Orders.ExecuteDeleteAsync(ct);")]
    [InlineData("    // The old code assigned CommandText and used ExecuteSqlRaw.")]
    [InlineData("    /// <summary>Never call FromSql or LogTo(.</summary>")]
    [InlineData("SqlConnection.ClearAllPools();")]
    [InlineData("var builder = new SqlConnectionStringBuilder(text);")]
    public void TheScannerAllowsReadsAndComments(string line) => FileOffences([line], "Checks/Sample.cs").ShouldBeEmpty();

    [Fact]
    public void OnlyTheReadOnlyGuardMayNameDbCommand()
    {
        const string GuardLine = "public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result) =>";

        FileOffences([GuardLine], "Source/ReadOnlyCommandGuard.cs").ShouldBeEmpty();
        FileOffences([GuardLine], "Source/LegacySource.cs").ShouldNotBeEmpty();
        FileOffences(["var command = connection.CreateCommand();"], "Source/ReadOnlyCommandGuard.cs").ShouldNotBeEmpty();
    }

    [Fact]
    public void ABlockCommentIsSkippedButALineStartingWithAStarOutsideOneIsScanned()
    {
        FileOffences(["/*", "     * ExecuteScalar is banned", "     */"], "Checks/Sample.cs").ShouldBeEmpty();
        FileOffences(["var total = factor", "    * (int)command.ExecuteScalar();"], "Checks/Sample.cs").ShouldNotBeEmpty();
        FileOffences(["/* note */ var count = command.ExecuteScalar();"], "Checks/Sample.cs").ShouldNotBeEmpty();
        FileOffences(["/*", " note", " */ var count = command.ExecuteScalar();"], "Checks/Sample.cs").ShouldNotBeEmpty();
    }

    [Fact]
    public void NoTestFileHoldsRawSqlOutsideTheNamedExceptions()
    {
        var offenders = TestFilesWithRawSql().Except(AllowedRawSqlTestFiles).Except(ToBeRewritten).ToList();

        offenders.ShouldBeEmpty("Raw SQL calls under tests/ are allowed only in the files named in D-64 and D-68.");
    }

    [Fact]
    public void EveryNamedOrToBeRewrittenTestFileStillHoldsRawSql()
    {
        var holding = TestFilesWithRawSql();

        AllowedRawSqlTestFiles.Concat(ToBeRewritten).Where(file => !holding.Contains(file)).ShouldBeEmpty("The lists can only shrink: remove an entry once its file holds no raw SQL.");
    }

    [Theory]
    [InlineData("await context.Database.ExecuteSqlRawAsync(statement, token);")]
    [InlineData("await context.Database.ExecuteSqlInterpolatedAsync($\"UPDATE X SET A = {a}\", token);")]
    [InlineData("var rows = context.Orders.FromSqlRaw(query);")]
    [InlineData("var rows = context.Orders.FromSql($\"SELECT * FROM Orders WHERE Id = {id}\");")]
    [InlineData("var ids = context.Database.SqlQueryRaw<int>(text);")]
    [InlineData("var ids = context.Database.SqlQuery<int>($\"SELECT 1 AS [Value]\");")]
    [InlineData("context.Database.ExecuteSql(statement);")]
    [InlineData("var path = @\"C:\\dir\\\"; context.Database.ExecuteSqlRaw(path);")]
    [InlineData("var quote = '\"'; context.Database.ExecuteSqlRaw(quote.ToString());")]
    public void TheTestScannerFlagsEachRawSqlCall(string line) => TestFileOffences([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("\"ExecuteSql\",")]
    [InlineData("[InlineData(\"await context.Database.ExecuteSqlRawAsync(\\\"DELETE FROM X\\\", ct);\")]")]
    [InlineData("    // The old code used ExecuteSqlRaw here.")]
    [InlineData("    /// <summary>Never use FromSql.</summary>")]
    [InlineData("var rows = await context.Orders.Where(row => row.OrderId == id).ToListAsync(ct);")]
    [InlineData("await context.Orders.ExecuteDeleteAsync(ct);")]
    [InlineData("var text = $\"The helper named SqlQuery is gone, {id}\";")]
    [InlineData("var text = \"keep\"; // ExecuteSql in a trailing comment")]
    public void TheTestScannerAllowsLiteralsAndComments(string line) => TestFileOffences([line]).ShouldBeEmpty();

    [Fact]
    public void TheTestScannerSkipsBlockComments()
    {
        TestFileOffences(["/*", "     * ExecuteSqlRaw is old", "     */"]).ShouldBeEmpty();
        TestFileOffences(["/* note */ context.Database.ExecuteSqlRaw(text);"]).ShouldNotBeEmpty();
    }

    [GeneratedRegex(@"\bCommandText\s*[-+*/]?=(?![=>])", RegexOptions.CultureInvariant)]
    private static partial Regex CommandTextAssignment();

    // A raw connection in any form. Clearing the pools and the connection string builder are allowed.
    [GeneratedRegex(@"\bSqlConnection\b(?!\.ClearAllPools\b)", RegexOptions.CultureInvariant)]
    private static partial Regex RawConnection();

    [GeneratedRegex(@"\bDbCommand\b", RegexOptions.CultureInvariant)]
    private static partial Regex DbCommandType();

    // Char literals, verbatim strings, then regular and interpolated strings, matched left to right.
    [GeneratedRegex(@"'(?:\\.|[^'\\])'|\$?@""(?:""""|[^""])*""|@\$""(?:""""|[^""])*""|\$?""(?:\\.|[^""\\])*""", RegexOptions.CultureInvariant)]
    private static partial Regex Literal();

    // Raw SQL calls in code. Comments and the contents of literals are not code.
    private static List<string> TestFileOffences(IEnumerable<string> lines) =>
        ScanCode(lines, code =>
        {
            var blanked = Literal().Replace(code, "\"\"");
            var comment = blanked.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                blanked = blanked[..comment];
            }

            return RawSqlTokens.Where(token => blanked.Contains(token, StringComparison.Ordinal)).ToList();
        });

    private static List<string> TestFilesWithRawSql()
    {
        var testsRoot = Path.Combine(FindRepoRoot(), TestsFolder);
        Directory.Exists(testsRoot).ShouldBeTrue();

        return Directory.EnumerateFiles(testsRoot, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(testsRoot, file).Replace('\\', '/'))
            .Where(IsScanned)
            .Where(relative => TestFileOffences(File.ReadLines(Path.Combine(testsRoot, relative))).Count > 0)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    // Scans the lines of one file. Line comments and block comments are skipped, so documentation may name the banned calls.
    private static List<string> FileOffences(IEnumerable<string> lines, string relativePath) =>
        ScanCode(lines, code => Offences(code, relativePath));

    // Runs the scan on each line of code, after skipping comment-only lines and block comments.
    private static List<string> ScanCode(IEnumerable<string> lines, Func<string, List<string>> scan)
    {
        var found = new List<string>();
        var inBlock = false;
        foreach (var line in lines)
        {
            var code = line.TrimStart();
            if (!inBlock && code.StartsWith("/*", StringComparison.Ordinal))
            {
                inBlock = true;
                code = code[2..];
            }

            if (inBlock)
            {
                var end = code.IndexOf("*/", StringComparison.Ordinal);
                if (end < 0)
                {
                    continue;
                }

                inBlock = false;
                code = code[(end + 2)..].TrimStart();
            }

            if (code.Length == 0 || code.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            found.AddRange(scan(code));
        }

        return found;
    }

    // A runner must open a read transaction and never commit it.
    private static List<string> RunnerOffences(string text)
    {
        var found = new List<string>();
        if (!text.Contains("BeginTransactionAsync", StringComparison.Ordinal))
        {
            found.Add("no BeginTransactionAsync");
        }

        if (text.Contains("CommitAsync", StringComparison.Ordinal))
        {
            found.Add("CommitAsync");
        }

        if (text.Contains(".Commit(", StringComparison.Ordinal))
        {
            found.Add(".Commit(");
        }

        return found;
    }

    private static List<string> Offences(string code, string relativePath)
    {
        var found = BannedTokens.Where(token => code.Contains(token, StringComparison.Ordinal)).ToList();
        if (CommandTextAssignment().IsMatch(code))
        {
            found.Add("CommandText assignment");
        }

        if (RawConnection().IsMatch(code))
        {
            found.Add("SqlConnection");
        }

        if (DbCommandType().IsMatch(code) && relativePath != GuardFile)
        {
            found.Add("DbCommand");
        }

        return found;
    }

    private static bool IsScanned(string relativePath)
    {
        var segments = relativePath.Split('/');
        return !segments.Contains("bin", StringComparer.OrdinalIgnoreCase) && !segments.Contains("obj", StringComparer.OrdinalIgnoreCase);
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
}
