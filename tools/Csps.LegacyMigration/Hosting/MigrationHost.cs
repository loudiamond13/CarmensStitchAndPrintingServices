using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Infrastructure;
using Csps.Infrastructure.Auditing;
using Csps.Infrastructure.Expenses;
using Csps.Infrastructure.Money;
using Csps.Infrastructure.Orders;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Csps.LegacyMigration.Hosting;

/// <summary>
/// The tool's service provider over the target database. A real run registers the import stamp scope, the actor and the request context before
/// the persistence services, so the inactive default never applies. A dry run leaves the stamp scope out, so it keeps the inactive default
/// and puts the read-only command guard on the target connection (16 D-53): any command that is not a LINQ read throws.
/// Logging has no providers: nothing the framework would log (SQL text, row values, exception text) reaches a console or a file.
/// </summary>
internal static class MigrationHost
{
    /// <summary>Builds the provider. Dispose it when the run ends.</summary>
    /// <param name="targetConnection">The target database the run writes to.</param>
    /// <param name="time">The clock.</param>
    /// <param name="runId">The id of this run.</param>
    /// <param name="dryRun">True for a dry run: the inactive stamp scope and a target connection that refuses every write.</param>
    /// <param name="addServices">Adds services only one verb needs; null for none.</param>
    /// <returns>The built provider.</returns>
    public static ServiceProvider Build(string targetConnection, TimeProvider time, string runId, bool dryRun, Action<IServiceCollection>? addServices = null)
    {
        ArgumentNullException.ThrowIfNull(time);

        var services = new ServiceCollection();
        services.AddLogging(static logging => logging.ClearProviders());
        services.AddSingleton(time);
        if (!dryRun)
        {
            services.AddSingleton<IImportStampScope, ActiveImportStampScope>();
        }

        services.AddSingleton<ICurrentActor, LegacyImportActor>();
        services.AddSingleton<IRequestContext>(new LegacyImportRequestContext(runId));
        services.AddCspsPersistence(targetConnection);
        if (dryRun)
        {
            services.ConfigureDbContext<CspsDbContext>(static options => options.AddInterceptors(new ReadOnlyCommandGuard()));
        }

        services.AddCspsOrders();
        services.AddCspsExpenses();
        services.AddCspsMoney();
        services.AddCspsAuditTrail();
        services.AddCspsUnitOfWork();
        services.AddScoped<IBusinessCalendar>(_ => new ToolCalendar(time));
        services.AddScoped<ImportOrderHandler>();
        services.AddScoped<ImportCompanyExpensesHandler>();
        addServices?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
}
