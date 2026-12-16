using System.Reflection;
using System.Xml.Linq;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Common;
using Csps.Domain.Orders;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using ArchAssembly = System.Reflection.Assembly;

namespace Csps.ArchitectureTests;

/// <summary>Onion layer rules (FND-03, PRD section 3.2): Domain &lt;- Application &lt;- Infrastructure &lt;- Server.</summary>
public sealed class LayerTests
{
    private static readonly ArchAssembly DomainAssembly = typeof(Csps.Domain.AssemblyMarker).Assembly;
    private static readonly ArchAssembly ApplicationAssembly = typeof(Csps.Application.AssemblyMarker).Assembly;
    private static readonly ArchAssembly InfrastructureAssembly = typeof(Csps.Infrastructure.AssemblyMarker).Assembly;
    private static readonly ArchAssembly ServerAssembly = typeof(Program).Assembly;

    internal static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(DomainAssembly, ApplicationAssembly, InfrastructureAssembly, ServerAssembly)
        .Build();

    private static readonly IObjectProvider<IType> DomainLayer =
        Types().That().ResideInAssembly(DomainAssembly).As("Domain");

    private static readonly IObjectProvider<IType> ApplicationLayer =
        Types().That().ResideInAssembly(ApplicationAssembly).As("Application");

    private static readonly IObjectProvider<IType> InfrastructureLayer =
        Types().That().ResideInAssembly(InfrastructureAssembly).As("Infrastructure");

    private static readonly IObjectProvider<IType> ServerLayer =
        Types().That().ResideInAssembly(ServerAssembly).As("Server");

    // 16 P2-03, P2-04 (owner D-45): production Server code never takes the import snapshot or either import handler, so no route or service can
    // start an import. The only Server code that may is Debug-only: the Testing orders controller and the Testing host registration that wires it.
    private const string TestingOrdersController = @"^Csps\.Server\.Controllers\.TestingOrdersController(\+.*)?$";
    private const string TestingHostRegistration = @"^Csps\.Server\.Testing\.TestingHostRegistration(\+.*)?$";
    private const string TestingOrdersControllerItself = @"^Csps\.Server\.Controllers\.TestingOrdersController$";
    private const string TestingHostRegistrationItself = @"^Csps\.Server\.Testing\.TestingHostRegistration$";

    [Fact]
    public void DomainDoesNotDependOnOuterLayers()
    {
        IArchRule rule = Types().That().Are(DomainLayer).Should()
            .NotDependOnAny(Types().That().Are(ApplicationLayer).Or().Are(InfrastructureLayer).Or().Are(ServerLayer));

        rule.Check(Architecture);
    }

    [Fact]
    public void ApplicationDoesNotDependOnInfrastructureOrServer()
    {
        IArchRule rule = Types().That().Are(ApplicationLayer).Should()
            .NotDependOnAny(Types().That().Are(InfrastructureLayer).Or().Are(ServerLayer));

        rule.Check(Architecture);
    }

    [Fact]
    public void InfrastructureDoesNotDependOnServer()
    {
        IArchRule rule = Types().That().Are(InfrastructureLayer).Should().NotDependOnAny(ServerLayer);

        rule.Check(Architecture);
    }

    [Fact]
    public void ServerNeverNamesTheImportAttribution()
    {
        IArchRule rule = Types().That().Are(ServerLayer).Should().NotDependOnAny(typeof(ImportedAttribution));

        rule.Check(Architecture);
    }

    // Each Server import rule is a builder over the types it judges, so the fixture facts in ImportStampSeamTests run the same rule over types that break it.
    // The snapshot rule exempts only the Testing orders controller; the order handler rule exempts that controller and the Testing registration that wires
    // it; the expense handler rule exempts nothing.
    internal static IArchRule NeverNamesTheImportSnapshot(IObjectProvider<IType> server) =>
        Types().That().Are(server)
            .And().DoNotHaveFullNameMatching(TestingOrdersController)
            .Should().NotDependOnAny(typeof(OrderImportSnapshot));

    internal static IArchRule NeverNamesTheOrderImportHandler(IObjectProvider<IType> server) =>
        Types().That().Are(server)
            .And().DoNotHaveFullNameMatching(TestingOrdersController)
            .And().DoNotHaveFullNameMatching(TestingHostRegistration)
            .Should().NotDependOnAny(typeof(ImportOrderHandler));

    internal static IArchRule NeverNamesTheExpenseImportHandler(IObjectProvider<IType> server) =>
        Types().That().Are(server).Should().NotDependOnAny(typeof(ImportCompanyExpensesHandler));

    internal static IArchRule NeverImplementsTheImportStampScope(IObjectProvider<IType> server) =>
        Classes().That().Are(server).Should().NotImplementInterface(typeof(IImportStampScope));

    [Fact]
    public void ServerNeverNamesTheImportSnapshot() => NeverNamesTheImportSnapshot(ServerLayer).Check(Architecture);

    [Fact]
    public void ServerNeverNamesTheOrderImportHandler() => NeverNamesTheOrderImportHandler(ServerLayer).Check(Architecture);

