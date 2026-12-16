using Csps.Application.Ports;
using Csps.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.Server.IntegrationTests.Security;

/// <summary>16 D-40, T-16-10: the running API only ever holds the inactive import stamp scope.</summary>
public sealed class ImportStampScopeTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    [Fact]
    public async Task TheRunningApiHasOnlyTheInactiveScope()
    {
        await using var factory = CspsApiFactory.ForDatabase(database.ConnectionString);

        var scope = factory.Services.GetRequiredService<IImportStampScope>();

        scope.IsActive.ShouldBeFalse();
        scope.GetType().Name.ShouldBe("NoImportStampScope");
        factory.Services.GetServices<IImportStampScope>().Count().ShouldBe(1);
    }
}
