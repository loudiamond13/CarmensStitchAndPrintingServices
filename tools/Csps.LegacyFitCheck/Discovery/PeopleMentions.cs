using System.Reflection;
using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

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

/// <summary>
/// Counts how the person columns name people, and describes the user accounts, without keeping or showing a name. Only the identity
/// columns of a user are projected, so no secret column crosses the connection, and the password is only counted as present.
/// </summary>
internal static class PeopleMentions
{
    private const string UnnamedRole = "(no name)";

    private static readonly MethodInfo PersonColumn = typeof(PeopleMentions).GetMethod(nameof(CountPersonColumnAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static async Task<PeopleMentionsResult> CountAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var identities = await context.AspNetUsers
            .Select(user => new { user.UserName, user.Email, user.FirstName, user.LastName })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var userNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var displayNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var read = new HashSet<string>(StringComparer.Ordinal);
        foreach (var identity in identities)
        {
            AddName(userNames, read, identity.UserName);
            AddName(userNames, read, identity.Email);
            AddName(displayNames, read, identity.FirstName);

            // A last name alone is read for the privacy check but is not a display name, so it is not matched.
            AddName(displayNames, read, identity.LastName, keepForMatching: false);
            AddName(displayNames, read, $"{identity.FirstName?.Trim()} {identity.LastName?.Trim()}");
        }

        var counts = new List<PersonColumnCount>();
        var people = context.Model.GetEntityTypes().Where(static entity => entity.GetTableName() is not null).OrderBy(static entity => entity.GetTableName(), StringComparer.Ordinal);
        foreach (var entity in people)
        {
            foreach (var property in entity.GetProperties().Where(static property => property.FindAnnotation(LegacyFullModel.PersonAnnotation)?.Value is true).OrderBy(static property => property.GetColumnName(), StringComparer.Ordinal))
            {
                var count = (Task<PersonColumnCount>)PersonColumn.MakeGenericMethod(entity.ClrType).Invoke(null, [context, entity.GetTableName()!, property.GetColumnName(), property.Name, userNames, displayNames, cancellationToken])!;
                counts.Add(await count.ConfigureAwait(false));
            }
        }

        var accounts = await CountAccountsAsync(context, cancellationToken).ConfigureAwait(false);
        return new PeopleMentionsResult(counts, accounts, [.. read.Order(StringComparer.Ordinal)]);
    }

    private static void AddName(HashSet<string> matching, HashSet<string> read, string? value, bool keepForMatching = true)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        read.Add(name);
        if (keepForMatching)
        {
            matching.Add(name);
        }
    }

    private static async Task<PersonColumnCount> CountPersonColumnAsync<T>(DbContext context, string table, string column, string name, HashSet<string> userNames, HashSet<string> displayNames, CancellationToken cancellationToken)
        where T : class
    {
        var groups = await context.Set<T>().AsNoTracking()
            .GroupBy(row => EF.Property<string?>(row, name))
            .Select(group => new { Value = group.Key, Rows = group.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        int userName = 0, displayName = 0, blank = 0, other = 0;
        foreach (var group in groups)
        {
            var value = group.Value?.Trim();
            if (string.IsNullOrEmpty(value))
            {
                blank += group.Rows;
            }
            else if (userNames.Contains(value))
            {
                userName += group.Rows;
            }
            else if (displayNames.Contains(value))
            {
                displayName += group.Rows;
            }
            else
            {
                other += group.Rows;
            }
        }

        return new PersonColumnCount(table, column, userName, displayName, blank, other);
    }

    private static async Task<UserAccountCounts> CountAccountsAsync(DiscoveryDbContext context, CancellationToken cancellationToken)
    {
        var users = context.Model.FindEntityType(typeof(FullAspNetUsersRow))!;
        var password = users.GetProperties().Single(static property => property.FindAnnotation(LegacyFullModel.PasswordAnnotation) is not null).Name;

        var roles = await context.AspNetRoles.Select(role => new { role.Id, role.Name }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var linked = await context.AspNetUserRoles
            .GroupBy(link => link.RoleId)
            .Select(group => new { RoleId = group.Key, Users = group.Count() })
            .ToDictionaryAsync(static group => group.RoleId, static group => group.Users, StringComparer.Ordinal, cancellationToken)
            .ConfigureAwait(false);
        var perRole = roles
            .Select(role => new RoleUserCount(role.Name ?? UnnamedRole, linked.GetValueOrDefault(role.Id)))
            .OrderBy(static role => role.Role, StringComparer.Ordinal)
            .ToList();

        return new UserAccountCounts(
            await context.AspNetUsers.CountAsync(cancellationToken).ConfigureAwait(false),
            perRole,
            await context.AspNetUsers.CountAsync(user => !context.AspNetUserRoles.Any(link => link.UserId == user.Id), cancellationToken).ConfigureAwait(false),
            await context.AspNetUserRoles.GroupBy(link => link.UserId).Where(group => group.Count() > 1).CountAsync(cancellationToken).ConfigureAwait(false),
            await context.AspNetUsers.CountAsync(user => user.EmailConfirmed, cancellationToken).ConfigureAwait(false),
            await context.AspNetUsers.CountAsync(user => user.LockoutEnd != null, cancellationToken).ConfigureAwait(false),
            await context.AspNetUsers.CountAsync(user => user.LockoutEnabled, cancellationToken).ConfigureAwait(false),
            await context.AspNetUsers.CountAsync(user => user.TwoFactorEnabled, cancellationToken).ConfigureAwait(false),
            await context.AspNetUsers.CountAsync(user => EF.Property<string?>(user, password) != null, cancellationToken).ConfigureAwait(false));
    }
}
