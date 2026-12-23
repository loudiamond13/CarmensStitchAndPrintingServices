namespace Csps.ArchitectureTests;

/// <summary>
/// A test that expects a connection to fail must aim at an address that fails the same way on the Linux CI, which cannot open LocalDB.
/// This rule reads every test source file: one that expects a connection error holds no LocalDB address.
/// </summary>
public sealed class PortableTestAddressTests
{
    private const string Placeholder = "{expect}";
    private const string ReservedAddress = "tcp:db.invalid.example,1433";

    // Built from two parts, so this file never holds the whole token and never matches itself.
    private static readonly string ExpectToken = "<Sql" + "Exception>";

    [Fact]
    public void NoTestThatExpectsAConnectionErrorNamesLocalDb()
    {
        var root = RepoRoot.PathOf("tests");
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(path => (Path: Path.GetRelativePath(RepoRoot.Find(), path).Replace('\\', '/'), Full: path))
            .Where(static file => !InBuildFolder(file.Path))
            .Select(static file => (file.Path, Text: File.ReadAllText(file.Full)))
            .ToList();

        files.Count(file => file.Text.Contains(ExpectToken, StringComparison.Ordinal)).ShouldBeGreaterThan(0, "The rule must see the tests that expect a connection error.");
        var offenders = files.Where(file => IsOffender(file.Text)).Select(static file => file.Path).Order(StringComparer.Ordinal).ToList();

        offenders.ShouldBeEmpty($"These tests expect a connection error and name LocalDB, which the Linux CI cannot open. Aim them at the reserved address {ReservedAddress}.");
    }

    [Theory]
    [InlineData("await Should.ThrowAsync" + Placeholder + "(() => x); var a = @\"(localdb)\\x\";", true)]
    [InlineData("await Should.ThrowAsync" + Placeholder + "(() => x); var a = \"(LocalDB)\\x\";", true)]
    [InlineData("await Should.ThrowAsync" + Placeholder + "(() => x); var a = \"tcp:db.invalid.example,1433\";", false)]
    [InlineData("var a = @\"(localdb)\\x\";", false)]
    [InlineData("", false)]
    public void TheScannerNeedsBothTheExpectTokenAndLocalDb(string template, bool offender) =>
        IsOffender(template.Replace(Placeholder, ExpectToken, StringComparison.Ordinal)).ShouldBe(offender);

    private static bool IsOffender(string text) =>
        text.Contains(ExpectToken, StringComparison.Ordinal) && text.Contains("localdb", StringComparison.OrdinalIgnoreCase);

    private static bool InBuildFolder(string path) =>
        path.Split('/').Any(static part => part is "bin" or "obj");
}
