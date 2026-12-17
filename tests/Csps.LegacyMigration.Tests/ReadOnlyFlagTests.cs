using System.Globalization;
using System.Text.RegularExpressions;
using Csps.LegacyMigration.Hosting;
using Microsoft.Data.SqlClient;

[assembly: AssemblyFixture(typeof(Csps.LegacyMigration.Tests.FlagSummaryFixture))]

namespace Csps.LegacyMigration.Tests;

/// <summary>Writes one line when the test run ends: what the harness did about the fake restore's read-only flag.</summary>
public sealed class FlagSummaryFixture : IAsyncDisposable
{
    public ValueTask DisposeAsync()
    {
        var line = ReadOnlyFlagLog.Summary();
        TestContext.Current.SendDiagnosticMessage(line);
        Console.Out.WriteLine(line);
        return ValueTask.CompletedTask;
    }
}

/// <summary>
/// 16 D-85 and D-83: what the harness does about the fake restore's read-only flag. The tool gets the restore the way production does, every switch
/// is confirmed before the tool reads, a loss fails the test that saw it with one line (time, test, database, three views, switches), and no test
/// switches the restore itself. Made-up data only.
/// </summary>
public sealed partial class ReadOnlyFlagTests(FlagSummaryFixture summary)
{
    private readonly FlagSummaryFixture _summary = summary;

    [GeneratedRegex(@"time=(?<time>\S+) test=""(?<test>[^""]+)"" database=(?<db>CSPS_Test_\S+) master=(?<master>True|False) own=(?<own>True|False) fresh=(?<fresh>True|False) fresh-rows=(?<rows>\d+) switches=(?<switches>\S*)", RegexOptions.None, 2000)]
    private static partial Regex LineShape();

    [GeneratedRegex(@"\.Make(ReadOnly|Writable)Async\(", RegexOptions.None, 2000)]
    private static partial Regex RestoreSwitchCall();

    [Fact]
    public void TheSummaryFixtureIsCreatedForThisClass() => _summary.ShouldNotBeNull();

    [Fact]
    public async Task ALossAfterTheSwitchFailsTheTestAtOnceWithItsLine()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var armedBefore = ReadOnlyFlagLog.ArmedLosses;
            var unarmedBefore = ReadOnlyFlagLog.UnarmedLosses;
            await harness.PrepareRealRunAsync();
            var calls = harness.ToolCalls;
            harness.ArmReadOnlyLoss(1);

            var failure = await Should.ThrowAsync<InvalidOperationException>(() => harness.RunAsync("import"));

