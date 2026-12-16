using Csps.Domain.Expenses;
using Csps.Domain.OrderLists;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The reconciler (MIG-07, 16 D-14): it reads the legacy restore and the target fresh and compares them. Most facts run on in-memory snapshots
/// of both sides; a few run the whole chain over the fake restore and a migrated throwaway target.
/// </summary>
public sealed class ReconcilerTests
{
    [Fact]
    public async Task AfterAnImportTheReconcilerPassesOnEqualCounts()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await MakeTheFakeRestoreConsistentAsync(harness);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var outcome = await ReconcileAsync(harness);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, outcome.Result.SummaryLines()));
            Counts(outcome.Result, ReconcileEntity.Orders).ShouldBe((3, 3));
            Counts(outcome.Result, ReconcileEntity.OrderItems).ShouldBe((4, 4));
            Counts(outcome.Result, ReconcileEntity.Payments).ShouldBe((3, 2));
            Counts(outcome.Result, ReconcileEntity.Discounts).ShouldBe((2, 2));
            Counts(outcome.Result, ReconcileEntity.OrderExpenses).ShouldBe((2, 2));
            Counts(outcome.Result, ReconcileEntity.CompanyExpenses).ShouldBe((1, 1));
        }
    }

    [Fact]
    public async Task AnEmptyRestoreAndAnEmptyTargetReconcileWithEveryCountZero()
    {
        var restore = await CspsDatabase.CreateEmptyAsync(150);
        await using (restore)
        {
            var editor = LegacyEditor.Open(restore.ConnectionString);
            await using (editor.ConfigureAwait(false))
            {
                await editor.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            }

            var target = await CspsDatabase.CreateAsync();
            await using (target)
            {
                var outcome = await ReconcileCommand.RunAsync(new ReconcileRequest(restore.ConnectionString, target.ConnectionString, null, null), TestContext.Current.CancellationToken);

                outcome.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, outcome.Result.SummaryLines()));
                outcome.Result.Entities.ShouldAllBe(static line => line.Legacy == 0 && line.Csps == 0 && line.Unexplained == 0);
            }
        }
    }

    [Fact]
    public async Task TheTargetContextRefusesAnAddedEntityAndANonSelectCommand()
    {
        var target = await CspsDatabase.CreateAsync();
        await using (target)
        {
            var token = TestContext.Current.CancellationToken;
            var read = await TargetReadContext.OpenAsync(target.ConnectionString, token);
            await using (read.ConfigureAwait(false))
            {
                var type = ProductType.Create("Refused", CategoryTones.Neutral, DateTimeOffset.UnixEpoch).Value;
                read.Context.ProductTypes.Add(type);

                var save = await Should.ThrowAsync<DbUpdateException>(() => read.Context.SaveChangesAsync(token));
                save.InnerException.ShouldBeOfType<InvalidOperationException>();
                await Should.ThrowAsync<InvalidOperationException>(() => read.Context.ProductTypes.ExecuteDeleteAsync(token));
            }

            var check = target.CreateContext();
            await using (check.ConfigureAwait(false))
            {
                (await check.ProductTypes.AnyAsync(row => row.Name == "Refused", token)).ShouldBeFalse();
                (await check.ProductTypes.CountAsync(token)).ShouldBe(6);
            }
        }
    }

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness) =>
        ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken);

    private static (int Legacy, int Csps) Counts(ReconciliationResult result, string entity)
    {
        var line = result.Entities.Single(candidate => candidate.Entity == entity);
        return (line.Legacy, line.Csps);
    }

    // The standard fake stores the subtotal as the total of orders 1 and 2 and gives order 2 the second order type. A real import never
    // sees that, so tests that need a consistent restore fix it here, through EF, before the import.
    private static async Task MakeTheFakeRestoreConsistentAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var editor = LegacyEditor.Open(harness.Restore.ConnectionString);
        await using (editor.ConfigureAwait(false))
        {
            var orders = await editor.Set<FullOrdersRow>().Where(static row => row.OrderId == FakeLegacyRestore.CompletedOrderId || row.OrderId == FakeLegacyRestore.InProgressOrderId).ToListAsync(token);
            foreach (var order in orders)
            {
                if (order.OrderId == FakeLegacyRestore.CompletedOrderId)
                {
                    order.TotalAmount = 1600m;
                }
                else
                {
                    order.TotalAmount = 550m;
                    order.OrderTypeId = FakeLegacyRestore.FirstOrderTypeId;
                }
            }

            await editor.SaveChangesAsync(token);
        }
    }

    /// <summary>A test-only context over the full legacy model that can save.</summary>
    private sealed class LegacyEditor(DbContextOptions<LegacyEditor> options) : DbContext(options)
    {
        public static LegacyEditor Open(string connectionString) => new(new DbContextOptionsBuilder<LegacyEditor>().UseSqlServer(connectionString).Options);

        protected override void OnModelCreating(ModelBuilder modelBuilder) => LegacyFullModel.Configure(modelBuilder);
    }
}
