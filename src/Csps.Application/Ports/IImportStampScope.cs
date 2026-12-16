namespace Csps.Application.Ports;

/// <summary>Says whether the stamp may keep the attribution of an imported record. Only the import tool supplies an active scope.</summary>
public interface IImportStampScope
{
    /// <summary>Gets a value indicating whether an import is running in this process.</summary>
    bool IsActive { get; }
}
