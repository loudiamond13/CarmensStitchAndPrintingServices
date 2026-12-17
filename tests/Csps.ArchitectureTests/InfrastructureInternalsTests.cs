using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Csps.Application.Ports;
using Csps.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.ArchitectureTests;

/// <summary>
/// Pins the exact list of assemblies that may see Infrastructure's internal types (16 review WR4-01, T-16-62). Each entry opens every
/// internal store, interceptor and reader, so a new one needs a deliberate change here and the owner's look.
/// </summary>
public sealed class InfrastructureInternalsTests
{
    private const string ProjectPath = "src/Csps.Infrastructure/Csps.Infrastructure.csproj";

    // Each grant and why it exists.
    private static readonly string[] AllowedGrants =
    [
        // Infrastructure integration tests drive the internal stores.
        "Csps.Infrastructure.IntegrationTests",

        // The email preview tool composes the internal renderer and transport the site uses (14 D-30).
        "Csps.EmailPreview",

        // The fit check registers the internal unit of work for its trial import (07.1 D-07) and builds the internal staff money reader.
        "Csps.LegacyFitCheck",
    ];

    [Fact]
    public void TheProjectFileGrantsExactlyTheAllowedAssemblies()
    {
        var listed = XDocument.Load(RepoRoot.PathOf(ProjectPath)).Descendants()
            .Where(static element => element.Name.LocalName == "InternalsVisibleTo")
            .Select(static element => (string?)element.Attribute("Include") ?? string.Empty)
            .Order(StringComparer.Ordinal)
            .ToList();

        listed.ShouldBe([.. AllowedGrants.Order(StringComparer.Ordinal)]);
    }

    [Fact]
    public void TheCompiledAssemblyGrantsExactlyTheAllowedAssemblies()
    {
        var granted = typeof(Csps.Infrastructure.AssemblyMarker).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(static attribute => attribute.AssemblyName)
            .Order(StringComparer.Ordinal)
            .ToList();

        granted.ShouldBe([.. AllowedGrants.Order(StringComparer.Ordinal)]);
    }

    [Fact]
    public void TheUnitOfWorkStepRegistersAScopedUnitOfWorkWhoseTypeIsNotPublic()
    {
        var services = new ServiceCollection();

        services.AddCspsUnitOfWork().ShouldBeSameAs(services);

        var descriptor = services.ShouldHaveSingleItem();
        descriptor.ServiceType.ShouldBe(typeof(IUnitOfWork));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
        descriptor.ImplementationType.ShouldNotBeNull().IsPublic.ShouldBeFalse();
    }
}
