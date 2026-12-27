using System.Globalization;
using System.Linq.Expressions;
using Csps.Application.Images;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Application.Users;
using Csps.Domain.Identity;
using Csps.Domain.Money;
using Csps.Domain.Orders;
using Csps.Infrastructure.Identity;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 17 D-35, D-36: five made-up old users with four accounts, in the shape the owner confirmed, through the dry run, the import and the
/// reconcile. Every place that names a person must name the right one, and any moved field of a transfer must fail the reconcile.
/// </summary>
public sealed class OldPeopleEndToEndTests
{
    [Fact]
    public async Task FourOfFiveOldPeopleKeepTheirOwnRecordsThroughAWholeRun()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            await OldPeople.AddAccountsAsync(harness);

            await OldPeople.RunCleanlyAsync(harness);

            var shown = await OldPeople.ShownPeopleAsync(harness);
            foreach (var line in shown)
            {
                TestContext.Current.TestOutputHelper?.WriteLine(line);
            }

            shown.ShouldBe(OldPeople.ExpectedPlaces());
            await PrivateReportShouldNameTheFourAsync(harness);
            await AuditLogShouldNameNobodyAsync(harness);
        }
    }

    [Fact]
    public async Task EachPersonHasEveryKindOfRecordAndTheirOwnMoneyOnHand()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            var accounts = await OldPeople.AddAccountsAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                foreach (var person in OldPeople.Numbers)
                {
                    var id = accounts.GetValueOrDefault(person, LegacyHolder.Id);
                    var orders = context.Orders.AsNoTracking();
                    (await orders.AnyAsync(order => order.Payments.Any(row => row.ReceivedByUserId == id), token)).ShouldBeTrue($"payment received, {person}");
                    (await orders.AnyAsync(order => order.Expenses.Any(row => row.PaidByUserId == id), token)).ShouldBeTrue($"order expense paid, {person}");
                    (await context.CompanyExpenses.AsNoTracking().AnyAsync(row => row.PaidByUserId == id, token)).ShouldBeTrue($"company expense paid, {person}");
                    (await orders.AnyAsync(order => order.CreatedById == id, token)).ShouldBeTrue($"order created, {person}");
                    (await orders.AnyAsync(order => order.UpdatedById == id, token)).ShouldBeTrue($"order changed, {person}");
                }
            }

            var provider = MigrationHost.Build(harness.Target.ConnectionString, TimeProvider.System, "test", dryRun: true);
            await using (provider.ConfigureAwait(false))
            {
                await using var scope = provider.CreateAsyncScope();
                var sums = await scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>().GetSumsAsync([.. accounts.Values, LegacyHolder.Id], token);

                sums.Count.ShouldBe(4, "The Legacy holder has no money on hand.");
                foreach (var (person, received, transfersIn, transfersOut, orderExpenses, companyExpenses, balance) in OldPeople.MoneyOnHand)
                {
                    var own = sums.Single(row => row.UserId == accounts[person]);
                    (own.Received, own.TransfersIn, own.TransfersOut, own.OrderExpensesPaid, own.CompanyExpensesPaid, own.Balance())
                        .ShouldBe((received, transfersIn, transfersOut, orderExpenses, companyExpenses, balance), $"Legacy staff {person}");
                }
            }
        }
    }

    [Fact]
    public async Task ASecondImportIsRefusedAndTheReconcileStillPasses()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            await OldPeople.AddAccountsAsync(harness);
            await OldPeople.RunCleanlyAsync(harness);
            var before = await OldPeople.ShownPeopleAsync(harness);

            var again = await harness.ImportAsync();

            again.ExitCode.ShouldBe(Program.Refused);
            (await OldPeople.ShownPeopleAsync(harness)).ShouldBe(before);
            (await harness.ReconcileAsync()).ExitCode.ShouldBe(ReconcileCommand.Passed);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task OneMissingAccountStopsTheRunAndNothingIsWritten(int missing)
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            await OldPeople.AddAccountsAsync(harness, missing);

            foreach (var run in new[] { await harness.DryRunAsync(), await harness.ImportAsync() })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.ShouldContain($"Legacy staff {missing}");
                run.Output.ShouldBeEmpty();
                OldPeople.ShouldNameNobody(run.Error);
            }

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                (await context.Orders.IgnoreQueryFilters().CountAsync(token)).ShouldBe(0);
                (await context.CompanyExpenses.IgnoreQueryFilters().CountAsync(token)).ShouldBe(0);
                (await context.MoneyTransfers.IgnoreQueryFilters().CountAsync(token)).ShouldBe(0);
            }
        }
    }

    [Fact]
    public async Task AnImportWorksWithTheAccountsTheRehearsalMakes()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            using var file = new AdminsFile(string.Join('\n', OldPeople.Admins.Select(static person =>
                $"email={OldPeople.UserName(person)}\nfirst-name={OldPeople.FirstName(person)}\nlast-name={OldPeople.LastName(person)}")));
            var added = await ToolHarness.RunWithSeamsAsync(harness.Seams with { RehearsalAdminsPath = file.FilePath }, "rehearsal-admins");
            added.ExitCode.ShouldBe(Program.Succeeded, added.Error);
            added.Output.Trim().ShouldBe("Admins added: 3.");
            await OldPeople.AddAccountsAsync(harness, [.. OldPeople.Admins]);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var admins = await context.Users.AsNoTracking().Where(static user => user.Id != LegacyHolder.Id && user.LastName != "Fivesample").ToListAsync(TestContext.Current.CancellationToken);
                admins.Count.ShouldBe(3);
                admins.ShouldAllBe(static user => user.PasswordHash == null && !user.EmailConfirmed);
            }

            await OldPeople.RunCleanlyAsync(harness);

            (await OldPeople.ShownPeopleAsync(harness)).ShouldBe(OldPeople.ExpectedPlaces());
        }
    }

    [Fact]
    public async Task MovingAnyOneFieldOfAnImportedTransferFailsTheReconcileAndPuttingItBackPasses()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            var accounts = await OldPeople.AddAccountsAsync(harness);
            await OldPeople.RunCleanlyAsync(harness);
            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                foreach (var field in MovedFields(accounts))
                {
                    var putBack = await field.MoveAsync(context, token);
                    File.Delete(harness.SummaryPath);
                    var moved = await harness.ReconcileAsync();

                    moved.ExitCode.ShouldBe(ReconcileCommand.Unexplained, field.Name);
                    var summary = await File.ReadAllTextAsync(harness.SummaryPath, token);
                    var areas = ReportTempFolder.Section(summary, "Rejected by area").Split('\n')
                        .Where(static line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(1).Select(static line => line.Trim(' ', '|'));
                    string.Join("; ", areas).ShouldBe(field.Expected, field.Name);

                    await putBack();
                    File.Delete(harness.SummaryPath);
                    var restored = await harness.ReconcileAsync();

                    restored.ExitCode.ShouldBe(ReconcileCommand.Passed, field.Name);
                    TestContext.Current.TestOutputHelper?.WriteLine($"{field.Name}: moved, exit {moved.ExitCode} ({field.Expected}); put back, exit {restored.ExitCode}.");
                }
            }
        }
    }

    [Fact]
    public async Task MovingAnyRecordFromOneMatchedPersonToAnotherFailsTheReconcile()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            var accounts = await OldPeople.AddAccountsAsync(harness);
            await OldPeople.RunCleanlyAsync(harness);
            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                foreach (var column in PersonColumns(accounts))
                {
                    var putBack = await column.MoveAsync(context, token);
                    File.Delete(harness.SummaryPath);
                    var moved = await harness.ReconcileAsync();

                    moved.ExitCode.ShouldBe(ReconcileCommand.Unexplained, column.Name);
                    moved.Output.ShouldContain("People and times: 49 records compared, 1 differences.", customMessage: column.Name);
                    moved.Output.ShouldContain($"Money on hand: 4 people compared, {column.Expected} differences.", customMessage: column.Name);
                    TestContext.Current.TestOutputHelper?.WriteLine($"{column.Name}: moved, exit {moved.ExitCode}.");
                    await putBack();
                }
            }

            File.Delete(harness.SummaryPath);
            (await harness.ReconcileAsync()).ExitCode.ShouldBe(ReconcileCommand.Passed);
        }
    }

    [Fact]
    public async Task ANameChangedAfterTheImportIsSeenInTheNoteLines()
    {
        var harness = await OldPeople.CreateHarnessAsync();
        await using (harness)
        {
            var accounts = await OldPeople.AddAccountsAsync(harness);
            await OldPeople.RunCleanlyAsync(harness);
            var token = TestContext.Current.CancellationToken;
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var id = accounts[4];
                (await context.Users.Where(user => user.Id == id).ExecuteUpdateAsync(static set => set.SetProperty(static user => user.LastName, "Renamed"), token)).ShouldBe(1);
            }

            File.Delete(harness.SummaryPath);
            var run = await harness.ReconcileAsync();

            run.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            run.Output.ShouldContain("Money on hand: 4 people compared, 0 differences.");
            run.Output.ShouldContain("People and times: 49 records compared, 0 differences.");
            var summary = await File.ReadAllTextAsync(harness.SummaryPath, token);
            // Legacy staff 4 is named in the notes of three orders, and two of those lines are about a removed payment.
            ReportTempFolder.Section(summary, "Rejected by area").ShouldContain("| Text | 5 |");
        }
    }

    private static async Task PrivateReportShouldNameTheFourAsync(ToolHarness harness)
    {
        var file = Directory.GetFiles(harness.PrivateReportFolder, "reconciliation-*.md").ShouldHaveSingleItem();
        var rows = (await File.ReadAllLinesAsync(file, TestContext.Current.CancellationToken))
            .Where(static line => line.StartsWith("| Legacy staff ", StringComparison.Ordinal) && line.Contains("@example.invalid", StringComparison.Ordinal)).ToList();

        rows.Count.ShouldBe(5);
        foreach (var person in OldPeople.Numbers)
        {
            rows[person - 1].ShouldContain($"({OldPeople.UserName(person)})");
            rows[person - 1].ShouldEndWith(person == 3
                ? "| the Legacy holder | no staff account matched |"
                : $"| {OldPeople.FirstName(person)} {OldPeople.LastName(person)} (staff account) | by email |");
        }
    }

    // The one entry of the run is recorded under the Legacy holder and holds counts only.
    private static async Task AuditLogShouldNameNobodyAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var entry = (await context.AuditLog.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken)).ShouldHaveSingleItem();
            entry.ActorUserId.ShouldBe(LegacyHolder.Id);
            OldPeople.ShouldNameNobody(entry.Detail ?? string.Empty);
        }
    }

    // The transfer from person 4 to person 5. Its creator has no account, and person 1 changed it last.
    private static IQueryable<MoneyTransfer> Transfer(CspsDbContext context) => context.MoneyTransfers.IgnoreQueryFilters().Where(static row => row.Amount == 40m || row.Amount == 41m);

    private static List<MovedField> MovedFields(Dictionary<int, Guid> accounts)
    {
        const string PeopleAndMoney = "Money on hand | 2; People and times | 1";
        var (first, second, fourth, fifth) = (accounts[1], accounts[2], accounts[4], accounts[5]);
        return
        [
            Field("from", static row => row.FromUserId, _ => second, PeopleAndMoney),
            Field("to", static row => row.ToUserId, _ => first, PeopleAndMoney),
            new("from and to swapped", PeopleAndMoney, async (context, token) =>
            {
                (await Transfer(context).ExecuteUpdateAsync(set => set.SetProperty(static row => row.FromUserId, fifth).SetProperty(static row => row.ToUserId, fourth), token)).ShouldBe(1);
                return async () => (await Transfer(context).ExecuteUpdateAsync(set => set.SetProperty(static row => row.FromUserId, fourth).SetProperty(static row => row.ToUserId, fifth), token)).ShouldBe(1);
            }),
            Field("amount", static row => row.Amount, static amount => amount + 1m, "Money on hand | 2; Money transfers | 1; Sums | 1"),
            Field("date", static row => row.TransferDate, static date => date.AddDays(-1), "Money transfers | 1"),
            Field("note", static row => row.Note, static _ => "A note", "Money transfers | 1"),
            Field("hand-over flag", static row => row.IsHandover, static flag => !flag, "Money transfers | 1"),
            Field("created by", static row => row.CreatedById, _ => first, "People and times | 1"),
            Field("created by, emptied", static row => row.CreatedById, static _ => null, "Attribution | 1; People and times | 1"),
            Field("created time", static row => row.CreatedAtUtc, static time => time.AddMilliseconds(1), "People and times | 1"),
            Field("last changed by", static row => row.UpdatedById, _ => second, "People and times | 1"),
            Field("last changed time", static row => row.UpdatedAtUtc, static time => time?.AddMilliseconds(1), "People and times | 1"),
            new("removed", "Money on hand | 2; Money transfers | 1", async (context, token) =>
            {
                var now = TimeProvider.System.GetUtcNow();
                (await Transfer(context).ExecuteUpdateAsync(set => set.SetProperty(static row => row.DeletedAtUtc, now).SetProperty(static row => row.DeletedById, first), token)).ShouldBe(1);
                return async () => (await Transfer(context).ExecuteUpdateAsync(static set => set.SetProperty(static row => row.DeletedAtUtc, (DateTimeOffset?)null).SetProperty(static row => row.DeletedById, (Guid?)null), token)).ShouldBe(1);
            }),
        ];
    }

    // Every person column that holds a matched person on one of the orders 101 to 105 or on company expense 202, moved to another matched
    // person. The last value is how many people's money changes.
    private static List<MovedField> PersonColumns(Dictionary<int, Guid> accounts)
    {
        Guid Other(Guid stored) => accounts.Values.First(id => id != stored);
        Guid? OtherOrNone(Guid? stored) => Other(stored.ShouldNotBeNull());
        return
        [
            Column("order created by", static context => Orders(context, 1), static row => row.CreatedById, OtherOrNone, "0"),
            Column("order last changed by", static context => Orders(context, 1), static row => row.UpdatedById, OtherOrNone, "0"),
            Column("status history person", static context => Orders(context, 1).SelectMany(static order => order.StatusChanges), static row => row.ChangedById, OtherOrNone, "0"),
            Column("item created by", static context => Orders(context, 2).SelectMany(static order => order.Items), static row => row.CreatedById, OtherOrNone, "0"),
            Column("item last changed by", static context => Orders(context, 2).SelectMany(static order => order.Items), static row => row.UpdatedById, OtherOrNone, "0"),
            Column("payment received by", static context => Orders(context, 1).SelectMany(static order => order.Payments), static row => row.ReceivedByUserId, Other, "2"),
            Column("payment created by", static context => Orders(context, 1).SelectMany(static order => order.Payments), static row => row.CreatedById, OtherOrNone, "0"),
            Column("payment last changed by", static context => Orders(context, 2).SelectMany(static order => order.Payments), static row => row.UpdatedById, OtherOrNone, "0"),
            Column("discount last changed by", static context => Orders(context, 1).SelectMany(static order => order.Discounts), static row => row.UpdatedById, OtherOrNone, "0"),
            Column("order expense paid by", static context => Orders(context, 1).SelectMany(static order => order.Expenses), static row => row.PaidByUserId, Other, "2"),
            Column("order expense last changed by", static context => Orders(context, 1).SelectMany(static order => order.Expenses), static row => row.UpdatedById, OtherOrNone, "0"),
            Column("company expense paid by", static context => context.CompanyExpenses.Where(static row => row.LegacyId == 202), static row => row.PaidByUserId, Other, "2"),
            Column("company expense last changed by", static context => context.CompanyExpenses.Where(static row => row.LegacyId == 202), static row => row.UpdatedById, OtherOrNone, "0"),
        ];
    }

    private static IQueryable<Order> Orders(CspsDbContext context, int order)
    {
        var number = $"ORD-2025-L010{order}";
        return context.Orders.Where(row => row.Number == number);
    }

    private static MovedField Field<TValue>(string name, Expression<Func<MoneyTransfer, TValue>> column, Func<TValue, TValue> move, string expected) =>
        Column(name, Transfer, column, move, expected);

    private static MovedField Column<TRow, TValue>(string name, Func<CspsDbContext, IQueryable<TRow>> rows, Expression<Func<TRow, TValue>> column, Func<TValue, TValue> move, string expected)
        where TRow : class =>
        new(name, expected, async (context, token) =>
        {
            var stored = await rows(context).AsNoTracking().Select(column).SingleAsync(token);
            var moved = move(stored);
            moved.ShouldNotBe(stored);
            (await rows(context).ExecuteUpdateAsync(set => set.SetProperty(column, moved), token)).ShouldBe(1);
            return async () => (await rows(context).ExecuteUpdateAsync(set => set.SetProperty(column, stored), token)).ShouldBe(1);
        });

    // For a transfer the expected text is the rows of "Rejected by area", in the order of the report. For another record it is the number
    // of people whose money on hand differs.
    private sealed record MovedField(string Name, string Expected, Func<CspsDbContext, CancellationToken, Task<Func<Task>>> MoveAsync);
}

