using System.Net;
using Csps.Application.Ports;
using Csps.Domain.Identity;

namespace Csps.LegacyMigration.Hosting;

/// <summary>The tool's request context: the Legacy holder as the user, with no session, address or browser, and the run id as the correlation id.</summary>
/// <param name="correlationId">The id of this run.</param>
internal sealed class LegacyImportRequestContext(string correlationId) : IRequestContext
{
    /// <inheritdoc />
    public Guid? UserId => LegacyHolder.Id;

    /// <inheritdoc />
    public Guid? SessionId => null;

    /// <inheritdoc />
    public IPAddress? RemoteIp => null;

    /// <inheritdoc />
    public string? UserAgent => null;

    /// <inheritdoc />
    public string CorrelationId { get; } = correlationId;
}
