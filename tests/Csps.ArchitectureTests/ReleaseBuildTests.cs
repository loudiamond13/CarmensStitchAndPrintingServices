using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Csps.Application.Orders;

namespace Csps.ArchitectureTests;

/// <summary>
/// 14 D-72 (R-24): the Testing-only types (TestingImageDelivery, TestingImageStorage, StoredTestImage, InMemoryEmailSink and
/// every other type declared inside an <c>#if CSPS_TESTING</c> branch in src) exist only in Debug builds. Each test file that
/// names one in code a Release build compiles (not in a comment, a string or an <c>#if DEBUG</c> branch) is left out of Release
/// builds through its project file, and only there. CI builds no Release tests (14 D-119), so this guard is the check.
/// 16 WR7-03: the Testing host cannot start in a Release build, and only its Debug-only registration adds the import handlers, so a
/// Server test class that starts that host (<c>CspsApiFactory</c>) and names an import handler is Debug only too. The convention is the
/// same two ways out: wrap the class in <c>#if DEBUG</c> when it names no Testing-only type (as <c>ImportOrderEndToEndTests</c> does), or
/// list it in the project's Release <c>Compile Remove</c> group.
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

    // Review WR-06: names in comments, strings and Debug-only branches never reach a Release compile.
    [Theory]
    [InlineData("var a = 1; // TestingImageDelivery", false)]
    [InlineData("/* TestingImageDelivery\n */ var a = 1;", false)]
    [InlineData("var a = \"TestingImageDelivery\";", false)]
    [InlineData("var a = @\"x \"\" TestingImageDelivery\";", false)]
    [InlineData("var a = \"\"\"\n  TestingImageDelivery \" \"\"\n  \"\"\";", false)]
    [InlineData("var a = $\"{{TestingImageDelivery}} {1}\";", false)]
    [InlineData("var a = 'T'; var b = '\\''; // TestingImageDelivery", false)]
    [InlineData("#if DEBUG\nvar a = new TestingImageDelivery();\n#endif", false)]
    [InlineData("#if CSPS_TESTING && NET10_0\nvar a = new TestingImageDelivery();\n#endif", false)]
    [InlineData("#if !DEBUG\nvar a = 1;\n#else\nvar a = new TestingImageDelivery();\n#endif", false)]
    [InlineData("var a = new TestingImageDelivery();", true)]
    [InlineData("var a = $\"{nameof(TestingImageDelivery)} text\";", true)]
    [InlineData("var a = $$\"\"\"{{{nameof(TestingImageDelivery)}}}\"\"\";", true)]
    [InlineData("var a = \"\"; var b = new TestingImageDelivery();", true)]
    [InlineData("#if DEBUG\nvar a = 1;\n#else\nvar a = new TestingImageDelivery();\n#endif", true)]
    [InlineData("#region The image's double\nvar a = new TestingImageDelivery();\n#endregion", true)]
    public void OnlyCodeThatCompilesInReleaseCounts(string source, bool names)
    {
        var pattern = TypePattern(["TestingImageDelivery"]);

        pattern.IsMatch(SplitByBuild(CodeOnly(source)).Release).ShouldBe(names, source);
    }

    [Fact]
    public void TheDeclarationReaderFindsEveryKindOfTypeAndSkipsPrivateOnes()
    {
        const string Source = """
            public readonly struct A { }
            internal sealed record B;
            public readonly record struct C(int X);
                public static partial class D { }
            public ref struct E { }
            internal enum F { One }
            public delegate void G(int x);
            public sealed class HAttribute : System.Attribute { }
            internal interface I<T> { }
            private sealed class Hidden { }
            // public sealed class Commented { }
            """;

        DeclaredTypes(CodeOnly(Source)).Order(StringComparer.Ordinal).ToList()
            .ShouldBe(["A", "B", "C", "D", "E", "F", "G", "HAttribute", "I"]);
        TypePattern(["HAttribute"]).IsMatch("[H] public void M() { }").ShouldBeTrue("an attribute is used without its suffix");
    }

    [Fact]
    public void DebugOnlyTypesComeFromEveryTestingBlockButNotFromNamesThatAlsoExistInRelease()
    {
        string[] sources =
        [
            "#if CSPS_TESTING\npublic sealed class WholeFile { }\n#endif",
            "public static class Registration\n{\n#if CSPS_TESTING\n    internal sealed class InsideABlock { }\n#else\n    internal sealed class Both { }\n#endif\n}",
            "#if CSPS_TESTING\npublic sealed class Both { }\n#endif",
        ];

        DebugOnlyTypeNames(sources).ShouldBe(["InsideABlock", "WholeFile"]);
    }

    [Fact]
    public void TheGuardFailsClearlyWhenItFindsNoDebugOnlyTypes()
    {
        var error = Should.Throw<InvalidOperationException>(() => DebugOnlyTypeNames(["public sealed class Plain { }"]));

        error.Message.ShouldContain("found no Debug-only types");
    }

    [Fact]
    public void TheImportHandlerNamesAreReadFromTheApplicationLayer()
    {
        ImportHandlerNames.Value.ShouldContain(nameof(ImportOrderHandler));
        ImportHandlerNames.Value.ShouldContain("ImportCompanyExpensesHandler");
    }

    [Theory]
    [InlineData("var f = CspsApiFactory.ForDatabase(x); var h = p.GetRequiredService<ImportOrderHandler>();", true)]
    [InlineData("var f = new CspsApiFactory(); var h = p.GetRequiredService<ImportCompanyExpensesHandler>();", true)]
    [InlineData("#if DEBUG\nvar f = new CspsApiFactory(); var h = p.GetRequiredService<ImportOrderHandler>();\n#endif", false)]
    [InlineData("var f = new CspsApiFactory();", false)]
    [InlineData("var h = p.GetRequiredService<ImportOrderHandler>();", false)]
    [InlineData("// new CspsApiFactory(); ImportOrderHandler", false)]
    [InlineData("var a = \"CspsApiFactory ImportOrderHandler\";", false)]
    public void ATestThatStartsTheTestingHostAndNamesAnImportHandlerInReleaseCodeIsFlagged(string source, bool flagged) =>
        UsesTheTestingHostAndAnImportHandlerInRelease(source).ShouldBe(flagged, source);

    // The positive control: the real end-to-end class does start the host and name the handler, and is Debug only through #if DEBUG.
    [Fact]
    public void TheImportEndToEndClassStartsTheTestingHostAndNamesTheHandlerButIsDebugOnly()
    {
        var source = File.ReadAllText(RepoRoot.PathOf("tests/Csps.Server.IntegrationTests/Orders/ImportOrderEndToEndTests.cs"));

        var everything = CodeOnly(source);
        TestingHost().IsMatch(everything).ShouldBeTrue();
        ImportHandlerPattern.Value.IsMatch(everything).ShouldBeTrue();
        UsesTheTestingHostAndAnImportHandlerInRelease(source).ShouldBeFalse();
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
            .Where(path => NamesTheTestingTypesInRelease(File.ReadAllText(Path.Combine(folder, path))))
            .Order(StringComparer.Ordinal)
            .ToList();

        listed.ShouldBe(naming, $"{projectFile}: the Release-only Compile Remove list must match the files that name a Testing-only type, or start the Testing host and name an import handler.");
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

    // Only code a Release build compiles counts: no comments, no string text, no Debug-only branch.
    private static bool NamesTestingTypeInRelease(string source) =>
        TestingType.Value.IsMatch(SplitByBuild(CodeOnly(source)).Release);

    private static bool NamesTheTestingTypesInRelease(string source) =>
        NamesTestingTypeInRelease(source) || UsesTheTestingHostAndAnImportHandlerInRelease(source);

    // The Testing host runs only in a Debug build, and only its Debug-only registration adds an import handler.
    internal static bool UsesTheTestingHostAndAnImportHandlerInRelease(string source)
    {
        var release = SplitByBuild(CodeOnly(source)).Release;
        return TestingHost().IsMatch(release) && ImportHandlerPattern.Value.IsMatch(release);
    }

    // The import handlers are the public Import...Handler types of the Application layer, so a new one is covered without an edit here.
    private static readonly Lazy<IReadOnlyList<string>> ImportHandlerNames = new(static () =>
        [.. typeof(Csps.Application.AssemblyMarker).Assembly.GetExportedTypes()
            .Select(static type => type.Name)
            .Where(static name => name.StartsWith("Import", StringComparison.Ordinal) && name.EndsWith("Handler", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)]);

    private static readonly Lazy<Regex> ImportHandlerPattern = new(static () => TypePattern(ImportHandlerNames.Value));

    private static Regex BuildTestingTypePattern() =>
        TypePattern(DebugOnlyTypeNames(
            Directory.EnumerateFiles(RepoRoot.PathOf("src"), "*.cs", SearchOption.AllDirectories)
                .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .Select(File.ReadAllText)));

    // Public and internal types declared in a Debug-only branch of any source, minus names a Release build also declares.
    internal static IReadOnlyList<string> DebugOnlyTypeNames(IEnumerable<string> sources)
    {
        var debugOnly = new HashSet<string>(StringComparer.Ordinal);
        var release = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            var (releaseCode, debugCode) = SplitByBuild(CodeOnly(source));
            debugOnly.UnionWith(DeclaredTypes(debugCode));
            release.UnionWith(DeclaredTypes(releaseCode));
        }

        debugOnly.ExceptWith(release);
        if (debugOnly.Count == 0)
        {
            throw new InvalidOperationException(
                "ReleaseBuildTests found no Debug-only types under src, so it would pass for any test file. Check the #if CSPS_TESTING files and this reader.");
        }

        return [.. debugOnly.Order(StringComparer.Ordinal)];
    }

    // Matches each name as a whole word; an attribute also matches its short form ([TestingOnly]).
    internal static Regex TypePattern(IReadOnlyCollection<string> names)
    {
        var forms = names.SelectMany(static name => name.EndsWith("Attribute", StringComparison.Ordinal) && name.Length > "Attribute".Length
            ? new[] { name, name[..^"Attribute".Length] }
            : [name]);
        return new Regex($@"\b({string.Join('|', forms.Select(Regex.Escape))})\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));
    }

    internal static IEnumerable<string> DeclaredTypes(string code) =>
        TypeDeclaration().Matches(code)
            .Where(static match => AccessModifier().IsMatch(match.Groups["modifiers"].Value))
            .Select(static match => match.Groups["name"].Value);

    // Splits code by build: a line inside a branch that needs DEBUG or CSPS_TESTING compiles only in Debug.
    internal static (string Release, string DebugOnly) SplitByBuild(string code)
    {
        var release = new StringBuilder();
        var debugOnly = new StringBuilder();
        var branches = new Stack<Branch>();
        foreach (var line in code.Split('\n'))
        {
            var text = line.Trim();
            if (IsDirective(text, "#if"))
            {
                var kind = KindOf(text[3..]);
                branches.Push(new Branch(kind, kind == 1));
            }
            else if (IsDirective(text, "#elif") && branches.Count > 0)
            {
                var top = branches.Pop();
                branches.Push(top with { DebugOnly = top.Kind == -1 || KindOf(text[5..]) == 1 });
            }
            else if (IsDirective(text, "#else") && branches.Count > 0)
            {
                var top = branches.Pop();
                branches.Push(top with { DebugOnly = top.Kind == -1 });
            }
            else if (IsDirective(text, "#endif") && branches.Count > 0)
            {
                branches.Pop();
            }
            else
            {
                (branches.Any(static branch => branch.DebugOnly) ? debugOnly : release).Append(line).Append('\n');
            }
        }

        return (release.ToString(), debugOnly.ToString());
    }

    // 1 when the condition needs a Debug-only symbol, -1 when it needs one to be missing, 0 otherwise.
    private static int KindOf(string condition)
    {
        var operands = condition.Split("&&").Select(static part => part.Trim().Trim('(', ')', ' ')).ToList();
        if (operands.Any(static operand => operand is "DEBUG" or "CSPS_TESTING"))
        {
            return 1;
        }

        return operands is [var single] && single.Replace(" ", string.Empty, StringComparison.Ordinal) is "!DEBUG" or "!CSPS_TESTING" ? -1 : 0;
    }

    private static bool IsDirective(string text, string directive) =>
        text.StartsWith(directive, StringComparison.Ordinal) && (text.Length == directive.Length || !char.IsLetterOrDigit(text[directive.Length]));

    // Blanks comments and the text of string and character literals, keeping line breaks and interpolation holes.
    internal static string CodeOnly(string source)
    {
        var output = new StringBuilder(source.Length);
        var index = 0;
        CopyCode(source, ref index, output, inHole: false);
        return output.ToString();
    }

    private static void CopyCode(string source, ref int index, StringBuilder output, bool inHole)
    {
        var depth = 0;
        while (index < source.Length)
        {
            var current = source[index];
            var next = index + 1 < source.Length ? source[index + 1] : '\0';
            if (current == '/' && next == '/')
            {
                while (index < source.Length && source[index] != '\n')
                {
                    index++;
                }
            }
            else if (current == '/' && next == '*')
            {
                var end = source.IndexOf("*/", index + 2, StringComparison.Ordinal);
                end = end < 0 ? source.Length : end + 2;
                KeepLineBreaks(source, index, end, output);
                index = end;
            }
            else if (current == '\'')
            {
                SkipCharacter(source, ref index);
                output.Append(' ');
            }
            else if (StringStart(source, index) is { } start)
            {
                index += start.PrefixLength;
                CopyString(source, ref index, output, start);
                output.Append(' ');
            }
            else
            {
                if (inHole && current == '{')
                {
                    depth++;
                }
                else if (inHole && current == '}')
                {
                    if (depth == 0)
                    {
                        return;
                    }

                    depth--;
                }

                output.Append(current);
                index++;
            }
        }
    }

    // The prefix ($, @, $$) and the opening quotes of a string literal starting at index, or null.
    private static Opening? StringStart(string source, int index)
    {
        var position = index;
        var dollars = 0;
        var verbatim = false;
        while (position < source.Length && source[position] is '$' or '@')
        {
            dollars += source[position] == '$' ? 1 : 0;
            verbatim |= source[position] == '@';
            position++;
        }

        if (position >= source.Length || source[position] != '"')
        {
            return null;
        }

        var quotes = 0;
        while (position + quotes < source.Length && source[position + quotes] == '"')
        {
            quotes++;
        }

        // Two quotes in a row is an empty string; three or more open a raw string.
        var raw = quotes >= 3;
        return new Opening(position - index + (raw ? quotes : 1), dollars, verbatim, raw ? quotes : 0);
    }

    private static void CopyString(string source, ref int index, StringBuilder output, Opening start)
    {
        while (index < source.Length)
        {
            var current = source[index];
            if (start.RawQuotes > 0 && source.AsSpan(index).StartsWith(new string('"', start.RawQuotes), StringComparison.Ordinal))
            {
                index += start.RawQuotes;
                return;
            }

            if (start.RawQuotes == 0 && current == '"')
            {
                if (start.Verbatim && index + 1 < source.Length && source[index + 1] == '"')
                {
                    index += 2;
                    continue;
                }

                index++;
                return;
            }

            if (start.RawQuotes == 0 && !start.Verbatim && current == '\\')
            {
                index += 2;
                continue;
            }

            if (start.RawQuotes == 0 && !start.Verbatim && current == '\n')
            {
                return;
            }

            if (start.Dollars > 0 && current == '{')
            {
                var run = 0;
                while (index + run < source.Length && source[index + run] == '{')
                {
                    run++;
                }

                var opens = start.RawQuotes > 0 ? start.Dollars : 1;
                if (start.RawQuotes == 0 && run >= 2)
                {
                    // {{ is a literal brace in a plain interpolated string.
                    index += 2;
                    continue;
                }

                if (run >= opens)
                {
                    index += run;
                    output.Append(' ');
                    CopyCode(source, ref index, output, inHole: true);
                    output.Append(' ');
                    for (var closed = 0; closed < opens && index < source.Length && source[index] == '}'; closed++)
                    {
                        index++;
                    }

                    continue;
                }

                index += run;
                continue;
            }

            if (current == '\n')
            {
                output.Append('\n');
            }

            index++;
        }
    }

    private static void SkipCharacter(string source, ref int index)
    {
        index++;
        while (index < source.Length && source[index] != '\n')
        {
            if (source[index] == '\\')
            {
                index += 2;
                continue;
            }

            if (source[index] == '\'')
            {
                index++;
                return;
            }

            index++;
        }
    }

    private static void KeepLineBreaks(string source, int start, int end, StringBuilder output)
    {
        for (var position = start; position < end; position++)
        {
            if (source[position] == '\n')
            {
                output.Append('\n');
            }
        }
    }

    private sealed record Branch(int Kind, bool DebugOnly);

    private sealed record Opening(int PrefixLength, int Dollars, bool Verbatim, int RawQuotes);

    [GeneratedRegex(@"\b(public|internal)\b", RegexOptions.CultureInvariant)]
    private static partial Regex AccessModifier();

    [GeneratedRegex(@"\bCspsApiFactory\b", RegexOptions.CultureInvariant)]
    private static partial Regex TestingHost();

    [GeneratedRegex(
        @"^[ \t]*(?<modifiers>(?:(?:public|internal|protected|private|file|sealed|static|abstract|partial|readonly|ref|unsafe|new|required)\s+)*)(?:record\s+struct|record\s+class|record|class|interface|enum|struct|delegate\s+[^\s(]+)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex TypeDeclaration();
}
