using Csps.Domain.Identity;
using Csps.Domain.Orders;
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
    private const string SecondOrder = "ORD-2025-L0002";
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

    [Theory]
    [InlineData("created time")]
    [InlineData("last changed by")]
    [InlineData("last changed time")]
    [InlineData("status-changed time")]
    public void AStampOfAnOrderThatDiffersByItselfIsNamed(string field)
    {
        var sides = ReconcileTestSides.Clean();
        // A person text that matches nobody: the holder changed the order, at its status-changed time.
        sides.Orders[0].UpdatedBy = "nobody";
        var order = sides.Csps[0] with { UpdatedById = LegacyHolder.Id, UpdatedAtUtc = sides.Csps[0].StatusChangedAtUtc };
        sides.Csps[0] = order;
        Lines(sides).ShouldBeEmpty();
        var millisecond = TimeSpan.FromMilliseconds(1);

        sides.Csps[0] = field switch
        {
            "created time" => order with { CreatedAtUtc = order.CreatedAtUtc + millisecond },
            "last changed by" => order with { UpdatedById = ReconcileTestSides.Staff },
            "last changed time" => order with { UpdatedAtUtc = order.UpdatedAtUtc + millisecond },
            _ => order with { StatusChangedAtUtc = order.StatusChangedAtUtc + millisecond },
        };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, $"order: {field} differs")]);
    }

    [Fact]
    public void TwoWrongFieldsOfAnOrderShareOneLine()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { CreatedById = ReconcileTestSides.Staff, CreatedAtUtc = default };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, "order: created by, created time differ")]);
    }

    [Fact]
    public void OrdersThatShareAStoredTimeStepInLegacyIdOrder()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders.Reverse();
        Lines(sides).ShouldBeEmpty();

        sides.Stamp(1, sides.Csps[0].CreatedAtUtc, sides.Csps[1].StatusChangedAtUtc);

        Lines(sides).ShouldBe([new UnexplainedLine(Area, SecondOrder, "order: created time differs")]);
    }

    [Fact]
    public void ATiedGroupStaysBelowTheNextStoredTime()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders.Add(new FullOrdersRow { OrderId = 3, OrderDate = sides.Orders[0].OrderDate.GetValueOrDefault().AddMilliseconds(1) });

        // Two orders share the time and the next one is 1 ms later, so the step is half of that.
        Lines(sides).ShouldBe([new UnexplainedLine(Area, SecondOrder, "order: created time differs")]);
        sides.Stamp(1, sides.Csps[0].CreatedAtUtc.AddTicks(TimeSpan.TicksPerMillisecond / 2), sides.Csps[1].StatusChangedAtUtc);
        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void ANamedUpdaterIsExpectedAtTheStatusChangedTime()
    {
        var sides = WithAMatchedUser(null);
        sides.Orders[0].UpdatedBy = "   ";
        Lines(sides).ShouldBeEmpty();
        sides.Orders[0].UpdatedBy = "ada.user";

        Lines(sides).ShouldBe(
        [
            new UnexplainedLine(Area, FirstOrder, "order: last changed by, last changed time differ"),
            new UnexplainedLine(Area, FirstOrder, "status history: person differs"),
        ]);
        sides.Csps[0] = sides.Csps[0] with { UpdatedById = Account, UpdatedAtUtc = sides.Csps[0].StatusChangedAtUtc };
        // The same person made the status history line.
        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, "status history: person differs")]);
        var row = sides.Csps[0].StatusChanges.ShouldNotBeNull().ShouldHaveSingleItem();
        sides.Csps[0] = sides.Csps[0] with { StatusChanges = [row with { ChangedById = Account }] };
        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("item created")]
    [InlineData("item changed")]
    [InlineData("payment date")]
    [InlineData("payment changed")]
    [InlineData("discount changed")]
    [InlineData("expense spent")]
    [InlineData("expense changed")]
    public void TheLatestDateOnAPartOfAnOrderIsItsStatusChangedTime(string part)
    {
        var sides = ReconcileTestSides.Clean();
        var later = new DateTime(2025, 6, 1, 8, 0, 0, DateTimeKind.Unspecified);
        SetDate(sides, part, later);

        Lines(sides).ShouldBe(
        [
            new UnexplainedLine(Area, FirstOrder, "order: status-changed time differs"),
            new UnexplainedLine(Area, FirstOrder, "status history: time differs"),
        ]);
        sides.Stamp(0, sides.Csps[0].CreatedAtUtc, new DateTimeOffset(later, TimeSpan.Zero));
        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("deleted payment")]
    [InlineData("discount date")]
    [InlineData("company expense")]
    public void ADateThatIsNoPartOfTheImportedOrderDoesNotCount(string part)
    {
        var sides = ReconcileTestSides.Clean();
        SetDate(sides, part, new DateTime(2025, 6, 1, 8, 0, 0, DateTimeKind.Unspecified));

        Lines(sides).ShouldBeEmpty();
    }

    [Fact]
    public void AnOrderWithNoDateOrNoTargetOrderGivesNoLineHere()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].OrderDate = null;
        sides.Csps[0] = sides.Csps[0] with { CreatedAtUtc = default };
        sides.Csps.RemoveAt(1);

        Lines(sides).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("person", "person")]
    [InlineData("time", "time")]
    [InlineData("from status", "from status")]
    [InlineData("to status", "to status")]
    [InlineData("no row", "row count")]
    [InlineData("two rows", "row count")]
    [InlineData("not read", "row count")]
    public void AStatusHistoryThatDiffersNamesThePart(string change, string part)
    {
        var sides = ReconcileTestSides.Clean();
        var row = sides.Csps[0].StatusChanges.ShouldNotBeNull().ShouldHaveSingleItem();

        sides.Csps[0] = sides.Csps[0] with
        {
            StatusChanges = change switch
            {
                "person" => [row with { ChangedById = ReconcileTestSides.Staff }],
                "time" => [row with { ChangedAtUtc = row.ChangedAtUtc + TimeSpan.FromMilliseconds(1) }],
                "from status" => [row with { FromStatus = OrderStatus.Pending }],
                "to status" => [row with { ToStatus = OrderStatus.Pending }],
                "no row" => [],
                "two rows" => [row, row],
                _ => null,
            },
        };

        Lines(sides).ShouldBe([new UnexplainedLine(Area, FirstOrder, $"status history: {part} differs")]);
    }

    [Fact]
    public void AWrongOrderStatusIsReportedOnceByTheRowCheck()
    {
        var sides = ReconcileTestSides.Clean();
        sides.Csps[0] = sides.Csps[0] with { Status = OrderStatus.Pending };

        sides.Compare().Unexplained.ShouldBe([new UnexplainedLine("Order rows", FirstOrder, "order status differs")]);
    }

    [Fact]
    public async Task AMovedStatusHistoryRowOfAnImportedOrderMakesTheReconcileExitTwo()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var other = await AddAccountAsync(harness);
            var request = new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null);
            (await ReconcileCommand.RunAsync(request, token)).ExitCode.ShouldBe(ReconcileCommand.Passed);

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var history = context.Set<OrderStatusChange>().Where(static change => change.Order.Number == FirstOrder);
                var row = await history.AsNoTracking().SingleAsync(token);

                (await history.ExecuteUpdateAsync(set => set.SetProperty(static change => change.ChangedById, other), token)).ShouldBe(1);
                await ShouldExitTwoAsync(request, "status history: person differs");

                var later = row.ChangedAtUtc + TimeSpan.FromMilliseconds(1);
                await history.ExecuteUpdateAsync(set => set.SetProperty(static change => change.ChangedById, row.ChangedById).SetProperty(static change => change.ChangedAtUtc, later), token);
                await ShouldExitTwoAsync(request, "status history: time differs");
            }
        }
    }

    [Fact]
    public async Task AnImportedOrdersStampsAreReadFromTheTarget()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var token = TestContext.Current.CancellationToken;
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                var stored = await context.Orders.AsNoTracking().SingleAsync(static order => order.Number == FirstOrder, token);
                var target = await TargetReadContext.OpenAsync(harness.Target.ConnectionString, token);
                await using (target.ConfigureAwait(false))
                {
                    var read = (await CspsSide.ReadAsync(target, token)).Orders.Single(static order => order.Number == FirstOrder);

                    stored.UpdatedById.ShouldNotBeNull();
                    stored.UpdatedAtUtc.ShouldNotBeNull();
                    (read.CreatedAtUtc, read.UpdatedById, read.UpdatedAtUtc, read.StatusChangedAtUtc)
                        .ShouldBe((stored.CreatedAtUtc, stored.UpdatedById, stored.UpdatedAtUtc, stored.StatusChangedAtUtc));
                }
            }
        }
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

    private static async Task ShouldExitTwoAsync(ReconcileRequest request, string reason)
    {
        var outcome = await ReconcileCommand.RunAsync(request, TestContext.Current.CancellationToken);

        outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
        outcome.Result.Unexplained.ShouldBe([new UnexplainedLine(Area, FirstOrder, reason)]);
    }

    // Gives one dated part of the first order the given date. The deleted payment and the company expense are no part of the imported order.
    private static void SetDate(ReconcileTestSides sides, string part, DateTime date)
    {
        switch (part)
        {
            case "item created":
                sides.Items[0].CreatedDate = date;
                break;
            case "item changed":
                sides.Items[0].UpdatedDate = date;
                break;
            case "payment date":
                sides.Payments[0].PaymentDate = date;
                break;
            case "payment changed":
                sides.Payments[0].UpdatedDate = date;
                break;
            case "deleted payment":
                sides.Payments[1].PaymentDate = date;
                sides.Payments[1].UpdatedDate = date;
                break;
            case "discount changed":
                sides.Discounts[0].UpdateDate = date;
                break;
            case "discount date":
                sides.Discounts[0].DiscountDate = date;
                break;
            case "expense spent":
                sides.Expenses[1].SpentDate = date;
                break;
            case "expense changed":
                sides.Expenses[1].UpdatedDate = date;
                break;
            case "company expense":
                sides.Expenses[0].OrderId = 1;
                sides.Expenses[0].SpentDate = date;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(part), part, "Not a dated part.");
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
