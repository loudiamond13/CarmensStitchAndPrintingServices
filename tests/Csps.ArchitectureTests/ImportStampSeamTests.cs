using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Fluent.Exceptions;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Server.Composition;
using Microsoft.Extensions.DependencyInjection;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Csps.ArchitectureTests;

/// <summary>
/// 16 D-40, T-16-12, T-16-68: only <c>NoImportStampScope</c> under <c>src/</c> and the import tool's own folder may implement
/// <c>IImportStampScope</c>, so no host code can switch the import stamp seam on. One rule runs over the compiled types of all four layers,
/// so no syntax can hide an implementer (owner D-45, P2-03). A source scan over <c>src/</c> and <c>tools/</c> is the second check: it finds a
/// type that lists the interface among its bases by shape, whatever it is called, so a fit-check or shared tool cannot carry one. The marker
/// <c>IImportStamped</c> is pinned to the eight approved types. Each seam rule also has fixture types that break it, and the fixture facts
/// expect the rule to fail on them, so a rule that goes blind fails a test (IN5-03).
/// </summary>
public sealed partial class ImportStampSeamTests
{
    private const string AllowedType = "Csps.Infrastructure.Persistence.NoImportStampScope";
    private const string AllowedSourceFile = "src/Csps.Infrastructure/Persistence/NoImportStampScope.cs";
    private const string AllowedToolFolder = "tools/Csps.LegacyMigration/";
    private const string ToolScopeFile = "tools/Csps.LegacyMigration/Hosting/ActiveImportStampScope.cs";

    private static readonly string[] ApprovedMarkedTypes =
    [
        "Csps.Domain.Expenses.CompanyExpense",
        "Csps.Domain.Money.MoneyTransfer",
        "Csps.Domain.Orders.Order",
        "Csps.Domain.Orders.OrderDiscount",
        "Csps.Domain.Orders.OrderExpense",
        "Csps.Domain.Orders.OrderItem",
        "Csps.Domain.Orders.OrderPayment",
        "Csps.Domain.Orders.OrderRefund",
    ];

    // The real layers plus this test assembly, which holds the fixture types.
    private static readonly Lazy<Architecture> FixtureArchitecture = new(static () => new ArchLoader()
        .LoadAssemblies(
            typeof(Csps.Domain.AssemblyMarker).Assembly,
            typeof(Csps.Application.AssemblyMarker).Assembly,
            typeof(ImportStampSeamTests).Assembly)
        .Build());

    [Fact]
    public void OnlyTheInactiveScopeImplementsThePortInAnyLayer() => OnlyTheInactiveScopeImplementsThePort(Types().That().HaveFullNameMatching(".*").As("every type")).Check(LayerTests.Architecture);

    // A type set with no implementer at all passes; ThePortIsImplementedByExactlyOneType proves the real layers do have one.
    internal static IArchRule OnlyTheInactiveScopeImplementsThePort(IObjectProvider<IType> types) =>
        Types().That().Are(types).And().ImplementInterface(typeof(IImportStampScope)).Should().HaveFullName(AllowedType)
            .WithoutRequiringPositiveResults();

    [Fact]
    public void ThePortIsImplementedByExactlyOneType()
    {
        var implementers = LayerTests.Architecture.Types
            .Where(static type => type.ImplementedInterfaces.Any(static contract => contract.FullName == typeof(IImportStampScope).FullName))
            .Select(static type => type.FullName)
            .ToList();

        implementers.ShouldBe([AllowedType]);
    }

    // 16 WR3-03 (owner D-48): a ninth marked type needs a deliberate edit here and a seam test, not just a new class.
    [Fact]
    public void TheImportMarkerIsCarriedByExactlyTheEightApprovedTypes()
    {
        var marked = LayerTests.Architecture.Types
            .Where(static type => type is Class && type.ImplementedInterfaces.Any(static contract => contract.FullName == typeof(IImportStamped).FullName))
            .Select(static type => type.FullName)
            .Order(StringComparer.Ordinal)
            .ToList();

        marked.ShouldBe(ApprovedMarkedTypes);
    }

