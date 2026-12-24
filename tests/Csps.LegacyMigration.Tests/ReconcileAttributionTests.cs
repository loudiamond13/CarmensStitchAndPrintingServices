using Csps.Domain.Identity;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Reports;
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
    private const string Email = "ada@example.invalid";

    private static readonly Guid Account = new("33333333-3333-3333-3333-333333333333");
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AWrongOrderCreatorIsUnexplained()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff };

        var result = sides.Compare();

        result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
        result.Passed.ShouldBeFalse();
        result.SummaryLines().ShouldContain("Reconciliation: 1 unexplained differences. Cutover is blocked.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nobody")]
    public void ABlankCreatorBelongsToTheHolder(string? createdBy)
    {
        var sides = WithAMatchedUser(createdBy);

        Lines(sides).ShouldBeEmpty();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = Account };
        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
    }

    [Theory]
    [InlineData("ada.user")]
    [InlineData("  ADA.USER ")]
    [InlineData("Ada Alpha")]
    [InlineData("ada   alpha")]
    public void AMatchedCreatorIsTheStaffAccount(string createdBy) => ShouldExpectTheAccount(WithAMatchedUser(createdBy));

    [Fact]
    public void AStaffAccountWithABlankNameIsStillTheCreator()
    {
        var sides = WithAMatchedUser("ada.user");
        sides.StaffAccounts[0] = sides.StaffAccounts[0] with { FirstName = string.Empty, LastName = string.Empty };

        ShouldExpectTheAccount(sides);
    }

    [Fact]
    public void ADisplayNameTwoUsersHoldBelongsToTheHolder()
    {
        var sides = WithAMatchedUser("Ada Alpha");
        // Another surname on the account, so only the email pairs it and the second user claims nothing.
        sides.StaffAccounts[0] = sides.StaffAccounts[0] with { LastName = "Other" };
        sides.Users.Add(new FullAspNetUsersRow { Id = "U2", UserName = "second.user", FirstName = "Ada", LastName = "Alpha" });

        Lines(sides).ShouldBeEmpty();
        sides.Orders[0].CreatedBy = "ada.user";
        ShouldExpectTheAccount(sides);
    }

    [Fact]
    public void TheCheckCountsTheOrdersItCompared()
    {
        var sides = ReconcileTestSides.Clean();

        sides.Compare().PeopleAndTimesCompared.ShouldBe(2);
        Reconciler.Compare(LegacySide.Empty, CspsSide.Empty).PeopleAndTimesCompared.ShouldBe(0);
        sides.Csps.RemoveAt(1);
        sides.Compare().PeopleAndTimesCompared.ShouldBe(1);
    }

    [Fact]
    public void TheCountLineSaysHowManyRecordsWereCompared()
    {
        var sides = ReconcileTestSides.Clean();

        ShouldSay(sides.Compare(), sides.Rows(), "People and times: 2 records compared, 0 differences.");
        ShouldSay(Reconciler.Compare(LegacySide.Empty, CspsSide.Empty), RowComparisonResult.Empty, "People and times: 0 records compared, 0 differences.");
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff };
        ShouldSay(sides.Compare(), sides.Rows(), "People and times: 2 records compared, 1 differences.");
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
            var clean = await ReconcileCommand.RunAsync(request with { PrivateReportFolder = null }, token);
            clean.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, clean.Result.Unexplained));
            (await File.ReadAllTextAsync(folder.SummaryPath, token)).Split('\n').ShouldContain("People and times: 3 records compared, 0 differences.");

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
            summary.Split('\n').ShouldContain("People and times: 3 records compared, 1 differences.");
        }
    }

    // The same line on screen, in the committed summary and in the private report's Summary.
    private static void ShouldSay(ReconciliationResult result, RowComparisonResult rows, string line)
    {
        result.SummaryLines().ShouldContain(line);
        CommittedSummary.Render(result, rows, "created", "updated").Split('\n').ShouldContain(line);
        var report = PrivateReport.Render(result, rows, new Dictionary<Guid, string>(), "stamp");
        ReportTempFolder.Section(report, "Summary").Split('\n').ShouldContain("- " + line);
    }

    // The clean pair with one legacy user paired to a staff account, and the first order's creator text set.
    private static ReconcileTestSides WithAMatchedUser(string? createdBy)
    {
        var sides = ReconcileTestSides.Clean();
        sides.Users.Add(new FullAspNetUsersRow { Id = "U1", UserName = "ada.user", Email = Email, FirstName = "Ada", LastName = "Alpha" });
        sides.StaffAccounts.Add(new StaffAccount(Account, Email, "Ada", "Alpha", true, false));
        sides.Orders[0].CreatedBy = createdBy;
        return sides;
    }

    // The holder is wrong for the first order, and the matched account is right.
    private static void ShouldExpectTheAccount(ReconcileTestSides sides)
    {
        sides.Csps[0] = sides.Csps[0] with { CreatedById = LegacyHolder.Id };
        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, WrongCreator)]);
        sides.Csps[0] = sides.Csps[0] with { CreatedById = Account };
        Lines(sides).ShouldBeEmpty();
    }

    private static List<UnexplainedLine> Lines(ReconcileTestSides sides) =>
        [.. sides.Compare().Unexplained.Where(static line => line.Area == Area)];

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
