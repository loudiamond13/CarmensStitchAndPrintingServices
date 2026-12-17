using Csps.Application.Ports;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.Infrastructure.Persistence;

/// <summary>Registers the unit of work.</summary>
public static class UnitOfWorkRegistration
{
    /// <summary>
    /// Adds the scoped <see cref="IUnitOfWork"/>, which commits through the scoped database context. The host needs the persistence services (<c>CspsDbContext</c>) registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCspsUnitOfWork(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IUnitOfWork, CspsUnitOfWork>();
        return services;
    }
}
