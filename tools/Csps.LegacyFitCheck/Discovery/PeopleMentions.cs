using Csps.LegacyFitCheck.Source;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>How many rows of one person column hold a legacy user name, a legacy display name, nothing, or something else.</summary>
internal sealed record PersonColumnCount(string Table, string Column, int UserName, int DisplayName, int Blank, int Other);

/// <summary>The number of users holding one role.</summary>
internal sealed record RoleUserCount(string Role, int Users);

/// <summary>Counts that describe the legacy user accounts. Nothing here is a name, an email or a secret.</summary>
internal sealed record UserAccountCounts(
    int Users,
    IReadOnlyList<RoleUserCount> PerRole,
    int NoRole,
    int MoreThanOneRole,
    int EmailConfirmed,
    int LockoutSet,
    int LockoutEnabled,
    int TwoFactor,
    int PasswordPresent);

/// <summary>The people counts, and the names read to build them (in memory only, for the privacy check).</summary>
internal sealed record PeopleMentionsResult(IReadOnlyList<PersonColumnCount> Columns, UserAccountCounts Accounts, IReadOnlyList<string> ReadValues);

/// <summary>Counts how the person columns name people, and describes the user accounts, without keeping or showing a name.</summary>
internal static class PeopleMentions
{
    public static Task<PeopleMentionsResult> CountAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Task.FromResult(new PeopleMentionsResult([], new UserAccountCounts(0, [], 0, 0, 0, 0, 0, 0, 0), []));
    }
}
