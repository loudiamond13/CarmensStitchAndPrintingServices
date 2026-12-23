using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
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

    [Fact]
    public async Task ThePeoplePairsFileHoldsTheRealPairsAndTheSummaryOnlyCounts()
    {
        var outcome = await ReviewAsync(AddMatchedAndFlaggedUsersAsync);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var pairs = outcome.Pairs.ShouldNotBeNull().Split('\n');
        pairs[0].ShouldBe("# Legacy people pairs (private)");
        pairs[1].ShouldStartWith("*Created: ");
        outcome.Pairs.ShouldContain("never committed");
        pairs.ShouldContain(line => line.StartsWith("| Legacy staff 1 | " + FakeLegacyRestore.AdminUserName + " |", StringComparison.Ordinal) && line.Contains("Legacy holder", StringComparison.Ordinal));
        var matched = pairs.Single(line => line.StartsWith("| Legacy staff 4 |", StringComparison.Ordinal));
        matched.ShouldContain(FakeLiveCopy.AdminEmail);
        matched.ShouldContain("| email |");
        matched.ShouldContain("| ok |");
        var flagged = pairs.Single(line => line.StartsWith("| Legacy staff 5 |", StringComparison.Ordinal));
        flagged.ShouldContain(FakeLiveCopy.ManagerEmail);
        flagged.ShouldContain("| user name |");
        flagged.ShouldContain("| flagged |");

        var lines = outcome.SummaryLines;
        lines.ShouldContain("Legacy users: 5");
        lines.ShouldContain("Matched by email: 1");
        lines.ShouldContain("Matched by user name: 1");
        lines.ShouldContain("Matched by display name: 0");
        lines.ShouldContain("Unmatched (Legacy holder): 3");
        lines.ShouldContain("Ambiguous: 0");
        lines.ShouldContain("Role rule flags: 1");
        lines.ShouldContain("Owner overrides applied: 0");
    }

    [Fact]
    public async Task ThePseudonymTableInTheSummaryHoldsRolesAndMatchStateButNoNames()
    {
        var outcome = await ReviewAsync(AddMatchedAndFlaggedUsersAsync);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var lines = outcome.SummaryLines;
        lines.ShouldContain("## People by pseudonym");
        lines.ShouldContain("| Pseudonym | Legacy role | Matched | CSPS role | Matched by | Role check | Ambiguous |");
        lines.ShouldContain("| Legacy staff 1 | Admin | no | none | none | n/a | no |");
        lines.ShouldContain("| Legacy staff 2 | Company | no | none | none | n/a | no |");
        lines.ShouldContain("| Legacy staff 4 | Admin | yes | Admin | email | ok | no |");
        lines.ShouldContain("| Legacy staff 5 | Employee | yes | Manager | user name | flagged | no |");
        var summary = outcome.Summary.ShouldNotBeNull();
        summary.ShouldNotContain("SENTINEL", Case.Insensitive);
        summary.ShouldNotContain("example.invalid", Case.Insensitive);
    }

    [Fact]
    public async Task TheConsoleShowsCountsAndPathsOnly()
    {
        var outcome = await ReviewAsync(AddMatchedAndFlaggedUsersAsync);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.Output.ShouldContain("People pairs (private, never committed): _local/legacy-discovery/people-pairs-");
        outcome.Output.ShouldContain("Ambiguous: 0");
        outcome.Output.ShouldContain("Role rule flags: 1");
        outcome.Output.ShouldNotContain("SENTINEL", Case.Insensitive);
        outcome.Output.ShouldNotContain("example.invalid", Case.Insensitive);
    }

    [Fact]
    public async Task ASummaryThatWouldPrintAStoredValueIsRefusedNamingTheSectionOnly()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            // The people table header prints "Role check", and no other part of the summary does.
            await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-4", "sentinel-4@example.invalid", null, "SENTINEL-DEE", "Role check", FakeLegacyRestore.EmployeeRoleId, arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.TrimEnd().ShouldBe("Failed: the summary held a personal value in section 'People by pseudonym', so it was not written.");
        outcome.Error.ShouldNotContain("Role check", Case.Insensitive);
        outcome.Summary.ShouldBeNull();
        outcome.Pairs.ShouldBeNull();
    }

    [Fact]
    public async Task TwoLegacyUsersWhoMatchTheSameAccountAreMarkedForTheOwnerToChoose()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-4", "sentinel-4@example.invalid", FakeLiveCopy.AdminEmail, "SENTINEL-DEE", "SENTINEL-FOUR", FakeLegacyRestore.AdminRoleId, arrange.Token);
            await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-5", "sentinel-5@example.invalid", FakeLiveCopy.AdminEmail, "SENTINEL-EVE", "SENTINEL-FIVE", FakeLegacyRestore.AdminRoleId, arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Ambiguous: 2");
        outcome.SummaryLines.ShouldContain("| Legacy staff 4 | Admin | no | none | email | n/a | yes |");
        outcome.Pairs.ShouldNotBeNull().Split('\n').Count(static line => line.Contains("ambiguous: owner to choose", StringComparison.Ordinal)).ShouldBe(2);
        outcome.Pairs.ShouldContain(FakeLiveCopy.AdminEmail);
    }

    [Fact]
    public async Task OwnerOverridesAreAppliedAndCountedWithoutBeingPrinted()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await WriteOverridesAsync(arrange.LocalRoot, $"# Owner corrections\nLegacy staff 1: {FakeLiveCopy.AdminEmail}\nLegacy staff 3: none\n", arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Owner overrides applied: 2");
        outcome.SummaryLines.ShouldContain("| Legacy staff 1 | Admin | yes | Admin | owner override | ok | no |");
        outcome.SummaryLines.ShouldContain("| Legacy staff 3 | Employee | no | none | owner override | n/a | no |");
        outcome.Pairs.ShouldNotBeNull().ShouldContain(FakeLiveCopy.AdminEmail);
        outcome.Output.ShouldNotContain(FakeLiveCopy.AdminEmail);
        outcome.Output.ShouldNotContain("Legacy staff 1");
        outcome.Error.ShouldBeEmpty();
    }

    private const string ReadOnlyWarning = "Warning: the live copy is not marked read-only. Run the drill script with -MakeReadOnly before review.";

    [Fact]
    public void TheLiveCopyWarningIsOneFixedLineAndOnlyWhenTheCopyIsWritable()
    {
        ReviewRunner.LiveCopyWarning(isReadOnly: true).ShouldBeNull();
        ReviewRunner.LiveCopyWarning(isReadOnly: false).ShouldBe(ReadOnlyWarning);
    }

    [Fact]
    public async Task AWritableLiveCopyGetsTheWarningOnceBeforeTheSummaryLineAndTheRunStillSucceeds()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var lines = outcome.Output.ReplaceLineEndings("\n").Split('\n');
        lines.Count(line => line == ReadOnlyWarning).ShouldBe(1);
        Array.IndexOf(lines, ReadOnlyWarning).ShouldBeLessThan(Array.FindIndex(lines, line => line.StartsWith("Review summary (counts only):", StringComparison.Ordinal)));
        outcome.Error.ShouldBeEmpty();
    }

    [Fact]
    public async Task TwoOverridesOnOneAccountFailWithOneSentencePerLineAndWriteNothing()
    {
        var outcome = await ReviewAsync(arrange => WriteOverridesAsync(arrange.LocalRoot, $"Legacy staff 1: {FakeLiveCopy.AdminEmail}\nLegacy staff 2: {FakeLiveCopy.AdminEmail}\n", arrange.Token));

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.ReplaceLineEndings("\n").TrimEnd().ShouldBe(
            "Failed: people-overrides.md line 1 names a CSPS staff account that another legacy staff member also has.\n"
            + "Failed: people-overrides.md line 2 names a CSPS staff account that another legacy staff member also has.");
        outcome.Error.ShouldNotContain(FakeLiveCopy.AdminEmail);
        outcome.Output.ShouldBeEmpty();
        outcome.Summary.ShouldBeNull();
        outcome.Pairs.ShouldBeNull();
    }

    [Fact]
    public async Task AnOverrideOnAnAccountAnotherUserGotByMatchFailsForTheOverrideLineOnly()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await AddMatchedAndFlaggedUsersAsync(arrange);
            await WriteOverridesAsync(arrange.LocalRoot, $"Legacy staff 1: {FakeLiveCopy.AdminEmail}\n", arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.TrimEnd().ShouldBe("Failed: people-overrides.md line 1 names a CSPS staff account that another legacy staff member also has.");
        outcome.Output.ShouldBeEmpty();
        outcome.Pairs.ShouldBeNull();
    }

    [Fact]
    public async Task AMalformedOverridesFileFailsWithTheLineNumberOnlyAndWritesNoFiles()
    {
        var outcome = await ReviewAsync(arrange => WriteOverridesAsync(arrange.LocalRoot, "Legacy staff 1: none\nSENTINEL-SECRET-TEXT\n", arrange.Token));

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.TrimEnd().ShouldBe("Failed: people-overrides.md line 2 is not in the form `Legacy staff N: email or none`.");
        outcome.Output.ShouldBeEmpty();
        outcome.Summary.ShouldBeNull();
        outcome.Pairs.ShouldBeNull();
    }

    [Theory]
    [InlineData("\nLegacy staff 1: ghost@example.invalid\n", "Failed: people-overrides.md line 2 names no CSPS staff account.")]
    [InlineData("Legacy staff 9: none\n", "Failed: people-overrides.md line 1 names no legacy staff number.")]
    public async Task AnOverrideThatNamesNothingRealFailsWithTheLineNumberOnlyAndWritesNoFiles(string text, string expected)
    {
        var outcome = await ReviewAsync(arrange => WriteOverridesAsync(arrange.LocalRoot, text, arrange.Token));

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.TrimEnd().ShouldBe(expected);
        outcome.Error.ShouldNotContain("ghost");
        outcome.Output.ShouldBeEmpty();
        outcome.Summary.ShouldBeNull();
        outcome.Pairs.ShouldBeNull();
    }

    [Fact]
    public async Task AnOverridesFileInsideALinkedFolderIsRefusedAndNothingIsWritten()
    {
        string? target = null;
        var outcome = await ReviewAsync(async arrange =>
        {
            Directory.CreateDirectory(arrange.LocalRoot);
            target = Path.Combine(Path.GetDirectoryName(arrange.LocalRoot)!, "outside");
            Directory.CreateDirectory(target);
            await File.WriteAllTextAsync(Path.Combine(target, "people-overrides.md"), "Legacy staff 1: none\n", arrange.Token);
            var link = Path.Combine(arrange.LocalRoot, DiscoveryFolder);
            if (!TryCreateJunction(link, target))
            {
                Assert.Skip("This account may not create directory links, so the folder link case could not run.");
            }
        },
        _ =>
        {
            Directory.EnumerateFiles(target!).Select(Path.GetFileName).ShouldBe(["people-overrides.md"]);
            return Task.CompletedTask;
        });

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.TrimEnd().ShouldBe("Failed: the _local folder and people-overrides.md must not be links.");
        outcome.Output.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnOverridesFileThatIsALinkIsRefusedAndNothingIsWritten()
    {
        string? outside = null;
        var outcome = await ReviewAsync(async arrange =>
        {
            var folder = Path.Combine(arrange.LocalRoot, DiscoveryFolder);
            Directory.CreateDirectory(folder);
            outside = Path.Combine(Path.GetDirectoryName(arrange.LocalRoot)!, "outside.md");
            await File.WriteAllTextAsync(outside, "Legacy staff 1: none\n", arrange.Token);
            try
            {
                File.CreateSymbolicLink(Path.Combine(folder, "people-overrides.md"), outside);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                Assert.Skip("This account may not create file symbolic links, so the file link case could not run.");
            }
        });

        outcome.Exit.ShouldBe(Program.Failed);
        outcome.Error.TrimEnd().ShouldBe("Failed: the _local folder and people-overrides.md must not be links.");
        outcome.Summary.ShouldBeNull();
        outcome.Pairs.ShouldBeNull();
    }

    [Fact]
    public async Task TheUnfinishedOrdersFileListsEachUnfinishedOrderWithItsComputedBalanceAndNoName()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var list = outcome.Unfinished.ShouldNotBeNull();
        var lines = list.Split('\n');
        lines[0].ShouldBe("# Unfinished legacy orders (private)");
        lines[1].ShouldStartWith("*Created: ");
        list.ShouldContain("never committed");
        lines.ShouldContain("| Legacy id | Order date | Legacy status | Balance | Paid |");
        var inProgress = Array.IndexOf(lines, "| 2 | 2025-03-04 | In Progress | ₱450.00 | no |");
        var open = Array.IndexOf(lines, "| 3 | 2025-04-10 | Open | ₱250.00 | no |");
        inProgress.ShouldBeGreaterThan(0);
        open.ShouldBeGreaterThan(inProgress);
        lines.ShouldNotContain(static line => line.StartsWith("| 1 |", StringComparison.Ordinal));
        list.ShouldNotContain("SENTINEL", Case.Insensitive);
        list.ShouldNotContain("example.invalid", Case.Insensitive);
    }

    [Fact]
    public async Task TheSummaryCountsTheUnfinishedOrdersByStatusAndPaymentAndHoldsNoAmount()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var lines = outcome.SummaryLines;
        lines.ShouldContain("Unfinished orders: 2");
        lines.ShouldContain("Unfinished by status: In Progress 1, Open 1");
        lines.ShouldContain("Unfinished fully paid: 0");
        lines.ShouldContain("Unfinished owing: 2");
        lines.ShouldContain("Could not compute: 0");
        outcome.Summary.ShouldNotBeNull().ShouldNotContain("₱");
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("Manager")]
    [InlineData("Company")]
    [InlineData("none")]
    [InlineData("flagged")]
    [InlineData("email")]
    [InlineData("will")]
    [InlineData("import")]
    [InlineData("date")]
    public async Task APersonNamedLikeAWordTheSummaryPrintsDoesNotBlockTheRun(string name)
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await AddMatchedAndFlaggedUsersAsync(arrange);
            await arrange.Restore.AddRowAsync(new FullAspNetUsersRow { Id = "SENTINEL-USER-7", UserName = name, Email = null, FirstName = string.Empty, LastName = string.Empty }, arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.Summary.ShouldNotBeNull();
        outcome.Pairs.ShouldNotBeNull();
    }

    [Fact]
    public async Task AMatchToAnInactiveStaffAccountIsMarkedAccountInactiveInThePairsFileOnly()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await arrange.Live.AddInactiveStaffAsync(arrange.Token);
            await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-6", "sentinel-6@example.invalid", FakeLiveCopy.InactiveEmail, "SENTINEL-FAY", "SENTINEL-SIX", FakeLegacyRestore.AdminRoleId, arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.Pairs.ShouldNotBeNull().ShouldContain($"{FakeLiveCopy.InactiveEmail} (account inactive)");
        outcome.Summary.ShouldNotBeNull().ShouldNotContain("inactive", Case.Insensitive);
    }

    [Fact]
    public async Task ADeletedStaffAccountIsNeverMatchedSoTheLegacyUserGoesToTheHolder()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await arrange.Live.AddDeletedStaffAsync(arrange.Token);
            await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-6", "sentinel-6@example.invalid", FakeLiveCopy.DeletedEmail, "SENTINEL-FAY", "SENTINEL-SIX", FakeLegacyRestore.AdminRoleId, arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var pairs = outcome.Pairs.ShouldNotBeNull();
        pairs.ShouldNotContain(FakeLiveCopy.DeletedEmail);
        pairs.ShouldNotContain("account inactive");
        pairs.Split('\n').Single(static line => line.Contains("sentinel-6@example.invalid", StringComparison.Ordinal)).ShouldContain("| Legacy holder |");
    }

    [Fact]
    public async Task AnOrderTheMappingCannotPlaceIsCountedInTheSummaryAndItsIdIsInThePrivateList()
    {
        var outcome = await ReviewAsync(static arrange => arrange.Restore.AddRowAsync(
            new FullOrdersRow { OrderId = 40, OrderName = "SENTINEL-Undated", OrderDate = null, IsDeleted = false, OrderTypeId = FakeLegacyRestore.FirstOrderTypeId, StatusId = FakeLegacyRestore.OpenStatusId },
            arrange.Token));

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Orders not listed (no date or unknown status): 1");
        var lines = outcome.Unfinished.ShouldNotBeNull().Split('\n');
        lines.ShouldContain("## Orders not listed (no date or unknown status)");
        lines.ShouldContain("| 40 |");
        outcome.Summary.ShouldNotBeNull().ShouldNotContain("SENTINEL", Case.Insensitive);
    }

    [Fact]
    public async Task WhenNoOrderIsLeftOffTheListTheSummaryShowsZeroAndThePrivateListHasNoSuchSection()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Orders not listed (no date or unknown status): 0");
        outcome.Unfinished.ShouldNotBeNull().ShouldNotContain("Orders not listed");
    }

    [Fact]
    public async Task TheSummaryCountsTotalsDifferencesCompletedOrdersThatStillOweAndDeletedOrders()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Totals differences (D-06): 2");
        outcome.SummaryLines.ShouldContain("Completed orders that still owe (computed balance): 1");
        outcome.Summary.ShouldNotBeNull().ShouldNotContain("Completed with a balance");
        outcome.SummaryLines.ShouldContain("Deleted orders: 0");
        outcome.Summary.ShouldNotBeNull().ShouldNotContain("₱");
    }

    [Fact]
    public async Task TheConsoleNamesTheUnfinishedListByPathAndShowsNoAmount()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.Output.ShouldContain("Unfinished orders (private, never committed): _local/legacy-discovery/unfinished-orders-");
        outcome.Output.ShouldContain("Unfinished orders: 2");
        outcome.Output.ShouldNotContain("₱");
        outcome.Output.ShouldNotContain("SENTINEL", Case.Insensitive);
    }

    [Fact]
    public async Task TheGuardedLiveContextReadsTheLedgerSumsWithoutAGuardRefusal()
    {
        var token = TestContext.Current.CancellationToken;
        var live = await FakeLiveCopy.CreateAsync(token);
        await using (live.ConfigureAwait(true))
        {
            await live.AddPaymentAsync(live.AdminId, 1000.00m, token);
            var context = LiveCopyReader.Open(live.ConnectionString);
            await using (context.ConfigureAwait(true))
            {
                var sums = await LiveCopyReader.ReadSumsAsync(context, [live.AdminId, live.ManagerId], token);

                sums.Count.ShouldBe(2);
                var admin = sums.Single(row => row.UserId == live.AdminId);
                admin.Received.ShouldBe(1000.00m);
                admin.Balance().ShouldBe(1000.00m);
                sums.Single(row => row.UserId == live.ManagerId).Balance().ShouldBe(0m);
            }
        }
    }

    [Fact]
    public async Task TheRunWritesAPrivatePreviewWithNowLegacyAndAfterForEachStaffMember()
    {
        var outcome = await ReviewAsync(AddPreviewMoneyAsync);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var preview = outcome.Preview.ShouldNotBeNull();
        var lines = preview.Split('\n');
        lines[0].ShouldBe("# Legacy balance preview (private)");
        lines[1].ShouldStartWith("*Created: ");
        preview.ShouldContain("never committed");
        preview.ShouldContain("confirm nothing was recorded on the live copy since the backup this copy was restored from.");
        preview.ShouldNotContain("Dec 3");
        lines.ShouldContain("| Staff | Now | Legacy | After |");
        var manager = Array.IndexOf(lines, $"| {FakeLiveCopy.ManagerFirstName} {FakeLiveCopy.ManagerLastName} | ₱0.00 | ₱10.00 | ₱10.00 |");
        var admin = Array.IndexOf(lines, $"| {FakeLiveCopy.AdminFirstName} {FakeLiveCopy.AdminLastName} | ₱1,000.00 | ₱90.25 | ₱1,090.25 |");
        manager.ShouldBeGreaterThan(0);
        admin.ShouldBeGreaterThan(manager);
        lines.ShouldContain("Legacy holder (not in money on hand): ₱524.75");
        preview.ShouldNotContain("opening", Case.Insensitive);
    }

    [Fact]
    public async Task MoneyOnAnOrderWithNoDateAndAnOrderExpenseWithNoDateNeverReachTheBalances()
    {
        var outcome = await ReviewAsync(async arrange =>
        {
            await AddPreviewMoneyAsync(arrange);
            const string AdminLegacyName = "sentinel-4@example.invalid";
            await arrange.Restore.AddRowAsync(new FullOrdersRow { OrderId = 41, OrderName = "SENTINEL-Undated", OrderDate = null, IsDeleted = false, OrderTypeId = FakeLegacyRestore.FirstOrderTypeId, StatusId = FakeLegacyRestore.OpenStatusId }, arrange.Token);
            await arrange.Restore.AddRowAsync(new FullPaymentsRow { PaymentId = 20, OrderId = 41, PaymentDate = new DateTime(2025, 6, 1), IsDeleted = false, Amount = 999.00m, PaidTo = AdminLegacyName }, arrange.Token);
            await arrange.Restore.AddRowAsync(new FullExpensesRow { ExpenseId = 21, OrderId = FakeLegacyRestore.InProgressOrderId, Description = "Sample", IsCompanyExpenses = false, Amount = 777.00m, PaidBy = AdminLegacyName, SpentDate = null }, arrange.Token);
            await arrange.Restore.AddRowAsync(new FullExpensesRow { ExpenseId = 22, OrderId = 41, Description = "Sample", IsCompanyExpenses = false, Amount = 555.00m, PaidBy = AdminLegacyName, SpentDate = new DateTime(2025, 6, 1) }, arrange.Token);
        });

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Payments left out (order will not import): 1");
        outcome.SummaryLines.ShouldContain("Order expenses left out (no date): 1");
        outcome.SummaryLines.ShouldContain("Order expenses left out (order will not import): 1");
        var lines = outcome.Preview.ShouldNotBeNull().Split('\n');
        lines.ShouldContain($"| {FakeLiveCopy.AdminFirstName} {FakeLiveCopy.AdminLastName} | ₱1,000.00 | ₱90.25 | ₱1,090.25 |");
        lines.ShouldContain("Legacy holder (not in money on hand): ₱524.75");
    }

    [Fact]
    public async Task TheSummaryGainsThePreviewCountsAndStillHoldsNoAmount()
    {
        var outcome = await ReviewAsync(AddPreviewMoneyAsync);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        var lines = outcome.SummaryLines;
        lines.ShouldContain("Staff in the balance preview: 2");
        lines.ShouldContain("Staff whose balance changes: 2");
        lines.ShouldContain("Legacy transfers counted: 1");
        lines.ShouldContain("Legacy transfers skipped (same account on both sides): 2");
        lines.ShouldContain("Deleted legacy payments left out: 1");
        lines.ShouldContain("Payments left out (order will not import): 0");
        lines.ShouldContain("Order expenses left out (no date): 0");
        lines.ShouldContain("Order expenses left out (order will not import): 0");
        var summary = outcome.Summary.ShouldNotBeNull();
        summary.ShouldNotContain("₱");
        summary.ShouldNotContain("SENTINEL", Case.Insensitive);
    }

    [Fact]
    public async Task WithNoLegacyMoneyOnPairedStaffNobodysBalanceChanges()
    {
        var outcome = await ReviewAsync(static _ => Task.CompletedTask);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.SummaryLines.ShouldContain("Staff in the balance preview: 2");
        outcome.SummaryLines.ShouldContain("Staff whose balance changes: 0");
        outcome.Preview.ShouldNotBeNull().ShouldContain($"| {FakeLiveCopy.AdminFirstName} {FakeLiveCopy.AdminLastName} | ₱0.00 | ₱0.00 | ₱0.00 |");
    }

    [Fact]
    public async Task TheConsoleNamesThePreviewByPathAndShowsCountsOnly()
    {
        var outcome = await ReviewAsync(AddPreviewMoneyAsync);

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
        outcome.Output.ShouldContain("Balance preview (private, never committed): _local/legacy-discovery/balance-preview-");
        outcome.Output.ShouldContain("Staff whose balance changes: 2");
        outcome.Output.ShouldNotContain("₱");
        outcome.Output.ShouldNotContain("SENTINEL", Case.Insensitive);
        outcome.Output.ShouldNotContain("example.invalid", Case.Insensitive);
    }

    [Fact]
    public async Task TheReviewSavesNothingToEitherCopyWhenItWritesThePreview()
    {
        var before = 0;
        var outcome = await ReviewAsync(
            async arrange =>
            {
                await AddPreviewMoneyAsync(arrange);
                before = await arrange.Live.UserCountAsync(arrange.Token);
            },
            async arrange => (await arrange.Live.UserCountAsync(arrange.Token)).ShouldBe(before));

        outcome.Exit.ShouldBe(Program.Succeeded, outcome.Error);
    }

    // User 4 (the live Admin) and user 5 (the live Manager) come from AddMatchedAndFlaggedUsersAsync. The admin holds 1,000.00 on the live copy.
    private static async Task AddPreviewMoneyAsync(Arrange arrange)
    {
        await AddMatchedAndFlaggedUsersAsync(arrange);
        await arrange.Live.AddPaymentAsync(arrange.Live.AdminId, 1000.00m, arrange.Token);
        const string AdminLegacyName = "sentinel-4@example.invalid";
        await arrange.Restore.AddRowAsync(new FullPaymentsRow { PaymentId = 10, OrderId = FakeLegacyRestore.CompletedOrderId, PaymentDate = new DateTime(2025, 6, 1), CreatedBy = AdminLegacyName, IsDeleted = false, Amount = 250.50m, PaidTo = AdminLegacyName }, arrange.Token);
        await arrange.Restore.AddRowAsync(new FullExpensesRow { ExpenseId = 10, OrderId = FakeLegacyRestore.InProgressOrderId, Description = "Sample", IsCompanyExpenses = false, Amount = 100.25m, PaidBy = AdminLegacyName, SpentDate = new DateTime(2025, 6, 1) }, arrange.Token);
        await arrange.Restore.AddRowAsync(new FullExpensesRow { ExpenseId = 11, Description = "Sample", IsCompanyExpenses = true, Amount = 50.00m, PaidBy = AdminLegacyName }, arrange.Token);
        await arrange.Restore.AddRowAsync(new FullMoneyTransfersRow { MoneyTransfersId = 10, TransferFrom = AdminLegacyName, TransferTo = FakeLiveCopy.ManagerEmail, TransferDate = new DateTime(2025, 6, 2), TransferAmount = 10.00m }, arrange.Token);
    }

    private sealed record Arrange(FakeLegacyRestore Restore, FakeLiveCopy Live, string LocalRoot, CancellationToken Token);

    private sealed record Outcome(int Exit, string Output, string Error, string? Summary, string? Pairs, string? Unfinished, string? Preview)
    {
        public string[] SummaryLines => Summary?.Split('\n') ?? [];
    }

    private static async Task<Outcome> ReviewAsync(Func<Arrange, Task> arrange, Func<Arrange, Task>? inspect = null)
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
                    await arrange(new Arrange(restore, live, localRoot, token));
                    var exit = await ReviewRunner.RunAsync(new DiscoveryTargets(restore.ConnectionString, live.ConnectionString), localRoot, NewTime(), output, error, token);
                    var outcome = new Outcome(exit, output.ToString(), error.ToString(), await ReadFileAsync(localRoot, "review-summary-*.md", token), await ReadFileAsync(localRoot, "people-pairs-*.md", token), await ReadFileAsync(localRoot, "unfinished-orders-*.md", token), await ReadFileAsync(localRoot, "balance-preview-*.md", token));
                    if (inspect is not null)
                    {
                        await inspect(new Arrange(restore, live, localRoot, token));
                    }

                    return outcome;
                }
                finally
                {
                    var link = Path.Combine(localRoot, DiscoveryFolder);
                    if (new DirectoryInfo(link).Exists && new DirectoryInfo(link).Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        Directory.Delete(link);
                    }

                    DeleteRoot(localRoot);
                }
            }
        }
    }

    private static async Task<string?> ReadFileAsync(string localRoot, string pattern, CancellationToken token)
    {
        var folder = Path.Combine(localRoot, DiscoveryFolder);
        if (!Directory.Exists(folder))
        {
            return null;
        }

        var file = Directory.EnumerateFiles(folder, pattern).SingleOrDefault();
        return file is null ? null : await File.ReadAllTextAsync(file, token);
    }

    // User 4 matches the live Admin by email. User 5 matches the live Manager by user name, and a legacy Employee on a Manager breaks the role rule.
    private static async Task AddMatchedAndFlaggedUsersAsync(Arrange arrange)
    {
        await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-4", "sentinel-4@example.invalid", FakeLiveCopy.AdminEmail, "SENTINEL-DEE", "SENTINEL-FOUR", FakeLegacyRestore.AdminRoleId, arrange.Token);
        await AddLegacyUserAsync(arrange.Restore, "SENTINEL-USER-5", FakeLiveCopy.ManagerEmail, null, "SENTINEL-EVE", "SENTINEL-FIVE", FakeLegacyRestore.EmployeeRoleId, arrange.Token);
    }

    private static async Task AddLegacyUserAsync(FakeLegacyRestore restore, string id, string userName, string? email, string first, string last, string roleId, CancellationToken token)
    {
        await restore.AddRowAsync(new FullAspNetUsersRow { Id = id, UserName = userName, Email = email, FirstName = first, LastName = last }, token);
        await restore.AddRowAsync(new FullAspNetUserRolesRow { UserId = id, RoleId = roleId }, token);
    }

    private static async Task WriteOverridesAsync(string localRoot, string text, CancellationToken token)
    {
        var folder = Path.Combine(localRoot, DiscoveryFolder);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "people-overrides.md"), text, token);
    }

    private static bool TryCreateJunction(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("/c");
        start.ArgumentList.Add("mklink");
        start.ArgumentList.Add("/J");
        start.ArgumentList.Add(link);
        start.ArgumentList.Add(target);
        using var process = System.Diagnostics.Process.Start(start);
        if (process is null)
        {
            return false;
        }

        process.StandardInput.Close();
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 && new DirectoryInfo(link).Attributes.HasFlag(FileAttributes.ReparsePoint);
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
