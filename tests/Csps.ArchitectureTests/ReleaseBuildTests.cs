using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Csps.ArchitectureTests;

/// <summary>
/// 14 D-72 (R-24): the Testing-only types (TestingImageDelivery, TestingImageStorage, StoredTestImage, InMemoryEmailSink and
/// the rest of the files wholly inside <c>#if CSPS_TESTING</c>) exist only in Debug builds. Each test file that names one
/// outside an <c>#if DEBUG</c> block is left out of Release builds through its project file, and only there.
/// </summary>
public sealed partial class ReleaseBuildTests
{
    private const string ReleaseCondition = "'$(Configuration)' == 'Release'";

    private static readonly Lazy<Regex> TestingType = new(BuildTestingTypePattern);

    [Fact]
    public void TheTestingOnlyTypesIncludeTheImageAndEmailDoubles()
    {
        var pattern = TestingType.Value;

        foreach (var name in new[] { "TestingImageDelivery", "TestingImageStorage", "StoredTestImage", "InMemoryEmailSink" })
        {
            pattern.IsMatch(name).ShouldBeTrue($"{name} should be found as a Testing-only type.");
        }
    }

    [Theory]
    [InlineData("tests/Csps.Server.IntegrationTests", "Csps.Server.IntegrationTests.csproj")]
    [InlineData("tests/Csps.Infrastructure.IntegrationTests", "Csps.Infrastructure.IntegrationTests.csproj")]
    public void EveryFileNamingATestingTypeIsLeftOutOfReleaseBuildsAndNoEntryIsStale(string projectFolder, string projectFile)
    {
        var folder = RepoRoot.PathOf(projectFolder);
        var group = ReleaseGroup(Path.Combine(folder, projectFile));

        var listed = group.Elements()
            .Select(static element => (element.Attribute("Remove")?.Value ?? string.Empty).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();
        var naming = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'))
            .Where(static path => !path.StartsWith("bin/", StringComparison.Ordinal) && !path.StartsWith("obj/", StringComparison.Ordinal))
            .Where(path => NamesTestingTypeInRelease(File.ReadAllText(Path.Combine(folder, path))))
            .Order(StringComparer.Ordinal)
            .ToList();

        listed.ShouldBe(naming, $"{projectFile}: the Release-only Compile Remove list must match the files that name a Testing-only type.");
        listed.ShouldAllBe(path => File.Exists(Path.Combine(folder, path)));
    }

    [Theory]
    [InlineData("tests/Csps.Server.IntegrationTests/Csps.Server.IntegrationTests.csproj")]
    [InlineData("tests/Csps.Infrastructure.IntegrationTests/Csps.Infrastructure.IntegrationTests.csproj")]
    public void TheReleaseGroupHoldsOnlyCompileRemoveEntries(string projectPath)
    {
        var group = ReleaseGroup(RepoRoot.PathOf(projectPath));

        group.Elements().ShouldNotBeEmpty();
        group.Elements().ShouldAllBe(static element => element.Name.LocalName == "Compile"
            && element.Attributes().Count() == 1 && element.Attribute("Remove") != null);
    }

    private static XElement ReleaseGroup(string projectPath)
    {
        var groups = XDocument.Load(projectPath).Descendants()
            .Where(static element => element.Name.LocalName == "ItemGroup"
                && string.Equals((string?)element.Attribute("Condition"), ReleaseCondition, StringComparison.Ordinal))
            .ToList();
        return groups.ShouldHaveSingleItem($"{projectPath} must have one ItemGroup with the condition {ReleaseCondition}.");
    }

    // Code inside an #if DEBUG branch never reaches a Release compile, so only the rest of the file counts.
    private static bool NamesTestingTypeInRelease(string source) =>
        TestingType.Value.IsMatch(DebugBranch().Replace(source, string.Empty));

    // The public and internal types declared in src files that sit wholly inside #if CSPS_TESTING.
    private static Regex BuildTestingTypePattern()
    {
        var names = Directory.EnumerateFiles(RepoRoot.PathOf("src"), "*.cs", SearchOption.AllDirectories)
            .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .Where(static source => source.TrimStart('\uFEFF').StartsWith("#if CSPS_TESTING", StringComparison.Ordinal))
            .SelectMany(static source => TypeDeclaration().Matches(source).Select(static match => match.Groups["name"].Value))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
        names.ShouldNotBeEmpty("the Testing-only files in src should declare types");
        return new Regex($@"\b({string.Join('|', names)})\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));
    }

    [GeneratedRegex(@"^#if DEBUG\b.*?^#(else|endif)\b", RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex DebugBranch();

    [GeneratedRegex(@"^\s*(public|internal)\s+((sealed|static|abstract|partial)\s+)*(class|record|interface|enum|struct)\s+(?<name>[A-Z][A-Za-z0-9]*)", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex TypeDeclaration();
}
