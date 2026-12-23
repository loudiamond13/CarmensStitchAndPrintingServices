namespace Csps.Domain.Common;

/// <summary>
/// An in-memory marker on a record made by an import factory. The stamp seam reads it to keep the legacy creator and times
/// the factory set instead of writing the signed-in user and the clock. It is never stored, and only a factory sets it.
/// </summary>
public interface IImportStamped
{
    /// <summary>Gets a value indicating whether the record carries stamps set by an import factory.</summary>
    bool CarriesImportStamp { get; }
}
