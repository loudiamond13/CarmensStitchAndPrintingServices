#if DEBUG
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Domain.Common;
using Csps.Domain.Identity;
using Csps.Domain.Orders;
using Csps.Server.IntegrationTests.Auth;
using Csps.Server.IntegrationTests.Http;
using Csps.Testing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Csps.Server.IntegrationTests.Orders;

/// <summary>
/// ORD-21, ORD-14: a legacy order comes in as it was, with exact figures, and the numbers after it never collide. The Testing host
/// cannot start in a Release build (no email sink), so the whole class is Debug only, as the other Testing host classes are.
/// </summary>
public sealed class ImportOrderEndToEndTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private static readonly DateTimeOffset Start = new(2026, 10, 28, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task TheLegacyOrd0148ImportsVerbatimWithTheExactFiguresAndTheNextNewOrderIsOrd0149()
    {
        await using var rig = await Rig.StartAsync(database, Start);

        var imported = await rig.ImportAsync(Ord0148(rig.Today));

        imported.IsSuccess.ShouldBeTrue(imported.IsFailure ? imported.Error.Message : null);
        var read = await OrderFixtures.ReadDetailAsync(rig.Client, rig.Admin.AccessToken, imported.Value);
        read.GetProperty("number").GetString().ShouldBe("ORD-2026-0148");
        read.GetProperty("status").GetString().ShouldBe("production");
        var totals = read.GetProperty("totals");
        totals.GetProperty("subtotal").GetDecimal().ShouldBe(22450.00m);
        totals.GetProperty("discount").GetDecimal().ShouldBe(1122.50m);
        totals.GetProperty("total").GetDecimal().ShouldBe(21327.50m);
        totals.GetProperty("paid").GetDecimal().ShouldBe(12000.00m);
        totals.GetProperty("balance").GetDecimal().ShouldBe(9327.50m);
        totals.GetProperty("expenses").GetDecimal().ShouldBe(6065.00m);
        totals.GetProperty("profit").GetDecimal().ShouldBe(15262.50m);
        read.GetProperty("items").GetArrayLength().ShouldBe(5);
        var payments = read.GetProperty("payments").EnumerateArray().ToList();
        payments.Count.ShouldBe(2);
        payments.ShouldAllBe(payment => payment.GetProperty("receivedBy").GetProperty("name").GetString() == "Legacy / unassigned");
        read.GetProperty("expenses").GetArrayLength().ShouldBe(3);

        var created = await OrderFixtures.CreateAsync(rig.Client, rig.Admin.AccessToken, OrderFixtures.ValidBody(OrderFixtures.BasketballId, rig.Today));

        created.GetProperty("number").GetString().ShouldBe("ORD-2026-0149");
    }

    [Fact]
    public async Task ImportingTheSameNumberTwiceIsA422AndLeavesOneRow()
    {
        await using var rig = await Rig.StartAsync(database, Start);
        (await rig.ImportAsync(Ord0148(rig.Today))).IsSuccess.ShouldBeTrue();

        var second = await rig.ImportAsync(Ord0148(rig.Today));

        second.IsFailure.ShouldBeTrue();
        second.Error.Kind.ShouldBe(ErrorKind.BusinessRule);
        second.Error.Code.ShouldBe("orders.number-taken");
        second.Error.Message.ShouldBe("This order number is already used.");
        await using var context = database.CreateContext();
        (await context.Orders.IgnoreQueryFilters().CountAsync(order => order.Number == "ORD-2026-0148", TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task ALegacyNumberThatIsNotOrdYearNumberChangesNoCounter()
    {
        await using var rig = await Rig.StartAsync(database, Start);
        (await rig.ImportAsync(Ord0148(rig.Today))).IsSuccess.ShouldBeTrue();

        var legacy = await rig.ImportAsync(Ord0148(rig.Today) with { Number = "LEG-0042" });

        legacy.IsSuccess.ShouldBeTrue();
        var read = await OrderFixtures.ReadDetailAsync(rig.Client, rig.Admin.AccessToken, legacy.Value);
        read.GetProperty("number").GetString().ShouldBe("LEG-0042");
        await using var context = database.CreateContext();
        var counters = await context.OrderNumberCounters.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
        counters.Select(counter => (counter.Year, counter.LastValue)).ToList().ShouldBe([(2026, 148)]);
    }

    [Fact]
    public async Task AnOverpaidLegacyOrderKeepsEveryPaymentAndReadsTheMatchingCustomerCredit()
    {
        await using var rig = await Rig.StartAsync(database, Start);
        var snapshot = Ord0148(rig.Today) with
        {
            Payments = [.. Ord0148(rig.Today).Payments, new NewOrderPayment(rig.Today, 10000.00m, OrderFixtures.CashId, null, null, LegacyHolder.Id)],
        };

        var imported = await rig.ImportAsync(snapshot);

        imported.IsSuccess.ShouldBeTrue();
        var read = await OrderFixtures.ReadDetailAsync(rig.Client, rig.Admin.AccessToken, imported.Value);
        var totals = read.GetProperty("totals");
        totals.GetProperty("paid").GetDecimal().ShouldBe(22000.00m);
        totals.GetProperty("balance").GetDecimal().ShouldBe(-672.50m);
        totals.GetProperty("customerCredit").GetDecimal().ShouldBe(672.50m);
        read.GetProperty("payments").GetArrayLength().ShouldBe(3);
    }

    [Fact]
    public async Task ACompletedLegacyOrderWithABalanceStaysCompletedAndLockedUntilItIsReopened()
    {
        await using var rig = await Rig.StartAsync(database, Start);
        var imported = await rig.ImportAsync(Ord0148(rig.Today) with { Number = "ORD-2026-0160", Status = OrderStatus.Completed, StatusHistory = [] });
        imported.IsSuccess.ShouldBeTrue();
        var read = await OrderFixtures.ReadDetailAsync(rig.Client, rig.Admin.AccessToken, imported.Value);
        read.GetProperty("status").GetString().ShouldBe("completed");
        read.GetProperty("totals").GetProperty("balance").GetDecimal().ShouldBe(9327.50m);

        using var locked = await OrderFixtures.AddItemAsync(rig.Client, rig.Admin.AccessToken, imported.Value, OrderFixtures.ItemBody(OrderFixtures.PoloId, read.GetProperty("version").GetString()));

        locked.StatusCode.ShouldBe(System.Net.HttpStatusCode.UnprocessableEntity);
        var problem = await ProblemJson.ReadAsync(locked, TestContext.Current.CancellationToken);
        problem.GetProperty("code").GetString().ShouldBe("orders.locked");
        var reopened = await OrderFixtures.ChangeStatusAndReadAsync(rig.Client, rig.Admin.AccessToken, imported.Value, "pending");
        var added = await OrderFixtures.AddItemAndReadAsync(rig.Client, rig.Admin.AccessToken, reopened, OrderFixtures.PoloId);
        added.GetProperty("items").GetArrayLength().ShouldBe(6);
    }

    [Fact]
    public async Task AnImportWritesNoAuditEntry()
    {
        await using var rig = await Rig.StartAsync(database, Start);
        await using var before = database.CreateContext();
        var entriesBefore = await before.AuditLog.AsNoTracking().CountAsync(TestContext.Current.CancellationToken);

        var imported = await rig.ImportAsync(Ord0148(rig.Today));

        imported.IsSuccess.ShouldBeTrue();
        await using var after = database.CreateContext();
        (await after.AuditLog.AsNoTracking().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(entriesBefore);
        (await after.AuditLog.AsNoTracking().CountAsync(entry => entry.TargetId == imported.Value.ToString("D"), TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task AnUnknownStampPersonIsA400BeforeTheSaveAndNothingIsWritten()
    {
        await using var rig = await Rig.StartAsync(database, Start);
        var unknown = Guid.Parse("c0de0b13-72a4-4f58-8c1d-3a5b7e9f0c26");
        var snapshot = Stamped(Ord0148(rig.Today), unknown);

        var result = await rig.ImportAsync(snapshot);

        result.IsFailure.ShouldBeTrue();
        result.Error.Kind.ShouldBe(ErrorKind.Validation);
        result.Error.Code.ShouldBe("orders.invalid-request");
        var fields = result.Error.FieldErrors.ShouldNotBeNull();
        fields.Keys.ShouldBe(["attribution.createdById"]);
        fields["attribution.createdById"].ShouldBe([ImportedAttribution.PersonNotFound]);
        await using var context = database.CreateContext();
        (await context.Orders.IgnoreQueryFilters().CountAsync(order => order.Number == "ORD-2026-0148", TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    // One stamp for the order and one for each part, so the shape is valid; only the order's creator is the given person.
    private static OrderImportSnapshot Stamped(OrderImportSnapshot snapshot, Guid orderCreator)
    {
        var created = Start.AddYears(-1);
        ImportedAttribution Part() => new(LegacyHolder.Id, created, null, null);
        return snapshot with
        {
            Attribution = new ImportedAttribution(orderCreator, created, null, null),
            ItemAttributions = [.. snapshot.Items.Select(_ => Part())],
            DiscountAttributions = [.. snapshot.Discounts.Select(_ => Part())],
            PaymentAttributions = [.. snapshot.Payments.Select(_ => Part())],
            RefundAttributions = [.. snapshot.Refunds.Select(_ => Part())],
            ExpenseAttributions = [.. snapshot.Expenses.Select(_ => Part())],
        };
    }

    /// <summary>The legacy ORD-2026-0148 as import data: five lines, the 5% league discount, two payments and three expenses, all held by the Legacy holder.</summary>
    internal static OrderImportSnapshot Ord0148(DateOnly today) => new(
        "ORD-2026-0148",
        new OrderDetails("Juan Dela Cruz", "Brgy. San Roque Ballers", "0917 123 4567", "juan.dc@example.com", null, today.AddDays(-10), today.AddDays(4), null),
        OrderStatus.InProduction,
        [
            new NewOrderItem(OrderFixtures.BasketballId, "Jersey top", "S-XL", 15, 650.00m),
            new NewOrderItem(OrderFixtures.BasketballId, "Jersey shorts", "S-XL", 15, 300.00m),
            new NewOrderItem(OrderFixtures.PoloId, "Coach polo", "L", 2, 550.00m),
            new NewOrderItem(OrderFixtures.LongSleevesId, "Warm-up long sleeves", "M-XL", 15, 420.00m),
            new NewOrderItem(OrderFixtures.CustomDesignId, "Team banner", null, 1, 800.00m),
        ])
    {
        Discounts = [new NewOrderDiscount(DiscountKind.Percentage, 5m, "Barangay league discount")],
        Payments =
        [
            new NewOrderPayment(today.AddDays(-3), 10000.00m, OrderFixtures.GCashId, "9012 345 678901", "50% downpayment", LegacyHolder.Id),
            new NewOrderPayment(today.AddDays(-1), 2000.00m, OrderFixtures.CashId, null, "For 2 added coach polos", LegacyHolder.Id),
        ],
        Expenses =
        [
            new NewOrderExpense(today.AddDays(-6), 3825.00m, OrderFixtures.FabricId, "Dri-fit mesh, 45 yds", LegacyHolder.Id),
            new NewOrderExpense(today.AddDays(-5), 1640.00m, OrderFixtures.InkAndPaperId, "Sublimation ink + transfer paper", LegacyHolder.Id),
            new NewOrderExpense(today.AddDays(-3), 600.00m, OrderFixtures.OutsourcingId, "Embroidery, coach polos", LegacyHolder.Id),
        ],
        StatusHistory = [new ImportedStatusChange(null, OrderStatus.InProduction, null, Start.AddDays(-9))],
    };

    // A host whose clock is pinned, with an Admin signed in and the import handler resolved from its own scope.
    private sealed class Rig : IAsyncDisposable
    {
        private readonly CspsApiFactory _baseFactory;
        private readonly WebApplicationFactory<Program> _factory;

        private Rig(CspsApiFactory baseFactory, WebApplicationFactory<Program> factory, StartedSession admin, DateOnly today)
        {
            _baseFactory = baseFactory;
            _factory = factory;
            Client = factory.CreateClient();
            Admin = admin;
            Today = today;
        }

        public HttpClient Client { get; }

        public StartedSession Admin { get; }

        public DateOnly Today { get; }

        public static async Task<Rig> StartAsync(CspsDatabase database, DateTimeOffset start)
        {
            await database.ResetAsync();
            var baseFactory = CspsApiFactory.ForDatabase(database.ConnectionString);
            WebApplicationFactory<Program>? factory = null;
            try
            {
                var clock = new FakeTimeProvider(start);

                // The bearer check reads the wall clock; judge a token's lifetime by the test clock instead.
                factory = AuthClient.WithClock(baseFactory, clock).WithWebHostBuilder(builder => builder.ConfigureTestServices(
                    services =>
                    {
                        // The rig registers the handler itself, so it never depends on a Debug-only host registration.
                        services.TryAddScoped<ImportOrderHandler>();
                        services.PostConfigureAll<JwtBearerOptions>(options =>
                            options.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, parameters) =>
                            {
                                var now = clock.GetUtcNow().UtcDateTime;
                                return (notBefore is null || now + parameters.ClockSkew >= notBefore) && (expires is null || now - parameters.ClockSkew <= expires);
                            });
                    }));
                var admin = await TestSessions.StartAsync(factory, Roles.Admin);
                var scope = factory.Services.CreateAsyncScope();
                await using (scope)
                {
                    var calendar = scope.ServiceProvider.GetRequiredService<IBusinessCalendar>();
                    var today = (await calendar.GetClockAsync(TestContext.Current.CancellationToken)).Today;
                    return new Rig(baseFactory, factory, admin, today);
                }
            }
            catch
            {
                if (factory is not null)
                {
                    await factory.DisposeAsync();
                }

                await baseFactory.DisposeAsync();
                throw;
            }
        }

        public async Task<Result<Guid>> ImportAsync(OrderImportSnapshot snapshot, OrderImportRules? rules = null)
        {
            var scope = _factory.Services.CreateAsyncScope();
            await using (scope)
            {
                var handler = scope.ServiceProvider.GetRequiredService<ImportOrderHandler>();
                return await handler.HandleAsync(snapshot, rules ?? OrderImportRules.Default, TestContext.Current.CancellationToken);
            }
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _factory.DisposeAsync();
            await _baseFactory.DisposeAsync();
        }
    }
}
#endif
