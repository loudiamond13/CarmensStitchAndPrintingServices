using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Domain.Orders;
using Csps.LegacyMigration.Reconciliation;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The two reconciliation reports (16 D-09 to D-11, D-15, D-16): the committed counts-only summary and the private full report. Every fact
/// writes to a temp folder whose path holds a <c>_local</c> segment, never to the real <c>_local/</c> or to <c>.planning/</c>.
/// </summary>
public sealed partial class ReportTests
{
    private static readonly DateTimeOffset FirstRun = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AReconcileRunWritesTheCountsOnlySummaryWithMatchForEverySum()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            using var folder = new TempFolder();

            var outcome = await ReconcileAsync(harness, folder, FirstRun);

            outcome.ExitCode.ShouldBe(ReconcileCommand.Passed, string.Join(Environment.NewLine, outcome.Result.SummaryLines()));
            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
            text.ShouldStartWith("# Legacy reconciliation summary");
            text.ShouldContain("*Created: 2026-12-16T11:00:00-06:00 · Updated: 2026-12-16T11:00:00-06:00*");
            text.ShouldContain("Result: pass");
            text.ShouldContain("| Orders | 3 | 3 | 0 | 0 |");
            text.ShouldContain("| Order items | 4 | 4 | 0 | 0 |");
            text.ShouldContain("| Payments | 3 | 2 | 1 | 0 |");
            text.ShouldContain("| Money transfers | 2 | not measured | 2 | 0 |");
            text.ShouldContain("| transfers-skipped | 15 D-36 | 2 |");
            text.ShouldContain("| payments-deleted-as-notes | 15 D-34 | 1 |");
            foreach (var sum in new[] { "Items", "Payments kept", "Discounts", "Order expenses", "Company expenses" })
            {
                text.ShouldContain($"| {sum} | match |");
            }

            text.ShouldNotContain("differ |");
            text.ShouldNotContain('₱', "no peso sign");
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
            using var folder = new TempFolder();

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
            using var folder = new TempFolder();

            await ReconcileAsync(harness, folder, FirstRun);
            await ReconcileAsync(harness, folder, FirstRun.AddDays(2));

            var text = await File.ReadAllTextAsync(folder.SummaryPath, TestContext.Current.CancellationToken);
            text.ShouldContain("*Created: 2026-12-16T11:00:00-06:00 · Updated: 2026-12-18T11:00:00-06:00*");
        }
    }

    private static Regex AsAmount(string amount) => new($@"(?<![\d.,]){Regex.Escape(amount)}(?![\d])", RegexOptions.CultureInvariant);

    private static Task<ReconcileOutcome> ReconcileAsync(ToolHarness harness, TempFolder folder, DateTimeOffset now, string? summaryPath = null, string? privateFolder = null) =>
        ReconcileCommand.RunAsync(
            new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, privateFolder, summaryPath ?? folder.SummaryPath, Clock(now)),
            TestContext.Current.CancellationToken);

    // A clock that reads the given instant and shows it at -06:00, so the report timestamps are fixed.
    private static FakeTimeProvider Clock(DateTimeOffset now)
    {
        var clock = new FakeTimeProvider(now);
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(-6), "Test", "Test"));
        return clock;
    }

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

    /// <summary>A temp folder with a <c>_local</c> segment, deleted on disposal.</summary>
    private sealed class TempFolder : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "csps-report-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));

        public string PrivateFolder => Path.Combine(_root, "_local", "legacy-migration");

        public string SummaryPath => Path.Combine(_root, "committed", "16-RECONCILIATION-SUMMARY.md");

        public void Dispose()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
    }
}
