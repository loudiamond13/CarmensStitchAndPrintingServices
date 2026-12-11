using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The review verb end to end on a fake restore and a fake live copy. Made-up rows in throwaway CSPS_Test databases only.</summary>
public sealed class ReviewRunnerTests
{
    private const string DiscoveryFolder = "legacy-discovery";

    [Fact]
    public async Task ALiveCopyThatIsNotTheDrillDatabaseIsRefusedBeforeAnyReadAndNothingIsWritten()
    {
        var targets = new DiscoveryTargets(LegacySource.ConnectionString, Refused("CSPS_Dev"));
        var localRoot = NewLocalRoot();
        using var output = new StringWriter();
        using var error = new StringWriter();

        try
        {
            var exit = await ReviewRunner.RunAsync(targets, localRoot, NewTime(), output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Refused);
            error.ToString().ShouldStartWith("Refused: ");
            output.ToString().ShouldBeEmpty();
            Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
        }
        finally
        {
            DeleteRoot(localRoot);
        }
    }

    [Theory]
    [InlineData("CSPS_Dev")]
    [InlineData("CSPS_E2E")]
    [InlineData("BetsLLC_Dev")]
    [InlineData("master")]
    public async Task EveryOtherLiveCopyDatabaseIsRefused(string database)
    {
        var targets = new DiscoveryTargets(LegacySource.ConnectionString, Refused(database));
        var localRoot = NewLocalRoot();
        using var output = new StringWriter();
        using var error = new StringWriter();

        try
        {
            var exit = await ReviewRunner.RunAsync(targets, localRoot, NewTime(), output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Refused);
            Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
        }
        finally
        {
            DeleteRoot(localRoot);
        }
    }

    [Fact]
    public async Task ARestoreTheLegacyGuardRefusesIsRefusedAndNothingIsWritten()
    {
        var targets = new DiscoveryTargets(Refused("CSPS_Dev"), LiveCopySource.ConnectionString);
        var localRoot = NewLocalRoot();
        using var output = new StringWriter();
        using var error = new StringWriter();

        try
        {
            var exit = await ReviewRunner.RunAsync(targets, localRoot, NewTime(), output, error, TestContext.Current.CancellationToken);

            exit.ShouldBe(Program.Refused);
            error.ToString().ShouldStartWith("Refused: ");
            output.ToString().ShouldBeEmpty();
            Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
        }
        finally
        {
            DeleteRoot(localRoot);
        }
    }

    [Fact]
    public async Task TheGuardedLiveContextReadsStaffWithTheRealStaffReaderWithoutAGuardRefusal()
    {
        var token = TestContext.Current.CancellationToken;
        var live = await FakeLiveCopy.CreateAsync(token);
        await using (live.ConfigureAwait(true))
        {
            var context = LiveCopyReader.Open(live.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                var staff = await LiveCopyReader.ReadStaffAsync(context, token);

                staff.Count.ShouldBe(2);
                staff.ShouldContain(person => person.Id == live.AdminId && person.Role == Roles.Admin && person.Email == FakeLiveCopy.AdminEmail && person.FirstName == FakeLiveCopy.AdminFirstName && person.LastName == FakeLiveCopy.AdminLastName && person.IsActive && !person.IsDeleted);
                staff.ShouldContain(person => person.Id == live.ManagerId && person.Role == Roles.Manager && person.Email == FakeLiveCopy.ManagerEmail);
            }
        }
    }

    [Fact]
    public async Task TheLiveContextRefusesEveryWriteAndChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var live = await FakeLiveCopy.CreateAsync(token);
        await using (live.ConfigureAwait(true))
        {
            var before = await live.UserCountAsync(token);
            var context = LiveCopyReader.Open(live.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                context.Users.Add(new ApplicationUser { Id = Guid.NewGuid(), FirstName = "SENTINEL-NEW", LastName = "SENTINEL-NEW" });
                var save = await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync(token));
                save.InnerException.ShouldBeOfType<InvalidOperationException>().Message.ShouldContain("read-only");
                await Should.ThrowAsync<InvalidOperationException>(() => context.Users.ExecuteDeleteAsync(token));
            }

