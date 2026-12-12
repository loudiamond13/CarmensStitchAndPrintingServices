using Csps.Application.Security;
using Csps.Domain.Expenses;
using Csps.Domain.Identity;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Tests.Fakes;

/// <summary>
/// A throwaway migrated CSPS database that stands for the private live copy: the migration seed (Legacy holder, Cash, both Others, product types)
/// plus two made-up staff, one Admin and one Manager, with @example.invalid addresses. Made-up values only.
/// </summary>
internal sealed class FakeLiveCopy : IAsyncDisposable
{
    public const string AdminFirstName = "SENTINEL-LIVE-ZED";

    public const string AdminLastName = "SENTINEL-LIVE-ONE";

    public const string ManagerFirstName = "SENTINEL-LIVE-YAN";

    public const string ManagerLastName = "SENTINEL-LIVE-TWO";

    public const string AdminEmail = "sentinel-live-1@example.invalid";

    public const string ManagerEmail = "sentinel-live-2@example.invalid";

    public const string InactiveEmail = "sentinel-live-3@example.invalid";

    public const string DeletedEmail = "sentinel-live-4@example.invalid";

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly CspsDatabase _database;

    private int _orderCount;

    private FakeLiveCopy(CspsDatabase database) => _database = database;

    public string ConnectionString => _database.ConnectionString;

    public Guid AdminId { get; private set; }

    public Guid ManagerId { get; private set; }

    /// <summary>Creates the migrated database and adds the two staff with their roles.</summary>
    public static async Task<FakeLiveCopy> CreateAsync(CancellationToken cancellationToken)
    {
        var database = await CspsDatabase.CreateAsync().ConfigureAwait(false);
        var fake = new FakeLiveCopy(database);
        try
        {
            fake.AdminId = await fake.AddStaffAsync(AdminFirstName, AdminLastName, AdminEmail, Roles.Admin, cancellationToken).ConfigureAwait(false);
            fake.ManagerId = await fake.AddStaffAsync(ManagerFirstName, ManagerLastName, ManagerEmail, Roles.Manager, cancellationToken).ConfigureAwait(false);
            return fake;
        }
        catch
        {
            await fake.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Adds a made-up Admin account that is switched off (inactive) but not deleted.</summary>
    public Task<Guid> AddInactiveStaffAsync(CancellationToken cancellationToken) =>
        AddStaffAsync("SENTINEL-LIVE-XIA", "SENTINEL-LIVE-THREE", InactiveEmail, Roles.Admin, cancellationToken, isActive: false);

    /// <summary>Adds a made-up Admin account that is soft-deleted.</summary>
    public Task<Guid> AddDeletedStaffAsync(CancellationToken cancellationToken) =>
        AddStaffAsync("SENTINEL-LIVE-WEN", "SENTINEL-LIVE-FOUR", DeletedEmail, Roles.Admin, cancellationToken, deleted: true);

    /// <summary>Adds a product type, optionally retired.</summary>
    public async Task AddProductTypeAsync(string name, bool retired, CancellationToken cancellationToken)
    {
        var context = _database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var entry = ProductType.Create(name, CategoryTones.Neutral, Now).Value;
            if (retired)
            {
                entry.Retire(Now.AddDays(1));
            }

            context.ProductTypes.Add(entry);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Adds one made-up order with one payment received by the given staff member, so their money on hand is not zero.</summary>
    public async Task AddPaymentAsync(Guid staffId, decimal amount, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _orderCount++;
        var spec = new SeedOrder($"ORD-2026-{_orderCount:D4}", OrderStatus.Pending)
        {
            Total = 5000m,
            Payments = [new SeedMoney(new DateOnly(2026, 11, 1), amount)],
        };
        await OrderSeeding.AddAsync(_database, spec, staffId, Now).ConfigureAwait(false);
    }

    /// <summary>Removes the Legacy holder row, to stand for a copy that has not had the migration applied.</summary>
    public async Task RemoveHolderAsync(CancellationToken cancellationToken)
    {
        var context = _database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            await context.Users.Where(user => user.Id == LegacyHolder.Id).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Counts the user rows, to prove a refused write did not land.</summary>
    public async Task<int> UserCountAsync(CancellationToken cancellationToken)
    {
        var context = _database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Users.CountAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private async Task<Guid> AddStaffAsync(string firstName, string lastName, string email, string roleName, CancellationToken cancellationToken, bool isActive = true, bool deleted = false)
    {
        var id = await OrderSeeding.AddStaffAsync(_database, firstName, Now, lastName).ConfigureAwait(false);
        var context = _database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var user = await context.Users.SingleAsync(row => row.Id == id, cancellationToken).ConfigureAwait(false);
            user.UserName = email;
            user.NormalizedUserName = email.ToUpperInvariant();
            user.Email = email;
            user.NormalizedEmail = email.ToUpperInvariant();
            user.IsActive = isActive;
            user.DeletedAtUtc = deleted ? Now : null;
            var roleId = await context.Roles.Where(role => role.Name == roleName).Select(role => role.Id).SingleAsync(cancellationToken).ConfigureAwait(false);
            context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId });
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return id;
    }
}
