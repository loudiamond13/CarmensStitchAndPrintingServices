using Csps.Legacy.Shared.People;

namespace Csps.Legacy.Shared.Mapping;

/// <summary>The names a note line shows for matched staff (16 D-47): "First Last".</summary>
internal static class StaffDisplayNames
{
    /// <summary>Builds the display name of each live staff account as "First Last". An account with no name is left out and reads "Legacy import".</summary>
    /// <param name="staff">The live staff accounts.</param>
    /// <returns>The name of each account id.</returns>
    public static IReadOnlyDictionary<Guid, string> Build(IEnumerable<LiveStaff> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);

        var names = new Dictionary<Guid, string>();
        foreach (var person in staff)
        {
            var name = $"{person.FirstName} {person.LastName}".Trim();
            if (name.Length > 0)
            {
                names[person.Id] = name;
            }
        }

        return names;
    }
}
