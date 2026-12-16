using Csps.LegacyMigration.Hosting;
using Csps.Testing;

namespace Csps.LegacyMigration.Tests;

public sealed class ProgramTests
{
    // Dummy strings: a usage error is answered before any database is opened.
    private static readonly MigrationSeams DummySeams = new("dummy-source", "dummy-target", TimeProvider.System);

    [Theory]
    [InlineData]
    [InlineData("unknown")]
    [InlineData("Import")]
    [InlineData("--bogus")]
    [InlineData("--bogus", "x")]
    public async Task NoVerbAnUnknownVerbOrAnOptionWithNoVerbIsAUsageError(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(args, DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldStartWith("Usage:");
        output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task AConnectionStringOnTheCommandLineIsRefusedAndNeverPrinted()
    {
        const string Secret = "Server=example.invalid;Password=not-a-real-password";
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(["--source", Secret], DummySeams, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldNotContain(Secret);
        error.ToString().ShouldNotContain("Server=");
        output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public void TheOwnerPcDefaultsPointAtTheRestoreAndTheRehearsalDatabaseOnLocalDb()
    {
        var seams = MigrationSeams.ForOwnerPc();

        seams.SourceConnection.ShouldContain("CSPS_Legacy_Restore");
        seams.LocalTargetConnection.ShouldContain("CSPS_Rehearsal");
        seams.SourceConnection.ShouldContain(@"(localdb)\MSSQLLocalDB");
        seams.LocalTargetConnection.ShouldContain(@"(localdb)\MSSQLLocalDB");
        seams.Time.ShouldBeSameAs(TimeProvider.System);
    }

    [Fact]
    public async Task TheHarnessDrivesTheToolOverAFakeRestoreAndAMigratedTarget()
    {
        string restoreConnection;
        string targetConnection;
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            TestDatabaseName.IsDisposable(harness.RestoreDatabaseName).ShouldBeTrue();
            TestDatabaseName.IsDisposable(harness.TargetDatabaseName).ShouldBeTrue();
            harness.RestoreDatabaseName.ShouldNotBe(harness.TargetDatabaseName);
            restoreConnection = harness.Seams.SourceConnection;
            targetConnection = harness.Seams.LocalTargetConnection;
            (await ToolHarness.CanConnectAsync(restoreConnection)).ShouldBeTrue();
            (await ToolHarness.CanConnectAsync(targetConnection)).ShouldBeTrue();

            var run = await harness.RunAsync();

            run.ExitCode.ShouldBe(Program.UsageError);
            run.Error.ShouldStartWith("Usage:");
            run.Output.ShouldBeEmpty();
        }

        (await ToolHarness.CanConnectAsync(restoreConnection)).ShouldBeFalse();
        (await ToolHarness.CanConnectAsync(targetConnection)).ShouldBeFalse();
    }
}