            harness.ToolCalls.ShouldBe(calls + 1);
            ReadOnlyFlagLog.ArmedLosses.ShouldBe(armedBefore + 1);
            ReadOnlyFlagLog.UnarmedLosses.ShouldBe(unarmedBefore);
            failure.Message.ShouldContain("armed by the test");
            failure.Message.ShouldNotContain("Data Source", Case.Insensitive);
            var match = LineShape().Match(failure.Message);
            match.Success.ShouldBeTrue(failure.Message);
            DateTimeOffset.Parse(match.Groups["time"].Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).Offset.ShouldBe(TimeSpan.Zero);
            match.Groups["test"].Value.ShouldContain(nameof(ALossAfterTheSwitchFailsTheTestAtOnceWithItsLine));
            match.Groups["db"].Value.ShouldBe(harness.RestoreDatabaseName);
            match.Groups["rows"].Value.ShouldBe("1");
            match.Groups["switches"].Value.ShouldContain("read-only@");
            match.Groups["switches"].Value.ShouldContain("writable@");
            harness.FlagLines.ShouldContain(static line => line.Contains("armed by the test", StringComparison.Ordinal));
            (await harness.OrderCountAsync()).ShouldBe(0);
        }
    }

    [Fact]
    public async Task TheHarnessKeepsEverySwitchItMadeWithItsTime()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            (await harness.RunAsync("dry-run")).ExitCode.ShouldBe(Program.Succeeded);

            var directions = harness.Switches.Select(static e => e.Direction).ToList();
            directions.First().ShouldBe("read-only");
            directions.Last().ShouldBe("writable");
            directions.Count(static d => d == "read-only").ShouldBeGreaterThanOrEqualTo(2);
            directions.Count(static d => d == "writable").ShouldBe(1);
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

    [Fact]
    public async Task TheToolIsGivenAnUnpooledRestoreConnectionLikeProduction()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            new SqlConnectionStringBuilder(harness.Seams.SourceConnection).Pooling.ShouldBeFalse();
            new SqlConnectionStringBuilder(MigrationSeams.ForOwnerPc().SourceConnection).Pooling.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task ASwitchWaitsForTwoAgreeingReadsAndShowsTheWait()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var wholeRun = ReadOnlyFlagLog.Waits;
            harness.ArmReadLag(3);

            await harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken);

            harness.Waits.ShouldBeGreaterThanOrEqualTo(3);
            ReadOnlyFlagLog.Waits.ShouldBeGreaterThanOrEqualTo(wholeRun + 3);
            harness.FlagLines.ShouldHaveSingleItem().ShouldContain("after " + harness.Waits.ToString(CultureInfo.InvariantCulture) + " waits");
            (await harness.ReadViewsAsync(TestContext.Current.CancellationToken)).AllReadOnly.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task ALagThatNeverSettlesFailsTheSwitchWithItsLine()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.ConfirmationLimit = TimeSpan.FromMilliseconds(300);
            harness.ArmReadLag(int.MaxValue);

            var failure = await Should.ThrowAsync<InvalidOperationException>(() => harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken));

            var match = LineShape().Match(failure.Message);
            match.Success.ShouldBeTrue(failure.Message);
            match.Groups["db"].Value.ShouldBe(harness.RestoreDatabaseName);
            failure.Message.ShouldContain("waits=");
            failure.Message.ShouldNotContain("Data Source", Case.Insensitive);
        }
    }

    [Fact]
    public async Task ARunDirectRunsTheToolOnceOnAConfirmedRestore()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var calls = harness.ToolCalls;
            var seamsBuilt = 0;

            var run = await harness.RunDirectAsync(
                () =>
                {
                    seamsBuilt++;
                    return harness.Seams;
                },
                ["dry-run"],
                TestContext.Current.CancellationToken);

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            seamsBuilt.ShouldBe(1);
            harness.ToolCalls.ShouldBe(calls + 1);
        }
    }

    [Fact]
    public async Task ARunDirectOnALostFlagFailsTheTest()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            await harness.LoseTheFlagOnPurposeAsync(TestContext.Current.CancellationToken);
            var calls = harness.ToolCalls;

            var failure = await Should.ThrowAsync<InvalidOperationException>(
                () => harness.RunDirectAsync(() => harness.Seams, ["dry-run"], TestContext.Current.CancellationToken));

            harness.ToolCalls.ShouldBe(calls);
            LineShape().IsMatch(failure.Message).ShouldBeTrue(failure.Message);
        }
    }

    [Fact]
    public void NoTestOutsideTheHarnessSwitchesTheRestore()
    {
        RestoreSwitchCall().IsMatch("await harness.Restore.MakeReadOnlyAsync(token);").ShouldBeTrue("the scan must see a call");
        RestoreSwitchCall().IsMatch("await harness.Restore.MakeWritableAsync(token);").ShouldBeTrue("the scan must see a call");

        var folder = Path.Combine(FindRepoRoot(), "tests", "Csps.LegacyMigration.Tests");
        var offenders = Directory.EnumerateFiles(folder, "*.cs", SearchOption.TopDirectoryOnly)
            .Where(static file => Path.GetFileName(file) is not ("ToolHarness.cs" or nameof(ReadOnlyFlagTests) + ".cs"))
            .Where(file => File.ReadLines(file).Any(line => RestoreSwitchCall().IsMatch(line)))
            .Select(static file => Path.GetFileName(file))
            .ToList();

        offenders.ShouldBeEmpty("Only the harness switches the fake restore, so every switch is confirmed before the tool reads.");
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The solution folder was not found.");
    }
}
