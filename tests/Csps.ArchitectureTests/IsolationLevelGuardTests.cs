using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// 14 D-151 (debug session orders-list-deadlock-matrix): SQL Server keeps a transaction's isolation level on the pooled connection
/// after the transaction ends, so a later request on that connection would read at that level and could deadlock with a writer.
/// The ledger read is the one place that sets a level (serializable, D-105), and it puts read committed back before it lets the
/// connection go. No other file under <c>src/</c> may name an isolation level, and a file that does must hold the reset.
/// </summary>
public sealed partial class IsolationLevelGuardTests
{
    private const string LedgerReader = "src/Csps.Infrastructure/Money/StaffMoneyReader.cs";

    private static readonly string[] OtherLevels =
    [
        "IsolationLevel.Serializable",
        "IsolationLevel.RepeatableRead",
        "IsolationLevel.Snapshot",
        "IsolationLevel.ReadUncommitted",
        "IsolationLevel.Chaos",
    ];

    // The reset needs the connection held open, a read committed transaction, and the close after it.
    private static readonly string[] ResetTokens = ["OpenConnectionAsync", "IsolationLevel.ReadCommitted", "CloseConnectionAsync"];

    [Fact]
    public void NoFileUnderSrcNamesAnIsolationLevelExceptTheLedgerReader()
    {
        var offenders = new List<string>();
        foreach (var file in SourceFiles())
        {
            var relative = Relative(file);
            if (relative == LedgerReader)
            {
                continue;
            }

            offenders.AddRange(File.ReadLines(file).Select(CodeOnly).Where(NamesALevel).Select(line => $"{relative}: {line.Trim()}"));
        }

        offenders.ShouldBeEmpty("Only the ledger reader sets an isolation level, and it resets the pooled connection (14 D-151). Ask the owner before adding another.");
    }

    [Fact]
    public void TheLedgerReaderStillSetsALevelAndHoldsTheReset()
    {
        var path = RepoRoot.PathOf(LedgerReader);
        File.Exists(path).ShouldBeTrue("A moved ledger reader must also move in this guard.");

        var code = File.ReadLines(path).Select(CodeOnly).ToList();
        code.Any(line => OtherLevels.Any(level => line.Contains(level, StringComparison.Ordinal)))
            .ShouldBeTrue("The ledger reader no longer runs serializable. If that is deliberate, remove it from this guard.");
        MissingReset(code).ShouldBeEmpty("A serializable read must keep its pooled connection open, then put read committed back before it closes it (14 D-151).");
    }

    [Theory]
    [InlineData("var t = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);")]
    [InlineData("var t = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);")]
    [InlineData("var options = new TransactionOptions { IsolationLevel = IsolationLevel.Snapshot };")]
    [InlineData("var level = (System.Data.IsolationLevel)4;")]
    public void TheScannerFlagsEachWayOfNamingALevel(string line) => NamesALevel(CodeOnly(line)).ShouldBeTrue();

    [Theory]
    [InlineData("using System.Data;")]
    [InlineData("    // The level is IsolationLevel.Serializable here.")]
    [InlineData("    /// <summary>Runs at IsolationLevel.Snapshot.</summary>")]
    [InlineData("     * IsolationLevel.Chaos is banned")]
    [InlineData("var text = \"IsolationLevel.Serializable\";")]
    [InlineData("var count = 1; // IsolationLevel.Serializable")]
    [InlineData("var isolationLevelName = name;")]
    public void TheScannerIgnoresCommentsStringsAndOtherNames(string line) => NamesALevel(CodeOnly(line)).ShouldBeFalse();

    [Fact]
    public void ASerializableReadWithTheWholeResetIsComplete() =>
        MissingReset(["BeginTransactionAsync(IsolationLevel.Serializable)", "OpenConnectionAsync(token)", "BeginTransactionAsync(IsolationLevel.ReadCommitted)", "CloseConnectionAsync()"])
            .ShouldBeEmpty();

    [Fact]
    public void ASerializableReadWithNoResetIsMissingAllOfIt() =>
        MissingReset(["BeginTransactionAsync(IsolationLevel.Serializable)"])
            .ShouldBe(["OpenConnectionAsync", "IsolationLevel.ReadCommitted", "CloseConnectionAsync"]);

    [Fact]
    public void ASerializableReadThatResetsAfterEfClosesTheConnectionIsMissingTheHold() =>
        MissingReset(["BeginTransactionAsync(IsolationLevel.Serializable)", "BeginTransactionAsync(IsolationLevel.ReadCommitted)"])
            .ShouldBe(["OpenConnectionAsync", "CloseConnectionAsync"]);

    [Theory]
    [InlineData("IsolationLevel.Snapshot")]
    [InlineData("IsolationLevel.RepeatableRead")]
    [InlineData("IsolationLevel.ReadUncommitted")]
    public void AnyOtherLevelNeedsTheResetToo(string level) => MissingReset([$"BeginTransactionAsync({level})"]).Count.ShouldBe(3);

    [Fact]
    public void CodeThatOnlyReadsAtReadCommittedNeedsNoReset() => MissingReset(["BeginTransactionAsync(IsolationLevel.ReadCommitted)"]).ShouldBeEmpty();

    // The reset tokens a file is missing. A file that sets no other level than read committed needs none.
    private static List<string> MissingReset(IEnumerable<string> codeLines)
    {
        var code = codeLines.ToList();
        var setsAnotherLevel = code.Any(line => OtherLevels.Any(level => line.Contains(level, StringComparison.Ordinal)));
        return setsAnotherLevel
            ? [.. ResetTokens.Where(token => !code.Any(line => line.Contains(token, StringComparison.Ordinal)))]
            : [];
    }

    private static bool NamesALevel(string code) => code.Contains("IsolationLevel", StringComparison.Ordinal);

    // Lines that are only a comment are blank. Strings and trailing comments are cut so a comment may name a level.
    private static string CodeOnly(string line)
    {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//", StringComparison.Ordinal)
            || trimmed.StartsWith("/*", StringComparison.Ordinal)
            || trimmed.StartsWith('*'))
        {
            return string.Empty;
        }

        var withoutStrings = QuotedText().Replace(line, "\"\"");
        var comment = withoutStrings.IndexOf("//", StringComparison.Ordinal);
        return comment < 0 ? withoutStrings : withoutStrings[..comment];
    }

    // Generated migrations and build output are not scanned, as in the inline SQL guard.
    private static IEnumerable<string> SourceFiles() =>
        Directory.EnumerateFiles(RepoRoot.PathOf("src"), "*.cs", SearchOption.AllDirectories)
            .Where(file =>
            {
                var relative = Relative(file);
                var segments = relative.Split('/');
                return !segments.Contains("bin", StringComparer.OrdinalIgnoreCase)
                    && !segments.Contains("obj", StringComparer.OrdinalIgnoreCase)
                    && !relative.Contains("/Persistence/Migrations/", StringComparison.Ordinal);
            });

    private static string Relative(string file) =>
        Path.GetRelativePath(RepoRoot.Find(), file).Replace('\\', '/');

    [GeneratedRegex(@"""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'", RegexOptions.CultureInvariant)]
    private static partial Regex QuotedText();
}
