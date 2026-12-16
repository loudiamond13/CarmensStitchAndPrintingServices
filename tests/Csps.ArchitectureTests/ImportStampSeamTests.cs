using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Server.Composition;
using Microsoft.Extensions.DependencyInjection;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Csps.ArchitectureTests;

/// <summary>
/// 16 D-40, T-16-12: under <c>src/</c> only <c>NoImportStampScope</c> may implement <c>IImportStampScope</c>, so no host code can
/// switch the import stamp seam on. The rule runs over the compiled types of all four layers, so no syntax can hide an implementer
/// (owner D-45, P2-03). The import tool brings its own active scope from outside <c>src/</c>; its own source rules guard that.
/// </summary>
public sealed class ImportStampSeamTests
{
    private const string AllowedType = "Csps.Infrastructure.Persistence.NoImportStampScope";

    [Fact]
    public void OnlyTheInactiveScopeImplementsThePortInAnyLayer()
    {
        IArchRule rule = Types().That().ImplementInterface(typeof(IImportStampScope))
            .Should().HaveFullName(AllowedType);

        rule.Check(LayerTests.Architecture);
    }

    [Fact]
    public void ThePortIsImplementedByExactlyOneType()
    {
        var implementers = LayerTests.Architecture.Types
            .Where(static type => type.ImplementedInterfaces.Any(static contract => contract.FullName == typeof(IImportStampScope).FullName))
            .Select(static type => type.FullName)
            .ToList();

        implementers.ShouldBe([AllowedType]);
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
}
