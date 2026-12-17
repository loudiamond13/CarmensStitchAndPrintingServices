using System.Globalization;
using System.Text.RegularExpressions;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-85 and D-83: what the harness does about the fake restore's read-only flag. Every loss it sees is shown with its time, the test, the made-up
/// database name and three views of the flag, so it can be matched with the instance's error log. Made-up data only.
/// </summary>
public sealed partial class ReadOnlyFlagTests
{
    [GeneratedRegex(@"time=(?<time>\S+) test=""(?<test>[^""]+)"" database=(?<db>CSPS_Test_\S+) master=(?<master>True|False) own=(?<own>True|False) fresh=(?<fresh>True|False) fresh-rows=(?<rows>\d+) switches=(?<switches>\S*)", RegexOptions.None, 2000)]
    private static partial Regex LineShape();

    [Fact]
    public async Task ARetryLineHoldsTheTimeTheTestAndTheThreeViews()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.ArmReadOnlyLoss(1);

            var run = await harness.DryRunAsync();

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            var line = harness.RetryLines.ShouldHaveSingleItem();
            line.ShouldNotContain("Data Source", Case.Insensitive);
            var match = LineShape().Match(line);
            match.Success.ShouldBeTrue(line);
            DateTimeOffset.Parse(match.Groups["time"].Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).Offset.ShouldBe(TimeSpan.Zero);
            match.Groups["test"].Value.ShouldContain(nameof(ARetryLineHoldsTheTimeTheTestAndTheThreeViews));
            match.Groups["db"].Value.ShouldBe(harness.RestoreDatabaseName);
            match.Groups["rows"].Value.ShouldBe("1");
            match.Groups["switches"].Value.Split(';').Length.ShouldBe(2);
            match.Groups["switches"].Value.ShouldContain("read-only@");
            match.Groups["switches"].Value.ShouldContain("writable@");
        }
    }

    [Fact]
    public async Task TheHarnessKeepsEverySwitchItMadeWithItsTime()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();

            harness.Switches.Select(static e => e.Direction).ShouldBe(["read-only", "read-only"]);
            var times = harness.Switches.Select(static e => DateTimeOffset.Parse(e.Utc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)).ToList();
            times.ShouldBe(times.Order().ToList());
        }
    }

    [Fact]
    public async Task TheFreshViewReportsTheRowsItSaw()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();

            var views = await harness.ReadViewsAsync(TestContext.Current.CancellationToken);

            views.FreshRows.ShouldBe(1);
            views.Fresh.ShouldBe(views.Master);
            views.Fresh.ShouldBeTrue();
            views.AllReadOnly.ShouldBeTrue();
        }
    }
}
