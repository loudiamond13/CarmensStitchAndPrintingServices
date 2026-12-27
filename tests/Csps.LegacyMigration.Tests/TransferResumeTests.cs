using System.Data.Common;
using System.Globalization;
using Csps.Application.Common;
using Csps.Application.Money;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Domain.Auditing;
using Csps.Domain.Common;
using Csps.Domain.Money;
using Csps.Infrastructure.Persistence;
using Csps.Legacy.Shared.Mapping;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>17 D-36, D-38: whatever point a run stopped at, the runs after it leave each old money transfer in the target once. Made-up people only.</summary>
public sealed class TransferResumeTests
{
    private const string Full = "This database already holds the full legacy import.";
    private const string PartlyThere = "Some of the old money transfers are in this database, but not all of them as they were imported. No transfer was added. Ask for help before running it again.";

    [Fact]
    public async Task ARunThatBreaksWhileSavingTheTransfersLeavesNoneAndTheNextRunSavesEachOnce()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var broken = await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import");

            broken.ExitCode.ShouldBe(Program.Failed);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 0));
            (await EntriesAsync(harness)).ShouldBeEmpty();

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Money transfers: 2 would be imported, 0 skipped.");

            var finished = await harness.RunAsync("import");

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            (await EntriesAsync(harness)).ShouldHaveSingleItem()["transfers"].ShouldBe(2);

            var third = await harness.ImportAsync();

            third.ExitCode.ShouldBe(Program.Refused);
            third.Error.Trim().ShouldBe(Full);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            (await EntriesAsync(harness)).Count.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ATransferDeletedInTheAppStillCountsAsThere()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var row = (await RowsAsync(harness))[0];
            await DeleteInTheAppAsync(harness, row);

            var again = await harness.ImportAsync();

            again.ExitCode.ShouldBe(Program.Refused);
            again.Error.Trim().ShouldBe(Full);
            var rows = await RowsAsync(harness);
            rows.Count.ShouldBe(2);
            rows[0].Id.ShouldBe(row.Id);
            rows[0].DeletedAtUtc.ShouldNotBeNull();
            rows[0].UpdatedAtUtc.ShouldNotBeNull();
            rows[1].DeletedAtUtc.ShouldBeNull();
        }
    }

    [Fact]
    public async Task ATransferRemovedForGoodStopsTheDryRunAndTheImportBeforeAnythingIsWritten()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await RemoveForGoodInTheAppAsync(harness, (await RowsAsync(harness))[0]);
            await DeleteTheCompanyExpenseAsync(harness);

            foreach (var run in new[] { await harness.DryRunAsync(), await harness.RunAsync("import") })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Output.ShouldBeEmpty();
                run.Error.Trim().ShouldBe(PartlyThere);
            }

            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
            (await TargetAsync(harness)).ShouldBe(new Target(3, 0, 1));
            (await EntriesAsync(harness)).Count.ShouldBe(1);
        }
    }

    [Fact]
    public async Task WhenEveryOldTransferWasRemovedForGoodAnImportBringsEachBackOnce()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            foreach (var row in await RowsAsync(harness))
            {
                await RemoveForGoodInTheAppAsync(harness, row);
            }

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Money transfers: 2 would be imported, 0 skipped.");
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 0));

            var run = await harness.RunAsync("import");

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
        }
    }

    [Fact]
    public async Task ATransferThatArrivesBeforeTheFreshReadStopsTheRunWithNothingWritten()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { AfterPrepare = () => PlantAsync(harness, 1) }, "import");

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(PartlyThere);
            (await TargetAsync(harness)).ShouldBe(new Target(0, 0, 1));
        }
    }

    [Fact]
    public async Task SomeTransfersFoundOnlyInsideTheWriteFailTheRunAndNoneIsAdded()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { BeforeFirstSave = () => PlantAsync(harness, 1) }, "import");

            run.ExitCode.ShouldBe(Program.Failed);
            run.Error.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ShouldBe([PartlyThere, RunLog.EntryNotSaved]);
            run.Output.ShouldNotContain("Money transfers:");
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 1));
            (await EntriesAsync(harness)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ARunThatSavedNothingBeforeItMetSomeTransfersReportsNoLostEntry()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);
            (await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import")).ExitCode.ShouldBe(Program.Failed);
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { BeforeFirstSave = () => PlantAsync(harness, 1) }, "import");

            run.ExitCode.ShouldBe(Program.Failed);
            run.Error.Trim().ShouldBe(PartlyThere);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 1));
        }
    }

    [Fact]
    public async Task EveryTransferFoundOnlyInsideTheWriteIsSkippedAndTheLostEntryIsReported()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { BeforeFirstSave = () => PlantAsync(harness, 2) }, "import");

            run.ExitCode.ShouldBe(Program.Failed);
            run.Output.ShouldContain("Money transfers: 0 imported, 2 skipped.");
            run.Error.Trim().ShouldBe(RunLog.EntryNotSaved);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            (await harness.ImportAsync()).Error.Trim().ShouldBe(Full);
            (await TargetAsync(harness)).Transfers.ShouldBe(2);
        }
    }

    [Fact]
    public async Task TwoRunsThatSaveTheTransfersAtTheSameTimeSaveEachOnce()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            var rows = await OldTransfersAsync(harness);
            var inside = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var goOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var first = SaveAsync(harness, rows, () =>
            {
                inside.SetResult();
                return goOn.Task;
            });
            await inside.Task.WaitAsync(TimeSpan.FromSeconds(30), token);
            var atTheLock = new StaffMoneyLockSignal();
            var second = SaveAsync(harness, rows, static () => Task.CompletedTask, atTheLock);
            var asked = await Task.WhenAny(atTheLock.Asked, Task.Delay(TimeSpan.FromSeconds(10), token)) == atTheLock.Asked;
            var waits = !second.IsCompleted;
            goOn.SetResult();

            asked.ShouldBeTrue("The second run must ask for the staff money lock while the first one holds it.");
            waits.ShouldBeTrue("The second run must wait for the lock.");
            (await first).ShouldBe(new ImportCounts(2, 0));
            (await second).ShouldBe(new ImportCounts(0, 2));
            (await TargetAsync(harness)).Transfers.ShouldBe(2);
            (await EntriesAsync(harness)).Count.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ATimeWithAFractionAndAnUpdaterAreFoundAgain()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            await harness.Restore.ExecuteTestSqlAsync(
                $"UPDATE [MoneyTransfers] SET [TransferDate] = '2025-05-01T10:00:00.123', [UpdatedBy] = '{FakeLegacyRestore.AdminUserName}', [UpdatedDate] = '2025-05-03T08:15:30.657' WHERE [MoneyTransfersId] = 1",
                TestContext.Current.CancellationToken);
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var again = await harness.ImportAsync();

            again.ExitCode.ShouldBe(Program.Refused);
            again.Error.Trim().ShouldBe(Full);
            (await TargetAsync(harness)).Transfers.ShouldBe(2);
        }
    }

    // The old person now resolves to another account, so the rows in the target name another creator than the plan does.
    [Fact]
    public async Task AnOldPersonWhoGotAnotherAccountAfterTheImportDoesNotDoubleTheTransfers()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            foreach (var email in new[] { FakeLegacyRestore.AdminUserName, FakeLegacyRestore.CompanyUserName })
            {
                await RenameAccountAsync(harness, email, "moved-" + email);
                await TransferPeople.AddStaffAsync(harness, email, Roles.Admin);
            }

            foreach (var run in new[] { await harness.DryRunAsync(), await harness.RunAsync("import") })
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBe(PartlyThere);
            }

            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
        }
    }

    [Fact]
    public async Task ADryRunCountsTheTransfersThatAreThereAsSkipped()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
            dry.Output.ShouldContain("Money transfers: 0 would be imported, 2 skipped.");
        }
    }

    [Fact]
    public async Task ARunThatStopsAfterOneOrderSavesNoTransferAndTheNextRunSavesEachOnce()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync("--stop-after-orders", "1")).ExitCode.ShouldBe(Program.Succeeded);

            (await TargetAsync(harness)).ShouldBe(new Target(1, 0, 0));
            (await EntriesAsync(harness)).ShouldHaveSingleItem()["transfers"].ShouldBe(0);

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            var entries = await EntriesAsync(harness);
            entries.Count.ShouldBe(2);
            Saved(entries[1]).ShouldBe(new Target(2, 1, 2));
        }
    }

    [Fact]
    public async Task ARunWithOnlyTheTransfersLeftSavesThemWithOneEntry()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.DryRunAsync()).ExitCode.ShouldBe(Program.Succeeded);
            (await harness.RunWithSeamsOnReadOnlyRestoreAsync(FailingAuditSave(harness), "import")).ExitCode.ShouldBe(Program.Failed);

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            finished.Output.ShouldContain("Money transfers: 2 imported, 0 skipped.");
            Saved((await EntriesAsync(harness)).ShouldHaveSingleItem()).ShouldBe(new Target(0, 0, 2));
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
        }
    }

    [Fact]
    public async Task ARunWithOnlyAnExpenseLeftClosesWithNoTransfer()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await DeleteTheCompanyExpenseAsync(harness);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Money transfers: 0 imported, 2 skipped.");
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            var entries = await EntriesAsync(harness);
            entries.Count.ShouldBe(2);
            Saved(entries[1]).ShouldBe(new Target(0, 1, 0));
        }
    }

    [Fact]
    public async Task ARunWithOnlyAnOrderLeftClosesWithNoTransfer()
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await DeleteTheLastOrderAsync(harness);

            var run = await harness.ImportAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            run.Output.ShouldContain("Money transfers: 0 imported, 2 skipped.");
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            var entries = await EntriesAsync(harness);
            entries.Count.ShouldBe(2);
            Saved(entries[1]).ShouldBe(new Target(1, 0, 0));
        }
    }

    /// <summary>Stops a run at each point, then runs it twice more: the transfers are there once after the second run and after the third.</summary>
    /// <param name="point">Where the first run stops.</param>
    /// <param name="orders">The orders it leaves.</param>
    /// <param name="expenses">The company expenses it leaves.</param>
    /// <param name="transfers">The transfers it leaves.</param>
    /// <param name="entries">The closing entries it leaves.</param>
    /// <returns>A task that completes when the runs are checked.</returns>
    [Theory]
    [InlineData("before the first order", 0, 0, 0, 0)]
    [InlineData("at the stop limit", 2, 0, 0, 1)]
    [InlineData("cancelled between the company expenses and the transfers", 3, 1, 0, 0)]
    [InlineData("cancelled while saving the transfers", 3, 1, 0, 0)]
    [InlineData("after the end", 3, 1, 2, 1)]
    public async Task WhereverARunStopsTheNextRunsLeaveEachTransferOnce(string point, int orders, int expenses, int transfers, int entries)
    {
        var harness = await CreateAsync();
        await using (harness)
        {
            var stopped = await StopAtAsync(harness, point);

            stopped.ShouldBe(entries == 1 ? Program.Succeeded : Program.Failed);
            (await TargetAsync(harness)).ShouldBe(new Target(orders, expenses, transfers));
            (await EntriesAsync(harness)).Count.ShouldBe(entries);

            var second = await harness.ImportAsync();

            second.ExitCode.ShouldBe(transfers == 0 ? Program.Succeeded : Program.Refused, second.Error);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));

            var third = await harness.ImportAsync();

            third.ExitCode.ShouldBe(Program.Refused);
            third.Error.Trim().ShouldBe(Full);
            (await TargetAsync(harness)).ShouldBe(new Target(3, 1, 2));
            (await EntriesAsync(harness)).Sum(static entry => entry["transfers"]).ShouldBe(2);
        }
    }

    // Runs an import that stops at the point and gives its exit code.
    private static async Task<int> StopAtAsync(ToolHarness harness, string point)
    {
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        await harness.PrepareRealRunAsync();
        var seams = point switch
        {
            "before the first order" => harness.Seams with { BeforeFirstSave = static () => throw new InvalidOperationException("The test stopped the run.") },
            "at the stop limit" => harness.Seams with { StopAfterOrders = 2 },
            "cancelled while saving the transfers" => harness.Seams with { BeforeAuditSave = cancel.CancelAsync },
            _ => harness.Seams,
        };
        var cancelAfter = point == "cancelled between the company expenses and the transfers" ? "Company expenses:" : null;
        using var output = new CancellingWriter(cancelAfter, cancel);
        using var error = new StringWriter();
        return await Program.RunAsync(["import"], seams, output, error, cancel.Token);
    }

    // Tells when a run sends the command that takes the staff money lock. Only that command names the lock.
    private sealed class StaffMoneyLockSignal : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Asked => _asked.Task;

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (command.Parameters.Cast<DbParameter>().Any(static parameter => Equals(parameter.Value, "staff-money")))
            {
                _asked.TrySetResult();
            }

            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    // Cancels the run right after it printed a line.
    private sealed class CancellingWriter(string? after, CancellationTokenSource cancel) : StringWriter(CultureInfo.InvariantCulture)
    {
        public override async Task WriteLineAsync(string? value)
        {
            await base.WriteLineAsync(value);
            if (after is not null && value is not null && value.StartsWith(after, StringComparison.Ordinal))
            {
                await cancel.CancelAsync();
            }
        }
    }

    // A harness with the two fake transfers and an account for each of their people.
    internal static async Task<ToolHarness> CreateAsync()
    {
        var harness = await TransferPeople.CreateHarnessAsync();
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.AdminUserName, Roles.Admin);
        await TransferPeople.AddStaffAsync(harness, FakeLegacyRestore.CompanyUserName, Roles.Admin);
        return harness;
    }

    private static MigrationSeams FailingAuditSave(ToolHarness harness) =>
        harness.Seams with { BeforeAuditSave = static () => throw new InvalidOperationException("The audit save was refused by the test.") };

    // The app's own delete, with the real stamps of a save.
    private static Task DeleteInTheAppAsync(ToolHarness harness, MoneyTransfer row) =>
        InAppAsync(harness, async (services, token) =>
            (await ActivatorUtilities.CreateInstance<DeleteMoneyTransferHandler>(services).HandleAsync(row.Id, RowVersions.ToText(row.RowVersion), token)).IsSuccess.ShouldBeTrue());

    private static async Task RemoveForGoodInTheAppAsync(ToolHarness harness, MoneyTransfer row)
    {
        await DeleteInTheAppAsync(harness, row);
        await InAppAsync(harness, async (services, token) =>
            (await ActivatorUtilities.CreateInstance<RemoveMoneyTransferHandler>(services).HandleAsync(row.Id, token)).IsSuccess.ShouldBeTrue());
    }

    // Puts the first of the old transfers into the target, as an import would.
    internal static async Task PlantAsync(ToolHarness harness, int count)
    {
        var rows = await OldTransfersAsync(harness);
        await InAppAsync(harness, async (services, token) =>
        {
            var context = services.GetRequiredService<CspsDbContext>();
            foreach (var row in rows.Take(count).Select(static mapped => mapped.Import!))
            {
                context.MoneyTransfers.Add(MoneyTransfer.Import(row.FromUserId, row.ToUserId, row.Amount, row.TransferDate, null, row.Attribution, TimeProvider.System.GetUtcNow()).Value);
            }

            await context.SaveChangesAsync(token);
        });
    }

    // The two fake transfers as the plan maps them.
    private static async Task<IReadOnlyList<MappedMoneyTransfer>> OldTransfersAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var first = await context.Users.Where(static user => user.Email == FakeLegacyRestore.AdminUserName).Select(static user => user.Id).SingleAsync(token);
            var second = await context.Users.Where(static user => user.Email == FakeLegacyRestore.CompanyUserName).Select(static user => user.Id).SingleAsync(token);
            return
            [
                new MappedMoneyTransfer(1, new MoneyTransferImport(1, first, second, 500m, new DateOnly(2025, 5, 1), new ImportedAttribution(first, new DateTimeOffset(2025, 5, 1, 10, 0, 0, TimeSpan.Zero), null, null)), [], []),
                new MappedMoneyTransfer(2, new MoneyTransferImport(2, second, first, 125.5m, new DateOnly(2025, 5, 2), new ImportedAttribution(second, new DateTimeOffset(2025, 5, 2, 11, 30, 0, TimeSpan.Zero), null, null)), [], []),
            ];
        }
    }

    // The transfer step of one run, with its own services and closing entry.
    private static async Task<ImportCounts> SaveAsync(ToolHarness harness, IReadOnlyList<MappedMoneyTransfer> rows, Func<Task> beforeEntry, IInterceptor? watch = null)
    {
        var closing = new ClosingEntry(null, null, true, static (saved, expenses, transfers) => new RunCounts(saved.Count, 0, 0, 0, 0, expenses, transfers, 0, 0), TimeProvider.System.GetUtcNow(), beforeEntry);
        var provider = MigrationHost.Build(harness.Target.ConnectionString, TimeProvider.System, Guid.NewGuid().ToString("N"), dryRun: false, services =>
        {
            if (watch is not null)
            {
                services.ConfigureDbContext<CspsDbContext>(options => options.AddInterceptors(watch));
            }
        });
        await using (provider.ConfigureAwait(false))
        {
            return await TransferImporter.RunAsync(provider, rows, dryRun: false, new RunProgress(), TestContext.Current.CancellationToken, closing);
        }
    }

    private static async Task InAppAsync(ToolHarness harness, Func<IServiceProvider, CancellationToken, Task> work)
    {
        var provider = MigrationHost.Build(harness.Target.ConnectionString, TimeProvider.System, Guid.NewGuid().ToString("N"), dryRun: false);
        await using (provider.ConfigureAwait(false))
        {
            var scope = provider.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                await work(scope.ServiceProvider, TestContext.Current.CancellationToken);
            }
        }
    }

    private static async Task DeleteTheCompanyExpenseAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            (await context.CompanyExpenses.IgnoreQueryFilters().ExecuteDeleteAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        }
    }

    private static async Task DeleteTheLastOrderAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var last = await context.Orders.IgnoreQueryFilters().MaxAsync(static order => order.Number, token);
            (await context.Orders.IgnoreQueryFilters().Where(order => order.Number == last).ExecuteDeleteAsync(token)).ShouldBe(1);
        }
    }

    private static async Task RenameAccountAsync(ToolHarness harness, string email, string newEmail)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var user = await context.Users.SingleAsync(candidate => candidate.Email == email, token);
            user.Email = user.UserName = newEmail;
            user.NormalizedEmail = user.NormalizedUserName = newEmail.ToUpperInvariant();
            await context.SaveChangesAsync(token);
        }
    }

    // The transfers in the database, deleted ones included, oldest first.
    private static async Task<List<MoneyTransfer>> RowsAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.MoneyTransfers.AsNoTracking().IgnoreQueryFilters().OrderBy(static row => row.CreatedAtUtc).ToListAsync(TestContext.Current.CancellationToken);
        }
    }

    // The rows in the database, deleted ones included.
    private static async Task<Target> TargetAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return new Target(
                await context.Orders.AsNoTracking().IgnoreQueryFilters().CountAsync(token),
                await context.CompanyExpenses.AsNoTracking().IgnoreQueryFilters().CountAsync(token),
                await context.MoneyTransfers.AsNoTracking().IgnoreQueryFilters().CountAsync(token));
        }
    }

    // The counts of each closing entry, oldest first.
    private static async Task<List<Dictionary<string, int>>> EntriesAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var details = await context.AuditLog.AsNoTracking()
                .Where(static row => row.Action == AuditActions.LegacyImportCompleted)
                .OrderBy(static row => row.Id)
                .Select(static row => row.Detail)
                .ToListAsync(TestContext.Current.CancellationToken);
            return
            [
                .. details.Select(static detail => detail.ShouldNotBeNull()
                    .Split("; ")
                    .Skip(1)
                    .Select(static part => part.Split('='))
                    .ToDictionary(static pair => pair[0], static pair => int.Parse(pair[1], CultureInfo.InvariantCulture), StringComparer.Ordinal)),
            ];
        }
    }

    private static Target Saved(Dictionary<string, int> entry) => new(entry["orders"], entry["company-expenses"], entry["transfers"]);

    private sealed record Target(int Orders, int CompanyExpenses, int Transfers);
}
