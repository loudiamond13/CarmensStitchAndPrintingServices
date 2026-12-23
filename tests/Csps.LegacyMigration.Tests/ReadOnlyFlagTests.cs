using System.Globalization;
using System.Text.RegularExpressions;
using Csps.LegacyMigration.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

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
    // The kit's two switch names and the two option words, built from parts so this file holds none of them.
    private static readonly string[] SwitchWords =
    [
        string.Concat("Make", "ReadOnly", "Async"),
        string.Concat("Make", "Writable", "Async"),
        string.Concat("READ", "_ONLY"),
        string.Concat("READ", "_WRITE"),
    ];

    private readonly FlagSummaryFixture _summary = summary;

    [GeneratedRegex(@"time=(?<time>\S+) test=""(?<test>[^""]+)"" database=(?<db>CSPS_Test_\S+) master=(?<master>True|False) own=(?<own>True|False) fresh=(?<fresh>True|False) fresh-rows=(?<rows>\d+) switches=(?<switches>\S*)", RegexOptions.None, 2000)]
    private static partial Regex LineShape();

    [GeneratedRegex(@"and (\d+) repeated switches", RegexOptions.None, 2000)]
    private static partial Regex RepeatCount();

    [GeneratedRegex(@"waits=\d+, repeats=(\d+)\)", RegexOptions.None, 2000)]
    private static partial Regex FailureRepeats();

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
            harness.ConfirmationLimit = TimeSpan.FromMilliseconds(500);
            await harness.LoseTheFlagOnPurposeAsync(TestContext.Current.CancellationToken);
            var calls = harness.ToolCalls;

            var failure = await Should.ThrowAsync<InvalidOperationException>(
                () => harness.RunDirectAsync(() => harness.Seams, ["dry-run"], TestContext.Current.CancellationToken));

            harness.ToolCalls.ShouldBe(calls);
            LineShape().IsMatch(failure.Message).ShouldBeTrue(failure.Message);
            failure.Message.ShouldContain("armed by the test");
        }
    }

    [Fact]
    public async Task ARepeatedSwitchIsCountedShownAndKeepsThePinOpen()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var wholeRun = ReadOnlyFlagLog.Repeats;
            harness.RepeatAfter = TimeSpan.FromMilliseconds(200);
            harness.ArmReadLag(8);

            await harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken);

            harness.Repeats.ShouldBeGreaterThanOrEqualTo(1);
            ReadOnlyFlagLog.Repeats.ShouldBeGreaterThanOrEqualTo(wholeRun + 1);
            var line = harness.FlagLines.ShouldHaveSingleItem();
            var shown = RepeatCount().Match(line);
            shown.Success.ShouldBeTrue(line);
            shown.Groups[1].Value.ShouldBe(harness.Repeats.ToString(CultureInfo.InvariantCulture));
            harness.Switches.Count(static e => e.Direction == "read-only").ShouldBeGreaterThanOrEqualTo(2);
            harness.PinIsOpen.ShouldBeTrue();
            (await harness.ReadViewsAsync(TestContext.Current.CancellationToken)).AllReadOnly.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task TheFailureLineOfASwitchThatNeverSettlesCarriesItsRepeatCount()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.RepeatAfter = TimeSpan.FromMilliseconds(150);
            harness.ConfirmationLimit = TimeSpan.FromMilliseconds(600);
            harness.ArmReadLag(int.MaxValue);

            var failure = await Should.ThrowAsync<InvalidOperationException>(() => harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken));

            LineShape().IsMatch(failure.Message).ShouldBeTrue(failure.Message);
            var repeats = FailureRepeats().Match(failure.Message);
            repeats.Success.ShouldBeTrue(failure.Message);
            int.Parse(repeats.Groups[1].Value, CultureInfo.InvariantCulture).ShouldBeGreaterThanOrEqualTo(1);
            failure.Message.ShouldNotContain("Data Source", Case.Insensitive);
        }
    }

    [Fact]
    public async Task TheTwoAgreeingReadsAreAGapApart()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.ReadGap = TimeSpan.FromMilliseconds(400);

            await harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken);

            var reads = harness.Reads;
            reads.Count.ShouldBeGreaterThanOrEqualTo(2);
            (reads[^1].Start - reads[^2].End).ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(350));
        }
    }

    [Fact]
    public async Task TheConfirmBeforeADirectRunNeedsTwoAgreeingReadsAndWaitsOutALag()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var waitsBefore = harness.Waits;
            harness.ArmReadLag(2);

            var run = await harness.RunDirectAsync(() => harness.Seams, ["dry-run"], TestContext.Current.CancellationToken);

            run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
            harness.Waits.ShouldBeGreaterThanOrEqualTo(waitsBefore + 2);
            harness.Reads.Count.ShouldBeGreaterThanOrEqualTo(4);
        }
    }

    [Fact]
    public async Task ADirectRunThatTheToolReportsAsLostFailsTheTestWithItsLine()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var calls = harness.ToolCalls;
            var armedBefore = ReadOnlyFlagLog.ArmedLosses;
            var unarmedBefore = ReadOnlyFlagLog.UnarmedLosses;
            harness.ArmLossAfterTheNextConfirm();

            var failure = await Should.ThrowAsync<InvalidOperationException>(
                () => harness.RunDirectAsync(() => harness.Seams, ["import"], TestContext.Current.CancellationToken));

            harness.ToolCalls.ShouldBe(calls + 1);
            failure.Message.ShouldContain("armed by the test");
            LineShape().IsMatch(failure.Message).ShouldBeTrue(failure.Message);
            ReadOnlyFlagLog.ArmedLosses.ShouldBe(armedBefore + 1);
            ReadOnlyFlagLog.UnarmedLosses.ShouldBe(unarmedBefore);
        }
    }

    [Fact]
    public async Task AnErrorWhileSwitchingBackDoesNotReplaceTheFailureOfTheRun()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            harness.ArmReadOnlyLoss(1);
            harness.ArmSwitchBackFailure();

            var failure = await Should.ThrowAsync<InvalidOperationException>(() => harness.RunAsync("import"));

            failure.Message.ShouldContain("was lost");
            harness.FlagLines.ShouldContain(static line => line.Contains("Switch back failed", StringComparison.Ordinal));
        }

        var second = await ToolHarness.CreateAsync();
        await using (second)
        {
            second.ArmSwitchBackFailure();

            var failure = await Should.ThrowAsync<InvalidOperationException>(() => second.RunAsync("dry-run"));

            failure.Message.ShouldContain("switch back was refused");
            await ShouldBeWritableAsync(second);
        }
    }

    // The armed failure comes after the real switch back, so the restore is writable and nothing holds it open.
    private static async Task ShouldBeWritableAsync(ToolHarness harness)
    {
        harness.PinIsOpen.ShouldBeFalse();
        harness.Switches[^1].Direction.ShouldBe("writable");
        (await harness.CatalogFactsAsync(harness.RestoreDatabaseName)).IsReadOnly.ShouldBeFalse();
    }

    [Fact]
    public async Task TheSwitchTurnsAutoCloseOffOnTheFakeRestore()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            // The CI container creates databases with the setting off, so it is turned on first.
            await harness.Restore.ExecuteTestSqlAsync("ALTER DATABASE CURRENT SET AUTO_CLOSE ON", TestContext.Current.CancellationToken);

            await harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken);

            var master = new SqlConnectionStringBuilder(harness.Restore.ConnectionString) { InitialCatalog = "master", Pooling = false }.ConnectionString;
            var context = new AutoCloseContext(new DbContextOptionsBuilder<AutoCloseContext>().UseSqlServer(master).Options);
            await using (context)
            {
                (await context.Databases.SingleAsync(row => row.Name == harness.RestoreDatabaseName, TestContext.Current.CancellationToken)).IsAutoCloseOn.ShouldBeFalse();
            }
        }
    }

    private sealed class AutoCloseContext(DbContextOptions<AutoCloseContext> options) : DbContext(options)
    {
        public DbSet<AutoCloseRow> Databases => Set<AutoCloseRow>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<AutoCloseRow>(static row =>
            {
                row.HasNoKey().ToView("databases", "sys");
                row.Property(static r => r.Name).HasColumnName("name");
                row.Property(static r => r.IsAutoCloseOn).HasColumnName("is_auto_close_on");
            });
    }

    private sealed class AutoCloseRow
    {
        public string Name { get; init; } = string.Empty;

        public bool IsAutoCloseOn { get; init; }
    }

    [Fact]
    public async Task AViewReadErrorIsShownWithTheViewsOfTheReadBeforeIt()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var wholeRun = ReadOnlyFlagLog.Waits;
            var armed = new TimeoutException("private text that must stay out of the line");
            harness.ArmReadLag(1);
            harness.ArmViewReadFailure(armed, afterReads: 1);

            (await Should.ThrowAsync<TimeoutException>(() => harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken))).ShouldBeSameAs(armed);

            var line = harness.FlagLines.ShouldHaveSingleItem();
            line.ShouldStartWith("Read-only flag read failed: ");
            line.ShouldMatch(@"master=(True|False) own=(True|False) fresh=(True|False) fresh-rows=\d+ waits=1 ");
            line.ShouldNotContain("private text");
            harness.Waits.ShouldBe(1);
            ReadOnlyFlagLog.Waits.ShouldBeGreaterThanOrEqualTo(wholeRun + 1);
        }
    }

    [Fact]
    public async Task AFailedSwitchIsNotShownAsAFailedRead()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.ArmReadOnlySwitchFailure(new TimeoutException("private text that must stay out of the line"));

            await Should.ThrowAsync<TimeoutException>(() => harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken));

            var line = harness.FlagLines.ShouldHaveSingleItem();
            line.ShouldStartWith("Read-only flag switch failed: ");
            line.ShouldContain("views=none");
            line.ShouldNotContain("private text");
        }
    }

    [Fact]
    public async Task AFailedRepeatedSwitchIsShownAsAFailedSwitchWithTheLastViews()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            harness.RepeatAfter = TimeSpan.Zero;
            harness.ArmReadLag(int.MaxValue);
            harness.ArmReadOnlySwitchFailure(new TimeoutException("private text that must stay out of the line"), afterSwitches: 1);

            await Should.ThrowAsync<TimeoutException>(() => harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken));

            var line = harness.FlagLines.ShouldHaveSingleItem();
            line.ShouldStartWith("Read-only flag switch failed: ");
            line.ShouldContain("repeats=1");
            line.ShouldNotContain("views=none");
        }
    }

    [Fact]
    public async Task AViewReadErrorOnTheFirstReadHasNoViewsAndOnlyItsTypeName()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var armed = new TimeoutException("private text that must stay out of the line");
            harness.ArmViewReadFailure(armed);

            var failure = await Should.ThrowAsync<TimeoutException>(() => harness.SwitchRestoreReadOnlyAsync(TestContext.Current.CancellationToken));

            failure.ShouldBeSameAs(armed);
            var line = harness.FlagLines.ShouldHaveSingleItem();
            line.ShouldContain("views=none");
            line.ShouldContain("waits=0");
            line.ShouldContain("repeats=0");
            line.ShouldContain("error=TimeoutException");
            line.ShouldNotContain("private text");
        }
    }

    [Fact]
    public void NoTestOutsideTheHarnessSwitchesTheRestore()
    {
        var offenders = FilesHoldingASwitch(allowed: ["ToolHarness.cs"]);

        offenders.ShouldBeEmpty("Only the harness switches the fake restore, so every switch is confirmed before the tool reads.");
    }

    [Fact]
    public void TheScanReadsTheRealHarnessFile()
    {
        FilesHoldingASwitch(allowed: []).ShouldBe(["ToolHarness.cs"]);
    }

    [Fact]
    public void TheSwitchRuleSeesACallAMethodGroupAndRawOptionText()
    {
        HoldsASwitch($"await harness.Restore.{SwitchWords[0]}(token);").ShouldBeTrue("a call");
        HoldsASwitch($"var later = harness.Restore.{SwitchWords[1]};").ShouldBeTrue("a method group");
        HoldsASwitch($"ALTER DATABASE x SET {SwitchWords[2]} WITH ROLLBACK IMMEDIATE").ShouldBeTrue("raw option text");
        HoldsASwitch($"alter database x set {SwitchWords[3].ToLowerInvariant()}").ShouldBeTrue("raw option text in lower case");
        HoldsASwitch("await harness.SwitchRestoreReadOnlyAsync(token);").ShouldBeFalse("the harness's own switch is not a kit switch");
        HoldsASwitch("var views = await harness.ReadViewsAsync(token);").ShouldBeFalse("an ordinary line");
    }

    private static bool HoldsASwitch(string line) => SwitchWords.Any(word => line.Contains(word, StringComparison.OrdinalIgnoreCase));

    // This guards against honest mistakes. It reads source text line by line, so it cannot see words built from parts, a call by reflection or
    // SQL text put together at run time, and it covers this test project only.
    // Every source file of the test project, subfolders included and build output left out, that holds a switch and is not allowed to.
    private static List<string> FilesHoldingASwitch(string[] allowed)
    {
        var folder = Path.Combine(FindRepoRoot(), "tests", "Csps.LegacyMigration.Tests");
        return [.. Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(folder, file))
            .Where(static path => path.Split(Path.DirectorySeparatorChar).All(static part => part is not ("bin" or "obj")))
            .Where(path => !allowed.Contains(path, StringComparer.Ordinal))
            .Where(path => File.ReadLines(Path.Combine(folder, path)).Any(HoldsASwitch))
            .Order(StringComparer.Ordinal)];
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