    [Fact]
    public void ServerNeverNamesTheExpenseImportHandler() => NeverNamesTheExpenseImportHandler(ServerLayer).Check(Architecture);

#if DEBUG
    // The named Debug exceptions really do name the types they are exempt for, so the rules above can see constructor injection and a generic
    // registration. Neither names the expense handler, which has no exemption.
    [Fact]
    public void TheDebugOnlyTestingTypesDoNameTheImportTypes()
    {
        IArchRule controller = Types().That().HaveFullNameMatching(TestingOrdersControllerItself)
            .Should().DependOnAny(typeof(OrderImportSnapshot)).AndShould().DependOnAny(typeof(ImportOrderHandler));
        IArchRule registration = Types().That().HaveFullNameMatching(TestingHostRegistrationItself)
            .Should().DependOnAny(typeof(ImportOrderHandler));

        controller.Check(Architecture);
        registration.Check(Architecture);
    }
#endif

    [Fact]
    public void ServerNeverImplementsTheImportStampScope() => NeverImplementsTheImportStampScope(ServerLayer).Check(Architecture);

    [Fact]
    public void DomainReferencesOnlyTheBaseClassLibrary()
    {
        var offenders = ReferencedAssemblyNames(DomainAssembly)
            .Where(name => !name.StartsWith("System.", StringComparison.Ordinal)
                && !string.Equals(name, "System", StringComparison.Ordinal)
                && !string.Equals(name, "netstandard", StringComparison.Ordinal)
                && !string.Equals(name, "mscorlib", StringComparison.Ordinal))
            .ToList();

        offenders.ShouldBeEmpty("Csps.Domain may reference only the base class library.");
    }

    [Fact]
    public void ApplicationReferencesNoEfCoreAspNetCoreOrInfrastructure()
    {
        var offenders = ReferencedAssemblyNames(ApplicationAssembly)
            .Where(name => name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                || string.Equals(name, "Csps.Infrastructure", StringComparison.Ordinal)
                || string.Equals(name, "Csps.Server", StringComparison.Ordinal))
            .ToList();

        offenders.ShouldBeEmpty("Csps.Application must not reference EF Core, ASP.NET Core, Infrastructure or Server.");
    }

    [Fact]
    public void InfrastructureDoesNotReferenceServer()
    {
        ReferencedAssemblyNames(InfrastructureAssembly).ShouldNotContain("Csps.Server");
    }

    [Fact]
    public void OnlyInfrastructureReferencesTheCloudinaryLibrary()
    {
        const string Cloudinary = "CloudinaryDotNet";

        // The positive check proves this test can see the reference, so the absent ones mean something.
        ReferencedAssemblyNames(InfrastructureAssembly).ShouldContain(Cloudinary);
        ReferencedAssemblyNames(DomainAssembly).ShouldNotContain(Cloudinary);
        ReferencedAssemblyNames(ApplicationAssembly).ShouldNotContain(Cloudinary);
        ReferencedAssemblyNames(ServerAssembly).ShouldNotContain(Cloudinary);

        foreach (var project in new[] { "src/Csps.Domain/Csps.Domain.csproj", "src/Csps.Application/Csps.Application.csproj", "src/Csps.Server/Csps.Server.csproj" })
        {
            PackageReferences(XDocument.Load(RepoRoot.PathOf(project))).ShouldNotContain(Cloudinary, project);
        }
    }

    [Fact]
    public void DomainProjectHasNoPackageReferences()
    {
        var project = XDocument.Load(RepoRoot.PathOf("src/Csps.Domain/Csps.Domain.csproj"));

        // GlobalPackageReference analyzers (Directory.Packages.props) are build-time only and are exempt.
        PackageReferences(project).ShouldBeEmpty("Csps.Domain must be BCL-only (PRD section 3.2).");
    }

    [Fact]
    public void ApplicationProjectReferencesOnlyAllowedPackages()
    {
        var project = XDocument.Load(RepoRoot.PathOf("src/Csps.Application/Csps.Application.csproj"));

        // GlobalPackageReference analyzers (Directory.Packages.props) are build-time only and are exempt.
        var offenders = PackageReferences(project)
            .Where(id => !IsAllowedApplicationPackage(id))
            .ToList();

        offenders.ShouldBeEmpty("Csps.Application may reference only Microsoft.Extensions.*.Abstractions and FluentValidation.");
    }

    private static bool IsAllowedApplicationPackage(string id) =>
        string.Equals(id, "FluentValidation", StringComparison.OrdinalIgnoreCase)
        || (id.StartsWith("Microsoft.Extensions.", StringComparison.OrdinalIgnoreCase)
            && id.EndsWith(".Abstractions", StringComparison.OrdinalIgnoreCase));

    private static List<string> PackageReferences(XDocument project) =>
        project.Descendants()
            .Where(element => string.Equals(element.Name.LocalName, "PackageReference", StringComparison.Ordinal))
            .Select(element => (string?)element.Attribute("Include") ?? (string?)element.Attribute("Update") ?? string.Empty)
            .ToList();

    private static List<string> ReferencedAssemblyNames(ArchAssembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(static (AssemblyName name) => name.Name ?? string.Empty)
            .ToList();
}
