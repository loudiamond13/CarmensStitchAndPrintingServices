using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Application.Security;
using Csps.Domain.Orders;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.Findings;
using Csps.Legacy.Shared.People;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Reports;
using Csps.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The two reconciliation reports (16 D-09 to D-11, D-15, D-16): the committed counts-only summary and the private full report. Every fact
/// writes to a temp folder whose path holds a <c>_local</c> segment, never to the real <c>_local/</c> or to <c>.planning/</c>.
/// </summary>
public sealed partial class ReportTests
{
    private const string FakeEmployeeEmail = "sentinel-3@example.invalid";
    private const string Peso = "₱";

    private static readonly DateTimeOffset FirstRun = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AReconcileRunWritesTheCountsOnlySummaryWithMatchForEverySum()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();

            var outcome = await ReconcileAsync(harness, folder, FirstRun);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, outcome.Result.SummaryLines()));
            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
            text.ShouldStartWith("# Legacy reconciliation summary");
            text.ShouldContain("*Created: 2026-12-16T11:00:00-06:00 · Updated: 2026-12-16T11:00:00-06:00*");
            text.ShouldContain("Result: pass");
            text.ShouldContain("| Orders | 3 | 3 | 0 | 0 |");
            text.ShouldContain("| Order items | 4 | 4 | 0 | 0 |");
            text.ShouldContain("| Payments | 3 | 2 | 1 | 0 |");
            text.ShouldContain("| Money transfers | 0 | 0 | 0 | 0 |");
            text.ShouldNotContain("transfers-skipped");
            text.ShouldContain("| payments-deleted-as-notes | 15 D-34 | 1 |");
            foreach (var sum in new[] { "Items", "Payments kept", "Discounts", "Order expenses", "Company expenses", "Money transfers" })
            {
                text.ShouldContain($"| {sum} | match |");
            }

            text.ShouldNotContain("differ |");
            text.ShouldNotContain(Peso);
            text.ShouldNotContain("ORD-");
        }
    }

    [Fact]
    public async Task AMovedPaymentAmountReadsDifferAndFailAndNoAmountIsWritten()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await MovePaymentAmountAsync(harness, 100m, 7777.77m);
            using var folder = new ReportTempFolder();

            var outcome = await ReconcileAsync(harness, folder, FirstRun);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
            text.ShouldContain("Result: fail");
            text.ShouldContain("| Payments kept | differ |");
            text.ShouldContain("| Items | match |");
            foreach (var amount in new[] { "7777.77", "7777", "7,777.77", "1600", "1,600", "800", "400", "550", "120", "55.25", "250" })
            {
                AsAmount(amount).IsMatch(text).ShouldBeFalse($"The summary holds the figure {amount}.");
            }
        }
    }

    [Fact]
    public async Task WritingAgainKeepsTheCreatedValueAndChangesTheUpdatedValue()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();

            await ReconcileAsync(harness, folder, FirstRun);
            await ReconcileAsync(harness, folder, FirstRun.AddDays(2));

            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
            text.ShouldContain("*Created: 2026-12-16T11:00:00-06:00 · Updated: 2026-12-18T11:00:00-06:00*");
        }
    }

    [Theory]
    [InlineData(false, "Database: rehearsal")]
    [InlineData(true, "Database: live")]
    public void TheDatabaseLineFollowsTheResultLine(bool live, string expected)
    {
        var lines = CommittedSummary.Render(EmptyResult(), RowComparisonResult.Empty, "created", "updated", Kind(live)).Split('\n').ToList();

        var result = lines.IndexOf("Result: pass");
        result.ShouldBeGreaterThanOrEqualTo(0);
        lines[result + 1].ShouldBe(expected);
        lines.FindIndex(static line => line.StartsWith("## ", StringComparison.Ordinal)).ShouldBeGreaterThan(result + 1);
    }

    [Theory]
    [InlineData(false, "live")]
    [InlineData(false, "rehearsal")]
    [InlineData(false, "Database")]
    [InlineData(true, "live")]
    [InlineData(true, "rehearsal")]
    [InlineData(true, "Database")]
    public void ALegacyTextThatIsAWordOfTheDatabaseLineDoesNotStopTheSummary(bool live, string word)
    {
        using var folder = new ReportTempFolder();

        var outcome = CommittedSummary.Save(folder.SummaryPath, EmptyResult(), RowComparisonResult.Empty, [word], FirstRun, Kind(live));

        outcome.Written.ShouldBeTrue();
    }

    [Fact]
    public async Task ThePrivateReportHasTheEightSectionsInOrder()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();

            var outcome = await ReconcileAsync(harness, folder, FirstRun);

            outcome.PrivateReport.ShouldNotBeNull().Written.ShouldBeTrue();
            Path.GetFileName(outcome.PrivateReport.Path).ShouldBe("reconciliation-20261216T170000Z.md");
            var text = await ReadPrivateAsync(folder);
            text.ShouldStartWith("# Legacy reconciliation report (private)");
            var headings = Regex.Matches(text, @"^## (?<name>.+)$", RegexOptions.Multiline | RegexOptions.CultureInvariant).Select(static match => match.Groups["name"].Value).ToList();
            headings.ShouldBe(["Summary", "Per entity", "Per order", "Transformed", "Skipped", "Rejected", "Money on hand", "Sample orders"]);
            text.ShouldContain("*Created: 2026-12-16T11:00:00-06:00 · Updated: 2026-12-16T11:00:00-06:00*");
            Section(text, "Summary").ShouldContain("Result: pass");
            Section(text, "Summary").ShouldContain("a row that was fixed after one run may show its next problem on the next run");
        }
    }

    [Fact]
    public async Task TheSampleOrdersSectionHasOneRowPerPickedOrderWithAnEmptyOkColumn()
    {
        using var folder = new ReportTempFolder();
        var sides = ReconcileTestSides.Clean();

        ReconcileCommand.Finish(folder.RequestFor("Data Source=a;Initial Catalog=b", "Data Source=c;Initial Catalog=d", FirstRun), sides.BuildLegacy(), sides.BuildCsps());

        var section = Section(await ReadPrivateAsync(folder), "Sample orders");
        section.Split('\n').Where(static line => line.StartsWith('|')).ShouldBe(
            [
                "| Order number | Why | Total | Paid | Balance | OK |",
                "|---|---|---|---|---|---|",
                $"| ORD-2025-L0001 | oldest, has a discount, has a deleted payment kept as a note, has expenses, has an unpaid balance | {Peso}1,600.00 | {Peso}800.00 | {Peso}800.00 |  |",
                $"| ORD-2025-L0002 | newest | {Peso}550.00 | {Peso}100.00 | {Peso}450.00 |  |",
            ]);
        section.ShouldNotContain("No orders to check.");
    }

    [Fact]
    public void WithNoPickedOrderTheSectionSaysSo()
    {
        var text = PrivateReport.Render(EmptyResult(), RowComparisonResult.Empty, new Dictionary<Guid, string>(), "stamp");

        var section = Section(text, "Sample orders");
        section.ShouldContain("No orders to check.");
        section.ShouldNotContain("|");
    }

    // 17 D-06: the list stays in the private folder. A real reconcile of the fake data, with what it printed and what may be committed.
    [Fact]
    public async Task TheSampleOrdersStayPrivate()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);

            var run = await harness.ReconcileAsync();

            run.ExitCode.ShouldBe(ReconcileCommand.Passed, run.Output + run.Error);
            var file = Directory.GetFiles(harness.PrivateReportFolder, "reconciliation-*.md").ShouldHaveSingleItem();
            var section = Section(await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken), "Sample orders");
            var picked = Regex.Matches(section, @"^\| (?<number>ORD-\d{4}-L\d+) \| (?<why>[^|]+) \|", RegexOptions.Multiline | RegexOptions.CultureInvariant);
            picked.Count.ShouldBe(3);

            var summary = await File.ReadAllTextAsync(harness.SummaryPath, TestContext.Current.CancellationToken);
            var screen = run.Output + run.Error;
            screen.ShouldContain("Reconciliation: passed.");
            foreach (var shown in new[] { summary, screen })
            {
                shown.ShouldNotContain("Sample orders", Case.Insensitive);
                shown.ShouldNotContain(Peso);
                foreach (Match order in picked)
                {
                    shown.ShouldNotContain(order.Groups["number"].Value);
                    foreach (var reason in order.Groups["why"].Value.Split(", "))
                    {
                        shown.ShouldNotContain(reason);
                    }
                }
            }
        }
    }

    [Fact]
    public async Task EveryOrderIsListedInLegacyIdOrderWithBothSidesAndAMatchMark()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var perOrder = Section(await ReadPrivateAsync(folder), "Per order");

            var first = $"| 1 | ORD-2025-L0001 | {Peso}1,600.00 | {Peso}1,600.00 | {Peso}800.00 | {Peso}800.00 | {Peso}800.00 | {Peso}800.00 | match |";
            var second = $"| 2 | ORD-2025-L0002 | {Peso}550.00 | {Peso}550.00 | {Peso}100.00 | {Peso}100.00 | {Peso}450.00 | {Peso}450.00 | match |";
            var third = $"| 3 | ORD-2025-L0003 | {Peso}250.00 | {Peso}250.00 | {Peso}0.00 | {Peso}0.00 | {Peso}250.00 | {Peso}250.00 | match |";
            perOrder.ShouldContain(first);
            perOrder.ShouldContain(second);
            perOrder.ShouldContain(third);
            perOrder.IndexOf(first, StringComparison.Ordinal).ShouldBeLessThan(perOrder.IndexOf(second, StringComparison.Ordinal));
            perOrder.IndexOf(second, StringComparison.Ordinal).ShouldBeLessThan(perOrder.IndexOf(third, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task ADifferingOrderShowsItsMarkAndTheFiguresThatDiffer()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await MovePaymentAmountAsync(harness, 100m, 90m);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var perOrder = Section(await ReadPrivateAsync(folder), "Per order");

            perOrder.ShouldContain($"| 2 | ORD-2025-L0002 | {Peso}550.00 | {Peso}550.00 | {Peso}100.00 | {Peso}100.00 | {Peso}450.00 | {Peso}450.00 | DIFFERS |");
            perOrder.ShouldContain("Paid (CSPS child rows)");
        }
    }

    [Fact]
    public async Task ATrimmedNameAndAnAddedNoteLineAreListedAsTransformed()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var transformed = Section(await ReadPrivateAsync(folder), "Transformed");

            transformed.ShouldContain("| Orders | 3 | text.trimmed |");
            transformed.ShouldContain("| Orders | 1 | notes.lines-added |");
            transformed.ShouldNotContain("| Orders | 3 | notes.lines-added |");
            transformed.ShouldNotContain("text.changed");
        }
    }

    [Fact]
    public async Task TheSkippedSectionListsImagesUsersAndDeletedPayments()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var skipped = Section(await ReadPrivateAsync(folder), "Skipped");

            skipped.ShouldContain("| 1 | 1 | ORD-2025-L0001 |");
            skipped.ShouldContain("15 D-17");
            skipped.ShouldContain($"| Payments | 2 | 1 | ORD-2025-L0001 | {Peso}400.00 |");
            skipped.ShouldContain("15 D-34");
            skipped.ShouldContain("No account was created for any legacy user");
            skipped.ShouldContain("| Legacy staff 1 |");
            skipped.ShouldContain("| Legacy staff 3 |");
            skipped.ShouldContain("the Legacy holder");
            skipped.ShouldNotContain("transfer", Case.Insensitive);
        }
    }

    [Fact]
    public async Task RejectedIsEmptyAfterACleanImportAndListsAnItemDeletedAfterwards()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var clean = new ReportTempFolder();
            await ReconcileAsync(harness, clean, FirstRun);
            Section(await ReadPrivateAsync(clean), "Rejected").ShouldContain("Nothing was rejected");

            var context = harness.Target.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                (await context.Set<OrderItem>().Where(static item => item.Quantity == 3).ExecuteDeleteAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
            }

            using var changed = new ReportTempFolder();
            var outcome = await ReconcileAsync(harness, changed, FirstRun);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Unexplained);
            var rejected = Section(await ReadPrivateAsync(changed), "Rejected");
            rejected.ShouldNotContain("Nothing was rejected");
            rejected.ShouldContain("| Counts | Order items |");
            rejected.ShouldContain("| Order figures | ORD-2025-L0002 |");
        }
    }

    [Fact]
    public async Task MoneyOnHandShowsTheMatchedStaffMemberByName()
    {
        var harness = await ToolHarness.CreateAsync(ConfirmedPeopleWithThirdMatched());
        await using (harness)
        {
            await AddAdminAsync(harness, FakeEmployeeEmail);
            var run = await harness.ImportAsync();
            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var text = await ReadPrivateAsync(folder);

            Section(text, "Money on hand").ShouldContain($"| Zed Zero | {Peso}100.00 | {Peso}55.25 | {Peso}0.00 | {Peso}0.00 | {Peso}44.75 | yes |");
            Section(text, "Skipped").ShouldContain("| Legacy staff 3 |");
            Section(text, "Skipped").ShouldContain("Zed Zero");
            Section(text, "Skipped").ShouldContain("by user name");
        }
    }

    // Bea sorts first here, so the order comes from the names and not from the ids. A name can hold a table character.
    [Fact]
    public async Task TheMoneyTableShowsTheTransfersAndWhetherItIsTheSame()
    {
        using var clean = new ReportTempFolder();
        using var moved = new ReportTempFolder();
        var sides = ReconcileMoneyOnHandTests.WithMoney();
        sides.UserNames[ReconcileTestSides.Ada] = "Zoe | Alpha";
        sides.UserNames[ReconcileTestSides.Bea] = "Bea Beta";
        const string header = "| Person | Received | Paid | Transfers in | Transfers out | Change | Same as the old data |";

        FinishInto(clean, sides);

        var section = Section(await ReadPrivateAsync(clean), "Money on hand");
        section.Split('\n').Where(static line => line.StartsWith('|')).ShouldBe(
            [
                header,
                "|---|---|---|---|---|---|---|",
                $"| Bea Beta | {Peso}100.00 | {Peso}200.00 | {Peso}1,000.00 | {Peso}125.50 | {Peso}774.50 | yes |",
                $"| Zoe \\| Alpha | {Peso}800.00 | {Peso}120.00 | {Peso}125.50 | {Peso}1,000.00 | -{Peso}194.50 | yes |",
            ]);
        section.ShouldContain("The change is what the person received, less what they paid, plus the transfers to them, less the transfers from them.");
        section.ShouldContain("Money on hand: 2 people compared, 0 differences.");

        sides.Csps[0] = sides.Csps[0] with { Payments = [sides.Csps[0].Payments[0] with { ReceivedByUserId = ReconcileTestSides.Bea }] };
        sides.CspsTransfers[1] = sides.CspsTransfers[1] with { ToUserId = ReconcileTestSides.Staff };
        sides.UserNames[ReconcileTestSides.Staff] = "Cy Other";
        FinishInto(moved, sides).ExitCode.ShouldBe(ReconcileCommand.Unexplained);

        Section(await ReadPrivateAsync(moved), "Money on hand").Split('\n').Where(static line => line.StartsWith('|')).Skip(2).ShouldBe(
            [
                $"| Bea Beta | {Peso}900.00 | {Peso}200.00 | {Peso}1,000.00 | {Peso}125.50 | {Peso}1,574.50 | no: received |",
                $"| Cy Other | {Peso}0.00 | {Peso}0.00 | {Peso}125.50 | {Peso}0.00 | {Peso}125.50 | no: transfers in |",
                $"| Zoe \\| Alpha | {Peso}0.00 | {Peso}120.00 | {Peso}0.00 | {Peso}1,000.00 | -{Peso}1,120.00 | no: received, transfers in |",
            ]);
    }

    [Fact]
    public async Task TheSummaryHasOnlyTheCountOfTheMoneyOnHand()
    {
        using var folder = new ReportTempFolder();
        var sides = ReconcileMoneyOnHandTests.WithMoney();
        sides.UserNames[ReconcileTestSides.Ada] = "Ada Alpha";
        sides.UserNames[ReconcileTestSides.Bea] = "Bea Beta";
        sides.Csps[0] = sides.Csps[0] with { Payments = [sides.Csps[0].Payments[0] with { ReceivedByUserId = ReconcileTestSides.Bea }] };

        var outcome = FinishInto(folder, sides);

        outcome.Summary.ShouldNotBeNull().Written.ShouldBeTrue();
        var summary = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
        var screen = string.Join('\n', outcome.Result.SummaryLines());
        summary.ShouldContain("| Money on hand | 2 |");
        foreach (var shown in new[] { summary, screen })
        {
            shown.ShouldContain("Money on hand: 2 people compared, 2 differences.");
            shown.ShouldNotContain(Peso);
            foreach (var word in new[] { "Ada", "Alpha", "Bea", "Beta", "ada.user", "bea.user", "matched person" })
            {
                Regex.IsMatch(shown, $@"\b{Regex.Escape(word)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).ShouldBeFalse($"It holds {word}.");
            }

            foreach (var id in new[] { ReconcileTestSides.Ada, ReconcileTestSides.Bea })
            {
                shown.ShouldNotContain(id.ToString(), Case.Insensitive);
            }

            foreach (var amount in new[] { "800", "900", "120", "125.5", "125.50", "1000", "1,000", "194.5", "194.50", "774.5", "774.50", "1574.50", "1,574.50" })
            {
                AsAmount(amount).IsMatch(shown).ShouldBeFalse($"It holds the figure {amount}.");
            }
        }
    }

    // A name that reaches the area table of the summary stops the file, also under the new area.
    [Fact]
    public void ANameInTheMoneyLinesStopsTheSummary()
    {
        using var folder = new ReportTempFolder();
        var result = EmptyResult() with { Unexplained = [new UnexplainedLine($"{ReconcileArea.MoneyOnHand} Zzyx Quibble", "x", "y")] };

        var outcome = CommittedSummary.Save(folder.SummaryPath, result, RowComparisonResult.Empty, ["Zzyx Quibble"], FirstRun);

        outcome.Refusal.ShouldBe(ReportRefusal.HeldPersonalValue);
        outcome.Section.ShouldBe("Rejected by area");
        File.Exists(folder.SummaryPath).ShouldBeFalse();
    }

    // An old text that is the name of the new area, or a word of its line, is the summary's own word.
    [Theory]
    [InlineData("Money on hand")]
    [InlineData("hand")]
    [InlineData("people")]
    public void AnOldTextThatIsAWordOfTheMoneyLineDoesNotStopTheSummary(string word)
    {
        using var folder = new ReportTempFolder();

        var outcome = CommittedSummary.Save(folder.SummaryPath, EmptyResult(), RowComparisonResult.Empty, [word], FirstRun);

        outcome.Written.ShouldBeTrue();
        File.ReadAllText(folder.SummaryPath).ShouldContain("Money on hand: 0 people compared, 0 differences.");
    }

    [Fact]
    public async Task MoneyOnHandSaysSoWhenNoStaffMemberIsMatched()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            Section(await ReadPrivateAsync(folder), "Money on hand").ShouldContain("No matched staff member");
        }
    }

    [Fact]
    public async Task TwoRunsOverTheSameDataDifferOnlyInTheTimestampLine()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var first = new ReportTempFolder();
            using var second = new ReportTempFolder();

            await ReconcileAsync(harness, first, FirstRun);
            await ReconcileAsync(harness, second, FirstRun.AddHours(5));

            var one = WithoutTimestamp(await ReadPrivateAsync(first));
            var two = WithoutTimestamp(await ReadPrivateAsync(second));
            two.ShouldBe(one);
            WithoutTimestamp(await File.ReadAllTextAsync(second.SummaryPath, TestContext.Current.CancellationToken))
                .ShouldBe(WithoutTimestamp(await File.ReadAllTextAsync(first.SummaryPath, TestContext.Current.CancellationToken)));
        }
    }

    [Fact]
    public async Task AFolderWithoutALocalSegmentIsRefusedAndNothingIsCreated()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            var outside = Path.Combine(folder.Root, "reports");

            var outcome = await ReconcileCommand.RunAsync(
                new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, outside, folder.SummaryPath, Clock(FirstRun), folder.Root),
                TestContext.Current.CancellationToken);

            outcome.ExitCode.ShouldBe(ReconcileCommand.ReportRefused);
            outcome.PrivateReport.ShouldNotBeNull().Refusal.ShouldBe(ReportRefusal.FolderOutsideLocal);
            Directory.Exists(outside).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task TheSummaryCountsTheTransformedRowsByReason()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);

            text.ShouldContain("| Transformed | 3 |");
            text.ShouldContain("| text.trimmed | 1 |");
            text.ShouldContain("| notes.lines-added | 2 |");
        }
    }

    [Theory]
    [InlineData("SENTINEL-NAME-7Q")]
    [InlineData("sentinel-1@example.invalid")]
    [InlineData("SENTINEL-USER-1")]
    [InlineData("ORD-2025-L0001")]
    [InlineData("legacy-backup-2026.bak")]
    [InlineData("(localdb)\\MSSQLLocalDB")]
    [InlineData("CSPS_Legacy_Restore")]
    public void ASummaryThatHoldsAReadValueIsRefusedNamesTheSectionAndLeavesNoFile(string planted)
    {
        using var folder = new ReportTempFolder();
        var rows = new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, $"text.trimmed {planted}")], [], [], []);

        var outcome = CommittedSummary.Save(folder.SummaryPath, EmptyResult(), rows, [planted], FirstRun);

        outcome.Written.ShouldBeFalse();
        outcome.Refusal.ShouldBe(ReportRefusal.HeldPersonalValue);
        outcome.Section.ShouldBe("Transformed by reason");
        outcome.Path.ShouldBeNull();
        File.Exists(folder.SummaryPath).ShouldBeFalse();
    }

    [Fact]
    public void APesoSignRefusesTheSummaryEvenWithNoReadValue()
    {
        using var folder = new ReportTempFolder();
        var rows = new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, $"amount {Peso}5")], [], [], []);

        var outcome = CommittedSummary.Save(folder.SummaryPath, EmptyResult(), rows, [], FirstRun);

        outcome.Refusal.ShouldBe(ReportRefusal.HeldPersonalValue);
        File.Exists(folder.SummaryPath).ShouldBeFalse();
    }

    [Fact]
    public void ARefusalLeavesAnEarlierSummaryAsItWas()
    {
        using var folder = new ReportTempFolder();
        CommittedSummary.Save(folder.SummaryPath, EmptyResult(), RowComparisonResult.Empty, [], FirstRun).Written.ShouldBeTrue();
        var before = File.ReadAllText(folder.SummaryPath);
        var rows = new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, "text.trimmed SENTINEL-NAME-7Q")], [], [], []);

        CommittedSummary.Save(folder.SummaryPath, EmptyResult(), rows, ["SENTINEL-NAME-7Q"], FirstRun.AddDays(1)).Written.ShouldBeFalse();

        File.ReadAllText(folder.SummaryPath).ShouldBe(before);
    }

    [Fact]
    public async Task ADigitOnlyLegacyValueDoesNotBlockTheCommittedSummary()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [Orders] SET [OrderName] = '2026' WHERE [OrderId] = 3", TestContext.Current.CancellationToken);
            using var folder = new ReportTempFolder();

            var outcome = await ReconcileAsync(harness, folder, FirstRun);

            outcome.Summary.ShouldNotBeNull().Written.ShouldBeTrue();
            File.Exists(folder.SummaryPath).ShouldBeTrue();
        }
    }

    [Fact]
    public void ARunRefusesTheSummaryWhenALegacyValueIsInItButStillWritesThePrivateReport()
    {
        using var folder = new ReportTempFolder();
        var sides = ReconcileTestSides.Clean();
        sides.Orders[0].OrderName = "Zzyx Quibble";
        sides.Csps[0] = sides.Csps[0] with { CustomerName = "Zzyx Quibble" };
        var rows = new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, "text.trimmed Zzyx Quibble")], [], [], []);

        var outcome = ReconcileCommand.Finish(folder.RequestFor("Data Source=a;Initial Catalog=b", "Data Source=c;Initial Catalog=d", FirstRun), sides.BuildLegacy(), sides.BuildCsps(), rows);

        outcome.ExitCode.ShouldBe(ReconcileCommand.ReportRefused);
        outcome.Summary.ShouldNotBeNull().Refusal.ShouldBe(ReportRefusal.HeldPersonalValue);
        outcome.Summary.Section.ShouldBe("Transformed by reason");
        File.Exists(folder.SummaryPath).ShouldBeFalse();
        outcome.PrivateReport.ShouldNotBeNull().Written.ShouldBeTrue();
    }

    [Theory]
    [InlineData("2026")]
    [InlineData("189")]
    [InlineData(" 2026 ")]
    [InlineData("\u0662\u0660\u0662\u0666")]
    public void ADigitOnlyReadValueIsSkippedBeforeThePrivacyCheck(string planted)
    {
        using var folder = new ReportTempFolder();
        var rows = new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, $"text.trimmed {planted.Trim()}")], [], [], []);

        var outcome = CommittedSummary.Save(folder.SummaryPath, EmptyResult(), rows, [planted], FirstRun);

        outcome.Written.ShouldBeTrue();
        File.Exists(folder.SummaryPath).ShouldBeTrue();
    }

    [Theory]
    [InlineData("ORD-2025-L0001")]
    [InlineData("Zzyx Quibble")]
    [InlineData("zzyx@example.invalid")]
    [InlineData("0917 123 4567")]
    [InlineData("0917-123-4567")]
    [InlineData("U1234")]
    public void AValueThatIsNotOnlyDigitsIsStillRefused(string planted)
    {
        using var folder = new ReportTempFolder();
        var rows = new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, $"text.trimmed {planted}")], [], [], []);

        var outcome = CommittedSummary.Save(folder.SummaryPath, EmptyResult(), rows, [planted], FirstRun);

        outcome.Refusal.ShouldBe(ReportRefusal.HeldPersonalValue);
        File.Exists(folder.SummaryPath).ShouldBeFalse();
    }

    [Fact]
    public void TheSharedPrivacyCheckStillRefusesADigitOnlyValue()
    {
        var verdict = PrivacySelfCheck.Examine("# Title\n\n## Section\n\nrow 2026 here\n", ["2026"], []);

        verdict.Verdict.ShouldBe(PrivacyVerdict.HeldPersonalValue);
        verdict.Section.ShouldBe("Section");
    }

    [Fact]
    public async Task ALegacyValueThatIsOneOfTheSummaryOwnWordsIsNotAClash()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            await harness.Restore.ExecuteTestSqlAsync("UPDATE [OrderItems] SET [Description] = 'Numbers' WHERE [OrderItemId] = 1", TestContext.Current.CancellationToken);
            using var folder = new ReportTempFolder();

            var outcome = await ReconcileAsync(harness, folder, FirstRun);

            outcome.Summary.ShouldNotBeNull().Written.ShouldBeTrue();
            File.Exists(folder.SummaryPath).ShouldBeTrue();
        }
    }

    [Fact]
    public async Task TheDatabaseAndServerNamesOfTheRunAreNeverInTheSummary()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new ReportTempFolder();
            await ReconcileAsync(harness, folder, FirstRun);

            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);

            text.ShouldNotContain(harness.RestoreDatabaseName);
            text.ShouldNotContain(harness.TargetDatabaseName);
            text.ShouldNotContain("localdb", Case.Insensitive);
            text.ShouldNotContain("SENTINEL", Case.Insensitive);
            text.ShouldNotContain("example.invalid");
        }
    }

    [Theory]
    [InlineData(true, true, ReconcileCommand.Unexplained, true)]
    [InlineData(false, true, ReconcileCommand.ReportRefused, true)]
    [InlineData(true, false, ReconcileCommand.Unexplained, false)]
    [InlineData(false, false, ReconcileCommand.Passed, false)]
    public void AnUnexplainedResultAlwaysExitsTwoAndARefusedReportIsStillReported(bool unexplained, bool refuseReport, int exit, bool refused)
    {
        using var folder = new ReportTempFolder();
        var sides = ReconcileTestSides.Clean();
        if (unexplained)
        {
            sides.Csps[0] = sides.Csps[0] with { Total = 5555.55m };
        }

        var rows = refuseReport ? new RowComparisonResult([new TransformedRow(ReconcileEntity.Orders, 1, "text.trimmed Zzyx Quibble")], [], [], []) : RowComparisonResult.Empty;
        var name = refuseReport ? "Zzyx Quibble" : "A";
        sides.Orders[0].OrderName = name;
        sides.Csps[0] = sides.Csps[0] with { CustomerName = name };
        var request = folder.RequestFor("Data Source=a;Initial Catalog=b", "Data Source=c;Initial Catalog=d", FirstRun);

        var outcome = ReconcileCommand.Finish(request, sides.BuildLegacy(), sides.BuildCsps(), rows);

        outcome.ExitCode.ShouldBe(exit);
        outcome.Result.Passed.ShouldBe(!unexplained);
        outcome.ReportsRefused.ShouldBe(refused);
    }

    private static ReconcileOutcome FinishInto(ReportTempFolder folder, ReconcileTestSides sides) =>
        ReconcileCommand.Finish(folder.RequestFor("Data Source=a;Initial Catalog=b", "Data Source=c;Initial Catalog=d", FirstRun), sides.BuildLegacy(), sides.BuildCsps());

    private static ReconcileDatabase Kind(bool live) => live ? ReconcileDatabase.Live : ReconcileDatabase.Rehearsal;

    private static ReconciliationResult EmptyResult() => Reconciler.Compare(LegacySide.Empty, CspsSide.Empty);

    private static Regex AsAmount(string amount) => new($@"(?<![\d.,]){Regex.Escape(amount)}(?![\d])", RegexOptions.CultureInvariant);

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness, ReportTempFolder folder, DateTimeOffset now) =>
        ReconcileCommand.RunAsync(
            new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, folder.PrivateFolder, folder.SummaryPath, Clock(now), folder.Root),
            TestContext.Current.CancellationToken);

    // A clock that reads the given instant and shows it at -06:00, so the report timestamps are fixed.
    private static FakeTimeProvider Clock(DateTimeOffset now)
    {
        var clock = new FakeTimeProvider(now);
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(-6), "Test", "Test"));
        return clock;
    }

    private static async Task<string> ReadPrivateAsync(ReportTempFolder folder)
    {
        var file = Directory.GetFiles(folder.PrivateFolder, "reconciliation-*.md").ShouldHaveSingleItem();
        return await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken);
    }

    // The text under one "## " heading, up to the next one.
    private static string Section(string text, string heading)
    {
        var start = text.IndexOf($"\n## {heading}\n", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"The report has no '{heading}' section.");
        var next = text.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        return next < 0 ? text[start..] : text[start..next];
    }

    private static string WithoutTimestamp(string text) =>
        string.Join('\n', text.Split('\n').Where(static line => !line.StartsWith("*Created:", StringComparison.Ordinal)));

    private static async Task MovePaymentAmountAsync(ToolHarness harness, decimal from, decimal to)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var moved = await context.Set<OrderPayment>().Where(payment => payment.Amount == from)
                .ExecuteUpdateAsync(setters => setters.SetProperty(payment => payment.Amount, to), TestContext.Current.CancellationToken);
            moved.ShouldBe(1);
        }
    }

    private static ConfirmedPeople ConfirmedPeopleWithThirdMatched() =>
        new(
            [
                new ConfirmedPair("Legacy staff 1", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
                new ConfirmedPair("Legacy staff 2", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
                new ConfirmedPair("Legacy staff 3", true, PeopleMatchedBy.UserName, PeopleRoleCheck.Passes, false, Roles.Admin),
            ],
            new PeopleCounts(0, 1, 0, 2, 0, 0, 0));

    private static async Task AddAdminAsync(ToolHarness harness, string email)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var roleId = await context.Roles.Where(static role => role.Name == Roles.Admin).Select(static role => role.Id).SingleAsync(token);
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
                EmailConfirmed = true,
                PasswordHash = "AAAA",
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId });
            await context.SaveChangesAsync(token);
        }
    }
}
