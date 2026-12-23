using System.Data;
using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Reconciliation;

/// <summary>One legacy order image by id only. The address and the public id are never read.</summary>
/// <param name="ImageId">The legacy image id.</param>
/// <param name="OrderId">The legacy order it belongs to.</param>
internal sealed record LegacyImageRef(int ImageId, int OrderId);

/// <summary>
/// The legacy restore as the reconciler sees it: the raw rows the figures come from, and counts for the tables whose rows are not needed.
/// Transfers and images are read by id only. Users are read by their name and email columns only, for the people list of the private report;
/// no secret column is ever read into memory.
/// </summary>
/// <param name="Orders">Every legacy order.</param>
/// <param name="Items">Every order item.</param>
/// <param name="Payments">Every payment, deleted ones included.</param>
/// <param name="Discounts">Every discount.</param>
/// <param name="Expenses">Every expense, company and order.</param>
/// <param name="OrderTypeIds">The id of every legacy order type.</param>
/// <param name="TransferCount">How many money transfers there are.</param>
/// <param name="ImageCount">How many order images there are.</param>
/// <param name="UserCount">How many user accounts there are.</param>
/// <param name="StatusCategoryCount">How many statuses carry a category.</param>
internal sealed record LegacySide(
    IReadOnlyList<FullOrdersRow> Orders,
    IReadOnlyList<FullOrderItemsRow> Items,
    IReadOnlyList<FullPaymentsRow> Payments,
    IReadOnlyList<FullDiscountsRow> Discounts,
    IReadOnlyList<FullExpensesRow> Expenses,
    IReadOnlyList<int> OrderTypeIds,
    int TransferCount,
    int ImageCount,
    int UserCount,
    int StatusCategoryCount)
{
    /// <summary>Gets a restore with nothing in it.</summary>
    public static LegacySide Empty { get; } = new([], [], [], [], [], [], 0, 0, 0, 0);

    /// <summary>Gets the id of every money transfer.</summary>
    public IReadOnlyList<int> TransferIds { get; init; } = [];

    /// <summary>Gets every legacy status with its name.</summary>
    public IReadOnlyList<FullStatusesRow> Statuses { get; init; } = [];

    /// <summary>Gets every order image by id and order.</summary>
    public IReadOnlyList<LegacyImageRef> Images { get; init; } = [];

    /// <summary>Gets every legacy user with only the id, user name, email and names filled in.</summary>
    public IReadOnlyList<FullAspNetUsersRow> Users { get; init; } = [];

    /// <summary>Gets every legacy role with only the id and name filled in.</summary>
    public IReadOnlyList<FullAspNetRolesRow> Roles { get; init; } = [];

    /// <summary>Gets every legacy user and role link.</summary>
    public IReadOnlyList<FullAspNetUserRolesRow> UserRoles { get; init; } = [];

    /// <summary>Reads the restore through the read-only context, in one read-uncommitted transaction that is never committed.</summary>
    /// <param name="connectionString">The legacy restore.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The raw rows and counts.</returns>
    public static async Task<LegacySide> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(connectionString);
        await using (source.ConfigureAwait(false))
        {
            var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadUncommitted, cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                return new LegacySide(
                    await source.Orders.OrderBy(static row => row.OrderId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.OrderItems.OrderBy(static row => row.OrderItemId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.Payments.OrderBy(static row => row.PaymentId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.Discounts.OrderBy(static row => row.OrderDiscountId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.Expenses.OrderBy(static row => row.ExpenseId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.OrderTypes.OrderBy(static row => row.OrderTypeId).Select(static row => row.OrderTypeId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    await source.MoneyTransfers.CountAsync(cancellationToken).ConfigureAwait(false),
                    await source.OrderImages.CountAsync(cancellationToken).ConfigureAwait(false),
                    await source.AspNetUsers.CountAsync(cancellationToken).ConfigureAwait(false),
                    await source.Statuses.CountAsync(static row => row.StatusCategory != null && row.StatusCategory != string.Empty, cancellationToken).ConfigureAwait(false))
                {
                    TransferIds = await source.MoneyTransfers.OrderBy(static row => row.MoneyTransfersId).Select(static row => row.MoneyTransfersId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    Statuses = await source.Statuses.OrderBy(static row => row.StatusId).ToListAsync(cancellationToken).ConfigureAwait(false),
                    Images = await source.OrderImages.OrderBy(static row => row.ImageId).Select(static row => new LegacyImageRef(row.ImageId, row.OrderId)).ToListAsync(cancellationToken).ConfigureAwait(false),
                    Users = await source.AspNetUsers.OrderBy(static row => row.Id)
                        .Select(static row => new FullAspNetUsersRow { Id = row.Id, UserName = row.UserName, Email = row.Email, FirstName = row.FirstName, LastName = row.LastName })
                        .ToListAsync(cancellationToken).ConfigureAwait(false),
                    Roles = await source.AspNetRoles.OrderBy(static row => row.Id)
                        .Select(static row => new FullAspNetRolesRow { Id = row.Id, Name = row.Name })
                        .ToListAsync(cancellationToken).ConfigureAwait(false),
                    UserRoles = await source.AspNetUserRoles.OrderBy(static row => row.UserId).ThenBy(static row => row.RoleId).ToListAsync(cancellationToken).ConfigureAwait(false),
                };
            }
        }
    }

    /// <summary>Gets every text value the run read from the restore: names, emails, descriptions, notes and user ids. The committed summary must hold none of them.</summary>
    /// <returns>The values; some may be null or blank.</returns>
    public IEnumerable<string?> ReadValues() =>
        TextOf(Orders).Concat(TextOf(Items)).Concat(TextOf(Payments)).Concat(TextOf(Discounts)).Concat(TextOf(Expenses)).Concat(TextOf(Users))
            .Concat(Users.Select(static user => $"{user.FirstName} {user.LastName}"));

    private static IEnumerable<string?> TextOf<T>(IEnumerable<T> rows)
        where T : class
    {
        var columns = typeof(T).GetProperties().Where(static property => property.PropertyType == typeof(string) && property.GetIndexParameters().Length == 0).ToList();
        return rows.SelectMany(row => columns.Select(column => (string?)column.GetValue(row)));
    }
}