    // 16 P2-04 (owner D-45): the production registration holds neither import handler. The Debug-only Testing registration adds one for its own controller.
    [Fact]
    public void TheApplicationRegistrationHoldsNeitherImportHandler()
    {
        var services = new ServiceCollection();

        services.AddCspsApplication();

        services.Select(static descriptor => descriptor.ServiceType).ShouldNotContain(typeof(ImportOrderHandler));
        services.Select(static descriptor => descriptor.ServiceType).ShouldNotContain(typeof(ImportCompanyExpensesHandler));
        services.Select(static descriptor => descriptor.ServiceType).ShouldContain(typeof(CreateOrderHandler), "the check can see a registered order handler");
    }

    // 16 WR5-05 (owner D-48): the source scan, by shape and not by name, over every .cs file of src and tools.
    [Fact]
    public void OnlyTheInactiveScopeAndTheImportToolsOwnScopeImplementThePortInSource()
    {
        var found = ScopeImplementerFiles();

        found.ShouldContain(AllowedSourceFile, "the scan can see the inactive scope");
        found.ShouldContain(ToolScopeFile, "the scan reads tools as well as src");
        found.Where(static path => !IsAllowedScopeFile(path)).ShouldBeEmpty("only the inactive scope and the import tool's own folder may implement IImportStampScope.");
    }

    [Theory]
    [InlineData("public sealed class Sneaky(bool on = true) : IImportStampScope { public bool IsActive => on; }", "Sneaky")]
    [InlineData("internal record Wide : IImportStampScope { public bool IsActive => true; }", "Wide")]
    [InlineData("public readonly record struct Tiny(int X) : IImportStampScope { public bool IsActive => true; }", "Tiny")]
    [InlineData("internal struct Plain : IImportStampScope { public bool IsActive => true; }", "Plain")]
    [InlineData("public sealed class Many : Base, IDisposable, IImportStampScope { }", "Many")]
    [InlineData("public sealed class Split\n    : Base,\n      IImportStampScope\n{\n}", "Split")]
    [InlineData("public sealed class Generic<T> : IImportStampScope where T : class { }", "Generic")]
    [InlineData("public sealed class Qualified : Csps.Application.Ports.IImportStampScope { }", "Qualified")]
    [InlineData("public sealed class Called(Func<int> make = null) : IImportStampScope { }", "Called")]
    public void TheScanFindsAnImplementerWhateverItIsCalledOrHowItIsDeclared(string source, string name) =>
        ScopeImplementers(source).ShouldBe([name]);

    [Theory]
    [InlineData("// public sealed class Commented : IImportStampScope { }")]
    [InlineData("/* public sealed class Block : IImportStampScope { } */")]
    [InlineData("var text = \"public sealed class InText : IImportStampScope { }\";")]
    [InlineData("public sealed class Other : IDisposable { }")]
    [InlineData("public sealed class Takes(IImportStampScope scope) : IDisposable { }")]
    [InlineData("public interface IImportStampScope { bool IsActive { get; } }")]
    [InlineData("public sealed class Uses { private readonly IImportStampScope _scope; }")]
    public void TheScanIgnoresCommentsStringsAndTypesThatOnlyUseThePort(string source) =>
        ScopeImplementers(source).ShouldBeEmpty(source);

    [Theory]
    [InlineData("src/Csps.Infrastructure/Persistence/NoImportStampScope.cs", true)]
    [InlineData("tools/Csps.LegacyMigration/Hosting/ActiveImportStampScope.cs", true)]
    [InlineData("tools/Csps.LegacyMigration/Other/Anything.cs", true)]
    [InlineData("tools/Csps.LegacyFitCheck/Look.cs", false)]
    [InlineData("tools/Csps.Legacy.Shared/Shared.cs", false)]
    [InlineData("tools/Csps.LegacyMigrationExtra/Sneaky.cs", false)]
    [InlineData("src/Csps.Server/Composition/Host.cs", false)]
    [InlineData("src/Csps.Infrastructure/Persistence/Other.cs", false)]
    public void OnlyTheInactiveScopeFileAndTheImportToolsFolderAreAllowed(string path, bool allowed) =>
        IsAllowedScopeFile(path).ShouldBe(allowed, path);

