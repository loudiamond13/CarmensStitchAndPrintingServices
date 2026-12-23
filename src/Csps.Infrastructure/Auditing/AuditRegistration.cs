using Csps.Application.Ports;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.Infrastructure.Auditing;

/// <summary>Registers the audit trail writer.</summary>
public static class AuditRegistration
{
    /// <summary>
    /// Adds the scoped <see cref="IAuditTrail"/>. The host must also register <see cref="IRequestContext"/>, the persistence services and a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCspsAuditTrail(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IAuditTrail, AuditTrail>();
        return services;
    }
}