/// <summary>
/// Five made-up old users in the shape of 17 D-35 with their records. Orders 101 to 105 give every role of an order to a different person, so
/// a mixed-up role shows as a wrong name.
/// </summary>
internal static class OldPeople
{
    private const string Import = "Legacy import";
    private const string Holder = "Legacy / unassigned";
    private const int FirstOrder = 100;

    private static readonly DateTime FirstDate = new(2025, 6, 1, 4, 0, 0, DateTimeKind.Unspecified);

    /// <summary>Gets the numbers of the five old users.</summary>
    public static IReadOnlyList<int> Numbers { get; } = [1, 2, 3, 4, 5];

    /// <summary>Gets the old users whose account is an Admin.</summary>
    public static IReadOnlyList<int> Admins { get; } = [1, 2, 4];

    /// <summary>Gets each matched person's money, worked out by hand from the rows below and the fake restore's own rows.</summary>
    public static IReadOnlyList<(int Person, decimal Received, decimal TransfersIn, decimal TransfersOut, decimal OrderExpenses, decimal CompanyExpenses, decimal Balance)> MoneyOnHand { get; } =
    [
        (1, 1000m, 185.5m, 500m, 20m, 123m, 542.5m),
        (2, 2300m, 500m, 140.5m, 240m, 6m, 2413.5m),
        (4, 2500m, 15m, 40m, 80m, 12m, 2383m),
        (5, 500m, 40m, 60m, 100m, 15m, 365m),
    ];