    // 16 IN5-03 (owner D-48): each rule fails on the fixture that breaks it and passes on one that does not.
    [Theory]
    [InlineData(nameof(SeamFixtures.AlwaysOnScope), true, true, false, false, false)]
    [InlineData(nameof(SeamFixtures.TakesTheOrderImportHandlerAndSnapshot), false, false, true, true, false)]
    [InlineData(nameof(SeamFixtures.TakesTheExpenseImportHandler), false, false, false, false, true)]
    [InlineData(nameof(SeamFixtures.RegistersTheOrderImportHandler), false, false, false, true, false)]
    [InlineData(nameof(SeamFixtures.NamesNoImportType), false, false, false, false, false)]
    public void EachSeamRuleFailsOnTheFixtureThatBreaksItAndOnNoOther(
        string fixture,
        bool scopeRuleFails,
        bool serverScopeRuleFails,
        bool snapshotRuleFails,
        bool orderHandlerRuleFails,
        bool expenseHandlerRuleFails)
    {
        var one = Types().That().HaveFullName($"Csps.ArchitectureTests.SeamFixtures.{fixture}").As(fixture);
        var architecture = FixtureArchitecture.Value;

        Fails(OnlyTheInactiveScopeImplementsThePort(one), architecture).ShouldBe(scopeRuleFails, "only the inactive scope rule");
        Fails(LayerTests.NeverImplementsTheImportStampScope(one), architecture).ShouldBe(serverScopeRuleFails, "server never implements the scope");
        Fails(LayerTests.NeverNamesTheImportSnapshot(one), architecture).ShouldBe(snapshotRuleFails, "server never names the snapshot");
        Fails(LayerTests.NeverNamesTheOrderImportHandler(one), architecture).ShouldBe(orderHandlerRuleFails, "server never names the order handler");
        Fails(LayerTests.NeverNamesTheExpenseImportHandler(one), architecture).ShouldBe(expenseHandlerRuleFails, "server never names the expense handler");
    }

    [Fact]
    public void TheFixtureTypesAreFoundSoTheFixtureFactsSeeThem()
    {
        var found = Types().That().HaveFullNameMatching(@"^Csps\.ArchitectureTests\.SeamFixtures\.").GetObjects(FixtureArchitecture.Value)
            .Select(static type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToList();

        found.ShouldBe(["AlwaysOnScope", "NamesNoImportType", "RegistersTheOrderImportHandler", "TakesTheExpenseImportHandler", "TakesTheOrderImportHandlerAndSnapshot"]);
    }

    private static bool Fails(IArchRule rule, Architecture architecture)
    {
        try
        {
            rule.Check(architecture);
            return false;
        }
        catch (FailedArchRuleException)
        {
            return true;
        }
    }

    internal static bool IsAllowedScopeFile(string relativePath) =>
        string.Equals(relativePath, AllowedSourceFile, StringComparison.Ordinal)
        || relativePath.StartsWith(AllowedToolFolder, StringComparison.Ordinal);

    // Repo-relative paths (forward slashes) of the .cs files under src and tools that declare a type listing the port among its bases.
    private static List<string> ScopeImplementerFiles()
    {
        var root = RepoRoot.Find();
        var found = new List<string>();
        foreach (var folder in new[] { "src", "tools" })
        {
            foreach (var path in Directory.EnumerateFiles(RepoRoot.PathOf(folder), "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal))
                {
                    continue;
                }

                if (ScopeImplementers(File.ReadAllText(path)).Count > 0)
                {
                    found.Add(relative);
                }
            }
        }

        return [.. found.Order(StringComparer.Ordinal)];
    }

    // Names of the types the source declares with IImportStampScope in their base list. Comments and string text are blanked first.
    internal static List<string> ScopeImplementers(string source) =>
        [.. TypeWithBases().Matches(ReleaseBuildTests.CodeOnly(source))
            .Where(static match => PortName().IsMatch(match.Groups["bases"].Value))
            .Select(static match => match.Groups["name"].Value)];

    [GeneratedRegex(
        @"\b(?:record\s+struct|record\s+class|record|class|struct)\s+(?<name>[A-Za-z_]\w*)\s*(?:<[^>{;]*>)?\s*(?:\((?:[^()]|\((?:[^()]|\([^()]*\))*\))*\))?\s*:\s*(?<bases>[^{;]*)",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 5000)]
    private static partial Regex TypeWithBases();

    [GeneratedRegex(@"\bIImportStampScope\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex PortName();
}
