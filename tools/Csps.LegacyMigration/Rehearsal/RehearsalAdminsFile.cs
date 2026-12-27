namespace Csps.LegacyMigration.Rehearsal;

/// <summary>One person of the private Admins file.</summary>
/// <param name="Email">The email the person had in the old system.</param>
/// <param name="FirstName">The first name.</param>
/// <param name="LastName">The last name.</param>
internal sealed record RehearsalPerson(string Email, string FirstName, string LastName)
{
    /// <summary>Gives only the type name, so no email or name is ever printed.</summary>
    /// <returns>The type name.</returns>
    public override string ToString() => nameof(RehearsalPerson);
}
