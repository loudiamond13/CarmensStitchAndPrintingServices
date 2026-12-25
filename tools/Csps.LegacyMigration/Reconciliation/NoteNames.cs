using Csps.Legacy.Shared.Source;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>
/// The staff name each note line must show (16 D-77, D-65), worked out from the raw legacy rows and the reconciler's own people rules
/// (<see cref="LegacyPersonLookup"/>). A user the reconciler's own matcher pairs with a staff account shows as that account's "First Last",
/// trimmed as a whole. Anyone else reads "Legacy import".
/// </summary>
internal sealed class NoteNames
{
    /// <summary>The name a note line shows for anyone with no staff match, and for an account with no name.</summary>
    internal const string LegacyImport = "Legacy import";

    private readonly LegacyPersonLookup _people;
    private readonly Dictionary<Guid, string> _accountNames;

    /// <summary>Initializes a new instance of the <see cref="NoteNames"/> class.</summary>
    /// <param name="users">The legacy users, with id, user name, email and names.</param>
    /// <param name="staff">The staff accounts of the target.</param>
    public NoteNames(IEnumerable<FullAspNetUsersRow> users, IReadOnlyList<StaffAccount> staff)
    {
        _people = new LegacyPersonLookup(users, staff);
        _accountNames = staff.ToDictionary(static account => account.Id, static account => $"{account.FirstName} {account.LastName}".Trim());
    }

    /// <summary>Gives the name a note line must show for a person text on a legacy row.</summary>
    /// <param name="personText">The text of <c>PaidTo</c>, <c>DeletedBy</c> or <c>DiscountedBy</c>.</param>
    /// <returns>The staff name, or "Legacy import".</returns>
    public string For(string? personText) =>
        _accountNames.TryGetValue(_people.IdFor(personText), out var name) && name.Length > 0 ? name : LegacyImport;
}