            (await live.UserCountAsync(token)).ShouldBe(before);
        }
    }

    [Fact]
    public async Task TheFakesGiveOneCountsOnlySummaryOfLegacyUsersAndLiveStaff()
    {
        var token = TestContext.Current.CancellationToken;
        var restore = await FakeLegacyRestore.CreateAsync(token);
        await using (restore.ConfigureAwait(true))
        {
            var live = await FakeLiveCopy.CreateAsync(token);
            await using (live.ConfigureAwait(true))
            {
                var localRoot = NewLocalRoot();
                using var output = new StringWriter();
                using var error = new StringWriter();

                try
                {
                    var exit = await ReviewRunner.RunAsync(new DiscoveryTargets(restore.ConnectionString, live.ConnectionString), localRoot, NewTime(), output, error, token);

                    exit.ShouldBe(Program.Succeeded, error.ToString());
                    var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "review-summary-*.md").ShouldHaveSingleItem();
                    var lines = await File.ReadAllLinesAsync(file, token);
                    lines[0].ShouldBe("# Legacy review summary (counts only)");
                    lines[1].ShouldStartWith("*Created: ");
                    lines.ShouldContain("Legacy users: 3");
                    lines.ShouldContain("CSPS staff on the live copy: 2");

                    var console = output.ToString();
                    console.ShouldContain("Review summary (counts only): _local/legacy-discovery/review-summary-");
                    console.ShouldContain("Legacy users: 3");
                    console.ShouldContain("CSPS staff on the live copy: 2");
                    console.ShouldNotContain("SENTINEL", Case.Insensitive);
                    console.ShouldNotContain("example.invalid", Case.Insensitive);
                    error.ToString().ShouldBeEmpty();
                }
                finally
                {
                    DeleteRoot(localRoot);
                }
            }
        }
    }

    [Fact]
    public async Task ARestoreThatChangedDuringTheRunFailsAndWritesNoFile()
    {
        var token = TestContext.Current.CancellationToken;
        var restore = await FakeLegacyRestore.CreateAsync(token);
        await using (restore.ConfigureAwait(true))
        {
            var live = await FakeLiveCopy.CreateAsync(token);
            await using (live.ConfigureAwait(true))
            {
                var localRoot = NewLocalRoot();
                using var output = new StringWriter();
                using var error = new StringWriter();
                var hooks = new FitCheckHooks(BetweenEvidence: ct => restore.AddRowAsync(new FullOrdersRow { OrderId = 99, OrderName = FakeLegacyRestore.SentinelName + " Extra" }, ct));

                try
                {
                    var exit = await ReviewRunner.RunAsync(new DiscoveryTargets(restore.ConnectionString, live.ConnectionString), localRoot, NewTime(), output, error, token, hooks);

                    exit.ShouldBe(Program.Failed);
                    error.ToString().TrimEnd().ShouldBe("Failed: the restore changed during the run.");
                    Directory.Exists(Path.Combine(localRoot, DiscoveryFolder)).ShouldBeFalse();
                }
                finally
                {
                    DeleteRoot(localRoot);
                }
            }
        }
    }

    [Fact]
    public async Task TheSummaryNeverHoldsAValueEitherCopyHolds()
    {
        var token = TestContext.Current.CancellationToken;
        var restore = await FakeLegacyRestore.CreateAsync(token);
        await using (restore.ConfigureAwait(true))
        {
            var live = await FakeLiveCopy.CreateAsync(token);
            await using (live.ConfigureAwait(true))
            {
                var localRoot = NewLocalRoot();
                using var output = new StringWriter();
                using var error = new StringWriter();

                try
                {
                    (await ReviewRunner.RunAsync(new DiscoveryTargets(restore.ConnectionString, live.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                    var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "review-summary-*.md").ShouldHaveSingleItem();
                    var text = await File.ReadAllTextAsync(file, token);
                    text.ShouldNotContain("SENTINEL", Case.Insensitive);
                    text.ShouldNotContain("example.invalid", Case.Insensitive);
                    text.ShouldNotContain("₱");
                }
                finally
                {
                    DeleteRoot(localRoot);
                }
            }
        }
    }

    [Fact]
    public async Task AMigratedLiveCopyHasTheHolderCashAndBothOthersAndNoGarments()
    {
        var lines = await SummaryLinesAsync(static (_, _) => Task.CompletedTask);

        lines.ShouldContain("Legacy holder present: yes");
        lines.ShouldContain("Cash payment method: yes");
        lines.ShouldContain("Others (order expenses): yes");
        lines.ShouldContain("Others (company expenses): yes");
        lines.ShouldContain("Garments product type: absent");
    }

    [Theory]
    [InlineData("Garments", false, "present")]
    [InlineData("garments", false, "present")]
    [InlineData("Garments", true, "present and retired")]
    public async Task AGarmentsProductTypeIsReportedAsPresentOrPresentAndRetired(string name, bool retired, string expected)
    {
        var lines = await SummaryLinesAsync((live, token) => live.AddProductTypeAsync(name, retired, token));

        lines.ShouldContain($"Garments product type: {expected}");
    }

    [Fact]
    public async Task AProductTypeThatOnlyContainsGarmentsIsNotReportedAsGarments()
    {
        var lines = await SummaryLinesAsync((live, token) => live.AddProductTypeAsync("Garments Rack", false, token));

        lines.ShouldContain("Garments product type: absent");
    }

    [Fact]
    public async Task ACopyWithoutTheLegacyHolderSaysNo()
    {
        var lines = await SummaryLinesAsync((live, token) => live.RemoveHolderAsync(token));

        lines.ShouldContain("Legacy holder present: no");
        lines.ShouldContain("Cash payment method: yes");
    }

    private static async Task<string[]> SummaryLinesAsync(Func<FakeLiveCopy, CancellationToken, Task> arrange)
    {
        var token = TestContext.Current.CancellationToken;
        var restore = await FakeLegacyRestore.CreateAsync(token);
        await using (restore.ConfigureAwait(true))
        {
            var live = await FakeLiveCopy.CreateAsync(token);
            await using (live.ConfigureAwait(true))
            {
                await arrange(live, token);
                var localRoot = NewLocalRoot();
                using var output = new StringWriter();
                using var error = new StringWriter();

                try
                {
                    (await ReviewRunner.RunAsync(new DiscoveryTargets(restore.ConnectionString, live.ConnectionString), localRoot, NewTime(), output, error, token)).ShouldBe(Program.Succeeded, error.ToString());

                    var file = Directory.EnumerateFiles(Path.Combine(localRoot, DiscoveryFolder), "review-summary-*.md").ShouldHaveSingleItem();
                    return await File.ReadAllLinesAsync(file, token);
                }
                finally
                {
                    DeleteRoot(localRoot);
                }
            }
        }
    }

    private static string Refused(string database) => new SqlConnectionStringBuilder
    {
        DataSource = LegacySource.LocalDbInstance,
        InitialCatalog = database,
        IntegratedSecurity = true,
        ConnectTimeout = 1,
    }.ConnectionString;

    private static string NewLocalRoot() => Path.Combine(Path.GetTempPath(), $"csps-review-{Guid.NewGuid():N}", "_local");

    private static FakeTimeProvider NewTime() => new(new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero));

    private static void DeleteRoot(string localRoot)
    {
        var root = Path.GetDirectoryName(localRoot);
        if (root is not null && Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