    /// <summary>The old user name, which is also the email of the four matched people.</summary>
    /// <param name="person">The number of the old user.</param>
    /// <returns>The user name.</returns>
    public static string UserName(int person) => string.Create(CultureInfo.InvariantCulture, $"sentinel-{person}@example.invalid");

    /// <summary>The first name of the account.</summary>
    /// <param name="person">The number of the old user.</param>
    /// <returns>The first name.</returns>
    public static string FirstName(int person) => person switch { 1 => "Avery", 2 => "Blake", 4 => "Dana", _ => "Emery" };

    /// <summary>The last name of the account.</summary>
    /// <param name="person">The number of the old user.</param>
    /// <returns>The last name.</returns>
    public static string LastName(int person) => person switch { 1 => "Onesample", 2 => "Twosample", 4 => "Foursample", _ => "Fivesample" };

    /// <summary>Builds the harness with the five old users, their rows and the owner's own confirmed pairs. No account is there yet.</summary>
    /// <returns>The harness.</returns>
    public static async Task<ToolHarness> CreateHarnessAsync()
    {
        var token = TestContext.Current.CancellationToken;
        var harness = await ToolHarness.CreateAsync(ConfirmedPeople.OwnerConfirmed, keepTransfers: true);
        await SetOldRoleAsync(harness, FakeLegacyRestore.CompanyUserId, FakeLegacyRestore.AdminRoleId);
        await SetOldRoleAsync(harness, FakeLegacyRestore.EmployeeUserId, FakeLegacyRestore.CompanyRoleId);
        foreach (var person in new[] { 4, 5 })
        {
            await harness.Restore.ExecuteTestSqlAsync(
                "INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], [FirstName], [LastName]) "
                + $"SELECT 'SENTINEL-USER-{person}', '{UserName(person)}', UPPER('{UserName(person)}'), '{UserName(person)}', UPPER('{UserName(person)}'), 1, [PasswordHash], [SecurityStamp], [ConcurrencyStamp], 0, 0, 0, 0, 'SENTINEL-{person}', 'SENTINEL-MORE' FROM [AspNetUsers] WHERE [Id] = '{FakeLegacyRestore.AdminUserId}'",
                token);
            await harness.Restore.ExecuteTestSqlAsync($"INSERT INTO [AspNetUserRoles] ([UserId], [RoleId]) VALUES ('SENTINEL-USER-{person}', '{FakeLegacyRestore.AdminRoleId}')", token);
        }

        foreach (var order in Numbers)
        {
            await AddOrderAsync(harness, order, token);
        }

        // 17:30 is already the next day in Manila. The first of these was entered by Legacy staff 3, the second by nobody.
        var at = new DateTime(2025, 7, 1, 17, 30, 0, DateTimeKind.Unspecified);
        await harness.Restore.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 101, TransferFrom = UserName(4), TransferTo = UserName(5), TransferDate = at, TransferAmount = 40m, TransferBy = UserName(3), UpdatedBy = UserName(1), UpdatedDate = at.AddDays(2) }, token);
        await harness.Restore.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 102, TransferFrom = UserName(5), TransferTo = UserName(1), TransferDate = at.AddDays(3), TransferAmount = 60m }, token);
        await harness.Restore.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 103, TransferFrom = UserName(2), TransferTo = UserName(4), TransferDate = at.AddDays(4), TransferAmount = 15m, TransferBy = UserName(5) }, token);
        return harness;
    }

    /// <summary>Adds the four accounts: three Admins and one Manager, each with a name of their own that is not the old one.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="without">The people to leave out.</param>
    /// <returns>The account of each added person.</returns>
    public static async Task<Dictionary<int, Guid>> AddAccountsAsync(ToolHarness harness, params int[] without)
    {
        var token = TestContext.Current.CancellationToken;
        var accounts = new Dictionary<int, Guid>();
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            foreach (var person in Admins.Append(5).Except(without))
            {
                var roleName = person == 5 ? Roles.Manager : Roles.Admin;
                var roleId = await context.Roles.Where(role => role.Name == roleName).Select(static role => role.Id).SingleAsync(token);
                var id = Guid.NewGuid();
                context.Users.Add(new ApplicationUser
                {
                    Id = id,
                    FirstName = FirstName(person),
                    LastName = LastName(person),
                    UserName = UserName(person),
                    NormalizedUserName = UserName(person).ToUpperInvariant(),
                    Email = UserName(person),
                    NormalizedEmail = UserName(person).ToUpperInvariant(),
                    SecurityStamp = Guid.NewGuid().ToString("N"),
                    IsActive = true,
                    CreatedAtUtc = TimeProvider.System.GetUtcNow(),
                });
                context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId });
                accounts.Add(person, id);
            }

            await context.SaveChangesAsync(token);
        }

        return accounts;
    }

    /// <summary>Runs the dry run, the import and the reconcile. Each must end with 0 and print no name.</summary>
    /// <param name="harness">The harness with its accounts.</param>
    /// <returns>A task that completes when the three runs passed.</returns>
    public static async Task RunCleanlyAsync(ToolHarness harness)
    {
        var dryRun = await harness.DryRunAsync();
        dryRun.ExitCode.ShouldBe(Program.Succeeded, dryRun.Error);
        dryRun.Output.ShouldContain("Money transfers: 5 would be imported, 0 skipped.");
        (await harness.OrderCountAsync()).ShouldBe(0);

        var import = await harness.ImportAsync();
        import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
        import.Output.ShouldContain("Money transfers: 5 imported, 0 skipped.");

        var reconcile = await harness.ReconcileAsync();
        reconcile.ExitCode.ShouldBe(ReconcileCommand.Passed, reconcile.Output + reconcile.Error);
        // 8 orders, 9 items, 7 payments, 7 discounts, 7 order expenses, 6 company expenses and 5 transfers.
        reconcile.Output.ShouldContain("People and times: 49 records compared, 0 differences.");
        reconcile.Output.ShouldContain("Money on hand: 4 people compared, 0 differences.");

        var summary = await File.ReadAllTextAsync(harness.SummaryPath, TestContext.Current.CancellationToken);
        foreach (var text in new[] { dryRun.Output, import.Output, reconcile.Output, summary })
        {
            ShouldNameNobody(text);
        }
    }

    /// <summary>Checks that a text for the screen or the public report holds no old or new name.</summary>
    /// <param name="text">The text.</param>
    public static void ShouldNameNobody(string text)
    {
        foreach (var name in Numbers.Where(static person => person != 3).SelectMany(static person => new[] { FirstName(person), LastName(person) }).Append("SENTINEL").Append("example.invalid"))
        {
            text.ShouldNotContain(name, Case.Insensitive);
        }
    }

    /// <summary>Reads every place of an imported record that names a person, through the readers the site itself uses.</summary>
    /// <param name="harness">The harness after an import.</param>
    /// <returns>One line per place.</returns>
    public static async Task<List<string>> ShownPeopleAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var lines = new List<string>();
        List<(string Number, Guid Id)> orders;
        List<(int? LegacyId, Guid Id)> expenses;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            orders = [.. (await context.Orders.AsNoTracking().OrderBy(static order => order.Number).Select(static order => new { order.Number, order.Id }).ToListAsync(token)).Select(static row => (row.Number, row.Id))];
            expenses = [.. (await context.CompanyExpenses.AsNoTracking().OrderBy(static row => row.LegacyId).Select(static row => new { row.LegacyId, row.Id }).ToListAsync(token)).Select(static row => (row.LegacyId, row.Id))];
        }

        var provider = MigrationHost.Build(harness.Target.ConnectionString, TimeProvider.System, "test", dryRun: true, static services => services.AddSingleton<IImageDelivery, NoImages>());
        await using (provider.ConfigureAwait(false))
        {
            await using var scope = provider.CreateAsyncScope();
            foreach (var (number, id) in orders)
            {
                var order = (await scope.ServiceProvider.GetRequiredService<IOrderReader>().GetDetailAsync(id, token)).ShouldNotBeNull();
                lines.Add($"{number}: created {Name(order.RecordedBy)}, changed {Name(order.LastChangedBy)}");
                lines.AddRange(order.StatusHistory.Select(row => $"{number} status: {Name(row.ChangedBy)}"));
                lines.AddRange(order.Items.OrderBy(static row => row.Description, StringComparer.Ordinal).Select(row => $"{number} item: created {Name(row.RecordedBy)}, changed {Name(row.LastChangedBy)}"));
                lines.AddRange(order.Payments.Select(row => $"{number} payment: received {row.ReceivedBy.Name}, created {Name(row.RecordedBy)}, changed {Name(row.LastChangedBy)}"));
                lines.AddRange(order.Discounts.Select(row => $"{number} discount: created {Name(row.RecordedBy)}, changed {Name(row.LastChangedBy)}"));
                lines.AddRange(order.Expenses.Select(row => $"{number} expense: paid {row.PaidBy.Name}, created {Name(row.RecordedBy)}, changed {Name(row.LastChangedBy)}"));
                lines.AddRange((order.Notes ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => $"{number} note: {line}"));
            }

            foreach (var (legacyId, id) in expenses)
            {
                var expense = (await scope.ServiceProvider.GetRequiredService<ICompanyExpenseReader>().GetDetailAsync(id, token)).ShouldNotBeNull();
                lines.Add($"company expense {legacyId}: paid {expense.PaidBy.Name}, created {Name(expense.RecordedBy)}, changed {Name(expense.LastChangedBy)}");
            }

            var transfers = await scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>().ListTransfersAsync(null, includeDeleted: true, 1, 50, token);
            lines.AddRange(transfers.Items.OrderBy(static row => row.RecordedAtUtc).Select(static row => $"transfer {row.TransferDate:yyyy-MM-dd}: from {row.From.Name}, to {row.To.Name}, created {Name(row.RecordedBy)}"));
        }

        return lines;
    }

    /// <summary>The people every place must show, written out from the old rows by hand.</summary>
    /// <returns>One line per place, in the order of <see cref="ShownPeopleAsync"/>.</returns>
    public static IReadOnlyList<string> ExpectedPlaces()
    {
        const string One = "Avery Onesample";
        const string Two = "Blake Twosample";
        const string Four = "Dana Foursample";
        const string Five = "Emery Fivesample";
        return
        [
            $"ORD-2025-L0001: created {One}, changed {Two}",
            $"ORD-2025-L0001 status: {Two}",
            $"ORD-2025-L0001 item: created {One}, changed {Two}",
            $"ORD-2025-L0001 item: created {One}, changed nobody",
            $"ORD-2025-L0001 payment: received {Two}, created {One}, changed nobody",
            $"ORD-2025-L0001 discount: created {Import}, changed nobody",
            $"ORD-2025-L0001 expense: paid {Two}, created {Import}, changed nobody",
            $"ORD-2025-L0001 note: Legacy payment removed: Mar 12, 2025, \u20b1400.00, received by {Two}, removed by {Two}.",
            $"ORD-2025-L0001 note: Legacy discount \"Club discount\" given by {One}.",
            $"ORD-2025-L0002: created {Two}, changed nobody",
            $"ORD-2025-L0002 status: {Import}",
            $"ORD-2025-L0002 item: created {Two}, changed nobody",
            $"ORD-2025-L0002 payment: received {Holder}, created {Two}, changed nobody",
            $"ORD-2025-L0002 discount: created {Import}, changed nobody",
            $"ORD-2025-L0002 expense: paid {Holder}, created {Import}, changed {Two}",
            $"ORD-2025-L0002 note: Legacy discount \"Team discount\" given by {Two}.",
            $"ORD-2025-L0003: created {Import}, changed nobody",
            $"ORD-2025-L0003 status: {Import}",
            $"ORD-2025-L0003 item: created {Import}, changed nobody",
            .. Order(1, One, Two, Import, Four, Five),
            .. Order(2, Two, Import, Four, Five, One),
            .. Order(3, Import, Four, Five, One, Two),
            .. Order(4, Four, Five, One, Two, Import),
            .. Order(5, Five, One, Two, Import, Four),
            $"company expense 1: paid {One}, created {Import}, changed nobody",
            $"company expense 201: paid {One}, created {Import}, changed {Import}",
            $"company expense 202: paid {Two}, created {Import}, changed {Four}",
            $"company expense 203: paid {Holder}, created {Import}, changed {Five}",
            $"company expense 204: paid {Four}, created {Import}, changed {One}",
            $"company expense 205: paid {Five}, created {Import}, changed {Two}",
            $"transfer 2025-05-01: from {One}, to {Two}, created {One}",
            $"transfer 2025-05-02: from {Two}, to {One}, created {Two}",
            $"transfer 2025-07-02: from {Four}, to {Five}, created {Import}",
            $"transfer 2025-07-05: from {Five}, to {One}, created {Import}",
            $"transfer 2025-07-06: from {Two}, to {Four}, created {Five}",
        ];

        // The people in the ring from the order's own person on.
        static string[] Order(int order, string own, string next, string third, string fourth, string fifth)
        {
            var number = $"ORD-2025-L{FirstOrder + order:0000}";
            return
            [
                $"{number}: created {own}, changed {next}",
                $"{number} status: {next}",
                $"{number} item: created {third}, changed {fourth}",
                $"{number} payment: received {Money(fifth)}, created {next}, changed {third}",
                $"{number} discount: created {Import}, changed {fifth}",
                $"{number} expense: paid {Money(own)}, created {Import}, changed {fourth}",
                $"{number} note: Legacy payment removed: Jun {order + 2}, 2025, \u20b1{5 * order}.00, received by {next}, removed by {fifth}.",
                $"{number} note: Legacy discount \"Sample discount\" given by {fourth}.",
            ];
        }

        // Received by and Paid by show the holder under its own name.
        static string Money(string person) => person == Import ? Holder : person;
    }

    // One order whose roles go round the five people: created by the first, changed by the next, and so on.
    private static async Task AddOrderAsync(ToolHarness harness, int order, CancellationToken token)
    {
        string Person(int step) => UserName(((order - 1 + step) % 5) + 1);
        var id = FirstOrder + order;
        var date = FirstDate.AddDays(order);
        await harness.Restore.AddRowAsync(
            new FullOrdersRow
            {
                OrderId = id,
                OrderName = $"Sample order {order}",
                OrderDate = date,
                TotalAmount = 990m * order,
                TotalDiscount = 10m * order,
                PaidAmount = 500m * order,
                TotalBalance = 490m * order,
                TotalExpenses = 20m * order,
                IsDeleted = false,
                CreatedBy = Person(0),
                UpdatedBy = Person(1),
                OrderTypeId = FakeLegacyRestore.FirstOrderTypeId,
                StatusId = FakeLegacyRestore.InProgressStatusId,
            },
            token);
        await harness.Restore.AddRowAsync(new FullOrderItemsRow { OrderItemId = id, OrderId = id, Description = "Sample shirt", Quantity = 1, Price = 1000m * order, CreatedBy = Person(2), CreatedDate = date, UpdatedBy = Person(3), UpdatedDate = date.AddDays(1) }, token);
        await harness.Restore.AddRowAsync(new FullPaymentsRow { PaymentId = id, OrderId = id, PaymentDate = date, Amount = 500m * order, IsDeleted = false, PaidTo = Person(4), CreatedBy = Person(1), UpdatedBy = Person(2), UpdatedDate = date.AddDays(1) }, token);
        await harness.Restore.AddRowAsync(new FullPaymentsRow { PaymentId = id + 100, OrderId = id, PaymentDate = date.AddDays(1), Amount = 5m * order, IsDeleted = true, PaidTo = Person(1), CreatedBy = Person(0), DeletedBy = Person(4) }, token);
        await harness.Restore.AddRowAsync(new FullDiscountsRow { OrderDiscountId = id, OrderId = id, Description = "Sample discount", Amount = 10m * order, DiscountedBy = Person(3), DiscountDate = date, UpdatedBy = Person(4), UpdateDate = date.AddDays(1) }, token);
        await harness.Restore.AddRowAsync(new FullExpensesRow { ExpenseId = id, OrderId = id, Description = "Sample cloth", Amount = 20m * order, SpentDate = date, PaidBy = Person(0), UpdatedBy = Person(3), UpdatedDate = date.AddDays(1) }, token);
        await harness.Restore.AddRowAsync(new FullExpensesRow { ExpenseId = id + 100, IsCompanyExpenses = true, Description = "Sample rent", Amount = 3m * order, SpentDate = date, PaidBy = Person(0), UpdatedBy = Person(2), UpdatedDate = date.AddDays(1) }, token);
    }

    private static string Name(ActorRef? person) => person?.Name ?? "nobody";

    private static Task SetOldRoleAsync(ToolHarness harness, string userId, string roleId) =>
        harness.Restore.ExecuteTestSqlAsync($"UPDATE [AspNetUserRoles] SET [RoleId] = '{roleId}' WHERE [UserId] = '{userId}'", TestContext.Current.CancellationToken);

    // No imported order has a photo, so the order reader never asks for an address.
    private sealed class NoImages : IImageDelivery
    {
        public PhotoUrls ForPhoto(string publicId, int width, int height) => throw new NotSupportedException();

        public CoverUrls ForCover(string publicId, int width, int height) => throw new NotSupportedException();

        public LinePhotoUrls ForLinePhoto(string publicId, int width, int height) => throw new NotSupportedException();

        public GalleryPhotoUrls ForGallery(string publicId, int width, int height) => throw new NotSupportedException();

        public ImageSource ForStrip(string publicId, int width, int height) => throw new NotSupportedException();

        public string ForShare(string publicId) => throw new NotSupportedException();

        public SharePreviewUrls ForSharePreview(string publicId) => throw new NotSupportedException();
    }
}
