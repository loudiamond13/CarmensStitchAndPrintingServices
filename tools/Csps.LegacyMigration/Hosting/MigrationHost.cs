using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Infrastructure;
using Csps.Infrastructure.Expenses;
using Csps.Infrastructure.Money;
using Csps.Infrastructure.Orders;
using Csps.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Csps.LegacyMigration.Hosting;

/// <summary>
/// The tool's service provider over the target database. The import stamp scope, the actor and the request context are registered before
/// the persistence services, so the inactive default never applies in this process. Logging has no providers: nothing the framework would
/// log (SQL text, row values, exception text) reaches a console or a file.
/// </summary>
internal static class MigrationHost
{
    /// <summary>Builds the provider. Dispose it when the run ends.</summary>
    /// <param name="targetConnection">The target database the run writes to.</param>
    /// <param name="time">The clock.</param>
    /// <param name="runId">The id of this run.</param>
    /// <returns>The built provider.</returns>
    public static ServiceProvider Build(string targetConnection, TimeProvider time, string runId)
    {
        ArgumentNullException.ThrowIfNull(time);

        var services = new ServiceCollection();
        services.AddLogging(static logging => logging.ClearProviders());
        services.AddSingleton(time);
        services.AddSingleton<IImportStampScope, ActiveImportStampScope>();
        services.AddSingleton<ICurrentActor, LegacyImportActor>();
        services.AddSingleton<IRequestContext>(new LegacyImportRequestContext(runId));
        services.AddCspsPersistence(targetConnection);
        services.AddCspsOrders();
        services.AddCspsExpenses();
        services.AddCspsMoney();
        services.AddScoped<IUnitOfWork, CspsUnitOfWork>();
        services.AddScoped<IBusinessCalendar>(_ => new ToolCalendar(time));
        services.AddScoped<ImportOrderHandler>();
        services.AddScoped<ImportCompanyExpensesHandler>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
}
