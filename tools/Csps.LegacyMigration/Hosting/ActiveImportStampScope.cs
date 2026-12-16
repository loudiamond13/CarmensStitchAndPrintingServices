using Csps.Application.Ports;

namespace Csps.LegacyMigration.Hosting;

/// <summary>
/// The import stamp scope that is switched on (SEC-08): while it is registered, an imported record keeps the stamps its factory set.
/// This tool is the only host that registers it; every other host gets the inactive default.
/// </summary>
internal sealed class ActiveImportStampScope : IImportStampScope
{
    /// <inheritdoc />
    public bool IsActive => true;
}
