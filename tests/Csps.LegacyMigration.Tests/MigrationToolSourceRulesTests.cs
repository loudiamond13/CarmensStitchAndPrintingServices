using System.Text.RegularExpressions;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The import tool's own source rules, in force from its first file: no hand-written SQL, no EF logging hooks and no default host loggers (owner rule,
/// D-50, T-16-63, WR5-08), the Console touched only by Program, lines written only by Program and the run log, no exception text in any output,
/// no <c>*Runner.cs</c> file (the fit-check's runner rule scans that name), and the active import stamp scope may be declared only inside the tool
/// and is named nowhere under <c>src/</c> (T-16-12). Every C# file of the tool folder is scanned; comments are skipped so documentation may name the banned calls.
/// </summary>
public sealed partial class MigrationToolSourceRulesTests
{
    private const string ToolFolder = "tools/Csps.LegacyMigration";
    private const string SourceFolder = "src";
    private const string ActiveScope = "ActiveImportStampScope";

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
        "AddConsole",
        "AddDebug",
        "AddSimpleConsole",
        "AddSerilog",
        "ILogger<",
        "Host.CreateDefaultBuilder",
        "Host.CreateApplicationBuilder",
    ];

    private const string AllowedInternal = "CspsUnitOfWork";
    private const string ProgramFile = "tools/Csps.LegacyMigration/Program.cs";
    private const string LogFile = "tools/Csps.LegacyMigration/RunLog.cs";
    private const string LogTargetsFile = "tools/Csps.LegacyMigration/RunLog.Targets.cs";
    private const string PromptFile = "tools/Csps.LegacyMigration/Guards/HiddenPrompt.cs";
    private const string HostFile = "tools/Csps.LegacyMigration/Hosting/MigrationHost.cs";

    [Fact]
    public void NoToolFileHoldsHandWrittenSqlOrLogging()
    {
        var files = ToolFiles();
        files.ShouldNotBeEmpty();

        var offenders = files
            .SelectMany(relative => FileOffences(File.ReadLines(Path.Combine(FindRepoRoot(), relative))).Select(offence => $"{relative}: {offence}"))
            .ToList();

        offenders.ShouldBeEmpty("The tool holds no raw SQL and no EF logging hooks.");
    }

    [Fact]
    public void OnlyProgramTouchesTheConsoleAndOnlyTheRunLogWritesLines()
    {
        var root = FindRepoRoot();
        var files = ToolFiles();

        var consoleUsers = files.Where(relative => relative is not (ProgramFile or PromptFile) && ConsoleUse(File.ReadLines(Path.Combine(root, relative))).Count > 0).ToList();
        var writers = files.Where(relative => relative is not (ProgramFile or LogFile or LogTargetsFile or PromptFile) && LineWrites(File.ReadLines(Path.Combine(root, relative))).Count > 0).ToList();

        consoleUsers.ShouldBeEmpty("Only Program.cs and the hidden prompt touch the Console.");
        writers.ShouldBeEmpty("Only the run log (RunLog.cs and its partial RunLog.Targets.cs) and Program.cs write lines to the output and error writers (the hidden prompt writes its label).");
    }

    [Fact]
    public void NoToolFileWritesExceptionText()
    {
        var root = FindRepoRoot();

        var offenders = ToolFiles()
            .SelectMany(relative => ExceptionText(File.ReadLines(Path.Combine(root, relative))).Select(offence => $"{relative}: {offence}"))
            .ToList();

        offenders.ShouldBeEmpty("No exception message, stack trace or inner exception reaches the output: it can hold server names, database names or row values.");
    }

    [Fact]
    public void TheToolNamesNoInfrastructureInternalExceptTheUnitOfWork()
    {
        var root = FindRepoRoot();
        var internals = InfrastructureInternalNames();
        internals.ShouldContain(AllowedInternal);

        var offenders = ToolFiles()
            .SelectMany(relative => NamedInternals(File.ReadLines(Path.Combine(root, relative)), internals).Select(name => $"{relative}: {name}"))
            .ToList();

        offenders.ShouldBeEmpty($"The Infrastructure grant is for {AllowedInternal} only: the tool names no other internal Infrastructure type.");
    }

    [Theory]
    [InlineData("services.AddScoped<IAuditTrail, AuditTrail>();", true)]
    [InlineData("var store = new OrderStore(context);", true)]
    [InlineData("services.AddScoped<IUnitOfWork, CspsUnitOfWork>();", false)]
    [InlineData("// AuditTrail is not used here", false)]
    [InlineData("var auditTrailCount = 1;", false)]
    public void TheInternalNameScannerFlagsAWholeWordOnly(string line, bool flagged) =>
        NamedInternals([line], ["AuditTrail", "OrderStore", AllowedInternal]).Count.ShouldBe(flagged ? 1 : 0);

    [Fact]
    public void TheHostClearsEveryLoggerProvider()
    {
        ClearsProviders(File.ReadLines(Path.Combine(FindRepoRoot(), HostFile))).ShouldBeTrue();
    }

    [Fact]
    public void NoToolFileReadsTheEnvironmentOrAConfigurationSource()
    {
        var root = FindRepoRoot();

        var offenders = ToolFiles()
            .SelectMany(relative => EnvironmentUse(File.ReadLines(Path.Combine(root, relative))).Select(offence => $"{relative}: {offence}"))
            .ToList();

        offenders.ShouldBeEmpty("The live connection string comes only from the hidden prompt: no environment variable, configuration or settings source (16 D-19).");
    }

    [Theory]
    [InlineData("var text = Environment.GetEnvironmentVariable(\"X\");")]
    [InlineData("var all = Environment.GetEnvironmentVariables();")]
    [InlineData("var path = Environment.ExpandEnvironmentVariables(text);")]
    [InlineData("builder.AddEnvironmentVariables();")]
    [InlineData("var settings = new ConfigurationBuilder().Build();")]
    [InlineData("private readonly IConfiguration _configuration;")]
    public void TheEnvironmentScannerFlagsAUse(string line) => EnvironmentUse([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("// Environment.GetEnvironmentVariable is never used.")]
    [InlineData("var line = Environment.NewLine;")]
    public void TheEnvironmentScannerAllowsOtherLines(string line) => EnvironmentUse([line]).ShouldBeEmpty();

    [Theory]
    [InlineData("services.AddLogging(static logging => logging.ClearProviders());", true)]
    [InlineData("// logging.ClearProviders() would be here", false)]
    [InlineData("/// <summary>Calls ClearProviders().</summary>", false)]
    [InlineData("var provider = services.BuildServiceProvider();", false)]
    public void TheProviderRuleSeesCodeAndNotComments(string line, bool clears) => ClearsProviders([line]).ShouldBe(clears);

    [Theory]
    [InlineData("e", "await error.WriteLineAsync(e.Message);")]
    [InlineData("err", "var text = err.ToString();")]
    [InlineData("sql", "var text = sql?.Message;")]
    [InlineData("e", "var text = $\"failed: {e}\";")]
    [InlineData("e", "var text = Convert.ToString(e);")]
    [InlineData("problem", "var inner = problem.InnerException;")]
    [InlineData("e", "var data = e.Data;")]
    public void TheExceptionScannerFlagsAnyCatchVariable(string name, string use) =>
        ExceptionText([$"catch (InvalidOperationException {name})", "{", use]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("e", "var count = events.Count;")]
    [InlineData("e", "await error.WriteLineAsync(FailedMessage);")]
    [InlineData("e", "var data = entry.Data;")]
    public void TheExceptionScannerAllowsCodeThatDoesNotUseTheCatchVariable(string name, string use) =>
        ExceptionText([$"catch (InvalidOperationException {name})", "{", use]).ShouldBeEmpty();

    [Fact]
    public void NoToolFileIsNamedRunner() =>
        RunnerNamed(ToolFiles()).ShouldBeEmpty("The fit-check's runner rule scans *Runner.cs, so the tool names nothing that way.");

    [Fact]
    public void TheActiveStampScopeIsDeclaredOnlyUnderTheToolAndNamedNowhereInSrc()
    {
        var root = FindRepoRoot();
        var declarers = CodeFiles("tools")
            .Concat(CodeFiles(SourceFolder))
            .Where(relative => ScopeDeclarations(File.ReadLines(Path.Combine(root, relative))).Count > 0)
            .ToList();
        var naming = CodeFiles(SourceFolder)
            .Where(relative => NamesTheActiveScope(File.ReadAllText(Path.Combine(root, relative))))
            .ToList();

        declarers.ShouldAllBe(relative => relative.StartsWith(ToolFolder + "/", StringComparison.Ordinal), "ActiveImportStampScope may be declared only under tools/Csps.LegacyMigration.");
        naming.ShouldBeEmpty("No file under src/ may name ActiveImportStampScope.");
    }

    [Theory]
    [InlineData("await context.Database.ExecuteSqlRawAsync(\"DELETE FROM X\", ct);")]
    [InlineData("var rows = context.Orders.FromSqlRaw(\"SELECT * FROM Orders\");")]
    [InlineData("var ids = context.Database.SqlQuery<int>($\"SELECT Id FROM X\");")]
    [InlineData("command.CommandText = sql;")]
    [InlineData("command.CommandText += \" OR 1 = 1\";")]
    [InlineData("var command = new SqlCommand(sql, connection);")]
    [InlineData("var command = connection.CreateCommand();")]
    [InlineData("var count = command.ExecuteNonQueryAsync(ct);")]
    [InlineData("var count = command.ExecuteScalar();")]
    [InlineData("await using var reader = await command.ExecuteReaderAsync(ct);")]
    [InlineData("builder.EnableSensitiveDataLogging();")]
    [InlineData("builder.LogTo(Console.WriteLine);")]
    [InlineData("builder.UseLoggerFactory(factory);")]
    [InlineData("private static void Run(DbCommand command)")]
    [InlineData("await using var connection = new SqlConnection(text);")]
    [InlineData("SqlConnection connection = new(text);")]
    public void TheScannerFlagsEachBannedLine(string line) => FileOffences([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("var text = command.CommandText;")]
    [InlineData("if (command.CommandText == \"x\")")]
    [InlineData("var rows = await context.Orders.Where(row => row.OrderId == id).ToListAsync(ct);")]
    [InlineData("await context.Orders.ExecuteDeleteAsync(ct);")]
    [InlineData("    // The old code assigned CommandText and used ExecuteSqlRaw.")]
    [InlineData("    /// <summary>Never call FromSql or LogTo(.</summary>")]
    [InlineData("SqlConnection.ClearAllPools();")]
    [InlineData("var builder = new SqlConnectionStringBuilder(text);")]
    public void TheScannerAllowsReadsAndComments(string line) => FileOffences([line]).ShouldBeEmpty();

    [Theory]
    [InlineData("services.AddLogging(static logging => logging.AddConsole());")]
    [InlineData("builder.Logging.AddDebug();")]
    [InlineData("builder.AddSimpleConsole();")]
    [InlineData("builder.AddSerilog();")]
    [InlineData("private readonly ILogger<ImportCommand> _log;")]
    [InlineData("var host = Host.CreateDefaultBuilder(args).Build();")]
    [InlineData("var builder = Host.CreateApplicationBuilder(args);")]
    public void TheScannerFlagsEachHostLoggerToken(string line) => FileOffences([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("services.AddLogging(static logging => logging.ClearProviders());")]
    [InlineData("var provider = services.BuildServiceProvider();")]
    public void TheScannerAllowsClearingTheProviders(string line) => FileOffences([line]).ShouldBeEmpty();

    [Theory]
    [InlineData("Console.WriteLine(text);")]
    [InlineData("Console.Error.WriteLine(text);")]
    [InlineData("var writer = Console.Out;")]
    public void TheConsoleScannerFlagsAUse(string line) => ConsoleUse([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("// Console.WriteLine is only for Program.")]
    [InlineData("var writer = output;")]
    [InlineData("ConsoleCancelEventHandler handler = null;")]
    public void TheConsoleScannerAllowsOtherLines(string line) => ConsoleUse([line]).ShouldBeEmpty();

    [Theory]
    [InlineData("await output.WriteLineAsync(text);")]
    [InlineData("error.WriteLine(text);")]
    [InlineData("await error.WriteAsync(text);")]
    public void TheWriteScannerFlagsAWrite(string line) => LineWrites([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("await log.OrdersAsync(orders);")]
    [InlineData("// output.WriteLineAsync(text)")]
    public void TheWriteScannerAllowsOtherLines(string line) => LineWrites([line]).ShouldBeEmpty();

    [Theory]
    [InlineData("await error.WriteLineAsync(exception.Message);")]
    [InlineData("await error.WriteLineAsync(ex.Message);")]
    [InlineData("var text = exception.ToString();")]
    [InlineData("var text = ex.ToString();")]
    [InlineData("var trace = failure.StackTrace;")]
    [InlineData("var inner = failure.InnerException;")]
    [InlineData("await error.WriteLineAsync($\"failed: {exception}\");")]
    [InlineData("await error.WriteLineAsync($\"failed: {ex}\");")]
    [InlineData("var type = exception.GetType().Name; var text = exception.Message;")]
    public void TheExceptionScannerFlagsExceptionText(string line) => ExceptionText([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("catch (Exception exception) when (exception is not OperationCanceledException)")]
    [InlineData("throw new InvalidOperationException(\"A rejected order reached the import.\");")]
    [InlineData("await error.WriteLineAsync(FailedMessage);")]
    [InlineData("// exception.Message is never written")]
    public void TheExceptionScannerAllowsOtherLines(string line) => ExceptionText([line]).ShouldBeEmpty();

    [Fact]
    public void ABlockCommentIsSkippedButCodeAfterOneIsScanned()
    {
        FileOffences(["/*", "     * ExecuteScalar is banned", "     */"]).ShouldBeEmpty();
        FileOffences(["var total = factor", "    * (int)command.ExecuteScalar();"]).ShouldNotBeEmpty();
        FileOffences(["/* note */ var count = command.ExecuteScalar();"]).ShouldNotBeEmpty();
        FileOffences(["/*", " note", " */ var count = command.ExecuteScalar();"]).ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData("tools/Csps.LegacyMigration/FitRunner.cs")]
    [InlineData("tools/Csps.LegacyMigration/Import/ImportRunner.cs")]
    public void TheRunnerScannerFlagsARunnerFile(string path) => RunnerNamed([path]).ShouldBe([path]);

    [Theory]
    [InlineData("tools/Csps.LegacyMigration/Program.cs")]
    [InlineData("tools/Csps.LegacyMigration/Runner.txt")]
    [InlineData("tools/Csps.LegacyMigration/RunnerOptions.cs")]
    public void TheRunnerScannerAllowsOtherNames(string path) => RunnerNamed([path]).ShouldBeEmpty();

    [Theory]
    [InlineData("internal sealed class ActiveImportStampScope : IImportStampScope")]
    [InlineData("public sealed record ActiveImportStampScope(bool On) : IImportStampScope;")]
    [InlineData("internal readonly struct ActiveImportStampScope : IImportStampScope")]
    [InlineData("internal sealed class  ActiveImportStampScope(bool unused = false) : IImportStampScope")]
    public void TheScopeScannerFlagsADeclaration(string line) => ScopeDeclarations([line]).ShouldNotBeEmpty();

    [Theory]
    [InlineData("var scope = new ActiveImportStampScope();")]
    [InlineData("// internal sealed class ActiveImportStampScope : IImportStampScope")]
    [InlineData("internal sealed class NoImportStampScope : IImportStampScope")]
    public void TheScopeScannerAllowsUsesAndComments(string line) => ScopeDeclarations([line]).ShouldBeEmpty();

    [Theory]
    [InlineData("var scope = new ActiveImportStampScope();", true)]
    [InlineData("// see ActiveImportStampScope", true)]
    [InlineData("internal sealed class NoImportStampScope : IImportStampScope", false)]
    public void TheNamingScannerFlagsAnyMentionInSrc(string text, bool names) => NamesTheActiveScope(text).ShouldBe(names);

    // Assigning the command text is banned; reading it is not.
    [GeneratedRegex(@"\bCommandText\s*[-+*/]?=(?![=>])", RegexOptions.CultureInvariant)]
    private static partial Regex CommandTextAssignment();

    // A raw connection in any form. Clearing the pools and the connection string builder are allowed.
    [GeneratedRegex(@"\bSqlConnection\b(?!\.ClearAllPools\b)", RegexOptions.CultureInvariant)]
    private static partial Regex RawConnection();

    [GeneratedRegex(@"\bDbCommand\b", RegexOptions.CultureInvariant)]
    private static partial Regex DbCommandType();

    [GeneratedRegex(@"\b(?:class|record|struct)\s+ActiveImportStampScope\b", RegexOptions.CultureInvariant)]
    private static partial Regex ScopeDeclaration();

    [GeneratedRegex(@"\bConsole\s*\.", RegexOptions.CultureInvariant)]
    private static partial Regex ConsoleType();

    [GeneratedRegex(@"\.\s*Write(?:Line)?(?:Async)?\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex WriterCall();

    // The text of an exception: its message, its string form, its stack trace or its inner exception, or the exception itself in an interpolation.
    [GeneratedRegex(@"\b(?:ex|exception|error|failure|caught|inner)\s*\.\s*(?:Message|ToString\s*\()|\.\s*(?:StackTrace|InnerException)\b|\{\s*(?:ex|exception)\s*[}:]", RegexOptions.CultureInvariant)]
    private static partial Regex ExceptionTextUse();

    [GeneratedRegex(@"\b(?:GetEnvironmentVariables?|ExpandEnvironmentVariables|AddEnvironmentVariables|IConfiguration|ConfigurationBuilder)\b", RegexOptions.CultureInvariant)]
    private static partial Regex EnvironmentName();

    private static List<string> EnvironmentUse(IEnumerable<string> lines) => ScanCode(lines, static code => EnvironmentName().IsMatch(code) ? ["environment or configuration"] : []);

    private static List<string> ConsoleUse(IEnumerable<string> lines) => ScanCode(lines, static code => ConsoleType().IsMatch(code) ? ["Console"] : []);

    private static List<string> LineWrites(IEnumerable<string> lines) => ScanCode(lines, static code => WriterCall().IsMatch(code) ? ["Write"] : []);

    private static readonly string[] ExceptionNames = ["ex", "exception", "error", "failure", "caught", "inner"];

    // The text of an exception through any name it is held under: the usual names and every variable of a catch clause in the same lines.
    private static List<string> ExceptionText(IEnumerable<string> lines)
    {
        var all = lines.ToList();
        var names = CatchVariable().Matches(string.Join('\n', all)).Select(static match => match.Groups[1].Value).Concat(ExceptionNames).Distinct().Select(Regex.Escape);
        var name = string.Join('|', names);
        var held = new Regex(
            $@"\b(?:{name})\s*\??\s*\.\s*(?:Message\b|ToString\s*\(|StackTrace\b|InnerException\b|Data\b|GetBaseException\b)|\{{\s*(?:{name})\s*[}}:,]|\bToString\s*\(\s*(?:{name})\s*[,)]",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(200));
        return ScanCode(all, code => ExceptionTextUse().IsMatch(code) || held.IsMatch(code) ? ["exception text"] : []);
    }

    [GeneratedRegex(@"catch\s*\(\s*\w[\w.]*\s+(\w+)\s*\)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CatchVariable();

    private static bool ClearsProviders(IEnumerable<string> lines) => ScanCode(lines, static code => code.Contains("ClearProviders()", StringComparison.Ordinal) ? ["ClearProviders"] : []).Count > 0;

    // The internal types of Csps.Infrastructure that a tool granted its internals could name, less the one allowed.
    private static HashSet<string> InfrastructureInternalNames() =>
        [
            .. typeof(Csps.Infrastructure.AssemblyMarker).Assembly.GetTypes()
                .Where(static type => !type.IsPublic && !type.IsNestedPublic && !type.Name.Contains('<', StringComparison.Ordinal) && !type.IsNested)
                .Select(static type => type.Name),
        ];

    private static List<string> NamedInternals(IEnumerable<string> lines, IReadOnlyCollection<string> internals) =>
        ScanCode(lines, code => [.. internals.Where(name => name != AllowedInternal && WholeWord(code, name))]);

    private static bool WholeWord(string code, string name) =>
        Regex.IsMatch(code, $@"\b{Regex.Escape(name)}\b", RegexOptions.CultureInvariant);

    private static bool NamesTheActiveScope(string text) => text.Contains(ActiveScope, StringComparison.Ordinal);

    private static List<string> RunnerNamed(IEnumerable<string> relativePaths) =>
        [.. relativePaths.Where(static path => path.EndsWith("Runner.cs", StringComparison.Ordinal))];

    private static List<string> ScopeDeclarations(IEnumerable<string> lines) =>
        ScanCode(lines, static code => ScopeDeclaration().IsMatch(code) ? [ActiveScope] : []);

    private static List<string> FileOffences(IEnumerable<string> lines) => ScanCode(lines, Offences);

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

    private static List<string> Offences(string code)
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

        if (DbCommandType().IsMatch(code))
        {
            found.Add("DbCommand");
        }

        return found;
    }

    // Every C# file of the tool folder, as a path relative to the repository root.
    private static List<string> ToolFiles()
    {
        var files = CodeFiles(ToolFolder);
        files.ShouldNotBeEmpty($"{ToolFolder} must exist.");
        return files;
    }

    // Every C# file under one folder of the repository, as a path relative to the repository root, skipping build output.
    private static List<string> CodeFiles(string folder)
    {
        var root = FindRepoRoot();
        var folderRoot = Path.Combine(root, folder);
        Directory.Exists(folderRoot).ShouldBeTrue($"{folder} must exist.");

        return Directory.EnumerateFiles(folderRoot, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(IsScanned)
            .Order(StringComparer.Ordinal)
            .ToList();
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
