using Csps.Application.Ports;

namespace Csps.Infrastructure.Persistence;

/// <summary>The default <see cref="IImportStampScope"/>: never active. Every host except the import tool gets this one.</summary>
internal sealed class NoImportStampScope : IImportStampScope
{
    /// <inheritdoc />
    public bool IsActive => false;
}
