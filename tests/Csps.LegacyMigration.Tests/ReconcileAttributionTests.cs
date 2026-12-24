using Csps.Infrastructure.Identity;
using Csps.LegacyMigration.Reconciliation;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The people and times check (D-07): an imported record credited to the wrong person fails the result, on screen, in both reports and in the
/// exit code.
/// </summary>
public sealed class ReconcileAttributionTests
{
    private const string Area = "People and times";
    private const string FirstOrder = "ORD-2025-L0001";
    private const string WrongCreator = "order: created by differs";

    private static readonly DateTimeOffset Now = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AWrongOrderCreatorIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff };

        var result = sides.Compare();

        result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public async Task AWrongCreatorOnAnImportedOrderMakesTheReconcileExitTwo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var other = await AddAccountAsync(harness);
            using var folder = new ReportTempFolder();
            var request = folder.RequestFor(harness.Restore.ConnectionString, harness.Target.ConnectionString, Now);
            var clean = await ReconcileCommand.RunAsync(request with { PrivateReportFolder = null, SummaryPath = null }, token);
            clean.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, clean.Result.Unexplained));

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var moved = await context.Orders.Where(static order => order.Number == FirstOrder)
                    .ExecuteUpdateAsync(set => set.SetProperty(static order => order.CreatedById, other), token);
                moved.ShouldBe(1);
            }

            var outcome = await ReconcileCommand.RunAsync(request, token);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            outcome.Result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
            AreaCells(ReportTempFolder.Section(await folder.ReadPrivateAsync(), "Rejected")).ShouldBe([Area]);
            var summary = await File.ReadAllTextAsync(folder.SummaryPath, token);
            AreaCells(ReportTempFolder.Section(summary, "Rejected by area")).ShouldBe([Area]);
        }
    }

    // The first cell of every table row under the header row.
    private static List<string> AreaCells(string section) =>
        [.. section.Split('\n').Where(static line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(1).Select(static line => line.Split('|')[1].Trim())];

    // A second account in the target that no legacy person matches, so a creator can be moved to it.
    private static async Task<Guid> AddAccountAsync(ToolHarness harness)
    {
        const string email = "zed@example.invalid";
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var id = Guid.NewGuid();
            context.Users.Add(new ApplicationUser
            {
                Id = id,
                FirstName = "Zed",
                LastName = "Zero",
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            return id;
        }
    }
}
