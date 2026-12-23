namespace Csps.Legacy.Shared.People;

/// <summary>One CSPS staff account on the live copy.</summary>
/// <param name="Id">The account id.</param>
/// <param name="Email">The sign-in address; null when the account has none.</param>
/// <param name="FirstName">The first name.</param>
/// <param name="LastName">The last name.</param>
/// <param name="Role">The staff role, Admin or Manager.</param>
/// <param name="IsActive">False once the account is deactivated.</param>
/// <param name="IsDeleted">True once the account is soft-deleted.</param>
internal sealed record LiveStaff(Guid Id, string? Email, string FirstName, string LastName, string Role, bool IsActive, bool IsDeleted);
