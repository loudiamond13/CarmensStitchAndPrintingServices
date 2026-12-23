using Csps.Application.Ports;
using Csps.Domain.Identity;

namespace Csps.LegacyMigration.Hosting;

/// <summary>The tool's actor: the Legacy holder, so a record saved without an import stamp reads "Legacy import" (16 D-30).</summary>
internal sealed class LegacyImportActor : ICurrentActor
{
    /// <inheritdoc />
    public Guid? UserId => LegacyHolder.Id;
}
