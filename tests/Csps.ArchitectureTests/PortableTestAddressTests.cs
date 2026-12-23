using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// A test that expects a connection to fail must aim at an address that fails the same way on the Linux CI, which cannot open LocalDB.
/// This rule reads every test source file: one that names the SQL client's exception type holds no LocalDB address. It cannot see a test that
/// expects the failure without naming the type, such as one EF wraps in another exception, so the Linux CI run stays the proof.
/// </summary>
public sealed class PortableTestAddressTests
{
    private const string Placeholder = "{expect}";
    private const string ReservedAddress = "tcp:db.invalid.example,1433";

    // Built from two parts, so this file never holds the whole name and never matches itself.
    private static readonly string TypeName = "Sql" + "Exception";
    private static readonly Regex ExpectToken = new($@"\b{TypeName}\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

    [Fact]
    public void NoTestThatExpectsAConnectionErrorNamesLocalDb()
    {
        var root = RepoRoot.PathOf("tests");
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(path => (Path: Path.GetRelativePath(RepoRoot.Find(), path).Replace('\\', '/'), Full: path))
            .Where(static file => !InBuildFolder(file.Path))
            .Select(static file => (file.Path, Text: File.ReadAllText(file.Full)))
            .ToList();

        files.Count(static file => ExpectToken.IsMatch(file.Text)).ShouldBeGreaterThan(0, "The rule must see the tests that expect a connection error.");
        var offenders = files.Where(file => IsOffender(file.Text)).Select(static file => file.Path).Order(StringComparer.Ordinal).ToList();

        offenders.ShouldBeEmpty($"These tests expect a connection error and name LocalDB, which the Linux CI cannot open. Aim them at the reserved address {ReservedAddress}.");
    }

    [Theory]
    [InlineData("await Should.ThrowAsync<" + Placeholder + ">(() => x); var a = @\"(localdb)\\x\";", true)]
    [InlineData("await Should.ThrowAsync<" + Placeholder + ">(() => x); var a = \"(LocalDB)\\x\";", true)]
    [InlineData("await Should.ThrowAsync<" + Placeholder + ">(() => x); var a = \"tcp:db.invalid.example,1433\";", false)]
    [InlineData("error is " + Placeholder + "; var a = @\"(localdb)\\x\";", true)]
    [InlineData("catch (" + Placeholder + " e) { } var a = @\"(localdb)\\x\";", true)]
    [InlineData("typeof(Microsoft.Data.SqlClient." + Placeholder + "); var a = @\"(localdb)\\x\";", true)]
    [InlineData("My" + Placeholder + "Helper x; var a = @\"(localdb)\\x\";", false)]
    [InlineData("var a = @\"(localdb)\\x\";", false)]
    [InlineData("", false)]
    public void TheScannerNeedsBothTheExpectTokenAndLocalDb(string template, bool offender) =>
        IsOffender(template.Replace(Placeholder, TypeName, StringComparison.Ordinal)).ShouldBe(offender);

    private static bool IsOffender(string text) =>
        ExpectToken.IsMatch(text) && text.Contains("localdb", StringComparison.OrdinalIgnoreCase);

    private static bool InBuildFolder(string path) =>
        path.Split('/').Any(static part => part is "bin" or "obj");
}
