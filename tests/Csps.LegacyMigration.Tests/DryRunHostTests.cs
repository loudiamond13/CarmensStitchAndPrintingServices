using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Csps.Application.Ports;
using Csps.Domain.Expenses;
using Csps.Domain.OrderLists;
using Csps.Domain.Orders;
using Csps.Infrastructure.Persistence;
using Csps.LegacyMigration.Hosting;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-53 (WR8-01, IN6-02): a dry run reads the target through a connection that refuses every write and keeps the inactive import stamp
/// scope. The proof that it writes nothing compares every column of every row of every table before and after, on a target that already
/// holds a staff order and a Garments entry, so an update is seen as well as an insert.
/// </summary>
public sealed class DryRunHostTests
{
    [Fact]
    public async Task ADryRunHostKeepsTheInactiveStampScopeAndARealRunHostTheActiveOne()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var dry = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "dry", dryRun: true);
            var real = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "real", dryRun: false);
            await using (dry)
            await using (real)
            {
                dry.GetRequiredService<IImportStampScope>().IsActive.ShouldBeFalse();
                real.GetRequiredService<IImportStampScope>().IsActive.ShouldBeTrue();
            }
        }
    }

    [Fact]
    public async Task ADryRunHostRefusesASaveAndARealRunHostAllowsIt()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var baseline = await ProductTypeCountAsync(harness);
            var dry = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "dry", dryRun: true);
            await using (dry)
            {
                var scope = dry.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    var context = scope.ServiceProvider.GetRequiredService<CspsDbContext>();
                    (await context.ProductTypes.AsNoTracking().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(baseline, "A read goes through.");
                    context.ProductTypes.Add(NewProductType("Dry"));

                    var refused = await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));
                    refused.InnerException.ShouldBeOfType<InvalidOperationException>().Message.ShouldContain("read-only");
                }
            }

            (await ProductTypeCountAsync(harness)).ShouldBe(baseline);

            var real = MigrationHost.Build(harness.Seams.LocalTargetConnection, TimeProvider.System, "real", dryRun: false);
            await using (real)
            {
                var scope = real.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    var context = scope.ServiceProvider.GetRequiredService<CspsDbContext>();
                    context.ProductTypes.Add(NewProductType("Real"));
                    await context.SaveChangesAsync(TestContext.Current.CancellationToken);
                }
            }

            (await ProductTypeCountAsync(harness)).ShouldBe(baseline + 1);
        }
    }

    [Fact]
    public async Task ADryRunLeavesEveryColumnOfEveryRowOfATargetWithRowsAsItWas()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await SeedAsync(harness);
            var before = await TargetSnapshot.TakeAsync(harness.Target);
            before["Order"].ShouldNotBe(TargetSnapshot.Empty, "The target holds a staff order.");
            before["ProductType"].ShouldNotBe(TargetSnapshot.Empty, "The target holds a Garments entry.");

            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            (await TargetSnapshot.TakeAsync(harness.Target)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task TheSnapshotSeesAnUpdateThatLeavesEveryRowCountAsItWas()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await SeedAsync(harness);
            var before = await TargetSnapshot.TakeAsync(harness.Target);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var token = TestContext.Current.CancellationToken;
                var type = await context.ProductTypes.SingleAsync(static entry => entry.Name == "Garments", token);
                type.Retire(new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero)).IsSuccess.ShouldBeTrue();
                await context.SaveChangesAsync(token);
            }

            var after = await TargetSnapshot.TakeAsync(harness.Target);
            after["ProductType"].ShouldNotBe(before["ProductType"]);
            after.Where(static pair => pair.Key != "ProductType" && !pair.Key.StartsWith("Audit", StringComparison.Ordinal)).ShouldAllBe(pair => before[pair.Key] == pair.Value);
        }
    }

    private static async Task SeedAsync(ToolHarness harness)
    {
        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var staff = await OrderSeeding.AddStaffAsync(harness.Target, "Zed", now);
        await OrderSeeding.AddAsync(harness.Target, new SeedOrder("ORD-2026-0001", OrderStatus.Pending), staff, now);
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            context.ProductTypes.Add(NewProductType("Garments"));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    private static ProductType NewProductType(string name) =>
        ProductType.Create(name, CategoryTones.Info, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)).Value;

    private static async Task<int> ProductTypeCountAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.ProductTypes.AsNoTracking().CountAsync(TestContext.Current.CancellationToken);
        }
    }
}

/// <summary>A hash of every column of every row of every table of the target, by entity type, with soft-deleted rows included.</summary>
internal static class TargetSnapshot
{
    /// <summary>The hash of a table with no rows.</summary>
    public static readonly string Empty = Hash([]);

    /// <summary>Reads every entity type that has its own table and key.</summary>
    /// <param name="target">The target database.</param>
    /// <returns>The hash of each entity type, by its short name.</returns>
    public static async Task<IReadOnlyDictionary<string, string>> TakeAsync(CspsDatabase target)
    {
        var context = target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var method = typeof(TargetSnapshot).GetMethod(nameof(HashOfAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
            foreach (var type in context.Model.GetEntityTypes().Where(static type => !type.IsOwned() && type.BaseType is null && type.FindPrimaryKey() is not null && !type.HasSharedClrType))
            {
                var task = (Task<string>)method.MakeGenericMethod(type.ClrType).Invoke(null, [context, TestContext.Current.CancellationToken])!;
                result[type.ClrType.Name] = await task;
            }

            return result;
        }
    }

    private static async Task<string> HashOfAsync<T>(CspsDbContext context, CancellationToken cancellationToken)
        where T : class
    {
        var rows = await context.Set<T>().IgnoreQueryFilters().ToListAsync(cancellationToken).ConfigureAwait(false);
        return Hash(rows.Select(row => string.Join('|', context.Entry(row).Properties.Select(static property => Text(property.CurrentValue)))));
    }

    private static string Text(object? value) => value switch
    {
        null => "~",
        byte[] bytes => Convert.ToBase64String(bytes),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "~",
    };

    private static string Hash(IEnumerable<string> lines) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines.Order(StringComparer.Ordinal)))));
}
