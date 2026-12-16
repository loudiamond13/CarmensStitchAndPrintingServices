using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// 16 D-40, T-16-12: under <c>src/</c> only <c>NoImportStampScope</c> may implement <c>IImportStampScope</c>, so no host code can
/// switch the import stamp seam on. The import tool brings its own active scope from outside <c>src/</c>.
/// </summary>
public sealed partial class ImportStampSeamTests
{
    private const string AllowedFile = "Csps.Infrastructure/Persistence/NoImportStampScope.cs";

    [Fact]
    public void OnlyTheInactiveScopeImplementsThePortUnderSrc()
    {
        var sourceRoot = RepoRoot.PathOf("src");
        var implementers = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(sourceRoot, file).Replace('\\', '/'))
            .Where(IsScanned)
            .Where(relative => DeclaresAnImplementer(File.ReadAllText(Path.Combine(sourceRoot, relative))))
            .ToList();

        implementers.ShouldBe([AllowedFile]);
    }

    [Theory]
    [InlineData("internal sealed class Always : IImportStampScope { }")]
    [InlineData("public class Always(Foo foo) : Base, IImportStampScope\n{\n}")]
    [InlineData("public sealed record Always : Csps.Application.Ports.IImportStampScope;")]
    [InlineData("public struct Always : IDisposable, IImportStampScope { }")]
    [InlineData("public interface IMore : IImportStampScope { }")]
    public void TheScannerFlagsEachWayToImplementThePort(string source) => DeclaresAnImplementer(source).ShouldBeTrue();

    [Theory]
    [InlineData("public interface IImportStampScope\n{\n    bool IsActive { get; }\n}")]
    [InlineData("// internal sealed class Always : IImportStampScope { }")]
    [InlineData("/// <see cref=\"IImportStampScope\"/> is read here.\ninternal sealed class Reader(IImportStampScope scope) : Base { }")]
    public void TheScannerAllowsTheDeclarationCommentsAndReaders(string source) => DeclaresAnImplementer(source).ShouldBeFalse();

    private static bool IsScanned(string relativePath)
    {
        var segments = relativePath.Split('/');
        return !segments.Contains("bin", StringComparer.OrdinalIgnoreCase) && !segments.Contains("obj", StringComparer.OrdinalIgnoreCase);
    }

    // A type declaration whose base list, up to the opening brace or semicolon, names the port. Comment lines are dropped first.
    private static bool DeclaresAnImplementer(string source)
    {
        var code = CommentLine().Replace(source, string.Empty);
        return Implementer().IsMatch(code);
    }

    [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
    private static partial Regex CommentLine();

    [GeneratedRegex(@"\b(class|record|struct|interface)\s+\w+[^{;=]*?:[^{;=]*\bIImportStampScope\b")]
    private static partial Regex Implementer();
}
